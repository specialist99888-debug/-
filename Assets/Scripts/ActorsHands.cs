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
        MakeGloves();MakeWork();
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
            root.localScale=V.one*(tool switch {1=>.33f,2=>.335f,3=>.228f,_=>.448f});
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
            case 0:
            case 6:
                turn+=(tool==0?new V(27,-30,3):new V(31,-4,12))*strike;
                offset+=new V(-.128f,.004f,.054f)*strike;
                break;
            case 1:
                offset+=new V(0,.026f,-.034f)*strike;
                turn+=new V(-6,-4,4)*strike;
                break;
            case 2:
            case 3:
                offset+=new V(.016f,.007f,tool==2?-.113f:-.063f)*strike;
                turn+=new V(tool==2?-13:-7,2,tool==2?-6:4)*strike;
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
        if(tool>=4) EquipmentModels.Articulate(moving[tool],tool,strike,0);

        if(carrying) offset.y-=.036f;
        float aspect=eye?eye.aspect:1.7778f;
        offset.x-=Mathf.Clamp((1.70f-aspect)*.21f,0,.134f);
        offset+=tool==1?new V(.097f,-.086f,.073f):tool==0?new V(.033f,-.038f,.032f):new V(.025f,-.042f,.033f);
        V pivot=new V(.264f,-.155f,.373f);
        Q q=Q.Euler(turn);
        wrists.localRotation=q;
        wrists.localPosition=offset+pivot-q*pivot;
        FirearmPose(tool,actor);
        UseTool(tool,strike,motion);
        if(tool==0||tool>=4){
            V grip=tool==0?AxePalm:ToolPalm;
            V at=InView(tools[tool].TransformPoint(grip));
            // Follow the moving grasp, keeping the other end beyond the lower edge.
            right.SleeveTo(at,new V(.45f,-.476f,.165f),1.085f);
        }
    }

    static readonly V AxePalm=new(.282f,-.167f,.374f),ToolPalm=new(.047f,-.008f,-.014f);
    // Panels follow the leather around the heel of the hand. Broken contrasting
    // stitches and split finger guards remain visible in oblique light.
    static void HeelPad(Geo g,V origin,V radius,Q turn){
        V P(float u,float v,float raised=0){
            float z=-Mathf.Sqrt(Mathf.Max(.035f,1-u*u-v*v));
            return origin+turn*V.Scale(new V(u,v,z),radius)*(1.015f+raised);
        }
        for(int i=0;i<5;i++){
            float a=i*.221f-.38f,b=a+.221f;
            float top=i==4?.225f:.343f,bottom=i==0?-.395f:-.487f;
            V tl=P(a,top),tr=P(b,top),bl=P(a,bottom),br=P(b,bottom);
            float mid=(a+b)*.5f;
            V peak=P(mid,-.037f,.041f);
            g.Tri(tl,tr,peak,"a23914");g.Tri(tr,br,peak,"923116");
            g.Tri(peak,br,bl,"a53917");g.Tri(peak,bl,tl,"b24114");
            if(i<4)g.Rod(P(a+.049f,top-.07f,.012f),P(b-.049f,top-.07f,.012f),.00104f,.00104f,"f2ac55",4);
            if(i<4)g.Rod(P(a+.058f,-.27f,.034f),P(b-.061f,-.27f,.034f),.0025f,.0025f,"723121",4);
        }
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
        V heel=new V(.127f,-.269f,.344f), poll=new V(.565f,.112f,.583f);
        V dir=(poll-heel).normalized;
        V side=V.Cross(dir,V.forward).normalized, face=V.Cross(dir,side);
        g.Rod(heel,poll,.024f,.03f,"ae7040",9);
        g.Rod(heel-dir*.006f,heel+dir*.033f,.027f,.025f,Leather,9);
        g.Rod(poll-dir*.019f,poll+dir*.008f,.032f,.028f,"da9e5e",9);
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
        V palm=AxePalm;
        V radius=new V(.08f,.072f,.062f);
        Q turn=Q.Euler(0,0,-38);
        g.Ball(palm,radius,Grip,10,7,turn);
        HeelPad(g,palm,radius,turn);
        for(int i=0;i<4;i++)
        {
            V p=V.Lerp(heel,poll,.228f+i*.052f);
            V a=p+side*.012f+face*.039f;
            V b=p-side*.047f+face*.018f;
            Knuckle(g,a,b,.0185f);
            Capsule(g,b,b-face*.033f+side*.003f,.017f,GloveShade,7);
        }
        V thumb=V.Lerp(heel,poll,.424f);
        Knuckle(g,thumb+side*.049f+face*.046f,thumb-side*.022f+face*.049f,.024f);
        g.Ball(thumb+side*.032f+face*.032f,new V(.038f,.032f,.037f),Grip);
        AxeHead(g);
        tips[0]=new V(.274f,.008f,.509f);
        return g.Make(wrists,"No. 9 • Hudson axe");
    }

    static void AxeHead(Geo g)
    {
        // Side silhouette varies in thickness from the polished edge to the hammer poll.
        // The extra stations around the beard produce a concave lower edge.
        V[] upper={
            new V(.301f,.077f,.566f), new V(.319f,.092f,.546f),
            new V(.377f,.137f,.514f), new V(.451f,.108f,.485f),
            new V(.508f,.083f,.464f), new V(.534f,.067f,.461f)
        };
        V[] lower={
            new V(.308f,-.059f,.565f),new V(.319f,-.048f,.545f),
            new V(.374f,-.016f,.515f),new V(.414f,-.01f,.499f),
            new V(.455f,-.021f,.484f),new V(.478f,-.033f,.483f)
        };
        float[] width={.0016f,.027f,.055f,.079f,.084f,.078f};
        for(int i=0;i<upper.Length;i++)
        {
            upper[i]*=.9f;
            lower[i]*=.9f;
            if(i>=2) width[i]+=.043f;
        }
        string[] paint={"e5cea6","584950","a13d25","ab4223","513e3f"};
        for(int i=0;i<5;i++)
        {
            V a=upper[i],b=upper[i+1],c=lower[i+1],d=lower[i];
            V du=V.forward*width[i],dv=V.forward*width[i+1];
            g.Quad(a,b,c,d,paint[i]);
            g.Quad(a+du,d+du,c+dv,b+dv,"533f42");
            g.Quad(a,a+du,b+dv,b,i<2?"d1ae8d":"705657");
            g.Quad(d,c,c+dv,d+du,i==0?Bolt:Coal);
            V Front(float u,float v)
            {
                V p=V.LerpUnclamped(a,b,u),q=V.LerpUnclamped(d,c,u);
                return V.LerpUnclamped(p,q,v)-V.forward*.0016f;
            }
            g.Quad(Front(0,0),Front(1,0),Front(1,.018f),Front(0,.018f),i==0?"fff2c7":Ink);
            g.Quad(Front(0,.973f),Front(1,.973f),Front(1,1),Front(0,1),Ink);
            // Chipped enamel over bare steel. The patterns live on the blade and
            // stay attached to it during the full sweep.
            var rng=new System.Random(i+47);
            float Next() => (float)rng.NextDouble();
            for(int j=0;j<24;j++)
            {
                float u=.1f+Next()*.78f,v=.1f+Next()*.79f;
                float r=.023f+Next()*Next()*.138f;
                string fleck=i==0?"85604a":(i==1?"bd532d":(j%3==0?"ce7250":"534044"));
                g.Tri(Front(u-r,v+r*.35f),Front(u+r*.27f,v-r*.53f),
                      Front(u+r,v),fleck);
                if(j%4==0)
                    g.Tri(Front(u,v),Front(u+r*.31f,v-.02f),
                          Front(u+r*.17f,v+r*.75f),fleck);
            }
            if(i==2 || i==3)
            {
                g.Tri(Front(.08f,.75f),Front(.68f,.18f),Front(.35f,.52f),"eba16b");
                g.Tri(Front(.14f,.78f),Front(.68f,.29f),Front(.30f,.70f),"623434");
            }
        }
        g.Quad(upper[5],upper[5]+V.forward*width[5],lower[5]+V.forward*width[5],lower[5],Coal);
        for(int i=0;i<2;i++)
        {
            V p=V.Lerp(upper[4],lower[4],i==0?.24f:.72f)-V.forward*.002f;
            Screw(g,p,.0074f);
        }
        g.Tri(new V(.271f,.039f,.507f),new V(.275f,.025f,.502f),new V(.279f,.059f,.498f),"fff1ce");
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
        Press(g,new V(0,.133f,-.071f),new V(.069f,.145f,.052f),.013f,Ink);
        Press(g,new V(0,.151f,.097f),new V(.069f,.148f,.049f),.013f,Ink);
        Press(g,new V(0,.213f,.009f),new V(.075f,.058f,.213f),.016f,Leather);
        Press(g,new V(0,.209f,-.096f),new V(.056f,.036f,.009f),.007f,Safety);
        V palm=new V(.072f,.208f,-.014f);
        Sleeve(g,new V(.422f,-.185f,-.173f),palm,1.36f);
        g.Ball(palm,new V(.085f,.068f,.079f),Grip);
        for(int i=0;i<4;i++)
        {
            V top=new V(-.014f,.259f,.054f-i*.039f);
            Knuckle(g,top+V.right*.067f,top,.023f);
            Knuckle(g,top,top+new V(-.031f,-.048f,0),.021f);
        }
        Knuckle(g,new V(.059f,.216f,-.082f),new V(.018f,.183f,-.063f),.026f);
        Sleeve(g,new V(-.222f,-.268f,-.209f),new V(-.061f,-.146f,.017f));
        g.Ball(new V(-.052f,-.153f,.01f),new V(.105f,.041f,.079f),Grip);
        for(int i=0;i<4;i++)
        {
            V a=new V(-.11f,-.128f,.067f-i*.034f);
            Knuckle(g,a,a+new V(-.021f,.046f,.008f),.018f);
        }
        Transform t=g.Make(wrists,"Arc lamp");
        t.localPosition=new V(.358f,-.195f,.632f);
        t.localRotation=Q.Euler(-1,-18,-4);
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
        bool gun=slot==2||slot==3;
        var g=new Geo();
        EquipmentModels.Tool(g,slot,true);
        if(gun)TriggerHand(g);
        else Glove(g);
        Transform t=g.Make(wrists,EquipmentModels.Names[slot]);
        moving[slot]=EquipmentModels.ActionPart(t,slot);
        tips[slot]=EquipmentModels.Tips[slot];

        // Each grip has its own resting plane. The sight line clears the screen centre.
        switch(slot){
            case 2:
                t.localPosition=new V(.263f,-.163f,.453f);
                t.localRotation=Q.Euler(-5,-21,-9);
                break;
            case 3:
                t.localPosition=new V(.232f,-.188f,.491f);
                t.localRotation=Q.Euler(-5.3f,-11.8f,2);
                break;
            case 4:
                t.localPosition=new V(.339f,-.202f,.47f);
                t.localRotation=Q.Euler(14,25,-8);
                break;
            case 5:
                t.localPosition=new V(.278f,-.176f,.441f);
                t.localRotation=Q.Euler(17,27,-18);
                break;
            case 6:
                t.localPosition=new V(.279f,-.181f,.489f);
                t.localRotation=Q.Euler(24,1,-22);
                break;
            default:
                t.localPosition=new V(.283f,-.195f,.466f);
                t.localRotation=Q.Euler(17,22,10);
                break;
        }
        return t;
    }

    static void Glove(Geo g)
    {
        V palm=ToolPalm;
        V radius=new V(.064f,.084f,.064f);
        g.Ball(palm,radius,Grip,9,6);
        HeelPad(g,palm,radius,Q.identity);
        for(int i=0;i<4;i++)
        {
            V a=new V(.012f,.042f-i*.035f,-.048f);
            V b=a+new V(-.052f,.009f,.018f);
            Knuckle(g,a,b,.018f);
            Capsule(g,b,b+Z*.048f,.017f,GloveShade,7);
        }
        Knuckle(g,palm+new V(.011f,.027f,-.033f),new V(.009f,.067f,-.049f),.024f);
        Knuckle(g,new V(.009f,.067f,-.049f),new V(-.036f,.065f,-.019f),.021f);
    }

    static void TriggerHand(Geo g)
    {
        V right=new V(.038f,-.101f,-.049f);
        g.Ball(right,new V(.072f,.074f,.069f),Grip);
        HeelPad(g,right,new V(.072f,.074f,.069f),Q.identity);
        for(int j=0;j<3;j++)
        {
            V a=new V(.037f,-.097f-.025f*j,.013f-j*.012f);
            Knuckle(g,a,a+new V(-.076f,.003f,.006f),.016f);
        }
        Knuckle(g,right+new V(.027f,.03f,.036f),new V(.017f,-.071f,.054f),.018f);
        Knuckle(g,right+new V(-.018f,.033f,-.038f),new V(-.048f,-.027f,-.071f),.023f);
    }

    static V SupportPalm(int slot)=>slot==2?new V(-.049f,-.096f,.308f):new V(-.044f,-.073f,.265f);
}
