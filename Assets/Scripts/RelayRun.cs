using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // The operator sees the reference and the live waveform side by side.
    // The loudest signal is a copy with one bad beat. Every route is solvable
    // visually, including a silent solo game with the standard detector.
    public const float RelayLimit=78;
    public static V Mast=>District.Sites[3];
    public static V RelayDesk=>Mast+new V(8.27f,5.591f,10.22f);
    public static readonly string[] PostNames={"Запад","Север","Восток"};
    public static readonly V[] RelayOffsets={new(-16.86f,0,-13.68f),new(-13.93f,0,15.72f),new(16.56f,0,7.83f)};
    public static V RelayPost(int i)=>District.Ground(Mast+RelayOffsets[i]);
    public static V RadioBox(int i)=>RelayPost(i)+V.up*1.025f-V.forward*.024f;
    public sealed class CallSheet
    {
        public int dial,errors;
        public float left,jam,fix,lockout,repeat;
        public bool claimed;
        public bool Live=>left>0&&!claimed;
        public void Write(BinaryWriter w){
            w.Write((byte)dial);w.Write((byte)errors);w.Write(claimed);
            w.Write(left);w.Write(jam);w.Write(fix);w.Write(lockout);w.Write(repeat);
        }
        public void Read(BinaryReader r){
            dial=r.ReadByte();errors=r.ReadByte();claimed=r.ReadBoolean();
            left=r.ReadSingle();jam=r.ReadSingle();fix=r.ReadSingle();lockout=r.ReadSingle();repeat=r.ReadSingle();
            if(dial>=5||errors>3||!(left>=0&&left<=RelayLimit&&jam>=0&&jam<=9&&fix>=0&&fix<=6&&
                lockout>=0&&lockout<=1&&repeat>=0&&repeat<=14)||(claimed&&left>0))
                throw new InvalidDataException("Состояние ретранслятора");
        }
    }
    public CallSheet band=new();
    public int GoodDial=>(RouteRoll(77)>>3)%5;
    public int GoodPost=>(RouteRoll(81)>>4)%3;
    public const int CallPenalty=55;
    public int RelayPay=>580+(RouteRoll(94)>>2)%4*25-band.errors*CallPenalty;
    static readonly byte[] signatures={9,11,13,17,18,19,21,22,25,26,28,14};
    public int CallCode=>signatures[(RouteRoll(95)>>2)%signatures.Length];
    public int Wave(int index){
        int shift=(index+5-GoodDial)%5;
        if(shift==0)return CallCode;
        return CallCode^(1<<((shift+GoodPost)%5));
    }
    public int PostCode(int index)=>index==GoodPost?CallCode:CallCode^(1<<((index+2)%5));
    public int SignalLevel(int index)=>((index+5-GoodDial)%5) switch{1=>97,0=>82,2=>65,3=>39,_=>70};
    static readonly string[] calls={"Кедр","Иней","Сова","Лось","Скат","Крот"};
    public string CallSign=>calls[(RouteRoll(33)>>2)%calls.Length];
    public int BeatIndex=>Mathf.FloorToInt(time*2.2f);
    public float BeatPhase=>Mathf.Repeat(time*2.2f,1);
    public bool LitBeat(int code,int slot)=>slot>=0&&slot<5&&BeatIndex%7==slot&&BeatPhase<(LongBeat(code,slot)?.77f:.31f);
    public static bool LongBeat(int code,int index)=>(code&(1<<index))!=0;
    public static string Cadence(int code){
        string line="";
        for(int i=0;i<5;i++)line+=(i==0?"":" ")+(LongBeat(code,i)?"2":"1");
        return line;
    }
    // Only the operator's panel (or a nearby beacon) rings, and only while
    // the player is looking at it. Reuse the detector tick with two lengths.
    public int HeardCode(Crew p,out V origin){
        origin=RelayDesk+V.up*1.52f;
        if(!fieldOps||p==null||p.Dead||state!=Result.Live||band.claimed||
           band.jam>0||stations[3]<2||!DrawerOpen(3)||!p.Near(Mast,30))return 0;
        if(!band.Live)return p.Near(RelayDesk,3)&&RelayFixture(p)==Fixture.Relay?Wave(band.dial):0;
        int k=FacingPost(p);
        if(k<0)return 0;
        origin=RelayPost(k)+V.up*2.34f;
        return PostCode(k);
    }
    public bool OnRescueBand(Crew p)=>fieldOps&&state==Result.Live&&band.Live&&p!=null&&!p.Dead&&p.Near(Mast,62);
    public int FacingPost(Crew p){
        for(int i=0;i<RelayOffsets.Length;i++)
            if(Front(p,RelayPost(i),2.74f,.99f,.52f))return i;
        return -1;
    }
    Fixture RelayFixture(Crew p){
        if(!band.claimed&&Front(p,RelayDesk,2.69f,1.31f,.56f))return Fixture.Relay;
        return !band.claimed&&FacingPost(p)>=0?Fixture.Post:Fixture.None;
    }
    public float FinderLevel(Crew p){
        if(!OnRescueBand(p))return Strength(p);
        V delta=RelayPost(GoodPost)-p.p;
        float range=Flat(delta);
        float alignment=V.Dot(FlatDir(delta),Quaternion.Euler(0,p.yaw,0)*V.forward);
        return Mathf.Lerp(Mathf.InverseLerp(64,0,range)*(.2f+.8f*Mathf.Pow((alignment+1)*.5f,4)),1,Mathf.InverseLerp(5,2,range));
    }
    bool SweepRelay(int id,Crew p){
        if(Dimmed(id)||p.charge<2){Tell(id,Dimmed(id)?"Прибор заглушён":"Детектору нужно 2% заряда");return false;}
        if(band.jam>0){Tell(id,"Частота забита помехами");return false;}
        p.charge-=2;
        band.fix=Mathf.Max(band.fix,p.scanner?5:3);
        fieldDirty=true;
        Tell(id,"Пеленг передан бригаде","bell");
        return true;
    }
    void BadCall(int id,V origin){
        var m=band;
        m.jam=m.Live?5:8;m.fix=0;
        bool cost=m.errors<3;
        if(cost)m.errors++;
        fieldDirty=true;
        PlayHands(crew[id],Gesture.Press);
        News("Чужой позывной!"+(cost?"   −"+CallPenalty+" кр.":"")+"   /   Кто-то откликнулся в лесу","lure");
        BearNoise(id,11,origin);
        // Keep a present threat in the world. The radio cannot summon
        // duplicates, move a creature in sight, or cut its tell short.
        foreach(var h in horrors){
            if(!h.Active||Flat(h.pos-origin)>57)continue;
            if(h.mode==Hunt.Chase||h.mode==Hunt.Listen){
                h.noiseTarget=origin;h.investigate=3.1f;
                h.mark=origin;h.marked=true;h.lost=0;h.attention=5;
            }
            return;
        }
        var visitor=horrors[id];
        if(visitor.mode==Hunt.Dormant)TryEncounter(id,visitor,crew[id],mimic:true);
    }
    void UseRelay(int id,Crew p,Fixture f,Op op){
        var m=band;
        if(m.lockout>0)return;
        if(m.claimed)return;
        if(stations[3]<2){Tell(id,"Сначала подайте питание на вышку");return;}
        if(!DrawerOpen(3)){Tell(id,"В будке связи осталась лента с позывным");return;}
        if(m.jam>0){Tell(id,"Подождите, пока уйдут помехи");return;}
        if(f==Fixture.Post){
            if(op!=Op.Use)return;
            if(!m.Live){Tell(id,"Включите передатчик наверху");return;}
            int i=FacingPost(p);
            if(i<0)return;
            if(i!=GoodPost){BadCall(id,RelayPost(i));return;}
            if(!PlaceFind(RadioBox(i),PackageKind.Survey,RelayPay)){Tell(id,"Сначала освободите место для находок");return;}
            m.claimed=true;m.left=m.fix=m.repeat=0;
            fieldDirty=true;
            PlayHands(p,Gesture.Pull);
            News("Радиокейс   /   "+RelayPay+" кр.    Отнесите под навес","loot");
            return;
        }
        if(m.Live){
            if(op!=Op.AltUse||m.repeat>0)return;
            m.fix=6;m.repeat=14;fieldDirty=true;
            PlayHands(p,Gesture.Press);
            News("Пеленг на 6 секунд   /   "+PostNames[GoodPost],"bell");
            return;
        }
        if(op==Op.Use||op==Op.Brake){
            m.dial=(m.dial+(op==Op.Use?1:4))%5;
            m.lockout=.29f;fieldDirty=true;
            PlayHands(p,Gesture.Turn);Tell(id,"","latch");
            return;
        }
        if(op!=Op.AltUse)return;
        if(m.dial!=GoodDial){BadCall(id,RelayDesk);return;}
        m.left=RelayLimit;m.lockout=.63f;
        PlayHands(p,Gesture.Press);fieldDirty=true;
        News("Позывной принят   /   Ищите маяк детектором [9]","bell");
        BearNoise(id,8,RelayDesk);
    }
    void RelayTick(float dt){
        var m=band;
        m.jam=Mathf.Max(0,m.jam-dt);m.lockout=Mathf.Max(0,m.lockout-dt);
        m.fix=Mathf.Max(0,m.fix-dt);m.repeat=Mathf.Max(0,m.repeat-dt);
        if(!m.Live)return;
        float old=m.left;
        m.left=Mathf.Max(0,m.left-dt);
        if(old>12&&m.left<=12)News("Позывной пропадёт через 12 секунд","click");
        if(m.left>0)return;
        m.fix=m.repeat=m.jam=0;
        m.dial=(m.dial+2)%5;
        fieldDirty=true;
        News("Эфир затих   /   Повторите вызов с площадки вышки","click");
    }
}
