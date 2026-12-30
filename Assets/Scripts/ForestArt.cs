using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class ResinField
{
    readonly string[] rock={"655b59","665e5e","524b4f","736764","49474a"};
    readonly string[] leaf={"727531","555d31","a39c42","91903b","6a702d","878344"};
    readonly string[] conifer={"314739","243e37","385341","3c5235","293b31","4b5c3a"};
    readonly string[] bark={"553630","644031","432f2c","4b302b","75503b","322729"};
    static V Dir(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
    static readonly V up=V.up;
    System.Random rng=new(173);
    float R(float a=0,float b=1)=>a+(float)rng.NextDouble()*(b-a);
    string Pick(string[] s)=>s[rng.Next(s.Length)];
    static void Twig(Geo g,V a,V b,string wood){
        V d=b-a;d.y=0;
        V bend=V.Cross(d,up)*.073f;
        V c=District.Ground(a+d*.57f+bend)+up*.006f;
        g.Rod(a+up*.011f,c,.017f,.012f,wood,5);
        g.Rod(c,b+up*.003f,.012f,.004f,wood,5);
        if(d.sqrMagnitude>.064f)
            g.Rod(c,District.Ground(c+d*.26f+bend*3.1f)+up*.002f,.008f,.002f,wood,4);
    }
    void Yard(){
        Geo g=new();
        for(int i=0;i<520;i++){
            var p=new V(R(-15,15),.012f,R(-12,16));
            if(i<440)p=new V(R(-13,13),0,R(-12,32));
            if(District.Road(p)<0||District.Clearing(p)){
                p=District.Ground(p);
                if(Mathf.Abs(p.x)<.97f&&Mathf.Abs(Mathf.Abs(p.z)-6.75f)<.9f)p.x+=2.05f;
                float s=R(.034f,.19f);
                if(R()<.32f)Twig(g,p,District.Ground(p+Dir(R(0,6.28f))*s*4),Pick(bark));
                else g.Ball(p,new V(s,s*.32f,s*.8f),Pick(rock),5,3);
            }
        }
        g.Make(scene,"Глина, колеи и лужи");
    }
    const int Variants=9;
    readonly Geo[,,] trees=new Geo[2,4,Variants]; // near/far, species, variant
    readonly Geo[] stones=new Geo[Variants];
    readonly string[] alder={"a08036","9f5726","896430","b39743","976932","c69032"};
    readonly string[] firBough={"253c39","1d3937","425945","3a5549","293b31","4b6251"};
    static int Species(Stand region,float t)
    {
        switch(region){
            case Stand.Birch:return t<.69f?1:t>.94f?2:0;
            case Stand.Ridge:return t<.31f?2:t<.78f?3:0;
            case Stand.Thicket:return t<.38f?1:t>.91f?2:3;
            case Stand.Scorched:return t<.72f?2:t>.92f?1:0;
            case Stand.Quarantine:return t<.52f?2:3;
            case Stand.Fen:return 2;
            default:return t<.25f?1:t>.92f?2:t>.63f?3:0;
        }
    }

    void PrepareNursery()
    {
        for(int i=0;i<Variants;i++){
            // A distant tree uses the same trunk lean, height and canopy placements as its close twin.
            for(int lod=0;lod<2;lod++)for(int kind=0;kind<4;kind++){
                rng=new System.Random(1798+i*3104+kind*39);
                var g=trees[lod,kind,i]=new Geo();
                BuildTree(g,kind,lod==0);
            }
            rng=new System.Random(1798+i*3104);
            BuildTree(crowns[i]=new Geo(),0,true,i);
            var b=stones[i]=new Geo();
            b.Ball(V.zero,new V(1,1.07f,.91f),rock[i%rock.Length],7,4,Quaternion.Euler(7*i,0,9));
            if(i%3!=0)b.Ball(up*.67f,new V(.73f,.43f,.63f),i%2==0?"465035":"616636",6,3,Quaternion.Euler(-14,0,15));
            b.Ball(new V(.64f,.14f,-.41f),new V(.51f,.54f,.56f),rock[(i+2)%rock.Length],5,3);
        }
        SeedUnderstory();
        PrepareCanopy();PrepareLeaves();PrepareLitter();
        rng=new System.Random(173);
    }

    void BuildTree(Geo g,int kind,bool close,int cut=-1)
    {
        bool white=kind==1,dead=kind==2,spire=kind==3;
        float h=white?R(12,16):dead?R(7,14):spire?R(17,21):R(15,19);
        var tilt=Dir(R(0,6.28f))*R(.28f,dead?2.45f:1.55f);
        var kink=Dir(R(0,6.28f))*(dead?.82f:.26f);
        var coat=white?"b6a48b":dead?"352930":Pick(bark);
        V At(float v)=>up*h*v+tilt*v*v+kink*(Mathf.Max(0,v-.55f)*2);
        // Keep the first metre upright around the resin and fell markers.
        float radius=white?.404f:dead?.46f:.534f;
        V bend=At(.34f),crown=At(.74f),tip=At(1);
        if(close){
            if(cut<0)g.Rod(V.zero,bend,radius,radius*.78f,coat,8);
            else{
                TimberRoot(cut,coat);
                V heel=up*(BreakHeight+.145f);
                g.Rod(heel,bend,.515f,radius*.78f,coat,8);
                g.Rod(heel-up*.011f,heel,.451f,.455f,"bc7943",8);
                g.Rod(heel-up*.013f,heel-up*.009f,.336f,.336f,"da9e59",8);
                g.Rod(heel-up*.016f,heel-up*.012f,.092f,.093f,"8f5531",7);
            }
            g.Rod(bend,crown,radius*.81f,radius*.42f,coat,7);
            g.Rod(crown,tip,radius*.43f,dead?.115f:.04f,coat,6);
        }else{
            // Same bend and diameter as the close trunk for the entire sun pass.
            // A straight cone left the foot of the cast shadow beside the tree.
            g.Rod(V.zero,bend,radius,radius*.78f,coat,6);
            g.Rod(bend,crown,radius*.78f,radius*.43f,coat,5);
            g.Rod(crown,tip,radius*.43f,dead?.115f:.04f,coat,4);
        }
        var accents=new System.Random(rng.Next());
        float A(float min,float max)=>min+(float)accents.NextDouble()*(max-min);
        if(close){
            if(cut<0)for(int j=0;j<7;j++){
                float angle=j*.898f;
                V d=Dir(angle),side=Dir(angle+1.57f);
                V root=d*A(.99f,1.6f)-up*.14f,a=d*radius*.7f+up*.08f;
                V end=d*radius*.94f+up*A(.95f,1.66f);
                string color=white?"67534c":coat;
                g.Tri(root,a+side*.26f,end,color);
                g.Tri(root,end,a-side*.26f,color);
                g.Tri(root,a-side*.26f,a+side*.26f,"443432");
            }
            if(white){
                // Tapered horizontal scars in the pale bark.
                for(int j=0;j<30;j++){
                    float y=A(.13f,.64f),angle=j*2.39f;
                    V mid=At(y)+Dir(angle)*(.431f-.311f*y);
                    V side=Dir(angle+1.57f);
                    g.Tri(mid-side*.19f,mid+up*A(.025f,.105f),mid+side*.154f,"453239");
                }
            } else if(!dead){
                for(int j=0;j<4;j++){
                    V basePoint=At(.17f+j*.047f);
                    V d=Dir(j*2.39f);
                    V end=basePoint+d*A(.69f,1.49f)+up*A(-.53f,.31f);
                    g.Rod(basePoint,end,.098f,.026f,coat,4);
                    g.Rod(V.Lerp(basePoint,end,.58f),end+up*.25f,.043f,0,"463431",3);
                }
            }
        }
        if(dead||white){
            int count=dead?8:9;
            for(int j=0;j<count;j++){
                float angle=j*2.39f;
                V d=Dir(angle),side=Dir(angle+1.57f);
                V a=At((dead?.26f:.31f)+.073f*j);
                V b=a+d*R(.7f,1.41f)+up*R(-.26f,1.5f);
                V c=b+d*R(.6f,1.21f)+up*R(.35f,1.68f)+side*R(-.6f,.68f);
                if(close){
                    g.Rod(a,b,.161f,.096f,coat,4);
                    g.Rod(b,c,.101f,.028f,coat,4);
                    g.Rod(b,c-d*.69f+side*.58f,.061f,0,coat,3);
                }else g.Tri(a-up*.18f,c,a+up*.18f,coat);
                if(dead){
                    if(close&&j%3==0){
                        for(int k=0;k<4;k++){
                            V v=V.Lerp(b,c,k*.16f);
                            g.Tri(v,v+d*.086f+up*.08f,v-up*A(.4f,1.54f),"47482d");
                        }
                    }
                    continue;
                }
                string shade=Pick(alder);
                V span=new(R(1.38f,2),R(1.05f,2.1f),R(1.42f,2.02f));
                // Crossed clusters use the same irregular leaf edge in colour,
                // depth and shadow. Drooping branchlets expose gaps in the canopy.
                int sprays=close?10:4;
                for(int l=0;l<sprays;l++){
                    V branch=Dir(l*2.39f+angle),tangent=Dir(l*2.39f+1.57f+angle);
                    float drop=(l%3==0?.79f:l%3==1?-.82f:-.23f);
                    V low=c+V.Scale(branch,span)*.08f-up*drop*.42f;
                    V outer=c+V.Scale(branch,span)*A(.89f,1.43f)+up*span.y*(drop+A(-.33f,.28f));
                    V reach=(tangent+up*A(-.53f,.53f)).normalized*span.x*(close?.67f:1.04f);
                    if(close&&l%3==0)g.Tri(c,outer,c-up*.068f,coat);
                    g.Frond(low,outer,reach,l%3==0?shade:alder[(l+j)%alder.Length],true);
                    if(l<3)g.Frond(b,outer,up*span.y*.74f,shade,true);
                }
            }
            return;
        }
        // Whorls alternate in azimuth, inclination and span. The coarse LOD
        // keeps the dominant branches instead of replacing the tree with a cone.
        int tiers=spire?11:9;
        float start=spire?R(.176f,.32f):R(.233f,.49f);
        float spread=spire?R(.105f,.173f):R(.143f,.233f);
        for(int j=0;j<tiers;j++){
            float v=j/(float)tiers;
            float m=Mathf.Lerp(start,.988f,v);
            float r=h*spread*Mathf.Pow(1-v,.74f)*(j==0?.78f:1)*R(.83f,1.14f);
            float phase=R(0,6.28f);
            int fans=5+j%3;
            for(int k=0;k<fans;k++){
                float angle=phase+k*6.283185f/fans+R(-.19f,.19f);
                V d=Dir(angle),side=Dir(angle+1.57f);
                float y=m+R(-.028f,.028f);
                V startAt=At(y);
                float length=r*R(.74f,1.23f);
                float droop=R(.13f,.61f)-.36f*v;
                V elbow=startAt+d*.48f*length+up*(.04f-droop*.33f)*length;
                V end=startAt+(d-up*droop+side*R(-.19f,.19f))*length;
                string shade=Pick(spire?firBough:conifer);
                if(k%2==0&&j==0&&phase<2)continue;
                if(!close&&k%3==2)continue;
                if(close&&j<5) {
                    V twig=side*.039f;
                    g.Tri(startAt+up*.08f,end,startAt-up*.075f,coat);
                    g.Tri(startAt+twig,end,startAt-twig,coat);
                    if(k%2==0&&j<3)g.Tri(elbow,elbow+up*.064f,end+up*.21f+side*.44f,coat);
                }
                V bristle=(side+up*(k%2==0?.46f:-.57f))*length*.405f;
                g.Frond(startAt,end+up*.08f,bristle,shade);
                g.Frond(startAt,end-up*.16f*length,(up+side*.21f)*length*.285f,"233c37");
                if(close){
                    for(int t=-1;t<=1;t+=2) {
                        V basePoint=V.Lerp(startAt,elbow,.76f);
                        V flank=V.Lerp(elbow,end,.66f)+(side*t*.29f-up*(j%3==0?.36f:.23f))*length;
                        g.Frond(basePoint,flank,(side*.19f+up*(t*.08f))*length,PickColor(j,k,t));
                    }
                }
            }
        }
        for(int j=0;j<4;j++)g.Frond(At(.81f),At(1.014f)+Dir(j*1.57f)*.104f,Dir(j*.786f)*.64f,"384f43");
        string PickColor(int i,int j,int sign)=>(spire?firBough:conifer)[(i+j+sign+6)%6];
    }
    static void SporeLog(Geo g){
        V x=Dir(.24f),z=Dir(.24f+Mathf.PI*.5f);
        V a=-x*.61f+up*.114f,b=x*.574f+up*.158f;
        g.Rod(a,b,.184f,.149f,"45312c",9);
        g.Rod(a-x*.012f,a,.135f,.14f,"97664b",9);
        g.Rod(b,b+x*.014f,.113f,.102f,"a58251",8);
        for(int i=0;i<11;i++){
            float t=(i+1)*.52f;
            V d=up*Mathf.Cos(t)+z*Mathf.Sin(t);
            g.Rod(a+d*.17f+x*(.122f*Mathf.Sin(i)),b+d*.14f-x*(.09f+.049f*Mathf.Sin(i*7)),.032f,.018f,i%2==0?"68432e":"342928",5);
        }
        for(int i=0;i<16;i++){
            V d=Dir(i*2.39f);
            V root=new V(d.x*.41f,.033f,d.z*.183f);
            float k=.86f+.29f*Mathf.Cos(39*i);
            g.Ball(root,new V(.25f,.111f,.15f)*k,i%3==0?"48542c":"293b27",6,4);
            V e=Dir(i*2.39f+1.57f);
            V tip=root+d*.235f*k+up*(.15f+.082f*Mathf.Sin(i*27));
            V m=(root+tip)*.5f+up*.04f;
            g.Tri(root,m-e*.063f,tip,"637536");
            g.Tri(root,tip,m+e*.058f,"8b9345");
        }
        void Cap(float at,float side,float height,float size,int seed){
            V foot=x*at+z*side+up*(Mathf.Abs(side)>.125f?.072f:.197f);
            V lean=Dir(seed*3.4f)*.10f+z*side*.4f;
            V neck=foot+up*height+lean;
            V bend=foot+up*height*.42f+lean*.73f;
            g.Rod(foot,bend,.056f*size,.036f*size,"8b7752",7);
            g.Rod(bend,neck,.036f*size,.027f*size,"ddbd82",7);
            g.Rod(neck-up*.082f*size,neck-up*.066f*size,.064f*size,.035f*size,"9d995e",7);
            V axis=(up+lean*1.72f).normalized;
            Quaternion tilt=Quaternion.FromToRotation(up,axis);
            V U=axis*size;
            V Ring(int i,float r,float y){
                float angle=i*2*Mathf.PI/10;
                return neck+tilt*Dir(angle)*(r*size*(1+.06f*Mathf.Sin(3*angle+seed)))+U*y;
            }
            for(int j=0;j<10;j++){
                V lip=Ring(j,.184f,0),next=Ring(j+1,.184f,0);
                V ridge=Ring(j,.132f,.091f),other=Ring(j+1,.132f,.091f);
                g.Tri(neck+U*.021f,lip,next,j%2==0?"!99d77a":"!6eac66");
                g.Quad(next,lip,lip+U*.021f,next+U*.021f,"!c5ed83");
                g.Quad(next+U*.021f,lip+U*.021f,ridge,other,(j+seed)%3==0?"668547":"78984f");
                g.Tri(neck+U*.132f,other,ridge,j%3==0?"a6c76a":"92ad52");
                if((j+seed)%3==0){
                    V dot=V.Lerp(ridge,neck+U*.132f,.17f);
                    g.Ball(dot,new V(.022f,.011f,.023f)*size,"!e4f59a",5,3,tilt);
                }
            }
        }
        Cap(-.385f,.02f,.27f,.83f,1);
        Cap(.015f,.02f,.49f,1.14f,2);
        Cap(.385f,-.044f,.30f,.93f,3);
        Cap(-.133f,-.19f,.204f,.71f,4);
        Cap(.141f,.18f,.183f,.67f,5);
    }
    Geo Resource(int kind)
    {
        var g=new Geo();
        if(kind==0){
            // Four painted blazes follow the octagonal bark instead of floating
            // on a bar across a curved surface.
            for(int j=0;j<4;j++){
                V n=Dir(j*1.570796f),t=Dir(j*1.570796f+1.570796f);
                V Paint(float a,float b,float lift=0)=>n*(.522f-.4142f*Mathf.Abs(a)-.018f*b+lift)+t*a+up*(1.17f+b);
                for(int sign=-1;sign<=1;sign+=2){
                    for(int i=-1;i<=0;i++){
                        float a=i*.142f,b=a+.142f;
                        g.Quad(Paint(a,sign*a-.049f),Paint(a,sign*a+.038f),Paint(b,sign*b+.038f),Paint(b,sign*b-.049f),"aa4a20");
                        g.Quad(Paint(a,sign*a-.028f,.004f),Paint(a,sign*a+.032f,.004f),Paint(b,sign*b+.033f,.004f),Paint(b,sign*b-.021f,.004f),"ffc254");
                    }
                    g.Tri(Paint(sign*.088f,-.076f,.007f),Paint(sign*.135f,-.146f,.007f),Paint(sign*.154f,-.181f,.007f),"f18a31");
                }
            }
        }else if(kind==1){
            // Torn cambium with a recessed, faceted turquoise seam.
            // Each pocket has an individual silhouette and a branched fissure.
            for(int j=0;j<4;j++){
                float angle=-1.5708f+j*1.5708f;
                V n=Dir(angle),side=Dir(angle+1.5708f);
                V Centre(float v)=>SapSeam(j,v);
                V last=Centre(0);
                for(int a=1;a<=9;a++){
                    float t=a/9f;
                    float jitter=R(-.047f,.047f);
                    V mid=Centre(t)+side*(a==3?0:jitter);
                    float radius=R(.123f,.208f)*Mathf.Sin(t*3.14159f);
                    V left=mid-side*radius,right=mid+side*radius;
                    V back=last-n*.132f;
                    g.Quad(last-side*.125f,left,right,last+side*.123f,"191e26");
                    for(int sign=-1;sign<=1;sign+=2){
                        V edge=mid+side*(sign*radius),crest=edge+n*R(.025f,.069f);
                        V splinter=edge+side*(sign*R(.048f,.15f))+up*R(.12f,.33f)-n*.123f;
                        g.Tri(back+side*(sign*.28f),splinter,crest,"47302b");
                        g.Tri(crest,last+side*(sign*.12f),back+side*(sign*.28f),"825038");
                        g.Tri(edge,crest,splinter,"b47947");
                        if((j+sign+a)%4==0){
                            V v=mid+side*(sign*.246f)+up*.174f-n*.037f;
                            g.Tri(last,mid+n*.019f,v,"0c695e");
                            g.Tri(mid+n*.023f,last+n*.028f+side*(sign*.024f),v+up*.07f,"!299b8d");
                        }
                    }
                    float w=.027f+.078f*Mathf.Sin(t*3.14159f);
                    V a1=last+n*.032f,b=mid+n*.038f;
                    g.Quad(a1-side*w*.73f,b-side*w,b+side*w,a1+side*w*.73f,"115147");
                    g.Quad(a1-side*w*.36f,b+side*w*.06f,b+side*w*.54f+n*.015f,a1+n*.023f,"!22a78c");
                    g.Tri(a1+side*w*.36f+n*.028f,b+n*.022f,b+side*w*.33f+n*.027f,"!68eac7");
                    if(a==3||a==6||a==4&&j==0){
                        var bead=mid+n*.052f;
                        g.Ball(bead,new V(.091f,.138f,.091f),"137969",6,4);
                        g.Ball(bead+n*.042f,new V(.061f,.09f,.061f),"!39c2a1",5,3);
                        g.Ball(bead+n*.096f+up*.043f,V.one*.019f,"!bff7d9",4,3);
                    }
                    last=mid;
                }
            }
        }else if(kind==3){
            Outposts.Mineral(g,V.zero,1);
        }else if(kind==4){
            // A colony grows out of a waterlogged branch, even on flooded
            // floorboards. Keep the stalks in the sampler's reach envelope.
            SporeLog(g);
        }else{
            // A seized drive assembly. Bolts match the wrench in the kit.
            g.Box(up*.11f,new V(1.13f,.238f,.71f),"392f35");
            g.Box(up*.26f,new V(1.09f,.07f,.73f),"925032");
            for(int k=-1;k<=1;k+=2){
                V off=V.right*.422f*k;
                g.Box(off+up*.36f,new V(.12f,.54f,.64f),"854124");
                for(int j=-1;j<=1;j+=2){
                    V face=off+up*.45f+V.forward*(j*.33f);
                    g.Rod(face,face+V.forward*(j*.058f),.078f,.074f,"ffd772",6);
                }
            }
            g.Rod(up*.54f-V.right*.36f,up*.54f+V.right*.35f,.295f,.282f,"ca6e2d",8);
            for(int i=-3;i<=3;i++){
                V ax=up*.54f+V.right*i*.086f;
                g.Rod(ax,ax+V.right*.039f,.32f,.32f,i%2==0?"524951":"766862",9);
            }
            g.Box(up*.854f,new V(.47f,.09f,.24f),"383238");
            g.Box(up*.89f,new V(.366f,.042f,.26f),"!f4b24f");
            g.Rod(up*.54f-V.right*.55f,up*.54f-V.right*.77f,.11f,.099f,"a39a91",7);
        }
        return g;
    }
}
