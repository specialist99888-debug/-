using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    sealed class CultureRig
    {
        public Transform root,dial,zone,relief,feed,fluid,fault,cell;
        public readonly Transform[] ready=new Transform[3];
    }
    static Transform ValveWheel(Transform root,V at,float radius,string color){
        var wheel=new Geo();
        for(int i=0;i<16;i++){
            V v=Rz(22.5f*i)*Y*radius;
            wheel.Rod(v,Rz(22.5f)*v,.128f*radius,.128f*radius,color,7);
            if(i%4==0)wheel.Rod(V.zero,v,.112f*radius,.104f*radius,color,6);
        }
        wheel.Rod(Z*.11f,-Z*.044f,.325f*radius,.313f*radius,Rust,10);
        wheel.Rod(-Z*.031f,-Z*.061f,.176f*radius,.171f*radius,Silver,6);
        wheel.Box(Y*radius-Z*.024f,P(radius*.342f,radius*.21f,.031f),Bone);
        var t=wheel.Make(root,"Вентиль");t.localPosition=at;return t;
    }
    static void BuildCulture(Site lab){
        var r=lab.still=new CultureRig();
        r.root=new GameObject("Криостат").transform;
        r.root.SetParent(lab.root,false);
        var s=new Site(r.root);
        var g=new Geo();
        V at=Contract.StillOffset,left=Contract.JacketOffset,pan=Contract.TrayOffset;
        lab.cabinet=ToolCabinet(s,g,Contract.DeskAt[4]);
        const string grey="49606a",blue="287884",cream="c9c4a4";
        s.Block(at+Y*.968f,P(1.904f,1.936f,.978f));
        s.Block(left+Y*.932f,P(1.412f,1.864f,.949f));
        s.Block(pan+Y*.389f,P(1.68f,.778f,1.109f));
        void Part(float x,float y,float z,float w,float h,float d,string tint)
            =>g.Box(at+P(x,y,z),P(w,h,d),tint);
        // Low transfer tray with a gasket and a backstop. Upper surface is
        // exactly one half-case below the spawn point.
        g.Box(pan+Y*.334f,P(1.573f,.686f,.99f),grey);
        g.Box(pan+Y*.683f,P(1.686f,.104f,1.123f),Silver);
        g.Box(pan+Y*.749f,P(1.552f,.058f,1.067f),Coal);
        for(int k=-1;k<=1;k+=2){
            V foot=pan+P(k*.746f,.784f,.38f);
            g.Box(foot,P(.091f,.147f,.264f),Rust);
            g.Box(foot+Y*.074f,P(.076f,.025f,.227f),Gold);
        }
        Sign(g,pan+P(0,.353f,-.542f),"ВЫДАЧА",1.388f,.392f,"1f5059");
        Part(0,.111f,0,1.978f,.236f,1.015f,Coal);
        Part(0,1.018f,0,1.892f,1.809f,.924f,grey);
        Part(0,1.948f,0,2.025f,.098f,1.026f,cream);
        Stripe(g,at+P(0,.287f,-.506f),8,.1f);
        Part(0,.556f,-.467f,1.716f,.379f,.065f,Coal);
        for(int k=0;k<12;k++)Part(-.751f+.136f*k,.55f,-.511f,.093f,.263f,.015f,Metal);
        Part(0,1.337f,-.47f,1.716f,1.037f,.056f,"253a40");
        // Upper gauge, rotating target and live needle. Blue and amber are
        // also distinguished by the marked bracket and the single pointer.
        V dial=at+P(0,1.544f,-.504f);
        g.Rod(dial,dial-Z*.021f,.346f,.333f,Metal,24);
        g.Rod(dial-Z*.021f,dial-Z*.039f,.307f,.3f,cream,24);
        for(int k=0;k<=20;k++){
            var q=Rz(115-k*11.5f);
            float h=k%2==0?.06f:.031f;
            g.Box(dial+q*Y*(.293f-h*.5f)-Z*.045f,P(.013f,h,.012f),k<2||k>18?Rust:Tar,q);
        }
        var zone=new Geo();
        for(int i=-2;i<=2;i++){
            V a=Rz(i*7.36f)*Y*.202f;
            zone.Bar(a,Rz(7.36f)*a,.041f,.018f,"28815d");
        }
        r.zone=zone.Make(s.root,"Диапазон");r.zone.localPosition=dial-Z*.052f;
        var needle=new Geo();
        B(needle,0,.094f,0,.023f,.302f,.012f,"b53525");
        needle.Rod(V.zero,-Z*.03f,.043f,.036f,Coal,12);
        r.dial=needle.Make(s.root,"Давление");r.dial.localPosition=dial-Z*.072f;
        for(int j=0;j<3;j++){
            V bulb=at+P(-.672f,1.209f+j*.244f,-.521f);
            g.Rod(bulb,bulb-Z*.039f,.087f,.079f,Coal,12);
            var ok=new Geo();ok.Rod(V.zero,-Z*.015f,.063f,.061f,Mint,10);
            r.ready[j]=ok.Make(s.root,"Цикл "+(j+1));r.ready[j].localPosition=bulb-Z*.041f;
        }
        Part(.593f,1.535f,-.527f,.236f,.612f,.058f,Coal);
        var fluid=new Geo();B(fluid,0,.273f,0,.187f,.546f,.033f,"!55cdba");
        r.fluid=fluid.Make(s.root,"Выдержка");r.fluid.localPosition=at+P(.593f,1.263f,-.566f);
        r.feed=ValveWheel(s.root,at+P(-.394f,1.03f,-.597f),.176f,Gold);
        V push=at+P(.427f,1.024f,-.505f);
        g.Rod(push,push-Z*.093f,.152f,.149f,Tar,12);
        g.Rod(push-Z*.093f,push-Z*.119f,.113f,.098f,"bc5534",12);
        var red=new Geo();B(red,0,0,0,.304f,.077f,.033f,Red);
        r.fault=red.Make(s.root,"Сброс");r.fault.localPosition=at+P(0,1.023f,-.526f);
        var cell=new Geo();B(cell,0,0,0,.882f,.066f,.045f,Mint);
        r.cell=cell.Make(s.root,"Обход сети");r.cell.localPosition=at+P(0,.816f,-.526f);
        g.Box(left+Y*.923f,P(1.397f,1.868f,.941f),blue);
        g.Box(left+P(0,1.154f,-.448f),P(1.241f,.87f,.137f),"21333d");
        Sign(g,left+P(0,.43f,-.497f),"ХОЛОД",1.242f,.427f,grey);
        r.relief=ValveWheel(s.root,left+P(0,1.168f,-.63f),.324f,"408eaa");
        for(int i=0;i<2;i++){
            float y=.282f+i*.348f;
            V start=left+P(.671f,y,.311f),end=at+P(-.93f,y,.311f);
            g.Rod(start,end,.099f,.102f,i==0?blue:Silver,10);
            for(int j=0;j<3;j++){
                V a=V.Lerp(start,end,.142f+j*.347f);
                g.Rod(a,a+X*.063f,.124f,.124f,Metal,9);
            }
            Column(g,left+P(.448f*(2*i-1),1.843f,.016f),.191f,.101f,Bone,8);
        }
        s.Block((left+at)/2+P(0,.38f,.305f),P(2.42f,.752f,.243f));
        g.Make(r.root,"Регулятор и лоток");
    }
    static void CulturePose(Site site,Contract c,float dt){
        var m=c.culture;
        var r=site.still;
        float read=m.gauge;
        bool on=c.stations[4]==2;
        r.dial.localRotation=Rz(115-2.3f*read);
        r.zone.localRotation=Rz(115-2.3f*c.CultureGoal-3.68f);
        r.relief.localRotation=Rz(m.relief>0?144-18*m.relief:0);
        r.feed.localRotation=Rz(-read*4.44f);
        r.fluid.localScale=P(1,m.Ready||m.claimed?1:Mathf.Max(.017f,m.hold/Contract.CultureHold),1);
        Lit(r.fluid,on);Lit(r.fault,m.trip>0);Lit(r.cell,m.cells>0);
        for(int k=0;k<3;k++)Lit(r.ready[k],m.stage>k);
    }
}
