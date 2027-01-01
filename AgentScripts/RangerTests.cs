using System;
using System.IO;
using System.Reflection;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using K=Contract.Tackle;
using Tone=Contract.ForestCue;

public static class RangerTests
{
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
    public static string Run(){
        var t=new SiteTrial("Ranger",6);
        var c=t.c;
        int n=0,bytes=0;var heard=new int[32];
        var cover=new GameObject("Щит");
        var wall=cover.AddComponent<BoxCollider>();wall.enabled=false;wall.size=new V(5.5f,6,.426f);
        void Begin(int count=2){
            wall.enabled=false;t.Begin(count);c=t.c;
            c.ForestSound=(q,p)=>heard[(int)q]++;
        }
        void Rack(int i,K k){
            t.Move(i,new V(4.09f,0,Contract.RackPoint(k).z),90,15);
            t.Check(c.TrapChoice(c.crew[i])==k,"reach shelf "+k);
        }
        void Mirror(){
            var remote=t.Replica();
            using var r=new BinaryReader(new MemoryStream(c.ForestFrame()));
            n=Mathf.Max(n,(int)r.BaseStream.Length);
            t.Check(r.ReadByte()==7&&n<=2048,"world envelope");remote.ReadForestFrame(r);
            var data=c.Journal();bytes=Mathf.Max(bytes,data.Length);
            var cp=new Contract(c.map,new CharacterController[6]);cp.ReadJournal(data);
            t.Check(bytes<=20000,"journal");
            foreach(var sim in new[]{cp,remote}){
                t.Check(sim.woods.kits.SequenceEqual(c.woods.kits)&&sim.woods.pocket.SequenceEqual(c.woods.pocket),"shared stock");
                t.Check(sim.woods.brake==c.woods.brake&&sim.woods.alarm==c.woods.alarm&&sim.woods.baited==c.woods.baited,"timers");
                for(int i=0;i<Contract.DeviceSlots;i++){
                    var a=c.woods.devices[i];var b=sim.woods.devices[i];
                    t.Check(a.kind==b.kind&&(!a.Placed||a.point==b.point&&a.bearing==b.bearing&&a.warm==b.warm&&a.active==b.active&&(a.warm==0||a.origin==b.origin)),"device "+i);
                }
            }
        }
        Contract.Device Stake(K kind,bool arm=true){
            c.woods.pocket[0]=kind;t.Move(0,District.Ground(V.forward*17),0,29);
            var p=c.crew[0];
            string issue=c.Stakeout(0,out V target,out float bearing);
            t.Check(issue==""&&target.z>18.6f&&bearing==0,"stakeout "+issue);
            t.Send(0,Op.SetTrap);var d=c.woods.devices[0];
            t.Check(d.kind==kind&&d.warm>1&&d.point==target&&c.Pocket(0)==K.Empty,"install");
            t.Check(c.Hands(0).kind==Contract.Gesture.Stake&&d.origin.y>p.p.y&&d.origin.z>p.p.z&&c.FindDevice(p)==null,"folded in both hands");
            t.Check((District.Ground(d.point)-d.point).sqrMagnitude<.0004f,"legs on ground");
            if(arm){
                t.Wait(2.6f);t.Check(d.Ready&&c.FindDevice(p)==d,"armed within reach");
            }
            return d;
        }
        void Hunt(float z){
            c.time=Contract.Dusk-.01f;t.Tick(1);
            c.bear=District.Ground(V.forward*z);c.face=V.back;c.prey=0;c.spotted=true;
            c.rest=c.stalk=c.withdraw=0;c.ward=12;c.broken=true;
        }
        void Weapon(V p){
            var worker=c.crew[0];worker.mag=4;worker.rounds=12;worker.longGun=true;worker.tool=3;
            V aim=p-worker.p-V.up*1.62f;
            worker.pitch=Mathf.Atan2(-aim.y,Contract.Flat(aim))*Mathf.Rad2Deg;
            worker.yaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg;
            t.Send(0,Op.Attack);
        }
        try{
            Begin(6);var g=c.woods;
            for(int i=0;i<6;i++)t.Send(i,Op.FetchBrake);
            t.Check(g.pocket.All(k=>k==K.Empty)&&g.kits[1]==1,"no remote claim");
            Rack(0,K.Brake);Rack(1,K.Brake);
            t.Send(0,Op.FetchBrake);t.Send(1,Op.FetchBrake);
            t.Check(g.pocket[0]==K.Brake&&g.pocket[1]==K.Empty&&g.kits[1]==0,"one claim");
            t.Send(0,Op.SetTrap);t.Wait(.9f);t.Send(0,Op.SetTrap);
            t.Check(!g.devices[0].Placed&&g.pocket[0]==K.Brake,"no tripwire inside camp");
            t.Send(1,Op.MakeBrake);
            t.Check(c.boards==2&&c.steel==1&&g.kits[1]==1,"one craft");
            t.Wait(.72f);t.Send(1,Op.MakeBeacon);t.Check(g.kits[2]==1&&c.steel==1,"no free craft");
            t.Send(1,Op.FetchBrake);t.Check(g.pocket[1]==K.Brake&&g.kits[1]==0,"second claim");
            c.Remove(1);t.Check(g.pocket[1]==K.Empty&&g.kits[1]==1,"return on disconnect");
            t.Send(0,Op.FetchBeacon);t.Check(g.pocket[0]==K.Beacon&&g.kits[1]==2,"swap atomically");
            t.Wait(.78f);t.Send(0,Op.ReturnTrap);t.Check(g.pocket[0]==K.Empty&&g.kits[2]==1,"put back");
            Mirror();
            Rack(2,K.Drum);t.Send(2,Op.FetchDrum);t.Wait(.78f);
            typeof(Contract).GetMethod("Hurt",Hidden).Invoke(c,new object[]{c.crew[2],200f});
            t.Check(c.crew[2].Dead&&c.Pocket(2)==K.Empty&&g.kits[3]==1,"return on injury");
            Begin();var line=Stake(K.Brake,false);Mirror();t.Wait(2.39f);
            t.Move(1,District.Ground(new V(.357f,0,17)),0,29);c.woods.pocket[1]=K.Drum;
            t.Send(1,Op.SetTrap);t.Check(c.Pocket(1)==K.Drum&&!c.woods.devices[1].Placed,"no overlap");
            t.Send(0,Op.TakeTrap);t.Send(1,Op.TakeTrap);
            t.Check(!line.Placed&&c.Pocket(0)==K.Brake&&c.Pocket(1)==K.Drum,"one disarm");
            Begin(1);line=Stake(K.Brake);Hunt(29);
            typeof(Contract).GetMethod("StartRush",Hidden).Invoke(c,new object[]{V.back,16f});
            t.Wait(1.59f);
            t.Check(!c.rushing&&line.active>2&&c.woods.brake>2&&c.crew[0].hp==100&&c.CanBlind,"cable stops charge "+c.bear);
            V where=c.bear;t.Wait(1.5f);t.Check(c.bear==where&&heard[(int)Tone.Chain]>0,"holds position");
            Mirror();t.Draw();t.Wait(4.4f);t.Check(!line.Placed&&c.woods.brake==0,"spent cable");
            Begin(1);line=Stake(K.Brake);Hunt(20.3f);c.woods.rage=100;t.Tick(1);
            t.Check(c.woods.brake>2.5f&&c.woods.brake<3.25f,"angry animal cuts loose sooner");
            Begin(1);var beacon=Stake(K.Beacon);Hunt(25);
            cover.transform.position=V.forward*22+V.up;wall.enabled=true;Physics.SyncTransforms();c.rest=15;
            t.Tick(3);t.Check(c.stun==0&&beacon.Ready,"cannot flash through wall");
            wall.enabled=false;Physics.SyncTransforms();t.Tick(1);
            t.Check(c.WeakSpot&&beacon.active>1&&heard[(int)Tone.Flint]>0,"flash defeats ward");
            Mirror();t.Wait(2);t.Check(!beacon.Placed,"one flash");
            Begin(1);var drum=Stake(K.Drum);Hunt(42);t.Tick(1);
            t.Check(drum.active>7&&c.woods.baited>7&&heard[(int)Tone.Rattle]>0,"clockwork lure");
            V start=c.bear;t.Wait(1.56f);t.Check(c.bear.z<start.z-3.1f,"follow sound");Mirror();
            Begin(1);drum=Stake(K.Drum);
            t.Send(0,Op.WakeTrap);t.Check(drum.active==8,"manual drum without bear");
            Begin(1);beacon=Stake(K.Beacon);Hunt(30);
            Weapon(beacon.point+V.up*.714f);t.Check(c.WeakSpot&&beacon.active>0,"shoot remote shutter");
            Begin(6);t.Wait(2.8f);
            int k=0;
            foreach(var d in c.woods.devices){
                d.kind=(K)(1+k%3);d.point=District.Ground(new V(-30+k*7,0,23));d.bearing=175;d.active=2;k++;
            }
            for(int i=0;i<6;i++)c.woods.pocket[i]=K.Beacon;
            Mirror();
            t.Check(heard[(int)Tone.Toll]>0&&heard[(int)Tone.Stake]>0&&heard[(int)Tone.Turn]>0,"mechanical sounds");
            return "PASS "+t.checks+" checks, "+bytes+" B save, "+n+" B forest. Rack, lever, wall, retrieval, lure, long flash and charge.";
        }finally{UnityEngine.Object.DestroyImmediate(cover);t.Begin(1);}
    }
}
