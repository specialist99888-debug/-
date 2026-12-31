using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Same simulation and save data in solo and on the server. A network picture
    // alone misses sleeping monsters, dropped bag contents and offline workers.
    const int JournalMagic=0x5050460C;
    public int Captain;
    internal bool PersistentParty,LoadedCampaign;
    static void Freeze(Crew p) {
        p.acceptedInput=p.acceptedEvent=0;
        p.move=p.strafe=p.speed=0;
        p.sprint=p.holding=p.scoped=p.aimHeld=false;
        p.reload=p.progress=p.actionTime=0;
        p.task=-1;p.stroke=SwingKind.Rest;p.action=Gesture.Idle;
        p.cycling=p.device=false;p.viewShotAge=p.viewStroke=-1;
        p.recall=0;
        ClearPanel(p,true);
    }
    static void WriteAway(BinaryWriter w,Crew p){
        WriteKit(w,p);Write(w,p.p);w.Write(p.hp);w.Write(p.stamina);w.Write(p.charge);
        w.Write(p.pitch);w.Write(p.yaw);w.Write(p.down);w.Write(p.recalled);w.Write(p.beam);
        w.Write(p.cool);w.Write(p.cold);w.Write(p.fall);
    }
    static Crew ReadAway(BinaryReader r){
        var p=ReadKit(r)??throw new InvalidDataException();
        p.p=Read(r);p.hp=r.ReadSingle();p.stamina=r.ReadSingle();p.charge=r.ReadSingle();
        p.pitch=r.ReadSingle();p.yaw=r.ReadSingle();p.down=r.ReadSingle();p.recalled=r.ReadBoolean();p.beam=r.ReadBoolean();
        p.cool=r.ReadSingle();p.cold=r.ReadSingle();p.fall=r.ReadSingle();
        if(!(p.p.sqrMagnitude<3500000&&p.hp>=0&&p.hp<=100&&p.stamina>=0&&p.stamina<=100&&p.charge>=0&&p.charge<=100))throw new InvalidDataException();
        return p;
    }
    public byte[] Journal(Guid[] passes=null){
        if(!live||Array.TrueForAll(crew,p=>p==null))throw new InvalidOperationException("Смена завершена");
        using var buffer=new MemoryStream(8192);using var w=new BinaryWriter(buffer);
        w.Write(JournalMagic);w.Write(passes!=null);
        w.Write(Snapshot());
        for(int i=0;i<Limit;i++){
            if(passes!=null)w.Write(passes[i].ToByteArray());
            w.Write(staggerTime[i]);w.Write(towTime[i]);w.Write(outageTime[i]);Write(w,impulse[i]);w.Write(ruckus[i]);
        }
        foreach(var idle in absent){
            bool saved=passes!=null&&idle.worker!=null&&Array.IndexOf(passes,idle.key)>=0;
            w.Write(saved);
            if(saved){w.Write(idle.key.ToByteArray());WriteAway(w,idle.worker);}
        }
        foreach(var bag in lost)if(bag!=null){
            w.Write(bag.goods.load);w.Write(bag.goods.tar);w.Write(bag.goods.premiumWood);w.Write(bag.goods.oddments);
        }
        w.Write(wildlifeClock);w.Write(lureTime);Write(w,decoy);
        foreach(var h in horrors){
            w.Write(h.hp);w.Write(h.age);w.Write(h.left);w.Write(h.attention);w.Write(h.fear);w.Write(h.quiet);
            w.Write(h.visits);w.Write(h.focus);w.Write(h.investigate);w.Write(h.revenge);Write(w,h.noiseTarget);
        }
        w.Write(rest);w.Write(crouch);w.Write(runLeft);w.Write(nextCharge);w.Write(nextFlank);
        w.Write(onWatch);w.Write(shoulder);w.Write(wayOut);Write(w,exit);Write(w,escapeStep);
        w.Write(nextSnarl);w.Write(warning);w.Write(dayVisit);w.Write(scent);w.Write(nextVisit);
        w.Write(specialDelay);w.Write(decisionTime);w.Write(feint);w.Write(trailLost);
        w.Write(visits);w.Write(preparedDay);w.Write(escapes);w.Write(specials);w.Write(waveTouched);
        w.Write(lastWasHowl);Write(w,lastSeen);Write(w,intercept);
        w.Write(raidDelay);w.Write(chargeDelay);w.Write(flankingGate);w.Write(patrolSide);
        w.Write(routeHold);w.Write(patrolTime);w.Write(quietTime);w.Write(nextProbe);
        w.Write(senseClock);w.Write(lastEvidence);w.Write(enteringCamp);w.Write(seenId);w.Write(alertDelay);
        Write(w,velocity);Write(w,searchPoint);w.Write(searchStep);w.Write(searchLeft);
        w.Write(freight.noise);
        // Keep the original snapshot layout for 0.10 clients. Only the server
        // reads network journals. A 0.10 journal ends directly in JournalMagic.
        w.Write(0x314D4653);fm.Write(w);w.Write(fm.immunity);w.Write(fm.interest);
        w.Write(SealMagic);WriteSeals(w);
        w.Write(OperationsMagic);WriteOperations(w);
        w.Write(HuntMagic);WriteHuntMemory(w);
        w.Write(GroveMagic);WriteWood(w,woods,true);
        w.Write(JournalMagic);
        return buffer.ToArray();
    }
    // Call on a fresh world only. No public socket can supply this binary form.
    public void ReadJournal(byte[] bytes,Guid[] passes=null){
        if(bytes==null||bytes.Length>20000||Array.Exists(crew,p=>p!=null))throw new InvalidDataException();
        using var r=new BinaryReader(new MemoryStream(bytes,false));
        if(r.ReadInt32()!=JournalMagic||r.ReadBoolean()!=(passes!=null)||r.ReadByte()!=1)throw new InvalidDataException();
        ReadSnapshot(r);
        if(!live||!float.IsFinite(time)||time<0||time>Length+1||!float.IsFinite(fuel))throw new InvalidDataException();
        PersistentParty=passes!=null;LoadedCampaign=true;
        gathering=PersistentParty;
        // A fresh start never submits an input edge or a vote twice.
        ClearRest();Array.Clear(ballot,0,Limit);
        for(int i=0;i<Limit;i++){
            if(passes!=null)passes[i]=new Guid(r.ReadBytes(16));
            staggerTime[i]=r.ReadSingle();towTime[i]=r.ReadSingle();outageTime[i]=r.ReadSingle();impulse[i]=Read(r);ruckus[i]=r.ReadSingle();
            var p=crew[i];affected[i]=p;if(p==null)continue;
            if(!float.IsFinite(p.yaw)||!float.IsFinite(p.hp)||p.hp>100||p.hp<0)throw new InvalidDataException();
            Freeze(p);
        }
        for(int i=0;i<absent.Length;i++){
            if(!r.ReadBoolean())continue;
            Guid key=new Guid(r.ReadBytes(16));
            int seat=passes==null?-1:Array.IndexOf(passes,key);
            if(seat<0||key==Guid.Empty)throw new InvalidDataException("Билет");
            absent[i]=new Absent{key=key,worker=ReadAway(r),seconds=GracePeriod,seat=seat};
        }
        foreach(var bag in lost)if(bag!=null){
            var goods=bag.goods;
            if(r.Read(goods.load,0,5)!=5)throw new EndOfStreamException();
            goods.timber=goods.load[0];goods.tar=r.ReadInt32();goods.premiumWood=r.ReadInt32();goods.oddments=r.ReadInt32();
        }
        wildlifeClock=r.ReadSingle();lureTime=r.ReadSingle();decoy=Read(r);
        foreach(var h in horrors){
            h.hp=r.ReadSingle();h.age=r.ReadSingle();h.left=r.ReadSingle();h.attention=r.ReadSingle();h.fear=r.ReadSingle();h.quiet=r.ReadSingle();
            h.visits=r.ReadInt32();h.focus=r.ReadInt32();h.investigate=r.ReadSingle();h.revenge=r.ReadSingle();h.noiseTarget=Read(r);
            if(h.focus< -1||h.focus>=Limit)throw new InvalidDataException();
        }
        rest=r.ReadSingle();crouch=r.ReadSingle();runLeft=r.ReadSingle();nextCharge=r.ReadSingle();nextFlank=r.ReadSingle();
        onWatch=r.ReadBoolean();shoulder=r.ReadInt32();wayOut=r.ReadInt32();exit=Read(r);escapeStep=Read(r);
        nextSnarl=r.ReadSingle();warning=r.ReadSingle();dayVisit=r.ReadSingle();scent=r.ReadSingle();nextVisit=r.ReadSingle();
        specialDelay=r.ReadSingle();decisionTime=r.ReadSingle();feint=r.ReadSingle();trailLost=r.ReadSingle();
        visits=r.ReadInt32();preparedDay=r.ReadInt32();escapes=r.ReadInt32();specials=r.ReadInt32();waveTouched=r.ReadInt32();
        lastWasHowl=r.ReadBoolean();lastSeen=Read(r);intercept=Read(r);
        raidDelay=r.ReadSingle();chargeDelay=r.ReadSingle();flankingGate=r.ReadInt32();patrolSide=r.ReadInt32();
        routeHold=r.ReadSingle();patrolTime=r.ReadSingle();quietTime=r.ReadSingle();nextProbe=r.ReadSingle();
        senseClock=r.ReadSingle();lastEvidence=r.ReadSingle();enteringCamp=r.ReadBoolean();seenId=r.ReadInt32();alertDelay=r.ReadSingle();
        velocity=Read(r);searchPoint=Read(r);searchStep=r.ReadInt32();searchLeft=r.ReadSingle();
        freight.noise=r.ReadSingle();
        int trailer=r.ReadInt32();
        if(trailer==0x314D4653){
            fm.Read(r);fm.immunity=r.ReadSingle();fm.interest=r.ReadSingle();
            fm.offer=-1;fm.offerTime=0;
            if(fm.owner>=0&&(crew[fm.owner]==null||crew[fm.owner].Dead||Portage(fm.owner)||courier==fm.owner)||
               !(fm.immunity>=0&&fm.immunity<=27&&fm.interest>=0&&fm.interest<=6))throw new InvalidDataException("Receiver");
            trailer=r.ReadInt32();
        }
        if(trailer==SealMagic){ReadSeals(r);trailer=r.ReadInt32();}
        if(trailer==OperationsMagic){ReadOperations(r);trailer=r.ReadInt32();}
        if(trailer==HuntMagic){ReadHuntMemory(r);trailer=r.ReadInt32();}
        if(trailer==GroveMagic){ReadWood(r,woods,true);trailer=r.ReadInt32();}
        if(trailer!=JournalMagic||r.BaseStream.Position!=bytes.Length||wayOut>=4||flankingGate>=4||seenId>=Limit)throw new InvalidDataException();
        map.SyncHarvest(hits);map.PhysicsNear(crew,BearVisible?bear:(V?)null);Outposts.SyncCage(this);Outposts.SyncField(this);
        for(int i=0;i<Limit;i++)SyncBody(i);
        Physics.SyncTransforms();
    }
}
