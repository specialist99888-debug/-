using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Clients submit intent only. Collision, loot, AI and money live on the server.
    public void InputFor(int id,float x,float z,float yaw,float pitch,bool run,int select,ActionId op,bool held=false,bool aim=false)
    {
        var p=crew[id];
        if(p==null||gathering||!live)return;
        if(p.Dead){p.yaw=yaw;p.pitch=pitch;GroundInput(id,p,op,held);return;}
        if(p.panel!=PanelKind.None){
            if(op!=ActionId.None)Do(id,op);
            return;
        }
        p.strafe=x;p.move=z;p.yaw=yaw;p.pitch=pitch;p.sprint=run;
        if(Tunes(id)&&select>=0&&CanUse(p,select))ReleaseSet(id,false);
        if(!p.Dressing&&!Carrying(id)&&!Airborne&&CanUse(p,select)&&select!=p.tool){p.actionTime=0;p.tool=select;p.stroke=SwingKind.Rest;p.device=false;p.reload=0;p.cycling=false;p.task=-1;p.progress=0;}
        p.holding=held&&!Tunes(id);
        AimFor(id,p,aim&&!Tunes(id));
        if(op!=ActionId.None)Do(id,op);
    }
    void AimFor(int id,Crew p,bool aim){
        if(p.panel!=PanelKind.None){p.aimHeld=p.scoped=false;return;}
        p.aimHeld=aim;
        p.scoped=aim&&!p.Dead&&!OnDeck(p)&&p.tool==3&&p.reload<=0&&p.actionTime<=0&&p.task<0&&!Carrying(id);
    }
    public static byte[] Command(float x,float z,float yaw,float pitch,bool run,int select,ActionId op,bool held=false,bool aim=false)
    {
        using var buffer=new MemoryStream(11);
        using var w=new BinaryWriter(buffer);
        w.Write((sbyte)x);w.Write((sbyte)z);w.Write((short)(Mathf.Repeat(yaw+180,360)*100-18000));w.Write((short)(pitch*100));
        w.Write(run);w.Write((sbyte)select);w.Write((byte)op);w.Write(held);w.Write(aim);
        return buffer.ToArray();
    }
    public void ReadInput(int id,byte[] data)
    {
        if(id<0||id>=Limit||crew[id]==null||data==null||data.Length!=11&&data.Length!=MovementWire.Bytes)return;
        using var r=new BinaryReader(new MemoryStream(data));
        float x=r.ReadSByte(),z=r.ReadSByte(),yaw=r.ReadInt16()*.01f,pitch=r.ReadInt16()*.01f;
        bool run=r.ReadBoolean();int select=r.ReadSByte();var op=(ActionId)r.ReadByte();
        if(Math.Abs(pitch)>88||Math.Abs(x)>1||Math.Abs(z)>1||select< -1||select>=ToolCount||op>ActionId.RecordTape)return;
        bool held=r.ReadBoolean(),aim=r.ReadBoolean();
        var p=crew[id];
        if(data.Length==MovementWire.Bytes){
            uint seq=MovementWire.Sequence(data);
            bool fresh=MovementWire.Later(seq,p.acceptedInput),action=MovementWire.Event(data);
            if(action){
                if(!MovementWire.Later(seq,p.acceptedEvent))return;
                p.acceptedEvent=seq;
            }
            if(!fresh){
                if(!action)return;
                // The reliable click can arrive after a later movement packet.
                // Aim the action at the original target without rewinding the walker.
                float oldYaw=p.yaw,oldPitch=p.pitch;bool oldAim=p.aimHeld;
                InputFor(id,p.strafe,p.move,yaw,pitch,p.sprint,select,op,p.holding,aim);
                p.yaw=oldYaw;p.pitch=oldPitch;AimFor(id,p,oldAim);
                return;
            }
            p.acceptedInput=seq;
        }
        InputFor(id,x,z,yaw,pitch,run,select,op,held,aim);
    }
    static void Write(BinaryWriter w,V p){w.Write(p.x);w.Write(p.y);w.Write(p.z);}
    static V Read(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    public byte[] Snapshot()
    {
        using var buffer=new MemoryStream(1100);
        using var w=new BinaryWriter(buffer);
        w.Write((byte)1);w.Write(gathering);w.Write((byte)state);w.Write(time);w.Write(day);w.Write(cash);w.Write(paid);w.Write(target);w.Write(kills);
        w.Write(flood);w.Write(charging);w.Write(boosted);w.Write(fuel);w.Write(bossHP);w.Write(bossMax);
        w.Write(stun);w.Write(windup);w.Write(scorch);Write(w,bear);Write(w,face);w.Write(prey);
        w.Write(bulletin);w.Write(news);w.Write(hits.Length);
        for(int i=0;i<hits.Length;i+=8){
            byte bits=0;for(int j=0;j<8&&i+j<hits.Length;j++)bits|=(byte)(hits[i+j]<<j);
            w.Write(bits);
        }
        w.Write(ward);w.Write(wound);w.Write(withdraw);w.Write(stalk);w.Write(stations);w.Write(looted);WriteHorrors(w);WriteRun(w);WriteFreight(w);WriteLedger(w);WriteFlight(w);WriteMarks(w);WriteStars(w);
        WriteSignals(w);WritePacks(w);WriteWorks(w);
        foreach(var p in crew){
            w.Write(p!=null);if(p==null)continue;
            w.Write(p.name); Write(w,p.p);w.Write(p.yaw);w.Write(p.pitch);w.Write(p.speed);w.Write(p.hp);w.Write(p.stamina);
            w.Write(p.charge);w.Write(p.cool);w.Write(p.blind);w.Write(p.panic);
            w.Write(p.tool);w.Write(p.weapon);w.Write(p.ammo);w.Write(p.flashes);w.Write(p.cargo);w.Write(p.haul);
            w.Write(p.timber);w.Write(p.tar);w.Write(p.beam);w.Write(p.pack);
            w.Write(p.shellGun);w.Write(p.longGun);w.Write(p.scoped);w.Write(p.tube);w.Write(p.rounds);w.Write(p.mag);
            w.Write(p.task);w.Write(p.progress);w.Write(p.reload);w.Write(p.cycling);w.Write((byte)p.reloadCount);w.Write((byte)p.reloadStart);w.Write((byte)p.action);w.Write((byte)p.stroke);w.Write(p.actionTime);w.Write(p.signal);w.Write(p.receiver);w.Write(p.premiumWood);w.Write(p.load);
            w.Write(p.callDelay);if(p.Calling)Write(w,p.callPoint);
            w.Write(p.acceptedInput);w.Write(p.fall);w.Write(p.cold);w.Write(p.insured);w.Write((byte)p.oddments);WriteEquipment(w,p);
            WritePanel(w,p);WriteAid(w,p);
        }
        return buffer.ToArray();
    }
    public void ReadSnapshot(BinaryReader r)
    {
        gathering=r.ReadBoolean();state=(Result)r.ReadByte();time=r.ReadSingle();day=r.ReadInt32();cash=r.ReadInt32();paid=r.ReadInt32();target=r.ReadInt32();kills=r.ReadInt32();
        flood=r.ReadBoolean();charging=r.ReadBoolean();boosted=r.ReadBoolean();fuel=r.ReadSingle();bossHP=r.ReadSingle();bossMax=r.ReadSingle();
        stun=r.ReadSingle();windup=r.ReadSingle();scorch=r.ReadSingle();bear=Read(r);face=Read(r);prey=r.ReadInt32();
        bulletin=r.ReadString();news=r.ReadSingle();
        if(r.ReadInt32()!=hits.Length||prey<0||prey>=Limit)throw new InvalidDataException();
        for(int i=0;i<hits.Length;i+=8){
            int bits=r.ReadByte();for(int j=0;j<8&&i+j<hits.Length;j++)hits[i+j]=(byte)((bits>>j)&1);
        }
        ward=r.ReadSingle();wound=r.ReadSingle();withdraw=r.ReadSingle();stalk=r.ReadSingle();
        for(int s=0;s<stations.Length;s++){stations[s]=r.ReadByte();if(stations[s]>2)throw new InvalidDataException();}
        looted=r.ReadUInt16();ReadHorrors(r);ReadRun(r);ReadFreight(r);ReadLedger(r);ReadFlight(r);ReadMarks(r);ReadStars(r);
        ReadSignals(r);ReadPacks(r);ReadWorks(r);
        for(int i=0;i<Limit;i++){
            if(!r.ReadBoolean()){crew[i]=null;continue;}
            var p=crew[i]??=new Crew();
            p.name=ResinNet.CleanName(r.ReadString());p.p=Read(r);p.yaw=r.ReadSingle();p.pitch=r.ReadSingle();p.speed=r.ReadSingle();
            p.hp=r.ReadSingle();p.stamina=r.ReadSingle();p.charge=r.ReadSingle();p.cool=r.ReadSingle();p.blind=r.ReadSingle();p.panic=r.ReadSingle();
            p.tool=r.ReadInt32();p.weapon=r.ReadInt32();p.ammo=r.ReadInt32();p.flashes=r.ReadInt32();p.cargo=r.ReadInt32();p.haul=r.ReadInt32();
            p.timber=r.ReadInt32();p.tar=r.ReadInt32();p.beam=r.ReadBoolean();p.pack=r.ReadBoolean();
            p.shellGun=r.ReadBoolean();p.longGun=r.ReadBoolean();p.scoped=r.ReadBoolean();p.tube=r.ReadInt32();p.rounds=r.ReadInt32();p.mag=r.ReadInt32();
            p.task=r.ReadInt32();p.progress=r.ReadSingle();p.reload=r.ReadSingle();
            p.cycling=r.ReadBoolean();p.reloadCount=r.ReadByte();p.reloadStart=r.ReadByte();
            if(p.reloadCount+p.reloadStart>6||!(p.reload>=0&&p.reload<=7)||p.tube<0||p.tube>6||p.mag<0||p.mag>5)throw new InvalidDataException();
            p.action=(Gesture)r.ReadByte();p.stroke=(SwingKind)r.ReadByte();if(p.stroke>SwingKind.Fragment)throw new InvalidDataException();p.actionTime=r.ReadSingle();
            if(p.action>Gesture.Flare||!(p.actionTime>=0&&p.actionTime<=2))throw new InvalidDataException();
            p.signal=r.ReadSingle();p.receiver=r.ReadSingle();
            p.premiumWood=r.ReadInt32();
            if(r.Read(p.load,0,5)!=5||p.tool<0||p.tool>=ToolCount||p.weapon<0||p.weapon>3||p.task< -1||
                p.task>=FieldEnd||!(p.p.sqrMagnitude<3500000))throw new InvalidDataException();
            p.callDelay=r.ReadSingle();p.callPoint=p.Calling?Read(r):V.zero;
            p.acceptedInput=r.ReadUInt32();p.fall=r.ReadSingle();p.cold=r.ReadSingle();p.insured=r.ReadBoolean();p.oddments=r.ReadByte();ReadEquipment(r,p);
            ReadPanel(r,p);ReadAid(r,p);
            if(!float.IsFinite(p.fall)||!float.IsFinite(p.cold))throw new InvalidDataException("Movement");
            if(!(p.callDelay>=0&&p.callDelay<=24&&p.callPoint.sqrMagnitude<3500000))throw new InvalidDataException();
        }
        foreach(var b in crates)if(b.lead>=0&&(crew[b.lead]==null||freight.Holds(b.lead)||b.lead==courier||
            b.mate>=0&&(crew[b.mate]==null||freight.Holds(b.mate)||b.mate==courier)))
            throw new InvalidDataException("Груз без бригады");
        if(freight.lead>=0&&crew[freight.lead]==null||freight.mate>=0&&crew[freight.mate]==null)
            throw new InvalidDataException("Missing porter");
    }
}
