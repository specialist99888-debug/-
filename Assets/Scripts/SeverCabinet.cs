using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

// The dial, driver, cabinet, rubber feet and telescoping aerial share the same
// dimensions in hands and on the ground. All workshop measurements are in mm.
internal sealed class SeverCabinet
{
    internal readonly Transform root;
    readonly Transform needle,frequency,volume,signal,antenna,cone;
    static V P(float x,float y,float z)=>new V(x,y,z)*.001f;
    const string Black="211b25",Rubber="342c33",Tolex="325555",Lip="52817b",Edge="142e31",
        Bronze="b97535",Gold="ffc264",Ivory="f5dfb0",Copper="b44c1f",Enamel="eb722a",Red="d23922";
    public SeverCabinet(Transform parent){
        root=Joint(parent,"Север   /   Портативный приёмник № 17",V.zero);
        var g=new Geo();
        void Box(float x,float y,float z,float w,float h,float d,string color,float angle=0)=>
            g.Box(P(x,y,z),P(w,h,d),color,Q.Euler(0,0,angle));
        void Face(float x,float y,float z,float w,float h,float d,float b,string color,string edge=null)=>
            Press(g,P(x,y,z),P(w,h,d),b*.001f,color,edge);
        void Disc(float x,float y,float z,float r,float d,string color,int sides=20)=>
            g.Rod(P(x,y,z),P(x,y,z-d),r*.001f,r*.001f,color,sides);

        Face(0,5,0,362,214,124,18,Black);
        Face(0,5,17,360,211,97,17,Tolex,Lip);
        Face(0,5,-29,364,214,9,17,Bronze,Gold);
        Face(0,5,-46,366,216,30,18,Enamel,Copper);
        Face(0,5,-61,355,203,8,15,Ivory,Bronze);
        Face(0,5,-66,344,193,6,13,Edge,Tolex);
        for(int s=-1;s<=1;s+=2){
            for(int j=-1;j<=1;j+=2){
                Face(139*s,-105,38*j,47,18,35,5,Rubber);
                Disc(160*s,5+86*j,-69,4.1f,2.2f,Bronze,10);
                Box(160*s,5+86*j,-71.6f,5.2f,1.3f,.6f,Black,29*s);
            }
            // Leather handle, pivot washers and stitched brass keepers.
            Box(122*s,111,0,44,14,39,Black);
            Disc(122*s,124,-13,15,7,Bronze);
            Disc(122*s,124,-20,9,3,Gold);
            Box(122*s,124,-23.5f,11,2,1.4f,Leather,-31);
            g.Bar(P(122*s,124,0),P(113*s,172,0),15*.001f,.024f,Leather);
            g.Bar(P(114*s,171,0),P(97*s,184,0),.017f,.024f,Rubber);
            Box(93*s,184,0,23,24,31,Bronze);
            Box(93*s,190,-15.5f,19,3,1,Gold);
        }
        Box(0,184,0,168,26,33,Black);
        Box(0,188,-3,161,19,32,Leather);
        for(int i=-8;i<=8;i++)Box(i*9,188,-19.7f,5,1.4f,1,"d4a266");
        for(int i=0;i<9;i++)Box(0,21+i*7,66,235,3.8f,3,Edge);
        Box(0,-39,66,219,74,5,Edge);
        Box(0,-39,69,211,64,3,Tolex);
        Box(0,-16,71,35,8,4,Black);
        for(int i=-1;i<=1;i+=2){
            Box(155*i,4,12,10,188,119,Rubber);
            Box(158*i,4,-47,8,196,27,Copper);
        }
        // Circular cloth speaker with acoustically open horizontal louvres.
        Disc(-75,5,-69,90,4,Black,36);Disc(-75,5,-73,86,4,Bronze,36);
        Disc(-75,5,-77,83,2,Gold,36);Disc(-75,5,-79,79,2,Black,36);
        var driver=new Geo();
        driver.Rod(V.forward*.001f,V.zero,.073f,.073f,"4a3733",32);
        driver.Rod(V.zero,V.back*.004f,.041f,.029f,Black,24);
        cone=driver.Make(root,"Диффузор");cone.localPosition=P(-75,5,-82);
        for(int i=-9;i<=9;i++){
            float y=i*7.9f;
            float w=2*Mathf.Sqrt(79*79-y*y);
            Box(-75,5+y,-85,w,4.15f,6,Tolex);
            Box(-75,6.42f+y,-88.2f,w-1,.85f,.7f,Lip);
        }
        Disc(-75,5,-89,25,4,Black);
        Disc(-75,5,-93,22,2,Gold);Disc(-75,5,-95,19,1,Edge);
        for(int i=0;i<3;i++){
            float y=17-i*8,w=6+i*3;
            g.Tri(P(-75-w,y-11,-97),P(-75,y,-97),P(-75+w,y-11,-97),Ivory);
        }
        Box(-75,-7,-97,3,5,1,Gold);

        // Tuning glass, etched kHz ticks, the two presets and a red moving cursor.
        Face(88,42,-72,145,73,8,6,Bronze);
        Face(88,42,-77,137,64,5,5,Black);
        Face(88,42,-80,128,52,2,3,"143839");
        Box(88,39,-82,115,1.4f,1,"7cbd99");
        for(int i=0;i<=40;i++){
            float x=33+2.75f*i,h=i%10==0?13:i%2==0?7:4;
            Box(x,41+h*.5f,-82,1,h,1,i%10==0?Gold:Ivory);
        }
        for(int i=0;i<2;i++){
            float x=33+(i==0?4:147)*.55f;
            g.Tri(P(x-4,27,-82),P(x,35,-82),P(x+4,27,-82),"!ffe185");
        }
        for(int i=0;i<4;i++)Box(39+i*28,62,-82,17,2,1,"6fb29d");
        var pointer=new Geo();
        pointer.Box(V.zero,P(2.4f,41,2),"!ff4935");
        needle=pointer.Make(root,"Частота");
        Box(88,14,-82,106,2,2,Edge);
        Box(88,6,-75,125,4,5,Bronze);
        Face(87,-75,-71,112,21,6,4,"774031");
        // Hand-set Cyrillic badge.
        string[] letters={"111100100100111","111100110100111","110101110101110","111100110100111","110101110100100"};
        for(int i=0;i<5;i++)for(int k=0;k<15;k++)
            if(letters[i][k]=='1')Box(62+i*11+(k%3)*2.65f,-70-k/3*2.7f,-75,2.73f,2.83f,1,Ivory);
        Box(118,-75,-75,2,13,1,Gold);Box(128,-70,-75,8,2,1,Gold);
        Box(130,-76,-75,2,12,1,Gold,-14);
        Disc(147,88,-69,7,5,Black,12);
        Disc(147,88,-74,4.5f,1,Red,12);
        var led=new Geo();
        led.Rod(V.zero,V.back*.003f,.005f,.004f,"!9cf99a",12);
        signal=led.Make(root,"Эфир");signal.localPosition=P(147,88,-76);
        Transform Knob(int x,int y,int r,string name){
            Disc(x,y,-70,r+4,6,Black);Disc(x,y,-76,r+2,3,Gold);
            for(int i=-3;i<=3;i++){
                float a=i*.485f;
                Box(x+(r+7)*Mathf.Sin(a),y+(r+7)*Mathf.Cos(a),-72,1.9f,4,3,Ivory,-i*27.8f);
            }
            var d=new Geo();
            d.Rod(V.zero,P(0,0,-15),r*.001f,r*.00092f,Rubber,24);
            d.Rod(P(0,0,-15),P(0,0,-17),r*.00079f,r*.0007f,Tolex,20);
            for(int i=0;i<16;i++){
                var a=Q.Euler(0,0,i*22.5f);
                d.Box(a*P(0,r*.96f,-7.2f),P(3,3,14),Black,a);
            }
            d.Box(P(0,r*.48f,-18),P(3.5f,r*.7f,2.5f),Gold);
            var t=d.Make(root,name);t.localPosition=P(x,y,-79);return t;
        }
        volume=Knob(50,-32,23,"Громкость");
        frequency=Knob(126,-32,25,"Настройка");
        // Telescoping brass-tipped aerial folds flat under the top shelf.
        g.Rod(P(-148,108,23),P(-148,124,23),.012f,.011f,Black,12);
        var aerial=new Geo();
        for(int i=0;i<3;i++){
            float d=.0042f-i*.00093f;
            aerial.Rod(P(0,i*84,0),P(0,84+i*84,0),d,d,"bfc5ba",8);
            aerial.Rod(P(0,80+i*84,0),P(0,86+i*84,0),d+.001f,d+.001f,Bronze,8);
        }
        aerial.Ball(P(0,256,0),P(6,7,6),Gold,8,4);
        antenna=aerial.Make(root,"Антенна");antenna.localPosition=P(-148,123,23);
        g.Make(root,"Корпус");
        root.gameObject.SetActive(false);
    }
    public void Readout(SeverFM fm,float time){
        float at=Mathf.InverseLerp(SeverFM.Low,SeverFM.High,fm.dial);
        needle.localPosition=P(33+110*at,42,-84);
        frequency.localRotation=Q.Euler(0,0,133-266*at);
        volume.localRotation=Q.Euler(0,0,fm.power?145-71*fm.level:145);
        if(signal.gameObject.activeSelf!=fm.power)signal.gameObject.SetActive(fm.power);
        antenna.localRotation=Q.Euler(0,0,fm.pose==SeverFM.Position.Shelf||fm.Flying?-88:fm.power?19+.7f*Mathf.Sin(time*4):5);
        var c=cone.localPosition;c.z=-.082f-(fm.power?.0009f*Mathf.Sin(53*time):0);cone.localPosition=c;
    }
}
