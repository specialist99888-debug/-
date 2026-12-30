using System;
using UnityEngine;
using System.Reflection;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;

public static class KitTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Needs hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var art=(HandArt)typeof(Shift).GetField("hands",Hidden).GetValue(shift);
        var lens=shift.eye.transform;
        var tools=(Transform[])typeof(HandArt).GetField("tools",Hidden).GetValue(art);
        var hands=(Transform[])typeof(HandArt).GetField("grasp",Hidden).GetValue(art);
        var sockets=(V[])typeof(HandArt).GetField("sleeveSocket",Hidden).GetValue(art);
        var right=typeof(HandArt).GetField("right",Hidden).GetValue(art);
        var arm=(Transform)right.GetType().GetField("sleeve").GetValue(right);
        var palm=(Transform)right.GetType().GetField("palm").GetValue(right);
        int checks=0;
        void Require(bool good,string message){
            if(!good)throw new Exception(message);
            checks++;
        }
        var block=new MaterialPropertyBlock();
        var meshes=art.root.GetComponentsInChildren<MeshRenderer>(true);
        Require(meshes.Length>=35,"View model meshes missing");
        foreach(var part in meshes){
            part.GetPropertyBlock(block);
            Require(block.GetFloat("_Held")==1,part.name+" missing view model shader branch");
            Require(part.shadowCastingMode==ShadowCastingMode.Off,part.name+" casting on the near plane");
        }
        var volume=shift.GetComponent<Volume>();
        Require(volume.profile.TryGet<Bloom>(out var bloom),"No bloom profile");
        float peak=Shader.GetGlobalFloat("_HeldPeak");
        Require(peak>.88f&&peak<1,"Missing or clipped tool colour");
        float softKnee=Mathf.GammaToLinearSpace(bloom.threshold.value)*.5f;
        Require(bloom.threshold.overrideState&&softKnee>peak*peak,"Held tools enter the bloom soft knee");
        Require(bloom.clamp.overrideState&&bloom.clamp.value<=4f,"Unbounded HDR source");
        Require(shift.eye.GetUniversalAdditionalCameraData().stopNaN,"Invalid HDR value guard");
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        art.root.gameObject.SetActive(true);
        int hits=0;float worst=0;
        var pivot=art.root.parent;
        foreach(float angle in new[]{55f,90f,68f}){
        float frame=Mathf.Tan(angle*.5f*Mathf.Deg2Rad)/Mathf.Tan(34*Mathf.Deg2Rad);
        pivot.localScale=new V(frame,frame,1);
        p.task=-1;art.Focus(null);
        for(int slot=0;slot<Contract.ToolCount;slot++){
            art.Pose(.3f,0,slot,0,false,p);
            for(int i=0;i<Contract.ToolCount;i++)Require(art.Showing(i)==(i==slot)&&tools[i].gameObject.activeSelf==(i==slot),"Change slot "+slot);
            for(int j=0;j<9;j++){
                art.Pose(.3f+j*.14f,.8f,slot,j/8f,false,p);
                Require(hands[slot].parent==tools[slot]&&hands[slot].gameObject.activeInHierarchy&&!palm.gameObject.activeSelf,"Duplicate holding hand");
                Require(arm.gameObject.activeSelf&&V.Distance(arm.TransformPoint(V.forward),hands[slot].TransformPoint(sockets[slot]))<.00015f,"Separated sleeve socket");
            }
            if(slot>=1&&slot<=3||slot==Contract.Launcher){
                for(int k=0;k<8;k++){
                    typeof(HandArt).GetField("swap",Hidden).SetValue(art,0f);
                    art.Pose(.3f+k,.8f,slot,0,false,p);
                    float reach=Physics.Raycast(lens.position,lens.forward,out RaycastHit hit,32,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?Mathf.Max(.93f,hit.distance):32;
                    var aim=lens.position+lens.forward*reach;
                    // Measure two points on the rendered barrel. Transform.forward
                    // alone ignores the FOV compensation of the camera-space rig.
                    V along=tools[slot].TransformVector(V.forward);
                    if(angle==68)Require(V.Angle(aim-art.Muzzle,tools[slot].forward)<.045f,"Bore missed reticle "+slot);
                    Require(V.Angle(aim-art.Muzzle,along)<.045f,"Bore at "+angle+" degrees, slot "+slot);
                    Require(Mathf.Abs(V.Dot(lens.up,tools[slot].TransformVector(V.right).normalized))<.001f,"Unwanted cant "+slot);
                }
            }
            foreach(Contract.Gesture gesture in Enum.GetValues(typeof(Contract.Gesture))){
                if(gesture==Contract.Gesture.Idle)continue;
                art.Pose(1,0,slot,0,false,p,new Contract.HandPose(gesture,.53f));
                Require(!art.Showing(slot)&&!tools[slot].gameObject.activeSelf,"Wrong tool visible for "+gesture);
                art.Pose(2,0,slot,0,false,p);
            }
        }
        for(int k=0;k<5;k++){
            p.task=c.map.nodes.FindIndex(node=>node.kind==k);
            p.tool=c.WorkTool(p.task);p.progress=ToolStroke.Active(p.tool)?ToolStroke.Contact(p.tool):.77f;
            V centre=c.map.nodes[p.task].p;
            for(int a=0;a<8;a++){
                p.p=District.Ground(centre+Quaternion.Euler(0,45*a,0)*V.back*2.15f);
                V target=c.WorkContact(p).Value;
                V from=p.p+V.up*1.62f;
                lens.SetPositionAndRotation(from,Quaternion.LookRotation(target-from)*Quaternion.Euler(3-a,6-a*2,0));
                art.Focus(target);
                art.Pose(1,0,p.tool,Contract.WorkBeat(p.progress,p.tool),false,p,c.Hands(0));
                float error=V.Angle(target-from,art.Muzzle-from);
                worst=Mathf.Max(worst,error);
                Require(error<.08f,"Slot "+p.tool+" off by "+error+" degrees");
                hits++;
            }
        }
        }
        shift.StartContract(0);
        return $"PASS {checks} checks. Protected {meshes.Length} view model renderers, {Contract.ToolCount} tools, {Enum.GetValues(typeof(Contract.Gesture)).Length-1} actions, 55/68/90 FOV. {hits} contacts within {worst:0.000} degrees.";
    }
}
