// Edit Mode. The field, creatures, test wall and runtime meshes are discarded at the end.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

public static class MonsterTests
{
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the creature tests in Edit Mode.");
        var original=SceneManager.GetActiveScene();
        var existing=new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            if(SceneManager.GetActiveScene()!=scene)SceneManager.SetActiveScene(scene);
            var root=new GameObject("Monster tests");
            if(root.scene!=scene)SceneManager.MoveGameObjectToScene(root,scene);
            return new Suite(root.transform).Execute();
        } finally {
            var temp=new HashSet<UnityEngine.Object>();
            try{
                foreach(var root in scene.GetRootGameObjects()){
                    foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
                        if(f.sharedMesh&&!EditorUtility.IsPersistent(f.sharedMesh))temp.Add(f.sharedMesh);
                    foreach(var f in root.GetComponentsInChildren<MeshCollider>(true))
                        if(f.sharedMesh&&!EditorUtility.IsPersistent(f.sharedMesh))temp.Add(f.sharedMesh);
                    foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
                        if(r.sharedMaterial&&!existing.Contains(r.sharedMaterial)&&!EditorUtility.IsPersistent(r.sharedMaterial))
                            temp.Add(r.sharedMaterial);
                }
            } finally {
                if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene,true);
                foreach(var obj in temp)if(obj)UnityEngine.Object.DestroyImmediate(obj);
                Physics.SyncTransforms();
            }
        }
    }

    sealed class Suite
    {
        readonly ResinField map;
        readonly Transform actors;
        Contract game;
        Contract.Crew worker;
        int checks;
        public Suite(Transform root)
        {
            map=new ResinField(root);
            actors=new GameObject("Encounter pool").transform;
            actors.SetParent(root,false);
        }

        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException($"Creature test {checks+1} failed: {label}");
            checks++;
        }

        static byte[] Wire(Contract world)
        {
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            world.WriteHorrors(writer);
            return stream.ToArray();
        }

        void Tick(int frames)
        {
            for(int i=0;i<frames;i++)game.StepHorrors(.05f);
        }

        // Spawn through real habitat selection, then stand 2 m from the creature.
        // Each site has a level floor and the outer wilderness isn't loaded here.
        void Start(int site,string species)
        {
            game=new Contract(map,new CharacterController[Contract.Limit]);
            game.InitHorrors();
            // The daytime mill responds to engine noise. The unpowered
            // yard is still Watcher territory after dark.
            if(site==0||site==2)game.time=Contract.Dusk+1;
            worker=game.crew[0]=new Contract.Crew{p=District.Sites[site],name="Дозор"};
            worker.beam=site==4;
            int attempts=0;
            while(game.Danger(worker)==""&&attempts++<340)Tick(1);
            Check(game.Danger(worker).Contains(species),species+" habitat");
            byte[] data=Wire(game);
            Check(data.Length>21&&data.Length<=171,"bounded snapshot");
            var remote=new Contract(map,new CharacterController[Contract.Limit]);
            remote.InitHorrors();
            using var reader=new BinaryReader(new MemoryStream(data));
            remote.ReadHorrors(reader);
            Check(Wire(remote).SequenceEqual(data)&&remote.Danger(worker)==game.Danger(worker),species+" remote");
            remote.ShowHorrors(actors,worker.p,1);
            Check(actors.GetComponentsInChildren<MeshRenderer>().Length>=5,species+" rig");
            using var pos=new BinaryReader(new MemoryStream(data));
            pos.ReadByte();pos.ReadByte();
            worker.p=new V(pos.ReadSingle(),pos.ReadSingle(),pos.ReadSingle())-V.forward*2;
            if(site==2)worker.speed=1;
        }

        public string Execute()
        {
            Start(0,"Дозорный");Tick(57);
            Check(worker.hp==100,"gaze interrupts attack");
            worker.yaw=180;Tick(30);
            Check(worker.hp<100,"watcher hits when unobserved");
            Start(0,"Дозорный");worker.beam=true;Tick(80);
            Check(game.Danger(worker)==""&&worker.hp==100,"aimed lamp drives watcher off");
            Start(0,"Дозорный");
            Check(game.ShootHorror(worker,0),"axe hits watching creature");
            Tick(10);
            Check(worker.hp<100,"axe breaks gaze lock and provokes counterattack");
            Start(2,"Щелкун");worker.speed=0;Tick(60);
            Check(worker.hp==100,"standing quietly");
            worker.speed=1;Tick(28);
            Check(worker.hp<100,"repeated noise triggers charge");
            Check(game.Knocked(0)&&game.Struggle(0,V.forward*5)!=V.forward*5,"charge staggers and interrupts movement");
            Tick(30);Check(!game.Knocked(0),"worker gets to their feet");
            Start(1,"Топляк");Tick(60);
            Check(worker.hp<100&&worker.stamina<100,"hook drains stamina");
            Check(game.Dragged(0)&&game.Struggle(0,V.zero).sqrMagnitude>1,"hook pulls into deeper water");
            game.FlashHorrors(worker);
            Check(!game.Dragged(0),"flash breaks the hook immediately");
            Start(1,"Топляк");worker.p+=V.up*.45f;Tick(80);
            Check(worker.hp==100&&game.Danger(worker)=="","boardwalk escape");
            Start(4,"Моль");Tick(60);
            Check(worker.charge<100&&worker.hp<100,"moth drains a lit lamp");
            Check(game.Dimmed(0)&&!worker.Lamp,"lamp cut out");
            var remote=new Contract(map,new CharacterController[Contract.Limit]);
            using(var control=new BinaryReader(new MemoryStream(Wire(game))))remote.ReadHorrors(control);
            Check(remote.Dimmed(0)&&Wire(remote).SequenceEqual(Wire(game)),"remote outage");
            Tick(160);Check(!game.Dimmed(0),"lamp recovers");
            Start(4,"Моль");worker.beam=false;Tick(90);
            Check(worker.hp==100&&worker.charge==100&&game.Danger(worker)=="","moth loses light");
            Start(3,"Подражатель");
            Check(game.HorrorSound(0,out string clip,out _)&&clip=="lure","fake distress call");
            Tick(60);Check(worker.hp<100,"mimic ambush");
            Start(3,"Подражатель");worker.beam=true;worker.p-=V.forward*9;Tick(80);
            Check(worker.hp==100&&game.Danger(worker)=="","check silhouette with lamp");
            Start(2,"Щелкун");worker.speed=1;
            game.Lure(worker.p+V.forward*14,0);Tick(100);
            Check(worker.hp==100,"radio distracts charging animal");
            Start(0,"Дозорный");game.FlashHorrors(worker);
            Check(game.Danger(worker).Contains("оглушил"),"flash stun");
            worker.yaw=180;Tick(150);
            Check(worker.hp==100&&game.Danger(worker)=="","flash gives escape window");
            Start(0,"Дозорный");
            worker.tool=2;worker.pitch=-18;
            int cash=game.cash;
            var wall=actors.gameObject.AddComponent<BoxCollider>();
            wall.center=worker.p+V.up*1.6f+V.forward;
            wall.size=new V(5,4,.2f);Physics.SyncTransforms();
            Check(!game.ShootHorror(worker,0),"wall blocks gunfire");
            wall.enabled=false;Physics.SyncTransforms();
            Check(game.ShootHorror(worker,0)&&game.cash==cash,"first close shotgun hit");
            Check(game.ShootHorror(worker,0)&&game.cash>cash,"second hit, single bounty");
            Check(!game.ShootHorror(worker,0),"cannot farm a corpse");
            int count=actors.childCount;
            game.ShowHorrors(actors,worker.p,2);
            Check(count==5&&actors.childCount==count,"rig reuse across sessions");
            game.Remove(0);Tick(2);
            Check(game.Fallen(0,out _,out float fallTime,out _,out _)&&fallTime>.05f&&
                !game.ShootHorror(worker,0),"disconnect preserves collapse without a second bounty");
            Tick(Mathf.CeilToInt(Contract.FallDuration/.05f)+2);
            Check(Wire(game).Take(Contract.Limit).All(v=>v==0),"unowned slot clears after collapse");
            return $"PASS {checks} checks. Five habitats, creature rigs, snapshot roundtrips, counterplay, damage, cover and salvage.";
        }
    }
}
