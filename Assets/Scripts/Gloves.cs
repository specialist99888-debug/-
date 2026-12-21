using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

public sealed partial class HandArt
{
    // One articulated glove for each free hand. The cuff tracks the wrist while
    // the forearm length changes, leaving the elbow just outside the picture.
    sealed class WorkGlove
    {
        public readonly Transform palm,sleeve;
        readonly Transform[] knuckles=new Transform[4],tips=new Transform[4];
        readonly Transform thumb,tip;
        readonly float sign;
        public WorkGlove(Transform parent,bool left)
        {
            sign=left?1:-1;
            var g=new Geo();
            g.Ball(V.zero,new V(.062f,.034f,.064f),Grip,9,6);
            g.Ball(new V(0,-.013f,.004f),new V(.057f,.029f,.056f),GloveShade,9,6);
            g.Rod(-Z*.072f,-Z*.026f,.049f,.052f,GloveShade,9);
            g.Rod(-Z*.055f,-Z*.039f,.055f,.054f,Rust,9);
            Press(g,new V(0,.026f,.002f),new V(.096f,.019f,.062f),.009f,"9e3915",GloveShade);
            for(int i=0;i<4;i++){
                V a=new V(sign*(1.5f-i)*.024f,.037f,-.008f);
                g.Bar(a,a+Z*.032f,.018f,.007f,i<2?"db591b":"c64c14");
                g.Tri(a+new V(-.007f,.005f,0),a+new V(.001f,.005f,.016f),a+new V(.006f,.005f,.007f),GloveShade);
            }
            palm=g.Make(parent,left?"Левая перчатка":"Правая перчатка");
            for(int i=0;i<4;i++){
                float len=i==3?.036f:i==1?.051f:.045f;
                float r=i==3?.0132f:.0152f;
                g=new Geo();
                Knuckle(g,V.zero,Z*len,r);
                g.Rod(Z*(len*.24f),Z*(len*.31f),r*1.04f,r*1.04f,"a13d19",7);
                knuckles[i]=g.Make(palm,"Палец "+i);
                knuckles[i].localPosition=new V(sign*(1.5f-i)*.027f,.003f,.039f-(i==3?.009f:0));
                g=new Geo();Knuckle(g,V.zero,Z*len*.89f,r*.96f);
                g.Ball(new V(0,-.006f,len*.69f),new V(r*.94f,.0095f,len*.45f),"76341c",7,4);
                tips[i]=g.Make(knuckles[i],"Подушечка");tips[i].localPosition=Z*len;
            }
            g=new Geo();Knuckle(g,V.zero,Z*.047f,.022f);
            thumb=g.Make(palm,"Большой палец");
            thumb.localPosition=new V(sign*.039f,-.007f,-.022f);
            g=new Geo();Knuckle(g,V.zero,Z*.047f,.019f);
            tip=g.Make(thumb,"Захват");tip.localPosition=Z*.047f;
            g=new Geo();Sleeve(g,V.zero,Z,1.04f);
            sleeve=g.Make(parent,"Рукав");
            Show(false,false);
        }

        public void Show(bool hand,bool arm){
            if(palm.gameObject.activeSelf!=hand)palm.gameObject.SetActive(hand);
            if(sleeve.gameObject.activeSelf!=arm)sleeve.gameObject.SetActive(arm);
        }
        public void SleeveTo(V wrist,V elbow){
            V delta=wrist-elbow;
            sleeve.localPosition=elbow;
            sleeve.localRotation=Q.LookRotation(delta);
            sleeve.localScale=new V(.97f,.97f,delta.magnitude);
        }
        public void Hold(V pos,Q rot,float curl,float pinch,float point=0,V? elbow=null){
            Show(true,true);
            palm.localPosition=pos;palm.localRotation=rot;
            for(int i=0;i<4;i++){
                float grip=curl*(i==0?1-point:1);
                knuckles[i].localRotation=Q.Euler(6+(58+4*i)*grip,sign*(1.4f-i)*6*(1-grip),0);
                tips[i].localRotation=Q.Euler(7+78*grip,0,0);
            }
            thumb.localRotation=Q.Euler(12+56*pinch,sign*(54-32*pinch),sign*-38);
            tip.localRotation=Q.Euler(8+41*pinch,-sign*(21+9*pinch),0);
            SleeveTo(pos-rot*Z*.052f,elbow??new V(-sign*.31f,-.43f,.118f));
        }
    }

    WorkGlove left,right;
    Transform looseShell,magazine;
    void MakeGloves(){
        left=new WorkGlove(root,true);right=new WorkGlove(root,false);
        var g=new Geo();EquipmentModels.Case(g,true,false);
        looseShell=g.Make(tools[2],"Патрон 12 калибра");looseShell.gameObject.SetActive(false);
        g=new Geo();EquipmentModels.Magazine(g);
        magazine=g.Make(tools[3],"Съёмный магазин");
    }

    static float Smooth(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static float Interval(float a,float b,float c,float d,float t)=>Smooth(a,b,t)*(1-Smooth(c,d,t));
    V InView(V point)=>root.InverseTransformPoint(point);
    public V Chamber=>tools[current].TransformPoint(current==2?new V(.058f,.035f,.063f):new V(-.054f,.027f,-.019f));

    void FirearmPose(int slot,Contract.Crew actor){
        if(slot!=2&&slot!=3){
            right.Show(false,false);left.Show(false,false);return;
        }
        var tool=tools[slot];
        var part=moving[slot];
        bool shell=slot==2;
        float age=actor!=null&&actor.reload>0?actor.ReloadAge:-1;
        float last=actor==null?0:actor.ReloadDuration;
        float shot=actor==null?-1:actor.ShotAge;
        float load=Interval(.0f,shell?.32f:.4f,last-.32f,last,age);
        float extract=shell?Interval(.175f,.31f,.365f,.56f,shot):Interval(.365f,.53f,.62f,.884f,shot);
        float twist=shell?0:Interval(.19f,.346f,.884f,1.001f,shot);
        float cycle=shell?0:Interval(.075f,.28f,.99f,1.21f,shot);
        float supportChange=0;
        if(shell){
            if(age>=0&&actor.reloadStart==0)
                extract=Mathf.Max(extract,Interval(last-.65f,last-.48f,last-.41f,last-.225f,age));
        }else{
            extract=Mathf.Max(extract,Interval(1.935f,2.025f,2.07f,2.154f,age));
            twist=Mathf.Max(twist,Interval(1.818f,1.932f,2.151f,GunTiming.Lock,age));
            cycle=Mathf.Max(cycle,Interval(1.58f,1.864f,2.226f,2.48f,age));
        }
        EquipmentModels.Articulate(part,slot,extract,twist);
        // Roll the whole receiver about the right grip. Never move the player camera.
        Q aim=shell?Q.Euler(-8,-62,-82):Q.Euler(3,-52,-28);
        V sight=shell?new V(.212f,-.032f,.722f):new V(.134f,.037f,.706f);
        V from=wrists.localPosition+wrists.localRotation*tool.localPosition;
        Q rotation=wrists.localRotation*tool.localRotation;
        V anchor=V.Lerp(from,sight,load);
        rotation=Q.Slerp(rotation,aim,load);
        if(!shell&&cycle>0){
            anchor=V.Lerp(anchor,new V(.119f,-.099f,.651f),cycle);
            rotation=Q.Slerp(rotation,Q.Euler(-5,-33,12),cycle);
        }
        wrists.localRotation=rotation*Q.Inverse(tool.localRotation);
        wrists.localPosition=anchor-wrists.localRotation*tool.localPosition;
        right.Show(false,true);
        right.SleeveTo(InView(tool.TransformPoint(new V(.054f,-.121f,-.086f))),new V(.51f,-.43f,.208f));
        V hand=SupportPalm(slot);
        Q fingers=Q.Euler(0,83,159);
        float grip=.72f,pinch=.48f;
        if(shell){
            hand+=part.localPosition;
            float returnAt=last-(actor!=null&&actor.reloadStart==0?.67f:.264f);
            supportChange=Interval(.031f,.302f,returnAt-.124f,returnAt+.07f,age);
            float when=Mathf.Max(0,age-GunTiming.Reach);
            int i=Mathf.FloorToInt(when/GunTiming.Insert);
            float progress=when-i*GunTiming.Insert;
            bool next=age>=GunTiming.Reach&&i<actor.reloadCount;
            float present=next?Interval(.012f,.254f,.401f,.554f,progress):0;
            float push=next?Smooth(.24f,GunTiming.Seat+.029f,progress):0;
            V entry=new V(-.001f,-.101f,.038f);
            V start=Q.Inverse(rotation)*(new V(-.189f,-.52f,.445f)-anchor);
            V cartridge=V.Lerp(start,entry,present);
            looseShell.localPosition=V.Lerp(cartridge,new V(0,-.037f,.155f),push*present);
            looseShell.localRotation=Q.Euler(7*(1-present),-24*(1-present),0);
            V target=cartridge+new V(.066f,-.019f,.031f)+new V(-.012f,.02f,.049f)*push*present;
            hand=V.Lerp(hand,target,supportChange);
            fingers=Q.Slerp(fingers,Q.Inverse(rotation)*Q.Euler(-35,-29,36),supportChange);
            grip=Mathf.Lerp(grip,.39f+.17f*push,supportChange);pinch=Mathf.Lerp(pinch,.55f,supportChange);
            bool visible=next&&progress<GunTiming.Seat+.029f;
            if(looseShell.gameObject.activeSelf!=visible)looseShell.gameObject.SetActive(visible);
        }else{
            // The old magazine drops into a pouch and a fresh one comes up from the left.
            float lower=Smooth(.44f,GunTiming.DropMag,age);
            float lift=Smooth(.91f,1.32f,age);
            float locked=Smooth(1.315f,GunTiming.Latch,age);
            float removed=lower*(1-locked);
            float dock=Interval(.11f,.428f,1.55f,1.84f,age);
            float reach=(1-lift)*removed;
            V off=new V(-.113f*reach,-.165f*removed-.5f*reach,-.152f*reach);
            magazine.localRotation=Q.Euler(5*reach,-21*reach,-19*reach);
            magazine.localPosition=off;
            bool visible=age<.765f||age>.894f;
            if(magazine.gameObject.activeSelf!=visible)magazine.gameObject.SetActive(visible);
            V hold=off+magazine.localRotation*new V(-.065f,-.132f,.12f);
            hand=V.Lerp(hand,hold,dock)-X*.082f*Mathf.Sin(dock*Mathf.PI);
            fingers=Q.Slerp(fingers,Q.Euler(19,87,-102),dock);
            grip=Mathf.Lerp(grip,.74f,dock);
            V knob=part.localPosition+part.localRotation*new V(-.105f,-.057f,-.052f);
            hand=V.Lerp(hand,knob+new V(-.031f,-.032f,-.038f),cycle)-X*.086f*Mathf.Sin(cycle*Mathf.PI);
            fingers=Q.Slerp(fingers,Q.Euler(3,62,-139-27*twist),cycle);
            pinch=Mathf.Lerp(pinch,.75f,cycle);
        }
        left.Hold(InView(tool.TransformPoint(hand)),wrists.localRotation*tool.localRotation*fingers,grip,pinch);
    }
}
