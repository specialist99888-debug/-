using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class Shift
{
    readonly Transform[] gatesRig=new Transform[4],rubble=new Transform[4],snare=new Transform[4];
    readonly Transform[,] layers=new Transform[4,3];
    readonly Transform[] evidence=new Transform[Trails.Points.Length],shedDoors=new Transform[6],vault=new Transform[6];
    readonly Transform[] projects=new Transform[8];
    Transform brokenMotor,bank,arc,logFeed,cutBoards;
    const string darkMetal="282532",paint="d28226",copper="b66136",wood="825338",tin="71646a",bulb="!ffbd4d";
    static V Pt(float x,float y,float z)=>new(x,y,z);
    static void Box(Geo g,float x,float y,float z,float w,float h,float d,string tint,float turn=0)
        =>g.Box(new V(x,y,z),new V(w,h,d),tint,Q.Euler(0,0,turn));
    static void Solid(Transform t,V center,V size){
        var b=t.gameObject.AddComponent<BoxCollider>();b.center=center;b.size=size;
    }
    static void Active(Transform t,bool show){
        if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
    }
    static void Striped(Geo g,V pt,float span){
        g.Box(pt,new V(span,.18f,.08f),darkMetal);
        for(float x=-span*.5f+.13f;x<span*.5f-.06f;x+=.29f)
            g.Box(pt+new V(x,0,-.045f),new V(.147f,.169f,.022f),paint,Q.Euler(0,0,-29));
    }
    void BuildDetail(Transform scene){
        for(int i=0;i<4;i++){
            var gate=Piece(Contract.Sides[i],scene);gate.position=Contract.Gate(i);gate.rotation=Q.Euler(0,90*i,0);
            var fixedParts=new Geo();
            for(int j=-1;j<=1;j+=2){
                Box(fixedParts,4.07f*j,1.35f,0,.24f,2.7f,.3f,darkMetal);
                Box(fixedParts,4.07f*j,2.74f,0,.16f,.21f,.19f,bulb);
                for(int k=0;k<4;k++)Box(fixedParts,4.07f*j,.35f+k*.55f,0,.27f,.14f,.34f,paint);
            }
            fixedParts.Make(gate,"Стойки");
            var wall=gatesRig[i]=Piece("Ворота",gate);
            var frame=new Geo();
            for(int j=-1;j<=1;j+=2){
                Box(frame,j*3.93f,1.22f,0,.13f,2.44f,.24f,tin);
                Box(frame,j*.11f,1.22f,0,.13f,2.44f,.24f,darkMetal);
                frame.Bar(Pt(j*.17f,.17f,.125f),Pt(j*3.93f,2.35f,.125f),.145f,.16f,darkMetal);
                Box(frame,j*2.01f,2.38f,0,4,.125f,.22f,wood);
            }
            frame.Make(wall,"Каркас");
            Solid(wall,up*1.23f,new V(8,2.46f,.34f));
            // No gate exists before the crew builds it, even before the first render.
            wall.gameObject.SetActive(false);
            for(int n=0;n<3;n++){
                var g=new Geo();
                for(int j=-1;j<=1;j+=2){
                    for(int k=0;k<2;k++){
                        float y=.29f+n*.76f+k*.36f;
                        Box(g,j*2.01f,y,0,3.98f,.342f,.19f,(n+k)%2==0?wood:"985335",j*.8f);
                        for(int r=0;r<3;r++)Box(g,j*(.29f+1.6f*r),y,0,.069f,.069f,.277f,darkMetal);
                    }
                    g.Bar(Pt(j*.17f,.14f+n*.76f,-.15f),Pt(j*3.93f,.77f+n*.76f,-.15f),.14f,.14f,"bd8150");
                    Box(g,j*.149f,.47f+n*.76f,0,.133f,.77f,.32f,tin);
                    if(n==1)Striped(g,Pt(j*2.01f,1.21f,-.265f),3.7f);
                }
                layers[i,n]=g.Make(wall,"Поперечина");
            }
            var debris=new Geo();
            for(int n=0;n<22;n++){
                var a=new V(Mathf.Sin(n*3.7f)*3.29f,.08f+n%4*.04f,Mathf.Cos(n*2.7f)*1.57f);
                debris.Box(a,new V(.58f+.26f*(n%5),.11f,.225f),n%3==0?darkMetal:wood,Q.Euler(0,n*34,3*n%9));
            }
            rubble[i]=debris.Make(gate,"Щепки");
            var trap=new Geo();
            for(int j=-1;j<=1;j+=2){
                Box(trap,j*3.42f,.42f,2,.19f,1.04f,.16f,darkMetal);
                Box(trap,j*3.42f,.79f,2,.206f,.15f,.2f,"!ec4631");
                Box(trap,j*3.42f,.31f,2,.31f,.44f,.24f,paint);
            }
            for(int n=0;n<3;n++)Box(trap,0,.21f+n*.105f,2,6.81f,.024f,.024f,n==1?"!df4a2d":tin);
            for(int j=-10;j<=10;j++)trap.Rod(Pt(j*.31f,.063f,2),Pt(j*.31f-.19f,.338f,2.26f),.078f,0,"bc9967",5);
            snare[i]=trap.Make(gate,"Растяжка");
        }
        var shop=Piece("Полевой верстак",scene);shop.position=new V(-4.74f,0,-3.51f);shop.rotation=Q.Euler(0,-62,0);
        var bench=new Geo();
        Box(bench,0,.93f,0,2.6f,.18f,1.04f,wood);Box(bench,0,1.56f,.44f,2.55f,1.12f,.09f,darkMetal);
        for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)Box(bench,1.12f*j,.47f,k*.38f,.16f,.94f,.16f,tin);
        for(int i=-4;i<=4;i++){
            Box(bench,i*.25f,1.58f,.33f,.068f,.42f,.08f,"b89974",i*4);
            Box(bench,i*.25f,1.82f,.33f,i%2==0?.23f:.1f,.12f,.11f,i%2==0?tin:paint);
        }
        Box(bench,0,2.19f,.31f,2.66f,.15f,.31f,paint);Box(bench,0,2.12f,.22f,2.07f,.068f,.19f,bulb);
        Striped(bench,Pt(0,.92f,-.53f),2.5f);
        Box(bench,0,2.47f,.395f,2.552f,.411f,.13f,darkMetal);
        Structures.DepotLabel(bench,Pt(0,2.48f,.292f),"ВЕРСТАК",.272f,"!ffc656");
        for(int i=-1;i<=1;i+=2){
            Box(bench,i*1.065f,1.91f,.494f,.117f,1.38f,.152f,wood);
            Box(bench,i*.817f,1.211f,.174f,.29f,.328f,.221f,i<0?tin:"ba412e");
        }
        bench.Make(shop,"Слесарная");Solid(shop,Pt(0,.61f,0),Pt(2.6f,1.22f,1.04f));
        var sparks=new Geo();
        for(int n=0;n<8;n++){
            var p=Pt(3+.51f*Mathf.Cos(n),1.5f,2+.4f*Mathf.Sin(n));
            sparks.Tri(p,p+up*(.25f+n*.072f)+V.right*.11f,p+V.right*.07f,n%2==0?"!ea4320":"!ff9c2a");
        }
        brokenMotor=sparks.Make(scene,"Замыкание");
        var batteries=new Geo();
        for(int j=0;j<3;j++){
            Box(batteries,4.47f,.29f,1.49f+j*.52f,.67f,.55f,.49f,darkMetal);
            Box(batteries,4.47f,.48f,1.49f+j*.52f,.71f,.108f,.514f,paint);
            Box(batteries,4.12f,.3f,1.49f+j*.52f,.046f,.075f,.26f,"!88ee54");
        }
        bank=batteries.Make(scene,"Резерв");bank.position=up*.12f;
        var lamp=new Geo();
        lamp.Rod(Pt(2.62f,0,6),Pt(2.62f,3.8f,6),.136f,.09f,tin);
        for(int i=0;i<6;i++)lamp.Rod(Pt(2.62f,3.45f+i*.17f,6),Pt(2.62f,3.55f+i*.17f,6),.34f,.34f,(i&1)==0?darkMetal:"!5feeec");
        arc=lamp.Make(scene,"Дуговая лампа");
        BuildWork(scene);
        for(int i=0;i<evidence.Length;i++)evidence[i]=TrailArt.Build(scene,i);
    }
    void BuildWork(Transform scene){
        var feed=new Geo();feed.Rod(V.zero,V.right*4.55f,.344f,.322f,wood,11);
        feed.Rod(V.right*4.55f,V.right*4.578f,.32f,.326f,"d5a862",11);
        logFeed=feed.Make(scene,"Бревно");
        var bundle=new Geo();
        HandProps.Bundle(bundle,up*.266f,1);
        cutBoards=bundle.Make(scene,"Распил");cutBoards.position=District.Sites[0]+Pt(-3.86f,1.46f,1.89f);
        for(int n=0;n<8;n++){
            var g=new Geo();
            if(n==5||n==6){
                var support=new Geo();Box(support,0,.73f,0,.32f,1.46f,.28f,tin);
                var post=support.Make(scene,"Стойка затвора");post.position=Contract.Machine(n);
                for(int k=0;k<12;k++){
                    var a=Q.Euler(0,0,k*30)*V.right*.49f;
                    var b=Q.Euler(0,0,(k+1)*30)*V.right*.49f;
                    var mid=Pt(0,0,-.22f);
                    g.Rod(mid+a,mid+b,.063f,.063f,"c3361b",6);
                    if(k%3==0)g.Bar(mid,mid+a,.068f,.07f,"c3361b");
                }
            }else if(n==1||n==7){
                var pedestal=new Geo();
                Box(pedestal,0,.319f,0,.64f,.638f,.472f,darkMetal);
                Box(pedestal,0,.655f,0,.78f,.073f,.558f,tin);
                if(n==7){
                    Box(pedestal,0,.89f,.267f,.83f,.5f,.088f,darkMetal);
                    for(int k=-1;k<=1;k+=2){
                        Box(pedestal,.406f*k,.767f,0,.058f,.156f,.494f,paint);
                        Box(pedestal,.269f*k,1.126f,.193f,.062f,.068f,.128f,copper);
                    }
                    Striped(pedestal,Pt(0,.553f,-.243f),.544f);
                    Box(pedestal,0,.345f,-.244f,.402f,.118f,.029f,tin);
                    for(int k=-1;k<=1;k++)Box(pedestal,k*.104f,.345f,-.262f,.061f,.063f,.015f,bulb);
                }
                var caseBase=pedestal.Make(scene,n==7?"Гнездо резерва":"Стойка аккумулятора");
                caseBase.position=Contract.Machine(n);
                var load=HandProps.Create(scene,HandProps.Item.Battery);
                load.localScale=V.one*Contract.BatteryScale;load.position=Contract.Machine(n)+up*Contract.BatteryHeight;
                projects[n]=load;continue;
            }else if(n==2){
                Outposts.Mineral(g,V.zero,1.07f);
            }else if(n==4){
                for(int j=-1;j<=1;j++){
                    var p=Pt(j*.27f,.86f,0);
                    g.Rod(p,p+up*(.56f-.14f*j),.137f,.14f,n==4?"!41e0cf":"!d788f0",6);
                    Box(g,p.x,.92f,0,.29f,.181f,.29f,tin);
                }
            }else{
                Box(g,0,.492f,0,.73f,.984f,.51f,darkMetal);
                Box(g,0,.88f,0,.77f,.19f,.54f,paint);
                Box(g,0,.68f,-.247f,.55f,.15f,.08f,"!93ea83");
                for(int k=-1;k<=1;k+=2)Box(g,.22f*k,1.07f,0,.1f,.21f,.12f,tin);
                if(n==3)g.Rod(Pt(.18f,.91f,0),Pt(.34f,2.37f,0),.028f,.018f,tin,6);
            }
            projects[n]=g.Make(scene,"Оснастка");projects[n].position=Contract.Machine(n)+(n==5||n==6?up*1.34f:V.zero);
        }
        for(int site=0;site<6;site++){
            var house=Piece("Архив",scene);house.position=District.Sites[site]+Pt(24.6f,0,-20);
            var g=new Geo();
            void Wall(float x,float z,float w,float d){
                Box(g,x,1.67f,z,w,3.45f,d,"48444a");
                Solid(house,Pt(x,1.67f,z),Pt(w,3.45f,d));
            }
            Wall(0,3.16f,6.3f,.21f);
            for(int j=-1;j<=1;j+=2){
                Wall(3.1f*j,0,.21f,6.34f);Wall(2.12f*j,-3.1f,2.15f,.21f);
                for(int k=0;k<6;k++){
                    Box(g,3.205f*j,1.4f,k-2.5f,.09f,3.37f,.136f,tin);
                    Box(g,j*2.12f,.24f+k*.51f,-3.22f,2.06f,.46f,.083f,k==3?"b97930":"626364");
                }
                for(int n=0;n<4;n++){
                    Box(g,j*2.58f,.25f+n*.66f,1.2f,.74f,.088f,3.4f,tin);
                    for(int k=0;k<4;k++)Box(g,j*2.58f,.52f+n*.66f,.08f+k*.74f,.52f,.446f,.58f,(k+n)%2==0?wood:"69513d");
                }
            }
            Box(g,0,3.42f,0,6.8f,.226f,6.97f,tin);Box(g,0,2.98f,-3.1f,2.14f,.8f,.23f,darkMetal);
            Striped(g,Pt(0,2.67f,-3.29f),2.36f);
            Box(g,0,3.05f,-3.29f,1.34f,.12f,.21f,bulb);
            Box(g,0,3.17f,0,1.85f,.077f,.42f,bulb);
            Box(g,0,.52f,2,1.72f,1.04f,.876f,darkMetal);g.Make(house,"Склад");
            var door=new Geo();
            for(int j=0;j<10;j++)Box(door,0,.126f+j*.263f,-3.1f,2.115f,.245f,.222f,j==4?paint:tin);
            Box(door,.76f,1.3f,-3.29f,.34f,.466f,.195f,darkMetal);
            Box(door,.76f,1.37f,-3.391f,.16f,.06f,.068f,"!ee3437");
            shedDoors[site]=door.Make(house,"Замок");Solid(shedDoors[site],Pt(0,1.31f,-3.1f),Pt(2.15f,2.62f,.22f));
            var safe=new Geo();Box(safe,0,1.07f,2,1.76f,.19f,.94f,paint);
            Box(safe,0,.94f,1.52f,.66f,.09f,.082f,"!a5e55b");
            vault[site]=safe.Make(house,"Тайник");
        }
    }
    void UpdateDetail(bool title,float dt){
        for(int i=0;i<4;i++){
            int hp=title?0:game.gates[i];
            Active(gatesRig[i],hp>0&&!game.open[i]);
            Active(rubble[i],!title&&game.ruin[i]);Active(snare[i],!title&&game.traps[i]);
            for(int j=0;j<3;j++)Active(layers[i,j],j<hp);
        }
        Active(brokenMotor,!title&&game.broken);
        if(!title&&game.broken)brokenMotor.localScale=Pt(1,.87f+.22f*Mathf.Sin(Time.time*26),1);
        Active(arc,!title&&game.rig);Active(bank,!title&&(game.cell||game.backup>0));
        for(int i=0;i<6;i++){
            Active(shedDoors[i],title||!game.Unlocked(i));Active(vault[i],title||!game.Emptied(i));
        }
        float cycle=title||game.sawTime==0?0:1-game.sawTime/9;
        // Crop the log behind the blade as the cut boards move onto the outrun.
        // Both bottom faces sit on the same row of rollers.
        float edge=-11.87f+6.04f*cycle;
        float remains=Mathf.Clamp01((-6.012f-edge)/4.55f);
        float boardsOut=title?0:game.sawReady?1:Mathf.InverseLerp(.211f,.975f,cycle);
        logFeed.position=District.Sites[0]+Pt(edge,1.701f,1.81f);
        logFeed.localScale=Pt(Mathf.Max(.001f,remains),1,1);
        Active(logFeed,(title||!game.sawReady)&&remains>.009f);
        Active(cutBoards,boardsOut>.01f&&!game.Transferred(8));
        cutBoards.position=District.Sites[0]+Pt(-5.96f+1.775f*boardsOut,1.43f,1.89f);
        cutBoards.localScale=Pt(Mathf.Max(.001f,boardsOut),1,1);
        for(int i=0;i<8;i++){
            int site=Contract.Area(i);
            bool show=title||!game.Perk(site)||i==0;
            if(!title&&i==1&&(game.courier>=0||game.Transferred(1)))show=false;
            if(i==7)show=!title&&(game.Perk(1)||game.Transferred(7));
            Active(projects[i],show);
        }
        if(!title)for(int j=5;j<=6;j++){
            float phase=(game.wheels&(1<<(j-5)))!=0?1:0;
            foreach(var p in game.crew)if(p!=null&&p.task==game.FirstMachine+j)
                phase=Mathf.Max(phase,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.17f,.82f,p.progress/game.Duration(p.task))));
            projects[j].localRotation=Q.Euler(0,0,phase*186);
        }
        for(int i=0;i<evidence.Length;i++)Active(evidence[i],title||!game.Searched(i));
    }
}
