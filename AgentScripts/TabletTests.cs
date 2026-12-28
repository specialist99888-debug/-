using System;
using UnityEngine;
using System.IO;
using System.Reflection;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class TabletTests {
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Hidden Play mode only");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var panel=typeof(Shift).GetField("tablet",Hidden);
        var open=typeof(Shift).GetMethod("OpenTablet",Hidden);
        var render=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var show=typeof(Shift).GetMethod("Show",Hidden);
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift);
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        int n=0;
        void Require(bool good,string msg){if(!good)throw new Exception(msg+" / "+p.p+" / "+n);n++;}
        void Frame(float dt=.04f){render.Invoke(shift,new object[]{dt});}
        void Open(int tab,int shelf=0){
            open.Invoke(shift,new[]{Enum.ToObject(open.GetParameters()[0].ParameterType,tab),(object)shelf});
            for(int j=0;j<7;j++)Frame();
            Frame(0);Canvas.ForceUpdateCanvases();
            Require(shift.mode==Shift.ScreenMode.Tablet,"open "+tab);
        }
        void Close(){show.Invoke(shift,new object[]{Shift.ScreenMode.Play});Frame(0);}
        object Ask(string name,params object[] args){
            var t=panel.GetValue(shift);return t.GetType().GetMethod(name).Invoke(t,args);
        }
        Op Click(float x,float y){
            var screen=(Vector2)Ask("PixelToScreen",new Vector2(x,y));
            var hit=(int)Ask("Pointer",screen,true);
            var cmd=(Op)Ask("Press",hit);
            if(cmd!=Op.None)c.Do(0,cmd);
            Frame(0);
            return cmd;
        }
        void Move(int id,V spot){
            var m=c.crew[id];bodies[id].enabled=false;
            m.p=spot;m.fall=m.speed=0;bodies[id].transform.position=spot;
            bodies[id].enabled=true;Physics.SyncTransforms();
        }
        void TimeSteps(int count){for(int i=0;i<count;i++)c.Step(.04f);}
        void Wire(int id,Op op){c.ReadInput(id,Contract.Command(0,0,180,0,false,-1,op));}
        void Replica(){
            using var r=new BinaryReader(new MemoryStream(c.Snapshot()));
            r.ReadByte();var m=new Contract(c.map,new CharacterController[6]);m.ReadSnapshot(r);
            Require(m.cash==c.cash&&m.cycle==c.cycle&&m.paid==c.paid&&m.serviceBonus==c.serviceBonus,"flight state");
            Require(m.Votes(Contract.Vote.Renew)==c.Votes(Contract.Vote.Renew)&&m.crew[0].armor==p.armor&&m.crew[0].frame==p.frame,"kit and votes");
            Require(r.BaseStream.Position==r.BaseStream.Length,"trailing data");
        }
        var oldAspect=shift.eye.aspect;
        for(int i=0;i<3;i++){
            shift.eye.aspect=new[]{4/3f,16/9f,21/9f}[i];
            Open(0);
            Require(Click(110,441)==Op.None&&c.paid==0,"advance blocked");
            Require(Click(266,139)==Op.None,"shop tab");
            Require((int)Convert.ChangeType(Ask("get_page"),typeof(int))==1,"tab selected");
            Click(427,140);
            Require((int)Convert.ChangeType(Ask("get_page"),typeof(int))==2,"log tab");
            Click(205,577);Frame();
            Require(Convert.ToInt32(Ask("get_page"))==6,"map tab");
            Close();
        }
        shift.eye.aspect=oldAspect;
        c.Add(1,"Стажёр");c.Add(2,"Водитель");
        Move(0,new V(20,.11f,0));p.haul=620;p.cargo=4;p.load[0]=3;p.load[1]=1;p.timber=3;p.tar=1;
        Open(0);Require(Click(380,440)==Op.None,"outside");c.Do(0,Op.Deposit);
        Require(c.paid==0&&p.haul==620,"host rejects outside settlement");
        Move(0,Contract.Spawn(0));Frame(0);
        Require(Click(379,437)==Op.None&&c.paid==0&&p.haul==620&&c.cash==90,"tablet is read-only");
        Move(0,Contract.Shed+V.right*1.72f);p.yaw=-90;c.Do(0,Op.Use);Frame();
        Require(c.GroundValue==620&&c.boardValue==0&&p.haul==0,"stored on ground");
        Require(c.CanClaim,"assignment");
        Click(237,587);Require(Click(244,405)==Op.Claim&&c.orders==1&&c.meds==1,"claim");
        c.Do(0,Op.Claim);Require(c.orders==1&&c.meds==1,"claim once");Close();
        c.cash=9000;c.Do(0,Op.Trapper);Require(!p.frame,"no sales from absent ship");
        Move(0,Contract.Spawn(0));c.day=3;c.time=Contract.Length-.01f;
        c.stations[0]=c.stations[1]=c.stations[2]=2;
        TimeSteps(1);Frame();Require(!c.Landed,"in flight");
        TimeSteps(132);Frame();Physics.SyncTransforms();
        Require(c.Landed&&c.serviceBonus==0&&c.cash==9000,"no premium before flight");
        c.Do(0,Op.Use);Require(c.state==Contract.Result.Evacuation,"no accidental boarding");
        c.InputFor(0,0,1,180,0,false,0,Op.None);
        for(int i=0;i<175&&p.p.z> -25.09f-Contract.Cabin;i++)TimeSteps(1);
        c.InputFor(0,0,0,180,0,false,0,Op.None);TimeSteps(4);
        Require(c.AtCounter(p)&&p.p.y>=3.19f&&p.p.z< -24.9f-Contract.Cabin,"walk ramp and enter hold");
        Require(PineAudio.Ground(p.p)=="metal","metal deck");
        Require(shift.transform.Find("Участок 17")!=null,"scene");
        Wire(1,Op.Renew);Wire(2,Op.Renew);
        Require(c.state==Contract.Result.Evacuation&&!c.Signed,"remote majority needs signature");Replica();
        for(int i=0;i<3;i++)Move(i,Contract.DeckSeat(i));
        p.haul=c.target;p.cargo=1;p.load[1]=1;c.Do(0,Op.Use);
        Open(5);Require(Click(271,458)==Op.None,"early departure confirmation");
        Require(Click(271,458)==Op.Launch&&c.Landed,"first departure vote");
        Wire(1,Op.Launch);Require(c.Transit&&c.cash==9000,"no invoice at takeoff");
        TimeSteps(126);Frame();
        Require(c.Assessing&&c.serviceBonus==330&&c.cash==9330,"first invoice and premium");
        Wire(1,Op.Renew);Open(5);Require(Click(393,455)==Op.None,"confirmation needed");
        Require(Click(408,452)==Op.Renew,"second click");
        Require(c.cycle==2&&c.Planning&&c.day==1&&c.paid==0&&c.Completed==0&&c.state==Contract.Result.Live,"three days renewed");
        Move(0,new V(0,3.257f+Contract.Cruise,-24.76f-Contract.Cabin));
        Open(1,3);
        var from=new V(0,4.872f,-24.76f-Contract.Cabin);
        for(int i=0;i<6;i++){
            float x=(i<3?-1.799f:1.799f)+(i%3-1)*.52f;
            foreach(var centre in new[]{new V(x,4.303f,-26.08f-Contract.Cabin),new V(x,4.48f,-26.445f-Contract.Cabin)}){
                int pick=Structures.DisplayOffer(from,(centre-from).normalized);
                Require(pick>=15&&Contract.Goods[pick].sku==Structures.DisplayItem(i),"showcase "+i+" "+pick);
                Ask("Focus",pick);Frame(0);
                Require((int)Ask("get_shelf")==pick/Contract.Rows&&c.cash==9330,"inspect before payment");
            }
        }
        Require(Structures.DisplayOffer(from,V.back)<0&&Structures.DisplayOffer(from,V.forward)<0,"aisle and away");
        Ask("Focus",18);Frame(0);
        Require(Click(278,470)==Op.Trapper&&p.frame&&p.Capacity==16,"buy pack at counter");
        Require(Click(278,470)==Op.None&&c.cash==9330-185,"already owned");
        int before=c.cash;
        for(int k=15;k<Contract.Goods.Length;k++){
            var row=Contract.Goods[k];c.Do(0,row.sku);
            if(row.sku!=Op.Trapper)before-=row.cost;
        }
        Require(before==c.cash&&p.scanner&&p.lens&&p.beacons==2&&p.bits&&p.armor==5&&p.insured&&p.dynamo&&c.meds==4,"Mira stock");
        Wire(1,Op.Trapper);Require(!c.crew[1].frame,"remote order at cargo platform denied");
        Require(c.target>3200&&c.cash==before&&p.frame&&p.armor==5&&p.banks==0&&c.meds==4,"higher target and retention");
        Open(5);Require(Click(221,485)==Op.Launch&&c.Planning,"departure vote");
        Wire(1,Op.Launch);TimeSteps(126);
        Require(c.crew[1].p==Contract.Spawn(1)&&p.p==Contract.Spawn(0),"back at base");
        Replica();Close();
        for(int k=0;k<3;k++){
            c.time=Contract.Length-.02f;TimeSteps(1);
            Require(c.ShiftNumber==Math.Min(6,5+k),"consecutive shifts");
        }
        Require(c.state==Contract.Result.Evacuation,"second landing after night six");
        c.stations[0]=c.stations[1]=c.stations[2]=2;
        TimeSteps(130);Frame();for(int i=0;i<3;i++)Move(i,Contract.DeckSeat(i));
        p.haul=c.target;p.cargo=1;p.load[0]=1;c.Do(0,Op.Use);c.time=Contract.Boarding-.01f;TimeSteps(127);
        Require(c.serviceBonus==395,"higher premium");
        c.Do(0,Op.Evacuate);Wire(1,Op.Renew);Require(c.live,"split vote");Wire(2,Op.Evacuate);
        Require(c.state==Contract.Result.Escaped,"majority boards");
        return "PASS "+n+" checks. Projected controls at 3 aspects, host ledger, ramp, all airship stock, first and second flights, voting and persistence.";
    }
}
