using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static ShiftArt;

// Geometry is shared by the first-person rig and the smaller models in the crew's hands.
// For the firearms the receiver's centre is the origin and the bore is parallel to +Z.
// For the hand tools the palm is at the origin and the tool's shaft runs along +Y.
internal static partial class EquipmentModels
{
    internal const int Count = Contract.ToolCount;
    internal static readonly string[] Names = {
        "Топор", "Прожектор", "Дробовик", "Винтовка",
        "Смолосборник", "Разводной ключ", "Кирка", "Пробоотборник",
        "Детектор", "Ракетница", "Индукционная дубинка"
    };
    internal static readonly V[] Tips = {
        V.zero, V.zero, new V(0,.036f,.501f), new V(0,.025f,.883f),
        new V(-.187f,.337f,0), new V(-.071f,.357f,0), new V(-.313f,.246f,0), new V(-.037f,.415f,0),
        new V(0,.378f,0),new V(0,.056f,.225f),new V(0,.392f,0)
    };
    const string Steel="605d67", Edge="bcb7b4", Cold="848895", Black="272533", Dark="414453",
        Brass="e0a143", Copper="a55528", Oak="8c4726", Grain="c07438", Brown="562c22",
        Forest="536047", Olive="839059", Pine="353e33", Lacquer="a2251b", White="efe6cf";
    static readonly V X=V.right,Y=V.up,Z=V.forward;

    // A flat-sided stamped sheet or a wooden stock profile extruded along X.
    static void Stock(Geo g, V[] rim,float half,string color,string edge)
    {
        V mid=V.zero;
        foreach(var p in rim)mid+=p;
        mid/=rim.Length;
        V span=half*X;
        for(int i=0;i<rim.Length;i++)
        {
            V a=rim[i], b=rim[(i+1)%rim.Length];
            g.Tri(mid-span,a-span,b-span,color);
            g.Tri(mid+span,b+span,a+span,color);
            g.Quad(a-span,a+span,b+span,b-span,edge);
        }
    }

    // Stamped maker's mark, contact wear and screws on the faces seen from behind.
    static void Plate(Geo g,V p,float r)
    {
        g.Rod(p,p-Z*.004f,r,r,Ink,8);
        g.Rod(p-Z*.004f,p-Z*.006f,r*.72f,r*.72f,Cold,6);
        g.Box(p-Z*.0068f,new V(r,.21f*r,.0018f),Black,Q.Euler(0,0,25));
    }
    static void Scuffs(Geo g,V origin,V tangent,V bitangent,int count,string tone)
    {
        var random=new System.Random(184+count);
        float R()=>(float)random.NextDouble();
        for(int i=0;i<count;i++)
        {
            V p=origin+tangent*R()*.91f+bitangent*R()*.83f;
            V a=tangent*(.028f+.086f*R()), b=bitangent*(.05f+.095f*R());
            g.Tri(p,p+a,p+a*.28f+b,i%4==0?Ink:tone);
        }
    }

    static void Guard(Geo g)
    {
        V start=new V(0,-.045f,.017f),a=new V(0,-.118f,.017f),b=new V(0,-.118f,.082f);
        g.Bar(start,a,.028f,.011f,Ink);
        g.Bar(a,b,.028f,.011f,Ink);
        g.Bar(b,b+new V(0,.078f,.02f),.028f,.011f,Ink);
        g.Bar(start+Z*.047f,a+Z*.024f+Y*.018f,.012f,.014f,Cold);
    }

    internal static void Shotgun(Geo g,bool detail)
    {
        // Wide walnut comb and butt plate. The top rib and lower magazine run
        // almost to the end of the short barrel.
        Stock(g,new V[]{new V(0,-.053f,-.322f),new V(0,-.022f,-.145f),
            new V(0,-.024f,-.049f),new V(0,-.061f,-.031f),
            new V(0,-.197f,-.303f),new V(0,-.194f,-.33f)},.042f,Oak,Grain);
        g.Box(new V(0,-.124f,-.321f),new V(.087f,.152f,.019f),Ink,Q.Euler(-6,0,0));
        g.Bar(new V(0,-.021f,-.019f),new V(0,-.153f,-.099f),.089f,.077f,Brown);
        Press(g,new V(0,.009f,.019f),new V(.112f,.135f,.26f),.026f,Black,Steel);
        Press(g,new V(0,.008f,-.113f),new V(.109f,.127f,.022f),.024f,Ink);
        Press(g,new V(0,.008f,-.125f),new V(.09f,.106f,.009f),.017f,"574b4a",Steel);
        // Twin receiver ears, a brass aiming bead and the rib's vented webs.
        for(int j=-1;j<=1;j+=2){
            g.Box(new V(j*.024f,.085f,-.073f),new V(.017f,.028f,.041f),Ink);
            g.Box(new V(j*.024f,.089f,-.094f),new V(.006f,.009f,.002f),White);
            Plate(g,new V(j*.023f,.038f,-.129f),.006f);
            g.Box(new V(j*.056f,.032f,.067f),new V(.007f,.051f,.115f),Steel);
            g.Box(new V(j*.060f,.034f,.07f),new V(.004f,.041f,.097f),Ink);
        }
        g.Rod(new V(0,.036f,.13f),Tips[2],.038f,.032f,Dark,12);
        g.Rod(new V(0,-.036f,.137f),new V(0,-.036f,.455f),.028f,.027f,Black,10);
        g.Rod(new V(0,-.036f,.432f),new V(0,-.036f,.465f),.031f,.031f,Steel,10);
        g.Rod(new V(0,.036f,.451f),new V(0,.036f,.49f),.039f,.039f,Ink,12);
        g.Rod(new V(0,.036f,.439f),new V(0,.036f,.451f),.04f,.04f,Cold,12);
        g.Bar(new V(0,-.039f,.415f),new V(0,.035f,.415f),.038f,.027f,Steel);
        for(int j=0;j<7;j++)
            g.Box(new V(0,.073f,.147f+.054f*j),new V(.014f,.02f,.017f),Ink);
        g.Box(new V(0,.083f,.264f),new V(.018f,.008f,.446f),Steel);
        g.Ball(new V(0,.092f,.468f),V.one*.009f,"!ff4d21",7,4);
        g.Rod(Tips[2],Tips[2]+Z*.001f,.026f,.026f,Ink,12);
        Guard(g);
        // Loading gate visible when the receiver rolls over for a thumb load.
        Press(g,new V(0,-.061f,.081f),new V(.053f,.009f,.125f),.003f,Ink);
        g.Box(new V(0,-.067f,.103f),new V(.037f,.005f,.065f),Steel);
        g.Box(new V(0,-.069f,.082f),new V(.025f,.004f,.025f),Black);
        // The cartridges are separate meshes mounted by AmmoArt.
        g.Box(new V(-.056f,.003f,.006f),new V(.025f,.069f,.209f),Leather);
        for(int i=0;i<5;i++){
            var pin=AmmoArt.Pocket(i);
            g.Box(pin+new V(-.018f,-.006f,0),new V(.006f,.029f,.036f),Ink);
            g.Box(pin+new V(-.0215f,.003f,0),new V(.003f,.003f,.033f),Brown);
            for(int j=-1;j<=1;j+=2)
                g.Box(pin+new V(0,-.006f,.0176f*j),new V(.036f,.029f,.003f),Black);
        }
        if(!detail)return;
        for(int j=0;j<4;j++){
            float z=-.098f+.043f*j;
            g.Tri(new V(-.035f,.077f,z),new V(-.011f,.077f,z+.023f),new V(-.013f,.077f,z+.026f),Cold);
        }
        Scuffs(g,new V(-.025f,.077f,-.089f),.209f*Z,.054f*X,15,Cold);
        Scuffs(g,new V(-.0424f,-.071f,-.294f),Z*.14f,-Y*.044f,16,Grain);
        for(int j=0;j<4;j++)
            g.Box(new V(.02f,.077f,-.018f+j*.013f),new V(.016f,.003f,.007f),j==0?Brass:Ink);
    }

    // Standalone sliding walnut forearm, held by the support glove.
    internal static void Slide(Geo g)
    {
        Press(g,new V(0,-.036f,.309f),new V(.1f,.095f,.166f),.027f,Oak,Grain);
        for(int i=0;i<8;i++){
            Press(g,new V(0,-.037f,.237f+.02f*i),new V(.105f,.097f,.009f),.024f,Brown);
            Press(g,new V(0,-.037f,.24f+.02f*i),new V(.106f,.098f,.003f),.024f,Grain);
        }
        for(int j=-1;j<=1;j+=2)
            g.Box(new V(j*.036f,-.018f,.188f),new V(.012f,.013f,.112f),Cold);
    }

    internal static void Rifle(Geo g,bool detail)
    {
        // Skeletal green chassis. Thin comb, cheek rest, grip and heel brace
        // form an open triangle behind the action.
        g.Bar(new V(0,-.016f,-.046f),new V(0,-.041f,-.392f),.062f,.044f,Pine);
        g.Bar(new V(0,-.147f,-.381f),new V(0,-.047f,-.16f),.043f,.044f,Forest);
        g.Bar(new V(0,-.024f,-.39f),new V(0,-.158f,-.378f),.064f,.044f,Ink);
        Press(g,new V(0,-.006f,-.235f),new V(.078f,.056f,.174f),.018f,Forest,Olive);
        g.Bar(new V(0,-.018f,-.012f),new V(0,-.163f,-.065f),.061f,.063f,Black);
        Press(g,new V(0,-.012f,.033f),new V(.083f,.086f,.266f),.017f,Forest,Olive);
        Press(g,new V(0,-.009f,.268f),new V(.065f,.071f,.306f),.014f,Pine,Forest);
        // Ventilated forestock and the bright chamber latch.
        for(int j=-1;j<=1;j+=2){
            g.Box(new V(j*.033f,-.019f,.264f),new V(.005f,.017f,.289f),Forest);
            for(int k=0;k<8;k++)
                g.Box(new V(j*.034f,.005f,.15f+.033f*k),new V(.004f,.013f,.024f),Ink,Q.Euler(-13,0,0));
            g.Box(new V(j*.043f,-.008f,.072f),new V(.004f,.031f,.035f),Ink);
            g.Box(new V(j*.046f,-.009f,.072f),new V(.004f,.013f,.025f),Safety);
        }

        Press(g,new V(0,-.053f,.122f),new V(.084f,.018f,.124f),.006f,Ink,Dark);
        Guard(g);
        g.Rod(new V(0,.025f,-.104f),new V(0,.025f,.157f),.03f,.03f,Ink,12);
        g.Rod(new V(0,.025f,.152f),new V(0,.025f,.432f),.027f,.019f,Dark,12);
        g.Rod(new V(0,.025f,.405f),Tips[3],.019f,.014f,Steel,10);
        g.Rod(Tips[3]-Z*.084f,Tips[3],.027f,.027f,Black,12);
        g.Rod(Tips[3]-Z*.093f,Tips[3]-Z*.084f,.024f,.024f,Cold,12);
        g.Rod(Tips[3],Tips[3]+Z*.002f,.015f,.015f,Ink,10);
        for(int j=0;j<3;j++)
            g.Box(Tips[3]-Z*(.017f+.023f*j),new V(.053f,.015f,.01f),Ink);
        // Long, separately mounted telescopic sight. Amber front ring,
        // concentric ocular, capped turrets and a cyan glint in the glass.
        g.Bar(new V(0,.066f,-.07f),new V(0,.066f,.198f),.047f,.022f,Black);
        g.Rod(new V(0,.115f,-.074f),new V(0,.115f,.259f),.032f,.028f,Dark,14);
        foreach(float z in new[]{-.032f,.129f})
        {
            Press(g,new V(0,.088f,z),new V(.051f,.052f,.036f),.006f,Black);
            g.Rod(new V(0,.115f,z-.016f),new V(0,.115f,z+.016f),.039f,.039f,Ink,14);
            g.Box(new V(0,.153f,z),new V(.048f,.011f,.025f),Steel);
        }
        g.Rod(new V(0,.115f,.16f),new V(0,.115f,.223f),.033f,.052f,Black,14);
        g.Rod(new V(0,.115f,.218f),new V(0,.115f,.286f),.053f,.053f,Black,14);
        g.Rod(new V(0,.115f,.248f),new V(0,.115f,.26f),.054f,.054f,Brass,14);
        g.Rod(new V(0,.115f,.286f),new V(0,.115f,.287f),.044f,.044f,"316076",14);
        V ocular=new V(0,.115f,-.119f);
        g.Rod(ocular,ocular+Z*.068f,.048f,.043f,Black,16);
        g.Rod(ocular-Z*.008f,ocular,.051f,.051f,Ink,16);
        g.Rod(ocular-Z*.011f,ocular-Z*.007f,.043f,.043f,Cold,16);
        g.Rod(ocular-Z*.014f,ocular-Z*.01f,.039f,.039f,Ink,16);
        g.Rod(ocular-Z*.015f,ocular-Z*.014f,.035f,.035f,"102f42",16);
        g.Ball(ocular-Z*.015f+Y*.008f,new V(.028f,.021f,.0015f),"27526c",12,5,Q.Euler(0,0,38));
        g.Ball(ocular-Z*.016f+Y*.016f-X*.008f,new V(.013f,.005f,.0017f),"!65c5d0",7,4,Q.Euler(0,0,35));
        foreach(V axis in new[]{-X,Y})
        {
            V p=new V(0,.115f,.049f);
            g.Rod(p,p+axis*.05f,.023f,.023f,Black,10);
            g.Rod(p+axis*.042f,p+axis*.055f,.029f,.029f,Steel,12);
            g.Rod(p+axis*.054f,p+axis*.061f,.026f,.026f,Ink,12);
        }
        if(!detail)return;
        for(int i=0;i<16;i++){
            float a=i*Mathf.PI/8;
            V d=new V(Mathf.Cos(a),Mathf.Sin(a),0);
            g.Rod(ocular+d*.047f+Z*.008f,ocular+d*.045f+Z*.034f,.002f,.002f,Ink,5);
            if(i%2==0)g.Rod(ocular+d*.045f-Z*.011f,ocular+d*.05f-Z*.011f,.0013f,.0013f,i==4?Safety:White,5);
        }
        Scuffs(g,new V(-.042f,-.029f,-.091f),Z*.19f,Y*.042f,17,Olive);
        Scuffs(g,new V(-.0328f,-.032f,.156f),Z*.262f,Y*.032f,9,Cold);
        Plate(g,new V(0,.026f,-.104f),.018f);
    }

    internal static void Magazine(Geo g){
        Press(g,new V(0,-.103f,.122f),new V(.069f,.13f,.106f),.009f,Dark,Steel);
        Press(g,new V(0,-.164f,.122f),new V(.079f,.024f,.118f),.007f,Ink);
        for(int j=0;j<3;j++)
            g.Box(new V(-.035f,-.105f,.094f+j*.026f),new V(.006f,.086f,.013f),Black);
        for(int j=0;j<4;j++)g.Box(new V(-.037f,-.077f-j*.019f,.162f),new V(.004f,.007f,.01f),j==0?Safety:Ink);
        for(int j=-1;j<=1;j+=2)
            g.Box(new V(j*.021f,-.041f,.12f),new V(.013f,.024f,.088f),Ink);
    }
    internal static void TopRound(Geo g){
        g.Rod(new V(0,-.039f,.083f),new V(0,-.039f,.139f),.012f,.011f,Brass,9);
        g.Rod(new V(0,-.039f,.139f),new V(0,-.039f,.161f),.008f,.001f,Copper,7);
    }

    internal static void Case(Geo g,bool shell,bool spent){
        float r=shell?.0169f:.0104f;
        g.Rod(-Z*.031f,Z*.035f,r,r,shell?Lacquer:Brass,10);
        if(shell){
            for(int i=0;i<6;i++)g.Rod(Z*(.003f+i*.005f),Z*(.004f+i*.005f),r*1.022f,r*1.023f,"d14127",10);
        }
        g.Rod(-Z*.043f,-Z*.026f,r*1.02f,r*1.02f,Brass,10);
        g.Rod(-Z*.045f,-Z*.041f,r*1.12f,r*1.12f,"ffca5b",10);
        g.Rod(-Z*.047f,-Z*.045f,r*.51f,r*.51f,Copper,8);
        if(spent)g.Rod(Z*.034f,Z*.036f,r*.84f,r*.84f,Ink,10);
    }

    // Local origin on the chamber axis, so the bolt can lift, slide, then lock again.
    internal static void BoltHandle(Geo g)
    {
        g.Rod(-Z*.065f,Z*.034f,.024f,.025f,Steel,10);
        g.Rod(-Z*.074f,-Z*.057f,.029f,.029f,Ink,10);
        g.Rod(-Z*.077f,-Z*.072f,.016f,.016f,Copper,8);
        V elbow=new V(-.062f,-.002f,-.019f), end=new V(-.105f,-.057f,-.052f);
        g.Rod(V.zero,elbow,.013f,.012f,Cold,8);
        g.Rod(elbow,end,.012f,.014f,Steel,8);
        g.Ball(end,new V(.023f,.025f,.022f),Black,9,5);
        g.Rod(end-Y*.01f,end-Y*.004f,.023f,.024f,Safety,10);
    }
    static void Handle(Geo g,string color,float length)
    {
        g.Rod(-Y*.145f,Y*.103f,.032f,.029f,Black,9);
        g.Rod(-Y*.141f,-Y*.121f,.035f,.035f,color,9);
        g.Rod(-Y*.119f,-Y*.11f,.034f,.034f,Ink,9);
        g.Rod(Y*.092f,Y*.115f,.036f,.036f,color,9);
        g.Rod(Y*.108f,Y*length,.023f,.019f,Steel,9);
        for(int i=0;i<5;i++)
            g.Rod(Y*(.045f-i*.031f),Y*(.052f-i*.031f),.034f,.034f,Leather,9);
    }

    static void Reservoir(Geo g,V p,float h,float r,string metal,string glass,string glow,bool dynamic=false)
    {
        V basePoint=p-Y*h*.5f;
        g.Rod(basePoint,basePoint+Y*h,r,r,glass,12);
        if(!dynamic)g.Rod(basePoint+Y*(h*.22f),basePoint+Y*(h*.77f),r*1.013f,r*1.013f,glow,12);
        for(int i=0;i<2;i++){
            V edge=basePoint+Y*h*i;
            g.Rod(edge-Y*.017f,edge+Y*.017f,r*1.18f,r*1.18f,Ink,12);
            g.Rod(edge-Y*.011f,edge+Y*.011f,r*1.2f,r*1.2f,metal,12);
            V a=basePoint+X*(r*(i*2-1));
            g.Rod(a,a+Y*h,.006f,.006f,metal,6);
        }
        g.Rod(basePoint+Y*h*.82f,basePoint+Y*h*.85f,r*1.024f,r*1.024f,glow,12);
        g.Box(basePoint+Y*h*.48f-Z*r-X*r*.3f,new V(.004f,h*.65f,.004f),White);
        for(int i=1;i<=5;i++)
            g.Box(basePoint+Y*h*i/6-Z*r*1.023f+X*r*.16f,new V(i%2==1?.013f:.022f,.003f,.006f),Ink);
    }

    static void Tap(Geo g,bool detail)
    {
        Handle(g,Brass,.303f);
        Press(g,new V(.01f,.21f,0),new V(.094f,.21f,.083f),.018f,Copper,Grain);
        Press(g,new V(.01f,.203f,-.044f),new V(.075f,.162f,.01f),.012f,Brass,Copper);
        Press(g,new V(.014f,.216f,-.05f),new V(.046f,.132f,.005f),.008f,Dark,Ink);
        for(int i=0;i<4;i++)g.Bar(new V(-.001f,.161f+i*.022f,-.054f),new V(.032f,.179f+i*.022f,-.054f),.008f,.009f,Ink);
        Plate(g,new V(.01f,.138f,-.05f),.008f);
        Plate(g,new V(.01f,.294f,-.044f),.009f);
        Press(g,new V(-.057f,.291f,0),new V(.181f,.067f,.091f),.018f,Leather,Brass);
        g.Rod(new V(-.101f,.274f,0),new V(-.101f,.211f,0),.043f,.04f,Brass,9);
        Reservoir(g,new V(-.101f,.158f,0),.139f,.048f,Brass,"145f61","!19cdaf",detail);
        g.Rod(new V(-.101f,.069f,0),new V(-.101f,.058f,0),.045f,.036f,Dark,10);
        V a=new V(-.047f,.302f,0),b=new V(-.071f,.357f,0),c=new V(-.133f,.367f,0);
        Capsule(g,a,b,.018f,Brass);
        Capsule(g,b,c,.018f,Brass);
        g.Rod(c,Tips[4],.02f,.009f,Cold,9);
        g.Rod(c,V.Lerp(c,Tips[4],.35f),.022f,.022f,Black,8);
        g.Rod(Tips[4],Tips[4]-Y*.013f,.004f,.007f,"!38efd7",7);
        g.Ball(Tips[4]-Y*.014f,V.one*.007f,"!30e8bd",6,4);
        g.Rod(new V(-.086f,.299f,0),new V(-.086f,.299f,-.053f),.026f,.027f,Brass,9);
        g.Rod(new V(-.086f,.299f,-.053f),new V(-.086f,.299f,-.056f),.016f,.016f,Black,8);
        if(detail)Scuffs(g,new V(-.009f,.139f,-.051f),Y*.11f,X*.041f,9,Cold);
    }

    static void Wrench(Geo g,bool detail)
    {
        Press(g,new V(0,.086f,0),new V(.055f,.433f,.038f),.012f,Cold,Edge);
        Press(g,new V(0,-.015f,0),new V(.067f,.232f,.048f),.011f,Lacquer,Brown);
        g.Box(new V(0,.082f,0),new V(.071f,.023f,.05f),Safety);
        g.Box(new V(0,.173f,-.019f),new V(.033f,.138f,.005f),Steel);
        g.Box(new V(0,.175f,-.022f),new V(.018f,.109f,.002f),Black);
        Press(g,new V(-.007f,.283f,0),new V(.163f,.094f,.058f),.022f,Steel,Edge);
        Press(g,new V(-.007f,.284f,-.029f),new V(.143f,.073f,.009f),.016f,Cold);
        // Fixed jaw, polished inner face and exposed knurled worm.
        g.Bar(new V(.049f,.306f,0),new V(.046f,.387f,0),.055f,.058f,Cold);
        g.Bar(new V(.044f,.373f,0),new V(.015f,.396f,0),.046f,.056f,Edge);
        g.Box(new V(.013f,.37f,0),new V(.009f,.064f,.056f),Steel);
        Press(g,new V(-.013f,.279f,-.036f),new V(.083f,.043f,.009f),.004f,Ink);
        g.Rod(new V(-.049f,.279f,-.035f),new V(.02f,.279f,-.035f),.013f,.013f,Steel,9);
        for(int i=0;i<7;i++){
            float x=-.048f+i*.01f;
            g.Rod(new V(x,.279f,-.035f),new V(x+.004f,.279f,-.035f),.017f,.017f,Brass,8);
        }
        Plate(g,new V(.045f,.28f,-.034f),.011f);
        g.Rod(new V(0,-.144f,.021f),new V(0,-.144f,-.021f),.038f,.038f,Cold,10);
        g.Rod(new V(0,-.144f,.023f),new V(0,-.144f,-.023f),.02f,.02f,Ink,10);
        if(detail){
            Scuffs(g,new V(-.062f,.297f,-.034f),X*.107f,Y*.026f,9,White);
            for(int j=0;j<7;j++)
                g.Box(new V(-.049f+j*.013f,.311f,-.035f),new V(.003f,.009f+j%2*.005f,.003f),Ink);
        }
    }

    // Drop-forged pick. The left tine sweeps down to a point, the right
    // flares into a flat axe-like chisel.
    static void Pick(Geo g,bool detail)
    {
        g.Rod(new V(0,-.341f,0),new V(0,.393f,0),.026f,.034f,Oak,10);
        g.Rod(-Y*.348f,-Y*.313f,.034f,.028f,Black,10);
        g.Rod(-Y*.324f,-Y*.316f,.031f,.031f,Brass,10);
        g.Rod(new V(0,-.314f,0),new V(0,.09f,0),.03f,.031f,Leather,9);
        for(int j=0;j<6;j++){
            float y=-.253f+j*.056f;
            g.Rod(new V(0,y,0),new V(0,y+.016f,0),.033f,.033f,Black,9);
        }
        g.Rod(Y*.09f,Y*.114f,.033f,.033f,Safety,10);
        g.Rod(Y*.26f,Y*.36f,.044f,.046f,Dark,9);
        g.Rod(Y*.261f,Y*.276f,.045f,.046f,Brass,10);
        g.Rod(Y*.382f,Y*.402f,.04f,.039f,"c0885d",9);
        Press(g,Y*.345f,new V(.12f,.098f,.109f),.018f,Steel,Cold);
        Press(g,new V(0,.345f,-.058f),new V(.084f,.071f,.009f),.014f,"5c465b");
        for(int i=-1;i<=1;i+=2)
            Plate(g,new V(i*.023f,.345f,-.062f),.009f);
        for(int side=-1;side<=1;side+=2)
        {
            V Point(int i,int edge){
                float s=i/6f;
                V centre=Y*.35f+X*side*.029f+new V(s*(side<0?-.284f:.206f),-.104f*s*s,0);
                float y=side<0?.038f*(1-.94f*s):.042f-.029f*s;
                float z=side<0?.042f*(1-.91f*s):.024f+.012f*s+.036f*s*s*s;
                if(edge==0)return centre+Y*y;
                if(edge==1)return centre-Z*z;
                if(edge==2)return centre-Y*y;
                return centre+Z*z;
            }
            for(int j=0;j<6;j++)
                for(int k=0;k<4;k++){
                    int next=(k+1)%4;
                    string paint=j==5?(k==0?White:Cold):j==1?"615176":k==0?Cold:k==1?Dark:Steel;
                    g.Quad(Point(j,k),Point(j+1,k),Point(j+1,next),Point(j,next),paint);
                }
            g.Quad(Point(6,0),Point(6,1),Point(6,2),Point(6,3),Edge);
        }
        if(!detail)return;
        for(int i=0;i<5;i++){
            float x=(i-2)*.012f;
            g.Tri(new V(x,.13f,-.025f),new V(x+.006f,.204f,-.031f),new V(x,.247f,-.032f),i%2==0?Brown:Grain);
        }
    }

    static void Sampler(Geo g,bool detail)
    {
        Handle(g,"a3ce3c",.239f);
        Press(g,new V(.002f,.182f,.002f),new V(.117f,.154f,.091f),.02f,White,Cold);
        Press(g,new V(.004f,.205f,-.048f),new V(.122f,.086f,.015f),.017f,Black);
        g.Rod(new V(0,.205f,-.056f),new V(0,.205f,-.064f),.036f,.036f,Cold,14);
        g.Rod(new V(0,.205f,-.063f),new V(0,.205f,-.069f),.031f,.031f,Ink,14);
        for(int i=0;i<10;i++){
            float a=(i-1)*Mathf.PI/7;
            V d=new V(-Mathf.Cos(a),Mathf.Sin(a),0),p=new V(0,.205f,-.071f);
            g.Rod(p+d*.021f,p+d*.028f,.0018f,.0018f,i<7?"!9ee956":"!ff5224",5);
        }
        g.Bar(new V(0,.205f,-.073f),new V(-.013f,.218f,-.073f),.004f,.003f,White);
        g.Box(new V(.009f,.136f,-.045f),new V(.091f,.035f,.006f),Safety);
        for(int i=0;i<4;i++)
            g.Box(new V(-.02f+i*.019f,.136f,-.049f),new V(.01f,.033f,.002f),Ink,Q.Euler(0,0,-23));
        // A sample tube clips into the port. The other end terminates in a toothed claw.
        Reservoir(g,new V(.093f,.17f,0),.157f,.034f,Steel,"37625a","!a6e933",detail);
        g.Bar(new V(.091f,.249f,0),new V(.015f,.24f,0),.037f,.032f,Black);
        g.Rod(Y*.239f,Y*.31f,.032f,.026f,Dark);
        g.Rod(Y*.256f,Y*.285f,.036f,.034f,"a2d32b",9);
        g.Rod(Y*.30f,Y*.416f,.009f,.003f,Cold,7);
        for(int j=-1;j<=1;j+=2){
            g.Bar(new V(j*.034f,.23f,0),new V(j*.039f,.305f,0),.011f,.023f,Cold);
            g.Rod(new V(0,.305f,.021f),new V(0,.305f,-.021f),.026f,.026f,Black,9);
        }
        Plate(g,new V(0,.305f,-.022f),.013f);
        if(detail)Scuffs(g,new V(-.022f,.157f,-.045f),X*.062f,Y*.008f,5,Steel);
    }

    internal static void Tool(Geo g,int tool,bool detail)
    {
        switch(tool){
            case 2: Shotgun(g,detail); break;
            case 3: Rifle(g,detail); break;
            case 4: Tap(g,detail); break;
            case 5: Wrench(g,detail); break;
            case 6: Pick(g,detail); break;
            case 7: Sampler(g,detail); break;
            case Contract.Finder: Detector(g,detail);break;
            case Contract.Launcher: BeaconPistol(g,detail);break;
            case Contract.Prod: Baton(g,detail);break;
        }
    }
    internal static Transform ActionPart(Transform parent,int slot)
    {
        var g=new Geo();
        string label;
        switch(slot)
        {
            case 2:Slide(g);label="Walnut pump";break;
            case 3:BoltHandle(g);label="Rotating bolt";break;
            case 4:
                g.Rod(V.zero,Y*.064f,.013f,.013f,Cold,8);
                g.Rod(Y*.054f,Y*.073f,.034f,.034f,Black,10);
                g.Rod(Y*.07f,Y*.08f,.032f,.026f,Lacquer,10);
                label="Tap piston";break;
            case 5:
                Press(g,new V(-.067f,.34f,0),new V(.055f,.066f,.057f),.007f,Cold,Edge);
                g.Box(new V(-.039f,.352f,0),new V(.009f,.041f,.055f),Edge);
                Press(g,new V(-.095f,.313f,0),new V(.07f,.021f,.043f),.006f,Steel);
                label="Sliding jaw";break;
            case 7:
                g.Bar(V.zero,new V(-.077f,.076f,0),.021f,.029f,Cold);
                g.Bar(new V(-.077f,.076f,0),new V(-.037f,.11f,0),.014f,.026f,Black);
                g.Rod(new V(-.038f,.109f,0),new V(-.022f,.106f,0),.011f,.003f,Steel,6);
                label="Forceps";break;
            case Contract.Finder:
                g.Tri(-X*.004f,X*.004f,Y*.082f,"!ff653b");
                g.Bar(V.zero,Y*.064f,.003f,.002f,"!ff7c37");
                label="Стрелка";break;
            case Contract.Launcher:
                Hinge(g);label="Откидной ствол";break;
            case Contract.Prod:
                V a=new(-.024f,0,0);
                for(int i=1;i<=5;i++){
                    V b=new V(-.024f+i*.0096f,i==5?0:i%2==1?.009f:-.006f,.002f);
                    g.Bar(a,b,.004f,.003f,"!dffff7");a=b;
                }
                label="Дуга";break;
            default:return null;
        }
        var part=g.Make(parent,label);
        if(slot==7){
            var mirror=new GameObject("Opposing tooth").transform;
            mirror.SetParent(parent,false);
            mirror.gameObject.AddComponent<MeshFilter>().sharedMesh=part.GetComponent<MeshFilter>().sharedMesh;
            mirror.gameObject.AddComponent<MeshRenderer>().sharedMaterial=part.GetComponent<MeshRenderer>().sharedMaterial;
            mirror.localScale=new V(-1,1,1);
            // Both jaws share a pivot and have identical geometry.
            var pivot=Joint(parent,label,V.up*.305f);
            part.SetParent(pivot,false);mirror.SetParent(pivot,false);
            part=pivot;
        }
        Articulate(part,slot,0,0);
        return part;
    }
    internal static void Articulate(Transform part,int slot,float amount,float twist)
    {
        if(part==null)return;
        switch(slot){
            case 2: part.localPosition=-Z*(.077f*amount);break;
            case 3:
                part.localPosition=new V(0,.025f,-.073f-.119f*amount);
                part.localRotation=Q.Euler(0,0,-64*twist);
                break;
            case Contract.Finder:
                part.localPosition=new V(0,.154f,-.076f);
                part.localRotation=Q.Euler(0,0,52-104*amount);
                break;
            case Contract.Launcher:
                part.localPosition=new V(0,.005f,.08f);
                part.localRotation=Q.Euler(54*amount,0,0);
                break;
            case Contract.Prod:
                part.localPosition=new V(0,.392f,0);
                part.localRotation=Q.Euler(twist*217,0,0);
                if(part.gameObject.activeSelf!=(amount>.42f))part.gameObject.SetActive(amount>.42f);
                break;
            case 4:part.localPosition=new V(.01f,.307f-.047f*amount,0);break;
            case 5:part.localPosition=X*.027f*amount;break;
            case 7:
                part.GetChild(0).localRotation=Q.Euler(0,0,-11*amount);
                part.GetChild(1).localRotation=Q.Euler(0,0,11*amount);
                break;
        }
    }
}
