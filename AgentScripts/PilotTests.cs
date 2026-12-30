using System;
using UnityEngine;
using System.IO;
using System.Text;
using System.Reflection;
using V=UnityEngine.Vector3;

public static class PilotTests {
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Hidden Play mode only");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var render=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var pilot=typeof(Shift).GetField("passenger",Hidden).GetValue(shift);
        var pose=pilot.GetType().GetMethod("Pose");
        var root=(Transform)pilot.GetType().GetField("root",Hidden).GetValue(pilot);
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift);
        // A previous guest was mid-purchase. The next arrival starts at the
        // ledger even if the same renderer was active one frame ago.
        for(int i=0;i<6;i++)pose.Invoke(pilot,new object[]{i*.09f,.09f,root.position+new V(1,1.6f,1.85f),true});
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        c.day=3;c.time=Contract.Length-.01f;c.paid=c.target;
        c.stations[0]=c.stations[1]=c.stations[2]=2;
        for(int i=0;i<140;i++)c.Step(.04f);
        render.Invoke(shift,new object[]{0f});Physics.SyncTransforms();
        if(!c.Landed||!root.gameObject.activeInHierarchy)throw new Exception("No arrival");
        var head=(Transform)pilot.GetType().GetField("head",Hidden).GetValue(pilot);
        var nib=(Transform)pilot.GetType().GetField("nib",Hidden).GetValue(pilot);
        int n=0;
        var audit=new StringBuilder();bool good=true;
        var body=root.GetComponentInChildren<SkinnedMeshRenderer>();
        if(body==null||body.bones.Length!=6||body.sharedMesh.vertexCount<60000)throw new Exception("Missing pilot rig");
        if(body.sharedMaterial.mainTexture.width<2048)throw new Exception("Uniform atlas missing");
        var mesh=body.sharedMesh;
        var groups=mesh.colors32;
        var baked=new Mesh();
        var seen=new bool[8];
        float ground=20f,clearance=20f,furthest=-100f,contact=4f,lift=0,stroke=0;
        float back=100,edge=100,tiltLow=100,tiltHigh=-100;
        V paper=new(.183f,1.011f,.6925f);
        var page=Quaternion.Euler(0,6,0);
        for(int j=0;j<52;j++){
            float time=j*.153f;
            V eye=j<16?V.zero:root.position+new V(Mathf.Sin(j*.55f)*1.8f,1.65f+.23f*Mathf.Cos(j),1.48f);
            pose.Invoke(pilot,new object[]{time,.09f,eye,j>=27&&j<35});
            body.BakeMesh(baked);
            var matrix=root.worldToLocalMatrix*body.transform.localToWorldMatrix;
            float left=20f,right=20f,palm=20f,bottom=20f;
            var verts=baked.vertices;
            for(int i=0;i<verts.Length;i++){
                V sample=matrix.MultiplyPoint3x4(verts[i]);
                int group=groups[i].r;
                if(!float.IsFinite(sample.sqrMagnitude)||group>7)throw new Exception("Invalid skin");
                seen[group]=true;
                ground=Mathf.Min(ground,sample.y);
                back=Mathf.Min(back,sample.z+.915f);
                if(sample.y<1.011f)edge=Mathf.Min(edge,.5195f-Mathf.Abs(sample.x));
                if(sample.z>=.301f||Mathf.Abs(sample.x)>=.5195f){
                    float gap=sample.y-1.011f;
                    clearance=Mathf.Min(clearance,gap);
                    if(group==4)left=Mathf.Min(left,gap);
                    if(group==5)right=Mathf.Min(right,gap);
                    if(group==7)palm=Mathf.Min(palm,gap);
                    V local=page*(sample-paper);
                    if(Mathf.Abs(local.x)<.183f&&Mathf.Abs(local.z)<.0854f)bottom=Mathf.Min(bottom,gap-.024f);
                }
                n++;
            }
            float tilt=head.forward.y;
            tiltLow=Math.Min(tiltLow,tilt);tiltHigh=Math.Max(tiltHigh,tilt);
            V tip=page*(root.InverseTransformPoint(nib.position)-paper);
            if(j==0)contact=tip.y-.024f;
            if(j<16)stroke=Mathf.Max(stroke,tip.x+.115f);
            if(j>25)lift=Mathf.Max(lift,tip.y-.024f);
            furthest=Mathf.Max(furthest,palm);
            bool ok=left<.004f&&right<.004f&&palm<.0085f&&bottom>=-.0008f&&tip.y>=.024f&&
                Mathf.Abs(tip.x)<.173f&&Mathf.Abs(tip.z)<.084f;
            if(!ok||j%10==0)audit.AppendLine($"{ok} t={time:F2} elbows {left:F4}, {right:F4}, palm {palm:F4}, over paper {bottom:F5} nib {tip:F4}");
            good&=ok;
        }
        foreach(bool group in seen)good&=group;
        UnityEngine.Object.Destroy(baked);
        audit.AppendLine($"Pilot rig deck {ground:F5} counter {clearance:F5} back {back:F3} side {edge:F3} hand {furthest:F4}");
        audit.AppendLine($"Writing touches {contact:F4} lifts {lift:F4} writes {stroke:F4} head {tiltLow:F3} to {tiltHigh:F3}");
        good&=ground>=-.001f&&ground<.003f&&clearance>=-.0005f&&back>0&&edge>0;
        good&=contact<.0019f&&stroke>.015f&&lift>.019f&&tiltLow<-.25f&&tiltHigh>-.064f;
        foreach(float x in new[]{-1.85f,-.79f,0f,.9f,1.85f}){
            bodies[0].enabled=false;
            p.p=new V(x,3.257f,-24.52f-Contract.Cabin);p.fall=p.speed=0;bodies[0].transform.position=p.p;
            bodies[0].enabled=true;Physics.SyncTransforms();
            c.InputFor(0,0,1,180,0,true,0,Contract.ActionId.None);
            float high=0,deep=0;
            for(int j=0;j<55;j++){
                if(j==6||j==28)c.Do(0,Contract.ActionId.Jump);
                c.Step(.04f);
                high=Mathf.Max(high,p.p.y);deep=Mathf.Min(deep,p.p.z);
            }
            audit.AppendLine($"jump peak {high:F2} deepest {deep:F2}");
            good&=high>3.64f&&deep>=-25.83f-Contract.Cabin;
            audit.AppendLine("approach "+p.p);
            good&=p.p.z>=-25.82f-Contract.Cabin&&p.p.z< -25.23f-Contract.Cabin&&p.p.y<3.41f&&c.AtCounter(p);
        }
        File.WriteAllText("Logs/PilotCheck.txt",audit.ToString());
        if(!good)throw new Exception("Crew and cabinet clearance failed. See Logs/PilotCheck.txt");
        return "PASS pilot counter, contacts, 5 approaches and "+n+" transformed vertices";
    }
}
