using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // One authority in solo and in an online room. Nothing is spawned by
    // individual cameras, including the animals that announce a hunt.
    public const int HabitatCount=18,DeviceSlots=9;
    public enum Breed:byte { None,Stag,Hind,Boar,Raven }
    public enum Temper:byte { Graze,Walk,Alert,Flee,Rush,Falling,Resting,Gone }
    public enum Tackle:byte { Empty,Brake,Beacon,Drum }
    public enum Instinct:byte { None,Sweep,Roots }
    public enum ForestCue:byte {
        Stag,Hooves,Sow,Boar,Raven,Flock,Crank,Stake,Chain,Flint,Rattle,Planks,
        Scent,Wrath,Snort,Impact,Rush,Rage,Turn,Needle,Toll,Press,Fold,Bough
    }
    public Action<ForestCue,V> ForestSound;
    void AtWood(ForestCue cue,V source)=>ForestSound?.Invoke(cue,source);
    public sealed class Animal
    {
        public Breed kind;
        public Temper mode;
        public V p,home,course;
        public float yaw,speed,left,vital,sound,turn,air;
        public int serial;
        public bool Alive=>kind!=Breed.None&&mode<Temper.Falling;
        public bool Draw=>kind!=Breed.None&&mode!=Temper.Gone;
        public V Forward=>Quaternion.Euler(0,yaw,0)*V.forward;
        public bool Deer=>kind==Breed.Stag||kind==Breed.Hind;
        public float Shoulder=>Deer?1.041f:kind==Breed.Boar?.574f:.232f;
        public float Life=>kind==Breed.Boar?110:Deer?58:14;
    }
    public sealed class Device
    {
        public Tackle kind;
        public V point,origin;
        public float bearing,warm,active;
        public bool Placed=>kind!=Tackle.Empty;
        public bool Ready=>Placed&&warm<=0&&active<=0;
    }
    public sealed class Grove
    {
        public readonly Animal[] den=new Animal[HabitatCount];
        public readonly Device[] devices=new Device[DeviceSlots];
        public readonly Tackle[] pocket=new Tackle[Limit];
        public readonly int[] kits={0,1,1,1};
        public readonly float[] resin=new float[Limit],attention=new float[Limit];
        public readonly Spool tape=new();
        public int rage,losses,quietDays,sinceDawn;
        public Instinct move;
        public float tell,after,focus,brake,alarm,baited,stare;
        public V north,target;
        public int remembered=-1,previous=-1;
        public float grudge,heard,merciful,call;
        public V blood;
        public int pack,random=17;
        public float roll,heartbeat,alarmDelay;
        public bool ready=true;
        public Grove(){
            for(int i=0;i<den.Length;i++)den[i]=new Animal();
            for(int i=0;i<devices.Length;i++)devices[i]=new Device();
        }
    }
    public Grove woods=new();
    Grove spare;
    public bool ForestEnabled=>fieldOps&&woods.ready;
    public int Rage=>woods.rage;
    public float Fury=>woods.rage*.01f;
    public int WrathLevel=>Rage>=85?3:Rage>=55?2:Rage>=25?1:0;
    internal bool woodsDirty=true;
    internal bool ForestMotion{
        get{
            if(FieldTape.Busy||woods.stare>0||woods.move!=Instinct.None||woods.brake>0||woods.alarm>0||woods.baited>0)return true;
            foreach(var d in woods.devices)if(d.warm>0||d.active>0)return true;
            foreach(float slow in woods.resin)if(slow>0)return true;
            foreach(var a in woods.den)if(a.Draw&&(a.speed>.04f||a.air>0||a.mode==Temper.Falling||a.mode==Temper.Alert))return true;
            return false;
        }
    }
    const int GroveMagic=0x31564457;
    static float ForestNumber(BinaryReader r,float max,float min=0){
        float v=r.ReadSingle();if(!(v>=min&&v<=max))throw new InvalidDataException("Состояние леса");return v;
    }
    static V TrailPoint(BinaryReader r){
        V p=Read(r);
        if(!(p.sqrMagnitude<=3500000))throw new InvalidDataException("Координаты леса");return p;
    }
    static void WriteWood(BinaryWriter w,Grove g,bool save){
        w.Write((byte)4);w.Write((byte)g.rage);w.Write((ushort)g.losses);
        w.Write((byte)g.move);w.Write(g.tell);w.Write(g.after);
        if(g.move!=Instinct.None){Write(w,g.north);Write(w,g.target);}
        w.Write(g.brake);w.Write(g.alarm);w.Write(g.baited);
        for(int i=0;i<Limit;i++){w.Write((byte)g.pocket[i]);w.Write(g.resin[i]);}
        for(int k=1;k<=3;k++)w.Write((byte)g.kits[k]);
        foreach(var d in g.devices){
            w.Write((byte)d.kind);if(!d.Placed)continue;
            Write(w,d.point);w.Write(d.bearing);w.Write(d.warm);w.Write(d.active);
            if(d.warm>0)Write(w,d.origin);
        }
        foreach(var a in g.den){
            w.Write((byte)a.kind);if(a.kind==Breed.None)continue;
            w.Write((byte)a.mode);w.Write((byte)a.serial);
            // Smallest distance units on the wire are 4 cm. Keep the exact
            // values on disk so resuming can't move an animal into a trunk.
            if(save){
                Write(w,a.p);w.Write(a.yaw);w.Write(a.speed);w.Write(a.air);
                Write(w,a.home);Write(w,a.course);w.Write(a.turn);w.Write(a.sound);
            }else{
                w.Write((short)Mathf.RoundToInt(a.p.x*25));w.Write((short)Mathf.RoundToInt(a.p.z*25));
                w.Write((short)Mathf.RoundToInt(a.p.y*100));w.Write((byte)Mathf.RoundToInt(Mathf.Repeat(a.yaw,360)*255/360));
                w.Write((byte)Mathf.RoundToInt(a.speed*12));w.Write((byte)Mathf.RoundToInt(a.air*12));
            }
            w.Write(a.left);w.Write((byte)Mathf.CeilToInt(a.vital));
            if(save)w.Write(a.vital);
        }
        g.tape.Write(w,save);w.Write(g.stare);
        if(!save)return;
        w.Write(g.pack);w.Write(g.random);w.Write(g.roll);w.Write(g.heartbeat);w.Write(g.alarmDelay);
        w.Write(g.sinceDawn);w.Write(g.quietDays);w.Write(g.focus);w.Write(g.remembered);w.Write(g.previous);
        w.Write(g.grudge);w.Write(g.heard);w.Write(g.merciful);w.Write(g.call);Write(w,g.blood);
        foreach(float t in g.attention)w.Write(t);
    }
    static void ReadWood(BinaryReader r,Grove g,bool save){
        int edition=r.ReadByte();
        if(edition<1||edition>4)throw new InvalidDataException("Запись леса");
        g.ready=true;g.rage=r.ReadByte();g.losses=r.ReadUInt16();g.move=(Instinct)r.ReadByte();
        g.tell=ForestNumber(r,4);g.after=ForestNumber(r,4);
        if(g.rage>100||g.move>Instinct.Roots||g.move==Instinct.None&&(g.tell>0||g.after>0))
            throw new InvalidDataException("Ярость");
        g.north=g.target=V.zero;
        if(g.move!=Instinct.None){g.north=TrailPoint(r);g.target=TrailPoint(r);}
        g.brake=ForestNumber(r,15);g.alarm=ForestNumber(r,30);g.baited=ForestNumber(r,30);
        for(int i=0;i<Limit;i++){
            g.pocket[i]=(Tackle)r.ReadByte();if(g.pocket[i]>Tackle.Drum)throw new InvalidDataException();
            g.resin[i]=ForestNumber(r,8);
        }
        for(int k=1;k<=3;k++)if((g.kits[k]=r.ReadByte())>24)throw new InvalidDataException("Стойка");
        foreach(var d in g.devices){
            d.kind=(Tackle)r.ReadByte();d.warm=d.active=0;if(!d.Placed)continue;
            if(d.kind>Tackle.Drum)throw new InvalidDataException("Ловушка");
            d.point=TrailPoint(r);d.bearing=ForestNumber(r,361,-361);d.warm=ForestNumber(r,6);d.active=ForestNumber(r,18);
            d.origin=edition>=2&&d.warm>0?TrailPoint(r):d.point;
        }
        foreach(var a in g.den){
            a.kind=(Breed)r.ReadByte();if(a.kind==Breed.None)continue;
            a.mode=(Temper)r.ReadByte();a.serial=r.ReadByte();
            if(a.kind>Breed.Raven||a.mode>Temper.Gone)throw new InvalidDataException("Следы");
            if(save){
                a.p=TrailPoint(r);a.yaw=ForestNumber(r,400,-400);a.speed=ForestNumber(r,19);a.air=ForestNumber(r,20);
                a.home=TrailPoint(r);a.course=TrailPoint(r);a.turn=ForestNumber(r,300,-2);a.sound=ForestNumber(r,300,-2);
            }else{
                float x=r.ReadInt16()*.04f,z=r.ReadInt16()*.04f;
                a.p=new V(x,r.ReadInt16()*.01f,z);
                a.yaw=r.ReadByte()*(360f/255);a.speed=r.ReadByte()/12f;a.air=r.ReadByte()/12f;
            }
            a.left=ForestNumber(r,1800);a.vital=r.ReadByte();
            if(save)a.vital=ForestNumber(r,a.Life);
            if(a.vital>a.Life||a.Alive!=(a.vital>0))throw new InvalidDataException("Животное");
        }
        if(edition>=3)g.tape.Read(r,save);else g.tape.Reset();
        g.stare=edition>=4?ForestNumber(r,LookDuration):0;
        if(!save)return;
        g.pack=r.ReadInt32();g.random=r.ReadInt32();g.roll=ForestNumber(r,12,-2);g.heartbeat=ForestNumber(r,3,-2);g.alarmDelay=ForestNumber(r,90);
        g.sinceDawn=r.ReadInt32();g.quietDays=r.ReadInt32();g.focus=ForestNumber(r,2400);g.remembered=r.ReadInt32();g.previous=r.ReadInt32();
        g.grudge=ForestNumber(r,90);g.heard=ForestNumber(r,120);g.merciful=ForestNumber(r,30);g.call=ForestNumber(r,45);g.blood=TrailPoint(r);
        if(g.sinceDawn<0||g.quietDays<0||g.pack<0||g.remembered< -1||g.remembered>=Limit||g.previous< -1||g.previous>=Limit)
            throw new InvalidDataException("Память Хозяина");
        for(int i=0;i<Limit;i++)g.attention[i]=ForestNumber(r,50);
    }
    public byte[] ForestFrame(){
        using var buffer=new MemoryStream(704);using var w=new BinaryWriter(buffer);
        w.Write((byte)7);WriteWood(w,woods,false);woodsDirty=false;
        return buffer.ToArray();
    }
    public void ReadForestFrame(BinaryReader r){
        spare??=new Grove();ReadWood(r,spare,false);
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Хвост лесного сообщения");
        (spare,woods)=(woods,spare);
    }
    public void ForestNote(BinaryReader r){
        var cue=(ForestCue)r.ReadByte();V at=TrailPoint(r);
        if(cue>ForestCue.Bough||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Голос леса");
        AtWood(cue,at);
    }
}
