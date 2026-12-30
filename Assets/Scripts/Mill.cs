using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    public static V MillStop=>District.Sites[0]+new V(-1.89f,0,-1.7f);
    public static V Outfeed(int slot)=>District.Sites[0]+new V(-5.94f+slot*1.63f,.455f,-5.27f);
    public const float Stroke=4.18f;
    public const int Turns=9,MillLoads=3;
    public int PinGoal=>1+(RouteRoll(37)>>4)%5;
    public bool Belt=>(RouteRoll(51)&32)!=0;
    public int MillPay(int index)=>365+35*((RouteRoll(61+index)>>4)%4)+index*45;
    public sealed class Mill
    {
        public int pin,cranks,boxes,gear=2,detent;
        public float load,heat,cooldown,pulse,rpm,lockout;
        public bool power,clicked;
        // Only the authority chooses a witness for an audible warning.
        internal float alarm,abandoned;
        internal int last=-1,encounter=-1;
        public bool Safe=>pulse<=.85f;
        public bool Exhausted=>boxes>=MillLoads;
        public bool Turning=>power||pulse>.85f;
        public float Feed=>power?load:Mathf.Max(load,cranks/(float)Turns);
        public void WriteTo(BinaryWriter w){
            w.Write((byte)(pin+cranks*8));w.Write((byte)(boxes+gear*4+(power?16:0)+(clicked?32:0)));
            w.Write((byte)detent);w.Write(load);w.Write(heat);
            w.Write((byte)Mathf.RoundToInt(cooldown*10));
            w.Write((byte)Mathf.RoundToInt(pulse*60));
            w.Write((byte)Mathf.RoundToInt(rpm*100));
        }
        public void ReadFrom(BinaryReader r){
            int a=r.ReadByte(),b=r.ReadByte();
            pin=a&7;cranks=a>>3;boxes=b&3;gear=(b>>2)&3;power=(b&16)!=0;clicked=(b&32)!=0;
            detent=r.ReadByte();load=r.ReadSingle();heat=r.ReadSingle();
            cooldown=r.ReadByte()*.1f;pulse=r.ReadByte()/60f;rpm=r.ReadByte()*.01f;
            if(pin>5||cranks>Turns||gear<1||b>=64||detent>3||!(load>=0&&load<=1&&heat>=0&&heat<=1)
                ||cooldown>11||pulse>Stroke+.02f||rpm>1.01f)throw new InvalidDataException("Подача лесопилки");
        }
    }
    public Mill mill=new();
    public int MillTarget{
        get{
            // Each length of knotty timber has a different sequence. Adjacent
            // bands never match so one unattended gear cannot finish a load.
            int lead=(RouteRoll(91+mill.boxes)>>2)%3;
            int way=(RouteRoll(107+mill.boxes)&64)==0?1:2;
            return 1+(lead+way*mill.detent)%3;
        }
    }
    public float MillCycle=>sawTime>0?1-sawTime/9:mill.Feed;
    void UseMill(int id,Crew p,Fixture at,Op op){
        var m=mill;
        if(at==Fixture.MillBrake||op==Op.Brake){
            if(m.power){
                PlayHands(p,Gesture.Press);
                BrakeMill(false);
            }else Tell(id,"Привод отключён","click");
            return;
        }
        if(m.lockout>0)return;
        if(at==Fixture.MillPin){
            if(p.tool!=5){Tell(id,"Нужен гаечный ключ   [6]");return;}
            m.lockout=.33f;
            if(op==Op.Use){
                m.pin=(m.pin+1)%6;PlayHands(p,Gesture.Repair);
                Tell(id,"",m.pin==PinGoal?"latch":"click");return;
            }
            if(m.pin!=PinGoal){Tell(id,"Совместите риску с зелёной меткой","snap");return;}
            PlayHands(p,Gesture.Repair);
            stations[0]=1;
            News(Belt?"Ремень натянут. У пульта выберите подачу":"Ролик освобождён. Ручной ход тихий, мотор выдаст больше","repair");
            return;
        }
        if(stations[0]==0){Tell(id,Belt?"Слева ослаб привод   /   Нужен ключ":"Слева заклинило ролик   /   Нужен ключ");return;}
        if(m.Exhausted){Tell(id,"Партия готова   /   Ящики у жёлтой разметки");return;}
        if(sawTime>0||sawReady){Tell(id,"Освободите линию от досок");return;}
        if(m.cooldown>0){Tell(id,"Тепловое реле   /   Подождите "+Mathf.CeilToInt(m.cooldown)+" с");return;}
        m.last=id;
        if(m.power){
            int change=op==Op.Use?1:-1;
            m.gear=Mathf.Clamp(m.gear+change,1,3);
            m.lockout=.16f;PlayHands(p,Gesture.Turn);Tell(id,"","click");return;
        }
        if(op==Op.AltUse){
            m.lockout=.5f;m.power=true;m.detent=Mathf.Min(3,(int)(m.load*4));
            if(m.alarm<=0)m.alarm=4.5f;
            m.abandoned=0;
            m.pulse=0;
            PlayHands(p,Gesture.Pull);
            News("Мотор слышно в лесу    /    Подберите подачу   [G] Стоп","saw");
            BearNoise(id,7,Machine(0));
            return;
        }
        if(m.boxes>0){Tell(id,"Ручная партия закончилась   /   Для следующей нужен мотор");return;}
        if(!m.Safe){Tell(id,"Дайте маховику вернуться на зелёный","click");return;}
        m.pulse=Stroke;m.cranks++;m.lockout=.44f;
        m.load=Mathf.Max(m.load,m.cranks/(float)Turns);
        PlayHands(p,Gesture.Wheel);Tell(id,"","latch");
        if(m.cranks>=Turns)ReleaseTimber();
    }
    void BrakeMill(bool trip){
        var m=mill;m.power=false;m.lockout=.52f;m.cooldown=trip?9:.9f;
        if(m.encounter>=0){
            var h=horrors[m.encounter];
            if(h.species==Species.Rattle&&h.Active&&h.revenge<=0){
                h.attention=Mathf.Min(h.attention,1.35f);h.investigate=0;
            }
        }
        News(trip?"Перегрев! Сработало реле. Подача сохранена":"Мотор заглушён   /   Отходите тихо","millBrake");
    }
    void ReleaseTimber(){
        var m=mill;
        if(m.Exhausted)return;
        int price=MillPay(m.boxes);
        if(!PlaceFind(Outfeed(m.boxes),PackageKind.Timber,price)){
            m.power=false;m.cranks=Turns-1;m.load=.995f;
            Tell(m.last,"Нет свободной тары. Отнесите груз на склад");return;
        }
        bool first=stations[0]!=2;
        m.boxes++;m.load=0;m.cranks=m.detent=0;m.pulse=0;
        if(m.Exhausted)BrakeMill(false);
        if(first)AwardSite(0);
        else News("Ящик "+m.boxes+" / "+MillLoads+"   "+price+" кр.   /   Заберите груз с поддонов","millDrop");
        if(m.last>=0&&crew[m.last]!=null)Tell(m.last,"Брус   "+price+" кр.    /    На поддоне","latch");
    }
    void MillTick(float dt){
        var m=mill;
        m.lockout=Mathf.Max(0,m.lockout-dt);m.pulse=Mathf.Max(0,m.pulse-dt);
        m.cooldown=Mathf.Max(0,m.cooldown-dt);
        m.rpm=Mathf.MoveTowards(m.rpm,m.power?.53f+.15f*m.gear:0,dt*1.52f);
        if(!m.power){m.heat=Mathf.Max(0,m.heat-dt*.119f);return;}
        V source=Machine(0);
        int nearest=-1;float distance=25;
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null||p.Dead)continue;
            float d=Flat(p.p-source);
            if(d<distance){nearest=i;distance=d;}
        }
        m.abandoned=nearest>=0?0:m.abandoned+dt;
        if(m.abandoned>=3){BrakeMill(false);return;}
        if(m.clicked&&nearest>=0&&m.encounter>=0){
            var active=horrors[m.encounter];
            if(active.Active&&active.species==Species.Rattle&&active.mode!=Hunt.Retreat)
                active.attention=Mathf.Max(active.attention,1.3f);
        }
        if(!m.clicked&&nearest>=0&&(m.alarm-=dt)<=0){
            m.clicked=true;
            News("Щелчки у цеха   /   Заглушите мотор или прикройте оператора","millSnap");
            Attract(source,nearest);
            for(int i=0;i<Limit;i++)
                if(horrors[i].Active&&horrors[i].species==Species.Rattle&&Flat(horrors[i].pos-source)<52){
                    m.encounter=i;break;
                }
        }
        int error=Mathf.Abs(m.gear-MillTarget);
        m.heat=Mathf.Clamp01(m.heat+dt*(error==0?-.19f:error==1?.186f:.29f));
        if(m.heat>=1){BrakeMill(true);return;}
        if(error!=0)return;
        m.load=Mathf.Min(1,m.load+dt*.0501f);
        int band=Mathf.Min(3,(int)(m.load*4));
        if(m.detent!=band){
            m.detent=band;Tell(-1,"","millKnock");
        }
        if(m.load>=1)ReleaseTimber();
    }
}
