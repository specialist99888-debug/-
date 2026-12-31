using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Fx=Contract.Fixture;

public static class RelayTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Relay");
        var c=t.c;var p=c.crew[0];var g=c.crew[1];
        V mast=Contract.Mast,desk=Contract.RelayDesk;
        var seed=typeof(Contract).GetField("routeSeed",Hidden);
        var signature=new HashSet<int>();int dials=0,posts=0;
        for(int i=0;i<256;i++){
            seed.SetValue(c,i);
            signature.Add(c.CallCode);dials|=1<<c.GoodDial;posts|=1<<c.GoodPost;
            bool loud=false;
            for(int k=0;k<5;k++){
                if(c.SignalLevel(k)>c.SignalLevel(c.GoodDial))loud=true;
                t.Check((c.Wave(k)==c.CallCode)==(k==c.GoodDial),"unique channel");
            }
            t.Check(loud,"a louder decoy");
            for(int k=0;k<3;k++)t.Check((c.PostCode(k)==c.CallCode)==(k==c.GoodPost),"unique post");
        }
        t.Check(dials==31&&posts==7&&signature.Count>=9,"insufficient variation "+dials+" "+posts+" "+signature.Count);
        t.Move(0,desk-V.forward*1.72f,0,10);
        t.Check(c.FixtureAt(p)==Fx.Relay&&c.TakesAlt(p),"reach upper desk");
        c.fieldOps=false;t.Draw();t.Check(c.FixtureAt(p)==Fx.None&&!c.TakesAlt(p),"0.11 compatibility");
        c.fieldOps=true;t.Draw();
        t.Send(0,Op.Use);t.Send(0,Op.AltUse);
        t.Check(!c.band.Live&&c.band.jam==0&&c.band.dial==0,"no electricity");
        for(int k=0;k<2;k++){
            t.Move(1,mast+Outposts.Approach(3,k),0,13);
            t.Check(c.NearbyJob(g)==3,"existing console",1);
            t.Send(1,Op.Use,Contract.JobTool(3,k),0,true);
            t.Wait(3.9f);t.Send(1,Op.None);t.Draw();
            t.Check(c.stations[3]==k+1,"restore station "+k,1);
        }
        t.Send(0,Op.Use);t.Check(c.band.dial==0,"reference needed");
        t.Drawer(3);
        t.Check(c.Clue(3).Contains(Contract.Cadence(c.CallCode)),"written tape");
        // Approach from the bottom of the real ramp without jumping or teleporting up.
        t.Move(0,mast+new V(10,0,-8.71f));
        t.Send(0,Op.None,-1,1);
        for(int k=0;k<155&&p.p.z<mast.z+7.82f;k++)t.Tick(1);
        t.Send(0,Op.None);t.Tick(4);
        t.Check(Mathf.Abs(p.p.y-desk.y)<.146f&&p.p.z>mast.z+7,"climb the ramp "+(p.p-mast));
        t.Move(0,desk-V.forward*1.84f,0,13);
        void Tune(int channel){
            for(int i=0;i<5&&c.band.dial!=channel;i++){
                t.Send(0,Op.Use);t.Wait(.39f);
            }
            t.Check(c.band.dial==channel,"rotate dial");
        }
        void Compare(){
            var remote=t.Replica();remote.fieldOps=false;
            byte[] data=c.FieldFrame();
            void Read(byte[] input){
                using var rd=new BinaryReader(new MemoryStream(input));
                if(rd.ReadByte()!=6)throw new Exception("wrong tag");
                remote.ReadFieldFrame(rd);
            }
            Read(data);var r=remote.band;
            t.Check(remote.fieldOps&&r.claimed==c.band.claimed&&r.left==c.band.left&&r.jam==c.band.jam&&
                r.dial==c.band.dial&&r.errors==c.band.errors&&r.fix==c.band.fix&&r.repeat==c.band.repeat&&
                remote.GoodPost==c.GoodPost&&remote.CallCode==c.CallCode&&remote.RelayPay==c.RelayPay,"replica");
            data[2]=5;
            try{Read(data);throw new Exception("bad dial accepted");}
            catch(InvalidDataException){t.Check(remote.band==r,"bad frame atomic");}
            var save=c.Journal();var load=new Contract(c.map,new CharacterController[6]);load.ReadJournal(save);
            t.Check(load.band.left==r.left&&load.band.dial==r.dial&&load.band.claimed==r.claimed&&
                load.GoodDial==c.GoodDial&&load.band.jam==r.jam&&load.band.fix==r.fix,"checkpoint");
            int end=-1;
            for(int k=save.Length-8;k>=0;k--)if(BitConverter.ToInt32(save,k)==0x3153504F){end=k;break;}
            t.Check(end>0,"old footer");
            Buffer.BlockCopy(save,save.Length-4,save,end,4);
            var prior=new Contract(c.map,new CharacterController[6]);prior.ReadJournal(save[..(end+4)]);
            t.Check(prior.fieldOps&&!prior.band.Live&&!prior.band.claimed&&prior.stations[3]==2,"0.11 save upgrade");
        }
        t.Send(0,Op.Brake);t.Send(0,Op.Use);
        t.Check(c.band.dial==4,"debounced reverse");
        t.Wait(.45f);
        Tune(c.GoodDial);t.Send(0,Op.AltUse);t.Wait(.7f);t.Draw();
        t.Check(c.band.Live&&c.OnRescueBand(g),"shared timer");
        t.Send(0,Op.AltUse);t.Wait(.44f);t.Send(0,Op.AltUse);
        t.Check(c.band.fix>5&&c.band.fix<6&&c.band.repeat>13,"signal broadcast cooldown");Compare();
        t.Wait(6);
        for(int k=0;k<3;k++){
            t.Move(1,Contract.RelayPost(k)-V.forward*1.83f,0,22);
            t.Check(c.FixtureAt(g)==Fx.Post&&c.FacingPost(g)==k,"post access "+k,1);
        }
        t.Move(1,Contract.RelayPost(c.GoodPost)-V.forward*10,0,0);
        float a=c.FinderLevel(g);g.yaw=180;float b=c.FinderLevel(g);
        t.Check(a>.74f&&b<.27f,"directional peak",1);
        t.Send(1,Op.None,Contract.Finder);t.Wait(.33f);float energy=g.charge;
        t.Send(1,Op.Attack);t.Send(1,Op.Attack);
        t.Check(g.charge==energy-2&&c.band.fix>=3,"pulse cost and cooldown",1);Compare();
        int cash=c.cash,owed=c.paid,pay=c.RelayPay;
        int target=c.GoodPost;
        V pad=Contract.RelayPost(target);
        t.Move(1,pad-V.forward*1.94f,0,18);
        t.Send(1,Op.Use);t.Draw();t.Wait(.9f);
        t.Check(c.band.claimed&&c.band.left==0&&c.cash==cash&&c.paid==owed,"no direct deposit",1);
        var box=c.ReachBale(1);
        t.Check(box!=null&&box.value==pay&&box.kind==Contract.PackageKind.Survey&&V.Distance(box.centre,Contract.RadioBox(target))<.035f,"real radio crate",1);Compare();
        t.Send(1,Op.Use);t.Wait(.29f);
        t.Check(c.HeldBale(1)==box,"carry the case",1);
        t.Send(0,Op.AltUse);t.Wait(.2f);t.Check(!c.band.Live&&Array.FindAll(c.crates,z=>z.kind==Contract.PackageKind.Survey&&z.value>0).Length==1,"one claim");
        t.Begin();c=t.c;p=c.crew[0];g=c.crew[1];c.stations[3]=2;c.drawers|=8;
        t.Move(0,desk-V.forward*1.84f,0,13);
        Tune((c.GoodDial+1)%5);
        int start=c.RelayPay;
        t.Send(0,Op.AltUse);t.Check(c.band.jam==8&&!c.band.Live&&c.RelayPay==start-55,"jam and loss");
        int locked=c.band.dial;
        t.Send(0,Op.Use);t.Send(0,Op.AltUse);
        t.Check(c.band.dial==locked&&c.band.errors==1,"jam not spammable");Compare();
        t.Wait(8.15f);Tune(c.GoodDial);t.Send(0,Op.AltUse);t.Wait(.81f);
        t.Move(1,Contract.RelayPost((c.GoodPost+1)%3)-V.forward*1.86f,0,20);
        t.Send(1,Op.Use);t.Check(c.band.Live&&c.band.jam==5&&c.band.errors==2&&!c.band.claimed,"false post",1);
        c.band.left=.3f;t.Wait(.47f);t.Check(!c.band.Live&&c.band.jam==0&&c.band.fix==0&&c.band.repeat==0,"timeout unlocks");
        Tune(c.GoodDial);t.Send(0,Op.AltUse);t.Check(c.band.Live,"retry after timeout");
        t.Begin(1);
        return "PASS "+t.checks+" checks, 256 calls, 3 stations, false signal, replication, restart, carry, "+t.steps+" ticks";
    }
}
