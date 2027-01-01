using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using UnityEngine;
using static ShiftArt;

/// <summary>Upright stalking and a shoulder-led gallop share a single articulated rig.</summary>
public sealed partial class BearArt
{
    public Transform root;
    readonly Transform chest, head, jaw, heart;
    readonly Transform[] shoulders=new Transform[2], forearms=new Transform[2], legs=new Transform[2], wrists=new Transform[2];
    readonly System.Random noise=new System.Random(977);
    const string Pitch="^0d0e19", Hide="^191927", Shadow="^12121f", Mane="^242336";
    const string Ember="!f47115", Hot="!ffbd38", Teeth="d2b793";
    float stride, lunge, shock, bound;

    public BearArt(Transform parent)
    {
        root=Joint(parent,"Хозяин",V.zero);
        chest=Joint(root,"Hackles",new V(0,5.84f,0));
        head=Joint(chest,"Skull",new V(0,1.56f,1.45f));
        jaw=Face();
        heart=Body();
        for(int i=0;i<2;i++)
        {
            float s=i*2-1;
            legs[i]=Haunch(i);
            shoulders[i]=UpperArm(s);
            forearms[i]=Claws(shoulders[i],i);
        }
        WarningMarks();Mantle();ash=new ResinAsh(root);Pose(0,0,false,false);
    }

    float R(float min,float max) => min+(float)noise.NextDouble()*(max-min);

    // Veils of torn, overlapping fur. Every strand tapers to a point and folds
    // over a ridge, breaking up the silhouette in front, profile and back views.
    void Ruff(Geo g,V center,V radius,float latitude,float length,int count,float lift=0,bool cuff=false)
    {
        for(int i=0;i<count;i++)
        {
            float a=(i+R(-.26f,.26f))*Mathf.PI*2/count;
            V outwards=new V(Mathf.Cos(a),0,Mathf.Sin(a));
            V tangent=new V(-outwards.z,0,outwards.x);
            float h=Mathf.Clamp(latitude+R(-.092f,.092f),-.94f,.94f);
            float r=Mathf.Sqrt(1-h*h);
            V start=center+V.Scale(outwards*r+V.up*h,radius)*.934f;
            V width=V.Scale(tangent,radius)*r*R(3.9f,5.8f)/count;
            V ridge=outwards*length*R(.25f,.54f)+V.up*R(.02f,.14f)*length;
            V tip=start+(outwards*R(.31f,.83f)+tangent*R(-.24f,.24f)
                +V.up*(R(-1.25f,-.79f)+lift))*length;
            if(cuff){
                // Comb the underside towards the wrist. The long tufts on
                // the outside stay visible when the forearm touches down.
                tip.y=Mathf.Max(tip.y,-1.786f);
                tip.z=Mathf.Max(tip.z,-1.015f-.478f*tip.y+.151f*Mathf.Abs(tip.x));
                ridge.z=Mathf.Max(ridge.z,-.069f);
            }
            Lock(g,start,tip,width,ridge,noise.Next(5)==0?Mane:Hide,noise.Next(3)==0?Pitch:Shadow);
        }
    }

    // Slits in the bark have a dark lip and a hot central vein.
    static void Scar(Geo g,V a,V b,V c,float size)
    {
        V dir=(c-a).normalized;
        V right=new V(dir.y,-dir.x,0)*size;
        V z=V.forward*.029f;
        g.Quad(a,b+right*1.6f,c,b-right*1.63f,"612d1c");
        g.Quad(a+z,b+right+z,c+z,b-right+z,Ember);
        g.Quad(V.Lerp(a,b,.31f)+z*2,b+right*.57f+z*2,V.Lerp(c,b,.44f)+z*2,b-right*.39f+z*2,Hot);
        g.Tri(b+z,c+right*1.91f,V.Lerp(b,c,.4f)+z,Ember);
    }

    Transform Body()
    {
        var g=new Geo();
        V ribs=new V(0,.01f,-.23f), radii=new V(2.44f,2.4f,1.78f);
        g.Ball(ribs,radii,Hide,15,10);
        g.Ball(new V(0,.79f,-.881f),new V(2.21f,1.97f,1.74f),Shadow,13,9);
        g.Ball(new V(0,-1.47f,-.347f),new V(1.71f,1.82f,1.48f),Shadow,13,9);
        Ruff(g,ribs,radii,.68f,1.22f,16,1.27f);
        Ruff(g,ribs,radii,.33f,1.68f,22,.58f);
        Ruff(g,ribs,radii,-.03f,1.1f,21,.14f);
        Ruff(g,ribs,radii,-.27f,.84f,21);
        Ruff(g,new V(0,-1.51f,-.35f),new V(1.74f,1.86f,1.5f),-.05f,.82f,19);
        Ruff(g,new V(0,-1.51f,-.35f),new V(1.74f,1.86f,1.5f),-.41f,.84f,17);
        for(int i=0;i<18;i++)
        {
            float a=R(-1.2f,1.2f);
            V p=new V(R(-1.4f,1.4f),1.87f-.58f*Mathf.Abs(a),-.91f+a);
            V tip=p+new V(p.x*.31f,R(.63f,1.31f),R(-1.8f,-.3f));
            Lock(g,p,tip,new V(.37f,-.087f,.08f),new V(0,.78f,.21f),Hide,Mane);
        }
        Scar(g,new V(-1.6f,-.1f,1.53f),new V(-1.21f,-.64f,1.81f),new V(-.82f,-.94f,1.75f),.13f);
        Scar(g,new V(-1.48f,-.79f,1.48f),new V(-1.03f,-1.09f,1.72f),new V(-.94f,-1.56f,1.411f),.083f);
        Scar(g,new V(.43f,-1.81f,1.24f),new V(.83f,-1.06f,1.75f),new V(1.55f,-.62f,1.524f),.116f);
        Scar(g,new V(.96f,-1.39f,1.41f),new V(1.35f,-1.76f,1.19f),new V(1.27f,-2.61f,.864f),.146f);
        g.Make(chest,"Black pine pelt");

        var fire=new Geo();
        fire.Ball(V.zero,new V(.85f,.94f,.39f),"792b18",8,5);
        fire.Ball(V.forward*.144f,new V(.672f,.807f,.42f),Ember,7,5);
        fire.Ball(V.forward*.32f,new V(.483f,.522f,.351f),Hot,7,5);
        fire.Ball(V.forward*.5f,new V(.22f,.312f,.24f),"!ffefa4",7,5);
        for(int i=0;i<10;i++)
        {
            float a=(i+.5f)*.62832f;
            V n=new V(Mathf.Cos(a),Mathf.Sin(a),0), t=new V(-n.y,n.x,0);
            Lock(fire,n*.624f+V.forward*.25f,n*R(1.09f,1.46f)+V.forward*.13f,
                t*.094f,V.forward*.117f,i%2==0?Hot:Ember,"983214");
            Lock(fire,n*.881f+V.forward*.13f,n*.541f+V.forward*.56f,
                t*.126f,V.forward*.31f,Hide,"5e2a1c");
        }
        var breach=fire.Make(chest,"Heartwood");
        breach.localPosition=new V(.05f,-1.058f,1.745f);
        return breach;
    }

    Transform Face()
    {
        var g=new Geo();
        V center=new V(0,.153f,0), size=new V(1.495f,1.257f,1.209f);
        g.Ball(center,size,Shadow,16,10);
        Ruff(g,center,size,.6f,.63f,21,1.39f);
        Ruff(g,center,size,.08f,.655f,20,.61f);
        Ruff(g,center,size,-.32f,.657f,18);
        for(int i=-1;i<=1;i+=2)
        {
            float s=i;
            // Small round ears, broad cheek tufts and a brow over each eye.
            V ear=new V(1.164f*s,1.08f,-.056f);
            g.Ball(ear,new V(.478f,.537f,.312f),Pitch,11,7,Q.Euler(0,0,-s*28));
            g.Ball(ear+new V(.02f*s,.015f,.074f),new V(.356f,.411f,.267f),"312332",10,7,Q.Euler(0,0,-s*28));
            g.Ball(ear+new V(.024f*s,.017f,.116f),new V(.271f,.317f,.251f),"180f21",10,7);
            for(int j=0;j<4;j++)
            {
                V a=new V(s*.86f,.65f-j*.281f,.68f);
                V tip=a+new V(s*(1.103f-.081f*j),-.41f-.161f*j,-.4f);
                Lock(g,a,tip,new V(.08f,.317f,.04f),new V(.253f*s,.039f,.32f),Hide,Pitch);
            }
            V eye=new V(.628f*s,.413f,1.121f);
            g.Ball(eye,new V(.446f,.29f,.22f),"060610",11,7,Q.Euler(0,18*s,24*s));
            g.Ball(eye+new V(.02f*s,-.013f,.196f),new V(.216f,.093f,.069f),Ember,10,6,Q.Euler(0,21*s,29*s));
            g.Ball(eye+new V(.015f*s,-.02f,.232f),new V(.133f,.055f,.063f),"!ffebbe",10,5,Q.Euler(0,21*s,29*s));
            // A narrow pupil behind a glassy pinpoint. Leave a broken line
            // of sap on the brow, running into one of the cheek fissures.
            g.Ball(eye+new V(-.001f*s,-.013f,.290f),new V(.022f,.071f,.016f),"341426",7,4,Q.Euler(0,0,s*7));
            g.Ball(eye+new V(-.028f*s,.006f,.303f),V.one*.016f,"!fff5d8",7,4);
            var ridge=new V(1.09f*s,.378f,.99f);
            var chip=new V(1.013f*s,.06f,1.18f);
            if(i<0){
                Scar(g,ridge,chip,new V(.846f*s,-.281f,1.21f),.034f);
                Scar(g,chip,new V(1.08f*s,-.127f,1.105f),new V(1.132f*s,-.41f,.815f),.021f);
            }
            Lock(g,new V(.275f*s,.466f,1.327f),new V(1.539f*s,1.041f,.591f),
                new V(.024f*s,.146f,.03f),new V(.144f*s,.101f,.14f),Mane,Pitch);
            g.Ball(new V(.439f*s,-.041f,1.38f),new V(.455f,.346f,.561f),Hide,10,7,Q.Euler(0,-18*s,-14*s));
        }
        g.Ball(new V(0,.044f,1.207f),new V(.627f,.421f,.738f),Shadow,12,8);
        g.Ball(new V(0,.137f,1.824f),new V(.457f,.247f,.291f),"070811",11,7);
        for(int i=-1;i<=1;i+=2)
            g.Ball(new V(.19f*i,.155f,2.067f),new V(.106f,.074f,.043f),"281e2b",7,4,Q.Euler(0,22*i,-27*i));

        // Worn planes on the bridge, with short dark guard hairs.
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++){
                V a=new V(s*(.29f+j*.14f),.088f-j*.058f,1.824f);
                Lock(g,a,a+new V(s*(.24f+.07f*j),-.151f,-.161f),new V(0,.046f,.031f),
                    new V(s*.04f,.039f,.056f),"443239","231b29");
            }
            g.Tri(new V(.048f*s,.236f,2.095f),new V(.167f*s,.338f,2.003f),
                new V(.343f*s,.243f,1.977f),"423748");
        }
        // A short central bite with two broken, much longer canines. Dark gum
        // strips replace the row of uniformly glowing teeth on the old mask.
        g.Ball(new V(0,-.637f,1.144f),new V(.788f,.902f,.528f),"060610",13,9);
        g.Ball(new V(0,-.282f,1.622f),new V(.689f,.123f,.319f),"572332",11,6);
        g.Ball(new V(0,-.741f,1.561f),new V(.485f,.542f,.17f),"2c1120",12,8);
        g.Ball(new V(0,-.705f,1.685f),new V(.376f,.411f,.084f),"0a0817",11,8);
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<4;j++){
                float h=.24f+.083f*j;
                g.Rod(new V(h*i,-.37f,1.796f),new V((h+.12f)*i,-.656f-.07f*j,1.639f),
                    .024f,.007f,j%2==0?"551f2f":"42182b",6);
            }
        }
        // The nose breaks into two heavy lobes. Fur around the mouth
        // covers the hinge in profile and curves the line of the snarl.
        for(int s=-1;s<=1;s+=2){
            g.Ball(new V(.788f*s,-.297f,1.121f),new V(.416f,.547f,.424f),Shadow,10,7,Q.Euler(0,14*s,-24*s));
            g.Ball(new V(.489f*s,-.152f,1.611f),new V(.387f,.317f,.373f),Hide,12,8,Q.Euler(0,17*s,-12*s));
            g.Ball(new V(.248f*s,-.213f,1.796f),new V(.32f,.174f,.212f),Pitch,12,7,Q.Euler(0,16*s,9*s));
            for(int j=0;j<4;j++){
                var h=new V((.55f+j*.094f)*s,-.165f-j*.098f,1.747f-j*.139f);
                Lock(g,h,h+new V(.236f*s,-.432f,-.257f),new V(.066f*s,.008f,.166f),new V(.212f*s,.008f,.084f),j==0?Hide:Pitch,Shadow);
            }
            var lip=new V(.048f*s,-.382f,1.957f);
            var ridge=new V(.43f*s,-.329f,1.882f);
            g.Rod(lip,ridge,.071f,.058f,"211723",7);
            g.Rod(ridge,new V(.62f*s,-.359f,1.718f),.061f,.09f,"271622",7);
        }
        var lower=new Geo();
        lower.Ball(new V(0,-.263f,.621f),new V(.759f,.352f,.828f),Pitch,12,7);
        lower.Ball(new V(0,-.049f,.718f),new V(.674f,.211f,.727f),"411828",11,6);
        lower.Ball(new V(0,.06f,.65f),new V(.417f,.12f,.644f),"671d2a",10,5);
        for(int i=-3;i<=3;i++)
        {
            float u=i*.142f,e=Mathf.Abs(i)/3f;
            V a=new V(u,-.335f+.033f*e,1.911f-.134f*e*e);
            V b=new V(u*.831f+.032f,.012f,1.19f-.17f*e*e);
            Tooth(g,a,a+new V(-u*.15f,R(-.254f,-.145f),-.064f),.078f);
            if(i!=-2)Tooth(lower,b,b+new V(-u*.13f,R(.19f,.258f),.028f),.069f);
        }
        for(int i=-1;i<=1;i+=2)
        {
            V root=new V(.596f*i,-.232f,1.671f);
            V bend=root+new V(.061f*i,-.326f,.053f);
            g.Rod(root,bend,.155f,.108f,"c59973",8);
            g.Ball(root+new V(0,.01f,-.054f),new V(.172f,.087f,.215f),"612030",9,5);
            g.Rod(root+new V(.03f*i,-.012f,.149f),bend+new V(0,-.007f,.091f),.012f,.005f,"f5d9a1",5);
            g.Tri(root+new V(-.107f*i,.007f,.115f),root+new V(-.058f*i,.007f,.151f),
                bend+new V(-.074f*i,.078f,.087f),"773831");
            float len=i==1?.25f:.435f;
            V spit=new V(.516f*i,-.324f,1.90f);
            g.Rod(spit,spit-V.up*len,.014f,.004f,"bca996",5);
            g.Ball(spit-V.up*len,new V(.011f,.023f,.011f),"cfb9a2",6,4);
            g.Rod(bend,bend+new V(-.136f*i,i==1?-.53f:-.381f,-.135f),.127f,.009f,Teeth,7);
            V fang=new V(.483f*i,-.014f,1.06f);
            Tooth(lower,fang,fang+new V(-.096f*i,.38f,-.068f),.119f);
            lower.Rod(new V(.055f*i,-.006f,1.423f),new V(.513f*i,.033f,1.267f),.087f,.105f,Pitch,7);
            lower.Ball(new V(.579f*i,-.069f,.763f),new V(.244f,.302f,.487f),Shadow,8,6,Q.Euler(4,-11*i,0));
            g.Rod(new V(.687f*i,-.296f,1.603f),new V(.73f*i,-1.19f,1.481f),.024f,0,"733946",5);
            lower.Rod(new V(.39f*i,.095f,.83f),new V(.23f*i,.14f,1.154f),.039f,.009f,"9b3b40",6);
        }
        g.Make(head,"Cold eyes");
        var jnt=lower.Make(head,"Snarl");
        jnt.localPosition=new V(0,-.881f,.676f);
        return jnt;
    }

    static void Tooth(Geo g,V a,V tip,float r)
    {
        V l=a-V.right*r,h=a+V.right*r,k=a+V.forward*.114f,p=a-V.forward*.261f;
        g.Tri(l,h,tip,Teeth);
        g.Tri(l,k,tip,Teeth);
        g.Tri(h,tip,k,Teeth);
        g.Tri(l,tip,p,Teeth);
        g.Tri(h,p,tip,Teeth);
        g.Quad(l,k,h,p,Teeth);
    }

    Transform UpperArm(float s)
    {
        var g=new Geo();
        V a=new V(0,-.28f,0),r=new V(1.081f,1.521f,1.185f);
        g.Ball(a,r,Hide,12,7);
        g.Rod(a,new V(.981f*s,-2.72f,.213f),1.03f,.674f,Shadow,9);
        Ruff(g,a,r,.67f,1.19f,15,1.11f);
        Ruff(g,a,r,.28f,1.22f,14,.63f);
        Ruff(g,a,r,-.15f,1.096f,15);
        Ruff(g,new V(.58f*s,-1.348f,.03f),r*.785f,-.276f,.856f,14);
        if(s<0) Scar(g,new V(s*.1f,.558f,1.08f),new V(.754f*s,-.29f,1.232f),
            new V(.876f*s,-1.33f,1.176f),.134f);
        var t=g.Make(chest,"Shoulder");
        t.localPosition=new V(2.237f*s,.385f,-.019f);
        return t;
    }

    Transform Claws(Transform parent,int i)
    {
        float s=i*2-1;
        var g=new Geo();
        V elbow=new V(0,-.33f,.027f),radius=new V(.853f,1.021f,.962f);
        V palm=new V(.21f*s,-1.97f,.618f);
        g.Ball(elbow,radius,Hide);
        g.Rod(elbow,palm,.802f,.634f,Shadow,9);
        Ruff(g,elbow,radius,.06f,.816f,15,cuff:true);
        Ruff(g,new V(.099f*s,-.877f,.24f),radius*.84f,-.237f,.796f,14,cuff:true);
        if(s>0) Scar(g,new V(-.41f,.36f,.776f),new V(.224f,-.37f,1.022f),
            new V(.42f,-1.26f,1.21f),.097f);
        var t=g.Make(parent,"Reach");
        t.localPosition=new V(.981f*s,-2.659f,.22f);
        wrists[i]=Joint(t,"Запястье",palm);
        g=new Geo();
        g.Ball(palm,new V(.838f,.832f,.733f),Pitch,10,7);
        for(int j=0;j<4;j++)
        {
            float q=j-1.5f;
            V knuckle=palm+new V(.358f*q,-.284f,.255f);
            V finger=knuckle+new V(.079f*q,-.374f+.077f*q*q,.248f);
            V curl=finger+new V(-.041f*q,-.303f,.211f);
            V tip=curl+new V(-.16f*s,-.377f+.073f*q*q,-.16f);
            g.Ball(knuckle,new V(.279f,.34f,.364f),Hide,7,4);
            g.Rod(knuckle,finger,.224f,.182f,Shadow,7);
            g.Rod(finger,curl,.167f,.099f,"61515a",6);
            g.Rod(curl,tip,.101f,0,"ac8a7a",6);
        }
        V thumb=palm+new V(-.63f*s,0,.137f);
        g.Rod(thumb,thumb+new V(-.4f*s,-.322f,.321f),.231f,.203f,Shadow,7);
        g.Rod(thumb+new V(-.4f*s,-.322f,.321f),thumb+new V(-.398f*s,-.92f,.677f),.174f,0,"ac8a7a",6);
        g.Make(wrists[i],"Передняя лапа").localPosition=-palm;
        return t;
    }

    readonly Transform[] redClaws=new Transform[2];
    Transform throat;
    public V Paw(int index)=>wrists[index].TransformPoint(0,-.2f,.092f);
    public V Throat=>head.TransformPoint(0,-.52f,1.82f);
    void WarningMarks(){
        var fire=new Geo();
        fire.Ball(new V(0,-.627f,1.597f),new V(.51f,.399f,.17f),"!c23612",10,7);
        fire.Ball(new V(0,-.643f,1.733f),new V(.28f,.22f,.093f),Ember,9,6);
        for(int j=0;j<7;j++){
            float a=j*.83f;
            V start=new V(Mathf.Cos(a)*.193f,Mathf.Sin(a)*.151f-.618f,1.791f);
            fire.Rod(start,start+new V(Mathf.Cos(a)*.123f,Mathf.Sin(a)*.1f,.028f),.024f,.014f,Hot,4);
        }
        throat=fire.Make(head,"Тление");
        for(int i=0;i<2;i++){
            int s=2*i-1;
            var at=new Geo();
            V palm=new V(.21f*s,-1.97f,.618f);
            for(int j=0;j<4;j++){
                float q=j-1.5f;
                V knuckle=palm+new V(.358f*q,-.284f,.255f);
                V finger=knuckle+new V(.079f*q,-.374f+.077f*q*q,.248f);
                V curl=finger+new V(-.041f*q,-.303f,.211f);
                V tip=curl+new V(-.16f*s,-.377f+.073f*q*q,-.16f);
                at.Rod(finger,curl,.181f,.112f,Ember,7);
                at.Rod(curl,tip,.11f,.014f,Hot,7);
                V baseLine=palm+new V(q*.243f,.115f,-.591f);
                V ridge=knuckle-V.forward*.292f;
                at.Rod(baseLine,ridge,.012f,.074f,Ember,5);
                at.Rod(ridge,finger-V.forward*.14f,.061f,.012f,Hot,5);
            }
            redClaws[i]=at.Make(wrists[i],"Когти Хозяина");
            redClaws[i].localPosition=-palm;
        }
    }
    void ShowMarks(Contract.Threat attack){
        bool howling=attack==Contract.Threat.Howl;
        if(throat.gameObject.activeSelf!=howling)throat.gameObject.SetActive(howling);
        bool primed=attack==Contract.Threat.Stamp;
        foreach(var claws in redClaws)if(claws.gameObject.activeSelf!=primed)claws.gameObject.SetActive(primed);
    }

    // Animate the two forelimbs together for a ground strike. The physical
    // impact and the frame with paws down share the host's clock.
    void Telegraph(Contract c){
        if(c==null||c.woods.move==Contract.Instinct.None||!c.hunting)ShowMarks(c?.threat??Contract.Threat.None);
        if(c==null||c.threat==Contract.Threat.None)return;
        float age=c.AttackDuration-c.brace;
        float back=c.brace>0?1:Mathf.SmoothStep(0,1,Mathf.Clamp01(c.impactTime/.69f));
        if(c.threat==Contract.Threat.Howl){
            float draw=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.74f))*back;
            float roar=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-1.67f)/.56f))*back;
            chest.localPosition+=new V(0,.27f*draw-.51f*roar,.22f*roar);
            chest.localRotation*=Q.Euler(-14*draw+26*roar,0,0);
            head.localRotation*=Q.Euler(-24*draw+12*roar,0,0);
            jaw.localRotation*=Q.Euler(28*draw+14*roar,0,0);
            for(int i=0;i<2;i++){
                float s=i*2-1;
                shoulders[i].localRotation*=Q.Euler(-20*draw,8*s*draw,s*draw*27);
                forearms[i].localRotation*=Q.Euler(-22*draw,0,14*draw*s);
            }
            return;
        }
        float lift=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.87f));
        float drop=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-1.29f)/.33f));
        float reach=back*lift*(1-drop),hit=back*drop;
        chest.localPosition+=new V(0,.21f*reach-1.09f*hit,hit*.67f-.17f*reach);
        chest.localRotation*=Q.Euler(-12*reach+25*hit,0,0);
        head.localRotation*=Q.Euler(14*reach-11*hit,0,0);
        jaw.localRotation*=Q.Euler(13*reach+17*hit,0,0);
        for(int i=0;i<2;i++){
            float s=i*2-1;
            shoulders[i].localRotation*=Q.Euler(-104*reach-19*hit,6*s*reach,s*(6*reach-13*hit));
            forearms[i].localRotation*=Q.Euler(-22*reach-14*hit,0,-12*s*hit);
            legs[i].localRotation*=Q.Euler(-14*hit,0,0);
        }
    }

    public void Pose(float time,float pace,bool exposed,bool strike,bool rushing=false,Contract hunt=null,bool startles=true,float frameDelta=-1)
    {
        if(falling){falling=false;anchored=false;ash.Clear();}
        float speed=Mathf.Clamp01(pace);
        float dt=frameDelta>=0?frameDelta:Time.deltaTime;
        bound=Mathf.MoveTowards(bound,rushing?1:0,dt*(rushing?3.5f:5.7f));
        dt=Mathf.Clamp(dt,0,.082f);
        Gait(dt);ReadTrail(dt,speed,hunt,strike,exposed);
        lunge=Mathf.MoveTowards(lunge,strike?1:0,dt*(strike?5.4f:2.22f));
        shock=Mathf.MoveTowards(shock,exposed?1:0,dt*4.5f);
        float walk=Mathf.Sin(stride)*speed;
        float breath=Mathf.Sin(time*1.89f);
        float tilt=Mathf.Sin(time*.94f);
        float recoil=shock*(1+.1f*Mathf.Sin(time*15));
        float shrug=.092f*breath+speed*.116f*Mathf.Cos(stride*2);
        float gallop=bound*speed,rock=Mathf.Cos(stride);
        float drop=bound*(2.23f-.34f*speed)+gallop*.21f*rock;
        chest.localPosition=new V(.14f*walk,5.84f+shrug-.44f*lunge+.117f*shock-drop,lunge*.554f+bound*.83f);
        chest.localRotation=Q.Euler(3+speed*5+12*lunge-13*shock+bound*27+5*gallop*rock,walk*8,-walk*3.5f);
        head.localPosition=new V(.064f*tilt,1.56f+.05f*breath,.13f*lunge+1.45f);
        head.localRotation=Q.Euler(13-5*speed+3*breath-4*recoil-26*bound,-walk*6+5*tilt+14*shock,
            5*tilt-23*shock+2*walk);
        jaw.localRotation=Q.Euler(5+3*breath+19*lunge+11*shock+bound*(17+3*rock),0,0);
        if(heart.gameObject.activeSelf!=exposed) heart.gameObject.SetActive(exposed);
        heart.localScale=V.one*(.92f+.107f*Mathf.Sin(time*11));
        for(int i=0;i<2;i++)
        {
            float s=i*2-1;
            shoulders[i].localPosition=new V(2.237f*s,.385f,-.019f);
            wrists[i].localRotation=Q.identity;
            float throwArm=lunge*(i==0?1:.49f);
            shoulders[i].localRotation=Q.Euler(-9-s*walk*23-89*throwArm+7*recoil,
                -s*(12*throwArm+5),s*(3+11*recoil-14*throwArm));
            forearms[i].localRotation=Q.Euler(-8-s*walk*12-18*throwArm,-6*s,5*s*recoil);
            // Forepaws plant a fraction of a stride apart. The elbow folds
            // under the lowered chest while the rear pair drive the leap.
            float reach=speed*Mathf.Sin(stride+.53f*s);
            float push=speed*Mathf.Sin(stride+2.35f+.47f*s);
            float lift=Mathf.Max(0,speed*Mathf.Cos(stride+.53f*s));
            shoulders[i].localRotation=Q.Slerp(shoulders[i].localRotation,
                Q.Euler(-22-17*reach,-5*s,-6*s),bound);
            forearms[i].localRotation=Q.Slerp(forearms[i].localRotation,
                Q.Euler(-43-9*lift+7*reach,-5*s,0),bound);
            legs[i].localPosition=new V(HipWidth*s,3.54f+.124f*Mathf.Max(0,s*walk)-.21f*bound,-.52f-.48f*bound);
            legs[i].localRotation=Q.Euler(Mathf.Lerp(s*walk*23,10+32*push,bound),s*9,0);
        }
        Stalk(hunt,time,speed,dt);
        FrontStride(hunt!=null&&hunt.BearVisible);
        Telegraph(hunt);
        SapPlates(hunt!=null&&hunt.ForestEnabled&&hunt.hunting?hunt.WrathLevel:0);
        if(hunt!=null&&hunt.hunting&&!exposed&&hunt.threat==Contract.Threat.None){
            var grove=hunt.woods;
            if(grove.move!=Contract.Instinct.None)StrikePose(grove.move,grove.tell,grove.after);
            else if(grove.brake>0)Struggle(time,grove.brake);
            else React(hunt,time,startles);
        }
        BraceFeet(hunt!=null&&hunt.BearVisible);
    }

    void React(Contract c,float time,bool startles){
        if(loaded>0&&c.snarl<=0)return;
        if(c.huntingMode==Contract.HuntingMode.Listening&&!c.rushing){
            float test=Mathf.Sin(time*4.4f);
            chest.localPosition+=new V(0,-.54f+.12f*test,.14f);
            chest.localRotation*=Q.Euler(12,0,0);
            head.localRotation*=Q.Euler(5+3*test,Mathf.Sin(time*1.9f)*22f,test*7);
            jaw.localRotation*=Q.Euler(5+5*test,0,0);
        }else if(c.huntingMode==Contract.HuntingMode.Circling){
            head.localRotation*=Q.Euler(10,Mathf.Sin(time*1.6f)*16,3);
            chest.localRotation*=Q.Euler(8,0,0);
        }else if(c.spotted&&!c.rushing){
            head.localRotation*=Q.Euler(7,0,0);
            jaw.localRotation*=Q.Euler(11+Mathf.Sin(time*6)*4,0,0);
        }
        if(!startles||c.snarl<=0)return;
        // Front paws plant, chest folds between them and the muzzle snaps
        // down to the height of the captured contact point. The simulation,
        // player's view transform and aim remain completely independent.
        float t=Contract.SnapDuration-c.snarl;
        float fall=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.149f));
        float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.326f,Contract.SnapDuration,t));
        float weight=fall*(1-pull);
        float bite=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.205f,.33f,t));
        float push=Mathf.Clamp(c.snarlReach-3.54f,-.41f,3.54f);
        float angle=Mathf.Sin(t*19);
        chest.localPosition=V.Lerp(chest.localPosition,new V(0,3.32f,push-2.27f),weight);
        chest.localRotation=Q.Slerp(chest.localRotation,Q.Euler(53,0,0),weight);
        head.localPosition=V.Lerp(head.localPosition,new V(0,1.08f,2.127f),weight);
        head.localRotation=Q.Slerp(head.localRotation,Q.Euler(-46+2*angle,angle*3,-8+angle*5),weight);
        jaw.localRotation=Q.Slerp(jaw.localRotation,Q.Euler(39-33*bite,0,0),weight);
        for(int i=0;i<2;i++){
            int side=2*i-1;
            shoulders[i].localRotation=Q.Slerp(shoulders[i].localRotation,Q.Euler(-49,-side*7,-side*18),weight);
            forearms[i].localRotation=Q.Slerp(forearms[i].localRotation,Q.Euler(-71,side*14,0),weight);
            legs[i].localRotation*=Q.Euler(29*weight,0,0);
        }
    }
}
