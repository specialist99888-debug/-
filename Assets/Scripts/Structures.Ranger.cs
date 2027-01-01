using UnityEngine;
using K=Contract.Tackle;
using Q=UnityEngine.Quaternion;
using V3=UnityEngine.Vector3;

public static partial class Structures
{
    // One electrically independent corner of the perimeter. The pressure
    // needle, bell and stock are physical readouts of the authoritative grove.
    public sealed class RangerArt
    {
        public readonly Transform root,needle,bell,alarm,crank;
        public readonly Transform[] shelf=new Transform[3];
        public readonly Transform[,] marks=new Transform[3,3];
        static readonly string[] Paint={"ca752e","387974","a04032"};
        static readonly string[] Titles={"ТРОС","ВСПЫШКА","ШУМ"};
        const string Brass="c88439",Copper="85462b",Paper="ffe1a3",Rubber="251e29",Teal="2e5557";
        public RangerArt(Transform parent){
            var g=new Geo();
            Housing(g);
            var centre=V(0,2.073f,.164f);
            Dial(g,centre);
            Tools(g);
            root=Place(g,parent,"Пост егеря",Contract.Ranger,90);
            Solid(root,V(0,.485f,-.044f),V(3.964f,.968f,1.064f));
            Solid(root,V(0,1.719f,.436f),V(3.97f,1.551f,.151f));
            Solid(root,V(0,2.835f,-.39f),V(4.385f,.188f,2.137f));
            for(int s=-1;s<=1;s+=2)Solid(root,V(1.946f*s,1.347f,-.364f),V(.163f,2.741f,.191f));
#if !PINE_WORKER
            g=new Geo();
            g.Tri(V(-.029f,.003f,0),V(0,.318f,0),V(.029f,.003f,0),Red);
            g.Box(V(0,-.044f,.003f),V(.057f,.132f,.016f),Red);
            g.Rod(-Z*.031f,Z*.013f,.046f,.046f,Rubber,12);
            g.Rod(-Z*.041f,Z*.011f,.027f,.027f,Brass);
            needle=Place(g,root,"Ярость",centre-Z*.112f);
            g=new Geo();
            g.Rod(Y*.017f,-Y*.096f,.071f,.161f,Brass,14);
            g.Rod(-Y*.094f,-Y*.287f,.162f,.193f,Brass,14);
            g.Rod(-Y*.264f,-Y*.379f,.193f,.274f,Gold,14);
            g.Rod(-Y*.374f,-Y*.42f,.277f,.282f,Copper,14);
            g.Rod(-Y*.376f,-Y*.421f,.254f,.25f,Ink,14);
            g.Rod(-Y*.411f,-Y*.468f,.032f,.037f,Iron);
            g.Ball(-Y*.477f,V3.one*.061f,Iron);
            g.Rod(-Y*.162f,-Y*.186f,.18f,.182f,Cut,14);
            bell=Place(g,root,"Тревожный колокол",V(0,3.669f,-.186f));
            g=new Geo();
            g.Rod(-Y*.053f,Y*.072f,.1f,.099f,"!ff4135");
            g.Ball(Y*.064f,V(.103f,.069f,.103f),"!ff9461");
            alarm=Place(g,root,"Сигнальная лампа",V(0,3.939f,-.18f));
            g=new Geo();
            g.Bar(V3.zero,X*.107f,.029f,.041f,SteelColour);
            g.Rod(-Z*.017f,Z*.015f,.041f,.039f,Brass);
            g.Rod(X*.105f,X*.105f-Z*.127f,.031f,.033f,Red);
            crank=Place(g,root,"Рукоять",V(1.794f,1.056f,-.63f));
            for(int j=0;j<3;j++){
                K k=(K)(j+1);
                var art=new TrapArt(root,k,true);
                art.PlaceAt(V3.zero,0,0,0,0,true,false);
                var item=shelf[j]=art.root;
                float scale=j==0?.551f:j==1?.619f:.715f;
                item.localPosition=V((j-1)*1.177f,1.018f,-.082f);
                item.localScale=V3.one*scale;item.localRotation=Ry(j==2?22:-7);
                for(int bit=0;bit<3;bit++){
                    g=new Geo();
                    g.Box(V3.zero,V(.069f,.039f,.014f),"!ffe48b");
                    marks[j,bit]=Place(g,root,"Запас",V((j-1)*1.177f+(bit-1)*.111f,.603f,-.593f));
                }
            }
#endif
        }
        const string SteelColour="aa9791";
        static void Housing(Geo g){
            B(g,0,1.549f,.46f,3.965f,2.125f,.12f,Dark);
            // The lee side is visible over the log pile and through the east gate.
            for(int j=0;j<15;j++){
                float x=(j-7)*.259f;
                B(g,x,1.439f,.55f,.253f,2.474f,.069f,Plank(22+j));
                for(int s=-1;s<=1;s+=2)B(g,x,1.397f+.886f*s,.59f,.034f,.037f,.014f,Iron);
            }
            B(g,0,1.003f,.631f,3.927f,.153f,.119f,Dark);
            B(g,0,2.475f,.631f,3.928f,.147f,.119f,Iron);
            for(int s=-1;s<=1;s+=2){
                g.Bar(V(s*1.859f,1.049f,.641f),V(s*.392f,2.417f,.641f),.121f,.113f,Cut);
                B(g,s*1.793f,1.219f,.692f,.056f,.204f,.029f,Red);
                g.Rod(V(s*1.793f,1.218f,.692f),V(s*1.793f,1.218f,.721f),.037f,.033f,RimColour);
            }
            B(g,0,1.714f,.632f,1.012f,.876f,.128f,Teal);
            B(g,0,1.713f,.711f,.945f,.803f,.069f,Ink);
            Label(g,V(0,1.686f,.756f),-X,"17",.497f,Gold);
            Wire(g,V(-1.782f,2.464f,.714f),V(-.241f,2.414f,.7f),.465f,.025f);
            Wire(g,V(.285f,2.454f,.704f),V(1.794f,2.476f,.703f),.254f,.023f);
            for(int s=-1;s<=1;s+=2)for(int j=0;j<2;j++)
                g.Rod(V(s*(j==0?.263f:1.792f),2.453f,.651f),V(s*(j==0?.263f:1.792f),2.453f,.735f),.043f,.044f,Brass);
            for(int i=-8;i<=8;i++){
                float x=i*.223f;
                B(g,x,1.519f,.384f,.213f,2.184f,.067f,Plank(i));
                for(int j=0;j<4;j++)B(g,x,1.276f+j*.347f,.336f,.021f,.029f,.025f,Dark);
            }
            B(g,0,.512f,-.041f,3.774f,.731f,.91f,Dark);
            for(int j=0;j<3;j++){
                float x=(j-1)*1.177f;
                B(g,x,.508f,-.521f,1.132f,.716f,.074f,Paint[j]);
                B(g,x,.786f,-.564f,1.036f,.215f,.039f,Rubber);
                Label(g,V(x,.786f,-.593f),X,Titles[j],.143f,Paper);
                B(g,x,.602f,-.565f,.379f,.089f,.034f,Iron);
                for(int n=-1;n<=1;n++)B(g,x+.111f*n,.602f,-.58f,.077f,.045f,.017f,Ink);
                for(int a=-1;a<=1;a+=2){
                    B(g,x+a*.449f,.302f,-.577f,.105f,.181f,.062f,Tire);
                    B(g,x+a*.449f,.322f,-.599f,.067f,.08f,.041f,SteelColour);
                    B(g,x+a*.176f,.399f,-.592f,.072f,.089f,.13f,Iron);
                }
                g.Rod(V(x-.194f,.39f,-.665f),V(x+.194f,.39f,-.665f),.029f,.029f,Brass);
                B(g,x,.994f,-.085f,1.117f,.044f,.76f,"3a3434");
                B(g,x,1.005f,-.466f,1.031f,.047f,.035f,Paint[j]);
            }
            B(g,0,.91f,-.022f,4.027f,.132f,1.137f,Wood);
            B(g,0,.921f,-.588f,4.049f,.073f,.063f,Cut);
            for(int i=0;i<4;i++)B(g,(i-1.5f)*1.205f,.109f,-.036f,.169f,.218f,.867f,Iron);
            for(int s=-1;s<=1;s+=2){
                float x=s*1.946f;
                for(int j=-1;j<=1;j+=2){
                    var at=V(x,0,j*.366f);
                    g.Box(at+Y*1.364f,V(.176f,2.799f,.178f),Wood);
                    g.Box(at+Y*.213f,V(.206f,.449f,.208f),Iron);
                    g.Box(at+Y*.445f,V(.211f,.051f,.208f),Gold);
                    g.Box(at+Y*2.319f,V(.204f,.143f,.2f),Dark);
                }
                B(g,x,2.727f,-.44f,.211f,.153f,2.151f,Dark);
                g.Bar(V(x,2.063f,-.37f),V(x,2.72f,-1.23f),.128f,.134f,Wood);
                g.Bar(V(x,1.997f,-.366f),V(x-s*.49f,2.613f,-.366f),.117f,.097f,Cut);
                Lantern(g,V(x,2.202f,-1.317f),.704f);
                g.Rod(V(x,2.403f,-1.317f),V(x,2.671f,-1.317f),.023f,.023f,Iron);
            }
            B(g,0,2.819f,-.398f,4.436f,.142f,2.228f,Felt,Rx(-6));
            for(int j=-6;j<=6;j++){
                B(g,j*.341f,2.906f,-.398f,.336f,.066f,2.288f,j%2==0?Teal:Patina,Rx(-6));
                B(g,j*.341f-.158f,2.948f,-.398f,.033f,.06f,2.294f,"69938a",Rx(-6));
            }
            B(g,0,2.657f,-1.504f,4.484f,.173f,.128f,Iron);
            B(g,0,2.754f,-1.621f,3.309f,.51f,.146f,Ink);
            B(g,0,2.756f,-1.711f,3.228f,.443f,.059f,Teal);
            B(g,0,2.517f,-1.732f,3.249f,.041f,.035f,Gold);
            Label(g,V(0,2.752f,-1.748f),X,"ПОСТ ЕГЕРЯ",.284f,Hot);
            for(int s=-1;s<=1;s+=2){
                B(g,s*1.444f,2.741f,-1.512f,.079f,.313f,.124f,Rubber);
                Pine(g,V(s*1.416f,2.763f,-1.754f),X,.253f,Paper);
                B(g,s*.435f,3.302f,-.186f,.157f,.853f,.168f,Wood);
                g.Bar(V(s*.436f,3.368f,-.186f),V(s*.807f,2.931f,-.186f),.077f,.08f,Cut);
                B(g,s*.436f,3.602f,-.186f,.182f,.094f,.199f,Iron);
            }
            B(g,0,3.741f,-.186f,1.289f,.153f,.24f,Dark);
            g.Rod(V(0,3.799f,-.184f),V(0,3.89f,-.184f),.163f,.139f,Iron,10);
            B(g,0,3.927f,-.18f,.13f,.181f,.13f,Red);
            g.Rod(V(.396f,3.616f,-.341f),V(.396f,2.91f,-.341f),.017f,.017f,Brass);
        }
        static void Dial(Geo g,V3 p){
            void Disc(float z,float r,string colour){
                g.Rod(p+Z*(z+.028f),p+Z*z,r,r,colour,32);
            }
            Disc(.168f,.495f,Dark);
            g.Rod(p+Z*.223f,p-Z*.008f,.489f,.49f,Iron,32);
            Disc(-.031f,.474f,Brass);Disc(-.051f,.436f,Ink);Disc(-.063f,.408f,Paper);
            for(int j=0;j<21;j++){
                var turn=Rz(108-j*10.8f);
                var at=p+turn*V(0,.343f,-.073f);
                g.Box(at,V(j%5==0?.023f:.012f,j%5==0?.083f:.042f,.012f),j<11?Teal:j<16?Ochre:Red,turn);
                if(j%5==0){
                    var bolt=p+turn*V(0,.459f,-.034f);
                    g.Rod(bolt,bolt-Z*.028f,.018f,.018f,Iron,6);
                }
            }
            Label(g,p+V(0,-.157f,-.079f),X,"ЯРОСТЬ",.086f,Ink);
            Label(g,p+V(-.251f,-.052f,-.081f),X,"0",.066f,Teal);
            Label(g,p+V(.263f,-.052f,-.081f),X,"100",.057f,Red);
        }
        static void Tools(Geo g){
            // A topographic field card with push-pins on the left. Spare
            // coils, oversize screws and a work glove on the opposite pegboard.
            B(g,-1.191f,2.049f,.294f,1.19f,.836f,.106f,Dark);
            B(g,-1.191f,2.051f,.229f,1.102f,.753f,.046f,"d2b07c");
            for(int j=-2;j<=2;j++){
                B(g,-1.191f+.181f*j,2.048f,.199f,.009f,.73f,.011f,"b59060");
                B(g,-1.191f,2.048f+.136f*j,.196f,1.06f,.008f,.012f,"b59060");
            }
            V3 last=V(-1.568f,2.283f,.164f);
            for(int i=0;i<6;i++){
                var a=V(-1.571f+.148f*i,2.048f+.192f*Mathf.Cos(i*2.213f),.16f);
                g.Rod(a,last,.011f,.011f,Red,5);
                g.Rod(a-Z*.024f,a+Z*.061f,.037f,.031f,i==0?Ink:i==5?Teal:Red);
                last=a;
            }
            for(int i=-1;i<=1;i++)Pine(g,V(-1.44f+i*.091f,1.805f,.147f),X,.113f,Teal);
            for(int j=0;j<3;j++){
                float x=.807f+j*.336f;
                B(g,x,2.383f,.276f,.07f,.087f,.234f,Iron);
                g.Rod(V(x,2.422f,.169f),V(x,2.023f,.17f),.032f,.032f,SteelColour,6);
                if(j<2){
                    g.Rod(V(x,2.11f,.17f),V(x,1.866f,.17f),.06f,.055f,j==0?Red:Gold,7);
                    B(g,x,1.956f,.165f,.117f,.049f,.122f,Dark);
                }else{
                    g.Rod(V(x,2.295f,.168f),V(x,1.906f,.168f),.082f,.064f,Ink,6);
                    for(int i=0;i<6;i++)g.Rod(V(x,2.237f-i*.058f,.168f),V(x,2.274f-i*.058f,.168f),.081f,.073f,RimColour);
                }
            }
            B(g,1.79f,1.025f,-.551f,.221f,.275f,.147f,Iron);
            g.Rod(V(1.794f,1.056f,-.543f),V(1.794f,1.056f,-.632f),.089f,.09f,Gold,10);
        }
        const string RimColour="988c87";
        public void Update(Contract c,float time){
            bool enabled=c==null||c.ForestEnabled;
            if(root.gameObject.activeSelf!=enabled)root.gameObject.SetActive(enabled);
#if !PINE_WORKER
            if(!enabled)return;
            var grove=c?.woods;
            float age=24-(grove?.alarm??0);
            float pulse=age<2.8f?Mathf.Sin(age*13.8f)*(1-age/2.8f):0;
            bell.localRotation=Rz(pulse*33f);
            bool blink=c!=null&&(c.Warning||c.hunting&&Contract.Flat(c.bear)<Contract.ChimeRange)&&Mathf.Sin(time*8.74f)>0;
            if(alarm.gameObject.activeSelf!=blink)alarm.gameObject.SetActive(blink);
            float rage=grove?.rage??0;
            needle.localRotation=Rz(108f-2.16f*rage+Mathf.Sin(time*8.5f)*.017f*rage);
            float angle=0;
            if(c!=null)foreach(var p in c.crew){
                if(p!=null&&p.actionTime>0&&p.action==Contract.Gesture.Turn&&c.AtRanger(p))
                    angle=360*(1-p.actionTime/Contract.GestureDuration(Contract.Gesture.Turn));
            }
            crank.localRotation=Rz(angle);
            for(int j=0;j<3;j++){
                int supply=grove==null?1:grove.kits[j+1];
                var prop=shelf[j];
                if(prop.gameObject.activeSelf!=(supply>0))prop.gameObject.SetActive(supply>0);
                for(int k=0;k<3;k++){
                    var pip=marks[j,k].gameObject;
                    if(pip.activeSelf!=(k<supply))pip.SetActive(k<supply);
                }
            }
#endif
        }
    }
}
