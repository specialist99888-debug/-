using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

// One replaceable file per run, with a second copy of the preceding revision.
// Server journals are opaque. The local checksum is only for torn-write recovery.
public sealed class FlightBook
{
    const int Format=0x46500C01;
    public sealed class Record
    {
        public readonly string id,code,pass,name;
        public readonly byte[] body;
        public readonly long utc;
        public readonly int day,tier,seconds,phase;
        public readonly bool ended;
        public bool Online=>code.Length>0;
        public DateTime Date=>new DateTime(utc,DateTimeKind.Utc).ToLocalTime();
        public Record(string id,string code,string pass,string name,int day,int tier,int seconds,int phase,byte[] body,bool ended=false,long stamp=0)
        {
            this.id=id;this.code=code??"";this.pass=pass??"";this.name=ResinNet.CleanName(name);
            this.day=day;this.tier=tier;this.seconds=seconds;this.phase=phase;
            this.body=body;this.ended=ended;utc=stamp>0?stamp:DateTime.UtcNow.Ticks;
        }
        public Record Closed()=>new(id,code,pass,name,day,tier,seconds,phase,Array.Empty<byte>(),true);
    }
    readonly List<Record> entries=new();
    readonly string folder;
    Task writing=Task.CompletedTask;
    volatile bool fault;
    public bool Fault=>fault;
    public bool Writing=>!writing.IsCompleted;
    public int Recovered{get;private set;}
    public int Unreadable{get;private set;}
    public IReadOnlyList<Record> Entries=>entries;
    public Record LatestSolo=>entries.Find(r=>!r.Online&&!r.ended);
    public Record ByCode(string code)=>entries.Find(r=>r.Online&&!r.ended&&r.code==code);
    public Record Find(string id)=>entries.Find(r=>r.id==id);
    public FlightBook(string root){
        folder=Path.Combine(root,"Flights");
        try{
            if(!Directory.Exists(folder))return;
            var ids=new HashSet<string>();
            foreach(var path in Directory.EnumerateFiles(folder,"*.pine*")){
                string id=Path.GetFileName(path).Split('.')[0];
                if(!Guid.TryParseExact(id,"N",out _)||!ids.Add(id))continue;
                string file=Path.Combine(folder,id+".pine");
                var record=Read(file,id);
                if(record==null){
                    record=Read(file+".bak",id)??Read(file+".tmp",id);
                    if(record!=null)Recovered++;
                }
                if(record!=null)entries.Add(record);else Unreadable++;
            }
            entries.Sort((a,b)=>b.utc.CompareTo(a.utc));
        }catch(Exception){fault=true;}
    }
    static bool Valid(Record r)=>
        r!=null&&Guid.TryParseExact(r.id,"N",out _)&&r.utc>0&&r.utc<=DateTime.MaxValue.Ticks&&r.body!=null&&
        (r.Online?Guid.TryParseExact(r.pass,"N",out _)&&NorthSession.Normalize(r.code)==r.code:r.pass.Length==0)&&
        (r.ended?r.body.Length==0:r.body.Length>0&&r.body.Length<=32768)&&
        r.tier>=1&&r.tier<=Contract.FinalTier&&r.day>=1&&r.day<=3&&r.seconds>=0&&r.phase>=0&&r.phase<=4;
    static Record Read(string file,string id){
        try{
            if(!File.Exists(file))return null;
            using var f=File.OpenRead(file);
            if(f.Length<60||f.Length>35000)return null;
            using var reader=new BinaryReader(f);
            var contents=reader.ReadBytes((int)f.Length-32);
            using var hash=SHA256.Create();
            if(!hash.ComputeHash(contents).AsSpan().SequenceEqual(reader.ReadBytes(32)))return null;
            using var r=new BinaryReader(new MemoryStream(contents,false));
            if(r.ReadInt32()!=Format||r.ReadString()!=id)return null;
            string code=r.ReadString(),pass=r.ReadString(),name=r.ReadString();
            long utc=r.ReadInt64();int day=r.ReadByte(),tier=r.ReadInt32(),time=r.ReadInt32(),phase=r.ReadByte();
            bool ended=r.ReadBoolean();int n=r.ReadInt32();
            if(n!=contents.Length-r.BaseStream.Position||n<0||utc<=0)return null;
            var item=new Record(id,code,pass,name,day,tier,time,phase,r.ReadBytes(n),ended,utc);
            return Valid(item)?item:null;
        }catch(Exception){return null;}
    }
    public void Store(Record item){
        if(!Valid(item)){fault=true;return;}
        entries.RemoveAll(r=>r.id==item.id);
        entries.Insert(0,item);
        writing=writing.ContinueWith(_=>Write(item),TaskScheduler.Default);
    }
    void Write(Record item){
        string file=Path.Combine(folder,item.id+".pine"),temp=file+".tmp";
        try{
            Directory.CreateDirectory(folder);
            using var buffer=new MemoryStream();
            using var w=new BinaryWriter(buffer,Encoding.UTF8,true);
            w.Write(Format);w.Write(item.id);w.Write(item.code);w.Write(item.pass);w.Write(item.name);
            w.Write(item.utc);w.Write((byte)item.day);w.Write(item.tier);w.Write(item.seconds);w.Write((byte)item.phase);
            w.Write(item.ended);w.Write(item.body.Length);w.Write(item.body);w.Flush();
            using var hash=SHA256.Create();
            byte[] sum=hash.ComputeHash(buffer.GetBuffer(),0,(int)buffer.Length);
            using(var output=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){
                buffer.WriteTo(output);output.Write(sum,0,sum.Length);
                output.Flush(true);
            }
            if(File.Exists(file)){
                // Keep a known good backup even when recovering a damaged primary.
                string backup=Read(file,item.id)!=null?file+".bak":null;
                File.Replace(temp,file,backup);
            }else File.Move(temp,file);
            fault=false;
        }catch(Exception){fault=true;}
    }
    public void Close(string id){
        var r=Find(id);if(r!=null&&!r.ended)Store(r.Closed());
    }
    public bool Flush(int milliseconds=2500)=>writing.Wait(milliseconds)&&!fault;
}
