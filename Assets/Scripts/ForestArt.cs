using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class ResinField
{
    readonly string[] rock={"655b59","665e5e","524b4f","736764","49474a"};
    readonly string[] leaf={"727531","555d31","a39c42","91903b","6a702d","878344"};
    readonly string[] conifer={"314739","243e37","385341","3c5235","293b31","4b5c3a"};
    readonly string[] bark={"553630","644031","432f2c","4b302b","75503b","322729"};
    static V Dir(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
    readonly V up=V.up;
    System.Random rng=new(173);
    float R(float a=0,float b=1)=>a+(float)rng.NextDouble()*(b-a);
    string Pick(string[] s)=>s[rng.Next(s.Length)];
    void Yard(){
        Geo g=new();
        for(int i=0;i<520;i++){
            var p=new V(R(-15,15),.012f,R(-12,16));
            if(i<440)p=new V(R(-13,13),0,R(-12,32));
            if(District.Road(p)<0||District.Clearing(p)){
                float s=R(.034f,.19f);
                if(R()<.32f)g.Bar(p,p+Dir(R(0,6.28f))*s*4,.04f,.033f,Pick(bark));
                else g.Ball(p,new V(s,s*.32f,s*.8f),Pick(rock),5,3);
            }
        }
        g.Make(scene,"Глина, колеи и лужи");
    }
    const int Variants=6;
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
            var b=stones[i]=new Geo();
            b.Ball(V.zero,new V(1,1.07f,.91f),rock[i%rock.Length],7,4,Quaternion.Euler(7*i,0,9));
            if(i%3!=0)b.Ball(up*.67f,new V(.73f,.43f,.63f),i%2==0?"465035":"616636",6,3,Quaternion.Euler(-14,0,15));
            b.Ball(new V(.64f,.14f,-.41f),new V(.51f,.54f,.56f),rock[(i+2)%rock.Length],5,3);
        }
        SeedUnderstory();
        rng=new System.Random(173);
    }

    void BuildTree(Geo g,int kind,bool close)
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
            g.Rod(V.zero,bend,radius,radius*.78f,coat,8);
            g.Rod(bend,crown,radius*.81f,radius*.42f,coat,7);
            g.Rod(crown,tip,radius*.43f,dead?.115f:.04f,coat,6);
        }else g.Rod(V.zero,tip,radius,.045f,coat,5);
        var accents=new System.Random(rng.Next());
        float A(float min,float max)=>min+(float)accents.NextDouble()*(max-min);
        if(close){
            for(int j=0;j<7;j++){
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
                if(close){
                    g.Ball(c,span,shade,6,3,Quaternion.Euler(A(-21,21),angle*57,12));
                    // Uneven hanging sprays break the crown's outline.
                    for(int k=0;k<6;k++){
                        V dir=Dir(k*1.047f),tangent=Dir(k*1.047f+1.57f);
                        V root=c+V.Scale(dir,span)*.62f;
                        V low=root+dir*A(.19f,.71f)-up*A(.75f,1.93f);
                        g.Tri(root-tangent*.58f,low,root+tangent*.59f,shade);
                        g.Tri(root+up*.27f,low+tangent*.26f,root+dir*.82f,alder[k]);
                    }
                } else g.Ball(c,span,shade,5,2);
            }
            return;
        }
        int tiers=spire?8:6;
        float start=spire?R(.28f,.41f):R(.39f,.53f);
        float spread=spire?R(.097f,.147f):R(.124f,.18f);
        for(int j=0;j<tiers;j++){
            float v=j/(float)tiers;
            float m=Mathf.Lerp(start,.96f,v),r=h*spread*(1-v*.77f)*R(.91f,1.07f);
            V origin=At(m),peak=At(Mathf.Min(1.04f,m+.17f));
            float phase=R(0,6.28f);
            string shade=Pick(spire?firBough:conifer);
            int fans=close?10:7;
            for(int k=0;k<fans;k++){
                float angle=phase+k*6.283185f/fans;
                V d=Dir(angle),side=Dir(angle+1.57f);
                float width=(close?.17f:.55f)*r;
                V heart=origin+d*r*.51f;
                V outer=origin+d*r*A(.79f,1.24f)-up*r*A(.21f,.54f);
                if(!close){
                    g.Tri(peak,outer-side*width,outer+side*width,shade);
                    continue;
                }
                string tint=k%3==0?(spire?firBough:conifer)[j%Variants]:shade;
                g.Tri(peak,heart-side*width,heart+side*width,tint);
                g.Tri(heart-side*width,outer,heart+side*width,tint);
                g.Tri(peak,outer,heart-side*width,shade);
                g.Tri(peak,outer,heart+side*width,shade);
                g.Tri(origin-up*.42f,heart-side*width,heart+side*width,"192e2a");
                for(int sign=-1;sign<=1;sign+=2){
                    V startLeaf=heart+side*width*.41f*sign;
                    V endLeaf=outer-d*.19f*r+side*width*1.41f*sign-up*r*A(0,.22f);
                    g.Tri(startLeaf+up*.1f*r,endLeaf,V.Lerp(heart,outer,.83f),tint);
                }
            }
        }
    }
    Geo Resource(int kind)
    {
        var g=new Geo();
        if(kind<=1){
            // Reflective tape and cuts follow the trunk all the way around.
            g.Rod(up*.96f,up*1.16f,.61f,.60f,kind==0?"!e68b24":"!19c9aa",10);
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
        } else if(kind==4){
            for(int j=0;j<8;j++){
                V a=Dir(j*2.39f)*R(.13f,.61f);
                V b=a+up*R(.25f,.89f);
                g.Rod(a,b,.055f,.036f,"50704d",6);
                g.Ball(b,new V(.134f,.133f,.115f),"acba38",7,4);
                g.Rod(b,b+up*.20f,.119f,.045f,"!aaff44",6);
                for(int n=0;n<3;n++)g.Tri(a, a+up*.24f+Dir(j+n)*.23f,b,"5d8436");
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
        return g;
    }
}
