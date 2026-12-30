using UnityEngine;
using V3=UnityEngine.Vector3;

public static partial class Structures
{
    // Every prop rides on the freight shell. Deck at 3.204 m, nose at +Z.
    // The full width centre aisle stays open for six players.
    static void Chandlery(Transform hold){
        var g=new Geo();
        const float z=-2.514f;
        const string brass="d68b3d",ivory="ecce91",green="39554f",charcoal="302b33";
        B(g,0,3.682f,-2.253f,5.63f,.945f,.506f,Dark);
        for(int i=-9;i<=9;i++){
            float x=i*.29f;
            B(g,x,3.675f,z+.501f,.275f,.854f,.065f,Plank(i+12));
            B(g,x,3.307f,z+.536f,.044f,.044f,.024f,Ink);
        }
        B(g,0,3.275f,z+.538f,5.727f,.108f,.06f,Iron);
        B(g,0,4.027f,z+.535f,5.757f,.144f,.082f,Iron);
        // A cutout for the pilot's hips. Only the elbows extend over the top.
        B(g,0,4.126f,-2.207f,5.81f,.15f,.614f,"bd6a35");
        for(int k=0;k<3;k++)B(g,0,4.205f,-2.003f-k*.205f,5.81f,.02f,.201f,k==1?"bd784d":"dea66f");
        for(int i=-1;i<=1;i+=2){
            B(g,1.951f*i,4.126f,-2.823f,1.896f,.15f,.614f,"bd6a35");
            for(int k=0;k<3;k++)B(g,1.951f*i,4.205f,-2.617f-k*.205f,1.896f,.02f,.2f,k==1?"bd784d":"dea66f");
        }
        B(g,0,4.119f,z+.618f,5.776f,.076f,.012f,brass);
        B(g,0,4.077f,z+.633f,5.772f,.014f,.014f,"!ffc34d");
        for(int j=-1;j<=1;j+=2){
            for(int i=1;i<=2;i++){
                B(g,j*i*1.353f,3.673f,z+.561f,.083f,.952f,.086f,Iron);
                B(g,j*i*1.354f,4.096f,z+.594f,.119f,.203f,.121f,brass);
                for(int l=0;l<3;l++)
                    g.Rod(V(j*i*1.353f,3.38f+.25f*l,z+.61f),V(j*i*1.353f,3.38f+.25f*l,z+.621f),.022f,.021f,Zinc,6);
            }
            B(g,2.426f*j,5.088f,-2.62f,.178f,3.768f,.196f,brass);
            B(g,2.426f*j,5.072f,-2.613f,.132f,3.757f,.242f,Iron);
            g.Bar(V(2.455f*j,5.761f,-2.618f),V(1.796f*j,6.389f,-2.618f),.117f,.12f,Dark);
            Wire(g,V(j*2.844f,6.468f,-2.114f),V(j*.514f,6.93f,-2.759f),.46f,.018f);
            B(g,j*1.98f,6.129f,-2.031f,.033f,.702f,.033f,Ink);
            Lantern(g,V(j*1.98f,5.576f,-2.031f),.627f);
        }
        B(g,0,3.715f,z+.561f,2.196f,.464f,.097f,charcoal);
        B(g,0,3.715f,z+.612f,2.104f,.381f,.015f,green);
        Label(g,V(0,3.713f,z+.629f),-X,"МИРА",.276f,"!ffc75e");
        for(int i=-1;i<=1;i+=2)Pine(g,V(.801f*i,3.721f,z+.639f),-X,.269f,ivory);
        // Lit fascia with a scalloped awning and a winged pine, readable from the ramp.
        B(g,0,6.434f,-2.469f,5.353f,.726f,.741f,Dark);
        B(g,0,6.419f,-2.082f,5.159f,.607f,.069f,green);
        B(g,0,6.673f,-2.017f,5.12f,.024f,.056f,brass);
        B(g,0,6.171f,-2.016f,5.12f,.024f,.056f,brass);
        Label(g,V(0,6.417f,-2.033f),-X,"КАБИНА ПИЛОТА",.345f,"!ffe8ae");
        for(int i=-1;i<=1;i+=2){
            Pine(g,V(1.632f*i,6.415f,-2.009f),-X,.345f,Hot);
            for(int j=0;j<3;j++)
                B(g,(1.994f-j*.058f)*i,6.493f-j*.079f,-2.02f,.435f-j*.097f,.046f,.041f,brass);
        }
        for(int j=-7;j<=7;j++){
            float x=j*.334f;
            string face=j%2==0?"b94724":"e9cf9d";
            B(g,x,6.06f,-2.072f,.333f,.092f,.356f,face,Rx(21));
            B(g,x,5.956f,-1.899f,.332f,.134f,.046f,face);
            B(g,x,5.889f,-1.891f,.332f,.023f,.057f,brass);
        }
        B(g,0,5.957f,-2.264f,3.456f,.065f,.164f,Hot);
        Cabin(g);LedgerDesk(g);
        // The front display is a pair of steel trays with inventory and nameplates.
        for(int j=-1;j<=1;j+=2){
            float x=j*1.799f;
            B(g,x,4.242f,-2.433f,1.591f,.059f,.653f,charcoal);
            for(int k=0;k<3;k++){
                float a=DisplayX(k+(j>0?3:0));
                B(g,a,4.289f,-2.441f,.504f,.046f,.526f,green);
                StockModel(g,V(a,4.312f,-2.445f),k+(j>0?3:0),1.136f);
                B(g,a,4.303f,-2.092f,.309f,.123f,.019f,brass);
                B(g,a,4.303f,-2.078f,.277f,.094f,.013f,ivory);
                int price=Contract.PriceOf(DisplayItem(k+(j>0?3:0)));
                Label(g,V(a,4.303f,-2.068f),-X,price.ToString(),.069f,Ink);
            }
        }
        for(int i=0;i<4;i++)B(g,.795f,4.218f+.003f*i,-2.14f,.269f,.003f,.206f,i==3?"ecd0a4":"9b673c",Ry(-13+6*i));
        for(int i=0;i<4;i++)B(g,.81f,4.231f,-2.074f-.024f*i,.192f,.003f,.007f,Ink,Ry(5));
        g.Rod(V(-.631f,4.221f,-2.122f),V(-.631f,4.348f,-2.122f),.06f,.069f,"c16030",10);
        g.Rod(V(-.631f,4.348f,-2.122f),V(-.631f,4.352f,-2.122f),.053f,.056f,Dark,10);
        g.Bar(V(-.684f,4.324f,-2.122f),V(-.742f,4.314f,-2.122f),.014f,.017f,brass);
        g.Bar(V(-.742f,4.314f,-2.122f),V(-.709f,4.26f,-2.122f),.014f,.017f,brass);
        g.Bar(V(-.709f,4.26f,-2.122f),V(-.684f,4.26f,-2.122f),.014f,.017f,brass);
        // Steel grate, shipping lane and cargo netted to the hull.
        B(g,0,3.234f,-.21f,4.614f,.032f,3.225f,Tire);
        for(int k=0;k<29;k++)B(g,0,3.253f,-1.737f+k*.108f,4.378f,.012f,.056f,k%4==0?Iron:charcoal);
        for(int i=-1;i<=1;i+=2){
            B(g,2.212f*i,3.26f,-.205f,.067f,.018f,3.127f,brass);
            SideBays(g,i);
        }
        var front=Place(g,hold,"Каюта Миры",V(0,0,-Contract.Cabin));
#if !PINE_WORKER
        var contact=new MaterialPropertyBlock();
        contact.SetFloat("_Held",-1);
        front.GetComponent<MeshRenderer>().SetPropertyBlock(contact);
#endif
        // The clerk's aisle is closed to passengers. A jump plus the
        // controller's step allowance otherwise clears a 1.01 m counter.
        Solid(front,V(0,4.593f,-1.944f),V(6.238f,2.77f,.088f));
        Solid(front,V(0,3.7095f,-2.207f),V(6.238f,1.011f,.614f),"wood");
        for(int i=-1;i<=1;i+=2){
            Solid(front,V(1.82f*i,3.7095f,-2.821f),V(2.6f,1.011f,.614f),"wood");
            Solid(front,V(1.8f*i,4.49f,-2.436f),V(1.59f,.55f,.633f),"metal");
        }
        Solid(front,V(0,5.212f,-3.72f),V(6.238f,3.991f,1.264f));
        for(int j=-1;j<=1;j+=2)Solid(front,V(j*2.781f,4.002f,.65f),V(.769f,1.6f,5.329f));
    }
    static float DisplayX(int type)=>(type<3?-1.799f:1.799f)+(type%3-1)*.52f;
    // The prices and the goods are selectable. The player barrier is in
    // front of both, so use display-local bounds rather than a physics ray.
    public static int DisplayOffer(V3 eye,V3 forward){
        if(forward.z>-.02f)return -1;
        var ray=new Ray(eye+V3.forward*Contract.Cabin,forward);
        float best=4.18f;int found=-1;
        for(int i=0;i<6;i++){
            float x=DisplayX(i);
            void Hit(V3 at,V3 size){
                if(new Bounds(at,size).IntersectRay(ray,out float d)&&d>=0&&d<best){best=d;found=i;}
            }
            Hit(V(x,4.303f,-26.082f),V(.327f,.146f,.054f));
            Hit(V(x,4.49f,-26.445f),V(.457f,i==0?.486f:.383f,.39f));
        }
        if(found<0)return -1;
        var sku=DisplayItem(found);
        for(int i=0;i<Contract.Goods.Length;i++)if(Contract.Goods[i].sku==sku)return i;
        return -1;
    }
    public static Contract.ActionId DisplayItem(int type)=>type switch {
        0=>Contract.ActionId.Trapper,1=>Contract.ActionId.Transponder,2=>Contract.ActionId.Sterile,
        3=>Contract.ActionId.Converter,4=>Contract.ActionId.Receiver,_=>Contract.ActionId.MinerLight
    };
    static void StockModel(Geo g,V3 p,int type,float s){
        V3 P(float x,float y,float z)=>p+V(x,y,z)*s;
        void Block(float x,float y,float z,float w,float h,float d,string tint)=>g.Box(P(x,y,z),V(w,h,d)*s,tint);
        void Band(float a,float b,float r,float end,string tint)=>g.Rod(P(0,a,0),P(0,b,0),r*s,end*s,tint,10);
        if(type==0){ // Stitched pack with brass buckles.
            g.Ball(P(0,.176f,0),V(.166f,.208f,.135f)*s,"a26537",9);
            Block(0,.164f,0,.313f,.315f,.239f,"ab6a34");
            Block(0,.149f,.116f,.27f,.207f,.087f,Dark);
            Block(0,.25f,.141f,.279f,.096f,.062f,Cut);
            for(int i=-1;i<=1;i+=2){
                Block(i*.081f,.214f,.166f,.038f,.263f,.02f,"704321");
                Block(i*.081f,.172f,.182f,.05f,.046f,.024f,Gold);
            }
        }else if(type==1){
            Band(0,.031f,.132f,.132f,Ink);Band(.031f,.224f,.102f,.115f,Gold);
            Band(.224f,.299f,.129f,.126f,Glass);Band(.306f,.358f,.127f,.108f,Red);
            Band(.363f,.386f,.111f,.094f,Iron);Band(.375f,.523f,.014f,.01f,Zinc);
        }else if(type==2){
            Block(0,.111f,0,.326f,.221f,.182f,"c74b2c");
            Block(0,.223f,0,.143f,.053f,.056f,Iron);
            Block(0,.117f,.097f,.112f,.035f,.017f,White);Block(0,.117f,.096f,.038f,.111f,.02f,White);
        }else if(type==3){
            Block(0,.186f,0,.179f,.355f,.183f,"39434a");
            Block(0,.187f,0,.183f,.135f,.192f,Gold);
            Block(0,.372f,0,.117f,.027f,.104f,Zinc);
            Block(.011f,.19f,.102f,.031f,.094f,.017f,Ink);
            Block(-.003f,.167f,.104f,.04f,.05f,.018f,White);
        }else if(type==4){
            Block(0,.168f,0,.257f,.33f,.175f,Iron);
            Block(0,.211f,.093f,.224f,.166f,.02f,Ink);
            Block(0,.211f,.109f,.186f,.122f,.012f,"!43c79b");
            for(int i=-2;i<=2;i++)Block(.033f*i,.177f+.015f*(2-Mathf.Abs(i)),.12f,.018f,.04f+.019f*(2-Mathf.Abs(i)),.006f,"2d4233");
            for(int i=-1;i<=1;i+=2)Block(.078f*i,.384f,0,.032f,.152f,.034f,Gold);
        }else{
            Band(0,.056f,.121f,.113f,Ink);Band(.056f,.269f,.085f,.097f,Gold);
            Band(.266f,.309f,.102f,.133f,Iron);Band(.309f,.34f,.134f,.136f,Glass);
            Band(.34f,.389f,.139f,.129f,Tire);
        }
    }
}
