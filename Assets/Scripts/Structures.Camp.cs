using UnityEngine;

public static partial class Structures
{
    static void Cabin(Transform parent)
    {
        var g=new Geo();
        B(g,-2.729f,1.587f,0,.146f,3.347f,7.875f,Dark);
        for(int i=-1;i<=1;i+=2){
            B(g,0,1.587f,i*3.911f,5.55f,3.347f,.146f,Dark);
            B(g,2.749f,1.587f,i*2.519f,.145f,3.347f,2.94f,Dark);
        }
        for(int i=0;i<13;i++)
        {
            float y=.33f+i*.239f;
            B(g,-2.731f,y,0,.192f,.222f,7.887f,Plank(i*7));
            for(int j=-1;j<=1;j+=2){
                B(g,0,y,3.93f*j,5.647f,.222f,.182f,Plank(i*31));
                B(g,2.731f,y,2.526f*j,.196f,.222f,2.936f,Plank(i*31));
            }
            if(i%3==0)
                B(g,2.833f,.305f+i*.239f,-1.7f+(i%5),.016f,.022f,.55f,Dark);
        }
        B(g,0,.041f,0,5.88f,.2f,8.06f,Iron);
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
        // Service elevation facing the west trail, above the fence.
        Window(g,V(-2.844f,1.927f,-2.502f),-Z,1.961f,1.071f,3);
        Window(g,V(-2.844f,2.438f,1.915f),-Z,2.371f,.634f,4);
        for(int j=-1;j<=1;j+=2){
            B(g,-2.871f,1.544f,3.737f*j,.216f,3.265f,.205f,Wood);
            B(g,-2.898f,1.442f,3.737f*j,.258f,.156f,.237f,Iron);
        }
        B(g,-2.87f,2.226f,-.237f,.195f,1.372f,1.243f,Tire);
        B(g,-2.986f,2.226f,-.237f,.058f,1.217f,1.065f,"693c30");
        Pine(g,V(-3.032f,2.226f,-.237f),-Z,.874f,White);
        Window(g,V(2.84f,1.72f,-2.36f),Z,1.71f,1.18f);
        Window(g,V(2.84f,1.72f,2.38f),Z,1.73f,1.18f);
        // The large type and pine emblem are visible from the southern approach.
        B(g,0,3.164f,-4.139f,2.776f,.626f,.192f,Dark);
        B(g,0,3.164f,-4.249f,2.654f,.554f,.077f,"e5ac70");
        Label(g,V(0,3.18f,-4.294f),X,"ЦЕХ 17",.336f,Ink);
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
        Transform cabin=Place(g,parent,"17     Смолопункт",Contract.Lodge);
        Office(cabin);
        Solid(cabin,V(.81f,3.42f,0),V(8.13f,.19f,8.48f));
        Solid(cabin,V(3.89f,.041f,0),V(2.071f,.39f,8.43f),"wood");
        Solid(cabin,V(3.48f,1.018f,3.061f),V(1.056f,1.56f,1.062f));
        Solid(cabin,V(4.57f,1.566f,-3.926f),V(.245f,3.16f,.245f));
        Solid(cabin,V(4.57f,1.566f,3.926f),V(.245f,3.16f,.245f));
    }

    // The solid logging office is now a room with a through doorway. The desk,
    // insurance papers and wall map face the receiving lane to the east.
    static void Office(Transform cabin){
        var g=new Geo();
        for(int i=0;i<15;i++)B(g,0,.202f,-3.74f+i*.535f,5.63f,.088f,.516f,Plank(i));
        B(g,0,3.226f,0,5.567f,.158f,7.931f,Dark);
        for(int j=-2;j<=2;j++)B(g,0,3.108f,j*1.632f,5.62f,.178f,.165f,Wood);
        Solid(cabin,V(-.05f,.118f,0),V(5.825f,.254f,8.086f),"wood");
        Solid(cabin,V(-2.732f,1.688f,0),V(.238f,3.476f,8.023f));
        for(int side=-1;side<=1;side+=2){
            Solid(cabin,V(0,1.686f,side*3.921f),V(5.724f,3.43f,.253f));
            Solid(cabin,V(2.743f,1.611f,side*2.52f),V(.241f,3.36f,2.966f));
            Window(g,V(2.651f,1.7f,side*2.38f),-Z,1.652f,1.145f);
            B(g,2.767f,1.587f,side*1.147f,.358f,2.75f,.206f,Dark);
            B(g,2.968f,1.599f,side*1.147f,.065f,2.764f,.146f,Wood);
            B(g,2.991f,.493f,side*1.147f,.107f,.373f,.154f,Gold);
        }
        B(g,2.723f,2.963f,0,.294f,.332f,2.298f,Dark);
        B(g,2.936f,2.921f,0,.121f,.449f,2.327f,Iron);
        Label(g,V(3.017f,2.923f,0),Z,"КОНТОРА",.268f,Hot);
        // The workbench is bolted to the other face of this solid wall.
        for(int i=0;i<5;i++){
            float x=-1.5f+.75f*i;
            B(g,x,1.804f,-3.767f,.68f,.987f,.042f,Dark);
            B(g,x,1.817f,-3.737f,.58f,.895f,.02f,i%2==0?Cut:White,Rz(i*2-4));
            for(int j=0;j<5;j++)B(g,x,2.086f-j*.118f,-3.702f,.31f+.069f*(j%3),.028f,.018f,Wood);
        }

        // A stamped wall chart with lakes, surveyed roads, six outposts and red pins.
        var office=new Geo();
        B(office,0,1.85f,.55f,3.377f,2.14f,.104f,Dark);
        B(office,0,1.85f,.473f,3.204f,1.966f,.082f,"bb8853");
        B(office,0,1.903f,.415f,2.384f,1.678f,.048f,"e4cc94",Rz(-2));
        for(int j=0;j<=7;j++){
            B(office,0,1.213f+.18f*j,.385f,2.281f,.011f,.006f,"baae83");
            B(office,-.96f+.271f*j,1.907f,.385f,.012f,1.54f,.006f,"baae83");
        }
        foreach(var pool in District.Lakes){
            var v=pool.origin;
            office.Ball(V(.00102f*v.x,1.85f+.00067f*v.z,.361f),V(.134f,.067f,.018f),"527780",8,4,Rz(v.x));
        }
        var link=V(0,1.85f,.328f);
        for(int i=0;i<District.Sites.Length;i++){
            var site=District.Sites[i];
            var dest=V(.00137f*site.x,1.85f+.00098f*site.z,.325f);
            office.Bar(link,dest,.018f,.018f,Dark);
            office.Rod(dest,dest-Z*.056f,.032f,.037f,Red,6);
        }
        Pine(office,V(0,1.856f,.261f),X,.146f,Patina);
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<3;j++){
                float sx=i*1.382f,y=1.359f+j*.421f;
                B(office,sx,y,.391f,.344f,.417f,.021f,j==0?Cut:White,Rz(i*j*4));
                B(office,sx,y+.131f,.373f,.044f,.054f,.034f,Red);
                for(int line=0;line<4;line++)B(office,sx,y+.064f-line*.066f,.373f,.234f,.015f,.013f,Iron);
            }
        }
        B(office,0,1.065f,-.306f,3.404f,.147f,1.118f,Wood);
        B(office,0,.622f,-.294f,3.216f,.765f,.949f,Dark);
        B(office,0,.812f,-.782f,2.887f,.214f,.061f,Iron);
        DepotLabel(office,V(0,.808f,-.836f),"СТРАХОВКА",.175f,Hot);
        for(int j=0;j<6;j++){
            B(office,Mathf.Sin(3.2f*j)*.132f,1.157f+j*.014f,-.378f,.774f,.017f,.529f,j==3?Cut:White,Ry(13*j));
        }
        for(int j=0;j<5;j++)B(office,0,1.249f,-.193f-j*.067f,.323f,.01f,.018f,Iron);
        B(office,.341f,1.251f,-.469f,.038f,.032f,.513f,Gold,Ry(-18));
        B(office,-.992f,1.354f,-.233f,.644f,.406f,.393f,Patina);
        for(int i=0;i<6;i++)B(office,-1.23f+i*.051f,1.358f,-.44f,.024f,.244f,.037f,Ink);
        B(office,-.796f,1.421f,-.441f,.169f,.061f,.037f,"!7efef4");
        office.Rod(V(-1.22f,1.526f,-.19f),V(-1.295f,2.38f,-.19f),.02f,.012f,Edge,5);
        Lantern(office,V(1.165f,1.434f,-.368f));
        var desk=Place(office,cabin,"Бюро",V(-1.997f,0,0),-90);
        Solid(desk,V(0,.741f,-.296f),V(3.365f,1.011f,1.152f));
        // Two bunks and a drying rack leave a clear route back to the lit door.
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            B(g,i*1.389f,1.292f,2.984f+j*.634f,.106f,2.104f,.114f,Iron);
        }
        for(int i=0;i<2;i++){
            float y=.637f+i*1.061f;
            B(g,0,y,2.991f,2.704f,.134f,1.33f,Wood);
            B(g,0,y+.146f,2.99f,2.734f,.182f,1.263f,"51504c");
            B(g,.438f,y+.248f,2.984f,1.813f,.139f,1.285f,i==0?Patina:Red);
            B(g,-.94f,y+.294f,3.026f,.611f,.209f,.904f,White,Ry(8));
        }
        Solid(cabin,V(0,1.198f,3.021f),V(2.952f,1.938f,1.494f));
        for(int j=-2;j<=2;j++){
            float x=j*.779f;
            B(g,x,.45f,-3.421f,.728f,.397f,.626f,j==0?Patina:Iron);
            B(g,x,.644f,-3.421f,.737f,.078f,.635f,Ochre);
            B(g,x,.492f,-3.084f,.204f,.06f,.054f,Felt);
        }
        Solid(cabin,V(0,.534f,-3.386f),V(3.94f,.549f,.714f));
        B(g,0,2.998f,0,.061f,.353f,.058f,Iron);
        Lantern(g,V(0,2.535f,0),1.09f);
        g.Make(cabin,"Дежурная комната");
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
                // The east rack and the south-west wood store occupy two
                // stretches of fence. Keep the braces out of stacked timber.
                if(n==3||n==0&&i==1||n==1||n==2&&i==1)continue;
                float pos=i*(5.72f+.47f*n);
                for(int j=0;j<4;j++)
                {
                    B(g,pos,.191f+j*.237f,11.548f,2.667f,.218f,.129f,Plank(j+n));
                    for(int k=-1;k<=1;k+=2) B(g,pos+k*.993f,.191f+j*.24f,11.475f,.041f,.043f,.025f,Ink);
                }
                for(int j=-1;j<=1;j+=2)
                    B(g,pos+j*1.02f,.596f,11.696f,.16f,1.361f,.179f,Wood);
                g.Bar(V(pos-.777f,.079f,10.837f),V(pos-.777f,.943f,11.475f),.122f,.16f,Cut);
                g.Bar(V(pos+.777f,.079f,10.837f),V(pos+.777f,.943f,11.475f),.122f,.16f,Cut);
            }
            Transform fence=Place(g,parent,"Периметр "+(n+1),Vector3.zero,n*90);
            for(int i=-1;i<=1;i+=2)
                Solid(fence,V(i*8.042f,.907f,11.644f),V(7.857f,2.046f,.527f));
        }
        var yard=new Geo();
        for(int i=-1;i<=1;i+=2)
        {
            float x=i<0?-3.12f:6.17f,z=i<0?8.66f:6.93f;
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
        Wire(yard,V(-3.725f,5.56f,8.66f),V(5.578f,5.56f,6.926f),1.22f);
        Wire(yard,V(-2.515f,5.544f,8.66f),V(6.766f,5.544f,6.936f),1.72f,.034f);
        Wire(yard,V(6.765f,5.531f,6.926f),V(8.67f,8.624f,7.665f),.92f);
        Wire(yard,V(-3.725f,5.562f,8.66f),V(-6.13f,3.74f,1.93f),1.122f);
        Crate(yard,V(6.41f,0,4.746f),1.128f,9);
        Crate(yard,V(5.217f,0,4.958f),.866f,-17);
        Crate(yard,V(6.446f,1.016f,4.72f),.742f,-7);
        LogStack(yard,V(9.15f,.005f,-7.327f),5,.264f,4.47f,true);
        LogStack(yard,V(-8.06f,.005f,-9.641f),4,.23f,4.86f,true);
        for(int k=-1;k<=1;k+=2){
            float a=-8.06f+1.482f*k;
            B(yard,a,.22f,-8.634f,.162f,.48f,.212f,Dark);
            B(yard,a,.374f,-8.634f,.188f,.105f,.232f,Gold);
        }
        for(int i=-1;i<=1;i+=2)
            B(yard,9.15f,.483f,-7.327f+i*1.397f,4.57f,1.058f,.167f,Dark);
        var t=Place(yard,parent,"Кабели и склад",Vector3.zero);
        for(int i=-1;i<=1;i+=2) Solid(t,V(i<0?-3.12f:6.17f,2.746f,i<0?8.66f:6.933f),V(.282f,5.59f,.282f));
        Solid(t,V(5.808f,.82f,4.856f),V(2.26f,1.776f,1.277f));
        Solid(t,V(9.15f,1.105f,-7.327f),V(4.642f,2.257f,2.949f));
        Solid(t,V(-8.06f,.716f,-9.641f),V(4.94f,1.425f,1.853f));
    }
}
