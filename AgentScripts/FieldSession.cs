using System;
using UnityEngine;
using System.Reflection;
using V=UnityEngine.Vector3;

// Run only in the isolated batch editor. Exercises live models and controllers without capture.
public static class FieldSession
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run()
    {
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Run in hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var render=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var map=typeof(Shift).GetMethod("MakeSurvey",BindingFlags.Static|BindingFlags.NonPublic);
        var chart=(Texture2D)map.Invoke(null,null);
        if(!chart||chart.width!=600||chart.height!=600)throw new Exception("Map");
        UnityEngine.Object.Destroy(chart);
        var body=((CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift))[0];
        var kit=(HandArt)typeof(Shift).GetField("hands",Hidden).GetValue(shift);
        shift.StartContract(0);
        var c=shift.game;var p=c.crew[0];
        void Tick(int frames){
            for(int j=0;j<frames;j++){
                c.Step(.04f);
                render.Invoke(shift,new object[]{.04f});
            }
        }
        void Place(V pos){
            body.enabled=false;p.p=pos+V.up*.11f;p.fall=0;
            body.transform.position=p.p;body.enabled=true;
            c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
            Tick(6);
            if((pos-p.p).sqrMagnitude>.08f)throw new Exception("Cannot stand at "+pos+", now at "+p.p);
        }
        Tick(6);
        c.InputFor(0,0,1,0,0,false,0,Contract.ActionId.None);
        // The briefing line moved south so six workers can see both bays.
        Tick(Mathf.CeilToInt((13-Contract.Spawn(0).z)/(5.25f*.04f)));
        c.InputFor(0,0,0,0,0,false,0,Contract.ActionId.None);
        if(p.p.z<12.6f)throw new Exception("Blocked by camp entrance "+p.p);
        Place(c.map.nodes[0].p-V.forward*1.72f);
        c.InputFor(0,0,0,0,0,false,4,Contract.ActionId.Use,true);
        Tick(53);
        if(p.load[1]!=1)throw new Exception("Tap");
        Place(Contract.Shed+V.right*1.58f);p.yaw=-90;
        c.Do(0,Contract.ActionId.Sell);c.Do(0,Contract.ActionId.Sell);c.Do(0,Contract.ActionId.Gun);
        if(c.cash!=135||p.shellGun)throw new Exception("Insufficient funds");
        c.cash+=15;c.Do(0,Contract.ActionId.Gun);
        if(p.ammo!=12||c.cash!=0)throw new Exception("Starter economy");
        c.cash=310;c.Do(0,Contract.ActionId.Rifle);
        for(int i=0;i<8;i++){
            c.InputFor(0,0,0,0,0,false,i,Contract.ActionId.None);
            Tick(8);
            if(p.tool!=i||!kit.root.gameObject.activeSelf||!float.IsFinite(kit.Muzzle.x))
                throw new Exception("Missing equipment "+i);
        }
        c.InputFor(0,0,0,0,0,false,3,Contract.ActionId.None,false,true);Tick(7);
        if(shift.eye.fieldOfView!=23||kit.root.gameObject.activeSelf)throw new Exception("Scope");
        c.InputFor(0,0,0,0,0,false,3,Contract.ActionId.None);Tick(8);
        if(shift.eye.fieldOfView!=68||!kit.root.gameObject.activeSelf)throw new Exception("Return from scope");
        for(int i=0;i<16;i++){
            c.InitHorrors();
            Place(District.Camps[i]-V.forward*1.65f);
            if(c.Locker(p)!=i)throw new Exception("Locker index "+i);
        }
        for(int i=0;i<6;i++)for(int j=0;j<2;j++){
            c.InitHorrors();
            Place(District.Sites[i]+Outposts.Approach(i,j));
            if(Contract.HasWorkshop(i)){
                SitePath.Run(c,i,j,(op,n)=>c.InputFor(0,0,0,0,0,false,n,op),Tick,.04f);
                continue;
            }
            c.InputFor(0,0,0,0,0,false,Math.Max(0,Contract.JobTool(i,j)),Contract.ActionId.Use,true);
            Tick(90);
            if(c.stations[i]!=j+1)throw new Exception("Station "+i+" / "+j);
        }
        Place(V.zero);c.time=Contract.Dusk-.01f;Tick(5);
        if(!c.hunting||!c.night||c.bossHP!=4800)throw new Exception("Dusk");
        c.day=3;c.time=Contract.Length-.01f;Tick(135);
        Place(Contract.RampScale);p.haul=c.target;p.cargo=1;p.load[0]=1;
        c.Do(0,Contract.ActionId.Use);c.Do(0,Contract.ActionId.Launch);Tick(129);
        c.Do(0,Contract.ActionId.Evacuate);
        if(c.state!=Contract.Result.Escaped)throw new Exception("Escape");
        return "PASS live scene. Spawn to gate, tap, supply, eight models, optics, 16 clearings, 12 panels, hunt and boarding.";
    }
}
