using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    sealed class PierRig{
        public Transform trolley,rope,hook,crate,drive,power,battery,warning;
        public readonly Transform[] lids=new Transform[3],wheels=new Transform[3],stamps=new Transform[3],photos=new Transform[3],code=new Transform[10];
        public readonly float[] angles=new float[3];
    }
    static string HouseColor(int i)=>i==0?"96352b":i==1?"9c692c":"2f635e";

    // A little instant print, with a different enamel house plate for
    // each route. It remains in the drawer even after taking the kit.
    static Geo Print(int house){
        var g=new Geo();
        B(g,0,0,0,.72f,.699f,.034f,"f2d89d");
        B(g,0,.061f,-.024f,.631f,.514f,.018f,"646b70");
        B(g,0,-.078f,-.043f,.636f,.238f,.022f,"554537");
        B(g,.096f,.026f,-.063f,.361f,.238f,.021f,Wood);
        g.Tri(P(-.123f,.113f,-.079f),P(.077f,.279f,-.079f),P(.304f,.113f,-.079f),Tar);
        B(g,-.013f,.192f,-.075f,.295f,.044f,.018f,"2d2932",Rz(32));
        B(g,.192f,.192f,-.075f,.274f,.044f,.018f,"2d2932",Rz(-32));
        B(g,.124f,.057f,-.084f,.257f,.163f,.021f,HouseColor(house));
        Structures.DepotLabel(g,P(.124f,.054f,-.102f),Contract.HutNumbers[house],.123f,Hot);
        B(g,.121f,-.069f,-.087f,.132f,.078f,.027f,"d5a866");
        B(g,.119f,-.073f,-.103f,.019f,.098f,.018f,Coal);
        // The missing operator in his orange oilskin and headphones.
        B(g,-.164f,-.109f,-.084f,.159f,.16f,.059f,"dc6728");
        B(g,-.164f,-.121f,-.123f,.16f,.032f,.026f,Bone);
        B(g,-.164f,.067f,-.099f,.166f,.181f,.064f,"e5ac76");
        B(g,-.154f,.163f,-.113f,.212f,.061f,.081f,Gold);
        B(g,-.162f,.193f,-.121f,.172f,.061f,.061f,Gold);
        for(int k=-1;k<=1;k+=2){
            B(g,-.164f+k*.094f,.069f,-.121f,.037f,.118f,.064f,Coal);
            B(g,-.151f+k*.036f,.077f,-.136f,.017f,.037f,.015f,Coal);
        }
        B(g,-.139f,.014f,-.142f,.063f,.015f,.014f,Creosote,Rz(12));
        B(g,-.109f,-.003f,-.152f,.095f,.014f,.012f,Coal,Rz(36));
        return g;
    }
    static void BuildPier(Site s,Geo g){
        var a=s.pier=new PierRig();
        var station=Contract.DeskAt[1];
        Sign(g,station+P(.026f,2.105f,.343f),"СВЯЗИСТ",1.923f,.403f,Coal,Hot);
        g.Box(station+P(-.349f,1.137f,-.241f),P(.604f,.024f,.352f),Creosote,Rx(-1));
        for(int i=0;i<3;i++){
            NamePlate(s,g,a,i);
            var card=Print(i);
            Structures.DepotLabel(card,P(-.146f,-.271f,-.032f),"КОД",.107f,Coal);
            a.photos[i]=card.Make(s.cabinet.drawer,"Фотография связиста");
            a.photos[i].localPosition=P(-.295f,1.194f,-.24f);
            a.photos[i].localScale=V.one*.844f;
            a.photos[i].localRotation=Rx(15)*Rz(-6);
        }
        for(int i=0;i<10;i++){
            var digit=new Geo();Structures.DepotLabel(digit,V.zero,(1+i%5).ToString(),.137f,"893324");
            a.code[i]=digit.Make(s.cabinet.drawer,"Часть шифра");
            a.code[i].localPosition=a.photos[0].localPosition+a.photos[0].localRotation*P(i>=5?.189f:.077f,-.224f,-.033f);
            a.code[i].localRotation=a.photos[0].localRotation;
        }
        // Approach from the right, with both hands free of the cable.
        V foot=Contract.DockMotor;
        g.Box(foot+Y*.693f,P(1.194f,1.399f,.857f),"4a454b");
        s.Block(foot+Y*.69f,P(1.179f,1.392f,.853f));
        g.Box(foot+P(0,.719f,-.443f),P(1.03f,1.191f,.087f),Gold);
        g.Box(foot+P(0,1.019f,-.487f),P(.863f,.447f,.054f),Coal);
        Stripe(g,foot+P(0,.262f,-.53f),5,.086f);
        for(int i=0;i<3;i++){
            V v=foot+P(-.237f+i*.239f,1.021f,-.519f);
            g.Rod(v,v-Z*.036f,.119f,.112f,Silver,9);
            g.Rod(v-Z*.035f,v-Z*.141f,.077f,.094f,i==0?"44865b":i==1?"ad682c":"ae3926",10);
        }
        B(g,foot.x,foot.y+1.454f,foot.z,1.287f,.135f,.883f,Metal);
        for(int k=-1;k<=1;k+=2)g.Box(foot+P(k*.512f,1.691f,.322f),P(.089f,.571f,.088f),Wood);
        Sign(g,foot+P(0,2.08f,.291f),"ЛЕБЕДКА",1.93f,.395f,Coal,Hot);
        var light=new Geo();B(light,0,0,0,.533f,.102f,.06f,Green);
        a.power=light.Make(s.root,"Контакт аккумулятора");a.power.localPosition=foot+P(0,.578f,-.532f);
        a.battery=HandProps.Create(s.root,HandProps.Item.Battery);
        a.battery.localScale=V.one*Contract.BatteryScale;
        a.battery.localPosition=foot+Y*1.713f;
        V stand=P(-6.297f,.27f,-1.468f);
        g.Box(stand+Y*2.507f,P(.396f,5.013f,.438f),Metal);
        s.Block(stand+Y*2.507f,P(.396f,5.013f,.438f));
        for(int i=0;i<5;i++)g.Box(stand+Y*(.37f+i*.824f),P(.422f,.198f,.472f),Gold);
        g.Bar(stand+Y*2.98f,stand+P(0,4.87f,-1.889f),.133f,.167f,Rust);
        g.Box(P(stand.x,5.241f,-4.331f),P(.439f,.284f,6.381f),Gold);
        for(int k=-1;k<=1;k+=2)B(g,stand.x+.229f*k,5.259f,-4.331f,.077f,.122f,6.448f,Coal);
        var carriage=new Geo();
        B(carriage,0,0,0,.721f,.42f,.554f,Rust);Stripe(carriage,P(0,0,-.301f),3,.093f);
        for(int k=-1;k<=1;k+=2)carriage.Rod(P(.363f*k,.022f,0),P(.454f*k,.022f,0),.188f,.162f,Metal,10);
        a.trolley=carriage.Make(s.root,"Тележка тали");
        var wire=new Geo();
        for(int k=-1;k<=1;k+=2)B(wire,.101f*k,.5f,0,.036f,1,.047f,Tar);
        a.rope=wire.Make(s.root,"Двойной трос");
        var hook=new Geo();
        B(hook,0,.833f,0,.342f,.191f,.185f,Gold);
        for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2){
            hook.Rod(P(.071f*j,.828f,0),P(.353f*j,.27f,.25f*k),.032f,.034f,Coal,6);
        }
        a.hook=hook.Make(s.root,"Стропы");
        a.crate=Structures.Parcel(s.root,Contract.PackageKind.Diving);
        var drum=new Geo();
        drum.Rod(-X*.41f,X*.41f,.275f,.28f,Coal,14);
        for(int i=-4;i<=4;i++)drum.Rod(X*(i*.07f-.017f),X*(i*.07f+.017f),.301f,.303f,Silver,12);
        for(int j=-1;j<=1;j+=2)drum.Rod(X*(j*.398f),X*(j*.457f),.376f,.382f,Rust,12);
        for(int i=0;i<3;i++)drum.Box(X*.468f,P(.041f,.076f,.663f),Gold,Rx(i*60));
        a.drive=drum.Make(s.root,"Ворот");a.drive.localPosition=stand+P(0,1.377f,-.239f);
        var beacon=new Geo();Column(beacon,V.zero,.187f,.149f,Red,9);
        a.warning=beacon.Make(s.root,"Опасная зона");
        a.warning.localPosition=stand+Y*5.165f;
        Sign(g,P(0,2.948f,22.071f),"БАТАРЕЯ",2.31f,.324f,Coal,Bone);
        Sign(g,P(14,2.864f,15.355f),"СВЕТ",1.651f,.329f,Coal,Hot);
        // The boat wobbles on its mooring. The gantry sets the case down
        // inside the visible marked rectangle, outside the through lane.
        for(int i=-1;i<=1;i+=2){
            B(g,stand.x+.686f*i,.282f,-3.39f,.104f,.019f,1.224f,Gold);
            B(g,stand.x,.282f,-3.39f+.579f*i,1.367f,.019f,.105f,Gold);
        }
    }
    static void NamePlate(Site s,Geo g,PierRig a,int n){
        string no=Contract.HutNumbers[n],c=HouseColor(n);
        V h=Contract.Huts[n],ch=Contract.Strongbox(n);
        Sign(g,h+P(0,3.376f,-4.174f),no,1.312f,.799f,c,Bone);
        for(int k=-1;k<=1;k+=2){
            B(g,h.x+k*1.41f,2.72f,h.z-4.162f,.228f,.477f,.056f,c);
            B(g,h.x+k*1.41f,2.727f,h.z-4.192f,.157f,.093f,.03f,Hot);
        }
        // A hinged chest. The cargo, its two latch indicators and the
        // housing each have their own lifetime after the lock is opened.
        V foot=ch+Y*.831f;
        g.Box(foot+Y*.044f,P(1.429f,.087f,.891f),Metal);
        g.Box(foot+P(0,.381f,.412f),P(1.411f,.765f,.071f),Board);
        for(int k=-1;k<=1;k+=2){
            g.Box(foot+P(k*.676f,.395f,0),P(.077f,.802f,.86f),c);
            g.Box(foot+P(k*.677f,.231f,-.41f),P(.108f,.464f,.059f),Silver);
            g.Box(foot+P(k*.492f,.784f,.43f),P(.128f,.106f,.129f),Gold);
        }
        var lid=new Geo();
        B(lid,0,0,-.441f,1.488f,.102f,.962f,Wood);
        B(lid,0,-.388f,-.885f,1.361f,.766f,.071f,c);
        for(int i=-1;i<=1;i+=2){
            B(lid,.532f*i,-.396f,-.935f,.111f,.773f,.039f,Metal);
            B(lid,.532f*i,.053f,-.414f,.111f,.034f,.934f,Metal);
            B(lid,.532f*i,-.144f,-.955f,.189f,.137f,.062f,Gold);
        }
        B(lid,0,-.391f,-.934f,.841f,.593f,.061f,Tar);
        for(int i=-1;i<=1;i+=2)B(lid,0,-.376f+i*.188f,-1.092f,.298f,.146f,.124f,Coal);
        B(lid,-.293f,-.377f,-.987f,.062f,.136f,.035f,Gold);
        B(lid,.292f,-.377f,-.987f,.062f,.136f,.035f,Gold);
        a.lids[n]=lid.Make(s.root,"Личный сейф  "+no);
        a.lids[n].localPosition=foot+P(0,.761f,.421f);
        var wheel=new Geo();
        wheel.Rod(-X*.143f,X*.143f,.212f,.212f,Metal,12);
        for(int j=0;j<6;j++){
            var digit=new Geo();
            B(digit,0,0,0,.209f,.194f,.021f,j%2==0?Coal:Tar);
            Structures.DepotLabel(digit,-Z*.017f,j.ToString(),.14f,Bone);
            wheel.Stamp(digit,Rx(j*60)*(-Z*.211f),1,Rx(j*60));
        }
        a.wheels[n]=wheel.Make(a.lids[n],"Наборный замок");
        a.wheels[n].localPosition=P(0,-.377f,-.912f);
        var mark=new Geo();B(mark,0,0,0,.088f,.061f,.039f,Mint);
        a.stamps[n]=mark.Make(a.lids[n],"Первый разряд");
        a.stamps[n].localPosition=P(-.29f,-.378f,-1.013f);
        // The families left in a hurry. Each room has a different trade.
        int side=n==2?-1:1;
        V bed=h+P(2.866f*side,0,-1.483f);
        void Part(float x,float y,float z,float w,float t,float d,string tint){
            g.Box(bed+P(x*side,y,z),P(w,t,d),tint);
        }
        if(n==1){
            // A chapel pew with a hymnal. The central path remains open.
            Part(0,.422f,0,1.06f,.135f,2.79f,Wood);
            Part(.47f,.862f,0,.139f,.833f,2.79f,Creosote);
            for(int k=-1;k<=1;k+=2)Part(0,.224f,k*1.15f,.842f,.45f,.16f,Board);
            Part(0,.535f,.431f,.398f,.087f,.291f,"803523");
            Part(0,.568f,.431f,.383f,.044f,.257f,Bone);
            s.Block(bed+Y*.284f,P(1.036f,.555f,2.783f));
        }else{
            Part(0,.319f,0,1.046f,.144f,2.69f,Board);
            Part(0,.489f,0,1.063f,.242f,2.568f,"afa583");
            Part(0,.599f,-.35f,1.118f,.123f,1.815f,n==0?"46585d":"7f4e3a");
            Part(0,.672f,.344f,1.131f,.079f,.211f,Bone);
            Part(-.503f,.39f,-.35f,.131f,.486f,1.81f,n==0?"46585d":"7f4e3a");
            g.Ball(bed+P(0,.691f,.898f),P(.486f,.162f,.297f),"b8ae98",9,5);
            for(int k=-1;k<=1;k+=2){
                for(int j=-1;j<=1;j+=2)Part(j*.497f,.424f,k*1.353f,.098f,.866f,.108f,Board);
                Part(0,.721f,k*1.347f,1.078f,.105f,.109f,Wood);
            }
            s.Block(bed+Y*.349f,P(1.156f,.71f,2.68f));
        }
        V shelf=ch+P(0,2.971f,.512f);
        g.Box(shelf,P(1.923f,.132f,.556f),Wood);
        for(int i=0;i<6;i++){
            V v=shelf+P((i-2.45f)*.239f,.064f,-.061f);
            if(n==0){
                Column(g,v,.381f,.098f,"2d5a50",7);Column(g,v+Y*.379f,.133f,.055f,Metal);
                Column(g,v+Y*.116f,.134f,.104f,i%2==0?Bone:Gold);
            }else if(n==1){
                g.Box(v+Y*.233f,P(.177f,.445f,.276f),i%2==0?Creosote:Dull);
                g.Box(v+Y*.311f,P(.173f,.065f,.294f),Gold);
            }else{
                Column(g,v,.232f,.098f,Zinc(i+2),9);Column(g,v+Y*.232f,.064f,.101f,Rust);
                g.Box(v+Y*.117f,P(.082f,.063f,.205f),Bone);
            }
        }
        for(int k=-1;k<=1;k+=2)g.Box(shelf+P(k*.787f,-.178f,.162f),P(.078f,.314f,.17f),Creosote);
        var photo=Print(n);
        g.Stamp(photo,h+P(1.58f*side,1.253f,2.756f),.63f,Rx(-13)*Ry(13*side));
        g.Bar(h+P(1.585f*side,.821f,2.966f),h+P(1.578f*side,1.241f,2.787f),.063f,.069f,Wood);
        // The last measured high-water mark with old chalk tally marks.
        for(int i=0;i<7;i++){
            B(g,h.x+side*3.1f,1.286f+i*.219f,h.z+3.517f,i%3==0?.357f:.159f,.042f,.025f,i==3?Red:Bone);
        }
        B(g,h.x+side*3.214f,1.941f,h.z+3.51f,.027f,1.448f,.029f,Bone);
    }
    static void PierPose(Site s,Contract game,float dt){
        var a=s.pier;var m=game.tide;
        Lit(s.powered,game.PierOn);
        bool show=game.DrawerOpen(1)&&s.cabinet.open>.5f;
        for(int i=0;i<3;i++){
            bool ours=i==game.MarkedHouse;
            Lit(a.photos[i],ours&&show);
            Lit(a.stamps[i],ours&&m.accepted>0);
            float angle=ours&&m.accepted==2?82:0;
            a.angles[i]=Mathf.MoveTowards(a.angles[i],angle,213*dt);
            a.lids[i].localRotation=Rx(a.angles[i]);
            a.wheels[i].localRotation=Rx(ours?-60*m.digit:0);
        }
        for(int i=0;i<10;i++)Lit(a.code[i],show&&i%5==game.Combination(i/5)-1);
        a.drive.localRotation=Rx(m.haul*1336);
        V load=P(-6.297f,m.HookHeight,m.HookZ);
        a.hook.localPosition=load+Y*(m.delivered?.79f:0);
        Lit(a.crate,!m.delivered);
        a.crate.localPosition=load;
        a.crate.localRotation=Ry(-23*Mathf.Clamp01(1-m.haul));
        a.trolley.localPosition=P(load.x,5.092f,load.z);
        a.rope.localPosition=a.hook.localPosition+Y*.859f;
        a.rope.localScale=P(1,5.126f-a.rope.localPosition.y,1);
        Lit(a.power,m.winch);
        Lit(a.battery,m.winch||game.WinchHandoff);
        Lit(a.warning,m.running&&Mathf.Repeat(Time.time*1.5f,1)<.58f);
    }
}
