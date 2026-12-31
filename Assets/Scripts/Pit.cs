using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // One world-space cage. Both floors, the switches inside and the remote
    // lever operate the same brake. A replica receives travel and direction.
    public const float SeamDepth=5.4f,TravelTime=6.6f;
    public static readonly V CageCentre=new(12.55f,0,15.78f);
    public static readonly V LowerBell=new(11.25f,-SeamDepth,12.62f);
    public static readonly V RareFace=new(11.41f,-SeamDepth,3.54f);
    public static readonly V CoreDock=new(14.55f,-SeamDepth,8.52f);
    public static readonly V StepLatch=new(15.91f,-SeamDepth,1.52f);
    public static V RareDrop=>RareFace+new V(1.42f,.49f,-.89f);
    public static V HeartDrop=>CoreDock+new V(-1.945f,.49f,-.39f);
    public static V PitOrigin=>District.Sites[2];
    public static V CageAt(float rise)=>PitOrigin+CageCentre+V.up*rise;
    public static bool InShaft(V v){
        var d=v-CageAt(0);
        return Mathf.Abs(d.x)<1.99f&&Mathf.Abs(d.z)<2.06f;
    }
    public sealed class Pit
    {
        public int fuse,bridged,strikes,riders;
        public float travel,delay,lockout,shield;
        public bool moving,bottom,core,open,lever;
        public bool Busy=>moving||delay>0;
        public float Height=>-SeamDepth*(bottom?1-travel:travel);
        public bool Guard=>shield>0&&shield<2.75f;
        public bool Ready=>shield>=2.75f;
        public void WriteTo(BinaryWriter w){
            w.Write((byte)(fuse+bridged*4+strikes*16));
            w.Write((byte)((bottom?1:0)+(core?2:0)+(open?4:0)+(moving?8:0)+(lever?16:0)));
            w.Write((byte)riders);
            w.Write((ushort)Mathf.RoundToInt(travel*30000));
            w.Write((byte)Mathf.RoundToInt(delay*25));w.Write((byte)Mathf.RoundToInt(shield*40));
        }
        public void ReadFrom(BinaryReader r){
            int a=r.ReadByte(),b=r.ReadByte();
            fuse=a&3;bridged=(a>>2)&3;strikes=a>>4;
            bottom=(b&1)!=0;core=(b&2)!=0;open=(b&4)!=0;moving=(b&8)!=0;lever=(b&16)!=0;
            riders=r.ReadByte();travel=r.ReadUInt16()/30000f;
            delay=r.ReadByte()*.04f;shield=r.ReadByte()*.025f;
            if(strikes>3||riders>=64||b>=32||travel>1||delay>6.1f||shield>3||core&&(!open||Busy)||
                !moving&&(riders!=0||travel!=0)||moving&&delay>0)throw new InvalidDataException("Состояние клети");
        }
    }
    public Pit pit=new();
    public bool Riding(int id)=>(pit.riders&(1<<id))!=0;
    public int FuseOrder(int n){
        int seq=RouteRoll(143)>>2;
        return (seq+n*((seq&4)!=0?3:1))&3;
    }
    public int GeodePrice=>485+(RouteRoll(47)%4)*35;
    public int HeartPrice=>885+(RouteRoll(48)%4)*55;
    public bool AtCage(Crew p){
        if(!InShaft(p.p))return false;
        float y=p.p.y-PitOrigin.y-pit.Height;
        return y>=-.19f&&y<1.38f;
    }
    // A disconnected rider has no live seat bit. Reattach by position on
    // return, including old campaigns saved partway through the same ride.
    void ReturnToCage(int seat,Crew p){
        if(!InShaft(p.p))return;
        V offset=p.p-CageAt(0);
        if(offset.y< -SeamDepth-.25f||offset.y>1.45f)return;
        offset.x=Mathf.Clamp(offset.x,-1.47f,1.47f);
        offset.z=Mathf.Clamp(offset.z,-1.54f,1.54f);
        offset.y=.044f;
        p.p=CageAt(pit.Height)+offset;p.fall=-2;
        if(pit.moving)pit.riders|=1<<seat;
    }
    Fixture MineFixture(Crew p){
        V a=PitOrigin;
        if(AtCage(p))return Fixture.Lift;
        if(Front(p,a+Outposts.Station(2,0)))return Fixture.Fuses;
        if(Front(p,a+Outposts.Station(2,1))||Front(p,a+LowerBell,2.4f,1.27f,.32f))return Fixture.Lift;
        if(Front(p,a+RareFace,2.84f,1.21f,.76f))return Fixture.Geode;
        if(Front(p,a+CoreDock,2.84f,1.21f,.73f))return Fixture.Core;
        if(Front(p,a+StepLatch,2.31f,1.24f,.38f))return Fixture.Release;
        return Fixture.None;
    }
    void UsePit(int id,Crew p,Fixture at,Op op){
        var m=pit;
        if(m.lockout>0)return;
        if(at==Fixture.Fuses){
            if(stations[2]>0){Tell(id,m.core?"Сердечник вынут":"Ток есть. По рельсам до развилки и направо");return;}
            if(p.tool!=5){Tell(id,"Для контактов нужен ключ [6]");return;}
            m.lockout=.4f;
            if(op==Op.Use){
                m.fuse=(m.fuse+1)%4;PlayHands(p,Gesture.Turn);
                Tell(id,"",m.fuse==FuseOrder(m.bridged)?"latch":"click");return;
            }
            if(op!=Op.AltUse)return;
            PlayHands(p,Gesture.Repair);
            if(m.fuse!=FuseOrder(m.bridged)){Tell(id,"Автомат выбило. Ищите зелёное гнездо","spark");m.lockout=1.36f;return;}
            if(++m.bridged<3){Tell(id,"Контакт "+m.bridged+" из 3","latch");return;}
            stations[2]=1;
            News("Клеть под током. От вагонетки поверните направо","repair");return;
        }
        if(at==Fixture.Lift){
            if(op==Op.Brake){
                if(m.delay>0){m.delay=0;News("Пуск отменён","release");}
                return;
            }
            if(m.core){Tell(id,"Питания нет   /   Выход по лестнице в южном штреке");return;}
            if(stations[2]==0){Tell(id,"Вводной щит у входа   /   Нужен ключ [6]");return;}
            if(m.Busy)return;
            if(op==Op.AltUse&&AtCage(p))op=Op.Use;
            if(!Carrying(id))PlayHands(p,Gesture.Pull);
            m.delay=op==Op.AltUse?6:1.55f;m.lever=!m.lever;
            News(m.bottom?"Клеть пойдёт наверх   /   Отойдите от дверей":"Клеть пойдёт вниз   /   Отойдите от дверей","bell");
            return;
        }
        if(stations[2]!=2||op==Op.Brake)return;
        if(at==Fixture.Release){
            if(m.open){Tell(id,"Выход в конце прохода");return;}
            PlayHands(p,Gesture.Pull);m.open=true;Outposts.SyncCage(this);
            News("Засов снят. Запасной выход открыт","lock");return;
        }
        if(at==Fixture.Geode){
            if(op!=Op.Use||m.strikes==3)return;
            if(p.tool!=6){Tell(id,"Кирка [7]   /   Отбейте породу вокруг геоды");return;}
            StartStroke(p,SwingKind.Mining);m.lockout=1.08f;
            return;
        }
        if(at!=Fixture.Core||m.core)return;
        if(m.Busy){Tell(id,"Дождитесь остановки клети");return;}
        if(op==Op.Use){
            if(m.shield==0){m.shield=.025f;PlayHands(p,Gesture.Pull);Tell(id,"Кожух открыт. Извлечение обесточит шахту!","lock");}
            else if(m.Ready){m.shield=0;PlayHands(p,Gesture.Press);Tell(id,"Источник остался на месте","latch");}
            return;
        }
        if(!m.Ready||op!=Op.AltUse)return;
        if(!PlaceFind(PitOrigin+HeartDrop,PackageKind.Cell,HeartPrice)){
            Tell(id,"Тара занята. Сердечник остался на месте");return;
        }
        m.core=m.open=true;m.shield=3f;Outposts.SyncCage(this);
        PlayHands(p,Gesture.Pull);Blackout(id);
    }
    void Blackout(int id){
        News("Свет погас! Из южного штрека слышны щелчки. Ищите зелёные стрелки","pitDark");
        BearNoise(id,11,crew[id].p);
        // Keep the threat on this floor. A standard surface encounter would
        // stand on the gallery above the miners and never find the stairs.
        foreach(var h in horrors)if(h.Active&&h.pos.y<PitOrigin.y-3&&Flat(h.pos-crew[id].p)<20){
            h.focus=id;h.attention=9;return;
        }
        var a=horrors[id];
        if(a.Active||a.mode==Hunt.Collapse)return;
        for(int i=0;i<4;i++){
            V pos=PitOrigin+new V(i==0?11.31f:i==1?18.75f:i==2?15.8f:11,-SeamDepth,i<2?.04f:i==2?12:10);
            bool busy=TooCloseToWall(pos,.81f);
            foreach(var p in crew)if(p!=null&&(p.p-pos).sqrMagnitude<5.4f*5.4f)busy=true;
            if(busy)continue;
            a.species=Species.Rattle;a.pos=pos;a.focus=id;a.age=a.fear=a.revenge=a.investigate=a.blocked=a.impact=a.quiet=0;
            a.yaw=Heading(crew[id].p-pos);a.attention=9;a.hp=88;a.visits++;
            a.Set(Hunt.Surface,2.4f);
            Tell(id,"","pitSnap");return;
        }
    }
    bool GatesClear(){
        int riders=0;
        var centre=CageAt(pit.Height);
        // Crossing either jamb delays the whole departure. Never push a
        // worker to the other floor or split the two owners of a crate.
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null)continue;
            var d=p.p-centre;
            if(Mathf.Abs(d.y)>2)continue;
            if(Mathf.Abs(d.x+1.99f)<.435f&&Mathf.Abs(d.z)<2.18f||
               Mathf.Abs(d.z+2.06f)<.435f&&Mathf.Abs(d.x)<2.08f)return false;
            if(!InShaft(p.p))continue;
            if(p.Dead||p.task>=0||p.fall>1||d.y>.38f||p.panel!=PanelKind.None)return false;
            riders|=1<<i;
        }
        foreach(var b in crates){
            if(b.value<=0||b.stored||Mathf.Abs(b.centre.y-centre.y)>2)continue;
            bool inside=InShaft(b.centre);
            if(b.lead>=0&&inside!=((riders&(1<<b.lead))!=0)||b.mate>=0&&inside!=((riders&(1<<b.mate))!=0))return false;
        }
        pit.riders=riders;return true;
    }
    void PitTick(float dt){
        var m=pit;
        m.lockout=Mathf.Max(0,m.lockout-dt);
        if(m.Guard)m.shield=Mathf.Min(2.75f,m.shield+dt);
        if(m.delay>0&&(m.delay=Mathf.Max(0,m.delay-dt))<=0){
            if(!GatesClear()){News("Дверь занята. Отойдите от порога и повторите пуск","snap");return;}
            m.moving=true;
            Tell(-1,"","lock");
        }
        if(!m.moving)return;
        float old=m.Height;
        m.travel=Mathf.Min(1,m.travel+dt/TravelTime);
        float dy=m.Height-old;
        if(fm.pose==SeverFM.Position.Rest&&InShaft(fm.point)&&Mathf.Abs(fm.point.y-PitOrigin.y-old)<.52f){
            fm.point.y+=dy;fm.dirty=true;
        }
        foreach(var b in crates){
            if(b.value>0&&!b.stored&&InShaft(b.centre)&&Mathf.Abs(b.centre.y-PitOrigin.y-old)<1.52f)b.centre.y+=dy;
        }
        foreach(var bag in lost)
            if(bag!=null&&InShaft(bag.point)&&Mathf.Abs(bag.point.y-PitOrigin.y-old)<.52f)bag.point.y+=dy;
        if(freight.lead<0&&InShaft(freight.centre)&&Mathf.Abs(freight.centre.y-PitOrigin.y-old)<.86f)
            freight.centre.y+=dy;
        for(int i=0;i<Limit;i++)if(Riding(i)){
            var p=crew[i];if(p==null){m.riders&=~(1<<i);continue;}
            if(!InShaft(p.p)||Mathf.Abs(p.p.y-PitOrigin.y-old)>1.45f){m.riders&=~(1<<i);continue;}
            p.p.y=PitOrigin.y+m.Height+.044f;p.fall=-2;p.speed=0;
            if(bodies[i])bodies[i].transform.position=p.p;
        }
        if(m.travel>=1){
            m.travel=0;m.moving=false;m.bottom=!m.bottom;m.riders=0;m.lockout=.66f;
            if(stations[2]==1)AwardSite(2);
            else Tell(-1,m.bottom?"Нижний горизонт":"Верхний горизонт","bell");
        }
        Outposts.SyncCage(this);
        Physics.SyncTransforms();
    }
}
