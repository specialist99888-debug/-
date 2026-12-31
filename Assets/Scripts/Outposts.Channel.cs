using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    sealed class ChannelRig
    {
        public Transform root,barrier,deck,surface,spray,wheel,lockWheel,amber,green,
            slow,high,ready,red,needle,catchZone;
        public readonly Transform[] bolts=new Transform[3];
    }
    const float Axis=Contract.DamX,Pier=Contract.Gallery,Mouth=Contract.Intake,Bed=Contract.Sill;
    const string Turquoise="286266",Verdigris="447579",SteelBlue="343f4f";
    static void BuildChannel(Site yard){
        var r=yard.canal=new ChannelRig();
        r.root=new GameObject("Канал 03").transform;r.root.SetParent(yard.root,false);
        var s=new Site(r.root);
        var g=new Geo();
        // Keep the archive entrance clear. Approach the south gallery from
        // the switchyard, alongside the transformer rather than through it.
        V center=P(18.14f,(Pier-.06f)*.5f,-14.606f);
        V span=P(9.338f,Pier+.06f,3.572f);
        g.Box(center,span,"605651");s.Floor(center,span,"metal");
        for(int i=0;i<15;i++){
            float x=13.785f+i*.623f;
            B(g,x,Pier-.034f,-14.606f,.614f,.081f,3.568f,Zinc(i));
            B(g,x,Pier*.52f,-16.399f,.535f,.811f,.109f,"453f42");
            B(g,x,Pier*.52f,-16.468f,.417f,.705f,.079f,"383439");
        }
        B(g,18.14f,Pier-.083f,-16.423f,9.42f,.176f,.091f,Gold);
        Ramp(s,g,P(8.47f,.025f,-14.606f),P(13.47f,Pier,-14.606f),2.79f,true);
        for(int i=0;i<5;i++){
            V arm=P(13.536f+i*2.293f,Pier,-16.31f);
            Column(g,arm,1.08f,.062f,Gold);
            Column(g,arm,.198f,.106f,Metal);
            if(i%2==0)Lamp(g,arm+Y*1.234f,.629f);
        }
        for(int j=0;j<2;j++)B(g,18.135f,Pier+.553f+.509f*j,-16.31f,9.266f,.082f,.071f,Gold);
        s.Block(18.135f,Pier+.536f,-16.31f,9.266f,1.074f,.095f);
        for(int z=0;z<3;z++)B(g,22.72f,Pier+.557f,-16.23f+z*1.617f,.117f,1.114f,.126f,Metal);
        B(g,22.72f,Pier+1.092f,-14.606f,.111f,.123f,3.384f,Gold);
        s.Block(22.72f,Pier+.524f,-14.606f,.129f,1.054f,3.384f);
        yard.cabinet=ToolCabinet(s,g,Contract.DeskAt[5]);
        // Both emergency and normal routes share the same mouth. The
        // inside ramp is always present, even while the channel refills.
        V start=P(Axis,Pier,Mouth),end=P(Axis,Bed,-9.027f);
        var slope=Quaternion.LookRotation(end-start,Y);
        V rampCenter=(start+end)*.5f-slope*Y*.092f;
        V dims=P(4.21f,.184f,V.Distance(start,end));
        g.Box(rampCenter,dims,SteelBlue,slope);
        var part=new GameObject("Спуск к сейфу").transform;
        part.SetParent(r.root,false);part.localPosition=rampCenter;part.localRotation=slope;
        part.gameObject.AddComponent<BoxCollider>().size=dims;
        Footing.Register(part,V.zero,dims,"metal");
        for(int i=0;i<13;i++){
            V at=V.Lerp(start,end,(i+.5f)/13);
            g.Box(at,P(4.202f,.043f,.237f),Zinc(i),slope);
            foreach(float side in new[]{-1.782f,1.782f})
                g.Box(at+X*side+Y*.023f,P(.262f,.013f,.234f),i%2==0?Coal:Gold,slope);
        }
        B(g,Axis,Bed-.115f,-4.111f,4.2f,.23f,9.838f,Metal);
        s.Floor(P(Axis,Bed-.115f,-4.111f),P(4.2f,.23f,9.838f),"metal");
        for(int i=0;i<30;i++){
            B(g,Axis,Bed-.017f,-8.858f+.312f*i,4.206f,.045f,.243f,i%2==0?"505052":"494147");
            for(int j=-1;j<=1;j+=2)B(g,Axis+j*1.53f,Bed-.017f,-8.858f+.312f*i,.158f,.066f,.238f,"93746a");
        }
        // Open steel railings keep the monster visible in the water. All
        // solids belong to the optional site, so a legacy room has none.
        for(int k=-1;k<=1;k+=2){
            float x=Axis+k*2.25f;
            B(g,x,.553f,-5.482f,.333f,1.34f,14.68f,"726766");
            B(g,x,1.219f,-5.482f,.381f,.087f,14.68f,SteelBlue);
            s.Block(x,1.77f,-5.482f,.344f,3.902f,14.68f);
            for(int j=0;j<7;j++){
                float z=-12.69f+j*2.385f;
                B(g,x+k*.096f,1.698f,z,.268f,3.492f,.28f,Metal);
                B(g,x,2.292f,z,.147f,2.22f,.155f,Gold);
                B(g,x,1.412f,z,.205f,.383f,.201f,Rust);
                B(g,x,3.371f,z,.238f,.21f,.253f,Silver);
                if(j%2==0&&j!=0)Lamp(g,P(x,3.672f,z),.861f);
                if(j>0)g.Bar(P(x,1.358f,z-2.389f),P(x,3.239f,z),.07f,.075f,Dull);
                for(int l=0;l<3;l++)B(g,x-k*.174f,.283f+.343f*l,z,l==2?.048f:.026f,.055f,.43f,l==2?Hot:Bone);
            }
            for(int j=0;j<4;j++)B(g,x,1.719f+j*.537f,-5.538f,.106f,.078f,14.435f,j==3?Gold:Metal);
            g.Rod(P(x+k*.193f,.729f,-12.743f),P(x+k*.193f,.729f,1.555f),.106f,.106f,Rust,9);
            for(int j=0;j<6;j++){
                V a=P(x+k*.193f,.729f,-12.594f+2.644f*j);
                g.Rod(a,a+Z*.168f,.177f,.177f,Metal,10);
            }
        }
        ChannelControls(r,s,g);
        ChannelVault(r,s,g);
        g.Make(r.root,"Бетонный жёлоб");
        ChannelBridge(r);
    }
    static void ChannelControls(ChannelRig r,Site s,Geo g){
        V v=Contract.SelectorAt;
        void Part(float x,float y,float z,float w,float h,float d,string tint)
            =>g.Box(v+P(x,y,z),P(w,h,d),tint);
        s.Block(v+Y*.87f,P(1.721f,1.74f,.949f));
        Part(0,.08f,0,1.873f,.156f,1.103f,Coal);
        Part(0,.878f,0,1.604f,1.614f,.827f,Turquoise);
        Part(0,1.246f,-.409f,1.409f,.834f,.126f,Coal);
        Part(0,1.661f,-.055f,1.739f,.217f,.979f,Gold);
        Part(0,.324f,-.416f,1.414f,.499f,.081f,SteelBlue);
        for(int j=-3;j<=3;j++)Part(j*.155f,.327f,-.464f,.059f,.281f,.017f,Coal);
        Stripe(g,v+P(0,.666f,-.437f),6,.105f);
        Sign(g,v+P(0,2.028f,0),"НАСОС",1.695f,.453f,Turquoise);
        r.wheel=ValveWheel(r.root,v+P(0,1.12f,-.583f),.259f,Rust);
        for(int k=-1;k<=1;k+=2){
            Part(k*.501f,1.132f,-.496f,.287f,.419f,.147f,Metal);
            Part(k*.501f,1.133f,-.572f,.192f,.314f,.071f,SteelBlue);
            var active=new Geo();
            active.Box(v+P(k*.501f,1.133f,-.616f),P(.161f,.262f,.056f),k==-1?Green:Amber);
            var lamp=active.Make(r.root,k==-1?"К мосту":"К сейфу");
            if(k==-1)r.green=lamp;else r.amber=lamp;
            Structures.DepotLabel(g,v+P(k*.501f,1.433f,-.479f),k==-1?"I":"II",.129f,Bone);
            V a=P(Axis+k*2.04f,Pier,-12.796f);
            g.Box(a+Y*1.637f,P(.281f,3.399f,.327f),Dull);
            g.Box(a+Y*1.104f-Z*.162f,P(.204f,1.762f,.113f),Gold);
            g.Box(a+Y*1.954f-Z*.167f,P(.237f,.324f,.161f),Coal);
            B(g,Axis+k*2.04f,Pier+2.901f,-12.976f,.32f,.423f,.252f,Metal);
        }
        B(g,Axis,Pier+3.156f,-12.799f,4.533f,.489f,.492f,SteelBlue);
        Sign(g,P(Axis,Pier+3.143f,-13.02f),"КАНАЛ   03",3.145f,.56f,Turquoise);
        for(int i=-1;i<=1;i+=2){
            var glow=new Geo();
            for(int k=-1;k<=1;k+=2)B(glow,Axis+k*2.04f,Pier+1.954f,-13.089f,.167f,.224f,.136f,i==-1?Red:Green);
            if(i==-1)r.red=glow.Make(r.root,"Затвор закрыт");else r.ready=glow.Make(r.root,"Можно идти");
        }
    }
    static void ChannelVault(ChannelRig r,Site s,Geo g){
        V v=Contract.ChannelEnd-Contract.DamOrigin;
        void Part(float x,float y,float z,float w,float h,float d,string tint)
            =>g.Box(v+P(x,y,z),P(w,h,d),tint);
        s.Block(v+Y*1.873f,P(4.382f,3.951f,1.103f));
        Part(0,1.886f,.13f,4.522f,3.981f,1.275f,"5c5452");
        Part(0,2.707f,-.574f,3.762f,1.512f,.152f,SteelBlue);
        Part(0,3.808f,0,4.735f,.218f,1.813f,Metal);
        Part(0,1.22f,-.497f,4.349f,.158f,.095f,Gold);
        Sign(g,v+P(0,3.218f,-.642f),"ЯЧЕЙКА  17",2.63f,.486f,Turquoise);
        for(int i=-1;i<=1;i+=2){
            Part(1.761f*i,1.791f,-.592f,.217f,3.597f,.172f,Metal);
            Part(1.761f*i,2.038f,-.686f,.117f,1.196f,.054f,Gold);
            Lamp(g,v+P(i*1.753f,3.207f,-.759f),.792f);
            for(int j=0;j<21;j++)Part(i*1.321f,.119f+j*.166f,-.56f,.219f,.064f,.084f,"473d42");
        }
        Part(0,.655f,-.536f,2.2f,1.135f,.105f,Coal);
        Part(0,2.227f,-.581f,2.277f,1.682f,.151f,Coal);
        var high=new Geo();var low=new Geo();
        for(int j=0;j<7;j++){
            B(high,0,.378f-j*.127f,0,2.11f,.119f,.079f,j==3?Rust:Verdigris);
            B(low,0,.423f-j*.141f,0,2.073f,.132f,.055f,Zinc(3+j));
        }
        B(high,0,-.409f,-.089f,.791f,.087f,.172f,Gold);
        B(high,0,-.069f,-.067f,.312f,.314f,.054f,Coal);
        B(high,0,-.069f,-.113f,.184f,.183f,.078f,Green);
        r.high=high.Make(r.root,"Верхний люк");r.high.localPosition=v+P(0,2.252f,-.713f);
        B(low,0,.059f,-.062f,1.001f,.871f,.069f,Turquoise);
        r.slow=low.Make(r.root,"Шандор");r.slow.localPosition=v+P(0,.677f,-.625f);
        r.lockWheel=ValveWheel(r.slow,P(0,.164f,-.192f),.287f,Gold);
        for(int i=0;i<3;i++){
            var bolt=new Geo();
            V p=P(-.227f+.227f*i,-.268f,-.119f);
            B(g,v.x+p.x,v.y+.677f+p.y,v.z-.729f,.186f,.121f,.031f,Metal);
            bolt.Box(p,P(.128f,.075f,.059f),Green);
            r.bolts[i]=bolt.Make(r.slow,"Засов "+(i+1));
        }
        // The slow dial is readable both on the vault and on the HUD.
        Part(0,1.55f,-.74f,2.179f,.296f,.311f,Metal);
        Part(0,1.551f,-.909f,1.998f,.229f,.033f,Coal);
        var needle=new Geo();var zone=new Geo();
        needle.Box(V.zero,P(.043f,.203f,.027f),Hot);
        zone.Box(V.zero,P(3.564f*Contract.CatchRadius,.129f,.019f),"288261");
        r.needle=needle.Make(r.root,"Стрелка");r.catchZone=zone.Make(r.root,"Паз");
    }
    static void ChannelBridge(ChannelRig r){
        var gate=new Geo();
        B(gate,0,1.343f,0,4.047f,.186f,.176f,Gold);
        for(int i=-8;i<=8;i++)B(gate,.232f*i,1.313f,0,.079f,2.571f,.081f,Metal);
        for(int j=0;j<3;j++)B(gate,0,.113f+j*1.213f,0,3.984f,.176f,.207f,Coal);
        Stripe(gate,-Z*.122f+Y*.114f,13,.131f);
        r.barrier=gate.Make(r.root,"Решётка");r.barrier.localPosition=P(Axis,Pier,Mouth);
        var fence=r.barrier.gameObject.AddComponent<BoxCollider>();
        fence.center=P(0,1.269f,0);fence.size=P(4.138f,2.572f,.197f);
        var metal=new Geo();
        V dims=P(4.15f,.222f,13.079f);
        metal.Box(-Y*.111f,dims,SteelBlue);
        for(int j=0;j<26;j++){
            float z=-6.271f+.501f*j;
            B(metal,0,-.024f,z,4.134f,.067f,.476f,Zinc(j));
            for(int k=-1;k<=1;k+=2){
                B(metal,1.61f*k,.005f,z,.176f,.028f,.475f,j%3==2?Coal:Gold);
                B(metal,1.121f*k,.005f,z,.056f,.023f,.475f,Metal);
                if(j%5==1)metal.Bar(P(0,.017f,z),P(.429f*k,.017f,z-.374f),.09f,.018f,Bone);
            }
        }
        r.deck=metal.Make(r.root,"Подъёмный мост");
        var plate=r.deck.gameObject.AddComponent<BoxCollider>();
        plate.center=-Y*.111f;plate.size=dims;
        Footing.Register(r.deck,plate.center,dims,"metal");
        Lit(r.deck,false);
        var blue=new Geo();var foam=new Geo();
        B(blue,0,-.047f,0,4.168f,.094f,13.163f,"285065");
        for(int j=0;j<29;j++){
            float z=-6.074f+.418f*j;
            for(int k=-1;k<=1;k+=2){
                float x=k*(1.847f-.549f*Mathf.Sin(3.39f*j+k)*Mathf.Sin(3.39f*j+k));
                B(blue,x,.004f,z,.361f,.013f,.214f,"3a6a7a",Ry(5*k));
                B(foam,x+k*.023f,.018f,z,.312f,.009f,.042f,j%3==1?"709aa4":"78b2b7",Ry(8*k));
                B(foam,.723f*k+.329f*Mathf.Cos(j+k),.014f,z,.504f,.016f,.119f,"3b6877",Ry(11*k));
            }
        }
        r.surface=blue.Make(r.root,"Канал");
        r.spray=foam.Make(r.surface,"Волна");
        r.surface.localPosition=P(Axis,Contract.FullPool,-6.257f);
        Lit(r.needle,false);Lit(r.catchZone,false);Lit(r.ready,false);
        Lit(r.amber,false);foreach(var x in r.bolts)Lit(x,false);
    }
    // Called on the server as well as by local simulation. There is no
    // dependence on the camera being close enough for decorative motion.
    public static void SyncChannel(Contract game){
        var r=sites[5]?.canal;if(r==null||!r.root)return;
        var m=game.sluice;
        bool deployed=m.Deck>0;
        Lit(r.deck,deployed);
        if(deployed){
            var to=P(Axis,Mathf.Lerp(-.096f,Pier,m.Deck),-6.288f);
            if(r.deck.localPosition!=to)r.deck.localPosition=to;
        }
        float opening=m.Open?1:m.committed?Mathf.Clamp01(1-m.start/1.211f):0;
        var at=P(Axis,Pier+opening*2.868f,Mouth);
        if(r.barrier.localPosition!=at)r.barrier.localPosition=at;
    }
    static void ChannelPose(Site s,Contract game,float dt){
        var m=game.sluice;var r=s.canal;
        float time=Application.isPlaying?Time.time:0;
        Lit(r.surface,m.Water>Bed+.018f&&!m.Bridge);
        r.surface.localPosition=P(Axis,m.Water,-6.257f);
        r.spray.localPosition=Z*(.231f*Mathf.Sin(time*2.7f));
        Lit(r.red,!m.Open||m.drain&&m.left<=7&&Mathf.Repeat(time,1)<.53f);
        Lit(r.ready,m.Bridge||m.Dry&&m.left>7);
        Lit(r.green,!m.drain&&s.active==2);Lit(r.amber,m.drain&&s.active==2);
        r.wheel.localRotation=Rz(m.start*133+(m.drain?55:-55)+(m.boosted?93:0));
        r.lockWheel.localRotation=Rz(88*m.pins+22*m.Pointer);
        for(int i=0;i<3;i++)Lit(r.bolts[i],i<m.pins);
        var v=Contract.ChannelEnd-Contract.DamOrigin;
        Lit(r.needle,m.Dry&&!m.looted);Lit(r.catchZone,m.Dry&&!m.looted);
        r.needle.localPosition=v+P((m.Pointer-.5f)*1.782f,1.55f,-.973f);
        r.catchZone.localPosition=v+P((game.CatchPoint-.5f)*1.782f,1.55f,-.94f);
        float rate=dt<=0?1:dt*3.1f;
        void Open(Transform shutter,bool open){
            var size=shutter.localScale;
            shutter.localScale=P(1,Mathf.MoveTowards(size.y,open?.074f:1,rate),1);
        }
        Open(r.high,m.Bridge&&m.looted);Open(r.slow,m.drain&&m.looted);
    }
}
