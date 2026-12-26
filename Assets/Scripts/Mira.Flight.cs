using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // Dressmaker's sections at 35 mm intervals from the bottom of the vest
    // to the base of the skull. The second rail sets the back, the paired
    // front contours and the tension down the middle of the jersey.
    static readonly V[] BodyCut={
        new(18.9f,12.42f,-.21f),new(18.1f,12.69f,.04f),new(16.84f,12.08f,.18f),
        new(15.95f,11.86f,.21f),new(15.85f,11.77f,.14f),new(16.31f,12.23f,.16f),
        new(17.27f,13.24f,.22f),new(19.45f,15.84f,.42f),new(21.54f,18.04f,.34f),
        new(21.97f,18.82f,.34f),new(21.48f,18.04f,.45f),new(20.26f,15.47f,.63f),
        new(19.86f,11.33f,.92f),new(15.66f,8.48f,1.04f),new(7.43f,5.92f,1.47f),
        new(5.58f,5.26f,1.92f),new(5.33f,5.18f,2.52f)
    };
    static readonly V[] TailorCut={
        new(13.13f,0),new(12.49f,0),new(11.62f,0),new(10.43f,0),new(10.13f,0),
        new(10.81f,0),new(11.41f,.15f),new(11.96f,4.67f,.42f),new(12.25f,6.97f,.61f),
        new(12.71f,6.98f,1.57f),new(12.56f,6.65f,2.07f),new(12.16f,5.22f,1.21f),
        new(11.62f,1.39f,.21f),new(9.43f,0),new(7.2f,0),new(6.11f,0),new(5.94f,0)
    };
    static V Torso(float y,float u,float rise=0){
        float t=(y+5)/56;
        V a=PilotForm.Curve(BodyCut,t),b=PilotForm.Curve(TailorCut,t);
        float angle=u*2*Mathf.PI,x=Mathf.Sin(angle),n=Mathf.Cos(angle),w=Mathf.Abs(x);
        float z=a.z+n*(n>=0?a.y:b.x);
        if(n>0){
            float centre=Bell(x,0,.093f);
            float lobe=Bell(w,.436f,.416f);
            // The jersey spans the centre. Allow a deeper fold only above the zip.
            float tension=Bell(x,0,.257f)*(1-Ease(27,30.5f,y));
            z+=(b.y*lobe-b.z*centre*(1-.81f*tension)+b.y*.394f*tension)*Mathf.Sqrt(n);
            // Bound underbust, collar bones, the neck hollow and a pair
            // of shallow diagonal folds above the belt.
            z+=(-.64f*Bell(y,Under(w),.84f)*Bell(w,.37f,.48f)
                +.32f*Bell(y,38.39f+w*2.08f,.46f)-.41f*Bell(y,39,1.12f)*Bell(x,0,.22f)
                +.72f*Bell(y,7.23f+x*3.1f,.76f)*Bell(x,0,.79f)
                -.31f*Bell(y,8.52f+x*3.21f,.54f)*Bell(x,0,.78f)
                +.48f*Bell(y,11.06f+x*2.35f,.86f)*Bell(x,.13f,.64f)
                +.38f*Bell(y,3.8f+x*1.42f,.6f)-.19f*Bell(y,5.1f+x*1.37f,.45f))*n;
        }else z+=.58f*Bell(x,0,.156f)*Bell(y,21,18);
        return new V((a.x+rise)*x,y,z+n*rise);
    }
    static float Under(float w)=>18.74f+1.38f*Bell(w,0,.256f)-.74f*Bell(w,.418f,.37f);
    static float Neckline(float u){
        float side=Mathf.Min(Mathf.Repeat(u,1),1-Mathf.Repeat(u,1));
        return 27.32f+2.46f*Ease(0,.057f,side)+3.54f*Ease(.03f,.084f,side)
            +5.88f*Ease(.057f,.124f,side)+1.07f*Ease(.115f,.24f,side);
    }
    void Uniform(){
        var jersey=new PilotForm();
        V Vest(float t,float u,float rise=0)=>Torso(Mathf.Lerp(-3.9f,Neckline(u),t),u,.22f+rise);
        jersey.Patch(144,54,(t,u)=>Vest(t,u),(t,u)=>{
            float y=Vest(t,u).y;
            float w=Mathf.Abs(Mathf.Sin(u*2*Mathf.PI));
            float x=Mathf.Sin(2*Mathf.PI*u);
            float light=.48f+.35f*Bell(y,27,6.41f)-.61f*Bell(y,Under(w),1.2f)
                +.21f*Bell(y,7.2f+x*3.11f,1.15f)-.25f*Bell(y,8.57f+x*3.16f,.836f)
                -.41f*Bell(w,0,.131f)*Bell(y,25,5.44f)-.44f*Bell(y,2,2);
            return Paint("241a25","553946",light);
        });
        // Knit ribs run with the garment and follow its volume.
        for(int i=-15;i<=15;i++){
            if(i==0)continue;
            jersey.Patch(1,38,(t,u)=>Vest(.13f+.866f*t,(i+.15f*u)*.0085f,.069f),
                (t,u)=>Geo.C("392532"),false);
        }
        jersey.Patch(144,5,(t,u)=>Vest(1-.024f*t,u,.18f*Mathf.Sin(Mathf.PI*t)+.06f),
            (t,u)=>Geo.C(t<.21f?"281720":"38232f"));
        jersey.Patch(144,3,(t,u)=>Torso(Neckline(u),u,.303f-.39f*t),(t,u)=>Geo.C("231421"));
        for(int s=-1;s<=1;s+=2){
            jersey.Edge("20151e",.171f,t=>Torso(Under(Mathf.Sin(t*.7414f)),s*t*.118f,.37f),24);
            jersey.Patch(4,32,(t,u)=>Torso(16.7f+t*10.51f,s*(.001f+.0035f*u),.359f),
                (t,u)=>Geo.C("281b28"),false);
        }
        V Zip(float x,float y,float a)=>Torso(y+.62f,x*.0077f,a);
        jersey.Patch(10,8,(t,u)=>Zip(1.31f*(2*u-1),25.48f+1.19f*t,.552f),
            (t,u)=>Geo.C(t<.16f||u<.12f||u>.88f?"69381f":Brass),false);
        for(int i=-1;i<=1;i+=2)
            jersey.Line(Brass,.24f,Zip(i*.34f,26.27f,.9f),Zip(i*.54f,25.14f,1.46f),Zip(i*.68f,23.81f,1.29f));
        jersey.Line("ffbc50",.26f,Zip(-.84f,23.78f,1.29f),Zip(0,23.71f,1.31f),Zip(.84f,23.78f,1.29f));
        jersey.Make(spine,"Трикотаж и молния",V.zero);

        var skin=new PilotForm();
        V Neck(float t,float u)=>Torso(Mathf.Lerp(Neckline(u),51,t),u);
        skin.Patch(144,42,Neck,(t,u)=>{
            V p=Neck(t,u);
            float w=Mathf.Abs(p.x),below=Bell(p.y,27.94f,4.93f);
            float shade=1.28f*Bell(w,0,.29f)*below+.365f*Bell(w,0,1.44f)*below+.37f*Bell(w,13,3.72f)
                +.42f*Ease(40,47,p.y)+.41f*Bell(t,0,.042f);
            shade+=.24f*Bell(p.y,37.9f+w*.12f,.49f)*Bell(w,6,3.8f);
            return Paint("ffb184","be4b37",p.z>0?shade:.47f);
        });
        skin.Make(spine,"Шея, ключицы и декольте",V.zero,default,false,skin:true);
        var hollow=new PilotForm();
        for(int s=-1;s<=1;s+=2){
            hollow.Patch(4,15,(t,u)=>{
                float frac=Sq(t)*.0113f+u*.0028f*(1-t);
                return Torso(27.29f+4.71f*t,s*frac,.076f);
            },(t,u)=>Paint("ba4e36","ffa87e",Ease(.26f,1,t)+u*.28f),false);
        }
        hollow.Make(spine,"Тень в вырезе",V.zero,default,false,skin:true);
        Pendant();
        JacketPanels();
        Hood();
    }
    void Pendant(){
        var g=new PilotForm();
        for(int s=-1;s<=1;s+=2){
            V Cord(float t,float pad){
                float at=36.16f+6.64f*Mathf.Pow(t,1.31f);
                return Torso(at,s*.149f*t,.37f+pad-.78f*Mathf.Pow(t,7));
            }
            g.Edge("4c2620",.182f,t=>Cord(t,0),25);
            for(int j=0;j<7;j++){
                float a=j*.072f;
                g.Line("ffca6c",.106f,Cord(a,.15f),Cord(a+.027f,.15f),Cord(a+.057f,.15f));
            }
        }
        V pin=Torso(36.13f,0,.646f);
        V Gem(float a,float b,float z)=>pin+new V(a,b,z-.93f*b);
        for(int i=-1;i<=1;i+=2){
            g.Quad(Gem(i*.2f,.37f,.03f),Gem(i*2.85f,1.08f,.03f),Gem(i*1.86f,-.37f,.12f),Gem(i*.37f,-.76f,.19f),"7c4328");
            for(int j=0;j<3;j++)
                g.Sweep(j==0?"ffce71":"d48b38",new(Gem(i*.23f,.14f-j*.31f,.29f),.14f),
                    new(Gem(i*(1.34f-j*.19f),.38f-j*.34f,.32f),.24f),new(Gem(i*(2.76f-j*.46f),1.07f-j*.57f,.23f),.031f));
        }
        g.Ball(pin+new V(0,-.17f,.49f),.61f,.9f,.46f,Brass);
        g.Ball(pin+new V(0,-.16f,.84f),.38f,.58f,.24f,"31726b");
        g.Ball(pin+new V(-.09f,.09f,1.066f),.094f,.13f,.051f,Ivory,0,9);
        g.Make(spine,"Подвеска пилота",V.zero,default,false);
    }
}
