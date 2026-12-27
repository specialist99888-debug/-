using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    // One surface for collision and footsteps, only seams, grating and paint
    // above it. The intake grates stop at the edge of the quarantine corridor.
    static void CleanRoom(Site s,Geo g,Geo lit)
    {
        const string Enamel="a0a9a0",Steel="3f4a54",Rubber="262838",Blue="657985";
        V deck=P(0,.014f,5.08f),size=P(27.5f,.054f,25.236f);
        g.Box(deck,size,Rubber);
        s.Floor(deck,size,"metal");
        for(int i=0;i<10;i++)for(int j=0;j<10;j++){
            float x=-12.375f+i*2.75f,z=-6.278f+j*2.524f;
            int k=(i*17+j*11+i*j)%9;
            B(g,x,.042f,z,2.707f,.016f,2.48f,k==0?"546371":k<3?"4c5968":k==4?"596976":"515e6b");
            if(k<3){
                B(g,x+1.031f,.051f,z-.978f,.322f,.006f,.121f,Steel);
                B(g,x+.999f,.055f,z-.982f,.173f,.004f,.041f,Coal);
            }
        }
        // Physical yellow conduits lead from the sampler to the culture,
        // then to the second breaker. The lamps follow actual host progress.
        var first=new Geo();
        void Line(Geo power,V a,V b){
            a.y=b.y=.062f;
            var step=(b-a).normalized;
            int count=Mathf.Max(1,Mathf.FloorToInt(V.Distance(a,b)/1.44f));
            g.Bar(a,b,.327f,.018f,Coal);
            g.Bar(a+Y*.014f,b+Y*.014f,.232f,.012f,Gold);
            for(int j=0;j<count;j++){
                V mid=V.Lerp(a,b,(j+.5f)/count)+Y*.023f;
                g.Bar(mid-step*.201f,mid+step*.201f,.175f,.009f,Rubber);
                power.Bar(mid-step*.178f+Y*.009f,mid+step*.178f+Y*.009f,.087f,.011f,Mint);
            }
        }
        Line(first,P(-6,0,-5),P(-6,0,2.58f));
        Line(first,P(-6,0,2.58f),P(-2.27f,0,2.58f));
        Line(lit,P(2.27f,0,7.42f),P(6,0,7.42f));
        Line(lit,P(6,0,7.42f),P(6,0,10));
        s.firstCircuit=first.Make(s.root,"Питание пробоотборника");
        for(int i=0;i<32;i++){
            var r=Ry(i*11.25f);
            g.Box(Z*5+Y*.065f+r*Z*3.264f,P(.571f,.018f,.17f),i%4==0?Enamel:Gold,r);
            if(i%2==0)g.Box(Z*5+Y*.072f+r*Z*3.021f,P(.083f,.025f,.252f),Enamel,r);
        }
        // Wall-mounted extraction lines, struts and tool rails leave the
        // width of the inspection lanes clear and avoid false work targets.
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<5;i++){
                float z=-5.66f+i*4.74f;
                B(g,13.58f*side,3.349f,z,.26f,6.69f,.36f,Steel);
                B(g,13.391f*side,3.237f,z,.143f,5.92f,.176f,Blue);
                B(g,13.362f*side,1.52f,z,.194f,.262f,.418f,Gold);
                if(i==4)continue;
                B(g,13.42f*side,4.52f,z+2.401f,.48f,.58f,3.55f,Steel);
                B(g,13.177f*side,4.47f,z+2.383f,.068f,.289f,3.17f,Rubber);
                B(i%2==0?lit:g,13.12f*side,4.493f,z+2.41f,.066f,.132f,2.96f,"!89e4ea");
                B(g,13.69f*side,.311f,z+2.31f,.126f,.541f,4.29f,Coal);
                Cable(g,P(13.13f*side,5.64f,z),P(13.13f*side,5.64f,z+4.74f),.49f,.063f);
            }
            Column(g,P(9.116f*side,0,17.146f),6.412f,.334f,Steel,10);
            Column(g,P(9.116f*side,1.29f,17.146f),.397f,.355f,Gold,10);
            for(int j=0;j<3;j++){
                float x=(7.11f+j*1.04f)*side;
                V pipe=P(x,4.512f,17.304f);
                g.Rod(pipe,pipe-Y*3.77f,.164f,.164f,j==0?Rust:Blue,8);
                g.Rod(pipe,pipe+P(-side*1.69f,1.58f,0),.164f,.166f,Steel,8);
                Column(g,pipe-Y*2.23f,.16f,.204f,Rubber);
                Column(g,pipe-Y*2.076f,.097f,.185f,Gold);
            }
            // Worktop drawers, clamp racks and sealed tissue canisters.
            for(int j=0;j<3;j++){
                float z=-2.404f+j*2.7f;
                B(g,10.837f*side,.711f,z,.101f,.989f,2.478f,Blue);
                for(int u=0;u<3;u++){
                    B(g,10.768f*side,.387f+.316f*u,z,.07f,.281f,2.365f,Steel);
                    B(g,10.71f*side,.411f+.316f*u,z,.049f,.082f,.76f,Silver);
                }
                V rim=P(12.574f*side,1.398f,z);
                g.Box(rim+Y*.727f,P(.162f,1.455f,2.358f),Steel);
                g.Box(rim+Y*1.382f,P(.968f,.13f,2.387f),Blue);
                g.Box(rim+Y*1.303f-X*side*.19f,P(.116f,.05f,2.18f),"!9ab9bb");
                for(int u=0;u<4;u++){
                    V jar=rim+P(-.271f*side,1.451f,-.816f+u*.525f);
                    float h=.408f+(u*5+j*7)%4*.102f;
                    Column(g,jar,h,.17f,(u+j)%2==0?"518186":"84463a");
                    Column(g,jar+Y*(h-.096f),.133f,.188f,Coal);
                    Column(g,jar+Y*.119f,.13f,.176f,Enamel);
                }
            }
        }
    }

    static void Bioscope(Site s,Geo g,Geo lit)
    {
        const string frame="40505a",standby="477476";
        V a=P(0,3.54f,17.428f);
        g.Box(a,P(11.562f,4.228f,.562f),Coal);
        for(int i=-1;i<=1;i+=2){
            B(g,5.739f*i,3.521f,17.33f,.284f,4.43f,.85f,frame);
            B(g,5.734f*i,3.495f,16.889f,.139f,4.254f,.068f,Silver);
            B(g,0,3.54f+i*2.087f,17.089f,11.418f,.216f,.463f,frame);
            for(int j=0;j<5;j++)B(g,5.736f*i,1.623f+.921f*j,16.84f,.117f,.124f,.076f,Coal);
        }
        for(int j=-1;j<=1;j++){
            float mid=3.635f*j;
            B(g,mid,3.536f,17.114f,3.489f,3.777f,.134f,"10212e");
            for(int n=-4;n<=4;n++){
                B(g,mid+n*.361f,3.515f,17.031f,.019f,3.601f,.018f,"23434e");
                B(g,mid,3.51f+n*.387f,17.028f,3.344f,.015f,.018f,"23434e");
            }
            B(g,mid,4.794f,16.974f,3.302f,.798f,.115f,frame);
            Structures.DepotLabel(g,P(mid,4.808f,16.909f),j==-1?"СМОЛА":j==0?"ПУЛЬС":"СЕРДЦЕ",.484f,j==0?Amber:"!9dc9bb");
            B(g,mid,2.113f,16.992f,2.913f,.151f,.081f,standby);
            B(lit,mid,2.113f,16.938f,2.909f,.153f,.051f,Mint);
        }
        for(int j=0;j<11;j++){
            float x=-4.982f+.267f*j;
            float h=.511f+Mathf.Abs(Mathf.Cos(j*.433f))*.738f+.047f*j;
            B(g,x,2.44f+h*.5f,16.982f,.149f,h,.061f,standby);
            B(lit,x,2.44f+h*.5f,16.933f,.149f,h,.044f,Mint);
        }
        // Scope traces are part of the room. No extra light sources or UI.
        float[] sample={0,0,.117f,0,0,-.224f,.94f,-.656f,.17f,0,.069f,.244f,.05f,0,0};
        V Trace(int i)=>P(-1.482f+.211f*i,3.2f+sample[i],16.928f);
        for(int i=1;i<sample.Length;i++){
            g.Bar(Trace(i-1),Trace(i),.068f,.061f,standby);
            lit.Bar(Trace(i-1)-Z*.064f,Trace(i)-Z*.064f,.066f,.067f,Mint);
        }
        var scan=new Geo();
        scan.Box(V.zero,P(.047f,1.821f,.024f),"!9cf5c2");
        scan.Box(Y*.921f,P(.161f,.061f,.041f),Hot);
        s.trace=scan.Make(s.root,"Развёртка кардиограммы");
        // Host timing is the source of truth for the reading in the control room.
        float seconds=Contract.AssistedExposure;
        Structures.DepotLabel(lit,P(2.782f,3.282f,16.916f),Mathf.FloorToInt(seconds).ToString(),.87f,Hot);
        lit.Bar(P(3.116f,2.764f,16.931f),P(3.23f,2.946f,16.931f),.1f,.087f,Hot);
        Structures.DepotLabel(lit,P(3.64f,3.282f,16.915f),(Mathf.RoundToInt(seconds*10)%10).ToString(),.87f,Hot);
        Structures.DepotLabel(lit,P(4.517f,3.182f,16.915f),"С",.62f,Mint);
        Stripe(g,P(0,1.476f,16.829f),13,.249f);
        // Keep the worker's head out of the recessed panel housing.
        s.Block(0,3.523f,17.32f,11.75f,4.342f,.892f);
    }
}
