using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static ShiftArt;

// Articulated parts are a single batch apiece. All coordinates in a batch are in
// joint space, so the very same rig works for both remote and local rendering.
internal static class ShiftArt
{
    internal const string Ink = "1b1622", Leather = "453039", Coal = "302837";
    internal const string Orange = "f26a1c", Rust = "b73d15", Safety = "ffb626";
    internal const string Tape = "e8e1c5", Bolt = "a39b95";

    internal static Transform Joint(Transform parent, string name, V p)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = p;
        return t;
    }

    // Octagonal cross sections with flat sides for pressed steel, planks and packs.
    internal static V[] Ring(float x, float y, float c, float z)
    {
        c = Mathf.Min(c, Mathf.Min(x,y));
        return new V[] {
            new V(-x+c,y,z), new V(x-c,y,z), new V(x,y-c,z), new V(x,-y+c,z),
            new V(x-c,-y,z), new V(-x+c,-y,z), new V(-x,-y+c,z), new V(-x,y-c,z)
        };
    }

    internal static void Press(Geo g, V center, V size, float bevel, string paint, string trim = null)
    {
        float x = size.x * .5f, y = size.y * .5f, z = size.z * .5f;
        V[] back = Ring(x,y,bevel,-z), front = Ring(x,y,bevel,z);
        for (int i=0;i<8;i++)
        {
            int k = (i+1)&7;
            V a = center+back[i], b = center+back[k], c = center+front[k], d = center+front[i];
            g.Quad(a,d,c,b,(i&1)==1 && trim != null ? trim : paint);
            g.Tri(center-V.forward*z,a,b,paint);
            g.Tri(center+V.forward*z,c,d,paint);
        }
    }

    // Folded, tapered plume. Split faces catch tiny rim highlights when in motion.
    internal static void Lock(Geo g, V basePoint, V tip, V width, V ridge, string tone, string shade)
    {
        V a = basePoint-width, b = basePoint+width, c = V.Lerp(basePoint,tip,.45f)+ridge;
        g.Tri(a,c,tip,tone);
        g.Tri(b,tip,c,shade);
        g.Tri(a,b,c,tone);
        g.Tri(a,tip,b,shade);
    }

    internal static void Capsule(Geo g,V a,V b,float r,string color,int sides=8)
    {
        g.Rod(a,b,r,r,color,sides);
        g.Ball(a,V.one*r,color,sides,4);
        g.Ball(b,V.one*r,color,sides,4);
    }
}

public sealed partial class WorkerArt
{
    public Transform root;
    readonly Transform body, head, eyes, cargo, mouth, backpack;
    readonly Transform[] legs = new Transform[2], arms = new Transform[2], equipment = new Transform[EquipmentModels.Count];
    readonly Transform[] moving = new Transform[EquipmentModels.Count];
    readonly AmmoArt ammunition;
    float action;
    int equipped = -1;
    readonly Transform[] items=new Transform[(int)HandProps.Item.Count];
    int display=-1;
    public bool Showing(int tool)=>equipped==tool&&equipment[tool].gameObject.activeInHierarchy;
    public V Bore(int tool)=>equipment[tool].TransformPoint(EquipmentModels.Tips[tool]);
    public V Eject(int tool)=>equipment[tool].TransformPoint(new V(tool==2?.058f:-.055f,.036f,.016f));
    float step;
    public WorkerArt(Transform parent,int slot=0)
    {
        root = Joint(parent,"Rigger",V.zero);
        body = Joint(root,"Jacket",new V(0,.68f,0));
        head = Joint(body,"Hard hat",new V(0,.775f,.026f));

        var coat = new Geo();
        coat.Ball(new V(0,.22f,0),new V(.29f,.337f,.224f),Orange,12);
        coat.Rod(new V(0,-.074f,0),new V(0,.06f,0),.24f,.256f,Rust,12);
        coat.Rod(new V(0,.113f,0),new V(0,.182f,0),.278f,.292f,Tape,12);
        coat.Rod(new V(0,.458f,0),new V(0,.52f,0),.256f,.21f,Ink,12);
        coat.Box(new V(0,.241f,.225f),new V(.018f,.408f,.024f),Rust);
        coat.Box(new V(0,.344f,.234f),new V(.028f,.056f,.018f),Bolt);
        coat.Rod(new V(0,-.021f,0),new V(0,.061f,0),.271f,.268f,Leather,12);
        Press(coat,new V(0,.02f,.259f),new V(.14f,.095f,.04f),.018f,Safety);
        coat.Box(new V(0,.02f,.28f),new V(.092f,.057f,.014f),Ink);

        // Ribbed surveyor's pack, bedroll, straps, carabiner and two utility pouches.
        var pack=new Geo();
        Press(pack,new V(0,.223f,-.292f),new V(.552f,.604f,.302f),.082f,Leather,Ink);
        Press(pack,new V(0,.223f,-.357f),new V(.493f,.572f,.237f),.064f,"91613b","6d442d");
        Press(pack,new V(0,.055f,-.453f),new V(.42f,.23f,.096f),.039f,"643c28");
        Press(pack,new V(0,.127f,-.488f),new V(.434f,.096f,.044f),.02f,"bd8150");
        pack.Rod(new V(-.308f,.506f,-.33f),new V(.308f,.506f,-.33f),.096f,.096f,"996039",12);
        pack.Rod(new V(-.312f,.506f,-.33f),new V(.312f,.506f,-.33f),.061f,.061f,"4e3229",12);

        var load = new Geo();
        Press(load,new V(0,.323f,-.495f),new V(.61f,.257f,.339f),.04f,"564e51");
        Press(load,new V(0,.428f,-.495f),new V(.628f,.046f,.356f),.01f,Bolt);
        for(int i=-1;i<=1;i+=2)
        {
            load.Box(new V(.211f*i,.316f,-.663f),new V(.054f,.258f,.042f),Leather);
            load.Box(new V(.211f*i,.286f,-.691f),new V(.074f,.064f,.021f),Safety);
            load.Box(new V(.211f*i,.286f,-.703f),new V(.043f,.03f,.008f),Ink);
        }
        load.Quad(new V(0,.366f,-.671f),new V(.064f,.31f,-.671f),
            new V(0,.246f,-.671f),new V(-.064f,.31f,-.671f),"!ffc740");
        load.Tri(new V(0,.342f,-.673f),new V(.023f,.287f,-.673f),new V(-.023f,.287f,-.673f),Ink);
        for (int i=-2; i<=2; i++)
        {
            V a = new V(i*.096f,.414f,-.513f);
            V b = a + new V(i*.026f,.22f+.067f*Mathf.Cos(i*4),-.039f*Mathf.Sin(3.9f*i));
            load.Rod(a,b,.089f,.042f,"4f286f",5);
            load.Rod(b,b+(b-a)*.32f,.042f,.001f,"!bf67ff",5);
            load.Rod(a+new V(0,.01f,-.09f),a+new V(0,.111f,-.084f),.057f,.017f,"271c36",5);
        }
        cargo=load.Make(body,"Груз смолы");
        cargo.gameObject.SetActive(false);

        for (int j=0;j<2;j++)
        {
            float s=j*2-1;
            coat.Bar(new V(s*.163f,.064f,.204f),new V(s*.21f,.498f,.117f),.066f,.047f,Leather);
            coat.Box(new V(s*.187f,.288f,.199f),new V(.083f,.073f,.041f),Safety);
            coat.Box(new V(s*.187f,.288f,.218f),new V(.055f,.036f,.009f),Ink);
            pack.Rod(new V(.16f*s-.032f,.506f,-.33f),new V(.16f*s+.032f,.506f,-.33f),.101f,.101f,Leather,12);
            pack.Box(new V(s*.16f,.245f,-.477f),new V(.068f,.538f,.021f),Leather);
            pack.Box(new V(s*.16f,.284f,-.493f),new V(.079f,.083f,.023f),Safety);
            Press(coat,new V(s*.228f,.005f,.153f),new V(.127f,.158f,.105f),.022f,"583528");
            coat.Box(new V(s*.228f,.045f,.206f),new V(.129f,.05f,.015f),"976139");
            coat.Box(new V(s*.228f,.016f,.215f),new V(.03f,.043f,.017f),Safety);
            legs[j]=Leg(root,s);
            arms[j]=Arm(body,s);ToolArms(j,s);
        }
        coat.Make(body,"Belt & frame");
        backpack=pack.Make(body,"Rucksack");
        eyes = Face(head,slot);
        var lips=new Geo();
        lips.Ball(V.zero,new V(.109f,.074f,.043f),Ink);
        lips.Ball(new V(0,-.034f,.024f),new V(.064f,.026f,.024f),"f25554");
        lips.Box(new V(0,.016f,.047f),new V(.116f,.032f,.017f),Tape);
        mouth=lips.Make(head,"Speech");Speak(0);
        for (int i=0;i<equipment.Length;i++)
        {
            equipment[i]=SmallTool(body,i);
            moving[i]=EquipmentModels.ActionPart(equipment[i],i);
            equipment[i].gameObject.SetActive(false);
        }
        ammunition=new AmmoArt(equipment[2],equipment[3]);
        for(int i=0;i<items.Length;i++)items[i]=HandProps.Create(body,(HandProps.Item)i);
        Pose(0,0,0,false,false);
    }

    public V TorchLens=>equipment[1].TransformPoint(0,-.161f,.254f);
    public V TorchAxis=>equipment[1].forward;
    public void PointLight(V where,float lift){
        Transform lamp=equipment[1];
        V palm=new V(.278f,.435f,.494f);
        Reach(arms[1],V.Lerp(lamp.localPosition,palm,lift));
        lamp.position=arms[1].TransformPoint(grip);
        lamp.rotation=Q.Slerp(lamp.rotation,Q.LookRotation(where-lamp.position),lift);
        lamp.rotation=Q.Slerp(lamp.rotation,Q.LookRotation(where-TorchLens),lift);
    }

    public void LookBack(float lift,float turn){head.localRotation*=Q.Euler(-lift,-turn,0);}
    public void Speak(float strength){
        strength=Mathf.Clamp01(strength);
        mouth.localScale=new V(1-.17f*strength,.36f+strength*.9f,1);
        mouth.localPosition=new V(0,-.156f-strength*.019f,.265f);
    }

    static Transform Leg(Transform parent,float s)
    {
        var g=new Geo();
        g.Rod(new V(0,-.47f,0),new V(0,0,0),.121f,.139f,Orange);
        g.Rod(new V(0,-.387f,0),new V(0,-.315f,0),.13f,.136f,Tape);
        g.Ball(new V(0,-.254f,.072f),new V(.111f,.103f,.082f),Rust);
        Press(g,new V(s*.096f,-.119f,.014f),new V(.099f,.148f,.179f),.027f,Rust);
        g.Rod(new V(0,-.584f,0),new V(0,-.417f,0),.134f,.133f,Leather);
        g.Rod(new V(0,-.457f,0),new V(0,-.405f,0),.145f,.145f,Ink);
        g.Ball(new V(0,-.547f,.071f),new V(.148f,.115f,.224f),Leather);
        g.Ball(new V(0,-.573f,.177f),new V(.148f,.083f,.122f),Coal);
        Press(g,new V(0,-.618f,.065f),new V(.286f,.06f,.444f),.027f,Ink);
        Transform t=g.Make(parent,"Boot");
        t.localPosition=new V(s*.152f,.648f,0);
        return t;
    }

    static Transform Arm(Transform parent,float s)
    {
        var g=new Geo();
        g.Ball(V.zero,new V(.134f,.137f,.141f),Orange);
        g.Rod(new V(0,-.247f,0),V.zero,.131f,.129f,Orange);
        g.Rod(new V(0,-.224f,0),new V(0,-.161f,0),.136f,.136f,Tape);
        g.Ball(new V(s*.092f,-.074f,0),new V(.045f,.071f,.072f),Rust,8,4);
        g.Ball(new V(0,-.246f,0),V.one*.128f,Rust);
        g.Rod(new V(0,-.246f,0),new V(0,-.411f,.123f),.126f,.104f,Orange);
        g.Rod(new V(0,-.385f,.105f),new V(0,-.434f,.144f),.122f,.118f,Coal);
        g.Ball(new V(0,-.475f,.188f),new V(.117f,.114f,.127f),Leather);
        g.Ball(new V(-s*.076f,-.438f,.228f),V.one*.064f,Leather,8,4);
        Transform t=g.Make(parent,"Sleeve");
        t.localPosition=new V(s*.305f,.406f,.01f);
        return t;
    }

    static Transform Face(Transform parent,int slot)
    {
        var g=new Geo();
        var e=new Geo();
        // Stable variations keyed by crew seat. Teammates have the same appearance
        // on all clients, including the shape of the hair visible over their packs.
        string hair=slot switch{1=>"973527",2=>"251827",3=>"bc742d",4=>"aa9e96",5=>"241d2a",_=>"382328"};
        string skin=slot switch{1=>"ffbc96",2=>"ad684c",3=>"e99c6b",4=>"ec9974",5=>"c77a59",_=>"ffb080"};
        bool whiskers=slot%2==0;
        bool goggles=slot==1||slot==4;
        bool braids=slot==1||slot==5;
        g.Ball(new V(0,.049f,-.045f),new V(.347f,.337f,.31f),hair,14,9);
        g.Ball(V.zero,new V(.327f,.288f,.321f),skin,14,9);
        if(slot==4) g.Ball(new V(0,-.139f,-.022f),new V(.315f,.222f,.283f),hair,11,7);
        for(int i=-1;i<=1;i+=2)
        {
            float s=i;
            g.Ball(new V(.317f*s,-.033f,.027f),new V(.073f,.1f,.075f),skin);
            g.Ball(new V(.336f*s,-.038f,.079f),new V(.035f,.055f,.035f),"d86847");
            g.Ball(new V(.291f*s,.023f,.136f),new V(.042f,.115f,.067f),hair);
            if(braids)
            {
                V tie=new V(.281f*s,.014f,-.231f);
                g.Ball(tie,V.one*.109f,Leather);
                for(int k=0;k<4;k++)
                {
                    float x=.061f*k+.018f*(k%2);
                    V lockPoint=tie+new V(s*(x+.067f),-.068f*k,-.082f);
                    g.Ball(lockPoint,V.one*(.127f-.014f*k),hair,8,5);
                    if(k==3) g.Rod(lockPoint-V.up*.016f,lockPoint-V.up*.074f,.075f,.061f,Safety);
                }
            }
            for(int j=0;j<4;j++)
            {
                V a=new V((.267f-j*.045f)*s,.065f,-.099f-j*.05f);
                V b=a+new V(s*(.087f+j*.013f),-.249f+.034f*(j%2),-.044f);
                Lock(g,a,b,new V(0,.012f,.114f),new V(s*.072f,0,0),hair,Ink);
            }
            g.Ball(new V(.197f*s,-.081f,.237f),new V(.062f,.027f,.026f),"f27e57");
            for(int j=0;j<3;j++)
                g.Ball(new V((.174f+j*.018f)*s,-.086f+.009f*(j%2),.269f-j*.008f),V.one*.0054f,"984127",5,3);
            Q tilt=Q.Euler(0,20f*s,0);
            V eye=new V(.117f*s,.023f,.293f);
            e.Ball(eye,new V(.105f,.124f,.057f),Ink,12,8,tilt);
            e.Ball(eye+new V(.004f*s,.001f,.009f),new V(.094f,.113f,.057f),"fff6df",12,8,tilt);
            e.Ball(eye+new V(-.017f*s,.001f,.064f),new V(.026f,.055f,.012f),Ink,8,6);
            e.Ball(eye+new V(-.017f*s+.008f,.021f,.076f),V.one*.008f,"!fffefa",6,4);
            Capsule(g,new V(s*.043f,.125f,.331f),new V(s*.192f,.141f,.279f),.019f,hair);
            if(whiskers)
            {
                g.Ball(new V(.072f*s,-.108f,.323f),new V(.099f,.042f,.038f),hair,10,5,Q.Euler(0,s*13,-s*11));
                Lock(g,new V(s*.114f,-.117f,.317f),new V(s*.201f,-.085f,.269f),new V(0,.034f,0),new V(0,0,.026f),hair,Ink);
            }
            if(goggles)
            {
                V a=new V(.154f*s,.296f,.317f),b=a+new V(.023f*s,.031f,.117f);
                g.Rod(a,b,.137f,.132f,Leather,12);
                g.Rod(b,b+V.forward*.025f,.124f,.124f,Bolt,12);
                g.Rod(b+V.forward*.023f,b+V.forward*.031f,.091f,.091f,"3c434b",12);
                g.Ball(b+V.forward*.032f+new V(-.028f,.03f,0),new V(.041f,.017f,.008f),"!a6d9d3",7,4,Q.Euler(0,0,39));
            }
            // Pen clips and helmet vents.
            for(int j=0;j<3;j++)
                g.Box(new V(.366f*s,.215f,j*.068f-.079f),new V(.039f,.069f,.038f),"b95c1a");
        }
        g.Ball(new V(0,-.064f,.363f),new V(.075f,.052f,.055f),"ec7953");

        // Hard hat with a rolled brim, crown reinforcement and inset lamp.
        for(int i=0;i<5;i++)
        {
            float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;
            V low=V.up*(.153f+.305f*Mathf.Sin(a)), high=V.up*(.153f+.305f*Mathf.Sin(b));
            g.Rod(low,high,.388f*Mathf.Cos(a),i==4?0:.388f*Mathf.Cos(b),Safety,16);
        }
        g.Rod(new V(0,.15f,0),new V(0,.209f,0),.397f,.392f,"de7816",16);
        g.Rod(new V(0,.154f,.038f),new V(0,.174f,.038f),.439f,.445f,Ink,18);
        g.Rod(new V(0,.174f,.038f),new V(0,.206f,.038f),.445f,.421f,"ffbf28",18);
        for(int j=0;j<6;j++)
        {
            float a=(j-3)*.417f,b=a+.417f;
            V Rib(float angle) => new V(0,.16f+.299f*Mathf.Cos(angle),.379f*Mathf.Sin(angle));
            g.Bar(Rib(a),Rib(b),.091f,.035f,"ffd144");
        }
        if(goggles)
        {
            g.Rod(new V(0,.245f,0),new V(0,.326f,0),.391f,.344f,Ink,16);
            g.Box(new V(0,.306f,.378f),new V(.169f,.064f,.056f),Leather);
        }
        else
        {
            g.Rod(new V(0,.267f,.314f),new V(0,.267f,.438f),.108f,.113f,Ink,12);
            g.Rod(new V(0,.267f,.431f),new V(0,.267f,.45f),.101f,.099f,Bolt,12);
            g.Rod(new V(0,.267f,.448f),new V(0,.267f,.455f),.078f,.075f,"!ffe8a0",12);
        }
        g.Make(parent,"Freckles & lamp");
        return e.Make(parent,"Goggles");
    }

    Transform SmallTool(Transform parent,int tool)
    {
        var g=new Geo();
        if(tool==0)axePoint=HandArt.BuildAxe(g);
        else if(tool==1)
        {
            Press(g,new V(0,-.148f,0),new V(.269f,.196f,.308f),.038f,Safety);
            g.Rod(new V(0,-.161f,.105f),new V(0,-.161f,.24f),.127f,.185f,Ink,12);
            g.Rod(new V(0,-.161f,.232f),new V(0,-.161f,.254f),.159f,.159f,"!fff0ae",12);
            Press(g,new V(0,0,0),new V(.073f,.069f,.28f),.021f,Coal);
        }
        else EquipmentModels.Tool(g,tool,false);
        return g.Make(parent,EquipmentModels.Names[tool]);
    }

    /// <summary>Pose intensity for a tool use, between zero (idle) and one (impact).</summary>
    void ActWithHands(Contract.HandPose action){
        float phase=action.phase;
        int item=action.kind switch{
            Contract.Gesture.Lift or Contract.Gesture.Install or Contract.Gesture.Carry=>(int)HandProps.Item.Battery,
            Contract.Gesture.Beacon=>(int)HandProps.Item.Radio,
            Contract.Gesture.Repair=>(int)HandProps.Item.Spanner,
            Contract.Gesture.CellSwap=>(int)HandProps.Item.Cell,
            Contract.Gesture.PlantMark=>(int)HandProps.Item.Marker,
            Contract.Gesture.Sample=>(int)HandProps.Item.Sample,
            Contract.Gesture.Wrap or Contract.Gesture.Help=>(int)HandProps.Item.Gauze,
            Contract.Gesture.Boards=>(int)HandProps.Item.Boards,
            Contract.Gesture.Give=>(int)HandProps.Item.Parcel,
            Contract.Gesture.Fuel or Contract.Gesture.Feed=>(int)HandProps.Item.Firewood,
            Contract.Gesture.Flare=>(int)HandProps.Item.Flare,Contract.Gesture.Unlock=>(int)HandProps.Item.Card,_=>-1
        };
        if(!action.Gripping||action.kind==Contract.Gesture.Wrap&&phase>.779f||
            (action.kind==Contract.Gesture.CellSwap||action.kind==Contract.Gesture.PlantMark)&&phase>.75f)item=-1;
        if(item!=display){
            if(display>=0)items[display].gameObject.SetActive(false);
            display=item;
            if(item>=0)items[item].gameObject.SetActive(true);
        }
        float reach=Mathf.Sin(phase*Mathf.PI);
        if(action.kind==Contract.Gesture.Wrap){
            BindArm(0,new V(.016f,.221f+.097f*reach,.501f),Q.Euler(0,44,-6));
            var wrist=fist[0].localPosition;
            var elbow=forearm[0].localPosition;
            var axis=(wrist-elbow).normalized;
            float lay=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.147f,.781f,phase));
            V around=Q.AngleAxis(759.6f*lay,axis)*V.ProjectOnPlane(V.up,axis).normalized;
            V roll=V.Lerp(elbow,wrist,.41f+.19f*lay)+around*.148f;
            BindArm(1,roll+around*.069f,Q.Euler(0,-48,32));
            if(item>=0){
                items[item].localPosition=roll;
                items[item].localRotation=Q.FromToRotation(V.right,axis);
            }
            return;
        }
        V mid=new V(0,.202f,.461f+.112f*reach),side=V.right*.149f;
        if(action.kind==Contract.Gesture.Repair){
            var q=Q.AngleAxis(62-53*Mathf.SmoothStep(0,1,phase),V.forward)*Q.Euler(19,0,0);
            var gripPoint=new V(.164f,.127f,.405f)+V.forward*(reach*.083f);
            items[item].SetLocalPositionAndRotation(gripPoint,q);
            BindArm(0,new V(-.209f,.293f,.507f),Q.identity);
            BindArm(1,gripPoint,q);
            return;
        }
        if(action.kind==Contract.Gesture.Stake){
            float fling=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.45f,phase));
            V push=new V(0,-.069f+.257f*reach-.091f*fling,.369f+.291f*reach);
            V split=V.right*(.178f+.131f*fling);
            BindArm(0,push-split,Q.Euler(-26+43*fling,8,-75));
            BindArm(1,push+split,Q.Euler(-26+43*fling,-8,75));return;
        }
        if(action.kind==Contract.Gesture.Turn){
            Reach(arms[0],new V(-.256f,.04f,.238f));
            Reach(arms[1],mid+new V(.025f,.09f*phase,0));return;
        }
        if(action.kind==Contract.Gesture.Wheel)side=Q.AngleAxis(-18+186*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.17f,.82f,phase)),V.forward)*side;
        if(action.kind==Contract.Gesture.Pull)mid.y+=.21f-.29f*phase;
        if(action.kind==Contract.Gesture.Search||action.kind==Contract.Gesture.Lift||action.kind==Contract.Gesture.Help)mid.y-=.318f*(1-phase);
        if(item>=0){
            if(item<=3)side=V.right*(item==1?.181f:.224f);
            else {side=V.right*.086f;mid.y+=.06f;}
            items[item].localPosition=mid;items[item].localRotation=Q.Euler(-5,0,0);
        }
        Reach(arms[0],mid-side);Reach(arms[1],mid+side);
    }

    public void CaseGrip(V left,V right){
        V a=body.InverseTransformPoint(left),b=body.InverseTransformPoint(right);
        if(a.x>b.x)(a,b)=(b,a);
        Reach(arms[0],a);Reach(arms[1],b);
    }
    public void Act(float swing) => action=Mathf.Clamp01(swing);

    static readonly V grip=new V(0,-.469f,.195f);

    // Arms on these small workers have a rigid elbow. Align the shoulder-to-palm
    // vector to the desired grip point, with modest sleeve stretch for long guns.
    static void Reach(Transform arm,V point)
    {
        V dir=point-arm.localPosition;
        arm.localRotation=Q.FromToRotation(grip,dir);
        arm.localScale=V.one*Mathf.Clamp(dir.magnitude/grip.magnitude,.87f,1.15f);
    }

    public void Pose(float time,float pace,int tool,bool down,bool carrying,Contract.Crew actor=null,Contract.HandPose motion=default)
    {
        tool=Mathf.Clamp(tool,0,equipment.Length-1);
        if(equipped!=tool)
        {
            if(equipped>=0) equipment[equipped].gameObject.SetActive(false);
            equipment[tool].gameObject.SetActive(true);
            equipped=tool;
        }
        if(backpack.gameObject.activeSelf==down)backpack.gameObject.SetActive(!down);
        if(cargo.gameObject.activeSelf!=(carrying&&!down))cargo.gameObject.SetActive(carrying&&!down);
        pace=Mathf.Clamp01(pace);
        step+=Time.deltaTime*(6+pace*6);
        float walk=Mathf.Sin(step)*pace, bounce=(1-Mathf.Cos(step*2))*.034f*pace;
        float breath=.009f*Mathf.Sin(time*2.7f);
        bool gun=tool==2||tool==3;
        float work=down?0:action;
        body.localPosition=new V(0,.68f+bounce+breath,0);
        body.localRotation=Q.Euler(4+pace*13,walk*8+(gun?19+10*work:0),-walk*6);
        head.localRotation=Q.Euler(-2-pace*9,Mathf.Sin(time*1.61f)*6-walk*5-(gun?17:0),walk*5);
        float blink=Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(time,4.2f)-3.66f)*21);
        eyes.localScale=new V(1,.06f+.94f*blink,1);
        for(int j=0;j<2;j++)
        {
            float s=j*2-1;
            legs[j].localPosition=new V(s*.152f,.648f+bounce,0);
            legs[j].localRotation=Q.Euler(walk*s*48+3,8*s,s*2);
            float lift=j==0?6:(tool==0||tool==6?13:34)+work*27;
            arms[j].localRotation=Q.Euler(-lift-s*walk*(j==0?49:16)-pace*14,0,s*11);
            arms[j].localScale=V.one;
        }

        Transform held=equipment[tool];
        EquipmentModels.Articulate(moving[tool],tool,work,work);
        held.gameObject.SetActive(!down&&!motion.Manual);
        ShowWorkArms(!down&&(motion.Manual?motion.kind==Contract.Gesture.Wrap||motion.kind==Contract.Gesture.Repair:ToolStroke.Active(tool)));
        if(down||!motion.Manual){
            if(display>=0)items[display].gameObject.SetActive(false);
            display=-1;
        }
        if(down){
            // Legs extend ahead of the hips. One hand braces the weight on
            // the ground while the other holds the injured worker's side.
            float pant=Mathf.Sin(time*4.4f);
            float wet=actor==null?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.61f,District.Depth(actor.p)));
            float bob=wet*Mathf.Sin(time*2.7f);
            body.localPosition=new V(0,.239f+.026f*bob,0);
            body.localRotation=Q.Euler(12+pant*2-17*wet,8,11-7*wet);
            head.localRotation=Q.Euler(-8+pant*3,-12+Mathf.Sin(time*1.3f)*5,-4);
            eyes.localScale=new V(1,.08f+.37f*blink,1);
            legs[0].localPosition=new V(-.136f,.229f,.029f);
            legs[1].localPosition=new V(.136f,.237f,.007f);
            legs[0].localRotation=Q.Euler(-83+52*wet+7*bob,-23,-7);
            legs[1].localRotation=Q.Euler(-82+49*wet-7*bob,13,9);
            Reach(arms[0],body.InverseTransformPoint(root.TransformPoint(new V(-.484f-.154f*wet,.112f+.254f*wet+.035f*bob,.158f+.09f*bob))));
            Reach(arms[1],new V(.074f,.17f,.31f));
            return;
        }
        if(motion.Manual){
            ActWithHands(motion);
            return;
        }
        if(ToolStroke.Active(tool)){
            SwingTool(held,tool,actor,motion,bounce+breath);return;
        }
        if(gun)
        {
            // Moving from low-ready to the firing stance turns the body as well
            // as the rifle. The supporting hand follows the pump along its rail.
            Q aim=Q.Euler(6-15*work+walk*4,-47+15*work,-4-work*2);
            V palm=new V(.167f,.123f+work*.08f+walk*.02f,.344f-.022f*work);
            V stockGrip=new V(.021f,-.094f,-.036f);
            V leftGrip=tool==2?new V(-.049f,-.09f,.285f-work*.077f):new V(-.044f,-.071f,.235f);
            V cartridge=tool==2?ammunition.Shell(actor,new V(-.098f,-.26f,.059f),out _,out _):
                ammunition.Magazine(actor);
            if(actor!=null&&actor.reload>0){
                float phase=Mathf.Clamp01(actor.ReloadAge/actor.ReloadDuration);
                float load=Mathf.Clamp01(Mathf.Sin(phase*Mathf.PI)*3.1f);
                aim=Q.Slerp(aim,Q.Euler(-14,-63,tool==2?-74:-31),load);
                leftGrip=V.Lerp(leftGrip,cartridge,load);
                if(tool==3&&actor.ReloadAge>1.55f){
                    float t=actor.ReloadAge;
                    float pull=Mathf.Clamp01(1-Mathf.Abs(t-2.04f)*6.82f);
                    float twist=Mathf.Clamp01(1-Mathf.Abs(t-2.04f)*3.9f);
                    EquipmentModels.Articulate(moving[tool],tool,pull,twist);
                    float handle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.55f,1.86f,t))*
                        (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.23f,2.48f,t)));
                    leftGrip=V.Lerp(leftGrip,new V(-.117f,.018f,-.078f-.116f*pull),handle);
                }
            }else if(actor!=null&&actor.ShotAge>=0){
                float cycle=actor.ShotAge;
                float action=Mathf.Clamp01(1-Mathf.Abs(cycle-GunTiming.SlideAge(tool))*(tool==2?5:3.06f));
                EquipmentModels.Articulate(moving[tool],tool,action,Mathf.Sqrt(action));
                if(tool==3)leftGrip=V.Lerp(leftGrip,new V(-.103f,.032f,-.08f),action);
                else leftGrip.z-=.078f*action;
            }
            held.localRotation=aim;
            held.localPosition=palm-aim*stockGrip;
            Reach(arms[1],palm);
            Reach(arms[0],held.localPosition+aim*leftGrip);
        }
        else
        {
            if(tool==Contract.Launcher){
                var pos=new V(.259f,.127f+.092f*work,.435f);
                held.localRotation=Q.Euler(14-34*work,-12,4);
                held.localPosition=pos-held.localRotation*new V(0,-.106f,-.041f);
                Reach(arms[1],pos);
                EquipmentModels.Articulate(moving[tool],tool,Contract.OpenBreech(actor),0);return;
            }
            bool strike=tool==0||tool==6||tool==Contract.Prod;
            float tilt=tool switch { 0=>-5,1=>0,5=>14,6=>-6,7=>32,_=>8 };
            held.localPosition=arms[1].localPosition+arms[1].localRotation*grip;
            held.localRotation=Q.Euler(tilt+(strike?72:31)*work,-11-22*work,
                (strike?-14:0)+work*(tool==5?50:9));
        }
    }
}
