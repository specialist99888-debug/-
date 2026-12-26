using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // One continuous yoke, split into the two legs at the inseam. The depth
    // of the seat and the taper over the thigh follow independent sections.
    static readonly V[] Yoke={
        new(79,24.83f,-1.23f),new(82,25.58f,-1.42f),new(85,26.24f,-1.66f),
        new(88,26.13f,-1.85f),new(91,25.61f,-1.81f),new(94,24.62f,-1.47f),
        new(97,22.58f,-1.12f),new(100,20.56f,-.41f),new(103,18.41f,.08f)
    };
    static readonly V[] Hip={
        new(12.54f,16.35f),new(13.02f,18.3f),new(13.65f,18.85f),
        new(13.87f,18.31f),new(14.03f,17.28f),new(14.24f,15.93f),
        new(14.13f,15.17f),new(13.83f,13.9f),new(12.87f,12.41f)
    };
    static V Seat(float t,float u,float rise=0){
        float a=u*2*Mathf.PI,x=Mathf.Sin(a),z=Mathf.Cos(a);
        V q=PilotForm.Curve(Yoke,t),r=PilotForm.Curve(Hip,t);
        float centre=Bell(x,0,.13f),lift=Bell(t,.25f,.376f);
        float front=r.x+Bell(t,0,.265f)*(1.31f*Bell(Mathf.Abs(x),.432f,.227f)-2.36f*centre);
        float rear=r.y+lift*(2.48f*Bell(Mathf.Abs(x),.473f,.32f)-3.36f*centre);
        return new V((q.y+rise)*x-1.82f*(1-Ease(.59f,1,t)),q.x+1.24f*x*Ease(.025f,.71f,t)+2.67f*centre*Bell(t,0,.247f),z*(rise+(z>=0?front:rear))+q.z);
    }
    void FlightSuit(){
        var g=new PilotForm();
        g.Patch(96,36,(t,u)=>Seat(t,u),(t,u)=>{
            float x=Mathf.Sin(2*Mathf.PI*u);
            float light=Bell(Mathf.Abs(x),.54f,.41f)*Bell(t,.412f,.51f);
            return Paint("302635","4e3a47",light);
        });
        g.Edge("221925",.127f,f=>Seat(.036f+.932f*f,.50f,.085f));
        for(int s=-1;s<=1;s+=2){
            // Pocket welts, darts at the hip and contrasting thread.
            g.Patch(3,28,(t,u)=>Seat(.006f+t*.94f,s*(.259f-.021f*Mathf.Sin(3*t)+u*.0053f),.1f),
                (t,u)=>Geo.C("221923"),false);
            g.Patch(21,8,(t,u)=>Seat(.42f+.247f*t+.055f*u,s*(.292f+.108f*u),.245f),(t,u)=>Geo.C("3b2a36"),false);
            g.Patch(21,3,(t,u)=>Seat(.63f+.052f*t+.055f*u,s*(.292f+.108f*u),.375f),(t,u)=>Geo.C(t>.5f?"634043":"211924"),false);
            g.Ball(Seat(.65f,.31f*s,.48f),.52f,.52f,.52f,"c48a45",0,10);
            g.Patch(4,26,(t,u)=>Seat(.447f+.29f*t,s*(.065f+.104f*t+.008f*u),.16f),
                (t,u)=>Geo.C(u<.5f?"271923":"674749"),false);
            g.Edge("241b24",.149f,f=>Seat(.156f+.28f*f,s*(.009f+.209f*f),.162f));
            g.Edge("785150",.159f,f=>Seat(.27f+.276f*f,s*(.012f+.197f*f),.149f));
            g.Patch(3,14,(t,u)=>Seat(.138f+.126f*t+u*.051f*Mathf.Sin(t*Mathf.PI),s*(.012f+.114f*t),.21f),
                (t,u)=>Geo.C("261b26"),false);
            Trousers(s);
        }
        g.Patch(5,19,(t,u)=>Seat(.08f+t*.776f,-.003f-.022f*u,.135f),(t,u)=>Geo.C(u<.168f||u>.85f?"211723":"40303d"),false);
        g.Make(root,"Кокетка и задние карманы",V.zero);
        Belt();
    }
    void Trousers(int s){
        var g=new PilotForm();
        // Thigh to boot. Near the pelvis, blend into the matching arc of
        // the upper ring. The inner join is shared across both legs.
        float foot=s==1?-8.1f:3.72f;
        V[] path={new(13.92f,11,foot),new(13.56f,19,foot*.86f),new(13.65f,27,foot*.8f),
            new(13.26f,34,foot*.67f),new(13.52f,41,foot*.53f+1),new(13.85f,46,foot*.44f+2.3f),
            new(13.76f,52,foot*.36f+2.43f),new(13.46f,61,foot*.22f+1.23f),
            new(12.66f,67,.4f),new(12.14f,73,-.8f),new(12.12f,79,-1.23f)};
        V[] size={new(5.43f,6),new(6.12f,6.83f),new(7.16f,8.48f),new(7.42f,8.09f),
            new(7.38f,8.16f),new(7.67f,8.82f),new(8.63f,9.52f),new(10.43f,11.67f),
            new(11.83f,12.12f),new(12.39f,13.03f),new(12.55f,13.48f)};
        V Leg(float t,float u,float pad=0){
            float phi=2*Mathf.PI*u,x=Mathf.Sin(phi),z=Mathf.Cos(phi);
            V q=PilotForm.Curve(path,t),r=PilotForm.Curve(size,t);
            float crease=.586f*Bell(t,.437f+.013f*x,.017f)-.316f*Bell(t,.455f+.013f*x,.017f)
                +.48f*Bell(t,.535f-.026f*x,.016f)+.23f*Bell(t,.819f+.029f*x,.018f);
            V joint=new V(s*(q.x+x*(r.x+pad+crease))-1.82f*Ease(.07f,.821f,t),q.y,q.z+z*(r.y+pad+crease));
            if(t<.698f)return joint;
            float w=Mathf.Repeat(u+.125f,1);
            // 3/4 of this contour runs over the outer thigh, the rest
            // closes on the saddle and leaves no open ends in profile.
            float outer=Mathf.Min(1,w/.75f);
            V End(float at)=>w<=.75f?Seat(at,s*outer*.5f,pad):
                V.Lerp(Seat(at,.5f,pad),Seat(at,0,pad),(w-.75f)*4);
            V top=End(0),d=End(.032f)-top;
            float depth=(1-t)*60;
            V tangent=d/Mathf.Max(.323f,d.y);
            // Match both position and slope at the saddle. The back panel
            // flows naturally into the hamstring rather than forming a ledge.
            V join=top-V.up*depth-V.ProjectOnPlane(tangent,V.up)*(8.18f*(1-Mathf.Exp(-depth/8.18f)));
            return V.Lerp(joint,join,Ease(.698f,1,t));
        }
        g.Patch(64,64,(t,u)=>Leg(t,u),(t,u)=>{
            float a=u*2*Mathf.PI;
            var hue=Paint("312433","4b3746",.5f+.41f*Mathf.Cos(a-.57f));
            float x=Mathf.Sin(Mathf.Clamp01(Mathf.Repeat(u+.125f,1)/.75f)*Mathf.PI);
            var saddle=Paint("302635","4e3a47",Bell(x,.54f,.41f)*Bell(0,.412f,.51f));
            return Color32.Lerp(hue,saddle,Ease(.785f,1,t));
        });
        g.Patch(3,37,(t,u)=>Leg(.22f+t*.78f,.252f+u*.013f,.095f),(t,u)=>Geo.C("241b26"),false);
        // Strapped pocket on the thigh. Close its flap with two brass buttons.
        g.Patch(40,6,(t,u)=>Leg(.763f+t*.038f+.053f*Mathf.Sin(u*6.28f),u,.292f),
            (t,u)=>Geo.C(t>.81f?"271e26":"5b332b"));
        g.Patch(18,19,(t,u)=>Leg(.692f+.211f*t,.078f+.192f*u,.52f+.44f*Mathf.Sin(u*Mathf.PI)),
            (t,u)=>Geo.C(u<.08f||u>.92f||t<.12f?"261e29":"463442"),false);
        g.Patch(18,6,(t,u)=>Leg(.848f+.075f*t+.034f*Mathf.Abs(2*u-1),.072f+.199f*u,1.18f),
            (t,u)=>Geo.C(t<.11f?"251a24":"67413c"),false);
        for(int i=0;i<2;i++)g.Ball(Leg(.877f,.088f+.14f*i,1.27f),.66f,.66f,.5f,Brass,0,10);
        V P(float y,float z,float x=0)=>new V((13.93f+x)*s,y,foot+z);
        g.Sweep("563229",new(P(7,0),7.2f,8.6f),new(P(14,0),6.87f,7.63f),
            new(P(19,-.1f),7.71f,9.01f),new(P(23.4f,.42f),7.97f,8.82f));
        g.Sweep("301c23",new(P(20.3f,0),8.43f,9.12f),new(P(23.1f,.4f),8.53f,9.72f),
            new(P(23.69f,.5f),7.39f,8.4f));
        g.Ball(P(7.21f,4.76f),7.95f,5.7f,13.74f,"693626",0,22);
        g.Ball(P(5.91f,12.62f),7.14f,4.1f,6.76f,"382228",0,18);
        for(int i=0;i<4;i++){
            float y=10.4f+i*2.59f;
            g.Line("ce8b45",.322f,P(y,5.63f+i*.36f,-4),P(y+.78f,7.8f+i*.43f),P(y+1.56f,5.76f+i*.38f,4));
        }
        g.Patch(30,8,(t,u)=>{
            float a=2*Mathf.PI*u;
            float k=.947f+.07f*Mathf.Sin(t*Mathf.PI);
            return P(t*4.77f,4.74f+14.76f*k*Mathf.Cos(a),8.28f*k*Mathf.Sin(a));
        },(t,u)=>Geo.C(t>.68f?"583731":"221920"));
        g.Ball(P(1.42f,4.7f),7.87f,1.405f,14.05f,"221920");
        g.Make(root,s==1?"Левая штанина и ботинок":"Правая штанина и ботинок",V.zero);
    }
    void Belt(){
        var g=new PilotForm();
        V BeltAt(float t,float u,float pad){
            float x=Mathf.Sin(2*Mathf.PI*u);
            return Seat(.771f+.207f*t+.066f*x-.053f*Mathf.Cos(2*Mathf.PI*u),u,pad);
        }
        g.Patch(96,14,(t,u)=>BeltAt(t,u,.65f),(t,u)=>Geo.C(t<.086f||t>.916f?"3c221f":t<.2f?"994620":"81402b"));
        for(int k=0;k<8;k++){
            float s=(k+.5f)/8;
            g.Patch(6,7,(t,u)=>BeltAt(t*1.14f-.07f,s+(u-.5f)*.017f,1.03f+Mathf.Sin(t*Mathf.PI)*.34f),
                (t,u)=>Geo.C("30222a"),false);
            g.Ball(BeltAt(.74f,s,1.52f),.36f,.36f,.36f,"c48a45",0,10);
        }
        // A rigid buckle does not shear with the taper of the hips.
        V Buckle(float x,float y,float a)=>new V(-1.41f+x-.177f*y,99.54f+y+.177f*x,14.27f+a);
        g.Patch(40,8,(t,u)=>{
            float Round(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.341f);
            float a=u*2*Mathf.PI;
            return Buckle((4.36f+.813f*t)*Round(Mathf.Cos(a)),(2.82f+.91f*t)*Round(Mathf.Sin(a)),.384f*Mathf.Sin(t*Mathf.PI));
        },(t,u)=>Geo.C(t<.136f?"632e1c":t>.84f?"ac602e":"ffb34e"));
        g.Patch(42,4,(t,u)=>{
            float Round(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.341f);
            float a=u*2*Mathf.PI;
            return Buckle(5.15f*Round(Mathf.Cos(a)),3.72f*Round(Mathf.Sin(a)),-1.7f*t);
        },(t,u)=>Geo.C("72411d"));
        g.Patch(12,6,(t,u)=>Buckle((u*2-1)*4.65f,(t*2-1)*3.08f,-.097f),(t,u)=>Geo.C("542724"),false);
        g.Line("ffc263",.298f,Buckle(-5.41f,0,.51f),Buckle(-3.31f,0,.6f),Buckle(-1.52f,0,.37f));
        for(int j=0;j<3;j++)g.Ball(BeltAt(.459f,-.088f-j*.019f,.733f),.27f,.27f,.23f,Ink,0,9);
        // Side pouch hangs below the belt without obscuring the waist.
        V Pouch(float t,float u,float a)=>Seat(.07f+.641f*t,.115f+.094f*u-.037f*t+u*.019f,a);
        g.Patch(12,14,(t,u)=>Pouch(t,u,.36f+2.75f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)*Mathf.Sin(u*Mathf.PI)),.276f)),
            (t,u)=>Geo.C(t<.07f||t>.93f||u<.07f||u>.93f?"361f22":"864221"),false);
        g.Patch(12,8,(t,u)=>Pouch(.46f+t*.44f+.075f*Sq(u*2-1),u,3.124f-.945f*Sq(u*2-1)-t*.55f),
            (t,u)=>Geo.C(t<.12f?"421e21":"aa5426"),false);
        g.Ball(Pouch(.617f,.5f,3.23f),.66f,.66f,.64f,Brass,0,12);
        g.Patch(14,6,(t,u)=>Pouch(.192f+t*.112f,u,2.97f-.96f*Sq(2*u-1)),(t,u)=>Geo.C("462124"),false);
        g.Patch(6,15,(t,u)=>Pouch(.13f+t*.521f,.416f+u*.18f,3.38f),
            (t,u)=>Geo.C(t<.14f||t>.29f&&t<.42f||t<.42f&&(u<.22f||u>.78f)?"d39343":"5e3121"),false);
        g.Patch(3,17,(t,u)=>Seat(.797f-.271f*t+.092f*u,.039f+.086f*t,1.36f),
            (t,u)=>Geo.C("764021"),false);
        g.Make(root,"Офицерский ремень и подсумок",V.zero);
    }
}
