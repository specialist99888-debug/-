using System;
using UnityEngine;
using System.IO;
using System.Reflection;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class FrontierTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run()
    {
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Test requires hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var detail=typeof(Shift).GetMethod("UpdateDetail",Hidden);
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift);
        var body=bodies[0];
        shift.StartContract(0);
        var c=shift.game;var p=c.crew[0];
        int checks=0;
        void Require(bool ok,string reason){
            if(!ok)throw new InvalidOperationException(reason+" at "+p.p+" time "+c.time+" task "+p.task+" hp "+p.hp);
            checks++;
        }
        void Tick(int n){
            for(int i=0;i<n;i++)c.Step(.04f);
        }
        void Refresh(){
            detail.Invoke(shift,new object[]{false,.04f});Physics.SyncTransforms();
        }
        void Move(V pt){
            c.InitHorrors();
            c.InputFor(0,0,0,0,0,false,0,Op.None);
            body.enabled=false;p.p=pt+V.up*.11f;p.fall=0;
            body.transform.position=p.p;body.enabled=true;
            c.map.PhysicsNear(c.crew);Refresh();Tick(10);
            Require(Contract.Flat(pt-p.p)<.65f&&Mathf.Abs(pt.y-p.p.y)<1.1f,"Blocked approach "+pt);
        }
        void Input(Op command){
            c.InputFor(0,0,0,p.yaw,p.pitch,false,-1,command);
        }
        void Work(int task){
            Require(c.FieldJob(p)==task,"Looking for "+task+" found "+c.FieldJob(p));
            int tool=c.WorkTool(task);
            if(tool>0){
                c.InputFor(0,0,0,c.Bearing,0,false,0,Op.Use,true);
                Require(p.task<0,"Wrong tool accepted "+task);
            }
            c.InputFor(0,0,0,c.Bearing,0,false,Mathf.Max(0,tool),Op.Use,true);
            Require(p.task==task,"Could not start "+task+" / "+c.Condition(p,task));
            Tick(Mathf.CeilToInt(c.Duration(task)/.04f)+1);
            Require(p.task<0,"Did not finish "+task);
            if(c.IsChest(task)){
                Require(c.ChestReady(task)&&c.FieldJob(p)==task,"Lifted lid has contents "+task);
                Tick(10);c.InputFor(0,0,0,c.Bearing,0,false,0,Op.Use,true);
                Tick(18);
            }
        }
        void Project(int j){
            Move(Contract.Machine(j)-V.forward*1.35f);
            Work(c.FirstMachine+j);
        }
        c.receipts=c.cash=1065;
        Move(Contract.Dock-V.forward*1.6f);Input(Op.Reserve);
        Require(c.cash==1065&&c.paid==0,"Reserve");
        Input(Op.Reserve);Require(c.cash==1065&&c.paid==0,"Reserve twice");
        c.cash+=650;c.receipts+=650;Input(Op.Pay100);Input(Op.Pay500);Require(c.cash==1715&&c.paid==0,"Partial transfers");
        p.timber=p.load[0]=p.load[2]=p.load[1]=1;p.cargo=3;p.haul=185;
        Input(Op.Recycle);Require(p.cargo==1&&p.haul==65&&c.boards==6&&c.steel==3,"Recycle");
        Move(Contract.Shed+V.right*1.76f);p.yaw=-90;
        Input(Op.Sell);Input(Op.Sell);Require(p.cargo==0&&c.cash==1760,"Sell");
        Move(Contract.Dock-V.forward*1.6f);
        Input(Op.GateN);Input(Op.SnareN);Refresh();
        Require(c.gates[0]==3&&c.traps[0]&&c.boards==3&&c.steel==2,"Construction");
        Move(Contract.Gate(0)-V.forward*2);
        c.InputFor(0,0,1,0,0,false,0,Op.None);Tick(14);
        Require(p.p.z<11.38f,"Gate collision");
        Input(Op.GateLever);Refresh();Require(c.open[0],"Open");
        c.InputFor(0,0,1,0,0,false,0,Op.None);Tick(10);
        Require(p.p.z>12.5f,"Gate passage");
        Input(Op.GateLever);Require(!c.open[0],"Close");
        Move(Contract.Machine(9)-V.forward*1.35f);
        Input(Op.Use);Require(p.task<0&&!c.Unlocked(0),"Unpowered lock");
        for(int i=0;i<Trails.Points.Length;i++){
            Move(Trails.At(i)-V.forward*1.5f);
            Work(c.FirstTrail+i);
            Require(c.Searched(i)&&c.FieldJob(p)<0,"Loot once "+i);
        }
        int cards=c.keyring>>12;Require(cards>0,"Keycard");
        Project(9);Require(c.Unlocked(0)&&(c.keyring>>12)==cards-1,"Keycard lock");
        for(int i=0;i<6;i++){
            c.stations[i]=2;
            if(i>0)Project(i+9);
            Require(c.Unlocked(i),"Unlocked "+i);
            Refresh();
            c.InputFor(0,0,1,0,0,false,0,Op.None);Tick(24);
            Require(p.p.z>Contract.Machine(i+9).z+2,"Inside "+i);
            Move(Contract.Machine(i+15)+V.forward*2);
            Require(c.FieldJob(p)<0,"Loot through the back wall "+i);
            Project(i+15);Require(c.Emptied(i),"Loot safe "+i);
        }
        int planks=c.boards;
        Project(0);Require(c.sawTime>8&&!c.sawReady,"Saw started");Tick(230);
        Require(c.sawReady,"Saw completed");Project(8);
        Require(c.boards==planks+5&&c.Perk(0)&&!c.sawReady,"Claim boards");
        Project(1);Require(c.courier==0,"Carry battery");Project(7);
        Require(c.cell&&c.courier<0,"Battery");
        Project(2);Require(c.calibrated,"Mine upgrade");
        Move(Contract.Machine(3)-V.forward*1.35f);
        Input(Op.Use);Require(p.task<0,"Incorrect bearing");
        Project(3);Require(c.transmitter,"Transmitter");Input(Op.Radio);Require(c.radioDelay==64,"Radio");
        Move(Contract.Machine(4)-V.forward*1.35f);
        c.InputFor(0,0,0,0,0,false,7,Op.Use,true);Require(p.task<0,"Sample missing");
        p.load[4]=1;p.cargo=1;p.haul=115;
        Input(Op.Lamp);Input(Op.Use);Require(p.task<0,"Light spoiled sample");Input(Op.Lamp);
        int stock=c.meds;Project(4);Require(c.meds==stock+4&&p.haul==0&&p.cargo==0,"Serum");
        Project(5);Require(c.wheels==1,"West valve");Project(6);Require(c.relay&&c.wheels==3&&c.perks==63,"East valve");
        c.broken=true;Tick(1);Require(c.backup==105&&c.powered,"Double reserve");
        var peer=new Contract(c.map,bodies);
        using(var reader=new BinaryReader(new MemoryStream(c.Snapshot()))){
            reader.ReadByte();peer.ReadSnapshot(reader);
        }
        Require(peer.perks==63&&peer.scavenged==c.scavenged&&peer.Emptied(5)&&peer.keyring==c.keyring&&peer.meds==c.meds&&peer.backup==105&&peer.traps[0],"Replica");
        return "PASS "+checks+" checks. Legacy payment rejection, recycling, sale, gate passage, 62 field caches, 6 locked rooms, 9 machines and wire state.";
    }
}
