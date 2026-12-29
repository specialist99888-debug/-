// unity command script run --file AgentScripts/CrewLoopback.cs --entry CrewLoopback.Run
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Op = Contract.ActionId;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading;
using Stopwatch = System.Diagnostics.Stopwatch;
using V = UnityEngine.Vector3;

public static class CrewLoopback
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the network suite in Edit Mode.");

        var original = SceneManager.GetActiveScene();
        var existing = new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            if (SceneManager.GetActiveScene()!=scene) SceneManager.SetActiveScene(scene);
            var root = new GameObject("Crew loopback");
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
                body.height = 1.85f;
                body.center = V.up * .925f;
                body.radius = .36f;
            }
            Physics.SyncTransforms();
            using var suite = new Suite(field, bodies);
            return suite.Execute();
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
                    foreach (var collider in root.GetComponentsInChildren<MeshCollider>(true))
                        if (collider.sharedMesh && !EditorUtility.IsPersistent(collider.sharedMesh))
                            transient.Add(collider.sharedMesh);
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

    sealed class Suite : IDisposable
    {
        const int N = Contract.Limit;
        const int Quota = 1900 + 5*650;
        readonly Contract game;
        readonly CharacterController[] bodies;
        readonly ResinNet host = new ResinNet();
        readonly ResinNet[] sockets = new ResinNet[N-1];
        readonly ResinNet[] slots = new ResinNet[N];
        readonly Contract[] worlds = new Contract[N];
        readonly int[] inputs = new int[N], received = new int[N];
        readonly Stopwatch clock = new Stopwatch();
        int joins, round, largestPacket;

        public Suite(ResinField field, CharacterController[] bodies)
        {
            this.bodies = bodies;
            game = new Contract(field, bodies);
            // Only the authority simulates physics. Replicas share the immutable map layout,
            // each with their own mutable crew, deposit health and economy.
            for (int id = 1; id < N; id++)
                worlds[id] = new Contract(field, new CharacterController[N]);
        }

        public void Dispose()
        {
            foreach (var socket in sockets) socket?.Dispose();
            host.Dispose();
        }

        static void Require(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException("CrewLoopback: " + description);
        }

        void PumpUntil(Func<bool> done, string phase)
        {
            clock.Restart();
            while (!done())
            {
                if (clock.ElapsedMilliseconds > 3000) throw new TimeoutException("Loopback timeout in " + phase);
                foreach (var socket in sockets)
                {
                    socket.Poll();
                    Require(socket.Error == null, socket.Error);
                }
                host.Poll();
                if (!done()) Thread.Sleep(1);
            }
        }

        void Connect()
        {
            // The public host entry point listens on all interfaces. Tests must only bind 127.0.0.1.
            var bindLocal = typeof(ResinNet).GetMethod("Host", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] {typeof(string), typeof(IPAddress)}, null);
            Require(bindLocal != null, "missing local-only Host overload");
            const string leader = "Бригадир";
            Require((bool)bindLocal.Invoke(host, new object[] { leader, IPAddress.Loopback }), host.Error);
            Require(host.LocalId == 0 && host.IsHost && N == 6, "host slot or player limit");
            game.Add(0, leader);
            host.Connected = (id, name) =>
            {
                Require(id > 0 && id < N && game.crew[id] == null, "invalid or duplicate host slot");
                game.Add(id, name);
            };
            host.Received = (id, payload) =>
            {
                game.ReadInput(id, payload);
                inputs[id]++;
            };
            host.Disconnected = id => throw new InvalidOperationException("Unexpected lost client " + id);
            for (int i = 0; i < sockets.Length; i++)
            {
                var socket = sockets[i] = new ResinNet();
                string alias = "Смена " + (i + 1);
                socket.Connected = (id, name) =>
                {
                    Require(id > 0 && id < N && id == socket.LocalId && !socket.IsHost, "client ID");
                    Require(slots[id] == null && name == alias && game.crew[id]?.name == alias, "handshake identity");
                    slots[id] = socket;
                    joins++;
                };
                socket.Received = (sender, payload) =>
                {
                    int id = socket.LocalId;
                    Require(sender == 0 && id > 0, "snapshot sender or recipient");
                    using var reader = new BinaryReader(new MemoryStream(payload));
                    Require(reader.ReadByte() == 1, "snapshot discriminator");
                    worlds[id].ReadSnapshot(reader);
                    Require(reader.BaseStream.Position == payload.Length, "trailing snapshot data");
                    received[id]++;
                };
                socket.Join(IPAddress.Loopback.ToString(), alias);
            }
            PumpUntil(() => joins == N-1, "handshake");
            Physics.SyncTransforms();
            Confirm("roster", c => c.crew.All(p => p != null) && c.target == Quota && c.cash == 90);
        }

        // Every checkpoint must arrive in all five replicas and serialize back byte for byte.
        void Confirm(string phase, Func<Contract, bool> expected)
        {
            Require(expected(game), phase + " on host");
            var snapshot = game.Snapshot();
            Require(snapshot.Length <= 8192, "snapshot exceeds transport bound");
            largestPacket = Math.Max(largestPacket, snapshot.Length);
            round++;
            host.Broadcast(snapshot);
            PumpUntil(() => received.Skip(1).All(n => n >= round), phase);
            for (int id = 1; id < N; id++)
                Require(received[id] == round && expected(worlds[id]) && snapshot.SequenceEqual(worlds[id].Snapshot()),
                    phase + " mismatch on client " + id);
        }

        void Submit(int id, Op action, float yaw = 0, bool move = false, float pitch = 0,
            int select = -1, bool held = false, bool aim = false)
        {
            if (id == 0)
            {
                game.InputFor(0, 0, move ? 1 : 0, yaw, pitch, move, select, action, held, aim);
                return;
            }
            int before = inputs[id];
            slots[id].Send(0, Contract.Command(0, move ? 1 : 0, yaw, pitch, move, select, action, held, aim));
            PumpUntil(() => inputs[id] == before + 1, action + " from " + id);
        }

        static float Heading(V d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        void RunTo(int id, V destination, float stop)
        {
            var p = game.crew[id];
            float yaw = Heading(destination - p.p);
            Submit(id, Op.None, yaw, true);
            for (int step = 0; step < 72 && !p.Near(destination, stop); step++) game.Step(.05f);
            Submit(id, Op.None, yaw);
            Require(p.Near(destination, stop), "client " + id + " stopped at " + p.p + " before " + destination);
        }

        void Tick(int frames)
        {
            for (int i=0; i<frames; ++i) game.Step(.05f);
        }

        // Reposition in the test fixture between distant checkpoints. No movement
        // or money override is transported, and every interaction goes through InputFor.
        void Place(int id, V destination)
        {
            var player=game.crew[id];
            var body=bodies[id];
            body.enabled=false;
            player.p=body.transform.position=destination + V.up*.13f;
            player.fall=player.speed=0;
            body.enabled=true;
        }

        void Stations()
        {
            // Parked clients are unattended during the other five jobs.
            // Start the combat trial separately once all machines are tested.
            void WorkFrames(int n){
                while(n>0){game.InitHorrors();int portion=Math.Min(n,140);Tick(portion);n-=portion;}
            }
            game.InitHorrors();
            for (int stage=0;stage<2;stage++)
            {
                for (int i=0;i<N;i++) Place(i,District.Sites[i]+game.Approach(i,stage));
                Physics.SyncTransforms();
                Tick(4);
                Confirm("six outposts "+stage,c=>c.crew.Select((p,i)=>District.Site(p.p)==i).All(at=>at));
                for (int i=0;i<N;i++)
                    if(!Contract.HasWorkshop(i))Submit(i,Op.Use,select:Contract.JobTool(i,stage),held:true);
                Tick(15);
                Confirm("concurrent work "+stage, c=>c.crew.Select((p,i)=>
                    Contract.HasWorkshop(i)?p.task<0:p.task==c.hits.Length+2*i+stage && p.progress>.68f && p.progress<.82f).All(valid=>valid));
                Tick(56);
                for (int i=0;i<N;i++) Submit(i,Op.None);
                for(int i=0;i<N;i++)if(Contract.HasWorkshop(i))
                    SitePath.Run(game,i,stage,(op,n)=>Submit(i,op,select:n),WorkFrames);
                Confirm("completed panels "+stage,c=>c.stations.All(v=>v==stage+1)&&c.crew.All(p=>p.task<0));
            }
            Confirm("regional bonuses", c=>c.Completed==6 && c.cash==1200 && c.Price(0)==60 && c.Price(3)==220);
            Submit(4,Op.SignalPing);
            Confirm("powered radio relay",c=>c.crew[4].signal==5 && c.crew[4].receiver==8);
            bool AnyEncounter(Contract c)=>c.crew.Any(p=>c.Danger(p).Length>0);
            // Long jobs can outlast the first encounter. Exercise a fresh
            // server-authored event instead of relying on random cooldowns.
            if(!AnyEncounter(game))game.Attract(Contract.Machine(0),0);
            for (int i=0; i<240 && !AnyEncounter(game); i++) Tick(1);
            Confirm("active creature and warning",AnyEncounter);
            // Bring everyone back to the yard after the long-distance replication checks.
            Place(0,new V(0,0,-6));Place(1,new V(-2,0,2));Place(2,new V(2,0,2));
            Place(3,new V(-3,0,0));Place(4,new V(2,0,-8));Place(5,new V(-3,0,-8));
            Physics.SyncTransforms(); Tick(10);
            Confirm("regroup",c=>!AnyEncounter(c) && c.crew.All(p=>p.Near(V.zero,12)));
        }

        void AtHeart(int id,Op action,bool scope=false)
        {
            V ray=game.Heart-game.crew[id].p-V.up*1.52f;
            Submit(id,action,Heading(ray),pitch:-Mathf.Atan2(ray.y,Contract.Flat(ray))*Mathf.Rad2Deg,aim:scope);
        }

        public string Execute()
        {
            clock.Start();
            Connect();
            game.gathering=true;
            Submit(1, Op.Attack, 35, true);
            game.Step(.5f);
            Confirm("crew lobby", c => c.gathering && c.time==0 && c.crew[1].yaw==0 && c.crew[1].speed==0);
            game.gathering=false;
            Confirm("host starts", c=>!c.gathering && c.target==Quota);
            // Everyone sends a distinct look command to verify input routing by network ID.
            for (int id = 1; id < N; id++) Submit(id, Op.None, 15 * id);
            Confirm("input routing", c =>
            {
                for (int id = 1; id < N; id++) if (Mathf.Abs(c.crew[id].yaw - id*15) > .02f) return false;
                return c.crew[0].yaw == 0;
            });
            int node = game.map.nodes.FindIndex(n => n.kind == 1 && n.p.z > 13 && n.p.z < 15 && n.p.x < 0);
            Require(node >= 0, "missing resin tree by the trail");
            V tree = game.map.nodes[node].p;
            RunTo(1, tree, 2.45f);
            Confirm("outbound movement", c => c.crew[1].Near(tree, 2.45f) && c.crew[1].stamina < 100);
            float yaw=Heading(tree-game.crew[1].p);
            Submit(1,Op.Use,yaw,select:0,held:true);
            Tick(4);
            Confirm("wrong tool",c=>c.hits[node]==1 && c.crew[1].task<0 && c.crew[1].cargo==0);
            Submit(1,Op.Use,yaw,select:4,held:true);
            Tick(10);
            Confirm("harvesting",c=>c.hits[node]==1 && c.crew[1].task==node &&
                c.crew[1].tool==4 && c.crew[1].progress>.49f && c.crew[1].progress<.51f);
            Submit(1,Op.None,yaw);
            Tick(2);
            Confirm("released early",c=>c.hits[node]==1 && c.crew[1].task<0 && c.crew[1].progress==0);
            Submit(1,Op.Use,yaw,select:4,held:true);
            Tick(15);
            Submit(1,Op.None,yaw,held:true);
            Tick(25);
            Submit(1,Op.None,yaw);
            Confirm("resin collection", c => c.hits[node] == 0 && c.crew[1].tar == 1 &&
                c.crew[1].cargo == 1 && c.crew[1].load[1] == 1 && c.crew[1].haul == 65 && c.cash == 90);
            RunTo(1, Contract.Shed+V.right*1.76f, .52f);
            Submit(1, Op.Sell,-90);Confirm("pending sale",c=>c.ConfirmSale(1)&&c.crew[1].haul==65);
            Submit(1, Op.Sell,-90);
            Confirm("sale", c => c.cash == 135 && c.soldValue == 65 && c.crew[1].cargo == 0 && c.crew[1].haul == 0 && c.crew[1].load[1]==0);
            game.cash+=15; // Crew supplies the balance of a basic weapon.
            Submit(1, Op.Gun);
            Confirm("shotgun purchase", c => c.cash == 0 && c.crew[1].weapon == 2 && c.crew[1].shellGun &&
                c.crew[1].tube==6 && c.crew[1].ammo == 12);
            Submit(1, Op.Deposit);
            Confirm("obsolete command rejected", c => c.cash == 0 && c.paid == 0 && c.target == Quota);
            Submit(1,Op.SignalPing);
            Confirm("unpowered relay",c=>c.crew[1].signal==5 && c.crew[1].receiver==44);

            Stations();
            Submit(1,Op.None,select:2);
            Submit(3,Op.Rifle);
            Confirm("rifle purchase", c=>c.cash==890 && c.crew[3].longGun && c.crew[3].weapon==3 &&
                c.crew[3].mag==5 && c.crew[3].rounds==15 && !c.crew[3].shellGun && c.crew[1].tool==2);
            Submit(3,Op.Attack,aim:true);
            Confirm("scoped shot",c=>c.crew[3].scoped && c.crew[3].mag==4 &&
                c.crew[3].rounds==14 && c.crew[1].ammo==12);
            Submit(3,Op.Reload);
            Tick(12);
            Confirm("reloading",c=>!c.crew[3].scoped && c.crew[3].reload>0 && c.crew[3].mag==4);
            Tick(69);
            Confirm("reloaded",c=>c.crew[3].reload==0 && c.crew[3].mag==5 && c.crew[3].rounds==14);

            // Skip the day wait, not the transition. Place the bear in clear view of two shooters.
            game.time = Contract.Dusk - .01f;
            game.Step(.02f);
            Confirm("nightfall",c=>c.night && c.hunting && c.bossHP==c.bossMax &&
                c.bossMax==4800+2400*(N-1) && c.Price(1)==130);
            game.bear=V.forward*14;
            game.face=V.back;
            float vitality=game.bossHP;
            AtHeart(1,Op.Attack);
            Confirm("armor",c=>c.bossHP==vitality && c.crew[1].ammo==11 && c.crew[1].tube==5);
            Tick(19);
            AtHeart(2,Op.Flash);
            Confirm("partner flash",c=>c.stun>3 && c.ward>0 && c.crew[2].flashes==2 && c.crew[1].flashes==3);
            for (int i=0;i<3;i++)
            {
                if(i>0) Tick(19);
                AtHeart(1,Op.Attack);
            }
            Confirm("survives three shotgun hits", c=>c.hunting && c.bossHP<vitality &&
                c.bossHP>vitality*.95f && c.wound>0 && c.crew[1].ammo==8 && c.crew[1].tube==2);
            float after=game.bossHP;
            AtHeart(3,Op.Attack,true);
            Confirm("scoped heart hit",c=>Mathf.Abs(after-c.bossHP-108)<.01f && c.crew[3].scoped &&
                c.crew[3].mag==4 && c.crew[3].rounds==13 && c.crew[1].ammo==8);
            Tick(43);
            AtHeart(2,Op.Flash);
            Confirm("flash resistance",c=>c.hunting && c.stun==0 && c.ward>0 && c.crew[2].flashes==1);
            Submit(3,Op.Pay100);
            Confirm("mission bonuses alone are not cargo",c=>c.paid==0&&c.cash==890);
            game.receipts=890;
            Submit(3,Op.Pay100);
            Confirm("no client partial payment",c=>c.paid==0&&c.cash==890);
            Submit(3,Op.Reserve);
            Confirm("no client payment by reserve",c=>c.paid==0&&c.cash==890);
            Submit(3,Op.GateN);
            Submit(1,Op.SnareN);
            Confirm("shared defense",c=>c.traps[0]&&c.gates[0]==3&&c.boards==1&&c.steel==1);
            return $"PASS loopback 127.0.0.1, host + {joins} clients, {inputs.Sum()} commands, " +
                $"{received.Sum()} exact snapshot deliveries, max {largestPacket} bytes. " +
                "Movement, hold/release, confirmed sale, quota, six sites, relay, creature, guns, reload, armor and flashes.";
        }
    }
}
