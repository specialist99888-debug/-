using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

// Survey coordinates. No transforms or art need to be loaded to run server-side tests.
public static partial class Outposts
{
    static readonly V[,] panels = {
        {new(-11.82f,0,.61f), new(-8.06f,0,.58f)},
        {new(3.683f,.27f,-11), new(17.428f,.27f,5)},
        {new(-3,0,-9), new(8.15f,0,18.64f)},
        {new(-9,0,-5), new(4,0,8)},
        {new(-6,0,-5), new(6,0,10)},
        {new(-10,0,-7), new(8,0,10)}
    };
    static readonly V[,] supply = {
        {new(-11,0,-4), new(8,0,-6), new(-6,0,12)},
        {new(-15.81f,.275f,5.91f), new(0,.275f,19), new(18.22f,.27f,-2.36f)},
        {new(-3.1f,0,9), new(-2,0,23), new(18.52f,0,18.79f)},
        {new(-12,0,-2), new(1,0,5), new(10,0,15)},
        {new(-9,0,-3), new(7,0,2), new(-6,0,13)},
        {new(-6,0,-5), new(2.12f,0,7), new(15,0,-3)}
    };
    static readonly V[] accents = {
        new(-6,2,1.3f),new(0,3,-2),new(.6f,4,12),
        new(1,4,6),new(0,2.4f,5),new(0,4,6)
    };
    public static V Station(int id,int stage)=>panels[id,stage];
    public static V Approach(int id,int stage)=>Station(id,stage)-1.65f*Z;
    public static V Loot(int id,int index)=>supply[id,index];
    public static V PierLight(float x,float z)=>P(x+(x>0?.96f:-.96f),2.104f,z+2.127f);
    public static V Accent(int id)=>accents[id];

    static readonly V X=V.right,Y=V.up,Z=V.forward;
    static readonly string[] WoodSet={"704039","87533b","8c6245","653d36","774738","955c40"};
    static readonly string[] ZincSet={"514850","5c5356","4a414b","4c4648","64585b"};
    const string Coal="231f2b",Tar="342936", Metal="4d4651",Silver="948482",Slab="807773",Dull="534b4b",
        Board="704232",Wood="985b38",Creosote="492d2d",Gold="e49929",Rust="9f4730",Bone="ebdeb7",
        Amber="!ffb036",Hot="!ffda74",Red="!fc421d",Mint="!38eed0",Green="!94ff5a";
    static Q Ry(float degrees)=>Q.AngleAxis(degrees,Y);
    static Q Rz(float degrees)=>Q.AngleAxis(degrees,Z);
    static Q Rx(float degrees)=>Q.AngleAxis(degrees,X);
    static string Timber(int i)=>WoodSet[(i&0x7fffffff)%WoodSet.Length];
    static string Zinc(int i)=>ZincSet[(i&0x7fffffff)%ZincSet.Length];
    static V P(float x,float y,float z)=>new V(x,y,z);

    sealed class Site
    {
        public readonly Transform root;
        public readonly Transform[] lights=new Transform[2], switches=new Transform[2];
        public Transform powered, motion, firstCircuit, trace;
        public int active=-1;
        public Cabinet cabinet;
        public SawAssembly saw;
        public PitRig cage;
        public PierRig pier;
        public RelayRig receiver;
        public CultureRig still;
        public ChannelRig canal;
        public Site(Transform parent){root=parent;}
        public void Block(V p,V size){
            var box=root.gameObject.AddComponent<BoxCollider>();box.center=p;box.size=size;
        }
        public void Floor(V center,V size,string cue){
            Block(center,size);Footing.Register(root,center,size,cue);
        }
        public void Block(float x,float y,float z,float w,float h,float d)=>Block(P(x,y,z),P(w,h,d));
    }
    static readonly Site[] sites=new Site[6];
    public static void Build(int id,Transform site)
    {
        var s=sites[id]=new Site(site);
        var g=new Geo();
        var lit=new Geo();
        switch(id)
        {
            case 0:Sawmill(s,g,lit);break;
            case 1:Village(s,g,lit);break;
            case 2:Mine(s,g,lit);break;
            case 3:Tower(s,g,lit);break;
            case 4:Laboratory(s,g,lit);break;
            case 5:Dam(s,g,lit);break;
        }
        if(Contract.HasWorkshop(id))Workshop(s,g,id);
        else for(int i=0;i<2;i++)Console(s,g,panels[id,i],i);
        if(id==3)BuildRelay(s);
        if(id==4)BuildCulture(s);
        if(id==5)BuildChannel(s);
        g.Make(site,"Корпус");
        s.powered=lit.Make(site,"Линия под напряжением");
        UpdateStation(id,0);
    }
    public static void UpdateStation(int id,int completed,float progress=0)
    {
        var s=sites[id];if(s==null||!s.root)return;
        if(s.active!=completed){
            for(int i=0;i<2;i++){
                if(!s.lights[i])continue;
                s.lights[i].gameObject.SetActive(completed>i);
                s.switches[i].localRotation=Rx(completed>i?151:18);
            }
            s.powered.gameObject.SetActive(completed>=2);
            if(s.firstCircuit)s.firstCircuit.gameObject.SetActive(completed>=1);
            if(s.trace)s.trace.gameObject.SetActive(completed>=2);
            s.active=completed;
        }
        if(completed<2&&s.switches[completed])s.switches[completed].localRotation=Rx(18+133*progress);
        if(!s.motion||!s.root.gameObject.activeInHierarchy)return;
        float t=Application.isPlaying?Time.time:0;
        switch(id){
            case 0:break; // blade speed follows the motor, including its rundown
            case 1:s.motion.localPosition=Berth+Y*(Mathf.Sin(t*1.6f)*.022f);
                s.motion.localRotation=Ry(-23)*Rz(Mathf.Sin(t*1.26f)*1.17f);break;
            case 2:s.motion.localPosition=P(2.24f,.026f,20);break;
            case 3:s.motion.localRotation=Ry(completed==2?Mathf.Sin(t*.53f)*87:-37);break;
            case 4:s.motion.localRotation=Ry(t*(completed==2?38:9));
                if(completed==2)s.trace.localPosition=P(-1.5f+Mathf.Repeat(t*1.72f,3),3.315f,16.762f);
                break;
            case 5:s.motion.gameObject.SetActive(completed==2);
                s.motion.localPosition=-Y*Mathf.Repeat(t*6,1.25f);break;
        }
    }

    static void B(Geo g,float x,float y,float z,float w,float h,float d,string c,Q q=default)
        =>g.Box(P(x,y,z),P(w,h,d),c,q);
    static void Column(Geo g,V foot,float h,float r,string c,int n=8)
        =>g.Rod(foot,foot+h*Y,r,r,c,n);
    static void Cable(Geo g,V a,V b,float sag,float thickness=.045f)
    {
        V prev=a;
        for(int i=1;i<=10;i++){
            float u=i*.1f;
            V p=V.Lerp(a,b,u)-Y*(4*sag*u*(1-u));
            g.Bar(prev,p,thickness,thickness,Coal);prev=p;
        }
    }
    static void Lamp(Geo g,V p,float scale=1)
    {
        Column(g,p-Y*.25f*scale,.45f*scale,.2f*scale,Amber);
        Column(g,p-Y*.17f*scale,.31f*scale,.206f*scale,Hot);
        Column(g,p-Y*.297f*scale,.093f*scale,.232f*scale,Coal);
        Column(g,p+Y*.151f*scale,.071f*scale,.23f*scale,Metal);
        g.Rod(p+Y*.217f*scale,p+Y*.36f*scale,.27f*scale,.11f*scale,Rust,8);
        for(int i=0;i<4;i++){
            V d=Ry(45+i*90)*X*.224f*scale;
            g.Bar(p+d-Y*.25f*scale,p+d+Y*.2f*scale,.029f*scale,.029f*scale,Coal);
        }
    }
    static void Sign(Geo g,V p,string text,float w,float h,string plate=Rust,string paint=Bone)
    {
        g.Box(p,P(w+.18f,h+.19f,.17f),Coal);
        g.Box(p-Z*.084f,P(w,h,.086f),plate);
        for(int i=-1;i<=1;i+=2)
        for(int j=-1;j<=1;j+=2){
            var a=p+X*(w*.5f-.13f)*i+Y*(h*.5f-.12f)*j-Z*.127f;
            g.Rod(a,a-Z*.045f,.055f,.054f,Silver,6);
        }
        Structures.DepotLabel(g,p-Z*.136f,text,Mathf.Min(.78f*h,(w-.73f)*1.13f/text.Length),paint);
    }
    static void Stripe(Geo g,V p,int n,float size)
    {
        g.Box(p,P((n*2+.8f)*size,size,.032f),Coal);
        for(int j=0;j<n;j++)
            g.Box(p+P((2*j+1-n)*size,0,-.021f),P(size*.76f,size*.84f,.022f),Gold,Rz(-34));
    }
    static void Console(Site s,Geo g,V p,int index)
    {
        s.Block(p+Y*.95f,P(1.43f,1.9f,.81f));
        void Box(float x,float y,float z,float w,float h,float d,string c)
          =>g.Box(p+P(x,y,z),P(w,h,d),c);
        Box(0,.102f,0,1.69f,.204f,1.02f,Metal);
        Box(0,.55f,0,1.19f,.71f,.64f,Tar);
        Box(0,1.28f,0,1.421f,1.23f,.69f,Coal);
        Box(0,1.31f,-.076f,1.339f,1.066f,.556f,index==0?"cb771d":"a45533");
        Box(0,1.859f,-.055f,1.53f,.104f,.989f,Metal);
        Stripe(g,p+P(0,.643f,-.349f),4,.152f);
        for(int i=-1;i<=1;i+=2){
            Box(.562f*i,.536f,-.332f,.06f,.721f,.068f,Silver);
            for(int j=-1;j<=1;j+=2){
                V off=p+P(i*.593f,1.29f+.44f*j,-.353f);
                g.Rod(off,off-Z*.021f,.043f,.037f,Metal,6);
            }
        }
        // Each contactor has a numbered escutcheon, an armature and a physical status gauge.
        Box(-.292f,1.337f,-.376f,.517f,.781f,.092f,Coal);
        Structures.DepotLabel(g,p+P(-.292f,1.313f,-.424f),index==0?"1":"2",.535f,Hot);
        Box(.281f,1.303f,-.395f,.472f,.796f,.114f,Metal);
        Box(.281f,1.303f,-.457f,.191f,.647f,.04f,Coal);
        var hinge=new Geo();
        hinge.Rod(-X*.171f,X*.171f,.117f,.115f,Silver);
        hinge.Bar(-Z*.031f,-Y*.31f-Z*.127f,.084f,.082f,Silver);
        hinge.Rod(P(-.207f,-.31f,-.127f),P(.207f,-.31f,-.127f),.087f,.087f,Gold);
        s.switches[index]=hinge.Make(s.root,"Рубильник");
        s.switches[index].localPosition=p+P(.28f,1.302f,-.545f);
        Box(0,1.925f,-.035f,.522f,.129f,.419f,Metal);
        Column(g,p+Y*1.962f,.27f,.163f,Red);
        Column(g,p+Y*2.236f,.039f,.184f,Coal);
        var on=new Geo();
        Column(on,p+Y*1.957f,.285f,.171f,Green);
        for(int j=0;j<5;j++){
            Box(-.35f+j*.175f,.383f,-.332f,.125f,.18f,.04f,Coal);
            on.Box(p+P(-.35f+j*.175f,.383f,-.356f),P(.097f,.145f,.018f),Green);
        }
        s.lights[index]=on.Make(s.root,"Контакт");
    }
    static void Crate(Site s,Geo g,float x,float y,float z,float size=1,float turn=0)
    {
        Structures.DepotCrate(g,P(x,y,z),size,turn);
        s.Block(x,y+.45f*size,z,size*.976f,.9f*size,size*.976f);
    }
    static void Ramp(Site s,Geo g,V a,V b,float w,bool steel)
    {
        V dir=(b-a).normalized;
        Q rot=Q.LookRotation(dir,Y);
        V across=rot*X;
        V mid=(a+b)*.5f-rot*Y*.123f;
        V size=P(w,.245f,V.Distance(a,b));
        g.Box(mid,size,steel?Metal:Board,rot);
        var rail=new GameObject("Сходни").transform;rail.SetParent(s.root,false);
        rail.localPosition=mid;rail.localRotation=rot;
        rail.gameObject.AddComponent<BoxCollider>().size=size;
        Footing.Register(rail,V.zero,size,steel?"metal":"wood");
        int n=Mathf.CeilToInt(V.Distance(a,b)*2);
        for(int j=0;j<n;j++){
            V p=V.Lerp(a,b,(j+.5f)/n);
            g.Box(p,P(w+.04f,.068f,.24f),steel?Zinc(j):Timber(j),rot);
        }
        for(int i=-1;i<=1;i+=2){
            V offset=across*(w*.5f-.07f)*i;
            var l=a+offset;var r=b+offset;
            for(int j=0;j<6;j++){
                V p=V.Lerp(l,r,j*.2f);
                g.Bar(p,p+Y*1.11f,.092f,.094f,steel?Metal:Board);
            }
            g.Bar(l+Y*1.095f,r+Y*1.095f,.113f,.102f,steel?Gold:Wood);
        }
    }
}

// Reuse the camp's metalwork and stencilled typography.
public static partial class Structures
{
    internal static void DepotCrate(Geo g,V p,float size,float turn)=>Crate(g,p,size,turn);
    internal static void DepotLogs(Geo g,V p,int n,float r,float length,bool across)=>LogStack(g,p,n,r,length,across);
    internal static void DepotLabel(Geo g,V center,string text,float height,string color)
    {
        float u=height/7f;
        V p=center-X*u*(text.Length-1)*3;
        foreach(char ch in text){
            string strokes=ch switch {
                '3'=>"06464643431343404000",
                '4'=>"060303464640",
                '5'=>"46060603034343404000",
                '6'=>"46060600004040434303",
                '8'=>"00060646464040000343",
                '9'=>"40004046460606030343",
                '0'=>"0006064646404000",
                'Ш'=>"0600004040462026",
                'Щ'=>"06010141414621264150",
                'Х'=>"00460640",
                'Н'=>"000640460343",
                'З'=>"0616364544434323434241404000",
                'Б'=>"00060646034343404000",
                'Ы'=>"06000323232020004046",
                'Ь'=>"0600034343404000",
                'Я'=>"4046461616050504142323432300",
                'Ц'=>"06000030303630404041",
                'Й'=>"0006004646401737",
                'Ю'=>"000603131016164646404010",
                'Э'=>"0516163636454541413030014323",
                'Ф'=>"20260005054545404000",
                _=>null
            };
            if(strokes==null)Label(g,p,X,ch.ToString(),height,color);
            else for(int i=0;i+3<strokes.Length;i+=4){
                V a=p+u*((strokes[i]-'2')*X+(strokes[i+1]-'3')*Y);
                V b=p+u*((strokes[i+2]-'2')*X+(strokes[i+3]-'3')*Y);
                V d=(b-a).normalized*u*.48f,e=Vector3.Cross(Z,d);
                g.Quad(a-d+e,b+d+e,b+d-e,a-d-e,color);
            }
            p+=6*u*X;
        }
    }
}
