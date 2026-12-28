using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

public sealed partial class Shift
{
    readonly Transform[] satchels=new Transform[Contract.PackSlots];
    readonly Transform[] packLED=new Transform[Contract.PackSlots];

    // One static mesh shared by all discarded packs. The canvas, bedroll,
    // straps and first-aid patch remain readable even when its lamp is off.
    Transform MakePack(out Transform light){
        var g=new Geo();
        const string Cloth="737147",Fold="4a4b39",Web="36292a",Brown="875531",Brass="c18a49",Patch="aa3324";
        V x=V.right,y=up,z=V.forward;
        Press(g,y*.286f,new V(.498f,.567f,.275f),.077f,Cloth,Fold);
        Press(g,y*.066f,new V(.504f,.122f,.295f),.052f,Web,Fold);
        Press(g,y*.382f-z*.144f,new V(.477f,.245f,.069f),.056f,Fold,Web);
        Press(g,y*.408f-z*.151f,new V(.46f,.188f,.074f),.064f,Cloth,"969060");
        // Bellows pocket with a flap, enamel patch and rivets.
        Press(g,y*.171f-z*.154f,new V(.387f,.254f,.142f),.05f,Fold,Web);
        Press(g,y*.167f-z*.186f,new V(.361f,.211f,.104f),.033f,Cloth,Fold);
        g.Box(y*.246f-z*.243f,new V(.343f,.046f,.024f),Brown);
        Press(g,y*.153f-z*.243f,new V(.119f,.115f,.022f),.021f,Patch);
        g.Box(y*.153f-z*.256f,new V(.028f,.083f,.012f),"ffe6bc");
        g.Box(y*.153f-z*.256f,new V(.079f,.028f,.012f),"ffe6bc");
        V roll=y*.565f+z*.016f;
        g.Rod(roll-x*.305f,roll+x*.305f,.101f,.101f,"d6812e",12);
        for(int s=-1;s<=1;s+=2){
            V right=x*s;
            g.Rod(roll+right*.301f,roll+right*.312f,.096f,.096f,"a55125",12);
            g.Rod(roll+right*.31f,roll+right*.319f,.066f,.065f,"e09541",10);
            g.Rod(roll+right*.318f,roll+right*.323f,.034f,.033f,"723520",8);
            g.Rod(roll+right*.149f,roll+right*.203f,.108f,.108f,Web,12);
            V band=right*.158f;
            g.Box(band+y*.43f-z*.191f,new V(.048f,.264f,.025f),Web);
            Press(g,band+y*.353f-z*.204f,new V(.084f,.069f,.022f),.013f,Brass);
            g.Box(band+y*.353f-z*.219f,new V(.047f,.035f,.011f),Web);
            V bottle=right*.278f+z*.043f;
            g.Rod(bottle+y*.086f,bottle+y*.349f,.061f,.063f,Fold,8);
            g.Rod(bottle+y*.349f,bottle+y*.401f,.058f,.037f,"a6997d",8);
            g.Rod(bottle+y*.401f,bottle+y*.434f,.038f,.038f,Web,8);
            g.Box(band+z*.158f+y*.308f,new V(.079f,.436f,.069f),Brown);
            g.Box(band+z*.166f+y*.243f,new V(.085f,.042f,.082f),Web);
            g.Box(band+z*.169f+y*.368f,new V(.079f,.095f,.061f),"eaa14b");
            g.Rod(band+y*.151f-z*.233f,band+y*.151f-z*.253f,.013f,.012f,Brass,6);
        }
        V pin=roll+y*.093f;
        g.Rod(pin,pin+y*.046f,.048f,.051f,Web,9);
        g.Rod(pin+y*.046f,pin+y*.119f,.041f,.039f,"862423",9);
        g.Rod(pin+y*.119f,pin+y*.13f,.043f,.044f,Brass,9);
        var root=g.Make(transform,"Походный рюкзак");
        var lamp=new Geo();
        lamp.Rod(pin+y*.045f,pin+y*.122f,.045f,.043f,"!ff4321",9);
        light=lamp.Make(root,"Сигнальная лампа");
        return root;
    }

    void ShowPacks(bool title,float t){
        for(int i=0;i<satchels.Length;i++){
            var pack=title?null:game.lost[i];
            bool near=pack!=null&&me.Near(pack.point,110);
            if(!near){if(satchels[i])Active(satchels[i],false);continue;}
            if(!satchels[i]){
                if(!satchels[0])satchels[0]=MakePack(out packLED[0]);
                if(i!=0){
                    satchels[i]=Instantiate(satchels[0],transform);
                    packLED[i]=satchels[i].GetChild(0);
                    if(game.lost[0]==null||!me.Near(game.lost[0].point,110))Active(satchels[0],false);
                }
            }
            float heading=25+Mathf.Repeat(i*131+pack.point.x*7,310);
            float bob=District.Depth(pack.point)>.05f?Mathf.Sin(t*2.68f+heading)*.029f:0;
            satchels[i].SetPositionAndRotation(pack.point+V.up*bob,Q.Euler(0,heading,bob*78));
            Active(satchels[i],true);
            Active(packLED[i],Mathf.Repeat(t+i*.33f,pack.seconds<30?.43f:1.6f)<.29f);
        }
    }

    void PackIndicators(){
        if(me.Dead)return;
        // Pin only the nearest pack when deliberately scanning with Q.
        float best=float.MaxValue;int selected=-1;
        for(int i=0;i<game.lost.Length;i++){
            var b=game.lost[i];if(b==null)continue;
            float d=Contract.Flat(me.p-b.point);
            if(d<best){best=d;selected=i;}
        }
        if(selected<0||best<2.35f||best>28&&me.signal<=0)return;
        var bag=game.lost[selected];
        if(game.Rescue(me)>=0)return;
        TagAt(bag.point+up*1.17f,"ГРУЗ    "+Mathf.RoundToInt(best)+" м     "+Clock(bag.seconds),
            bag.seconds<30?Coral:Gold,191,me.signal>0);
    }
    void RescuePanel(float mx,float my){
        float x=mx-252,y=my+65;
        int other=game.Helper(local);
        string title=other<0?"Вы ранены":game.crew[other].name+" оказывает помощь";
        float wait=Contract.RecallWait-me.down;
        string help=me.recalled?"Дождитесь напарника или рассвета":
            wait>.01f?"Возврат на базу через "+Mathf.CeilToInt(wait)+" с":"Зажмите R на 2 с    /    На базу с 30 ОЗ";
        if(other>=0)help="Вас поднимают    /    Прикройте напарника";
        RectFill(x,y,504,128,Ink,9);
        Color color=other<0?Coral:Teal;
        RectFill(x+12,y+15,5,92,color,2);
        Label(x+32,y+7,456,37,title,24,color);
        Label(x+32,y+43,456,28,(me.callDelay>0?"Рация "+Clock(me.callDelay):"Z    Позвать")+
            "        "+(me.blind>0?"Вспышка "+Clock(me.blind):"X    Вспышка ×"+me.flashes),17,Snow);
        Label(x+32,y+73,456,30,help,18,Gold);
        if(other>=0||!me.recalled)Meter(x+32,y+110,439,6,other>=0?game.crew[other].progress/Contract.AidTime:
            wait>.01f?me.down/Contract.RecallWait:me.recall/Contract.RecallTime,other>=0?Teal:Gold);
    }
}
