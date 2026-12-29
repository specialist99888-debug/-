using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Kind=Contract.PackageKind;

// Exercise the real vessel, gate and scales via authority input and network commands.
public static class VoyageTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Hidden Play only");
        var s=UnityEngine.Object.FindFirstObjectByType<Shift>();
        object Field(string name)=>typeof(Shift).GetField(name,Hidden).GetValue(s);
        var deck=(Transform)Field("ship");
        var ramp=(Transform)Field("shipRamp");
        var door=(Transform)Field("holdDoor");
        var markers=ramp.Find("Посадочные огни");
        var bodies=(CharacterController[])Field("bodies");
        var redraw=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var flight=typeof(Shift).GetMethod("CheckFlights",Hidden);
        var start=typeof(Shift).GetMethod("DepartFromShip",Hidden);
        int checks=0,steps=0,maxSize=0;
        Contract c=null;
        Contract.Crew p=null;
        void Require(bool good,string reason){
            if(!good)throw new Exception(reason+" ["+checks+"] at "+p.p+" / "+c.flight+" / "+c.state+" / "+c.time+" / "+c.GroundValue+" "+c.MovingValue+" "+c.boardValue);
            checks++;
        }
        void Frame(){
            flight.Invoke(s,null);redraw.Invoke(s,new object[]{.04f});Physics.SyncTransforms();
        }
        void Step(int n=1){
            for(int j=0;j<n;j++){
                c.Step(.04f);steps++;
                if(c.Transit||c.Airborne||c.state==Contract.Result.Evacuation&&c.time<5.2f)Frame();
            }
        }
        void Move(int id,V spot,float yaw=0){
            var v=c.crew[id];bodies[id].enabled=false;
            v.p=spot;v.fall=v.speed=v.move=v.strafe=v.pitch=0;v.yaw=yaw;
            bodies[id].transform.position=spot;bodies[id].enabled=true;Physics.SyncTransforms();
        }
        void Send(int id,Op op,float yaw=180,float walk=0,float pitch=0){
            if(id==0)c.InputFor(0,0,walk,yaw,pitch,false,-1,op);
            else c.ReadInput(id,Contract.Command(0,walk,yaw,pitch,false,-1,op));
        }
        void Compare(){
            var snapshot=c.Snapshot();maxSize=Math.Max(maxSize,snapshot.Length);
            using var r=new BinaryReader(new MemoryStream(snapshot));
            var m=new Contract(c.map,new CharacterController[6]);r.ReadByte();m.ReadSnapshot(r);
            Require(m.flight==c.flight&&m.territory==c.territory&&m.weatherId==c.weatherId&&m.clearances==c.clearances&&m.archiveNotes==c.archiveNotes,"route replica");
            Require(m.GroundValue==c.GroundValue&&m.MovingValue==c.MovingValue&&m.boardValue==c.boardValue&&m.boardCount==c.boardCount&&m.Packed==c.Packed,"load replica");
            Require(m.soldValue==c.soldValue&&m.droppedValue==c.droppedValue&&m.passengers==c.passengers&&m.stranded==c.stranded,"loss replica");
            for(int j=0;j<c.crates.Length;j++){
                var a=c.crates[j];var b=m.crates[j];
                Require(a.value==b.value&&a.stored==b.stored&&a.kind==b.kind&&a.lead==b.lead&&a.mate==b.mate&&(a.centre-b.centre).sqrMagnitude<.0001f,"cargo replica "+j);
            }
            Require(r.BaseStream.Position==r.BaseStream.Length,"trailing bytes");
        }
        void Begin(int people){
            start.Invoke(s,new object[]{0,false});c=s.game;p=c.crew[0];
            for(int j=1;j<people;j++)c.Add(j,"Борт "+j);
            Frame();Step(6);
            Require(c.Planning&&c.time==0&&deck.gameObject.activeSelf&&door.gameObject.activeInHierarchy&&!ramp.gameObject.activeInHierarchy,"initial planning");
            Require(markers&&!markers.gameObject.activeInHierarchy,"no approach lights left in midair");
            Require(c.Aboard==people&&c.Alive==people,"roster");
            Send(0,Op.Region4);Require(c.territory==0,"undiscovered region");
            Send(0,Op.None,0,1);Step(20);Send(0,Op.None);
            Require(p.p.z< -20&&p.p.z> -20.6f&&p.p.y>Contract.Cruise+3.1f,"airlock blocks movement");
            int wait=c.Majority;
            for(int j=0;j<wait;j++){Require(c.Planning,"too early");Send(j,Op.Launch);}
            Require(c.Transit,"departure");
            Step(124);Require(c.Transit&&c.time==0,"briefing does not tax daylight");Step(1);Frame();
            if(c.Transit)Step();
            Frame();
            Require(!deck.gameObject.activeInHierarchy&&!c.Airborne&&c.day==1&&c.time<=.05f,"on site");
        }
        void Arrive(){
            c.day=3;c.time=Contract.Length-.01f;Step();Frame();
            Require(!c.Landed&&c.state==Contract.Result.Evacuation&&c.open[2],"open southern gate");
            Step(129);Frame();
            Require(c.Landed&&!door.gameObject.activeInHierarchy&&ramp.gameObject.activeInHierarchy,"ramp deploys");
            var box=markers.GetComponent<Renderer>().bounds;
            Require(markers.gameObject.activeInHierarchy&&Mathf.Abs(box.min.y)<.012f&&Mathf.Abs(box.center.z+12.51f)<.03f,"landing markers touch ground");
        }
        void Load(int price){
            p.load[2]=1;p.cargo=1;p.haul=price;
        }
        Begin(1);
        Move(0,Contract.Shed+new V(1.81f,.1f,0));Load(350);Send(0,Op.Use,90);
        Require(p.haul==350&&c.GroundValue==0,"cannot stow backwards");
        Send(0,Op.Sell,-90);Require(c.ConfirmSale(0)&&p.haul==350,"double confirmation");
        Step(101);Send(0,Op.Sell,-90);Require(c.soldValue==0,"expired sale");
        Send(0,Op.Sell,-90);Require(c.soldValue==350&&c.cash==335&&p.haul==0,"final sale");
        Load(934);Send(0,Op.Use,-90);Send(0,Op.Use,-90);
        Require(c.GroundValue==934&&!c.Portage(0),"no unsealing before landing");
        Arrive();Send(0,Op.Use,-90);Step();Compare();
        Require(c.MovingValue==934&&c.Portage(0)&&c.GroundValue==0,"pickup from actual shelf");
        void Walk(int id,V destination,int limit){
            var a=c.crew[id];
            for(int n=0;n<limit;n++){
                V d=destination-a.p;
                if(Contract.Flat(d)<.195f)break;
                Send(id,Op.None,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,1);Step();
            }
            Send(id,Op.None);Require(Contract.Flat(a.p-destination)<.23f,"walk to "+destination+" actual "+a.p);
        }
        Walk(0,V.back*9,70);Walk(0,Contract.RampScale,156);Step(5);
        Require(c.CanStow(0)&&c.OnDeck(p),"physical pickup survives ramp");
        Send(0,Op.Use);Send(0,Op.Use);Step();Compare();
        Require(c.boardValue==934&&c.boardCount==1&&c.GroundValue==0&&c.MovingValue==0&&!c.Portage(0),"no duplicate");
        int calls=0;
        c.Signal+=(id,msg,sfx)=>{if(id<0&&sfx=="mira"+(new[]{150,90,60,30,10,0})[calls])calls++;};
        foreach(int when in new[]{150,90,60,30,10}){
            c.time=Contract.Boarding-when-.01f;Step(4);
        }
        Require(calls==5,"one crew-wide call at each threshold");
        c.time=Contract.Boarding-.02f;Step(130);
        Require(!c.live&&c.state==Contract.Result.Defaulted&&c.passengers==1&&c.serviceBonus==0,"partial load loses");
        Begin(6);
        c.looted=0x40;
        for(int i=1;i<6;i++)Move(i,Contract.Spawn(i));
        p.longGun=true;Load(c.target);Move(0,Contract.Shed+new V(1.95f,.081f,0));Send(0,Op.Use,-90);
        Arrive();
        Send(0,Op.Use,-90);Send(1,Op.Use,-90);
        Require(c.Portage(0)&&!c.Portage(1)&&c.Packed==c.target,"one claim");
        Move(0,new V(-.87f,.1f,-8.12f),180);Step(14);
        Move(1,new V(.87f,.1f,-8.12f),-90);Send(1,Op.Use,-110,0,20);
        Require(c.HeldBale(0)!=null&&c.HeldBale(0).Pair,"join heavy load");Compare();
        Send(0,Op.None,180,1);Send(1,Op.None,180,1);
        for(int i=0;i<110&&p.p.z> -21.14f;i++)Step();
        Send(0,Op.None);Send(1,Op.None);Step(4);
        Require(c.HeldBale(0)?.Pair==true&&c.CanStow(0)&&!c.CanStow(1),"pair aboard");
        Send(1,Op.Use);Require(c.boardValue==0,"helper cannot claim");
        Send(0,Op.Use);Send(1,Op.Use);Send(0,Op.Launch);
        Require(c.Landed&&!c.Signed&&c.Votes(Contract.Vote.Extract)==0&&c.boardValue==c.target,"no premature lift");
        for(int i=2;i<6;i++)Move(i,Contract.DeckSeat(i));
        for(int i=0;i<3;i++)Send(i,Op.Launch);
        Require(c.Landed,"six need four");Send(3,Op.Launch);Step(128);
        Require(c.Assessing&&c.passengers==6&&c.cash==90+540&&c.archiveNotes==0x40,"six in air");
        Compare();for(int i=0;i<4;i++)Send(i,Op.Renew);
        Require(c.Planning&&c.cycle==2&&p.longGun&&c.ReadNote(6)&&!c.Opened(6)&&c.boardValue==0,"archive not confused with unopened chest");
        int funds=c.cash,spares=c.steel,planks=c.boards;
        Send(1,Op.Stock,90);Send(0,Op.MinerLight);
        Require(c.cash==funds,"no remote workbench or purchase from seat");
        var work=new V(1.59f,Contract.Cruise+3.285f,-24.03f);
        Move(1,work,-90);Send(1,Op.Stock,-90);
        Require(!c.AtCabinBench(c.crew[1])&&c.cash==funds,"need to face workbench");
        Send(1,Op.Stock,90);
        Require(c.AtCabinBench(c.crew[1])&&c.cash==funds-85&&c.steel==spares+1&&c.boards==planks+3,"guest uses workbench");
        Send(1,Op.GateN,90);Send(1,Op.MinerLight,90);
        Require(c.gates[0]==0&&c.boards==planks+3&&c.cash==funds-85,"no yard or pilot purchases at bench");
        Move(0,new V(-1.6f,work.y,-23.39f),-90);
        Require(!c.AtShipLog(p),"route chart straight ahead");p.pitch=31;
        Require(c.AtShipLog(p),"look down at log");
        foreach(int sign in new[]{-1,1}){
            Move(0,new V(1.6f*sign,work.y,-25.65f),sign*90);
            Require(c.AtLocker(p)&&!c.AtShipLog(p)&&!c.AtCabinBench(p),"locker working side "+sign);
        }
        Move(0,new V(0,work.y,-29.4f),180);
        Require(c.AtCounter(p),"reach Mira in extended cabin");Send(0,Op.MinerLight);
        Require(c.cash==funds-85-Contract.PriceOf(Op.MinerLight),"buy headlamp from Mira");
        Begin(2);
        Move(0,new V(-.89f,.07f,-6.62f),180);
        Require(c.PlaceFind(p.p+V.up*.34f+V.back,Kind.Vessel,480,180),"spawn fragile");
        Send(0,Op.Use,180,0,40);Step(4);Require(c.Portage(0),"fragile lift");
        Send(0,Op.DropCase);Require(c.droppedValue==60&&c.crates[Contract.Slots].value==420,"fragile loss on drop");
        Send(0,Op.DropCase);Require(c.droppedValue==60,"no duplicated fall");
        Send(0,Op.Use,180,0,32);Step(8);
        var box=c.HeldBale(0);
        Require(box!=null,"retake fragile");c.Remove(0);
        Require(box.lead<0&&box.value==420,"disconnect releases single claim");
        c.Add(0,"Старший");p=c.crew[0];
        Move(0,new V(-4.42f,.09f,-5.56f),-90);
        c.PlaceFind(new V(-6.19f,.6f,-5.56f),Kind.Vault,540);
        Send(0,Op.Use,-90);Require(!c.Portage(0),"closed rack cannot be looted through backing");
        for(int i=0;i<c.crates.Length;i++){
            var b=c.crates[i];b.value=300;b.kind=Kind.Timber;
            b.stored=i<Contract.Slots;b.centre=b.stored?Contract.Shelf(i):V.right*(18+3*i);
        }
        Compare();
        Require(maxSize<8192,"full cargo packet");
        s.StartContract(0);redraw.Invoke(s,new object[]{0f});
        return $"PASS {checks} voyage checks, {steps} steps, full snapshot {maxSize} bytes. Gate, deck, rack, scale, sale, expiry, partial loss, fragile claims, two porters, 6-seat vote and renewal.";
    }
}
