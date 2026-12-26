using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // One mirrored cranial profile. Every point on the eyelids, cheek marks,
    // nose and mouth is fitted to the same face in local head space.
    static readonly V[] Profile={
        new(-11.75f,.15f,5.9f),new(-11.45f,1.71f,6.65f),new(-10.2f,4.22f,7.88f),
        new(-8.2f,6.24f,8.52f),new(-5,7.97f,9.12f),new(-2,8.88f,9.38f),
        new(1,9.3f,9.44f),new(4.5f,9.98f,9.55f),new(8.15f,8.52f,8.52f),
        new(10.73f,5.61f,6.82f),new(12.1f,1.8f,3.55f),new(12.29f,.01f,2.75f)
    };
    static V Slice(float y){
        float a=0,b=1;V p=default;
        for(int i=0;i<14;i++){
            float m=(a+b)*.5f;p=PilotForm.Curve(Profile,m);
            if(p.x<y)a=m;else b=m;
        }
        return p;
    }
    static V Front(float x,V section,float lift){
        float w=x/Mathf.Max(.08f,section.y);
        float dz=Mathf.Pow(Mathf.Max(0,1-w*w),.48f);
        float cheek=Mathf.Exp(-.12f*(section.x+3.1f)*(section.x+3.1f)-.15f*(Mathf.Abs(x)-5.25f)*(Mathf.Abs(x)-5.25f));
        float jaw=Mathf.Clamp01((-section.x-8.5f)*.3f);
        float z=Mathf.Lerp(-1,5.9f,jaw);
        float bridge=1.63f*Mathf.Exp(-.69f*x*x-.38f*Mathf.Pow(section.x+3.99f,2));
        bridge+=.57f*Mathf.Exp(-1.77f*x*x-.142f*Mathf.Pow(section.x+2.86f,2));
        float lip=.35f*Mathf.Exp(-.105f*x*x-.82f*Mathf.Pow(section.x+6.78f,2));
        float socket=-.41f*Mathf.Exp(-.22f*Mathf.Pow(Mathf.Abs(x)-4.21f,2)-.43f*section.x*section.x);
        return new V(x,section.x,z+(section.z-z)*dz+.29f*cheek+bridge+lip+socket+lift);
    }
    static V F(float x,float y,float lift=.095f)=>Front(x,Slice(y),lift);
    // The flight portrait is a UV atlas. Unroll the small tilt in the
    // drawing when fitting the symmetric mesh, then animate at the neck.
    static V Atlas(float x,float y,float strength=1)=>new(482+11.48f*x-1.82f*y,296-1.94f*x-11.65f*y,strength);
    static V InHead(float x,float y,float z)=>new(.08486f*(x-482)-.01326f*(y-296),
        -.01413f*(x-482)-.08364f*(y-296),z);
    static V Portrait(float x,float y,float lift=.11f){
        V p=InHead(x,y,0);
        return F(p.x,p.y,lift);
    }
    void Face(){
        var g=new PilotForm();
        V Surface(float t,float u){
            V q=PilotForm.Curve(Profile,t);float a=u*Mathf.PI*2;
            float x=q.y*Mathf.Sin(a);
            if(Mathf.Cos(a)>=0)return Front(x,q,0);
            float jaw=Mathf.Clamp01((-q.x-8.5f)*.3f);
            return new V(x,q.x,Mathf.Lerp(-1,5.9f,jaw)+(1-jaw)*Mathf.Cos(a)*q.y*1.05f);
        }
        var warm=Geo.C("f16c4a");var skin=Geo.C("ffb580");
        g.Patch(84,58,Surface,(t,u)=>{
            V w=Surface(t,u);
            float glow=Mathf.Exp(-.34f*(w.y+2.9f)*(w.y+2.9f)-.108f*(Mathf.Abs(w.x)-5.55f)*(Mathf.Abs(w.x)-5.55f));
            return Color32.Lerp(skin,warm,w.z>1?glow*.76f:.54f);
        },true,(t,u)=>{
            V w=Surface(t,u);
            float strength=Mathf.SmoothStep(0,1,(Mathf.Cos(2*Mathf.PI*u)-.015f)*5);
            if(w.y< -10.33f)strength*=Mathf.Clamp01((w.y+11.75f)*.9f);
            return Atlas(w.x,w.y,strength);
        });
        for(int side=-1;side<=1;side+=2){
            g.Ball(new(9.25f*side,-2,.14f),1.98f,2.84f,1.6f,"f39965",-21*side);
            g.Ball(new(9.7f*side,-2,1.06f),1.23f,1.89f,.71f,"bc5535",-23*side);
            g.Line(Hair,.26f,new(9.05f*side,-1.47f,1.65f),new(10.13f*side,-.66f,1.73f),new(10.68f*side,-1.61f,1.61f));
            g.Ball(new(9.55f*side,-2.62f,1.41f),.69f,.95f,.48f,Skin,0);
            g.Ball(new(9.36f*side,-4.32f,.92f),.45f,.47f,.4f,Brass);
            g.Ball(new(9.27f*side,-4.18f,1.21f),.18f,.18f,.14f,Ivory);
        }
        g.Make(head,"Скулы и подбородок",V.zero);
        // Blink covers the eye socket with a curved eyelid and a dark lash.
        // The gaze follows the customer by turning the skull in 3D.
        for(int i=0;i<2;i++){
            float s=i==0?-1:1;
            var lid=new PilotForm();
            V Eye(float x,float y,float lift=.15f)=>F(s*(4.28f+x*3.13f),y+.24f*x,lift);
            lid.Patch(26,9,(v,u)=>{
                float x=2*u-1;
                return Eye(x,.05f+(v-.5f)*3.29f*Mathf.Pow(Mathf.Max(0,1-x*x),.44f));
            },(v,u)=>Geo.C(v>.74f?"e97a56":"ff9f74"),false);
            lid.Line("33151c",.182f,Eye(-.95f,-.2f,.21f),Eye(-.3f,-.6f,.22f),
                Eye(.45f,-.42f,.22f),Eye(.99f,.29f,.22f));
            shut[i]=lid.Make(head,"Веко",V.zero,default,false);
        }
        var voice=new PilotForm();
        voice.Ribbon("832d2d",new[]{Portrait(457,380),Portrait(479,380),Portrait(499,377),Portrait(526,364),Portrait(540,351)},
            new[]{Portrait(457,380),Portrait(479,386),Portrait(498,384),Portrait(526,368),Portrait(540,351)});
        voice.Line("ffedc9",.118f,Portrait(468,381,.21f),Portrait(491,380,.21f),Portrait(518,369,.21f),Portrait(539,353,.21f));
        smile=voice.Make(head,"Разговор",Portrait(491,380),default,false);
    }
}
