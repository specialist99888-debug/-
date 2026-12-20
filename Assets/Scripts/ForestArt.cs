using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class ResinField
{
    readonly string[] rock={"655b59","665e5e","524b4f","736764","49474a"};
    readonly string[] leaf={"727531","555d31","a39c42","91903b","6a702d","878344"};
    readonly string[] conifer={"314739","243e37","385341","3c5235","293b31","4b5c3a"};
    readonly string[] bark={"553630","644031","432f2c","4b302b","75503b","322729"};
    readonly string[] ground={"66613c","6e683e","59583b","555435","67653a","8c784a"};
    readonly string[] earth={"9b7758","987659","826149","977154","775a4a","81624c"};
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
        // Mud, chips and reflecting pools in the wheel ruts.
        for(int i=0;i<128;i++){
            var z=R(-11,31);
            var p=new V(z>12?0+R(-1.6f,1.6f):R(-9,9),.012f,z);
            var s=R(.1f,1.21f); bool puddle=R()<.25f;
            g.Ball(p,new V(s,.005f,s*.46f),puddle?"5e6568":Pick(bark),7,2);
            if(puddle)for(int j=0;j<4;j++){
                var a=p+new V(R(-.45f,.45f)*s,.007f,R(-.23f,.23f)*s);
                g.Tri(a,a+V.right*s*R(.12f,.58f),a+V.forward*.042f,j%2==0?"b6aa95":"829196");
            }
        }
        g.Make(scene,"Глина, колеи и лужи");
    }
    void Pine(Geo g,V p,float h,bool near)
    {
        float w=near?.38f+h*.008f:.39f;
        V tilt=Dir(R(0,6.28f))*R(.12f,1.6f);
        V At(float v)=>p+up*h*v+tilt*v*v;
        g.Rod(p,At(.89f),w,.08f,Pick(bark),near?9:5);
        if(near){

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
    Geo Resource(int kind)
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
