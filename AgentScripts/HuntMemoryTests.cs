using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

public static class HuntMemoryTests {
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode only");
        var old=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            SceneManager.SetActiveScene(scene);
            var root=new GameObject("Evidence");
            var map=new ResinField(root.transform);
            V Ground(float x,float z)=>District.Ground(District.Sites[0]+new V(x,0,z));
            Contract New()=>new Contract(map,new CharacterController[6]);
            var c=New();
            var misses=new List<string>();int count=0;
            void Check(bool good,string why){count++;if(!good)misses.Add(why);}
            object Field(Contract game,string name)=>typeof(Contract).GetField(name,Hidden).GetValue(game);
            object Beast(Contract game,int slot=0)=>((Array)Field(game,"horrors")).GetValue(slot);
            void Value(object h,string key,object val){
                var f=h.GetType().GetField(key);f.SetValue(h,f.FieldType.IsEnum?Enum.ToObject(f.FieldType,val):val);
            }
            int State(object h)=>Convert.ToInt32(h.GetType().GetField("mode").GetValue(h));
            void Set(string key,object value)=>typeof(Contract).GetField(key,Hidden).SetValue(c,value);
            Contract.Crew Place(int i,V p)=>c.crew[i]=new Contract.Crew{name="Лес"+i,p=p};
            void Tick(int frames=1){for(int k=0;k<frames;k++)c.StepHorrors(.05f);}
            object Spawn(int type,int mode,float left,int target,V foot){
                var h=Beast(c);
                Value(h,"species",type);
                h.GetType().GetMethod("Appear").Invoke(h,new object[]{target,foot,c.crew[target].p,0f});
                Value(h,"mode",mode);Value(h,"left",left);Value(h,"yaw",0f);return h;
            }
            const int watcher=0,rattle=1,drowned=2,mimic=4;
            const int chase=2,listen=3,brace=4,dash=5,recover=6,collapse=9;
            foreach(int type in new[]{rattle,mimic}){
                c=New();Place(0,Ground(4,4));var runner=Place(1,Ground(0,1.3f));
                var h=Spawn(type,dash,.65f,1,Ground(0,-5));
                c.Remove(0);Tick(10);
                Check(runner.hp<100&&State(h)==recover,"owner disconnect cancelled dash "+type);
                c=New();Place(0,Ground(0,2));runner=Place(1,Ground(.15f,.45f));
                h=Spawn(type,brace,.14f,0,Ground(0,-5));c.Remove(0);Tick(14);
                Check(runner.hp<100&&State(h)==recover,"missing victim cancelled tell "+type);
                c=New();Place(0,Ground(0,2));runner=Place(1,Ground(4,.45f));
                h=Spawn(type,brace,.14f,0,Ground(0,-5));c.Remove(0);Tick(14);
                Check(runner.hp==100&&State(h)==dash,"changed lane when victim left "+type);
            }
            c=New();Place(0,Ground(0,1));var other=Place(1,Ground(0,3));
            var beast=Spawn(watcher,chase,0,0,Ground(0,-5));
            c.Remove(0);Tick(2);
            Check(State(beast)==chase&&(int)beast.GetType().GetField("focus").GetValue(beast)==1,"visible replacement ignored");
            c=New();Place(0,Ground(0,1));Place(1,Ground(0,4));
            beast=Spawn(watcher,collapse,.79f,0,Ground(0,-5));c.Remove(0);Tick(4);
            Check(State(beast)==collapse,"collapse interrupted");Tick(22);
            Check(State(beast)==0,"corpse never cleared");
            c=New();Place(0,Ground(0,1));Place(1,Ground(0,4));
            var screen=root.AddComponent<BoxCollider>();screen.center=Ground(0,1)+V.up;screen.size=new V(22,5,.25f);
            Physics.SyncTransforms();
            beast=Spawn(watcher,chase,0,0,Ground(0,-5));
            c.Remove(0);Place(0,Ground(-2,5));Tick(4);
            Check((int)beast.GetType().GetField("focus").GetValue(beast)==-1&&State(beast)!=0,"quiet replacement inherits chase");
            Tick(156);Check(State(beast)==0,"lost contact must clear");
            screen.enabled=false;Physics.SyncTransforms();
            c=New();Place(0,Ground(0,1));other=Place(1,Ground(0,4));
            beast=Spawn(mimic,listen,0,0,Ground(0,-5));
            screen.enabled=true;Physics.SyncTransforms();
            c.crew[0].p=Ground(7,3);Tick(3);
            Check(Mathf.Abs((float)beast.GetType().GetField("yaw").GetValue(beast))<5,"mimic tracks through wall");
            screen.enabled=false;Physics.SyncTransforms();
            c=New();var pool=District.Ground(District.Sites[1]-V.forward*12);
            var p=Place(0,District.Ground(pool+V.forward*2.7f));
            beast=Spawn(drowned,brace,.03f,0,pool);Tick();
            Check(c.Dragged(0),"hook setup");
            var replica=New();replica.ReadJournal(c.Journal());
            replica.StepHorrors(.05f);
            Check(replica.Dragged(0)&&((Array)Field(replica,"hooks")).GetValue(0)==Beast(replica),"lost hook after load");
            c=New();Place(0,Ground(0,5));Place(1,Ground(10,8));
            beast=Spawn(watcher,chase,0,0,Ground(0,-5));
            Value(beast,"mark",Ground(1,1));Value(beast,"marked",true);
            Value(beast,"lost",1.33f);Value(beast,"blocked",.44f);Value(beast,"flank",-1);
            Value(Beast(c,3),"species",rattle);
            Set("senseClock",9.25f);Set("previousSight",8.5f);Set("trailSample",.57f);Set("seenId",0);
            c.time=Contract.Dusk+10;c.bossHP=1000;
            var print=typeof(Contract).GetMethod("LeavePrint",Hidden);
            for(int j=0;j<175;j++)print.Invoke(c,new object[]{j%2,Ground(j%5,j%7),31f,8.2f});
            int Prints(Contract a,int id){
                int n=0;
                foreach(var q in (Array)Field(a,"tracks")){
                    var kind=q.GetType();
                    if((int)kind.GetField("owner").GetValue(q)==id&&(float)kind.GetField("life").GetValue(q)>0)n++;
                }
                return n;
            }
            var body=c.Journal();replica=New();replica.ReadJournal(body);
            foreach(string k in new[]{"mark","marked","lost","blocked","flank"}){
                var f=beast.GetType().GetField(k);
                Check(f.GetValue(beast).Equals(f.GetValue(Beast(replica))),"forgot "+k);
            }
            Check(Convert.ToInt32(beast.GetType().GetField("species").GetValue(Beast(replica,3)))==rattle,"forgot dormant species");
            Check((float)Field(replica,"previousSight")==8.5f&&(float)Field(replica,"trailSample")==.57f,"sight timing changed");
            Check(Prints(replica,0)==81&&Prints(replica,1)==81,"lost track ring");
            c.Remove(0);
            Check(Prints(c,0)==0&&Prints(c,1)==81&&(int)Field(c,"seenId")==-1,"old trail follows seat");
            if(misses.Count>0)throw new Exception(misses.Count+" of "+count+"   "+string.Join(" / ",misses));
            return "PASS "+count+" checks. Evidence, transfers, strike lanes, hooks, journal "+body.Length+" bytes with 162 prints.";
        }finally{
            if(old.IsValid())SceneManager.SetActiveScene(old);
            EditorSceneManager.CloseScene(scene,true);Physics.SyncTransforms();
        }
    }
}
