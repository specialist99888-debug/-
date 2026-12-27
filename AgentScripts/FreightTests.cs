using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Q=UnityEngine.Quaternion;

public static class FreightTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Batch Play mode only");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        object Read(string field)=>typeof(Shift).GetField(field,Hidden).GetValue(shift);
        var draw=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var bodies=(CharacterController[])Read("bodies");
        var model=(Transform)Read("freightRoot");
        var art=(HandArt)Read("hands");
        shift.StartContract(0);var game=shift.game;game.Add(1,"Сосна");game.Add(2,"Кедр");
        var m=game.freight;
        int n=0,steps=0;
        float walked=0;
        void Require(bool good,string label){
            if(!good)throw new Exception(label+" time="+game.time+" at="+m.centre+" ports="+m.lead+"/"+m.mate+
                " pos="+game.crew[0]?.p+"/"+game.crew[1]?.p+" tasks="+game.crew[0]?.task+"/"+game.crew[1]?.task);
            n++;
        }
        void Place(int k,V pos){
            var p=game.crew[k];p.p=District.Ground(pos)+V.up*.065f;p.fall=p.speed=p.cool=p.strafe=p.move=0;
            var body=bodies[k];body.enabled=false;body.transform.position=p.p;body.enabled=true;
            game.map.PhysicsNear(game.crew);Physics.SyncTransforms();
        }
        void Frame(int count=1){
            for(int i=0;i<count;i++){
                game.Step(.02f);
                if(i==count-1||i%4==0)draw.Invoke(shift,new object[]{.02f});
                steps++;
            }
        }
        void Sync(){
            byte[] data=game.Snapshot();
            var replica=new Contract(game.map,bodies);
            using var r=new BinaryReader(new MemoryStream(data));
            Require(r.ReadByte()==1,"type");replica.ReadSnapshot(r);
            Require(r.BaseStream.Position==data.Length&&replica.freight.centre==m.centre&&replica.freight.lead==m.lead&&
                replica.freight.mate==m.mate&&replica.freight.status==m.status&&replica.freight.day==m.day,"freight net");
            Require(replica.crew[0].Calling==game.crew[0].Calling&&(!game.crew[0].Calling||replica.crew[0].callPoint==game.crew[0].callPoint),"marker");
        }
        void Cmd(int id,Op op=Op.None,float move=0,bool hold=false,float yaw=0){
            if(id==0)game.InputFor(id,0,move,yaw,24,false,-1,op,hold);
            else game.ReadInput(id,Contract.Command(0,move,yaw,24,false,-1,op,hold));
        }
        void Face(int id,Op op){
            V d=m.centre-game.crew[id].p;
            Cmd(id,op,0,op==Op.Use,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);
        }
        void Lift(int id){Face(id,Op.Use);Frame(36);Require(m.Holds(id),"grip "+id);}
        V start=Contract.Manifest.DropSite(1);
        Place(0,start-V.forward*1.84f);Place(1,start+V.forward*1.32f);Place(2,start+V.right*1.49f);
        Frame(5);
        Require(model.gameObject.activeInHierarchy&&game.CanReachCase(0)&&m.Price==320,"spawn");
        Cmd(0,Op.Use,0,true);Frame(16);
        Require(game.crew[0].task==game.FreightTask&&m.lead<0&&!art.Showing(0),"work rig");
        Cmd(0);Frame(2);
        Require(game.crew[0].task<0&&m.lead<0,"cancel");
        Lift(0);Frame(18);
        Require(!game.CanReachCase(0)&&game.Hands(0).kind==Contract.Gesture.Freight&&!art.Showing(0),"tool hidden");
        var p=game.crew[0];float battery=p.charge;
        Cmd(0,Op.CallCrew);Cmd(0,Op.CallCrew);
        Require(p.Calling&&p.charge==battery-4,"radio cost and cooldown");
        V marker=p.callPoint;Sync();
        Cmd(0,Op.BreakSeal);Cmd(0,Op.Use);
        Require(m.lead==0&&game.paid==0&&m.Available,"unload outside");
        Cmd(0,Op.SignalPing);Require(m.Holds(0)&&p.signal>4&&game.Hands(0).kind==Contract.Gesture.Freight,"home beacon with cargo");
        int ammo=p.ammo;p.shellGun=true;p.tube=6;
        game.InputFor(0,0,0,0,0,false,2,Op.Attack);
        Require(p.tool==0&&p.ammo==ammo&&p.tube==6,"free gun exploit");
        V before=p.p;Cmd(0,Op.None,1);Frame(30);Cmd(0);Frame(3);
        float solo=Contract.Flat(p.p-before)/.6f;
        Require(solo>2.4f&&solo<2.9f&&p.callPoint==marker,"solo pace and fixed signal");
        var obstacle=new GameObject("Gate stanchion");
        var wall=obstacle.AddComponent<BoxCollider>();wall.size=new V(6,3,.18f);
        wall.center=p.p+V.up+V.forward*2.15f;
        try{
            Physics.SyncTransforms();Cmd(0,Op.None,1);Frame(46);Cmd(0);
            Require(m.lead==0&&m.centre.z<wall.center.z-.46f&&Contract.Flat(m.centre-p.p)>.79f,"front stops before wall");
            var nearWall=p.p;
            Cmd(0,Op.None,-1);Frame(15);Cmd(0);Frame(5);
            Require(p.p.z<nearWall.z-.57f&&m.lead==0,"can reverse from obstacle");
            Require(m.centre.y-p.p.y<.8f&&m.centre.y-p.p.y>.54f,"lower grip on downward glance");
        }finally{
            wall.enabled=false;UnityEngine.Object.Destroy(obstacle);
        }
        Place(1,p.p+V.right*1.72f);Place(2,p.p+V.forward*2);
        Frame(2);Face(1,Op.Use);Face(2,Op.Use);Frame(38);
        Require(m.lead==0&&m.mate==1&&!m.Holds(2),"two handles only");
        Sync();before=p.p;Cmd(0,Op.None,1);Cmd(1,Op.None,-1);Frame(20);
        Require(Contract.Flat(p.p-before)<.09f,"opposite push");
        Cmd(0,Op.None,1);Cmd(1,Op.None,1);Frame(25);Cmd(0);Cmd(1);Frame(3);
        float pair=Contract.Flat(p.p-before)/.5f;
        Require(m.Tandem&&pair>5.2f&&pair<6.2f,"pair pace");
        Cmd(0,Op.DropCase);Frame(2);
        Require(m.lead==1&&m.mate<0&&art.Showing(0),"handover");
        game.Remove(1);Frame(20);Require(m.lead==-1&&m.Available,"disconnect");
        game.Add(1,"Берёза");Place(1,m.centre-V.forward*1.95f);Frame(4);Lift(1);
        game.crew[1].hp=0;Frame(2);Require(m.lead<0&&m.Available,"downed porter");
        game.crew[1].hp=100;
        Cmd(1);Place(0,m.centre-V.forward*1.93f);Frame(3);
        Lift(0);int flashes=p.flashes;
        Cmd(0,Op.Flash);Frame(3);
        Require(m.lead<0&&p.flashes==flashes-1,"drop to flash");
        game.time=Contract.Length-.01f;Frame(1);
        Require(game.day==2&&m.day==2&&m.Price==410&&m.Available,"new day");
        game.time=15;m.Place(1);Place(0,start-V.right*.88f);Place(1,start+V.right*.88f);
        game.Remove(2);Frame(3);Lift(0);
        // Line up along the marked north road, then turn as a pair through the camp gate.
        Place(1,p.p+V.right*1.74f);Frame(3);Lift(1);
        void Walk(V goal){
            int ticks=0;
            while(Contract.Flat(goal-m.centre)>.65f&&ticks++<810&&m.Tandem){
                V d=goal-m.centre;float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                Cmd(0,Op.None,1,false,yaw);Cmd(1,Op.None,1,false,yaw);
                var b=m.centre;Frame(2);walked+=Contract.Flat(m.centre-b);
            }
            Require(m.Tandem&&Contract.Flat(goal-m.centre)<.75f,"route to "+goal);
        }
        Walk(new V(-22,0,54));Walk(new V(0,0,36));Walk(new V(0,0,7));
        Cmd(0);Cmd(1);Frame(3);
        Require(!p.Calling&&game.InReceiving,"arrival");
        Cmd(1,Op.BreakSeal);Require(m.Tandem,"only lead can settle");
        game.paid=game.target-210;int cash=game.cash;
        Cmd(0,Op.Use);Cmd(0,Op.Use);Frame(3);
        Require(game.paid==game.target&&game.cash==cash+110&&m.status==Contract.Shipment.Credit&&!model.gameObject.activeInHierarchy,"seal paid once");
        Sync();
        int planks=game.boards,steel=game.steel,meds=game.meds;flashes=p.flashes;
        m.Place(3);m.centre=District.Ground(p.p+V.forward*1.8f)+V.up*.395f;
        p.cool=0;Frame(2);Lift(0);
        Cmd(0,Op.BreakSeal);Cmd(0,Op.BreakSeal);Frame(4);
        Require(game.boards==planks+5&&game.steel==steel+3&&game.meds==meds+2&&p.flashes==flashes+1&&m.status==Contract.Shipment.Supplies,"inventory awarded once");
        Sync();
        shift.StartContract(0);
        return $"PASS {n} freight checks     {steps} steps, actual team route {walked:F1} m, solo {solo:F2}, pair {pair:F2} m/s, beacon, release, interruption and both rewards";
    }
}
