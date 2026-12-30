using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// The fixed hull, hinged panel and load are three independently lived parts.
// All positions below are local to the container, including the hinge pivot.
public sealed class ChestArt
{
    readonly Transform hinge,stock;
    float angle;
    public ChestArt(Transform loose){stock=loose;}
    public ChestArt(Transform parent,Geo lid,V pivot,V bottom,float scale,int kit){
        hinge=new GameObject("Петля").transform;hinge.SetParent(parent,false);hinge.localPosition=pivot;
        var edge=new Geo();
        for(int i=-1;i<=1;i+=2){
            V head=V.right*i*.313f*scale;
            edge.Rod(head-V.right*.098f,head+V.right*.098f,.033f,.033f,"946137",9);
        }
        edge.Make(hinge,"Навесы");
        lid.Make(hinge,"Крышка").localPosition=-pivot;
        var g=new Geo();
        Packing(g,kit);
        stock=g.Make(parent,"Содержимое");stock.localPosition=bottom;stock.localScale=V.one*scale;
        stock.gameObject.SetActive(false);
    }
    public void Show(bool open,bool empty,float dt){
        if(hinge){
            float next=dt<=0?(open?1:0):Mathf.MoveTowards(angle,open?1:0,3.55f*dt);
            if(next!=angle){
                angle=next;
                float s=Mathf.SmoothStep(0,1,next);
                hinge.localRotation=Q.AngleAxis(94*s+3*Mathf.Sin(s*Mathf.PI),V.right);
            }
        }
        bool show=!empty&&(!hinge||open);
        if(show!=stock.gameObject.activeSelf)stock.gameObject.SetActive(show);
    }
    static void Packing(Geo g,int kit){
        const string ink="26212c",edge="a49a87",brass="d89938",rag="eadcbc",red="b43b2c";
        V x=V.right,y=V.up,z=V.forward;
        void Carton(V a,float width){
            g.Box(a+y*.072f,new V(width,.145f,.291f),"705337");
            g.Box(a+y*.118f,new V(width+.009f,.042f,.297f),"b98246");
            for(int i=0;i<5;i++){
                V s=a+x*((i-2)*.054f);
                g.Rod(s+y*.14f,s+y*.248f,.024f,.024f,"933b27",9);
                g.Rod(s+y*.22f,s+y*.261f,.026f,.027f,brass,9);
                g.Rod(s+y*.261f,s+y*.264f,.011f,.012f,ink,8);
            }
        }
        void Bandage(V a){
            g.Rod(a,a+y*.248f,.102f,.101f,rag,14);
            g.Rod(a+y*.079f,a+y*.15f,.104f,.105f,red,14);
            g.Rod(a+y*.248f,a+y*.252f,.057f,.053f,"b49465",11);
            g.Rod(a+y*.252f,a+y*.254f,.041f,.039f,"483634",11);
        }
        void Box(V a){
            ShiftArt.Press(g,a+y*.113f,new V(.451f,.226f,.396f),.034f,"973122",red);
            ShiftArt.Press(g,a+y*.213f,new V(.468f,.093f,.41f),.022f,"c6412b","eb6540");
            g.Box(a+y*.265f,new V(.233f,.017f,.068f),rag);
            g.Box(a+y*.266f,new V(.068f,.017f,.243f),rag);
            g.Box(a+y*.164f-z*.202f,new V(.104f,.114f,.046f),ink);
            g.Box(a+y*.175f-z*.23f,new V(.071f,.058f,.012f),edge);
        }
        void Coupling(V a){
            g.Box(a+V.up*.04f,new V(.334f,.08f,.323f),ink);
            for(int j=0;j<8;j++){
                Q turn=Q.AngleAxis(j*45,y);
                g.Box(a+y*.146f+turn*x*.143f,new V(.079f,.111f,.072f),edge,turn);
            }
            g.Rod(a+y*.075f,a+y*.219f,.148f,.139f,"67636b",12);
            g.Rod(a+y*.197f,a+y*.234f,.114f,.105f,brass,12);
            g.Rod(a+y*.219f,a+y*.24f,.06f,.06f,ink,6);
        }
        g.Box(new V(0,.026f,0),new V(1.206f,.054f,.574f),"372e2d");
        V deck=y*.054f;
        if(kit==0){
            for(int j=-1;j<=1;j+=2)Coupling(deck+x*j*.307f);
        }else if(kit==1||kit==4){
            Carton(deck+x*.335f,.409f);
            var card=deck-x*.217f;
            g.Box(card+y*.094f,new V(.581f,.188f,.362f),"6e5231");
            g.Box(card+y*.184f,new V(.482f,.029f,.328f),rag);
            g.Box(card+y*.207f,new V(.371f,.027f,.252f),"29444f");
            g.Box(card+y*.223f-z*.048f,new V(.334f,.012f,.04f),brass);
            g.Box(card+y*.224f+z*.047f-x*.083f,new V(.088f,.013f,.087f),rag);
            for(int i=0;i<3;i++)g.Box(card+y*.224f+z*(.018f+i*.026f)+x*.065f,new V(.125f,.013f,.013f),rag);
        }else if(kit==6){
            Box(deck-x*.278f);Bandage(deck+x*.11f);Bandage(deck+x*.344f);
        }else{
            Box(deck-x*.333f);
            Bandage(deck+x*.021f+z*.095f);
            Carton(deck+x*.396f+z*.07f,.313f);
            V battery=deck+x*.193f-z*.171f;
            g.Box(battery+y*.096f,new V(.158f,.191f,.131f),ink);
            g.Box(battery+y*.199f,new V(.164f,.045f,.136f),brass);
            for(int k=-1;k<=1;k+=2)g.Rod(battery+y*.221f+x*.044f*k,battery+y*.237f+x*.044f*k,.019f,.019f,edge,7);
            g.Box(battery+y*.137f-z*.068f,new V(.111f,.045f,.008f),"9bb948");
            V flare=deck+x*.431f-z*.181f;
            g.Box(flare+y*.074f,new V(.159f,.146f,.134f),"745239");
            g.Rod(flare,flare+y*.23f,.061f,.063f,red,11);
            g.Rod(flare+y*.198f,flare+y*.263f,.061f,.061f,brass,11);
            if(kit==8){
                for(int s=-1;s<=1;s+=2)g.Box(deck+z*.279f*s+y*.088f,new V(1.19f,.175f,.045f),"a87235");
                Coupling(deck+x*.7f);
            }
        }
    }
}
