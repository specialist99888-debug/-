using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class ReplayTests
{
    // Reproducible inputs for the recorded third night. Use the actual
    // generated camp (doorway widths, obstruction layers and light stand).
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Test requires hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(shift);
        var block=new GameObject("Replay light blocker");
        Contract c=null;Contract.Crew p=null;
        int n=0;
        var report=new StringBuilder();
        void Check(bool ok,string s){
            if(!ok)throw new Exception(s+" at "+c.bear+" / "+c.huntingMode+" / "+c.time+" / "+n+" / "+report);
            n++;
        }
        void Begin(V worker,V beast){
            shift.StartContract(0);c=shift.game;p=c.crew[0];
            p.p=District.Ground(worker)+V.up*.09f;p.fall=p.speed=0;
            bodies[0].enabled=false;bodies[0].transform.position=p.p;bodies[0].enabled=true;
            c.day=3;c.time=Contract.Dusk-.01f;
            c.Step(.04f);c.time=Contract.Dusk+2.25f;
            c.flood=c.boosted=true;c.bear=District.Ground(beast);
            c.face=(worker-beast).normalized;c.face.y=0;c.face.Normalize();c.rest=c.stalk=0;
            Physics.SyncTransforms();
        }
        void Aim(Op op){
            V d=c.Heart-(p.p+V.up*1.6f);
            c.InputFor(0,0,0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,-Mathf.Atan2(d.y,Contract.Flat(d))*Mathf.Rad2Deg,false,-1,op);
        }
        try{
            Begin(V.forward*14,V.forward*21);
            var cone=c.SearchCone(out bool on);
            Check(on&&cone.w>12&&cone.w<18,"open doorway reaches chest "+cone);
            var wall=block.AddComponent<BoxCollider>();wall.center=new V(2,4,10);wall.size=new V(10,8,.35f);
            Physics.SyncTransforms();
            cone=c.SearchCone(out on);
            Check(!on&&cone.w<6,"beam and AI stop at the wall "+cone);
            c.rig=true;c.bear=V.forward*17;c.Step(.04f);
            Check(c.stun==0&&c.scorch==0,"no automatic exposure through wall");
            wall.enabled=false;Physics.SyncTransforms();
            c.Step(.04f);
            Check(c.stun>0,"arc fires when the path clears");
            c.bossHP=0;
            Check(!c.TrackingLamp&&!c.InSearchlight&&c.SearchCone(out _)==Vector4.zero,"no tracking a corpse");
            c.bossHP=500;c.bear=V.forward*46;
            Check(!c.InSearchlight&&c.SearchCone(out _).w==Contract.LampRange,"finite throw");
            Begin(V.forward*14,V.forward*21);
            c.ward=8;c.threat=Contract.Threat.Howl;c.brace=.03f;
            c.Step(.04f);
            Check(c.lampTrip>6.9f&&!c.TrackingLamp&&c.charger,"unanswered howl trips optics only");
            using(var r=new BinaryReader(new MemoryStream(c.Snapshot()))){
                r.ReadByte();var m=new Contract(c.map,new CharacterController[6]);m.ReadSnapshot(r);
                Check(m.lampTrip==c.lampTrip&&!m.TrackingLamp,"replicated trip");
            }
            c.Lure(V.forward*42,0);
            for(int j=0;j<180;j++)c.Step(.04f);
            Check(c.lampTrip==0&&c.TrackingLamp,"self-resetting optics");
            Begin(V.forward*14,V.forward*21);c.ward=5;c.threat=Contract.Threat.Howl;c.brace=.79f;
            Aim(Op.Flash);c.Step(.04f);
            Check(c.TrackingLamp&&c.stun>2&&c.threat==Contract.Threat.None,"flash cancels howl during armour");
            c.stun=.02f;c.wound=115;
            V from=c.bear;for(int j=0;j<24;j++)c.Step(.04f);
            Check(Mathf.Abs(c.bear.x-from.x)>2.5f&&c.ward>0,"changes angle after injury "+(c.bear-from));
            Begin(V.forward*14,V.forward*28);
            c.ward=9;
            typeof(Contract).GetField("nextCharge",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,0f);
            for(int k=0;k<36&&!c.rushing;k++)c.Step(.04f);
            Check(c.rushing&&c.ChargeReady>0,"light cannot indefinitely prevent a committed charge");
            // Fully equipped camp with a stationary shooter in each open gate.
            // A dangerous action must arrive before automatic light can loop.
            int contact=0;
            for(int k=0;k<4;k++){
                V direction=Contract.Gate(k).normalized;
                Begin(direction*10.15f,direction*23.5f);
                c.rig=true;
                c.open[k]=true;c.gates[k]=3;
                p.shellGun=true;p.tube=6;p.ammo=42;p.tool=p.weapon=2;
                float closest=100,seconds=0;
                for(int j=0;j<800&&!c.broken&&p.hp==100;j++){
                    if(c.WeakSpot&&p.cool<=0&&p.reload<=0)Aim(p.tube==0?Op.Reload:Op.Attack);
                    else if(p.tube<3&&p.cool<=0&&p.reload<=0)Aim(Op.Reload);
                    else Aim(Op.None);
                    V last=c.bear;
                    c.Step(.04f);seconds+=.04f;
                    if((c.bear-last).magnitude>.8f)Check(false,"jump between waypoints");
                    closest=Mathf.Min(closest,Contract.Flat(p.p-c.bear));
                }
                report.Append(k+"="+seconds.ToString("F1")+"s/"+closest.ToString("F1")+"m/"+(c.broken?"diesel":"hp"+p.hp)+" ");
                if(c.broken||p.hp<100)contact++;
            }
            Check(contact==4,"no safe firing lane");

            Begin(V.zero,V.forward*25);
            c.cash=300;p.shellGun=p.longGun=true;p.tube=6;p.mag=5;
            p.ammo=35;p.rounds=25;p.flashes=5;
            Check(Contract.Quote(p,Op.Ammo,45)==3&&Contract.Quote(p,Op.Cells,45)==15,"prorated prices");
            c.Do(0,Op.Ammo);c.Do(0,Op.Cells);
            Check(c.cash==282&&p.ammo==36&&p.rounds==25&&p.flashes==6,"partial refill");
            int steel=c.steel,boards=c.boards;
            c.Do(0,Op.Ammo);c.Do(0,Op.Cells);c.Do(0,Op.FlarePack);c.Do(0,Op.Shells);
            Check(c.cash==282&&boards==c.boards&&steel==c.steel,"full pouches neither billed nor crafted");
            p.pack=true;c.Do(0,Op.FlarePack);c.Do(0,Op.Shells);
            Check(p.flashes==9&&p.ammo==44&&p.rounds==30&&steel-c.steel==2,"pack extends all limits");
            p.ammo=190;p.rounds=44;p.flashes=17;
            c.Do(0,Op.Ammo);c.Do(0,Op.Cells);
            Check(p.ammo==190&&p.rounds==44&&p.flashes==17&&c.cash==282,"legacy surplus retained");
            c.meds=4;p.hp=5;p.actionTime=0;
            c.Do(0,Op.Bandage);c.Do(0,Op.Bandage);
            Check(c.meds==4&&c.FreeDressings==3&&p.hp==5,"one wrap reserved");
            c.time=33;
            for(int i=0;i<50;i++)c.Step(.04f);
            Check(c.meds==3&&p.hp==47,"bandages cannot stack during one animation");

            // The corpse must break up where it landed, including in its depth pass.
            // Reusing the same rig for the next contract must clear the override.
            var beast=(BearArt)typeof(Shift).GetField("beast",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(shift);
            var torso=beast.root.Find("Hackles");
            var hide=torso.GetComponentInChildren<Renderer>(true);
            var surface=new MaterialPropertyBlock();
            beast.root.SetPositionAndRotation(V.forward*18,Quaternion.identity);
            beast.Pose(1,.82f,true,false,true);
            var prior=torso.localPosition;
            beast.Fall(0);Check((torso.localPosition-prior).sqrMagnitude<.0001f,"blend from charge");
            beast.Fall(3.2f);var rest=torso.localPosition;
            beast.Fall(Contract.BearFallDuration-.59f);
            hide.GetPropertyBlock(surface);
            Check((rest-torso.localPosition).sqrMagnitude<.0001f&&surface.GetVector("_ResinAsh").x>.8f,"no sinking on despawn");
            beast.Pose(0,0,false,false);hide.GetPropertyBlock(surface);
            Check(surface.GetVector("_ResinAsh")==Vector4.zero&&torso.localPosition.y>5,"coat reset next spawn");
        }finally{block.SetActive(false);UnityEngine.Object.Destroy(block);}
        return "PASS "+n+" replay checks. Occlusion, armour, sidestep and lamp recovery. "+report;
    }
}
