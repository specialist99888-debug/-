using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

// The box has one mesh in world space. A local hand and a distant player's
// arm use the same pairs of grip points, including the side handles in tandem.
internal static class FreightArt
{
    const string Red="ad241d",RedEdge="e74621",Shadow="581e23",Steel="51505b",Rubber="211d26",Edge="988c7d";
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    internal static V Grip(bool tandem,int side,int hand){
        if(!tandem)return new V(hand*.335f,.316f,-.457f);
        return new V(side*.669f,.149f,side*hand*.172f);
    }
    internal static Transform Build(Transform parent,out Transform light){
        var g=new Geo();
        Press(g,Y*-.032f,new V(1.085f,.561f,.677f),.059f,Red,Shadow);
        Press(g,Y*.198f,new V(1.136f,.064f,.704f),.019f,Rubber,Edge);
        Press(g,Y*.282f,new V(1.116f,.128f,.705f),.04f,RedEdge,Red);
        Press(g,-Y*.293f,new V(1.131f,.086f,.715f),.029f,Steel,Edge);
        Press(g,Y*.35f,new V(.837f,.021f,.569f),.01f,Red);
        for(int s=-1;s<=1;s+=2){
            for(int t=-1;t<=1;t+=2){
                V corner=X*s*.514f+Z*t*.309f;
                Press(g,corner-Y*.033f,new V(.114f,.542f,.119f),.014f,Steel,Rubber);
                Press(g,corner-Y*.326f,new V(.154f,.137f,.16f),.023f,Rubber,Steel);
                Press(g,corner+Y*.29f,new V(.132f,.144f,.141f),.025f,Steel,Edge);
                for(int d=-1;d<=1;d+=2){
                    V pin=corner+Y*d*.139f+Z*.057f*t;
                    g.Rod(pin,pin+Z*.019f*t,.018f,.018f,Edge,6);
                }
                V lockAt=X*s*.32f+Z*t*.353f+Y*.158f;
                Press(g,lockAt,new V(.101f,.251f,.052f),.013f,Steel,Edge);
                Press(g,lockAt+Z*t*.033f,new V(.076f,.158f,.031f),.014f,Edge,Tape);
                g.Box(lockAt-Y*.017f+Z*t*.052f,new V(.047f,.058f,.014f),Rubber);
                g.Rod(lockAt-X*.047f+Y*.075f+Z*t*.053f,lockAt+X*.047f+Y*.075f+Z*t*.053f,.015f,.015f,Bolt,7);
            }
            V shell=X*.339f*s;
            g.Box(shell+Y*.36f,new V(.079f,.037f,.724f),Steel);
            for(int k=-1;k<=1;k+=2)g.Box(shell+Z*.257f*k+Y*.381f,new V(.049f,.012f,.026f),Edge);
            // Recessed latch rail, protective tape and a yellow two-person grab bar.
            g.Box(X*.548f*s,new V(.024f,.31f,.483f),Shadow);
            for(int n=-2;n<=2;n++)g.Box(new V(.568f*s,-.033f,n*.073f),new V(.018f,.162f,.035f),RedEdge);
            V a=Grip(true,s,-1),b=Grip(true,s,1);
            g.Rod(a-Z*s*.099f,b+Z*s*.099f,.025f,.025f,Safety);
            foreach(var point in new[]{a,b}){
                V ext=point+Z*Mathf.Sign(point.z)*.095f;
                Capsule(g,ext-X*s*.13f,ext,.024f,Steel);
                g.Rod(point-Z*.071f,point+Z*.071f,.031f,.031f,Rubber);
            }
            // Two marked hand holds on the towing face.
            V grip=Grip(false,0,s);
            Capsule(g,grip-X*.105f,grip+X*.105f,.026f,Safety);
            g.Rod(grip-X*.078f,grip+X*.078f,.032f,.032f,Rubber);
            for(int k=-1;k<=1;k+=2){
                V end=grip+X*k*.105f;
                Capsule(g,end,end+Z*.139f,.021f,Steel);
                g.Box(end+Z*.118f,new V(.056f,.083f,.043f),Rubber);
            }
            var face=new Geo();
            Press(face,-Z*.347f-Y*.026f,new V(.457f,.297f,.039f),.021f,Shadow,Steel);
            Press(face,-Z*.37f-Y*.026f,new V(.409f,.241f,.012f),.015f,Ink);
            Structures.DepotLabel(face,new V(.037f,-.029f,-.38f),"17",.165f,Tape);
            for(int n=-1;n<=1;n++)face.Box(new V(-.149f,n*.056f-.03f,-.381f),new V(.055f,.029f,.014f),n==1?"!ff4c23":"70332a");
            g.Stamp(face,V.zero,1,Q.Euler(0,s==1?0:180,0));
            for(int j=0;j<12;j++){
                float h=.034f+.012f*(j%3);
                g.Box(new V(.039f*(j-5.5f),-.222f,s*.344f),new V(.034f,h,.018f),j%2==0?Safety:Ink,Q.Euler(0,0,-29));
            }
        }
        // Raised lid, stamped arrow, tied seal and impact scratches.
        g.Box(Y*.367f,new V(.419f,.018f,.419f),Shadow,Q.Euler(0,45,0));
        g.Box(Y*.377f,new V(.355f,.008f,.355f),Safety,Q.Euler(0,45,0));
        g.Box(Y*.384f-Z*.032f,new V(.08f,.012f,.209f),Ink);
        g.Tri(new V(-.135f,.391f,.024f),new V(0,.391f,.173f),new V(.135f,.391f,.024f),Ink);
        for(int i=0;i<27;i++){
            var start=new V(Mathf.Repeat(i*.3543f,.976f)-.507f,.3475f,Mathf.Repeat(i*.159f,.556f)-.291f);
            start.y=Mathf.Abs(start.x)<.418f?.3615f:.3475f;
            g.Tri(start,start+X*.029f+Z*.022f,start+X*.047f+Z*.012f,(i%3)==1?Edge:Shadow);
        }
        V clamp=new V(.472f,.368f,.151f);
        g.Rod(clamp,clamp+Y*.055f,.073f,.069f,Ink);
        g.Rod(clamp+Y*.055f,clamp+Y*.125f,.05f,.044f,"84201c");
        g.Rod(clamp+Y*.124f,clamp+Y*.137f,.054f,.055f,Steel);
        var body=g.Make(parent,"Герметичный контейнер 17");
        var flare=new Geo();
        flare.Rod(clamp+Y*.057f,clamp+Y*.121f,.054f,.051f,"!ff4d21");
        light=flare.Make(body,"Аварийный огонь");
        return body;
    }
    internal static Transform Chute(Transform parent,int day){
        var site=Contract.Manifest.DropSite(day);
        V Surface(V offset)=>District.Ground(site+offset)-site+Y*offset.y;
        var g=new Geo();
        // The soft canopy has collapsed on a broken spar. Alternating panels
        // and tension cords make the drop readable from several directions.
        var stake=new V(-1.73f,0,.62f);var hook=stake+new V(-.42f,3.8f,.28f);
        g.Rod(stake-Y*.6f,hook+Y*.24f,.078f,.049f,Steel);
        g.Rod(hook+Y*.24f,hook+Y*.39f,.075f,.066f,"!ff4734");
        V Silk(int n,int j){
            float f=n/10f,t=j/7f;
            float w=Mathf.Sin(f*Mathf.PI);
            V toe=Surface(stake+new V(-.74f-1.42f*w,.008f+.023f*Mathf.Sin(3*n),-2.59f+4.57f*f));
            V edge=hook+new V(-w*.78f,.36f*w-.61f*f,(f-.5f)*.38f);
            V p=V.Lerp(edge,toe,t);
            p.x-=Mathf.Sin(t*Mathf.PI)*(.77f+.21f*Mathf.Cos(n*3.1f));
            p.z+=.08f*Mathf.Sin(t*6+n);
            return p;
        }
        for(int i=0;i<10;i++){
            for(int j=0;j<7;j++){
                V a=Silk(i,j),b=Silk(i+1,j),c=Silk(i+1,j+1),d=Silk(i,j+1);
                string color=(i/2)%2==0?(i%2==0?"e44120":"a72725"):(i%2==0?"edd3a0":"c7ab85");
                g.Quad(a,b,c,d,color);g.Quad(a,d,c,b,color);
                g.Bar(a,d,.025f,.027f,Shadow);
            }
            if(i%2==0)g.Bar(Silk(i,5),Surface(stake+new V(.52f,.018f,(i-5)*.122f)),.019f,.019f,Tape);
        }
        for(int n=0;n<6;n++){
            V a=Surface(stake+new V(.28f+.24f*n,.021f,.6f+.073f*n));
            g.Box(a,new V(.16f,.059f,.69f),n%3==0?"916848":"bf8e52",Q.Euler(0,-27+5*n,0));
        }
        return g.Make(parent,"Сорванный парашют");
    }
}
