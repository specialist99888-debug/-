using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

// The bulky raincoats hide two joints. The wrists are solved from the handle,
// not from the shoulder animation, including on a moving remote player.
public sealed partial class WorkerArt {
    readonly Transform[] upperArm=new Transform[2], forearm=new Transform[2], fist=new Transform[2];
    V? workSite;
    public void Focus(V? point)=>workSite=point;
    void ToolArms(int i,float side){
        var a=new Geo();
        a.Ball(V.zero,new V(.127f,.128f,.126f),Orange,9,6);
        a.Rod(V.zero,V.forward,.124f,.11f,Orange,9);
        a.Rod(V.forward*.445f,V.forward*.676f,.123f,.12f,Tape,9);
        upperArm[i]=a.Make(body,"Рабочая куртка");
        var b=new Geo();
        b.Rod(V.zero,V.forward,.116f,.089f,Orange,9);
        b.Rod(V.forward*.798f,V.forward*.973f,.101f,.098f,Coal,9);
        b.Rod(V.forward*.82f,V.forward*.87f,.102f,.102f,Rust,9);
        forearm[i]=b.Make(body,"Манжета");
        var e=new Geo();
        e.Ball(V.zero,new V(.115f,.116f,.115f),Rust,9,5);
        e.Make(forearm[i],"Сгиб").localScale=V.one;
        var g=new Geo();
        g.Ball(new V(.038f*side,0,0),new V(.062f,.089f,.079f),Leather,9,6);
        for(int j=0;j<4;j++)g.Rod(new V(-.049f*side,.052f-j*.035f,.023f),new V(.051f*side,.052f-j*.035f,.056f),.022f,.023f,j%2==0?"824725":"904e2c",7);
        g.Rod(new V(.043f*side,.018f,-.062f),new V(-.034f*side,.052f,-.046f),.029f,.024f,"925633",8);
        fist[i]=g.Make(body,"Перчатка");
    }
    void ShowWorkArms(bool fitted){
        if(fist[0].gameObject.activeSelf==fitted&&arms[0].gameObject.activeSelf!=fitted)return;
        for(int i=0;i<2;i++){
            upperArm[i].gameObject.SetActive(fitted);
            forearm[i].gameObject.SetActive(fitted);
            fist[i].gameObject.SetActive(fitted);
            arms[i].gameObject.SetActive(!fitted);
        }
    }
    static void Segment(Transform t,V a,V b){
        V d=b-a;
        t.localPosition=a;t.localRotation=Q.LookRotation(d);
        t.localScale=new V(1,1,d.magnitude);
    }
    void BindArm(int i,V point,Q angle){
        float side=i==0?-1:1;
        V a=arms[i].localPosition,wrist=point+angle*new V(side*.048f,-.021f,-.044f);
        V span=wrist-a;
        V pole=V.ProjectOnPlane(new V(side*.904f,-1,-.28f),span).normalized;
        float reach=Mathf.Max(.323f,span.magnitude*.507f);
        V elbow=a+span*.5f+pole*Mathf.Sqrt(Mathf.Max(.001f,reach*reach-span.sqrMagnitude*.25f));
        Segment(upperArm[i],a,elbow);
        Segment(forearm[i],elbow,wrist);
        forearm[i].GetChild(0).localScale=new V(1,1,1/forearm[i].localScale.z);
        fist[i].localPosition=point;fist[i].localRotation=angle;
    }
    void SwingTool(Transform held,int tool,Contract.Crew actor,Contract.HandPose motion,float bob){
        bool pick=tool==6;
        float age=ToolStroke.Clock(actor,motion);
        float t=ToolStroke.Phase(tool,age),up=ToolStroke.Lift(t),hit=ToolStroke.Bite(t);
        float recoil=Mathf.Sin(Mathf.PI*ToolStroke.Ease(.552f,.68f,t));
        V target=workSite.HasValue?root.InverseTransformPoint(workSite.Value):new V(0,pick?.83f:1.142f,1.093f);
        float standOff=1-ToolStroke.Ease(.71f,1.157f,target.z);
        float sink=(pick?.093f:.041f)*hit;
        var baseRot=body.localRotation;
        body.localRotation*=Q.Euler((pick?11:8)*hit-(pick?11:6)*up-standOff*(pick?9:5)*hit,(pick?11:36)*up-(pick?4:19)*hit,9*up-7*hit);
        head.localRotation=Q.Inverse(body.localRotation)*baseRot*head.localRotation*Q.Euler((pick?12:5)*hit,0,0);
        body.localPosition+=new V(.055f*up-.035f*hit,-sink,.068f*hit-.044f*up-.151f*standOff*hit);
        var ready=HandArt.Edge(new V(.737f,.65f,.24f),new V(-.6f,.2f,.78f));
        var back=pick?HandArt.Edge(new V(.443f,.889f,-.196f),new V(.026f,.462f,.913f))
            :HandArt.Edge(new V(.942f,.329f,-.329f),new V(-.05f,.127f,.955f));
        var edge=pick?HandArt.Edge(new V(.328f,.476f,.871f),new V(-.211f,-.768f,.499f))
            :HandArt.Edge(new V(.368f,.258f,.916f),new V(-.906f,-.167f,.435f));
        edge=Q.AngleAxis(recoil*2.9f,V.right)*edge;
        var rest=new V(-.088f,.892f+bob,.36f);
        var load=pick?new V(.239f,1.402f,.477f):new V(.191f,1.055f,.327f);
        V lower=HandArt.Lower(tool);
        V tip=pick?EquipmentModels.Tips[6]:axePoint;
        var aim=Q.Inverse(HandArt.BitFrame(tool));
        var blade=aim*(tip-lower);
        var desired=new V(pick?.109f:-.036f,pick?.953f:.987f,.556f-.145f*standOff);
        var toward=target-desired;
        if(toward.z>.01f)edge=Q.RotateTowards(edge,Q.FromToRotation(edge*blade,toward)*edge,pick?32:17);
        V contact=target-edge*blade;
        contact.x=Mathf.Clamp(contact.x,-.194f,.133f);
        contact.z=Mathf.Clamp(contact.z,.495f-.154f*standOff,.642f);
        contact.y=Mathf.Clamp(contact.y,.737f,1.121f);
        float power=ToolStroke.Ease(.312f,.537f,t);
        float backToRest=ToolStroke.Ease(.598f,.965f,t);
        float cock=ToolStroke.Ease(0,.32f,t);
        var lever=V.Lerp(V.Lerp(V.Lerp(rest,load,cock),contact,power),rest,backToRest);
        lever.z-=recoil*.034f;
        var orient=Q.Slerp(Q.Slerp(Q.Slerp(ready,back,cock),edge,power),ready,backToRest);
        var rot=Q.Inverse(body.localRotation)*orient;
        held.localRotation=rot*aim;
        held.localPosition=Q.Inverse(body.localRotation)*(lever-body.localPosition)-held.localRotation*lower;
        BindArm(0,held.localPosition+held.localRotation*lower,rot);
        BindArm(1,held.localPosition+held.localRotation*HandArt.Upper(tool,t),rot);
    }
    V axePoint;
}
