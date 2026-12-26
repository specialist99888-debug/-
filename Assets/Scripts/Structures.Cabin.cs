using UnityEngine;
using V3=UnityEngine.Vector3;

public static partial class Structures
{
    // One bay for the pilot, a parts bench to port, lockers and navigator's
    // table to starboard. Distances are local to the moving airship hull.
    static void Cabin(Geo g){
        const string brass="dda256",wood="9c5e40",peg="6c554c",pine="29474a";
        // Individual timber slats, corner braces, ceiling pipes and a bunk.
        for(int i=-4;i<=4;i++)B(g,.619f*i,4.984f,-4.467f,.611f,3.546f,.276f,Plank(i+4));
        for(int i=-1;i<=1;i+=2){
            B(g,2.77f*i,5.117f,-4.213f,.189f,3.781f,.19f,Dark);
            B(g,2.663f*i,5.117f,-4.195f,.028f,3.781f,.21f,Cut);
            g.Bar(V(2.789f*i,5.685f,-4.214f),V(i*2.15f,6.432f,-4.214f),.129f,.143f,Cut);
            for(int j=0;j<2;j++){
                float x=(1.68f+j*.244f)*i;
                g.Rod(V(x,6.963f,4.23f),V(x,6.963f,-4.09f),.056f,.056f,j==0?Iron:wood,9);
                for(int k=0;k<6;k++)
                    g.Rod(V(x,6.963f,4.12f-k*1.52f),V(x,6.963f,4.21f-k*1.52f),.078f,.078f,brass);
            }
            Wire(g,V(2.86f*i,6.488f,3.84f),V(2.61f*i,6.518f,-2.631f),.467f,.023f);
        }
        // Dark recess behind the silhouette, photo-tagged lamp and battery.
        B(g,.322f,4.923f,-4.251f,1.176f,2.001f,.161f,"473337");
        for(int i=-2;i<=2;i++)B(g,.322f+i*.211f,4.921f,-4.158f,.203f,1.941f,.045f,i%2==1?"423033":"4e3734");
        for(int i=-1;i<=1;i+=2){
            float x=.322f+i*.62f;
            B(g,x,4.931f,-4.081f,.094f,1.997f,.171f,wood);
            B(g,x+.032f*i,4.931f,-3.993f,.036f,1.984f,.024f,Cut);
            g.Bar(V(x,5.396f,-4.011f),V(x-.31f*i,5.83f,-4.011f),.073f,.067f,wood);
        }
        B(g,-1.126f,4.876f,-4.109f,1.614f,1.797f,.085f,peg);
        for(int i=0;i<17;i++)for(int j=0;j<15;j++){
            float x=-1.87f+i*.092f,y=4.136f+j*.112f;
            g.Rod(V(x,y,-4.067f),V(x,y,-4.059f),.01f,.0095f,Dark,6);
        }
        for(int j=0;j<2;j++){
            float y=4.286f+j*.777f;
            B(g,-1.155f,y,-3.943f,1.772f,.086f,.407f,wood);
            B(g,-1.155f,y+.014f,-3.735f,1.798f,.026f,.023f,"e9ae69");
            for(int k=-1;k<=1;k+=2)g.Bar(V(-1.155f+.67f*k,y-.281f,-4.03f),V(-1.155f+.67f*k,y-.04f,-3.775f),.051f,.059f,Iron);
        }
        Lantern(g,V(-.701f,5.302f,-3.913f),.729f);
        B(g,-1.224f,5.301f,-3.912f,.43f,.386f,.301f,"456d85");
        B(g,-1.224f,5.488f,-3.912f,.441f,.048f,.31f,"82baca");
        BoltMark(g,V(-1.224f,5.309f,-3.756f),.194f,-X);
        for(int i=-1;i<=1;i+=2)B(g,-1.224f+.131f*i,5.533f,-3.912f,.064f,.067f,.077f,Iron);
        // Price tag hanging on a ring below the lamp. The embossed sun
        // distinguishes light from the radio parts even at a distance.
        var fob=V(-.753f,4.945f,-3.702f);
        B(g,fob.x,fob.y,fob.z,.169f,.224f,.011f,White,Rz(7));
        g.Rod(fob+Y*.077f+Z*.019f,fob+Y*.152f-Z*.09f,.012f,.012f,Tire,8);
        var sun=fob-Y*.026f+Z*.009f;
        g.Rod(sun,sun+Z*.005f,.032f,.032f,"b86722",14);
        for(int i=0;i<8;i++){
            var ray=Rz(45*i+6)*X;
            g.Bar(sun+ray*.044f,sun+ray*.061f,.008f,.009f,wood);
        }
        for(int i=0;i<3;i++){
            var x=-1.76f+.401f*i;
            B(g,x,4.47f,-3.954f,.39f,.277f,.301f,i==0?Red:i==1?"556450":"6e6141");
            B(g,x,4.562f,-3.946f,.398f,.045f,.332f,i==0?"c36037":"837249");
            B(g,x,4.511f,-3.769f,.084f,.075f,.021f,Iron);
            B(g,x,4.525f,-3.755f,.05f,.046f,.024f,Zinc);
        }
        // Torque wrenches and spares hang in silhouette against the pegboard.
        for(int i=0;i<4;i++){
            float x=-1.843f+.163f*i,y=4.891f;
            g.Bar(V(x,y,-4.027f),V(x,y-.265f-i*.058f,-4.027f),.04f,.035f,Zinc);
            g.Rod(V(x,y,-4.041f),V(x,y,-4.001f),.056f,.057f,Zinc,8);
            g.Rod(V(x,y,-4.002f),V(x,y,-3.991f),.036f,.035f,Dark,6);
            g.Rod(V(x,y+.009f,-4.011f),V(x,y+.009f,-3.968f),.013f,.015f,Iron);
        }
        // A route chart, brass chronometer and a shelf of weather ledgers.
        B(g,1.819f,4.948f,-4.193f,1.553f,1.82f,.16f,"4e3736");
        B(g,1.819f,5.048f,-4.098f,1.427f,.861f,.036f,"83543a");
        B(g,1.82f,5.051f,-4.068f,1.267f,.751f,.019f,"d8b484",Rz(-2));
        for(int j=0;j<5;j++)B(g,1.823f,4.788f+.132f*j,-4.056f,1.23f,.008f,.005f,"b89165",Rz(-2));
        for(int j=0;j<8;j++)B(g,1.311f+.146f*j,5.052f,-4.055f,.008f,.699f,.005f,"b89165",Rz(-2));
        var prev=V(1.307f,4.869f,-4.033f);
        for(int i=0;i<7;i++){
            var dest=V(1.287f+.164f*i,4.966f+.134f*Mathf.Sin(2.493f*i)+i*.034f,-4.032f);
            g.Bar(prev,dest,.013f,.012f,Red);
            g.Rod(dest,dest+Z*.025f,.021f,.02f,i%3==0?Red:pine,7);
            prev=dest;
        }
        for(int j=0;j<5;j++)Pine(g,V(1.502f+.081f*j,5.246f,-4.033f),-X,.111f+.045f*Mathf.Sin(j),pine);
        B(g,1.765f,4.282f,-4.015f,1.656f,.061f,.536f,wood);
        for(int i=0;i<6;i++){
            float x=1.255f+i*.079f;
            B(g,x,4.523f,-4.016f,.076f,.392f,.302f,i%2==0?pine:Plank(i));
            B(g,x,4.609f,-3.86f,.046f,.118f,.015f,White);
        }
        B(g,2.102f,4.403f,-3.986f,.529f,.192f,.341f,pine);
        for(int j=0;j<3;j++)B(g,2.103f,4.558f+.082f*j,-3.979f,.46f,.079f,.306f,j==2?Red:Cut,Ry(-8+j*9));
        ClockFace(g,V(1.884f,5.904f,-3.986f));
        StockModel(g,V(-1.679f,5.111f,-3.932f),0,1.23f);
        // Counterfront player side. Brass bell, money trays and a scratched
        // ledger give the desk a working surface in front of the pilot.
        var bell=V(.676f,4.219f,-2.09f);
        g.Rod(bell,bell+Y*.035f,.105f,.109f,Tire,14);
        g.Ball(bell+Y*.036f,V(.091f,.081f,.091f),brass,15,8);
        g.Rod(bell+Y*.102f,bell+Y*.137f,.012f,.013f,Ink,9);
        g.Rod(bell+Y*.137f,bell+Y*.145f,.031f,.036f,brass,12);
        for(int i=0;i<5;i++){
            float x=-.846f+.072f*i;
            g.Rod(V(x,4.22f,-2.008f),V(x,4.24f+.011f*(i%3),-2.008f),.029f,.029f,brass,10);
        }
    }
    static void BoltMark(Geo g,V3 point,float h,V3 right){
        V3 P(float x,float y)=>point+right*(x*h)+Y*(y*h);
        g.Tri(P(.205f,.5f),P(-.35f,-.044f),P(.018f,-.044f),White);
        g.Tri(P(-.018f,.077f),P(.25f,.077f),P(-.23f,-.5f),White);
    }
    // The flight ledger is open between Mira's hand and the bell. Fold,
    // pages, hand-written cargo lines and brass pencil sit above the wood.
    static void LedgerDesk(Geo g){
        V3 origin=V(.292f,4.215f,-2.026f);
        var q=Ry(-6);
        V3 At(float x,float y,float z)=>origin+q*V(x,y,z);
        void Sheet(float x,float y,float z,float w,float h,float d,string tint)=>g.Box(At(x,y,z),V(w,h,d),tint,q);
        Sheet(0,.007f,0,.389f,.014f,.186f,"583538");
        for(int i=-1;i<=1;i+=2){
            Sheet(.095f*i,.016f,0,.177f,.008f,.171f,"bf915c");
            Sheet(.095f*i,.022f,0,.176f,.004f,.171f,"ffdeae");
            Sheet(.095f*i,.0246f,.06f,.148f,.002f,.015f,"b77849");
            Sheet(.143f*i,.025f,-.004f,.002f,.002f,.126f,"ac754a");
            for(int j=0;j<6;j++){
                float z=.038f-.0195f*j;
                Sheet(.088f*i,.025f,z,.133f,.002f,.0019f,"c19970");
                float w=.039f+.051f*Mathf.Abs(Mathf.Cos(321*j+i));
                Sheet((.029f+w*.5f)*i,.0257f,z+.007f,w,.002f,.0036f,"514448");
                if(j%3!=1)Sheet(.155f*i,.0257f,z+.007f,.014f,.002f,.0037f,"604844");
            }
        }
        Sheet(0,.018f,0,.014f,.012f,.177f,"61392b");
        Sheet(.002f,.016f,-.095f,.016f,.007f,.045f,Red);
        var nib=At(.08f,.035f,.023f);
        V3 d=(.921f*X-.389f*Z);
        g.Rod(nib,nib+d*.107f,.0057f,.0057f,Gold,6);
        g.Rod(nib+d*.107f,nib+d*.123f,.006f,.006f,Iron,7);
        g.Rod(nib+d*.123f,nib+d*.134f,.006f,.0059f,"bb5043",8);
        g.Rod(nib-d*.017f,nib,.0005f,.0057f,Cut,6);
        g.Rod(nib-d*.021f,nib-d*.012f,.0002f,.0021f,Ink,6);
        // Keep the rear edge within the timber wings. Low pigeonholes hold
        // repair documents and a tin of parts, clear of the service opening.
        for(int i=-1;i<=1;i+=2){
            float x=.764f*i;
            B(g,x,4.119f,-2.762f,.489f,.166f,.503f,"a75f38");
            B(g,x,4.205f,-2.762f,.486f,.019f,.494f,"bd784d");
            B(g,x,3.664f,-2.765f,.464f,.877f,.456f,Wood);
            B(g,x,4.232f,-2.69f,.358f,.033f,.256f,"443439");
            for(int k=-1;k<=1;k+=2)B(g,x+.181f*k,4.269f,-2.692f,.012f,.096f,.262f,Dark);
            B(g,x,4.274f,-2.819f,.372f,.116f,.016f,Dark);
            B(g,x,4.251f,-2.562f,.374f,.052f,.015f,Cut);
            for(int j=0;j<(i>0?4:2);j++){
                B(g,x,4.256f+.015f*j,-2.69f,.327f,.013f,.219f,j%2==0?White:"b98959",Ry(j*2.7f-4));
                B(g,x-.121f,4.264f+.015f*j,-2.692f,.029f,.003f,.214f,Red);
            }
        }
    }
    static void ClockFace(Geo g,V3 p){
        g.Rod(p-Z*.146f,p,.345f,.333f,Tire,24);
        g.Rod(p,p+Z*.021f,.315f,.306f,Gold,24);
        g.Rod(p+Z*.021f,p+Z*.038f,.29f,.292f,White,24);
        p+=Z*.048f;
        for(int j=0;j<12;j++){
            V3 arm=Rz(j*30)*Y;
            g.Bar(p+arm*(j%3==0?.197f:.231f),p+arm*.271f,.019f,.019f,Ink);
        }
        g.Bar(p,p+Rz(-39)*Y*.229f,.014f,.014f,Red);
        g.Bar(p,p+Rz(116)*Y*.16f,.027f,.027f,Tire);
    }
}
