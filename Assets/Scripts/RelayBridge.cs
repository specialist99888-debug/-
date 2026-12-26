using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

// Optional gateway for groups where the host cannot accept inbound UDP. The game
// and gateway deal only in FishNet datagrams. The gateway never gets a room key.
public sealed partial class FishSession
{
    const int Head=26;
    // A seat on the relay can be reused before FishNet times out the previous peer.
    // Bind each such lifetime to one authenticated connection via the login ticket.
    readonly uint[] admissions=new uint[Seats],links=new uint[9],retired=new uint[9];
    bool RelayAdmission(uint ticket){
        if(!ThroughRelay)return ticket==0;
        return ticket!=0&&Array.IndexOf(links,ticket)>0&&Array.IndexOf(admissions,ticket)<0;
    }
    void Retire(int slot,uint ticket){
        if(ticket==0||links[slot]!=ticket)return;
        links[slot]=0;retired[slot]=ticket;
        hostPipes[slot]?.Dispose();hostPipes[slot]=null;
        int i=Array.IndexOf(admissions,ticket);
        if(i>0&&peers[i]!=null)peers[i].Disconnect(true);
    }
    Socket relay,guestPipe;
    readonly Socket[] hostPipes=new Socket[9];
    readonly byte[] upstream=new byte[2048],downstream=new byte[2048];
    EndPoint guest;
    IPEndPoint authority;
    Task<IPAddress[]> resolving;
    float nextJoin,ackAt;
    int relayPort;
    bool accepted;
    public bool ThroughRelay=>relay!=null;
    public bool RelayReady=>!Opening&&(relay==null||accepted);
    static Socket Pipe(){
        var s=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
        s.Bind(new IPEndPoint(IPAddress.Loopback,0));s.Blocking=false;return s;
    }
    bool Bridge(bool host,CrewAddress entry,byte[] route,ref string dest,ref ushort port){
        if(UnityEngine.Application.isBatchMode&&entry.host!="127.0.0.1"){
            Fail("Проверка разрешена только на локальном адресе.");return false;
        }
        upstream[0]=(byte)'B';upstream[1]=(byte)'R';upstream[2]=4;upstream[3]=17;
        Buffer.BlockCopy(route,0,upstream,6,16);
        relay=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
        relay.Blocking=false;relayPort=entry.port;ackAt=Now;
        resolving=Dns.GetHostAddressesAsync(entry.host);
        dest="127.0.0.1";
        if(host){
            using var s=Pipe();
            port=(ushort)((IPEndPoint)s.LocalEndPoint).Port;
            authority=new IPEndPoint(IPAddress.Loopback,port);
        }else{
            guestPipe=Pipe();port=(ushort)((IPEndPoint)guestPipe.LocalEndPoint).Port;
        }
        return true;
    }
    void ToGateway(byte type,int seat,int length=0){
        upstream[4]=type;upstream[5]=(byte)seat;
        uint ticket=IsHost?links[seat]:gate.ticket;
        upstream[22]=(byte)ticket;upstream[23]=(byte)(ticket>>8);
        upstream[24]=(byte)(ticket>>16);upstream[25]=(byte)(ticket>>24);
        relay.Send(upstream,Head+length,SocketFlags.None);
    }
    void PollBridge(){
        if(relay==null||Error!=null)return;
        if(Now-ackAt>15){Fail("Ретранслятор не отвечает.");return;}
        try{
            if(resolving!=null){
                if(!resolving.IsCompleted)return;
                if(resolving.IsFaulted||resolving.IsCanceled){Fail("Адрес ретранслятора не найден.");return;}
                var ip=Array.Find(resolving.Result,a=>a.AddressFamily==AddressFamily.InterNetwork);
                if(ip==null){Fail("Для ретранслятора нужен IPv4.");return;}
                resolving=null;
                relay.Connect(ip,relayPort);
            }
            if(Now>=nextJoin){ToGateway(IsHost?(byte)0:(byte)1,0);nextJoin=Now+(accepted?2:.49f);}
            for(int j=0;j<240&&relay.Poll(0,SelectMode.SelectRead);j++){
                int length=relay.Receive(downstream);
                if(length<Head||downstream[0]!=66||downstream[1]!=82||downstream[2]!=4||downstream[3]!=17)continue;
                int seat=downstream[5];bool matches=true;
                for(int k=6;k<22;k++)if(downstream[k]!=upstream[k]){matches=false;break;}
                if(!matches)continue;
                uint ticket=BitConverter.ToUInt32(downstream,22);
                switch(downstream[4]){
                    case 3:
                        if(!IsHost){
                            if(ticket==0)continue;
                            if(accepted&&ticket!=gate.ticket){Fail("Место на сервере изменилось. Войдите заново.");return;}
                            gate.ticket=ticket;
                        }
                        accepted=true;ackAt=Now;break;
                    case 4:Fail(seat==3?"Нет свободных мест.":seat==2?"Комната не найдена. Проверьте приглашение.":"Ретранслятор занят.");return;
                    case 6:
                        if(IsHost&&seat>0&&seat<hostPipes.Length)Retire(seat,ticket);
                        else if(!IsHost)Fail("Комната закрыта ведущим.");
                        break;
                    case 2:
                        if(!accepted||length<=Head||seat<=0||seat>=hostPipes.Length)continue;
                        if(IsHost){
                            if(ticket==0||ticket<=retired[seat]||ticket<links[seat])continue;
                            if(ticket!=links[seat]){
                                Retire(seat,links[seat]);
                                links[seat]=ticket;
                            }
                            if(hostPipes[seat]==null){
                                var s=Pipe();s.Connect(authority);hostPipes[seat]=s;
                            }
                            hostPipes[seat].Send(downstream,Head,length-Head,SocketFlags.None);
                        }else if(ticket==gate.ticket&&guest!=null)guestPipe.SendTo(downstream,Head,length-Head,SocketFlags.None,guest);
                        break;
                }
            }
            if(IsHost){
                for(int slot=1;slot<hostPipes.Length;slot++){
                    var pipe=hostPipes[slot];if(pipe==null)continue;
                    for(int i=0;i<64&&pipe.Poll(0,SelectMode.SelectRead);i++){
                        int size=pipe.Receive(upstream,Head,upstream.Length-Head,SocketFlags.None);
                        ToGateway(2,slot,size);
                    }
                }
            }else{
                for(int i=0;i<90&&guestPipe.Poll(0,SelectMode.SelectRead);i++){
                    EndPoint sender=new IPEndPoint(IPAddress.Loopback,0);
                    int size=guestPipe.ReceiveFrom(upstream,Head,upstream.Length-Head,SocketFlags.None,ref sender);
                    guest??=sender;
                    if(accepted&&guest.Equals(sender))ToGateway(2,0,size);
                }
            }
        }catch(SocketException ex){
            if(ex.SocketErrorCode!=SocketError.WouldBlock&&ex.SocketErrorCode!=SocketError.ConnectionReset)
                Fail("Связь с ретранслятором прервана.");
        }
    }
    void CloseBridge(){
        if(relay==null)return;
        if(accepted)try{ToGateway(5,0);}catch(SocketException){}
        guestPipe?.Dispose();
        foreach(var link in hostPipes)link?.Dispose();
        relay.Dispose();relay=null;
    }
}
