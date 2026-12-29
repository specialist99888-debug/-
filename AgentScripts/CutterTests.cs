using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class CutterTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Run only in hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var render=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var body=((CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift))[0];
        var splinters=(Transform[])typeof(Shift).GetField("splinters",Hidden).GetValue(shift);
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];var map=c.map;
        int n=0,sounds=0,falls=0;
        var id=map.nodes.FindIndex(node=>node.kind==0);
        var d=map.nodes[id];
        void Check(bool success,string label){
            if(!success)throw new InvalidOperationException(label+" p="+p.p+" job="+p.task+" time="+p.progress);
            n++;
        }
        void Place(V pos){
            body.enabled=false;p.p=pos+V.up*.056f;p.fall=0;
            body.transform.position=p.p;body.enabled=true;
            map.PhysicsNear(c.crew);Physics.SyncTransforms();
            for(int i=0;i<43;i++)map.Render(p.p,c.hits,.04f);
        }
        void Tick(int frames){
            for(int j=0;j<frames;j++){
                c.Step(.02f);
                render.Invoke(shift,new object[]{.02f});
            }
        }
        Transform Crown()=>(Transform)d.GetType().GetField("crown",Hidden).GetValue(d);
        bool Trunk()=>Physics.Raycast(new Ray(d.p+V.up*1.35f-V.forward*1.23f,V.forward),1.71f);
        int Chips()=>Array.FindAll(splinters,t=>t.gameObject.activeSelf).Length;
        Place(d.p-V.forward*1.91f);Tick(4);
        Check(c.Find(p)==id&&Trunk(),"missing timber or full collider");
        var saved=map.Timber;
        map.Timber=v=>{falls++;saved?.Invoke(v);};
        var orig=c.Signal;
        c.Signal=(who,msg,sfx)=>{if(sfx=="chop")sounds++;orig(who,msg,sfx);};
        c.InputFor(0,0,0,0,6,false,0,Contract.ActionId.Use,true);
        Tick(20);Check(sounds==0&&Chips()==0,"hit during windup");
        Tick(1);Check(sounds==1&&Chips()>0&&Contract.WorkBeat(p.progress,0)>.94f,"contact out of sync");
        Tick(95);Check(c.hits[id]==0&&p.timber==1&&falls==1&&sounds==3&&!Trunk(),"missing harvest");
        Tick(49);Check(Crown().up.y<.94f&&Crown().up.y>.21f,"pine swinging");
        Tick(67);Check(Mathf.Abs(Crown().up.y)<.22f&&Chips()==0,"pine on ground");
        map.Timber=saved;
        Place(District.Sites[0]+new V(-7,0,-1));
        Check(!d.art,"old tile not unloaded");
        c.sawTime=7.95f;Tick(14);Check(Chips()==0,"chips before log reaches saw");
        c.sawTime=6.2f;Tick(5);Check(Chips()>0,"no sawdust");
        Transform first=Array.Find(splinters,t=>t.gameObject.activeSelf);
        V start=first.position;
        Tick(4);Check((start-first.position).magnitude>.056f,"suspended particles");
        c.sawTime=0;Tick(53);Check(Chips()==0,"chips after stop");
        Place(d.p-V.forward*1.91f);Tick(4);
        Check(!d.art.gameObject.activeSelf&&!Crown().gameObject.activeSelf&&!Trunk(),$"return marker={d.art.gameObject.activeSelf} top={Crown().gameObject.activeSelf} trunk={Trunk()}");
        c.time=Contract.Length-.01f;Tick(4);
        Check(c.day==2&&d.art.gameObject.activeSelf&&Crown().gameObject.activeSelf&&Trunk(),"missing regrowth after dawn");
        return $"PASS {n} timber checks     three timed hits, felling, stump physics, active saw, chip motion, eviction and next dawn";
    }
}
