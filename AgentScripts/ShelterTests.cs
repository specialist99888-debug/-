using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class ShelterTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Test requires hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var art=(BearArt)typeof(Shift).GetField("beast",Hidden).GetValue(shift);
        var body=((CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift))[0];
        var detail=typeof(Shift).GetMethod("UpdateDetail",Hidden);
        var step=typeof(Contract).GetMethod("StepHunt",Hidden);
        var fit=typeof(Contract).GetMethod("BearSpace",Hidden);
        Contract c=null;Contract.Crew p=null;int n=0,steps=0;
        float narrowest=99;
        void Require(bool good,string label){
            if(!good)throw new Exception(label+" / "+n+" at "+p.p+" bear "+c.bear+" / "+c.huntingMode);
            n++;
        }
        void Place(V point){
            body.enabled=false;p.p=point;p.fall=p.speed=0;
            body.transform.position=point;body.enabled=true;
            c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
        }
        void Begin(int i,bool open,V offset){
            shift.StartContract(0);c=shift.game;p=c.crew[0];
            V store=District.Sites[i]+Contract.ArchiveOffset;
            Place(store+new V(.3f,.258f,.24f));c.time=Contract.Dusk-.01f;
            c.keyring=open?(1<<i)|(1<<(i+6)):0;
            detail.Invoke(shift,new object[]{false,.04f});Physics.SyncTransforms();
            c.Step(.04f);c.bear=District.Ground(store+offset);c.face=-offset.normalized;
            c.stalk=c.rest=0;c.time=Contract.Dusk+1;
            c.map.PhysicsNear(c.crew,c.bear);Physics.SyncTransforms();
        }
        bool Fits(V aim)=>(bool)fit.Invoke(c,new object[]{District.Ground(aim),0f});
        void Aim(){
            V d=c.Heart-p.p-V.up*1.62f;
            p.yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            p.pitch=-Mathf.Atan2(d.y,Contract.Flat(d))*Mathf.Rad2Deg;
        }
        var over=new MaterialPropertyBlock();
        var mesh=art.root.Find("Hackles").GetComponentInChildren<Renderer>(true);
        for(int i=0;i<6;i++){
            V store=District.Sites[i]+Contract.ArchiveOffset;
            Begin(i,false,V.right*10);
            Aim();
            Require(!c.HeartInView(p)&&!c.FlashOnTarget(p),"blocked heart");
            Require(!c.WaveReaches(p,c.bear),"blocked wave");
            for(int j=0;j<4;j++){
                V a=Quaternion.Euler(0,j*90,0)*V.forward;
                Require(!Fits(store+a*5.2f),"guard on all four sides");
            }
            art.root.position=store+V.right*4.5f;
            art.GuardRoom(true);mesh.GetPropertyBlock(over);
            V box=over.GetVector("_BeastRoom");
            Require(Mathf.Abs(box.x-store.x)<.01f&&Mathf.Abs(box.y-store.z)<.01f&&box.z>3,"limb guard "+i);
            art.GuardRoom(false);mesh.GetPropertyBlock(over);
            Require(over.GetVector("_BeastRoom")==Vector4.zero,"guard released");
        }
        foreach(var dir in new[]{V.forward,V.right,V.back,V.left}){
            Begin(4,true,dir*10);var store=District.Sites[4]+Contract.ArchiveOffset;
            bool visited=false;float sweep=0;
            // The western approach shares a corner with the lab and the
            // east abuts a stand of trees. Spawn only on actual free ground.
            bool clear=false;
            for(int j=0;j<20&&!clear;j++){
                V probe=store+dir*(9.14f+1.6f*(j/7))+V.Cross(dir,V.up)*(j%7-3)*1.76f;
                if(!Fits(probe))continue;
                c.bear=District.Ground(probe);clear=true;
            }
            Require(clear,"valid start "+dir);
            for(int j=0;j<336;j++){
                var prev=c.bear;step.Invoke(c,new object[]{0,.04f});steps++;
                V d=c.bear-store;
                float dx=Mathf.Max(0,Mathf.Abs(d.x)-3.1f),dz=Mathf.Max(0,Mathf.Abs(d.z)-3.11f);
                narrowest=Mathf.Min(narrowest,Mathf.Sqrt(dx*dx+dz*dz));
                if(narrowest<5.225f||(c.bear-prev).magnitude>.78f)Require(false,"guard bypass");
                if(d.z< -8.3f&&d.z> -11&&Mathf.Abs(d.x)<4.4f){visited=true;sweep+=Contract.Flat(c.bear-prev);}
            }
            Require(p.hp==100,"damage in shelter");
            Require(visited&&sweep>1,"search around entrance "+dir+" / "+sweep);
        }
        Begin(4,true,V.back*12);
        Place(District.Sites[4]+Contract.ArchiveOffset+V.back*5+V.up*.13f);Aim();
        Require(c.HeartInView(p)&&c.FlashOnTarget(p),"emerging player can use flash");
        return "PASS "+n+" shelter checks, "+steps+" steps and minimum wall gap "+narrowest.ToString("F2")+" m";
    }
}
