using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    public int FirstTrail=>FirstLocker+District.Camps.Length;
    public int FirstMachine=>FirstTrail+Trails.Points.Length;
    public int FieldEnd=>RecoveryEnd;
    public ulong scavenged;
    public int courier=-1,meds,keyring,sawLoad=2;
    public float radioDelay,sawTime;
    public bool sawReady;
    public byte perks,wheels;
    public bool Perk(int i)=>(perks&(1<<i))!=0;
    public bool calibrated=>Perk(2);
    public bool transmitter=>Perk(3);
    public bool relay=>Perk(5);
    public bool Searched(int i)=>(scavenged&(1UL<<i))!=0;
    public bool Unlocked(int i)=>(keyring&(1<<i))!=0;
    public bool Emptied(int i)=>(keyring&(1<<(i+6)))!=0;
    public static readonly string[] Rewards={"Склад досок","Фонари или лебёдка","Усиленный боёк","Ложный вызов","Сыворотка","Резерв на 105 с"};
    public static readonly string[] MachineNames={
        "Распилить бревно","Забрать аккумулятор","Вскрыть рудную жилу","Направить антенну",
        "Выделить сыворотку","Повернуть левый вентиль","Повернуть правый вентиль","Вставить аккумулятор","Забрать доски"
    };
    public static int Area(int j)=>j<6?j:j==6?5:j==7?1:j==8?0:(j-9)%6;
    public static readonly V ArchiveOffset=new(24.6f,0,-20);
    public static V Machine(int j){
        V origin=District.Sites[Area(j)];
        return origin+(j switch{
            0=>new V(-10,0,.99f),1=>new V(0,.27f,21.4f),2=>new V(-3,0,3.8f),
            3=>new V(-7,0,-3.3f),4=>new V(-10.5f,0,1.4f),
            5=>new V(-13,0,4),6=>new V(13,0,4),7=>new V(14,.27f,14.794f),
            8=>new V(-3,0,.9f),_=>ArchiveOffset+V.forward*(j<15?-3.1f:2.1f)
        });
    }
    public int Extra(int site,Crew p){
        if(site==1)return Perk(1)?-1:courier<0?1:courier==System.Array.IndexOf(crew,p)?7:-1;
        if(site<0||stations[site]!=2)return -1;
        if(site==0)return mill.power||mill.load>0?-1:sawReady?8:0;
        if(Perk(site))return -1;
        if(site==5&&(wheels&1)!=0)return 6;
        return site;
    }
    public int FieldJob(Crew p){
        if(courier>=0&&crew[courier]==p)return ByWinch(p)||(Machine(7)-p.p).sqrMagnitude<2.8f*2.8f&&ReachMachine(p,7)?FirstMachine+7:-1;
        if(AtSwitch(p))return SurgeTask;
        int i=Trails.Near(p.p,2.7f);
        if(i>=0&&!Searched(i)){
            V target=Trails.At(i);
            if(Mathf.Abs(p.p.y-target.y)<1.9f&&Facing(p,target)&&Touch(p,target+V.up*.837f,.248f))return FirstTrail+i;
        }
        int site=District.Site(p.p);
        if(site<0)return -1;
        bool Near(int j)=>(Machine(j)-p.p).sqrMagnitude<2.8f*2.8f;
        if(!Unlocked(site)&&Near(9+site)){
            V door=Machine(9+site);
            if(p.p.z<door.z&&Facing(p,door)&&Touch(p,door+new V(.76f,1.37f,-.31f)))return FirstMachine+9+site;
        }
        if(Unlocked(site)&&!Emptied(site)&&Near(15+site)){
            V safe=Machine(15+site),offset=p.p-safe;
            if(offset.z<.76f&&Mathf.Abs(offset.x)<2.31f&&Facing(p,safe)&&
               Touch(p,safe+new V(0,1.137f,-.583f)))return FirstMachine+15+site;
        }
        int index=Extra(site,p);
        if(index>=0&&Near(index)&&ReachMachine(p,index))return FirstMachine+index;
        return -1;
    }
    // Receiver alignment needs the full compass even when the player turns
    // away from the radio. A wall still cuts off the signal panel.
    bool ReachMachine(Crew p,int index){
        V m=Machine(index);
        return (index==3||Facing(p,m))&&Touch(p,m+V.up*(index==5||index==6?1.34f:1.04f),.27f);
    }
    public int FieldTool(int work){
        if(work<FirstMachine)return Trails.Tool[Trails.Type(work-FirstTrail)];
        return (work-FirstMachine) switch{2=>6,4=>7,_=>-1};
    }
    public float FieldTime(int work)=>work>=FirstPack?.9f:work>=FirstAid?AidTime:work==SurgeTask?.74f:work==FreightTask?CaseLift:work<FirstMachine?1.9f:(work-FirstMachine) switch{
        0=>1.15f,1=>1,2=>4.35f,3=>2.8f,4=>3.7f,5 or 6=>2.4f, _=>.8f
    };
    public string FieldName(int work){
        if(work>=FirstAid)return work>=FirstPack?"Спасти груз":"Оказать помощь";
        if(work==SurgeTask)return "Разряд периметра";
        if(work==FreightTask)return "Взяться за рукояти";
        if(work<FirstMachine)return Trails.Names[Trails.Type(work-FirstTrail)];
        int j=work-FirstMachine;
        return j>=15?"Сейф начальника":j>=9?"Служебное помещение":MachineNames[j];
    }
    public int Bearing=>day==1?313:day==2?81:184;
    public string Condition(Crew p,int job){
        if(job>=FirstAid)return CanRecover(p,job)?"":"Подойдите ближе";
        if(job==SurgeTask)return SurgeLock();
        if(job<FirstMachine)return "";
        int j=job-FirstMachine;
        if((j==1||j==8)&&p.task!=job){
            foreach(var other in crew)if(other!=null&&other!=p&&!other.Dead&&other.task==job)
                return "Напарник уже забирает груз";
        }
        if(j>=9&&j<15&&stations[j-9]!=2&&keyring<4096)return "Нужна карта доступа или питание объекта";
        if(j==0){
            if(sawTime>0)return "Идёт распил   "+Mathf.CeilToInt(sawTime)+" с";
            if(sawLoad==0&&p.timber<1)return "Принесите дрова с жёлтой меткой";
        }
        if(j==3&&Mathf.Abs(Mathf.DeltaAngle(p.yaw,Bearing))>9)
            return (Mathf.DeltaAngle(p.yaw,Bearing)>0?"Вправо":"Влево")+" до "+Bearing+"°   /   сигнал "+Mathf.RoundToInt((1-Mathf.Abs(Mathf.DeltaAngle(p.yaw,Bearing))/180)*100)+"%";
        if(j==4&&p.Lamp)return "Проба разрушается на свету";
        if(j==4&&p.load[4]==0)return "Нужна биопроба с грибов";
        return "";
    }
    void FieldTick(float dt){
        WorksTick(dt);
        if(courier>=0&&(crew[courier]==null||crew[courier].Dead||!crew[courier].Near(District.Sites[1],65)))courier=-1;
        surge=Mathf.Max(0,surge-dt);
        radioDelay=Mathf.Max(0,radioDelay-dt);
        if(sawTime>0&&(sawTime=Mathf.Max(0,sawTime-dt))==0){
            sawReady=true;News("Лесопилка   /   Доски на выходе линии","bell");
        }
    }
    void FinishField(int id,Crew p,int work){
        if(Condition(p,work)!="")return;
        if(work==SurgeTask){PulseFence();return;}
        if(work<FirstMachine){
            int spot=work-FirstTrail;
            if(Searched(spot))return;
            scavenged|=1UL<<spot;
            string msg="";
            switch(Trails.Type(spot)){
                case 0:steel+=2;msg="Две детали на склад";break;
                case 1:case 4:
                    keyring+=4096;msg="Карта служебных помещений";
                    Refill(p,4,3,0);
                    break;
                case 2:Lure(Trails.At(spot),id);p.signal=8;p.receiver=0;msg="Запущен ложный сигнал";break;
                case 3:cash+=110;Attract(p.p,id);msg="Самородок   +110 кр.";break;
                case 5:boards+=3;msg="Уцелевшие доски   +3";break;
                case 6:meds++;msg="Бинты   /   H";break;
            }
            Tell(id,msg,Trails.Type(spot)==2?"lure":"loot");return;
        }
        int j=work-FirstMachine;
        int site=Area(j);
        if(j>=15){
            if(Emptied(site))return;
            keyring|=1<<(site+6);
            boards++;steel++;meds++;Refill(p,6,5,1);
            News(District.Names[site]+"   /   Найдены боезапас и аптечка","loot");return;
        }
        if(j>=9){
            if(stations[site]!=2)keyring-=4096;
            keyring|=1<<site;Tell(id,"Замок открыт","repair");return;
        }
        switch(j){
            case 0:
                if(sawLoad>0)sawLoad--;
                else{p.load[0]--;p.timber--;p.cargo--;p.haul-=p.premiumWood>0?60:30;if(p.premiumWood>0)p.premiumWood--;}
                sawTime=9;Attract(Machine(0),id);Tell(id,"Ролики пошли","saw");return;
            case 8:boards+=5;sawReady=false;break;
            case 1:courier=id;Tell(id,"Батарея   /   Фонари на востоке или кран у лодки","repair");return;
            case 7:SupplyPier(p,id);return;
            case 2:Attract(p.p,id);steel+=3;break;
            case 3:radioDelay=0;break;
            case 4:p.load[4]--;p.cargo--;p.haul-=ResinField.Prices[4];meds+=4;break;
            case 5:wheels=1;Tell(id,"Уровень падает   /   Восточный затвор","crash");return;
            case 6:wheels=3;fuel=100;break;
        }
        perks|=(byte)(1<<site);
        News(site==0?"Пять досок на складе":Rewards[site]+"   /   "+District.Names[site],"upgrade");
    }
}
