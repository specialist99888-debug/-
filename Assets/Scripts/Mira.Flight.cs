using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // All lengths are in centimetres relative to the worktop. The feet and
    // hands have independent contact patches, unaffected by breathing.
    void FlightSuit(){
        const string cloth="312a36",fold="211e28";
        var g=new PilotForm();
        for(int s=-1;s<=1;s+=2){
            float z=s==1?-8.8f:-4;
            g.Sweep(cloth,new(s*9.6f,-6.8f,-7,9.1f,11),new(s*10,-16,-7,11.3f,12),
                new(s*11,-29,z,10.4f,11),new(s*12.3f,-47,z+2,7.3f,7.9f),new(s*13.4f,-57,z,7,7.7f),
                new(s*14,-67,z-1,7.6f,8.6f),new(s*14.3f,-83,z,5.4f,6.3f));
            g.Sweep(Leather,new(s*14,-74,z-1,7.3f,9.1f),new(s*14,-76,z-1,7.6f,9),
                new(s*14,-85,z,6.8f,7.7f),new(s*14,-93,z,6.7f,7.8f));
            g.Ball(new(s*14.8f,-94,z+4),7.1f,5.2f,13.3f,"4e3027");
            g.Ball(new(s*14.8f,-99,z+4),7.6f,2.1f,13.8f,Ink,0,20);
        }
        // Rounded trouser yoke. The rear projects behind the waistband and
        // folds into the thighs. The front stops short of the oak counter.
        V[] shape={new(9.7f,15.92f,6),new(6.7f,17.92f,3.83f),new(3.21f,19.24f,.46f),
            new(-1.6f,22.64f,-3.18f),new(-7,24.27f,-5.65f),new(-13.04f,24.84f,-5.52f),
            new(-17.55f,24.1f,-4.05f),new(-22.3f,22.5f,-3.82f),new(-26.74f,18.3f,-3.87f)};
        V[] form={new(11.6f,12),new(13.45f,13.07f),new(14.86f,14.23f),new(17,17.96f),new(18.41f,20.78f),
            new(17.67f,21.83f),new(15.98f,20.04f),new(15.04f,16.76f),new(12,13)};
        V Seat(float t,float u,float rise=0){
            float a=u*2*Mathf.PI,x=Mathf.Sin(a),z=Mathf.Cos(a);
            V q=PilotForm.Curve(shape,t),r=PilotForm.Curve(form,t);
            float dart=Mathf.Exp(-x*x*54)*Mathf.Exp(-16*(t-.62f)*(t-.62f))*1.41f;
            return new V((q.y+rise)*x,q.x,z*(rise+(z>=0?r.x:r.y-dart))+q.z);
        }
        g.Patch(68,40,(t,u)=>Seat(t,u),(t,u)=>{
            float side=Mathf.Min(u,1-u);
            return Geo.C(t>.83f?"211d27":side>.47f?"302632":side>.265f?"413242":"392d3b");
        });
        for(int s=-1;s<=1;s+=2){
            // Curved flat-felled seams, with the pocket following the hip.
            g.Patch(32,2,(t,u)=>Seat(.121f+t*.71f,s*(.205f-.02f*Mathf.Sin(3*t)+u*.0053f),.13f),
                (t,u)=>Geo.C(fold),false);
            g.Patch(21,8,(t,u)=>Seat(.341f+.185f*t+.05f*u,s*(.283f+.104f*u),.3f),(t,u)=>Geo.C("4d3940"),false);
            g.Patch(21,2,(t,u)=>Seat(.34f+.012f*t+.05f*u,s*(.283f+.104f*u),.36f),(t,u)=>Geo.C("94634a"),false);
            g.Ball(Seat(.371f,.291f*s,.43f),.43f,.43f,.43f,"ca8b50",0,10);
            g.Patch(22,2,(t,u)=>Seat(.252f+u*.013f+.099f*t,s*(.047f+.133f*t),.17f),(t,u)=>Geo.C(fold),false);
        }
        V Belt(float t,float u,float pad)=>Seat(.124f+.148f*t+.046f*Mathf.Cos(2*Mathf.PI*u),u,pad);
        g.Patch(68,12,(t,u)=>Belt(t,u,.55f),(t,u)=>Geo.C(t<.11f||t>.89f?"542819":"8f4122"));
        for(int k=0;k<8;k++){
            float s=(k+.5f)/8;
            g.Patch(6,7,(t,u)=>Belt(t*1.14f-.07f,s+(u-.5f)*.017f,.92f+Mathf.Sin(t*Mathf.PI)*.34f),
                (t,u)=>Geo.C("30222a"),false);
            g.Ball(Belt(.74f,s,1.52f),.3f,.3f,.3f,"c48a45",0,10);
        }
        for(int i=0;i<2;i++)g.Patch(8,5,(t,u)=>Belt(.5f+(t-.5f)*(i==0?.93f:.62f),(u-.5f)*(i==0?.069f:.049f),1.3f+i*.21f),
            (t,u)=>Geo.C(i==0?"cb8440":"462931"),false);
        g.Make(root,"Брюки, ремень и лётные ботинки",V.zero);
    }
    // Each section describes a line of the garment in the atlas, the
    // corresponding physical cross-section and its depth behind the crease.
    void Uniform(){
        var g=new PilotForm();
        V[] border={new(276,712,1011),new(249,678,960),new(228,685,906),new(250,688,847),
            new(264,715,790),new(259,726,708),new(254,741,637),new(269,723,552),
            new(314,694,489),new(385,614,465),new(451,561,437)};
        V[] form={new(3.2f,17.69f,2.24f),new(5.5f,18.27f,4.07f),new(8.42f,18.64f,6.6f),new(11.78f,17.97f,8.43f),
            new(15.22f,18.95f,10.62f),new(20.62f,20.47f,12.92f),new(26.63f,20.92f,14.43f),new(32.4f,20.1f,16.71f),
            new(35.44f,16.5f,17.36f),new(37.14f,10.36f,18.2f),new(39.8f,5.61f,18.98f)};
        V[] depth={new(12.54f,14.51f),new(12.72f,14.52f),new(13.06f,14.7f),new(13.45f,14.29f),
            new(14.71f,13.4f),new(17.2f,13.1f),new(16.6f,12.99f),new(13.21f,12.24f),new(10.03f,10.57f),
            new(7.59f,8.75f),new(5.43f,6.12f)};
        V Torso(float t,float u,float rise=0){
            V q=PilotForm.Curve(form,t),r=PilotForm.Curve(depth,t);
            float a=u*Mathf.PI*2,n=Mathf.Cos(a),x=Mathf.Sin(a);
            float line=Mathf.Exp(-x*x*26);
            float tailoring=Mathf.Exp(-Mathf.Pow((q.x-22.3f)/6.43f,2))*(.93f-2.37f*line);
            return new V(q.y*x+1.01f*t*(1-t)+x*rise,q.x-.82f*x*t,q.z+n*((n>0?r.x+tailoring:r.y)+rise));
        }
        V Print(float t,float u){
            V q=PilotForm.Curve(border,t);
            float a=u*Mathf.PI*2,n=Mathf.Cos(a),x=Mathf.Sin(a);
            float paper=Mathf.Lerp(q.x,q.y,(1+x)*.5f);
            float opacity=Mathf.SmoothStep(0,1,(n-.016f)*6);
            if(q.z>915&&paper>567)opacity*=Mathf.Clamp01((956-q.z)/42);
            if(q.z>987)opacity*=Mathf.Clamp01((1055-q.z)/58);
            if(q.z<533&&paper>412&&paper<610){
                float atNeck=Mathf.SmoothStep(0,1,(534-q.z)*.035f);
                paper=Mathf.Lerp(paper,505f+Mathf.Clamp((paper-505)*.68f,-40,40),atNeck);
            }
            return new V(paper,Mathf.Max(q.z,463),opacity);
        }
        g.Patch(88,56,(t,u)=>Torso(t,u),(t,u)=>{
            float side=Mathf.Min(u,1-u);
            if(t>.77f&&side<.115f)return Geo.C("e98a5e");
            return Geo.C(side>.183f?"9b361e":side>.118f?"ce501c":"31242c");
        },true,Print);
        // Lapels and belt hardware project from the cloth.
        g.Sweep((t,u)=>Color32.Lerp(Geo.C(Skin),Geo.C("963b27"),Mathf.Clamp01((t-.17f)*2.1f)),
            new(.1f,35.28f,18.7f,5.36f,5.7f),new(0,38.94f,19.36f,5.06f,5.32f),
            new(0,42.57f,20.71f,5.32f,5.57f),new(0,46.21f,21.73f,5.13f,5.07f));
        for(int s=-1;s<=1;s+=2){
            g.Sweep("bd4417",new(s*8,29,8,4.9f),new(s*13.84f,32.14f,8.82f,5.48f),
                new(s*12.23f,35.6f,11.2f,5.16f),new(s*7.65f,36.41f,14.61f,4.1f));
            g.Sweep(Jacket,new(s*19.22f,32.62f,12.4f,2.7f),new(s*16.1f,35.22f,13.69f,3.5f),
                new(s*12.41f,36.73f,13.79f,3.44f),new(s*5.77f,37.18f,13.84f,3.11f));
            g.Sweep("292329",new(s*6,38.5f,14,1.97f),new(s*11,36.66f,17.82f,2.46f),
                new(s*13.24f,33.66f,22.41f,1.91f),new(s*14.23f,31.78f,24.11f,.27f));
            g.Line("ff9839",.21f,new(s*17.64f,36.47f,15.6f),new(s*15.21f,38.12f,15.78f),
                new(s*11.37f,39.52f,15.81f),new(s*7.46f,39.58f,14.71f));
            // Hood cords, brass caps and a short seam on the inside of the jacket.
            V tip=Torso(.36f,.164f*s,1.05f);
            g.Line("472124",.133f,Torso(.68f,.125f*s,.38f),Torso(.61f,.133f*s,.41f),
                Torso(.48f,.148f*s,1.01f),tip);
            g.Sweep("ce7632",new(tip+V.up*.3f,.19f),new(tip+V.down*1.77f,.35f),new(tip+V.down*1.94f,.03f));
        }
        g.Make(spine,"Лётный жилет и капюшон",V.zero);
    }
    void Sleeve(int side){
        float s=side;
        var arm=new PilotForm();
        bool left=side==-1;
        V[] print=left?new V[]{new(216,278,517),new(174,245,575),new(121,243,652),new(65,236,733),
            new(31,229,788),new(46,195,823),new(17,186,874),new(49,169,908)}:
            new V[]{new(703,778,520),new(729,839,572),new(730,886,625),new(741,933,689),
            new(766,982,739),new(814,996,791),new(840,999,823),new(849,979,858)};
        V[] path={new(16.88f*s,32.35f,16.58f),new(20.64f*s,31.42f,16.93f),new(23.1f*s,26,19.24f),
            new(26.24f*s,20.77f,22.22f),new(28.18f*s,15.27f,26.86f),new(28.31f*s,10.13f,31.91f),
            new(27.93f*s,8.25f,35),new(26.6f*s,7.95f,37.88f)};
        V[] radius={new(4.3f,4.34f),new(6.51f,6.37f),new(7.37f,7.19f),new(7.88f,7.64f),
            new(8.92f,8.35f),new(8.18f,7.73f),new(8.39f,8.05f),new(7.94f,7.77f)};
        V Arm(float t,float u){
            V c=PilotForm.Curve(path,t),r=PilotForm.Curve(radius,t);
            V ax=V.ProjectOnPlane(V.right,(PilotForm.Curve(path,Mathf.Min(1,t+.018f))-PilotForm.Curve(path,Mathf.Max(0,t-.018f))).normalized).normalized;
            V up=V.Cross(ax,(PilotForm.Curve(path,Mathf.Max(0,t-.018f))-PilotForm.Curve(path,Mathf.Min(1,t+.018f))).normalized);
            float a=2*Mathf.PI*u;
            return c+ax*(r.x*Mathf.Sin(a))+up*(r.y*Mathf.Cos(a));
        }
        // Paint the jacket sleeve with an uninterrupted, woven reflective
        // stripe. A separate embroidered shoulder patch sits above it.
        arm.Patch(48,54,Arm,(t,u)=>Geo.C(t>.62f?"bd3c14":Jacket),true,(t,u)=>{
            var q=PilotForm.Curve(print,t);
            float a=u*2*Mathf.PI,across=.5f+.5f*Mathf.Sin(a);
            float amount=Mathf.SmoothStep(0,1,(t-.467f)*6)*Mathf.SmoothStep(0,1,Mathf.Cos(a)*4.36f);
            return new V(Mathf.Lerp(q.x+9,q.y-11,across),q.z,amount);
        });
        V Wrap(float t,float u,float rise){
            V n=(Arm(t,u)-PilotForm.Curve(path,t)).normalized;
            return Arm(t,u)+n*rise;
        }
        arm.Patch(48,6,(t,u)=>Wrap(.373f+.085f*t,u,.135f),(t,u)=>Geo.C(t<.11f||t>.89f?"d68968":"f1bea0"));
        if(!left){
            // A rounded triangular insignia sewn onto the cylinder. Its own UV
            // chart does not contain any of the shoulder stripe.
            V Point(float x,float y,float lift)=>Wrap(.247f-y*.077f,.058f+.071f*x,lift);
            V Outline(float t,float u){
                float a=u*Mathf.PI*2;
                float r=t*(.87f-.118f*Mathf.Sin(3*a));
                return new V(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
            }
            arm.Patch(36,8,(t,u)=>{V q=Outline(t,u);return Point(q.x,q.y,.22f);},
                (t,u)=>Geo.C(t>.92f?"35212a":"4c2b31"));
            V Stitch(float a,float b)=>Point(a,b,.32f);
            arm.Line("ffad54",.237f,Stitch(-.63f,-.27f),Stitch(-.32f,.11f),Stitch(-.13f,-.085f),
                Stitch(.12f,.28f),Stitch(.59f,-.264f));
        }
        // Roll the last few centimetres of fabric over itself around the
        // forearm, so that the open end is visible from both trays.
        arm.Patch(48,14,(t,u)=>{
            V lip=Arm(.954f,u),c=PilotForm.Curve(path,.954f);
            V ax=(path[7]-path[6]).normalized;
            float a=t*Mathf.PI;
            return V.Lerp(lip,c,.12f-.2f*Mathf.Cos(a))+ax*(.41f+1.66f*Mathf.Sin(a));
        },(t,u)=>Geo.C(t<.19f?"db4816":t<.41f?"fa641c":t<.62f?"c34218":"73211a"));
        arm.Patch(40,8,(t,u)=>V.Lerp(Arm(1,u),path[7]+new V(-1.83f*s,-.97f,1.82f),t),
            (t,u)=>Geo.C(t<.27f?"982910":"592220"));
        V wrist=left?new V(-11.8f,3.41f,50.09f):new V(19.2f,3.61f,55.33f);
        V along=left?new V(.97f,0,.17f).normalized:new V(-.28f,0,.953f).normalized;
        V across=V.Cross(V.up,along);
        V P(float x,float y,float z)=>new V(wrist.x,y,wrist.z)+across*(s*x)+along*z;
        arm.Sweep((t,u)=>Color32.Lerp(Geo.C("ae5036"),Geo.C("ff9f70"),Mathf.Clamp01((t-.05f)*3.2f)),new(s*28,8.5f,33.94f,4.6f),new(s*25.85f,6.52f,38.9f,5.43f,5.09f),
            new(s*(left?21.18f:22.49f),4.76f,left?45.42f:46.72f,4.6f,4.4f),
            new(P(0,4.25f,-4.47f),3.78f,3.18f),new(wrist,3.17f,2.68f));
        arm.Sweep(Ink,new(P(0,4.46f,-2.77f),4.09f,3.29f),new(P(0,4.09f,-1.63f),4.55f,3.72f),
            new(P(0,4.01f,.5f),4.24f,3.66f));
        arm.Sweep(Work,new(P(0,4,-.84f),4.65f,3.91f),new(P(0,3.94f,.42f),4.88f,3.97f),
            new(P(0,3.67f,2.99f),4.25f,3.26f));
        arm.Sweep("f39c18",new(P(0,4.01f,2.3f),4.35f,3.16f),new(P(0,3.5f,3.15f),4.33f,3.04f),
            new(P(0,3.1f,5.57f),4.7f,2.96f),new(P(0,3.1f,7.82f),4.61f,2.4f),new(P(0,2.77f,9.37f),3.94f,1.8f));
        for(int i=0;i<4;i++){
            float x=(i-1.5f)*2.21f;
            float z=15.67f-(i==0?.57f:i==2?.81f:i==3?2.16f:0);
            float tip=x*1.22f;
            arm.Sweep(i%2==0?Work:"ffaa21",new(P(x,3.14f,7.17f),1.31f),new(P(x,3.45f,9.35f),1.26f),
                new(P(x*1.18f,2.81f,z-2.67f),1.18f),new(P(tip,1.12f,z-1.13f),1.14f),
                new(P(tip,.85f,z),.98f),new(P(tip,1,z+.69f),.27f));
            arm.Line("b15118",.108f,P(x-.56f,4.1f,10.1f),P(x,4.53f,10.52f),P(x+.67f,4.14f,10.74f));
        }
        arm.Sweep(Work,new(P(-2.72f,3.02f,3.43f),1.74f),new(P(-4.81f,2.7f,5),1.66f),
            new(P(-6.47f,1.64f,7.32f),1.41f),new(P(-7.3f,1.34f,9.24f),1.27f),new(P(-7.31f,1.14f,10.1f),.5f));
                // Reinforced leather on the back of the glove and contrasting seams
        // at the finger joints keep the silhouette readable in low light.
        arm.Patch(18,9,(v,u)=>{
            float angle=(u-.5f)*1.92f,k=Mathf.Sin(v*Mathf.PI);
            float width=3.41f+.86f*k;
            return P(Mathf.Sin(angle)*width,3.17f+3.01f*Mathf.Cos(angle)+.35f*(1-v),3.16f+v*5.13f);
        },(v,u)=>Geo.C(v<.07f||v>.93f||u<.07f||u>.93f?"bb6017":"ffae26"),false);
        for(int j=-1;j<=1;j++){
            float x=2.27f*j;
            arm.Line("b36110",.116f,P(x,4.53f,8.48f),P(x*1.1f,4.1f,10.36f),P(x*1.18f,3.55f,12.14f),
                P(x*1.22f,2.1f,14.05f-Mathf.Abs(j)));
        }
        arm.Line("b05913",.147f,P(-4.71f,3.61f,4.67f),P(-3.87f,4.89f,5.21f),P(-3.1f,5.43f,6.91f));
        arm.Make(root,s==1?"Левая рука":"Правая рука",V.zero,rest:true);
    }
}
