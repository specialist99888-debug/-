// unity command script run --file AgentScripts/WorldTests.cs --entry WorldTests.Run
// Edit Mode. The outdoor routes are exercised with real terrain colliders and
// CharacterController movement. SiteTests covers buildings and panel access.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;
using Key=UnityEngine.Vector2Int;

public static class WorldTests
{
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the world suite in Edit Mode.");
        var original=SceneManager.GetActiveScene();
        var existing=new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            if(SceneManager.GetActiveScene()!=scene)SceneManager.SetActiveScene(scene);
            var root=new GameObject("District streaming tests");
            if(root.scene!=scene)SceneManager.MoveGameObjectToScene(root,scene);
            return new Suite(root.transform).Execute();
        } finally {
            // Evicted cells already release their own transient meshes. Discard
            // the rest without touching materials that predate this test scene.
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
        readonly Transform root;
        readonly ResinField map;
        readonly Contract game;
        readonly Contract.Crew worker;
        readonly CharacterController body;
        int checks,steps,seams;
        float steepest,walked;
        public Suite(Transform parent)
        {
            root=parent;
            map=new ResinField(root);
            body=new GameObject("Surveyor").AddComponent<CharacterController>();
            body.transform.SetParent(root,false);
            body.enabled=false;
            body.slopeLimit=56;body.radius=.35f;body.height=1.84f;body.center=V.up*.92f;
            body.stepOffset=.34f;body.skinWidth=.032f;body.minMoveDistance=0;
            var actors=new CharacterController[Contract.Limit];actors[0]=body;
            game=new Contract(map,actors);
            worker=game.crew[0]=new Contract.Crew{name="Surveyor"};
        }

        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException($"World test {checks+1}: {label}");
            checks++;
        }

        // A ray must hit the same triangle as the interpolation used by AI,
        // resource placement and the water tests, including negative cells.
        static bool Supported(V p)
        {
            var a=District.Ground(p);
            return Physics.Raycast(a+V.up*.64f,V.down,out var hit,1.3f)
                &&hit.collider is MeshCollider&&Mathf.Abs(hit.point.y-a.y)<.015f;
        }

        void Geography()
        {
            Check(District.Limit>=1200&&District.Tile%District.Grid==0,"world bounds or grid");
            Check(District.Sites.Length==6&&District.Lakes.Length==15,"district features");
            Check(map.nodes.Count>2400&&game.hits.Length==map.nodes.Count,"resource index");
            for(int i=0;i<ResinField.Names.Length;i++)
                Check(map.nodes.Exists(d=>d.kind==i&&Contract.Flat(d.p)>700),"outer resource type "+i);
            // Exercise the new basin broadphase against the original ordered
            // search, both sides of 48 m seams and far above the waterline.
            var random=new System.Random(2712);
            var tolerances=new[]{-.03f,0f,.11f,.12f,.15f,.24f,.6f,2.1f};
            for(int sample=0;sample<16384;sample++){
                float gap=sample%2==0?0f:-.0001f;
                float x=(sample%3==0?random.Next(-30,31)*48+gap:(float)random.NextDouble()*2900-1450);
                float z=(sample%5==0?random.Next(-30,31)*48+gap:(float)random.NextDouble()*2900-1450);
                V p=new V(x,120,z);float limit=tolerances[sample%tolerances.Length];
                int expected=-1;
                if(!(Mathf.Abs(x-656)<46&&z< -270))
                    for(int i=0;i<District.Lakes.Length;i++)
                        if(District.Lakes[i].Radius(x,z)<1+limit){expected=i;break;}
                Check(District.Pool(p,limit)==expected,"basin index changed");
            }
            int bogs=0;
            for(int i=0;i<District.Lakes.Length;i++){
                var l=District.Lakes[i];
                V floor=District.Ground(l.origin);
                Check(District.Pool(floor)==i&&District.Marsh(floor)==l.bog,"basin id "+i);
                Check(District.Depth(floor)>.08f&&District.Wet(floor),"dry basin "+i);
                Check(!District.Wet(l.origin+V.up)&&District.Depth(l.origin+V.up)==0,"submerged air "+i);
                if(l.bog)bogs++;
                worker.p=floor;map.PhysicsNear(game.crew);
                Check(Supported(floor),"missing water bed "+i);
            }
            Check(bogs==6&&!District.Wet(District.Sites[5])&&!District.Wet(V.zero),"dry land");
        }

        void Multiplayer()
        {
            var party=new Contract.Crew[Contract.Limit];
            for(int i=0;i<party.Length;i++)party[i]=new Contract.Crew{p=District.Sites[i]};
            map.PhysicsNear(party);
            Check(map.CollisionTiles==9*party.Length&&map.VisualTiles==0,"six independent collision windows");
            foreach(var surface in root.GetComponentsInChildren<MeshCollider>()){
                if(!map.IsTerrain(surface))continue;
                int side=District.Tile/District.Grid+1;
                Check(surface.sharedMesh.vertexCount==side*side,"terrain must share grid corners");
                foreach(var v in surface.sharedMesh.vertices)
                    Check(Mathf.Abs(v.y-District.Height(v.x,v.z))<.00001f,"heightfield mismatch");
            }
            foreach(var p in party)Check(Supported(p.p),"no physical floor at "+p.p);
            foreach(var p in party)p.p=V.zero;
            map.PhysicsNear(party);
            Check(map.CollisionTiles==9&&Supported(V.zero),"coincident players must share cells");
            foreach(var p in District.Sites)Check(!Supported(p),"stale remote collider at "+p);
            party[1].p=V.left*.1f;
            map.PhysicsNear(party);
            Check(map.CollisionTiles==12&&Supported(party[1].p),"adjacent players on negative seam");
            party[1]=null;
            map.PhysicsNear(party);
            Check(map.CollisionTiles==9,"disconnected actor retained adjacent cells");
            map.PhysicsNear(new Contract.Crew[Contract.Limit]);
            Check(map.CollisionTiles==0&&!Supported(V.zero),"empty party retained terrain");
        }

        void Place(V p)
        {
            body.enabled=false;
            worker.p=District.Ground(p)+V.up*.04f;
            worker.fall=-2;
            game.InitHorrors();game.time=0;
            map.PhysicsNear(game.crew);
            body.transform.position=worker.p;
            body.enabled=true;
            Physics.SyncTransforms();
        }

        float Sprint(V p)
        {
            Place(p);
            game.InputFor(0,0,1,0,0,true,0,Contract.ActionId.None);
            game.Step(.05f);
            return worker.p.z-p.z;
        }

        void Wading()
        {
            float dry=Sprint(V.zero),deep=Sprint(District.Lakes[1].origin);
            var marsh=Array.Find(District.Lakes,b=>b.bog);
            body.enabled=false;
            worker.p=marsh.origin;
            map.PhysicsNear(game.crew);
            // Find clear footing so the slowdown measured here comes from the
            // bog rather than an unlucky tree across the capsule's path.
            for(int i=0;i<16;i++){
                V p=District.Ground(marsh.origin+new V(i%4*2,0,i/4*2));
                if(Physics.CheckCapsule(p+V.up*.8f,p+V.up*1.6f,.63f))continue;
                float mud=Sprint(p);
                Check(dry>.4f&&deep>.1f&&deep<dry*.4f&&mud>.1f&&mud<dry*.4f,"water movement");
                return;
            }
            throw new InvalidOperationException("No walkable ground in marsh.");
        }

        // Recover the road network from authored segments, not a second list
        // of coordinates. Quantization joins endpoints after sine offsets.
        static Key KeyAt(Vector2 p)=>Key.RoundToInt(p*100);
        static Key KeyAt(V p)=>KeyAt(new Vector2(p.x,p.z));
        static V Point(Key k)=>new V(k.x*.01f,0,k.y*.01f);
        Dictionary<Key,Key> Routes()
        {
            var links=new Dictionary<Key,List<Key>>();
            void Join(Key a,Key b){
                if(!links.TryGetValue(a,out var list))links[a]=list=new List<Key>();
                list.Add(b);
            }
            foreach(var span in District.Roads){
                var a=KeyAt(span.a);var b=KeyAt(span.b);
                Join(a,b);Join(b,a);
            }
            var prev=new Dictionary<Key,Key>{{Key.zero,Key.zero}};
            var queue=new Queue<Key>();queue.Enqueue(Key.zero);
            while(queue.Count>0){
                var a=queue.Dequeue();
                foreach(var b in links[a])if(!prev.ContainsKey(b)){
                    prev[b]=a;queue.Enqueue(b);
                }
            }
            Check(prev.Count==links.Count,"isolated road network");
            return prev;
        }

        static float Grade(V p)
        {
            float x=p.x/District.Grid,z=p.z/District.Grid;
            int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(z);
            float a=District.Level(i,j),b=District.Level(i+1,j+1);
            float c=x-i>z-j?District.Level(i+1,j):District.Level(i,j+1);
            return Mathf.Atan(new Vector2(a-c,b-c).magnitude/District.Grid)*Mathf.Rad2Deg;
        }

        void Walk()
        {
            var prev=Routes();
            for(int i=0;i<District.Sites.Length;i++){
                V end=District.Sites[i];
                var node=KeyAt(end);
                Check(prev.ContainsKey(node)&&District.Site(end)==i,"unreachable site "+i);
                var route=new Stack<V>();
                for(;node!=Key.zero;node=prev[node])route.Push(Point(node));
                Place(V.zero);
                while(route.Count>0){
                    V to=route.Pop();
                    int budget=150;
                    while(Contract.Flat(to-worker.p)>.24f){
                        V start=worker.p;
                        if(--budget<=0)throw new InvalidOperationException($"Stuck on route {i} at {start} toward {to}");
                        V dir=to-start;
                        float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                        game.InputFor(0,0,1,yaw,0,false,0,Contract.ActionId.None);
                        // Isolate mobility from random encounters. The host still
                        // handles streaming, gravity, velocity and water on every tick.
                        if(++steps%120==0)game.InitHorrors();
                        game.Step(.05f);
                        V p=worker.p;
                        walked+=Contract.Flat(p-start);
                        steepest=Mathf.Max(steepest,Grade(p));
                        if(p.y<District.Height(p.x,p.z)-.2f)
                            throw new InvalidOperationException($"Fell through terrain on route {i} at {p}");
                        if(District.Cell(p)!=District.Cell(start))seams++;
                    }
                }
                Check((worker.p-end).magnitude<.4f&&game.time<Contract.Dusk,"arrival "+i+" at "+worker.p);
                Check(map.CollisionTiles==9&&map.VisualTiles==0,"solo physics budget on route "+i);
            }
            Check(steepest<=body.slopeLimit&&seams>60,"route grade or cell crossings");
            body.enabled=false;
        }

        void Views()
        {
            var home=map.nodes[0];
            map.Render(V.zero,game.hits,.016f);
            Check(map.VisualTiles>=9&&home.art&&home.art.gameObject.activeSelf,"initial local view");
            var old=home.art.GetComponent<MeshFilter>().sharedMesh;
            game.hits[0]=0;
            map.Render(V.zero,game.hits,.016f);
            Check(!home.art.gameObject.activeSelf,"collected marker");
            V village=District.Sites[1]+Outposts.Loot(1,0);
            var remote=map.nodes.Find(d=>(d.p-village).sqrMagnitude<.01f);
            Check(remote!=null&&!remote.art,"inactive village deposit");
            for(int i=0;i<75;i++)map.Render(village,game.hits,.016f);
            Check(!home.art&&!old&&remote.art&&remote.art.gameObject.activeSelf,"evict and reload after fast travel");
            Check(Supported(District.Sites[5])&&!Supported(village),"rendering changed host collision windows");
            int tiles=0,vertices=0;
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
                if(f.name=="Сосняк")tiles++;
                vertices+=f.sharedMesh.vertexCount;
            }
            Check(tiles==map.VisualTiles&&tiles==69,"stable view budget "+tiles);
            var villageMesh=remote.art.GetComponent<MeshFilter>().sharedMesh;
            map.Render(home.p,game.hits,.016f);
            Check(!remote.art&&!villageMesh&&home.art&&!home.art.gameObject.activeSelf,"harvest state lost on return");
            game.hits[0]=1;
            map.Render(home.p,game.hits,.016f);
            Check(home.art.gameObject.activeSelf,"marker did not respawn");
            vertexCount=vertices;
        }

        int vertexCount;
        public string Execute()
        {
            Geography();
            Multiplayer();
            Wading();
            Walk();
            Views();
            return $"PASS {checks} checks. {map.nodes.Count} deposits, 9 lakes, 6 marshes, 6 remote workers. "+
                $"Walked {walked:F0} m to 6 sites, {steps} ticks, {seams} seams, max grade {steepest:F1} degrees. "+
                $"Village view 69 tiles, {vertexCount} vertices, eviction and harvest persistence.";
        }
    }
}
