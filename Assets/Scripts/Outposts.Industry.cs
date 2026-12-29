using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts {
    // Bolt-on ventilation grilles. Their rear plate extends inside the wall,
    // so the fans are seated even where the sheet metal changes gauge.
    static void Intake(Geo g,V hub,V normal,float r){
        var q=Quaternion.LookRotation(normal);
        g.Box(hub,P(2.26f*r,r*2.26f,r*.301f),Coal,q);
        g.Rod(hub,hub+normal*(.247f*r),r*1.091f,r*1.079f,Dull,12);
        g.Rod(hub+normal*(r*.242f),hub+normal*(r*.284f),r*.968f,r*.926f,Tar,12);
        hub+=normal*(.338f*r);
        for(int i=0;i<7;i++){
            var rot=q*Rz(i*360f/7);
            g.Box(hub+rot*Y*(r*.52f),P(r*.309f,r*.792f,r*.086f),i%2==0?Metal:Zinc(1),rot*Ry(22));
        }
        g.Rod(hub,hub+normal*(r*.13f),.268f*r,.213f*r,Gold,8);
        for(int j=-3;j<=3;j++){
            float v=j*.248f,w=Mathf.Sqrt(1-v*v)*r;
            var at=hub+Y*(r*v)+normal*(.146f*r);
            g.Box(at,P(2*w,.042f*r,.054f*r),Silver,q);
        }
        for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2){
            V a=hub+q*P(j,k,-.245f)*r;
            g.Rod(a,a+normal*(r*.143f),.069f*r,.069f*r,Silver,6);
        }
    }

    static void ServiceWall(Site s,Geo g,Geo lit){
        const string steel="46545c",patina="617278";
        for(int i=-3;i<=3;i++){
            float x=i*4.43f;
            B(g,x,3.346f,18.404f,.433f,6.852f,.482f,steel);
            B(g,x,.423f,18.474f,.715f,.932f,.61f,Dull);
            B(g,x,5.157f,18.667f,.148f,2.229f,.173f,Silver);
        }
        B(g,0,6.347f,18.689f,28.735f,.478f,.343f,steel);
        B(g,0,6.068f,18.652f,28.388f,.143f,.362f,Rust);
        // Sheet shutter and warning battens of the disused material hatch.
        for(int k=-1;k<=1;k+=2){
            B(g,2.462f*k,2.38f,18.624f,.307f,4.76f,.826f,Metal);
            B(g,2.461f*k,3.464f,19.042f,.186f,1.835f,.064f,Red);
            B(g,2.45f*k,.623f,19.037f,.28f,1.07f,.088f,Gold);
            for(int j=0;j<3;j++)B(g,2.458f*k,.382f+j*.269f,19.094f,.281f,.114f,.058f,Coal,Rz(21));
        }
        B(g,0,2.164f,18.429f,4.862f,4.371f,.458f,Coal);
        for(int i=0;i<16;i++)
            B(g,0,.151f+i*.259f,18.706f,4.584f,.227f,.157f,i<2?Metal:patina,Rx(-6));
        B(g,0,4.567f,18.806f,5.425f,.76f,.708f,steel);
        B(g,0,4.547f,19.182f,3.435f,.147f,.098f,Red);
        for(int k=-1;k<=1;k+=2){
            B(g,1.342f*k,1.476f,18.839f,.096f,.495f,.121f,Metal);
            B(g,-.687f*k,2.181f,18.912f,1.897f,.36f,.118f,Gold,Rz(29*k));
            B(g,.684f*k,2.899f,18.912f,1.878f,.36f,.118f,Gold,Rz(-29*k));
        }
        s.Block(0,2.407f,18.692f,5.239f,4.788f,.779f);
        for(int k=-1;k<=1;k+=2){
            float x=8.719f*k;
            B(g,x,2.281f,18.591f,6.704f,4.649f,.733f,steel);
            B(g,x,.394f,18.996f,6.913f,.869f,.353f,Metal);
            B(g,x,4.647f,18.723f,6.966f,.248f,1.286f,Silver);
            s.Block(x,2.256f,18.812f,6.797f,4.661f,1.306f);
            for(int j=-1;j<=1;j+=2){
                V a=P(x+j*1.568f,2.669f,18.958f);
                Intake(g,a,Z,1.249f);
                g.Box(a-Y*1.788f+Z*.23f,P(2.744f,.144f,.127f),Gold);
                g.Box(a-Y*1.96f+Z*.191f,P(2.801f,.328f,.142f),Metal);
            }
            // Exterior clean room glazing, patterned shutters and corner drains.
            for(int j=0;j<6;j++){
                float z=-10.431f+j*4.82f;
                if((j+(k>0?1:0))%3==0){
                    Intake(g,P(14.297f*k,3.471f,z),X*k,1.267f);
                }else{
                    B(g,14.391f*k,3.233f,z,.322f,2.231f,3.86f,steel);
                    B(g,14.588f*k,3.243f,z,.195f,1.922f,3.591f,Coal);
                    for(int t=-1;t<=1;t++){
                        B(g,14.713f*k,3.258f,z+t*1.169f,.085f,1.74f,1.049f,j%2==0?"38646d":"365460");
                        B(lit,14.762f*k,3.294f,z+t*1.169f,.043f,1.654f,.965f,Mint);
                    }
                    for(int v=0;v<4;v++)B(g,14.846f*k,3.665f+v*.188f,z,.246f,.136f,3.721f,patina,Rz(16*k));
                    B(g,14.651f*k,2.183f,z,.737f,.241f,3.991f,steel);
                }
            }
            for(int j=0;j<2;j++){
                float y=5.363f+j*.516f;
                V a=P(14.853f*k,y,-13.244f),b=a+Z*31.256f;
                g.Rod(a,b,.173f,.18f,j==0?Rust:Metal);
                g.Rod(b,b-X*k*.971f,.18f,.18f,Metal);
                for(int l=0;l<7;l++){
                    var bracket=a+Z*(.404f+4.82f*l);
                    g.Rod(bracket,bracket+Z*.135f,.237f,.237f,Silver);
                }
                g.Rod(a,a-X*k*.949f,.173f,.173f,Metal);
            }
            s.Block(k*14.582f,3.272f,2,.646f,6.555f,31.87f);
            // Wall sign needs a bracket at the back. The two gate lamps sit
            // on a raised socket, not on the tip of a thin section of wire.
            B(g,1.88f*k,5.67f,-14.376f,.269f,.812f,.487f,Metal);
            B(g,3.544f*k,3.177f,-22,.442f,.141f,.387f,Coal);
        }
    }

    static void Upstream(Site s,Geo g,Geo lit){
        // Water level is +.98. The intake skirt sits below the lowest shore.
        for(int bay=-3;bay<=3;bay++){
            float x=bay*8.55f;
            B(g,x,6.121f,16.524f,7.672f,14.382f,.44f,"393f43");
            B(g,x,11.86f,16.967f,7.63f,1.107f,1.386f,Dull);
            for(int j=-5;j<=5;j++){
                var foot=P(x+j*.632f,-.41f,17.886f);
                g.Bar(foot,foot+P(0,12.367f,-1.02f),.241f,.366f,j%4==0?"8f5b39":"51484a");
            }
            for(int j=0;j<4;j++)B(g,x,2.525f+j*2.62f,17.802f-j*.222f,7.314f,.34f,.374f,Metal);
            B(g,x,14.271f,16.595f,7.513f,2.452f,.677f,Metal);
            B(g,x,14.269f,16.942f,6.703f,1.341f,.115f,Coal);
            for(int j=-2;j<=2;j++){
                B(g,x+j*1.27f,14.232f,17.013f,.533f,1.002f,.107f,Gold,Rz(-29));
                B(g,x+j*1.274f,20.907f,16.398f,.451f,4.766f-j*j*.34f,.171f,"595650");
            }
            B(g,x,17.322f,16.799f,8.58f,.52f,1.849f,"484447");
            B(g,x,18.653f,17.475f,8.582f,.135f,.159f,Gold);
            for(int j=-1;j<=1;j++)B(g,x+j*2.816f,17.951f,17.473f,.141f,1.525f,.124f,Metal);
            B(g,x,23.061f,16.665f,6.396f,.515f,1.148f,Metal);
            B(lit,x,22.857f,17.259f,5.827f,.182f,.134f,Amber);
        }
        for(int i=0;i<=7;i++){
            float x=(i-3.5f)*8.55f;
            B(g,x,11.284f,16.871f,1.427f,24.237f,2.066f,Slab);
            B(g,x,12.654f,17.994f,1.057f,21.954f,.489f,"514c4c");
            B(g,x,21.982f,18.011f,1.264f,.525f,.692f,Gold);
            B(g,x,23.22f,16.892f,2.276f,1.825f,3.47f,Dull);
            for(int j=0;j<7;j++)B(g,x,1.646f+j*2.927f,18.242f,1.112f,.208f,.15f,Metal);
        }
        s.Block(0,7.944f,17.179f,61.586f,16.653f,1.837f);
        for(int k=-1;k<=1;k+=2){
            B(g,k*4.832f,21.311f,12.119f,.459f,1.15f,2.613f,Metal);
            B(g,31.408f*k,8.94f,14.823f,.546f,19,3.833f,Dull);
            for(int i=0;i<15;i++)B(g,31.735f*k,1.36f+i*1.162f,14.79f,.13f,.147f,i%4==0?2.104f:1.101f,Bone);
            for(int j=0;j<2;j++){
                V a=P(31.686f*k,0,13.34f+2.581f*j);
                Column(g,a,23.934f,.297f,Metal);
                for(int i=0;i<7;i++)Column(g,a+Y*(1.986f+i*3.247f),.198f,.396f,Rust);
            }
            s.Block(k*31.596f,10,14.757f,.695f,20,3.295f);
            // The crossbar used to be separated from both lattice legs.
            B(g,k*23.233f,15.123f,3.66f,2.222f,.449f,.639f,Metal);
        }
    }

    static void RelayCourt(Site s,Geo g,Geo lit){
        // Keep the 2 m approach to the station clear around each of the legs.
        for(int k=0;k<4;k++){
            V foot=Z*8+Ry(90*k)*P(6.131f,0,6.131f);
            V anchor=Z*8+Ry(90*k)*P(21,0,18);
            s.Block(anchor+Y*.42f,P(1.787f,.898f,1.825f));
            var d=Ry(90*k)*P(-18.128f,30.85f,-15.128f).normalized;
            g.Rod(anchor+Y*.71f,anchor+Y*.71f+d*1.206f,.213f,.173f,Rust);
            g.Rod(anchor+Y*.821f+d*1.073f,anchor+Y*.821f+d*2.186f,.099f,.095f,Gold);
            for(int j=0;j<4;j++){
                V a=foot+Ry(j*90)*P(.45f,1.416f,.451f);
                Column(g,a,.142f,.088f,Dull,6);
                Column(g,a+Y*.135f,.037f,.053f,Silver,6);
            }
            float x=foot.x,z=foot.z;
            B(g,x,.445f,z,1.381f,.253f,1.384f,Gold);
            var p=foot+Y*1.537f+Ry(k*90)*P(-.176f,0,-.179f);
            g.Box(p,P(.938f,.205f,.93f),Metal);
            if(k!=2)continue;
            for(int i=0;i<2;i++){
                V a=p-X*(.327f+.552f*i);
                g.Bar(a-Y*1.576f,a+Y*3.952f,.078f,.057f,Silver);
            }
            for(int i=0;i<14;i++){
                var a=p+Y*(.391f*i-1.339f);
                g.Bar(a-X*.32f,a-X*.894f,.062f,.068f,Metal);
            }
        }
        // Perimeter handrails of the inspection platform, clear of the bowl
        // and of the stair entrance at (10, 5).
        void Rail(float ax,float az,float bx,float bz,int n){
            V a=P(ax,5.561f,az),b=P(bx,5.561f,bz);
            for(int j=0;j<=n;j++){
                V p=V.Lerp(a,b,(float)j/n);
                g.Box(p+Y*.536f,P(.096f,1.221f,.096f),Metal);
                g.Box(p+Y*.155f,P(.172f,.391f,.173f),Rust);
            }
            g.Bar(a+Y*.588f,b+Y*.588f,.073f,.067f,Dull);
            g.Bar(a+Y*1.131f,b+Y*1.131f,.102f,.114f,Gold);
            s.Block((a+b)*.5f+Y*.516f,P(Mathf.Abs(ax-bx)+.103f,1.142f,Mathf.Abs(az-bz)+.103f));
        }
        Rail(-5.472f,2.547f,-5.472f,13.418f,5);
        Rail(-5.472f,13.418f,5.386f,13.418f,5);
        Rail(5.435f,2.598f,5.435f,4.876f,1);
        Rail(5.43f,5.054f,8.678f,5.054f,2);
        Rail(5.416f,13.441f,5.416f,11.233f,1);
        Rail(5.416f,11.223f,11.112f,11.223f,3);
        Rail(11.113f,11.212f,11.113f,5.04f,3);
        Rail(-5.435f,2.579f,5.426f,2.579f,5);
        // Longwave array high above the dish. Its cables are clamped to
        // the lattice rings. A vertical feeder runs into the radio shack.
        for(int k=0;k<3;k++){
            V top=P(0,21.21f+10.6f*k,8);
            float w=4.686f-k*1.037f;
            for(int j=-1;j<=1;j+=2){
                V baseP=top+X*w*j;
                g.Bar(baseP-Y*.057f,baseP+Y*3.3f,.134f,.146f,Metal);
                g.Box(baseP+Y*1.882f+X*(.218f*j),P(.413f,3.951f,.692f),Bone);
                g.Box(baseP+Y*3.569f+X*(.239f*j),P(.423f,.299f,.744f),Rust);
                V p=top+Z*w*j;
                g.Rod(p,p+Z*j*.696f,.979f,.81f,Metal,12);
                g.Rod(p+Z*j*.64f,p+Z*j*.853f,.792f,.736f,Bone,12);
                g.Rod(p+Z*j*.849f,p+Z*j*1.08f,.219f,.177f,Gold,8);
            }
        }
        // Radio loft, cable tray and the lightning rod.
        for(int i=-1;i<=1;i+=2)B(g,-10.51f+i*4.186f,.195f,-5.143f,.555f,.444f,8.569f,Metal);
        B(g,-10.51f,.192f,-.793f,8.884f,.443f,.525f,Metal);
        for(int j=0;j<2;j++){
            float x=-11.821f-1.736f*j;
            Intake(g,P(x,2.376f,-.723f),Z,.738f);
        }
        B(g,-8.179f,1.893f,-.532f,2.115f,2.863f,.664f,"62706e");
        s.Block(-8.179f,1.868f,-.485f,2.152f,2.82f,.646f);
        for(int j=0;j<8;j++)B(g,-8.179f,1.262f+.197f*j,-.178f,1.852f,.103f,.061f,Coal);
        B(g,-8.179f,3.052f,-.163f,1.584f,.138f,.089f,Gold);
        Column(g,P(-8,4.448f,-4),4.723f,.112f,Silver);
        Column(g,P(-8,9.116f,-4),.178f,.154f,Red);
        for(int i=0;i<3;i++)B(g,-8,6.471f+i*.724f,-4,3.514f-i*.662f,.08f,.093f,Dull);
        B(g,-8.892f,3.793f,-9.285f,4.334f,.677f,.811f,Metal);
        B(g,-10.38f,4.192f,-5.63f,.116f,.19f,.096f,Coal);
        B(g,4.65f,5.165f,2.872f,.086f,.263f,.088f,Metal);
        B(g,0,4.548f,2.266f,8.858f,.442f,.467f,Metal);
        for(int k=-1;k<=1;k+=2){
            B(g,4.211f*k,5.365f,2.357f,.202f,.541f,.403f,Coal);
            B(g,-10.51f+k*4.336f,2.977f,-5.21f,.164f,.28f,8.32f,Rust);
            Sash(g,lit,P(-10.51f+k*4.433f,1.823f,-3.952f),k*Z,2.81f,1.454f,1);
        }
    }
}
