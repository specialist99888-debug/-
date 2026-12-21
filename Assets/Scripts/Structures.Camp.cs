using UnityEngine;

public static partial class Structures
{
    static void Cabin(Transform parent)
    {
        var g=new Geo();
        B(g,0,1.56f,0,5.55f,3.35f,7.88f,Dark);
        for(int i=0;i<13;i++)
        {
            B(g,0,.33f+i*.239f,0,5.65f,.222f,7.98f,Plank(i*31));
            if(i%3==0)
                B(g,2.833f,.305f+i*.239f,-1.7f+(i%5),.016f,.022f,.55f,Dark);
        }
        B(g,0,.12f,0,5.88f,.4f,8.06f,Iron);
        for(int side=-1;side<=1;side+=2)
        {
            float z=side*4;
            g.Tri(V(-2.87f,3.22f,z),V(2.87f,3.22f,z),V(0,4.92f,z),Dark);
            for(int i=-8;i<=8;i++)
            {
                float height=1.58f-.185f*Mathf.Abs(i);
                B(g,.316f*i,3.22f+height*.5f,z,.303f,height,.09f,Plank(i+12));
            }
            B(g,0,3.15f,z,5.92f,.23f,.22f,Dark);
            for(int i=-1;i<=1;i+=2)
            {
                B(g,i*2.744f,1.674f,z,.23f,3.35f,.2f,Dark);
                B(g,i*2.805f,1.66f,z,.15f,3.31f,.225f,Wood);
                g.Bar(V(i*2.67f,2.04f,z),V(i*1.54f,3.1f,z),.164f,.265f,Wood);
            }
            // Blue-grey folded metal, with alternating patches and rolled seams.
            B(g,side*1.61f,4.005f,0,3.763f,.184f,8.8f,Ink,Rz(-side*29));
            for(int j=0;j<14;j++)
            {
                float seam=-4.305f+j*.617f;
                B(g,side*1.68f,4.101f,seam+.307f,3.794f,.064f,.605f,Tin[(j+2)%5],Rz(-side*29));
                B(g,side*1.68f,4.156f,seam,3.813f,.058f,.047f,"73606a",Rz(-side*29));
            }
            B(g,side*1.65f,3.899f,-4.406f,3.82f,.24f,.137f,Wood,Rz(-side*29));
            B(g,side*1.65f,4.052f,-4.437f,3.82f,.055f,.14f,Iron,Rz(-side*29));
        }
        B(g,0,5.04f,0,.25f,.2f,8.93f,Tin[1]);
        B(g,-1.49f,4.65f,2.3f,.74f,1.49f,.65f,"6f3933");
        for(int i=0;i<5;i++)
            B(g,-1.49f,4.37f+i*.24f,2.3f,.756f,.041f,.675f,"b1775b");
        B(g,-1.49f,5.4f,2.3f,.885f,.186f,.794f,Iron);
        g.Rod(V(-1.49f,5.49f,2.3f),V(-1.49f,5.99f,2.3f),.2f,.2f,Ink);
        Window(g,V(-.44f,1.726f,-4.01f),X,2.05f,1.28f,3);
        Window(g,V(2.84f,1.72f,-2.36f),Z,1.71f,1.18f);
        Window(g,V(2.84f,1.72f,2.38f),Z,1.73f,1.18f);
        // The large type and pine emblem are visible from the southern approach.
        B(g,0,3.164f,-4.139f,4.018f,.816f,.192f,Dark);
        B(g,0,3.164f,-4.249f,3.914f,.657f,.077f,"e5ac70");
        Label(g,V(0,3.18f,-4.294f),X,"УЧАСТОК 17",.427f,Ink);
        B(g,2.908f,1.39f,0,.15f,2.45f,1.36f,Dark);
        for(int i=-2;i<=2;i++)
            B(g,2.994f,1.41f,i*.234f,.054f,2.18f,.222f,Plank(i+11));
        B(g,3.035f,1.04f,.403f,.099f,.24f,.095f,Ink);
        B(g,3.1f,1.094f,.36f,.106f,.05f,.2f,Gold);
        B(g,3.055f,1.94f,0,.116f,.748f,.68f,"663e36");
        Pine(g,V(3.13f,1.94f,0),Z,.532f,White);
        // Slanted timber porch.
        for(int i=0;i<6;i++) B(g,3.02f+.344f*i,.158f,0,.324f,.18f,8.44f,Plank(i));
        B(g,4.86f,.112f,0,.146f,.302f,8.474f,Dark);
        B(g,3.856f,3.26f,0,2.381f,.141f,8.915f,Dark,Rz(-8));
        for(int i=0;i<12;i++)
            B(g,3.865f,3.359f,-4.066f+i*.74f,2.4f,.095f,.723f,Tin[(i+1)%5],Rz(-8));
        B(g,4.86f,3.066f,0,.251f,.244f,8.961f,Wood);
        for(int i=-1;i<=1;i+=2)
        {
            B(g,4.57f,1.55f,i*3.926f,.207f,3.14f,.225f,Dark);
            B(g,4.69f,1.596f,i*3.926f,.04f,3.032f,.181f,Wood);
            B(g,4.57f,.476f,i*3.926f,.276f,.405f,.285f,Iron);
            B(g,4.57f,2.626f,i*3.926f,.251f,.115f,.259f,Iron);
            g.Bar(V(4.576f,1.93f,i*3.926f),V(4.576f,3.075f,i*2.837f),.172f,.238f,Wood);
            g.Bar(V(4.576f,2.195f,i*3.926f),V(3.57f,3.158f,i*3.926f),.18f,.191f,Wood);
            B(g,4.806f,2.974f,i*3.926f,.928f,.128f,.127f,Iron);
            Lantern(g,V(5.136f,2.591f,i*3.926f));
        }
        // Posted notices, cable box, nails and faded trim.
        B(g,2.938f,1.644f,-1.105f,.131f,.926f,.565f,Dark);
        B(g,3.011f,1.808f,-1.116f,.027f,.393f,.361f,White,Rx(-7));
        B(g,3.022f,1.413f,-1.087f,.024f,.305f,.256f,Cut,Rx(13));
        for(int j=0;j<4;j++) B(g,3.031f,1.911f-j*.065f,-1.121f,.01f,.021f,.245f,Ink,Rx(-7));
        Crate(g,V(3.425f,.245f,3.024f),.952f,-3);
        Crate(g,V(3.543f,1.097f,3.086f),.718f,13);
        LogStack(g,V(-1.976f,.02f,-4.94f),4,.217f,1.65f);
        Transform cabin=Place(g,parent,"17  •  Смолопункт",V(-8.57f,0,3));
        Solid(cabin,V(.095f,1.862f,0),V(5.913f,3.897f,8.08f));
        Solid(cabin,V(3.89f,.041f,0),V(2.071f,.39f,8.43f),"wood");
        Solid(cabin,V(3.48f,1.018f,3.061f),V(1.056f,1.56f,1.062f));
        Solid(cabin,V(-1.98f,.725f,-4.951f),V(1.732f,1.528f,1.707f));
        for(int i=-1;i<=1;i+=2) Solid(cabin,V(4.57f,1.566f,i*3.926f),V(.245f,3.16f,.245f));
    }

    static void Watchtower(Transform parent)
    {
        var g=new Geo();
        for(int i=-1;i<=1;i+=2)
        {
            for(int j=-1;j<=1;j+=2)
            {
                var foot=V(i*1.763f,0,j*1.763f);
                g.Bar(foot,V(i*1.47f,6.37f,j*1.47f),.324f,.321f,Wood);
                g.Box(foot,V(.517f,1.06f,.517f),Iron);
                g.Box(foot+Y*.453f,V(.58f,.113f,.58f),Edge);
                B(g,i*1.624f,3.087f,j*1.624f,.461f,.646f,.461f,Iron);
            }
            for(int level=0;level<2;level++)
            {
                float r=1.716f-.129f*level, y=.57f+2.652f*level;
                B(g,0,y,i*r,3.68f,.202f,.197f,Dark);
                B(g,i*r,y,0,.197f,.202f,3.68f,Dark);
                for(int j=-1;j<=1;j+=2)
                {
                    g.Bar(V(j*r,y,i*r),V(-j*(r-.112f),y+2.78f,i*(r-.112f)),.158f,.169f,Plank(j+3));
                    g.Bar(V(i*r,y,j*r),V(i*(r-.112f),y+2.78f,-j*(r-.112f)),.158f,.169f,Plank(j+2));
                }
            }
        }
        B(g,0,6.034f,0,4.918f,.473f,4.916f,Dark);
        B(g,0,6.266f,0,5.029f,.11f,5.029f,Wood);
        B(g,0,7.426f,0,3.139f,2.254f,3.139f,Dark);
        B(g,0,7.009f,0,3.195f,.49f,3.195f,Red);
        for(int i=0;i<4;i++)
        {
            Vector3 right=Ry(i*90)*X,forward=Vector3.Cross(Y,right);
            Window(g,forward*1.593f+Y*7.849f,right,2.696f,1.014f,4);
            Vector3 origin=forward*2.335f+Y*6.33f;
            for(int j=-2;j<=2;j++)
                g.Box(origin+right*(j*1.175f)+Y*.501f,V(.11f,1.105f,.11f),Dark);
            for(int j=1;j<=2;j++)
                g.Bar(origin-right*2.413f+Y*(j*.504f),origin+right*2.413f+Y*(j*.504f),.112f,.118f,Wood);
            var a=forward*2.109f+8.64f*Y;
            g.Tri(a-right*2.109f,a+right*2.109f,Y*9.844f,Tin[i]);
            g.Bar(a-right*2.109f,a+right*2.109f,.174f,.211f,Iron);
            g.Bar(a-right*2.109f,Y*9.844f,.056f,.062f,Ink);
        }
        B(g,0,6.925f,-2.438f,1.47f,.891f,.127f,Dark);
        Label(g,V(0,6.926f,-2.508f),X,"17",.683f,"!ffd992");
        g.Rod(V(.01f,9.844f,.01f),V(.01f,13.43f,.01f),.063f,.026f,Ink);
        for(int j=0;j<3;j++)
            B(g,0,12.673f-j*.493f,0,1.184f+.342f*j,.065f,.08f,Iron);
        g.Ball(V(0,13.43f,0),V(.122f,.17f,.122f),"!ff3e1a",7,4);
        for(int i=-1;i<=1;i+=2) B(g,i*.343f,3.38f,1.91f,.079f,6.74f,.081f,Iron);
        for(int i=1;i<=19;i++) B(g,0,i*.315f,1.91f,.685f,.061f,.063f,Edge);
        Crate(g,V(-.755f,0,-.726f),1.195f);
        Crate(g,V(.566f,0,-.544f),1.107f,17);
        Crate(g,V(-.288f,1.05f,-.713f),.928f,-13);
        var tower=Place(g,parent,"Наблюдательная вышка",V(9,0,9));
        Solid(tower,V(0,2.886f,0),V(3.709f,6.079f,3.71f));
    }

    static void Yard(Transform parent)
    {
        for(int n=0;n<4;n++)
        {
            var g=new Geo();
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=0;j<=4;j++)
                {
                    float x=i*(4.2f+j*1.917f);
                    B(g,x,.912f,11.878f,.145f,2.128f,.163f,Iron);
                    B(g,x,1.908f,11.878f,.164f,.116f,.196f,Edge);
                    g.Bar(V(x,1.93f,11.878f),V(x,2.247f,12.091f),.065f,.064f,Iron);
                }
                for(int j=0;j<3;j++)
                    B(g,i*8.013f,1.902f+j*.152f,11.869f+j*.103f,7.809f,.027f,.019f,Ink);
                B(g,i*8.013f,.41f,11.878f,7.793f,.094f,.131f,Iron);
                // Chain link mesh is two sets of crossed strips, trimmed at the posts.
                for(int j=0;j<28;j++)
                {
                    float x=i*(4.218f+j*.277f);
                    for(int dir=-1;dir<=1;dir+=2)
                    {
                        float delta=i*dir*Mathf.Min(.974f,dir>0?(27-j)*.277f:j*.277f);
                        if(delta==0) continue;
                        var a=V(x,.367f,11.884f);
                        var b=V(x+delta,.367f+1.538f*Mathf.Abs(delta),11.884f);
                        g.Quad(a,b,b+.021f*X,a+.021f*X,"514853");
                    }
                }
                if(n==3 || (n==0&&i==1)) continue;
                float pos=i*(5.72f+.47f*n);
                for(int j=0;j<4;j++)
                {
                    B(g,pos+.085f*Mathf.Cos(j),.191f+j*.237f,11.548f,2.667f,.223f,.129f,Plank(j+n),Rz(Mathf.Cos(j*n+2)*5));
                    for(int k=-1;k<=1;k+=2) B(g,pos+k*.993f,.191f+j*.24f,11.475f,.041f,.043f,.025f,Ink);
                }
                for(int j=-1;j<=1;j+=2)
                    B(g,pos+j*1.02f,.596f,11.706f,.16f,1.361f,.179f,Wood,Rx(11));
                g.Bar(V(pos-.777f,.079f,10.837f),V(pos-.777f,.943f,11.433f),.122f,.16f,Cut);
                g.Bar(V(pos+.777f,.079f,10.837f),V(pos+.777f,.943f,11.433f),.122f,.16f,Cut);
            }
            Transform fence=Place(g,parent,"Периметр "+(n+1),Vector3.zero,n*90);
            for(int i=-1;i<=1;i+=2)
                Solid(fence,V(i*8.042f,.907f,11.644f),V(7.857f,2.046f,.527f));
        }
        var yard=new Geo();
        for(int i=-1;i<=1;i+=2)
        {
            float x=i*6.17f,z=6.93f;
            yard.Rod(V(x,-.1f,z),V(x,5.635f,z),.17f,.127f,Wood);
            B(yard,x,5.309f,z,1.558f,.158f,.158f,Dark);
            for(int j=-1;j<=1;j+=2)
            {
                B(yard,x+j*.605f,5.455f,z,.136f,.294f,.136f,Iron);
                B(yard,x+j*.605f,5.493f,z,.184f,.067f,.184f,"a8b7b1");
            }
            B(yard,x,4.368f,z,.362f,.167f,.362f,Iron);
            yard.Bar(V(x,4.368f,z),V(x-i*1.035f,4.368f,z),.122f,.117f,Dark);
            yard.Bar(V(x,3.546f,z),V(x-i*.846f,4.368f,z),.096f,.104f,Dark);
            Lantern(yard,V(x-i*.98f,3.922f,z),1.142f);
        }
        Wire(yard,V(-6.762f,5.56f,6.926f),V(5.578f,5.56f,6.926f),1.22f);
        Wire(yard,V(-5.578f,5.544f,6.936f),V(6.766f,5.544f,6.936f),1.72f,.034f);
        Wire(yard,V(6.765f,5.531f,6.926f),V(8.67f,8.624f,7.665f),.92f);
        Wire(yard,V(-5.578f,5.562f,6.926f),V(-6.057f,3.301f,-.636f),1.122f);
        Crate(yard,V(6.41f,0,4.746f),1.128f,9);
        Crate(yard,V(5.217f,0,4.958f),.866f,-17);
        Crate(yard,V(6.446f,1.016f,4.72f),.742f,-7);
        LogStack(yard,V(9.706f,.02f,-7.327f),5,.264f,4.919f,true);
        LogStack(yard,V(-6.405f,.02f,-7.327f),4,.23f,4.119f);
        for(int i=-1;i<=1;i+=2)
            B(yard,9.662f,.483f,-7.327f+i*1.397f,4.829f,1.058f,.167f,Dark);
        var t=Place(yard,parent,"Кабели и склад",Vector3.zero);
        for(int i=-1;i<=1;i+=2) Solid(t,V(i*6.17f,2.746f,6.933f),V(.282f,5.59f,.282f));
        Solid(t,V(5.808f,.82f,4.856f),V(2.26f,1.776f,1.277f));
        Solid(t,V(9.527f,1.011f,-7.327f),V(5.016f,2.091f,2.949f));
        Solid(t,V(-6.405f,.767f,-7.327f),V(1.918f,1.777f,4.226f));
    }
}
