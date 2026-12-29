// unity command script run --file AgentScripts/SiteTests.cs --entry SiteTests.Run
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class SiteTests
{
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the site suite in Edit Mode.");
        var original=SceneManager.GetActiveScene();
        var existing=new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            if(SceneManager.GetActiveScene()!=scene)SceneManager.SetActiveScene(scene);
            var root=new GameObject("Site tests").transform;
            if(root.gameObject.scene!=scene)SceneManager.MoveGameObjectToScene(root.gameObject,scene);
            return new Suite(root).Execute();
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
        readonly Contract game;
        readonly Contract.Crew worker;
        readonly CharacterController body;
        int checks,site;
        V anchor=>District.Sites[site];

        public Suite(Transform root){
            map=new ResinField(root);
            for(int i=0;i<6;i++){
                var siteRoot=new GameObject(District.Names[i]).transform;
                siteRoot.SetParent(root,false);
                siteRoot.position=District.Sites[i];
                Outposts.Build(i,siteRoot);
            }
            var player=new GameObject("Surveyor").transform;
            player.SetParent(root,false);
            body=player.gameObject.AddComponent<CharacterController>();body.enabled=false;
            body.radius=.35f;body.height=1.84f;body.center=V.up*.92f;body.stepOffset=.34f;
            body.skinWidth=.032f;body.minMoveDistance=0;
            var actors=new CharacterController[Contract.Limit];actors[0]=body;
            game=new Contract(map,actors);
            game.Add(0,"Смотритель");worker=game.crew[0];
            Physics.SyncTransforms();
        }

        void Check(bool success,string label){
            if(!success)throw new InvalidOperationException($"Site test {checks+1}, site {site}: {label} at {worker.p}.");
            checks++;
        }

        // Test the connected walking space with actual scene volumes. Water at the pier
        // is passable. The lower capsule is raised by the controller's step allowance.
        static bool Clear(V p)=>!Physics.CheckCapsule(p+V.up*.718f,p+V.up*1.49f,.351f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);

        void Routes(){
            body.enabled=false;
            worker.p=anchor;
            map.PhysicsNear(game.crew);
            Physics.SyncTransforms();
            const int n=139,m=n/2;
            var visited=new bool[n,n];var reached=new bool[n,n];
            var queue=new Queue<Vector2Int>();
            queue.Enqueue(new Vector2Int(m,1));
            while(queue.Count>0){
                Vector2Int p=queue.Dequeue();
                if(p.x<0||p.y<0||p.x>=n||p.y>=n||visited[p.x,p.y])continue;
                visited[p.x,p.y]=true;
                if(!Clear(anchor+new V((p.x-m)*.5f,0,(p.y-m)*.5f)))continue;
                reached[p.x,p.y]=true;
                queue.Enqueue(p+Vector2Int.up);queue.Enqueue(p+Vector2Int.down);
                queue.Enqueue(p+Vector2Int.left);queue.Enqueue(p+Vector2Int.right);
            }
            for(int i=0;i<5;i++){
                V a=i<2?Outposts.Approach(site,i):Outposts.Loot(site,i-2);
                if(i>=2&&map.nodes.Exists(d=>d.kind==3&&(d.p-anchor-a).sqrMagnitude<.01f)){
                    Check(!Clear(anchor+a),"ore should be solid");
                    a-=V.forward*1.52f;
                }
                Check(Clear(anchor+a),"obstruction at "+a);
                Check(reached[m+Mathf.RoundToInt(a.x*2),m+Mathf.RoundToInt(a.z*2)],"no ground route to "+a);
            }
        }

        void Walk(V point){
            body.enabled=false;
            worker.p=point+V.up*.096f;
            worker.fall=worker.cool=worker.speed=worker.pitch=worker.yaw=0;
            worker.strafe=worker.move=worker.progress=0;
            worker.task=-1;worker.holding=false;
            body.transform.position=worker.p;
            map.PhysicsNear(game.crew);
            body.enabled=true;
            Physics.SyncTransforms();
            // The wildlife suite exercises creatures, here each visit starts before their arrival.
            game.InitHorrors();
            game.InputFor(0,0,1,0,0,false,0,Op.None);
            game.Step(.04f);
            game.InputFor(0,0,0,0,0,false,0,Op.None);
            for(int i=0;i<4;i++)game.Step(.05f);
            Check(worker.p.z>point.z+.08f&&Mathf.Abs(worker.p.y-point.y)<.2f,"cannot walk from "+point);
        }

        void Hold(int work,int tool){
            game.InputFor(0,0,0,0,0,false,tool,Op.Use,true);
            Check(worker.task==work,"did not start task "+work);
            for(int j=0;j<90&&worker.task>=0;j++)game.Step(.05f);
            Check(worker.task<0&&worker.progress==0,"work did not finish");
            game.InputFor(0,0,0,0,0,false,tool,Op.None,false);
        }

        void CarryThroughPier(){
            // A full-width clear lane down the jetty and up to the east cottage.
            for(int j=0;j<=60;j++)
                for(int lane=-1;lane<=1;lane++)
                    Check(Clear(anchor+new V(1.15f*lane,.27f,-25+j*.5f)),"blocked pier lane "+lane+" / "+j);
            for(int leg=0;leg<2;leg++){
                var start=anchor+new V(leg==0?0:14,.27f,leg==0?-19:-2.2f);
                Walk(start);
                game.courier=0;
                game.InputFor(0,0,1,0,0,false,0,Op.None);
                for(int i=0;i<200&&worker.p.z<start.z+(leg==0?16:9);i++)game.Step(.04f);
                Check(game.courier==0&&worker.p.z>=start.z+(leg==0?16:9)&&
                    Mathf.Abs(worker.p.y-start.y)<.13f&&Mathf.Abs(worker.p.x-start.x)<.11f,"battery passage "+leg);
                game.courier=-1;
            }
        }

        void Station(int phase){
            Walk(anchor+Outposts.Approach(site,phase));
            Check(game.NearbyJob(worker)==site,"wrong panel");
            if(Contract.HasWorkshop(site)){
                int before=game.cash;
                SitePath.Run(game,site,phase,(op,n)=>game.InputFor(0,0,0,0,0,false,n,op),count=>{
                    for(int i=0;i<count;i++)game.Step(.05f);
                });
                Check(game.cash==before+200*phase&&game.NearbyJob(worker)<0,"one workshop bonus");
                Outposts.UpdateStation(site,phase+1);
                return;
            }
            int tool=Contract.JobTool(site,phase);
            int work=game.hits.Length+2*site+phase;
            if(tool>=0){
                game.InputFor(0,0,0,0,0,false,1,Op.Use,true);
                Check(worker.task==-1,"incorrect tool accepted");
                game.InputFor(0,0,0,0,0,false,tool,Op.Use,true);
                game.Step(.05f);
                Check(worker.progress>0,"hold never progressed");
                game.InputFor(0,0,0,0,0,false,tool,Op.None,false);
                game.Step(.05f);
                Check(worker.task==-1&&worker.progress==0&&game.stations[site]==phase,"release should interrupt work");
            }
            int cash=game.cash;
            Hold(work,Mathf.Max(0,tool));
            Check(game.stations[site]==phase+1&&game.cash==cash+200*phase,"step or bonus mismatch");
            Outposts.UpdateStation(site,phase+1);
            Check(game.NearbyJob(worker)==-1,"panel still active");
        }

        void Loot(int j){
            V point=anchor+Outposts.Loot(site,j);
            int node=map.nodes.FindIndex(n=>(n.p-point).sqrMagnitude<.01f);
            Check(node>=0,"missing resource "+j);
            Walk(point-V.forward*(map.nodes[node].kind==3?1.52f:.82f));
            int kind=map.nodes[node].kind,tool=ResinField.Tool[kind];
            Check(game.Find(worker)==node,"wrong resource selected");
            int previous=worker.haul;
            Hold(node,tool);
            Check(game.hits[node]==0&&worker.haul==previous+game.Price(kind),"harvest amount");
        }

        public string Execute(){
            for(site=0;site<6;site++){
                Routes();
                if(site==1)CarryThroughPier();
                Station(0);Station(1);
                Check(game.Completed==site+1,"completed count");
                for(int j=0;j<3;j++)Loot(j);
                Check(worker.cargo==3,"expected three deposits");
                Walk(Contract.Shed+V.right*1.73f);worker.yaw=-90;
                int total=game.GroundValue+worker.haul;
                game.Do(0,Op.Use);
                Check(worker.cargo==0&&game.GroundValue==total,"shelf mismatch");
                Check(!game.CanBoard,"no early extraction");
            }
            Check(game.GroundValue>0&&game.cash==1290,"separate stock and equipment fund");
            game.Do(0,Op.Deposit);
            Check(!game.CanBoard&&game.paid==0,"settlement requires the scale");
            return $"PASS {checks} checks. 6 connected sites, 12 panels, 18 deposits, hold interruption, bonuses and settlement.";
        }
    }
}
