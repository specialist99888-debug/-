using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // One mirrored cranial profile. Every point on the eyelids, cheek marks,
    // nose and mouth is fitted to the same face in local head space.
    static readonly V[] Profile={
        new(-11.75f,.15f,5.9f),new(-11.45f,1.47f,6.65f),new(-10.2f,3.54f,7.88f),
        new(-8.2f,5.75f,8.52f),new(-5,7.93f,9.12f),new(-2,8.88f,9.38f),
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
        float bridge=1.29f*Mathf.Exp(-.69f*x*x-.38f*Mathf.Pow(section.x+3.99f,2));
        bridge+=.57f*Mathf.Exp(-1.77f*x*x-.142f*Mathf.Pow(section.x+2.86f,2));
        float lip=.35f*Mathf.Exp(-.105f*x*x-.82f*Mathf.Pow(section.x+6.78f,2));
        float socket=-.334f*Mathf.Exp(-.22f*Mathf.Pow(Mathf.Abs(x)-4.21f,2)-.43f*section.x*section.x);
        return new V(x,section.x,z+(section.z-z)*dz+.29f*cheek+bridge+lip+socket+lift);
    }
    static V F(float x,float y,float lift=.095f)=>Front(x,Slice(y),lift);
    // Each lock and lens has a hand-drawn boundary in the front elevation.
    // These are construction coordinates only. Nothing here samples an image.
    static V InHead(float x,float y,float z)=>new(.08486f*(x-482)-.01326f*(y-296),
        -.01413f*(x-482)-.08364f*(y-296),z);

    void Face(){
        var g=new PilotForm();
        V Surface(float t,float u){
            V q=PilotForm.Curve(Profile,t);float a=u*Mathf.PI*2;
            float x=q.y*Mathf.Sin(a);
            if(Mathf.Cos(a)>=0)return Front(x,q,0);
            float jaw=Mathf.Clamp01((-q.x-8.5f)*.3f);
            return new V(x,q.x,Mathf.Lerp(-1,5.9f,jaw)+(1-jaw)*Mathf.Cos(a)*q.y*1.05f);
        }
        // A mirrored cranial profile with actual cheek, nose, jaw and socket
        // relief. Blush, reflected light and the bridge use vertex colour.
        g.Patch(108,70,Surface,(t,u)=>{
            V w=Surface(t,u);
            float x=Mathf.Abs(w.x),y=w.y;
            float blush=.72f*Bell(y,-2.36f,1.43f)*Bell(x,5.67f,2.1f)
                +.351f*Bell(y,-4.31f,1.16f)*Bell(x,0,1.3f)+.36f*Bell(y,.95f,1.3f)*Bell(x,4.35f,3.8f)
                +.24f*Bell(y,-6.7f,1.84f)*Bell(x,0,3.21f)+.42f*Ease(3.21f,7.56f,y);
            return Paint("ffb07d","ed5845",w.z>2?blush:.54f);
        });
        for(int side=-1;side<=1;side+=2){
            g.Ball(new(9.25f*side,-2,.14f),1.98f,2.84f,1.6f,"f39965",-21*side);
            g.Ball(new(9.7f*side,-2,1.06f),1.23f,1.89f,.71f,"bc5535",-23*side);
            g.Line(Hair,.26f,new(9.05f*side,-1.47f,1.65f),new(10.13f*side,-.66f,1.73f),new(10.68f*side,-1.61f,1.61f));
            g.Ball(new(9.55f*side,-2.62f,1.41f),.69f,.95f,.48f,Skin);
            g.Ball(new(9.36f*side,-4.32f,.92f),.45f,.47f,.4f,Brass);
            g.Ball(new(9.27f*side,-4.18f,1.21f),.18f,.18f,.14f,Ivory);
        }
        g.Make(head,"Скулы, переносица и подбородок",V.zero,default,false,skin:true);
        var marks=new PilotForm();
        // Darts on the cheek, bridge highlight and light freckles.
        for(int j=0;j<2;j++)marks.Patch(8,10,(t,u)=>{
            float x=(j==0?4.95f:5.86f)+t*(j==0?2.36f:1.55f);
            float y=-2.82f-.65f*t-.42f*j+.1f*Mathf.Sin(t*Mathf.PI);
            return F(x,y+(u-.5f)*(.153f+.48f*Mathf.Sin(t*2.37f)),.087f);
        },(t,u)=>Geo.C("!ffe6c4"),false);
        var rand=new System.Random(1792);
        for(int n=0;n<45;n++){
            float x=(float)rand.NextDouble()*12.7f-6.35f;
            float y=-2.19f-(float)rand.NextDouble()*1.23f;
            float size=.035f+(float)rand.NextDouble()*.038f;
            marks.Ball(F(x,y,.031f),size,size,size,"c36344",0,6);
        }
        for(int j=-1;j<=1;j+=2){
            int s=j;
            marks.Line("95352b",.084f,F(s*.21f,-4.87f),F(s*.706f,-4.66f,.116f),F(s*1.06f,-4.44f));
        }
        marks.Line("ffc994",.082f,F(-.27f,-3.22f),F(-.32f,-3.83f),F(-.17f,-4.17f));
        marks.Ball(F(.32f,-3.93f,.08f),.168f,.12f,.079f,"!ffe0be",0,10);
        marks.Make(head,"Веснушки и две полосы",V.zero,default,false);
        for(int i=0;i<2;i++)Eye(i);
        Smile();
    }

    void Eye(int index){
        float s=index==0?-1:1;
        V Pt(float x,float y,float height)=>F(s*x,y,height);
        float Top(float w)=>-.17f+.56f*w+1.18f*Mathf.Pow(Mathf.Max(0,1-w*w),.738f);
        float Low(float w)=>-.17f+.56f*w-1.1f*Mathf.Pow(Mathf.Max(0,1-w*w),.74f);
        float Span(float x)=>Mathf.Clamp((x-4.21f)/2.93f,-1,1);
        V Orb(float x,float y,float pad=0){
            float w=Span(x);
            float bulge=.544f*Mathf.Max(0,1-w*w)*Mathf.Max(0,1-Sq((y+.14f-.54f*w)/1.53f));
            return Pt(x,y,.133f+bulge+pad);
        }
        eyes[index]=ShiftArt.Joint(head,s>0?"Левый глаз":"Правый глаз",V.zero);
        var g=new PilotForm();
        g.Patch(42,14,(v,u)=>{
            float w=2*u-1;
            return Orb(4.21f+w*2.93f,Mathf.Lerp(Low(w),Top(w),v));
        },(v,u)=>Paint("!ffeed1","!d79674",Ease(.56f,1,v)),false);
        g.Make(eyes[index],"Склера",V.zero,default,false);
        var pupil=new PilotForm();
        float X(float u)=>3.92f+1.36f*(u*2-1);
        float Lid(float u,float v){
            float w=Span(X(u)),h=Mathf.Sqrt(Mathf.Max(0,1-Sq(2*u-1)))*1.69f;
            return Mathf.Lerp(Mathf.Max(Low(w)+.03f,.02f-h),Mathf.Min(Top(w)-.013f,.02f+h),v);
        }
        pupil.Patch(32,16,(t,u)=>Orb(X(u),Lid(u,t),.094f),(t,u)=>{
            float radial=Sq(2*u-1)+Sq((Lid(u,t)-.02f)/1.69f);
            return radial>.84f?Geo.C("281119"):Paint("!f38b22","!4b180f",Ease(.02f,.77f,t));
        },false);
        V Disk(float t,float u,float x,float y,float w,float h,float pad){
            float a=u*2*Mathf.PI;
            return Orb(x+w*t*Mathf.Cos(a),y+h*t*Mathf.Sin(a),pad);
        }
        pupil.Patch(24,7,(t,u)=>Disk(t,u,3.95f,-.044f,.653f,.892f,.226f),(t,u)=>Geo.C("1a1019"));
        pupil.Patch(20,5,(t,u)=>Disk(t,u,3.95f-s*.55f,.414f,.24f,.235f,.309f),(t,u)=>Geo.C("!fff4e2"));
        pupil.Patch(16,3,(t,u)=>Disk(t,u,3.95f+s*.65f,-.646f,.083f,.097f,.264f),(t,u)=>Geo.C("!ffda94"));
        iris[index]=pupil.Make(eyes[index],"Янтарная радужка и зрачок",V.zero,default,false);

        var liner=new PilotForm();
        V Outer(float w,float y,float z)=>Orb(4.21f+w*2.93f,y,z);
        liner.Patch(40,5,(t,u)=>{
            float w=u*2-1;
            float thick=.067f+.581f*Ease(-1,.35f,w);
            return Outer(w,Top(w)+(t-.336f)*thick,.253f);
        },(t,u)=>Geo.C("210e16"),false);
        liner.Patch(30,3,(t,u)=>{
            float w=u*2-1;
            return Outer(w,Low(w)+(t-.53f)*(.055f+.14f*Ease(.025f,1,u)),.25f);
        },(t,u)=>Geo.C("541d1a"),false);
        liner.Patch(18,3,(t,u)=>Pt(6.43f+1.85f*u,.86f+.49f*t-.54f*(1-t)*u+1.08f*u*u-.82f*t*u,.41f),
            (t,u)=>Geo.C("240e19"),false);
        for(int j=0;j<3;j++){
            float w=.45f+j*.159f;
            liner.Tri(Outer(w,Top(w)+.23f,.31f),Outer(w+.166f,Top(w+.166f)+.13f,.311f),
                Pt(4.21f+w*2.93f+.91f,Top(w)+.737f,.47f),"2e1018");
        }
        liner.Edge("ae4933",.062f,t=>{
            float w=-.89f+1.61f*t;
            return Pt(4.21f+w*2.93f,Top(w)+.62f,.133f);
        });
        liner.Make(eyes[index],"Ресницы",V.zero,default,false);
        var lid=new PilotForm();
        lid.Edge("29131b",.127f,t=>Pt(1.63f+5.73f*t,-.55f+.79f*t-.42f*Mathf.Sin(t*Mathf.PI),.18f));
        shut[index]=lid.Make(head,"Закрытое веко",V.zero,default,false);
        var brow=new PilotForm();
        V[] profile={new(1.44f,2.38f,.171f),new(1.93f,2.49f,.532f),new(3.32f,3.2f,.673f),
            new(4.98f,3.82f,.521f),new(6.72f,3.7f,.214f),new(7.71f,3.31f,.012f)};
        brow.Patch(4,26,(t,u)=>{
            V q=PilotForm.Curve(profile,t);
            return Pt(q.x,q.y+q.z*(2*u-1)+s*(.214f*t+.109f)+.21f*(1-t),.197f+Mathf.Sin(u*Mathf.PI)*.093f);
        },(t,u)=>Geo.C(u<.28f?"311014":"49181a"),false);
        brows[index]=brow.Make(head,"Бровь",V.zero,default,false);
    }

    void Smile(){
        var lips=new PilotForm();
        V[] path={new(-3.67f,-6.88f,.03f),new(-2.51f,-7.12f,.29f),new(-.683f,-7.13f,.54f),
            new(.657f,-6.97f,.621f),new(2.07f,-6.64f,.39f),new(3.34f,-5.94f,.292f),new(3.67f,-5.56f,.013f)};
        V Mouth(float t,float h,float pad){
            V q=PilotForm.Curve(path,t);
            return F(q.x*1.07f,q.y+.24f+h*q.z,.111f+pad);
        }
        lips.Patch(9,33,(t,u)=>Mouth(t,-1.39f+u*2.03f,.16f*Mathf.Sin(u*Mathf.PI)),
            (t,u)=>Paint("d55335","ed7154",u),false);
        lips.Patch(2,30,(t,u)=>Mouth(t,(u-.46f)*.48f,.256f),(t,u)=>Geo.C("601c21"),false);
        lips.Edge("fbab80",.067f,t=>Mouth(.247f+t*.25f,-.819f,.21f));
        lips.Line("782427",.104f,F(3.46f,-5.09f,.23f),F(3.9f,-5.3f,.28f),F(4.09f,-5.61f,.19f));
        lips.Make(head,"Контур улыбки",V.zero,default,false);
        var voice=new PilotForm();
        V pivot=Mouth(.477f,0,.32f);
        voice.Patch(6,23,(t,u)=>Mouth(.085f+t*.814f,(u-.52f)*.278f,.325f),
            (t,u)=>Geo.C(u>.831f?"da7e61":"641f25"),false);
        smile=voice.Make(head,"Ответ",pivot,default,false);
    }
}
