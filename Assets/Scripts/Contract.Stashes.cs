using System;
using System.IO;

// A broken seal is not a collected item. Empty bits stay in the original
// campaign fields. This smaller optional record only stores lifted lids.
public sealed partial class Contract
{
    const int SealMagic=0x3144494c;
    ushort campLids;
    ulong trailLids;
    byte safeLids;
    internal bool lidsDirty=true;
    public bool EmergencyOpen(int i)=>Opened(i)||(campLids&(1<<i))!=0;
    public bool WreckOpen(int i)=>Searched(i)||(trailLids&(1UL<<i))!=0;
    public bool SafeOpen(int i)=>Emptied(i)||(safeLids&(1<<i))!=0;
    public static bool IsWreck(int i)=>Trails.Type(i) is 0 or 1 or 4 or 6;
    public bool IsChest(int task){
        if(task<FirstLocker)return false;
        if(task<FirstTrail)return true;
        if(task<FirstMachine)return IsWreck(task-FirstTrail);
        return task>=FirstMachine+15&&task<FirstMachine+21;
    }
    public bool ChestReady(int task){
        if(!IsChest(task))return false;
        if(task<FirstTrail)return EmergencyOpen(task-FirstLocker);
        if(task<FirstMachine)return WreckOpen(task-FirstTrail);
        return SafeOpen(task-FirstMachine-15);
    }
    public string ChestContents(int task){
        if(task<FirstTrail)return "Бинт, батарея, вспышка и патроны";
        if(task>=FirstMachine)return "Аптечка, боезапас, доска и деталь";
        return Trails.Type(task-FirstTrail) switch{
            0=>"Две детали для базы",6=>"Стерильный бинт",_=>"Пропуск в архив и патроны"
        };
    }
    bool RaiseLid(int id,int work){
        if(!IsChest(work))return false;
        if(ChestReady(work))return true;
        if(work<FirstTrail)campLids|=(ushort)(1<<(work-FirstLocker));
        else if(work<FirstMachine)trailLids|=1UL<<(work-FirstTrail);
        else safeLids|=(byte)(1<<(work-FirstMachine-15));
        lidsDirty=true;
        // A second worker still breaking the seal never gets an automatic
        // claim on the contents. Either worker can make the next decision.
        foreach(var worker in crew){
            if(worker==null||worker.task!=work)continue;
            worker.task=-1;worker.progress=0;worker.holding=false;
        }
        Tell(id,"","latch");
        return true;
    }
    void TakeContents(int id,Crew p,int work){
        if(work<FirstTrail){
            int index=work-FirstLocker;
            if(Opened(index))return;
            Salvage(id,p,index);
        }else FinishField(id,p,work);
        p.task=-1;p.holding=p.scoped=false;p.progress=0;
        PlayHands(p,Gesture.Search);
    }
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
    internal void PreviewChest(int group,int slot,int stage){
        ResetSeals();looted=0;scavenged=0;keyring=group==3?1<<slot:0;
        var work=(group==1?FirstLocker:group==2?FirstTrail:FirstMachine+15)+slot;
        if(stage>=1)RaiseLid(0,work);
        if(stage>=2){
            if(group==1)looted=(ushort)(1<<slot);
            else if(group==2)scavenged=1UL<<slot;
            else keyring|=1<<(slot+6);
        }
    }
#endif
    void ResetSeals(){campLids=0;trailLids=0;safeLids=0;lidsDirty=true;}
    void WriteSeals(BinaryWriter w){w.Write(campLids);w.Write(trailLids);w.Write(safeLids);}
    internal byte[] LidFrame(){
        using var buffer=new MemoryStream(12);using var w=new BinaryWriter(buffer);
        w.Write((byte)5);WriteSeals(w);lidsDirty=false;
        return buffer.ToArray();
    }
    internal void ReadSeals(BinaryReader r){
        ushort camps=r.ReadUInt16();ulong wrecks=r.ReadUInt64();byte safes=r.ReadByte();
        if(safes>63||Trails.Points.Length<64&&(wrecks>>Trails.Points.Length)!=0)throw new InvalidDataException("Пломбы");
        campLids=camps;trailLids=wrecks;safeLids=safes;
    }
}
