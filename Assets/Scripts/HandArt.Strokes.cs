using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class HandArt {
    // All socket positions are in the same model frame as the ferrule and bit.
    readonly Transform[] buttHand=new Transform[7];
    readonly V[] buttSocket=new V[7];
    internal static V Haft(int tool)=>tool==0?(axeEye-axeHeel).normalized:Y;
    internal static V Lower(int tool)=>tool==0?axeHeel-Haft(0)*.10f:-Y*.253f;
    internal static V Upper(int tool,float phase)=>Lower(tool)+Haft(tool)*(.29f+ToolStroke.Slide(phase));
    internal static Q BitFrame(int tool){
        if(tool==6)return Q.identity;
        V a=Haft(0);
        V across=Q.AngleAxis(25,a)*V.Cross(a,Z).normalized;
        return Q.LookRotation(V.Cross(across,a),a);
    }
    void PivotHands(int tool){
        var leather=new Geo();
        float width=tool==6?.029f:.024f;
        V socket=Wrap(leather,V.zero,Y,X,width,width);
        var hand=buttHand[tool]=leather.Make(tools[tool],"Опора у пятки");
        hand.localRotation=BitFrame(tool)*Q.AngleAxis(-24,Y);
        hand.localPosition=Lower(tool);
        hand.localScale=new V(-1,1,1);
        buttSocket[tool]=socket;
    }

    // Orient the ferrule independently of the grip. The local negative X face
    // must lead the stroke. Projecting on the normal plane fixes its roll.
    internal static Q Edge(V shaft,V bite){
        shaft.Normalize();
        return Q.LookRotation(V.Cross(-bite,shaft),shaft);
    }

    void StrokePose(int tool,Contract.Crew actor,Contract.HandPose motion,V offset,Q turn){
        bool pick=tool==6;
        float age=ToolStroke.Clock(actor,motion);
        float phase=ToolStroke.Phase(tool,age);
        int pass=Mathf.FloorToInt(age/ToolStroke.Period(tool))%3;
        float heft=ToolStroke.Ease(0,.324f,phase);
        float release=Mathf.Clamp01((phase-.322f)/.218f);
        // Slight lag behind the wrists, rapid acceleration through the last
        // third of the cut. Only the return is eased at both ends.
        float cut=release*release*(1.55f-.55f*release);
        float outOfCut=ToolStroke.Ease(.583f,.735f,phase);
        float recover=ToolStroke.Ease(.683f,1,phase);
        float active=heft*(1-recover);
        float kick=Mathf.Sin(Mathf.PI*ToolStroke.Ease(.556f,.688f,phase));
        float angle=pass==1?-8:pass==2?4:0;
        var rest=Edge(pick?new V(.729f,.58f,.39f):new V(.642f,.63f,.44f),new V(-.85f,.2f,.41f));
        V baseRest=new V(.033f,-.242f,.54f)+offset;
        V ready=pick?new V(.104f,-.035f,.447f):new V(.177f,-.147f,.426f);
        var raised=pick?Edge(new V(.377f,.904f,.182f),new V(-.22f,-.15f,1)):
            Edge(new V(.876f,.448f,.233f),new V(-.19f,.04f,1));
        var bite=pick?Edge(new V(.08f,.737f,.686f),new V(-.66f,-.48f,.621f)):
            Edge(new V(.59f,.426f,.722f),new V(-.776f,.071f,.678f));
        bite=Q.AngleAxis(angle,Z)*bite;
        var exit=pick?Edge(new V(.235f,.68f,.708f),new V(-.52f,-.589f,.62f)):
            Edge(new V(.565f,.432f,.72f),new V(-.8f,.088f,.55f));
        var grip=Lower(tool);
        var frame=BitFrame(tool);
        V point=(viewGoal??Z)*(pick?1.187f:1.168f);
        V at=point-(bite*Q.Inverse(frame))*(tips[tool]-grip);
        var rot=Q.Slerp(turn*rest,raised,heft);
        rot=Q.Slerp(rot,bite,cut);
        rot=Q.Slerp(rot,exit,outOfCut);
        rot=Q.Slerp(rot,turn*rest,recover);
        var anchor=V.Lerp(baseRest,ready,heft);
        anchor=V.Lerp(anchor,at,cut);
        anchor=V.Lerp(anchor,pick?new V(-.034f,-.185f,.538f):new V(-.11f,-.201f,.495f),outOfCut);
        anchor=V.Lerp(anchor,baseRest,recover);
        anchor+=new V(pick?.015f:-.018f,.012f,-.024f)*kick;
        rot=Q.AngleAxis(kick*(pick?-2.8f:1.73f),pick?X:Y)*rot;
        Q q=rot*Q.Inverse(frame);
        var model=tools[tool];
        wrists.localRotation=q*Q.Inverse(model.localRotation);
        wrists.localPosition=anchor-q*grip-wrists.localRotation*model.localPosition;
        grasp[tool].localPosition=Haft(tool)*ToolStroke.Slide(phase);
        var rear=buttHand[tool];
        var wrist=InView(rear.TransformPoint(buttSocket[tool]));
        left.Show(false,true);
        left.SleeveTo(wrist,new V(-.429f+.102f*active,-.509f+.043f*active,.119f),.834f);
    }
}
