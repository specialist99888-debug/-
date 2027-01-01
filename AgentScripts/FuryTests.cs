using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Skill=Contract.Instinct;

public static class FuryTests
{
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
    public static string Run(){
        var t=new SiteTrial("Fury");
        var c=t.c;
        void Set(string key,object value)=>typeof(Contract).GetField(key,Hidden).SetValue(c,value);
        object Call(string key,params object[] args)=>typeof(Contract).GetMethod(key,Hidden).Invoke(c,args);
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(t.scene);
        var wall=new GameObject("Скала у дороги");
        var slab=wall.AddComponent<BoxCollider>();slab.size=new V(5,9,.42f);
        void Place(int slot,float x,float z){
            var p=c.crew[slot];p.p=District.Ground(new V(x,0,z))+V.up*.04f;
            p.fall=p.speed=0;p.yaw=0;p.pitch=-15;
            var b=bodies[slot];b.enabled=false;b.transform.position=p.p;b.enabled=true;Physics.SyncTransforms();
        }
        void Begin(float z,int fury=100){
            slab.enabled=false;t.Begin(2);c=t.c;
            Place(0,0,17);Place(1,2.1f,16);
            c.time=Contract.Dusk-.01f;c.Step(.04f);
            c.broken=true;c.bear=District.Ground(V.forward*z);c.face=V.back;c.rest=c.stalk=0;
            // These are already in pursuit. Discard any first-sight beat from the random entry.
            c.woods.rage=fury;c.woods.stare=0;c.prey=0;c.spotted=true;
            Set("nextCharge",28f);Set("specialDelay",0f);Set("decisionTime",2.5f);
            Physics.SyncTransforms();
        }
        void CheckMotion(bool sweep){
            var beast=(BearArt)typeof(Shift).GetField("beast",Hidden).GetValue(t.scene);
            float hp=c.crew[0].hp;
            float longest=0;
            V last=default;int side=sweep?1:0;
            int frames=0;var g=c.woods;
            float edge=g.tell;
            while(g.move!=Skill.None&&frames<96){
                t.Draw();
                var mark=(BriarArt)typeof(Shift).GetField("briar",Hidden).GetValue(t.scene);
                t.Check(mark!=null&&mark.root.gameObject.activeSelf,"signal visible");
                var m=mark.root.GetComponent<MeshFilter>().sharedMesh;
                if(frames>9&&g.tell>.01f)t.Check(m.vertexCount>100&&m.vertexCount<65535,"meshed trail");
                if(g.tell>0)t.Check(c.crew[0].hp==hp,"early collision");
                V paw=beast.Paw(side);
                if(last!=default)longest=Mathf.Max(longest,(paw-last).magnitude);
                if(g.after>0&&edge>0)t.Check((paw.y-c.bear.y)<3.483f,"lowered paw "+(paw.y-c.bear.y));
                t.Check(float.IsFinite(paw.sqrMagnitude),"finite paw");
                last=paw;edge=g.tell;
                t.Tick(1);frames++;
            }
            t.Draw();
            var hidden=(BriarArt)typeof(Shift).GetField("briar",Hidden).GetValue(t.scene);
            t.Check(!hidden.root.gameObject.activeSelf&&hp>c.crew[0].hp,"one real strike and cleanup");
            t.Check(longest<2.66f,"discontinuous claw "+longest);
        }
        void Mirror(){
            var remote=t.Replica();
            using var r=new BinaryReader(new MemoryStream(c.ForestFrame()));
            t.Check(r.ReadByte()==7&&r.BaseStream.Length<=2048,"world envelope");remote.ReadForestFrame(r);
            var cp=new Contract(c.map,new CharacterController[6]);cp.ReadJournal(c.Journal());
            foreach(var other in new[]{cp,remote}){
                t.Check(other.Rage==c.Rage&&other.woods.move==c.woods.move&&other.woods.tell==c.woods.tell&&
                    other.woods.north==c.woods.north&&other.woods.target==c.woods.target&&other.woods.after==c.woods.after&&
                    other.SapPace(0)==c.SapPace(0),"guest and save");
            }
        }
        try{
            Begin(35,0);
            Set("specialDelay",60f);c.rest=70;c.crew[0].tar=4;
            int first=c.prey,turns=0,held=0;
            for(int it=0;it<25*26;it++){
                t.Tick(1);held++;
                if(c.prey!=first){t.Check(held>38,"rapid swapping");turns++;first=c.prey;held=0;}
            }
            t.Check(turns>=3&&turns<=7,"rotate visible targets "+turns);
            Begin(35);
            c.rest=75;slab.size=new V(2.4f,11,.42f);slab.transform.position=new V(2.02f,4,19.37f);slab.enabled=true;
            Physics.SyncTransforms();c.crew[1].tar=8;c.crew[1].beam=true;
            t.Wait(17);t.Check(c.prey==0&&c.spotted,"cover protects target from forced switch");
            slab.enabled=false;Physics.SyncTransforms();t.Wait(.29f);t.Check(c.prey==1,"new challenger");
            Begin(35);t.Tick(1);
            t.Check(c.woods.move==Skill.Roots&&c.InSwipe(c.crew[0])&&c.crew[0].hp==100,"roots telegraph "+c.woods.move+" / "+c.threat+" / "+c.woods.target+" / "+c.prey);Mirror();
            V original=c.woods.target;Place(0,-3.1f,17);Place(1,0,16.9f);
            t.Wait(1.46f);t.Check(c.woods.target==original&&c.crew[1].hp==100,"fixed lane");
            t.Wait(.55f);t.Check(c.crew[0].hp==100&&c.crew[1].hp<100&&c.SapPace(1)<1,"one lane only");Mirror();
            t.Send(1,Op.Flash);t.Check(c.SapPace(1)==1,"flash removes resin");
            Begin(35);t.Tick(1);t.Wait(1.58f);
            t.Send(0,Op.Jump);t.Wait(.51f);
            t.Check(c.crew[0].hp==100&&c.woods.after>0,"jump over roots");
            Begin(23.4f);t.Tick(1);Mirror();
            t.Check(c.woods.move==Skill.Sweep&&c.crew[0].hp==100,"paw telegraph");
            Place(1,0,25.9f);t.Wait(1.51f);
            t.Check(c.crew[0].hp==68&&c.Knocked(0)&&c.crew[1].hp==100,"behind is safe");
            t.Wait(.412f);t.Check(c.crew[0].hp==68,"only one impact");
            Begin(23.4f);t.Tick(1);
            slab.transform.position=new V(0,4,19.84f);slab.size=new V(9,10,.63f);slab.enabled=true;
            Physics.SyncTransforms();t.Wait(1.69f);
            t.Check(c.crew[0].hp==100&&c.crew[1].hp==100,"sweep through wall");
            Begin(23.4f);t.Tick(1);c.crew[0].pitch=-21;t.Send(0,Op.Flash);t.Wait(1.59f);
            t.Check(c.crew[0].hp==100&&c.stun>0&&c.woods.move==Skill.None,"interrupt before impact");
            Begin(35);t.Tick(1);CheckMotion(false);
            Begin(23.4f);t.Tick(1);CheckMotion(true);
            Begin(35,0);float cap=c.WoundLimit,fatigue=c.ExposureTime,ward=c.WardPeriod;
            foreach(var kind in new[]{Contract.Breed.Raven,Contract.Breed.Boar,Contract.Breed.Hind,Contract.Breed.Stag}){
                int before=c.Rage;
                Call("ForestLoss",1,c.crew[1].p,kind);
                t.Check(before<c.Rage&&c.woods.remembered==1,"blood mark");Mirror();
            }
            t.Check(c.Rage==100&&c.WoundLimit<cap*.65f&&c.ExposureTime<fatigue&&c.WardPeriod>ward,"max rage");
            c.Remove(1);t.Check(c.woods.remembered<0&&c.Rage==100,"slot freed, anger remains");
            Call("QuietDawn");t.Check(c.Rage==100,"no drop on bloody day");
            Call("QuietDawn");t.Check(c.Rage==88,"reward quiet day");
            t.Begin(1);c=t.c;Place(0,0,22);c.time=11;
            Call("ForestLoss",0,c.crew[0].p,Contract.Breed.Stag);t.Tick(1);
            t.Check(c.warning>7&&!c.hunting,"deliberate killing ends grace with warning");
            t.Wait(8.35f);t.Check(c.TrailHunt&&c.hunting,"counterhunt by daylight");
            return "PASS "+t.checks+" checks, "+turns+" target switches, "+t.steps+" ticks. Cover, aim lock, jump, flank, flash, wrath, save and quiet dawn.";
        }finally{UnityEngine.Object.DestroyImmediate(wall);t.Begin(1);}
    }
}
