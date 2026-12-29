using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class StrokeTests {
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Needs hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var art=(HandArt)typeof(Shift).GetField("hands",hidden).GetValue(shift);
        var hands=(Transform[])typeof(HandArt).GetField("grasp",hidden).GetValue(art);
        var baseGlove=(Transform[])typeof(HandArt).GetField("buttHand",hidden).GetValue(art);
        var tools=(Transform[])typeof(HandArt).GetField("tools",hidden).GetValue(art);
        var straps=(V[])typeof(HandArt).GetField("buttSocket",hidden).GetValue(art);
        var crew=((WorkerArt[])typeof(Shift).GetField("workers",hidden).GetValue(shift))[1];
        var gloves=(Transform[])typeof(WorkerArt).GetField("fist",hidden).GetValue(crew);
        var equipment=(Transform[])typeof(WorkerArt).GetField("equipment",hidden).GetValue(crew);
        var head=(Transform)typeof(WorkerArt).GetField("head",hidden).GetValue(crew);
        var lower=typeof(HandArt).GetMethod("Lower",BindingFlags.Static|BindingFlags.NonPublic);
        var upper=typeof(HandArt).GetMethod("Upper",BindingFlags.Static|BindingFlags.NonPublic);
        int checks=0;
        float tightest=2,widest=0,helmet=4;
        void Check(bool good,string text){
            if(!good)throw new Exception(text);
            checks++;
        }
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        art.Focus(null);
        foreach(int slot in new[]{0,6}){
            p.tool=slot;
            var anchor=(V)lower.Invoke(null,new object[]{slot});
            var top=(V)upper.Invoke(null,new object[]{slot,0f});
            object l=typeof(HandArt).GetField("left",hidden).GetValue(art);
            Transform sleeve=(Transform)l.GetType().GetField("sleeve").GetValue(l);
            foreach(float distance in new[]{.72f,1.12f,1.36f}){
                crew.Focus(crew.root.TransformPoint(0,slot==0?1.17f:1.04f,distance));
                for(int i=0;i<101;i++){
                    float t=i/100f,time=t*ToolStroke.Period(slot);
                    var work=new Contract.HandPose(Contract.Gesture.Idle,t,time,true);
                    art.Pose(time,0,slot,ToolStroke.Bite(t),false,p,work);
                    crew.Pose(time,.06f,slot,false,false,p,work);
                    V u=(V)upper.Invoke(null,new object[]{slot,t});
                    V axis=(top-anchor).normalized;
                    float d=V.Distance(u,anchor);
                    Check(d>.15f&&d<.41f&&V.Cross(axis,u-anchor).sqrMagnitude<1e-8,"crossed wrists");
                    tightest=Mathf.Min(tightest,d);widest=Mathf.Max(widest,d);
                    Check(V.Distance(baseGlove[slot].localPosition,anchor)<.00001f&&V.Distance(hands[slot].localPosition+top,u)<.00001f,"grip drift");
                    Check(sleeve.gameObject.activeSelf&&V.Distance(sleeve.TransformPoint(V.forward),baseGlove[slot].TransformPoint(straps[slot]))<.0002f,"detached rear wrist");
                    for(int j=0;j<2;j++)Check(gloves[j].gameObject.activeSelf&&V.Distance(gloves[j].position,equipment[slot].TransformPoint(j==0?anchor:u))<.0002f,"outside hand");
                    for(int k=0;k<8;k++){
                        V onHandle=equipment[slot].TransformPoint(anchor+axis*(k*.081f));
                        float gap=V.Distance(head.position,onHandle);helmet=Mathf.Min(helmet,gap);
                        Check(gap>.282f,"through head "+slot+" phase "+t+" d="+distance+" gap="+gap);
                    }
                }
            }
            p.task=-1;p.cool=0;p.p=new V(0,.06f,0);p.stroke=Contract.SwingKind.Rest;
            c.Do(0,Contract.ActionId.Attack);
            Check(p.stroke==Contract.SwingKind.Free,"missing free swing");
            c.InputFor(0,0,0,0,0,false,5,Contract.ActionId.None);
            Check(p.stroke==Contract.SwingKind.Rest,"weapon switch must cancel strike");
        }
        Check(widest-tightest>.236f,"insufficient leading hand travel");
        shift.StartContract(0);
        return $"PASS {checks} checks. 606 poses, spacing {tightest:F3}-{widest:F3}, head clearance {helmet:F3}";
    }
}
