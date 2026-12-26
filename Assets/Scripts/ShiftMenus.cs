using UnityEngine;
using Op=Contract.ActionId;
using End=Contract.Result;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    static readonly Color Ink=new(.046f,.042f,.069f,.94f),Panel=new(.075f,.072f,.095f,.89f),
        Snow=new(1,.968f,.885f),Gold=new(1,.685f,.155f),Coral=new(1,.334f,.263f),Dim=new(.766f,.758f,.754f),
        Green=new(.632f,.933f,.38f),Teal=new(.306f,1,.839f);
    Font heavy,bold;
    GUIStyle textStyle,inputStyle;
    float W,H;
    Texture2D fade;
    void InitStyle()
    {
        heavy=Font.CreateDynamicFontFromOSFont(new[]{"Impact","Arial Black","Arial"},52);
        bold=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},26);
        textStyle=new GUIStyle(GUIStyle.none){richText=false,wordWrap=false,clipping=TextClipping.Clip};
        inputStyle=new GUIStyle(GUI.skin.textField){font=bold,fontSize=24,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(13,10,2,2)};
        inputStyle.normal.textColor=inputStyle.focused.textColor=Snow;
        fade=new Texture2D(128,1,TextureFormat.RGBA32,false);
        for(int i=0;i<128;i++)fade.SetPixel(i,0,new Color(.035f,.03f,.065f,1-Mathf.SmoothStep(0,1,Mathf.Clamp01((i-24)/102f))));
        fade.wrapMode=TextureWrapMode.Clamp;fade.Apply();
    }
    void RectFill(float x,float y,float w,float h,Color c,float radius=0)
    {
        if(w<=0||h<=0)return;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }
    void Line(float x,float y,float length,float width,float angle,Color color)
    {
        Matrix4x4 mat=GUI.matrix;
        GUI.matrix=mat*Matrix4x4.TRS(new V(x,y,0),Quaternion.Euler(0,0,angle),V.one);
        RectFill(0,-width*.5f,length,width,color);GUI.matrix=mat;
    }
    void Label(float x,float y,float w,float h,string s,int size,Color color,int align=0,bool display=false)
    {
        textStyle.font=display?heavy:bold;
        // Fit translated labels, including long resource names and crew callsigns.
        textStyle.fontSize=size;textStyle.fontStyle=display?FontStyle.Normal:FontStyle.Bold;
        textStyle.normal.textColor=color;textStyle.alignment=align==1?TextAnchor.MiddleCenter:align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
        FitLabel(textStyle,s,w);
        GUI.Label(new Rect(x,y,w,h),s,textStyle);
    }
    static void FitLabel(GUIStyle style,string label,float width)
    {
        int initial=style.fontSize;
        if(label.Length*initial<=width-3)return;
        var content=new GUIContent(label);
        float measured=style.CalcSize(content).x;
        if(measured<=width-3)return;
        style.fontSize=Mathf.Max(11,Mathf.FloorToInt(initial*(width-3)/measured));
        while(style.fontSize>11&&style.CalcSize(content).x>width)style.fontSize--;
    }
    bool Btn(float x,float y,float w,float h,string s,bool active=false,string side="",bool enabled=true)
    {
        var rect=new Rect(x,y,w,h);
        bool over=enabled&&rect.Contains(Event.current.mousePosition);
        Color fg=enabled?(active||over?Ink:Snow):Dim;
        RectFill(x,y+3,w,h,new Color(0,0,0,.62f),5);
        RectFill(x,y,w,h,active||over?over?Snow:Gold:enabled?new Color(.153f,.144f,.182f,.98f):Panel,5);
        if(over)RectFill(x-8,y+5,4,h-10,Gold);
        int sideSize=h>53?19:18;
        float badge=0;
        if(side!=""){
            textStyle.font=bold;textStyle.fontStyle=FontStyle.Bold;textStyle.fontSize=sideSize;
            badge=Mathf.Min(w*.45f,Mathf.Ceil(textStyle.CalcSize(new GUIContent(side)).x)+6);
            Label(x+w-16-badge,y,badge,h,side,sideSize,active||over?Ink:enabled?Gold:Dim,2);
        }
        Label(x+18,y,w-34-(badge>0?badge+11:0),h,s,h>53?25:20,fg);
        if(enabled&&GUI.Button(rect,GUIContent.none,GUIStyle.none)){sound.Play("click");return true;}
        return false;
    }
    void Brand(float x,float y)
    {
        for(int i=0;i<3;i++)Line(x+2+13*i,y+24,22,9,-66,Gold);
        Label(x+60,y-1,450,30,"С Е В Е Р     /     У Ч А С Т О К   1 7",17,Snow);
    }
    void OnGUI()
    {
        if(!eye||sound==null)return;
        if(!heavy)InitStyle();
        var orig=GUI.matrix;
        float scale=Mathf.Min(Screen.height/900f,Screen.width/1320f);
        W=Screen.width/scale;H=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(voiceMenu&&voice!=null)VoiceMenu();
        else if(!running)Title();
        else if(game.gathering)Lobby();
        else if(!game.live)Outcome();
        else if(mode==ScreenMode.Workshop)Workshop();
        else if(mode==ScreenMode.Shop)Shop();
        else if(mode==ScreenMode.Pause)PauseMenu();
        else if(mode==ScreenMode.Guide)Guide();
        else Hud();
        GUI.matrix=orig;
    }
    void Title()
    {
        GUI.DrawTexture(new Rect(0,0,Mathf.Max(840,W*.56f),H),fade);
        if(mode==ScreenMode.Guide){Guide();return;}
        if(mode==ScreenMode.Connect){ConnectMenu();return;}
        float x=W*.061f,y=H*.5f-400;
        Brand(x,y);
        var mat=GUI.matrix;
        GUI.matrix=mat*Matrix4x4.TRS(new V(x,y+161,0),Quaternion.Euler(0,0,-3),V.one)*Matrix4x4.Translate(new V(-x,-y-161,0));
        Label(x+3,y+47,610,146,"ЧЁРНАЯ",139,Ink,0,true);
        Label(x,y+40,610,146,"ЧЁРНАЯ",139,Snow,0,true);
        Label(x+4,y+171,610,149,"СМОЛА",144,Ink,0,true);
        Label(x,y+163,610,149,"СМОЛА",144,Gold,0,true);
        GUI.matrix=mat;
        y+=362;
        if(mode==ScreenMode.Waiting){
            Label(x,y,590,60,net?.Opening==true?"Устанавливаем прямую связь…":"Поиск бригады…",27,Snow);if(Btn(x,y+92,360,57,"Отменить"))Home();return;
        }
        {
            Label(x,y-8,612,38,"Три смены. Запустите три объекта и погасите долг.",21,Snow);
            y+=61;
            if(Btn(x,y,412,62,"Начать смену",true,"СОЛО"))StartContract(0);
            if(Btn(x,y+75,412,62,"Играть вместе",false,"ОНЛАЙН    1–6")){error="";ResinNet.RefreshAddresses();Show(ScreenMode.Connect);}
            if(Btn(x,y+150,412,62,"Инструктаж")){beforeHelp=ScreenMode.Title;Show(ScreenMode.Guide);}
            if(Btn(x,y+225,412,55,"Выход"))ExitGame();
        }
        if(error!=""){RectFill(x-10,H-89,780,54,Ink,4);Label(x,H-89,780,54,error,20,Coral);}
        Label(x,H-52,520,34,"ЛЕСОЗАГОТОВКИ     /     КРАСНЫЙ ЯЩИК     "+Application.version,15,Dim);
    }
    void ExitGame()
    {
        Save();voice?.Dispose();net?.Dispose();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void Shade(float x,float y,float width,float height)
    {
        RectFill(0,0,W,H,new Color(.018f,.018f,.036f,.62f));
        RectFill(x,y,width,height,Ink,12);
        RectFill(x+22,y,width-44,5,Gold);
    }
    void ConnectionList(float x,float y)
    {
        if(!net.HasGuests)return;
        float px=x+500,py=y+7;
        int n=0;
        for(int i=1;i<N;i++)if(game.crew[i]!=null)n++;
        RectFill(px,py,337,80+n*44,Ink,10);
        Label(px+18,py+10,296,40,"ПИНГ БРИГАДЫ",19,Gold);
        for(int i=1;i<N;i++)if(game.crew[i]!=null){
            int ms=net.GuestPing(i);
            RectFill(px+12,py+57,313,39,Panel,4);
            Label(px+19,py+57,201,39,game.crew[i].name,17,Snow);
            Label(px+221,py+57,95,39,ms>0?ms+" мс":"Замер…",17,LatencyColor(ms),2);
            py+=44;
        }
    }
    void PauseMenu()
    {
        float size=net==null?634:805;
        float x=(W-520)/2,y=(H-size)/2;
        Shade(x,y,520,size);
        x+=40;
        Label(x,y+26,440,78,net==null?"ПАУЗА":"БРИГАДА",52,Snow,0,true);
        if(net!=null&&net.IsHost)ConnectionList(x,y);
        Label(x,y+105,445,38,net==null?"Смена приостановлена":net.IsHost?"Смена идёт   /   "+net.Endpoint:"Смена идёт   /   "+net.PingText,21,Gold);
        Label(x,y+166,440,32,"Чувствительность мыши",20,Snow);
        sensitivity=GUI.HorizontalSlider(new Rect(x,y+216,440,22),sensitivity,.5f,5.1f);
        Label(x,y+251,440,32,"Громкость",20,Snow);
        volume=GUI.HorizontalSlider(new Rect(x,y+298,440,22),volume,0,1);AudioListener.volume=Application.isBatchMode?0:volume;
        if(net!=null){
            if(net.IsHost)InviteButton(x,y+345,440,48);
            else Label(x,y+345,440,48,net.ThroughRelay?"Сервер   /   Ретранслятор":net.Online?"Интернет   /   Прямое соединение":"LAN   /   Прямое соединение",19,LatencyColor(net.Measured?(int)net.Ping:0));
            VoiceButton(x,y+410,440,48);y+=147;
        }
        if(Btn(x,y+356,440,58,"Продолжить",true,"ESC")){Save();Show(ScreenMode.Play);}
        if(Btn(x,y+430,440,58,"Инструктаж")){beforeHelp=ScreenMode.Pause;Show(ScreenMode.Guide);}
        if(Btn(x,y+518,440,58,net!=null&&net.IsHost?"Закрыть сервер":"Завершить смену")){Save();Home();}
        Label(x,y+580,445,34,client?"Смена продолжится без вас.":"При выходе текущий контракт закончится.",16,Dim);
    }
    void Guide()
    {
        float left=(W-1070)/2,y=(H-712)/2;
        Shade(left,y,1070,712);
        float x=left+52;Brand(x,y+34);
        Label(x,y+73,950,77,"ПАМЯТКА БРИГАДЕ",57,Snow,0,true);
        string[] titles={"01    ВЫЛАЗКА","02    КАССА","03    ОБОРОНА","04    ЭВАКУАЦИЯ"};
        string[] lines={"По схеме TAB найдите три объекта. На каждом два щита.\nНачните с ключа [6], в лаборатории возьмите пробник [8].",
            "Для каждого ресурса свой инструмент. Стойте и держите E.\nВ лагере продайте груз или разберите его на материалы.",
            "Ночью смола вдвое дороже. Хозяин ломает ворота и дизель.\nПоставьте ворота [B]. H — бинты. T — вызов после настройки.",
            "Запустите три объекта и погасите долг. На третьем рассвете\nза 3 мин 30 с доберитесь до трапа к югу от лагеря и нажмите E."};
        for(int i=0;i<4;i++){
            float v=y+165+i*110;
            Label(x,v,602,28,titles[i],19,Gold);
            Label(x,v+32,610,64,lines[i],18,Snow);
        }
        string[] keys={"WASD","Shift","Пробел","E","ЛКМ","ПКМ","F","X","1–8","R","Q","TAB","Esc"};
        string[] defs={"Движение","Бег","Прыжок","Работа / помощь / терминал","Удар / выстрел","Прицел [4] / вспышка","Налобный фонарь","Быстрая вспышка","Снаряжение","Перезарядка / сеть","Пеленг лагеря","Схема и рюкзак","Меню"};
        for(int i=0;i<keys.Length;i++){
            float v=y+164+i*38;
            RectFill(x+630,v,88,30,new Color(.24f,.228f,.243f),5);
            Label(x+630,v,88,30,keys[i],17,Snow,1);
            Label(x+733,v,245,30,defs[i],17,Snow);
        }
        Label(x+312,y+612,313,31,"B  Верстак    G  Ворота    J  Журнал",16,Gold);
        Label(x+312,y+645,313,31,"V  Голос   C  Рация   Z  Сбор",16,Teal);
        Label(x+630,y+612,355,31,"Ящик 17    /    E  Нести    G  Поставить",16,Gold);
        Label(x+630,y+645,355,31,"В лагере    /    E  В счёт долга    R  Вскрыть",16,Teal);
        if(Btn(x,y+621,285,53,"Назад",true,"ESC"))Show(beforeHelp);
    }
    void Outcome()
    {
        float x=(W-702)/2,y=(H-460)/2;
        Shade(x,y,702,460);x+=43;
        bool success=game.state==End.Escaped;
        Brand(x,y+41);
        Label(x,y+87,630,74,success?"КОНТРАКТ ЗАКРЫТ":game.state==End.Wiped?"БРИГАДА ПОГИБЛА":"РЕЙС УШЁЛ",61,success?Gold:Coral,0,true);
        Label(x,y+172,630,85,success?"Вся бригада вернулась домой.\nСтоимость обратного билета удержана из зарплаты.":game.state==End.Wiped?"Лес забрал последнего рабочего.\nПопробуйте поставить прожектор и взять дробовик.":"Время посадки истекло. Для вылета нужны три объекта,\nпогашенный долг и один рабочий у трапа.",21,Snow);
        Label(x,y+272,630,46,"Смена "+game.day+"    /    Погашено "+game.paid+" из "+game.target+"    /    Трофеи "+game.kills,21,Gold);
        if(net==null&&Btn(x,y+355,294,57,"Новый контракт",true))StartContract(0);
        if(Btn(x+319,y+355,296,57,"В меню"))Home();
    }
    void Shop()
    {
        float x=(W-962)/2,y=(H-810)/2;
        Shade(x,y,962,810);x+=45;
        Label(x,y+22,540,65,"СНАБЖЕНИЕ",46,Snow,0,true);
        Label(x+445,y+26,420,53,game.cash+" кр.   /   общая касса",24,Gold,2);
        Label(x,y+89,870,30,"ГРУЗ    "+me.cargo+" / "+me.Capacity+"        Дрова   "+me.timber+"       Детали   "+me.load[2]+"       Доски на складе   "+game.boards,17,Dim);
        if(Btn(x,y+132,428,49,"Продать весь груз",me.cargo>0,"+"+me.haul+" кр.",me.cargo>0))Submit(Op.Sell);
        if(Btn(x+444,y+132,428,49,"Разобрать дрова и детали",false,"на склад",me.timber+me.load[2]>0))Submit(Op.Recycle);
        int owed=game.target-game.paid;
        Label(x,y+200,870,32,"ДОЛГ    "+owed+" кр.      /      внесено   "+game.paid+" из "+game.target,20,owed>0?Coral:Green);
        Meter(x,y+242,872,6,game.paid/(float)game.target,Gold);
        void Pay(Op op,float dx,float width,string tag){
            int pay=game.Payment(op);
            if(Btn(x+dx,y+271,width,50,tag,false,pay.ToString(),pay>0))Submit(op);
        }
        Pay(Op.Pay100,0,157,"До 100");Pay(Op.Pay500,167,160,"До 500");
        Pay(Op.Reserve,337,321,"Оставить 45 кр.");Pay(Op.Deposit,668,204,"Внести всё");
        Label(x,y+332,871,38,"В наличии     •     Дробь   "+me.ammo+"     /     Винтовочные   "+me.rounds+"     /     Вспышки   "+me.flashes+"     /     Бак   "+Mathf.CeilToInt(game.fuel)+"%",17,Snow);
        for(int i=0;i<9;i++){
            Op op=(Op)(i+8);int k=(int)op;
            int price=Contract.Costs[k];bool own=game.Own(me,op);
            if(Btn(x+i%2*444,y+385+i/2*54,428,46,Contract.Items[k],false,own?"Готово":price+" кр.",!own&&game.cash>=price))Submit(op);
        }
        Label(x,y+654,875,37,"R у дизеля переключает зарядку и прожектор. Модуль питает обе линии.",18,Dim);
        if(Btn(x+575,y+717,295,54,"Закрыть",true,"ESC"))Show(ScreenMode.Play);
        if(notice>0)Label(x,y+714,565,52,toast,20,Teal);
    }
}
