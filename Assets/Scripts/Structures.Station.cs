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
        float a=power?1.83f:Contract.Bench.x-2.40f,b=power?7.68f:Contract.Bench.x+2.4f;
        float front=power?-1.52f:-1.75f,back=power?3.92f:Contract.Lodge.z-4.1f,span=back-front;
        float w=b-a,x=(a+b)*.5f,z=(front+back)*.5f;
        var g=new Geo();
        string paint=power?Ochre:Red;
        var root=new GameObject(power?"Узел питания":"Мастерская").transform;
        root.SetParent(parent,false);
        // Sheet joints, a rolled edge and lower cross members on load-bearing timbers.
        B(g,x,3.669f,z,w+.59f,.16f,span+.79f,Felt,Rx(-4));
        Solid(root,V(x,3.66f,z),V(w+.5f,.16f,span+.64f));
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
            float sx=j==0?a+.16f:b-.16f,side=j==0?1:-1;
            B(g,sx,3.343f,z,.25f,.244f,span+.83f,Dark,Rx(-4));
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
        string name=power?"ЭНЕРГИЯ":"ВЕРСТАК";
        DepotLabel(g,V(x,3.101f,front-.582f),name,.402f,Hot);
        for(int i=-1;i<=1;i+=2){
            Bolt(g,x+i*(plate*.5f-.178f),3.166f,front-.575f);
            Bolt(g,x+i*(plate*.5f-.178f),3.028f,front-.575f);
        }
        // Open edge, ribbed deck and a tapered lip. No invisible steel on the mud lane.
        float l=a;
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
        Wire(g,V(a+.18f,3.51f,back-.32f),V(b-.18f,3.51f,back-.32f),.15f,.045f);
        for(int j=0;j<5;j++){
            B(g,x+(j-2)*.481f,3.236f,z,.43f,.123f,.185f,Iron);
            B(g,x+(j-2)*.481f,3.154f,z,.409f,.056f,.138f,power?"!ffbe62":"!ffce89");
        }
        B(g,x,3.463f,z,.128f,.36f,.134f,Iron);
        if(power)DieselBay(root,g);else ShopBay(root,g);
        g.Make(root,"Каркас");
    }

    static void ShopBay(Transform root,Geo g)
    {
        // Set the bench square against the back frame. The feet and the
        // collision volume follow one wooden floor below the tool board.
        var pos=Contract.Bench;
        float x=pos.x,z=pos.z;
        // Mount the board on two steel rails. Side cubbies fill the recess
        // between the tool bench and the canopy uprights.
        for(int side=-1;side<=1;side+=2){
            float sx=x+side*1.884f;
            B(g,sx,1.32f,z+.538f,.57f,2.442f,.101f,Dark);
            B(g,sx,1.288f,z+.434f,.526f,2.308f,.133f,Patina);
            for(int j=0;j<4;j++){
                float h=.24f+.596f*j;
                B(g,sx,h,z+.19f,.587f,.062f,.612f,Wood);
                B(g,sx,h,z-.112f,.61f,.088f,.061f,Iron);
                if(j==3&&side<0)Lantern(g,V(sx,h+.29f,z+.154f),.894f);
                else if(j==1||j==3){
                    for(int k=-1;k<=1;k+=2){
                        var pot=V(sx+k*.117f,h+.035f,z+.15f);
                        g.Rod(pot,pot+Y*.32f,.107f,.105f,k>0?Red:Ochre);
                        g.Rod(pot+Y*.32f,pot+Y*.364f,.109f,.109f,Zinc);
                        g.Rod(pot+Y*.121f,pot+Y*.22f,.11f,.11f,White);
                    }
                }else if(j!=2||side<0)Crate(g,V(sx,h+.033f,z+.167f),.446f,0);
            }
            Solid(root,V(sx,1.277f,z+.2f),V(.59f,2.315f,.64f));
        }
        B(g,x,1.149f,z,3.124f,.162f,1.202f,Wood);
        B(g,x,1.242f,z,3.135f,.043f,1.226f,Cut);
        B(g,x,1.886f,z+.518f,3.041f,1.464f,.129f,Felt);
        for(int j=0;j<14;j++){
            float a=x-1.355f+j*.208f;
            B(g,a,1.903f,z+.439f,.19f,1.203f,.072f,j%2==0?Iron:"554955");
            for(int k=0;k<6;k++)
                B(g,a,1.448f+k*.172f,z+.397f,.04f,.04f,.014f,Ink);
        }
        for(int side=-1;side<=1;side+=2){
            float a=x+side*1.35f,foot=pos.y;
            for(int j=-1;j<=1;j+=2){
                B(g,a,(foot+1.092f)*.5f,z+j*.465f,.167f,1.092f-foot,.169f,Iron);
                B(g,a,foot+.058f,z+j*.465f,.242f,.116f,.231f,Ink);
            }
            B(g,a,1.899f,z+.492f,.124f,1.58f,.158f,Gold);
            B(g,a,2.688f,z+.307f,.126f,.136f,.552f,Iron);
            g.Bar(V(a,2.374f,z+.474f),V(a,2.694f,z+.04f),.084f,.075f,Felt);
            B(g,x+side*1.435f,.667f,z,.081f,.789f,1.038f,Patina);
        }
        for(int i=0;i<3;i++){
            float y=.432f+i*.244f;
            B(g,x-.6f,y,z,1.38f,.227f,.939f,i==0?Red:Ochre);
            B(g,x-.6f,y,z-.486f,.59f,.083f,.043f,Felt);
            B(g,x-.6f,y+.023f,z-.526f,.382f,.047f,.035f,Zinc);
        }
        B(g,x+.736f,.333f,z,1.205f,.104f,.943f,Iron);
        Crate(g,V(x+.598f,.385f,z),.626f,5);
        Stripe(g,x,1.155f,z-.616f,3.087f,.142f,13);
        B(g,x,2.644f,z+.057f,3.146f,.136f,.332f,Iron);
        B(g,x,2.554f,z+.039f,2.754f,.056f,.172f,Hot);
        // Long-handled hammer, pliers, ring spanners and a red bench vice.
        for(int j=-2;j<=2;j++){
            V3 grip=V(x+j*.372f,1.57f,z+.292f);
            V3 top=grip+V(.049f*(j%2),.49f+.085f*(j+2),0);
            g.Bar(grip,top,.061f,.081f,j<0?Cut:Zinc);
            B(g,top.x,top.y-.166f,top.z+.061f,.222f,.043f,.132f,Dark);
            if(j<0){
                B(g,top.x,top.y,top.z,.296f,.132f,.145f,Edge);
                B(g,top.x+.153f,top.y,top.z,.061f,.171f,.16f,Zinc);
            }else{
                g.Rod(top,top-Z*.056f,.109f,.114f,Zinc,8);
                g.Rod(top-Z*.052f,top-Z*.064f,.061f,.059f,Felt,6);
                B(g,grip.x,grip.y,grip.z,.117f,.084f,.082f,Zinc);
            }
        }
        B(g,x-.98f,1.338f,z-.331f,.436f,.142f,.352f,Red);
        for(int j=-1;j<=1;j+=2){
            B(g,x-.98f+j*.144f,1.456f,z-.331f,.116f,.21f,.31f,Red);
            B(g,x-.98f+j*.136f,1.566f,z-.331f,.149f,.051f,.337f,Zinc);
        }
        g.Rod(V(x-1.384f,1.387f,z-.325f),V(x-.557f,1.387f,z-.325f),.049f,.049f,Edge);
        g.Rod(V(x-1.364f,1.215f,z-.407f),V(x-1.364f,1.564f,z-.237f),.026f,.026f,Zinc);
        B(g,x+.758f,1.268f,z-.2f,.739f,.012f,.483f,Patina,Ry(8));
        for(int i=-1;i<=1;i++)B(g,x+.718f,1.278f,z-.221f+i*.079f,.39f,.007f,.013f,White,Ry(8));
        Lantern(g,V(x+1.198f,1.535f,z-.072f));
        Solid(root,V(x,.692f,z),V(3.128f,1.144f,1.208f));
        Solid(root,V(x,1.898f,z+.517f),V(3.031f,1.443f,.152f));
        for(int i=0;i<3;i++){
            float led=x+(i-1)*.434f;
            B(g,led,2.651f,z-.116f,.357f,.095f,.042f,Red);
            var lit=new Geo();B(lit,0,0,0,.346f,.085f,.059f,"!81ff63");
            quotaMarks[i]=Place(lit,root,"Контакт "+(i+1),V(led,2.651f,z-.131f));
        }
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
        for(int i=0;i<3;i++)quotaMarks[i].gameObject.SetActive(c==null?i<2:c.target>0&&(long)c.paid*3>=(long)c.target*(i+1));
        if(!siren)return;
        bool danger=c!=null&&(c.Warning||c.hunting&&Contract.Flat(c.bear)<32);
        siren.gameObject.SetActive(danger);
        if(danger)siren.localRotation=Ry(Time.time*143);
        bool pulse=c!=null&&c.SurgeLight>.15f;
        foreach(var light in strobes)light.gameObject.SetActive(pulse);
    }
}
