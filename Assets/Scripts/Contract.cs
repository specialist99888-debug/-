using System;
using UnityEngine;
using V = UnityEngine.Vector3;

public sealed partial class Contract
{
    public const float Dusk=14*60, Length=Dusk+4*60;
    public const int Limit=6;
    public static readonly V Dock=new(-3,0,2), Engine=new(3,0,2), Pier=new(0,0,-13);
    public enum Result:byte { Live, Evacuation, Escaped, Wiped, Defaulted }
    public enum ActionId:byte { None, Use, Attack, Flash, Lamp, Jump, Power, Deposit, Gun, Rifle, Ammo, Cells, Flood, Backpack, Diesel, Med, Servo, Reload, SignalPing,
        Pay100, Pay500, Reserve, Recycle, Stock, GateN,GateE,GateS,GateW, SnareN,SnareE,SnareS,SnareW,
        GateLever, Repair, Battery, Shells, FlarePack, Rig, Radio, Bandage, Sell, ReturnCell, DropCase, BreakSeal, CallCrew, Claim, Insure, Evacuate, Renew,
        Padding, FlareGun, Flares, Baton, Coils, PowerBank, MinerLight, Receiver, Transponder, Trapper, Plate, Bit, Sterile, Converter, SignalKit, Warranty,
        UseBank, Plant, PanelOpen, PanelLeft, PanelRight, PanelConfirm, Fuse1, Fuse2, Fuse3, PanelExit, RestAtCamp, Launch, Region0, Region1, Region2, Region3, Region4, AltUse, Brake,
        TakeFM, PowerFM, VolumeFM, SeekFM, UpFM, DownFM, OfferFM, PlaceFM, ThrowFM,
        FetchBrake, FetchBeacon, FetchDrum, MakeBrake, MakeBeacon, MakeDrum, ReturnTrap, SetTrap, TakeTrap, WakeTrap, RecordTape }
    public static readonly int[] Costs={0,0,0,0,0,0,0,0,150,310,45,45,180,120,55,50,175};
    public static readonly string[] Items={"","","","","","","","","Дробовик   /   12 патронов","Винтовка   /   15 патронов","Патроны   /   12 и 8","Вспышки   +3","Прожектор   /   4 кВт","Рюкзак   +5 ячеек","Полный бак","Аптечка   +60 здоровья","Модуль питания   /   8 кВт"};
    public class Crew
    {
        public string name;
        public uint acceptedInput;
        internal uint acceptedEvent;
        internal bool aimHeld;
        public V p;
        public float yaw,pitch,speed,stamina=100,hp=100,charge=100,cool,blind,cold,fall,panic;
        public int tool,weapon,ammo,flashes=3,cargo,haul,timber,tar;
        public bool beam,pack,shellGun,longGun,scoped,holding;
        public float progress,reload,signal,receiver,callDelay;
        public V callPoint;
        public bool Calling=>callDelay>16;
        public bool cycling,device;
        public Gesture action;
        public float actionTime;
        public int reloadCount,reloadStart;
        public float ReloadDuration=>GunTiming.Duration(tool,reloadCount,reloadStart);
        public float ReloadAge=>ReloadDuration-reload;
        // Guest-only presentation clock. It never advances the host's reload,
        // consumes a round or changes the origin of a resolved hit.
        public SwingKind stroke;
        internal float viewShotAge=-1,viewStroke=-1;
        public float StrokeTime=>stroke==SwingKind.Rest?0:Mathf.Clamp(ToolStroke.Period(tool)-cool,0,ToolStroke.Period(tool));
        public float ShotAge=>viewShotAge>=0?viewShotAge:cycling?(tool==2?GunTiming.Pump:GunTiming.Bolt)-cool:-1;
        public bool ThroughScope=>scoped&&(ShotAge<.12f||ShotAge>GunTiming.Bolt-.24f);
        public float down,recall;
        public bool recalled;
        public bool insured,frame,lens,scanner,bits,dynamo,launcher,baton;
        public int banks,armor,beacons,rockets,coils;
        public int BeamRange=>lens?42:27;
        public int oddments;
        public PanelKind panel;
        public int dial,fuses;
        public float phase,pressure,stable;
        public int task=-1,tube,mag,rounds,premiumWood;
        public byte[] load=new byte[5];
        public int Loaded=>tool==3?mag:tube;
        public int Stock=>tool==3?rounds:ammo;
        public int MagSize=>tool==3?5:6;
        public float strafe,move;
        public bool sprint;
        public V Aim=>Quaternion.Euler(pitch,yaw,0)*V.forward;
        public int Capacity=>frame?16:pack?12:7;
        public bool Lamp=>hp>0 && (beam||tool==1)&&charge>0;
        public bool Dead=>hp<=0;
        public bool Dressing=>!Dead&&action==Gesture.Wrap&&actionTime>0;
        public bool Near(V x,float radius=3.1f)=>Flat(p-x)<radius;
    }
    public Crew[] crew=new Crew[Limit];
    public int cash=90, target=1900, paid, day=1, peak=1, kills;
    public Result state;
    public bool gathering,flood,charging=true,boosted;
    public float time,fuel=100,windup,rest,stun,scorch,bossHP,bossMax;
    public V bear,face;
    public int prey;
    public bool night=>time>=Dusk&&state==Result.Live;
    public bool live=>state==Result.Live||state==Result.Evacuation;
    public bool hunting=>(night||TrailHunt)&&bossHP>0;
    public bool powered=>fuel>0&&!broken||backup>0;
    public bool lampOn=>powered&&flood&&(!charging||boosted);
    public bool charger=>powered&&(charging||boosted);
    public readonly ResinField map;
    public byte[] hits;
    public Action<int,string,string> Signal;
    public string bulletin="";
    public float news;
    readonly CharacterController[] bodies;
    public Contract(ResinField field, CharacterController[] actors)
    {
        map=field; bodies=actors;
        hits=new byte[map.nodes.Count];
        routeSeed=seal=new System.Random().Next(256);
        ResetLoot();InitHorrors();freight.Place(1);ResetSignals();
    }
    void ResetLoot(){for(int i=0;i<hits.Length;i++)hits[i]=(byte)map.nodes[i].Hits;map.SyncHarvest(hits);}
    public static float Flat(V d)=>Mathf.Sqrt(d.x*d.x+d.z*d.z);
    public static V Spawn(int i)=>new V(i%3==0?0:i%3==1?-1.68f:1.68f,.18f,-8.71f-(i/3)*1.43f);
    public void Add(int i,string user)=>JoinSeat(i,user,null);
    void JoinSeat(int i,string user,Crew restored)
    {
        if(crew[i]!=null)return;
        crew[i]=restored??TakeKit(i,user);
        crew[i].name=user;ClearControl(i);
        if(Airborne&&(restored==null||!OnDeck(crew[i])))MoveSeat(i,DeckSeat(i)+V.up*Altitude,180);
        int count=0; foreach(var p in crew)if(p!=null)count++;
        if(state==Result.Live)peak=Mathf.Max(peak,count);
        target=Quota(cycle);
        SyncBody(i);
    }
    // Restoring a seat, loading a campaign and getting up must agree on the
    // physical actor. A downed player has no invisible standing capsule.
    void SyncBody(int i){
        var body=bodies[i];if(!body)return;
        body.enabled=false;
        var p=crew[i];if(p==null)return;
        body.transform.position=p.p;
        body.enabled=!p.Dead;
    }
    public void Remove(int i){
        ReleaseSet(i,false);
        pit.riders&=~(1<<i);ReleaseBale(i,false);sellUntil[i]=0;CancelRescue(FirstAid+i);
        ballot[i]=Vote.None;readyForNight&=~(1<<i);ruckus[i]=0;DropCase(i,false);
        if(crew[i]!=null)ClearPanel(crew[i],true);
        if(courier==i)courier=-1;
        ForgetExplorer(i);WipeFocus(i);
        crew[i]=null;SyncBody(i);
        ClearControl(i);
        if(gathering&&!LoadedCampaign){
            peak=Array.FindAll(crew,p=>p!=null).Length;
            target=Quota(cycle);
        }
    }
    public void Tell(int id,string message,string clip="click")=>Signal?.Invoke(id,message,clip);
    void News(string s,string clip){bulletin=s;news=4.2f;Tell(-1,"",clip);}
    public int Find(Crew p)=>map.Nearby(p,hits,this);
    public int Price(int kind)=>(ResinField.Prices[kind]+(kind==0&&stations[0]==2?30:kind==3&&stations[2]==2?75:0))*((kind==1||kind==3)&&night?2:1);
    public bool Own(Crew p,ActionId op)=>op switch{
        ActionId.Gun=>p.shellGun, ActionId.Rifle=>p.longGun, ActionId.Flood=>flood, ActionId.Servo=>boosted,
        ActionId.Backpack=>p.pack, ActionId.Med=>p.hp>=100, ActionId.Diesel=>fuel>=99,
        ActionId.Deposit=>paid>=target, _=>false};
    public void Do(int id,ActionId op)
    {
        var p=crew[id];
        if(gathering||!live||p==null||p.Dead||op==ActionId.None)return;
        if(Transit)return;
        if(op>=ActionId.Launch&&op<=ActionId.Region4||op==ActionId.Evacuate||op==ActionId.Renew){
            Choose(id,op);return;
        }
        if(Airborne){
            if(AtCabinBench(p)&&(op==ActionId.Shells||op==ActionId.FlarePack||op==ActionId.Stock||op==ActionId.Battery||op==ActionId.Rig))CampOrder(id,op);
            if(Planning&&op>=ActionId.MinerLight&&op<=ActionId.Warranty&&AtCounter(p))Outfitter(id,op);
            return;
        }
        if(p.Dressing){
            // A flash is an emergency interruption. An unused dressing stays in the kit.
            if(op==ActionId.Flash&&!OnDeck(p))UseFlash(id,p);
            return;
        }
        if(p.panel!=PanelKind.None){PanelAction(id,p,op);return;}
        if(Knocked(id)&&op!=ActionId.Flash||Dimmed(id)&&op==ActionId.Lamp)return;
        if(Riding(id)&&op!=ActionId.Lamp&&op!=ActionId.CallCrew)return;
        if(op>=ActionId.FetchBrake){RangerAction(id,p,op);return;}
        if((Tunes(id)||op>=ActionId.TakeFM)&&SetControl(id,p,op))return;
        if((op==ActionId.Use||op==ActionId.AltUse)&&HeldBale(id)!=null&&FixtureAt(p)==Fixture.Lift){
            UsePit(id,p,Fixture.Lift,op);return;
        }
        if(CargoAction(id,p,op))return;
        if(OnDeck(p)&&(op==ActionId.Attack||op==ActionId.Flash)){
            Tell(id,"Оружие на борту убрано");return;
        }
        if(op==ActionId.CallCrew){
            if(p.callDelay>0){Tell(id,"Рация перезаряжается   /   "+Mathf.CeilToInt(p.callDelay)+" с");return;}
            if(p.charge<4||Dimmed(id)){Tell(id,"Нет питания рации");return;}
            p.charge-=4;p.callDelay=24;p.callPoint=p.p;
            if(!Carrying(id)&&p.task<0&&p.reload<=0&&!p.cycling)PlayHands(p,Gesture.Beacon);
            Tell(-1,p.name+"   /   Сбор по сигналу, 8 с","bell");return;
        }
        if(HandleLoad(id,op)||op==ActionId.DropCase||op==ActionId.BreakSeal)return;
        if(op==ActionId.ReturnCell){
            if(courier==id){courier=-1;p.task=-1;p.progress=0;Tell(id,"Батарея снова в часовне","repair");}
            return;
        }
        if(courier==id&&op!=ActionId.Jump&&op!=ActionId.Lamp&&op!=ActionId.SignalPing){
            if(op==ActionId.Use&&FieldJob(p)==FirstMachine+7)BeginWork(id,p,FirstMachine+7);
            else Tell(id,"Руки заняты    /    G   Вернуть батарею");
            return;
        }
        if(UseFixture(id,p,op))return;
        if(op==ActionId.Use&&GatherTrophy(id,p))return;
        if(op==ActionId.RestAtCamp){RestAtCamp(id);return;}
        if(op>=ActionId.PanelOpen){
            if(op==ActionId.PanelOpen)OpenPanel(id,p);
            return;
        }
        if(op>=ActionId.Padding&&op<=ActionId.Warranty){Outfitter(id,op);return;}
        if(op==ActionId.UseBank||op==ActionId.Plant){UseSupplies(id,op);return;}
        if(op==ActionId.Sell||op==ActionId.Deposit||op>=ActionId.Pay100&&op<=ActionId.Reserve||
           op==ActionId.Claim||op==ActionId.Insure){Book(id,op);return;}
        if(op>ActionId.SignalPing){CampOrder(id,op);return;}
        if(op==ActionId.Reload){Reload(id,p);return;}
        if(op==ActionId.SignalPing){
            if(p.receiver>0){Tell(id,"Приёмник остывает");return;}
            if(p.charge<6){Tell(id,"Для сигнала нужно 6% заряда");return;}
            if(!freight.Holds(id)&&courier!=id)PlayHands(p,Gesture.Beacon);
            p.signal=5;p.receiver=stations[3]==2?8:44;p.charge-=6;Tell(id,"Маяк базы   /   5 секунд","click");return;
        }
        if(op>=ActionId.Deposit){
            if(!InCamp(p)||op>ActionId.Servo||Own(p,op))return;
            if(op==ActionId.Ammo&&!p.shellGun&&!p.longGun){Tell(id,"Сначала купите оружие");return;}
            int cost=Quote(p,op,Costs[(int)op]);
            if(cost==0){Tell(id,"Запас полон");return;}
            if(cash<cost){Tell(id,"Не хватает кредитов");return;}
            Spend(cost);
            switch(op){
                case ActionId.Gun:p.shellGun=true;p.weapon=p.tool=2;p.ammo=12;p.tube=6;p.reload=0;p.cycling=p.device=false;break;
                case ActionId.Rifle:p.longGun=true;p.weapon=p.tool=3;p.rounds=15;p.mag=5;p.reload=0;p.cycling=p.device=false;break;
                case ActionId.Ammo:Refill(p,SaleShells,SaleRounds,0);break;
                case ActionId.Cells:Refill(p,0,0,SaleFlash);break;
                case ActionId.Flood:flood=true;charging=false;break;
                case ActionId.Backpack:p.pack=true;break;
                case ActionId.Diesel:fuel=100;break;
                case ActionId.Med:p.hp=Mathf.Min(100,p.hp+60);break;
                case ActionId.Servo:boosted=true;break;
            }
            Tell(id,"Покупка получена","upgrade");return;
        }
        if(op==ActionId.Jump){if(bodies[id].isGrounded&&p.stamina>10){p.fall=5.6f;p.stamina-=10;}return;}
        if(op==ActionId.Lamp){
            if(p.tool==1){p.beam=false;p.tool=0;p.device=false;}
            else p.beam=!p.beam;
            Tell(id,p.charge<=0?"Нужна зарядка у генератора":"");return;
        }
        if(op==ActionId.Power&&AtEngine(p)){
            if(!flood||boosted){Tell(id,boosted?"Обе линии уже запитаны":"Купите прожектор в планшете");return;}
            PlayHands(p,Gesture.Press);charging=!charging;News(charging?"Сеть   /   Зарядка":"Сеть   /   Прожектор","click");return;
        }
        if(op==ActionId.Use){
            if(TryRecovery(id,p))return;
            if(UseSignalSite(id,p))return;
            if(CanReachCase(id)){BeginWork(id,p,FreightTask);return;}
            if(AtSwitch(p)){BeginWork(id,p,SurgeTask);return;}
            if(AtEngine(p)){
                if(broken){CampOrder(id,ActionId.Repair);return;}
                if(fuel>=99){Tell(id,"Бак заполнен");return;}
                if(p.timber==0){Tell(id,"Нужны дрова или топливо из магазина");return;}
                PlayHands(p,Gesture.Fuel);p.timber--;p.load[0]--;p.haul-=p.premiumWood>0?60:30;if(p.premiumWood>0)p.premiumWood--;p.cargo--;fuel=Mathf.Min(100,fuel+58);Tell(id,"Топливо   +58%","upgrade");return;
            }
        }
        if(op==ActionId.Flash){UseFlash(id,p);return;}
        if(op!=ActionId.Use&&op!=ActionId.Attack)return;
        if(op==ActionId.Attack&&p.tool>=Finder){ActivateDevice(id,p);return;}
        if(op==ActionId.Use){
            int order=FieldJob(p);
            if(order>=0){BeginWork(id,p,order);return;}
            int box=Locker(p);
            if(box>=0){BeginWork(id,p,FirstLocker+box);return;}
            int site=NearbyJob(p);
            if(site>=0&&!HasWorkshop(site)){BeginWork(id,p,hits.Length+site*2+stations[site]);return;}
        }
        if(op==ActionId.Use||p.tool==0||p.tool>=4){
            int slot=Find(p);
            if(slot>=0){BeginWork(id,p,slot);return;}
        }
        if(op==ActionId.Attack)Fire(id,p);
    }
    void UseFlash(int id,Crew p){
            if(p.blind>0)return;
            if(p.flashes==0){Tell(id,"Нет вспышек");return;}
            p.task=-1;p.flashes--;p.reload=0;PlayHands(p,Gesture.Flare);p.blind=3.1f;
            FlashHorrors(p);
            if(woods.resin[id]>0){woods.resin[id]=0;woodsDirty=true;}
            bool cone=FlashOnTarget(p);
            bool hit=cone&&Expose();
            Tell(id,hit?"Панцирь треснул":cone?"Хозяин привык к свету":"Вспышка","flash");return;
    }
    public void Step(float dt)
    {
        if(!live||gathering)return;
        if(!Array.Exists(crew,p=>p!=null&&!p.Dead)){StopPanels();state=Result.Wiped;Tell(-1,"","loss");return;}
        UpdateAbsentees(dt);TickPacks(dt);
        news-=dt;freightClock+=dt;
        if(Airborne){FlightStep(dt);return;}
        TickSet(dt);
        bool before=night;
        if(Stopover(dt))return;
        time+=dt;
        UpdateRest(dt);
        if(!before&&night&&time<Length){
            BeginHunt();
        } else if(state==Result.Live&&time>=Length){
            time=0;QuietDawn();NightReset();
            if(day==3){
                Claim();state=Result.Evacuation;open[2]=true;Array.Clear(ballot,0,Limit);
                News("Мира   /   3 мин 30 с на погрузку! Берите ящики под навесом.","horn");
            }
            else Audit();
            ResetSignals();
            RestockCrew();
        }
        ShiftSystems(dt);BeaconTick(dt);
        if(powered&&(night||TrailHunt&&lampOn)&&backup<=0){
            fuel=Mathf.Max(0,fuel-dt*(lampOn?.397f:.248f)*(stations[5]==2?.5f:1));
            if(!powered)News("Генератор заглох   /   Нужны дрова","horn");
        }
        map.PhysicsNear(crew,BearVisible?bear:(V?)null);
        int nearest=-1;float best=float.MaxValue;
        for(int i=0;i<Limit;i++){
            var p=crew[i]; if(p==null)continue;
            AdvanceGesture(i,p,dt);
            p.cool-=dt;p.blind-=dt;p.panic-=dt;
            p.callDelay=Mathf.Max(0,p.callDelay-dt);
            p.signal=Mathf.Max(0,p.signal-dt);p.receiver=Mathf.Max(0,p.receiver-dt);
            if(p.Dead){TickDown(i,p,dt);continue;}
            if(Riding(i)){nearest=nearest<0?i:nearest;continue;}
            p.sprint&=!Knocked(i);
            if(p.cool<=0)p.cycling=p.device=false;
            StepReload(p,dt);
            var body=bodies[i];
            float water=WalkWater(p.p);
            var bale=HeldBale(i);
            bool hauling=bale!=null||freight.Holds(i);
            bool running=!hauling&&CanSprint(p.sprint,p,p.scoped,water);
            Vector3 axis=V.ClampMagnitude(new V(p.strafe,0,p.move),1);
            V loadDrive=bale!=null?CarryVelocity(i,bale,dt):hauling?PorterMotion(i,dt):V.zero;
            p.speed=hauling?loadDrive.magnitude*.121f:axis.magnitude*(running?1:.66f);
            p.stamina=Mathf.Clamp(p.stamina+dt*(running&&p.speed>0?-8:11),0,100);
            if(p.stamina<2)p.cold=1.6f;else p.cold-=dt;
            if(body.isGrounded&&p.fall<0)p.fall=-2;else p.fall-=19*dt;
            var vel=hauling?loadDrive:OnFoot(p,axis,p.yaw,running,p.scoped);
            vel=ThroughWater(p.p,vel,water)*SapPace(i);
            vel=Struggle(i,vel);
            if(courier==i)vel*=.67f;
            vel=PhaseForce(p,p.p,vel);
            var dst=p.p+vel*dt;
            dst.x=Mathf.Clamp(dst.x,-District.Limit,District.Limit);dst.z=Mathf.Clamp(dst.z,-District.Limit,District.Limit);
            body.Move(dst-p.p+V.up*p.fall*dt);p.p=body.transform.position;
            TickPanel(i,p,dt);
            StepStroke(i,p,dt);
            Work(i,p,dt);
            bool docked=charger&&p.Near(Engine,7.5f)||PierOn&&p.Near(District.Sites[1],35);
            p.charge=Mathf.Clamp(p.charge+dt*((docked?16:p.dynamo&&p.speed>.5f&&!p.Lamp?1.32f:0)-(p.Lamp?p.lens?.33f:.535f:0)),0,100);
            if(p.charge==0||Dimmed(i)){
                p.beam=false;
                if(p.tool==1)p.tool=0;
            }
            float score=Flat(p.p-bear)-p.tar*5+(p.Near(V.zero,10)&&powered?5:0);
            if(score<best){nearest=i;best=score;}
        }
        if(nearest<0){state=Result.Wiped;Tell(-1,"","loss");return;}
        StepWildlife(dt);
        StepRanger(dt,nearest);
        StepHorrors(dt);
        StepHunt(nearest,dt);
        RecorderStep(dt);
        FreightTick(dt);MoveBales(dt);
    }
}
