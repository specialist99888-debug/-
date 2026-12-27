using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    static void Sawmill(Site s,Geo g,Geo lit)
    {
        Transform original=new GameObject("Старая лесопилка").transform;
        original.SetParent(s.root,false);
        original.localPosition=P(5-9.588f,0,9-55);
        Structures.Mill(original);

        // Timber stock and stands flank the entrance sight line.
        for(int i=0;i<4;i++){
            float x=i%2==0?-17:16,z=i<2?-10:11;
            Structures.DepotLogs(g,P(x,.09f,z),4,.39f,10,false);
            s.Block(x,1.34f,z,3.15f,2.7f,9.9f);
            for(int j=-1;j<=1;j+=2){
                for(int k=-1;k<=1;k+=2){
                    B(g,x+j*1.65f,1.17f,z+3.1f*k,.24f,2.54f,.325f,Creosote);
                    B(g,x+j*1.65f,2.23f,z+3.1f*k,.253f,.235f,.35f,Gold);
                }
            }
        }
        // Open-sided lean-to with a second, working circular saw and rollers.
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<2;j++){
                float x=-7.65f+5.76f*i,z=-1.52f+6.85f*j,h=5.24f+.92f*j;
                B(g,x,h*.5f,z,.3f,h,.31f,Board);
                B(g,x,.45f,z,.427f,.9f,.456f,Dull);
                s.Block(x,2.5f,z,.37f,5,.37f);
                g.Bar(P(x,h-1.42f,z),P(x-i*1.58f,h-.2f,z),.17f,.22f,Wood);
            }
            g.Bar(P(-7.65f+5.76f*i,4.936f,-2.14f),P(-7.65f+5.76f*i,6.03f,5.75f),.34f,.4f,Creosote);
        }
        for(int i=0;i<18;i++){
            float x=-14+i*.74f;
            B(g,x,5.854f,1.84f,.725f,.146f,8.4f,Zinc(i),Rx(-7.65f));
            B(g,x-.353f,5.913f,1.84f,.056f,.16f,8.45f,Metal,Rx(-7.65f));
        }
        B(g,-7.65f,4.988f,-1.62f,13.43f,.38f,.46f,Board);
        Lamp(g,P(-11.25f,4.452f,-1.62f),1.2f);
        Sign(g,P(-7,4.66f,-1.95f),"ЦЕХ 2",3.42f,.93f);
        B(g,-7.3f,.983f,1.94f,10.43f,.401f,1.475f,Metal);
        s.Block(-7.3f,.642f,1.94f,10.52f,1.28f,1.51f);
        for(int j=0;j<5;j++){
            float x=-12.16f+j*2.35f;
            B(g,x,.4f,1.94f,.318f,.9f,1.3f,Rust);
            B(g,x,.1f,1.94f,.467f,.2f,1.59f,Coal);
        }
        for(int j=0;j<22;j++){
            float x=-12.2f+.47f*j;
            g.Rod(P(x,1.24f,1.34f),P(x,1.24f,2.54f),.131f,.131f,Silver,7);
            g.Rod(P(x,1.06f,1.089f),P(x,1.06f,1.213f),.072f,.071f,Coal,6);
        }
        Stripe(g,P(-6.07f,.987f,1.172f),7,.246f);
        var blade=new Geo();
        blade.Rod(Z*.11f,-Z*.11f,1.351f,1.351f,"a39081",32);
        blade.Rod(-Z*.109f,-Z*.127f,1.16f,1.16f,"71646a",32);
        for(int i=0;i<32;i++){
            var q=Rz(11.25f*i);
            V a=q*P(-.12f,1.302f,-.1f),b=q*P(.132f,1.302f,-.1f),c=q*P(.138f,1.56f,-.1f);
            blade.Tri(a,c,b,i%2==0?"c9bfb7":"9a8b86");
            blade.Quad(a,c,c+Z*.2f,a+Z*.2f,Silver);
            blade.Quad(b,c,c+Z*.2f,b+Z*.2f,Metal);
            if(i%4==0){
                V off=q*Y*.887f;
                blade.Rod(off-Z*.12f,off-Z*.14f,.134f,.136f,Coal);
            }
        }
        blade.Rod(-Z*.127f,-Z*.245f,.341f,.326f,Gold);
        blade.Rod(-Z*.245f,-Z*.348f,.171f,.168f,Coal,6);
        s.motion=blade.Make(s.root,"Дисковая пила");
        s.motion.localPosition=P(-6.02f,1.684f,1.583f);
        s.Block(-6,1.84f,1.59f,2.73f,2.47f,.4f);
        // Sawdust already on the ground is distinct from the spray during cutting.
        var chips=new System.Random(184);
        for(int i=0;i<123;i++){
            float r=(float)chips.NextDouble(),theta=i*2.39996f;
            V a=P(-5.31f+Mathf.Sin(theta)*1.44f*r,.009f,1.08f-Mathf.Abs(Mathf.Cos(theta))*1.09f*r);
            g.Box(a,P(.026f+.041f*r,.017f,.078f),i%4==0?"cb9160":"a87247",Ry(61*i));
        }
        for(int i=0;i<12;i++)
            B(g,8.54f,.09f+i*.155f,-11.2f,6.33f,.137f,1.77f,Timber(i),Ry(Mathf.Sin(i)*3));
        s.Block(8.54f,.92f,-11.2f,6.35f,1.9f,1.8f);
        Crate(s,g,-3.3f,0,-12.1f,1.6f,12);
        Crate(s,g,-2.4f,0,-10.7f,.95f,-6);
        Crate(s,g,13.8f,0,-2.2f,1.21f,-8);
        Cable(g,P(-13.44f,5.2f,-1.53f),P(-6.05f,2.42f,-8.65f),1.2f);
        Column(g,P(-6.05f,0,-8.65f),2.52f,.078f,Coal);
        Cable(g,P(-1.88f,5.2f,-1.53f),P(4.6f,8.6f,5),.9f);
        B(lit,-7.65f,4.753f,-1.58f,8.15f,.082f,.146f,Amber);
        // A lane below the saw and stairs to a view over the yard.
        Ramp(s,g,P(13.51f,0,-8),P(13.51f,3.8f,4.75f),2.08f,false);
        B(g,13.54f,3.619f,8.59f,2.116f,.36f,7.764f,Board);
        s.Floor(P(13.54f,3.619f,8.59f),P(2.116f,.36f,7.764f),"wood");
        for(int j=0;j<3;j++)
            B(g,13.97f,1.81f,5.11f+j*3.2f,.34f,3.62f,.34f,Creosote);
        s.Block(13.97f,1.81f,8.31f,.34f,3.62f,6.72f);
        s.Block(5,5.92f,11.02f,12.08f,4.46f,4.88f);
        s.Block(5,5.34f,5.68f,5.36f,3.14f,.59f);
    }

    static void Boardwalk(Site s,Geo g,V start,V stop,float width)
    {
        V dir=(stop-start).normalized;
        var q=Quaternion.LookRotation(dir,Y);
        float len=(stop-start).magnitude;
        int n=Mathf.CeilToInt(len/.422f);
        for(int i=0;i<n;i++){
            V center=V.Lerp(start,stop,(i+.5f)/n);
            g.Box(center+Y*.194f,P(width+.052f*Mathf.Sin(65*i),.152f,len/n-.024f),Timber(37*i),q);
        }
        V mid=(start+stop)*.5f+Y*.142f;
        s.Floor(mid,P(Mathf.Abs(dir.x)>.5f?len:width,.256f,Mathf.Abs(dir.x)>.5f?width:len),"wood");
        for(int k=-1;k<=1;k+=2){
            V offset=q*X*k*(width*.5f-.177f);
            g.Bar(start+offset+Y*.107f,stop+offset+Y*.107f,.19f,.17f,Creosote);
            for(int j=0;j<n;j+=7)Column(g,start+offset+dir*(len*j/n),.293f,.092f,Creosote,6);
        }
    }

    // Raised boards, flood stains and equipment survive when a sample
    // has been cut. Keep the centre clear for the battery and a second worker.
    static void WaterHouse(Geo g,float x,float z,bool bell){
        void Part(float a,float b,float c,float w,float h,float d,string tint,Quaternion q=default)
            =>g.Box(P(x+a,b,z+c),P(w,h,d),tint,q);
        for(int i=0;i<17;i++){
            float a=-3.52f+i*.44f;
            Part(a,.269f,0,.427f,.012f,7.53f,i%5==1?"72493a":i%3==0?"684337":"7c523e");
            Part(a,2.1f,3.748f,.427f,3.87f,.074f,Timber(i*17+2));
            Part(a,.74f,3.703f,.429f,.969f+.134f*Mathf.Sin(3.21f*i),.027f,i%2==0?"46373a":"423335");
        }
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<13;j++)
                Part(side*3.674f,.373f+j*.296f,0,.066f,.285f,7.59f,j<3?"48333a":Timber(j*7+side));
            for(int j=-1;j<=1;j++){
                Part(side*3.551f,2.13f,j*3.52f,.176f,4.26f,.194f,Creosote);
                Part(side*3.56f,.598f,j*3.52f,.214f,.636f,.244f,Zinc(3));
            }
            Part(side*2.15f,3.685f,3.471f,2.75f,.192f,.22f,Creosote);
            g.Bar(P(x+side*3.48f,2.49f,z+3.475f),P(x+side*2.16f,3.68f,z+3.475f),.164f,.19f,Wood);
            // Slatted daylight through the windows and two storm battens.
            float u=side*3.611f;
            Part(u,2.04f,-.41f,.092f,1.79f,2.067f,Coal);
            for(int j=-1;j<=1;j+=2){
                for(int k=-1;k<=1;k+=2)
                    Part(u-side*.071f,2.036f+j*.398f,-.41f+k*.478f,.059f,.698f,.825f,j<0?"445158":"57767b");
                Part(u-side*.11f,2.04f+j*.895f,-.41f,.216f,.141f,2.271f,Creosote);
                g.Bar(P(x+u-side*.183f,1.575f+.258f*j,z-1.534f),P(x+u-side*.183f,2.14f+.286f*j,z+.766f),.065f,.215f,Timber(j+17));
            }
        }
        Part(0,3.944f,1.68f,7.412f,.264f,.247f,Creosote);
        Part(0,3.944f,-1.89f,7.412f,.264f,.247f,Creosote);
        Part(0,.37f,3.55f,7.107f,.19f,.15f,Creosote);
        Part(0,2.094f,3.544f,1.438f,1.586f,.05f,Creosote);
        Part(0,2.094f,3.51f,1.351f,1.484f,.04f,"433336");
        // Dock clock, an old map or the quarantine roster.
        if(bell){
            V middle=P(x,2.044f,z+3.41f);
            g.Rod(middle,middle-Z*.07f,.65f,.651f,Gold,16);
            g.Rod(middle-Z*.07f,middle-Z*.096f,.585f,.585f,Bone,16);
            V pivot=middle-Z*.111f;
            for(int j=0;j<12;j++)g.Bar(pivot+Rz(j*30)*Y*.415f,pivot+Rz(j*30)*Y*.53f,.026f,.024f,Tar);
            g.Bar(pivot,pivot+P(-.17f,.36f,0),.044f,.054f,Tar);
            g.Bar(pivot,pivot+P(.21f,.09f,0),.053f,.061f,Tar);
        }else{
            for(int i=0;i<4;i++){
                float a=(i%2-.5f)*.585f,h=2.06f+i/2*.634f-.324f;
                Part(a,h,3.478f,.497f,.573f,.017f,i==0?"c89c6e":"cbbb96",Rz(i*5-7));
                Part(a,h+.22f,3.453f,.056f,.048f,.031f,Rust);
                for(int j=0;j<4;j++)Part(a-.038f,h+.094f-j*.081f,3.462f,.308f+i*.026f,.022f,.008f,Creosote);
            }
        }
        // Counter props touch the existing table tops at 1.10 m.
        float shelf=x>0?1:-1;
        Part(2.26f*shelf,1.368f,2.94f,1.12f,.539f,.511f,Metal);
        Part(2.26f*shelf,1.667f,2.94f,1.16f,.076f,.558f,Zinc(4));
        for(int i=-1;i<=1;i+=2)Part(2.26f*shelf+.364f*i,1.528f,2.676f,.096f,.194f,.04f,Gold);
        Part(-2.234f*shelf,1.115f,2.708f,.68f,.024f,.431f,Bone,Ry(14));
        for(int j=0;j<4;j++)Part(-2.23f*shelf,1.139f,2.614f+j*.053f,.41f,.008f,.009f,Board,Ry(14));
        for(int j=0;j<3;j++){
            V foot=P(x-(1.85f+.216f*j)*shelf,1.101f,z+3.103f);
            Column(g,foot,.268f,.098f,j%2==0?"485c4c":"9b5137",8);
            Column(g,foot+Y*.133f,.077f,.102f,Bone);
            Column(g,foot+Y*.26f,.115f,.047f,Tar);
        }
        V ring=P(x-2.21f*shelf,2.604f,z+3.49f);
        for(int j=0;j<20;j++){
            V a=ring+Rz(j*18)*X*.5f,b=ring+Rz((j+1)*18)*X*.5f;
            g.Rod(a,b,.119f,.119f,j%5<=1?Bone:"ca4c26",7);
        }
        Part(2.204f*shelf,2.14f,3.335f,1.814f,.109f,.552f,Wood);
        for(int i=-1;i<=1;i+=2)Part(2.204f*shelf+i*.65f,1.965f,3.429f,.085f,.304f,.294f,Creosote);
        for(int j=0;j<4;j++){
            V foot=P(x+(1.576f+j*.371f)*shelf,2.195f,z+3.344f);
            Column(g,foot,.338f,.132f,j%2==0?Rust:Metal);
            Column(g,foot+Y*.218f,.059f,.135f,Gold);
            Column(g,foot+Y*.325f,.05f,.148f,Tar);
        }
    }

    static void Cottage(Site s,Geo g,Geo lit,float x,float z,bool bell=false)
    {
        float eave=bell?6.83f:4.22f;
        B(g,x,.153f,z,8.224f,.234f,8.24f,Board);s.Floor(P(x,.143f,z),P(8.224f,.254f,8.24f),"wood");
        B(g,x,eave*.5f,z+3.89f,8,eave,.21f,Creosote);
        s.Block(x,eave*.5f,z+3.89f,8,eave,.22f);
        for(int side=-1;side<=1;side+=2){
            float a=x+side*3.84f,b=x+side*2.57f;
            B(g,a,eave*.5f,z,.268f,eave,8.05f,Board);
            s.Block(a,eave*.5f,z,.27f,eave,8.05f);
            B(g,b,eave*.5f,z-3.877f,2.73f,eave,.18f,Creosote);
            s.Block(b,eave*.5f,z-3.877f,2.77f,eave,.22f);
            for(int j=0;j<14;j++){
                B(g,b,(j+.51f)*eave/14,z-4.002f,2.745f,eave/14-.019f,.129f,Timber(j*13));
                if(j%2==0)B(g,a+side*.141f,(j+.51f)*eave/14,z,.072f,eave/14-.017f,8.19f,Timber(j*17));
            }
            B(g,a,eave*.5f,z-4.018f,.35f,eave,.36f,Creosote);
            B(g,x+side*1.21f,1.544f,z-4.044f,.201f,3.175f,.227f,Wood);
            B(g,b,1.859f,z-4.073f,1.731f,1.48f,.119f,Coal);
            B(g,b,1.859f,z-4.139f,1.555f,1.309f,.038f,"293542");
            B(lit,b,1.859f,z-4.171f,1.555f,1.309f,.029f,Amber);
            B(g,b,1.859f,z-4.196f,.103f,1.312f,.072f,Creosote);
            B(g,b,1.859f,z-4.202f,1.579f,.105f,.071f,Creosote);
            B(g,b,1.146f,z-4.177f,1.989f,.155f,.341f,Wood);
            if(side==1)B(g,b,1.902f,z-4.273f,2.398f,.247f,.11f,Wood,Rz(-24));
            B(g,x+side*2.214f,eave+1.314f,z,5.43f,.284f,9.26f,Metal,Rz(-side*31));
            for(int j=0;j<10;j++)
                B(g,x+side*2.24f,eave+1.488f,z-4.48f+j*.97f,5.52f,.12f,.117f,Silver,Rz(-side*31));
            g.Bar(P(x+side*4.68f,eave-.144f,z-4.63f),P(x,eave+2.72f,z-4.63f),.3f,.27f,Wood);
            g.Tri(P(x-4,eave,z+side*3.91f),P(x,eave+2.677f,z+side*3.91f),P(x+4,eave,z+side*3.91f),Board);
            B(g,x+side*2.28f,1.02f,z+2.8f,1.73f,.16f,.93f,Wood);
            s.Block(x+side*2.28f,.61f,z+2.8f,1.73f,1.07f,.93f);
            for(int k=-1;k<=1;k+=2)B(g,x+side*2.28f+k*.626f,.628f,z+2.8f,.14f,.736f,.39f,Board);
        }
        B(g,x,(eave+3.07f)*.5f,z-3.902f,2.58f,eave-3.07f,.23f,Board);
        B(g,x,3.06f,z-4.041f,2.72f,.24f,.27f,Creosote);
        B(g,x,3.35f,z+3.68f,3.4f,.12f,.19f,Wood);
        var hook=PierLight(x,z);
        g.Bar(hook+Y*1.296f,hook+Y*.226f,.047f,.045f,Coal);
        Lamp(g,hook,.76f);
        B(g,hook.x,3.407f,z+2.804f,.128f,.131f,1.774f,Wood);
        WaterHouse(g,x,z,bell);
        if(!bell){
            B(g,x+2.88f,5.84f,z+1.84f,.79f,5,.85f,Rust);
            B(g,x+2.88f,8.27f,z+1.84f,.94f,.252f,.969f,Metal);
            return;
        }
        Sign(g,P(x,4.62f,z-4.18f),"ПАРОМ",4.66f,1.03f);
        B(g,x,10,z,3.105f,3.23f,3.095f,Board);
        B(g,x,11.55f,z,4.186f,.41f,4.151f,Creosote);
        for(int j=0;j<4;j++){
            var d=Ry(45+j*90)*X*1.926f;
            Column(g,P(x,11.7f,z)+d,3.28f,.133f,Wood,5);
            g.Tri(P(x,14.95f,z)+d*1.42f,P(x,14.95f,z)+Ry(90)*d*1.42f,P(x,20.44f,z),j%2==1?"594349":"764432");
        }
        g.Rod(P(x,12.44f,z),P(x,13.66f,z),.858f,.439f,Gold,13);
        Column(g,P(x,13.63f,z),1.42f,.119f,Creosote);
        g.Ball(P(x,12.29f,z),V.one*.29f,Dull);
        g.Ball(P(x,20.58f,z),V.one*.237f,Bone);
    }

    // Side bays have their own load-bearing piles. The service face is reached from
    // the south, so the lever, approach and cable all follow the same survey point.
    static void SwitchBay(Site s,Geo g,int index,V feed)
    {
        V p=Station(1,index);
        float x=p.x,z=p.z;
        const float span=3.22f;
        Boardwalk(s,g,P(x,0,z-3.07f),P(x,0,z+.91f),span);
        for(int side=-1;side<=1;side+=2){
            float a=x+side*1.35f;
            Column(g,P(a,-1.34f,z+.66f),4.56f,.157f,Creosote);
            Column(g,P(a,-1.24f,z-2.89f),side>0?2.74f:1.55f,.15f,Board);
            B(g,a,2.875f,z-.28f,.176f,.212f,2.32f,Wood);
            g.Bar(P(a,2.16f,z+.63f),P(a,2.85f,z-.58f),.14f,.18f,Timber(4));
            B(g,a,1.3f,z+.66f,.32f,.18f,.33f,Gold);
            s.Block(a,1.69f,z+.66f,.31f,2.84f,.31f);
        }
        for(int i=0;i<7;i++)B(g,x,.52f+i*.331f,z+.597f,2.65f,.316f,.12f,Timber(i+1));
        B(g,x,3.126f,z-.319f,3.35f,.131f,2.43f,Metal,Rx(-6));
        for(int j=-7;j<=7;j++)B(g,x+j*.22f,3.194f,z-.319f,.061f,.081f,2.426f,Zinc(j),Rx(-6));
        B(g,x,2.924f,z-1.511f,3.361f,.155f,.176f,Rust);
        g.Bar(P(x+1.35f,1.34f,z-2.89f),P(x+1.35f,1.34f,z+.66f),.11f,.132f,Wood);
        s.Block(x+1.35f,.83f,z-1.10f,.23f,1.14f,3.71f);
        s.Block(x,1.466f,z+.622f,2.68f,2.39f,.17f);
        V pole=P(x+1.35f,0,z+.66f);
        Column(g,pole+Y*3.202f,1.161f,.111f,Creosote);
        Column(g,pole+Y*4.299f,.158f,.164f,Bone);
        Cable(g,feed,pole+Y*4.377f,index==0?.64f:1.32f);
        Lamp(g,P(x-1.137f,2.473f,z-1.18f),.83f);
        B(g,x-1.137f,2.759f,z-1.18f,.054f,.252f,.054f,Coal);
        for(int i=0;i<2;i++){
            float a=x+.857f+i*.156f;
            g.Bar(P(a,1.523f,z+.082f),P(a,.294f,z+.082f),.081f,.077f,i==0?Metal:Gold);
            g.Bar(P(a,1.523f,z+.082f),P(x+.665f,1.523f,z+.082f),.085f,.078f,Coal);
        }
    }

    static readonly V Berth=P(-6.3f,.23f,-6.2f);
    static void Village(Site s,Geo g,Geo lit)
    {
        Boardwalk(s,g,P(0,0,-32),P(0,0,14.89f),4.15f);
        Boardwalk(s,g,P(2.07f,0,-3),P(21,0,-3),3.7f);
        Boardwalk(s,g,P(-14,0,-3),P(-2.07f,0,-3),3.7f);
        Boardwalk(s,g,P(14,0,-1.15f),P(14,0,7.927f),3.64f);
        Boardwalk(s,g,P(-14,0,-1.15f),P(-14,0,1.37f),3.64f);
        SwitchBay(s,g,0,P(2.287f,4.65f,-7.08f));
        SwitchBay(s,g,1,P(-2.287f,4.65f,1.38f));
        Cottage(s,g,lit,-14,5.48f);Cottage(s,g,lit,14,12);
        Cottage(s,g,lit,0,19,true);
        // Fungal beds stay visibly damp after the fruiting bodies have been cut.
        for(int i=0;i<3;i+=2){
            V rot=Loot(1,i);
            g.Ball(rot,P(.958f,.017f,.528f),"3c3129",9,4);
            for(int j=0;j<12;j++){
                V a=rot+P(.774f*Mathf.Sin(j*12.23f),.009f,.35f*Mathf.Cos(j*12.23f));
                g.Ball(a,P(.174f,.037f,.11f),j%3==0?"434520":"393625",6,4,Ry(j*14));
                g.Bar(a,a+P(.148f*Mathf.Sin(j),.067f+.077f*Mathf.Cos(j*24),.135f),.065f,.042f,j%4==0?Board:"4b572b");
            }
        }
        for(int i=0;i<5;i++){
            float x=i==2?2.287f:-2.287f,z=-24+i*8.46f;
            Column(g,P(x,0,z),4.715f,.129f,Creosote);
            B(g,x,4.447f,z,2.093f,.184f,.191f,Board);
            B(g,x,1.05f,z,.313f,.32f,.305f,Gold);
            if(i>0)Cable(g,P(i==3?2.287f:-2.287f,4.65f,z-8.46f),P(x,4.65f,z),1.025f,.057f);
            Lamp(i%2==0?g:lit,P(x-Mathf.Sign(x)*.742f,4,z));
        }
        for(int k=-1;k<=1;k+=2){
            for(int j=0;j<7;j++){
                float z=-27+j*3.24f;
                V foot=P(k*2,.132f,z);
                Column(g,foot,1.47f,.133f,Creosote);
                if(j<6&&(k<0||j!=4))Cable(g,foot+1.24f*Y,foot+1.24f*Y+3.24f*Z,.34f,.085f);
            }
            // Half-submerged attics and chimneys protrude beyond the jetty.
            for(int j=0;j<3;j++){
                // The north roofs must clear the back wall AND the far bench in the eastern house.
                V a=P(k*(j==1?29:15),.137f,j==2?25.36f:j==1?.69f:-18);
                var wreck=new Geo();
                for(int i=-1;i<=1;i+=2){
                    V pitch=a+X*i*2.053f+Y*1.23f;
                    wreck.Box(pitch,P(5.47f,.201f,9.683f),Zinc(j*2+i),Rz(-32*i));
                    for(int n=0;n<10;n++)
                        g.Box(pitch+Z*(n*1.047f-4.7f)+Y*.125f,P(5.451f,.096f,.089f),n%3==0?Rust:Metal,Rz(-32*i));
                    var ridge=a+4.69f*Z*i;
                    wreck.Tri(ridge-4.195f*X*i,ridge+4.195f*X*i,ridge+2.54f*Y,Board);
                    g.Box(ridge+Y*.993f+Z*i*.037f,P(1.37f,1.536f,.138f),Creosote);
                    for(int n=0;n<4;n++)
                        g.Box(ridge+P(n%2==0?-.293f:.293f,n<2?.654f:1.324f,i*.119f),P(.505f,.585f,.042f),"293440");
                    g.Box(ridge+Y*1.131f+Z*i*.175f,P(1.86f,.213f,.087f),Wood,Rz(21));
                }
                g.Box(a+Y*2.589f,P(.43f,.253f,9.85f),Creosote);
                wreck.Box(a+P(2.36f,2.027f,2.03f),P(.76f,4.1f,.768f),Rust);
                g.Box(a+P(2.36f,3.98f,2.03f),P(.975f,.243f,.992f),Metal);
                wreck.Collider(s.root,"Затонувшая крыша");
                wreck.Make(s.root,"Затонувшая крыша");
            }
        }
        var boat=new Geo();
        for(int k=-1;k<=1;k+=2){
            V a=P(k*.95f,0,-1.82f),b=P(k*.95f,0,1.44f),c=P(0,0,2.68f);
            boat.Bar(a,b,.12f,.74f,Wood);boat.Bar(b,c,.12f,.734f,Wood);
            boat.Bar(a+Y*.4f,b+Y*.4f,.21f,.136f,Creosote);
            boat.Bar(b+Y*.4f,c+Y*.4f,.214f,.137f,Creosote);
            B(boat,0,.219f,k*.855f,1.86f,.13f,.375f,Board);
        }
        B(boat,0,0,-1.82f,1.93f,.75f,.15f,Board);B(boat,0,-.165f,-.11f,1.9f,.12f,3.4f,Board);
        // A flat bow and short angled plank seal the gap under the front seat.
        boat.Tri(P(-.94f,-.161f,1.424f),P(0,-.157f,2.659f),P(.94f,-.161f,1.424f),Wood);
        for(int j=0;j<10;j++)B(boat,0,-.08f,-1.56f+j*.296f,1.754f,.069f,.277f,Timber(j*13));
        for(int k=-1;k<=1;k+=2){
            for(int j=0;j<3;j++){
                B(boat,k*.833f,.061f,-1.408f+j*1.226f,.11f,.634f,.106f,Creosote);
                B(boat,k*.845f,.374f,-1.408f+j*1.226f,.215f,.062f,.172f,Metal);
            }
            B(boat,k*1.014f,.22f,-.19f,.032f,.072f,3.22f,Gold);
        }
        // The oar lies across both seats, inside the gunwales.
        boat.Rod(P(.462f,.341f,1.363f),P(-.236f,.341f,-.865f),.046f,.054f,Gold,8);
        boat.Bar(P(-.227f,.345f,-.82f),P(-.422f,.345f,-1.447f),.216f,.093f,Wood);
        boat.Bar(P(-.323f,.345f,-1.102f),P(-.388f,.345f,-1.31f),.222f,.098f,Gold);
        boat.Rod(P(.434f,.341f,1.271f),P(.516f,.341f,1.519f),.06f,.06f,Creosote,7);
        var hull=new GameObject("Швартовка").transform;
        hull.SetParent(s.root,false);hull.localPosition=Berth;hull.localRotation=Ry(-23);
        void Hull(V at,V size){
            var box=hull.gameObject.AddComponent<BoxCollider>();box.center=at;box.size=size;
            Footing.Register(hull,at,size,"wood");
        }
        Hull(P(0,-.059f,-.143f),P(1.94f,.217f,3.32f));
        Hull(P(0,.122f,1.559f),P(1.41f,.531f,.984f));
        for(int k=-1;k<=1;k+=2){
            Hull(P(.94f*k,.14f,-.19f),P(.198f,.598f,3.267f));
            Hull(P(0,.128f,k*.855f),P(1.81f,.325f,.374f));
        }
        Hull(P(0,.042f,-1.82f),P(1.947f,.703f,.16f));
        V tie=P(-7.59f,.57f,-4.732f);
        Column(g,tie-Y*1.53f,1.883f,.083f,Wood,8);
        Cable(g,tie+Y*.23f,Berth+Ry(-23)*P(0,.415f,2.666f),.125f,.033f);
        s.motion=boat.Make(s.root,"Лодка на привязи");
        Sign(g,P(0,3.16f,-23.948f),"ПРИСТАНЬ",5.68f,1.018f,Board);
        for(int k=-1;k<=1;k+=2)Column(g,P(2.724f*k,0,-23.948f),3.467f,.15f,Creosote);
        for(int j=0;j<65;j++){
            V p=P(Mathf.Sin(j*.455f)*6+(j%2==0?9:-9),.145f,Mathf.Sin(j*76)*14);
            Column(g,p,.014f,.125f+(j%9)*.026f,j%2==0?"4c6e4a":"577453",6);
        }
        Crate(s,g,1.26f,.27f,7,1.1f,17);
        Crate(s,g,-8,.27f,-2,1.24f,-7);
    }
}
