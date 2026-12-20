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
        readonly Contract game;
        readonly ResinNet host = new ResinNet();
        readonly ResinNet[] sockets = new ResinNet[N-1];
        readonly ResinNet[] slots = new ResinNet[N];
        readonly Contract[] worlds = new Contract[N];
        readonly int[] inputs = new int[N], received = new int[N];
        readonly Stopwatch clock = new Stopwatch();
        int joins, round;

        public Suite(ResinField field, CharacterController[] bodies)
        {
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
            Confirm("roster", c => c.crew.All(p => p != null) && c.target == 2800 && c.cash == 90);
        }

        // Every checkpoint must arrive in all five replicas and serialize back byte for byte.
        void Confirm(string phase, Func<Contract, bool> expected)
        {
            Require(expected(game), phase + " on host");
            var snapshot = game.Snapshot();
            round++;
            host.Broadcast(snapshot);
            PumpUntil(() => received.Skip(1).All(n => n >= round), phase);
            for (int id = 1; id < N; id++)
                Require(received[id] == round && expected(worlds[id]) && snapshot.SequenceEqual(worlds[id].Snapshot()),
                    phase + " mismatch on client " + id);
        }

        void Submit(int id, Op action, float yaw = 0, bool move = false, float pitch = 0)
        {
            int before = inputs[id];
            slots[id].Send(0, Contract.Command(0, move ? 1 : 0, yaw, pitch, move, -1, action));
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

        public string Execute()
        {
            clock.Start();
            Connect();
            game.gathering=true;
            Submit(1, Op.Attack, 35, true);
            game.Step(.5f);
            Confirm("crew lobby", c => c.gathering && c.time==0 && c.crew[1].yaw==0 && c.crew[1].speed==0);
            game.gathering=false;
            Confirm("host starts", c=>!c.gathering && c.target==2800);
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
            Submit(1, Op.Use, Heading(tree - game.crew[1].p));
            Confirm("resin collection", c => c.hits[node] == 0 && c.crew[1].tar == 1 &&
                c.crew[1].cargo == 1 && c.crew[1].haul == 65 && c.cash == 90);
            RunTo(1, Contract.Dock, 2.4f);
            Submit(1, Op.Use);
            Confirm("sale", c => c.cash == 155 && c.crew[1].cargo == 0 && c.crew[1].haul == 0);
            Submit(1, Op.Gun);
            Confirm("purchase", c => c.cash == 5 && c.crew[1].weapon == 2 && c.crew[1].ammo == 12);
            Submit(1, Op.Deposit);
            Confirm("debt payment", c => c.cash == 0 && c.paid == 5 && c.target == 2800);

            // Skip the day wait, not the transition. A second client blinds the boss for the shooter.
            game.time = Contract.Dusk - .01f;
            game.Step(.02f);
            Confirm("nightfall", c => c.night && c.hunting && c.bossHP == 426 && c.Price(1) == 130);
            RunTo(2, new V(2.48f, 0, 10), .55f);
            Submit(2, Op.Flash, Heading(game.bear - game.crew[2].p));
            Confirm("partner flash", c => c.stun > 0 && c.crew[2].flashes == 2 && c.crew[1].flashes == 3);
            var ray = game.bear + V.up * 3.05f - game.crew[1].p;
            Submit(1, Op.Attack, Heading(ray), false, -Mathf.Atan2(ray.y, Contract.Flat(ray)) * Mathf.Rad2Deg);
            Confirm("partner shot", c => c.bossHP == 374 && c.crew[1].ammo == 11);
            return $"PASS loopback 127.0.0.1, host + {joins} clients, {inputs.Sum()} commands, " +
                $"{received.Sum()} exact snapshot deliveries. Movement, resin, sale, gun, debt, night, flash + shot.";
        }
    }
}
