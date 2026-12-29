using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Fx=Contract.Fixture;

public static class PitTests
{
    public static string Run(){
        var t=new SiteTrial("Pit");
        Contract c=t.c;var p=c.crew[0];var g=c.crew[1];var m=c.pit;
        V a=Contract.PitOrigin;var down=a-V.up*Contract.SeamDepth;
        V top=a+Outposts.Approach(2,1);V centre=Contract.CageAt(0);
        void Compare(){
            var copy=t.Replica();var b=copy.pit;
            t.Check(b.fuse==m.fuse&&b.bridged==m.bridged&&b.strikes==m.strikes&&b.open==m.open&&b.core==m.core,"switches");
            t.Check(b.riders==m.riders&&b.bottom==m.bottom&&b.moving==m.moving&&Mathf.Abs(b.Height-m.Height)<.01f,"lift state");
            t.Check(copy.FuseOrder(0)==c.FuseOrder(0)&&copy.HeartPrice==c.HeartPrice&&copy.GeodePrice==c.GeodePrice,"job replica");
        }
        void Connect(){
            t.Move(0,a+Outposts.Approach(2,0),0,11);
            SitePath.Run(c,2,0,(op,n)=>t.Send(0,op,n),t.Tick,.04f);
            t.Check(m.bridged==3&&c.stations[2]==1,"grid connected");Compare();
        }
        void Walk(int who,float yaw,float span){
            var v=c.crew[who];v.yaw=yaw;
            t.Send(who,Op.None,-1,1);t.Wait(span);t.Send(who,Op.None);t.Tick(3);
        }
        void Cross(){
            t.Wait(1.81f);
            t.Check(m.moving&&c.Riding(0),"carriage in motion");
            t.Send(0,Op.Jump);t.Send(0,Op.None,-1,1);V before=p.p;
            t.Wait(3);t.Draw();Compare();
            t.Check(c.Riding(0)&&Mathf.Abs(m.Height+2.7f)<.29f&&Contract.Flat(p.p-before)<.01f&&Mathf.Abs(m.Height+a.y-p.p.y)<.091f,"stay on cage");
            t.Send(0,Op.None);t.Wait(4);t.Draw();
            t.Check(!m.moving&&m.riders==0&&Mathf.Abs(p.p.y-a.y-m.Height)<.116f,"clean arrival");
        }
        t.Drawer(2);
        t.Move(1,top);t.Send(1,Op.Use);t.Wait(.33f);t.Check(!m.Busy,"unpowered lever");
        Connect();
        t.Send(1,Op.AltUse);t.Wait(2.4f);
        t.Check(!m.moving&&m.delay>3,"delay before boarding");
        t.Send(1,Op.Brake);t.Wait(.46f);t.Check(!m.Busy,"cancel delayed run");
        t.Move(0,centre-V.right*1.94f,90);t.Send(1,Op.Use);t.Wait(2.3f);
        t.Check(!m.Busy&&!m.bottom,"jamb blocked");
        t.Move(0,centre-V.right*3.47f,90);
        Walk(0,90,.64f);t.Check(c.AtCage(p),"walk to cage");
        int cash=c.cash;t.Send(1,Op.Use);Cross();
        t.Check(c.stations[2]==2&&cash+200==c.cash&&m.bottom&&Mathf.Abs(g.p.y-a.y)<.118f,"two operators");
        Walk(0,180,1.22f);
        t.Check(p.p.z<down.z+11&&!c.AtCage(p),"walk out onto lower floor");
        t.Move(0,a+Contract.RareFace-V.forward*1.89f,0,14);
        t.Check(c.FixtureAt(p)==Fx.Geode,"seam access");t.Send(0,Op.Use,0);
        t.Check(m.strikes==0,"axe cannot mine");
        for(int i=1;i<=3;i++){
            t.Send(0,Op.Use,6);t.Send(0,Op.Use,6);t.Tick(11);
            t.Check(m.strikes==i-1&&p.stroke==Contract.SwingKind.Mining,"no hit on press "+i);
            t.Tick(1);t.Check(p.stroke==Contract.SwingKind.Fragment&&m.strikes==i,"contact "+i);
            t.Wait(.67f);
            t.Check(m.strikes==i,"bound pick strike "+i);
        }
        t.Move(0,a+Contract.RareDrop-V.up*.49f-V.forward*1.422f,0,35);
        t.Send(0,Op.Use);
        var box=c.HeldBale(0);
        t.Check(box!=null&&box.Fragile&&box.value==c.GeodePrice,"geode cargo");Compare();
        t.Move(0,down+new V(12.85f,0,11.377f));
        Walk(0,0,1.039f);t.Check(c.AtCage(p)&&c.Carrying(0),"boarding with sample");
        t.Send(0,Op.Use);Cross();
        t.Check(!m.bottom&&c.HeldBale(0)==box&&box.value==c.GeodePrice&&box.centre.y>a.y,"undamaged cargo carried up");
        Walk(0,-90,1.07f);t.Check(p.p.x<a.x+9.7f&&c.Carrying(0),"east deck unload");
        t.Begin(1);c=t.c;m=c.pit;p=c.crew[0];
        Connect();
        t.Move(0,top);t.Send(0,Op.AltUse);t.Wait(.38f);
        t.Move(0,centre-V.right*3.73f,90);
        Walk(0,90,.65f);t.Check(c.AtCage(p)&&m.delay>2,"solo boarding");
        t.Wait(m.delay+.23f);Compare();t.Wait(7.5f);
        t.Check(m.bottom&&c.AtCage(p),"delayed solo descent");
        t.Move(0,a+Contract.CoreDock-V.forward*1.88f,0,9);
        t.Check(c.FixtureAt(p)==Fx.Core,"core latch");
        t.Send(0,Op.AltUse);t.Check(!m.core,"guarded");
        t.Send(0,Op.Use);t.Wait(1.8f);t.Send(0,Op.AltUse);t.Check(!m.core,"guard still moving");
        t.Wait(1.03f);t.Send(0,Op.Use);t.Check(!m.Ready,"back out without blackout");
        t.Send(0,Op.Use);t.Wait(3.21f);t.Send(0,Op.AltUse);t.Wait(.07f);t.Draw();
        t.Check(m.core&&m.open&&c.Danger(p)=="Щелкун","daytime blackout");Compare();
        // Cover the solo exit with the player's starting flash.
        p.yaw=206;t.Send(0,Op.Flash);t.Wait(.38f);
        t.Check(c.Danger(p)=="Свет оглушил тварь","counterplay with the starting flash");
        t.Move(0,a+Contract.LowerBell-V.forward*1.473f);
        t.Check(c.FixtureAt(p)==Fx.Lift,"lower bell");t.Send(0,Op.Use);t.Wait(.25f);t.Check(!m.Busy,"power cut");
        t.Move(0,a+Contract.HeartDrop-V.up*.49f-V.forward*1.42f,0,33);
        t.Send(0,Op.Use);
        t.Check(c.HeldBale(0)?.value==c.HeartPrice,"core pickup");
        Walk(0,180,2.67f);
        t.Check(c.Carrying(0)&&p.p.z<down.z+.59f,"clear sample bench");
        Walk(0,90,2.38f);
        t.Check(c.Carrying(0)&&Mathf.Abs(p.p.x-down.x-18.47f)<.43f,"turn at service door");
        Walk(0,0,6.99f);
        t.Check(p.p.z>a.z+12.66f&&Mathf.Abs(p.p.y-a.y)<.155f&&c.HeldBale(0)?.kind==Contract.PackageKind.Cell,"carry core up emergency stairs "+c.HeldBale(0)?.kind);
        return "PASS "+t.checks+" checks, "+t.steps+" steps. Real cage, call, interlock, descent, sample return, delayed solo trip, dark exit with core.";
    }
}
