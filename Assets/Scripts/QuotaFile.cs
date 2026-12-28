using System;
using System.IO;
using UnityEngine;

// A receipt represents the safe dawn between two quotas. It deliberately
// contains no network session, voice data, enemies, transforms or input.
public sealed partial class Contract
{
    internal const int ReceiptVersion=0x50503101;
    public Action OnRenewed;
    Crew[] lockers;
    Crew TakeKit(int id,string name){
        if(lockers!=null){
            for(int i=id==0?0:1;i<(id==0?1:Limit);i++){
                var kit=lockers[i];
                if(kit==null||id!=0&&!string.Equals(name,kit.name,StringComparison.OrdinalIgnoreCase))continue;
                lockers[i]=null;
                kit.p=Spawn(id);kit.name=name;
                return kit;
            }
        }
        return new Crew{name=name,p=Spawn(id)};
    }
    static void WriteKit(BinaryWriter w,Crew p){
        w.Write(p!=null);if(p==null)return;
        w.Write(p.name);w.Write(p.pack);w.Write(p.insured);w.Write(p.shellGun);w.Write(p.longGun);
        w.Write(p.tool);w.Write(p.weapon);w.Write(p.tube);w.Write(p.mag);
        w.Write(p.ammo);w.Write(p.rounds);w.Write(p.flashes);WriteEquipment(w,p);
        w.Write(p.load);w.Write(p.haul);w.Write(p.premiumWood);w.Write(p.tar);w.Write(p.oddments);
    }
    static int Number(BinaryReader r,int limit=10000000){
        int n=r.ReadInt32();
        if(n<0||n>limit)throw new InvalidDataException("Число в ведомости");
        return n;
    }
    static Crew ReadKit(BinaryReader r){
        if(!r.ReadBoolean())return null;
        var p=new Crew{name=ResinNet.CleanName(r.ReadString()),pack=r.ReadBoolean(),insured=r.ReadBoolean(),
            shellGun=r.ReadBoolean(),longGun=r.ReadBoolean(),tool=Number(r,ToolCount-1),weapon=Number(r,3),
            tube=Number(r,6),mag=Number(r,5),ammo=Number(r),rounds=Number(r),flashes=Number(r),pitch=-3};
        ReadEquipment(r,p);
        if(r.Read(p.load,0,p.load.Length)!=p.load.Length)throw new EndOfStreamException();
        p.haul=Number(r,100000);p.timber=p.load[0];p.premiumWood=Number(r,p.timber);p.tar=Number(r,p.Capacity);
        p.oddments=Number(r,p.Capacity);p.cargo=p.oddments;
        foreach(byte count in p.load)p.cargo+=count;
        if(p.cargo>p.Capacity||p.tar>p.cargo||p.device)throw new InvalidDataException("Содержимое рюкзака");
        return p;
    }
    public byte[] Receipt(){
        if(cycle<2||day!=1||time!=0||state!=Result.Live||crew[0]==null||paid!=0)
            throw new InvalidOperationException("Сохранение только при смене квоты");
        using var buffer=new MemoryStream(1024);
        using var w=new BinaryWriter(buffer);
        w.Write(ReceiptVersion);w.Write(cycle);w.Write(seal);w.Write(previousKills);w.Write(orders);
        w.Write(cash);w.Write(receipts);w.Write(fuel);w.Write(flood);w.Write(boosted);w.Write(charging);
        w.Write(boards);w.Write(steel);w.Write(meds);w.Write(broken);w.Write(cell);w.Write(rig);w.Write(backup);
        for(int i=0;i<4;i++){w.Write(gates[i]);w.Write(open[i]);w.Write(traps[i]);w.Write(ruin[i]);}
        foreach(var p in crew)WriteKit(w,p);
        w.Write(ReceiptVersion);
        return buffer.ToArray();
    }
    // Call only on a fresh world. Failed reads discard the entire world
    // before Add is permitted to move any CharacterController.
    public void ReadReceipt(byte[] bytes){
        if(crew[0]!=null||cycle!=1)throw new InvalidOperationException("Смена уже идёт");
        using var r=new BinaryReader(new MemoryStream(bytes,false));
        if(r.ReadInt32()!=ReceiptVersion)throw new InvalidDataException("Другая версия ведомости");
        cycle=Number(r,FinalTier);seal=Number(r,255);previousKills=Number(r);orders=Number(r,FinalTier*DaysPerQuota);
        cash=Number(r,1500000000);receipts=Number(r,cash);fuel=r.ReadSingle();
        flood=r.ReadBoolean();boosted=r.ReadBoolean();charging=r.ReadBoolean();
        boards=Number(r);steel=Number(r);meds=Number(r);broken=r.ReadBoolean();cell=r.ReadBoolean();rig=r.ReadBoolean();backup=r.ReadSingle();
        if(cycle<2||!(fuel>=0&&fuel<=100&&backup>=0&&backup<=600))throw new InvalidDataException("Запасы");
        for(int i=0;i<4;i++){
            gates[i]=r.ReadByte();open[i]=r.ReadBoolean();traps[i]=r.ReadBoolean();ruin[i]=r.ReadBoolean();
            if(gates[i]>3)throw new InvalidDataException("Ворота");
        }
        lockers=new Crew[Limit];
        for(int i=0;i<Limit;i++)lockers[i]=ReadKit(r);
        if(lockers[0]==null||r.ReadInt32()!=ReceiptVersion||r.BaseStream.Position!=bytes.Length)
            throw new InvalidDataException("Ведомость не читается");
        target=Quota(cycle);ResetSignals();
        bulletin="Продолжение   /   Квота "+cycle+"    Смена "+ShiftNumber;news=5;
    }
}

// One slot for single player and one for the host. A failed write never
// truncates the previous receipt. A completed run retires only its own slot.
public sealed class QuotaFile
{
    readonly string file;
    public int Tier {get;private set;}
    byte[] receipt;
    public QuotaFile(string directory,bool online){
        file=Path.Combine(directory,online?"PineCrew.dat":"PineSolo.dat");
        try{
            if(!File.Exists(file))return;
            receipt=Read();
            Tier=BitConverter.ToInt32(receipt,4);
            if(BitConverter.ToInt32(receipt,0)!=Contract.ReceiptVersion||BitConverter.ToInt32(receipt,receipt.Length-4)!=Contract.ReceiptVersion||Tier<2||Tier>Contract.FinalTier)throw new InvalidDataException();
        }catch(Exception){Tier=0;receipt=null;}
    }
    byte[] Read(){
        using var stream=File.OpenRead(file);
        if(stream.Length<12||stream.Length>4096)throw new InvalidDataException();
        using var r=new BinaryReader(stream);
        return r.ReadBytes((int)stream.Length);
    }
    public void Restore(Contract game){
        if(receipt==null)throw new InvalidDataException();
        game.ReadReceipt(receipt);
    }
    public void Store(Contract game){
        var bytes=game.Receipt();
        string stage=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var output=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                output.Write(bytes,0,bytes.Length);output.Flush(true);
            }
            if(File.Exists(file))File.Replace(stage,file,null);
            else File.Move(stage,file);
        }finally{if(File.Exists(stage))File.Delete(stage);}
        Tier=game.cycle;receipt=bytes;
    }
    public void Finish(){
        if(receipt==null)return;
        if(File.Exists(file)&&Read().AsSpan().SequenceEqual(receipt)){
            string closed=file+".closed";
            if(File.Exists(closed))File.Replace(file,closed,null);else File.Move(file,closed);
        }
        Tier=0;receipt=null;
    }
}

public sealed partial class Shift
{
    QuotaFile soloSlot,crewSlot,activeSlot;
    bool resumeCrew;
    void OpenSlots(){
        if(Application.isBatchMode)return;
        ReadRouteBook();
        soloSlot=new QuotaFile(Application.persistentDataPath,false);
        crewSlot=new QuotaFile(Application.persistentDataPath,true);
    }
    void SaveQuota(){
        var slot=net==null?soloSlot:crewSlot;
        if(slot==null||client)return;
        try{
            slot.Store(game);activeSlot=slot;
            game.bulletin+="    /    Сохранено";
        }catch(Exception){
            game.bulletin="Не удалось сохранить квоту на этом ПК";
        }
    }
    void FinishQuota(){
        if(activeSlot==null||client||game.live)return;
        try{activeSlot.Finish();}
        catch(Exception){Debug.LogWarning("Не удалось закрыть ведомость квоты");}
        activeSlot=null;
    }
}
