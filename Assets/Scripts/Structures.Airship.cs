using UnityEngine;

public static partial class Structures
{
    // The entire courier, landing ramp and collision volume move as a single transform.
    public static Transform Airship(Transform parent)
    {
        var hull=new Geo();
        const int facets=14;
        Vector3 Ring(float x,float radius,int j)
        {
            float angle=(j-.5f)*2*Mathf.PI/facets;
            return V(x,14+5.73f*radius*Mathf.Sin(angle),6.38f*radius*Mathf.Cos(angle));
        }
        float[] station={-22,-21.5f,-20.4f,-18.7f,-16.3f,-13,-10,-7.2f,-4.8f,-2.4f,0,2.4f,4.8f,7.2f,10,13,16.3f,18.7f,20.4f,21.5f,22};
        float[] section={0,.227f,.443f,.644f,.815f,.933f,.993f,1,1,1,1,1,1,1,.993f,.933f,.815f,.644f,.443f,.227f,0};
        string[] skin={"c1a8a0","b6a29c","ceb7ac","bfa69c","c9ada2"};
        string[] keel={"625560","554954","6b5b69","786673"};
        for(int i=1;i<station.Length;i++)
        {
            float x=station[i-1],z=station[i],a=section[i-1],b=section[i];
            for(int j=0;j<facets;j++)
            {
                var c=Ring(x,a,j);
                var d=Ring(z,b,j);
                var e=Ring(z,b,j+1);
                var f=Ring(x,a,j+1);
                string color=j>=8?keel[(j+i)%4]:skin[(i*3+j)%5];
                if(i==6||i==15)color=j>=8?"6d3239":"a33e36";
                if(a==0) hull.Tri(c,d,e,color);
                else if(b==0) hull.Tri(c,d,f,color);
                else hull.Quad(c,d,e,f,color);
                if(a>0)
                {
                    float scale=i==6||i==16?.103f:.047f;
                    hull.Bar(c,f,scale,scale,Iron);
                }
                if(j==0 || j==8 || j==13)hull.Bar(c,d,.07f,.07f,Iron);
            }
        }
        // The middle hull panel is intentionally flat so the stencil follows its surface.
        Label(hull,V(-.859f,14.06f,6.263f),-X,"СЕВЕР",1.887f,"302532");
        for(int j=0;j<3;j++)
        {
            var a=V(3.746f+.765f*j,13.191f,6.265f);
            hull.Quad(a,a+.534f*X,a+.11f*X+1.663f*Y,a-.424f*X+1.663f*Y,"332936");
        }
        for(int i=-1;i<=1;i+=2)
        {
            B(hull,0,9.931f,4.601f*i,21.36f,.714f,1.127f,Iron);
            for(int j=-7;j<=7;j++)
            {
                B(hull,j*1.35f,9.927f,5.183f*i,1.264f,.626f,.168f,Tin[(j+7)%5]);
                B(hull,j*1.35f,9.816f,5.277f*i,.634f,.171f,.074f,Glass);
            }
            B(hull,0,8.296f,i*3.017f,7.666f,1.599f,1.056f,Iron);
            for(int j=-1;j<=1;j+=2)
            {
                float x=j*10.88f;
                hull.Bar(V(j*5,9.887f,i*2.186f),V(x,8.772f,i*4.876f),1.236f,1.948f,Tin[2]);
                void Engine(float p,float q,float r,float s,string c)
                    => hull.Rod(V(x,8.534f,i*p),V(x,8.534f,i*q),r,s,c,10);
                Engine(1.537f,4.288f,1.273f,1.516f,Tin[2]);
                Engine(4.281f,5.525f,1.517f,1.196f,Iron);
                Engine(5.52f,5.745f,1.24f,1.26f,Ink);
                Engine(5.738f,5.855f,.896f,.872f,"b8672e");
                Engine(5.85f,5.902f,.616f,.638f,Glass);
                Engine(5.899f,5.992f,.43f,.384f,Hot);
                Wire(hull,V(x,8.065f,i*3.496f),V(j*4.097f,6.667f,i*2.017f),2.491f,.079f);
                Wire(hull,V(x,7.797f,i*3.911f),V(j*4.102f,6.395f,i*2.527f),1.093f,.051f);
            }
        }
        // Tail fins and cockpit blister.
        for(int i=-1;i<=1;i+=2)
        {
            var d=V(0,.84f,i*.542f);
            hull.Quad(V(14,14,0),V(19,14,0)+d*9.671f,V(22,14,0)+d*9.671f,V(21,14,0),Tin[2]);
            hull.Bar(V(19,14,0)+d*9.671f,V(22,14,0)+d*9.671f,.369f,.376f,Red);
            hull.Bar(V(15,14,0),V(19,14,0)+d*9.671f,.212f,.25f,Iron);
            hull.Ball(V(22,14,0)+d*9.671f,V(.16f,.16f,.16f),"!ff4934",6,4);
        }
        hull.Ball(V(-18.354f,11.97f,0),V(3.343f,1.867f,3.319f),Iron,10,5);
        hull.Ball(V(-18.72f,11.891f,0),V(3.33f,.943f,3.372f),Glass,10,4);
        // Offset the hull geometrically via a parent so the flight animation can use absolute Y.
        var ship=new GameObject("СЕВЕР     Грузовой рейс").transform;
        ship.SetParent(parent,false);
        var root=Place(hull,ship,"Оболочка и двигатели",V(0,0,-24));
        Hold(root);
        Ramp(root);
        return ship;
    }

    static void Hold(Transform parent)
    {
        var g=new Geo();
        B(g,0,2.879f,-.55f-Contract.Cabin/2,8.212f,.649f,9.5f+Contract.Cabin,Iron);
        B(g,0,7.762f,-.55f-Contract.Cabin/2,8.615f,.743f,9.739f+Contract.Cabin,Tin[3]);
        B(g,0,5.238f,-5.161f-Contract.Cabin,7.909f,4.344f,.352f,"54424b");
        B(g,0,5.36f,-4.963f-Contract.Cabin,5.5f,3.469f,.058f,"493743");
        Pine(g,V(0,5.438f,-4.915f-Contract.Cabin),-X,2.856f,"c69e7b");
        for(int i=-1;i<=1;i+=2)
        {
            HullWall(g,i);
            B(g,i*3.707f,5.25f,-7.97f,1.12f,4.52f,5.74f,Tin[0]);
            for(int cell=0;cell<4;cell++){
                float bay=-5.904f-1.339f*cell;
                B(g,i*4.33f,5.31f,bay,.23f,4.372f,1.282f,Tin[cell]);
                B(g,i*4.473f,4.34f,bay,.08f,.361f,1.281f,Red);
                B(g,i*4.456f,5.7f,bay,.143f,.88f,.87f,Tire);
                B(g,i*4.53f,5.7f,bay,.045f,.61f,.62f,Glass);
            }
            B(g,3.816f*i,5.26f,4.315f,1.171f,4.971f,.284f,Iron);
            B(g,3.821f*i,5.284f,4.501f,.755f,4.318f,.131f,"93817e");
            B(g,3.609f*i,5.224f,4.573f,.206f,4.313f,.086f,Gold);
            for(int j=0;j<8;j++)
                B(g,3.609f*i,3.342f+j*.52f,4.624f,.29f,.19f,.039f,Ink,Rz(i*39));
            for(int j=0;j<4;j++)
                B(g,4.105f*i,3.72f+j*1.074f,4.583f,.364f,.253f,.182f,Tin[1]);
            for(int j=0;j<3;j++)
            {
                B(g,i*4.368f,3.871f,2.739f-j*3.276f,.282f,1.429f,3.113f,Tin[j]);
                B(g,i*4.368f,6.628f,2.739f-j*3.276f,.282f,1.522f,3.113f,Tin[j]);
                B(g,i*4.538f,4.368f,2.739f-j*3.276f,.102f,.374f,3.127f,Red);
            }
        }
        for(int j=0;j<9;j++)
        {
            float z=4.134f-1.715f*j;
            B(g,0,7.238f,z,6.957f,.323f,.335f,Iron);
            if(j%2==0){
                B(g,0,7.029f,z,1.909f,.11f,.354f,Tire);
                B(g,0,6.962f,z,1.728f,.049f,.274f,Hot);
                for(int d=-3;d<=3;d++)B(g,.239f*d,6.917f,z,.015f,.041f,.351f,Iron);
            }
            B(g,0,3.195f,z,6.632f,.064f,.122f,Edge);
            for(int i=-1;i<=1;i+=2)
            {
                B(g,i*3.227f,5.291f,z,.211f,4.196f,.222f,Iron);
                g.Bar(V(i*2.049f,7.326f,z),V(i*3.304f,6.046f,z),.283f,.284f,Iron);
                B(g,i*2.044f,3.216f,z-.628f,.137f,.022f,1.229f,Gold);
                B(g,i*2.454f,6.56f,z,.085f,.518f,.471f,Glass,Rz(-i*43));
            }
        }
        B(g,0,7.756f,4.512f,7.211f,.715f,.278f,Iron);
        for(int j=-2;j<=2;j++)
            B(g,j*1.375f,7.726f,4.688f,.936f,.186f,.078f,Glass);
        var t=Place(g,parent,"Трюм",Vector3.zero);
        Solid(t,V(0,2.879f,-.55f-Contract.Cabin/2),V(8.212f,.649f,9.5f+Contract.Cabin),"metal");
        Solid(t,V(0,5.238f,-5.161f-Contract.Cabin),V(7.909f,4.344f,.352f));
        for(int i=-1;i<=1;i+=2)
        {
            Solid(t,V(i*3.78f,5.238f,-.55f-Contract.Cabin/2),V(1.32f,4.56f,9.674f+Contract.Cabin));
        }
        Chandlery(t);
    }

    static void Ramp(Transform parent)
    {
        var g=new Geo();
        const float span=8.8f, rise=3.2f;
        float d=Mathf.Sqrt(span*span+rise*rise);
        B(g,0,-.18f,d*.5f,6.491f,.356f,d,Iron);
        B(g,0,.002f,d*.5f,2.308f,.017f,d,"665761");
        for(int i=-1;i<=1;i+=2)
        {
            B(g,i*3.18f,.134f,d*.5f,.171f,.322f,d,Edge);
            B(g,i*2.87f,.011f,d*.5f,.254f,.041f,d,Gold);
            B(g,i*1.965f,.011f,d*.5f,1.33f,.021f,d,Tire);
            for(int j=0;j<26;j++)
            {
                float z=(j+.5f)*d/26;
                B(g,i*1.965f,.033f,z,1.332f,.061f,.187f,Tin[(j+1)%5]);
                for(int k=-1;k<=1;k+=2)
                    B(g,i*1.965f+.267f*k,.066f,z,.41f,.01f,.077f,Tire);
                if(j%4==0)
                {
                    B(g,i*3.18f,.317f,z,.145f,.049f,.351f,Glass);
                    B(g,i*1.24f,.024f,z,.032f,.05f,.207f,Edge);
                }
            }
            for(int j=0;j<3;j++)
                g.Bar(V(0,.039f,2.08f+j*2.309f),V(i*.742f,.039f,2.476f+j*2.309f),.164f,.027f,Cut);
        }
        var ramp=Place(g,parent,"Аппарель",V(0,rise,4.2f));
        ramp.localRotation=Rx(Mathf.Atan2(rise,span)*Mathf.Rad2Deg);
        Solid(ramp,V(0,-.151f,d*.5f),V(6.432f,.381f,d),"metal");
        for(int i=-1;i<=1;i+=2)
            Solid(ramp,V(i*3.18f,.566f,d*.5f),V(.171f,1.191f,d));
        var posts=new Geo();
        for(int i=-1;i<=1;i+=2)
        {
            B(posts,i*3.678f,.477f,11.49f,.289f,.961f,.289f,Iron);
            B(posts,i*3.678f,.623f,11.49f,.301f,.107f,.301f,Gold);
            B(posts,i*3.678f,.904f,11.49f,.318f,.145f,.31f,Gold);
            B(posts,i*3.678f,1.051f,11.49f,.185f,.147f,.186f,Hot);
            B(posts,i*3.678f,1.157f,11.49f,.211f,.053f,.208f,Iron);
        }
        Place(posts,parent,"Посадочные огни",Vector3.zero);
    }
}
