using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// The beacon sits on the case. Its lamp switches off once the seal is broken.
public static class LostArt
{
    const string Coal="201e2a",Rubber="342f3b",Iron="57515b",Edge="9b9693",
        Rust="8c4732",Gold="efa92d",Orange="bd5627",Bone="eadab4",Pine="3e514d",
        Clot="471729",Blood="702031",Amber="!ffb32a",Hot="!ffea8b";
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    static V P(float x,float y,float z)=>new(x,y,z);
    static Q Turn(float degrees)=>Q.AngleAxis(degrees,Y);
    static void Block(Transform parent,V center,V size)
    {
        var box=parent.gameObject.AddComponent<BoxCollider>();
        box.center=center;box.size=size;
    }

    public static ChestArt Build(Transform parent,int id)
    {
        var g=new Geo();
        var lid=new Geo();
        Case(g,lid);
        Block(parent,P(0,.35f,0),P(1.59f,.7f,.91f));
        switch(id%3){
            case 0:
                Tent(g);
                Block(parent,P(-.34f,.65f,2.2f),P(1.6f,1.3f,1.93f));
                break;
            case 1:
                Relay(g);
                Block(parent,P(-2.01f,1.22f,1.03f),P(.55f,2.44f,.56f));
                break;
            default:
                Triage(g);
                Block(parent,P(.04f,.31f,1.84f),P(2.07f,.62f,.78f));
                break;
        }
        g.Make(parent,"Следы пропавшей смены");
        return new ChestArt(parent,lid,P(0,.682f,.433f),P(0,.286f,0),1.054f,7);
    }

    static void Case(Geo g,Geo lid)
    {
        // The black foam tray and the empty recesses remain after the supplies are taken.
        g.Box(Y*.115f,P(1.56f,.2f,.85f),Coal);
        g.Box(Y*.235f,P(1.47f,.09f,.78f),Rubber);
        for(int i=0;i<5;i++)g.Box(P(.26f*i-.52f,.28f,.02f),P(.187f,.01f,.45f),Coal);
        for(int s=-1;s<=1;s+=2){
            g.Box(P(.735f*s,.38f,0),P(.084f,.55f,.81f),Pine);
            g.Box(P(0,.38f,.4f*s),P(1.54f,.55f,.078f),"a34f26");
            g.Box(P(.77f*s,.43f,0),P(.064f,.216f,.45f),Coal);
            g.Bar(P(.812f*s,.463f,-.163f),P(.812f*s,.463f,.163f),.048f,.045f,Edge);
            for(int j=-1;j<=1;j+=2){
                V corner=P(.724f*s,0,.39f*j);
                g.Box(corner+Y*.35f,P(.141f,.62f,.127f),Iron);
                g.Box(corner+Y*.086f,P(.171f,.158f,.162f),Rubber);
                g.Box(corner+Y*.62f,P(.16f,.068f,.147f),Edge);
                g.Box(P(.469f*s,.38f,.442f*j),P(.114f,.518f,.032f),Gold);
                g.Box(P(.469f*s,.55f,.469f*j),P(.127f,.148f,.05f),Rubber);
                lid.Box(corner+Y*.744f,P(.165f,.128f,.15f),Iron);
            }
            for(int j=0;j<3;j++){
                g.Box(P(.469f*s,.198f+j*.094f,-.461f),P(.115f,.044f,.009f),Coal,Q.AngleAxis(24,Z));
                V bolt=P(.725f*s,.208f+j*.157f,-.453f);
                g.Rod(bolt,bolt-Z*.018f,.024f,.024f,Edge,5);
            }
            lid.Box(P(.469f*s,.747f,0),P(.114f,.128f,.94f),Gold);
            lid.Box(P(.469f*s,.66f,-.484f),P(.096f,.16f,.04f),Edge);
            lid.Box(P(.469f*s,.606f,-.507f),P(.067f,.037f,.014f),Coal);
            lid.Box(P(s*.193f,.856f,-.167f),P(.047f,.136f,.067f),Edge);
        }
        g.Box(P(0,.387f,-.446f),P(.662f,.25f,.028f),Coal);
        Structures.DepotLabel(g,P(0,.388f,-.462f),"ЗАПАС",.125f,Bone);
        for(int s=-1;s<=1;s+=2){
            g.Box(P(0,.662f,s*.4f),P(1.568f,.035f,.08f),Rubber);
            g.Box(P(.74f*s,.662f,0),P(.088f,.035f,.72f),Rubber);
        }
        lid.Box(Y*.733f,P(1.574f,.115f,.905f),Orange);
        lid.Box(P(0,.792f,0),P(1.287f,.029f,.69f),Iron);
        lid.Bar(P(-.228f,.925f,-.167f),P(.228f,.925f,-.167f),.065f,.073f,Coal);
        Beacon(lid,P(-.46f,.81f,.127f));
        // Two steel lugs weld the finder to the cover.
        for(int i=-1;i<=1;i+=2)lid.Box(P(.411f+.132f*i,.888f,.109f),P(.044f,.15f,.137f),Iron);
        Radio(lid,P(.411f,.81f,.109f));
    }

    static void Beacon(Geo g,V foot)
    {
        g.Rod(foot,foot+Y*.101f,.182f,.155f,Coal,10);
        g.Rod(foot+Y*.09f,foot+Y*.385f,.133f,.112f,Amber,10);
        g.Rod(foot+Y*.134f,foot+Y*.345f,.133f,.125f,Hot,10);
        for(int i=0;i<6;i++){
            V d=Turn(i*60)*X;
            g.Bar(foot+d*.155f+Y*.082f,foot+d*.129f+Y*.394f,.019f,.019f,Iron);
        }
        g.Rod(foot+Y*.369f,foot+Y*.407f,.152f,.149f,Coal,10);
        g.Rod(foot+Y*.407f,foot+Y*.449f,.141f,.077f,Gold,8);
    }

    static void Radio(Geo g,V at)
    {
        g.Box(at+Y*.205f,P(.262f,.41f,.169f),Coal);
        g.Box(at+P(0,.216f,-.081f),P(.215f,.347f,.043f),Iron);
        for(int j=0;j<5;j++)
            g.Box(at+P(0,.09f+j*.029f,-.106f),P(.156f,.014f,.014f),Coal);
        g.Box(at+P(0,.31f,-.106f),P(.177f,.085f,.017f),Coal);
        for(int j=0;j<4;j++)
            g.Box(at+P(-.059f+.032f*j,.294f+.006f*j,-.116f),P(.018f,.019f+.012f*j,.008f),"!7bcfb1");
        g.Box(at+P(.134f,.225f,0),P(.03f,.105f,.084f),Orange);
        V tip=at+P(.082f,.411f,0);
        g.Rod(tip,tip+P(.073f,.354f,.02f),.019f,.01f,Rubber,6);
        g.Rod(at+P(-.062f,.407f,0),at+P(-.062f,.456f,0),.041f,.039f,Edge,7);
    }

    static void Helmet(Geo g,V p,float yaw)
    {
        Q q=Turn(yaw);
        g.Rod(p,p+Y*.039f,.212f,.204f,Orange,9);
        g.Box(p+q*P(0,.029f,-.164f),P(.297f,.037f,.19f),Gold,q);
        g.Ball(p+Y*.069f,P(.19f,.15f,.188f),Gold,9,5);
        g.Box(p+Y*.206f,P(.052f,.041f,.186f),Orange,q);
        V lamp=p+q*P(0,.105f,-.166f);
        g.Rod(lamp,lamp-q*Z*.064f,.072f,.068f,Coal,8);
        g.Rod(lamp-q*Z*.063f,lamp-q*Z*.071f,.054f,.054f,Edge,8);
    }

    static void Trail(Geo g,V a,V b)
    {
        for(int i=0;i<17;i++){
            float t=i/17f;
            V p=V.Lerp(a,b,t)+P(.099f*Mathf.Sin(14*i),.012f,.114f*Mathf.Cos(9*i));
            float r=(1-t)*.124f+.03f;
            g.Ball(p,P(r,.013f,r*1.3f),i%3==0?Blood:Clot,5,2);
        }
    }

    // The fly is ripped open. A drag mark leads away from the dead fire.
    static void Tent(Geo g)
    {
        V front=P(-.34f,0,1.16f),peak=front+Y*1.88f,back=peak+Z*2.08f;
        g.Tri(front-X*1.17f+Z*2.08f,back,front+X*1.17f+Z*2.08f,Coal);
        g.Box(front+Z*1.05f+Y*.025f,P(2.34f,.053f,2.1f),Rubber);
        g.Bar(peak-Z*.13f,back+Z*.09f,.084f,.075f,"704032");
        for(int s=-1;s<=1;s+=2){
            V a=front+X*(s*1.21f),b=a+Z*2.08f;
            V fold=V.Lerp(a,peak,.52f)+X*(s*.095f);
            g.Quad(a,b,fold+Z*2.08f,fold,Pine);
            g.Quad(fold,fold+Z*2.08f,back,peak,"596b57");
            g.Tri(a,peak,front+P(s*.57f,0,-.17f),s<0?"545d43":"434836");
            g.Bar(a,peak,.057f,.054f,"887651");
            g.Bar(peak,front+P(s*.57f,0,-.17f),.034f,.037f,"a98859");
            for(int j=0;j<2;j++){
                V stake=a+P(s*.389f,0,.25f+1.67f*j);
                g.Bar(stake,stake+P(.044f*s,.221f,0),.055f,.059f,Iron);
                g.Bar(stake+Y*.151f,fold+Z*(.35f+j*1.46f),.015f,.015f,Bone);
            }
            for(int j=0;j<6;j++){
                var p=V.Lerp(fold,peak,.12f)+Z*(.23f+j*.292f);
                g.Tri(p,p+.26f*Z,p+P(.174f*s,-.22f-j%3*.081f,.073f),j%2==1?"787452":"68664c");
            }
        }
        g.Bar(front+P(-.52f,.095f,.46f),front+P(.48f,.095f,.46f),.161f,.17f,Rust);
        g.Tri(peak-Z*.12f,peak+Y*.335f-Z*.12f,peak+P(.7f,.155f,-.28f),Blood);
        g.Bar(peak-Y*.18f-Z*.11f,peak+Y*.381f-Z*.11f,.04f,.04f,Iron);
        V ashes=P(1.935f,.035f,.234f);
        g.Rod(ashes-Y*.049f,ashes,.54f,.512f,Coal,10);
        for(int j=0;j<9;j++)
            g.Ball(ashes+Turn(j*40)*X*.52f,P(.191f,.121f,.189f),j%2==1?Iron:Rubber,6,3);
        for(int j=0;j<3;j++){
            V d=Turn(j*61)*X*.419f;
            g.Rod(ashes-d,ashes+d+Y*.074f*j,.076f,.079f,j==1?"473536":"271f2b",6);
        }
        Trail(g,P(1.32f,0,.65f),P(2.81f,0,-1.92f));
        Helmet(g,P(1.81f,.013f,-.75f),-33);
    }

    // The mast is broken off above its banding. The aerial hangs by a single cable.
    static void Relay(Geo g)
    {
        V foot=P(-2.01f,0,1.03f);
        V tip=foot+P(.11f,2.87f,0);
        g.Rod(foot,tip,.161f,.118f,Rust,7);
        for(int j=0;j<4;j++){
            V p=V.Lerp(foot,tip,.26f+.21f*j);
            g.Rod(p,p+Y*.202f,.166f,.163f,Bone,7);
            V leg=foot+Turn(45+90*j)*X*.886f;
            g.Bar(leg,foot+Y*1.49f,.096f,.061f,Iron);
            g.Bar(leg,leg+Y*.27f,.117f,.114f,Rubber);
            g.Rod(tip+Turn(j*90)*X*.062f,tip+P(.084f*j,.21f+j*.111f,-.064f),.046f,.008f,Edge,5);
        }
        V a=P(-1.42f,1.411f,1.43f),b=P(2.65f,.045f,1.16f);
        g.Bar(a,b,.15f,.13f,Iron);
        for(int j=0;j<9;j++){
            V c=V.Lerp(a,b,.04f+.109f*j);
            V d=P(.034f,.061f,1.07f-.063f*j);
            g.Bar(c-d,c+d,.067f,.044f,j%2==0?Edge:Rust);
            g.Box(c,P(.193f,.173f,.18f),Coal);
        }
        V last=tip;
        for(int j=1;j<=11;j++){
            float t=j/11f;
            V p=V.Lerp(tip,a,t)-Y*(1.28f*t*(1-t));
            g.Bar(last,p,.041f,.035f,Coal);last=p;
        }
        g.Box(foot+P(0,1.93f,-.18f),P(.606f,.682f,.214f),Iron);
        g.Box(foot+P(0,1.93f,-.29f),P(.53f,.578f,.027f),Coal);
        for(int i=0;i<4;i++){
            V p=foot+P(0,1.755f+.114f*i,-.308f);
            g.Box(p,P(.313f,.057f,.021f),i==1?"!e04826":Rust);
            g.Bar(p+X*.167f,p+P(.24f,-.21f-i*.082f,-.119f),.019f,.021f,i%2==0?Gold:Blood);
        }
        Helmet(g,P(-1.43f,.01f,-.49f),57);
        for(int i=0;i<2;i++){
            V p=P(1.37f+i*.41f,.06f,-.474f);
            V d=Turn(34-i*62)*Z;
            g.Bar(p,p+d*.47f,.061f,.063f,Edge);
            g.Bar(p,p+d*.21f,.083f,.076f,Orange);
            g.Bar(p+d*.47f-X*.141f,p+d*.47f+X*.141f,.095f,.101f,Iron);
        }
        Trail(g,P(-2.29f,0,-.271f),P(-2.74f,0,-1.76f));
    }

    // The patient is missing. A crumpled blanket falls over the edge of the cot.
    static void Triage(Geo g)
    {
        V bed=P(.04f,.61f,1.84f);
        g.Box(bed,P(2.024f,.065f,.79f),Pine);
        for(int s=-1;s<=1;s+=2){
            V end=bed+X*(s*.823f);
            g.Bar(end-P(0,.61f,.352f),end+Z*.343f,.047f,.065f,Edge);
            g.Bar(end-P(0,.61f,-.352f),end-Z*.343f,.047f,.065f,Edge);
            V rail=bed+Z*(s*.401f);
            g.Bar(rail-X*1.29f,rail+X*1.29f,.062f,.071f,Edge);
            for(int j=-1;j<=1;j+=2)
                g.Bar(rail+X*(j*1.03f),rail+X*(j*1.31f),.081f,.092f,Rubber);
        }
        g.Ball(bed+P(-.676f,.096f,0),P(.275f,.103f,.349f),Bone,7,4);
        for(int i=0;i<7;i++){
            V a=bed+P(.153f*i-.214f,.087f+.036f*Mathf.Cos(i*2),0);
            g.Box(a,P(.184f,.077f,.897f),i%2==0?"a79a87":"d0bf9d",Turn(Mathf.Sin(i)*5));
            V p=a-Z*.437f;
            g.Quad(p-X*.097f,p+X*.097f,p+P(.059f,-.366f,-.093f),p-P(.087f,.24f+i%3*.103f,.081f),i%3==0?Clot:"968877");
            g.Ball(a+P(0,.047f,-.232f+.12f*Mathf.Cos(i)),P(.126f,.013f,.138f),i%2==0?Clot:Blood,5,2);
        }
        V basePost=P(-1.74f,0,1.66f);
        V hook=basePost+Y*2.123f;
        g.Rod(basePost,hook,.038f,.031f,Edge,6);
        for(int j=0;j<3;j++)g.Bar(basePost+Y*.33f,basePost+Turn(120*j)*X*.384f,.048f,.036f,Iron);
        g.Bar(hook-X*.15f,hook+X*.441f,.048f,.051f,Iron);
        V bag=hook+P(.325f,-.3f,0);
        g.Bar(bag,bag+Y*.32f,.024f,.026f,Coal);
        g.Box(bag,P(.239f,.378f,.119f),"baaf9f");
        g.Box(bag-Y*.088f,P(.246f,.184f,.123f),Blood);
        g.Box(bag+P(0,.057f,-.063f),P(.183f,.135f,.015f),Bone);
        g.Bar(bag-Y*.183f,bag+P(.061f,-.823f,.073f),.017f,.017f,Bone);
        g.Bar(bag+P(.061f,-.823f,.073f),bed-X*.749f,.017f,.017f,Bone);
        V kit=P(1.697f,.218f,.235f);
        g.Box(kit,P(.59f,.416f,.323f),Rust);
        g.Box(kit+Y*.212f,P(.618f,.066f,.349f),Orange);
        for(int i=-1;i<=1;i++)g.Box(kit-Z*.167f,P(.07f,.31f,.021f),Bone,Q.AngleAxis(i*60,Z));
        Trail(g,P(-.51f,0,1.35f),P(-2.817f,0,-1.84f));
        Helmet(g,P(-1.794f,.01f,-.407f),-52);
    }
}
