using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Fx=Contract.Fixture;

public static class ChannelTests
{
    public static string Run(){
        var t=new SiteTrial("Channel");
        Contract c=t.c;var p=c.crew[0];var m=c.sluice;
        V dam=Contract.DamOrigin;
        V inlet=Contract.Selector-V.forward*1.67f;
        V start=dam+new V(Contract.DamX,Contract.Gallery,-14.53f);
        void At(int id,V foot,float pitch=12){t.Move(id,foot,0,pitch);}
        void Start(bool drain,int n){
            t.Begin(n);c=t.c;m=c.sluice;p=c.crew[0];c.stations[5]=2;
            At(0,inlet);
            t.Check(c.FixtureAt(p)==Fx.Selector&&c.TakesAlt(p),"operator access");
            if(drain){t.Send(0,Op.Use);t.Wait(.53f);}
            t.Send(0,Op.AltUse);t.Draw();t.Wait(1.05f);
            t.Check(m.start>0&&m.committed&&m.drain==drain,"mode committed");
            t.Send(0,Op.Use);t.Send(0,Op.AltUse);
            t.Check(m.drain==drain&&m.start<4,"no unwanted change");
            Echo();
        }
        void Echo(){
            var channel=c.FieldFrame();
            var remote=t.Replica();
            using var reader=new BinaryReader(new MemoryStream(channel));
            reader.ReadByte();remote.ReadFieldFrame(reader);
            var cp=new Contract(c.map,new CharacterController[6]);
            cp.ReadJournal(c.Journal());
            bool Match(Contract replica){
                var x=replica.sluice;
                return m.boosted==x.boosted&&m.committed==x.committed&&m.drain==x.drain&&m.looted==x.looted&&m.start==x.start&&
                  m.awake==x.awake&&m.needle==x.needle&&m.flood==x.flood&&m.left==x.left&&m.reset==x.reset&&m.pins==x.pins&&
                  m.Water==x.Water&&m.failures==x.failures&&c.CatchPoint==replica.CatchPoint&&c.VaultPay==replica.VaultPay;
            }
            t.Check(Match(cp)&&Match(remote),"restore and replication");
            channel[channel.Length-26]=6;
            using var bad=new BinaryReader(new MemoryStream(channel));bad.ReadByte();
            try{remote.ReadFieldFrame(bad);throw new Exception("corrupted locks accepted");}catch(InvalidDataException){}
            t.Check(Match(remote),"corrupt packet is atomic");
        }
        void Walk(int id,float stop,bool back=false){
            var worker=c.crew[id];worker.pitch=10;worker.yaw=back?180:0;
            t.Send(id,Op.None,-1,1);
            for(int i=0;i<224&&(back?worker.p.z>dam.z+stop:worker.p.z<dam.z+stop);i++){t.Tick(1);if(i%10==0)t.Draw();}
            t.Send(id,Op.None);t.Tick(5);t.Draw();
            t.Check(Mathf.Abs(worker.p.z-dam.z-stop)<.31f,"reach z "+stop+" d="+(worker.p-dam),id);
        }
        void Release(int id){
            t.Check(c.FixtureAt(c.crew[id])==Fx.DamLock,"lock access",id);
            if(m.drain){
                for(int i=0;i<3;i++){
                    for(int j=0;j<175&&(!c.CanLatch||m.delay>0);j++)t.Tick(1);
                    t.Send(id,Op.Use);t.Check(m.pins==i+1,"release "+i,id);t.Draw();Echo();
                }
            }else t.Send(id,Op.Use);
            t.Check(m.looted,"prize released",id);
            t.Wait(.79f);t.Draw();Echo();
            var item=c.ReachBale(id);
            t.Check(item!=null&&item.value==(m.drain?c.VaultPay:c.BridgePay)&&item.Heavy==m.drain,"value and mass",id);
            t.Send(id,Op.Use);t.Wait(.36f);
            t.Check(item==c.HeldBale(id),"grip",id);
            t.Check(Array.FindAll(c.crates,b=>b.value>0&&b.kind==item.kind).Length==1,"one physical object");
        }
        t.Drawer(5);
        At(0,inlet);t.Send(0,Op.AltUse);t.Check(!m.committed,"no power");
        t.Move(0,dam+new V(7.5f,0,-14.49f),90,3);t.Send(0,Op.None,-1,1);t.Wait(1.33f);t.Send(0,Op.None);
        t.Check(p.p.x-dam.x>13.6f&&p.p.y-dam.y>1.17f,"side approach "+(p.p-dam));
        At(0,start);t.Send(0,Op.None,-1,1);t.Wait(1.1f);t.Send(0,Op.None);
        t.Check(p.p.z<dam.z+Contract.Intake,"closed gate");
        Start(false,1);t.Wait(4.1f);t.Draw();
        t.Check(m.Bridge&&m.Water>1&&m.Deck==1&&m.Open,"bridge");
        At(0,start);Walk(0,-1.69f);p.pitch=23;
        t.Check(Mathf.Abs(p.p.y-dam.y-Contract.Gallery)<.16f&&c.WalkWater(p.p)<.1f,"dry crossing");
        Release(0);Walk(0,-14.64f,true);
        p.yaw=-90;t.Wait(.36f);t.Send(0,Op.None,-1,1);t.Wait(3.12f);t.Send(0,Op.None);
        t.Check(p.p.x-dam.x<9.01f,"turn towards ramp with package "+(p.p-dam));
        t.Check(c.HeldBale(0)!=null,"safe exit with package");
        Start(true,2);t.Wait(3.71f);t.Draw();
        t.Check(m.Dry&&m.Water==0,"drained");
        At(1,start);Walk(1,-1.68f);c.crew[1].pitch=23;
        float old=m.left;t.Send(0,Op.Use);t.Send(0,Op.Use);
        t.Check(m.boosted&&Mathf.Abs(m.left-old-9)<.02f,"extend once from console");
        while(c.CanLatch&&m.Dry)t.Tick(1);
        old=m.left;t.Send(1,Op.Use);t.Check(m.pins==0&&old-m.left>1.95f,"miss costs two seconds",1);
        Release(1);Walk(1,-14.62f,true);t.Check(c.HeldBale(1)!=null,"heavy exit",1);
        t.Wait(m.left+1.6f);Echo();t.Wait(5);
        t.Send(0,Op.AltUse);t.Check(!m.Dry&&m.looted&&m.start==0,"no reopening");
        Start(true,1);t.Wait(3.7f);At(0,start);Walk(0,-1.62f);p.pitch=24;
        int original=c.VaultPay;t.Wait(m.left+2.25f);Echo();
        t.Check(m.awake&&m.Water>.35f&&c.WalkWater(p.p)>.2f,"warning, rising water and encounter");
        t.Check(c.VaultPay==original-65&&!m.looted&&m.reset>0,"retry penalty");
        At(0,inlet);t.Send(0,Op.AltUse);t.Check(m.start<=0,"forced cooldown");t.Wait(13);
        t.Send(0,Op.AltUse);t.Wait(5);t.Check(m.Dry,"recovered pump");
        At(0,start);Walk(0,-1.69f);p.pitch=24;Release(0);Walk(0,-14.41f,true);
        t.Check(c.HeldBale(0)!=null&&m.left>0,"solo on second attempt");
        t.Begin(1);
        return "PASS "+t.checks+" checks, "+t.steps+" ticks. Gallery, bridge, timed locks, hook, valve, wet retry, heavy solo exit.";
    }
}
