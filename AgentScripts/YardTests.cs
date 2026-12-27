using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class YardTests
{
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Test requires hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(shift);
        shift.StartContract(0);
        var c=shift.game;
        int checks=0;
        var p=c.crew[0];
        void Check(bool ok,string s){
            if(!ok)throw new Exception(s+" at "+p.p+" / task "+p.task+" / surge "+c.surge);
            checks++;
        }
        void Tick(int frames){for(int i=0;i<frames;i++)c.Step(.04f);}
        void Put(int id,V spot){
            var person=c.crew[id];
            c.InputFor(id,0,0,0,0,false,0,Op.None);
            bodies[id].enabled=false;
            person.fall=0;person.cool=0;person.p=spot+V.up*.17f;
            bodies[id].transform.position=person.p;
            bodies[id].enabled=true;Physics.SyncTransforms();
        }
        void Walk(V from,float yaw,float left){
            Put(0,from);Tick(4);
            c.InputFor(0,0,1,yaw,0,false,0,Op.None);
            V forward=Quaternion.Euler(0,yaw,0)*V.forward;
            for(int i=0;i<188&&V.Dot(p.p-from,forward)<left;i++)Tick(1);
            Check(V.Dot(p.p-from,forward)>=left&&Contract.Flat(p.p-from-forward*left)<.34f,"path "+from);
            c.InputFor(0,0,0,yaw,0,false,0,Op.None);
        }
        for(int j=-1;j<=1;j++)Walk(new V(j*1.12f,0,-12.94f),0,26);
        Walk(new V(-2.87f,0,Contract.Lodge.z),-90,5.7f);
        Check(PineAudio.Ground(p.p)=="wood","office flooring");
        Walk(new V(-8.57f,.246f,Contract.Lodge.z),90,8.5f);
        Walk(new V(-13.1f,.12f,-.52f),90,12.76f);
        Walk(new V(-3.28f,0,-2.14f),0,9.94f);
        Walk(new V(Contract.Bench.x,.12f,-2.48f),0,2.82f);
        Check(Contract.AtBench(p)&&PineAudio.Ground(p.p)=="wood","accessible workbench against the south wall");
        Walk(new V(3,.12f,-.89f),0,1.81f);
        Check(p.Near(Contract.Engine)&&PineAudio.Ground(p.p)=="metal"&&!c.AtSwitch(p),"engine skid");
        Check(PineAudio.Ground(new V(0,.01f,0))=="mud","dirt remains dirt");
        Put(0,new V(5.55f,.12f,.64f));Tick(4);
        Check(c.AtSwitch(p)&&c.FieldJob(p)==c.SurgeTask,"switch approach");
        c.Do(0,Op.Use);Tick(20);
        Check(p.task<0&&c.surge==0&&c.fuel==100,"no wasted discharge");
        c.Add(1,"Бригадир");
        Put(1,new V(6.52f,.12f,.551f));
        c.time=Contract.Dusk-.01f;Tick(1);
        c.bear=V.forward*21;c.face=V.back;c.ward=9;
        c.Lure(c.bear,0);
        c.InputFor(0,0,0,0,0,false,0,Op.Use,true);Tick(6);
        Check(c.Hands(0).kind==Contract.Gesture.Pull&&c.WorkContact(p).HasValue,"draw lever by hand");
        c.InputFor(0,0,0,0,0,false,0,Op.None,false);Tick(2);
        Check(c.surge==0&&c.SwitchPose==0&&p.task<0,"released");
        for(int i=0;i<2;i++)c.InputFor(i,0,0,0,0,false,0,Op.Use,true);
        Check(p.task==c.SurgeTask&&c.crew[1].task==c.SurgeTask,"concurrent pulls");
        float before=c.fuel;
        Tick(21);
        Check(c.surge>66&&before-c.fuel>12&&before-c.fuel<13,"one fuel spend");
        Check(c.stun>2.6f&&c.SurgeLight>.75f&&c.ward>11&&c.crew[1].task<0,"break armour and cancel competing order");
        using var r=new BinaryReader(new MemoryStream(c.Snapshot()));
        r.ReadByte();var guest=new Contract(c.map,new CharacterController[6]);guest.ReadSnapshot(r);
        Check(guest.surge==c.surge&&guest.SwitchPose==c.SwitchPose&&guest.stun==c.stun,"surge snapshot");
        Tick(20);c.Do(1,Op.Use);
        Check(c.crew[1].task<0&&c.surge>65,"capacitor cooldown");
        c.broken=true;c.backup=28;c.surge=0;c.stun=0;c.ward=6;
        c.InputFor(1,0,0,0,0,false,0,Op.Use,true);
        Tick(20);
        Check(c.backup>13&&c.backup<14&&c.stun>2.6f,"reserve power");
        return "PASS "+checks+" yard checks. Three haul lanes, timber and steel, two-person breaker, cooldown, backup and replica.";
    }
}
