using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Fx=Contract.Fixture;

public static class MillTests
{
    public static string Run(){
        var t=new SiteTrial("Mill");
        var c=t.c;var p=c.crew[0];var g=c.crew[1];var m=c.mill;
        V At(int i)=>District.Sites[0]+Outposts.Approach(0,i);
        void Compare(){
            var copy=t.Replica();var b=copy.mill;
            t.Check(b.cranks==m.cranks&&b.pin==m.pin&&b.boxes==m.boxes&&b.gear==m.gear&&b.power==m.power&&b.clicked==m.clicked,"switches");
            t.Check(b.heat==m.heat&&b.load==m.load&&b.detent==m.detent&&copy.MillTarget==c.MillTarget&&copy.PinGoal==c.PinGoal&&copy.Belt==c.Belt,"gauges");
        }
        t.Drawer(0);
        t.Move(1,Contract.Spawn(1));
        t.Move(0,At(1),0,13);t.Send(0,Op.AltUse);
        t.Check(!m.power,"motor before pin");
        t.Move(0,At(0),0,11);t.Send(0,Op.AltUse,5);t.Wait(.47f);
        t.Check(c.stations[0]==0&&m.pin==0&&c.FixtureAt(p)==Fx.MillPin,"incorrect alignment");
        SitePath.Run(c,0,0,(op,n)=>t.Send(0,op,n),t.Tick,.04f);
        t.Check(c.stations[0]==1,"drive fixed");Compare();
        int cash=c.cash;var health=p.hp;
        t.Move(0,At(1),0,13);t.Send(0,Op.Use,0);t.Wait(.7f);t.Send(0,Op.Use);
        t.Check(m.cranks==1&&!m.Safe,"unsafe double stroke");
        for(int i=1;i<Contract.Turns;i++){
            t.Wait(i==1?2.9f:3.58f);t.Draw();t.Send(0,Op.Use);
            t.Check(m.cranks==i+1||m.boxes==1&&i==Contract.Turns-1,"silent feed "+i);Compare();
        }
        t.Wait(1);t.Draw();
        t.Check(p.hp==health&&!m.power&&!m.clicked&&m.boxes==1&&c.stations[0]==2&&c.cash==cash+200,"one quiet crate");
        t.Send(0,Op.Use);t.Wait(1);t.Check(m.boxes==1&&m.cranks==0,"one manual only");
        t.Move(1,Contract.MillStop-V.forward*1.6f,0,9);
        t.Check(c.FixtureAt(g)==Fx.MillBrake,"emergency button",1);
        t.Send(0,Op.AltUse);
        void Align(bool correct){
            int goal=correct?c.MillTarget:c.MillTarget==3?2:c.MillTarget+1;
            if(m.gear!=goal)t.Send(0,m.gear<goal?Op.Use:Op.AltUse);
        }
        for(int j=0;j<21;j++){Align(true);t.Tick(6);}
        t.Draw();Compare();
        t.Check(m.power&&m.load>.15f&&m.clicked&&c.Danger(p)=="Щелкун","motor draws Rattle");
        float progress=m.load;
        t.Send(1,Op.Use);t.Wait(1.35f);
        t.Check(!m.power&&m.load==progress&&m.heat<.01f,"remote emergency preserves feed");
        // Isolate gearbox and overheating after observing the encounter.
        c.InitHorrors();
        t.Send(0,Op.AltUse);
        for(int j=0;j<37&&m.power;j++){Align(false);t.Tick(6);}
        t.Check(!m.power&&m.cooldown>6&&m.heat>.91f&&m.load>=progress,"heat trip");
        t.Wait(1);t.Send(0,Op.AltUse);t.Check(!m.power,"cooling lockout");Compare();
        t.Wait(9);t.Send(0,Op.AltUse);t.Wait(.72f);t.Send(0,Op.Brake);
        t.Check(!m.power,"operator stop");
        t.Wait(1.15f);t.Send(0,Op.AltUse);
        for(int j=0;j<220&&m.power;j++){
            Align(true);t.Tick(6);
            if(j%15==0){t.Draw();Compare();}
        }
        t.Check(m.Exhausted&&!m.power&&c.cash==cash+200,"three crates and one bonus");
        t.Wait(1);t.Send(0,Op.AltUse);t.Check(!m.power,"line exhausted");
        for(int i=0;i<3;i++){
            int who=i%2;var at=Contract.Outfeed(i);
            at.y=District.Sites[0].y;
            t.Move(who,at-V.forward*1.61f,0,34);
            var b=c.ReachBale(who);
            t.Check(b!=null&&b.Heavy&&b.kind==Contract.PackageKind.Timber&&b.value==c.MillPay(i),"pallet reach "+i,who);
            t.Send(who,Op.Use);t.Wait(.4f);
            t.Check(c.HeldBale(who)==b,"take "+i,who);
            t.Send(who,Op.DropCase);t.Wait(.31f);
            t.Check(!c.Carrying(who),"release "+i,who);
        }
        return "PASS "+t.checks+" checks, "+t.steps+" live steps. Silent feed, Rattle, interlock, overheat, two brakes, three heavy crates and shared drawer.";
    }
}
