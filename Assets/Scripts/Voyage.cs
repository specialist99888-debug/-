using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    public const float Landing=5;
    public const int FinalTier=10000;
    public const float Cruise=68f,Cabin=5.4f;
    public enum Vote:byte { None, Extract, Renew }
    public enum FlightPhase:byte { Forest, Chart, Descending, Climbing, Receipt }
    public FlightPhase flight;
    public bool Airborne=>flight!=FlightPhase.Forest;
    public bool Planning=>flight==FlightPhase.Chart;
    public bool Assessing=>flight==FlightPhase.Receipt;
    public bool Transit=>flight==FlightPhase.Descending||flight==FlightPhase.Climbing;
    public float passage;
    public float Altitude=>flight switch {
        FlightPhase.Chart or FlightPhase.Receipt=>Cruise,
        FlightPhase.Descending=>Cruise*Mathf.SmoothStep(1,0,passage/Landing),
        FlightPhase.Climbing=>Cruise*Mathf.SmoothStep(0,1,passage/Landing),
        _=>state==Result.Evacuation?Mathf.Pow(Mathf.Max(0,1-time/Landing),2)*25:0
    };
    public static V DeckSeat(int id)=>new((id%3-1)*1.27f,3.285f,-21.95f+(id/3)*1.24f);
    public readonly Vote[] ballot=new Vote[Limit];
    public int serviceBonus,previousKills,passengers,stranded,clearances;
    public ushort archiveNotes;
    public int ShiftNumber=>DaysPerQuota*(cycle-1)+day;
    public int SigningBonus=>190+Math.Min(16,cycle-1)*65+70*(peak-1);
    public int NextBonus=>190+Math.Min(16,cycle)*65+70*(Math.Max(1,Alive)-1);
    public bool Landed=>!Airborne&&state==Result.Evacuation&&time>=Landing&&time<Boarding;
    public bool OnDeck(Crew p)=>(Landed||Airborne)&&p!=null&&!p.Dead&&Mathf.Abs(p.p.x)<3.14f&&
        p.p.z<=-19.72f&&p.p.z>=-26.2f-Cabin&&p.p.y-Altitude>=2.95f&&p.p.y-Altitude<=5;
    public bool AtCounter(Crew p)=>OnDeck(p)&&p.p.z< -23.44f-Cabin&&Mathf.Abs(p.p.x)<2.57f;
    public bool AtFlight(Crew p)=>OnDeck(p)||Landed&&p!=null&&!p.Dead&&(p.Near(Pier,3.8f)&&Mathf.Abs(p.p.y)<3||
        Mathf.Abs(p.p.x)<3.15f&&p.p.z<=-13&&p.p.z> -19.75f&&Mathf.Abs(p.p.y+(.364f*(p.p.z+11)))<1.6f);
    public int Votes(Vote option){
        int count=0;
        for(int i=0;i<Limit;i++)if(crew[i]!=null&&!crew[i].Dead&&ballot[i]==option)count++;
        return count;
    }
    public int Alive {
        get{int n=0;foreach(var p in crew)if(p!=null&&!p.Dead)n++;return n;}
    }
    public int Aboard {
        get{int n=0;foreach(var p in crew)if(OnDeck(p))n++;return n;}
    }
    public int Majority=>Alive/2+1;
    public bool Signed=>Aboard==Alive&&Alive>0;
    public bool ReadyToVote=>CanBoard&&(Assessing||Landed&&Signed);
    public int territory,weatherId;
    // Only list districts with a distinct physical world.
    public const int AvailableDistricts=1;
    public bool AtCabinBench(Crew p)=>Planning&&OnDeck(p)&&p.p.x>.38f&&
        Mathf.Abs(p.p.z+24.03f)<1.25f&&Facing(p,new V(2.78f,0,-24.03f));
    public bool AtLocker(Crew p)=>Planning&&OnDeck(p)&&Mathf.Abs(p.p.x)>.52f&&
        Mathf.Abs(p.p.z+25.65f)<.68f&&Facing(p,new V(Mathf.Sign(p.p.x)*2.77f,0,-25.65f));
    public bool AtShipLog(Crew p)=>OnDeck(p)&&p.p.x<-.55f&&Mathf.Abs(p.p.z+23.39f)<.49f&&
        p.pitch>16&&Facing(p,new V(-2.68f,0,-23.39f));
    public static readonly string[] Regions={"Участок 17","Болотный кордон","Промзона","Горный карьер","Северная тайга"};
    public static readonly string[] Forecast={"Переменная облачность","Ливень после обеда","Туман по низинам","Гроза к сумеркам"};
    public int RouteRoll(int salt)=>((routeSeed*73+cycle*19+salt*113)^(routeSeed*17+salt*salt*29))&0x7fff;
    int routeSeed;
    public int WeatherAt(int n)=>RouteRoll(n+6)%4;
    public float Precipitation {
        get{
            float sky=Mathf.Sin(time*.048f+day*3.1f);
            float rain=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.81f,sky));
            if(state!=Result.Live||Airborne)return 0;
            return weatherId switch {
                1=>Mathf.Max(rain*.55f,Mathf.SmoothStep(0,.97f,Mathf.InverseLerp(390,445,time))),
                2=>rain*.24f,3=>Mathf.Max(.26f*rain,Mathf.SmoothStep(0,1,Mathf.InverseLerp(Dusk-120,Dusk-40,time))),
                _=>rain
            };
        }
    }
    public string Weather=>Forecast[weatherId];
    public string AreaTitle=>Regions[territory];
    public string AreaPrice=>territory switch {1=>"75–410",2=>"90–460",3=>"90–540",4=>"145–610",_=>"30–290"};
    public string AreaThreat=>territory switch {1=>"Топляк и Моль",2=>"Шум и Щелкун",3=>"Обрывы и эхо",4=>"Метель и холод",_=>"Хозяин и Щелкун"};
    void MoveSeat(int i,V point,float yaw){
        var p=crew[i];if(p==null)return;
        p.move=p.strafe=p.fall=p.speed=p.pitch=0;p.yaw=yaw;p.p=point;
        p.holding=p.scoped=p.sprint=p.aimHeld=false;p.progress=p.reload=p.actionTime=0;p.task=-1;
        p.stroke=SwingKind.Rest;p.cycling=p.device=false;p.panel=PanelKind.None;
        SyncBody(i);
    }
    public void OpenBridge(int discovered,ushort notes){
        if(state!=Result.Live||time!=0||day!=1)return;
        flight=FlightPhase.Chart;passage=0;clearances=Math.Clamp(discovered,0,Regions.Length-1);
        routeSeed=seal;weatherId=WeatherAt(territory);
        archiveNotes|=notes;Array.Clear(ballot,0,Limit);
        for(int i=0;i<Limit;i++)MoveSeat(i,DeckSeat(i)+V.up*Cruise,180);
        News("Мира   /   Выбирайте район. На земле у вас три дня.","bell");
    }
    bool ReadyForTransfer(){
        for(int i=0;i<Limit;i++)if(crew[i]!=null&&!crew[i].Dead&&(!OnDeck(crew[i])||Carrying(i)))return false;
        return Alive>0;
    }
    void Sign(int id,Vote vote){
        ballot[id]=ballot[id]==vote?Vote.None:vote;
        Tell(id,ballot[id]==Vote.None?"Голос снят":"Голоса   "+Votes(vote)+" / "+Majority,"bell");
        ResolveBallot();
    }
    void Choose(int id,Op op){
        if(!OnDeck(crew[id])){Tell(id,"Поднимитесь на борт");return;}
        if(Planning){
            if(op>=Op.Region0&&op<=Op.Region4){
                int n=(int)op-(int)Op.Region0;
                if(id!=Captain||n>clearances||n>=AvailableDistricts||n==territory)return;
                territory=n;weatherId=WeatherAt(n);Array.Clear(ballot,0,Limit);
                News("Мира   /   "+AreaTitle+"    "+Weather,"bell");return;
            }
            if(op==Op.Launch)Sign(id,Vote.Extract);
            return;
        }
        if(!ReadyToVote)return;
        if(Landed){
            if(op!=Op.Launch||!ReadyForTransfer())return;
            Sign(id,Vote.Extract);return;
        }
        if(op==Op.Renew&&cycle<FinalTier)Sign(id,Vote.Renew);
        if(op==Op.Evacuate)Sign(id,Vote.Extract);
    }
    void ResolveBallot(){
        if(Planning){
            if(Votes(Vote.Extract)<Majority)return;
            flight=FlightPhase.Descending;passage=0;Array.Clear(ballot,0,Limit);
            News("Мира   /   Снижаемся. У вас три дня.","miraDown");return;
        }
        if(!ReadyToVote)return;
        if(Landed){
            if(Votes(Vote.Extract)>=Majority&&ReadyForTransfer())LiftOff();
            return;
        }
        if(Votes(Vote.Extract)>=Majority)LeaveForest();
        else if(Votes(Vote.Renew)>=Majority)NextContract();
    }
    void LeaveForest(){state=Result.Escaped;News("Бригада вернулась домой","win");}
    static Crew Passenger(Crew p,bool late){
        if(late){
            if(!p.insured)p=new Crew{name=p.name};
            else p.insured=false;
        }
        EmptyLoad(p);p.hp=Math.Max(1,p.hp);p.down=p.recall=0;
        return p;
    }
    void LiftOff(){
        fm.Dock();
        passengers=Aboard;stranded=0;archiveNotes|=looted;
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null)continue;
            bool left=!OnDeck(p);
            ReleaseBale(i,false);DropCase(i,false);
            if(left)stranded|=1<<i;
            crew[i]=Passenger(p,left);
            ClearControl(i);
            MoveSeat(i,DeckSeat(i),180);
        }
        // A ticket keeps equipment subject to the same insurance check.
        // An offline worker cannot vote or lift off in place of a survivor.
        for(int i=0;i<absent.Length;i++){
            var p=absent[i].worker;
            if(p==null)continue;
            absent[i].worker=Passenger(p,!OnDeck(p));
            absent[i].worker.p=DeckSeat(absent[i].seat);
        }
        courier=-1;Array.Clear(ballot,0,Limit);time=Boarding;
        flight=FlightPhase.Climbing;passage=0;
        News("Мира   /   Трап поднят. Считаем груз.","miraRise");
    }
    void Invoice(){
        flight=FlightPhase.Receipt;passage=0;
        if(passengers==0||boardValue<target){
            state=Result.Defaulted;
            Tell(-1,"",passengers==0?"loss":"miraLost");return;
        }
        int surplus=Math.Min(boardValue-target,target/2);
        serviceBonus=SigningBonus+surplus/4;
        cash+=serviceBonus;clearances=Math.Min(Regions.Length-1,Math.Max(clearances,cycle));
        News("Мира   /   Красиво сработано! Премия "+serviceBonus+" кр.","miraBonus");
    }
    void FlightStep(float dt){
        if(!Transit){
            ResolveBallot();
            if(!live||!Airborne||Transit)return;
            for(int i=0;i<Limit;i++){
                var p=crew[i];if(p==null)continue;
                if(!OnDeck(p)){MoveSeat(i,DeckSeat(i)+V.up*Cruise,180);continue;}
                var body=bodies[i];
                p.cool-=dt;p.actionTime=Math.Max(0,p.actionTime-dt);p.callDelay=Math.Max(0,p.callDelay-dt);
                p.speed=Mathf.Min(1,Drive(p).magnitude)*.52f;
                p.fall=body.isGrounded?-2:Mathf.Max(-10,p.fall-19*dt);
                body.Move((Drive(p)*3.3f+V.up*p.fall)*dt);
                p.p=body.transform.position;
                if(!OnDeck(p))MoveSeat(i,DeckSeat(i)+V.up*Cruise,p.yaw);
            }
            return;
        }
        passage=Mathf.Min(Landing,passage+dt);
        for(int i=0;i<Limit;i++)MoveSeat(i,DeckSeat(i)+V.up*Altitude,180);
        if(passage<Landing)return;
        if(flight==FlightPhase.Climbing){Invoice();return;}
        passage=0;flight=FlightPhase.Forest;time=0;
        for(int i=0;i<Limit;i++)MoveSeat(i,Spawn(i),0);
        foreach(var entry in absent)if(entry.worker!=null)entry.worker.p=Spawn(entry.seat);
        News(AreaTitle+"   /   "+Weather+"   /   Несите груз под навес у трапа","dawn");
    }
    bool Stopover(float dt){
        if(state!=Result.Evacuation)return false;
        for(int i=0;i<Limit;i++)if(!OnDeck(crew[i]))ballot[i]=Vote.None;
        ResolveBallot();
        if(Airborne)return true;
        foreach(int mark in flightCalls){
            if(time<Boarding-mark&&time+dt>=Boarding-mark){
                News("Мира   /   До вылета "+mark+" с    На борту "+boardValue+" / "+target,"mira"+mark);
                break;
            }
        }
        if(time<Landing&&time+dt>=Landing)
            News("Мира   /   Носите ящики со склада на весы в трюме!","miraArrive");
        if(time+dt<Boarding)return false;
        LiftOff();return true;
    }
    static readonly int[] flightCalls={150,90,60,30,10};
    static void ReadyForContract(Crew p,int i){
        EmptyLoad(p);
        p.down=p.recall=0;p.recalled=false;
        p.fall=p.cold=p.progress=p.panic=p.speed=p.cool=p.blind=p.receiver=p.callDelay=p.signal=p.reload=p.move=p.strafe=p.actionTime=0;
        p.device=p.sprint=p.holding=p.scoped=p.cycling=p.aimHeld=false;p.beam=false;
        p.task=-1;p.stroke=SwingKind.Rest;p.hp=p.charge=p.stamina=100;p.yaw=0;p.pitch=-3;p.flashes=Math.Max(2,p.flashes);
        p.p=Spawn(i);
        p.action=Gesture.Idle;p.viewShotAge=p.viewStroke=-1;
        p.panel=PanelKind.None;p.stable=p.phase=p.pressure=0;
    }
    void NextContract(){
        previousKills+=kills;
        kills=paid=serviceBonus=passengers=stranded=receipts=0;ResetCargo();ClearWorks();
        ClearRest();
        if(!PersistentParty)ClearAbsentees();
        Array.Clear(lost,0,lost.Length);lockers=null;
        woods=new Grove();woodsDirty=true;
        cycle++;day=1;state=Result.Live;time=0;peak=0;
        Array.Clear(stations,0,stations.Length);Array.Clear(ballot,0,Limit);
        scavenged=0;looted=0;perks=wheels=0;keyring=0;ResetSeals();
        courier=-1;sawLoad=2;sawReady=false;sawTime=radioDelay=surge=0;
        Array.Clear(stars,0,Limit);Array.Clear(beacons,0,Limit);freight.Place(1);NextOrder();ResetLoot();ResetSignals();
        preparedDay=prey=0;CancelCharge();NightReset();InitHorrors();
        bossMax=bossHP=stun=scorch=withdraw=stalk=rest=ward=wound=departure=bearFall=bearPace=0;
        bear=face=V.zero;onWatch=false;raidDelay=chargeDelay=0;
        // Permanent kit travels. The old yard does not.
        Array.Clear(gates,0,4);Array.Clear(open,0,4);Array.Clear(traps,0,4);Array.Clear(ruin,0,4);
        broken=false;backup=0;fuel=Mathf.Min(100,fuel+28);
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null)continue;peak++;
            ReadyForContract(p,i);
            SyncBody(i);
        }
        foreach(var entry in absent)if(entry.worker!=null)ReadyForContract(entry.worker,entry.seat);
        target=Quota(cycle);
        OpenBridge(clearances,archiveNotes);
        OnRenewed?.Invoke();
    }
    void WriteFlight(BinaryWriter w){
        w.Write((byte)flight);w.Write(passage);w.Write((byte)territory);w.Write((byte)clearances);
        w.Write((byte)passengers);w.Write((byte)stranded);w.Write((byte)routeSeed);w.Write((byte)weatherId);
        w.Write(archiveNotes);WriteCargo(w);
        w.Write((byte)readyForNight);w.Write(restWindow);
        w.Write(serviceBonus);w.Write(previousKills);
        int bits=0;for(int i=0;i<Limit;i++)bits|=(int)ballot[i]<<(i*2);
        w.Write((ushort)bits);
    }
    void ReadFlight(BinaryReader r){
        flight=(FlightPhase)r.ReadByte();passage=r.ReadSingle();territory=r.ReadByte();clearances=r.ReadByte();
        passengers=r.ReadByte();stranded=r.ReadByte();routeSeed=r.ReadByte();weatherId=r.ReadByte();
        if(flight>FlightPhase.Receipt||!(passage>=0&&passage<=Landing)||territory>=AvailableDistricts||
            clearances>=Regions.Length||weatherId>=Forecast.Length||passengers>Limit||stranded>=1<<Limit)
            throw new InvalidDataException("Посадочная ведомость");
        archiveNotes=r.ReadUInt16();ReadCargo(r);
        readyForNight=r.ReadByte();restWindow=r.ReadSingle();
        if(readyForNight>=1<<Limit||!(restWindow>=0&&restWindow<=60))throw new InvalidDataException("Сумерки");
        serviceBonus=r.ReadInt32();previousKills=r.ReadInt32();
        int bits=r.ReadUInt16();
        for(int i=0;i<Limit;i++){
            ballot[i]=(Vote)((bits>>(i*2))&3);
            if(ballot[i]>Vote.Renew)throw new InvalidDataException("Голосование");
        }
    }
}
