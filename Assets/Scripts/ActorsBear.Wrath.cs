using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Strike=Contract.Instinct;
using UnityEngine;
using static ShiftArt;

public sealed partial class BearArt
{
    // At 25, 55 and 85 rage the resin advances from the wrists to the
    // shoulders and the skull. The vulnerable heart always remains distinct.
    readonly Transform[] plates=new Transform[5];
    static void Plate(Geo g,V foot,V tip,V breadth,V keel){
        V outcrop=V.Lerp(foot,tip,.49f)+keel;
        V a=foot-breadth,b=foot+breadth;
        V c=V.Lerp(b,tip,.563f)+keel*.42f,d=V.Lerp(a,tip,.362f)+keel*.521f;
        g.Tri(a,outcrop,d,"^302639");
        g.Tri(b,c,outcrop,Shadow);
        g.Tri(b,outcrop,a,Hide);
        g.Tri(c,tip,outcrop,"^463044");
        g.Tri(outcrop,tip,d,Pitch);
        g.Tri(a,b,tip,Pitch);
        g.Tri(c,b,tip,Pitch);g.Tri(a,d,tip,Hide);
        V split=V.Lerp(c,outcrop,.711f)+keel*.019f;
        g.Tri(b,split,outcrop+keel*.024f,"822c1e");
        g.Tri(b,split,V.Lerp(split,outcrop,.541f)+keel*.056f,Ember);
        g.Tri(split,tip,V.Lerp(split,outcrop,.289f)+keel*.069f,Ember);
        g.Tri(split,tip*.38f+split*.62f+keel*.139f,V.Lerp(split,outcrop,.266f)+keel*.072f,Hot);
    }
    void Mantle(){
        var crown=new Geo();
        for(int k=0;k<2;k++){
            float s=k*2-1;
            var arm=new Geo();var saddle=new Geo();
            for(int i=0;i<5;i++){
                V a=new V(s*(.611f+.111f*Mathf.Sin(1.7f*i)),.114f-.43f*i,.425f+.057f*i);
                V tip=a+new V(s*(.822f-.059f*i),.851f-.079f*i,.146f);
                Plate(arm,a,tip,new V(.127f*s,-.33f,.281f),new V(s*.211f,.114f,.385f));
                V b=new V((.228f+.119f*i)*s,.649f-.398f*i,1.005f-.129f*i);
                float rise=i==0?1.434f:1.291f-.119f*i;
                Plate(saddle,b,b+new V((.834f+i*.119f)*s,rise,-.41f),
                    new V(s*.205f,-.345f,.166f),new V(s*.156f,.227f,.406f));
                V back=new V(.401f*s,.56f-i*.145f,.551f-i*.419f);
                Plate(saddle,back,back+new V((.866f+i*.093f)*s,1.441f,-.697f),
                    new V(-.322f*s,.071f,.233f),new V(s*.381f,.226f,.001f));
            }
            plates[k]=arm.Make(forearms[k],"Смоляные наручи");
            plates[k+2]=saddle.Make(shoulders[k],"Смоляная броня");
            for(int i=0;i<3;i++){
                V c=new V((.72f+i*.17f)*s,.283f-.226f*i,1.131f-.173f*i);
                Plate(crown,c,c+new V((.882f+.014f*i)*s,.474f-.167f*i,-.232f),
                    new V(.101f*s,-.141f,.092f),new V(.074f*s,.144f,.202f));
            }
            Scar(crown,new V(s*.298f,.621f,1.332f),new V(s*.443f,.88f,1.099f),new V(s*.31f,1.157f,.678f),.048f);
        }
        plates[4]=crown.Make(head,"Венец гнева");
    }
    public void SapPlates(int stage){
        for(int i=0;i<plates.Length;i++){
            bool show=stage>i/2;
            if(plates[i].gameObject.activeSelf!=show)plates[i].gameObject.SetActive(show);
        }
    }
    static float Progress(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    // Keep arm lengths fixed when a paw needs to touch the ground or sweep
    // past the camera. The pole vector points outwards from the shoulder.
    void PlantPaw(int index,V goal,float weight,bool sprint=false){
        Transform arm=shoulders[index],fore=forearms[index];
        float s=index*2-1;
        V hand=sprint?wrists[index].localPosition:new V(s*.21f,-2.17f,.71f);
        V to=root.TransformPoint(goal)-arm.position;
        V dir=to.normalized;
        float a=fore.localPosition.magnitude,b=hand.magnitude;
        float d=Mathf.Clamp(to.magnitude,Mathf.Abs(a-b)+.02f,a+b-.016f);
        float forward=(a*a+d*d-b*b)/(2*d);
        V pole=V.ProjectOnPlane(root.TransformDirection(sprint?new V(s*1.41f,.15f,-.87f):new V(s*1.35f,.036f,-.64f)),dir).normalized;
        V bend=dir*forward+pole*Mathf.Sqrt(Mathf.Max(0,a*a-forward*forward));
        Q q=Q.FromToRotation(fore.position-arm.position,bend)*arm.rotation;
        Q wrist=Q.FromToRotation(q*fore.localRotation*hand,dir*d-bend)*q*fore.localRotation;
        Q initial=fore.rotation;
        arm.rotation=Q.Slerp(arm.rotation,q,weight);
        fore.rotation=Q.Slerp(initial,wrist,weight);
    }
    void Struggle(float time,float ttl){
        float w=Progress(ttl,.01f,.51f);
        float yank=(.5f+.5f*Mathf.Sin(time*5.36f))*w;
        chest.localPosition+=new V(.19f*Mathf.Sin(time*7.1f),-.783f*yank,.426f*yank);
        chest.localRotation*=Q.Euler(12*yank,19*yank-9,-11*yank);
        jaw.localRotation*=Q.Euler(19*yank+7,0,0);
        head.localRotation*=Q.Euler(-22*yank,6,9*yank);
        for(int i=0;i<2;i++)PlantPaw(i,new V((i*2-1)*2.12f,1.44f+yank*.53f,2.4f),w*.84f);
    }
    public void StrikePose(Strike move,float wind,float recovery){
        if(move==Strike.None)return;
        float age=Contract.WindupOf(move)-wind;
        float past=wind>0?0:Contract.RecoveryOf(move)-recovery;
        float strength=Progress(age,0,.457f)*(1-Progress(past,.218f,Contract.RecoveryOf(move)));
        bool swipe=move==Strike.Sweep;
        if(throat.gameObject.activeSelf)throat.gameObject.SetActive(false);
        for(int i=0;i<2;i++){
            bool flare=strength>.26f&&i==(swipe?1:0);
            if(redClaws[i].gameObject.activeSelf!=flare)redClaws[i].gameObject.SetActive(flare);
        }
        // Wind to the right, brace with the opposite leg, then lead with
        // the hips. The palm passes the front as the ground strike resolves.
        if(swipe){
            float draw=Progress(age,.07f,.904f);
            float swipeTime=age+past;
            float thrust=Progress(swipeTime,1.103f,1.616f);
            float step=Progress(swipeTime,.98f,1.464f);
            float twist=31*draw-84*thrust;
            chest.localPosition+=new V(.33f-.49f*thrust,-.41f-1.11f*step,.18f+step*1.14f)*strength;
            chest.localRotation*=Q.Euler((11+22*step)*strength,twist*strength,(9-18*thrust)*strength);
            head.localRotation*=Q.Euler((-3-18*step)*strength,-twist*.79f*strength,(11*thrust-6)*strength);
            jaw.localRotation*=Q.Euler((8+25*step)*strength,0,0);
            legs[0].localRotation*=Q.Euler(-16*strength,0,-6*strength);
            legs[1].localRotation*=Q.Euler(12*draw*strength,0,3*strength);
            V paw=new V(5.946f-9.83f*thrust,3.719f+draw*1.17f-3.57f*step,
                Mathf.Lerp(-.481f,3.75f,thrust)+Mathf.Sin(thrust*Mathf.PI)*4.16f);
            PlantPaw(1,paw,strength);
            PlantPaw(0,new V(-3.17f-step*.4f,1.37f,1.733f-step*1.266f),strength);
        }else{
            float plunge=Progress(age,1.331f,1.84f);
            float charge=Progress(age,.01f,1.162f);
            float drag=Progress(past,.012f,.787f);
            chest.localPosition+=new V(-.218f,.23f*charge-1.445f*plunge,1.319f*plunge)*strength;
            chest.localRotation*=Q.Euler((-7+37*plunge)*strength,(-19+46*plunge)*strength,(-9+16*plunge)*strength);
            head.localRotation*=Q.Euler((14-31*plunge)*strength,(16-31*plunge)*strength,7*strength);
            jaw.localRotation*=Q.Euler((12+17*charge-13*plunge)*strength,0,0);
            legs[0].localRotation*=Q.Euler(-13*plunge*strength,0,0);
            legs[1].localRotation*=Q.Euler(11*plunge*strength,0,0);
            PlantPaw(0,new V(-4.3f+2.864f*plunge,4.173f+3.16f*charge-6.57f*plunge,
                .77f+3.344f*plunge-drag*1.583f),strength);
            PlantPaw(1,new V(3.043f,1.175f,2.117f),strength*.91f);
        }
    }
}
