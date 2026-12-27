using UnityEngine;
using PanelKind=Contract.PanelKind;
using Op=Contract.ActionId;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    float nextTurn;
    void PanelControls(){
        Op op=Op.None;
        int direction=Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:
            Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?-1:0;
        float wheel=Input.mouseScrollDelta.y;
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Q))op=Op.PanelExit;
        else if(Input.GetKeyDown(KeyCode.X))op=Op.Flash;
        else if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Return))op=Op.PanelConfirm;
        else if(me.panel==PanelKind.Power){
            if(Input.GetKeyDown(KeyCode.Alpha1))op=Op.Fuse1;
            if(Input.GetKeyDown(KeyCode.Alpha2))op=Op.Fuse2;
            if(Input.GetKeyDown(KeyCode.Alpha3))op=Op.Fuse3;
        }else if(direction!=0||wheel!=0){
            if(wheel!=0||Time.unscaledTime>=nextTurn){
                op=(wheel==0?direction:wheel)>0?Op.PanelRight:Op.PanelLeft;
                nextTurn=Time.unscaledTime+.126f;
            }
        }else nextTurn=0;
        Submit(op);
    }
    static string Bearing(V delta){
        int compass=Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,360))%360;
        return directions[((compass+22)/45)%8]+"  "+compass.ToString("000")+"°";
    }
    string CacheReading(){
        V delta=game.Cache-me.p;
        return "ТАЙНИК     X "+Mathf.RoundToInt(game.Cache.x)+"    Z "+Mathf.RoundToInt(game.Cache.z)
            +"       "+Bearing(delta)+"      "+Mathf.RoundToInt(Contract.Flat(delta))+" м";
    }
    void DetectorHud(){
        float x=26,y=H-288;
        RectFill(x,y,293,115,Ink,8);
        V ray=game.Anomaly-me.p;
        float distance=Contract.Flat(ray);
        string info=game.sampleTaken?"Проба уже в пути":me.scanner?Bearing(ray)+"    "+Mathf.RoundToInt(distance)+" м":
            distance<=18?"Контур в пределах досягаемости":"Повернитесь к пику сигнала";
        float value=game.Strength(me);
        Label(x+14,y+3,182,32,me.phase>0?"ЗАЩИТА   "+Clock(me.phase):"РЕЗОНАНС",18,me.phase>0?Green:Gold);
        Label(x+184,y+3,94,32,Mathf.RoundToInt(value*100)+"%",18,Teal,2);
        Label(x+14,y+32,269,25,info,15,Snow);
        bool crossing=!game.sampleTaken&&distance<=18;
        if(crossing)Gauge(x+15,y+69,263,game.Pulse,.25f,.75f);
        else for(int i=0;i<20;i++)RectFill(x+15+13.2f*i,y+62,10,14,value*20>i?Teal:Panel,2);
        string note=game.sampleTaken?"Новая частота на рассвете":me.phase>0?"Бегите к ядру    E   Капсула":
            crossing?"ЛКМ   Импульс в зелёной зоне":"ЛКМ   Запросить пеленг";
        Label(x+14,y+81,269,29,note,15,crossing&&game.InWindow?Green:Snow);
    }
    void Gauge(float x,float y,float width,float value,float a,float b){
        RectFill(x,y-6,width,12,new Color(.35f,.2f,.15f),4);
        RectFill(x+width*a,y-6,width*(b-a),12,Green,3);
        float at=x+width*Mathf.Clamp01(value);
        RectFill(at-5,y-12,10,24,Ink,3);RectFill(at-3,y-10,6,20,Snow,2);
    }
    void PanelHud(){
        bool radio=me.panel==PanelKind.Radio,pressure=me.panel==PanelKind.Pressure;
        float x=(W-504)/2,y=H*.57f;
        RectFill(x-3,y-3,510,260,Ink,13);
        RectFill(x,y,504,254,new Color(.095f,.108f,.117f,.98f),11);
        RectFill(x+17,y+15,6,29,pressure?Teal:Gold,2);
        Label(x+37,y+9,355,41,radio?"ПОИСК ТАЙНИКА":pressure?"ДАВЛЕНИЕ В КАПСУЛЕ":"АВАРИЙНОЕ ПИТАНИЕ",22,Snow,0,true);
        Label(x+399,y+9,85,41,"Q   Выйти",15,Dim,2);
        RectFill(x+20,y+56,464,121,new Color(.036f,.06f,.065f),6);
        string instruction,command;
        if(radio){
            float reception=game.Reception(me);
            Label(x+36,y+58,208,46,(88+me.dial*.1f).ToString("F1")+" МГц",27,Gold,0,true);
            Label(x+250,y+58,211,46,"СИГНАЛ   "+Mathf.FloorToInt(reception*100)+"%",19,Teal,2);
            for(int i=0;i<100;i++){
                float h=i%10==0?22:i%5==0?15:8;
                RectFill(x+39+i*4.29f,y+127-h,2,h,i%10==0?Snow:Dim);
            }
            RectFill(x+37+me.dial*4.29f,y+100,5,32,Gold,2);
            Meter(x+39,y+146,426,12,reception,Teal);
            instruction="A и D   или   колесо мыши     /     Менять частоту";
            command=reception>=1?"E   Записать координаты":"Поймайте самый сильный сигнал";
        }else if(pressure){
            bool stable=me.pressure>=Contract.MinPressure&&me.pressure<=Contract.MaxPressure;
            Label(x+35,y+58,213,50,"P   "+Mathf.RoundToInt(me.pressure),28,stable?Green:Coral,0,true);
            Label(x+224,y+58,242,50,"В ЗОНЕ    "+me.stable.ToString("F1")+"  /  4 с",18,Teal,2);
            Gauge(x+39,y+116,426,me.pressure*.01f,.38f,.64f);
            Meter(x+39,y+148,426,10,me.stable*.25f,Teal);
            instruction="A   Сбросить давление        D   Подкачать";
            command="4 с в зелёной зоне    /    Защита "+me.phase.ToString("F1")+" с";
            if(me.phase<Contract.HoldPressure-me.stable)command="Защита истекает    /    Q   Выйти и дать импульс";
        }else{
            for(int i=0;i<3;i++){
                bool on=(me.fuses&(1<<i))!=0;
                float px=x+72+132*i;
                RectFill(px,y+70,96,92,Panel,5);
                RectFill(px+9,y+77,78,7,on?Green:Coral,2);
                RectFill(px+29,y+92,38,57,Ink,5);
                RectFill(px+23,y+(on?92:118),50,31,on?Green:Gold,4);
                Label(px+23,y+(on?92:118),50,31,(i+1).ToString(),19,Ink,1,true);
            }
            instruction="1    2    3     /     Каждый рычаг меняет и соседние";
            command=me.fuses==7?"E   Подать питание":"Зажгите все три индикатора";
        }
        Label(x+12,y+180,480,34,instruction,17,Snow,1);
        Label(x+12,y+211,480,34,command,18,Gold,1);
        if(notice>0){RectFill(x,y-52,504,41,Ink,6);Label(x,y-52,504,41,toast,17,dangerToast?Coral:Teal,1);}
        RectFill(26,H-133,293,108,Ink,7);
        Label(42,H-126,262,32,"Здоровье   "+Mathf.CeilToInt(me.hp)+"%",18,Snow);
        Meter(43,H-90,255,10,me.hp*.01f,Coral);
        Label(42,H-75,260,37,me.flashes==0?"X   Выйти    /    Нет вспышек":me.blind>0?"X   Выйти    /    Вспышка "+Clock(me.blind):
            "X   Вспышка и выход    ×"+me.flashes,16,me.blind<=0&&me.flashes>0?Gold:Dim);
        if(pressure){
            bool urgent=me.phase<Contract.HoldPressure-me.stable+1;
            Meter(x+21,y+247,462,4,me.phase/(me.scanner?16:12),urgent?Coral:Teal);
        }
        if(me.panic>0)RectFill(0,0,W,H,new Color(.96f,.03f,.02f,me.panic*.34f));
        BearAlert(W*.5f);
    }
}
