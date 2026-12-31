using System;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Breed=Contract.Breed;
using Temper=Contract.Temper;

public static class WildlifeTests
{
    public static string Run(){
        var t=new SiteTrial("Tracks",6);
        var c=t.c;
        var fence=new GameObject("Камень");
        var wall=fence.AddComponent<BoxCollider>();wall.enabled=false;wall.size=new V(5,6,.47f);
        int animals=0,bytes=0,frame=0,calls=0,x=0;
        Contract.Volley shot=null;
        Contract.Animal Create(Breed kind,float z,int slot=0){
            var a=c.woods.den[slot];a.kind=kind;a.mode=Temper.Graze;
            a.p=a.home=a.course=District.Ground(V.forward*z);a.yaw=90;a.left=11;a.air=a.speed=0;a.sound=25;
            a.vital=a.Life;return a;
        }
        void Aim(int id,Contract.Animal a,int gun){
            var p=c.crew[id];p.tube=6;p.ammo=12;p.mag=5;p.rounds=15;p.shellGun=p.longGun=true;
            p.tool=gun;p.cool=0;p.cycling=false;p.actionTime=0;
            V d=a.p+V.up*(a.Shoulder-.06f)-p.p-V.up*1.62f;
            p.pitch=Mathf.Atan2(-d.y,Contract.Flat(d))*Mathf.Rad2Deg;
            p.yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        }
        void Prepare(int people=2){
            wall.enabled=false;t.Begin(people);c=t.c;
            t.Move(0,District.Ground(V.forward*17));if(people>1)t.Move(1,District.Ground(new V(1.38f,0,17)));
            c.woods.roll=10;c.woods.heartbeat=1;
            foreach(var a in c.woods.den)a.kind=Breed.None;
            shot=null;c.Shot=v=>shot=v;
            c.ForestSound=(q,p)=>calls++;
        }
        void Mirror(){
            var remote=t.Replica();
            using var r=new BinaryReader(new MemoryStream(c.ForestFrame()));
            frame=Mathf.Max(frame,(int)r.BaseStream.Length);
            t.Check(r.ReadByte()==7&&frame<=2048,"world envelope");remote.ReadForestFrame(r);
            var data=c.Journal();bytes=Mathf.Max(data.Length,bytes);
            var cp=new Contract(c.map,new CharacterController[6]);cp.ReadJournal(data);
            t.Check(bytes<=20000&&cp.woods.random==c.woods.random&&cp.woods.pack==c.woods.pack,"checkpoint");
            foreach(var sim in new[]{cp,remote}){
                t.Check(sim.Rage==c.Rage&&sim.woods.losses==c.woods.losses,"anger");
                for(int i=0;i<Contract.HabitatCount;i++){
                    var a=c.woods.den[i];var b=sim.woods.den[i];
                    t.Check(a.kind==b.kind&&(!a.Draw||a.mode==b.mode&&V.Distance(a.p,b.p)<.035f&&a.left==b.left&&
                        Mathf.Abs(Mathf.DeltaAngle(a.yaw,b.yaw))<.8f&&a.serial==b.serial&&
                        (cp!=sim||a.home==b.home&&a.course==b.course&&a.vital==b.vital)),"wild state "+i);
                }
            }
        }
        try{
            t.Wait(3.1f);
            animals=c.woods.den.Count(a=>a.Alive);
            t.Check(animals>=12&&Enum.GetValues(typeof(Breed)).Cast<Breed>().All(k=>k==Breed.None||c.woods.den.Any(a=>a.kind==k&&a.Alive)),"fauna "+animals);
            Mirror();
            for(int i=0;i<31;i++){
                t.Wait(.44f);
                foreach(var a in c.woods.den)if(a.Draw){
                    t.Check(Mathf.Abs(a.p.y-a.air-District.Height(a.p.x,a.p.z))<.004f&&District.Depth(a.p)<.13f&&
                        Mathf.Max(Mathf.Abs(a.p.x),Mathf.Abs(a.p.z))>14.9f,"under canopy "+a.p);
                    if(a.speed>.1f)x++;
                }
            }
            t.Check(x>20&&c.Rage==0,"natural movement "+x);Mirror();
            Prepare();
            var deer=Create(Breed.Stag,23);
            var flock=Create(Breed.Raven,28,2);
            fence.transform.position=V.forward*20+V.up;wall.enabled=true;Physics.SyncTransforms();
            Aim(0,deer,3);t.Send(0,Op.Attack);
            t.Check(shot!=null&&shot.impacts[0].surface!=Contract.Contact.Blood&&deer.Alive&&c.Rage==0,"stone blocks rifle");
            t.Check(deer.mode==Temper.Flee&&flock.mode==Temper.Flee&&calls>0,"gunshot frightens a herd");t.Wait(.5f);
            t.Check(flock.air>1&&deer.speed>2,"flight and escape");Mirror();
            Prepare();deer=Create(Breed.Stag,19);
            var other=Create(Breed.Hind,23,1);
            Aim(0,deer,2);t.Send(0,Op.Attack);
            t.Check(shot!=null&&shot.impacts.Length==9&&shot.impacts.Count(i=>i.surface==Contract.Contact.Blood)>=7,"pellet spread");
            t.Check(c.Rage==30&&c.woods.losses==1&&deer.mode==Temper.Falling&&other.vital==other.Life,"single kill and no overpenetration");
            t.Send(1,Op.Use);t.Check(c.crew[1].cargo==0,"no midair pickup");
            Mirror();t.Wait(1.5f);Mirror();
            t.Check(deer.mode==Temper.Resting&&c.warning>0,"warning on kill");
            Aim(1,deer,0);c.crew[1].cargo=c.crew[1].Capacity;t.Send(1,Op.Use);
            t.Check(deer.Draw,"cannot consume while full");
            c.crew[1].cargo=0;t.Send(1,Op.Use);t.Send(0,Op.Use);
            t.Check(!deer.Draw&&c.crew[1].cargo==1&&c.crew[1].haul==97&&c.crew[1].oddments==1&&c.crew[0].cargo==0,"one trophy for two claims");
            Mirror();
            Prepare(1);var boar=Create(Breed.Boar,22);Aim(0,boar,3);t.Send(0,Op.Attack);
            t.Check(boar.mode==Temper.Alert&&boar.Alive&&boar.vital<boar.Life&&c.Rage==0,"wounded boar");
            t.Wait(1.2f);t.Check(boar.mode==Temper.Rush,"commit to boar rush");Mirror();t.Wait(1.1f);
            t.Check(c.crew[0].hp==81&&c.Rage==0&&boar.mode!=Temper.Rush,"one retaliation "+boar.mode+" "+c.crew[0].hp);
            Prepare(1);boar=Create(Breed.Boar,22);Aim(0,boar,3);t.Send(0,Op.Attack);
            t.Wait(1.16f);t.Move(0,District.Ground(new V(2,0,17)));t.Wait(1.3f);
            t.Check(c.crew[0].hp==100,"sidestep");
            Prepare(1);flock=Create(Breed.Raven,18.43f);Aim(0,flock,0);t.Send(0,Op.Attack);
            t.Wait(.28f);t.Check(flock.Alive&&c.Rage==0,"axe waits for contact");
            t.Wait(.22f);t.Check(!flock.Alive&&c.Rage==17&&shot!=null&&shot.weapon==0,"axe, raven");Mirror();
            Prepare(1);c.fieldOps=false;deer=Create(Breed.Stag,21);Aim(0,deer,3);t.Send(0,Op.Attack);
            t.Wait(1);t.Check(c.Rage==0&&deer.Alive&&deer.mode==Temper.Graze,"older host has no invisible fauna");
            return "PASS "+t.checks+" checks, "+animals+" animals, "+bytes+" B save, "+frame+" B frame, "+calls+" cues. Shared movement, shot cover, mercy, boar, axe, pickup.";
        }finally{UnityEngine.Object.DestroyImmediate(fence);t.Begin(1);}
    }
}
