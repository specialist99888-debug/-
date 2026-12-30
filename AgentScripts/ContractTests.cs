// unity command script run --file AgentScripts/ContractTests.cs --entry ContractTests.Run
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Op = Contract.ActionId;
using Result = Contract.Result;
using V = UnityEngine.Vector3;

public static class ContractTests
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the contract suite in Edit Mode.");

        var original = SceneManager.GetActiveScene();
        var existing = new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            if (SceneManager.GetActiveScene()!=scene) SceneManager.SetActiveScene(scene);
            var root = new GameObject("Contract smoke tests");
            if(root.scene!=scene) SceneManager.MoveGameObjectToScene(root,scene);
            var field = new ResinField(root.transform);
            // The eastern gallery has a real cut in the terrain. Use its
            // walkable steel deck and gates in the authority tests too.
            var pit=new GameObject("Mine").transform;
            pit.SetParent(root.transform,false);pit.position=District.Sites[2];
            Outposts.Build(2,pit);
            var wharf=new GameObject("Wharf").transform;
            wharf.SetParent(root.transform,false);wharf.position=District.Sites[1];
            Outposts.Build(1,wharf);
            var bodies = new CharacterController[Contract.Limit];
            for (int i = 0; i < bodies.Length; i++)
            {
                var go = new GameObject("Controller " + i);
                go.transform.SetParent(root.transform, false);
                var body = bodies[i] = go.AddComponent<CharacterController>();
                body.enabled = false;
                body.height = 1.84f;
                body.center = V.up * .92f;
                body.radius = .35f;
                body.slopeLimit = 56;
                body.stepOffset = .34f;
                body.skinWidth = .032f;
                body.minMoveDistance = 0;
            }
            Physics.SyncTransforms();
            return new Suite(field, bodies).Execute();
        }
        finally
        {
            // Closing a scene does not release its generated Mesh and Material objects.
            var transient = new HashSet<UnityEngine.Object>();
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                        if (mf.sharedMesh && !EditorUtility.IsPersistent(mf.sharedMesh))
                            transient.Add(mf.sharedMesh);
                    foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true))
                        if (mc.sharedMesh && !EditorUtility.IsPersistent(mc.sharedMesh))
                            transient.Add(mc.sharedMesh);
                    foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mat = renderer.sharedMaterial;
                        if (mat && !existing.Contains(mat) && !EditorUtility.IsPersistent(mat)) transient.Add(mat);
                    }
                }
            }
            finally
            {
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene, true);
                foreach (var item in transient) if (item) UnityEngine.Object.DestroyImmediate(item);
                Physics.SyncTransforms();
            }
        }
    }

    sealed class Suite
    {
        readonly ResinField field;
        readonly CharacterController[] bodies;
        Contract game;
        Contract.Crew player => game.crew[0];
        int checks;

        public Suite(ResinField field, CharacterController[] bodies)
        {
            this.field = field;
            this.bodies = bodies;
        }

        public string Execute()
        {
            Lockers();
            Harvest();
            Supply();
            Crew();
            Equipment();
            Reports();
            Combat();
            Stations();
            Wipe();
            Settlement();
            RollingQuotas();
            return $"PASS {checks} checks, {field.nodes.Count} deposits. Solo, six crew, harvest, power, " +
                "supplies, rescue, contest, armour, flash, guns and reloads, all six jobs, defeat and evacuation.";
        }

        void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException($"Contract test {checks+1} failed: {description}");
            checks++;
        }

        void Start(int count = 1)
        {
            foreach (var body in bodies) body.enabled = false;
            game = new Contract(field, bodies);
            for (int i = 0; i < count; i++) game.Add(i, "Worker " + i);
            Physics.SyncTransforms();
        }

        void Place(V position, int id=0)
        {
            var p=game.crew[id];
            bodies[id].enabled = false;
            p.p = position + V.up * .1f;
            p.fall = p.pitch = p.yaw = 0;
            bodies[id].transform.position = p.p;
            bodies[id].enabled = true;
            field.PhysicsNear(game.crew);
            Physics.SyncTransforms();
        }

        void Act(Op op) => game.Do(0, op);
        void At(int slot) => Place(field.nodes[slot].p - V.forward * 1.45f);
        void Input(int tool,Op op=Op.None,bool held=false,bool aim=false,float walk=0)
            =>game.InputFor(0,0,walk,0,0,false,tool,op,held,aim);
        void Tick(int frames)
        {
            for(int i=0;i<frames;i++)game.Step(.05f);
        }
        static bool Close(float a,float b)=>Mathf.Abs(a-b)<.01f;

        // Cross real transitions with a small physics tick instead of simulating whole days.
        void Dusk()
        {
            game.time = Contract.Dusk - .01f;
            game.Step(.02f);
            Check(game.night && game.hunting && (game.day!=1||game.bossHP==game.bossMax), "night encounter");
        }
        void Dawn()
        {
            game.time = Contract.Length - .01f;
            game.Step(.02f);
            Check(!game.night && game.time == 0, "day transition");
        }

        // Invoke the same authority input path used for keyboard and network commands.
        void HoldResource(int slot,int tool)
        {
            int k=field.nodes[slot].kind;
            int value=game.Price(k), haul=player.haul, cargo=player.cargo, count=player.load[k];
            At(slot);
            Check(game.Find(player)==slot&&game.hits[slot]==1,"resource selection "+k);
            Check(game.WorkTool(slot)==tool&&game.Duration(slot)>=1.2f,"tool / timing "+k);
            Input(tool==0?4:0,Op.Use,true);
            Check(player.task<0&&game.hits[slot]==1,"wrong tool rejected "+k);
            Input(tool,Op.Use,true);
            Tick(10);
            Check(player.task==slot&&Close(player.progress,.5f)&&game.hits[slot]==1,"hold in progress "+k);
            Input(tool);
            Tick(1);
            Check(player.task<0&&player.progress==0&&player.haul==haul,"release cancels work "+k);
            Input(tool,k==0?Op.Attack:Op.Use,true);
            Tick(5);
            Input(tool,held:true,walk:-1);
            Tick(1);
            Check(player.task<0&&game.hits[slot]==1,"movement cancels work "+k);
            Input(tool);
            At(slot);
            Input(tool,Op.Use,true);
            Tick(5);
            Input(tool==0?4:0,held:true);
            Check(player.task<0&&game.hits[slot]==1,"tool change cancels work "+k);
            Input(tool,Op.Use,true);
            Tick(10);
            Input(tool,Op.Use,true);
            Check(Close(player.progress,.5f),"repeated input preserves progress "+k);
            Tick(44);
            Input(tool);
            Check(player.task<0&&game.hits[slot]==0&&player.haul==haul+value&&
                player.cargo==cargo+1&&player.load[k]==count+1,"single award "+k);
        }

        void Lockers(){
            Start();
            for(int i=0;i<District.Camps.Length;i++){
                var spot=District.Camps[i];
                Check(District.Road(spot)>6&&District.Pool(spot)<0&&Close(District.Height(spot.x,spot.z),spot.y),"dry locker "+i);
                game.InitHorrors();
                Place(spot-V.forward*1.65f);
                Check(game.Locker(player)==i,"locker approach "+i);
                Input(0,Op.Use,true);
                Check(player.task<0,"sealed without wrench");
                player.hp=34;player.charge=18;int before=player.flashes;
                Input(5,Op.Use,true);
                Check(player.task==game.FirstLocker+i,"locker task");
                Tick(60);
                Check(game.EmergencyOpen(i)&&!game.Opened(i)&&game.meds==0,"visible supplies "+i);
                Input(0,Op.Use,true);
                Tick(15);
                Check(game.Opened(i)&&player.hp==34&&game.meds==1&&Close(player.charge,60)&&player.flashes==Math.Min(before+1,6),"emergency supplies "+i);
                game.Do(0,Op.Bandage);
                Check(player.hp==34&&player.Dressing&&game.FreeDressings==0,"bandage reserved "+i);
                Tick(31);
                Check(player.hp==34&&player.Dressing&&game.meds==1,"no instant heal "+i);
                Tick(10);
                Check(player.hp==76&&game.meds==0,"bandage used "+i);
                Input(5,Op.Use,true);
                Check(player.task<0&&game.Locker(player)==-1,"locker only once");
            }
            var client=new Contract(field,bodies);
            using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(game.Snapshot()))){
                reader.ReadByte();client.ReadSnapshot(reader);
            }
            Check(client.looted==ushort.MaxValue,"all sixteen shared lockers transmitted");
        }

        void Harvest()
        {
            Start();
            Check(game.target==1900&&game.cash==90&&player.Capacity==7,"solo contract");
            int[] first=new int[5];
            for(int i=0;i<5;i++){
                first[i]=field.nodes.FindIndex(n=>n.kind==i);
                Check(first[i]>=0,"missing resource "+i);
            }
            HoldResource(first[0],0);
            Check(player.timber==1&&player.haul==30,"timber");
            Place(Contract.Engine);
            game.fuel=0;
            Act(Op.Use);
            Check(game.fuel==58&&player.cargo==0&&player.timber==0&&player.load[0]==0&&player.haul==0,"timber fuel");
            HoldResource(first[1],4);
            Check(player.tar==1&&player.haul==65,"day resin");
            At(first[2]);
            player.cargo=player.Capacity;
            Input(5,Op.Use,true);
            Check(player.task<0&&game.hits[first[2]]==1,"full pack leaves deposit untouched");
            player.cargo=1;
            HoldResource(first[2],5);
            HoldResource(first[4],7);
            Check(player.haul==270&&player.cargo==3&&player.tar==1,"parts and sample");
            game.InitHorrors();
            Dusk();
            Check(game.Price(0)==30&&game.Price(1)==130&&game.Price(2)==90&&
                  game.Price(3)==290&&game.Price(4)==115&&game.fuel<58,"night prices and consumption");
            HoldResource(first[3],6);
            Check(player.haul==560&&player.tar==2,"previous haul keeps its price");
            Place(Contract.Shed+V.right*1.72f);player.yaw=-90;
            Act(Op.Sell);
            Check(game.ConfirmSale(0)&&game.cash==90&&player.haul==560,"confirm before forfeiting quota");
            Act(Op.Sell);Act(Op.Sell);
            Check(game.cash==482&&game.soldValue==560&&game.GroundValue==0&&player.cargo==0&&player.haul==0&&player.tar==0&&
                  Array.TrueForAll(player.load,n=>n==0),"sale once, cargo cleared");
            player.flashes=0;
            player.charge=20;
            Dawn();
            Check(game.day==2&&Array.TrueForAll(game.hits,h=>h==1)&&
                  player.charge==100&&player.flashes==2,"dawn refills items and resets deposits");
        }

        void Supply()
        {
            Start();
            game.cash=1600;
            Place(V.forward*25);
            Act(Op.Gun);
            Act(Op.Deposit);
            Check(game.cash==1600&&game.paid==0&&player.weapon==0,"warehouse boundary");
            Place(Contract.Dock);
            Act(Op.Ammo);
            Act(Op.Med);
            Act(Op.Diesel);
            Check(game.cash==1600,"no useless ammo, medicine or fuel charges");
            Act(Op.Flood);
            Act(Op.Flood);
            Check(game.cash==1420&&game.lampOn&&!game.charger,"one floodlight purchase");
            Place(Contract.Engine);
            Act(Op.Power);
            player.charge=50;
            Tick(5);
            Check(!game.lampOn&&game.charger&&Close(player.charge,54),"switch to charger");
            Place(Contract.Dock);
            Act(Op.Servo);
            Check(game.lampOn&&game.charger,"power upgrade supplies both lines");
            game.fuel=0;
            Check(!game.lampOn&&!game.charger,"generator outage");
            Act(Op.Diesel);
            player.hp=63;
            Act(Op.Med);
            Act(Op.Backpack);
            Act(Op.Cells);
            Check(game.fuel==100&&game.charger&&player.hp==100&&player.Capacity==12&&player.flashes==6,"supplies");
            Act(Op.Gun);
            Act(Op.Ammo);
            Check(player.ammo==24&&player.rounds==0,"ammunition only for owned guns");
            Act(Op.Rifle);
            Act(Op.Ammo);
            Check(player.tool==3&&player.ammo==36&&player.rounds==23,"independent ammo stocks");
            game.cash=1;
            Act(Op.Ammo);
            Check(player.ammo==36&&player.rounds==23&&game.cash==1,"insufficient funds");
        }

        void Crew()
        {
            Start(6);
            Check(game.peak==6&&game.target==5150,"six-player quota");
            game.Remove(5);
            Check(game.crew[5]==null&&!bodies[5].enabled&&game.target==5150,"departure keeps quota");
            game.Add(5,"Return");
            game.crew[1].hp=0;
            Check(game.Rescue(player)==1,"adjacent teammate needs help");
            Act(Op.Use);
            Check(game.Hands(0).kind==Contract.Gesture.Help&&game.crew[1].Dead,"first aid starts");
            Tick(35);
            Check(game.crew[1].hp==50&&game.Rescue(player)==-1,"revive");
            game.crew[3].tar=2;
            Dusk();
            Check(game.bossMax==16800&&game.prey==3,$"six-player boss targets resin carrier (max {game.bossMax}, prey {game.prey} at {game.crew[game.prey].p}, carrier {game.crew[3].p}, bear {game.bear}, seen {game.spotted})");

            Start(2);
            int slot=field.nodes.FindIndex(n=>n.kind==1);
            V tree=field.nodes[slot].p;
            for(int i=0;i<2;i++){
                Place(tree+new V(i==0?-.75f:.75f,0,-1.5f),i);
                game.InputFor(i,0,0,0,0,false,4,Op.Use,true);
            }
            Check(player.task==slot&&game.crew[1].task==slot,"two players target the same resin");
            Tick(40);
            Check(player.task<0&&game.crew[1].task<0&&game.hits[slot]==0&&
                player.haul+game.crew[1].haul==65&&player.cargo+game.crew[1].cargo==1,"one harvest for two workers");
        }

        void Reports(){
            Start();Place(V.zero);
            player.shellGun=player.longGun=true;player.tool=2;player.ammo=10;player.tube=0;
            Act(Op.Reload);Tick(14);
            Check(player.tube==0&&player.reload>0,"no shell before it seats");
            Tick(2);Check(player.tube==1&&player.ammo==10,"one shell not all six");
            Tick(12);Check(player.tube==2,"second shell");
            Input(3);Check(player.tube==2&&player.ammo==10&&player.reload==0,"switch keeps the two shells");
            Input(2,Op.Reload);Tick(16);
            Check(player.tube==3&&player.reload>0,"resume at current count");
            Contract.Volley report=null;game.Shot=v=>report=v;
            player.pitch=31;Act(Op.Attack);
            Check(report!=null&&report.impacts.Length==9&&player.ammo==9&&player.tube==2&&player.reload==0,"cancel to fire");
            var bytes=report.Pack();
            using var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(bytes));
            Check(reader.ReadByte()==3&&bytes.Length==163,"bounded shot event");
            var copy=Contract.Volley.Decode(reader);
            for(int i=0;i<9;i++){
                var hit=copy.impacts[i];
                Check(hit.surface==Contract.Contact.Soil&&Mathf.Abs(hit.point.y)<.13f&&
                      V.Distance(hit.point,report.impacts[i].point)<.001f&&hit.normal.y>.95f,"ground pellet "+i);
                if(i!=0)Check(V.Distance(hit.point,copy.impacts[0].point)>.01f,"separate directional ray "+i);
            }
            Tick(20);Input(3);player.mag=2;player.rounds=5;player.pitch=31;
            Act(Op.Attack);Check(report.weapon==3&&report.impacts.Length==1&&report.impacts[0].surface==Contract.Contact.Soil,"single rifle contact");
            Act(Op.Reload);Tick(46);Check(player.mag==1&&player.reload>0,"no instant magazine");
            Tick(10);Check(player.mag==4&&player.reload>0,"magazine seats before bolt");
            Tick(20);Check(!player.cycling&&player.reload==0,"safely locked");
            report=null;
            Input(2);player.tube=0;player.ammo=7;
            Act(Op.Reload);Tick(16);Act(Op.Attack);
            Check(player.reload>.7f&&player.reloadCount==1&&report==null,"empty chamber needs a pump");
            Tick(7);Act(Op.Attack);Check(report==null&&player.ammo==7,"no premature shot");
            Tick(12);Act(Op.Attack);Check(report!=null&&player.tube==0&&player.ammo==6,"fire after partial empty reload");
            Tick(20);Act(Op.Reload);Tick(16);Act(Op.SignalPing);
            Check(player.tube==1&&player.reload==0&&game.Hands(0).Manual,"free hands stop loading without losing shells");
        }

        void Equipment()
        {
            Start();
            Input(2);
            Input(3,aim:true);
            Check(player.tool==0&&!player.scoped,"no free weapons");
            Input(1);
            Check(player.Lamp,"hand lamp");
            Act(Op.Lamp);
            Check(!player.Lamp&&player.tool==0,"stow hand lamp");
            Act(Op.Lamp);
            Input(7);
            Check(player.Lamp&&player.beam,"headlamp with sample tool");
            Act(Op.Lamp);
            Place(Contract.Dock);
            game.cash=460;
            Act(Op.Rifle);
            Check(player.longGun&&!player.shellGun&&player.tool==3&&player.Stock==15&&
                  player.Loaded==5&&game.cash==150,"rifle is independent of shotgun");
            Act(Op.Gun);
            Check(player.shellGun&&player.tool==2&&player.Stock==12&&player.Loaded==6&&game.cash==0,"shotgun purchase");
            Place(V.zero);
            Input(2,Op.Attack,aim:true);
            Act(Op.Attack);
            Check(!player.scoped&&player.tube==5&&player.ammo==11&&player.cool>.8f,"shotgun cooldown");
            Act(Op.Reload);
            Check(Close(player.reload,2.025f)&&player.reloadCount==1,"one shell queued after current pump");
            Tick(20);
            Act(Op.Attack);
            Check(player.tube==5&&player.reload>0,"cannot fire during shotgun reload");
            Tick(30);
            Check(player.tube==6&&player.ammo==11&&player.reload==0,"tube reload preserves total");
            Input(3,Op.Attack,aim:true);
            Check(player.scoped&&player.mag==4&&player.rounds==14&&player.cool>1.3f,"scoped bolt action");
            Input(3,Op.Reload);
            Check(Close(player.reload,3.76f)&&!player.scoped,"magazine change waits for preceding bolt cycle");
            Tick(5);
            Input(2);
            Check(player.reload==0&&player.tube==6&&player.mag==4,"switch cancels reload");
            Input(3,Op.Reload);
            Tick(52);
            Check(player.reload==0&&player.mag==5&&player.rounds==14&&player.ammo==11,"rifle magazine reload");
            for(int i=0;i<5;i++){
                Act(Op.Attack);
                Tick(28);
            }
            Act(Op.Attack);
            Check(player.reload>0&&player.mag==0&&player.rounds==9,"empty click starts reload");
            Tick(52);
            Check(player.mag==5&&player.rounds==9,"automatic reload");
            for(int i=0;i<5;i++){
                Act(Op.Attack);
                Tick(28);
            }
            Act(Op.Reload);
            Tick(52);
            Check(player.mag==4&&player.rounds==4,"partial magazine with last rounds");
            for(int i=0;i<4;i++){
                Act(Op.Attack);
                Tick(28);
            }
            Act(Op.Attack);
            Check(player.mag==0&&player.rounds==0&&player.reload==0&&player.ammo==11,"empty rifle never consumes shells");
        }

        void Aim(Op action,bool scope=false)
        {
            V ray=game.Heart-player.p-V.up*1.52f;
            float pitch=-Mathf.Atan2(ray.y,Contract.Flat(ray))*Mathf.Rad2Deg;
            float yaw=Mathf.Atan2(ray.x,ray.z)*Mathf.Rad2Deg;
            game.InputFor(0,0,0,yaw,pitch,false,-1,action,false,scope);
        }

        void Combat()
        {
            Start();
            Place(Contract.Dock);
            game.cash=150;
            Act(Op.Gun);
            Place(V.zero);
            Dusk();
            game.bear=V.forward*8;
            game.face=V.back;
            Aim(Op.Attack);
            Check(game.bossHP==4800&&player.ammo==11,"intact armour blocks shot");
            Tick(18);
            Aim(Op.Flash);
            Aim(Op.Flash);
            Check(Close(game.stun,2.95f)&&Close(game.ward,12.8f)&&player.flashes==2,"brief exposure and flash cooldown");
            for(int i=0;i<3;i++){
                if(i>0)Tick(18);
                float life=game.bossHP;
                Aim(Op.Attack);
                Check(life>game.bossHP&&life-game.bossHP<=58.01f,"shotgun heart hit "+i);
            }
            Check(game.hunting&&game.kills==0&&game.bossHP>game.bossMax*.96f&&
                  player.ammo==8&&game.cash==0,"three point-blank shots cannot kill the bear");
            Tick(28);
            Check(game.stun==0&&game.withdraw>2&&game.ward>9,"damage earns a retreat");
            Aim(Op.Flash);
            Check(game.stun==0&&player.flashes==1,"cannot chain flashes");
            float hp=game.bossHP;
            Aim(Op.Attack);
            Check(game.bossHP==hp&&player.ammo==7,"armour restored");

            Start();
            Place(Contract.Dock);
            game.cash=460;
            Act(Op.Gun);
            Act(Op.Rifle);
            Place(V.zero);
            Dusk();
            game.bear=V.forward*22;
            game.face=V.back;
            Aim(Op.Flash);
            Check(game.stun>0,"flash at 22 metres");
            Place(-V.forward*15);
            Input(2);
            Aim(Op.Attack);
            Check(game.bossHP==4800&&player.ammo==11,"shotgun out of range");
            Tick(18);
            Input(3);
            Aim(Op.Attack,true);
            Check(game.bossHP==4692&&player.mag==4&&player.ammo==11,"scoped rifle reaches beyond 31 metres");
            Tick(28);
            Aim(Op.Attack,true);
            Check(game.bossHP==4600&&game.wound==200&&!game.WeakSpot,"solo cap closes the exposed heart immediately");
            Dawn();
            Dusk();
            Check(game.bossHP==4780&&game.wound==0&&game.ward==0,"partial regeneration, damage carries over");
            // Start the final encounter one hit from death to cover the rare trophy branch.
            game.bossHP=20;
            game.bear=V.forward*3;
            game.face=V.back;
            // Skipping to dusk advances the clock, but not individual weapon and flash timers.
            Tick(28);
            Check(player.blind<=0&&player.cool<=0,"equipment ready after skipped day");
            Aim(Op.Flash);
            Check(game.stun>0,"trophy shot has a fresh exposure");
            Aim(Op.Attack,true);
            Check(!game.hunting&&game.kills==1&&game.cash==900,"one trophy for a kill");
            Check(game.BearVisible&&game.bearFall>12&&game.stun==0,"dead bear settles into a corpse");
            Tick(41);
            Check(game.BearVisible&&!game.hunting&&game.bearFall<11.1f,"bear cannot attack after death");
            Dawn();
            game.time=Contract.Dusk-.01f;
            Tick(1);
            Check(game.night&&!game.hunting&&game.cash==900,"killed bear stays dead");

            Start();
            Place(V.back*11);
            Dusk();
            Input(1);
            game.bear=player.p+V.forward*15;
            game.rest=6;
            Tick(66);
            Check(game.stun>0&&player.charge<100&&player.flashes==3,"sustained lamp exposure");
        }

        void Activate(int site)
        {
            // SiteTests separately checks physical reachability in the built structures.
            game.InitHorrors();
            int cash=game.cash,completed=game.Completed,bonus=game.serviceBonus;
            for(int step=0;step<2;step++){
                Place(District.Sites[site]+game.Approach(site,step));
                int tool=step==1?0:site==4?7:5;
                Check(game.NearbyJob(player)==site,"active panel "+site+"/"+step);
                if(Contract.HasWorkshop(site)){
                    SitePath.Run(game,site,step,(op,n)=>Input(n,op),Tick);
                    Check(player.task<0&&game.cash==cash+200*step&&game.Completed==completed+step,"one workshop reward");
                    continue;
                }
                if(step==0){
                    Input(0,Op.Use,true);
                    Check(player.task<0,"wrong job equipment "+site);
                }
                Input(tool,Op.Use,true);
                Tick(60);
                Check(player.task==game.hits.Length+site*2+step&&game.stations[site]==step&&
                    game.cash==cash,"job must finish before payout "+site+"/"+step);
                Tick(13);
                Input(tool);
                Check(player.task<0&&game.stations[site]==step+1&&game.cash==cash+200*step+game.serviceBonus-bonus&&
                    game.Completed==completed+step,"one job payout "+site+"/"+step);
            }
            Act(Op.Use);
            Check(game.NearbyJob(player)<0&&game.cash==cash+200+game.serviceBonus-bonus,"completed job locked "+site);
            if(game.HeldBale(0)!=null)Act(Op.DropCase);
        }

        void Stations()
        {
            Start();
            player.charge=5;
            Act(Op.SignalPing);
            Check(player.signal==0&&player.charge==5,"ping requires six charge");
            player.charge=100;
            Act(Op.SignalPing);
            Act(Op.SignalPing);
            Check(player.signal==5&&player.receiver==44&&player.charge==94,"temporary bearing and radio cooldown");
            Tick(105);
            Check(player.signal==0&&player.receiver>38,"bearing expires");
            int wood=field.nodes.FindIndex(n=>n.kind==0);
            HoldResource(wood,0);
            Activate(0);
            Check(game.Price(0)==60&&player.haul==30,"sawmill preserves old price");
            HoldResource(field.nodes.FindIndex(n=>n.kind==0&&n.p.z>20),0);
            Check(player.premiumWood==1&&player.haul==90,"sawmill pays new price");
            Place(Contract.Engine);
            game.fuel=0;
            Act(Op.Use);
            Check(player.haul==30&&player.timber==1&&player.load[0]==1&&player.premiumWood==0,"burn premium wood once");
            Activate(1);
            player.charge=10;
            Tick(10);
            Check(Close(player.charge,10),"opening the strongbox does not power the pier");
            Place(Contract.Machine(1)-V.forward*1.67f);Input(0,Op.Use,true);Tick(29);
            Check(game.courier==0,"battery collected");
            Place(Contract.Machine(7)-V.forward*1.67f);Input(0,Op.Use,true);Tick(19);
            Check(game.PierOn,"battery lights pier");
            player.charge=10;Tick(10);
            Check(Close(player.charge,18),"village charger");
            Activate(2);
            Check(game.Price(3)==220&&!game.CanBoard,"mine bonus and unpaid debt");
            Activate(3);
            Tick(150);
            Check(player.receiver==0,"initial radio cooldown elapsed");
            Act(Op.SignalPing);
            Check(player.signal==5&&player.receiver==8,"radio upgrade");
            Activate(4);
            Activate(5);
            Check(game.Completed==6&&game.cash==1290,"all station payouts");
            Place(V.zero);
            Dusk();
            Check(game.Price(3)==440&&game.Price(0)==60,"stacked night and station prices");
            float fuel=game.fuel;
            Tick(20);
            Check(!game.lampOn&&Close(fuel-game.fuel,.248f*.5f),"dam halves generator fuel burn");
            game.bear=V.forward*10;
            game.face=V.back;
            Aim(Op.Flash);
            Check(Close(game.stun,3.7f),"laboratory flash upgrade");
        }

        void Wipe()
        {
            Start();
            Dusk();
            player.hp=20;
            game.bear=player.p+V.forward*4;
            game.face=V.back;
            game.rest=0;
            game.Step(.03f);
            Check(game.windup>0&&player.hp==20,"attack warning");
            game.windup=.01f;
            Tick(2);
            Check(player.Dead&&game.state==Result.Wiped&&!game.live,"last worker falls");
            Start();
            Dusk();
            game.time=Contract.Length-.001f;
            player.hp=0;
            game.Step(.02f);
            Check(player.Dead&&game.state==Result.Wiped,"dawn must not rescue a wiped crew");
        }

        void RollingQuotas()
        {
            Start(2);
            Check(Contract.Dusk==840&&Contract.Length==1080,"fourteen minutes of daylight, four of night");
            Check(game.target==2550&&game.Quota(2)==3260&&game.Quota(3)>game.Quota(2),"increasing two-worker targets");
            int previous=0;
            for(int tier=1;tier<=Contract.FinalTier;tier++){
                int next=game.Quota(tier);
                if(next<=previous)throw new Exception("quota overflow at "+tier);
                previous=next;
            }
            Check(previous==game.Quota(Contract.FinalTier+1),"last tier has no arithmetic wraparound");
            Act(Op.RestAtCamp);
            Check(game.RestVotes==0,"cannot skip the briefing");
            game.time=42;
            void Vote(int id){
                if(id==0)Act(Op.RestAtCamp);
                else game.ReadInput(id,Contract.Command(0,0,0,0,false,-1,Op.RestAtCamp));
            }
            Vote(0);
            Check(game.RestReady(0)&&game.RestVotes==1&&game.time==42,"one player cannot advance the day");
            var remote=new Contract(field,new CharacterController[Contract.Limit]);
            using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(game.Snapshot()))){
                r.ReadByte();remote.ReadSnapshot(r);
            }
            Check(remote.RestReady(0)&&!remote.RestReady(1)&&remote.restWindow==60,"ready state over the wire");
            Vote(0);
            Check(game.RestVotes==0&&game.restWindow==0,"withdraw readiness");
            Vote(0);
            Place(V.forward*30);
            Vote(1);
            Check(game.RestVotes==1&&!game.RestReady(0)&&game.time==42,"departure cancels stale vote in same tick");
            game.restWindow=.02f;Tick(1);
            Check(game.RestVotes==0,"vote timeout");
            Place(Contract.Spawn(0));
            Vote(0);Vote(1);
            Check(game.RestVotes==0&&game.time==Contract.Dusk-38&&!game.night,"unanimous rest keeps twilight");
            Vote(1);
            Check(game.RestVotes==0,"no second skip");
            Dusk();Vote(1);Vote(0);
            Check(game.night&&game.hunting&&game.RestVotes==0,"cannot skip a hunt");
            int due=game.target;
            Dawn();Dawn();
            Check(game.day==3&&game.DaysLeft==1&&game.target==due&&game.Shortfall==due,"no fines or objective locks");
            Dawn();
            Check(game.DaysLeft==0&&game.live&&game.Completed==0,"final collection window after day three");
            player.load[1]=1;player.haul=due+125;player.cargo=1;
            Act(Op.Deposit);
            Check(game.paid==0&&player.haul==due+125,"no automatic transfer");
            game.time=Contract.Landing;
            Place(Contract.DeckSeat(0));Place(Contract.DeckSeat(1),1);
            Act(Op.Use);Act(Op.Use);
            Check(game.CanBoard&&game.boardValue==due+125&&game.boardCount==1&&game.cash==90,"accept exactly once at scale");
            player.longGun=true;game.gates[1]=2;
            game.time=Contract.Boarding-.01f;
            int bonus=game.SigningBonus+125/4;
            Tick(1);
            Check(game.Transit&&game.cycle==1&&game.cash==90,"no award before takeoff");
            Tick(102);
            Check(game.Assessing&&game.cash==90+bonus&&game.passengers==2,"premium includes surplus");
            Act(Op.Renew);Check(game.cycle==1,"majority required");game.Do(1,Op.Renew);
            Check(game.Planning&&game.cycle==2&&game.ShiftNumber==4&&game.DaysLeft==3&&game.target==3260&&game.paid==0,"a new voyage");
            Check(game.cash==90+bonus&&game.boardValue==0&&player.longGun&&game.gates[1]==0,"kit travels, field stays behind");
            Act(Op.Deposit);
            Check(game.paid==0&&game.receipts==0&&game.cash==90+bonus,"advance cannot be recycled");
            Act(Op.Launch);game.Do(1,Op.Launch);Tick(102);
            game.day=3;
            Dawn();game.time=Contract.Boarding-.01f;Tick(104);
            Check(game.state==Result.Defaulted&&game.cycle==2,"missed second quota closes the run");
            Start();
            Check(game.target==1900&&game.Quota(2)==2460&&game.Quota(3)==3190,"solo curve");
            game.day=3;Dawn();game.time=Contract.Landing;
            Place(Contract.Pier);Act(Op.Renew);
            Check(game.cycle==1&&game.cash==90,"pier is not the cabin");
        }

        void Settlement()
        {
            Start();
            Place(Contract.Dock);
            Act(Op.Deposit);
            Check(game.paid==0&&game.cash==90,"company advance is not cargo");
            player.load[2]=1;player.haul=90;player.cargo=1;
            Act(Op.Deposit);
            Check(game.paid==0&&game.cash==90&&player.cargo==1,"no remote deposit");
            Place(Contract.Shed+V.right*1.93f);player.yaw=-90;
            Act(Op.Use);Act(Op.Use);
            Check(game.GroundValue==90&&game.paid==0&&player.haul==0&&!game.CanBoard&&!game.Carrying(0),"rack closed until landing");
            Activate(1);Activate(4);
            Place(Contract.Dock);
            for(int i=0;i<3;i++){Dusk();Dawn();}
            Check(game.day==3&&game.state==Result.Evacuation&&game.live,"freighter after third night");
            Place(Contract.Pier);
            Tick(110);
            Check(game.state==Result.Evacuation&&!game.ReadyToVote&&game.Completed==2,"ground is not the ship");
            Activate(5);
            Check(!game.CanBoard&&game.Completed==3,"bonuses are not cargo");
            Act(Op.Evacuate);
            Check(game.state==Result.Evacuation,"no extraction away from the pier");
            Place(Contract.DeckSeat(0));
            player.cargo=1;player.haul=game.target;player.load[2]=1;
            Act(Op.Use);Act(Op.Launch);Tick(103);
            Check(game.Assessing&&game.boardValue==game.target,"only delivered packages count");
            Act(Op.Evacuate);
            Check(game.state==Result.Escaped&&!game.live,$"paid crew votes to go home {game.flight} {game.state} {game.Aboard} alive {game.Alive} votes {game.Votes(Contract.Vote.Extract)} {game.passengers} {player.p}");

            Start();
            game.stations[0]=game.stations[1]=game.stations[2]=2;
            game.day=3;Dawn();
            Place(Contract.Pier);Act(Op.Evacuate);
            Check(game.state==Result.Evacuation&&!game.Landed,"wait for freighter to land");
            Tick(101);Act(Op.Evacuate);
            Check(game.Landed&&!game.CanBoard,"no signature from pier");
            game.time=Contract.Boarding-.05f;game.Step(.02f);
            Check(game.state==Result.Evacuation&&!game.CanBoard,"boarding window remains");
            game.Step(.04f);Tick(101);
            Check(game.state==Result.Defaulted&&!game.live&&Contract.Boarding==210,"missed boarding deadline");
        }
    }
}
