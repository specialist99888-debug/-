using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

// Mira leans on the cargo hatch with one elbow planted on the worktop.
// All meshes move with the airship. Local +Z faces the boarding ramp.
internal sealed class Mira
{
    const string Skin="ffb581",Blush="e78a61",Lip="6c2b23",Ear="ed9567",
        Hair="622e2c",Mid="893f31",Shade="3e222b",Shine="bd5f35",Jack="f5691d",
        Buff="ffba2d",Gold="ffd16d",LeatherBand="774338",Ivory="fff1d2";
    static V P(float x,float y,float z)=>new V(x,y,z)*.001f;
    static V X=V.right,Y=V.up,Z=V.forward;
    readonly Transform root,head,tail,chinHand,curl,arm,smile;
    readonly Transform[] lids=new Transform[2],focus=new Transform[2],brows=new Transform[2];
    float attentive,nod;
    public Mira(Transform hull){
        root=Joint(hull,"Мира    Пилот рейса 17",new V(0,4.215f,-26.531f));
        head=Joint(root,"Лицо",P(55,562,-4));
        MakeFace();
        var hair=new Geo();
        Coiffure(hair);
        hair.Make(head,"Каштановые пряди");
        var plume=new Geo();
        plume.Ball(P(-44,13,-63),P(117,131,113),Hair,10,7,Q.Euler(0,12,22));
        for(int i=0;i<6;i++){
            V a=P(17-14*i,58-i*27,-42);
            V b=P(-157-i*8,144-i*60,-113-i*8);
            V mid=V.Lerp(a,b,.62f)+P(-4,39,0);
            plume.Rod(a,mid,.061f,.059f,i>3?Shade:Hair);
            Lock(plume,mid,b,Y*.068f,new V(-.008f,.025f,.053f),i%2==1?Mid:Hair,Shade);
        }
        tail=plume.Make(head,"Хвост");tail.localPosition=P(-215,36,-151);
        var strand=new Geo();
        Tress(strand,V.zero,P(7,-96,33),P(-18,-201,62),.028f,Mid);
        curl=strand.Make(head,"Висок");curl.localPosition=P(-185,38,107);
        var lips=new Geo();
        lips.Ball(P(1,1,0),P(35,12,9),Lip,14,5,Q.Euler(0,0,9));
        lips.Ball(P(0,5,4),P(28,5,7),Ivory,12,4,Q.Euler(0,0,9));
        smile=lips.Make(head,"Улыбка");smile.localPosition=P(0,-95,185);
        var uniform=new Geo();
        Coat(uniform);uniform.Make(root,"Куртка пилота");
        var glove=new Geo();
        RestingHand(glove);chinHand=glove.Make(root,"Опора под щекой");
        var near=new Geo();
        LowerArm(near);arm=near.Make(root,"Рука на прилавке");
        var props=new MaterialPropertyBlock();
        props.SetFloat("_CrewPortrait",1);
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>())r.SetPropertyBlock(props);
    }
    void MakeFace(){
        var g=new Geo();
        var bands=new (float y,float radius,float back,float front)[]{
            (-196,18,81,120),(-179,54,20,149),(-156,95,-38,164),(-132,127,-83,175),
            (-97,162,-118,184),(-47,198,-155,196),(13,207,-179,196),
            (85,202,-189,195),(146,171,-148,150),(188,111,-95,110),(208,6,-5,14)
        };
        V SkinPoint(int i,int j){
            var row=bands[i];float angle=j*Mathf.PI/13f;
            float f=Mathf.Cos(angle),a=Mathf.Sin(angle);
            // Flatten the facial plane slightly beneath the eyes.
            if(f>0)f=Mathf.Pow(f,.71f);
            return P(a*row.radius,row.y,(row.front+row.back)*.5f+f*(row.front-row.back)*.5f);
        }
        for(int i=0;i<bands.Length-1;i++)for(int j=0;j<26;j++)
            g.Quad(SkinPoint(i,j),SkinPoint(i,j+1),SkinPoint(i+1,j+1),SkinPoint(i+1,j),i==0?Blush:Skin);
        for(int i=0;i<2;i++){
            int side=2*i-1;
            var eye=new Geo();var iris=new Geo();var brow=new Geo();
            V at=P(76*side,-5,182);
            V E(float x,float y,float z)=>P(x*side,y,z);
            var tilt=Q.Euler(0,14*side,side*6);
            // Eyeliner, warm sclera, iris and twin reflected points.
            eye.Ball(P(0,3,-2),P(52,36,14),Shade,14,6);
            eye.Ball(P(0,-1,1),P(48,31,14),Ivory,14,6);
            eye.Tri(E(30,18,6),E(66,29,1),E(43,3,7),Ink);
            eye.Tri(E(33,14,7),E(57,36,5),E(43,8,7),Shade);
            iris.Ball(P(0,0,0),P(24,30,10),Shade,14,6);
            iris.Ball(P(0,0,3),P(18,27,11),"784025",14,6);
            iris.Ball(P(0,4,8),P(12,21,10),Ink,12,5);
            iris.Ball(P(7,15,16),P(6,7,3),"!fffde2",8,5);
            iris.Ball(P(-8,-9,16),P(3,3,2),Ivory,7,4);
            brow.Rod(E(-35,0,0),E(20,13,-5),.008f,.012f,Shade,7);
            brow.Rod(E(19,13,-5),E(53,5,-12),.012f,.002f,Shade,7);
            lids[i]=eye.Make(head,"Веки");lids[i].localPosition=at;lids[i].localRotation=tilt;
            focus[i]=iris.Make(lids[i],"Взгляд");
            brows[i]=brow.Make(head,"Бровь");brows[i].localPosition=at+P(0,57,9);brows[i].localRotation=tilt;
            g.Ball(E(194,-24,-15),P(39,51,29),Ear,10,6);
            g.Ball(E(202,-28,3),P(21,27,17),Blush,10,6);
            g.Ball(E(204,-70,3),P(11,14,10),Gold,8);
            g.Ball(E(123,-51,158),P(36,15,6),"fa9168",12,4,Q.Euler(0,24*side,6*side));
            for(int j=0;j<3;j++)
                g.Ball(E(103+j*14,-51+j%2*9,173-j*7),P(3,3,3),Mid,5,4);
            if(side==-1){
                g.Box(E(139,-60,152),P(47,17,5),Ivory,Q.Euler(0,-33,-10));
                g.Box(E(140,-60,155),P(17,17,5),"e3c696",Q.Euler(0,-33,-10));
            }
        }
        g.Ball(P(1,-41,201),P(17,14,16),Blush,11,5);
        g.Ball(P(3,-36,212),P(11,7,9),Skin,9,4);
        g.Rod(P(-43,-86,180),P(-12,-99,185),.003f,.005f,Lip,7);
        g.Rod(P(-13,-99,185),P(15,-96,185),.005f,.005f,Lip,7);
        g.Rod(P(15,-96,185),P(50,-77,179),.005f,.0025f,Lip,7);
        g.Make(head,"Веснушки");
    }
    static void Tress(Geo g,V a,V mid,V tip,float radius,string colour){
        g.Rod(a,mid,radius*1.1f,radius,colour,9);
        g.Ball(mid,V.one*(radius*1.036f),colour,10,5);
        g.Rod(mid,tip,radius,.001f,colour,8);
        V to=V.Lerp(mid,tip,.61f);
        g.Tri(mid+Z*(radius*1.04f)-Y*.003f,mid+Z*(radius*1.035f)+Y*.004f,to+Z*(radius*.416f),Shine);
    }
    void Coiffure(Geo g){
        g.Ball(P(0,58,-84),P(249,202,192),Shade,17,10);
        g.Ball(P(-6,151,-13),P(230,136,232),Hair,16,8);
        for(int i=-1;i<=1;i+=2){
            g.Ball(P(i*194,75,7),P(58,116,132),Hair,11,7,Q.Euler(11,0,7*i));
            Tress(g,P(175*i,114,39),P(181*i,11,118),P(168*i,-158,153),.032f,Hair);
            Tress(g,P(193*i,82,-34),P(197*i,-42,-95),P(204*i,-167,-74),.045f,Shade);
            Tress(g,P(i*96,67,-179),P(i*93,-75,-176),P(108*i,-204,-105),.089f,Hair);
        }
        g.Ball(P(-175,1,-178),P(62,86,66),Gold,10,6);
        for(int i=0;i<3;i++){
            Tress(g,P(72,159+i*18,154-i*12),P(2-i*42,126-i*27,199-i*4),P(-151-i*20,94-i*26,167-i*15),.041f-i*.005f,i==0?Mid:Hair);
        }
        Tress(g,P(-56,147,172),P(60,119,189),P(174,35,147),.048f,Mid);
        Tress(g,P(128,148,138),P(178,86,141),P(249,-11,69),.042f,Hair);
        Tress(g,P(161,134,87),P(226,63,74),P(249,2,146),.023f,Mid);
        // Aviation goggles and riveted brass rims.
        for(int i=-1;i<=1;i+=2){
            V a=P(108*i,180,181);
            var q=Q.Euler(-28,23*i,8*i);
            V F=q*Z;
            g.Bar(a,P(i*234,92,55),.059f,.044f,LeatherBand);
            g.Bar(P(i*232,94,58),P(i*225,85,-117),.059f,.046f,Ink);
            g.Rod(a-F*.045f,a+F*.028f,.105f,.109f,Ink,14);
            g.Rod(a+F*.025f,a+F*.049f,.103f,.099f,Gold,14);
            g.Rod(a+F*.045f,a+F*.055f,.087f,.084f,"43363b",14);
            g.Ball(a+F*.055f,P(78,78,15),"42576d",14,6,q);
            g.Box(a+q*P(14,20,69),P(19,83,7),Bolt,q*Q.Euler(0,0,-38));
            g.Box(a+q*P(-10,26,72),P(7,63,7),Ivory,q*Q.Euler(0,0,-38));
        }
        g.Bar(P(-51,181,242),P(51,181,242),.033f,.039f,LeatherBand);
        g.Bar(P(-18,186,262),P(18,186,262),.029f,.014f,Gold);
    }
    static void Coat(Geo g){
        V hip=P(-129,-325,-501),chest=P(-63,236,-255);
        V along=(chest-hip).normalized;
        g.Rod(hip,chest,.212f,.248f,Jack,12);
        g.Rod(hip-along*.114f,hip+along*.066f,.211f,.244f,LeatherBand,12);
        for(int i=-1;i<=1;i+=2){
            g.Rod(hip+P(i*105,0,0),P(-109+i*148,-967,-594),.126f,.113f,Rust,10);
            g.Ball(P(-110+i*147,-917,-580),P(113,81,172),Leather,9);
        }
        g.Ball(chest,P(274,247,233),Jack,14,9);
        g.Ball(P(-91,367,-328),P(312,176,261),Rust,13,7,Q.Euler(-5,10,7));
        g.Ball(P(-96,384,-306),P(296,166,224),Jack,14,7,Q.Euler(-5,9,7));
        g.Rod(P(-44,217,-144),P(43,459,-73),.102f,.094f,Blush,12);
        g.Rod(P(-50,207,-171),P(18,362,-111),.143f,.125f,Coal,11);
        g.Ball(P(-63,203,-187),P(257,157,189),Coal,13,7);
        g.Ball(P(-62,95,-140),P(212,178,157),Coal,16,7);
        g.Tri(P(-48,137,19),P(-84,341,-36),P(79,324,-15),LeatherBand);
        for(int i=-1;i<=1;i+=2){
            g.Rod(P(-79+i*163,-149,-186),P(-43+i*207,334,-193),.077f,.095f,Ink,10);
            g.Bar(P(-64+i*134,-32,-91),P(-37+i*146,269,26),.125f,.055f,Coal);
            g.Bar(P(-38+i*146,253,23),P(-50+i*178,383,-214),.118f,.056f,Coal);
            var badge=P(-33+i*145,216,51);
            g.Box(badge,P(89,71,16),Gold,Q.Euler(0,0,9*i));
            g.Box(badge+P(0,0,9),P(61,41,12),LeatherBand,Q.Euler(0,0,9*i));
            g.Bar(P(-42,87,38),P(-29+i*121,328,-46),.026f,.033f,"8c6854");
        }
        g.Rod(P(-20,101,43),P(-18,145,48),.013f,.014f,Bolt,7);
        void Sleeve(V a,V b,float r,float s){
            g.Ball(a,V.one*r,Jack,11,7);
            g.Rod(a,b,r,s,Jack,11);
            g.Ball(b,V.one*s,Rust,10,6);
            g.Rod(V.Lerp(a,b,.36f),V.Lerp(a,b,.58f),r+.004f,r+.004f,Tape,11);
            g.Rod(V.Lerp(a,b,.58f),V.Lerp(a,b,.599f),r+.004f,r+.004f,LeatherBand,11);
        }
        Sleeve(P(203,257,-152),P(401,111,125),.139f,.117f);
        Sleeve(P(-289,287,-115),P(-449,137,215),.153f,.131f);
        // Rolled right sleeve on the planted elbow.
        var hinge=P(398,127,137);var end=P(315,364,128);
        g.Rod(hinge,end,.128f,.088f,Jack,11);
        g.Ball(hinge,P(135,127,123),Jack,11);
        g.Rod(P(331,317,130),P(316,366,125),.108f,.103f,Rust,11);
        g.Rod(P(315,363,125),P(294,414,122),.096f,.091f,Ink,11);
        g.Ball(P(304,405,126),P(77,54,78),Buff,11);
    }
    static void RestingHand(Geo g){
        g.Rod(P(15,-38,0),P(0,59,3),.079f,.081f,Buff,10);
        g.Ball(P(0,35,3),P(79,89,80),Buff,11,7);
        for(int i=0;i<4;i++){
            V a=P(20,40,52-i*31),b=P(-13,110-i*6,48-i*35);
            Capsule(g,a,b,.023f,i%2==0?Safety:Buff);
            Capsule(g,b,b+P(-36,6,-3),.022f,Buff);
        }
        Capsule(g,P(-5,25,48),P(-71,60,67),.032f,Gold);
    }
    static void LowerArm(Geo g){
        var elbow=P(-437,124,213);var wrist=P(-129,95,307);
        g.Ball(elbow,P(133,124,121),Jack,12,7);
        g.Rod(elbow,wrist,.117f,.093f,Jack,12);
        var a=V.Lerp(elbow,wrist,.78f);
        g.Rod(a,wrist,.113f,.102f,Rust,11);
        g.Rod(wrist,wrist+P(38,1,7),.092f,.088f,Ink,11);
        g.Ball(P(-27,77,326),P(105,65,112),Buff,11);
        for(int i=0;i<4;i++){
            var finger=P(8,53,393-i*36);
            var tip=finger+P(118+Mathf.Sin((i+.15f)*1.12f)*33,-21,-8);
            Capsule(g,finger,tip,.024f,Buff);
            Capsule(g,tip,tip+P(29,-7,-7),.022f,Safety);
        }
        Capsule(g,P(-26,85,275),P(71,76,254),.037f,Gold);
    }
    public void Pose(float t,float dt,V eye,bool sale){
        V aim=eye-head.position;
        bool nearby=aim.sqrMagnitude<20&&aim.z>.24f;
        attentive=Mathf.MoveTowards(attentive,nearby?1:0,dt*3);
        nod=Mathf.MoveTowards(nod,sale?1:0,dt*2);
        float tilt=Mathf.Clamp(Mathf.Atan2(aim.x,Mathf.Max(.35f,aim.z))*Mathf.Rad2Deg,-26,26)*attentive;
        float look=Mathf.Clamp(aim.y/Mathf.Max(.45f,aim.z),-.24f,.2f)*attentive;
        float breath=Mathf.Sin(t*2.15f),beat=Mathf.Sin(nod*Mathf.PI);
        float blink=Mathf.Clamp01((Mathf.Abs(Mathf.Repeat(t+.1f,3.54f)-1.81f)-.025f)*11.5f);
        head.localPosition=P(68-19*attentive,541+14*attentive+6*breath-10*beat,-8+9*attentive);
        head.localRotation=Q.Euler(4-21*look+9*beat+breath,tilt*.57f+Mathf.Sin(t*.83f)*2,-12+5*attentive+1.5f*breath);
        chinHand.localPosition=P(267-11*attentive,404+11*attentive+3*breath,108-tilt*.91f);
        chinHand.localRotation=Q.Euler(-2,3*breath,13+2*attentive);
        for(int i=0;i<2;i++){
            lids[i].localScale=new V(1,Mathf.Max(.06f,blink),1);
            focus[i].localPosition=P(tilt*.54f-(i*2-1)*3,21*look,13);
            brows[i].localPosition=P((i*2-1)*77,48+6*attentive+8*beat+(i==0?7:0),187);
        }
        tail.localRotation=Q.Euler(0,3*Mathf.Cos(t*1.72f),6+4*breath);
        curl.localRotation=Q.Euler(-1,4,3*breath-2*attentive);
        arm.localPosition=P(16*beat,3*beat,-8*beat);
        smile.localScale=new V(1,.17f+attentive*.19f+nod*(.44f+.19f*Mathf.Sin(13*t)),1);
    }
}
