using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Fx=Contract.Fixture;

public static class PierTests
{
    public static string Run(){
        var t=new SiteTrial("Pier");var c=t.c;
        V a=Contract.Wharf,crane=a+Contract.DockMotor,front=V.forward*1.76f;
        void Enter(int hut){
            var field=typeof(Contract).GetField("routeSeed",BindingFlags.Instance|BindingFlags.NonPublic);
            for(int seed=4;seed<256;seed++){
                field.SetValue(c,seed);if(c.MarkedHouse==hut)break;
            }
            t.Check(c.MarkedHouse==hut,"missing house "+hut);
        }
        void Compare(){
            var remote=t.Replica();var b=remote.tide;var m=c.tide;
            t.Check(remote.MarkedHouse==c.MarkedHouse&&remote.PhotoHint==c.PhotoHint&&remote.PierOn==c.PierOn,"shared clue");
            t.Check(m.digit==b.digit&&m.accepted==b.accepted&&m.winch==b.winch&&m.running==b.running&&m.called==b.called&&m.delivered==b.delivered,"mechanism");
            t.Check(Mathf.Abs(m.HookHeight-b.HookHeight)<.001f&&Mathf.Abs(m.HookZ-b.HookZ)<.001f,"rope");
        }
        void Battery(bool winch){
            t.Move(1,Contract.Machine(1)-front,0,19);
            t.Send(1,Op.Use,0,0,true);t.Wait(1.45f);
            t.Check(c.courier==1,"free battery before photo",1);
            t.Move(1,(winch?crane:Contract.Machine(7))-front,0,17);
            t.Send(1,Op.Use,-1,0,true);
            t.Wait(.71f);t.Draw();
            t.Check(c.Transferred(7)&&c.WinchHandoff==winch,"transfer to selected stand",1);
            t.Wait(.21f);t.Send(1,Op.None);t.Draw();
            t.Check(c.courier<0&&c.Perk(1)&&c.PierOn!=winch&&c.tide.winch==winch,"one of two power branches",1);Compare();
        }
        int lo=20000,hi=0;
        for(int hut=0;hut<3;hut++){
            if(hut>0){t.Begin();c=t.c;}
            Enter(hut);int cash=c.cash;
            var here=a+Contract.Strongbox(hut)-front;
            t.Move(0,here);t.Send(0,Op.AltUse);
            t.Check(!c.DrawerOpen(1)&&c.tide.accepted==0,"no combination without photograph");
            t.Drawer(1);t.Move(1,Contract.Spawn(1));
            t.Move(0,a+Contract.Strongbox((hut+1)%3)-front,0,19);
            t.Send(0,Op.Use);t.Wait(.5f);
            t.Check(c.FixtureAt(c.crew[0])==Fx.Trunk&&c.tide.digit==0,"wrong house");
            t.Move(0,here,0,14);t.Send(0,Op.AltUse);t.Wait(.5f);
            t.Check(c.tide.accepted==0&&c.stations[1]==1,"incorrect digit");Compare();
            SitePath.Run(c,1,1,(op,n)=>t.Send(0,op,n),t.Tick,.04f);
            for(int i=0;i<17;i++){t.Tick(1);t.Draw();}
            t.Check(c.stations[1]==2&&c.cash==cash+200,"reward");Compare();
            var b=c.ReachBale(0);
            t.Check(b!=null,"cannot reach "+hut);
            t.Send(0,Op.Use);
            t.Check(c.HeldBale(0)==b,"first frame not held");
            t.Wait(.47f);
            t.Check(c.HeldBale(0)?.kind==Contract.PackageKind.Post&&c.HeldBale(0).value==c.CaseReward,"case handed over "+hut+" now "+b.centre+" lead "+b.lead+" value "+b.value);
            lo=Math.Min(lo,c.CaseReward);hi=Math.Max(hi,c.CaseReward);
        }
        t.Begin();c=t.c;
        Battery(false);
        var g=c.crew[1];t.Check(c.Danger(g)=="Моль","lights attract a moth",1);
        g.charge=35;t.Wait(.54f);t.Check(g.charge>40&&c.cell,"working charger",1);
        t.Move(1,Contract.Spawn(1));
        t.Move(0,crane-front);t.Send(0,Op.Use);t.Wait(.71f);
        t.Check(!c.tide.running&&c.tide.haul==0&&c.PierOn,"no simultaneous winch");
        t.Begin();c=t.c;Battery(true);t.Wait(.5f);
        g=c.crew[1];g.charge=35;
        t.Send(1,Op.AltUse);t.Wait(.53f);
        t.Check(!c.tide.running&&c.tide.haul==0&&g.charge<=35,"no horizontal pull under load",1);
        t.Send(1,Op.Use);t.Wait(2.36f);t.Draw();Compare();
        t.Check(c.tide.running&&c.tide.called&&c.Danger(g)=="Топляк","noise summons drowned",1);
        t.Send(1,Op.Brake);float height=c.tide.HookHeight;t.Wait(5.2f);
        t.Check(!c.tide.running&&c.tide.HookHeight==height&&c.Danger(g)==""&&g.hp==100,"brake preserves load and breaks pursuit",1);
        t.Send(1,Op.Use);t.Wait(2);t.Move(1,Contract.Machine(1)-front);t.Wait(.29f);
        t.Check(!c.tide.running&&c.tide.haul<1,"abandoned winch");
        t.Move(0,crane-front);
        t.Send(0,Op.Use);t.Wait(9.4f);
        t.Check(!c.tide.running&&c.tide.Stage==1,"high stop");Compare();
        t.Send(0,Op.AltUse);t.Wait(6.31f);t.Draw();
        t.Check(c.tide.running&&c.tide.HookZ> -5.2f&&c.tide.HookZ< -4.2f,"above boat");Compare();
        t.Wait(6.42f);t.Check(!c.tide.running&&c.tide.Stage==2,"rail stop");
        t.Send(0,Op.Use);t.Wait(9.65f);t.Draw();Compare();
        t.Check(!c.tide.running&&c.tide.delivered&&c.tide.Stage==3,"dock cargo");
        t.Send(0,Op.Use);t.Wait(.58f);
        t.Move(0,a+new V(-7.91f,.27f,-3.39f),90,34);
        t.Send(0,Op.Use);
        t.Check(c.HeldBale(0)?.kind==Contract.PackageKind.Diving&&c.HeldBale(0).Heavy,"take from deck");
        int boxes=0;foreach(var b in c.crates)if(b.value>0)boxes++;
        t.Check(boxes==1&&c.HeldBale(0).value==c.SalvagePay,"one delivery");
        return "PASS "+t.checks+" checks, "+t.steps+" steps. Three house variants, photo and hinged chest, "+lo+"-"+hi+" credits, exclusive light or crane, moth, drowned, brakes, alarm and pickup.";
    }
}
