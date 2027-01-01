using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// One bidirectional TLS connection per player. Input, speech and directory
// requests share the same anonymous session. No port binding on the client.
public sealed class NorthSession : IDisposable
{
    public const int Revision=12;
    public const string Server="wss://pine-and-panic-north.onrender.com/play";
    public const string Alphabet="23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    [Serializable] public sealed class Listing
    {
        public string Code,Name;
        public int Count,Day,Tier,Phase,Time,Weather,Map;
    }
    [Serializable] public sealed class Request
    {
        public int v=Revision,map,notes,tips;
        public string op,name,code,pass,save;
        public bool open,grove=true;
    }
    [Serializable] sealed class Reply
    {
#pragma warning disable CS0649
        public int v,free,slot,leader;
        public string op,why,id,code,region;
        public bool ready,started,open;
        public Listing[] rooms;
#pragma warning restore CS0649
    }
    struct Packet { public byte[] data; public bool text; public uint at; }
    readonly CancellationTokenSource stop=new();
    readonly ConcurrentQueue<Packet> inbound=new(),outbound=new();
    readonly SemaphoreSlim pending=new(0);
    readonly int[] latency=new int[6],pings=new int[7],sorted=new int[7];
    readonly Uri address;
    readonly Stopwatch age=Stopwatch.StartNew();
    int samples,head;
    byte[] image;
    uint pingAt,lastTraffic,leaveAt;
    volatile bool online,failed;
    bool disposed;
    public Action<int,byte[]> Received,Heard;
    public Action<byte[]> Archive;
    public Action Changed,Finished;
    public string Error {get;private set;}
    public string Reason {get;private set;}
    public string Region {get;private set;}="";
    public string Code {get;private set;}="";
    public string Id {get;private set;}="";
    public int LocalId {get;private set;}=-1;
    public int Leader {get;private set;}=-1;
    public bool Captain=>Leader>=0&&Leader==LocalId;
    public bool Public {get;private set;}
    public bool Ready {get;private set;}
    public bool Started {get;private set;}
    public bool Closing {get;private set;}
    public bool Left {get;private set;}
    public bool DirectoryReady {get;private set;}
    public int Free {get;private set;}
    public Listing[] Rooms {get;private set;}=Array.Empty<Listing>();
    public uint Frame {get;private set;}
    public int LastFrameBytes {get;private set;}
    public uint InputSequence {get;private set;}
    public bool Online=>online&&!disposed&&!failed;
    public bool Opening=>!online&&!disposed&&!failed;
    public int Seconds=>(int)age.Elapsed.TotalSeconds;
    public int Ping {get;private set;}
    public bool Measured=>samples>0;
    public int Jitter {get;private set;}
    public int GuestPing(int i)=>i==LocalId?Ping:(uint)i<latency.Length?latency[i]:0;
    public string PingText=>Measured?Ping+" мс":"Замеряем пинг";
    public bool Stalled=>online&&lastTraffic!=0&&Now-lastTraffic>2300;
    public string Invitation=>FormatCode(Code);
    static uint Now=>unchecked((uint)(Stopwatch.GetTimestamp()*1000.0/Stopwatch.Frequency));
    public static string FormatCode(string code)=>code?.Length==8?code.Insert(4,"-"):code??"";
    public static string Normalize(string input)
    {
        if(string.IsNullOrEmpty(input)||input.Length>64)return "";
        var r=new StringBuilder(8);
        foreach(var c in input.ToUpperInvariant()){
            if(char.IsWhiteSpace(c)||c=='-'||c=='–'||c=='—')continue;
            int k="АВСЕНКМРТХУ".IndexOf(c);
            var ch=k<0?c:"ABCEHKMPTXY"[k];
            if(Alphabet.IndexOf(ch)<0||r.Length>=8)return "";
            r.Append(ch);
        }
        return r.Length==8?r.ToString():"";
    }
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
    // Static layouts for the offscreen screenshot driver. Never a real room.
    volatile bool testInterrupt;
    internal void SimulateBlackout(){testInterrupt=true;_=Task.Run(()=>stop.Cancel());}
    internal NorthSession(int fixture){
        address=new Uri(Server);Ready=online=DirectoryReady=true;Region="Франкфурт";Free=1;Ping=87;samples=1;
        Leader=LocalId=0;latency[1]=65;latency[2]=93;Code="QA22TEST";
        if(fixture==2)Rooms=new[]{
            new Listing{Code="QA22TEST",Name="Тихая Сосна",Count=3,Tier=2,Phase=2,Day=2,Time=608,Weather=2},
            new Listing{Code="QA33TEST",Name="Лесоруб",Count=5,Tier=1,Day=1,Phase=0}
        };
    }
#endif
    public NorthSession()
    {
        address=new Uri(Server);
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-northQA");
        if(at>=0&&at+1<args.Length&&Uri.TryCreate(args[at+1],UriKind.Absolute,out var test)&&
            test.Scheme=="ws"&&test.Host=="127.0.0.1"&&test.AbsolutePath=="/play")address=test;
#endif
        _=Task.Run(Run);
    }
    async Task Run()
    {
        var token=stop.Token;
        try{
            int retry=0;
            while(!token.IsCancellationRequested){
                using var ws=new ClientWebSocket();
                ws.Options.KeepAliveInterval=TimeSpan.FromSeconds(12);
                try{
                    using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(32));
                    await ws.ConnectAsync(address,timeout.Token).ConfigureAwait(false);
                }catch(Exception e) when(e is WebSocketException||e is IOException||e is OperationCanceledException){
                    if(age.Elapsed.TotalSeconds>85||token.IsCancellationRequested)throw;
                    await Task.Delay(Math.Min(4500,800+retry++*550),token).ConfigureAwait(false);
                    continue;
                }
                online=true;
                var sending=Transmit(ws,token);
                var receiving=Read(ws,token);
                await Task.WhenAny(sending,receiving).ConfigureAwait(false);
                ws.Abort();stop.Cancel();
                await Task.WhenAll(sending,receiving).ConfigureAwait(false);
                break;
            }
        } catch(Exception e){
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
            if(testInterrupt&&e is OperationCanceledException)UnityEngine.Debug.Log("Simulated network interruption");
            else if(!disposed)UnityEngine.Debug.Log("North transport ended "+e.GetType().Name+" "+e.InnerException?.GetType().Name);
#else
            _=e;
#endif
        } finally {failed=true;online=false;}
    }
    async Task Read(ClientWebSocket ws,CancellationToken cancel)
    {
        var buffer=new byte[49152];
        while(!cancel.IsCancellationRequested){
            int n=0;
            WebSocketReceiveResult result;
            do{
                if(n>=buffer.Length)throw new InvalidDataException();
                result=await ws.ReceiveAsync(new ArraySegment<byte>(buffer,n,buffer.Length-n),cancel).ConfigureAwait(false);
                if(result.MessageType==WebSocketMessageType.Close)return;
                n+=result.Count;
            }while(!result.EndOfMessage);
            if(n==0||inbound.Count>=384)throw new InvalidDataException();
            var data=new byte[n];Buffer.BlockCopy(buffer,0,data,0,n);
            inbound.Enqueue(new Packet{data=data,text=result.MessageType==WebSocketMessageType.Text,at=Now});
        }
    }
    async Task Transmit(ClientWebSocket ws,CancellationToken cancel)
    {
        while(!cancel.IsCancellationRequested){
            await pending.WaitAsync(cancel).ConfigureAwait(false);
            if(!outbound.TryDequeue(out var item))continue;
            await ws.SendAsync(new ArraySegment<byte>(item.data),item.text?WebSocketMessageType.Text:WebSocketMessageType.Binary,true,cancel).ConfigureAwait(false);
        }
    }
    void Queue(byte[] bytes,bool text=false)
    {
        if(disposed||failed||Closing)return;
        if(outbound.Count>=96){Fail("link");return;}
        outbound.Enqueue(new Packet{data=bytes,text=text});
        pending.Release();
    }
    public void RequestRoom(Request req){Queue(Encoding.UTF8.GetBytes(JsonUtility.ToJson(req)),true);}
    public void Command(string op)=>RequestRoom(new Request{op=op});
    public void Leave(){
        if(Closing)return;
        if(LocalId<0||!Online){Left=true;return;}
        Command("leave");leaveAt=Now;Closing=true;
    }
    public void Send(byte[] raw)
    {
        if(!Started||Closing)return;
        var wrapped=MovementWire.Wrap(raw,++InputSequence);
        var b=new byte[wrapped.Length+1];b[0]=4;
        Buffer.BlockCopy(wrapped,0,b,1,wrapped.Length);Queue(b);
    }
    public void Speak(byte[] raw)
    {
        if(!Ready||Closing||outbound.Count>20&&raw.Length>3)return;
        var b=new byte[raw.Length+1];b[0]=5;Buffer.BlockCopy(raw,0,b,1,raw.Length);Queue(b);
    }
    public void Poll()
    {
        if(disposed||Left||Error!=null)return;
        uint now=Now;
        if(online&&(pingAt==0||now-pingAt>=800)&&!Closing){
            if(lastTraffic==0)lastTraffic=now;
            pingAt=now;var req=new byte[7];req[0]=10;
            Buffer.BlockCopy(BitConverter.GetBytes(now),0,req,1,4);
            var ms=Math.Min(5000,Ping);req[5]=(byte)ms;req[6]=(byte)(ms>>8);Queue(req);
        }
        try{
            int n=0;
            while(n++<384&&inbound.TryDequeue(out var pkt)){
                lastTraffic=pkt.at;
                if(pkt.text)Control(JsonUtility.FromJson<Reply>(Encoding.UTF8.GetString(pkt.data)));
                else PacketReceived(pkt.data,pkt.at);
                if(disposed||Left||Error!=null)return;
            }
        }catch(Exception e) when(e is IOException||e is FormatException||e is ArgumentException||e is InvalidDataException||e is IndexOutOfRangeException){
            Fail("version");
        }
        now=Now;
        if(Closing&&now-leaveAt>6500)Fail("leave");
        else if(failed||online&&lastTraffic!=0&&now-lastTraffic>14000)Fail("link");
    }
    void Control(Reply r)
    {
        switch(r.op){
            case "error":Fail(r.why);return;
            case "bye":Left=true;return;
            case "list":
                if(r.v!=Revision){Fail("version");return;}
                Free=r.free;Region=r.region;Rooms=r.rooms??Array.Empty<Listing>();
                Array.Sort(Rooms,(a,b)=>string.CompareOrdinal(a.Code,b.Code));
                DirectoryReady=true;return;
            case "party":
                if((uint)r.slot>=6||(uint)r.leader>=6||!Guid.TryParseExact(r.id,"N",out _)||Normalize(r.code)!=r.code||r.code.Length!=8)
                    throw new InvalidDataException();
                bool first=LocalId<0;
                LocalId=r.slot;Leader=r.leader;Public=r.open;Started=r.started;Ready=r.ready;
                Code=r.code;Id=r.id;Region=r.region;
                Changed?.Invoke();
                if(first&&image!=null)Received?.Invoke(0,image);
                return;
        }
    }
    void PacketReceived(byte[] b,uint received)
    {
        switch(b[0]){
            case 1:
                image=Unpack(image,b);
                Frame=BitConverter.ToUInt32(b,1);LastFrameBytes=b.Length;
                if(LocalId>=0)Received?.Invoke(0,image);return;
            case 2:if(b.Length>1)Received?.Invoke(0,b.AsSpan(1).ToArray());return;
            case 3:if(b.Length>2)Heard?.Invoke(b[2],b.AsSpan(1).ToArray());return;
            case 5:if(b.Length>11&&LocalId>=0)Archive?.Invoke(b);return;
            case 7:Finished?.Invoke();return;
            case 10:
                if(b.Length!=17)throw new InvalidDataException();
                int value=(int)Math.Min(received-BitConverter.ToUInt32(b,1),10000u);
                pings[head]=value;head=(head+1)%pings.Length;samples=Math.Min(samples+1,pings.Length);
                Array.Copy(pings,sorted,samples);Array.Sort(sorted,0,samples);Ping=sorted[samples/2];
                Jitter=sorted[samples*3/4]-sorted[samples/4];
                for(int i=0;i<6;i++)latency[i]=BitConverter.ToUInt16(b,5+i*2);
                return;
        }
    }
    public static byte[] Unpack(byte[] baseline,byte[] b)
    {
        if(b==null||b.Length<8||b[0]!=1)throw new InvalidDataException();
        int n=BitConverter.ToUInt16(b,5);
        if(n<64||n>16384)throw new InvalidDataException();
        if(b[7]==0){
            var bytes=new byte[n];
            using var f=new DeflateStream(new MemoryStream(b,8,b.Length-8,false),CompressionMode.Decompress);
            for(int i=0;i<n;){
                int k=f.Read(bytes,i,n-i);if(k<=0)throw new InvalidDataException();i+=k;
            }
            if(f.ReadByte()!=-1||bytes[0]!=1)throw new InvalidDataException();
            return bytes;
        }
        if(b[7]!=1||baseline?.Length!=n)throw new InvalidDataException();
        int end=0;
        for(int i=8;i<b.Length;){
            if(i+3>b.Length)throw new InvalidDataException();
            int j=BitConverter.ToUInt16(b,i),k=b[i+2];i+=3;
            if(k==0||j<end||i+k>b.Length||j+k>n)throw new InvalidDataException();
            Buffer.BlockCopy(b,i,baseline,j,k);end=j+k;i+=k;
        }
        if(baseline[0]!=1)throw new InvalidDataException();
        return baseline;
    }
    void Fail(string why){
        if(Error!=null)return;
        Reason=why;
        Error=why switch{
            "version"=>"Версии игры и сервера различаются. Обновите игру.",
            "missing"=>"Комната закрыта или код неверен. Проверьте код у друга.",
            "full"=>"Все шесть мест заняты. Выберите другую комнату.",
            "empty"=>"Сейчас нет открытых комнат со свободными местами.",
            "capacity"=>"Все комнаты заняты. Войдите по коду или подождите.",
            "duplicate"=>"Вы ещё в комнате. Дайте серверу несколько секунд.",
            "finished"=>"Этот рейс завершён. Начните новый рейс.",
            "rate"=>"Много попыток подряд. Повторите через минуту.",
            "save"=>"Сервер не смог открыть запись. Она осталась на этом ПК.",
            "ended"=>"Сервер остановил комнату. Проверьте раздел «Мои рейсы».",
            "leave"=>"Сервер не подтвердил выход. Осталась последняя автозапись.",
            "link"=>LocalId>=0?"Связь прервалась. Можно вернуться через «Мои рейсы».":"Сервер пока недоступен. Проверьте подключение и повторите.",
            _=>"Не удалось войти в комнату. Попробуйте ещё раз."
        };
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        // Never block a Unity frame on a TCP close or a WebSocket cancellation.
        _=Task.Run(()=>stop.Cancel());
        Received=Heard=null;Changed=Finished=null;Archive=null;
    }
}
