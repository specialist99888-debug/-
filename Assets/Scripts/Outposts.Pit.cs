using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    sealed class PitRig{
        public Transform floor,upper,lower,steps,shutter,heart,gear,selector,ore,lighting,arm,warning,control,interlock;
        public Transform[] bulbs=new Transform[4],contacts=new Transform[3],chips=new Transform[3];
        public bool initialised,service,dim,lowered,moving;
        public float open,height;
    }
    static void BuildPit(Site s,Geo g){
        PitRig a=s.cage=new PitRig();
        var live=new Geo();
        const float h=Contract.SeamDepth;
        V pad=Contract.CageCentre;
        float left=pad.x-1.99f,right=pad.x+1.99f,near=pad.z-2.06f,far=pad.z+2.06f;
        void MetalDeck(float x0,float x1,float z0,float z1){
            var v=P((x0+x1)/2,-.088f,(z0+z1)/2);var size=P(x1-x0,.186f,z1-z0);
            g.Box(v,size,"514d56");s.Floor(v,size,"metal");
            int panels=Mathf.Max(1,Mathf.CeilToInt(size.x/1.055f));
            for(int i=0;i<panels;i++){
                var foot=v+P(-size.x*.5f+(i+.5f)*size.x/panels,.096f,0);
                g.Box(foot,P(size.x/panels-.017f,.026f,size.z-.021f),i%3==0?"635459":"635753");
                for(int d=-1;d<=1;d+=2)g.Box(foot+P(.28f,.017f,(size.z/2-.117f)*d),P(.077f,.026f,.077f),Metal);
            }
        }
        // The rock shell hides the terrain cut outside the east junction.
        MetalDeck(6.979f,left,12.29f,20.23f);
        MetalDeck(right,19.97f,12.29f,20.23f);
        MetalDeck(left,right,12.29f,near);
        MetalDeck(left,right,far,20.23f);
        s.Block(9.71f,-h*.5f,8.5f,.69f,h,21.6f);B(g,9.71f,-h*.5f,8.5f,.69f,h,21.6f,"302935");
        s.Block(21.86f,-h*.5f,8.5f,.65f,h,21.6f);B(g,21.86f,-h*.5f,8.5f,.65f,h,21.6f,"302935");
        for(float z=-1.98f;z<20;z+=21){
            s.Block(15.96f,-h*.5f,z,12.3f,h,.46f);B(g,15.96f,-h*.5f,z,12.3f,h,.46f,"423544");
        }
        B(g,13.43f,-.292f,5.45f,7.17f,.56f,14.4f,Coal);
        B(g,20.79f,-.292f,8.4f,1.96f,.56f,21.24f,Coal);
        // Strata, sleepers, coloured survey lamps, mineral streaks below.
        for(int i=0;i<31;i++){
            float z=-1.7f+.67f*i;
            for(int k=0;k<2;k++){
                V low=P(k==0?9.821f:21.676f,-h,z);
                g.Rod(low,low+P(.112f*Mathf.Cos(i),5.37f,0),.444f,.687f+.294f*Mathf.Sin(3.41f*i),Zinc(i*17+k),5);
                if(i%3==0)g.Rod(low+Y*1.35f,low+Y*1.63f,.577f,.435f,"754634",5);
            }
        }
        for(int i=0;i<16;i++){
            float x=10.4f+.717f*i;
            g.Rod(P(x,-h,-1.89f),P(x+.37f,-.27f,-1.89f),.75f,.91f,Zinc(3*i),5);
            g.Rod(P(x,-h,19.18f),P(x-.31f,-.27f,19.18f),.58f,.81f,Zinc(7*i),6);
        }
        for(int i=0;i<4;i++){
            float z=1.6f+i*3.64f;
            B(g,13.41f,-.78f,z,6.99f,.32f,.329f,Creosote);
            for(int k=0;k<2;k++){
                V foot=P(k==0?10.43f:16.68f,-h,z);
                if(k==0&&i==3||k==1&&i==0)continue;
                g.Box(foot+Y*2.351f,P(.26f,4.702f,.29f),Board);
                s.Block(foot+Y*2.351f,P(.26f,4.702f,.29f));
                g.Bar(foot+Y*3.31f,foot+P(k==0?1.31f:-1.31f,4.55f,0),.19f,.16f,Wood);
                for(int n=0;n<3;n++)g.Box(foot+Y*(.3f+n*1.773f),P(.31f,.193f,.336f),n==1?Gold:Metal);
            }
            if(i<3){
                Cable(g,P(11.3f,-1,z),P(11.3f,-1,z+3.64f),.621f,.053f);
                g.Rod(P(11.3f,-1.48f,z+1.78f),P(11.3f,-2.14f,z+1.78f),.037f,.031f,Metal,6);
                Lamp(live,P(11.3f,-2.39f,z+1.78f),.824f);
            }
        }
        for(int i=0;i<15;i++){
            V foot=P(10.69f,-h+.024f,i*.72f+1.68f);
            g.Box(foot,P(.098f,.034f,.5f),"976940");
            g.Box(foot+X*5.49f,P(.098f,.034f,.41f),"ba8741");
        }
        var gate=new Geo();
        for(int k=0;k<3;k++){
            B(gate,0,.24f+k*.821f,0,3.892f,.152f,.136f,k==1?Gold:Metal);
            for(int i=0;i<9;i++)B(gate,-1.62f+i*.41f,.273f+k*.821f,-.069f,.117f,.155f,.03f,Coal,Rz(33));
        }
        for(int i=-3;i<=3;i++)B(gate,i*.579f,1.056f,0,.068f,1.95f,.081f,Metal);
        Transform Door(V at,float y,float width,string name){
            Transform t=gate.Make(s.root,name);
            t.localPosition=at;t.localRotation=Ry(y);t.localScale=P(width/3.892f,1,1);
            var barrier=t.gameObject.AddComponent<BoxCollider>();barrier.center=Y*1.33f;barrier.size=P(3.975f,2.69f,.164f);
            return t;
        }
        a.upper=Door(P(left,0,pad.z),90,4.08f,"Верхний барьер");
        a.lower=Door(P(pad.x,-h,near),0,3.94f,"Нижний барьер");
        a.steps=Door(P(18.45f,-h,2.23f),0,2.96f,"Служебная решётка");
        // Upper door faces west, lower door faces south. Fixed guarding
        // protects each landing even while the platform is elsewhere.
        for(int i=0;i<2;i++){
            float x=i==0?left:right;
            for(int j=0;j<2;j++){
                V p=P(x,-h,j==0?near:far);
                g.Box(p+Y*5.30f,P(.191f,10.64f,.176f),Metal);
                g.Box(p+Y*5.3f-Z*.09f,P(.095f,10.6f,.054f),Silver);
                for(int k=0;k<8;k++)g.Box(p+Y*(.45f+k*1.281f),P(.242f,.147f,.229f),k%2==0?Gold:Dull);
            }
        }
        void Fence(V at,float yaw,float span,float height){
            V ax=Ry(yaw)*X;
            for(int k=0;k<4;k++)g.Bar(at-ax*span*.5f+Y*(.19f+k*height*.255f),at+ax*span*.5f+Y*(.19f+k*height*.255f),.08f,.1f,k==2?Gold:Metal);
            for(int k=-3;k<=3;k++)g.Box(at+ax*(k*span/7)+Y*(height*.49f),P(.053f,height,.059f),Coal);
            s.Block(at+Y*height*.5f,yaw==0?P(span,height,.089f):P(.089f,height,span));
        }
        Fence(P(right,-h,pad.z),90,4.06f,h+2.414f);
        Fence(P(pad.x,-h,far),0,3.966f,h+2.422f);
        Fence(P(pad.x,0,near),0,3.961f,2.398f);
        Fence(P(left,-h,pad.z),90,4.05f,h);
        s.Block(P(left,3.859f,pad.z),P(.121f,2.45f,4.11f));
        s.Block(P(pad.x,-1.35f,near),P(3.97f,2.69f,.103f));
        var cage=new Geo();
        B(cage,0,-.136f,0,3.948f,.299f,4.09f,"48434c");
        for(int i=-6;i<=6;i++)B(cage,i*.296f,.016f,0,.265f,.025f,3.906f,i%3==0?"696572":"584f52");
        for(int k=-1;k<=1;k+=2){
            B(cage,k*1.793f,.033f,0,.134f,.014f,3.84f,Gold);
            B(cage,0,.033f,k*1.832f,3.69f,.014f,.13f,Gold);
            B(cage,1.862f,1.29f,k*1.84f,.13f,2.72f,.113f,Rust);
            B(cage,k*1.851f,1.28f,1.876f,.126f,2.705f,.118f,Rust);
            B(g,pad.x+k*1.77f,2.157f,pad.z+1.816f,.065f,5.833f,.063f,Coal);
        }
        B(cage,0,1.433f,1.898f,3.69f,2.48f,.08f,"3a3f4b");
        for(int i=-6;i<=6;i++)B(cage,i*.268f,1.438f,1.834f,.039f,2.473f,.072f,Metal);
        B(cage,0,1.316f,1.772f,.934f,1.127f,.165f,Metal);
        B(cage,0,1.38f,1.661f,.826f,.887f,.107f,Coal);
        cage.Rod(P(0,1.33f,1.602f),P(0,1.33f,1.511f),.193f,.155f,Mint,12);
        Sign(cage,P(0,2.21f,1.714f),"КЛЕТЬ  07",2.32f,.457f,Gold,Coal);
        Stripe(cage,P(0,.381f,1.739f),9,.18f);
        a.floor=cage.Make(s.root,"Платформа 07");a.floor.localPosition=pad;
        var pl=a.floor.gameObject.AddComponent<BoxCollider>();pl.center=-Y*.104f;pl.size=P(3.978f,.236f,4.119f);
        Footing.Register(a.floor,pl.center,pl.size,"metal");
        // Cradle and exposed drive wheel over the shaft.
        B(g,pad.x,4.45f,pad.z,4.08f,.346f,.455f,Gold);
        B(g,pad.x,3.761f,pad.z,2.54f,.932f,.761f,Metal);
        var winch=new Geo();
        winch.Rod(-Z*.62f,Z*.62f,.755f,.755f,Coal,16);
        winch.Rod(-Z*.65f,-Z*.63f,.681f,.688f,Rust,16);
        for(int k=0;k<3;k++)winch.Box(-Z*.688f,P(1.47f,.09f,.055f),Gold,Rz(60*k));
        winch.Rod(-Z*.688f,-Z*.786f,.165f,.152f,Silver,9);
        a.gear=winch.Make(s.root,"Лебёдка");a.gear.localPosition=pad+Y*3.996f;
        a.lighting=live.Make(s.root,"Рабочий свет");
        PitSteps(s,g,a);
        PitFixtures(s,g,a);
    }
    static void PitSteps(Site s,Geo g,PitRig a){
        const float h=Contract.SeamDepth, span=10.05f;
        V at=P(18.47f,-h,2.295f),end=at+P(0,h,span);
        s.Block(P(17.017f,-h/2,7.416f),P(.171f,h,10.261f));
        s.Block(P(19.936f,-h/2,7.416f),P(.171f,h,10.261f));
        for(int i=0;i<32;i++){
            V foot=V.Lerp(at,end,i/32f);
            g.Box(foot+P(0,.038f,.151f),P(2.694f,.191f,.338f),i%3==0?"524b46":"655454");
            g.Box(foot+Y*.116f,P(2.707f,.039f,.059f),i%4==0?Gold:Silver);
            if(i%4==0)for(int k=-1;k<=1;k+=2){
                V f=foot+X*(k*1.193f);
                g.Box(f+Y*.496f,P(.073f,1.046f,.084f),Metal);
                g.Box(f+Y*.984f,P(.097f,.101f,.116f),Mint);
            }
        }
        for(int k=-1;k<=1;k+=2){
            V offset=X*(k*1.193f)+Y*1.043f;
            g.Rod(at+offset,end+offset,.058f,.058f,Gold);
            g.Box(P(18.47f+k*1.449f,-h*.5f,7.415f),P(.193f,h,10.265f),"473944");
        }
        var slope=new GameObject("Служебная лестница").transform;slope.SetParent(s.root,false);
        slope.localPosition=(at+end)/2;slope.localRotation=Rx(-Mathf.Atan2(h,span)*Mathf.Rad2Deg);
        var ramp=slope.gameObject.AddComponent<BoxCollider>();ramp.center=-Y*.046f;ramp.size=P(2.68f,.214f,(end-at).magnitude+.08f);
        Footing.Register(slope,ramp.center,ramp.size,"metal");
        Sign(g,at+Y*2.85f,"ВЫХОД",2.57f,.44f,"204039",Mint);
        for(int i=0;i<4;i++){
            V x=P(15.96f,-h+.024f,5.46f-i*1.86f);
            var q=Ry(i<3?0:-90);
            for(int j=-1;j<=1;j+=2){
                g.Bar(x-q*Z*.116f,x+q*P(j*.215f,0,.117f),.054f,.034f,Mint);
            }
        }
        for(int i=0;i<4;i++){
            V f=P(16.898f,-h+1.31f,8.95f-i*1.882f);
            g.Box(f,P(.208f,.756f,.795f),Coal);
            for(int j=-1;j<=1;j+=2)
                g.Bar(f+P(-.125f,0,-.209f),f+P(-.125f,j*.235f,.166f),.071f,.058f,Mint);
        }
        var latch=Contract.StepLatch;
        g.Box(latch+Y*.834f,P(.712f,1.73f,.526f),Metal);
        s.Block(latch+Y*.834f,P(.682f,1.726f,.524f));
        B(g,latch.x,latch.y+1.21f,latch.z-.282f,.579f,.809f,.091f,Gold);
        B(g,latch.x,latch.y+1.22f,latch.z-.348f,.195f,.603f,.076f,Coal);
        var switchBar=new Geo();
        switchBar.Rod(V.zero,-Z*.229f,.043f,.054f,Silver);
        switchBar.Rod(P(-.216f,0,-.227f),P(.216f,0,-.227f),.097f,.097f,Mint);
        a.interlock=switchBar.Make(s.root,"Засов выхода");
        Sign(g,latch+P(0,1.992f,.025f),"ЗАСОВ",1.58f,.342f);
    }
    static void PitFixtures(Site s,Geo g,PitRig a){
        V f=Station(2,0),b=Station(2,1);
        CaseBody(s,g,f,1.931f,"ЩИТ 07");
        for(int i=0;i<4;i++){
            V v=f+P((i-1.5f)*.38f,1.26f,-.496f);
            g.Rod(v,v-Z*.089f,.173f,.17f,Coal,10);
            g.Rod(v-Z*.087f,v-Z*.111f,.113f,.124f,Silver,9);
            Structures.DepotLabel(g,v-Z*.124f,(i+1).ToString(),.137f,Coal);
            g.Box(v+Y*.256f,P(.258f,.094f,.033f),"53272d");
            var lamp=new Geo();B(lamp,0,0,0,.236f,.075f,.036f,Green);
            a.bulbs[i]=lamp.Make(s.root,"Клемма "+(i+1));a.bulbs[i].localPosition=v+P(0,.256f,-.041f);
        }
        for(int i=0;i<3;i++){
            V v=f+P((i-1)*.177f,.565f,-.399f);
            B(g,v.x,v.y,v.z,.158f,.199f,.059f,Coal);
            var ok=new Geo();B(ok,0,0,0,.117f,.149f,.051f,Mint);
            a.contacts[i]=ok.Make(s.root,"Фаза "+(i+1));a.contacts[i].localPosition=v-Z*.046f;
        }
        var d=new Geo();
        B(d,0,0,-.036f,.309f,.123f,.136f,Gold);
        B(d,0,-.089f,-.141f,.207f,.166f,.127f,Silver,Rx(14));
        B(d,0,-.108f,-.219f,.117f,.044f,.058f,Coal);
        a.selector=d.Make(s.root,"Перемычка");
        CaseBody(s,g,b,1.731f,"СПУСК");
        a.arm=Needle(s,g,b+P(-.271f,1.248f,-.487f),.346f,false);
        B(g,b.x+.43f,1.24f,b.z-.534f,.341f,.812f,.088f,Tar);
        g.Rod(b+P(.43f,1.24f,-.582f),b+P(.43f,1.24f,-.636f),.158f,.139f,Gold);
        var lever=new Geo();
        lever.Rod(V.zero,-Z*.326f,.053f,.059f,Silver);
        lever.Rod(P(-.205f,0,-.339f),P(.205f,0,-.339f),.089f,.081f,Red,8);
        a.control=lever.Make(s.root,"Рычаг");a.control.localPosition=b+P(.43f,1.234f,-.623f);
        var warn=new Geo();
        for(int k=-1;k<=1;k+=2){
            Column(warn,b+P(.746f*k,1.914f,0),.21f,.1f,Red);
            B(warn,10.397f,2.382f,15.78f+k*1.66f,.156f,.226f,.133f,Red);
        }
        a.warning=warn.Make(s.root,"Пуск");
        V call=Contract.LowerBell;
        s.Block(call+Y*.845f,P(.729f,1.722f,.511f));
        g.Box(call+Y*.845f,P(.733f,1.722f,.512f),Metal);
        g.Box(call+P(0,1.34f,-.238f),P(.79f,.807f,.1f),Gold);
        g.Rod(call+P(0,1.34f,-.289f),call+P(0,1.34f,-.389f),.226f,.211f,Coal,12);
        g.Rod(call+P(0,1.34f,-.391f),call+P(0,1.34f,-.463f),.178f,.165f,"95bca3",12);
        Sign(g,call+Y*1.955f,"ВВЕРХ",1.621f,.382f,Coal,Bone);
        var v0=Contract.RareFace;
        g.Box(v0+Y*.49f,P(1.508f,.952f,1.433f),Metal);
        s.Block(v0+Y*.821f,P(1.508f,1.68f,1.433f));
        var crystals=new Geo();Mineral(crystals,V.zero,.89f);
        a.ore=crystals.Make(s.root,"Опаловая жила");a.ore.localPosition=v0+.785f*Y;
        for(int i=0;i<3;i++){
            var stone=new Geo();
            stone.Rod(P(0,.618f,-.48f),P(.084f,1.37f-.38f*Mathf.Abs(i-1),-.63f),.282f,.117f,Zinc(3*i),5);
            stone.Rod(P(0,.62f,-.62f),P(-.06f,1.108f,-.80f),.205f,.087f,Board,6);
            a.chips[i]=stone.Make(s.root,"Корка");a.chips[i].localPosition=v0+X*((i-1)*.421f);
        }
        Stripe(g,v0+P(0,.393f,-.751f),4,.163f);
        V core=Contract.CoreDock;
        s.Block(core+Y*1.32f,P(2.297f,2.65f,1.24f));
        g.Box(core+Y*1.314f,P(2.327f,2.639f,1.263f),"393445");
        g.Box(core+P(0,1.357f,-.61f),P(1.46f,1.942f,.096f),Coal);
        Sign(g,core+P(0,2.871f,.147f),"СЕРДЕЧНИК",2.951f,.501f,Gold,Coal);
        for(int k=-1;k<=1;k+=2){
            g.Box(core+P(k*.941f,1.34f,-.644f),P(.318f,2.386f,.398f),"ad582d");
            g.Box(core+P(k*.941f,1.34f,-.848f),P(.092f,2.201f,.054f),Gold);
            g.Rod(core+P(k*.871f,2.525f,0),core+P(k*.871f,4.812f,0),.168f,.138f,Metal,8);
            for(int i=0;i<6;i++)g.Box(core+P(k*.948f,.42f+.376f*i,-.885f),P(.285f,.081f,.098f),Metal);
        }
        var tube=new Geo();
        for(int k=-1;k<=1;k+=2)tube.Rod(P(0,k*.48f,0),P(0,k*.69f,0),.303f,.355f,Gold,10);
        tube.Rod(-Y*.49f,Y*.49f,.273f,.273f,Mint,12);
        for(int i=0;i<5;i++){
            V ax=Ry(i*72)*Z*.277f;
            tube.Rod(ax-Y*.61f,ax+Y*.61f,.041f,.044f,Metal,7);
        }
        a.heart=tube.Make(s.root,"Гальванический сердечник");a.heart.localPosition=core+P(0,1.357f,-.867f);
        var grill=new Geo();
        for(int i=-3;i<=3;i++)B(grill,.21f*i,0,0,.071f,1.621f,.094f,Silver);
        B(grill,0,-.801f,0,1.514f,.208f,.17f,Gold);
        B(grill,0,.776f,0,1.514f,.172f,.155f,Metal);
        a.shutter=grill.Make(s.root,"Кожух");
        // Mark the cargo pads next to the sample and power unit.
        foreach(var tray in new[]{Contract.RareDrop,Contract.HeartDrop}){
            g.Box(tray-Y*.358f,P(1.458f,.124f,.953f),Board);
            for(int k=-1;k<=1;k+=2)g.Box(tray+P(.652f*k,-.399f,0),P(.077f,.184f,.966f),Gold);
        }
        MineChart(g);
    }
    static void MineChart(Geo g){
        V v=Contract.DeskAt[2]+P(.33f,2.29f,.449f);
        for(int k=-1;k<=1;k+=2)g.Box(v+P(k*.718f,-.471f,.134f),P(.111f,2.76f,.107f),Board);
        Sign(g,v+Y*.938f,"ПЛАН  07",2.136f,.377f,Coal,Hot);
        g.Box(v,P(2.282f,1.367f,.119f),Wood);g.Box(v-Z*.07f,P(2.162f,1.248f,.052f),"333b42");
        for(int k=-4;k<=4;k++)g.Box(v+P(k*.227f,0,-.098f),P(.014f,1.18f,.008f),Metal);
        for(int k=-2;k<=2;k++)g.Box(v+P(0,k*.216f,-.098f),P(2.051f,.014f,.008f),Metal);
        g.Box(v+P(-.677f,.228f,-.12f),P(.431f,.364f,.06f),Gold);
        g.Box(v+P(-.275f,-.307f,-.12f),P(.95f,.115f,.047f),Mint);
        g.Box(v+P(-.677f,-.147f,-.12f),P(.146f,.32f,.048f),Mint);
        g.Bar(v+P(.127f,-.306f,-.133f),v+P(.807f,.322f,-.133f),.051f,.08f,Mint);
        for(int i=0;i<6;i++)g.Box(v+P(.133f+i*.119f,-.316f+i*.106f,-.163f),P(.18f,.04f,.068f),Bone);
        Structures.DepotLabel(g,v+P(-.65f,.503f,-.161f),"ЛИФТ",.139f,Bone);
        Structures.DepotLabel(g,v+P(.568f,.488f,-.165f),"ВЫХОД",.149f,Mint);
    }
    public static void SyncCage(Contract game){
        var s=sites[2];if(s==null||!s.root||s.cage==null)return;
        var a=s.cage;var pit=game.pit;
        if(!a.initialised||a.height!=pit.Height){
            a.height=pit.Height;
            a.floor.localPosition=Contract.CageCentre+Y*a.height;
            a.gear.localRotation=Rz(a.height*137);
        }
        if(!a.initialised||a.lowered!=pit.bottom||a.moving!=pit.moving||a.service!=pit.open||a.dim!=pit.core){
            a.lowered=pit.bottom;a.moving=pit.moving;a.service=pit.open;a.dim=pit.core;
            Lit(a.upper,pit.bottom||pit.moving);Lit(a.lower,!pit.bottom||pit.moving);
            Lit(a.steps,!pit.open);
            Lit(a.lighting,!pit.core);Lit(s.powered,!pit.core);
            a.initialised=true;
        }
    }
    static void PitPose(Site s,Contract game,float dt){
        var m=game.pit;var a=s.cage;
        Lit(s.powered,!m.core);
        a.arm.localRotation=Rz(Mathf.Lerp(66,-66,-m.Height/Contract.SeamDepth));
        Lit(a.warning,m.Busy&&Mathf.Repeat(Time.time,1)<.62f);
        a.control.localRotation=Rx(m.lever?-39:39);
        a.selector.localPosition=Station(2,0)+P((m.fuse-1.5f)*.38f,.933f,-.539f);
        for(int i=0;i<4;i++)Lit(a.bulbs[i],m.bridged<3&&i==game.FuseOrder(m.bridged));
        for(int i=0;i<3;i++){
            Lit(a.contacts[i],!m.core&&m.bridged>i);
            Lit(a.chips[i],i>=m.strikes);
        }
        Lit(a.ore,m.strikes!=3);Lit(a.heart,!m.core);
        a.interlock.localPosition=Contract.StepLatch+P(0,m.open?1.046f:1.415f,-.372f);
        a.open=Mathf.MoveTowards(a.open,Mathf.Clamp01(m.shield/2.75f),dt*2);
        a.shutter.localPosition=Contract.CoreDock+P(0,1.344f+1.776f*a.open,-1.206f);
    }
}
