using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static ShiftArt;

public sealed partial class HandArt
{
    public Transform root;
    public bool Showing(int slot)=>current==slot&&!showingHands&&root.gameObject.activeInHierarchy;
    public V Muzzle => tools[current].TransformPoint(tips[current]);

    readonly Transform[] tools = new Transform[EquipmentModels.Count], cells = new Transform[4];
    readonly V[] tips = new V[EquipmentModels.Count];
    readonly Transform[] moving = new Transform[EquipmentModels.Count];
    static readonly V X=V.right,Z=V.forward;
    readonly Transform wrists;
    readonly Camera eye;
    int current = -1;
    float stride,swap;
    const string Grip = "e9691c", GloveShade = "b64212";

    public HandArt(Transform parent)
    {
        eye=parent.GetComponentInParent<Camera>();
        root=Joint(parent,"Field kit",V.zero);
        // The current tool sets its camera-space depth scale when equipped.
        root.localScale=V.one*.59f;
        wrists=Joint(root,"Wrists",V.zero);
        tools[0]=Axe();
        tools[1]=Lamp();
        for(int i=2;i<tools.Length;i++)tools[i]=Tool(i);
        Tailor();MakeGloves();MakeWork();MakeSignalParts();
        var held=new MaterialPropertyBlock();
        held.SetFloat("_Held",1);
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.SetPropertyBlock(held);
        }
        foreach (var t in tools) t.gameObject.SetActive(false);
        Pose(0,0,0,0,false);
        swap=0;
    }

    public void Battery(float fraction)
    {
        for(int i=0;i<cells.Length;i++)
            if(cells[i].gameObject.activeSelf!=(fraction>i*.25f))
                cells[i].gameObject.SetActive(fraction>i*.25f);
    }

    public void Pose(float time,float pace,int tool,float swing,bool carrying,Contract.Crew actor=null,Contract.HandPose motion=default)
    {
        tool=Mathf.Clamp(tool,0,tools.Length-1);
        if(motion.kind!=Contract.Gesture.Wrap)dressing.Hide();
        if(motion.Manual){
            if(current>=0&&tools[current].gameObject.activeSelf)tools[current].gameObject.SetActive(false);
            showingHands=true;
            ActHands(time,pace,motion);return;
        }
        if(showingHands){
            showingHands=false;
            Prop(HandProps.Item.Count);
            current=-1;
        }
        if(current!=tool)
        {
            if(current>=0) tools[current].gameObject.SetActive(false);
            current=tool;
            // Keep the muzzle inside the player's collision radius. Uniform scaling
            // about the eye preserves the projected silhouette at every aspect.
            root.localScale=V.one*(tool switch {1=>.33f,2=>.335f,3=>.228f,Contract.Finder=>.384f,Contract.Launcher=>.401f,_=>.448f});
            tools[current].gameObject.SetActive(true);
            swap=1;

        }
        float walk=Mathf.Clamp01(pace), strike=Mathf.Clamp01(swing);
        stride+=Time.deltaTime*(5+walk*6.8f);
        swap=Mathf.MoveTowards(swap,0,Time.deltaTime*4.8f);
        float breath=Mathf.Sin(time*2.39f);
        float sway=Mathf.Sin(stride)*walk;
        float rock=Mathf.Cos(stride*2)*walk;
        float drop=swap*swap;
        V offset=new V(sway*.004f,breath*.0015f+rock*.003f-drop*.245f-.016f*walk,0);
        V turn=new V(rock*.55f+drop*24,breath*.15f+sway*.5f,-sway*.65f);
        switch(tool)
        {
            case 1:
                offset+=new V(0,.026f,-.034f)*strike;
                turn+=new V(-6,-4,4)*strike;
                break;
            case 2:
            case 3:
                offset+=new V(0,.006f,tool==2?-.069f:-.052f)*strike;
                break;
            case Contract.Launcher:
                offset+=new V(0,.022f,-.093f)*strike;
                break;
            case Contract.Finder:
                offset+=new V(-.101f,.038f,.04f)*strike;
                turn+=new V(-7,-3,6)*strike;
                break;
            case Contract.Prod:
                offset+=new V(-.175f,.044f,.19f)*strike;
                turn+=new V(54,-19,7)*strike;
                break;
            case 4:
                offset+=new V(-.101f,.031f,.113f)*strike;
                turn+=new V(21,-17,4)*strike;
                break;
            case 5:
                offset+=new V(-.106f,.009f,.128f)*strike;
                turn+=new V(19,-17,41)*strike;
                break;
            case 7:
                offset+=new V(-.051f,.022f,.103f)*strike;
                turn+=new V(26,-8,4)*strike;
                break;
        }
        if(tool>=4&&tool!=Contract.Finder)EquipmentModels.Articulate(moving[tool],tool,strike,time*6);

        if(carrying) offset.y-=.036f;
        float aspect=eye?eye.aspect:1.7778f;
        bool centreLine=tool>=1&&tool<=3||tool==Contract.Launcher;
        if(!centreLine)offset.x-=Mathf.Clamp((1.70f-aspect)*.21f,0,.134f);
        if(tool==0)offset+=new V(-.011f,-.029f,.034f);
        else if(tool>=4)offset+=new V(-.008f,-.030f,.029f);
        V pivot=new V(.264f,-.155f,.373f);
        Q q=Q.Euler(turn);
        wrists.localRotation=q;
        wrists.localPosition=offset+pivot-q*pivot;
        if(centreLine)LineUp(tool,drop,strike);
        FirearmPose(tool,actor);
        if(ToolStroke.Active(tool))StrokePose(tool,actor,motion,offset,q);
        else UseTool(tool,strike,motion);
        if(tool==Contract.Launcher)BreakOpen(actor);
        SeatSleeve(tool);
    }

    // The reticle is a ray from the eye. Keep the rear of the gun under it
    // and aim the bore at that ray, correcting the small parallax of a near
    // camera model. Arms, fore-end and ejection port follow the same frame.
    void LineUp(int slot,float lowering,float kick){
        var model=tools[slot];
        var rear=tips[slot];rear.z=0;
        V anchor=wrists.localPosition+wrists.localRotation*model.localPosition;
        V target=Z*32f;
        if(eye&&Physics.Raycast(eye.transform.position,eye.transform.forward,out RaycastHit hit,32,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            target=Z*Mathf.Max(.93f,hit.distance);
        target/=root.localScale.z;
        V boreBase=anchor+rear;
        Q sight=Q.LookRotation(target-boreBase,Y);
        // Heel remains level. Breathing and stepping move the cradle, never
        // independently yaw the barrel across the player's line of sight.
        float climb=kick*(slot==1?4:slot==2?9:slot==Contract.Launcher?17:5);
        var aim=sight*Q.Euler(lowering*19-climb,0,0);
        wrists.localRotation=aim*Q.Inverse(model.localRotation);
        wrists.localPosition=boreBase-aim*rear-wrists.localRotation*model.localPosition;
    }

    // Work gloves have rolled dark seams, knuckle pads and a reflective cuff.
    static void Sleeve(Geo g,V elbow,V palm,float size=1)
    {
        V dir=(palm-elbow).normalized;
        V wrist=palm-dir*(.048f*size);
        V a=V.Lerp(elbow,wrist,.32f), b=V.Lerp(elbow,wrist,.51f);
        V c=V.Lerp(elbow,wrist,.84f), d=V.Lerp(elbow,wrist,.91f);
        g.Rod(elbow,a,.089f*size,.081f*size,Orange,9);
        g.Rod(a,b,.081f*size,.078f*size,Tape,9);
        g.Rod(b,c,.078f*size,.069f*size,Orange,9);
        g.Rod(c,d,.069f*size,.073f*size,Rust,9);
        g.Rod(d,wrist,.073f*size,.061f*size,Ink,9);
        g.Rod(wrist,palm,.064f*size,.06f*size,GloveShade,9);
        g.Rod(V.Lerp(c,d,.29f),V.Lerp(c,d,.71f),.0734f*size,.0743f*size,"742d1d",9);
        g.Rod(V.Lerp(b,c,.09f),V.Lerp(b,c,.134f),.078f*size,.0782f*size,"bc4b13",9);
        V across=V.Cross(dir,Mathf.Abs(dir.z)>.99f?V.up:V.back).normalized, near=V.Cross(across,dir);
        for(int i=-1;i<=1;i++)
        {
            V seam=wrist+.058f*size*near+across*(i*.015f*size);
            g.Tri(seam,seam+dir*.027f*size,seam+across*.004f*size,Leather);
        }
    }

    static void Knuckle(Geo g,V a,V b,float radius)
    {
        g.Rod(a,b,radius*1.04f,radius*.98f,Grip,8);
        g.Rod(V.Lerp(a,b,.72f),V.Lerp(a,b,.80f),radius*1.045f,radius*1.041f,GloveShade,8);
        g.Ball(a,V.one*radius*1.064f,Grip,8,6);
        g.Ball(b,V.one*radius*1.02f,GloveShade,8,6);
    }

    static void Screw(Geo g,V point,float size)
    {
        g.Rod(point,point-V.forward*size*.45f,size*1.2f,size*1.22f,Ink,8);
        g.Rod(point-V.forward*size*.39f,point-V.forward*size*.73f,size,size,Bolt,6);
        V a=point-V.forward*size*.76f;
        g.Box(a,new V(size*1.44f,size*.26f,size*.09f),Coal,Q.Euler(0,0,26));
    }

    Transform Axe()
    {
        var g=new Geo();
        tips[0]=BuildAxe(g);
        return g.Make(wrists,"No. 9     Hudson axe");
    }
    internal static V BuildAxe(Geo g){
        V heel=axeHeel-Haft(0)*.184f,poll=axeEye;
        V dir=(poll-heel).normalized;
        V side=V.Cross(dir,V.forward).normalized, face=V.Cross(dir,side);
        g.Rod(heel,poll,.024f,.03f,"ae7040",9);
        g.Rod(heel-dir*.006f,heel+dir*.033f,.027f,.025f,Leather,9);
        // Long, intermittent grain along the hickory haft.
        for(int i=0;i<7;i++)
        {
            float a=(i-3)*.455f;
            V outwards=face*Mathf.Cos(a)+side*Mathf.Sin(a);
            float h=.09f+.047f*((3*i)%4);
            V start=V.Lerp(heel,poll,h)+outwards*.0269f;
            V end=V.Lerp(heel,poll,.84f-.039f*((3*i)%5))+outwards*.0291f;
            g.Tri(start,V.Lerp(start,end,.68f)+side*.004f,end,i%3==0?"dda35e":"67402b");
            g.Tri(end,end+side*.004f+dir*.011f,end+dir*.045f,Leather);
        }
        // A forged socket and leather collar sit just under the blade.
        var collar=V.Lerp(axeHeel,poll,.672f);
        g.Rod(collar,collar+dir*.043f,.0308f,.032f,Leather,10);
        g.Rod(collar+dir*.008f,collar+dir*.016f,.0314f,.0315f,"c08046",10);
        g.Rod(collar+dir*.038f,collar+dir*.086f,.0325f,.035f,"3a3336",10);
        g.Rod(collar+dir*.041f,collar+dir*.046f,.033f,.0335f,"766161",10);
        return AxeHead(g);
    }

    // Head, neck, top wedge and strike point share the same local frame.
    // The trajectory of the shaft passes through the *eye* in every pose.
    static V AxeHead(Geo g)
    {
        V shaft=(axeEye-axeHeel).normalized;
        V across=Q.AngleAxis(25,shaft)*V.Cross(shaft,Z).normalized;
        V normal=V.Cross(across,shaft).normalized;
        V hub=axeEye-shaft*.055f;
        V P(float x,float y,float z)=>hub+across*x+shaft*y+normal*z;
        // Ruled sections from the sharpened curved edge to the square poll.
        // Centre sections clear the wood and leave a continuous forged socket.
        float[] x={-.196f,-.19f,-.168f,-.127f,-.081f,-.048f,-.032f,.032f,.049f,.077f,.084f};
        float[] top={.078f,.078f,.079f,.074f,.064f,.056f,.053f,.053f,.049f,.047f,.043f};
        float[] low={-.118f,-.116f,-.097f,-.063f,-.044f,-.042f,-.054f,-.054f,-.044f,-.042f,-.038f};
        float[] half={.0011f,.002f,.011f,.019f,.027f,.036f,.043f,.043f,.034f,.031f,.027f};
        string[] pigment={"fff3cc","d6c6a9","635659","a44326","a03c20","783126","ad431f","713328","564b49","97867a"};
        V Cheek(int section,float t,int side){
            float bow=4*t*(1-t)*Mathf.Clamp01((-x[section]-.08f)/.1f);
            return P(x[section]-.014f*bow,Mathf.Lerp(low[section],top[section],t),half[section]*side);
        }
        var rng=new System.Random(140);
        float R()=>(float)rng.NextDouble();
        const int strips=10;
        for(int i=0;i<x.Length-1;i++){
            int next=i+1;
            foreach(int s in new[]{-1,1}){
                for(int j=0;j<strips;j++){
                    float a=j/(float)strips,b=(j+1)/(float)strips;
                    g.Quad(Cheek(i,a,s),Cheek(i,b,s),Cheek(next,b,s),Cheek(next,a,s),pigment[i]);
                }
                V Paint(float a,float b)=>V.Lerp(Cheek(i,b,s),Cheek(next,b,s),a)+normal*(s*.00085f);
                g.Quad(Paint(0,0),Paint(0,.022f),Paint(1,.022f),Paint(1,0),"34282b");
                g.Quad(Paint(0,1),Paint(0,.975f),Paint(1,.975f),Paint(1,1),i<3?"f2e2c6":"683b33");
                int flecks=i==6?34:i==3||i==4?22:8;
                for(int j=0;j<flecks;j++){
                    float a=.12f+.72f*R(),b=.05f+.88f*R(),radius=.026f+.094f*R()*R();
                    string wear=i<2?"958574":j%5==1?"ea9d53":j%4==0?"755958":"502f2b";
                    g.Tri(Paint(a-radius,b),Paint(a+radius,b-.016f),Paint(a+radius*.52f,b+.043f*R()),wear);
                }
            }
            g.Quad(Cheek(i,1,1),Cheek(next,1,1),Cheek(next,1,-1),Cheek(i,1,-1),i<2?"dbd1bc":"574947");
            g.Quad(Cheek(i,0,-1),Cheek(next,0,-1),Cheek(next,0,1),Cheek(i,0,1),"34282b");
        }
        foreach(int i in new[]{0,x.Length-1})for(int j=0;j<strips;j++){
            float a=j/(float)strips,b=(j+1)/(float)strips;
            g.Quad(Cheek(i,a,1),Cheek(i,b,1),Cheek(i,b,-1),Cheek(i,a,-1),i==0?"fff3ca":"655251");
        }
        // Ferrule, pins and the wedge are all centred on the physical eye.
        g.Rod(P(0,-.077f,0),P(0,-.053f,0),.035f,.039f,"403435",12);
        g.Rod(P(0,-.074f,0),P(0,-.07f,0),.0365f,.037f,"d39856",12);
        g.Rod(P(0,.052f,0),P(0,.058f,0),.032f,.031f,"2d2526",10);
        g.Rod(P(0,.058f,0),P(0,.061f,0),.029f,.028f,"c69250",10);
        g.Bar(P(0,.062f,-.02f),P(0,.062f,.02f),.005f,.005f,"433337");
        foreach(int s in new[]{-1,1})foreach(float y in new[]{-.027f,.027f}){
            g.Rod(P(.004f,y,s*.042f),P(.004f,y,s*.046f),.012f,.011f,"3a282a",10);
            g.Rod(P(.004f,y,s*.0459f),P(.004f,y,s*.049f),.0085f,.0074f,"99857a",6);
        }
        return Cheek(0,.50f,0);
    }

    Transform Lamp()
    {
        var g=new Geo();
        // Z is the optical axis. The cage, handle, vents and battery all share a housing.
        Press(g,V.zero,new V(.239f,.24f,.235f),.048f,Safety,"df7412");
        Press(g,new V(0,0,-.091f),new V(.255f,.249f,.03f),.048f,Ink,Leather);
        Press(g,new V(0,0,-.12f),new V(.232f,.226f,.035f),.044f,"c97a19",Safety);
        Press(g,new V(0,0,-.141f),new V(.204f,.167f,.03f),.029f,Ink,Coal);
        Press(g,new V(0,0,-.158f),new V(.183f,.139f,.008f),.021f,"5c4540");
        Press(g,new V(0,.013f,-.164f),new V(.135f,.073f,.009f),.01f,"160f15");
        Press(g,new V(0,.013f,-.169f),new V(.109f,.052f,.004f),.005f,"!eeeeeb");
        g.Box(new V(.057f,.013f,-.169f),new V(.008f,.02f,.004f),"!eeeeeb");
        Press(g,new V(0,.013f,-.172f),new V(.099f,.044f,.003f),.003f,Ink);
        for(int j=0;j<3;j++)
            g.Box(new V(0,-.028f-.013f*j,-.162f),new V(.107f,.007f,.007f),Ink);
        for(int j=0;j<4;j++)
            Screw(g,new V((j%2==0?1:-1)*.075f,(j<2?1:-1)*.051f,-.164f),.007f);
        for(int i=0;i<2;i++)
        {
            float s=i*2-1;
            for(int j=0;j<5;j++)
                g.Box(new V(s*.12f,0,-.053f+j*.031f),new V(.004f,.084f,.018f),Ink);
            g.Rod(new V(s*.106f,.03f,-.013f),new V(s*.139f,.03f,-.013f),.043f,.043f,Leather,8);
            g.Rod(new V(s*.134f,.03f,-.013f),new V(s*.144f,.03f,-.013f),.022f,.022f,Bolt,6);
        }
        g.Rod(new V(0,0,.085f),new V(0,0,.222f),.143f,.196f,Ink,12);
        g.Rod(new V(0,0,.092f),new V(0,0,.169f),.139f,.188f,Safety,12);
        g.Rod(new V(0,0,.184f),new V(0,0,.207f),.193f,.202f,"!ffb529",12);
        g.Rod(new V(0,0,.207f),new V(0,0,.248f),.202f,.202f,Coal,12);
        g.Rod(new V(0,0,.247f),new V(0,0,.261f),.181f,.181f,"!ffdb66",12);
        g.Rod(new V(0,0,.26f),new V(0,0,.269f),.152f,.149f,"!fffbba",12);
        for(int j=0;j<12;j++)
        {
            float a=(j+.5f)*Mathf.PI/6;
            V d=new V(Mathf.Cos(a),Mathf.Sin(a),0);
            g.Rod(d*.14f+V.forward*.092f,d*.196f+V.forward*.205f,.009f,.009f,Leather,6);
        }
        // Raised D-grip and hand wrapped over the top.
        Press(g,new V(0,.133f,-.071f),new V(.061f,.17f,.042f),.013f,Ink);
        Press(g,new V(0,.151f,.097f),new V(.061f,.17f,.042f),.013f,Ink);
        Press(g,new V(0,.222f,.009f),new V(.075f,.058f,.213f),.016f,Leather);
        Press(g,new V(0,.209f,-.096f),new V(.056f,.036f,.009f),.007f,Safety);
        Transform t=g.Make(wrists,"Arc lamp");
        t.localPosition=new V(.234f,-.275f,.732f);
        t.localRotation=Q.identity;
        for(int i=0;i<4;i++)
        {
            var cell=new Geo();
            cell.Box(new V(-.0353f+.0235f*i,.013f,-.175f),new V(.019f,.037f,.002f),"!8bff0c");
            cells[i]=cell.Make(t,"Charge bar");
        }
        tips[1]=V.forward*.269f;
        return t;
    }

    Transform Tool(int slot)
    {
        var g=new Geo();
        EquipmentModels.Tool(g,slot,true);
        Transform t=g.Make(wrists,EquipmentModels.Names[slot]);
        moving[slot]=EquipmentModels.ActionPart(t,slot);
        tips[slot]=EquipmentModels.Tips[slot];

        // Each grip has its own resting plane. The sight line clears the screen centre.
        switch(slot){
            case 2:
                t.localPosition=new V(.064f,-.219f,.519f);
                t.localRotation=Q.identity;
                break;
            case 3:
                t.localPosition=new V(.072f,-.241f,.564f);
                t.localRotation=Q.identity;
                break;
            case 4:
                t.localPosition=new V(.305f,-.205f,.506f);
                t.localRotation=Q.Euler(14,6,-6);
                break;
            case 5:
                t.localPosition=new V(.254f,-.197f,.471f);
                t.localRotation=Q.Euler(20,6,-9);
                break;
            case 6:
                t.localPosition=new V(.236f,-.18f,.54f);
                t.localRotation=Q.Euler(24,0,-10);
                break;
            case Contract.Finder:
                t.localPosition=new V(.286f,-.251f,.497f);
                t.localRotation=Q.Euler(13,18,3);
                break;
            case Contract.Launcher:
                t.localPosition=new V(.118f,-.179f,.506f);
                t.localRotation=Q.identity;
                break;
            case Contract.Prod:
                t.localPosition=new V(.244f,-.20f,.514f);
                t.localRotation=Q.Euler(21,8,-11);
                break;
            default:
                t.localPosition=new V(.251f,-.194f,.486f);
                t.localRotation=Q.Euler(19,5,0);
                break;
        }
        return t;
    }

    static V SupportPalm(int slot)=>slot==2?new V(-.049f,-.096f,.308f):new V(-.044f,-.073f,.265f);
}
