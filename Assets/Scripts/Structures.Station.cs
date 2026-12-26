using UnityEngine;
using V3=UnityEngine.Vector3;

public static partial class Structures
{
    // Open-sided work bays face the spawn and leave the north/south haul lane clear.
    // Small deck colliders are also the source of truth for footfalls.
    const string Ochre="d27920", Patina="40646a", Felt="33313d", Zinc="9b9590";
    static Transform pullArm,surgeGauge,siren,readyLens;
    static readonly Transform[] strobes=new Transform[4],quotaMarks=new Transform[3];
    static void WorkBay(Transform parent,bool power)
    {
        float a=power?1.83f:-5.68f,b=power?7.68f:-1.73f;
        float front=-1.52f,back=power?3.92f:4.79f,span=back-front;
        float w=b-a,x=(a+b)*.5f,z=(front+back)*.5f;
        var g=new Geo();
        string paint=power?Ochre:Red;
        var root=new GameObject(power?"Узел питания":"Весовая").transform;
        root.SetParent(parent,false);
        // Sheet joints, a rolled edge and lower cross members on load-bearing timbers.
        B(g,x,3.669f,z,w+.59f,.16f,span+.79f,Felt,Rx(-4));
        int n=Mathf.CeilToInt(w/.52f);
        for(int j=0;j<n;j++){
            float delta=(w+.56f)/n,sheet=a-.28f+delta*j;
            B(g,sheet+.5f*delta,3.776f,z,delta-.012f,.064f,span+.76f,Tin[(3*j+1)%5],Rx(-4));
            B(g,sheet,3.826f,z,.057f,.069f,span+.82f,Edge,Rx(-4));
        }
        for(int i=0;i<4;i++){
            float h=3.273f+i*.119f;
            B(g,x,h,front+.16f+i*(span-.32f)/3,w+.44f,.241f,.219f,Wood);
        }
        for(int j=0;j<=1;j++){
            float sx=j==0?a+.16f:power?b-.16f:b+.056f,side=j==0?1:-1;
            B(g,sx,3.343f,z,.25f,.244f,span+.83f,Dark,Rx(-4));
            if(!power&&j==1)B(g,sx,.064f,z,.332f,.121f,span,Dark);
            for(int i=0;i<2;i++){
                float sz=i==0?front+.21f:back-.21f,dir=i==0?1:-1;
                float high=(i==0?3.27f:3.58f);
                B(g,sx,high*.5f,sz,.218f,high,.242f,Wood);
                B(g,sx+.112f*side,high*.5f,sz,.036f,high,.156f,Cut);
                B(g,sx,.412f,sz,.282f,.611f,.31f,Iron);
                B(g,sx,.169f,sz,.347f,.184f,.37f,Edge);
                for(int k=0;k<3;k++){
                    B(g,sx,.695f+k*.126f,sz,.263f,.116f,.27f,k==1?Ink:Gold);
                    Bolt(g,sx,.357f+k*.118f,sz-.166f);
                }
                g.Bar(V(sx,high-1,sz),V(sx,high-.061f,sz+.975f*dir),.151f,.164f,Wood);
                g.Bar(V(sx,high-.807f,sz),V(sx+.91f*side,high-.036f,sz),.159f,.163f,Dark);
                B(g,sx,high-.535f,sz,.286f,.185f,.286f,Iron);
                Solid(root,V(sx,high*.5f,sz),V(.29f,high,.29f));
            }
            float lampX=sx+.156f*side;
            B(g,lampX,2.921f,front-.22f,.049f,.598f,.048f,Iron);
            Lantern(g,V(lampX,2.429f,front-.22f),1.04f);
        }
        B(g,x,3.37f,front-.393f,w+.591f,.286f,.179f,Dark);
        B(g,x,3.455f,front-.487f,w+.554f,.104f,.069f,paint);
        float plate=power?3.5f:3.31f;
        Panel(g,V(x,3.114f,front-.529f),plate,.742f,.17f,.103f,paint,Ink);
        B(g,x,3.104f,front-.537f,plate-.164f,.585f,.055f,Ink);
        string name=power?"ЭНЕРГИЯ":"ПРИЕМКА";
        DepotLabel(g,V(x,3.101f,front-.582f),name,.402f,Hot);
        for(int i=-1;i<=1;i+=2){
            Bolt(g,x+i*(plate*.5f-.178f),3.166f,front-.575f);
            Bolt(g,x+i*(plate*.5f-.178f),3.028f,front-.575f);
        }
        // Open edge, ribbed deck and a tapered lip. No invisible steel on the mud lane.
        float l=power?a:-3.638f;
        float width=b-l,c=(l+b)*.5f;
        B(g,c,.048f,z,width,.072f,span,Ink);
        for(int i=0;i<16;i++){
            float dz=front+(i+.5f)*span/16;
            B(g,c,.086f,dz,width-.018f,.068f,span/16-.013f,power?Tin[i%4]:Plank(i));
            for(int j=-1;j<=1;j+=2){
                float sx=c+j*(width*.5f-.108f);
                if(power){
                    for(int k=-1;k<=1;k+=2)
                        B(g,c+j*1.357f,.126f,dz+k*.061f,2.43f,.018f,.027f,Edge);
                }else g.Rod(V(sx,.119f,dz),V(sx,.128f,dz),.023f,.023f,Iron,6);
            }
        }
        B(g,c,.094f,front,width,.084f,.083f,Iron);
        for(int j=0;j<10;j++)
            B(g,l+(j+.53f)*width/10,.127f,front+.103f,width*.046f,.014f,.175f,Gold,Ry(-18));
        Solid(root,V(c,.045f,z),V(width,.15f,span),power?"metal":"wood");
        // A conduit goes all the way from the header to the local switch.
        Wire(g,V(a+.18f,3.11f,back-.32f),V(b-.18f,3.11f,back-.32f),.41f,.045f);
        for(int j=0;j<5;j++){
            B(g,x+(j-2)*.481f,3.236f,1.228f,.43f,.123f,.185f,Iron);
            B(g,x+(j-2)*.481f,3.154f,1.228f,.409f,.056f,.138f,power?"!ffbe62":"!ffce89");
        }
        B(g,x,3.463f,1.228f,.128f,.36f,.134f,Iron);
        if(power)DieselBay(root,g);else DispatchBay(root,g);
        g.Make(root,"Каркас");
    }

    static void DispatchBay(Transform root,Geo g)
    {
        // Weigh station with a reinforced roller bed tied to the terminal.
        const float x=-4.506f;
        B(g,x,.693f,1.318f,1.742f,.87f,.879f,Iron);
        B(g,x,.761f,.87f,1.654f,.568f,.085f,Ochre);
        for(int i=-1;i<=1;i+=2){
            B(g,x+i*.799f,.916f,1.253f,.112f,1.318f,1.174f,Felt);
            B(g,x+i*.799f,1.133f,.313f,.112f,.126f,.841f,Iron);
            B(g,x+i*.799f,.643f,-.023f,.086f,.809f,.082f,Felt);
        }
        for(int j=0;j<9;j++){
            float z=-.024f+j*.193f;
            g.Rod(V(x-.742f,1.16f,z),V(x+.742f,1.16f,z),.087f,.087f,j%2==0?Edge:Zinc,9);
        }
        Stripe(g,x,1.078f,-.144f,1.706f,.174f,8);
        B(g,x,1.672f,1.76f,1.727f,1.078f,.139f,Felt);
        B(g,x,1.912f,1.674f,1.519f,.327f,.097f,Iron);
        DepotLabel(g,V(x,1.921f,1.617f),"ГРУЗ",.212f,Hot);
        for(int i=-1;i<=1;i+=2)B(g,x+i*.64f,1.911f,1.611f,.068f,.191f,.062f,"!9aff76");
        Crate(g,V(x+.118f,1.25f,.83f),.531f,-8);
        Wire(g,V(x,2.117f,1.831f),V(-3.599f,2.361f,2.163f),.243f,.043f);
        Solid(root,V(x,.811f,.852f),V(1.71f,1.114f,1.88f));
        Solid(root,V(x,1.743f,1.733f),V(1.755f,.884f,.16f));
        // The small plaques visibly switch on as remote sites come online.
        B(g,-2.974f,1.267f,2.694f,1.888f,2.3f,.21f,Dark);
        B(g,-2.974f,2.702f,2.688f,1.965f,.652f,.204f,Felt);
        B(g,-2.974f,2.811f,2.561f,1.837f,.227f,.064f,Iron);
        DepotLabel(g,V(-2.974f,2.816f,2.512f),"ЛИНИИ",.158f,White);
        for(int i=0;i<3;i++){
            float led=-3.48f+i*.513f;
            B(g,led,2.585f,2.577f,.4f,.12f,.067f,Red);
            var lit=new Geo();B(lit,0,0,0,.392f,.117f,.079f,"!81ff63");
            quotaMarks[i]=Place(lit,root,"Контакт "+(i+1),V(led,2.585f,2.551f));
        }
        Solid(root,V(-2.974f,1.39f,2.693f),V(1.889f,2.592f,.209f));
    }

    static void DieselBay(Transform root,Geo g)
    {
        // Manifold and exhaust on the back of the skid. Avoid a wall across the road.
        for(int i=0;i<13;i++){
            float x=2.208f+i*.41f;
            B(g,x,1.379f,3.664f,.397f,2.52f,.125f,Tin[(i+2)%5]);
            B(g,x-.18f,1.349f,3.588f,.033f,2.45f,.044f,Iron);
        }
        for(int j=0;j<3;j++){
            float y=2.015f+j*.212f;
            g.Rod(V(2.346f,y,3.502f),V(7.385f,y,3.502f),.087f,.087f,j==2?Red:Edge,8);
            for(int i=0;i<4;i++){
                float x=2.6f+i*1.487f;
                g.Rod(V(x,y,3.502f),V(x+.115f,y,3.502f),.109f,.109f,Ink,8);
            }
        }
        Solid(root,V(4.72f,1.38f,3.6f),V(5.455f,2.52f,.262f));
        for(int i=0;i<2;i++){
            float x=6.9f,z=1.48f+i*1.28f;
            string can=i==0?Red:Patina;
            g.Rod(V(x,.12f,z),V(x,1.721f,z),.471f,.471f,can,12);
            g.Rod(V(x,1.714f,z),V(x,1.937f,z),.471f,.221f,can,12);
            g.Rod(V(x,1.932f,z),V(x,2.256f,z),.137f,.137f,Iron);
            for(int j=0;j<3;j++){
                float y=.146f+j*.738f;
                g.Rod(V(x,y,z),V(x,y+.094f,z),.509f,.509f,Felt,12);
            }
            Wire(g,V(x,2.233f,z),V(6.471f,2.421f,3.446f),.242f,.052f);
        }
        Solid(root,V(6.889f,1.068f,2.102f),V(.991f,1.909f,2.251f));
        // A weighted emergency lever uses the same pivot as the animated hand.
        var box=new Geo();
        B(box,0,1.209f,0,1.196f,2.373f,.567f,Iron);
        B(box,0,.653f,-.292f,1.062f,1.117f,.065f,Ochre);
        for(int i=0;i<6;i++)B(box,0,.267f+.06f*i,-.335f,.831f,.028f,.033f,Ink);
        B(box,0,1.381f,-.291f,1.017f,1.043f,.074f,Red);
        B(box,0,1.375f,-.331f,.224f,.912f,.059f,Ink);
        B(box,0,2.081f,-.31f,1.24f,.418f,.177f,Felt);
        DepotLabel(box,V(0,2.122f,-.412f),"РАЗРЯД",.184f,Hot);
        B(box,0,.753f,-.355f,.864f,.113f,.06f,Ink);
        Stripe(box,0,2.308f,-.335f,1.178f,.132f,6);
        for(int j=-1;j<=1;j+=2){
            for(int k=-1;k<=1;k+=2)Bolt(box,.43f*j,1.376f+k*.439f,-.377f,.041f);
            B(box,j*.459f,.766f,-.392f,.026f,.113f,.054f,Edge);
        }
        var cab=Place(box,root,"Аварийный разряд",Contract.Switchboard);
        Solid(cab,V(0,1.197f,0),V(1.23f,2.379f,.637f));
        var handle=new Geo();
        handle.Rod(-X*.173f,X*.173f,.1f,.1f,Edge);
        handle.Bar(-Z*.031f,-Y*.31f-Z*.127f,.087f,.087f,Iron);
        handle.Rod(V(-.268f,-.31f,-.127f),V(.268f,-.31f,-.127f),.088f,.088f,Gold);
        pullArm=Place(handle,cab,"Рукоять",V(0,1.38f,-.395f));
        var led=new Geo();
        B(led,.407f,0,0,.814f,.064f,.021f,"!88ee54");
        surgeGauge=Place(led,cab,"Конденсатор",V(-.407f,.753f,-.391f));
        var beacon=new Geo();
        B(beacon,0,0,0,.76f,.062f,.034f,"!8efe97");
        readyLens=Place(beacon,cab,"Готов",V(0,1.957f,-.42f));
        Wire(g,V(5.85f,2.465f,2.09f),V(5.834f,3.32f,3.481f),.224f,.066f);
        for(int i=0;i<2;i++){
            var p=V(3.616f+i*.382f,0,3.208f);
            g.Rod(p+Y*.1f,p+Y*(4.975f-i*.502f),.139f,.139f,Felt,9);
            for(int j=0;j<3;j++)g.Rod(p+Y*(4+j*.222f),p+Y*(4.063f+j*.222f),.171f,.171f,Edge,9);
            g.Rod(p+Y*(4.926f-i*.502f),p+Y*(5.047f-i*.502f),.264f,.117f,Iron,10);
        }
        g.Rod(V(3.557f,2.094f,2.28f),V(3.616f,2.149f,3.182f),.079f,.079f,Iron);
    }

    static void StationStatus(Contract c){
        if(!pullArm)return;
        float phase=c==null?0:c.SwitchPose;
        pullArm.localRotation=Rx(18+133*phase);
        Gauge(surgeGauge,c==null?1:c.powered?1-c.surge/Contract.SurgeDelay:0);
        bool charged=c==null||c.powered&&c.surge<=0&&(c.backup>0?c.backup>=Contract.SurgeBackup:c.fuel>=Contract.SurgeFuel);
        readyLens.gameObject.SetActive(charged);
        for(int i=0;i<3;i++)quotaMarks[i].gameObject.SetActive(c==null?i<2:i<c.Completed);
        if(!siren)return;
        bool danger=c!=null&&(c.Warning||c.hunting&&Contract.Flat(c.bear)<32);
        siren.gameObject.SetActive(danger);
        if(danger)siren.localRotation=Ry(Time.time*143);
        bool pulse=c!=null&&c.SurgeLight>.15f;
        foreach(var light in strobes)light.gameObject.SetActive(pulse);
    }
}
