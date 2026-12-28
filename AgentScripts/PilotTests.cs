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
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        c.day=3;c.time=Contract.Length-.01f;c.paid=c.target;
        c.stations[0]=c.stations[1]=c.stations[2]=2;
        for(int i=0;i<140;i++)c.Step(.04f);
        render.Invoke(shift,new object[]{0f});Physics.SyncTransforms();
        if(!c.Landed||!root.gameObject.activeInHierarchy)throw new Exception("No arrival");
        var head=(Transform)pilot.GetType().GetField("head",Hidden).GetValue(pilot);
        var hand=(Transform)pilot.GetType().GetField("chinHand",Hidden).GetValue(pilot);
        int n=0;
        var audit=new StringBuilder();bool good=true;
        var filters=root.GetComponentsInChildren<MeshFilter>(true);
        if(!Array.Exists(filters,f=>f.name=="Левая рука")||!Array.Exists(filters,f=>f.name=="Правая рука"))throw new Exception("Both hands required");
        foreach(var f in filters){
            if(!f.sharedMesh.isReadable)throw new Exception("Read access limited to batch mode");
            var pts=f.sharedMesh.vertices;
            float elbow=10,min=10,max=0,deck=100,side=1000,board=100,far=100;
            V point=default;
            for(int j=0;j<20;j++){
                var eye=new V(Mathf.Sin(j*.55f)*1.8f,4.87f,-25.34f-Contract.Cabin);
                pose.Invoke(pilot,new object[]{j*.27f,.09f,eye,j%7<4});
                var m=f.transform.localToWorldMatrix;
                var local=head.worldToLocalMatrix;
                float upper=-1;
                float low=100;
                foreach(var v in pts){
                    V w=m.MultiplyPoint3x4(v);
                    if(f.transform==hand)upper=Mathf.Max(upper,local.MultiplyPoint3x4(w).y);
                    deck=Mathf.Min(deck,w.y);
                    if(w.z>=-26.44f-Contract.Cabin&&w.z<=-26.326f-Contract.Cabin&&Mathf.Abs(w.x)>.21f)elbow=Mathf.Min(elbow,w.y-4.215f);
                    far=Mathf.Min(far,w.z+27.73f+Contract.Cabin);
                    if(w.y<4.215f)side=Mathf.Min(side,.5195f-Mathf.Abs(w.x));
                    if(w.z>=-26.514f-Contract.Cabin||Mathf.Abs(w.x)>=.5195f){
                        low=Mathf.Min(low,w.y-4.215f);
                        if(board>w.y-4.215f){board=w.y-4.215f;point=w;}
                    }
                }
                if(f.transform==hand){
                    V cheek=local.MultiplyPoint3x4(hand.position);
                    if(upper>.086f||Mathf.Abs(cheek.x-.0596f)>.001f||Mathf.Abs(cheek.y-.0577f)>.001f||low<.225f){
                        good=false;audit.AppendLine($"Cheek {cheek:F4} top {upper:F4} deck {low:F4}");
                    }
                }
                min=Mathf.Min(min,low);max=Mathf.Max(max,low);n+=pts.Length;
            }
            bool palm=f.name=="Левая рука";
            bool cuff=f.name=="Правый рукав"||f.name=="Левый рукав";
            bool ok=deck>=3.203f&&side>0&&far>0&&board>=-.0005f&&(!palm||max<.003f)&&(!cuff||elbow<.011f);
            if(f.name.EndsWith("ботинок")&&deck>3.207f)ok=false;
            if(!ok||deck<4.3f)audit.AppendLine($"{ok} {f.name} Y={deck:F4} table={min:F4}..{max:F4} cuff={elbow:F4} point={point:F4} side={side:F4} rear={far:F4}");
            good&=ok;
        }
        var body=root.GetComponentInChildren<SkinnedMeshRenderer>();
        if(body==null||body.bones.Length!=4||body.sharedMesh.vertexCount<60000)throw new Exception("Missing pilot rig");
        var baked=new Mesh();
        float ground=20f,clearance=20f;
        for(int j=0;j<20;j++){
            pose.Invoke(pilot,new object[]{j*.27f,.09f,new V(Mathf.Sin(j*.55f)*1.8f,4.87f,-25.34f-Contract.Cabin),j%7<4});
            body.BakeMesh(baked);
            var matrix=body.transform.localToWorldMatrix;
            foreach(var v in baked.vertices){
                V w=matrix.MultiplyPoint3x4(v);
                ground=Mathf.Min(ground,w.y);
                if(w.z>=-26.514f-Contract.Cabin||Mathf.Abs(w.x)>=.5195f)clearance=Mathf.Min(clearance,w.y-4.215f);
                n++;
            }
        }
        UnityEngine.Object.Destroy(baked);
        audit.AppendLine($"Pilot rig deck {ground:F5} counter {clearance:F5}");
        good&=ground>=3.203f&&ground<3.207f&&clearance>=-.0005f;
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
