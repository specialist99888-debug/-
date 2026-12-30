using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class ResinField
{
    // Survey the same sites even if the host hasn't loaded their physics cells.
    // Reuse the forest's deterministic samples without advancing its random stream.
    readonly List<V> signalPads=new();
    bool FreePad(V at){
        if(District.Clearing(at)||District.Pool(at,.14f)>=0||District.Site(at,51)>=0||
            District.CampAt(at,15)>=0||Trails.Near(at,15)>=0)return false;
        foreach(var road in District.Roads){
            if(Mathf.Abs(road.a.x-at.x)>20||Mathf.Abs(road.a.y-at.z)>20)continue;
            if(road.Distance(new Vector2(at.x,at.z))<7.25f)return false;
        }
        // Leave enough flat ground for the operator and a partner on either side.
        for(int i=0;i<8;i++){
            V edge=at+Quaternion.Euler(0,45*i,0)*V.forward*2.7f;
            if(Mathf.Abs(District.Height(edge.x,edge.z)-at.y)>.78f)return false;
        }
        var a=District.Cell(at-new V(4,0,4));
        var b=District.Cell(at+new V(4,0,4));
        for(int x=a.x;x<=b.x;x++)for(int z=a.y;z<=b.y;z++){
            var q=new Vector2Int(x,z);
            if(points.TryGetValue(q,out var ids))foreach(int i in ids)
                if(Contract.Flat(nodes[i].p-at)<4)return false;
            var dice=new System.Random(Seed(q)+38);
            V origin=Base(q);
            for(int i=0;i<9;i++)for(int j=0;j<9;j++){
                TreeSample(dice,origin,i,j,out V p,out float scale,out float type,out _,out _);
                if(type<.07f||Contract.Flat(at-p)>2.25f+scale*(type<.165f?1.06f:.60f))continue;
                if(!Exclude(p,q))return false;
            }
        }
        return true;
    }
    internal void Survey(int seed,out V anomaly,out V cache){
        if(signalPads.Count==0){
            foreach(var road in District.Roads){
                Vector2 center=(road.a+road.b)*.5f;
                if(center.sqrMagnitude<100*100||center.sqrMagnitude>270*270)continue;
                Vector2 side=Vector2.Perpendicular((road.b-road.a).normalized)*(road.width+9);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector2 point=center+side*sign;
                    if(point.sqrMagnitude<120*120||point.sqrMagnitude>250*250)continue;
                    V at=District.Ground(new V(point.x,0,point.y));
                    if(FreePad(at))signalPads.Add(at);
                }
            }
        }
        var roll=new System.Random(seed);
        anomaly=signalPads[roll.Next(signalPads.Count)];
        int first=roll.Next(signalPads.Count);
        for(int i=0;i<signalPads.Count;i++){
            cache=signalPads[(first+i)%signalPads.Count];
            if(Contract.Flat(cache-anomaly)>70)return;
        }
        throw new InvalidOperationException("Не найдена площадка тайника");
    }
}

public sealed partial class Contract
{
    public enum PanelKind:byte { None, Radio, Power, Pressure }
    public const float FieldRadius=7,ScanRadius=18,MinPressure=38,MaxPressure=64,HoldPressure=4;
    public const int SamplePrice=235,CachePrice=155;
    public V Anomaly { get; private set; }
    public V Cache { get; private set; }
    public bool sampleTaken,cacheKnown,cacheTaken,panelUsed;
    int SignalSeed=>cycle*479+day*191+seal*23;
    public float Pulse=>Mathf.Repeat(time/3.2f,1);
    public float PressureDrift=>Mathf.Repeat(time,5.2f)<2.6f?14:-14;
    public bool InWindow=>Pulse>=.25f&&Pulse<=.75f;
    public bool LiveField=>state==Result.Live&&!sampleTaken;
    public float Strength(Crew p){
        if(p==null||p.Dead||!LiveField)return 0;
        V offset=Anomaly-p.p;offset.y=0;
        float range=offset.magnitude;
        float power=Mathf.Clamp01(1-range/(p.scanner?660:410));
        // Facing the source gives a stronger return. Inside the shell the
        // signal saturates so the operator can turn to face a pursuer.
        float facing=V.Dot(offset.normalized,Quaternion.Euler(0,p.yaw,0)*V.forward);
        float antenna=Mathf.Lerp(p.scanner?.32f:.16f,1,(facing+1)*.5f);
        return Mathf.Lerp(power*antenna,1,Mathf.InverseLerp(ScanRadius,FieldRadius,range));
    }
    int Frequency=>8+SignalSeed%84;
    public float Reception(Crew p)=>p==null?0:1-Mathf.Abs(p.dial-Frequency)*.01f;
    public bool NearCache(Crew p)=>p!=null&&!p.Dead&&state==Result.Live&&cacheKnown&&!cacheTaken&&
        p.Near(Cache,2.85f)&&Mathf.Abs(p.p.y-Cache.y)<2;
    bool AtCapsule(Crew p)=>LiveField&&p.Near(Anomaly,2.85f)&&Mathf.Abs(p.p.y-Anomaly.y)<2;
    public PanelKind PanelAt(Crew p){
        if(p==null||p.Dead||state!=Result.Live)return PanelKind.None;
        if(!panelUsed&&(broken||fuel<=0)&&AtEngine(p))return PanelKind.Power;
        if(!cacheKnown&&(AtDesk(p)||(Machine(3)-p.p).sqrMagnitude<2.8f*2.8f&&ReachMachine(p,3)))return PanelKind.Radio;
        if(p.phase>0&&AtCapsule(p))return PanelKind.Pressure;
        return PanelKind.None;
    }
    void StopPanels(){foreach(var p in crew)if(p!=null)ClearPanel(p,true);}
    void ResetSignals(){
        StopPanels();
        sampleTaken=cacheKnown=cacheTaken=panelUsed=false;
        map.Survey(SignalSeed,out var anomaly,out var cache);
        Anomaly=anomaly;Cache=cache;
    }
    static void ClearPanel(Crew p,bool removeShield=false){
        p.panel=PanelKind.None;p.pressure=p.stable=0;p.dial=p.fuses=0;
        if(removeShield)p.phase=0;
    }
    bool Scan(int id,Crew p){
        if(!LiveField){Tell(id,"До рассвета сигналов нет");return false;}
        if(Dimmed(id)){Tell(id,"Помехи   /   Прибор отключён");return false;}
        float range=Flat(p.p-Anomaly);
        bool close=range<=ScanRadius;
        int cost=close?6:3;
        if(p.charge<cost){Tell(id,"Нужно "+cost+"% заряда");return false;}
        p.charge-=cost;
        if(!close){
            int distance=p.scanner?Mathf.RoundToInt(range):Mathf.RoundToInt(range/20)*20;
            Tell(id,"Смола   /   "+(p.scanner?"":"около ")+distance+" м   /   Ищите пик сигнала","");
        }else if(InWindow){
            p.phase=p.scanner?16:12;
            Tell(id,"Защита   "+p.phase+" с   /   К капсуле","bell");
        }else{
            BearNoise(id,4);
            Tell(id,"Вне фазы   /   Нажмите ЛКМ в зелёной зоне","snap");
        }
        return true;
    }

    // Shared with movement prediction. Remove the inward component first,
    // preserving lateral movement and allowing an unimpeded escape.
    public V PhaseForce(Crew p,V from,V velocity){
        if(!LiveField||p.phase>0)return velocity;
        V away=from-Anomaly;away.y=0;
        float range=away.magnitude;
        if(range>=FieldRadius)return velocity;
        away=range>.001f?away/range:V.forward;
        float normal=V.Dot(velocity,away);
        float boost=Mathf.Min(7,(FieldRadius-range)*5);
        return velocity+away*Mathf.Max(0,boost-normal);
    }
    bool UseSignalSite(int id,Crew p){
        if(NearCache(p)){
            if(p.task>=0||p.reload>0||p.cool>0||p.actionTime>0)return true;
            if(p.cargo>=p.Capacity){Tell(id,"Освободите место в рюкзаке");return true;}
            cacheTaken=true;p.cargo++;p.haul+=CachePrice;p.oddments++;
            bool flash=FlashRoom(p)>0;Refill(p,0,0,1);meds++;
            PlayHands(p,Gesture.Search);
            News("Тайник   /   Груз "+CachePrice+(flash?" кр., вспышка и бинт":" кр. и бинт"),"loot");return true;
        }
        if(!AtCapsule(p))return false;
        if(p.phase<=0)Tell(id,"Нужна защита   /   Детектор [9]");
        else OpenPanel(id,p);
        return true;
    }
    void OpenPanel(int id,Crew p){
        if(p.task>=0||p.actionTime>0||p.reload>0||p.cycling||Dragged(id))return;
        PanelKind kind=PanelAt(p);
        if(kind==PanelKind.None)return;
        if(kind==PanelKind.Pressure&&p.cargo>=p.Capacity){Tell(id,"Освободите место в рюкзаке");return;}
        if(kind!=PanelKind.Radio){
            foreach(var other in crew)if(other!=null&&other!=p&&!other.Dead&&other.panel==kind){
                Tell(id,"Напарник уже работает   /   Прикройте его");return;
            }
        }
        p.panel=kind;
        p.move=p.strafe=p.speed=0;
        p.holding=p.scoped=p.sprint=p.aimHeld=false;
        if(kind==PanelKind.Radio){
            // Begin on a nearby station, on a different side each day.
            p.dial=Frequency+(Frequency<50?1:-1)*(11+(SignalSeed/9)%17);
        }else if(kind==PanelKind.Power){
            p.fuses=(SignalSeed%4) switch{0=>3,1=>2,2=>6,_=>5};
        }else{
            p.pressure=76;p.stable=0;
            Attract(Anomaly,id);
        }
        Tell(id,"","click");
    }
    void PanelAction(int id,Crew p,Op op){
        if(op==Op.PanelExit||p.panel!=PanelAt(p)||Knocked(id)||Dragged(id)){
            ClearPanel(p);return;
        }
        if(op==Op.Flash){
            // A panic flash closes the instrument and forfeits the hold.
            // Never strand an operator in a modal screen during an attack.
            ClearPanel(p);UseFlash(id,p);return;
        }
        int turn=op==Op.PanelLeft?-1:op==Op.PanelRight?1:0;
        if(p.panel==PanelKind.Radio){
            if(turn!=0)p.dial=Mathf.Clamp(p.dial+turn,0,99);
            if(op!=Op.PanelConfirm)return;
            if(p.dial!=Frequency){Tell(id,"Ищите максимум приёма");return;}
            cacheKnown=true;
            foreach(var other in crew)if(other!=null&&other.panel==PanelKind.Radio)ClearPanel(other);
            PlayHands(p,Gesture.Beacon);
            News("Тайник   /   X "+Mathf.RoundToInt(Cache.x)+"   Z "+Mathf.RoundToInt(Cache.z),"bell");
        }else if(p.panel==PanelKind.Power){
            if(op>=Op.Fuse1&&op<=Op.Fuse3){
                p.fuses^=op==Op.Fuse1?3:op==Op.Fuse2?7:6;
                Tell(id,"","click");return;
            }
            if(op!=Op.PanelConfirm)return;
            if(p.fuses!=7){Tell(id,"Нужны три зелёных контакта");return;}
            panelUsed=true;broken=false;raidDelay=18;
            if(fuel<=0)backup=Mathf.Max(35,backup);
            ClearPanel(p);PlayHands(p,Gesture.Press);
            News(fuel>0?"Сеть восстановлена":"Пуск от резерва   /   Заправьте генератор","repair");
        }else if(turn!=0){
            p.pressure=Mathf.Clamp(p.pressure+10*turn,0,100);
            if(p.pressure<MinPressure||p.pressure>MaxPressure)p.stable=0;
        }
    }
    void TickPanel(int id,Crew p,float dt){
        if(p.phase>0)p.phase=Mathf.Max(0,p.phase-dt);
        if(p.panel==PanelKind.None)return;
        if(p.panel!=PanelAt(p)||Knocked(id)||Dragged(id)){
            if(p.panel==PanelKind.Pressure&&p.phase<=0)Tell(id,"Защита истекла   /   Повторите импульс");
            ClearPanel(p);return;
        }
        if(p.panel!=PanelKind.Pressure)return;
        float drift=PressureDrift;
        p.pressure=Mathf.Clamp(p.pressure+dt*drift,0,100);
        if(p.pressure<MinPressure||p.pressure>MaxPressure){p.stable=0;return;}
        p.stable+=dt;
        if(p.stable<HoldPressure)return;
        ClearPanel(p);
        if(p.cargo>=p.Capacity){Tell(id,"Рюкзак полон");return;}
        sampleTaken=true;p.cargo++;p.haul+=SamplePrice;p.oddments++;p.tar++;
        foreach(var other in crew)if(other!=null)other.phase=0;
        PlayHands(p,Gesture.Lift);
        News("Смола стабилизирована   /   Груз "+SamplePrice+" кр.","loot");
    }

    void WriteSignals(BinaryWriter w){
        w.Write((byte)((sampleTaken?1:0)|(cacheKnown?2:0)|(cacheTaken?4:0)|(panelUsed?8:0)));
        WritePlace(w,Anomaly);WritePlace(w,Cache);
    }
    void ReadSignals(BinaryReader r){
        int flags=r.ReadByte();
        if(flags>15||(flags&6)==4)throw new InvalidDataException("Сигналы");
        sampleTaken=(flags&1)!=0;cacheKnown=(flags&2)!=0;cacheTaken=(flags&4)!=0;panelUsed=(flags&8)!=0;
        Anomaly=ReadPlace(r);Cache=ReadPlace(r);
        if(Flat(Anomaly)<119||Flat(Anomaly)>251||Flat(Cache)<119||Flat(Cache)>251||Flat(Anomaly-Cache)<69)
            throw new InvalidDataException("Сектор поисков");
    }
    // One byte in ordinary play. Gauge and lever state are only transmitted
    // for the active operator. Positions above retain 1/16 m accuracy.
    static void WritePanel(BinaryWriter w,Crew p){
        w.Write((byte)((int)p.panel|(p.phase>0?4:0)));
        if(p.phase>0)w.Write((byte)Mathf.CeilToInt(p.phase*10));
        switch(p.panel){
            case PanelKind.Radio:w.Write((byte)p.dial);break;
            case PanelKind.Power:w.Write((byte)p.fuses);break;
            case PanelKind.Pressure:
                w.Write((byte)Mathf.RoundToInt(p.pressure*2));
                w.Write((byte)Mathf.RoundToInt(p.stable*50));break;
        }
    }
    static void ReadPanel(BinaryReader r,Crew p){
        int flags=r.ReadByte();
        ClearPanel(p,true);
        p.panel=(PanelKind)(flags&3);
        if((flags&4)!=0)p.phase=r.ReadByte()*.1f;
        if(flags>7||p.phase>16||p.panel==PanelKind.Pressure&&p.phase<=0)
            throw new InvalidDataException("Защита");
        switch(p.panel){
            case PanelKind.Radio:
                p.dial=r.ReadByte();
                if(p.dial>99)throw new InvalidDataException("Частота");
                break;
            case PanelKind.Power:
                p.fuses=r.ReadByte();
                if(p.fuses>7)throw new InvalidDataException("Контакты");
                break;
            case PanelKind.Pressure:
                p.pressure=r.ReadByte()*.5f;p.stable=r.ReadByte()*.02f;
                if(p.pressure>100||p.stable>HoldPressure)throw new InvalidDataException("Капсула");
                break;
        }
    }
}
