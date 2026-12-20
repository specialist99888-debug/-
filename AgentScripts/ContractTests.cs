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
            Harvest();
            Supply();
            Crew();
            Combat();
            Wipe();
            Settlement();
            return $"PASS {checks} checks, {field.nodes.Count} deposits. Solo, six crew, harvest, power, " +
                "supplies, rescue, threat, flash, weapons, defeat, quota, evacuation and deadline.";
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

        void Place(V position)
        {
            bodies[0].enabled = false;
            player.p = position + V.up * .1f;
            player.fall = player.pitch = player.yaw = 0;
            bodies[0].transform.position = player.p;
            bodies[0].enabled = true;
            Physics.SyncTransforms();
        }

        void Act(Op op) => game.Do(0, op);
        void At(int slot) => Place(field.nodes[slot].p - V.forward * 1.1f);

        // Cross real transitions with a small physics tick instead of simulating whole days.
        void Dusk()
        {
            game.time = Contract.Dusk - .01f;
            game.Step(.02f);
            Check(game.night && game.hunting && game.bossHP == game.bossMax, "fresh night encounter");
        }
        void Dawn()
        {
            game.time = Contract.Length - .01f;
            game.Step(.02f);
            Check(!game.night && game.time == 0, "day transition");
        }

        void Harvest()
        {
            Start();
            Check(game.target == 900 && game.cash == 90 && player.Capacity == 5, "solo contract");
            int wood = field.nodes.FindIndex(n => n.kind == 0);
            int resin = field.nodes.FindIndex(n => n.kind == 1);
            int scrap = field.nodes.FindIndex(n => n.kind == 2);
            int black = field.nodes.FindIndex(n => n.kind == 3);
            Check(wood >= 0 && resin >= 0 && scrap >= 0 && black >= 0, "all material types exist");
            At(wood);
            Check(game.Find(player) == wood && game.hits[wood] == 2, "axe target");
            Act(Op.Attack);
            Act(Op.Attack);
            Check(game.hits[wood] == 1 && player.cargo == 0, "second strike on cooldown ignored");
            game.Step(.41f);
            At(wood);
            Act(Op.Attack);
            Check(game.hits[wood] == 0 && player.timber == 1 && player.haul == 30, "two chops for timber");
            Place(Contract.Engine);
            game.fuel = 0;
            Act(Op.Use);
            Check(game.fuel == 58 && player.cargo == 0 && player.timber == 0 && player.haul == 0, "timber fuel");
            game.Step(.41f);
            At(resin);
            Act(Op.Use);
            Check(player.tar == 1 && player.haul == 65 && game.hits[resin] == 0, "day resin");
            game.Step(.41f);
            Dusk();
            Check(game.Price(0) == 30 && game.Price(1) == 130 && game.Price(2) == 90 &&
                  game.Price(3) == 290 && game.fuel < 58, "night pricing and consumption");
            At(black);
            Act(Op.Use);
            Check(player.haul == 355 && player.tar == 2, "night resin, earlier haul keeps its price");
            Place(Contract.Dock);
            Act(Op.Use);
            Act(Op.Use);
            Check(game.cash == 445 && player.cargo == 0 && player.haul == 0 && player.tar == 0, "sale once");
            game.Step(.41f);
            At(scrap);
            player.cargo = player.Capacity;
            Act(Op.Use);
            Check(game.hits[scrap] == 1 && player.haul == 0, "full pack leaves deposit untouched");
            player.cargo = 0;
            Act(Op.Use);
            Check(player.cargo == 1 && player.haul == 90, "parts collected");
            player.flashes = 0;
            player.charge = 20;
            Dawn();
            Check(game.day == 2 && game.hits[wood] == 2 && game.hits[black] == 1 &&
                  player.charge == 100 && player.flashes == 2, "dawn refills items and resets deposits");
        }

        void Supply()
        {
            Start();
            game.cash = 1600;
            Act(Op.Gun);
            Act(Op.Deposit);
            Check(game.cash == 1600 && game.paid == 0 && player.weapon == 0, "terminal range");
            Place(Contract.Dock);
            Act(Op.Ammo);
            Act(Op.Med);
            Act(Op.Diesel);
            Check(game.cash == 1600, "no useless ammo, medicine or fuel charges");
            Act(Op.Flood);
            Act(Op.Flood);
            Check(game.cash == 1420 && game.lampOn && !game.charger, "one floodlight purchase");
            Place(Contract.Engine);
            Act(Op.Power);
            player.charge = 50;
            game.Step(.25f);
            Check(!game.lampOn && game.charger && player.charge == 54, "switch to charger");
            Place(Contract.Dock);
            Act(Op.Servo);
            Check(game.lampOn && game.charger, "power upgrade supplies both lines");
            game.fuel = 0;
            Check(!game.lampOn && !game.charger, "generator outage");
            Act(Op.Diesel);
            player.hp = 63;
            Act(Op.Med);
            Act(Op.Backpack);
            Act(Op.Cells);
            Check(game.fuel == 100 && game.charger && player.hp == 100 &&
                  player.Capacity == 8 && player.flashes == 6, "supplies");
            Act(Op.Gun);
            Act(Op.Ammo);
            Act(Op.Rifle);
            Check(player.weapon == 3 && player.tool == 3 && player.ammo == 66, "weapon progression");
            game.cash = 1;
            Act(Op.Ammo);
            Check(player.ammo == 66 && game.cash == 1, "insufficient funds");
        }

        void Crew()
        {
            Start(6);
            Check(game.peak == 6 && game.target == 2800, "six-player quota");
            game.Remove(5);
            Check(game.crew[5] == null && !bodies[5].enabled && game.target == 2800, "departure keeps quota");
            game.Add(5, "Return");
            game.crew[1].hp = 0;
            Check(game.Rescue(player) == 1, "adjacent teammate needs help");
            Act(Op.Use);
            Check(game.crew[1].hp == 50 && game.Rescue(player) == -1, "revive");
            game.crew[3].tar = 2;
            Dusk();
            Check(game.bossMax == 426 && game.prey == 3, "six-player boss targets resin carrier");
        }

        void Combat()
        {
            Start();
            Place(Contract.Dock);
            game.cash = 150;
            Act(Op.Gun);
            Check(player.ammo == 12 && game.cash == 0, "shotgun purchase");
            Place(V.zero);
            Dusk();
            game.bear = V.forward * 12;
            Act(Op.Attack);
            Check(game.bossHP == 136 && player.ammo == 11, "intact armour blocks shot");
            Act(Op.Flash);
            Act(Op.Flash);
            Check(game.stun > 4 && player.flashes == 2, "flash exposes briefly, cooldown active");
            for (int i = 0; i < 3; i++)
            {
                game.Step(.38f);
                game.Step(.38f);
                Act(Op.Attack);
            }
            Check(!game.hunting && game.kills == 1 && player.ammo == 8 && game.cash == 180, "bear reward");
            Start();
            Dusk();
            player.tool = 1;
            game.bear = player.p + V.forward * 15;
            game.rest = 6;
            for (int i = 0; i < 13; i++) game.Step(.25f);
            Check(game.stun > 0 && player.charge < 100 && player.flashes == 3, "sustained lamp exposure");
        }

        void Wipe()
        {
            Start();
            Dusk();
            player.hp = 20;
            game.bear = player.p + V.forward * 4;
            game.rest = 0;
            game.Step(.03f);
            Check(game.windup > 0 && player.hp == 20, "attack warning");
            game.windup = .01f;
            game.Step(.03f);
            game.Step(.03f);
            Check(player.Dead && game.state == Result.Wiped && !game.live, "last worker falls");
            Start();
            Dusk();
            game.time = Contract.Length - .001f;
            player.hp=0;
            game.Step(.02f);
            Check(player.Dead && game.state == Result.Wiped,"dawn must not rescue a wiped crew");
        }

        void Settlement()
        {
            Start();
            Place(Contract.Dock);
            Act(Op.Deposit);
            Check(game.paid == 90 && game.cash == 0, "partial debt payment");
            game.cash = game.target - game.paid + 45;
            Act(Op.Deposit);
            Act(Op.Deposit);
            Check(game.paid == game.target && game.cash == 45, "no debt overpayment");
            for (int i = 0; i < 3; i++) { Dusk(); Dawn(); }
            Check(game.day == 3 && game.state == Result.Evacuation && game.live, "freighter after third night");
            Place(Contract.Pier);
            Act(Op.Use);
            Check(game.state == Result.Escaped && !game.live, "paid crew boards");
            Start();
            game.day = 3;
            Dawn();
            Place(Contract.Pier);
            Act(Op.Use);
            game.time = 89.95f;
            game.Step(.02f);
            Check(game.state == Result.Evacuation, "unpaid crew cannot board early");
            game.Step(.04f);
            Check(game.state == Result.Defaulted && !game.live, "missed 90-second deadline");
        }
    }
}
