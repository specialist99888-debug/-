using UnityEngine;
using System.Collections.Generic;
using V = UnityEngine.Vector3;

public sealed class ResinField
{
    public sealed class Deposit
    {
        public V p;
        public int kind;
        public Transform art;
        public int Hits => kind==0 ? 2 : 1;
    }
    public readonly List<Deposit> nodes = new();
    public static readonly string[] Names={"Дрова","Живая смола","Детали","Чёрная смола"};
    public static readonly int[] Prices={30,65,90,145};
    readonly Transform scene;
    readonly System.Random rng = new(173);
    readonly V up=V.up;
    float R(float a=0,float b=1)=>a+(float)rng.NextDouble()*(b-a);
    string Pick(string[] s)=>s[rng.Next(s.Length)];
    static V Dir(float a)=> new V(Mathf.Cos(a),0,Mathf.Sin(a));
    static float Road(float z) => 2.4f*Mathf.Sin((z-12)*.172f);
    static bool Clearing(V p,float r=0)=>Mathf.Abs(p.x)<12.6f+r && p.z>-13-r && p.z<12.5f+r
        || Mathf.Abs(p.x)<6+r&&p.z>=-30-r&&p.z<-10+r || p.z>46-r&&p.z<64+r&&p.x>-7-r&&p.x<19+r;
    static bool Path(V p,float r=0)=>p.z>10&&Mathf.Abs(p.x-Road(p.z))<2.15f+r || Mathf.Abs(p.z)<2+r || p.z<-10&&Mathf.Abs(p.x)<3+r;
    readonly string[] ground={"66613c","6e683e","59583b","555435","67653a","8c784a"};
    readonly string[] earth={"9b7758","987659","826149","977154","775a4a","81624c"};
    readonly string[] rock={"655b59","665e5e","524b4f","736764","49474a"};
    readonly string[] leaf={"727531","555d31","a39c42","91903b","6a702d","878344"};
    readonly string[] conifer={"314739","243e37","385341","3c5235","293b31","4b5c3a"};
    readonly string[] bark={"553630","644031","432f2c","4b302b","75503b","322729"};
    readonly List<V> trunks=new();
    public ResinField(Transform parent)
    {
        scene=parent;
        var floor=scene.gameObject.AddComponent<BoxCollider>();
        floor.size=new V(125,.4f,165);floor.center=new V(0,-.2f,14);
        var g=new Geo();
        g.Box(new V(0,-.22f,12),new V(260,.31f,250),"585338");
        // Scuffed yard and the two tracks winding through it.
        V Point(int x,int z)=>new V(x+.24f*Mathf.Sin(x*73+z*2),-.021f+.008f*Mathf.Cos(z*x*7),z+.22f*Mathf.Cos(z*37+x*5));
        for(int z=-41;z<76;z++)for(int x=-52;x<52;x++){
            V a=Point(x,z), b=Point(x+1,z), c=Point(x+1,z+1),d=Point(x,z+1);
            bool path=Path(a,R(-.7f,.55f))||Clearing(a,R(-2,1));
            var colors=path?earth:ground;
            g.Tri(a,c,b,Pick(colors)); g.Tri(a,d,c,Pick(colors));
            if(R()<.25f) {
                var off=new V(x+R(),-.009f,z+R());
                float w=R(.04f,.42f);
                g.Tri(off,off+V.right*w,off+V.forward*w*.6f,Pick(colors));
            }
        }
        for(int i=0;i<1300;i++){
            var p=new V(R(-39,39),0,R(-32,62));
            if(i<440)p=new V(R(-13,13),0,R(-12,46));
            if(Path(p)||Clearing(p)){
                float s=R(.034f,.19f);
                if(R()<.32f)g.Bar(p,p+Dir(R(0,6.28f))*s*4,.04f,.033f,Pick(bark));
                else g.Ball(p,new V(s,s*.32f,s*.8f),Pick(rock),5,3);
            }
        }
        // Mud, chips and reflecting pools in the wheel ruts.
        for(int i=0;i<245;i++){
            var z=R(-11,46);
            var p=new V(z>12?Road(z)+R(-1.6f,1.6f):R(-9,9),-.007f,z);
            var s=R(.1f,1.21f); bool puddle=R()<.25f;
            g.Ball(p,new V(s,.005f,s*.46f),puddle?"5e6568":Pick(bark),7,2);
            if(puddle)for(int j=0;j<4;j++){
                var a=p+new V(R(-.45f,.45f)*s,.007f,R(-.23f,.23f)*s);
                g.Tri(a,a+V.right*s*R(.12f,.58f),a+V.forward*.042f,j%2==0?"b6aa95":"829196");
            }
        }
        g.Make(scene,"Глина, колеи и лужи");
        g=new Geo();
        for(int i=0;i<3200;i++){
            float z=R(-37,69);
            V p=new V(i<700?Road(z)+R(-6,6):R(-47,47),0,z);
            if(Clearing(p,R(-1,.2f))||Path(p,R(-.55f,.13f)))continue;
            float size=R(.17f,.74f); 
            for(int j=0;j<8;j++){
                float angle=R(0,6.28f);
                V axis=Dir(angle)*size*R(.4f,1), side=Dir(angle+1.57f)*size*.122f;
                V tip=p+axis+up*size*R(.33f,.98f),mid=p+axis*.5f+up*size*.57f;
                string shade=Pick(leaf);
                g.Tri(p,mid-side,mid+side,shade);
                g.Tri(mid-side,tip,mid+side,shade);
            }
        }
        g.Make(scene,"Папоротники");
        g=new Geo();
        // Intentional landmarks on each route, then a reproducible stand of trees.
        V[] chosen={new(-3.4f,0,14.4f),new(5.3f,0,15.2f),new(-2,0,20),new(6.6f,0,23),
             new(-4.3f,0,30),new(-7.3f,0,35),new(-6,0,39),new(16,0,44),new(-16,0,3.8f),new(15,0,-3.6f),new(22,0,4)};
        for(int i=0;i<chosen.Length;i++){ Pine(g,chosen[i],R(14,22),true); Node(chosen[i],i%3==1?0:1); }
        for(int i=0;i<3700;i++){
            var p=new V(R(-88,88),0,R(-72,110));
            if(Clearing(p,.45f)||Path(p,.4f)||(Mathf.Abs(p.x)<25 && p.z> -36 && p.z< -12 || p.z>28 && p.z<60 && p.x> -5.3f && p.x<17))continue;
            bool far=Mathf.Abs(p.x)>44||p.z< -34||p.z>66;
            if(!far&&trunks.Exists(q=>(q-p).sqrMagnitude<10))continue;
            if(far&&i>1970)continue;
            float h=R(11,25)+(far?R(2,18):0);
            Pine(g,p,h,!far);
            if(!far&&R()<.14f&&nodes.Count<82) Node(p,R()<.37f?1:0);
            if(i%90==0){g.Make(scene,"Ельник");g=new Geo();}
        }
        g.Make(scene,"Бор");
        g=new Geo();
        for(int j=0;j<110;j++){
            float a=6.283f*j/110f;
            V p=Dir(a)*R(87,125)+V.forward*13;
            g.Rod(p-up*6,p+up*R(19,54)+Dir(a+.3f)*11,27,R(1,10),Pick(rock),7);
        }
        for(int i=0;i<340;i++){
            V p=new(R(-51,51),0,R(-43,72));
            if(Path(p,.8f)||Clearing(p,.8f))continue;
            bool edge=Mathf.Abs(p.x)>39||p.z< -30||p.z>61;
            float w=edge?R(3,8):R(.18f,.89f);
            float h=w*R(.55f,1.52f);
            g.Ball(p,new V(w,h,w*.92f),Pick(rock),7,5);
            g.Ball(p+up*h*.7f,new V(w*.78f,h*.34f,w*.72f),Pick(leaf),6,4);
            if(h>.45f) Solid(p,w*.80f,h);
        }
        g.Make(scene,"Мшистые валуны");
        V[] scrap={new(-3.8f,0,24),new(-1,0,45),new(-3,0,50),new(3,0,46),new(6,0,48),new(16,0,-2),new(-17,0,-2),new(26,0,1.8f)};
        foreach(var p in scrap)Node(p,2);
        V[] resin={new(-4,0,40),new(2.4f,0,48),new(-1.9f,0,52),new(-5,0,54),new(32,0,-2),new(-30,0,1.8f),new(28,0,3)};
        foreach(var p in resin)Node(p,3);
    }
    void Solid(V p,float r,float h){
        var b=scene.gameObject.AddComponent<BoxCollider>();
        b.center=p+up*h*.5f;b.size=new V(r*1.6f,h,r*1.6f);
    }
    void Pine(Geo g,V p,float h,bool near)
    {
        float w=near?.38f+h*.008f:.39f;
        V tilt=Dir(R(0,6.28f))*R(.12f,1.6f);
        V At(float v)=>p+up*h*v+tilt*v*v;
        g.Rod(p,At(.89f),w,.08f,Pick(bark),near?9:5);
        if(near){
            trunks.Add(p); Solid(p,w,6);
            for(int j=0;j<12;j++){
                var a=Dir(j*.524f);
                float y=R(1.4f,7);
                if(j%2==0)g.Tri(p+a*1.35f,At(.08f)+a*w,p+Dir(j*.524f+.7f)*w,Pick(bark));
                g.Tri(p+a*w*1.06f,p+Dir(j*.524f+.29f)*w*1.04f,At(y/h)+a*w,Pick(bark));
                if(j%3==0){
                    V start=At(.18f+.06f*j/3);
                    V end=start+a*R(.75f,1.72f)+up*R(-.86f,.45f);
                    g.Rod(start,end,.12f,.023f,Pick(bark),5);
                    g.Rod(V.Lerp(start,end,.63f),end+a*.42f+up*.32f,.048f,0,Pick(bark),4);
                }
            }
        }
        int tiers=near?7:4;
        for(int t=0;t<tiers;t++){
            float v=t/(float)tiers;
            float m=.35f+.56f*v;
            float rad=h*R(.118f,.178f)*(1-v*.68f);
            V tip=At(Mathf.Min(1.03f,m+.17f));
            int k=near?12:7;
            float start=R(0,6);
            string baseColor=Pick(conifer);
            V Point(int j,float r,float y)=>At(m)+Dir(start+j*6.283185f/k)*rad*r+up*y*rad;
            for(int j=0;j<k;j++){
                V a=Point(j,.48f,0),b=Point(j+1,.48f,0);
                V mid=Point(j,R(.78f,1.20f),R(-.58f,-.14f));
                string col=R()<.56f?baseColor:Pick(conifer);
                g.Tri(tip,a,b,col); g.Tri(a,b,mid,col);
                if(near){
                    g.Tri(tip,mid,b,col);
                    V spur=Point(j,.78f,-.13f);
                    V tangent=Dir(start+j*6.283185f/k+1.57f)*rad;
                    g.Tri(tip,Point(j,.27f,-.16f),mid,baseColor);
                    g.Tri(spur,mid+tangent*.21f-up*rad*.07f,a,baseColor);
                    g.Tri(tip,spur-tangent*.18f,mid,col);
                    g.Tri(spur-tangent*.16f,mid-tangent*.15f,a,col);
                    g.Tri(a,b,At(m-.05f),"21372f");
                }
            }
        }
    }
    void Node(V p,int kind)
    {
        var g=new Geo();
        if(kind<=1){
            // Reflective tape and cuts follow the trunk all the way around.
            g.Rod(up*.96f,up*1.16f,.61f,.60f,kind==0?"!ffa129":"!0cd5b8",10);
            g.Rod(up*.99f,up*1.03f,.618f,.614f,"392834",10);
            for(int i=0;i<7;i++){
                V a=Dir(i*.898f)*.56f+up*R(1.26f,1.54f);
                if(kind==1){
                    V bend=Dir(i*.898f+1.57f)*.11f, top=a+up*R(.22f,.72f)+bend;
                    g.Rod(a,top,.048f,.031f,"!29eecb",5);
                    g.Rod(top,top+up*.28f-bend,.033f,0,"!29eecb",5);
                    g.Rod(a,a-up*.58f-bend*.38f,.036f,.029f,"!05cbaa",5);
                    g.Ball(a-up*.57f,new V(.126f,.22f,.13f),"!05cbaa",6,4);
                    g.Ball(a-up*.54f+Dir(i*.898f)*.092f,V.one*.06f,"!9affeb",5,3);
                } else g.Bar(a,a+up*.22f+Dir(i*.898f+1.57f)*.14f,.052f,.06f,"ffbf61");
            }
        } else {
            g.Box(up*.29f,new V(1.15f,.58f,.78f),"45323a");
            for(int i=0;i<4;i++)g.Box(up*(.12f+.135f*i),new V(1.18f,.118f,.8f),i%2==1?"986048":"724234");
            for(int j=-1;j<=1;j+=2){
                V off=V.right*j*.43f;
                g.Box(off+up*.31f,new V(.096f,.64f,.85f),"35323b");
                g.Box(off+up*.5f,new V(.053f,.082f,.87f),"!ffca52");
            }
            if(kind==3)for(int j=0;j<12;j++){
                V a=new(R(-.45f,.45f),.55f,R(-.32f,.32f));
                V b=a+up*R(.15f,.55f)+V.right*R(-.16f,.16f);
                g.Rod(a,b,.18f,.08f,j%2==0?"50265f":"261d37",5);
                g.Rod(b,b+up*.12f,.08f,0,"!bd52ff",5);
            } else {
                g.Box(up*.74f,new V(1.19f,.32f,.81f),"db8735");
                g.Box(up*.74f,new V(.61f,.14f,.83f),"!ffce61");
            }

        }
        var art=g.Make(scene,Names[kind]);art.position=p;
        nodes.Add(new Deposit{p=p,kind=kind,art=art});
    }
}
