using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// The front of the glass is Z=0. Physical dimensions and touch coordinates
// share the same millimetre grid. The right edge is left clear for controls.
internal sealed class FieldTablet
{
    const string Rubber="29242a",Gasket="17171b",Shell="86805a",Edge="afa16b",Trim="534f40";
    public readonly Transform root,tag;
    public const float Width=536,Height=662;
    public static V Point(float x,float y,float z)=>new V(x,y,z)*.001f;
    readonly Camera eye;
    readonly Geo g=new();
    float rise;
    void Box(float x,float y,float z,float w,float h,float d,string tint,float rot=0)=>
        g.Box(Point(x,y,z),Point(w,h,d),tint,Q.Euler(0,0,rot));
    void Plate(float x,float y,float width,float height,float cut,float z,float thick,string colour,float bevel=0,string border=null){
        V EdgeAt(int i,float inset,float depth){
            float a=width*.5f-inset,b=height*.5f-inset,c=cut-inset*.43f;
            return (i&7) switch{
                0=>Point(x-a+c,y+b,depth),1=>Point(x+a-c,y+b,depth),
                2=>Point(x+a,y+b-c,depth),3=>Point(x+a,y-b+c,depth),
                4=>Point(x+a-c,y-b,depth),5=>Point(x-a+c,y-b,depth),
                6=>Point(x-a,y-b+c,depth),_=>Point(x-a,y+b-c,depth)};
        }
        for(int i=0;i<8;i++){
            var a=EdgeAt(i,bevel,z);var b=EdgeAt(i+1,bevel,z);
            var u=EdgeAt(i,0,z+bevel);var v=EdgeAt(i+1,0,z+bevel);
            g.Tri(Point(x,y,z),a,b,colour);
            if(bevel>0)g.Quad(a,u,v,b,border??colour);
            g.Quad(u,EdgeAt(i,0,z+thick),EdgeAt(i+1,0,z+thick),v,colour);
        }
    }
    void Stud(float x,float y){
        g.Rod(Point(x,y,1),Point(x,y,-4),11*.001f,.010f,Gasket,10);
        g.Rod(Point(x,y,-4),Point(x,y,-7),.007f,.0062f,"70695a",8);
        Box(x,y,-7.2f,9,2,1.3f,Gasket,x*.56f);
    }
    void Housing(){
        Plate(0,0,642,778,48,17,42,Rubber,12,Gasket);
        Plate(0,0,638,774,48,2,26,Shell,10,Edge);
        Plate(0,-6,585,713,32,-2,18,Rubber,6,Trim);
        Plate(0,-8,566,697,29,-4,11,Gasket,3,"47463d");
        Plate(0,-8,548,676,19,-6,6,"272c29",3,"76705c");
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j+=2){
                Stud(297*i,324*j);
                Box(i*274,j*353,14,79,10,36,Trim,-i*j*42);
            }
            Box(i*313,-102,28,21,328,50,Rubber);
            for(int n=0;n<12;n++)Box(i*314,-238+n*25.8f,16,24,12,34,Trim);
            Box(i*309,183,28,34,151,47,Trim);
        }
        for(int i=-1;i<=1;i++){
            Box(323,185+i*43,26,19,32,28,Rubber);
            Box(332,185+i*43,24,4,24,17,i==1?"ea722a":Edge);
        }
        Plate(-116,359,284,64,15,-9,16,"343133",4,Rubber);
        Plate(151,357,204,52,10,-8,14,Trim,3,Rubber);
        for(int i=-1;i<=1;i++)Box(188+i*32,357,-10,21,22,6,"!ff7a1b",-29);
        for(int i=0;i<7;i++)Box(82+i*6,356,-10,3,14,4,Gasket,-5);
        for(int i=-4;i<=4;i++)Box(i*11,-365,-3,6,15,12,Gasket,19);
        // Shock protected amber aerial with a collar and a glass insert.
        void Ring(float a,float b,float r,float s,string c)=>g.Rod(Point(179,a,31),Point(179,b,31),r*.001f,s*.001f,c,10);
        Ring(376,390,34,33,Trim);Ring(390,404,28,26,Rubber);
        Ring(404,419,23,23,"!ffbe21");Ring(419,426,26,26,Gasket);
        Ring(426,465,25,24,"484539");Ring(465,473,24,18,Rubber);
        for(int i=0;i<3;i++)Ring(432+8*i,436+8*i,25,25,Trim);
        Box(213,-371,-7,42,20,16,Rubber);
        Box(213,-372,-14,22,10,8,Gasket);
        Plate(-189,-364,135,25,6,-6,10,Trim);
        for(int i=0;i<36;i++)Box(-249+Mathf.Pow(i,1.12f)*2.1f,-364,-7,i%3==0?2.54f:1,15,2,"c0ae85");
    }
    void Glove(){
        // One continuous run of stitched leather from wrist to thumbtip. The
        // four fingers curl behind the housing and don't pierce the front rim.
        const string leather="ef7917",sun="ff9427",fold="cc5715",seam="8c3918";
        const string cloth="ed5d18",tape="e7ccb1";
        V pin=Point(-414,-183,34),elbow=Point(-621,-575,-42);
        V along=(elbow-pin).normalized;
        void Cuff(float a,float b,float r,float s,string c)=>g.Rod(pin+along*a*.001f,pin+along*b*.001f,r*.001f,s*.001f,c,14);
        Cuff(70,98,105,117,cloth);Cuff(98,145,117,115,cloth);
        Cuff(145,152,115,118,fold);Cuff(152,209,118,122,tape);
        Cuff(209,214,122,123,"c4a58c");Cuff(214,455,123,155,cloth);
        Cuff(24,33,96,105,Gasket);Cuff(33,66,105,108,"392934");Cuff(66,80,108,108,Rubber);
        Cuff(80,85,108,106,Gasket);
        Cuff(-6,4,91,97,leather);Cuff(4,23,97,98,fold);Cuff(23,26,98,98,seam);
        // Rings follow the natural opposition of the thumb. Tilt the sections
        // across the wrist and gradually flatten the pad against the case.
        var rings=new (float x,float y,float z,float a,float b,float roll)[]{
            (-420,-194,34,81,79,27),(-406,-168,32,89,82,25),
            (-390,-133,31,86,80,21),(-380,-96,30,82,78,18),
            (-371,-59,28,74,73,18),(-359,-25,19,64,65,21),
            (-344,5,4,53,56,22),(-334,26,-11,47,45,24),
            (-325,42,-19,43,42,22),(-321,51,-24,44,42,22),
            (-312,75,-31,43,38,22),(-303,96,-33,39,34,20),
            (-298,109,-34,36,30,20),(-294,119,-35,30,25,17),
            (-291,127,-35,22,18,16),(-290,131,-36,11,11,12),(-289,132,-36,2,2,9)
        };
        V Knot(int r,float a,float shell=1){
            var h=rings[r];float rad=h.roll*Mathf.Deg2Rad;
            float dx=h.a*Mathf.Cos(a)*shell;
            float x=h.x+dx*Mathf.Cos(rad),y=h.y-dx*Mathf.Sin(rad);
            float z=h.z+h.b*Mathf.Sin(a)*shell;
            if(x> -328&&z> -21)z=Mathf.Lerp(z,-21,Mathf.InverseLerp(-328,-310,x));
            return Point(x,y,z);
        }
        const int steps=16;
        for(int i=1;i<rings.Length;i++){
            for(int j=0;j<steps;j++){
                float a=j*Mathf.PI*2/steps,b=(j+1)*Mathf.PI*2/steps;
                string shade=j<6||j>14?fold:j>8&&j<12?sun:leather;
                if(i==9)shade=fold;
                if(i<=5&&j>=12&&j<=14)shade="db6314";
                g.Quad(Knot(i-1,a),Knot(i-1,b),Knot(i,b),Knot(i,a),shade);
            }
            if(i<14){
                V a=Knot(i-1,4.27f,1.008f),b=Knot(i,4.27f,1.008f);
                g.Rod(a,b,.00125f,.00125f,fold,5);
                g.Rod(V.Lerp(a,b,.31f),V.Lerp(a,b,.65f),.0014f,.0014f,"ffae4d",5);
            }
        }
        for(int i=0;i<4;i++){
            var knuckle=Point(-371+i*5,-68+i*44,55);
            var grip=Point(-291,-50+i*45,93);
            g.Rod(knuckle,grip,.030f,.025f,fold,9);
            g.Ball(knuckle,Point(40,28,30),fold,10,5,Q.Euler(0,0,-12));
            g.Rod(grip,grip+Point(36,-14,-2),.024f,.016f,leather,8);
        }
    }
    Transform Fob(){
        Plate(0,-62,61,73,11,-4,9,"e8b166",4,"764525");
        for(int i=0;i<3;i++){
            float y=-48-i*10,s=9+i*5;
            g.Tri(Point(-s,y-15,-5),Point(0,y,-5),Point(s,y-15,-5),Rubber);
        }
        Box(0,-83,-5,6,9,2,Rubber);
        g.Rod(Point(0,-33,-3),Point(0,-33,-6),.007f,.007f,Gasket);
        V Eye(int i)=>Point(0,-16+Mathf.Cos(i*Mathf.PI/7)*18,Mathf.Sin(i*Mathf.PI/7)*11);
        for(int i=0;i<14;i++)g.Bar(Eye(i),Eye(i+1),.006f,.006f,"baaea1");
        var t=g.Make(root,"Бирка лесничества");
        t.localPosition=Point(213,-371,-16);return t;
    }
    public FieldTablet(Camera camera){
        eye=camera;
        Housing();Glove();
        root=g.Make(eye.transform,"Планшет   /   ПП-17");
        g.Reset();tag=Fob();
        var props=new MaterialPropertyBlock();props.SetFloat("_Held",1);
        foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>()){
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.SetPropertyBlock(props);
        }
        root.gameObject.SetActive(false);
    }
    public void Show(bool open,float t,float dt){
        if(!open){
            if(root.gameObject.activeSelf)root.gameObject.SetActive(false);
            rise=0;return;
        }
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
        rise=Mathf.Min(1,rise+dt*5.45f);
        float lower=Mathf.Pow(1-rise,3);
        float z=.208f;
        float scale=2*z*Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f)*1000/964*Mathf.Min(1,eye.aspect/.926f);
        root.localPosition=new V(.003f,-.004f-.253f*lower+.00048f*Mathf.Sin(t*1.72f),z);
        root.localRotation=Q.Euler(-2.2f+32*lower,-3.22f,-1.62f-14*lower);
        root.localScale=V.one*scale;
        tag.localRotation=Q.Euler(0,7*Mathf.Sin(t*1.5f),-12+7*Mathf.Sin(t*2.7f)+41*lower);
    }
}
