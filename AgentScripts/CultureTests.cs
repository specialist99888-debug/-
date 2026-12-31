using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Fx=Contract.Fixture;

public static class CultureTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Culture");
        Contract c=t.c;var p=c.crew[0];var q=c.crew[1];
        var m=c.culture;
        V desk=Contract.Still-V.forward*1.88f, vent=Contract.Bypass-V.forward*1.83f;
        void Sync(){
            Contract remote=t.Replica();
            bool Equal(Contract a){
                var v=a.culture;
                return v.stage==m.stage&&v.gauge==m.gauge&&v.elapsed==m.elapsed&&v.lockout==m.lockout&&v.hold==m.hold&&
                  v.running==m.running&&v.claimed==m.claimed&&v.convert==m.convert&&v.cells==m.cells&&v.faults==m.faults&&
                  v.relief==m.relief&&v.trip==m.trip&&a.CultureGoal==c.CultureGoal&&a.CulturePay==c.CulturePay;
            }
            var packet=c.FieldFrame();
            using var r=new BinaryReader(new MemoryStream(packet));
            t.Check(r.ReadByte()==6,"field type");
            remote.ReadFieldFrame(r);t.Check(Equal(remote),"remote gauge");
            var copy=new Contract(c.map,new CharacterController[6]);
            copy.ReadJournal(c.Journal());t.Check(Equal(copy),"checkpoint");
            Array.Resize(ref packet,packet.Length+1);
            using var broken=new BinaryReader(new MemoryStream(packet));broken.ReadByte();
            try{remote.ReadFieldFrame(broken);throw new Exception("extra bytes accepted");}
            catch(InvalidDataException){t.Check(Equal(remote),"damaged frame not applied");}
        }
        void Complete(int who){
            if(!m.running)t.Send(who,Op.AltUse);
            t.Check(m.running,"resume experiment",who);
            int k=0;
            while(k++<95&&!m.Ready){
                // Human reaction time. Only one press every 0.4 seconds.
                float difference=c.CultureGoal-m.gauge;
                if(Mathf.Abs(difference)>4.4f)t.Send(who,difference>0?Op.Use:Op.Brake);
                t.Wait(.4f);
                if(k%7==0){t.Draw();Sync();}
            }
            t.Check(m.Ready&&!m.running,"all stages "+m.stage+" / "+m.gauge,who);
            t.Wait(1.31f);
        }
        t.Drawer(4);
        t.Move(0,desk,0,9);t.Move(1,vent,0,14);
        t.Check(c.FixtureAt(p)==Fx.Still&&c.FixtureAt(q)==Fx.Bypass,"two controls");
        t.Send(0,Op.AltUse);t.Send(1,Op.Use);t.Check(!m.running&&m.relief==0,"unpowered");
        for(int i=0;i<2;i++){
            t.Move(0,Contract.Lab+Outposts.Approach(4,i),0,13);
            t.Send(0,Op.Use,Contract.JobTool(4,i),0,true);
            t.Wait(3.83f);t.Send(0,Op.None);t.Draw();
            t.Check(c.stations[4]==i+1,"restore lab "+i);
        }
        t.Move(0,desk,0,9);t.Send(0,Op.AltUse);t.Wait(.5f);
        float rate=c.FlowRate;
        t.Send(1,Op.Use);t.Send(1,Op.Use);
        t.Check(Mathf.Abs(c.FlowRate)<Mathf.Abs(rate)*.41f&&m.relief==8&&m.returnTime==17,"single bypass");
        Sync();t.Wait(.64f);
        t.Send(0,Op.AltUse);t.Check(!m.running,"close valve");
        float held=m.gauge;t.Wait(.68f);t.Check(m.gauge==held,"pause");
        t.Send(0,Op.AltUse);t.Wait(.48f);
        t.Move(0,Contract.Lab+V.right*4);
        t.Check(!m.running,"auto stop when both leave");
        int start=c.CulturePay;
        t.Move(1,desk,0,8);t.Send(1,Op.AltUse);t.Wait(.52f);
        for(int i=0;i<9&&m.running;i++){t.Send(1,Op.Use);t.Wait(.35f);}
        t.Check(m.faults==1&&m.trip>0&&c.CulturePay==start-85,"pressure trip");Sync();
        t.Send(1,Op.AltUse);t.Check(!m.running,"trip has a cooldown");t.Wait(4.21f);
        Complete(1);t.Check(c.CulturePay==start-85,"no accidental trips");Sync();
        int cash=c.cash;
        t.Move(0,desk+V.right*.49f,-13,15);t.Send(1,Op.AltUse);t.Send(0,Op.AltUse);
        t.Check(m.claimed&&m.cells==0&&c.cash==cash,"exclusive choice");
        t.Check(Array.FindAll(c.crates,b=>b.kind==Contract.PackageKind.Vessel&&b.value>0).Length==1,"one sample");
        Sync();t.Move(1,Contract.Ampoule-V.up*1.092f-V.forward*1.93f,0,15);
        var b=c.ReachBale(1);
        t.Check(b!=null&&b.Fragile&&b.value==c.CulturePay,"tray is reachable",1);
        t.Send(1,Op.Use);t.Wait(.36f);
        t.Check(c.HeldBale(1)==b,"guest carries sample",1);
        t.Send(1,Op.DropCase);t.Wait(.26f);
        t.Check(b.value<c.CulturePay&&c.droppedValue>0,"glass cracks when dropped",1);
        t.Begin(1);c=t.c;m=c.culture;c.stations[4]=2;
        t.Move(0,desk,0,12);Complete(0);t.Check(m.faults==0,"solo without assistance");
        t.Send(0,Op.Use);t.Send(0,Op.AltUse);t.Check(m.convert&&!m.claimed,"preview before spending");
        t.Wait(.5f);t.Send(0,Op.AltUse);t.Wait(.53f);t.Check(m.claimed&&m.cells==2,"perimeter reward");
        t.Check(!Array.Exists(c.crates,z=>z.kind==Contract.PackageKind.Vessel&&z.value>0),"no sample with cells");Sync();
        t.Move(0,Contract.Switchboard-V.forward*1.69f,0,10);
        c.fuel=c.backup=0;c.broken=true;
        t.Send(0,Op.Use,0,0,true);t.Wait(.9f);
        t.Check(m.cells==2&&c.surge==0,"no wasted discharge");
        var a=(Array)typeof(Contract).GetField("horrors",Hidden).GetValue(c);var enemy=a.GetValue(0);
        for(int i=2;i>=1;i--){
            enemy.GetType().GetMethod("Appear").Invoke(enemy,new object[]{0,new V(20,0,0),V.zero,4f});
            c.surge=0;
            t.Send(0,Op.Use,0,0,true);t.Wait(1.27f);t.Send(0,Op.None);
            t.Check(m.cells==i-1&&c.surge>65&&c.fuel==0&&c.backup==0,"autonomous arc "+i);
        }
        c.surge=0;t.Check(c.SurgeLock()!="","no further free uses");
        Sync();
        t.Begin(1);
        return "PASS "+t.checks+" checks, "+t.steps+" ticks. Valve, handoff, overload, physical sample, solo, two backup arcs.";
    }
}
