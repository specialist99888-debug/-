using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

// One physical short-range speaker in the world. The radio programmes are local
// recordings. Only the authoritative playhead and the mechanical state travel.
public sealed class SeverFM
{
    public const int Low=880,High=1080,North=884,Grove=1027;
    public const float Radius=.114f;
    public static V Shelf=>new(Contract.Bench.x+1.884f,1.463f+Radius,Contract.Bench.z+.07f);
    public enum Position:byte { Shelf,Hands,Flight,Rest,Float }
    public Position pose;
    public int owner=-1,offer=-1,level=2,dial=North;
    public bool power,started;
    public V point=Shelf,velocity,normal=V.up;
    public float yaw,offerTime;
    public uint serial;
    public double air;
    internal float cooldown,bounce,notice,interest,immunity;
    internal bool dirty=true;
    public bool Flying=>pose==Position.Flight;
    public bool Held(int i)=>i>=0&&owner==i;
    public int Frequency=>Math.Abs(dial-North)<=Math.Abs(dial-Grove)?North:Grove;
    public int TuningError=>Math.Abs(dial-Frequency);
    public float RadiusOfSound=>power?(level==3?43:level==2?26:11):0;
    public float Signal=>!power?0:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,5.1f,TuningError));
    public string FrequencyLabel=>(dial/10)+","+(dial%10);
    public string Station=>!power?"ВЫКЛ":TuningError>4?"ПОИСК":Frequency==North?"СЕВЕР FM":"ХВОЯ";
    public readonly struct Track {
        public readonly string id,title;
        public readonly int ms;
        public Track(string id,string title,int length){this.id=id;this.title=title;ms=length;}
    }
    static readonly Track ident=new("north","Север FM",5200);
    public static readonly Track[] Songs={
        ident,new("swing","Сосновый свинг",193320),new("tea","Перерыв на чай",202400),
        ident,new("quota","Квоту закроем!",185920),new("home","Дирижабль домой",233040)
    };
    public static readonly Track[] Pines={
        new("lanterns","Lanterns at Dusk",272600),new("river","The Quiet River",278520),
        new("campfire","Campfire Stories",235760),new("above","Above the Pine",238400),
        new("way","The Way Home",259600)
    };
    // Each frequency runs continuously, even with the set switched off.
    // Avoid accumulating a float error after a long series of contracts.
    public Track Programme(out float seconds){
        var tracks=Frequency==North?Songs:Pines;
        int length=0;foreach(var song in tracks)length+=song.ms;
        double ms=air*1000%length;
        foreach(var song in tracks){
            if(ms<song.ms){seconds=(float)(ms*.001);return song;}
            ms-=song.ms;
        }
        seconds=0;return tracks[0];
    }
    public void Tune(int step){
        int next=dial+step;
        // Stepped detents near each carrier, faster travel in empty spectrum.
        if(Math.Abs(next-North)>6&&Math.Abs(next-Grove)>6)
            next+=step*6;
        dial=Math.Clamp(next,Low,High);
    }
    public void Changed(){
        dirty=true;serial++;
    }
    internal void Dock(){
        power=false;pose=Position.Shelf;point=Shelf;normal=V.up;velocity=V.zero;
        yaw=0;owner=offer=-1;offerTime=interest=bounce=0;Changed();
    }
    internal void Write(BinaryWriter w){
        w.Write((byte)1);w.Write((byte)pose);w.Write((sbyte)owner);w.Write((sbyte)offer);
        w.Write((byte)level);w.Write((ushort)dial);w.Write(power);w.Write(started);
        w.Write(serial);w.Write(air);w.Write(yaw);w.Write(offerTime);
        void Point(V p){w.Write(p.x);w.Write(p.y);w.Write(p.z);}
        Point(point);Point(velocity);Point(normal);
    }
    internal void Read(BinaryReader r){
        if(r.ReadByte()!=1)throw new InvalidDataException("Receiver version");
        pose=(Position)r.ReadByte();owner=r.ReadSByte();offer=r.ReadSByte();
        level=r.ReadByte();dial=r.ReadUInt16();power=r.ReadBoolean();started=r.ReadBoolean();
        serial=r.ReadUInt32();air=r.ReadDouble();yaw=r.ReadSingle();offerTime=r.ReadSingle();
        V Point()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        point=Point();velocity=Point();normal=Point();
        if(pose>Position.Float||owner< -1||owner>=Contract.Limit||offer< -1||offer>=Contract.Limit||
           (owner>=0)!=(pose==Position.Hands)||offer>=0&&(owner<0||owner==offer)||
           level<1||level>3||dial<Low||dial>High||power&&!started||
           !(air>=0&&air<1e10&&float.IsFinite(yaw)&&offerTime>=0&&offerTime<=5&&
           point.sqrMagnitude<4000000&&velocity.sqrMagnitude<2000&&normal.sqrMagnitude>.8f&&normal.sqrMagnitude<1.2f))
            throw new InvalidDataException("Receiver state");
    }
    internal byte[] Frame(){
        using var buffer=new MemoryStream(80);using var w=new BinaryWriter(buffer);
        w.Write((byte)4);Write(w);dirty=false;return buffer.ToArray();
    }
}
