using System.Net;
using System.Buffers.Binary;
using System.Net.Sockets;

// Run on a machine that can receive UDP. Without an explicit --public flag
// the socket remains on 127.0.0.1. No logs contain packet bodies or room IDs.
int port=37118;
bool publish=false;
int maxRooms=32;
for(int i=0;i<args.Length;i++){
    if(args[i]=="--public"){publish=true;continue;}
    if(args[i]=="--port"&&++i<args.Length&&int.TryParse(args[i],out port)&&port is >=1024 and <=65535)continue;
    if(i<args.Length&&args[i]=="--rooms"&&++i<args.Length&&int.TryParse(args[i],out maxRooms)&&maxRooms is >=1 and <=256)continue;
    Console.Error.WriteLine("ResinRelay [--public] [--port 37118] [--rooms 32]");return 2;
}
var bind=new IPEndPoint(publish?IPAddress.Any:IPAddress.Loopback,port);
using var udp=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
try{udp.Bind(bind);}catch(SocketException ex){Console.Error.WriteLine(ex.SocketErrorCode);return 1;}
udp.ReceiveTimeout=450;
const int Head=26;
var rooms=new Dictionary<Guid,Lobby>();
var bytes=new byte[2048];
bool active=true;
Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;active=false;};
Console.WriteLine($"ResinRelay 0.4   UDP {bind}   max rooms {maxRooms}");
long next=0;
void Ticket(uint value)=>BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(22,4),value);
void Release(Guid route,Lobby room,int index){
    if(room.seats[index] is not { } member)return;
    room.seats[index]=null;
    bytes[0]=66;bytes[1]=82;bytes[2]=4;bytes[3]=17;
    route.TryWriteBytes(bytes.AsSpan(6,16));
    Ticket(member.ticket);Send(room.host.ep,6,(byte)index);
}
void Send(IPEndPoint? target,byte type,byte slot,int length=Head){
    if(target==null)return;
    bytes[4]=type;bytes[5]=slot;
    try{udp.SendTo(bytes,length,SocketFlags.None,target);}catch(SocketException){}
}
while(active){
    long now=Environment.TickCount64;
    if(now>=next){
        next=now+1000;
        foreach(var pair in rooms){
            var lobby=pair.Value;
            if(now-lobby.host.last>13700){rooms.Remove(pair.Key);continue;}
            for(int i=1;i<lobby.seats.Length;i++)
                if(lobby.seats[i] is { } member&&now-member.last>11800)Release(pair.Key,lobby,i);
        }
    }
    EndPoint peer=new IPEndPoint(IPAddress.Any,0);
    int n;
    try{n=udp.ReceiveFrom(bytes,ref peer);}catch(SocketException){continue;}
    if(n<Head||n>1680||bytes[0]!=66||bytes[1]!=82||bytes[2]!=4||bytes[3]!=17)continue;
    var ep=(IPEndPoint)peer;
    var route=new Guid(bytes.AsSpan(6,16));
    var op=bytes[4];byte seat=bytes[5];
    uint ticket=BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(22,4));
    if(op!=2&&n!=Head)continue;
    if(!rooms.TryGetValue(route,out Lobby? room)){
        if(op!=0){if(op==1)Send(ep,4,2);continue;}
        if(rooms.Count>=maxRooms){Send(ep,4,1);continue;}
        room=new Lobby(ep);rooms.Add(route,room);
    }
    bool host=room.host.ep.Equals(ep);
    int slot=host?0:Array.FindIndex(room.seats,1,s=>s?.ep.Equals(ep)==true);
    if(op==0){
        if(!host){Send(ep,4,1);continue;}
        room.host.last=now;Send(ep,3,0);continue;
    }
    if(op==1&&!host){
        if(slot>=0&&ticket!=0&&ticket!=room.seats[slot]!.ticket)continue;
        if(slot<0){
            if(ticket!=0){Send(ep,4,2);continue;}
            slot=Array.FindIndex(room.seats,1,x=>x==null);
            if(slot<0){Send(ep,4,3);continue;}
            room.seats[slot]=new Member(ep,false,++room.generation);
        }
        var member=room.seats[slot]!;
        member.last=now;Ticket(member.ticket);
        Send(ep,3,(byte)slot);continue;
    }
    if(slot<0||!host&&ticket!=room.seats[slot]!.ticket)continue;
    if(op==5){
        if(host){
            for(byte i=1;i<room.seats.Length;i++)Send(room.seats[i]?.ep,6,i);
            rooms.Remove(route);
        }else{
            Release(route,room,slot);
        }
        continue;
    }
    if(op!=2||n<=Head)continue;
    if(host){
        if(seat<=0||seat>=room.seats.Length||room.seats[seat] is not { } target)continue;
        if(ticket==target.ticket&&room.host.Allow(now,n))Send(target.ep,2,seat,n);
    }else if(room.seats[slot]!.Allow(now,n)){
        Send(room.host.ep,2,(byte)slot,n);
    }
}
return 0;

sealed class Lobby(IPEndPoint owner)
{
    internal uint generation;
    internal readonly Member host=new(owner,true,0);
    internal readonly Member?[] seats=new Member?[9];
}
sealed class Member(IPEndPoint address,bool host,uint id)
{
    internal readonly uint ticket=id;
    internal readonly IPEndPoint ep=address;
    internal long last=Environment.TickCount64;
    long window;
    int packets,bytes;
    internal bool Allow(long now,int count){
        if(now-window>=1000){window=now;packets=bytes=0;}
        packets++;bytes+=count;
        return packets<=(host?2750:300)&&bytes<=(host?1500000:180000);
    }
}
