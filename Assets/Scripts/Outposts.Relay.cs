using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    // One winding drum and two banks of five lamps. These are world geometry
    // so the person on watch can see a colleague turn the dial.
    sealed class RelayRig
    {
        public Transform root,dial,key,needle,mute;
        public readonly Transform[,] marks=new Transform[2,5];
        public readonly Transform[] lights=new Transform[3];
        public float angle;
    }
    static void BuildRelay(Site district){
        var r=district.receiver=new RelayRig();
        r.root=new GameObject("Чужой позывной").transform;
        r.root.SetParent(district.root,false);
        var s=new Site(r.root);
        var g=new Geo();
        V hut=Contract.DeskAt[3];
        district.cabinet=ToolCabinet(s,g,hut);
        Sign(g,hut+P(.12f,2.13f,.745f),"ПОЗЫВНОЙ",2.63f,.56f,"345251");
        // Two spools on a field recorder and paper tape feeding the drawer.
        V tape=hut+P(-.308f,1.321f,.023f);
        g.Box(tape,P(.68f,.335f,.36f),Tar);
        g.Box(tape-Z*.18f,P(.647f,.289f,.023f),"9e7246");
        for(int i=-1;i<=1;i+=2){
            V a=tape+P(i*.167f,.013f,-.2f);
            g.Rod(a,a-Z*.028f,.126f,.126f,Coal,16);
            g.Rod(a-Z*.024f,a-Z*.044f,.058f,.058f,Bone,10);
            for(int j=0;j<3;j++){
                V b=a+Rz(j*120)*Y*.085f-Z*.028f;
                g.Rod(b,b-Z*.009f,.019f,.019f,Silver,6);
            }
        }
        g.Box(tape+P(.028f,-.153f,-.298f),P(.378f,.017f,.25f),Bone);
        for(int i=0;i<5;i++)g.Box(tape+P(-.104f+.064f*i,-.143f,-.29f),P(.024f,.005f,.06f+.05f*(i%2)),Metal);
        V desk=Contract.RelayDesk-Contract.Mast;
        s.Block(desk+Y*.906f,P(1.944f,1.813f,.894f));
        void Box(float x,float y,float z,float w,float h,float d,string tint)
            =>g.Box(desk+P(x,y,z),P(w,h,d),tint);
        Box(0,.085f,0,2,.17f,.967f,Coal);
        Box(0,.466f,0,1.796f,.712f,.809f,"4e5e5e");
        Box(0,.492f,-.403f,1.606f,.538f,.041f,"354345");
        Stripe(g,desk+P(0,.344f,-.441f),6,.105f);
        for(int i=0;i<9;i++)Box(-.6f+i*.15f,.586f,-.433f,.089f,.178f,.046f,Tar);
        Box(0,.829f,0,2.026f,.121f,.984f,Rust);
        Box(0,1.365f,0,1.906f,.988f,.85f,"586663");
        Box(0,1.349f,-.433f,1.784f,.916f,.058f,"35373a");
        Box(0,1.551f,-.464f,1.431f,.448f,.029f,Coal);
        Box(0,1.551f,-.483f,1.323f,.407f,.018f,"132932");
        Box(0,1.551f,-.497f,1.257f,.012f,.012f,"416362");
        Box(0,1.88f,0,2.04f,.134f,1.082f,Gold);
        Box(0,1.954f,0,2.07f,.04f,1.112f,Metal);
        for(int i=-1;i<=1;i+=2){
            Box(.931f*i,1.364f,-.426f,.082f,.994f,.099f,Rust);
            for(int k=0;k<4;k++){
                V a=desk+P(.816f*i,.961f+k*.263f,-.463f);
                g.Rod(a,a-Z*.023f,.034f,.036f,Silver,6);
            }
            V foot=desk+P(i*.766f,1.963f,.236f);
            Column(g,foot,.09f,.116f,Coal);
            Column(g,foot+Y*.08f,.601f,.046f,Silver);
            for(int j=0;j<4;j++)Column(g,foot+Y*(.156f+.121f*j),.057f,.095f,Bone);
            Cable(g,foot+Y*.605f,desk+P(i*.753f,1.502f,.412f),.126f,.038f);
            Box(.599f*i,1.074f,-.463f,.417f,.353f,.022f,Coal);
        }
        for(int row=0;row<2;row++)for(int k=0;k<5;k++){
            V a=desk+P(-.482f+k*.241f,1.564f-.193f*row,-.512f);
            g.Box(a+Y*.083f+Z*.012f,P(.139f,.166f,.01f),"263839");
            var led=new Geo();
            led.Box(Y*.077f,P(.117f,.154f,.017f),row==0?Mint:Amber);
            var pin=r.marks[row,k]=led.Make(s.root,row==0?"Лента":"Эфир");
            pin.localPosition=a;
        }
        var wheel=new Geo();
        wheel.Rod(V.zero,-Z*.086f,.148f,.139f,"bf863c",16);
        wheel.Rod(-Z*.084f,-Z*.113f,.124f,.118f,Tar,16);
        B(wheel,0,.061f,-.115f,.028f,.116f,.016f,Bone);
        r.dial=wheel.Make(s.root,"Настройка");
        r.dial.localPosition=desk+P(-.585f,1.082f,-.476f);
        var key=new Geo();
        key.Rod(V.zero,-Z*.091f,.123f,.114f,"b74d24",12);
        key.Rod(-Z*.091f,-Z*.097f,.071f,.072f,Gold,12);
        r.key=key.Make(s.root,"Передать");
        Box(0,1.104f,-.473f,.664f,.215f,.032f,"c7a972");
        for(int k=-8;k<=8;k++)Box(.035f*k,1.16f,-.495f,.011f,k%4==0?.096f:.051f,.012f,Tar);
        var arrow=new Geo();
        B(arrow,0,0,0,.021f,.211f,.019f,"9e3919");
        r.needle=arrow.Make(s.root,"Шкала");
        var fault=new Geo();
        B(fault,0,.952f,-.505f,.384f,.033f,.027f,Red);
        r.mute=fault.Make(s.root,"Помехи");r.mute.localPosition=desk;
        for(int i=0;i<3;i++)BuildRescuePost(s,r,g,i);
        g.Make(s.root,"Линия связи");
    }
    static void BuildRescuePost(Site s,RelayRig r,Geo g,int i){
        V p=Contract.RelayPost(i)-Contract.Mast;
        s.Block(p+Y*.3555f,P(1.472f,.711f,1.108f));
        s.Block(p+P(0,1.54f,.492f),P(.774f,1.696f,.156f));
        g.Box(p+Y*.091f,P(1.48f,.205f,1.102f),Slab);
        g.Box(p+Y*.42f,P(1.316f,.508f,.997f),"3b5050");
        g.Box(p+Y*.6545f,P(1.47f,.113f,1.11f),Metal);
        Stripe(g,p+P(0,.39f,-.503f),5,.098f);
        for(int j=-1;j<=1;j+=2){
            V a=p+P(j*.599f,.211f,-.503f);
            g.Box(a+Y*.216f,P(.101f,.458f,.069f),Rust);
            g.Box(a+Y*.316f-Z*.038f,P(.056f,.092f,.015f),Bone);
            Column(g,p+P(j*.303f,.671f,.493f),1.49f,.077f,Metal);
        }
        g.Box(p+P(0,1.83f,.49f),P(.85f,.551f,.151f),Coal);
        Sign(g,p+P(0,1.81f,.422f),Contract.PostNames[i].ToUpperInvariant(),1.72f,.463f,"285153");
        Column(g,p+P(0,2.119f,.488f),.446f,.142f,Bone);
        Column(g,p+P(0,2.12f,.488f),.093f,.224f,Metal);
        Column(g,p+P(0,2.531f,.488f),.091f,.212f,Metal);
        Column(g,p+P(0,2.619f,.488f),.67f,.032f,Silver);
        var lamp=new Geo();
        Column(lamp,V.zero,.308f,.159f,Mint,10);
        r.lights[i]=lamp.Make(s.root,"Маяк "+Contract.PostNames[i]);
        r.lights[i].localPosition=p+P(0,2.217f,.488f);
    }
    static void RelayPose(Site site,Contract c,float dt){
        RelayRig r=site.receiver;
        var b=c.band;
        bool on=c.stations[3]==2&&!b.claimed;
        float turn=62-31*b.dial;
        r.angle=dt<=0?turn:Mathf.MoveTowards(r.angle,turn,dt*437);
        r.dial.localRotation=Rz(r.angle);
        float shift=-r.angle*.00452f;
        V anchor=Contract.RelayDesk-Contract.Mast;
        r.needle.localPosition=anchor+P(shift,1.103f,-.512f);
        r.key.localPosition=anchor+P(.585f,1.082f,b.Live?-.433f:-.476f);
        Lit(r.mute,on&&b.jam>0);
        int slot=c.BeatIndex%7;
        for(int row=0;row<2;row++){
            int pattern=row==0?c.CallCode:c.Wave(b.dial);
            for(int j=0;j<5;j++){
                var beat=r.marks[row,j];
                Lit(beat,on&&(row==0?c.DrawerOpen(3):b.jam<=0));
                float width=c.LitBeat(pattern,j)?1.35f:1;
                beat.localScale=P(width,Contract.LongBeat(pattern,j)?1:.4f,1);
            }
        }
        for(int k=0;k<3;k++){
            bool high=c.LitBeat(c.PostCode(k),slot);
            Lit(r.lights[k],on&&b.Live&&b.jam<=0&&high);
        }
    }
}
