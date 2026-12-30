using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

public static class EncounterTests
{
    // An isolated stretch of level ground, without streamed trees. All hunt
    // transitions, visibility rays, path searches and attack tests are real.
    public static string Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode only");
        Scene prev=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            SceneManager.SetActiveScene(scene);
            var root=new GameObject("Encounter course");
            var map=new ResinField(root.transform);
            var game=new Contract(map,new CharacterController[Contract.Limit]);
            var clone=new Contract(map,new CharacterController[Contract.Limit]);
            var p=game.crew[0]=new Contract.Crew{name="Следопыт"};
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var h=((Array)typeof(Contract).GetField("horrors",flags).GetValue(game)).GetValue(0);
            var kind=h.GetType();
            var seek=typeof(Contract).GetMethod("SeekCreature",flags);
            const int watcher=0,rattle=1,moth=3,prey=4,brace=4,dash=5,recovery=6,leave=8;
            int checks=0,ticks=0;
            V Point(float x,float z)=>District.Ground(District.Sites[0]+new V(x,0,z));
            void Set(string name,object value){
                var field=kind.GetField(name);
                field.SetValue(h,field.FieldType.IsEnum?Enum.ToObject(field.FieldType,value):value);
            }
            T Read<T>(string name)=>(T)kind.GetField(name).GetValue(h);
            V Position()=>Read<V>("pos");
            int Mode()=>Convert.ToInt32(kind.GetField("mode").GetValue(h));
            void Expect(bool b,string msg){
                if(!b)throw new Exception(msg+" / "+Mode()+" at "+Position()+" vs "+p.p+" / "+ticks);
                checks++;
            }
            void Tick(int count=1){
                for(int j=0;j<count;j++){game.StepHorrors(.05f);ticks++;}
            }
            BoxCollider Wall(float x,float z,float w,float d){
                var wall=root.AddComponent<BoxCollider>();
                wall.center=Point(x,z)+V.up*1.6f;
                wall.size=new V(w,5,d);
                Physics.SyncTransforms();return wall;
            }
            void Spawn(int type,int action=2,float left=0){
                game.crew[1]=null;game.stars[0]=null;
                p.p=Point(0,5);p.hp=100;p.yaw=0;p.beam=false;p.speed=0;
                Set("species",type);
                kind.GetMethod("Appear").Invoke(h,new object[]{0,Point(0,-5),p.p,0f});
                Set("mode",action);Set("left",left);
            }
            Spawn(watcher);Tick();
            Expect(Read<V>("mark")==p.p,"visible mark");
            V known=p.p;
            var screen=Wall(0,1.3f,12,.48f);
            p.p=Point(3.2f,4);Tick(4);
            Expect(Read<V>("mark")==known&&Read<float>("lost")>.15f,"blind pursuit must not track a still worker");
            p.speed=1;Tick();
            Expect(Read<V>("mark")==p.p&&Read<float>("lost")==0,"running audible behind cover");
            p.speed=0;
            Set("mark",Position());Tick(4);
            Expect(Mode()==3,"listen near last contact");
            Tick(82);Expect(Mode()==leave&&p.hp==100,"lose hidden target");
            screen.enabled=false;
            var cross=Wall(0,1,6.6f,.46f);
            var a=Wall(-3.17f,-.5f,.39f,3.33f);
            var b=Wall(3.17f,-.5f,.39f,3.33f);
            Spawn(rattle);Set("pos",Point(0,-.8f));
            var walls=new[]{cross,a,b};
            bool escaped=false;float wide=0;
            for(int j=0;j<125;j++){
                V last=Position();
                Set("replan",Mathf.Max(0,Read<float>("replan")-.05f));
                seek.Invoke(game,new object[]{h,p.p,.28f});
                Expect(Contract.Flat(Position()-last)<.281f,"no position snap");
                V chest=Position()+V.up*.78f;
                foreach(var wall in walls)Expect((wall.ClosestPoint(chest)-chest).magnitude>.42f,"shoulder clearance");
                wide=Mathf.Max(wide,Mathf.Abs(Position().x-p.p.x));
                if(Contract.Flat(Position()-p.p)<.38f){escaped=true;break;}
            }
            Expect(escaped&&wide>3.7f,"escape three-sided bay");
            foreach(var wall in walls)wall.enabled=false;
            Physics.SyncTransforms();
            foreach(int type in new[]{rattle,prey}){
                Spawn(type);p.p=Point(0,1);p.speed=1;Tick();
                Expect(Mode()==brace&&game.HorrorSound(0,out string sound,out _)&&sound==(type==rattle?"charge":"decoy"),"tell");
                p.p=Point(1.7f,1);
                for(int j=0;j<28&&Mode()==brace;j++)Tick();
                Expect(Mode()==dash,"committed dash");
                Tick(14);
                Expect(Mode()==recovery&&p.hp==100&&Mathf.Abs(Position().x-Point(0,0).x)<.02f&&Position().z>p.p.z,"slip sideways");
                Spawn(type,dash,.65f);
                p.p=Point(0,-6);Tick();
                Expect(p.hp==100&&Mode()==dash,"no damage behind a charging animal");
                Spawn(type,dash,.65f);p.p=Point(4,4);
                var friend=game.crew[1]=new Contract.Crew{name="Щит",p=Point(.2f,-1)};
                Tick(6);Expect(p.hp==100&&friend.hp<100&&Mode()==recovery,"only first intercepted target");
                Spawn(type,dash,.65f);
                p.p=Point(0,.1f);a.enabled=true;a.center=Point(0,-1)+V.up*1.5f;a.size=new V(5,5,.25f);
                Physics.SyncTransforms();Tick(10);
                Expect(p.hp==100&&Mode()==recovery&&Position().z<a.center.z-.39f,"impact on wall");
                a.enabled=false;Physics.SyncTransforms();
            }
            Spawn(moth);p.beam=true;
            var bulb=Position()+V.up*.14f+V.right*.2f;
            game.stars[0]=new Contract.FireStar{start=bulb,end=bulb,flight=.1f,age=.6f};
            for(int i=0;i<200;i++){
                Tick();
                using var buf=new MemoryStream();
                using var writer=new BinaryWriter(buf);
                game.WriteHorrors(writer);
                buf.Position=0;
                using var r=new BinaryReader(buf);
                clone.ReadHorrors(r);
                Expect(Mathf.Abs(Read<float>("yaw"))<=180&&buf.Position==buf.Length,"replica during lure");
            }
            Expect(Mode()==3&&p.hp==100,"moth stays with flare");
            const int drowned=2;
            V pool=District.Ground(District.Sites[1]-V.forward*12);
            void Cast(float side){
                Spawn(drowned,brace,.03f);
                Set("pos",pool);
                p.p=District.Ground(pool+V.forward*2.7f+V.right*side);
                Expect(District.Wet(p.p),"dive in flooded street");
                Tick();
            }
            void CheckRope(bool taut){
                using var buf=new MemoryStream(game.Snapshot());
                using var reader=new BinaryReader(buf);
                Expect(reader.ReadByte()==1,"replica type");
                clone.ReadSnapshot(reader);
                var other=((Array)typeof(Contract).GetField("horrors",flags).GetValue(clone)).GetValue(0);
                var socket=(V?)typeof(Contract).GetMethod("TowPoint",flags).Invoke(clone,new object[]{other});
                Expect(clone.Dragged(0)==taut&&socket.HasValue==taut&&buf.Position==buf.Length,"remote hook state");
                if(taut)Expect((socket.Value-p.p-V.up*.94f).magnitude<.002f,"cable ends at waist");
            }
            Cast(1.34f);Expect(!game.Dragged(0)&&p.hp==100,"dodge hook");
            Cast(0);Expect(game.Dragged(0)&&p.hp<100,"hook reaches worker");CheckRope(true);
            p.p+=V.right*.31f;Tick();CheckRope(true);
            a.center=pool+V.up+V.forward*1.14f;a.size=new V(6,5,.25f);
            a.enabled=true;Physics.SyncTransforms();Tick();
            Expect(!game.Dragged(0),"partition breaks drag");CheckRope(false);
            Cast(0);Expect(!game.Dragged(0)&&p.hp==100,"no drag through partition");
            return $"PASS {checks} encounter checks, {ticks} steps. Cover, noise, last point, U detour, 2 dodges, 2 interceptions, 2 wall collisions, flare yaw and replicated hook.";
        }finally{
            if(prev.isLoaded)SceneManager.SetActiveScene(prev);
            EditorSceneManager.CloseScene(scene,true);
            Physics.SyncTransforms();
        }
    }
}
