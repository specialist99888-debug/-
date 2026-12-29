using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    // Irregular host rock stays behind when the mineral is pried out.
    public static void StoneBed(Geo g,V p,float scale){
        g.Ball(p+Y*.212f*scale,P(.93f,.587f,.719f)*scale,"453947",8,5,Rz(11));
        for(int i=0;i<8;i++){
            V dir=Ry(i*137.5f)*X;
            float size=scale*(.29f+.07f*(i%3));
            g.Ball(p+dir*.623f*scale+Y*size*.32f,P(1,1.08f,.723f)*size,i%3==0?"584851":"332e3c",6,3,Ry(i*25)*Rz(14));
        }
    }
    internal static void Crystal(int i,out V d,out V root,out V crown){
        d=Ry(i*137.5f)*X;
        root=d*(i==0?.02f:.33f+.057f*(i%5))+Y*.292f;
        crown=root+Y*(i==0?1.128f:.331f+i%4*.171f)+d*(i==0?.071f:.27f);
    }
    public static void Mineral(Geo g,V p,float scale){
        string[] tint={"2b192e","804d8e","422151","663079","412054","23162d"};
        for(int i=0;i<10;i++){
            Crystal(i,out V d,out V root,out V crown);
            float radius=(.121f+.035f*(i%4))*scale;
            V a=p+root*scale,b=p+crown*scale;
            V apex=b+(Y*.213f+d*.078f)*scale;
            Vector3 axis=(b-a).normalized;
            V Edge(int j)=>Quaternion.AngleAxis(j*60,axis)*V.Cross(axis,d).normalized*radius;
            for(int j=0;j<6;j++){
                V u=Edge(j),v=Edge(j+1);
                V x=b+u*.88f,y=b+v*.88f;
                g.Quad(a+u,x,y,a+v,tint[(i+j)%6]);
                g.Tri(x,apex,y,j==2||j==4?"!9752b5":tint[(i+j+1)%6]);
                if(j%2==0){
                    g.Tri(x,x+(y-x)*.133f,a+u*1.05f,"!bd77e0");
                    g.Tri(x,apex,x+(y-x)*.118f,"!ecabe8");
                }
            }
        }
        for(int i=0;i<7;i++){
            V dir=Ry(i*51.41f)*X;
            V a=p+Y*.714f*scale,b=p+(dir*.437f+Y*.571f)*scale;
            g.Bar(a,b,.032f*scale,.027f*scale,"!ab5ce1");
        }
    }
    static void OreSeam(Geo g,V p,float scale){StoneBed(g,p,scale);Mineral(g,p,scale);}

    static void Mine(Site s,Geo g,Geo lit)
    {
        // Solid overburden and an eastern gallery. The rocks are kept outside the traversable bore.
        B(g,4,9.81f,10.05f,46,6.6f,36.16f,"4e4143");
        s.Block(4,9.81f,10.05f,46,6.6f,36.16f);
        void Wall(float x,float z,float w,float d){
            B(g,x,3.346f,z,w,6.96f,d,"48404a");s.Block(x,3.346f,z,w,6.96f,d);
        }
        Wall(-12.2f,9.83f,13.66f,36.066f);
        Wall(11.25f,2.1f,11.50f,20.449f);
        Wall(23.54f,2.1f,7.21f,20.449f);
        Wall(18.47f,-4f,3.04f,8.2f);
        B(g,18.47f,5.25f,6.17f,3.04f,3.18f,12.32f,"48404a");
        s.Block(18.47f,5.25f,6.17f,3.04f,3.18f,12.32f);
        Wall(16.32f,24.121f,21.64f,7.823f);
        Wall(23.54f,17.243f,7.21f,10.1f);
        Wall(0,26.83f,11.38f,2.29f);
        Escarpment(s,g);
        Headframe(s,g);
        s.Block(12.55f,9.463f,-14.876f,5.187f,18.975f,1.483f);
        var seam=new Geo();
        for(int i=0;i<52;i++){
            float z=-7.64f+i*.643f;
            for(int k=-1;k<=1;k+=2){
                if(k==1&&z>12&&z<22.5f)continue;
                V a=P(5.93f*k,0,z);
                seam.Rod(a,a+Y*6.79f+X*(.72f*k*Mathf.Sin(29.3f*i)),1.44f+.245f*Mathf.Sin(9*i),1.114f,Zinc(i*13),5);
            }
            if(i%3==0){
                V top=P(Mathf.Sin(i*23.4f)*3.2f,6.52f,z);
                g.Rod(top,top+P(.216f,-1.03f,0),.52f,0,Zinc(i),4);
            }
        }
        seam.Collider(s.root,"Выработка");
        g.Stamp(seam,V.zero,1,UnityEngine.Quaternion.identity);
        for(int j=0;j<7;j++){
            float z=-7.56f+5.23f*j;
            for(int k=-1;k<=1;k+=2){
                V a=P(k*4.186f,0,z);
                g.Box(a+Y*2.675f,P(.425f,5.35f,.48f),Timber(j*5));
                s.Block(a+Y*2.675f,P(.425f,5.35f,.48f));
                g.Bar(a+Y*3.761f,a+P(-1.741f*k,5.344f,0),.278f,.286f,Wood);
                for(int h=0;h<2;h++)g.Box(a+Y*(.235f+4.57f*h),P(.499f,.38f,.533f),Metal);
                if(k<0){
                    g.Bar(a+Y*2.771f,a+Y*2.771f+X*.927f,.143f,.125f,Gold);
                    Lamp(lit,a+Y*2.341f+X*.72f);
                    if(j>0)Cable(g,a+P(.18f,4.76f,-5.23f),a+P(.18f,4.76f,0),.753f,.069f);
                }
            }
            B(g,0,5.526f,z,9.752f,.507f,.62f,Board);
            B(lit,.65f,5.207f,z,2.536f,.133f,.204f,Hot);
        }
        for(int i=0;i<4;i++){
            float x=5.94f+4.123f*i;
            for(int k=-1;k<=1;k+=2){
                if(i==3&&k<0)continue; // the stair landing spans the east bay
                B(g,x,2.684f,17.236f+4.495f*k,.384f,5.37f,.391f,Board);
                s.Block(x,2.684f,17.236f+4.495f*k,.384f,5.37f,.391f);
            }
            B(g,x,5.482f,17.236f,.42f,.421f,9.882f,Wood);
            Lamp(lit,P(x,4.944f,17.236f));
        }

        for(int j=0;j<49;j++){
            float z=-19.5f+j*.867f;
            B(g,2.24f,.033f,z,2.525f,.097f,.297f,Timber(j),Ry(Mathf.Sin(j*31)*2.1f));
            Footing.Register(s.root,P(2.24f,.033f,z),P(2.525f,.097f,.297f),"wood",Ry(Mathf.Sin(j*31)*2.1f));
            if(j%2==0)for(int k=-1;k<=1;k+=2)
                B(g,2.24f+k*.896f,.094f,z,.129f,.095f,.138f,Metal);
        }
        for(int k=-1;k<=1;k+=2){
            B(g,2.24f+.738f*k,.115f,1.573f,.129f,.09f,42.982f,Silver);
            Footing.Register(s.root,P(2.24f+.738f*k,.115f,1.573f),P(.129f,.09f,42.982f),"metal");
            B(g,2.24f+1.215f*k,2.975f,20,.199f,5.967f,.293f,Rust);
        }
        B(g,2.24f,5.874f,20,3.429f,.43f,.353f,Gold);
        Sign(g,P(.1f,5.166f,-8.664f),"ШАХТА 7",6.223f,1.76f);
        Stripe(g,P(0,4.085f,-8.626f),12,.283f);
        Column(g,P(-4.46f,0,-8.741f),6.961f,.214f,Wood,7);
        Column(g,P(4.46f,0,-8.741f),6.961f,.214f,Wood,7);
        B(g,0,5.433f,-8.54f,9.44f,.646f,.318f,Creosote);
        Lamp(g,P(4.458f,6.95f,-8.73f),1.36f);Lamp(g,P(-4.458f,6.95f,-8.73f),1.36f);
        Crate(s,g,-3.725f,0,-14.5f,1.568f,8);Crate(s,g,-1.62f,0,-14.3f,.952f,-3);
        Crate(s,g,6.68f,0,19.36f,1.118f,3);
        StoneBed(g,P(-3,0,3.8f),1);

        var cart=new Geo();
        B(cart,0,.536f,0,1.953f,.229f,2.473f,Coal);
        for(int j=-1;j<=1;j+=2){
            B(cart,.939f*j,1.047f,0,.163f,1.141f,2.512f,Metal,Rz(-j*12));
            B(cart,0,1.042f,1.16f*j,2.061f,1.123f,.211f,Rust);
            B(cart,0,1.596f,1.16f*j,2.274f,.102f,.254f,Silver);
            for(int k=-1;k<=1;k+=2)
                cart.Rod(P(.627f*j,.313f,.841f*k),P(1.013f*j,.313f,.841f*k),.341f,.34f,Metal,9);
            cart.Bar(P(.781f*j,1.534f,0),P(.781f*j,5.8f,0),.068f,.068f,Coal);
        }
        Stripe(cart,P(0,1.022f,-1.284f),3,.249f);
        OreSeam(cart,Y*1.214f,.946f);
        s.motion=cart.Make(s.root,"Вагонетка у развилки");
        // The abandoned cart marks the turn into the east gallery.
        Sign(g,P(2.24f,3.41f,19.92f),"ЛИФТ",2.35f,.57f,Gold,Coal);
        for(int k=-1;k<=1;k+=2)g.Bar(P(3.21f,3.41f,19.737f),P(2.993f,3.41f+.173f*k,19.737f),.076f,.05f,Coal);
        for(int k=-1;k<=1;k+=2)B(g,2.24f+k*.72f,4.59f,20,.083f,2.456f,.087f,Metal);
        s.Block(2.24f,.796f,20,2.566f,1.592f,2.496f);
    }

    static void Tower(Site s,Geo g,Geo lit)
    {
        // Four tapering lattice legs. The braces start high enough to pass underneath.
        RelayCourt(s,g,lit);
        V center=Z*8;
        V Point(int side,float height){
            float reach=6.131f-5.447f*(height/53);
            return center+Y*height+Ry(90*side)*P(reach,0,reach);
        }
        for(int k=0;k<4;k++){
            V foot=Point(k,0);
            g.Box(foot+Y*.712f,P(1.36f,1.422f,1.369f),Slab);
            s.Block(foot+Y*2.116f,P(1.376f,4.232f,1.364f));
            V stake=center+Ry(k*90)*P(21,0,18);
            g.Box(stake+Y*.429f,P(1.8f,.897f,1.82f),Dull);
            g.Bar(stake+Y*.804f,Point(k,31.7f),.107f,.108f,Coal);
            for(int j=0;j<10;j++){
                float h=j*5.3f;
                V a=Point(k,h),b=Point(k+1,h),c=Point(k+1,h+5.3f),d=Point(k,h+5.3f);
                string color=j/2%2==0?"b24531":"ddd0b9";
                g.Bar(a,d,.42f,.42f,color);
                g.Bar(d,c,.318f,.34f,color);
                g.Box(d,P(.554f,.438f,.557f),Metal);
                if(j==0)continue;
                g.Bar(a,c,.196f,.177f,color);g.Bar(b,d,.183f,.193f,color);
                if(j==7||j==9)g.Ball(d+Y*.29f,V.one*.174f,Red,6,4);
            }
        }
        Column(g,center+Y*52,11,.191f,Silver);
        Column(g,center+Y*62.8f,.84f,.304f,Red);
        for(int k=0;k<8;k++){
            V p=center+Y*(54+k*1.012f);
            g.Bar(p-X*(2-.164f*k),p+X*(2-.164f*k),.164f,.156f,k%2==0?Rust:Bone);
        }
        for(int j=0;j<3;j++){
            V p=center+Y*(21.21f+j*10.6f);
            float w=4.686f-j*1.037f;
            g.Box(p,P(w*2,.213f,w*2),Metal);
            for(int k=0;k<4;k++){
                V a=p+Ry(90*k)*P(w,0,w),b=p+Ry(90*(k+1))*P(w,0,w);
                g.Bar(a+Y,b+Y,.123f,.118f,Gold);
                g.Bar(a,a+Y,.125f,.126f,Metal);
            }
        }
        // A freestanding parabolic receiving dish with a motorized azimuth stage.
        V mount=P(0,9.377f,8);
        B(g,0,5.41f,8,11.047f,.334f,11.1f,Metal);
        s.Floor(P(0,5.41f,8),P(11.047f,.334f,11.1f),"metal");
        Column(g,center+Y*5.52f,3.856f,.652f,Rust,10);
        Column(g,center+Y*8.112f,.526f,.78f,Metal,10);
        var dish=new Geo();
        V axis=Rx(24)*(-Z);
        V At(int i,float r)=>Rx(24)*(Rz(i*20)*X*r-Z*(r*r*.108f));
        for(int j=0;j<18;j++){
            V a=At(j,3.82f),b=At(j+1,3.82f),c=At(j+1,1.74f),d=At(j,1.74f);
            dish.Quad(a,b,c,d,j%2==0?"c0bdb4":"938e8b");
            dish.Tri(V.zero,c,d,"7a7880");
            dish.Bar(a,b,.104f,.104f,IronRim);
            dish.Bar(a,d,.043f,.043f,Metal);
            if(j%6==0)dish.Bar(a,axis*3.93f,.067f,.077f,Coal);
        }
        dish.Rod(axis*3.63f,axis*4.38f,.288f,.296f,Gold);
        dish.Rod(axis*4.38f,axis*4.52f,.178f,.177f,Red);
        s.motion=dish.Make(s.root,"Приёмная антенна");
        s.motion.localPosition=mount;
        // Walk-in radio hut, switchgear, field phone and open service platform.
        B(g,-10.51f,2.147f,-.932f,8.65f,4.29f,.314f,"535958");
        s.Block(-10.51f,2.147f,-.932f,8.65f,4.29f,.314f);
        for(int i=-1;i<=1;i+=2){
            float x=-10.51f+i*4.183f;
            B(g,x,2.18f,-5.133f,.326f,4.36f,8.35f,"505154");
            s.Block(x,2.18f,-5.133f,.326f,4.36f,8.35f);
            for(int j=0;j<12;j++)
                B(g,x+i*.161f,2.19f,-1.21f-j*.723f,.117f,4.34f,.192f,Silver);
        }
        B(g,-10.51f,4.42f,-5.09f,9.373f,.363f,9.393f,Zinc(3));
        s.Block(-10.51f,4.42f,-5.09f,9.373f,.363f,9.393f);
        B(g,-12.914f,2.141f,-9.173f,3.716f,4.296f,.287f,Dull);
        s.Block(-12.914f,2.141f,-9.173f,3.716f,4.296f,.287f);
        B(g,-12.914f,2.21f,-9.361f,2.784f,1.539f,.16f,Coal);
        B(g,-12.914f,2.21f,-9.454f,2.586f,1.36f,.063f,Amber);
        for(int i=-1;i<=1;i++)B(g,-12.914f+.68f*i,2.21f,-9.536f,.105f,1.41f,.112f,Metal);
        Sign(g,P(-8.92f,3.803f,-9.658f),"СВЯЗЬ",4.507f,1.07f,"334041");
        Lamp(g,P(-10.38f,3.892f,-5.63f));
        for(int j=0;j<3;j++){
            V a=P(-13.87f,1.21f,-4.342f-j*1.411f);
            g.Box(a,P(1.229f,2.46f,1.26f),Metal);
            s.Block(a,P(1.229f,2.46f,1.26f));
            for(int n=0;n<6;n++){
                V b=a+X*.636f+Y*(n*.302f-.417f);
                g.Box(b,P(.07f,.257f,1.089f),Coal);
                g.Box(b+X*.043f-Z*.224f,P(.048f,.098f,.29f),j==1?Red:Gold);
                lit.Box(b+X*.048f+Z*.235f,P(.065f,.115f,.37f),Mint);
            }
        }
        Ramp(s,g,P(10,0,-7.6f),P(10,5.612f,5.023f),2.271f,true);
        B(g,7.99f,5.435f,8.16f,6.331f,.311f,6.31f,Metal);
        s.Floor(P(7.99f,5.435f,8.16f),P(6.331f,.311f,6.31f),"metal");
        for(int k=0;k<2;k++){
            float x=10.386f-k*2.224f;
            B(g,x,2.656f,10.6f,.366f,5.32f,.353f,Rust);
            s.Block(x,2.656f,10.6f,.366f,5.32f,.353f);
        }
        Cable(g,P(-8,4.67f,-4),P(-5.4f,5.331f,2.371f),1.257f,.087f);
        Sign(g,P(0,5.127f,2.21f),"РЕТРАНСЛЯТОР",9.36f,1.25f);
        B(lit,0,4.341f,2.172f,8.756f,.125f,.156f,Amber);
        B(lit,0,53.01f,8,3.395f,.24f,3.395f,Red);
        Lamp(g,P(4.65f,4.727f,2.872f),1.411f);
        Crate(s,g,-3.5f,0,10.884f,1.476f,17);
        Crate(s,g,8.11f,0,13.22f,1.214f,-5);
    }
    const string IronRim="634e54";
}
