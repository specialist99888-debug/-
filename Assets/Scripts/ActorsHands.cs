using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static ShiftArt;

public sealed class HandArt
{
    public Transform root;
    public V Muzzle => tools[current].TransformPoint(tips[current]);

    readonly Transform[] tools = new Transform[4], cells = new Transform[4];
    readonly V[] tips = new V[4];
    readonly Transform wrists;
    readonly Camera eye;
    int current = -1;
    float stride, swap;
    const string Grip = "e9691c", GloveShade = "b64212", Gun = "504856", Metal = "9c9192";

    public HandArt(Transform parent)
    {
        eye=parent.GetComponentInParent<Camera>();
        root=Joint(parent,"Field kit",V.zero);
        // Keep the forearms inside the player's collision radius when leaning into a wall.
        root.localScale=V.one*.59f;
        wrists=Joint(root,"Wrists",V.zero);
        tools[0]=Axe();
        tools[1]=Lamp();
        tools[2]=Firearm(false);
        tools[3]=Firearm(true);
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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

    public void Pose(float time,float pace,int tool,float swing,bool carrying)
    {
        tool=Mathf.Clamp(tool,0,3);
        if(current!=tool)
        {
            if(current>=0) tools[current].gameObject.SetActive(false);
            current=tool;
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
        if(tool==0)
        {
            turn+=new V(42,-44,16)*strike;
            offset+=new V(-.128f,.004f,.054f)*strike;
        }
        else if(tool==1)
        {
            offset+=new V(0,.026f,-.034f)*strike;
            turn+=new V(-6,-4,4)*strike;
        }
        else
        {
            offset+=new V(.016f,.007f,tool==2?-.113f:-.063f)*strike;
            turn+=new V(tool==2?-13:-7,2,tool==2?-6:4)*strike;
        }
        if(carrying) offset.y-=.036f;
        float aspect=eye?eye.aspect:1.7778f;
        offset.x-=Mathf.Clamp((1.70f-aspect)*.21f,0,.134f);
        offset+=tool==1?new V(.097f,-.086f,.073f):tool==0?new V(.075f,-.055f,.036f):new V(.025f,-.042f,.033f);
        V pivot=new V(.264f,-.155f,.373f);
        Q q=Q.Euler(turn);
        wrists.localRotation=q;
        wrists.localPosition=offset+pivot-q*pivot;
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
        V across=V.Cross(dir,V.back).normalized, near=V.Cross(across,dir);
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
        V palm=new V(.282f,-.167f,.374f);
        Sleeve(g,new V(.372f,-.349f,.233f),palm,1.14f);
        g.Ball(palm,new V(.08f,.072f,.062f),Grip,10,7,Q.Euler(0,0,-38));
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
        tips[0]=new V(.297f,.061f,.496f);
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

    Transform Firearm(bool rifle)
    {
        var g=new Geo();
        string paint=rifle?"e9a428":"a04c2a";
        float length=rifle?.52f:.432f;
        Press(g,new V(0,-.086f,-.131f),new V(.092f,.158f,.261f),.023f,Leather);
        Press(g,new V(0,-.056f,-.139f),new V(.095f,.089f,.253f),.014f,paint);
        Press(g,new V(0,.016f,.014f),new V(.108f,.135f,.231f),.023f,Gun);
        Press(g,new V(0,.017f,.039f),new V(.112f,.135f,.151f),.022f,paint);
        Press(g,new V(0,.016f,-.094f),new V(.106f,.125f,.033f),.018f,Ink);
        Press(g,new V(0,.019f,-.109f),new V(.093f,.096f,.009f),.015f,Gun);
        for(int j=0;j<2;j++)
            Screw(g,new V((j*2-1)*.028f,.046f,-.115f),.006f);
        for(int j=0;j<4;j++)
            g.Box(new V(-.056f,.027f,.018f+j*.021f),new V(.007f,.054f,.011f),Ink,Q.Euler(17,0,0));
        g.Box(new V(-.059f,-.024f,.037f),new V(.008f,.014f,.088f),Metal);
        g.Rod(new V(0,.035f,.098f),new V(0,.035f,length),.034f,.028f,Gun,10);
        g.Rod(new V(0,-.032f,.104f),new V(0,-.032f,length*.82f),.026f,.024f,Ink,10);
        Press(g,new V(0,-.034f,.236f),new V(.093f,.089f,.173f),.022f,paint);
        for(int j=0;j<6;j++)
            Press(g,new V(0,-.035f,.173f+j*.026f),new V(.102f,.094f,.011f),.023f,Leather);
        g.Rod(new V(0,.035f,length-.043f),new V(0,.035f,length),.038f,.038f,Coal,10);
        g.Rod(new V(0,.035f,length-.057f),new V(0,.035f,length-.041f),.039f,.039f,Metal,10);
        g.Box(new V(0,.074f,length-.035f),new V(.012f,.024f,.022f),Ink);
        g.Box(new V(0,.086f,length-.035f),new V(.008f,.011f,.018f),"!ff5930");
        if(rifle)
        {
            // Induction jacket with a hooded optic, mounted over a raised rail.
            g.Rod(new V(0,.035f,.117f),new V(0,.035f,.384f),.038f,.029f,"!3bdfda",10);
            for(int j=0;j<8;j++)
                g.Rod(new V(0,.035f,.119f+j*.034f),new V(0,.035f,.141f+j*.034f),.044f,.044f,Coal,10);
            Press(g,new V(0,.09f,.018f),new V(.07f,.041f,.144f),.009f,Ink);
            g.Rod(new V(0,.136f,-.066f),new V(0,.136f,.199f),.046f,.039f,Coal,12);
            g.Rod(new V(0,.136f,-.084f),new V(0,.136f,-.026f),.054f,.054f,Ink,12);
            g.Rod(new V(0,.136f,-.086f),new V(0,.136f,-.08f),.043f,.043f,Metal,12);
            g.Rod(new V(0,.136f,-.087f),new V(0,.136f,-.085f),.036f,.036f,"245969",12);
            g.Ball(new V(-.015f,.149f,-.088f),new V(.013f,.004f,.002f),"!70d7d0",7,4,Q.Euler(0,0,36));
            g.Rod(new V(0,.136f,.134f),new V(0,.136f,.189f),.055f,.055f,Ink,12);
            g.Rod(new V(0,.136f,.149f),new V(0,.136f,.161f),.056f,.056f,Safety,12);
        }
        else
        {
            for(int j=0;j<2;j++)
                g.Box(new V((j*2-1)*.024f,.09f,-.071f),new V(.023f,.024f,.023f),Ink);
            // Spare red cartridges on a black side saddle.
            Press(g,new V(-.05f,-.062f,-.183f),new V(.026f,.098f,.13f),.008f,Ink);
            for(int j=0;j<4;j++)
            {
                V a=new V(-.066f,-.09f,-.226f+j*.03f);
                g.Rod(a,a+V.up*.089f,.013f,.013f,"c93325",8);
                g.Rod(a+V.up*.081f,a+V.up*.102f,.014f,.014f,Safety,8);
            }
        }
        GripHands(g);
        int index=rifle?3:2;
        tips[index]=new V(0,.035f,length);
        Transform t=g.Make(wrists,rifle?"Coil rifle":"Ranger • 12 gauge");
        t.localPosition=new V(.25f,-.166f,.471f);
        t.localRotation=Q.Euler(-5,-19,-6);
        return t;
    }

    static void GripHands(Geo g)
    {
        V right=new V(.038f,-.101f,-.049f);
        Sleeve(g,new V(.237f,-.288f,-.272f),right);
        g.Ball(right,new V(.072f,.074f,.069f),Grip);
        Knuckle(g,right+new V(.027f,.03f,.036f),new V(.063f,-.064f,.078f),.018f);
        Knuckle(g,right+new V(-.018f,.033f,-.038f),new V(-.048f,-.027f,-.071f),.023f);
        V left=new V(-.049f,-.095f,.235f);
        Sleeve(g,new V(-.288f,-.263f,-.095f),left,1.08f);
        g.Ball(left,new V(.068f,.066f,.083f),Grip);
        Knuckle(g,left+new V(-.027f,.02f,-.046f),new V(-.062f,.014f,.247f),.025f);
        for(int i=0;i<4;i++)
        {
            V a=left+new V(.017f,-.007f,.055f-.036f*i);
            Knuckle(g,a,a+new V(.093f,.018f,0),.019f);
        }
    }
}
