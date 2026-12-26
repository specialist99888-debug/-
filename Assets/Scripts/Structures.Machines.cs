using UnityEngine;

public static partial class Structures
{
    // The map has a single camp. Each new map replaces these handles.
    static Transform debtGauge, fuelGauge, yoke, head, liveLens;

    static void Gauge(Transform bar,float level)
    {
        level=Mathf.Clamp01(level);
        if(bar.gameObject.activeSelf!=(level>0))bar.gameObject.SetActive(level>0);
        if(level>0 && bar.localScale.x!=level)bar.localScale=V(level,1,1);
    }

    public static void UpdateEquipment(Contract contract)
    {
        if(!debtGauge||!fuelGauge||!yoke||!head||!liveLens)return;
        StationStatus(contract);
        Gauge(debtGauge,contract==null ? .625f : (float)contract.paid/contract.target);
        Gauge(fuelGauge,contract==null ? 1 : contract.fuel*.01f);
        bool live=contract==null || (contract.lampOn && (contract.night||contract.TrailHunt));
        if(liveLens.gameObject.activeSelf!=live)liveLens.gameObject.SetActive(live);
        var aim = live
            ? (contract==null ? V(4.5f,0,11.8f) : contract.bear)+4.85f*Y-head.position
            : Z+Y*.037f;
        float yaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg;
        float pitch=Mathf.Atan2(aim.y,Mathf.Sqrt(aim.x*aim.x+aim.z*aim.z))*Mathf.Rad2Deg;
        yoke.localRotation=Ry(yaw);
        head.localRotation=Rx(-Mathf.Clamp(pitch,-15,64));
    }

    // Panel faces negative Z. Chamfered corners share the cut on each inset layer.
    static void Panel(Geo g,Vector3 p,float w,float h,float depth,float bevel,string face,string rim)
    {
        float x=w*.5f,y=h*.5f;
        Vector3[] border={V(-x,-y+bevel,0),V(-x,y-bevel,0),V(-x+bevel,y,0),V(x-bevel,y,0),
            V(x,y-bevel,0),V(x,-y+bevel,0),V(x-bevel,-y,0),V(-x+bevel,-y,0)};
        Vector3 z=Z*depth;
        for(int j=0;j<8;j++)
        {
            var a=p+border[j];
            var b=p+border[(j+1)%8];
            g.Tri(p,a,b,face);
            g.Quad(a,a+z,b+z,b,rim);
            g.Tri(p+z,b+z,a+z,rim);
        }
    }

    static void Bolt(Geo g,float x,float y,float z,float radius=.029f)
    {
        var a=V(x,y,z);
        g.Rod(a,a-Z*.01f,radius*1.35f,radius*1.35f,Ink,6);
        g.Rod(a-Z*.009f,a-Z*.023f,radius,radius,"96857b",6);
    }

    static void Stripe(Geo g,float x,float y,float z,float w,float height,int count)
    {
        B(g,x,y,z,w,height,.014f,Ink);
        for(int i=0;i<count;i++)
        {
            float interval=w/count;
            Vector3 a=V(x-w*.5f+i*interval,y-height*.5f,z-.009f);
            var b=a+X*(interval*.5f)+Y*height;
            g.Quad(a,b,b+.495f*interval*X,a+.495f*interval*X,Gold);
        }
    }

    static void Terminal(Transform parent)
    {
        var g=new Geo();
        B(g,0,.114f,0,1.173f,.257f,.882f,Iron);
        B(g,0,.229f,0,1.039f,.119f,.823f,Edge);
        B(g,0,.863f,0,.884f,1.258f,.649f,"736060");
        Panel(g,V(0,.8f,-.35f),.765f,.949f,.064f,.044f,"a38c75",Iron);
        Panel(g,V(0,.935f,-.386f),.514f,.512f,.066f,.052f,Iron,Ink);
        B(g,0,1.036f,-.429f,.417f,.121f,.088f,Tire);
        B(g,0,1.038f,-.476f,.322f,.042f,.013f,"!81ff63");
        for(int i=-3;i<=3;i++)
            B(g,.041f*i,.849f,-.423f,.019f,.161f,.026f,Ink);
        Stripe(g,0,.459f,-.359f,.682f,.176f,3);
        Panel(g,V(0,1.649f,-.426f),1.344f,.875f,.835f,.157f,"aa8f78",Iron);
        Panel(g,V(0,1.649f,-.444f),1.16f,.69f,.056f,.083f,Tire,Edge);
        Panel(g,V(0,1.649f,-.457f),1.046f,.569f,.026f,.042f,"291c24",Iron);
        B(g,0,1.626f,-.465f,1.036f,.013f,.009f,Iron);
        Label(g,V(0,1.766f,-.472f),X,"ДОЛГ",.19f,"!ff5733");
        B(g,0,1.511f,-.476f,.838f,.106f,.008f,"4d5545");
        for(int i=-3;i<=3;i++)
            B(g,i*.108f,1.511f,-.492f,.028f,.108f,.01f,Tire);
        for(int i=-1;i<=1;i+=2)
        {
            for(int j=-1;j<=1;j+=2) Bolt(g,i*.539f,1.645f+j*.347f,-.43f,.023f);
            B(g,i*.436f,1.53f,.45f,.156f,.504f,.124f,Ink);
            g.Rod(V(i*.42f,.355f,.41f),V(i*.42f,1.536f,.41f),.059f,.059f,Ink);
        }
        B(g,0,2.127f,0,.56f,.119f,.376f,Iron);
        g.Rod(V(0,2.181f,0),V(0,2.248f,0),.133f,.133f,Tire);
        g.Rod(V(0,2.248f,0),V(0,2.426f,0),.112f,.096f,Glass);
        g.Rod(V(0,2.426f,0),V(0,2.45f,0),.109f,.092f,Iron);
        var t=Place(g,parent,"Терминал • Долг",Contract.Dock+Y*.12f);
        Solid(t,V(0,1.04f,0),V(1.233f,2.127f,.871f));
        var lcd=new Geo();
        B(lcd,.419f,0,0,.838f,.106f,.006f,"!aaff5a");
        debtGauge=Place(lcd,t,"Выплачено",V(-.419f,1.511f,-.484f));
    }

    static void Generator(Transform parent)
    {
        var g=new Geo();
        // Steel skid & engine cage.
        B(g,0,.218f,0,2.125f,.213f,1.119f,Iron);
        B(g,0,1.379f,0,2.048f,.088f,1.094f,Ink);
        for(int i=-1;i<=1;i+=2)
        {
            B(g,0,1.417f,i*.551f,2.157f,.144f,.087f,Gold);
            B(g,i*.986f,1.469f,0,.115f,.259f,1.142f,Iron);
            B(g,i*.891f,.094f,0,.231f,.203f,1.204f,Tire);
            for(int j=-1;j<=1;j+=2)
            {
                B(g,i*1.019f,.872f,j*.543f,.123f,1.312f,.121f,Iron);
                B(g,i*1.018f,.515f,j*.543f,.144f,.343f,.142f,Ink);
                B(g,i*.686f,1.636f,j*.436f,.069f,.284f,.074f,Ink);
                Bolt(g,i*.924f,j*.597f+.824f,-.609f);
            }
            B(g,i*.687f,1.771f,0,.074f,.082f,.927f,Ink);
        }
        // Vented ochre alternator housing.
        B(g,.583f,.821f,0,.718f,1.059f,1.071f,"c67517");
        Panel(g,V(.578f,.843f,-.56f),.742f,1.041f,.093f,.054f,Gold,"ba5b20");
        Panel(g,V(.576f,1.093f,-.572f),.584f,.383f,.02f,.026f,Iron,Tire);
        for(int j=0;j<4;j++)
        {
            B(g,.572f,.452f+.097f*j,-.574f,.53f,.066f,.02f,Ink);
            B(g,.572f,.485f+.097f*j,-.594f,.547f,.012f,.056f,"b16416");
        }
        for(int i=0;i<7;i++)
            B(g,.953f,.716f,-.328f+i*.111f,.032f,.53f,.059f,Ink);
        g.Quad(V(.597f,1.236f,-.582f),V(.47f,1.067f,-.582f),V(.56f,1.067f,-.582f),V(.665f,1.236f,-.582f),Hot);
        g.Tri(V(.527f,1.109f,-.583f),V(.674f,1.109f,-.583f),V(.526f,.933f,-.583f),Hot);
        // Tank, pull-start, radiator, coupling and exhaust.
        B(g,-.37f,1.242f,0,1.051f,.259f,.805f,Red);
        B(g,-.357f,1.556f,0,1.049f,.168f,.768f,Gold);
        g.Rod(V(-.391f,1.629f,0),V(-.391f,1.701f,0),.132f,.132f,Ink,10);
        g.Rod(V(-.392f,1.698f,0),V(-.392f,1.724f,0),.108f,.117f,Edge,10);
        B(g,-.363f,.713f,.046f,.955f,.719f,.743f,Ink);
        for(int j=0;j<5;j++)
            B(g,-.673f,.706f+j*.078f,-.014f,.399f,.042f,.79f,Iron);
        g.Rod(V(-.178f,.786f,-.274f),V(-.178f,.786f,-.485f),.304f,.294f,Iron,12);
        g.Rod(V(-.178f,.786f,-.475f),V(-.178f,.786f,-.511f),.251f,.251f,Tire,12);
        for(int j=0;j<9;j++)
        {
            var r=Rz(j*40);
            g.Box(V(-.178f,.786f,-.519f)+r*Y*.154f,V(.062f,.176f,.024f),Iron,r*Rz(21));
        }
        g.Rod(V(-.178f,.786f,-.503f),V(-.178f,.786f,-.536f),.082f,.082f,Edge,7);
        B(g,-.37f,1.253f,-.474f,.614f,.212f,.14f,Iron);
        B(g,-.37f,1.253f,-.549f,.481f,.119f,.021f,Tire);
        for(int j=-1;j<=1;j++)
            B(g,-.37f+j*.11f,1.253f,-.574f,.024f,.111f,.012f,Ink);
        g.Rod(V(.406f,1.438f,.28f),V(.406f,1.918f,.28f),.069f,.069f,Iron);
        g.Rod(V(.406f,1.606f,.28f),V(.406f,1.824f,.28f),.103f,.103f,Tire);
        g.Rod(V(.406f,1.879f,.28f),V(.591f,2.006f,.28f),.069f,.071f,Iron);
        g.Rod(V(.573f,1.991f,.28f),V(.6f,2.012f,.28f),.057f,.057f,Ink);
        Stripe(g,.021f,1.434f,-.603f,.512f,.099f,4);
        B(g,-.746f,1.418f,-.627f,.073f,.066f,.348f,Dark);
        Lantern(g,V(-.746f,1.128f,-.752f),.752f);
        // Armoured ground cable to the spotlight.
        Vector3[] cable={V(.76f,.675f,.486f),V(.768f,.099f,1.109f),V(.48f,.039f,1.413f),
            V(.198f,.039f,1.909f),V(.244f,-.076f,2.588f),V(.511f,-.08f,3.126f),
            V(1.037f,-.08f,3.687f),V(1,.114f,4)};
        for(int i=1;i<cable.Length;i++) g.Rod(cable[i-1],cable[i],.047f,.047f,Tire,6);
        var t=Place(g,parent,"Дизель",Contract.Engine+Y*.12f);
        Solid(t,V(0,.801f,0),V(2.121f,1.592f,1.17f));
        var lcd=new Geo();
        B(lcd,.218f,0,0,.436f,.088f,.006f,"!baff32");
        fuelGauge=Place(lcd,t,"Остаток топлива",V(-.588f,1.253f,-.564f));
    }

    static void Floodlight(Transform parent)
    {
        var g=new Geo();
        for(int j=0;j<3;j++)
        {
            var d=Ry(j*120+15)*Z;
            g.Rod(d*.706f,Y*1.219f,.055f,.079f,Iron);
            g.Rod(d*.706f,Y*.19f+d*.602f,.077f,.077f,Tire);
            g.Bar(d*.424f+Y*.456f,Y*.621f,.061f,.063f,Iron);
        }
        g.Rod(Y*.319f,Y*1.557f,.061f,.081f,Ink);
        g.Rod(Y*.9f,Y*1.099f,.124f,.124f,Gold);
        var t=Place(g,parent,"Прожектор",V(4,0,6));
        Solid(t,V(0,1.146f,0),V(.996f,2.337f,.861f));
        g=new Geo();
        B(g,0,-.531f,0,1.074f,.109f,.176f,Iron);
        for(int i=-1;i<=1;i+=2)
        {
            B(g,i*.479f,-.289f,0,.125f,.596f,.17f,Iron);
            g.Rod(X*i*.411f,X*i*.593f,.111f,.108f,Ink);
            g.Rod(X*i*.589f,X*i*.632f,.066f,.066f,Gold,6);
        }
        Wire(g,V(.432f,-.04f,-.088f),V(.049f,-.784f,.04f),.612f,.024f);
        yoke=Place(g,t,"Азимут",Y*2.045f);
        g=new Geo();
        void Ring(float start,float end,float r0,float r1,string c)
            => g.Rod(Z*start,Z*end,r0,r1,c,12);
        Ring(-.422f,.133f,.303f,.45f,Iron);
        Ring(-.443f,-.256f,.315f,.385f,Ink);
        Ring(-.28f,-.214f,.392f,.382f,Edge);
        Ring(.077f,.198f,.461f,.482f,Ink);
        Ring(.174f,.372f,.497f,.489f,Gold);
        Ring(.365f,.401f,.449f,.453f,Tire);
        Ring(.394f,.409f,.405f,.406f,"73645e");
        for(int i=-1;i<=1;i+=2) B(g,i*.16f,-.091f,-.513f,.064f,.066f,.176f,Iron);
        B(g,0,-.092f,-.604f,.41f,.081f,.094f,Ink);
        B(g,0,.066f,-.465f,.298f,.083f,.076f,Iron);
        head=Place(g,yoke,"Поворотная головка",Vector3.zero);
        g=new Geo();
        Ring(.409f,.416f,.402f,.405f,Hot);
        for(int i=-1;i<=1;i++)
            B(g,i*.081f,.065f,-.507f,.057f,.038f,.019f,"!b1ff47");
        liveLens=Place(g,head,"Оптика",Vector3.zero);
    }
}
