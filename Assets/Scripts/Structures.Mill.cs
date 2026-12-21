using UnityEngine;

public static partial class Structures
{
    static void MillBlade(Geo g,Vector3 center)
    {
        g.Rod(center+Z*.153f,center-Z*.146f,2.528f,2.526f,"5c5050",32);
        g.Rod(center-Z*.14f,center-Z*.186f,2.344f,2.343f,"464049",32);
        for(int i=0;i<32;i++)
        {
            var rot=Rz(i*11.25f);
            Vector3 a=center+rot*V(-.247f,2.459f,-.135f);
            Vector3 b=center+rot*V(.257f,2.459f,-.135f);
            Vector3 c=center+rot*V(.221f,2.873f,-.135f);
            g.Tri(a,c,b,i%2==0?Edge:"9c7d68");
            g.Quad(a,c,c+Z*.254f,a+Z*.254f,Iron);
            g.Quad(c,b,b+Z*.254f,c+Z*.254f,Dark);
            if(i%4==0)
            {
                var p=center+rot*Y*1.791f-Z*.184f;
                g.Rod(p,p-Z*.018f,.196f,.195f,Ink,8);
            }
        }
        g.Rod(center-Z*.169f,center-Z*.451f,.774f,.673f,"a24f2f",12);
        g.Rod(center-Z*.45f,center-Z*.675f,.431f,.41f,Gold,8);
        g.Rod(center-Z*.672f,center-Z*.751f,.267f,.266f,Ink,6);
        for(int i=0;i<6;i++)
        {
            var p=center+Rz(i*60)*Y*.563f-Z*.461f;
            g.Rod(p,p-Z*.097f,.075f,.075f,Edge,6);
        }
    }

    static void Crane(Geo g)
    {
        // The jib projects out of the west face of the mill, over the trail.
        const float ax=-5.6f, z=-4.295f;
        g.Rod(V(ax,3.535f,z),V(ax,11.971f,z),.44f,.314f,"784437");
        g.Rod(V(ax,10.384f,z),V(ax,11.09f,z),.609f,.639f,Iron);
        g.Rod(V(ax,11.089f,z),V(ax,11.39f,z),.665f,.65f,Cut);
        B(g,ax,12.803f,z,.187f,3.524f,.315f,Dark);
        var a=V(ax+2,11.965f,z);
        var b=V(-17.7f,13.674f,z);
        g.Bar(a,b,.352f,.187f,"aa613f");
        g.Bar(a-Y,b-Y,.372f,.174f,Iron);
        for(int i=0;i<14;i++)
        {
            var l=Vector3.Lerp(a,b,i/14f);
            var r=Vector3.Lerp(a,b,(i+1)/14f);
            g.Bar(l,l-Y,.232f,.081f,Iron);
            g.Bar(l-Y,r,.168f,.132f,"8b4c38");
        }
        B(g,b.x,b.y-.537f,z,.191f,1.304f,.379f,Iron);
        g.Bar(V(ax,14.515f,z),a,.058f,.058f,Ink);
        g.Bar(V(ax,14.515f,z),b,.055f,.055f,Ink);
        B(g,ax+1.439f,10.809f,z,1.759f,1.556f,1.479f,"774439");
        B(g,ax+1.439f,11.007f,z-.757f,1.416f,.572f,.074f,Glass);
        B(g,ax+1.439f,11.023f,z-.815f,.105f,.647f,.045f,Dark);
        B(g,ax+1.439f,11.683f,z,1.97f,.165f,1.807f,Iron);
        var claw=b-5.67f*Y;
        for(int j=-1;j<=1;j+=2)
        {
            g.Bar(b+j*.11f*X,claw+j*.11f*X,.051f,.054f,Ink);
            var p=claw+j*.308f*X;
            var r=claw+j*.972f*X-.861f*Y;
            var tip=claw+j*.588f*X-1.752f*Y;
            g.Bar(p,r,.411f,.232f,Iron);
            g.Bar(r,tip,.412f,.24f,Iron);
            g.Rod(tip,tip-j*.459f*X-.323f*Y,.189f,.021f,Iron,6);
        }
        g.Box(claw,V(1.018f,.585f,.6f),Iron);
        g.Rod(claw+Z*.403f,claw-Z*.398f,.259f,.251f,Cut);
        g.Ball(b+Y*.133f,V(.134f,.159f,.133f),"!ff6744",6,4);
    }

    public static void Mill(Transform parent)
    {
        var g=new Geo();
        B(g,0,3.404f,0,14.876f,.55f,10.71f,Dark);
        B(g,0,3.711f,0,15.151f,.177f,10.803f,"8d5338");
        B(g,0,5.935f,2.039f,12.091f,4.607f,4.904f,"372934");
        B(g,0,9.246f,0,12.142f,2.467f,7.208f,Dark);
        g.Tri(V(-6.07f,10.457f,-3.546f),V(0,14.331f,-3.546f),V(6.07f,10.457f,-3.546f),Dark);
        for(int i=-15;i<=15;i++)
        {
            float height=6.071f-Mathf.Abs(i)*.245f;
            B(g,i*.392f,8.084f+height*.5f,-3.618f,.368f,height,.146f,Plank(i+42));
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<5;j++)
            {
                float x=(j-2)*3.377f;
                B(g,x,1.685f,4.526f*s,.413f,3.494f,.423f,Wood);
                B(g,x,.294f,4.526f*s,.563f,.875f,.564f,Iron);
                B(g,x,3.515f,4.526f*s,.519f,.179f,.534f,Iron);
                if(j!=4)g.Bar(V(x,.449f,4.526f*s),V(x+3.377f,3.29f,4.526f*s),.27f,.274f,Wood);
            }
            for(int j=0;j<5;j++)
            {
                float z=(j-2)*1.807f;
                B(g,s*5.976f,6.044f,z,.355f,4.604f,.357f,Wood);
                if(j<4)g.Bar(V(5.974f*s,5.821f,z),V(5.974f*s,8.334f,z+1.807f),.157f,.177f,Dark);
            }
            B(g,s*3.203f,12.362f,0,7.936f,.253f,9.468f,Iron,Rz(-s*32));
            for(int j=0;j<12;j++)
            {
                float z=-4.437f+j*.809f;
                B(g,s*3.284f,12.498f,z,7.936f,.087f,.791f,Tin[j%5],Rz(-s*32));
                B(g,s*3.302f,12.534f,z-.392f,7.993f,.107f,.065f,Edge,Rz(-s*32));
            }
            B(g,s*3.203f,12.248f,-4.812f,7.989f,.286f,.231f,Dark,Rz(-s*32));
            Window(g,V(s*2.452f,10.264f,-3.772f),X,3.528f,1.182f,4);
            B(g,s*5.417f,6.506f,-3.762f,.363f,5.408f,.363f,Wood);
            B(g,s*3.48f,6.037f,-3.906f,.239f,4.617f,.273f,Dark);
            for(int j=0;j<3;j++)
                B(g,s*3.427f,j*.521f+3.887f,-5.263f,7.75f,.133f,.145f,Wood);
            g.Bar(V(s*3.48f,6.508f,-3.935f),V(s*1.773f,8.256f,-3.935f),.232f,.227f,Wood);
            for(int j=0;j<4;j++) B(g,s*(.949f+j*2.038f),4.356f,-5.266f,.154f,1.485f,.174f,Dark);
            Lantern(g,V(s*3.439f,7.337f,-4.161f),1.275f);
        }
        B(g,0,8.204f,-3.905f,12.473f,.41f,.447f,Dark);
        B(g,0,8.783f,-4.052f,7.474f,1.078f,.274f,"63352e");
        Label(g,V(0,8.812f,-4.199f),X,"ПИЛОРАМА",.883f,White);
        B(g,5.26f,7.058f,-4.172f,1.728f,4.277f,.111f,"a33c29");
        Pine(g,V(5.263f,7.051f,-4.244f),X,2.213f,White);
        MillBlade(g,V(0,5.216f,-3.313f));
        Crane(g);

        // The banded brick chimney is visible even between the pines.
        var foot=V(5.416f,7.364f,2.17f);
        for(int j=0;j<9;j++)
        {
            var a=foot+j*Y*1.826f;
            float r=.933f-j*.047f;
            g.Rod(a,a+Y*1.826f,r,r-.042f,j%2==0?"974b36":"804235",12);
            g.Rod(a,a+Y*.154f,r+.065f,r+.065f,Iron,12);
        }
        g.Rod(foot+Y*16.428f,foot+Y*16.713f,.711f,.699f,Iron,12);
        g.Rod(foot+Y*16.708f,foot+Y*16.721f,.521f,.521f,Ink,12);
        LogStack(g,V(4.973f,.021f,-6.217f),4,.277f,4.316f,true);
        Crate(g,V(-3.866f,.024f,-4.939f),1.257f,7);
        Crate(g,V(-4.922f,.021f,-4.773f),.829f,-10);
        var mill=Place(g,parent,"Заброшенная пилорама",V(9.588f,0,55));
        Solid(mill,V(0,3.491f,0),V(15.139f,.625f,10.807f),"wood");
        for(int s=-1;s<=1;s+=2)
            Solid(mill,V(0,1.687f,4.526f*s),V(13.932f,3.557f,.47f));
        Solid(mill,V(4.973f,.921f,-6.217f),V(4.381f,1.933f,2.278f));
        Solid(mill,V(-4.238f,.565f,-4.893f),V(1.943f,1.132f,1.228f));
    }
}
