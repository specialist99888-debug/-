using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class QuotaTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Hidden Play only");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift);
        string folder=Directory.CreateDirectory(Path.Combine("Logs","Quota-"+Guid.NewGuid().ToString("N"))).FullName;
        int n=0;
        void Require(bool good,string label){if(!good)throw new Exception(label+" / "+n);n++;}
        void Set(string name,object value)=>typeof(Shift).GetField(name,Hidden).SetValue(shift,value);
        void End()=>typeof(Shift).GetMethod("FinishQuota",Hidden).Invoke(shift,null);
        var host=new QuotaFile(folder,true);var solo=new QuotaFile(folder,false);
        Require(host.Tier==0&&solo.Tier==0,"empty slots");
        try{
            Set("soloSlot",solo);
            shift.StartContract(0);var c=shift.game;
            c.gates[0]=3;c.traps[2]=true;c.rig=c.flood=c.boosted=true;c.boards=81;c.steel=43;
            c.cash=778;c.receipts=422;c.fuel=60;c.meds=23;c.previousKills=12;
            var p=c.crew[0];p.tube=5;p.ammo=31;p.flashes=11;p.shellGun=p.pack=p.insured=p.frame=p.baton=true;
            p.coils=9;p.weapon=p.tool=2;p.load[0]=3;p.timber=3;p.cargo=4;p.tar=1;p.haul=325;p.oddments=1;
            p.acceptedInput=144;p.callDelay=19;
            void Renew(){
                c.state=Contract.Result.Evacuation;c.time=Contract.Boarding-.01f;c.day=3;p.p=Contract.DeckSeat(0);
                c.paid=c.boardValue=c.target;
                for(int j=0;j<127;j++)c.Step(.04f);
                Require(c.Assessing&&c.live,"invoice");c.Do(0,Contract.ActionId.Renew);
            }
            Renew();solo.Store(c);
            Require(solo.Tier==2&&host.Tier==0,"agreed renewal save");
            int cash=c.cash;var anomaly=c.Anomaly;
            c.Do(0,Contract.ActionId.Launch);for(int j=0;j<103;j++)c.Step(.05f);
            bool refused=false;
            try{solo.Store(c);}catch(InvalidOperationException){refused=true;}
            Require(refused,"prevent midshift saves");
            solo=new QuotaFile(folder,false);
            Set("soloSlot",solo);shift.StartContract(0,true);
            c=shift.game;p=c.crew[0];
            Require(c.cycle==2&&c.ShiftNumber==4&&c.target==2460&&c.day==1&&c.paid==0&&c.time==0,"quota progression");
            Require(c.cash==cash&&c.receipts==0&&c.fuel==88&&c.boards==81&&c.steel==43&&c.meds==23&&c.previousKills==12,"ledger recovery");
            Require(c.gates[0]==0&&!c.traps[2]&&c.flood&&c.boosted&&c.rig,"camp recovery");
            Require(c.Anomaly==anomaly&&p.p==Contract.Spawn(0)&&p.callDelay==0&&p.acceptedInput==0,"same field no transient inputs");
            Require(p.tube==5&&p.ammo==31&&p.flashes==11&&p.tool==2&&p.shellGun&&p.pack&&p.insured&&p.frame&&p.baton&&p.coils==9,"loadout");
            Require(p.cargo==0&&p.tar==0&&p.haul==0&&p.oddments==0&&p.timber==0&&p.load[0]==0,"missing cargo is forfeited");
            Renew();solo.Store(c);Require(new QuotaFile(folder,false).Tier==3,"atomic replacement");
            for(int i=1;i<6;i++){c.Add(i,"Смена"+i);c.crew[i].banks=(i%4);c.crew[i].ammo=20+i;}
            host.Store(c);host=new QuotaFile(folder,true);
            Require(host.Tier==3,"separate crew save");
            c.state=Contract.Result.Wiped;End();
            Require(new QuotaFile(folder,false).Tier==3&&new QuotaFile(folder,true).Tier==3,"ending a new run does not erase the legacy archives");
            var d=new Contract(c.map,bodies);host.Restore(d);
            d.Add(0,"Новый ведущий");
            Require(d.crew[0].name=="Новый ведущий"&&d.crew[0].tube==5&&d.target==d.Quota(3),"host kit");
            for(int i=1;i<6;i++){
                d.Add(i,"Смена"+(6-i));var worker=d.crew[i];
                Require(worker.ammo==26-i&&worker.banks==(6-i)%4&&worker.p==Contract.Spawn(i),"reverse rejoin "+i);
            }
            Require(d.target==d.Quota(3)&&d.peak==6,"crew size");
            d.Remove(1);d.Add(1,"Смена5");Require(d.crew[1].ammo==0,"no double claims");
            using(var r=new BinaryReader(new MemoryStream(d.Snapshot()))){
                r.ReadByte();var guest=new Contract(c.map,new CharacterController[6]);guest.ReadSnapshot(r);
                Require(guest.cycle==3&&guest.crew[2].ammo==24&&guest.target==d.target,"first snapshot after restore");
            }
            var data=d.Receipt();
            for(int i=0;i<data.Length;i+=13){
                bool invalid=false;var copy=new Contract(c.map,bodies);
                try{copy.ReadReceipt(data.AsSpan(0,i).ToArray());}catch(IOException){invalid=true;}catch(InvalidDataException){invalid=true;}
                Require(invalid&&copy.crew[0]==null,"truncated save at "+i);
            }
            host.Finish();
            Require(new QuotaFile(folder,true).Tier==0,"finish crew");
            return "PASS "+n+" slot checks. Solo and 6 crew resume, rotation, supplies, gate, cargo, renamed host, reversed guest order, identity, failures and truncation.";
        }finally{
            Set("soloSlot",null);Set("crewSlot",null);shift.StartContract(0);
        }
    }
}
