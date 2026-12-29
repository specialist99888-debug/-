#if UNITY_EDITOR
using System;
using UnityEngine;
using Op=Contract.ActionId;

// Shared route for the edit/play suites. Every change goes through normal
// input, including a networked version that uses CrewLoopback.Submit.
public static class SitePath
{
    public static void Run(Contract c,int site,int phase,Action<Op,int> send,Action<int> tick,float step=.05f){
        void Wait(float seconds)=>tick(Mathf.CeilToInt(seconds/step));
        if(site==0){
            Wait(.51f);
            if(phase==0){
                send(Op.Use,0);
                if(c.mill.pin!=0||c.stations[0]!=0)throw new Exception("Mill spanner required");
                for(int n=0;n<6&&c.mill.pin!=c.PinGoal;n++){send(Op.Use,5);Wait(.39f);}
                send(Op.AltUse,5);Wait(.51f);
            }else{
                for(int n=0;n<Contract.Turns;n++){
                    send(Op.Use,0);
                    if(c.mill.cranks!=n+1&&c.mill.boxes==0){
                        var p=c.crew[0];
                        throw new Exception($"Silent turn {n+1} {c.mill.cranks}, t={c.time}, cool={p.cool}, life={p.hp}, task={p.task}, live={c.live}, threat={c.Danger(p)}, fixture={c.FixtureAt(p)}, blocked={c.Knocked(0)}, pulse={c.mill.pulse}, pos={p.p}");
                    }
                    if(n+1<Contract.Turns)Wait(Contract.Stroke-.67f);
                }
            }
        }
        if(site==1){
            Wait(.51f);
            if(phase==0){
                send(Op.Use,0);Wait(.82f);
                if(!c.DrawerOpen(1)||!c.Knows(1))throw new Exception("No photo");
            }else{
                for(int i=0;i<2;i++){
                    int code=c.Combination(i);
                    for(int j=0;j<code;j++){send(Op.Use,0);Wait(.32f);}
                    send(Op.AltUse,0);Wait(.37f);
                    if(c.tide.accepted!=i+1)throw new Exception("Wrong photo code "+c.PhotoHint+" / "+i);
                }
            }
        }
        if(site==2){
            Wait(.51f);
            if(phase==0){
                send(Op.Use,0);
                if(c.pit.fuse!=0||c.pit.bridged!=0)throw new Exception("Fuse spanner required");
                for(int k=0;k<3;k++){
                    for(int i=0;i<4&&c.pit.fuse!=c.FuseOrder(k);i++){send(Op.Use,5);Wait(.44f);}
                    send(Op.AltUse,5);Wait(.49f);
                }
            }else{
                send(Op.Use,0);Wait(Contract.TravelTime+2.01f);
                if(!c.pit.bottom||c.pit.Busy)throw new Exception("Cage not docked at the lower floor");
            }
        }
        if(c.stations[site]!=phase+1)throw new Exception("Visit "+site+"/"+phase+" failed, mill "+c.mill.pin+"/"+c.PinGoal+", turns "+c.mill.cranks);
    }
}

// Small scene driver shared between the site play tests. Placement uses
// live colliders. Commands from seat 1 always travel over the input codec.
public sealed class SiteTrial
{
    const System.Reflection.BindingFlags Hidden=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    public Shift scene;
    public Contract c;
    readonly CharacterController[] bodies;
    readonly System.Reflection.MethodInfo redraw;
    public int checks,steps;
    public string Name;
    public SiteTrial(string name,int people=2){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Run in hidden Play mode");
        scene=UnityEngine.Object.FindFirstObjectByType<Shift>();
        bodies=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(scene);
        redraw=typeof(Shift).GetMethod("RenderWorld",Hidden);
        Name=name;Begin(people);
    }
    public void Begin(int people=2){
        scene.StartContract(0);c=scene.game;
        for(int i=1;i<people;i++)c.Add(i,"Смена "+i);
        Draw();Tick(4);
    }
    public void Draw(){redraw.Invoke(scene,new object[]{.04f});Physics.SyncTransforms();}
    public void Check(bool good,string reason,int id=0){
        var p=c.crew[id];
        if(!good)throw new Exception($"{Name} [{checks}] {reason}, pos={p.p}, hp={p.hp}, fix={c.FixtureAt(p)}, t={c.time}, state={c.state}, danger={c.Danger(p)}, task={p.task}");
        checks++;
    }
    public void Tick(int n){
        for(int i=0;i<n;i++){c.Step(.04f);steps++;}
    }
    public void Wait(float seconds)=>Tick(Mathf.CeilToInt(seconds*25));
    public void Move(int id,Vector3 at,float yaw=0,float pitch=0){
        var p=c.crew[id];var body=bodies[id];
        body.enabled=false;p.p=at+Vector3.up*.067f;
        p.speed=p.fall=p.move=p.strafe=0;p.sprint=false;p.pitch=pitch;p.yaw=yaw;p.holding=false;
        body.transform.position=p.p;body.enabled=true;
        c.map.PhysicsNear(c.crew);Draw();Tick(5);
        Check((p.p-at).sqrMagnitude<.151f,"Blocked at "+at,id);
    }
    public void Send(int id,Op op,int tool=-1,float walk=0,bool hold=false){
        var p=c.crew[id];
        if(id==0)c.InputFor(0,0,walk,p.yaw,p.pitch,false,tool,op,hold);
        else c.ReadInput(id,Contract.Command(0,walk,p.yaw,p.pitch,false,tool,op,hold));
    }
    public Contract Replica(){
        byte[] bytes=c.Snapshot();
        using var r=new System.IO.BinaryReader(new System.IO.MemoryStream(bytes));
        var m=new Contract(c.map,new CharacterController[6]);r.ReadByte();m.ReadSnapshot(r);
        Check(r.BaseStream.Position==bytes.Length,"unread site bytes");
        Check(m.drawers==c.drawers&&m.emptiedDrawers==c.emptiedDrawers&&m.instructions==c.instructions,"log replica");
        return m;
    }
    public void Drawer(int site){
        var p=c.crew[0];var g=c.crew[1];var at=c.ServiceDesk(site)-Vector3.forward*1.82f;
        int meds=c.meds,value=p.haul+g.haul;
        Move(0,at-Vector3.right*.41f,9,23);
        Move(1,at+Vector3.right*.41f,-9,23);
        Check(c.FixtureAt(p)==Contract.Fixture.Drawer&&c.FixtureAt(g)==Contract.Fixture.Drawer,"drawer access");
        Send(1,Op.Use);Send(0,Op.Use);Wait(.24f);Draw();
        Check(c.Knows(site)&&c.DrawerOpen(site)&&!c.DrawerLooted(site),"read before take");
        Replica();Wait(.49f);
        Send(1,Op.Use);Send(0,Op.Use);Wait(.76f);Draw();
        Check(c.DrawerLooted(site)&&value+c.DrawerPrice(site)==p.haul+g.haul&&c.meds==meds+1,"single drawer claim");
        Replica();
    }
}
#endif
