using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Page=TabletScreen.Page;

public sealed partial class Shift
{
    const string LogKey="PineLog02";
    int savedRoutes,pilotGreeted;
    byte savedTips;
    ushort savedNotes;
    Contract.FlightPhase seenPhase;
    Transform holdDoor,shipRamp,portArt;
    readonly Transform[] parcels=new Transform[Contract.Slots+18];
    readonly Transform[] lashing=new Transform[6];
    readonly Transform[] cargoSamples=new Transform[(int)Contract.PackageKind.Post+1];
    Structures.Tally rackSign,deckSign;
    readonly Contract.PackageKind[] colors=new Contract.PackageKind[Contract.Slots+18];
    void MakePort(Transform scene){
        portArt=Piece("Грузовые места",scene);
        shipRamp=ship.Find("Оболочка и двигатели/Аппарель");
        holdDoor=Structures.DockHouse(scene,ship,lashing,out rackSign,out deckSign);
        Active(holdDoor,false);
    }
    void ReadRouteBook(){
        int data=PlayerPrefs.GetInt(LogKey,0);
        savedRoutes=Mathf.Clamp((data>>16)&7,0,Contract.Regions.Length-1);
        savedNotes=(ushort)data;savedTips=(byte)((data>>19)&63);
    }
    void EnterPhase(){
        seenPhase=game.flight;travel.Clear();trigger.Clear();
        yaw=me.yaw;pitch=me.pitch;notice=swipe=flare=0;
        Active(ship,game.Airborne||game.Landed);
        ship.localPosition=V.up*game.Altitude;
        Active(holdDoor,game.Airborne);Active(shipRamp,!game.Airborne);
        Physics.SyncTransforms();
        if(game.gathering)return;
        if(!game.Transit&&game.Assessing&&game.live)OpenTablet(Page.Flight);
        else Show(ScreenMode.Play);
    }
    void CheckFlights(){
        if(game.flight!=seenPhase)EnterPhase();
        if(game.Planning&&!game.gathering&&pilotGreeted!=game.cycle){
            pilotGreeted=game.cycle;if(game.cycle==1)sound.Play("miraHello");
        }
        if(Application.isBatchMode||game.gathering)return;
        ushort unlocked=(ushort)(savedNotes|game.archiveNotes|game.looted);
        int routes=Mathf.Max(savedRoutes,game.clearances);
        byte tips=(byte)(savedTips|game.instructions);
        if(unlocked==savedNotes&&routes==savedRoutes&&tips==savedTips)return;
        savedTips=tips;
        savedRoutes=routes;savedNotes=unlocked;
        PlayerPrefs.SetInt(LogKey,unlocked|(routes<<16)|(tips<<19));PlayerPrefs.Save();
    }
    void ShowBales(bool title,float t,float dt){
        if(!title){
            rackSign.Show(game.GroundValue);deckSign.Show(game.boardValue);
            for(int i=0;i<lashing.Length;i++)Active(lashing[i],i<game.boardCount);
        }else rackSign.Show(0);
        for(int i=0;i<parcels.Length;i++){
            var model=parcels[i];
            if(title||game.Airborne||game.crates[i].value==0||!me.Near(game.crates[i].centre,152)){
                if(model)Active(model,false);
                continue;
            }
            var b=game.crates[i];
            if(!model||colors[i]!=b.kind){
                int type=(int)b.kind;
                if(!cargoSamples[type]){
                    cargoSamples[type]=Structures.Parcel(portArt,b.kind);
                    Active(cargoSamples[type],false);
                }
                if(model)Destroy(model.gameObject);
                model=parcels[i]=Instantiate(cargoSamples[type],portArt);
                colors[i]=b.kind;
            }
            bool smooth=model.gameObject.activeSelf&&client&&!b.stored&&(model.position-b.centre).sqrMagnitude<1;
            Active(model,true);
            var position=b.centre;
            float sway=0;
            if(b.lead>=0&&game.crew[b.lead]!=null){
                sway=Mathf.Sin(t*(b.Pair?8:6))*game.crew[b.lead].speed;
                position.y+=sway*.019f;
            }
            model.localScale=b.stored?new V(.83f,.95f,.95f):V.one;
            model.SetPositionAndRotation(smooth?V.Lerp(model.position,position,1-Mathf.Exp(-dt*31)):position,Q.Euler(0,b.bearing,sway*.85f));
            if(b.Held(local))hands.SetCaseGrip(Lug(b,local,-1),Lug(b,local,1));
        }
    }
    V Lug(Contract.Bale b,int id,int sign){
        int i=System.Array.IndexOf(game.crates,b);
        V handle=Structures.ParcelGrip(b.Pair,id==b.lead?-1:1,sign);
        return i>=0&&parcels[i]?parcels[i].TransformPoint(handle):b.centre+Q.Euler(0,b.bearing,0)*handle;
    }
    bool CargoPrompt()=>Contract.AtShed(me)||game.AtScale(me)&&me.haul>0||game.ReachBale(local)!=null;
    bool PortHint(ref string hint,ref string extra){
        if(game.HeldBale(local) is { } held){
            if(game.FixtureAt(me)==Contract.Fixture.Lift)return MineHint(Contract.Fixture.Lift,ref hint,ref extra);
            bool driver=held.lead==local;
            hint=game.CanStow(local)?"E    На весы    +"+held.value+" кр.":
                !driver?"Вдвоём с "+game.crew[held.lead].name:
                Contract.AtShed(me)?"E   Вернуть на стеллаж":
                game.Landed?"Несите на жёлтые весы в трюме":"Отнесите под навес в лагере";
            extra=Contract.PackageName(held.kind)+"   "+held.value+" кр.     G   Поставить"+
                (held.Fragile?"   /   Хрупкое":held.Heavy&&!held.Pair?"   /   Вдвоём быстрее":"");
            return true;
        }
        if(game.Carrying(local)||game.RecoveryNear(me))return false;
        if(game.AtScale(me)&&me.haul>0){
            hint="E   Взвесить рюкзак    +"+me.haul+" кр.";extra="На борту   "+game.boardValue+" / "+game.target;
            return true;
        }
        if(Contract.AtShed(me)){
            int slot=game.RackChoice(me);
            if(me.haul>0){
                hint="E    На склад    +"+me.haul+" кр.";
                extra="R   "+(game.ConfirmSale(local)?"Подтвердить продажу":"Продать за "+game.BagPrice(me)+" кр.")+"    /    Без зачёта в квоту";
            }else if(slot>=0){
                var b=game.crates[slot];
                hint=(game.Landed?"E   Нести    ":"Опечатано    ")+Contract.PackageName(b.kind)+"    "+b.value+" кр.";
                extra=game.Landed?(b.Heavy?"Тяжёлый ящик   /   Напарник может помочь":"Поднимите в трюм по трапу"):"Откроется после третьей ночи";
            }else{
                hint="Грузовой навес";extra="Принесите добычу и сложите её здесь";
            }
            return true;
        }
        if(game.ReachBale(local) is { } box){
            hint=(box.lead>=0?"E   Помочь нести   ":"E   Взять   ")+Contract.PackageName(box.kind)+"   "+box.value+" кр.";
            extra=box.Fragile?"Не роняйте. Удар снижает цену":box.Heavy?"Тяжёлый груз   /   Вдвоём быстрее":"Вынесите на склад";
            return true;
        }
        return false;
    }
    void CabinHud(){
        float x=W*.5f,y=H*.5f;
        bool landing=game.flight==Contract.FlightPhase.Descending;
        if(game.Transit){
            RectFill(x-208,H-125,416,71,Ink,6);
            Label(x-200,H-120,400,40,landing?"СНИЖЕНИЕ    /    "+game.AreaTitle.ToUpperInvariant():"НАБОР ВЫСОТЫ    /    ОЦЕНКА ГРУЗА",22,Snow,1,true);
            Meter(x-178,H-72,356,6,game.passage/Contract.Landing,Gold);
            return;
        }
        if(Input.GetKey(KeyCode.J)){Notes();return;}
        RectFill(22,20,288,91,Ink,7);
        Label(40,24,248,38,"СЕВЕР    /    РЕЙС "+game.cycle.ToString("00"),22,Gold,0,true);
        Label(40,60,248,36,game.AreaTitle+"     "+game.Alive+" / 6",18,Snow);
        RectFill(W-310,20,288,91,Ink,7);
        Label(W-292,24,248,38,game.Planning?"КВОТА   "+game.target+" КР.":"ПРЕМИЯ   +"+game.serviceBonus+" КР.",22,Teal,2,true);
        Label(W-292,60,248,36,"Касса   "+game.cash+" кр.",18,Snow,2);
        RectFill(x-2,y-2,4,4,Snow,2);
        if(notice>0||game.news>0){
            RectFill(x-365,127,730,40,Ink,5);Label(x-357,127,714,40,notice>0?toast:game.bulletin,18,Gold,1);
        }
        RectFill(x-285,H-102,570,78,Ink,8);
        bool seller=game.AtCounter(me)&&game.Planning;
        string hint=game.AtCabinBench(me)?"E    Верстак    /    Подготовить припасы":
            game.AtLocker(me)?"E    Шкафчик    /    Моё снаряжение":
            game.AtShipLog(me)?"E    Открыть журнал рейса":seller?"E    Мира    /    Снаряжение":game.Planning?"E    Карта районов и высадка":"E    Итоги рейса и выбор бригады";
        Label(x-273,H-100,546,38,hint,21,Gold,1);
        Label(x-273,H-64,546,32,game.Planning?"TAB   Маршрут      Голоса за вылет   "+game.Votes(Contract.Vote.Extract)+" / "+game.Majority:"TAB   Планшет     J   Журнал",16,Snow,1);
    }
}
