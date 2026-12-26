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
            new(14.71f,13.4f),new(17.47f,13.1f),new(16.82f,12.99f),new(13.21f,12.24f),new(10.03f,10.57f),
            new(7.59f,8.75f),new(5.43f,6.12f)};
        V Torso(float t,float u,float rise=0){
            V q=PilotForm.Curve(form,t),r=PilotForm.Curve(depth,t);
            float a=u*Mathf.PI*2,n=Mathf.Cos(a),x=Mathf.Sin(a);
            float line=Mathf.Exp(-x*x*26);
            float tailoring=Mathf.Exp(-Mathf.Pow((q.x-22.3f)/6.43f,2))*(1.95f-3.85f*line);
            return new V(q.y*x+1.01f*t*(1-t)+x*rise,q.x-.82f*x*t,q.z+n*((n>0?r.x+tailoring:r.y)+rise));
        }
        V Print(float t,float u){
            V q=PilotForm.Curve(border,t);
            float a=u*Mathf.PI*2,n=Mathf.Cos(a),x=Mathf.Sin(a);
            float paper=Mathf.Lerp(q.x,q.y,(1+x)*.5f);
            paper+=Mathf.Exp(-x*x*15)*(.5f*(1020-q.x-q.y));
            float opacity=Mathf.SmoothStep(0,1,(n-.016f)*6);
            if(q.z>915&&paper>567)opacity*=Mathf.Clamp01((956-q.z)/42);
            if(q.z>987)opacity*=Mathf.Clamp01((1055-q.z)/58);
            // The face atlas also contains neck shadows, the original hair
            // and the chain. They have their own geometry here. Keep only the
            // printed canvas on this side of the garment seam.
            if(q.z<695){
                float side=Mathf.Min(u,1-u);
                opacity*=Mathf.SmoothStep(0,1,(side-Gap(t)-.004f)/.026f);
                if(q.z<679)opacity*=Mathf.SmoothStep(0,1,(q.z-625)/54);
                if(side<.116f)opacity*=Mathf.SmoothStep(0,1,(.634f-t)*14);
            }
            return new V(paper,q.z,opacity);
        }
        // Opening and torso use identical boundary samples. At the top the
        // clothing arc closes behind the neck and the skin makes a full ring.
        const float start=.52f;
        float Gap(float t){
            if(t<=start)return 0;
            if(t<.64f)return .079f*Mathf.Pow(Mathf.Max(0,1-Mathf.Pow((.64f-t)/.12f,2)),.8f);
            if(t<.795f)return Mathf.Lerp(.079f,.062f,Mathf.SmoothStep(0,1,(t-.64f)/.155f));
            if(t<.9f)return Mathf.Lerp(.062f,.107f,Mathf.Pow((t-.795f)/.105f,1.58f));
            return Mathf.Lerp(.107f,.5f,Mathf.Pow((t-.9f)/.1f,2));
        }
        float Cloth(float t,float v)=>Mathf.Lerp(Gap(t),1-Gap(t),v);
        g.Patch(96,100,(t,u)=>Torso(t,Cloth(t,u)),(t,u)=>{
            float side=Cloth(t,Mathf.Min(u,1-u));
            return Geo.C(t>.66f&&side<.164f?"392937":t>.78f?"2c222b":side>.183f?"9b361e":side>.118f?"ce501c":"3e303a");
        },false,(t,u)=>Print(t,Cloth(t,u)));
        var skin=new PilotForm();
        var blush=Geo.C("e57d56");var peach=Geo.C("ffab79");var copper=Geo.C("c55d46");
        Color32 Complexion(float t,float x){
            float valley=Mathf.Exp(-x*x*54)*Mathf.Exp(-Mathf.Pow((t-.56f)/.064f,2));
            float warmth=.73f*valley+Mathf.Pow(Mathf.Abs(x),3)*.63f+.12f;
            return Color32.Lerp(Color32.Lerp(peach,blush,warmth),copper,Mathf.SmoothStep(0,1,(t-.817f)*6)*.66f);
        }
        skin.Patch(64,48,(v,u)=>{
            float t=start+.48f*v;
            return Torso(t,Gap(t)*(u*2-1));
        },(v,u)=>Complexion(start+.48f*v,2*u-1),false,(v,u)=>{
            // Sample only the painted skin below the pendant. Fade before
            // the necklace so its cast shadow is never printed a second time.
            float t=start+.48f*v;
            float y=Mathf.Clamp(688-(t-start)*735f,602,688);
            float width=104*Mathf.Pow(Mathf.Max(0,1-Mathf.Pow((y-602)/86f,2)),.77f);
            return new V(509+(2*u-1)*width,y,Mathf.SmoothStep(0,1,(.689f-t)/.069f));
        });
        skin.Patch(64,14,(t,u)=>{
            float a=u*2*Mathf.PI;
            V from=Torso(1,u-.5f);
            V to=new V(-5.21f*Mathf.Sin(a),47.8f,21.82f-5.31f*Mathf.Cos(a));
            return V.Lerp(from,to,t);
        },(t,u)=>Color32.Lerp(Complexion(1,u*2-1),Geo.C("9c3d2c"),Mathf.Clamp01(t*1.73f)));
        skin.Make(spine,"Шея и линия ключиц",V.zero,default,false);
        for(int s=-1;s<=1;s+=2){
            float sign=s;
            V Edge(float t,float rise)=>Torso(t,sign*Gap(t),rise);
            // Bound neckline, straight piping and folded collar.
            var hem=new V[39];
            for(int j=0;j<hem.Length;j++)hem[j]=Edge(start+j*.01f,.16f);
            g.Line("271b24",.355f,hem);
            g.Patch(6,23,(t,u)=>{
                float at=.643f+t*.273f;
                return Torso(at,sign*(Gap(at)+.024f*u),.275f+Mathf.Sin(Mathf.PI*u)*.46f);
            },(t,u)=>Geo.C(u<.19f||u>.86f?"261e29":"4a343b"),false);
            // Necklace follows the collarbones and converges on a solid
            // winged pendant, separate from both hair and undershirt.
            var cord=new V[21];
            for(int j=0;j<cord.Length;j++){
                float f=j/20f;
                cord[j]=Torso(.671f+.212f*f,sign*(.073f*Mathf.Pow(f,.68f)+.048f*Mathf.Pow(f,8)),.42f-.71f*Mathf.Pow(f,10));
            }
            g.Line("562c20",.183f,cord);
            g.Line("f4b85e",.046f,Torso(.672f,0,.448f),Torso(.699f,sign*.0222f,.47f),Torso(.733f,sign*.0371f,.45f));
        }
        V pin=Torso(.668f,0,.61f);
        V Gem(float a,float b,float z)=>pin+new V(a,b,z-.41f*b);
        for(int i=-1;i<=1;i+=2){
            g.Quad(Gem(i*.2f,.37f,.03f),Gem(i*2.85f,1.08f,.03f),Gem(i*1.86f,-.37f,.12f),Gem(i*.37f,-.76f,.19f),"7c4328");
            for(int j=0;j<3;j++)
                g.Sweep(j==0?"ffce71":"d48b38",new(Gem(i*.23f,.14f-j*.31f,.29f),.14f),
                    new(Gem(i*(1.34f-j*.19f),.38f-j*.34f,.32f),.24f),new(Gem(i*(2.76f-j*.46f),1.07f-j*.57f,.23f),.031f));
        }
        g.Ball(pin+new V(0,-.17f,.49f),.61f,.9f,.46f,Brass);
        g.Ball(pin+new V(0,-.16f,.84f),.38f,.58f,.24f,"31726b");
        g.Ball(pin+new V(-.09f,.09f,1.066f),.094f,.13f,.051f,Ivory,0,9);
        for(int s=-1;s<=1;s+=2){
            // Hood cords, brass caps and a short seam on the inside of the jacket.
            // The buckle sits flush with the webbing on either side.
            V Web(float t,float u,float rise){
                float at=.614f+.152f*t;
                return Torso(at,s*(.109f+.0322f*u+.017f*t),rise);
            }
            g.Patch(9,24,(t,u)=>Web(t,u,.56f),(t,u)=>Geo.C(u<.13f||u>.87f?"241c28":"412a30"),false);
            g.Patch(9,9,(t,u)=>Web(.245f+t*.3f,u,.93f),
                (t,u)=>Geo.C(u<.19f||u>.81f||t<.22f||t>.78f?"ce8642":"482932"),false);
            V tip=Torso(.36f,.164f*s,1.05f);
            g.Line("472124",.133f,Torso(.68f,.125f*s,.38f),Torso(.61f,.133f*s,.41f),
                Torso(.48f,.148f*s,1.01f),tip);
            g.Sweep("ce7632",new(tip+V.up*.3f,.19f),new(tip+V.down*1.77f,.35f),new(tip+V.down*1.94f,.03f));
        }
        Hood(g);
        g.Make(spine,"Лётный жилет и капюшон",V.zero);
    }
    // Each station goes from the outside canvas over the rolled lip to the
    // dark lining. The halves meet below the ponytail along a single seam.
    void Hood(PilotForm g){
        V[][] rails={
            new V[]{new(14.03f,20.72f,24),new(14.89f,24.6f,23.12f),new(14.94f,29.8f,18.75f),
                new(13.92f,30.23f,15.3f),new(12.81f,27.23f,10.22f),new(9,24.52f,7.44f),new(0,23,5.07f)},
            new V[]{new(15.03f,22.69f,25.9f),new(16.53f,25.33f,26.67f),new(18.91f,30.94f,22.69f),
                new(19.55f,33.84f,15.87f),new(17.68f,31.43f,7.11f),new(10.47f,27.88f,1.52f),new(0,25.75f,-.21f)},
            new V[]{new(14.64f,23.71f,26.14f),new(16.1f,27.99f,26.7f),new(19.97f,34.8f,23.48f),
                new(20.76f,37.34f,15.8f),new(18.17f,35.87f,7.25f),new(10.25f,33.07f,.79f),new(0,30.26f,-.99f)},
            new V[]{new(14.43f,23.88f,26.22f),new(15.52f,28.64f,26.46f),new(18.16f,35.88f,23.61f),
                new(19.12f,38.39f,16.67f),new(17.07f,37.2f,7.56f),new(9.25f,34.85f,1.91f),new(0,32.96f,.71f)},
            new V[]{new(13.89f,23.91f,26.59f),new(14.63f,28.54f,26.9f),new(16.6f,35.77f,24.16f),
                new(17.42f,38.28f,17.92f),new(15.54f,37.3f,8.17f),new(8.13f,35.58f,3.98f),new(0,34.25f,2.1f)},
            new V[]{new(13.33f,23.93f,26.76f),new(13.05f,28.41f,27.72f),new(12.57f,34.1f,25.6f),
                new(10.48f,37.39f,19.74f),new(9.84f,36.69f,12.12f),new(5.79f,34.31f,8.07f),new(0,33.8f,7.23f)},
            new V[]{new(12.51f,22.33f,25.4f),new(10.84f,28.21f,26.05f),new(8.18f,33.11f,24.07f),
                new(5.41f,36.92f,19.42f),new(4.4f,35.04f,14.33f),new(4.24f,31.21f,9.94f),new(0,28.24f,8.06f)}
        };
        var seam=new V[rails.Length];
        for(int s=-1;s<=1;s+=2){
            V Surface(float t,float u){
                for(int j=0;j<seam.Length;j++)seam[j]=PilotForm.Curve(rails[j],t);
                V p=PilotForm.Curve(seam,u);p.x*=s;
                return p;
            }
            g.Patch(32,42,Surface,(t,u)=>Geo.C(u<.19f?"8c2918":u<.318f?"c34218":u<.46f?"ec6419":
                u<.53f?"ff8526":u<.59f?"c64318":u<.635f?"291c25":u<.79f?"432f39":"2d232e"),false);
            g.Patch(6,36,(t,u)=>Surface(t,.519f+.024f*u)+new V(s*.04f,.08f,.062f),
                (t,u)=>Geo.C("ff9c40"),false);
        }
    }
    void Sleeve(int side){
        float s=side;
        var arm=new PilotForm();
        bool left=side==-1;
        V[] print=left?new V[]{new(216,278,517),new(174,245,575),new(121,243,652),new(65,236,733),
            new(31,229,788),new(46,195,823),new(17,186,874),new(49,169,908)}:
            new V[]{new(703,778,520),new(729,839,572),new(730,886,625),new(741,933,689),
            new(766,982,739),new(814,996,791),new(840,999,823),new(849,979,858)};
        V[] path={new(15.15f*s,30.23f,15.58f),new(19.77f*s,29.89f,16.93f),new(23.52f*s,25.9f,19.49f),
            new(26.24f*s,20.77f,22.22f),new(28.18f*s,15.27f,26.86f),new(28.31f*s,10.13f,31.91f),
            new(27.93f*s,8.25f,35),new(26.6f*s,7.95f,37.88f)};
        V[] radius={new(5.47f,5.08f),new(6.97f,6.38f),new(7.21f,7.28f),new(7.88f,7.64f),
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
        arm.Patch(48,54,Arm,(t,u)=>Color32.Lerp(Geo.C("972715"),Geo.C(Jacket),Mathf.SmoothStep(0,1,(t-.13f)*7f)),true,(t,u)=>{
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
        // The rim closes on the first ring of skin. Both use the same local
        // basis so the forearm cannot appear detached in a side view.
        V wrist=left?new V(-11.8f,3.41f,50.09f):new V(19.2f,3.61f,55.33f);
        V along=left?new V(.97f,0,.17f).normalized:new V(-.28f,0,.953f).normalized;
        V across=V.Cross(V.up,along);
        V P(float x,float y,float z)=>new V(wrist.x,y,wrist.z)+across*(s*x)+along*z;
        V[] forearm={path[7],new V(25.33f*s,6.51f,40.46f),
            new V(s*(left?21.18f:22.49f),5.02f,left?45.42f:46.72f),
            P(0,4.2f,-4.47f),wrist,P(0,3.93f,.27f)};
        V[] sizes={new(5.1f,5.25f),new(5.41f,5.17f),new(4.86f,4.4f),new(3.84f,3.32f),new(3.55f,2.7f),new(3.14f,2.68f)};
        V Fore(float t,float u){
            V c=PilotForm.Curve(forearm,t),w=PilotForm.Curve(sizes,t);
            V forward=(PilotForm.Curve(forearm,Mathf.Min(1,t+.02f))-PilotForm.Curve(forearm,Mathf.Max(0,t-.02f))).normalized;
            V a=V.Cross(V.up,forward).normalized,b=V.Cross(forward,a);
            float phi=u*2*Mathf.PI;
            return c+a*(w.x*Mathf.Sin(phi))+b*(w.y*Mathf.Cos(phi));
        }
        var warm=Geo.C("d17046");var light=Geo.C("ffa274");
        arm.Patch(48,24,Fore,(t,u)=>Color32.Lerp(warm,light,Mathf.SmoothStep(0,1,(t-.09f)*3.58f)));
        V Loop(float t,float u){
            V outRing=Arm(1,u),inner=Fore(.057f,u);
            V normal=(outRing-path[7]).normalized;
            V tangent=(forearm[1]-forearm[0]).normalized;
            return V.Lerp(outRing,inner,t)+normal*(.68f*Mathf.Sin(t*Mathf.PI))
                +tangent*(1.17f*Mathf.Sin(t*Mathf.PI));
        }
        arm.Patch(48,16,Loop,(t,u)=>Geo.C(t<.12f?"fc6923":t<.53f?"c64716":t<.8f?"9b3012":"592022"));
        arm.Patch(48,3,(t,u)=>V.Lerp(Fore(.057f,u),Fore(0,u),t)-.07f*V.up,(t,u)=>Geo.C("81341c"));
        arm.Patch(48,4,(t,u)=>Wrap(.956f+.035f*t,u,.22f),
            (t,u)=>Geo.C(t<.33f?"ab3b14":"ee5a1b"));
        V Band(float t,float u){
            float phi=u*2*Mathf.PI;
            float puff=Mathf.Sin(Mathf.PI*t);
            return P(s*(4.42f+.45f*puff)*Mathf.Sin(phi),
                4.12f-t*.44f+(3.66f+.18f*puff-.28f*t)*Mathf.Cos(phi),-3.41f+6.53f*t);
        }
        // Close both ends of the cuff around the wrist and the glove.
        arm.Patch(48,4,(t,u)=>V.Lerp(Band(0,u),Fore(.647f,u),t), (t,u)=>Geo.C(Ink));
        arm.Patch(48,19,Band,(t,u)=>Geo.C(t<.3f?Ink:t<.4f?"a95511":t>.84f?"d78b16":Work));
        arm.Patch(48,4,(t,u)=>V.Lerp(Band(1,u),P(0,3.54f,3.06f),t),(t,u)=>Geo.C("d78b16"));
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
