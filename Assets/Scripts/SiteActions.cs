using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

// World controls stay in the scene. The player can turn around and run or
// fire at any time. No client chooses a location, a reward, or a target.
public sealed partial class Contract
{
    public enum Fixture:byte { None, Drawer, MillPin, MillDriver, MillBrake, Fuses, Lift, Geode, Core, Release, Trunk, Winch, Relay, Post, Still, Bypass, Selector, DamLock }
    public static bool HasWorkshop(int site)=>(uint)site<=2;
    public static readonly V[] DeskAt={new(1.97f,0,1.58f),new(3.683f,.27f,-11),new(-2.39f,0,-2.36f),new(-10.41f,0,-1.92f),new(4.036f,.051f,16.04f),new(14.619f,Gallery,-13.477f)};
    public byte instructions,drawers,emptiedDrawers;
    readonly float[] drawerDelay=new float[6];
    public bool DrawerOpen(int s)=>(drawers&(1<<s))!=0;
    public bool DrawerLooted(int s)=>(emptiedDrawers&(1<<s))!=0;
    public bool Knows(int s)=>(instructions&(1<<s))!=0;
    public int DrawerPrice(int s)=>45+10*((RouteRoll(43+s)>>4)%5);
    public static readonly string[] Tips={
        "У пилы щёлкает? Глуши мотор и иди тихо.",
        "Батарея под часами. Фото на причале.",
        "Без тока идите на юг. Лестница за засовом.",
        "Наверху сверьте ритм. Громкий сигнал врёт.",
        "Клапан слева замедляет поток на 8 секунд.",
        "Пульт справа. Второй насос даст ещё 9 секунд."
    };
    public V ServiceDesk(int s)=>District.Sites[s]+DeskAt[s];
    public bool Front(Crew p,V place,float reach=2.74f,float height=1.28f,float lip=.53f){
        V d=place-p.p;
        if(d.sqrMagnitude>reach*reach||d.z<lip-.05f||Mathf.Abs(d.y)>1.24f)return false;
        V contact=place+new V(0,height,-lip);
        V sight=contact-AtEyes(p);
        return (sight.sqrMagnitude<.36f||V.Dot(p.Aim,sight.normalized)>.52f)&&
            Facing(p,place)&&Touch(p,contact);
    }
    public Fixture FixtureAt(Crew p){
        if(p==null||p.Dead||Airborne||gathering||state!=Result.Live||p.panel!=PanelKind.None)return Fixture.None;
        int site=District.Site(p.p);
        if(!HasWorkshop(site)&&!(fieldOps&&(site>=3&&site<=5)))return Fixture.None;
        if(Front(p,ServiceDesk(site),2.51f,.98f,DrawerOpen(site)?Mathf.Clamp(ServiceDesk(site).z-p.p.z-.01f,.57f,1.02f):.57f))return Fixture.Drawer;
        if(site==1)return ShoreFixture(p);
        if(site==2)return MineFixture(p);
        if(site==3)return RelayFixture(p);
        if(site==4)return LabFixture(p);
        if(site==5)return CanalFixture(p);
        if(site==0){
            if(Front(p,MillStop,2.25f,1.32f,.27f))return Fixture.MillBrake;
            var a=District.Sites[0]+Outposts.Station(0,0);
            var b=District.Sites[0]+Outposts.Station(0,1);
            if(stations[0]==0&&Front(p,a))return Fixture.MillPin;
            if(Front(p,b))return Fixture.MillDriver;
        }
        return Fixture.None;
    }
    public bool TakesAlt(Crew p){
        var at=FixtureAt(p);
        return at==Fixture.MillDriver||at==Fixture.MillPin||at==Fixture.Fuses||at==Fixture.Core||at==Fixture.Lift||at==Fixture.Trunk||at==Fixture.Winch||at==Fixture.Relay||at==Fixture.Still||at==Fixture.Selector;
    }
    bool UseFixture(int id,Crew p,Op op){
        if(op!=Op.Use&&op!=Op.AltUse&&op!=Op.Brake)return false;
        if(p.task>=0||Carrying(id)||Dragged(id)||RecoveryNear(p))return false;
        var at=FixtureAt(p);
        if(at==Fixture.None)return false;
        bool afterPing=(at==Fixture.Post||at==Fixture.Relay)&&p.tool==Finder&&p.device;
        if(p.reload>0||p.cool>.03f&&!afterPing||p.cycling)return true;
        if(afterPing)p.device=false;
        int s=District.Site(p.p);
        if(at==Fixture.Drawer){
            if(op!=Op.Use||drawerDelay[s]>0)return true;
            if(!DrawerOpen(s)){
                drawers|=(byte)(1<<s);instructions|=(byte)(1<<s);drawerDelay[s]=.62f;
                PlayHands(p,Gesture.Pull);
                if(s==1&&stations[1]==0)stations[1]=1;
                News(District.Names[s]+"   /   "+Clue(s),"latch");
            }else if(!DrawerLooted(s)){
                if(p.cargo>=p.Capacity){Tell(id,"Освободите одно место");return true;}
                emptiedDrawers|=(byte)(1<<s);
                p.oddments++;p.cargo++;p.haul+=DrawerPrice(s);meds++;
                PlayHands(p,Gesture.Search);
                Tell(id,"Бинт в аптечку    /    Припасы   +"+DrawerPrice(s)+" кр.","loot");
            }else Tell(id,Clue(s),"cloth");
            return true;
        }
        if(s==0)UseMill(id,p,at,op);
        if(s==1)UseVillage(id,p,at,op);
        if(s==2)UsePit(id,p,at,op);
        if(s==3)UseRelay(id,p,at,op);
        if(s==4)UseLab(id,p,at,op);
        if(s==5)UseCanal(id,p,at,op);
        return true;
    }
    void AwardSite(int site){
        if(stations[site]==2)return;
        stations[site]=2;
        cash+=200;
        News(District.Names[site]+"   +200 кр.   /   "+Benefits[site],"horn");
    }
    void WorksTick(float dt){
        if(pit.Busy||pit.Guard||pit.lockout>0)PitTick(dt);
        if(state!=Result.Live){
            mill.power=tide.running=false;
            if(FieldRunning){
                culture.running=false;culture.trip=culture.returnTime=culture.relief=culture.lockout=0;
                sluice.start=sluice.left=sluice.flood=sluice.delay=sluice.reset=0;
                band.left=band.jam=band.fix=band.lockout=band.repeat=0;
                fieldDirty=true;
            }
            return;
        }
        for(int i=0;i<drawerDelay.Length;i++)drawerDelay[i]=Mathf.Max(0,drawerDelay[i]-dt);
        MillTick(dt);VillageTick(dt);RelayTick(dt);CultureTick(dt);CanalTick(dt);
    }
    void ClearWorks(){
        drawers=emptiedDrawers=0;Array.Clear(drawerDelay,0,drawerDelay.Length);
        mill=new Mill();pit=new Pit();tide=new Tide();band=new CallSheet();culture=new Culture();sluice=new Sluice();fieldDirty=true;
        Outposts.SyncCage(this);Outposts.SyncField(this);
    }
    void WriteWorks(BinaryWriter w){
        w.Write(instructions);w.Write(drawers);w.Write(emptiedDrawers);
        mill.WriteTo(w);pit.WriteTo(w);tide.WriteTo(w);
    }
    void ReadWorks(BinaryReader r){
        instructions=r.ReadByte();drawers=r.ReadByte();emptiedDrawers=r.ReadByte();
        if((emptiedDrawers&~drawers)!=0||drawers>63||instructions>63)throw new InvalidDataException("Содержимое тумбы");
        mill.ReadFrom(r);pit.ReadFrom(r);tide.ReadFrom(r);
    }
}
