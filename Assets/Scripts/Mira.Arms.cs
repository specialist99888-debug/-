using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    void Sleeve(int side){
        float s=side;
        bool left=side==-1;
        V shoulder=V.up*Waist+Quaternion.Euler(fitting?0:Lean,0,fitting?0:3.56f)*new V(s*16.87f,40.58f,.58f);
        if(!fitting&&left){SupportArm(shoulder);return;}
        V cuff=fitting?(left?new V(-28.36f,116.36f,-2.47f):new V(31.58f,119.28f,-1.13f)):new V(24.68f,109.04f,44.62f);
        V elbow=fitting?(left?new V(-29.31f,121.47f,-6.14f):new V(32.21f,124.59f,-4.41f)):new V(s*28.27f,109.71f,36.58f);
        V middle=V.Lerp(shoulder,elbow,.51f)+new V(s*(fitting?.86f:2.88f),0,fitting?-.42f:-1.7f);
        V[] path={shoulder,V.Lerp(shoulder,middle,.262f)+V.right*s*1.1f,middle,
            V.Lerp(middle,elbow,.53f),elbow,V.Lerp(elbow,cuff,.56f)-V.up*(fitting?0:.18f),cuff};
        V[] radii={new(5.96f,6.52f),new(7.68f,8.24f),new(7.79f,8.28f),
            new(9.14f,8.52f),new(9.28f,8.17f),new(8.66f,8.06f),new(8.26f,7.96f)};
        V Arm(float t,float u,float rise=0){
            V c=PilotForm.Curve(path,t),r=PilotForm.Curve(radii,t);
            V tangent=(PilotForm.Curve(path,t+.02f)-PilotForm.Curve(path,t-.02f)).normalized;
            V ax=V.ProjectOnPlane(V.right,tangent).normalized,up=V.Cross(tangent,ax);
            float a=2*Mathf.PI*u,x=Mathf.Sin(a),z=Mathf.Cos(a);
            float ridge=rise+.88f*Bell(t,.502f-.107f*x*s,.038f)
                -.64f*Bell(t,.552f-.098f*x*s,.041f)+1.01f*Bell(t,.629f+.053f*x*s,.032f)
                +.49f*Bell(t,.729f+.046f*z,.028f)+.24f*Bell(t,.26f+.08f*x*s,.035f);
            return c+ax*((r.x+ridge)*x)+up*((r.y+ridge)*z);
        }
        var sleeve=new PilotForm();
        if(!fitting){
            sleeve.Patch(48,20,(t,u)=>Arm(.63f+.37f*t,u),(t,u)=>Paint("bc3912","f76714",.65f-.35f*Bell(t,.56f,.15f)));
        }else{
            sleeve.Patch(48,52,(t,u)=>Arm(t,u),(t,u)=>{
                float phase=t+.107f*s*Mathf.Sin(2*Mathf.PI*u);
                float tone=.84f-.39f*Bell(t,0,.21f)-.29f*Bell(t,.74f,.24f)-.62f*Bell(phase,.55f,.038f)
                    +.27f*Bell(phase,.505f,.026f)-.33f*Bell(t,.694f,.034f);
                return Paint("a82e11","fe6c1b",tone);
            });
            sleeve.Patch(48,6,(t,u)=>Arm(.345f+.082f*t,u,.145f),
                (t,u)=>Geo.C(t<.11f||t>.89f?"dd8c6b":"fcc7a1"));
            // A folded edge catches the light over the dark gathered fabric.
            for(int k=0;k<2;k++){
                float mid=k==0?.528f:.694f;
                V Pleat(float t,float u,float rise){
                    float at=t*.33f-.151f;
                    float bend=k==0?-.098f*Mathf.Sin(at*2*Mathf.PI):.055f*Mathf.Sin(at*2*Mathf.PI);
                    return Arm(mid+bend+.026f*u*Mathf.Sin(t*Mathf.PI),at*s,rise);
                }
                sleeve.Patch(4,26,(t,u)=>Pleat(t,u,.142f),(t,u)=>Geo.C(u<.27f?"ea6d25":"962516"),false);
            }
            sleeve.Patch(4,38,(t,u)=>Arm(.428f+t*.42f,s*(.294f+.009f*u),.106f),(t,u)=>Geo.C("892910"),false);
            if(!left){
                // The cloth rotates as the elbow opens. Resolve each embroidery
                // stitch on the curved sleeve in an upright local frame.
                float patchU=fitting?.023f:.078f;
                V xc=Arm(.235f,patchU+.01f)-Arm(.235f,patchU-.01f);
                V yc=Arm(.245f,patchU)-Arm(.225f,patchU);
                float det=xc.x*yc.y-xc.y*yc.x;
                V Point(float x,float y,float lift){
                    x*=.067f;y*=.068f;
                    float a=(x*yc.y-y*yc.x)/det,b=(y*xc.x-x*xc.y)/det;
                    return Arm(.235f+b,patchU+a,lift);
                }
                V Outline(float t,float u){
                    float a=u*Mathf.PI*2;
                    float r=t*(.87f-.118f*Mathf.Sin(3*a));
                    return new V(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
                }
                sleeve.Patch(36,8,(t,u)=>{V q=Outline(t,u);return Point(q.x,q.y,.22f);},
                    (t,u)=>Geo.C(t>.92f?"35212a":"4c2b31"));
                V Stitch(float a,float b)=>Point(a,b,.36f);
                sleeve.Line("ffad54",.251f,Stitch(-.63f,-.27f),Stitch(-.32f,.11f),Stitch(-.13f,-.085f),
                    Stitch(.12f,.28f),Stitch(.59f,-.264f));
            }
        }

        // Forearm, palm and sleeve meet on shared rings. The cuff does not
        // float when the standing model changes to its counter stance.
        V wrist=fitting?(left?new V(-22.46f,101.27f,11.67f):new V(20.31f,106.27f,11.12f)):
            new V(6.7f,104.65f,57.4f);
        V along=fitting?(left?new V(.662f,-.661f,.312f):new V(-.887f,.149f,.444f)).normalized:
            new V(-.951f,0,.31f).normalized;
        V top=fitting?V.ProjectOnPlane(V.forward,along).normalized:V.up;
        V across=V.Cross(top,along);
        V P(float x,float y,float z){
            float alongHand=fitting&&left?z*.857f:z;
            V p=wrist+top*(y-3.57f)+across*(s*x)+along*alongHand;
            return p;
        }
        V[] forearm={cuff,V.Lerp(cuff,wrist,.189f)-V.up*(fitting?0:.43f),
            V.Lerp(cuff,wrist,.462f)+V.forward*(fitting?0:1.04f)-V.up*(fitting?0:.86f),
            fitting?V.Lerp(cuff,wrist,.72f):P(0,4.2f,-4.47f),wrist,P(0,3.93f,.27f)};
        V[] sizes={new(5.1f,5.25f),new(5.41f,5.17f),new(4.86f,4.4f),new(3.84f,3.32f),new(3.55f,2.7f),new(3.14f,2.68f)};
        V Fore(float t,float u){
            V c=PilotForm.Curve(forearm,t),w=PilotForm.Curve(sizes,t);
            V forward=(PilotForm.Curve(forearm,t+.02f)-PilotForm.Curve(forearm,t-.02f)).normalized;
            V guide=fitting?V.Slerp(V.forward,top,Ease(.023f,.57f,t)):top;
            if(fitting){w.x*=.88f;w.y*=.9f;}
            V a=V.Cross(guide,forward).normalized,b=V.Cross(forward,a);
            float phi=u*2*Mathf.PI;
            return c+a*(w.x*Mathf.Sin(phi))+b*(w.y*Mathf.Cos(phi));
        }
        V Loop(float t,float u){
            V outRing=Arm(1,u),inner=Fore(.057f,u);
            V normal=(outRing-cuff).normalized;
            V tangent=(forearm[1]-cuff).normalized;
            return V.Lerp(outRing,inner,t)+normal*(.68f*Mathf.Sin(t*Mathf.PI))
                +tangent*(1.17f*Mathf.Sin(t*Mathf.PI));
        }
        sleeve.Patch(48,16,Loop,(t,u)=>Geo.C(t<.12f?"fc6923":t<.53f?"c64716":t<.8f?"9b3012":"592022"));
        sleeve.Patch(48,5,(t,u)=>Arm(.883f+.112f*t,u,.24f+.29f*Mathf.Sin(t*Mathf.PI)),
            (t,u)=>Geo.C(t<.22f?"ab3b14":"f5681c"));
        sleeve.Make(root,left?"Правый рукав":"Левый рукав",V.zero,rest:!fitting);
        var fore=new PilotForm();
        fore.Patch(48,22,(t,u)=>Fore(.81f*t,u),(t,u)=>Paint("bc5736","ffa87d",Ease(.03f,.42f,t)));
        fore.Make(root,left?"Правое предплечье":"Левое предплечье",V.zero,rest:!fitting,skin:true);
        var arm=new PilotForm();
        V Band(float t,float u){
            float phi=u*2*Mathf.PI;
            float puff=Mathf.Sin(Mathf.PI*t);
            if(fitting){
                var centre=V.Lerp(V.Lerp(cuff,wrist,.808f),wrist+along*2.99f,t);
                var axis=V.Slerp((wrist-cuff).normalized,along,Ease(.12f,.88f,t));
                var right=V.Cross(top,axis).normalized;
                return centre+right*((4.03f+.51f*puff)*Mathf.Sin(phi))
                    +V.Cross(axis,right)*((3.47f+.25f*puff)*Mathf.Cos(phi));
            }
            return P(s*(4.42f+.45f*puff)*Mathf.Sin(phi),
                4.12f-t*.44f+(3.66f+.18f*puff-.28f*t)*Mathf.Cos(phi),-3.41f+6.53f*t);
        }
        // Close both ends of the cuff around the wrist and the glove.
        arm.Patch(48,4,(t,u)=>V.Lerp(Band(0,u),Fore(fitting?.638f:.647f,u),t), (t,u)=>Geo.C(Ink));
        arm.Patch(48,19,Band,(t,u)=>Geo.C(t<.3f?Ink:t<.4f?"a95511":t>.84f?"d78b16":Work));
        arm.Patch(48,4,(t,u)=>V.Lerp(Band(1,u),P(0,3.54f,3.06f),t),(t,u)=>Geo.C("d78b16"));
        arm.Sweep("f39c18",new(P(0,4.01f,2.3f),4.35f,3.16f),new(P(0,3.5f,3.15f),4.33f,3.04f),
            new(P(0,3.1f,5.57f),4.7f,2.96f),new(P(0,3.1f,7.82f),4.61f,2.4f),new(P(0,2.77f,9.37f),3.94f,1.8f));
        if(fitting&&!left){
            // Fingers curve over the ribbing. Isolated knuckles and a
            // stitched edge follow the same bend as each digit.
            V[] ends={new(8.81f,110.69f,13.67f),new(6.54f,107.19f,14.06f),
                new(7.84f,103.95f,14.37f),new(10.27f,101.23f,13.48f)};
            arm.Sweep(Work,new(P(-2.39f,2.1f,2.52f),1.69f),new(P(-4.12f,1.1f,3.98f),1.44f),new(P(-4.77f,.34f,6.12f),1.26f),new(P(-4.97f,.4f,7.83f),.41f));
            for(int j=0;j<4;j++){
                V a=P((j-1.5f)*2.21f,3.24f,6.42f),b=ends[j];
                V mid=V.Lerp(a,b,.51f)+new V(-.91f,1.12f,1.43f);
                arm.Sweep(j%2==0?Work:"ffaa21",new(a,1.28f),new(V.Lerp(a,mid,.35f),1.25f),new(mid,1.14f),
                    new(V.Lerp(mid,b,.82f),1.08f),new(b,.91f),new(b+(b-mid).normalized*.61f,.21f));
                arm.Line("b06017",.114f,mid+V.up*.97f+V.forward*.21f,mid+V.forward*1.15f,mid-V.up*.94f+V.forward*.31f);
            }
        }else for(int i=0;i<4;i++){
            float x=(i-1.5f)*2.21f;
            float z=15.67f-(i==0?.57f:i==2?.81f:i==3?2.16f:0);
            float tip=x*(fitting?(left?1.03f:1.45f):1.19f);
            arm.Sweep(i%2==0?Work:"ffaa21",new(P(x,3.14f,7.17f),1.31f),new(P(x,3.45f,9.35f),1.26f),
                new(P(x*(fitting?(left?1.013f:1.34f):1.18f),2.81f,z-2.67f),1.18f),new(P(tip,1.12f,z-1.13f),1.14f),
                new(P(tip,fitting&&left?-.48f:.85f,z),.98f),new(P(tip,fitting&&left?-.91f:1,z+.69f),.27f));
            arm.Line("b15118",.108f,P(x-.56f,4.1f,10.1f),P(x,4.53f,10.52f),P(x+.67f,4.14f,10.74f));
        }
        if(!fitting||left)arm.Sweep(Work,new(P(-2.72f,3.02f,3.43f),1.74f),new(P(-4.81f,2.7f,5),1.66f),
            new(P(-6.47f,1.64f,7.32f),1.41f),new(P(-7.3f,1.34f,9.24f),1.27f),new(P(-7.31f,1.14f,10.1f),.5f));
        // Reinforced leather on the back of the glove and contrasting seams
        // at the finger joints keep the silhouette readable in low light.
        arm.Patch(18,9,(v,u)=>{
            float angle=(u-.5f)*1.92f,k=Mathf.Sin(v*Mathf.PI);
            float width=3.41f+.86f*k;
            return P(Mathf.Sin(angle)*width,3.17f+3.01f*Mathf.Cos(angle)+.35f*(1-v),3.16f+v*5.13f);
        },(v,u)=>Geo.C(v<.07f||v>.93f||u<.07f||u>.93f?"bb6017":"ffae26"),false);
        if(!fitting||left)for(int j=-1;j<=1;j++){
            float x=2.27f*j;
            arm.Line("b36110",.116f,P(x,4.53f,8.48f),P(x*1.1f,4.1f,10.36f),P(x*1.18f,3.55f,12.14f),
                P(x*1.22f,2.1f,14.05f-Mathf.Abs(j)));
        }
        if(!fitting||left)arm.Line("b05913",.147f,P(-4.71f,3.61f,4.67f),P(-3.87f,4.89f,5.21f),P(-3.1f,5.43f,6.91f));
        var hand=arm.Make(root,left?"Правая рука":"Левая рука",wrist,rest:!fitting);
        if(!fitting)writingHand=hand;
    }
}
