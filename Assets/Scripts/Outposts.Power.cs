using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    static void Laboratory(Site s,Geo g,Geo lit)
    {
        ServiceWall(s,g,lit);
        const string Enamel="a0a9a0",Tile="63747c",Steel="3f4a54";
        // Closed clean rooms surround a walkable two-door decontamination corridor.
        void Wall(float x,float z,float w,float d){
            B(g,x,3.396f,z,w,6.83f,d,Tile);
            B(g,x,.4f,z,w+.104f,.82f,d+.106f,Steel);
            B(g,x,1.52f,z,w+.08f,.276f,d+.08f,Gold);
            s.Block(x,3.4f,z,w+.084f,6.85f,d+.086f);
        }
        Wall(0,18,28,.46f);
        for(int k=-1;k<=1;k+=2){
            Wall(14*k,2.1f,.49f,32.19f);
            Wall(8.167f*k,-13.93f,11.729f,.54f);
            Wall(5.183f*k,-10.65f,.4f,6.22f);
            Wall(10.03f*k,-7.479f,8.118f,.42f);
            Wall(11.9f*k,7.46f,4.114f,.267f);
            for(int j=0;j<7;j++){
                B(g,13.61f*k,3.355f,-12.84f+4.82f*j,.408f,6.81f,.471f,Steel);
                B(g,14.48f*k,3.41f,-12.84f+4.82f*j,.627f,7.02f,.607f,Steel);
                B(g,14.81f*k,3.57f,-12.84f+4.82f*j,.115f,4.6f,.214f,Enamel);
            }
            for(int j=0;j<4;j++){
                float x=(3.998f+2.771f*j)*k;
                B(g,x,3.31f,-14.368f,2.047f,1.74f,.416f,Steel);
                B(g,x,3.31f,-14.595f,1.826f,1.462f,.068f,Coal);
                // Smoked safety glass, blinds and a narrow backlight. No entire
                // pane of the facade is an HDR lamp, even with the lab powered.
                var pane=j==1?lit:g;
                B(g,x,3.31f,-14.632f,1.695f,1.286f,.036f,"294451");
                B(pane,x,3.392f,-14.654f,1.676f,1.111f,.019f,j==3?"4d7a80":"!437e81");
                B(pane,x,3.897f,-14.683f,1.519f,.063f,.038f,j==3?"5b8288":"!63bba7");
                for(int l=0;l<3;l++)B(g,x,3.751f-.119f*l,-14.699f,1.69f,.038f,.072f,Metal);
                B(g,x,3.31f,-14.713f,.086f,1.298f,.109f,Metal);
                B(g,x,2.682f,-14.709f,1.839f,.118f,.276f,Steel);
                B(g,x+.397f*k,3.039f,-14.687f,.28f,.381f,.03f,Coal);
                B(g,x+.413f*k,3.274f,-14.692f,.067f,.168f,.043f,Coal);
            }
            B(g,2.294f*k,2.433f,-14.549f,.46f,4.892f,.649f,Coal);
            B(g,2.289f*k,2.96f,-14.89f,.173f,2.686f,.129f,Red);
            B(g,2.281f*k,2.3f,-7.592f,.393f,4.622f,.781f,Steel);
            s.Block(2.281f*k,2.3f,-7.592f,.393f,4.622f,.781f);
            B(g,2.06f*k,2.339f,-7.592f,.1f,3.218f,.197f,Mint);
            B(g,4.072f*k,5.872f,2,.334f,.43f,31,Coal);
            g.Rod(P(4.076f*k,5.571f,-12),P(4.076f*k,5.571f,16),.251f,.251f,"b07235",8);
            for(int j=0;j<7;j++){
                float z=-11.86f+j*4.4f;
                B(g,k*3.188f,6.02f,z,5.986f,.622f,.521f,Steel);
                B(g,k*2.319f,5.678f,z,2.27f,.096f,.32f,Coal);
                B(j%2==0?g:lit,k*2.319f,5.62f,z,2.026f,.036f,.227f,j%2==0?"!99dbe7":Mint);
            }
            // Perimeter wire with warning rails and checkpoint entrance.
            B(g,10.76f*k,1.288f,-22,14.43f,.207f,.193f,Metal);
            s.Block(10.76f*k,1.288f,-22,14.43f,2.946f,.193f);
            for(int j=0;j<5;j++){
                V a=P(k*(3.52f+j*3.603f),0,-22);
                Column(g,a,3.24f,.117f,Metal,6);
                g.Bar(a+Y*2.66f,a+P(0,3.25f,-.486f),.093f,.091f,Metal);
                if(j==4)continue;
                V step=X*k*3.603f;
                for(int h=0;h<3;h++){
                    V off=Y*(h==0?.23f:h==1?2.611f:3.202f);
                    if(h==2)off-=Z*.465f;
                    g.Bar(a+off,a+off+step,.053f,.052f,Coal);
                }
                for(int h=0;h<7;h++)
                    g.Bar(a+step*(h/7f)+Y*.23f,a+step*((h+1)/7f)+Y*2.59f,.034f,.036f,Metal);
            }
            B(g,3.54f*k,1.59f,-22,.326f,3.2f,.353f,Gold);
            Lamp(g,P(3.54f*k,3.478f,-22));
        }
        B(g,0,6.702f,2,29.03f,.625f,33.092f,Steel);
        s.Block(0,6.702f,2,29.03f,.625f,33.092f);
        B(g,0,5.54f,-13.936f,4.7f,2.645f,.64f,Enamel);
        B(g,0,4.562f,-7.617f,5.29f,.456f,.731f,Metal);
        Sign(g,P(0,5.694f,-14.586f),"КАРАНТИН",9.043f,1.582f,"93362b");
        Stripe(g,P(0,4.332f,-14.771f),9,.256f);
        for(int j=0;j<3;j++){
            V foot=P(6.136f+j*2.705f,7,9.174f);
            float h=4.606f+j*2.192f;
            Column(g,foot,h,.852f,Steel,12);
            for(int k=0;k<4;k++)Column(g,foot+Y*((h-.45f)*k/3),.433f,.906f,k%2==0?Silver:Rust,12);
        }
        B(g,-6.517f,8.799f,8,11.02f,4.112f,10,Tile);
        B(g,-6.517f,10.99f,8,11.57f,.476f,10.51f,Steel);
        for(int j=0;j<6;j++){
            B(g,-10.872f+j*1.736f,9.353f,2.934f,1.419f,1.25f,.141f,Coal);
            B(lit,-10.872f+j*1.736f,9.353f,2.847f,1.215f,1.055f,.069f,Amber);
        }
        for(int j=-2;j<=2;j++){
            float z=-11.4f+j*.854f;
            B(g,0,.03f,z,4.321f,.059f,.808f,Steel);
            Footing.Register(s.root,P(0,.03f,z),P(4.321f,.059f,.808f),"metal");
            for(int i=-4;i<=4;i++)B(g,.445f*i,.067f,z,.09f,.016f,.547f,Coal);
        }
        CleanRoom(s,g,lit);
        // Open containment ring. Reflections along thin strips leave the specimen visible.
        V center=Z*5;
        s.Block(center+Y*2.405f,P(4.02f,4.81f,4.02f));
        Column(g,center,.623f,2.63f,Steel,12);
        Column(g,center+Y*.582f,.283f,2.521f,Gold,12);
        Column(g,center+Y*.864f,.128f,2.32f,Coal,12);
        Column(g,center+Y*.989f,.091f,1.861f,Mint,12);
        Column(g,center+Y*4.521f,.357f,2.399f,Steel,12);
        Column(g,center+Y*4.859f,.456f,2.171f,Gold,12);
        Column(g,center+Y*5.287f,1.229f,1.323f,Metal,12);
        Column(lit,center+Y*4.427f,.107f,1.966f,Mint,12);
        for(int j=0;j<12;j++){
            V d=Ry(j*30+15)*X;
            if(j%2==0){
                Column(g,center+d*2.019f+Y*.891f,3.756f,.107f,Coal,6);
                Column(g,center+d*2.072f+Y*1.34f,2.959f,.069f,Enamel,6);
            }
            V a=center+d*1.86f+Y*1.077f,b=a+Y*3.463f;
            g.Tri(a,b,a+Ry(95)*d*.114f+Y*.588f,"79b9b9");
            g.Box(center+d*2.529f+Y*.728f,P(.24f,.283f,.06f),Coal,Ry(j*30+105));
        }
        var anomaly=new Geo();
        for(int j=0;j<7;j++){
            V a=Ry(51.5f*j)*X*.91f;
            for(int i=1;i<=5;i++){
                V b=Ry(42)*a+Y*.649f;
                anomaly.Rod(a,b,.094f,.137f,j%2==0?Mint:"136061",5);
                anomaly.Ball(b,V.one*(.085f+i*.014f),Mint,6,3);a=b;
            }
        }
        anomaly.Ball(Y*1.311f,P(.814f,1.153f,.731f),"1e2133",8,5);
        for(int j=0;j<4;j++)
            anomaly.Rod(Y*.138f+Ry(j*90)*X*.271f,Y*2.313f+Ry(j*90)*X*1.034f,.42f,.073f,"32213b",5);
        s.motion=anomaly.Make(s.root,"Живая культура");
        s.motion.localPosition=center+Y*1.08f;
        // Wet laboratory and monitoring console.
        for(int k=-1;k<=1;k+=2){
            V bench=P(11.844f*k,0,.283f);
            s.Block(bench+Y*.68f,P(2.15f,1.36f,8.44f));
            g.Box(bench+Y*.637f,P(1.984f,1.258f,8.232f),Steel);
            g.Box(bench+Y*1.297f,P(2.201f,.184f,8.431f),Enamel);
            for(int n=0;n<6;n++){
                V a=bench+P(Mathf.Sin(n * 18)*.568f,1.37f,-3+n*1.046f);
                Column(g,a,.516f,.134f,n%2==0?Mint:"428699",7);
                Column(g,a+Y*.51f,.083f,.147f,Coal,7);
            }
        }
        Bioscope(s,g,lit);
        Crate(s,g,-2.62f,0,11.38f,1.35f,19);Crate(s,g,-4.915f,0,10.274f,1.32f,8);
    }

    static void Dam(Site s,Geo g,Geo lit)
    {
        Upstream(s,g,lit);
        const string Concrete="706a66",DarkWall="4a4645";
        // The reservoir begins directly behind the parapet. Open apron all the way to the controls.
        B(g,0,11.713f,14.676f,62.63f,23.65f,3.312f,Concrete);
        s.Block(0,11.714f,14.676f,62.63f,23.65f,3.312f);
        B(g,0,23.673f,14.228f,63.28f,.592f,5.438f,Metal);
        B(g,0,20.233f,12.662f,62.48f,1.385f,1.905f,DarkWall);
        for(int i=0;i<8;i++){
            float x=(i-3.5f)*8.55f;
            B(g,x,12.16f,11.776f,1.723f,24.32f,3.717f,Slab);
            B(g,x,9.02f,9.42f,1.437f,19.65f,3.666f,Concrete,Rx(14));
            s.Block(x,10.223f,9.42f,1.682f,20.44f,6.912f);
            B(g,x,24.143f,12.31f,2.765f,1.291f,4.61f,Dull);
            B(g,x,23.234f,9.904f,2.316f,.352f,.238f,Amber);
            Column(g,P(x,24.48f,11.952f),3.825f,.223f,Metal);
            g.Bar(P(x,28.36f,11.998f),P(x,28.36f,9.573f),.312f,.266f,Metal);
            B(g,x,28.083f,9.668f,1.278f,.567f,.864f,Coal);
            B(g,x,27.775f,9.666f,1.161f,.135f,.717f,Hot);
            for(int j=0;j<7;j++)
                B(g,x+.356f,1.155f+j*3.109f,9.913f,.383f,2.296f,.073f,DarkWall);
            if(i<7)Cable(g,P(x,27.73f,11.98f),P(x+8.55f,27.73f,11.98f),1.234f,.127f);
        }
        var falls=new Geo();
        for(int j=-3;j<=3;j++){
            float x=j*8.55f;
            B(g,x,10.618f,12.954f,6.841f,17.946f,.617f,DarkWall);
            B(g,x,18.792f,12.227f,6.974f,1.153f,1.128f,Metal);
            B(lit,x,18.507f,11.594f,6.313f,.162f,.193f,Amber);
            for(int i=0;i<8;i++)B(g,x,2.361f+i*2.32f,12.466f,6.849f,.174f,.576f,Metal);
            if(Mathf.Abs(j)==1){
                B(g,x,8.853f,12.035f,5.127f,17.843f,.834f,Zinc(2));
                B(g,x,15.148f,11.458f,2.401f,6.269f,.418f,Gold);
                B(g,x,15.202f,11.157f,1.888f,5.382f,.231f,Coal);
                Structures.DepotLabel(g,P(x,15.256f,11.015f),j>0?"1":"2",2.652f,Hot);
                for(int k=0;k<2;k++){
                    float a=x+(k==0?-1.847f:1.847f);
                    Column(g,P(a,0,11.587f),18,.387f,"844333");
                    for(int i=0;i<5;i++)Column(g,P(a,2.381f+i*3.42f,11.587f),.166f,.453f,Silver);
                }
                continue;
            }
            // Massive segmented curtains. Moving strips beneath the gate give the spillway velocity.
            for(int i=0;i<11;i++){
                float l=x-3.067f+i*.569f;
                V a=P(l,18.367f,11.694f-.074f*(i%3)),b=P(l,.108f,8.43f+.41f*Mathf.Sin(7*i));
                (j==0?lit:g).Quad(a,a+X*.595f,b+X*.605f,b,i%2==0?"43768a":"5d8a99");
                (j==0?lit:g).Ball(b-Y*.063f,P(.827f,.65f,.953f),i%3==0?"abcbd0":"76a0a9",6,4);
                for(int k=0;k<3;k++){
                    V c=V.Lerp(a,b,.058f+.278f*k+.052f*Mathf.Cos(21*i+31*k))-Z*.339f;
                    falls.Tri(c,c+X*(.088f+.025f*i),c+P(0,-2.38f,-.48f),i%2==0?"aac9cb":"77a9be");
                }
            }
            B(g,x,.057f,8.212f,6.973f,.126f,4.633f,"38606b");
            s.Block(x,1.693f,10.292f,6.788f,3.758f,4.057f);
        }
        s.motion=falls.Make(s.root,"Водосброс");
        Sign(g,P(0,21.418f,10.883f),"СЕВЕР   ГЭС",13.216f,2.227f);
        // Transformer banks and porcelain bushings in a cracked switchyard.
        for(int k=-1;k<=1;k+=2){
            V a=P(14*k,0,-10);
            g.Box(a+Y*1.821f,P(6.642f,3.684f,4.328f),"4a5453");
            s.Block(a+Y*1.821f,P(6.762f,3.71f,4.75f));
            g.Box(a+Y*3.773f,P(7.107f,.286f,4.81f),Metal);
            Stripe(g,a+P(0,.558f,-2.188f),9,.293f);
            for(int i=0;i<15;i++)g.Box(a+P(-2.947f+i*.421f,2.159f,-2.157f),P(.171f,2.349f,.539f),Zinc(i));
            for(int j=-1;j<=1;j++){
                V foot=a+P(j*2.422f,3.868f,0);
                Column(g,foot,1.927f,.17f,Rust);
                for(int i=0;i<7;i++)Column(g,foot+Y*(.266f*i),.128f,.381f,Bone,7);
                V end=P(23.233f*k,15.12f,3.66f+4.278f*j);
                Cable(g,foot+Y*1.976f,end,2.782f,.116f);
                Cable(g,end,P(21.37f*k,27.729f,12),2.387f,.109f);
            }
            V baseP=P(23.233f*k,0,3.66f);
            for(int i=-1;i<=1;i+=2){
                V off=X*(1.949f*i);
                g.Bar(baseP+off,baseP+Y*16+off*.386f,.406f,.426f,Metal);
                for(int j=0;j<4;j++)
                    g.Bar(baseP+Y*(j*4)+off*(1-j*.159f),baseP+Y*(4+j*4)-off*(1-(j+1)*.159f),.203f,.22f,Rust);
            }
            g.Box(baseP+Y*15.122f,P(.565f,.451f,10.486f),Metal);
            s.Block(baseP+Y*2,P(4,4,.521f));
        }
        for(int i=0;i<12;i++){
            V a=P(-7.811f+i*1.429f,.055f,-15.733f+i*1.684f);
            g.Box(a,P(2.34f,.13f,3.421f),Zinc(i),Ry(42));
            Footing.Register(s.root,a,P(2.34f,.13f,3.421f),"metal",Ry(42));
        }
        Sign(g,P(-10.23f,2.233f,-12.715f),"ОПАСНО",3.933f,1.231f);
        Column(g,P(-10.23f,0,-12.635f),2.39f,.126f,Metal);
        Crate(s,g,13.92f,0,.43f,1.621f,-5);
        Crate(s,g,-7.5f,0,5.39f,1.226f,4);
        Lamp(g,P(8.67f,3.4f,10.86f),1.268f);
        B(g,8.67f,3.922f,11.496f,.17f,.177f,1.669f,Metal);
        B(g,8.67f,3.805f,10.85f,.12f,.4f,.134f,Coal);
    }
}
