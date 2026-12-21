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
        Require(!volume.profile.TryGet<Bloom>(out var bloom)||!bloom.active,"Bloom would spill across tools");
        Require(shift.eye.GetUniversalAdditionalCameraData().stopNaN,"Invalid HDR value guard");
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        art.root.gameObject.SetActive(true);
        for(int slot=0;slot<8;slot++){
            art.Pose(.3f,0,slot,0,false,p);
            for(int i=0;i<8;i++)Require(art.Showing(i)==(i==slot)&&tools[i].gameObject.activeSelf==(i==slot),"Change slot "+slot);
            foreach(Contract.Gesture gesture in Enum.GetValues(typeof(Contract.Gesture))){
                if(gesture==Contract.Gesture.Idle)continue;
                art.Pose(1,0,slot,0,false,p,new Contract.HandPose(gesture,.53f));
                Require(!art.Showing(slot)&&!tools[slot].gameObject.activeSelf,"Wrong tool visible for "+gesture);
                art.Pose(2,0,slot,0,false,p);
            }
        }
        int hits=0;float worst=0;
        for(int k=0;k<5;k++){
            p.task=c.map.nodes.FindIndex(node=>node.kind==k);
            p.tool=c.WorkTool(p.task);p.progress=.77f;
            V centre=c.map.nodes[p.task].p;
            for(int a=0;a<8;a++){
                p.p=District.Ground(centre+Quaternion.Euler(0,45*a,0)*V.back*2.15f);
                V target=c.WorkContact(p).Value;
                V from=p.p+V.up*1.62f;
                lens.SetPositionAndRotation(from,Quaternion.LookRotation(target-from)*Quaternion.Euler(3-a,6-a*2,0));
                art.Focus(target);
                art.Pose(1,0,p.tool,Contract.WorkBeat(p.progress),false,p,c.Hands(0));
                float error=V.Angle(target-from,art.Muzzle-from);
                worst=Mathf.Max(worst,error);
                Require(error<.08f,"Slot "+p.tool+" off by "+error+" degrees");
                hits++;
            }
        }
        shift.StartContract(0);
        return $"PASS {checks} checks. Protected {meshes.Length} view model renderers, 8 tools, 18 free-hand actions. {hits} contacts within {worst:0.000} degrees.";
    }
}
