using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

// A randomly generated invitation is only shown to the person hosting the game.
// Neither the relay room identifier nor the FishNet login challenge contains it.
internal sealed class RoomEnvelope : IDisposable
{
    const int Nonce=24, Tag=16, Head=Nonce+Tag;
    const string Sodium="libsodium";
    [DllImport(Sodium,CallingConvention=CallingConvention.Cdecl)]static extern int sodium_init();
    [DllImport(Sodium,CallingConvention=CallingConvention.Cdecl)]static extern void randombytes_buf([Out]byte[] bytes,UIntPtr size);
    [DllImport(Sodium,CallingConvention=CallingConvention.Cdecl)]static extern int crypto_secretbox_easy([Out]byte[] cipher,byte[] plain,ulong count,byte[] nonce,byte[] key);
    [DllImport(Sodium,CallingConvention=CallingConvention.Cdecl)]static extern int crypto_secretbox_open_easy([Out]byte[] plain,byte[] cipher,ulong count,byte[] nonce,byte[] key);

    readonly byte[] key,nonce=new byte[Nonce];
    public readonly string Name;
    public readonly byte[] Route;
    public RoomEnvelope(string supplied=null){
        if(sodium_init()<0)throw new InvalidOperationException("Не удалось запустить сетевой модуль.");
        Name=supplied??Convert.ToBase64String(Random(16)).TrimEnd('=').Replace('+','-').Replace('/','_');
        using var sha=SHA256.Create();
        key=sha.ComputeHash(Encoding.ASCII.GetBytes("district17/game/"+Name));
        Route=sha.ComputeHash(Encoding.ASCII.GetBytes("district17/route/"+Name));
    }
    public static byte[] Random(int size){
        var result=new byte[size];randombytes_buf(result,(UIntPtr)size);return result;
    }
    public void Dispose(){
        Array.Clear(key,0,key.Length);Array.Clear(nonce,0,nonce.Length);
    }
    public byte[] Seal(byte[] input){
        randombytes_buf(nonce,(UIntPtr)Nonce);
        byte[] cipher=new byte[input.Length+Tag];
        if(crypto_secretbox_easy(cipher,input,(ulong)input.Length,nonce,key)!=0)throw new InvalidOperationException();
        byte[] packet=new byte[cipher.Length+Nonce];
        Buffer.BlockCopy(nonce,0,packet,0,Nonce);
        Buffer.BlockCopy(cipher,0,packet,Nonce,cipher.Length);
        return packet;
    }
    public byte[] Open(byte[] data,int max){
        if(data==null||data.Length<=Head||data.Length>max+Head)return null;
        var cipher=new byte[data.Length-Nonce];
        var plain=new byte[cipher.Length-Tag];
        Buffer.BlockCopy(data,0,nonce,0,Nonce);
        Buffer.BlockCopy(data,Nonce,cipher,0,cipher.Length);
        return crypto_secretbox_open_easy(plain,cipher,(ulong)cipher.Length,nonce,key)==0?plain:null;
    }

    // Snapshots are complete. A dropped or late datagram never invalidates its successor.
    public static byte[] Compress(uint seq,byte[] world){
        using var stream=new MemoryStream(768);
        using var writer=new BinaryWriter(stream,Encoding.UTF8,true);
        writer.Write(seq);writer.Write((ushort)world.Length);
        using(var deflate=new DeflateStream(stream,CompressionLevel.Fastest,true))deflate.Write(world,0,world.Length);
        return stream.ToArray();
    }
    public static bool Expand(byte[] data,ref uint last,out byte[] world){
        world=null;
        if(data==null||data.Length<9)return false;
        uint seq=BitConverter.ToUInt32(data,0);
        int count=BitConverter.ToUInt16(data,4);
        if(unchecked((int)(seq-last))<=0||count<100||count>8192)return false;
        try{
            using var stream=new MemoryStream(data,6,data.Length-6,false);
            using var deflate=new DeflateStream(stream,CompressionMode.Decompress);
            var decoded=new byte[count];
            int i=0;
            while(i<count){
                int received=deflate.Read(decoded,i,count-i);
                if(received<=0)return false;
                i+=received;
            }
            if(decoded[0]!=1||deflate.ReadByte()!=-1)return false;
            last=seq;world=decoded;return true;
        }catch(IOException){return false;}catch(InvalidDataException){return false;}
    }
}

public readonly struct CrewAddress
{
    public const ushort Direct=37117, Relay=37118;
    public readonly string host,code;
    public readonly ushort port;
    public const string OnlinePrefix="BR17-";
    public readonly bool viaRelay,online;
    CrewAddress(string hostname,ushort number,string token,bool relay,bool internet=false){
        host=hostname;port=number;code=token;viaRelay=relay;online=internet;
    }
    internal static CrewAddress Internet(string token=null)=>new("",0,token,false,true);
    static bool Token(string code){
        if(code.Length!=22)return false;
        foreach(char c in code)if(c!='_'&&c!='-'&&(c>127||!char.IsLetterOrDigit(c)))return false;
        return true;
    }
    public static bool Parse(string address,bool join,out CrewAddress result){
        result=default;
        if(string.IsNullOrWhiteSpace(address)||address.Length>210)return false;
        address=address.Trim();
        if(address.StartsWith(OnlinePrefix,StringComparison.OrdinalIgnoreCase)){
            var id=address.Substring(OnlinePrefix.Length);
            if(!join||!Token(id))return false;
            result=Internet(id);return true;
        }
        var pieces=address.Split('#');
        if(pieces.Length!=(join?2:1))return false;
        var who=pieces[0].Trim();
        bool relay=who.StartsWith("@",StringComparison.Ordinal);
        if(relay)who=who.Substring(1);
        string code=join?pieces[1].Trim():null;
        if(join&&!Token(code))return false;
        var segments=who.Split(':');
        ushort port=relay?Relay:Direct;
        if(segments.Length>2||segments.Length==2&&(!ushort.TryParse(segments[1],out port)||port==0))return false;
        var kind=Uri.CheckHostName(segments[0]);
        if(kind!=UriHostNameType.Dns&&kind!=UriHostNameType.IPv4)return false;
        result=new CrewAddress(segments[0],port,code,relay);return true;
    }
    // A direct server listens on all local interfaces. A second invitation
    // can therefore use a different local IPv4, retaining its original port and key.
    public static bool ForAdapter(string invitation,string ip,out string alternate){
        alternate=null;
        if(!Parse(invitation,true,out var entry)||entry.online||entry.viaRelay)return false;
        if(string.IsNullOrEmpty(ip)||Uri.CheckHostName(ip)!=UriHostNameType.IPv4||ip==entry.host)return false;
        alternate=new CrewAddress(ip,entry.port,entry.code,false).ToString();
        return true;
    }
    public override string ToString()=>online?OnlinePrefix+code:(viaRelay?"@":"")+host+":"+port+(code!=null?"#"+code:"");
}
