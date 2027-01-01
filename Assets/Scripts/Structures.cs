using UnityEngine;

// All measurements are in metres. Only large solid shapes receive colliders.
public static partial class Structures
{
    const string Ink = "211c2b", Iron = "48404a", Edge = "847170", Tire = "28232c",
        Wood = "86513a", Cut = "ca8852", Dark = "432931", Gold = "eda02a",
        Glass = "!ffac35", Hot = "!ffe693", Red = "b84129", White = "edd9ad";
    static readonly string[] Boards = { "925a40","804732","a56946","704337","8f5436","784536","995e41" };
    static readonly string[] Tin = { "5a505b","4a414e","675864","564756","534a5a" };
    static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Quaternion Rx(float degrees) => Quaternion.AngleAxis(degrees,X);
    static Quaternion Ry(float degrees) => Quaternion.AngleAxis(degrees,Y);
    static Quaternion Rz(float degrees) => Quaternion.AngleAxis(degrees,Z);
    static string Plank(int i) => Boards[(i & 0x7fffffff) % Boards.Length];
    static void B(Geo g,float x,float y,float z,float w,float h,float d,string color,Quaternion q=default)
        => g.Box(V(x,y,z),V(w,h,d),color,q);

    static Transform Place(Geo g,Transform parent,string name,Vector3 p,float yaw=0)
    {
        Transform t=g.Make(parent,name);
        t.localPosition=p;
        t.localRotation=Ry(yaw);
        return t;
    }

    static void Solid(Transform t,Vector3 center,Vector3 size,string surface=null)
    {
        var b=t.gameObject.AddComponent<BoxCollider>();
        b.center=center;
        b.size=size;
        if(surface!=null)Footing.Register(t,center,size,surface);
    }

    // Thin linework made from quads, independent of the importer's fonts and locale.
    // Each four digits specify endpoints on the sign painter's 4 x 6 grid.
    static string Strokes(char c)
    {
        switch(c)
        {
            case 'Я':return "4616160505040413134323004640";
            case 'Ы':return "0600002020313132322303234640";
            case 'Ь':return "060000303041414242330333";
            case 'Й':return "0500004545401636";
            case 'З':return "063636454544443333424241413030001333";
            case 'Ш':return "0600004040462026";
            case 'Ц':return "06010131313631414140";
            case 'Х':return "00460640";
            case 'У':return "0623462323101000";
            case 'Ч':return "060303434640";
            case 'А':return "000505161636364545400242";
            case 'С':return "46161605050101101040";
            case 'Т':return "06462620";
            case 'О':return "16363645454141303010100101050516";
            case 'К':return "0600031313461340";
            case 'Д':return "012626464641014101004140";
            case 'Л':return "0011161116464640";
            case 'Г':return "00060646";
            case 'Е':return "0646060003330040";
            case 'В':return "0006063636454544443333033342424141303000";
            case 'Р':return "000606363645454343323202";
            case 'И':return "060000464640";
            case 'Н':return "000640460343";
            case 'П':return "000606464640";
            case 'Б':return "0646060003333342424141303000";
            case 'Ж':return "06232346230023402620";
            case 'М':return "0006062323464640";
            case '0':return "16363645454141303010100101050516";
            case '2':return "0516163636454544443333131302020101000040";
            case '3':return "063636454544443313333342424141303000";
            case '4':return "060202424640";
            case '5':return "4606060303333342424141303000";
            case '6':return "4636361616050501011010303041414242333303";
            case '8':return "163636454544443313333342424141303010100101020213130404050516";
            case '9':return "16363645454141303000430303050516";
            case '1':return "0415152626201040";
            case '7':return "064646454510";
            default:return "";
        }
    }

    static void Label(Geo g,Vector3 center,Vector3 right,string text,float height,string color)
    {
        float u=height/7f;
        var origin=center-3*u*(Y+(text.Length-1)*right)-2*u*right;
        foreach(char ch in text)
        {
            string strokes=Strokes(ch);
            for(int i=0;i+3<strokes.Length;i+=4)
            {
                var a=origin+u*((strokes[i]-'0')*right+(strokes[i+1]-'0')*Y);
                var b=origin+u*((strokes[i+2]-'0')*right+(strokes[i+3]-'0')*Y);
                var end=(b-a).normalized*(u*.48f);
                var side=Vector3.Cross(Vector3.Cross(Y,right),end);
                g.Quad(a-end+side,b+end+side,b+end-side,a-end-side,color);
            }
            origin+=6*u*right;
        }
    }

    static void Pine(Geo g,Vector3 p,Vector3 right,float height,string color)
    {
        B(g,p.x,p.y-height*.28f,p.z,height*.085f,height*.43f,height*.085f,color);
        for(int i=0;i<3;i++)
        {
            var a=p+Y*(.5f-i*.203f)*height;
            var b=a-Y*height*(.34f+i*.052f);
            var dx=right*height*(.18f+i*.058f);
            g.Tri(a,b+dx,b-dx,color);
        }
    }

    static void Wire(Geo g,Vector3 from,Vector3 to,float sag,float radius=.029f,int count=12)
    {
        var prev=from;
        for(int i=1;i<=count;i++)
        {
            float t=i/(float)count;
            var b=Vector3.Lerp(from,to,t)-Y*(4*t*(1-t)*sag);
            g.Rod(prev,b,radius,radius,Ink,5);
            prev=b;
        }
    }

    // Lantern centred on its glass globe. The metal cage keeps the silhouette legible at night.
    static void Lantern(Geo g,Vector3 p,float s=1f)
    {
        void Band(float a,float b,float r,float r2,string c) =>
            g.Rod(p+a*s*Y,p+b*s*Y,r*s,r2*s,c,10);
        Band(-.225f,.21f,.14f,.155f,Glass);
        Band(-.184f,.147f,.157f,.174f,Hot);
        Band(-.26f,-.21f,.125f,.2f,Iron);
        Band(-.222f,-.18f,.205f,.2f,Ink);
        Band(-.024f,.008f,.2f,.2f,Dark);
        Band(.177f,.227f,.211f,.216f,Ink);
        Band(.227f,.327f,.216f,.103f,"9e5221");
        Band(.327f,.383f,.108f,.091f,Iron);
        for(int i=0;i<5;i++)
        {
            var d=Ry(i*72+12)*X*.184f*s;
            g.Rod(p-.212f*Y*s+d,p+.211f*Y*s+d,.016f*s,.016f*s,Dark,5);
        }
    }

    static void Window(Geo g,Vector3 center,Vector3 right,float width,float height,int panes=2)
    {
        Vector3 normal=Vector3.Cross(Y,right);
        void Part(float x,float y,float z,float w,float h,float d,string color)
        {
            var size=right*w+Y*h+normal*d;
            g.Box(center+right*x+Y*y+normal*z,V(Mathf.Abs(size.x),h,Mathf.Abs(size.z)),color);
        }
        Part(0,0,0,width+.22f,height+.20f,.105f,Dark);
        Part(0,0,.056f,width,height,.045f,Glass);
        Part(0,-height*.25f,.082f,width,height*.48f,.02f,"!ffd26b");
        Part(0,0,.108f,width,.068f,.067f,Dark);
        for(int i=1;i<panes;i++)
            Part(width*((float)i/panes-.5f),0,.115f,.077f,height,.076f,Dark);
        Part(0,-height*.5f-.085f,.073f,width+.35f,.115f,.305f,Wood);
        Part(0,height*.5f+.07f,.065f,width+.35f,.137f,.245f,Wood);
        Part(0,height*.5f+.15f,.065f,width+.37f,.039f,.27f,Iron);
    }

    static void LogStack(Geo g,Vector3 baseCenter,int layers,float radius,float length,bool across=false)
    {
        Vector3 axis=across?X:Z, side=across?Z:X;
        for(int i=0;i<layers;i++)
        for(int j=0;j<layers-i;j++)
        {
            var p=baseCenter+side*(j*2-layers+i+1)*radius+Y*(1+i*1.72f)*radius;
            var a=p-axis*(length*.5f+Mathf.Sin((i+1)*9+j*31)*.126f);
            var b=p+axis*(length*.5f+Mathf.Cos(i*12-j*7)*.109f);
            float r=radius*(.94f+.04f*Mathf.Cos(j+4*i));
            g.Rod(a,b,r,r,Plank(i*31+j*4),9);
            for(int k=-1;k<=1;k+=2)
            {
                var o=k==1?b:a;
                var d=axis*k;
                g.Rod(o,o+d*.009f,r*.86f,r*.86f,Cut,9);
                g.Rod(o+d*.009f,o+d*.014f,r*.57f,r*.57f,"a96843",9);
                g.Rod(o+d*.014f,o+d*.019f,r*.45f,r*.45f,"d59661",9);
                g.Rod(o+d*.019f,o+d*.022f,r*.13f,r*.13f,"824731",6);
            }
        }
    }

    static void Crate(Geo g,Vector3 floor,float size,float yaw=0)
    {
        var q=Ry(yaw);
        void Panel(float x,float y,float z,float w,float h,float d,string color)
            => g.Box(floor+q*V(x,y,z)*size,V(w,h,d)*size,color,q);
        Panel(0,.448f,0,.965f,.86f,.965f,Dark);
        for(int j=0;j<4;j++)
            Panel(0,.15f+.194f*j,0,.986f,.181f,.986f,Plank(5-j));
        for(int j=-1;j<=1;j+=2)
        {
            Panel(0,.45f+j*.384f,0,1.02f,.1f,1.02f,Iron);
            for(int k=-1;k<=1;k+=2)
            {
                Panel(.461f*k,.447f,.461f*j,.092f,.88f,.09f,Iron);
                Panel(.461f*k,.72f,.513f*j,.04f,.04f,.015f,Edge);
            }
            Panel(.31f*j,.447f,0,.055f,.898f,1.025f,"a0764f");
        }
        Panel(-.048f,.55f,-.495f,.325f,.143f,.012f,White);
        for(int i=0;i<5;i++)
            Panel(.05f-i*.049f,.55f,-.503f,.025f,.096f,.01f,Ink);
    }

    public static void Camp(Transform parent)
    {
        Cabin(parent);
        Watchtower(parent);
        Yard(parent);
        Switchyard(parent);
        Generator(parent);
        Floodlight(parent);
    }
}
