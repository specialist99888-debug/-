using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using A=Contract.Animal;
using K=Contract.Breed;
using State=Contract.Temper;

// Wildlife is made from cross sections along the spine. The colour breaks
// belong to the coat and travel with it, including the pale deer rump and
// the dark, standing ridge on a boar. The same bones drive rest and flight.
public sealed partial class WildArt
{
    const string Onyx="241c27",Glint="fff1c8",Horn="eacc90",Umber="57362d";
    static V P(float x,float y,float z)=>new V(x,y,z);
    static readonly V Up=V.up,F=V.forward,Side=V.right;
    static readonly int[] Both={-1,1};
    readonly Transform body,neck,skull,tail;
    readonly Transform[] ear=new Transform[2],wing=new Transform[2],fan=new Transform[2],folded=new Transform[2];
    readonly Transform[,] limbs=new Transform[4,3];
    public readonly Transform root;
    public readonly K kind;
    readonly bool deer,stag,bird;
    readonly float height,seed;
    float phase,grazing,flying,startled,fallen;
    int serial=-1;

    // z, centre height, radius in x, distance to crest and to belly.
    static void Coat(Geo g,string ridge,string coat,string shadow,string under,
        params (float z,float y,float w,float h,float drop)[] profiles){
        const int n=12;
        V Pt(int i,int j){
            var v=profiles[i];float angle=(j%n)*Mathf.PI*2/n;
            float y=Mathf.Cos(angle);
            return new V(Mathf.Sin(angle)*v.w,v.y+y*(y<0?v.drop:v.h),v.z);
        }
        int end=profiles.Length-1;
        for(int j=0;j<n;j++){
            int side=Mathf.Min(j,n-1-j);
            string c=side==0?ridge:side<3?coat:side<5?shadow:under;
            for(int i=1;i<=end;i++){
                V a=Pt(i-1,j),b=Pt(i,j),d=Pt(i-1,j+1),e=Pt(i,j+1);
                g.Tri(a,b,e,c);g.Tri(a,e,d,c);
            }
            g.Tri(Pt(0,j),Pt(0,j+1),P(0,profiles[0].y,profiles[0].z),shadow);
            g.Tri(Pt(end,j+1),Pt(end,j),P(0,profiles[end].y,profiles[end].z),coat);
        }
    }
    // A diamond-section tapered tuft, feather, or ear. Every edge closes.
    static void Leaf(Geo g,V from,V bend,V tip,V breadth,V face,string light,string dark){
        V a=bend-breadth,b=bend+breadth,c=bend+face,d=bend-face;
        if(V.Dot(V.Cross(c-a,tip-a),face)<0)(a,b)=(b,a);
        g.Tri(a,c,tip,light);g.Tri(c,b,tip,dark);g.Tri(b,d,tip,dark);g.Tri(d,a,tip,light);
        g.Tri(c,a,from,light);g.Tri(b,c,from,dark);g.Tri(d,b,from,dark);g.Tri(a,d,from,light);
    }
    static void Quill(Geo g,V a,V b,float w,float thick,string dark,string top){
        V cross=V.Cross(Up,b-a).normalized;
        Leaf(g,a,V.Lerp(a,b,.42f),b,cross*w,Up*thick,top,dark);
    }
    static Transform Place(Geo g,Transform parent,string name,V p){
        Transform t=g.Make(parent,name);t.localPosition=p;return t;
    }
    public WildArt(Transform parent,K species,int slot=0){
        kind=species;stag=species==K.Stag;deer=stag||species==K.Hind;bird=species==K.Raven;
        root=ShiftArt.Joint(parent,species switch{K.Stag=>"Рогач",K.Hind=>"Лань",K.Boar=>"Секач",_=>"Ворон"},V.zero);
        seed=slot*2.174f;phase=seed;
        height=bird?.226f:deer?1.041f:.574f;
        if(bird){
            body=Place(RavenChest(),root,"Киль",Up*height);
            neck=ShiftArt.Joint(body,"Зоб",P(0,.039f,.096f));
            skull=Place(RavenHead(),neck,"Клюв и маска",P(0,.062f,.036f));
            tail=Place(RavenTail(),body,"Косицы",P(0,-.013f,-.076f));
            foreach(int s in Both)BirdBones(s);
        }else{
            body=Place(deer?DeerChest():BoarChest(),root,"Грудная клетка",Up*height);
            neck=Place(deer?DeerNeck():BoarNeck(),body,"Загривок",deer?P(0,.047f,.397f):P(0,.014f,.316f));
            skull=Place(deer?DeerHead():BoarHead(),neck,"Морда",deer?P(0,.481f,.242f):P(0,-.065f,.263f));
            tail=Place(deer?Flag():Brush(),body,"Хвост",deer?P(0,.128f,-.618f):P(0,.119f,-.627f));
            foreach(int s in Both){
                ear[(s+1)/2]=Place(Ear(s),skull,"Ухо",deer?P(s*.092f,.072f,-.06f):P(s*.163f,.147f,-.021f));
                Leg(s,true);Leg(s,false);
            }
        }
        if(!stag&&deer)root.localScale=new V(.94f,.95f,.945f);
    }
    Geo DeerChest(){
        var g=new Geo();
        Coat(g,stag?"^603729":"^86452a",stag?"^984b2c":"^bc6234","^81432d","^e1ae74",
            (-.686f,.012f,.106f,.124f,.13f),(-.57f,.033f,.232f,.213f,.263f),(-.382f,.016f,.256f,.256f,.304f),
            (-.156f,.026f,.225f,.221f,.245f),(.138f,0,.259f,.256f,.297f),(.4f,-.004f,.252f,.266f,.328f),(.542f,.017f,.163f,.184f,.216f));
        // One tapering pale rump under the flag, with no separate lobes.
        Coat(g,"bb8052","e1b581","cc9362","f6cf9d",
            (-.701f,-.017f,.097f,.101f,.081f),(-.637f,-.017f,.193f,.148f,.144f),(-.515f,-.012f,.211f,.051f,.115f));
        foreach(int s in Both){
            for(int i=0;i<5;i++){
                float z=i*.162f-.34f;
                g.Ball(P(.208f*s,.159f+.014f*(i%2),z),P(.018f,.019f,.027f),stag?"b76937":"f1bd76",6,3);
            }
        }
        return g;
    }
    static Geo DeerNeck(){
        var g=new Geo();
        V a=P(0,.103f,.068f),b=P(0,.41f,.194f);
        g.Ball(P(0,.03f,-.042f),P(.235f,.265f,.262f),"^82412d",11,7,Q.Euler(22,0,0));
        g.Rod(P(0,-.16f,-.13f),a,.222f,.203f,"^7a3a29",10);
        g.Rod(a,b,.205f,.134f,"^89402b",10);
        g.Rod(b,P(0,.499f,.257f),.134f,.136f,"^ae5a34");
        g.Ball(a,P(.212f,.23f,.186f),"^89442d",9,6,Q.Euler(22,0,0));
        Leaf(g,P(0,.47f,.387f),P(0,.276f,.307f),P(0,-.146f,.192f),Side*.096f,F*.049f,"eeb474","ba6e40");
        for(int j=0;j<5;j++){
            V n=V.Lerp(P(0,.085f,-.067f),P(0,.441f,.089f),j*.25f);
            Leaf(g,n+Up*.061f,n,n-Up*.13f-F*.113f,Side*.082f,-F*.045f,"^55312b","^422631");
        }
        return g;
    }
    Geo DeerHead(){
        var g=new Geo();
        Coat(g,"^a4522b","^c37442","^91442a","eebd8a",
            (-.14f,.02f,.075f,.098f,.117f),(-.038f,.034f,.156f,.129f,.18f),
            (.103f,.025f,.145f,.114f,.15f),(.239f,-.034f,.094f,.095f,.092f),(.333f,-.065f,.081f,.056f,.062f));
        g.Ball(P(0,-.069f,.331f),P(.086f,.05f,.045f),Onyx,9,5);
        Coat(g,"b4744d","ce8c54","cf9769","f2be86",
            (.051f,-.077f,.113f,.067f,.061f),(.204f,-.095f,.089f,.042f,.038f),(.312f,-.102f,.063f,.027f,.033f));
        foreach(int s in Both)
            g.Rod(P(s*.082f,-.095f,.245f),P(s*.055f,-.106f,.324f),.005f,.007f,Umber,5);
        foreach(int s in Both){
            Eye(g,P(s*.143f,.057f,.079f),s,.035f);
            g.Rod(P(s*.152f,.095f,.039f),P(s*.135f,.082f,.155f),.017f,.008f,"4e2727",5);
            g.Rod(P(.133f*s,.017f,.112f),P(.094f*s,-.062f,.242f),.012f,.004f,"edba80",5);
            g.Ball(P(.046f*s,-.062f,.369f),P(.014f,.009f,.009f),"815245",6,3);
            if(stag)Crown(g,s);
        }
        return g;
    }
    static void Eye(Geo g,V p,int side,float size){
        g.Ball(p,new V(.62f,.98f,1.21f)*size,Onyx,8,5);
        g.Ball(p+Side*(side*.32f*size),new V(.41f,.79f,.912f)*size,"5c3022",8,5);
        g.Ball(p+new V(side*.61f,.041f,.12f)*size,new V(.19f,.626f,.54f)*size,"15111d",7,4);
        g.Ball(p+new V(side*.73f,.37f,.32f)*size,V.one*(size*.211f),Glint,6,3);
    }
    Geo Ear(int s){
        var g=new Geo();
        V b=P(s*(deer?.111f:.062f),deer?.082f:.063f,-.053f);
        V tip=deer?P(s*.239f,.196f,-.084f):P(s*.137f,.132f,-.193f);
        V w=P(-s*.044f,.058f,0);
        Leaf(g,P(-.012f*s,0,.016f),b,tip,w,F*.042f,deer?"874126":"47252a",deer?"592c26":"2e2429");
        Leaf(g,F*.032f,b+F*.031f,V.Lerp(b,tip,.81f)+F*.022f,w*.69f,F*.022f,deer?"f4b57a":"a45845",deer?"b26247":"743436");
        return g;
    }
    static void Crown(Geo g,int s){
        V H(float x,float y,float z)=>P(s*x,y,z);
        var branch=new[]{H(.081f,.12f,.006f),H(.115f,.239f,-.047f),H(.224f,.317f,-.138f),
            H(.316f,.436f,-.205f),H(.385f,.59f,-.24f),H(.369f,.775f,-.193f)};
        void Bone(V a,V b,float r,float e,int n){
            g.Rod(a,b,r,e,n>=3?Horn:n>=1?"bb834e":"916341",7);
            if(e>0)g.Ball(b,V.one*(e*1.1f),n>=3?Horn:"b78556",7,4);
        }
        for(int i=0;i<branch.Length-1;i++)Bone(branch[i],branch[i+1],.042f-i*.006f,i==4?0:.036f-i*.006f,i);
        g.Rod(branch[0]+Up*.04f,branch[0]+Up*.073f,.058f,.052f,"bb855a",9);
        V[] tips={H(.15f,.46f,.125f),H(.262f,.612f,.058f),H(.32f,.723f,-.048f),H(.501f,.755f,-.265f)};
        for(int j=0;j<tips.Length;j++){
            var mid=V.Lerp(branch[j+1],tips[j],.48f)+P(s*.022f,-.019f,.028f);
            Bone(branch[j+1],mid,.028f,.018f,j+1);Bone(mid,tips[j],.018f,0,3);
        }
    }
    static Geo Flag(){
        var g=new Geo();
        Leaf(g,F*.06f,P(0,-.048f,-.074f),P(0,-.16f,-.127f),Side*.094f,Up*.06f,"81412c","edcea6");
        g.Rod(P(0,-.085f,-.067f),P(0,-.192f,-.111f),.067f,0,"ffffda",7);
        return g;
    }
    static Geo Brush(){
        var g=new Geo();
        V a=P(.045f,-.086f,-.116f),b=P(.048f,-.277f,-.11f);
        g.Rod(F*.023f,a,.031f,.019f,"643631",6);g.Rod(a,b,.02f,.013f,"683d31",6);
        g.Rod(b+Up*.06f,b-Up*.08f,.035f,0,Onyx,6);return g;
    }
    static Geo BoarChest(){
        var g=new Geo();
        Coat(g,"^31232c","^60413a","^493039","^38232c",
            (-.671f,-.03f,.133f,.169f,.13f),(-.555f,0,.25f,.248f,.268f),(-.33f,0,.304f,.273f,.29f),
            (-.042f,.011f,.337f,.321f,.336f),(.199f,.043f,.346f,.348f,.361f),(.446f,0,.247f,.277f,.227f));
        for(int i=0;i<12;i++){
            float z=-.43f+i*.077f;
            V a=P(0,.236f+.112f*Mathf.Sin(3.2f*(z+.39f)),z);
            Leaf(g,a-Up*.136f,a,a+P(0,.068f+.03f*(i%3),-.123f),Side*.107f,F*.061f,"^4f3436","^322331");
        }
        foreach(int s in Both)for(int i=0;i<6;i++){
            V a=P(s*(.29f+.019f*(i%2)),.173f+.022f*i,.067f*i-.136f);
            Leaf(g,a-Side*(s*.088f),a,a+P(s*.022f,-.085f,-.117f),Up*.046f,Side*(s*.041f),"^84503d","^533238");
        }
        return g;
    }
    static Geo BoarNeck(){
        var g=new Geo();
        Coat(g,"^4a3130","^754337","^4d3031","^332531",
            (-.139f,.037f,.31f,.334f,.297f),(.109f,.022f,.273f,.299f,.253f),(.315f,-.042f,.23f,.223f,.202f));
        return g;
    }
    static Geo BoarHead(){
        var g=new Geo();
        Coat(g,"^5f392c","^754337","^503034","^37232d",
            (-.145f,.022f,.224f,.236f,.187f),(.015f,.024f,.247f,.222f,.243f),
            (.159f,-.007f,.206f,.152f,.179f),(.338f,-.072f,.127f,.086f,.075f));
        g.Ball(P(0,-.064f,.353f),P(.141f,.092f,.049f),"a76050",10,6);
        foreach(int s in Both){
            g.Ball(P(.061f*s,-.053f,.396f),P(.023f,.031f,.013f),"331c28",6,4);
            Eye(g,P(.218f*s,.054f,.123f),s,.031f);
            g.Rod(P(s*.206f,.062f,.184f),P(s*.238f,.134f,.012f),.025f,.052f,"^3a2526",6);
            V a=P(s*.14f,-.136f,.202f),b=P(s*.224f,-.113f,.311f),c=P(s*.246f,-.05f,.339f);
            g.Rod(a,b,.052f,.041f,"bc8451",8);
            g.Rod(b,c,.041f,.026f,"e8bb7e",8);
            g.Rod(c,P(s*.229f,.029f,.331f),.026f,0,Glint,8);
            for(int j=0;j<3;j++){
                V t=P(s*.218f,-.022f-.042f*j,.036f);
                Leaf(g,t-Side*(s*.068f),t,t+P(s*.084f,-.052f,-.114f),Up*.065f,Side*(s*.052f),"^6b4236","^432837");
            }
        }
        return g;
    }
}
