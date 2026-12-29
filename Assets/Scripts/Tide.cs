using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    public sealed class Tide
    {
        public int digit,accepted;
        public float lockout,haul;
        public bool winch,running,called,delivered;
        internal int operatorId;
        public int Stage=>delivered?3:haul>=2?2:haul>=1?1:0;
        public float HookHeight=>Mathf.Lerp(.697f,3.291f,Mathf.Min(haul,3-haul));
        public float HookZ=>Mathf.Lerp(-6.19f,-3.39f,haul-1);
        public void WriteTo(BinaryWriter w){
            w.Write((byte)(digit+accepted*8+(winch?32:0)+(running?64:0)+(delivered?128:0)));
            w.Write(haul);w.Write(called);
        }
        public void ReadFrom(BinaryReader r){
            int a=r.ReadByte();digit=a&7;accepted=a>>3&3;
            winch=(a&32)>0;running=(a&64)>0;delivered=(a&128)>0;
            haul=r.ReadSingle();called=r.ReadBoolean();
            if(digit>5||accepted>2||!(haul>=0&&haul<=3)||delivered&&haul!=3||running&&delivered||
               !winch&&(haul>0||running))throw new InvalidDataException("Состояние причала");
        }
    }
    public Tide tide=new();
    public static V Wharf=>District.Sites[1];
    public static readonly V DockMotor=new(-4.029f,.27f,-1.92f);
    public static readonly V BoatTag=new(-6.297f,.675f,-3.39f);
    public static readonly V[] Huts={new(-14,.27f,5.48f),new(0,.27f,19),new(14,.27f,12)};
    public static readonly string[] HutNumbers={"12","07","26"};
    public static readonly string[] HouseNames={"Западный дом 12","Часовня 07","Восточный дом 26"};
    public static V Strongbox(int house)=>Huts[house]+new V(house==2?2.267f:-2.267f,0,2.785f);
    public int MarkedHouse=>(RouteRoll(165)>>3)%3;
    public int Combination(int digit)=>1+(RouteRoll(173+digit)>>4)%5;
    public string PhotoCode=>Combination(0).ToString()+Combination(1);
    public string PhotoHint=>HouseNames[MarkedHouse]+"    Код "+PhotoCode;
    public string Clue(int s)=>s==1&&DrawerOpen(s)?PhotoHint:Tips[s];
    public int CaseReward=>395+(RouteRoll(172)>>4)%6*31;
    public int SalvagePay=>735+(RouteRoll(87)>>4)%4*55;
    public bool PierOn=>Perk(1)&&!tide.winch;
    public bool ByWinch(Crew p)=>Front(p,Wharf+DockMotor,2.62f,1.14f,.59f);
    public bool WinchHandoff=>courier>=0&&crew[courier]!=null&&ByWinch(crew[courier])&&Transferred(7);
    public int HutAt(Crew p){
        for(int i=0;i<3;i++)if(Front(p,Wharf+Strongbox(i),2.71f,1.14f,.527f))return i;
        return -1;
    }
    Fixture ShoreFixture(Crew p){
        if(ByWinch(p))return Fixture.Winch;
        if(HutAt(p)>=0)return Fixture.Trunk;
        return Fixture.None;
    }
    void UseVillage(int id,Crew p,Fixture at,Op op){
        var m=tide;
        if(op==Op.Brake){
            if(at==Fixture.Winch&&m.running){m.running=false;Tell(id,"Тормоз затянут","lock");}
            return;
        }
        if(m.lockout>0)return;
        if(at==Fixture.Trunk){
            if(!DrawerOpen(1)){Tell(id,"Код у связиста   /   Поищите снимок в будке у входа");return;}
            if(HutAt(p)!=MarkedHouse){Tell(id,"Другой дом   /   "+PhotoHint,"cloth");return;}
            if(m.accepted==2){Tell(id,"Сейф открыт");return;}
            m.lockout=.278f;
            if(op==Op.Use){m.digit=(m.digit+1)%6;PlayHands(p,Gesture.Turn);Tell(id,"","dial");return;}
            if(m.digit!=Combination(m.accepted)){
                Tell(id,"Замок не поддаётся   /   На снимке "+PhotoCode,"snap");return;
            }
            if(m.accepted==1&&!PlaceFind(Wharf+Strongbox(MarkedHouse)+new V(0,1.242f,-.049f),PackageKind.Post,CaseReward)){
                Tell(id,"Освободите место для тары");return;
            }
            PlayHands(p,Gesture.Unlock);m.digit=0;
            if(++m.accepted==2)AwardSite(1);else Tell(id,"Ещё одна цифра","latch");
            return;
        }
        if(!m.winch){Tell(id,PierOn?"Батарея питает причал":"Аккумулятор в часовне, под часами");return;}
        if(m.delivered){Tell(id,"Лодка опустела");return;}
        if(!m.running&&(op==Op.AltUse)!=(m.Stage==1)){
            Tell(id,m.Stage==1?"R   Переведите тележку на причал":m.Stage==0?"E   Сначала поднимите крюк":"E   Опустите груз","click");return;
        }
        PlayHands(p,Gesture.Pull);
        m.running=!m.running;m.lockout=.42f;m.operatorId=id;
        if(!m.running){Tell(id,"Тормоз затянут. На воде тихо","lock");return;}
        News(m.Stage==0?"Груз пошёл! За шумом лебёдки не слышно воды":m.Stage==1?
            "Тележка идёт к причалу":"Освободите место под краном","boatWind");
        BearNoise(id,6,Wharf+DockMotor);
    }
    void SupplyPier(Crew p,int id){
        courier=-1;perks|=2;
        if(ByWinch(p)){
            tide.winch=true;News("Батарея у лебёдки. Фонари не включатся","latch");
        }else{
            cell=true;
            News("Причал под током. Моль летит к фонарям","fuse");
            PierEncounter(id,false);
        }
    }
    void VillageTick(float dt){
        var m=tide;m.lockout=Mathf.Max(0,m.lockout-dt);
        if(!m.running)return;
        int id=m.operatorId;
        if(crew[id]==null||crew[id].Dead||!crew[id].Near(Wharf+DockMotor,4.7f)){
            id=-1;
            for(int i=0;i<Limit;i++)if(crew[i]!=null&&!crew[i].Dead&&crew[i].Near(Wharf+DockMotor,4.7f)){id=i;break;}
            if(id<0){m.running=false;return;}
            m.operatorId=id;
        }
        int stop=m.Stage+1;
        m.haul=Mathf.Min(stop,m.haul+dt/(stop==2?12:9));
        if(!m.called&&m.haul>.22f){
            m.called=true;
            News("Всплеск у борта   /   Заглушите лебёдку и отойдите от воды","boatWake");
            PierEncounter(id,true);
        }
        if(m.haul<stop)return;
        m.running=false;m.lockout=.36f;
        if(stop<3){Tell(-1,stop==1?"Крюк вверху   /   R   На причал":"Над настилом   /   E   Вниз","latch");return;}
        if(!PlaceFind(Wharf+BoatTag,PackageKind.Diving,SalvagePay)){
            m.haul=2.98f;Tell(id,"Освободите место для тары");return;
        }
        m.delivered=true;
        News("Посылка на причале    "+SalvagePay+" кр.    /    Вдвоём быстрее","boatLand");
    }
    bool ExposedToWater(Crew p){
        if(Bog(p.p))return true;
        V d=p.p-Wharf;
        return tide.running&&d.x>-9.1f&&d.x< -2.25f&&d.z> -5.15f&&d.z< -2.28f;
    }
    bool UnderLamp(Crew p){
        if(p.Lamp)return true;
        if(!PierOn||!p.Near(Wharf,34))return false;
        foreach(V v in Huts)if(p.Near(Wharf+v,4.3f))return true;
        V d=p.p-Wharf;return Mathf.Abs(d.x)<3.05f&&d.z> -24.8f&&d.z<12.5f;
    }
    void PierEncounter(int id,bool drowned){
        var h=horrors[id];
        if(h.Active||h.mode==Hunt.Collapse)return;
        var target=crew[id];
        for(int i=0;i<6;i++){
            // A lamp wakes a moth outside the eastern door. The hook
            // surfaces on the open-water side, never under a floor.
            V v=Wharf+(drowned?new V(-4.03f-i*.511f,0,-10.07f-i*.64f):
                new V(13.9f+Mathf.Sin(i)*.78f,0,4.48f-.879f*i));
            v=drowned?District.Ground(v):v+V.up*.27f;
            if(drowned&&!Bog(v)||TooCloseToWall(v,drowned?.92f:1.75f))continue;
            bool clear=true;
            foreach(var p in crew)if(p!=null&&p.Near(v,4.45f))clear=false;
            if(!clear)continue;
            h.species=drowned?Species.Drowned:Species.Moth;
            h.pos=v;h.yaw=Heading(target.p-v);h.hp=drowned?113:54;h.focus=id;h.visits++;
            h.quiet=h.attention=h.fear=h.age=h.blocked=h.impact=h.revenge=h.investigate=0;
            h.Set(Hunt.Surface,2.31f);return;
        }
    }
}
