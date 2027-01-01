using UnityEngine;
using K=Contract.Tackle;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// Three different working assemblies. Local -Z faces the operator. Their small
// display versions use the very same spool, shutter and resonator as in the wood.
public sealed class TrapArt
{
    const string Seal="251f2b",Pig="4a4045",Steel="857779",Rim="b6afa4",Bright="ead4a6",
        Red="c64222",Gold="f7ad36",Ochre="aa5822",Cobalt="326268",Jade="67bbb0",Reed="be773a",
        Knot="703e30",Wine="502c32",Lamp="!fabb48",Mint="!64f7cc";
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    static readonly int[] Both={-1,1};
    static V P(float x,float y,float z)=>new V(x,y,z);
    static Q Turn(float z)=>Q.AngleAxis(z,V.forward);
    static Transform Place(Geo g,Transform parent,string label,V p){
        var t=g.Make(parent,label);t.localPosition=p;return t;
    }
    public readonly Transform root;
    public readonly K kind;
    readonly float half;
    readonly Transform[] ends=new Transform[2],fingers=new Transform[2];
    readonly Transform axle,lens,shell,good,bad;
    public TrapArt(Transform parent,K type,bool display=false){
        kind=type;root=ShiftArt.Joint(parent,"Механизм    "+Contract.TrapName(type),V.zero);
        half=display?.635f:Contract.LineHalf;
        V sign;
        if(kind==K.Brake){
            for(int j=0;j<2;j++){
                int s=j*2-1;
                ends[j]=Place(Anchor(s),root,s<0?"Натяжная катушка":"Храповик",X*(half*s));
                fingers[j]=Place(Pawl(s),ends[j],"Стопор",P(-s*.168f,.674f,-.104f));
            }
            axle=Place(Cable(half),root,"Витой трос",Y*.427f);
            sign=P(0,.419f,-.059f);
        }else if(type==K.Beacon){
            shell=Place(Camera(),root,"Магниевая камера",V.zero);
            axle=Place(Iris(),shell,"Диафрагма",P(0,.714f,-.19f));
            lens=Place(Burst(),shell,"Импульс",P(0,.77f,-.241f));
            lens.gameObject.SetActive(false);sign=P(.207f,.631f,-.16f);
        }else{
            shell=Place(Carriage(),root,"Резонатор",V.zero);
            axle=Place(Mill(),shell,"Зубчатый барабан",P(0,.503f,0));
            for(int j=0;j<2;j++){
                var g=new Geo();
                g.Rod(V.zero,P(0,.264f,-.072f),.024f,.018f,Knot);
                g.Rod(P(0,.192f,-.054f),P(0,.267f,-.071f),.023f,.047f,Gold);
                g.Rod(P(-.052f,.257f,-.077f),P(.052f,.257f,-.077f),.055f,.054f,Red);
                fingers[j]=Place(g,shell,"Колотушка",P((j*2-1)*.119f,.318f,.34f));
            }
            sign=P(0,.167f,-.303f);
        }
        var lit=new Geo();lit.Rod(-Z*.01f,Z*.008f,.034f,.038f,Mint,10);
        var off=new Geo();off.Rod(-Z*.01f,Z*.008f,.034f,.038f,"!e76535",10);
        good=Place(lit,root,"Взведено",sign);bad=Place(off,root,"Предохранитель",sign);
        bad.gameObject.SetActive(false);
    }
    static void Disc(Geo g,V p,float r,float width,string c,int count=12){
        g.Rod(p-Z*(width*.5f),p+Z*(width*.5f),r,r,c,count);
    }
    static void Rivets(Geo g,V center,float r,int n,float size){
        for(int i=0;i<n;i++)Disc(g,center+Turn(i*360/n)*Y*r,size,.011f,i%2==0?Rim:Steel,6);
    }
    static void Foot(Geo g,V at,V top){
        g.Rod(at-Y*.076f,at+Y*.119f,.041f,.058f,Seal,7);
        g.Rod(at+Y*.086f,top,.036f,.027f,Steel,7);
        g.Rod(at+Y*.113f,at+Y*.181f,.048f,.047f,Gold);
        g.Box(at+Y*.026f,P(.159f,.057f,.148f),Pig);
        g.Rod(at+Y*.044f,at+Y*.058f,.066f,.062f,Rim);
    }
    static Geo Anchor(int s){
        var g=new Geo();
        g.Rod(P(0,-.18f,0),P(0,.238f,0),.04f,.092f,Seal);
        g.Box(P(0,.042f,0),P(.338f,.091f,.402f),Pig);
        g.Box(P(0,.082f,0),P(.263f,.065f,.339f),Steel);
        g.Box(P(0,.436f,0),P(.146f,.699f,.168f),Ochre);
        g.Box(P(0,.747f,0),P(.219f,.125f,.212f),Gold);
        g.Box(P(0,.809f,0),P(.224f,.036f,.222f),Pig);
        for(int i=0;i<4;i++){
            g.Box(P(.009f,.172f+.089f*i,-.091f),P(.144f,.044f,.017f),Seal,Turn(-s*26));
            g.Box(P(0,.172f+.089f*i,.091f),P(.139f,.037f,.017f),Seal,Turn(-s*26));
        }
        foreach(int j in Both){
            V foot=P(s*.21f,.052f,j*.187f);
            g.Rod(P(0,.456f,0),foot,.033f,.035f,Seal);
            g.Rod(foot-Y*.115f,foot+Y*.067f,.05f,.043f,Rim,6);
            g.Rod(foot+Y*.045f,foot+Y*.093f,.066f,.056f,Red,6);
        }
        V reel=P(0,.48f,-.151f);
        Disc(g,reel,.181f,.122f,Seal,14);
        Disc(g,reel-Z*.065f,.167f,.034f,Steel,14);
        Disc(g,reel-Z*.087f,.137f,.029f,Knot);
        for(int j=0;j<6;j++){
            Q q=Turn(60*j);
            g.Box(reel+q*P(0,.098f,-.105f),P(.028f,.105f,.026f),Gold,q);
        }
        Disc(g,reel-Z*.111f,.082f,.043f,Ochre);Disc(g,reel-Z*.137f,.053f,.023f,Rim,6);
        Rivets(g,reel-Z*.086f,.15f,8,.014f);
        g.Rod(P(0,.282f,.102f),P(0,.648f,.102f),.073f,.073f,Seal,7);
        for(int n=0;n<10;n++)g.Rod(P(0,.29f+n*.035f,.111f),P(0,.313f+n*.035f,.111f),.091f,.088f,Steel);
        return g;
    }
    static Geo Pawl(int s){
        var g=new Geo();
        V b=P(s*.269f,.134f,-.028f);
        g.Bar(X*(s*.167f),V.zero,.047f,.05f,Steel);
        g.Rod(V.zero,b,.014f,.026f,Seal);
        g.Rod(b-X*(s*.095f)-Y*.046f,b,.041f,.039f,Red);
        Disc(g,-Z*.022f,.041f,.061f,Rim,6);
        return g;
    }
    static Geo Cable(float h){
        var g=new Geo();
        int n=(int)(h*16);
        V At(int i)=>new V(h*i/n,-.104f*(1-(float)(i*i)/(n*n)),-.085f);
        for(int i=-n;i<n;i++){
            V a=At(i),b=At(i+1);
            g.Rod(a,b,.021f,.021f,i%5==0?Rim:Steel,6);
            if(i%5==0&&i!=0){
                g.Rod(a-(b-a)*.64f,a+(b-a)*.64f,.033f,.031f,Pig,6);
                g.Tri(a-Y*.011f,a-Y*.113f+X*.028f,a-Y*.03f-X*.063f,Red);
                g.Tri(a-Y*.011f,a-Y*.03f-X*.063f,a-Y*.113f+X*.028f,Gold);
            }
        }
        g.Box(P(0,-.073f,-.085f),P(.196f,.159f,.102f),Seal);
        g.Box(P(0,-.068f,-.129f),P(.147f,.121f,.044f),Red);
        g.Box(P(0,-.086f,-.152f),P(.091f,.022f,.012f),Bright);
        return g;
    }
    static Geo Camera(){
        var g=new Geo();
        for(int j=0;j<3;j++){
            float a=j*Mathf.PI*2/3;
            V d=P(Mathf.Sin(a),0,Mathf.Cos(a));
            Foot(g,d*.346f,Y*.478f+d*.055f);
            g.Rod(Y*.228f,d*.251f+Y*.191f,.014f,.019f,Pig,6);
        }
        g.Rod(Y*.162f,Y*.481f,.042f,.059f,Seal);
        g.Rod(Y*.364f,Y*.477f,.102f,.086f,Ochre);
        g.Box(Y*.499f,P(.36f,.063f,.203f),Rim);
        g.Box(Y*.691f,P(.494f,.367f,.27f),Seal);
        g.Box(Y*.686f,P(.522f,.316f,.294f),Cobalt);
        g.Box(Y*.699f,P(.464f,.375f,.287f),Cobalt);
        foreach(int s in Both){
            g.Box(P(s*.235f,.685f,0),P(.039f,.305f,.318f),Jade);
            g.Box(P(s*.228f,.535f,0),P(.089f,.057f,.339f),Pig);
            g.Box(P(s*.225f,.832f,0),P(.083f,.091f,.328f),Steel);
            for(int j=0;j<4;j++)g.Box(P(.266f*s,.642f+j*.042f,-.005f),P(.017f,.018f,.161f),Seal);
            g.Box(P(.148f*s,.929f,.044f),P(.052f,.185f,.048f),Gold);
            Disc(g,P(s*.224f,.835f,-.178f),.021f,.025f,Bright,6);
        }
        g.Box(P(0,.984f,.044f),P(.413f,.182f,.13f),Pig);
        g.Box(P(0,.986f,-.024f),P(.381f,.148f,.043f),Rim);
        g.Box(P(0,.986f,-.05f),P(.339f,.109f,.027f),"!ffde92");
        for(int j=-3;j<=3;j++)g.Box(P(.042f*j,.986f,-.071f),P(.007f,.108f,.015f),Bright);
        g.Box(P(0,.691f,.147f),P(.324f,.241f,.036f),Seal);
        g.Box(P(0,.716f,.169f),P(.271f,.147f,.021f),Jade);
        for(int i=0;i<4;i++)g.Box(P(-.076f+i*.049f,.718f,.182f),P(.024f,.087f,.018f),Cobalt);
        for(int k=-1;k<=1;k++)Disc(g,P(k*.086f,.616f,.17f),.019f,.019f,k==0?Gold:Rim,7);
        Disc(g,P(0,.709f,-.15f),.168f,.066f,Seal);Disc(g,P(0,.709f,-.172f),.152f,.044f,Gold,16);
        return g;
    }
    static Geo Iris(){
        var g=new Geo();
        Disc(g,V.zero,.127f,.09f,Seal,16);
        Disc(g,-Z*.047f,.113f,.018f,Steel,16);
        Disc(g,-Z*.061f,.09f,.022f,"162335",16);
        for(int j=0;j<9;j++){
            var q=Turn(j*40);
            g.Box(q*P(.019f,.062f,-.073f),P(.048f,.031f,.008f),j%2==0?"234553":"235560",q*Turn(26));
        }
        Disc(g,P(-.027f,.035f,-.081f),.026f,.008f,"9eddda",7);
        Disc(g,P(-.052f,.017f,-.081f),.013f,.009f,Glint,7);
        return g;
    }
    const string Glint="!e6ffec";
    static Geo Burst(){
        var g=new Geo();
        for(int i=0;i<20;i++){
            Q r=Turn(i*18);
            V a=r*P(-.027f,.111f,0),b=r*P(.027f,.111f,0),tip=r*P(0,.416f+.231f*Mathf.Sin(3.3f*i),-.135f);
            g.Tri(a,tip,b,Glint);g.Tri(a,b,tip,Mint);
        }
        g.Ball(V.zero,V.one*.207f,Glint);return g;
    }
    static Geo Carriage(){
        var g=new Geo();
        foreach(int s in Both){
            V foot=P(s*.259f,.054f,0);
            g.Box(foot,P(.114f,.126f,.674f),Knot);
            g.Box(foot+Y*.037f,P(.131f,.074f,.654f),Reed);
            g.Box(P(s*.258f,.317f,0),P(.088f,.481f,.154f),Ochre);
            foreach(int j in Both){
                g.Bar(P(s*.259f,.115f,j*.236f),P(s*.259f,.496f,0),.066f,.069f,Gold);
                g.Box(foot+Z*(j*.281f),P(.146f,.129f,.092f),Pig);
            }
            g.Rod(P(s*.201f,.503f,0),P(s*.332f,.503f,0),.093f,.093f,Seal,8);
            g.Rod(P(s*.227f,.503f,0),P(s*.344f,.503f,0),.069f,.069f,Rim,6);
        }
        g.Box(Y*.152f,P(.588f,.116f,.514f),Wine);
        g.Box(P(0,.155f,-.243f),P(.591f,.125f,.105f),Gold);
        for(int j=-2;j<=2;j++)g.Box(P(j*.103f,.282f,.293f),P(.094f,.269f,.066f),Knot);
        g.Rod(P(-.296f,.328f,.34f),P(.296f,.328f,.34f),.023f,.023f,Steel);
        return g;
    }
    static Geo Mill(){
        var g=new Geo();
        g.Rod(-X*.198f,X*.198f,.171f,.171f,Knot,14);
        for(int i=0;i<14;i++){
            Q q=Q.AngleAxis(360*i/14,X);
            g.Box(q*(Y*.185f),P(.394f,.049f,.086f),i%2==0?Reed:"dd9044",q);
            if(i%3==0)g.Box(q*P(i%2==0?.113f:-.113f,.209f,0),P(.067f,.062f,.054f),Steel,q);
        }
        foreach(int s in Both){
            g.Rod(X*(s*.186f),X*(s*.222f),.219f,.219f,Pig,14);
            g.Rod(X*(s*.207f),X*(s*.229f),.193f,.192f,Red,14);
            for(int i=0;i<6;i++){
                var q=Q.AngleAxis(i*60,X);
                g.Box(q*P(s*.223f,.138f,0),P(.021f,.078f,.027f),Gold,q);
            }
        }
        g.Rod(X*.344f,X*.385f,.058f,.058f,Pig,7);
        g.Box(P(.371f,.086f,0),P(.032f,.219f,.053f),Rim);
        g.Rod(P(.353f,.175f,0),P(.474f,.175f,0),.035f,.038f,Red,7);
        return g;
    }
    static void Toggle(Transform t,bool show){
        if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
    }
    public void Show(bool value)=>Toggle(root,value);
    // The hinges travel apart on impact. The sloped cable remains anchored
    // to both spools. Give the other two stands a tangent plane at their feet.
    public static Q GroundFrame(V point,float yaw){
        var rotation=Q.Euler(0,yaw,0);
        V along=rotation*Z*.36f,side=rotation*X*.36f;
        V a=District.Ground(point+along)-District.Ground(point-along);
        V b=District.Ground(point+side)-District.Ground(point-side);
        return Q.LookRotation(a,V.Cross(a,b));
    }
    public void PlaceAt(V point,float yaw,float warm,float active,float now,bool valid=true,bool follow=true,V? origin=null){
        float delay=Contract.ArmDelay(kind);
        float age=delay-warm;
        float flight=Mathf.InverseLerp(Contract.ThrowStart,Contract.Touchdown,age);
        float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.041f,Contract.ThrowStart,age));
        float deployed=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Contract.Touchdown,delay,age));
        V position=point;
        var level=Q.Euler(0,yaw,0);
        Q tilt=follow&&kind!=K.Brake?GroundFrame(point,yaw):level;
        if(flight<1&&origin.HasValue&&(origin.Value-point).sqrMagnitude<15&&origin.Value!=point){
            V rest=origin.Value-(1-lift)*(level*Z*.37f+Y*.53f);
            position=V.Lerp(rest,point,flight)+Y*(.992f*flight*(1-flight));
            tilt=Q.Slerp(level*Q.Euler(-13-12*(1-lift),-7,4),tilt,flight);
        }
        Show(true);root.SetPositionAndRotation(position,tilt);
        float moving=active>0?Mathf.Clamp01(Contract.TrapLife(kind)-active):0;
        Toggle(good,valid&&warm<=0&&active<=0);Toggle(bad,!good.gameObject.activeSelf);
        if(kind==K.Brake){
            float Rise(int s){
                V spot=root.TransformPoint(X*(s*half));
                return follow&&flight>=1?District.Height(spot.x,spot.z)-point.y:0;
            }
            float opening=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Contract.Touchdown-.08f,Contract.Touchdown+.57f,age));
            float span=Mathf.Lerp(.221f,half,opening);
            float a=Rise(-1)*opening,b=Rise(1)*opening;
            for(int k=0;k<2;k++){
                float s=k*2-1;
                ends[k].localPosition=P(s*span,k==0?a:b,0);
                fingers[k].localRotation=Turn(s*(-84+deployed*86-moving*116));
            }
            float y=.21f+deployed*.217f-Mathf.SmoothStep(0,.218f,moving);
            axle.localPosition=Y*(y+.5f*(a+b));axle.localRotation=Turn(Mathf.Atan2(b-a,2*span)*Mathf.Rad2Deg);
            axle.localScale=P(Mathf.Sqrt(span*span+.25f*(a-b)*(a-b))/half,1,1);
            good.localPosition=bad.localPosition=axle.localPosition+P(0,-.079f,-.173f);
        }else if(kind==K.Beacon){
            axle.localRotation=Turn((1-deployed)*134f+moving*114f);
            float pulse=active<=0?0:1-Mathf.Clamp01(moving*3.94f);
            Toggle(lens,pulse>0);lens.localScale=V.one*(.31f+pulse*1.63f);
        }else{
            float turn=active>0?now*13.4f:deployed*.68f;
            axle.localRotation=Q.AngleAxis(turn*Mathf.Rad2Deg,X);
            for(int i=0;i<2;i++)fingers[i].localRotation=Q.Euler((active>0?.5f+.5f*Mathf.Sin(turn*4+i*Mathf.PI):0)*32-12,0,0);
        }
    }
}
