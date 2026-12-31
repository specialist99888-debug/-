using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // One shared experiment, three holds. There is no modal screen: the
    // operator can walk away and a second player can operate the bypass.
    public const float CultureHold=4.2f;
    public static V Lab=>District.Sites[4];
    public static readonly V StillOffset=new(-.08f,.051f,16.04f);
    public static readonly V JacketOffset=new(-3.62f,.051f,16.064f);
    public static readonly V TrayOffset=new(1.967f,.051f,16.04f);
    public static V Still=>Lab+StillOffset;
    public static V Bypass=>Lab+JacketOffset;
    public static V Ampoule=>Lab+TrayOffset+V.up*1.092f;
    public sealed class Culture
    {
        public int stage,faults,cells;
        public float gauge=50,hold,elapsed,lockout,relief,returnTime,trip;
        public bool running,convert,claimed;
        public bool Ready=>stage==3&&!claimed;
        public bool Ticking=>running||lockout>0||returnTime>0||trip>0;
        public void Write(BinaryWriter w){
            w.Write((byte)stage);w.Write((byte)faults);w.Write((byte)cells);
            w.Write(gauge);w.Write(hold);w.Write(elapsed);w.Write(lockout);
            w.Write(relief);w.Write(returnTime);w.Write(trip);
            w.Write((byte)((running?1:0)|(convert?2:0)|(claimed?4:0)));
        }
        public void Read(BinaryReader r){
            stage=r.ReadByte();faults=r.ReadByte();cells=r.ReadByte();
            gauge=r.ReadSingle();hold=r.ReadSingle();elapsed=r.ReadSingle();lockout=r.ReadSingle();
            relief=r.ReadSingle();returnTime=r.ReadSingle();trip=r.ReadSingle();
            int flags=r.ReadByte();
            running=(flags&1)!=0;convert=(flags&2)!=0;claimed=(flags&4)!=0;
            if(flags>7||stage>3||faults>3||cells>2||running&&(stage==3||trip>0)||claimed&&stage!=3||
                (cells>0&&(!claimed||!convert))||!(gauge>=0&&gauge<=100&&hold>=0&&hold<=CultureHold&&
                elapsed>=0&&elapsed<=7&&lockout>=0&&lockout<=2&&relief>=0&&relief<=8&&
                returnTime>=relief&&returnTime<=17&&trip>=0&&trip<=5))
                throw new InvalidDataException("Состояние культуры");
        }
    }
    public Culture culture=new();
    public int CulturePay=>885+((RouteRoll(51)>>4)%4)*35-85*culture.faults;
    public int CultureGoal{
        get{
            int step=Math.Min(2,culture.stage);
            bool coldFirst=((RouteRoll(62)>>4)&1)==0;
            int center=step==2?50:(step==0)==coldFirst?34:66;
            return center+((RouteRoll(134+step)>>3)%7)-3;
        }
    }
    public float CultureRadius=>culture.relief>0?11:8;
    public bool InBand=>Mathf.Abs(culture.gauge-CultureGoal)<=CultureRadius;
    public float FlowRate{
        get{
            bool filling=culture.elapsed<3.5f;
            if((RouteRoll(119+culture.stage)&16)!=0)filling=!filling;
            return (filling?1:-1)*(6.1f+culture.stage*1.13f)*(culture.relief>0?.37f:1);
        }
    }
    Fixture LabFixture(Crew p){
        if(culture.claimed)return Fixture.None;
        if(Front(p,Still,2.63f,1.235f,.58f))return Fixture.Still;
        return !culture.Ready&&Front(p,Bypass,2.64f,1.24f,.56f)?Fixture.Bypass:Fixture.None;
    }
    void SampleTrip(int id){
        var m=culture;
        m.running=false;m.trip=4;m.gauge=50;m.hold=m.elapsed=0;
        bool lost=m.faults<3;if(lost)m.faults++;
        fieldDirty=true;
        Attract(Still,id);
        News("Сброс давления"+(lost?"   −85 кр.":"")+"   /   Остерегайтесь шума","poweroff");
    }
    void UseLab(int id,Crew p,Fixture f,Op op){
        var m=culture;
        if(m.claimed)return;
        if(stations[4]!=2){Tell(id,"Подайте питание на анализатор");return;}
        if(f==Fixture.Bypass){
            if(op!=Op.Use||m.returnTime>0||m.Ready)return;
            m.relief=8;m.returnTime=17;fieldDirty=true;
            PlayHands(p,Gesture.Turn);News("Охлаждение   /   8 с замедленного потока","latch");
            return;
        }
        if(m.lockout>0||m.trip>0)return;
        if(m.Ready){
            if(op==Op.Brake||op==Op.Use){
                m.convert=!m.convert;m.lockout=.37f;fieldDirty=true;
                PlayHands(p,Gesture.Turn);Tell(id,"","dial");return;
            }
            if(op!=Op.AltUse)return;
            if(m.convert)m.cells=2;
            else if(!PlaceFind(Ampoule,PackageKind.Vessel,CulturePay)){
                Tell(id,"Сначала освободите место для находок");return;
            }
            m.claimed=true;fieldDirty=true;
            PlayHands(p,Gesture.Press);
            News(m.convert?"Два автономных разряда   /   Щит у генератора":
                "Капсула на лотке справа   /   "+CulturePay+" кр.   Не роняйте","loot");
            return;
        }
        if(op==Op.AltUse){
            m.running=!m.running;m.lockout=.4f;fieldDirty=true;
            PlayHands(p,Gesture.Press);Tell(id,m.running?"Держите стрелку в зелёной зоне":"Клапан закрыт   /   Циклы сохранены","latch");
            return;
        }
        if(!m.running)return;
        m.gauge=Mathf.Clamp(m.gauge+(op==Op.Use?9:-9),0,100);
        m.lockout=.248f;fieldDirty=true;
        PlayHands(p,Gesture.Turn);
        if(m.gauge<10||m.gauge>90)SampleTrip(id);
        else Tell(id,"","fuse");
    }
    void CultureTick(float dt){
        var m=culture;
        m.lockout=Mathf.Max(0,m.lockout-dt);m.trip=Mathf.Max(0,m.trip-dt);
        m.relief=Mathf.Max(0,m.relief-dt);m.returnTime=Mathf.Max(0,m.returnTime-dt);
        if(!m.running)return;
        int worker=-1;
        for(int i=0;i<Limit;i++){
            var p=crew[i];
            if(p!=null&&!p.Dead&&!Carrying(i)&&(p.p-Still).sqrMagnitude<3.62f*3.62f&&
               Touch(p,Still+new V(0,1.24f,-.58f))){worker=i;break;}
        }
        if(worker<0){
            m.running=false;fieldDirty=true;
            News("Клапан закрыт   /   Вернитесь к пульту в лаборатории","latch");return;
        }
        m.gauge=Mathf.Clamp(m.gauge+FlowRate*dt,0,100);
        m.elapsed=Mathf.Repeat(m.elapsed+dt,7);
        if(m.gauge<10||m.gauge>90){SampleTrip(worker);return;}
        m.hold=Mathf.Clamp(m.hold+(InBand?dt:-1.6f*dt),0,CultureHold);
        if(m.hold<CultureHold)return;
        m.stage++;m.hold=m.elapsed=0;fieldDirty=true;
        if(m.Ready){
            m.running=false;m.lockout=1.1f;
            News("Культура стабильна   /   Выберите награду на пульте","bell");
        }else{
            if(m.stage==2)Attract(Still,worker);
            News("Цикл "+m.stage+" / 3    Давление "+CultureGoal+"    "+(m.stage==2?"Насос шумит!":""),"lockon");
        }
    }
}
