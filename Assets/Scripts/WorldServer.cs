#if PINE_WORKER || UNITY_EDITOR
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Concurrent;
using UnityEngine;
using V=UnityEngine.Vector3;

// Single private connection from the simulation to the edge, never a public socket.
// No Unity calls in either I/O thread and no waiting for network I/O on a physics tick.
sealed class WorldPipe:IDisposable {
    readonly TcpClient socket=new TcpClient();
    readonly BlockingCollection<byte[]> output=new(384);
    readonly ConcurrentQueue<byte[]> input=new();
    readonly NetworkStream stream;
    public volatile bool Lost;
    public WorldPipe(){
        string target=Environment.GetEnvironmentVariable("PINE_PIPE");
        string ticket=Environment.GetEnvironmentVariable("PINE_TOKEN");
        if(ticket?.Length!=48||target==null||!target.StartsWith("127.0.0.1:",StringComparison.Ordinal))throw new IOException();
        socket.Connect(IPAddress.Loopback,int.Parse(target.Substring(10)));
        socket.NoDelay=true;
        stream=socket.GetStream();
        var key=Encoding.ASCII.GetBytes(ticket);stream.Write(key,0,key.Length);
        new Thread(Read){IsBackground=true,Name="World input"}.Start();
        new Thread(Write){IsBackground=true,Name="World output"}.Start();
    }
    void Read(){
        try{
            using var r=new BinaryReader(stream,Encoding.UTF8,true);
            while(!Lost){
                int size=r.ReadUInt16();
                if(size<2||size>24576||input.Count>1024)break;
                byte[] packet=r.ReadBytes(size);if(packet.Length!=size)break;
                input.Enqueue(packet);
            }
        }catch(Exception e) when(e is IOException||e is ObjectDisposedException){}
        finally{Lost=true;}
    }
    public bool Next(out byte[] packet)=>input.TryDequeue(out packet);
    void Write(){
        try{
            foreach(var bytes in output.GetConsumingEnumerable())stream.Write(bytes,0,bytes.Length);
        }catch(Exception e) when(e is IOException||e is ObjectDisposedException){}
        finally{Lost=true;}
    }
    public void Send(int kind,int mask,byte[] payload=null){
        if(Lost||mask==0)return;
        int n=(payload?.Length??0)+2;
        if(n>49152){Lost=true;return;}
        var bytes=new byte[n+2];bytes[0]=(byte)n;bytes[1]=(byte)(n>>8);bytes[2]=(byte)kind;bytes[3]=(byte)mask;
        if(n>2)Buffer.BlockCopy(payload,0,bytes,4,n-2);
        if(!output.TryAdd(bytes))Lost=true;
    }
    public void Dispose(){Lost=true;output.CompleteAdding();socket.Dispose();}
}

public sealed partial class Shift {
    WorldPipe workerPipe;
    ServerRadio broadcast;
    readonly Guid[] tickets=new Guid[N];
    readonly double[] lastInput=new double[N];
    double nextPicture,nextInfo,nextWrite,worldAt,infoAt,nextSet,nextLids,nextField,nextWoods;
    bool resuming,endedWorld,inWorld;
    int present,ticks,exiting;
    void OpenWorld(){
        try {
            Application.runInBackground=true;Application.targetFrameRate=30;
            QualitySettings.vSyncCount=0;Physics.simulationMode=SimulationMode.Script;
            workerPipe=new WorldPipe();
            var scene=Piece("Участок 17");
            field=new ResinField(scene);
            Structures.Camp(scene);ship=Structures.Airship(scene);
            for(int i=0;i<District.Sites.Length;i++){
                var district=Piece(District.Names[i],scene);district.position=District.Sites[i];Outposts.Build(i,district);
            }
            for(int i=0;i<lockerLids.Length;i++){
                var clearing=Piece("Стоянка",scene);clearing.position=District.Camps[i];lockerLids[i]=LostArt.Build(clearing,i);
            }
            BuildDetail(scene);MakePort(scene);
            for(int i=0;i<N;i++){
                bodies[i]=NewBody(i);
                for(int j=0;j<i;j++)Physics.IgnoreCollision(bodies[i],bodies[j],true);
            }
            game=new Contract(field,bodies){PersistentParty=true};
            broadcast=new ServerRadio(game,workerPipe);
            game.Shot=shot=>workerPipe.Send(3,present,shot.Pack());
            game.OnRenewed=()=>nextWrite=0;
            game.ForestSound=(cue,at)=>{
                if(!game.ForestEnabled)return;
                using var buffer=new MemoryStream(14);using var w=new BinaryWriter(buffer);
                w.Write((byte)8);w.Write((byte)cue);w.Write(at.x);w.Write(at.y);w.Write(at.z);
                workerPipe.Send(2,present,buffer.ToArray());
            };
            game.Signal=(id,message,clip)=>{
                if(present==0)return;
                using var buffer=new MemoryStream();using var w=new BinaryWriter(buffer);
                w.Write((byte)2);w.Write(message??"");w.Write(clip??"");
                workerPipe.Send(2,id<0?present:present&(1<<id),buffer.ToArray());
            };
            WorldGeometry();Physics.SyncTransforms();
            GC.Collect();infoAt=worldAt=Time.realtimeSinceStartupAsDouble;
            Debug.Log("PINE WORLD physics ready  "+field.nodes.Count+" nodes");
        }catch(Exception e){Debug.LogException(e);Application.Quit(11);}
    }
    void WorldGeometry(){
        UpdateDetail(false,0);Outposts.SyncCage(game);Outposts.SyncField(game);
        Active(ship,game.Airborne||game.Landed);
        ship.localPosition=V.up*game.Altitude;
        Active(holdDoor,game.Airborne);Active(shipRamp,!game.Airborne);
        Physics.SyncTransforms();
    }
    void SendSave(int who){
        if(!game.live||who==0||present==0||game.gathering&&game.LoadedCampaign)return;
        using var buffer=new MemoryStream(8192);using var w=new BinaryWriter(buffer);
        WriteStamp(w);
        w.Write(game.Journal(tickets));
        workerPipe.Send(5,who,buffer.ToArray());
    }
    void WriteStamp(BinaryWriter w){
        w.Write((byte)game.day);w.Write(game.cycle);w.Write((int)game.time);w.Write((byte)(game.gathering?0:game.Planning?1:game.Assessing?4:game.state==Contract.Result.Evacuation?3:2));
    }
    void UpdateRoom(){
        using var buffer=new MemoryStream(12);using var w=new BinaryWriter(buffer);
        WriteStamp(w);w.Write((byte)game.territory);w.Write((byte)game.weatherId);
        workerPipe.Send(6,63,buffer.ToArray());
    }
    void CommandWorld(byte[] msg,double now){
        int kind=msg[0],slot=msg[1];
        if(slot>=N)return;
        int flag=1<<slot;
        switch(kind){
        case 1:
            if(inWorld||msg.Length<7)throw new InvalidDataException();
            if((msg[2]&1)!=0){
                game.ReadJournal(msg.AsSpan(7).ToArray(),tickets);
                resuming=true;
            }else{
                game.gathering=true;game.OpenBridge(msg[3],BitConverter.ToUInt16(msg,4));game.instructions=(byte)(msg[6]&63);
            }
            // No invisible wildlife, traps, interactive panels or geometry
            // when an older captain opened the room without woodland support.
            game.fieldOps=(msg[2]&2)==0;
            inWorld=true;WorldGeometry();
            break;
        case 2:
            if(!inWorld||msg.Length<19||msg.Length>104)throw new InvalidDataException();
            string name=ResinNet.CleanName(Encoding.UTF8.GetString(msg,18,msg.Length-18));
            Guid key=new Guid(msg.AsSpan(2,16));
            if(resuming){
                // First returning player keeps their exact location. Park the others
                // until they actually rejoin so that votes and AI only see live players.
                for(int i=0;i<N;i++)if(game.crew[i]!=null&&(i!=slot||tickets[i]!=key))game.Depart(i,tickets[i]);
                resuming=false;
            }
            tickets[slot]=key;present|=flag;exiting&=~flag;lastInput[slot]=now;
            if(game.crew[slot]==null)game.Arrive(slot,name,key);else game.crew[slot].name=name;
            WorldGeometry();nextWoods=nextField=nextLids=nextSet=nextInfo=nextPicture=0;nextWrite=Math.Min(nextWrite,now+1);
            break;
        case 3:
            if((present&flag)==0)return;
            broadcast.Erase(slot);
            present&=~flag;exiting&=~flag;
            game.Depart(slot,tickets[slot]);nextInfo=nextPicture=0;nextWrite=Math.Min(nextWrite,now+.65);
            break;
        case 4:
            if(msg.Length!=MovementWire.Bytes+2||((present&~exiting)&flag)==0||game.gathering)return;
            lastInput[slot]=now;
            var input=msg.AsSpan(2).ToArray();game.ReadInput(slot,input);
            if(MovementWire.Event(input)){nextPicture=0;nextWrite=Math.Min(nextWrite,now+1.5);}
            break;
        case 5:
            if((present&flag)!=0)broadcast.Receive(slot,msg.AsSpan(2).ToArray(),(float)now);
            break;
        case 6:
            if((present&flag)!=0&&game.Captain==slot){
                if(game.LoadedCampaign&&game.Alive==0){game.Tell(slot,"Дождитесь выжившего напарника");return;}
                game.gathering=false;nextInfo=nextPicture=nextWrite=0;
            }
            break;
        case 7:
            if((present&flag)!=0){exiting|=flag;Halt(slot);SendSave(present);workerPipe.Send(9,flag);}
            break;
        case 8: game.Captain=slot;break;
        case 10: SendSave(flag);break;
        }
    }
    void Halt(int i){
        var p=game.crew[i];if(p==null)return;
        p.move=p.strafe=0;p.holding=p.scoped=p.sprint=p.aimHeld=false;
    }
    void WorldTick(){
        if(workerPipe==null||workerPipe.Lost){Application.Quit();return;}
        try{
            double now=Time.realtimeSinceStartupAsDouble;
            float dt=Mathf.Clamp((float)(now-worldAt),0,.22f);worldAt=now;
            for(int k=0;k<384&&workerPipe.Next(out var packet);k++)CommandWorld(packet,now);
            if(!inWorld)return;
            if(now>=nextInfo){UpdateRoom();nextInfo=now+1.5;}
            // Suspend completely when the last connection is being recovered.
            if((present&~exiting)==0)return;
            for(int i=0;i<N;i++)if(now-lastInput[i]>.4)Halt(i);
            if(game.live&&!game.gathering){
                int steps=Mathf.Clamp(Mathf.CeilToInt(dt/.046f),1,5);
                for(int i=0;i<steps;i++){
                    game.Step(dt/steps);
                    WorldGeometry();
                }
                broadcast.Tick((float)now);
            }
            if(now>=nextPicture||!game.live&&!endedWorld){
                workerPipe.Send(1,present,game.Snapshot());
                nextPicture=now+(game.gathering||!game.live?.45:.022);
            }
            // 0.10 safely ignores the new type 4 event, so old friends can
            // still join the same server and finish their existing campaign.
            var fm=game.fm;
            if(game.live&&(now>=nextSet||fm.dirty)){
                workerPipe.Send(2,present,fm.Frame());
                nextSet=now+(fm.Flying?.044:fm.power?.76:2);
            }
            if(game.live&&(game.lidsDirty||now>=nextLids)){
                workerPipe.Send(2,present,game.LidFrame());
                nextLids=now+1.5;
            }
            if(game.live&&game.fieldOps&&(game.fieldDirty||now>=nextField)){
                workerPipe.Send(2,present,game.FieldFrame());
                nextField=now+(game.FieldRunning?.125:2);
            }
            if(game.live&&game.ForestEnabled&&(now>=nextWoods||game.woodsDirty)){
                workerPipe.Send(2,present,game.ForestFrame());
                nextWoods=now+(game.gathering||game.Airborne?2:game.ForestMotion?.115:.65);
            }
            if(game.live&&now>=nextWrite){
                SendSave(present);
                nextWrite=now+(game.gathering?35:10);
            }
            if(!game.live&&!endedWorld){endedWorld=true;workerPipe.Send(7,present);}
            if(++ticks>0&&now-infoAt>=30){
                Debug.Log($"PINE WORLD   {ticks/(now-infoAt):0.0} Hz   memory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576} MiB");
                ticks=0;infoAt=now;
            }
        }catch(Exception e){
            Debug.LogException(e);
            workerPipe.Send(8,63);Application.Quit(12);
        }
    }
}
#endif
