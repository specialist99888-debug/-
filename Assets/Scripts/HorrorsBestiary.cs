using UnityEngine;
using V = UnityEngine.Vector3;

using static ShiftArt;

public sealed partial class Contract
{
    sealed partial class HorrorPuppet
    {
        // Familiar safety tape and hard hat, but no face or call sign. On a
        // lunge the folded claws extend and the empty visor splits at the jaw.
        void Mimic()
        {
            Geo g=new();
            g.Ball(-Y*.19f,new V(.293f,.343f,.237f),Orange,12);
            g.Rod(-Y*.39f,Y*.014f,.25f,.281f,Rust,12);
            g.Rod(-Y*.325f,-Y*.26f,.279f,.298f,Tape,12);
            g.Rod(-Y*.45f,-Y*.39f,.263f,.269f,Leather,12);
            // The borrowed collar is split from the inside. A dark tether
            // under the jaw keeps the skull attached during the forward lunge.
            g.Rod(Y*.04f,Y*.43f+Z*.112f,.168f,.12f,Tar,9);
            g.Rod(Y*.11f,Y*.212f,.264f,.207f,Leather,9);
            for(int j=-4;j<=4;j++){
                float f=j*.59f;
                V tip=new V(Mathf.Sin(f),0,Mathf.Cos(f));
                V side=new V(tip.z,0,-tip.x);
                Lock(g,tip*.197f+Y*.06f,tip*.255f+Y*(.171f+.044f*(j%3)),side*.068f,tip*.053f,Rust,Ink);
            }
            Press(g,new V(0,-.165f,-.265f),new V(.55f,.588f,.279f),.055f,Leather,Ink);
            g.Rod(new V(-.3f,.11f,-.31f),new V(.3f,.11f,-.31f),.1f,.1f,"945e3e",10);
            Press(g,new V(.102f,-.108f,.241f),new V(.143f,.217f,.083f),.018f,Iron,Ink);
            g.Box(new V(.101f,-.073f,.284f),new V(.115f,.047f,.012f),Aqua);
            g.Rod(new V(.15f,.003f,.245f),new V(.23f,.27f,.262f),.012f,.008f,Ink,5);
            for(int j=0;j<4;j++)g.Box(new V(.1f,-.112f-.022f*j,.284f),new V(.087f,.011f,.013f),Ink);
            for(int i=-1;i<=1;i+=2){
                g.Bar(new V(.176f*i,-.37f,.215f),new V(.204f*i,.069f,.169f),.057f,.043f,Leather);
                g.Box(new V(.184f*i,-.202f,.241f),new V(.07f,.063f,.027f),Safety);
                g.Box(new V(.184f*i,-.202f,.258f),new V(.049f,.035f,.009f),Ink);
                V cut=new V(-.136f,.058f,.185f);
                for(int j=0;j<4;j++){
                    V end=cut+new V(.035f*i,-.082f-j*.015f,.033f-.011f*j);
                    g.Rod(cut,end,.031f,.008f,j==3?"5b201e":Tar,4);cut=end;
                }
                g.Ball(new V(.263f*i,.002f,.025f),new V(.119f,.14f,.155f),Rust,8,4);
                for(int j=0;j<3;j++){
                    V sh=new V(i*(.229f+j*.029f),.081f-.095f*j,-.04f);
                    Bough(g,sh,sh+new V(i*.033f,.11f,-.127f),sh+new V(i*.179f,.195f,-.343f+j*.066f),.042f);
                }
            }
            g.Make(torso,"Recovered uniform");

            g=new Geo();
            g.Ball(V.zero,new V(.275f,.28f,.237f),Tar,11,7);
            g.Ball(Z*.126f,new V(.233f,.166f,.18f),"07080e",11,6);
            g.Ball(Y*.155f,new V(.298f,.22f,.28f),"c08326",12);
            g.Rod(new V(0,.274f,-.175f),new V(0,.238f,.251f),.094f,.08f,"99601f",8);
            for(int k=-1;k<=1;k+=2){
                V rim=Y*.079f+Z*.298f;
                V side=rim+X*.209f*k+Y*.009f-Z*.094f;
                g.Rod(side,rim,.033f,.021f,Leather,6);
                g.Rod(side,side-X*.08f*k+Y*.141f,.017f,.012f,Ink,4);
                for(int j=0;j<4;j++){
                    V v=new V(k*(.195f+.018f*j),-.032f,.181f-.062f*j);
                    var end=v+new V(.034f*k,-.338f-.071f*((k+j+2)%3),-.048f);
                    Lock(g,v,end,Z*.044f,X*.017f*k,j%2==0?Ash:Tar,Tar);
                }
            }
            g.Ball(Y*.115f+Z*.057f,new V(.331f,.039f,.354f),"de941c",14);
            g.Rod(Y*.164f+Z*.251f,Y*.164f+Z*.315f,.081f,.077f,Ink,9);
            g.Rod(Y*.164f+Z*.315f,Y*.164f+Z*.32f,.059f,.059f,"6b655a",9);
            g.Rod(new V(-.031f,.209f,.323f),new V(.026f,.113f,.323f),.014f,.004f,Tar,4);
            g.Ball(new V(0,-.015f,.281f),new V(.196f,.06f,.031f),"401721",9,4);
            var chin=new Geo();
            chin.Ball(new V(0,-.049f,.126f),new V(.214f,.12f,.152f),Tar,11,6);
            chin.Ball(new V(0,.008f,.134f),new V(.184f,.086f,.124f),"551823",9,5);
            for(int j=0;j<7;j++){
                V tear=new V(-.159f+j*.053f,-.061f,.161f-.009f*(j%3));
                g.Rod(tear,tear-Y*(.128f+.097f*(j%3))+Z*.016f,.038f,0,j%3==0?"62202b":Ink,5);
            }
            for(int j=-3;j<=3;j++){
                V a=new V(j*.052f,.015f,.304f-.006f*j*j);
                g.Rod(a,a-Y*(.085f+.015f*(j%3))+Z*.016f,.023f,0,Pale,5);
                V b=new V(j*.048f,-.022f,.264f-.004f*j*j);
                chin.Rod(b,b+Y*(.105f+.035f*(j%2)),.019f,0,Pale,5);
                if(j%2==0)chin.Rod(b-Y*.054f,b-Y*(.24f+.04f*j),.018f,0,Tar,5);
            }
            g.Make(head,"Borrowed helmet");
            jaw=chin.Make(head,"False voice");jaw.localPosition=new V(0,-.107f,.037f);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                g=new Geo();
                g.Rod(V.zero,-Y*.45f,.114f,.091f,Orange);
                g.Rod(-Y*.236f,-Y*.308f,.118f,.116f,Tape);
                g.Ball(-Y*.447f,new V(.113f,.124f,.097f),Ink);
                for(int j=0;j<5;j++){
                    float a=j*Mathf.PI*.4f;
                    V seam=new V(.094f*Mathf.Cos(a),-.31f,.098f*Mathf.Sin(a));
                    Lock(g,seam,seam+new V(.046f*s,-.106f-.027f*(j%3),-.038f),
                        new V(-seam.z,0,seam.x)*.46f, X*.022f*s,Rust,Leather);
                }
                arms[i]=g.Make(torso,"Sleeve");arms[i].localPosition=new V(.293f*s,-.073f,0);
                g=new Geo();
                for(int j=-2;j<=2;j++){
                    V joint=new V(.099f*j,-.359f-.036f*(j%2),.04f*j);
                    Finger(g,new V(.039f*j,0,0),joint,
                        joint+new V(-.039f*s,-.298f+.019f*j*j,.184f),.052f,Tar);
                }
                tips[i]=g.Make(arms[i],"Folded fingers");tips[i].localPosition=-Y*.528f;
                g=new Geo();
                g.Rod(V.zero,-Y*.512f,.139f,.108f,Orange);
                g.Rod(-Y*.318f,-Y*.386f,.129f,.133f,Tape);
                g.Rod(-Y*.437f,-Y*.603f,.135f,.14f,Leather);
                Press(g,new V(0,-.578f,.071f),new V(.273f,.178f,.394f),.054f,Ink,Leather);
                feet[i]=g.Make(torso,"Boot");feet[i].localPosition=new V(.145f*s,-.449f,0);
            }
        }

        void Rattle()
        {
            // A blind, slate-plated runner. The pinnae rattle and split just
            // before a dash; no eye sockets or lights to suggest it can see.
            const string shell="847467", exposed="9d3e2b", flesh="5f2626";
            Geo g=new();
            g.Ball(V.zero,new V(.498f,.415f,.985f),Ash,12,7);
            g.Ball(Y*.128f+Z*.298f,new V(.562f,.514f,.632f),Tar,11,7);
            g.Rod(-Z*.674f,Z*.52f,.28f,.42f,flesh,9);
            for(int j=0;j<8;j++){
                float taper=1-j*.079f;
                V p=new V(0,.63f-.042f*j,.56f-j*.182f);
                g.Rod(p-Y*.05f,p+Y*.29f*taper-Z*.172f,.094f*taper,0,Pale,5);
                for(int s=-1;s<=1;s+=2){
                    V side=p+new V(s*.54f*taper,-.245f,-.044f);
                    V keel=side+new V(-s*.214f,-.535f*taper,.083f);
                    g.Rod(p,side,.109f*taper,.071f,shell,6);
                    g.Rod(side,keel,.09f,.033f,shell,6);
                    g.Rod(side+X*.043f*s,side+new V(.057f*s,-.22f,-.056f),.034f,0,exposed,4);
                    Lock(g,p-Y*.043f,side-Z*.29f,Z*.16f,Y*.085f,shell,Iron);
                }
            }
            g.Make(torso,"Stripped ribs");
            g=new Geo();
            V last=V.zero;
            for(int j=1;j<=6;j++){
                V a=new V(.11f*Mathf.Sin(j),.13f*j-.02f*j*j,-.23f*j);
                g.Rod(last,a,.128f-j*.017f,.11f-j*.017f,j%2==0?Iron:Tar,6);
                if(j>=4)g.Rod(a,a+Y*.14f-Z*.069f,.044f,0,Pale,4);
                last=a;
            }
            tail=g.Make(torso,"Spine tail");tail.localPosition=-Z*.74f;
            head.localPosition=new V(0,.243f,.711f);
            g=new Geo();var lower=new Geo();
            g.Ball(V.zero,new V(.433f,.382f,.41f),flesh,10,7);
            g.Ball(Z*.207f+Y*.127f,new V(.412f,.348f,.499f),"998677",10,6);
            // Chipped bone plates follow the brow, leaving an empty slit above
            // the hinge. Keep this blind animal's paired listening fans lateral.
            for(int sign=-1;sign<=1;sign+=2){
                V cut=new V(.04f*sign,.421f,.417f);
                for(int j=0;j<4;j++){
                    V end=new V(sign*(.114f+.032f*j-.052f*(j%2)),.36f-j*.073f,.578f+j*.048f-.016f*j*j);
                    g.Rod(cut,end,.019f,.009f,Tar,5);cut=end;
                    V ridge=new V(sign*(.072f+j*.068f),.328f-.052f*j,.56f-j*.124f);
                    Lock(g,ridge,ridge+new V(.166f*sign,.163f,-.497f),Y*.062f,X*sign*.092f,shell,"56454b");
                }
                V hinge=new V(.312f*sign,-.127f,.358f);
                for(int j=0;j<3;j++){
                    var joint=hinge+new V(.028f*sign,.061f*j,-.106f*j);
                    Finger(g,joint,joint+new V(.126f*sign,-.11f,-.013f),joint+new V(.084f*sign,-.362f,.119f),.081f,Iron);
                }
            }
            g.Ball(Z*.348f-Y*.044f,new V(.412f,.201f,.465f),Tar,11,6);
            lower.Ball(Z*.28f-Y*.101f,new V(.376f,.174f,.474f),flesh);
            lower.Ball(Z*.321f-Y*.044f,new V(.351f,.096f,.44f),Tar,9,5);
            lower.Ball(Z*.3f+Y*.012f,new V(.205f,.087f,.298f),exposed,7,5);
            for(int i=-5;i<=5;i++){
                float u=i/5f;
                V tooth=new V(u*.335f,-.126f,.779f-u*u*.346f);
                g.Rod(tooth,tooth+new V(-u*.049f,-(i%2==0?.21f:.14f),.006f),.047f,0,Pale,5);
                V fang=new V(.307f*u,-.08f,.741f-.36f*u*u);
                lower.Rod(fang,fang+new V(-.038f*u,i%2==0?.209f:.29f,.02f),.053f,0,Pale,5);
            }
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                for(int j=0;j<4;j++){
                    V a=new V(s*.331f,.11f+j*.059f,.445f-j*.079f);
                    g.Rod(a,a+new V(s*.091f,.123f,-.048f),.044f,.017f,Iron,5);
                    Lock(g,a,a+new V(.16f*s,-.28f,-.093f),Z*.04f,X*s*.074f,shell,Ash);
                }
                V brow=new V(s*.234f,.079f,.672f);
                g.Rod(brow,new V(s*.379f,.133f,.382f),.077f,.102f,Iron,6);
                g.Rod(brow,brow+new V(-.141f*s,-.041f,.058f),.055f,.031f,Tar,5);
                Geo ear=new Geo();
                for(int k=0;k<6;k++){
                    V a=new V((.285f+.034f*k)*s,.425f-.111f*k,-.043f*k);
                    V b=new V((.541f+.099f*Mathf.Sin(.84f*k))*s,.657f-.163f*k,-.133f*k);
                    ear.Tri(V.zero,a,b,exposed);
                    if(k>0)ear.Tri(V.zero,b,b+new V(-.058f*s,.114f,.15f),flesh);
                    ear.Rod(V.zero,b,.055f,.015f,k%2==0?Pale:Iron,5);
                    ear.Rod(b*.42f,b*.56f,.039f,.028f,Amber,4);
                }
                tips[i]=ear.Make(head,"Listening fan");tips[i].localPosition=new V(.298f*s,.156f,.04f);
            }
            g.Make(head,"Blind skull");
            jaw=lower.Make(head,"Snapping hinge");jaw.localPosition=new V(0,-.256f,.026f);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                for(int j=0;j<2;j++){
                    float a=j==0?1:-1;
                    V elbow=new V(.25f*s,-.422f,-a*.275f),toe=new V(.17f*s,-.91f,a*.239f);
                    g=new Geo();
                    g.Rod(V.zero,elbow,.194f,.112f,Ash,8);
                    g.Rod(elbow,toe,.113f,.076f,Tar,7);
                    g.Ball(elbow,new V(.134f,.119f,.129f),shell,7,4);
                    g.Rod(elbow+X*.105f*s,toe+X*.058f*s,.05f,.033f,shell,5);
                    for(int k=-1;k<=1;k++)Finger(g,toe,toe+new V(.075f*k,.023f,.159f),toe+new V(k*.09f,-.056f,.262f),.057f,Iron);
                    Transform leg=g.Make(torso,"Talon");
                    leg.localPosition=new V(.281f*s,.059f,.492f*a);
                    if(j==0)arms[i]=leg;else feet[i]=leg;
                }
            }
        }

        // Brass pressure suit, sealed with black tar. Hook lunges forward out
        // of a wet sleeve. The ripple sits on the pool plane even during dives.
        void Drowned()
        {
            const string brass="956135", lead="394343", hide="1b302c", glass="08111b", reed="394934";
            Geo g=new();
            g.Ball(V.zero,new V(.512f,.646f,.37f),hide,11,7);
            g.Rod(-Y*.49f,Y*.317f,.34f,.489f,hide,10);
            g.Rod(-Y*.451f,-Y*.34f,.399f,.407f,Iron,9);
            g.Box(Z*.393f-Y*.384f,new V(.259f,.122f,.062f),brass);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;
                V radial=new V(Mathf.Cos(a),0,Mathf.Sin(a)),side=new V(-radial.z,0,radial.x);
                V top=radial*.327f-Y*.286f;
                Lock(g,top,radial*.443f-Y*(.73f+.07f*(i%4)),side*.134f,radial*.08f,hide,Tar);
                if(i%2==0)g.Rod(top+radial*.035f,top+Y*.403f,.021f,.017f,lead,5);
            }
            g.Box(Z*.405f+Y*.072f,new V(.39f,.313f,.156f),Rusted);
            for(int s=-1;s<=1;s+=2){
                V belt=new V(s*.242f,-.34f,.23f);
                g.Bar(belt,new V(s*.307f,.361f,.322f),.097f,.058f,Leather);
                g.Box(belt+Y*.091f+Z*.053f,new V(.12f,.09f,.074f),brass);
                for(int j=0;j<7;j++){
                    V seam=new V(s*(.19f+.057f*j),.421f,.222f+.061f*(j%3));
                    var end=seam+new V(-s*.076f,-.308f-.137f*((j+s+6)%4),.088f);
                    Lock(g,seam,end,X*.057f,Z*.041f,j%2==0?reed:Tar,hide);
                }
            }
            for(int j=-2;j<=2;j++)
                g.Box(new V(.059f*j,.077f,.485f),new V(.038f,.226f,.034f),j==0?Aqua:Tar);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                V tank=-Z*.375f+X*.245f*s;
                g.Rod(tank-Y*.348f,tank+Y*.486f,.13f,.145f,Rusted,9);
                g.Rod(tank+Y*.464f,tank+Y*.61f,.151f,.049f,brass,8);
                V hose=tank+Y*.589f;
                for(int j=1;j<=9;j++){
                    V next=tank+new V(s*.28f*Mathf.Sin(j*.372f),.54f+.25f*Mathf.Sin(j*.4f),.072f*j);
                    g.Rod(hose,next,.059f,.058f,j%2==0?Ash:Tar,7);
                    hose=next;
                }
            }
            g.Make(torso,"Ballast and tanks");
            head.localPosition=new V(0,.777f,.114f);
            g=new Geo();
            g.Ball(V.zero,new V(.448f,.46f,.438f),Rusted,12,8);
            g.Rod(-Y*.429f,-Y*.313f,.445f,.445f,brass,12);
            g.Rod(Z*.187f,Z*.446f,.41f,.378f,brass,14);
            g.Rod(Z*.438f,Z*.469f,.328f,.328f,glass,14);
            for(int j=0;j<12;j++){
                float a=j*Mathf.PI/6;
                V n=new V(Mathf.Cos(a),Mathf.Sin(a),0);
                g.Rod(n*.35f+Z*.443f,n*.35f+Z*.488f,.025f,.02f,Iron,6);
            }
            for(int i=-1;i<=1;i+=2){
                // The left port is flooded. Only one lamp still burns.
                if(i==1){
                    V bright=new V(.095f,.061f,.478f);
                    g.Ball(bright,new V(.093f,.092f,.018f),"174544",9,5);
                    g.Ball(bright,new V(.057f,.064f,.021f),Aqua,9,5);
                    g.Ball(bright+Z*.02f,new V(.018f,.053f,.009f),Tar,7,4);
                    g.Rod(bright-X*.043f,bright-X*.177f-Y*.127f,.013f,0,"499888",5);
                }else{
                    V fracture=new V(-.112f,-.011f,.474f);
                    for(int j=0;j<7;j++){
                        float f=.76f*j;
                        V split=fracture+new V(.065f*Mathf.Cos(f),.113f*Mathf.Sin(f),0);
                        g.Rod(fracture,split,.014f,.009f,"427273",4);
                        g.Rod(split,split+new V(.148f*Mathf.Cos(f+.25f),.18f*Mathf.Sin(f-.11f),0),.009f,0,"2f5555",4);
                    }
                }
                for(int j=0;j<5;j++){
                    V a=new V(i*(.05f+.047f*j),-.117f-.016f*(j%3),.473f);
                    g.Rod(a,a+new V(-i*.043f,-.143f+.011f*j,.013f),.026f,0,j%2==0?"858573":Iron,5);
                }
                g.Rod(new V(i*.32f,0,0),new V(i*.531f,0,0),.146f,.136f,brass,8);
            }
            for(int j=-1;j<=1;j++){
                float x=j*.229f,t=.33f-j*j*.091f;
                g.Rod(X*x-Y*t+Z*.492f,X*x+Y*t+Z*.492f,.018f,.018f,Iron,6);
            }
            g.Rod(new V(-.32f,-.055f,.488f),new V(.32f,-.055f,.488f),.018f,.018f,Iron,6);
            for(int j=0;j<8;j++){
                float x=.212f+j*.042f,y=.37f-j*.045f;
                V a=new V(x,y,.173f+.055f*(j%3)),b=a+new V(.112f,-.421f-.078f*(j%5),.179f);
                Lock(g,a,b,X*.059f,Z*.086f,reed,hide);
            }
            g.Make(head,"Pitted brass helmet");
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                g=new Geo();
                V elbow=new V(.148f*s,-.509f,-.125f),palm=new V(.093f*s,-.984f,.127f);
                g.Ball(V.zero,V.one*.239f,lead,8,5);
                g.Rod(V.zero,elbow,.181f,.129f,hide,8);
                g.Rod(elbow,palm,.157f,.093f,hide,7);
                g.Rod(V.Lerp(elbow,palm,.631f),V.Lerp(elbow,palm,.861f),.129f,.115f,brass,8);
                g.Ball(palm,new V(.136f,.155f,.132f),Tar,8,5);
                for(int j=-1;j<=2;j++)
                    Finger(g,palm+Z*.048f*j,palm-Y*.174f+Z*.064f*j,palm+new V(-s*.082f,-.309f,.065f*j+.074f),.048f,hide);
                arms[i]=g.Make(torso,"Diver arm");arms[i].localPosition=new V(.464f*s,.327f,0);
                g=new Geo();
                g.Rod(V.zero,-Y*.65f,.157f,.101f,hide);
                g.Box(-Y*.641f+Z*.079f,new V(.258f,.135f,.436f),Iron);
                feet[i]=g.Make(torso,"Lead boot");feet[i].localPosition=new V(.198f*s,-.414f,0);
            }
            g=new Geo();
            V link=new V(.13f,-.93f,.191f);
            g.Rod(link,link-Y*.431f,.039f,.039f,Iron,7);
            for(int j=0;j<5;j++)g.Ball(link-Y*(.091f*j),new V(.064f,.038f,.051f),brass,6,3);
            V start=link-Y*.401f;
            for(int j=1;j<=8;j++){
                float a=j*.472f;
                V end=link+new V(.183f*(Mathf.Cos(a)-1),-.401f-.174f*Mathf.Sin(a),0);
                g.Rod(start,end,.057f,.055f,j<6?Iron:Pale,7);start=end;
            }
            g.Rod(start,start+new V(.138f,.091f,0),.066f,0,Pale,6);
            hook=g.Make(arms[0],"Gaff");
            g=new Geo();
            g.Rod(V.zero,-Y*1.86f,.028f,.028f,Iron,6);
            for(int j=0;j<15;j++)g.Ball(-Y*(.124f*j),new V(.044f,.054f,.041f),j%2==0?Rusted:lead,6,3);
            chain=g.Make(arms[0],"Chain");chain.localPosition=link;
            g=new Geo();
            for(int ring=0;ring<2;ring++)
                for(int j=0;j<26;j++){
                    if((j+ring)%4==1)continue;
                    float a=j*Mathf.PI/13,r=.708f+.442f*ring;
                    V radial=new V(Mathf.Cos(a),0,Mathf.Sin(a)),next=new V(Mathf.Cos(a+.24f),0,Mathf.Sin(a+.24f));
                    g.Quad(radial*r,radial*(r+.048f),next*(r+.024f),next*r,j%7==0?Aqua:"70a698");
                }
            wake=g.Make(root,"Wake");
        }

        // Four independent, ribbed wings with broken hems, false eyes on the
        // upper pair and long forked swallowtails trailing the lower pair.
        void Moth()
        {
            const string velvet="241937", dust="674470", vein="c6a592", core="!ba64ff";
            Geo g=new();
            g.Ball(V.zero,new V(.224f,.34f,.234f),velvet,9,6);
            for(int j=0;j<7;j++){
                V a=new V(0,-.226f-j*.101f,-.084f*j);
                g.Ball(a,new V(.176f-.014f*j,.131f,.123f),j%2==0?dust:Tar,9,4);
                g.Ball(a+Z*.124f,new V(.068f,.047f,.051f),core,7,4);
            }
            for(int k=-1;k<=1;k+=2)
                for(int j=0;j<3;j++){
                    V a=new V(.148f*k,.07f-.111f*j,.13f);
                    V b=a+new V((.186f+.032f*j)*k,-.188f,.152f);
                    Finger(g,a,b,b+new V(-k*.137f,-.193f,.19f-.046f*j),.052f,Tar);
                }
            g.Make(torso,"Chrysalis");
            head.localPosition=new V(0,.203f,.121f);
            g=new Geo();g.Ball(V.zero,V.one*.213f,Iron,9,6);
            for(int s=-1;s<=1;s+=2){
                V a=new V(.157f*s,.038f,.136f);
                g.Ball(a,new V(.128f,.161f,.115f),Tar,8,6);
                g.Ball(a+Z*.062f,new V(.094f,.144f,.068f),"51294d",9,5);
                g.Ball(a+Z*.095f,new V(.057f,.114f,.061f),core,7,5);
                g.Ball(a+Z*.131f,new V(.022f,.088f,.037f),Ink,7,4);
                for(int j=0;j<6;j++){
                    float f=j*1.024f;
                    V point=a+new V(.087f*Mathf.Cos(f),.134f*Mathf.Sin(f),.078f);
                    g.Ball(point,V.one*(j==2?.025f:.017f),j==2?Yellow:core,6,3);
                }
                for(int j=0;j<4;j++){
                    V root=new V(.084f*s,-.051f,.192f-.056f*j);
                    V joint=root+new V(s*(.023f+.025f*j),-.147f,.128f);
                    Finger(g,root,joint,joint+new V(-s*(.074f+.025f*j),-.181f-.034f*(j%2),.061f),.028f,vein);
                }
                V feeler=new V(.372f*s,.517f,-.159f);
                g.Rod(a,feeler,.031f,.013f,vein,6);
                for(int j=0;j<6;j++){
                    V b=V.Lerp(a,feeler,.39f+j*.103f);
                    g.Rod(b,b+new V(s*.127f,.031f,-.032f),.015f,0,vein,4);
                }
                Finger(g,a,a-Y*.186f,a+new V(-.141f*s,-.286f,.207f),.049f,Ash);
            }
            g.Make(head,"Compound eyes");
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                for(int k=0;k<2;k++){
                    V[] contour=k==0?
                        new V[]{new(.27f,.42f,0),new(.67f,.81f,0),new(1.34f,.98f,0),new(1.62f,.72f,0),new(1.31f,.66f,0),new(1.48f,.51f,0),new(1.15f,.46f,0),new(1.22f,.28f,0),new(1.01f,.31f,0),new(.82f,.06f,0),new(.36f,-.09f,0)}:
                        new V[]{new(.49f,.11f,0),new(.92f,.12f,0),new(1.29f,-.18f,0),new(.89f,-.19f,0),new(1.02f,-.47f,0),new(.86f,-.42f,0),new(.89f,-1.35f,0),new(.54f,-.629f,0),new(.27f,-.83f,0),new(.18f,-.401f,0)};
                    g=new Geo();
                    for(int j=1;j<contour.Length;j++){
                        V a=contour[j-1],b=contour[j];a.x*=s;b.x*=s;
                        g.Tri(V.zero,a,b,j%2==0?velvet:Ash);
                        g.Quad(a*.76f+Z*.007f,b*.76f+Z*.007f,b*.906f+Z*.007f,a*.906f+Z*.007f,dust);
                        g.Rod(V.zero,a,.021f,.009f,Iron,4);
                        g.Rod(a,b,.012f,.008f,vein,4);
                    }
                    V mark=k==0?new V(.806f*s,.511f,.023f):new V(.611f*s,-.231f,.023f);
                    float radius=k==0?.21f:.136f;
                    g.Ball(mark,new V(radius,radius,.026f),vein,10,4);
                    g.Ball(mark+Z*.018f,new V(radius*.9f,radius*.9f,.026f),Tar,10,4);
                    g.Ball(mark+Z*.034f,new V(radius*.52f,radius*.71f,.021f),core,9,4);
                    g.Ball(mark+Z*.053f,new V(radius*.125f,radius*.65f,.018f),Tar,8,4);
                    var wing=g.Make(torso,"Wing");
                    wing.localPosition=new V(s*.137f,k==0?.131f:-.081f,k==0?0:-.075f);
                    if(k==0)arms[i]=wing;else tips[i]=wing;
                }
            }
        }
    }
}
