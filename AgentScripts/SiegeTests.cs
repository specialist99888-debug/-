// Edit Mode. Exercise the host simulation with the same camp solids as the player.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;
using Op = Contract.ActionId;

public static class SiegeTests
{
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the siege tests in Edit Mode.");
        var original=SceneManager.GetActiveScene();
        var existing=new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            if(SceneManager.GetActiveScene()!=scene)SceneManager.SetActiveScene(scene);
            var root=new GameObject("Siege tests");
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
        const float Step=.05f;
        readonly ResinField map;
        readonly CharacterController[] bodies=new CharacterController[Contract.Limit];
        readonly BoxCollider tower;
        readonly BoxCollider[] gates=new BoxCollider[4];
        Contract game;
        Contract.Crew worker=>game.crew[0];
        int checks;

        public Suite(Transform root)
        {
            map=new ResinField(root);
            Structures.Camp(root);
            tower=root.Find("Наблюдательная вышка").GetComponent<BoxCollider>();
            // Shift creates this collider on the visible gate. The host can run
            // in Edit Mode without Shift as long as it follows the same state.
            for(int i=0;i<4;i++){
                var door=new GameObject(Contract.Sides[i]).transform;
                door.SetParent(root,false);door.position=Contract.Gate(i);
                door.rotation=Quaternion.Euler(0,90*i,0);
                var gate=gates[i]=door.gameObject.AddComponent<BoxCollider>();
                gate.center=V.up*1.23f;gate.size=new V(8,2.46f,.34f);gate.enabled=false;
            }
            var actor=new GameObject("Worker").transform;
            actor.SetParent(root,false);
            var body=bodies[0]=actor.gameObject.AddComponent<CharacterController>();
            body.enabled=false;body.height=1.84f;body.center=V.up*.92f;
            body.radius=.35f;body.minMoveDistance=0;body.skinWidth=.032f;
        }
        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException($"Siege test {checks+1} failed: {label}. "+
                $"Bear {game.bear}, worker {worker.p}, assault {game.assault}, gates {game.gates[0]}, time {game.time:F2}");
            checks++;
        }
        void Tick()
        {
            for(int i=0;i<4;i++){
                bool solid=game.gates[i]!=0&&!game.open[i];
                if(gates[i].enabled!=solid){gates[i].enabled=solid;Physics.SyncTransforms();}
            }
            game.Step(Step);
        }
        void WaitFor(Func<bool> done,float seconds,string label)
        {
            int budget=Mathf.CeilToInt(seconds/Step);
            while(!done()&&budget-->0)Tick();
            Check(done(),label);
        }
        void Place(V position){
            bodies[0].enabled=false;
            bodies[0].transform.position=worker.p=position+V.up*.12f;
            bodies[0].enabled=true;worker.fall=0;
            Physics.SyncTransforms();
        }
        void Start(V spawn,bool centre=false)
        {
            game=new Contract(map,bodies);
            game.Add(0,"Дозор");
            if(centre)Place(V.zero);
            Physics.SyncTransforms();
            game.time=Contract.Dusk-.01f;
            Tick(); // Enter via the real sunset transition, then isolate the approach.
            game.time=Contract.Dusk+2.2f;
            game.bear=District.Ground(spawn);game.rest=game.stalk=0;
            game.face=(worker.p-spawn).normalized;game.face.y=0;game.face.Normalize();
        }
        Contract Mirror()
        {
            var remote=new Contract(map,new CharacterController[Contract.Limit]);
            using var reader=new BinaryReader(new MemoryStream(game.Snapshot()));
            reader.ReadByte();remote.ReadSnapshot(reader);
            return remote;
        }

        void GateAndTrap()
        {
            Start(V.forward*30);
            WaitFor(()=>game.assault==4,1,"commits to unguarded diesel");
            game.Do(0,Op.GateN);
            WaitFor(()=>game.gates[0]==2,6,"redirects to a gate built during approach");
            Check(!game.broken,"new defenses protect the motor");
            Start(V.forward*19);
            game.Do(0,Op.GateN);game.Do(0,Op.SnareN);
            Check(game.gates[0]==3&&game.traps[0]&&game.boards==1&&game.steel==1,"reinforced gate and snare");
            WaitFor(()=>game.bear.z<17.79f,1.3f,"reaches north lane");
            Check(game.stun==0&&game.traps[0],"wire requires contact");
            WaitFor(()=>game.stun>0,2,"snare intercepts before impact");
            Check(Mathf.Abs(game.bear.z-Contract.TripWire(0).z)<1.9f,"paw on wire");
            Check(!game.traps[0]&&game.gates[0]==3&&game.breach==0&&game.ward>0,"snare is single use");
            WaitFor(()=>game.breach>0,10,"bear returns after the flash");
            Check(game.assault==0&&game.gates[0]==3&&game.breach>1.5f,"gate wind-up is visible before damage");
            var remote=Mirror();
            Check(remote.breach==game.breach&&remote.gates[0]==3&&!remote.traps[0],"remote gate and timer");
            WaitFor(()=>game.gates[0]<3,3,"first strike");
            Check(game.gates[0]==2&&!game.ruin[0]&&!game.broken&&worker.hp==100,"first strike only takes one layer");
            WaitFor(()=>game.gates[0]==0,26,"sustained siege tears down three layers");
            Check(game.ruin[0]&&!game.broken,"rubble appears before the generator is reached");
            game.boards=2;
            game.Do(0,Op.GateN);
            Check(game.gates[0]==3&&!game.ruin[0]&&game.boards==0,"rebuild after a breach");
        }

        void Cover()
        {
            Start(V.forward*13.4f);
            Place(V.forward*9);
            game.Do(0,Op.GateN);
            Tick();
            Check(game.windup==0&&game.breach>0,"closed gate intercepts a close melee attack");
            WaitFor(()=>game.gates[0]==2,3,"the gate takes the blow");
            Check(worker.hp==100,"worker behind a closed gate is safe");

            Start(V.forward*13.4f);
            Place(V.forward*9);
            Tick();
            Check(game.windup>0,"unprotected worker provokes a melee attack");
            game.Do(0,Op.GateN);
            WaitFor(()=>game.windup==0,2,"new barricade blocks a committed attack");
            Check(worker.hp==100&&game.gates[0]==3,"no damage through recently built gate");
        }

        void StandaloneSnare()
        {
            Start(V.forward*23);
            game.Do(0,Op.SnareN);
            Tick();
            Check(game.assault==0&&game.gates[0]==0&&game.traps[0],"standalone wire keeps the approaching bear on its lane");
            WaitFor(()=>game.stun>0,3,"standalone wire fires");
            Check(!game.traps[0]&&game.gates[0]==0&&!game.ruin[0],"no phantom gate or rubble");

            Start(V.forward*22,true);
            game.broken=true;
            game.Lure(game.bear,0);
            WaitFor(()=>game.rushing,10,"bear lines up for a charge at the unguarded gate");
            game.Do(0,Op.SnareN);
            WaitFor(()=>game.stun>0,2,"wire interrupts a committed charge");
            Check(!game.rushing&&!game.traps[0]&&worker.hp==100&&game.bear.z>11.74f,"charge stops outside");
        }

        void DawnExit()
        {
            for(int closed=0;closed<2;closed++){
                Start(V.forward*5);
                game.boards=8;
                game.Do(0,Op.GateN);game.Do(0,Op.GateW);game.Do(0,Op.GateE);
                if(closed==1)game.Do(0,Op.GateS);
                game.time=Contract.Length-.01f;
                float highest=0;
                for(int i=0;i<50;i++){
                    Tick();
                    highest=Mathf.Max(highest,game.bear.y);
                }
                Check(game.BearVisible&&!game.hunting&&worker.hp==100,"no attacks on the way out");
                if(closed==0)Check(game.bear.z< -16&&highest<.1f,"uses the only free opening");
                else Check(game.bear.z>16&&highest>2.46f,"clears a sealed perimeter before despawning");
                Check(game.gates[0]==3&&!game.open[0]&&!game.ruin[0],"dawn leaves barricades intact");
            }
        }

        void Blackout()
        {
            Start(V.forward*9);
            WaitFor(()=>game.assault==4&&game.breach>0,3,"unprotected diesel is targeted");
            WaitFor(()=>game.broken,3,"diesel wrecked");
            Check(game.fuel>0&&!game.powered&&!Mirror().powered,"full tank does not power a broken generator");
            int parts=game.steel;
            game.Do(0,Op.Repair);
            Check(game.powered&&!game.broken&&game.steel==parts-1,"repair restores power");

            Start(V.forward*9);
            game.Do(0,Op.Battery);
            WaitFor(()=>game.broken&&game.backup>0,5,"spare battery switches on");
            Check(game.powered&&!game.cell&&game.backup<=65,"fallback consumes exactly one battery");
        }

        void Tower()
        {
            Start(new V(14,0,14),true);
            game.broken=true;
            Check(tower.Raycast(new Ray(game.bear+V.up*3,game.face),out _,25),"direct line crosses the lookout");
            bool crossed=false;
            float offset=0;
            for(int i=0;i<500&&worker.hp==100;i++){
                Tick();
                crossed|=tower.bounds.Contains(game.bear+V.up*3);
                offset=Mathf.Max(offset,Mathf.Abs(game.bear.x-game.bear.z));
            }
            Check(!crossed&&offset>3,"routed around the actual tower collider");
            Check(worker.hp<100,"does not stay pinned against the lookout or fence");
        }

        void RushAndDawn()
        {
            Start(V.forward*16);
            game.broken=true;
            game.Lure(game.bear,0);
            for(int i=0;i<145;i++)Tick();
            Check(!game.rushing&&worker.hp==100&&Mathf.Abs(game.bear.z-16)<.1f,"radio holds its attention");
            WaitFor(()=>game.rushing,2,"crouch before a charge");
            V start=game.bear;
            for(int i=0;i<10;i++)Tick();
            Check(Mirror().rushing&&game.bear==start,"telegraph gives time to dodge");
            WaitFor(()=>game.bearPace>.9f,1,"break into a gallop");
            WaitFor(()=>worker.hp<100,2,"a stationary worker takes the charge");
            Check(worker.hp==64&&!game.rushing,"one hit per rush");

            game.time=Contract.Length-.01f;
            Tick();
            Check(!game.hunting&&game.BearVisible&&game.departure>11&&Mirror().BearVisible,"dawn ends damage before despawn");
            V previous=game.bear;
            float health=worker.hp;
            for(int i=0;i<55;i++)Tick();
            Check(Contract.Flat(game.bear-previous)>12&&game.BearVisible&&worker.hp==health,"walks away unharmed");
            WaitFor(()=>!game.BearVisible,11,"disappears naturally after leaving");
            Check(!Mirror().BearVisible&&game.departure==0,"remote despawn at dawn");
        }

        void BaitUntilReady(float range){
            Start(V.forward*range,true);game.broken=true;
            game.Lure(game.bear,0);
            for(int j=0;j<125;j++)Tick();
            game.Lure(game.bear,0);
            WaitFor(()=>game.ChargingUp,9,"a special follows the lure");
        }
        void Stamp(bool jump,bool cover){
            BaitUntilReady(10);
            Check(game.threat==Contract.Threat.Stamp&&Mirror().brace>1.5f&&worker.hp==100,"warning before impact");
            WaitFor(()=>game.waveRadius>0,1.9f,"touchdown");
            var remote=Mirror();
            Check(remote.waveOrigin==game.waveOrigin&&remote.waveRadius==game.waveRadius,"same front on a guest");
            BoxCollider screen=null;
            if(cover){
                screen=tower.gameObject.AddComponent<BoxCollider>();
                screen.center=tower.transform.InverseTransformPoint(new V(0,2,4.5f));
                screen.size=V.one*3.3f;Physics.SyncTransforms();
            }
            WaitFor(()=>game.waveRadius>5,1,"wave reaches half way");
            if(jump)game.Do(0,Op.Jump);
            for(int j=0;j<7;j++)Tick();
            Check((worker.hp==100)==(jump||cover),"jump and cover avoid the wave");
            Check((worker.hp==81)==(!jump&&!cover)&&game.Knocked(0)==(!jump&&!cover),"ground impact");
            if(screen)UnityEngine.Object.DestroyImmediate(screen);
            WaitFor(()=>game.waveRadius==0,1,"wave ends");
            Check(worker.hp==(jump||cover?100:81),"no second impact");
        }
        void BlackRoar(bool flash){
            BaitUntilReady(16);
            Check(game.threat==Contract.Threat.Howl&&Mirror().threat==Contract.Threat.Howl,"howl pattern");
            if(flash){
                game.ward=7;worker.pitch=-11;
                game.Do(0,Op.Flash);
                Check(!game.ChargingUp&&game.stun>0,"mouth vulnerable through armour");
                for(int j=0;j<50;j++)Tick();
                Check(!game.Dimmed(0)&&worker.charge==100,"countered howl cannot affect lamp");
            }else{
                worker.beam=true;
                WaitFor(()=>game.Dimmed(0),3,"blackout");
                Check(!worker.beam&&worker.charge<86&&worker.hp==100&&Mirror().Dimmed(0),"only breaks light");
                WaitFor(()=>!game.Dimmed(0),4,"lamp returns");
            }
        }
        void DayHunt(){
            game=new Contract(map,bodies);game.Add(0,"Сосна");Place(V.zero);
            worker.tar=3;
            game.time=28;
            for(int j=0;j<10;j++)game.Attract(worker.p,0);
            for(int j=0;j<300;j++)Tick();
            Check(!game.Warning&&!game.hunting,"opening grace");
            game.time=66;
            WaitFor(()=>game.Warning,2,"scent and noise call a day visit");
            Check(!game.hunting&&Mirror().warning>7,"ample warning");
            WaitFor(()=>game.TrailHunt,9,"day attack");
            Check(!game.night&&game.hunting&&Mirror().hunting&&game.Price(3)==145,"no night multiplier");
            Check(Contract.Flat(game.bear-worker.p)>=38&&game.bossHP==4800,"outside the party");
            game.bear=V.forward*8;game.face=V.back;worker.pitch=-24;
            worker.tool=3;worker.longGun=true;worker.mag=5;worker.rounds=15;
            game.Do(0,Op.Flash);
            Check(game.stun>0,"day exposure");
            worker.scoped=true;
            game.Do(0,Op.Attack);
            float wound=game.bossHP;
            Check(wound<=4710,"one accurate shot repels");
            WaitFor(()=>!game.hunting,6,"repelled day attack");
            Check(game.departure>10&&Mirror().departure>10,"leaves on foot");
            WaitFor(()=>!game.BearVisible,13,"out of sight");
            game.time=Contract.Dusk-.01f;Tick();
            Check(game.hunting&&!game.TrailHunt&&game.bossHP==wound,"damage carries into night");
        }

        public string Execute()
        {
            GateAndTrap();Cover();StandaloneSnare();Blackout();Tower();RushAndDawn();DawnExit();
            Stamp(false,false);Stamp(true,false);Stamp(false,true);BlackRoar(false);BlackRoar(true);DayHunt();
            return $"PASS {checks} checks. Gate, snare, diesel, backup, lookout, lure, rush, stamp, leap, howl, daytime tracking, retreat and replication.";
        }
    }
}
