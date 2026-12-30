using System;
using UnityEngine;
using Flight=FlightBook.Record;

public sealed partial class Shift
{
    const int PageSize=4;
    static readonly Color32 pineDark=new(10,21,28,251),pinePanel=new(23,39,45,255),
        pineRise=new(36,56,61,255),pineLine=new(61,81,83,255),pineMuted=new(160,182,183,255);
    float copiedUntil;
    Vector2 routePointer,pressedAt;
    bool routeDown,routeUp,routePress,allText;
    int typing;
    static Color LatencyColor(int ms)=>ms==0?Dim:ms<110?Teal:ms<200?Gold:Coral;
    void CopyRoom(){
        if(net==null||!net.Ready)return;
        GUIUtility.systemCopyBuffer=net.Invitation;copiedUntil=Time.unscaledTime+2.7f;
    }
    void InviteButton(float x,float y,float width,float height){
        if(Btn(x,y,width,height,Time.unscaledTime<copiedUntil?"Код скопирован":"Скопировать код",false,net.Invitation,net.Ready))CopyRoom();
    }
    void PasteRoom(){
        string code=NorthSession.Normalize(GUIUtility.systemCopyBuffer);
        error=code.Length==0?"Скопируйте 8 символов кода из приглашения.":"";
        if(code.Length>0){invitation=NorthSession.FormatCode(code);allText=false;}
        typing=2;
    }
    void HandleTyping(){
        if(!Application.isFocused)return;
        bool ctrl=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
        if(Input.GetKeyDown(KeyCode.Tab)){typing=typing==1?2:1;allText=true;return;}
        if(ctrl&&Input.GetKeyDown(KeyCode.V)&&typing!=1){PasteRoom();return;}
        if(ctrl&&Input.GetKeyDown(KeyCode.A)){allText=true;return;}
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){
            if(typing==2)JoinCode();else typing=0;
            return;
        }
        if(typing==0)return;
        string s=typing==1?alias:invitation;
        string chars=ctrl&&Input.GetKeyDown(KeyCode.V)?GUIUtility.systemCopyBuffer:Input.inputString;
        if(Input.GetKeyDown(KeyCode.Delete)){s="";allText=false;}
        if(chars!=null&&chars.Length<=256)foreach(char c in chars){
            if(c=='\b'){s=allText||s.Length==0?"":s.Substring(0,s.Length-1);allText=false;continue;}
            if(!char.IsLetterOrDigit(c)&&c!=' '&&c!='-'&&c!='_')continue;
            if(allText){s="";allText=false;}
            if(s.Length<(typing==1?20:12))s+=typing==1?c:char.ToUpperInvariant(c);
            error="";
        }
        if(typing==1)alias=s;else invitation=s;
    }
    void JoinCode(){
        string code=NorthSession.Normalize(invitation);
        if(code==""){error="Проверьте код. Нужны восемь букв или цифр.";typing=2;return;}
        typing=0;BeginOnline("join",code);
    }
    bool Hit(float x,float y,float w,float h,bool enabled=true){
        if(!enabled)return false;
        Rect r=new(x,y,w,h);
        if(!r.Contains(routePointer)||!routeUp||!r.Contains(pressedAt))return false;
        routeUp=false;sound?.Play("click");typing=0;allText=false;return true;
    }
    bool RouteButton(float x,float y,float w,float h,string title,bool main=false,bool enabled=true,int size=20){
        bool over=enabled&&new Rect(x,y,w,h).Contains(routePointer);
        Color32 bg=over?linen:main&&enabled?oldGold:enabled?pineRise:pinePanel;
        Color32 fg=over||main&&enabled?pineDark:enabled?linen:pineMuted;
        RectFill(x,y+3,w,h,main&&enabled?new Color32(170,71,20,255):under,6);
        RectFill(x,y,w,h,bg,6);
        Label(x+9,y,w-18,h,title,size,fg,1);
        return Hit(x,y,w,h,enabled);
    }
    void RouteInput(int fieldId,float x,float y,float w,string value,string hint){
        bool active=fieldId==typing;
        RectFill(x,y,w,54,active?oldGold:pineLine,5);
        RectFill(x+2,y+2,w-4,50,pineDark,4);
        if(active&&allText)RectFill(x+9,y+8,w-18,38,pineRise,3);
        bool showCursor=active&&!allText&&Time.unscaledTime%.94f<.53f;
        Label(x+15,y,w-28,54,string.IsNullOrEmpty(value)&&!active?hint:value+(showCursor?"|":""),
            fieldId==2?25:21,string.IsNullOrEmpty(value)&&!active?pineMuted:linen);
        if(Hit(x,y,w,54)){typing=fieldId;allText=true;}
    }
    void Bars(float x,float y,int ping){
        var c=LatencyColor(ping);
        int n=ping==0?0:ping<85?4:ping<145?3:ping<220?2:1;
        for(int i=0;i<4;i++)RectFill(x+i*7,y+16-i*5,4,5+i*5,i<n?c:pineLine,1);
    }
    void PaintRooms(int width,int height,bool input=true){
        if(overlay==null){EnsureFonts();overlay=new FieldOverlay(heavy,bold);}
        float scale=Mathf.Min(width/1320f,height/900f);W=width/scale;H=height/scale;
        bool enabled=input&&Application.isFocused&&Time.frameCount>=ignoreClick&&!Application.isBatchMode;
        routePointer=enabled?new Vector2(Input.mousePosition.x,height-Input.mousePosition.y)/scale:new Vector2(-60,-60);
        routeDown=enabled&&Input.GetMouseButtonDown(0);
        if(routeDown){routePress=true;pressedAt=routePointer;}
        routeUp=enabled&&routePress&&Input.GetMouseButtonUp(0);
        if(!enabled||routeUp)routePress=false;
        overlay.Begin(scale,W,H);drawField=overlay;
        try{
            RectFill(0,0,W,H,new Color32(6,12,22,171));
            if(mode==ScreenMode.Lobby)Lobby();
            else ConnectMenu();
        }finally{drawField=null;overlay.End();}
    }
    int BookCount=>(book?.Entries.Count??0)+(soloSlot?.Tier>0?1:0)+(crewSlot?.Tier>0?1:0);
    void ConnectMenu(){
        float x=(W-1200)/2,y=(H-800)/2;
        var link=directory;
        bool saves=connectionTab==1,ready=link?.DirectoryReady==true&&link.Error==null;
        RectFill(x,y,1200,800,pineDark,13);
        RectFill(x+31,y,1138,4,oldGold);
        Brand(x+34,y+29);
        Label(x+31,y+60,620,78,"ИГРАТЬ ВМЕСТЕ",54,linen,0,true);
        int ms=ready?link.Ping:0;
        if(ready){
            Bars(x+730,y+81,ms);
            Label(x+771,y+69,235,44,link.Region+"    /    "+link.PingText,19,LatencyColor(ms));
        }else if(!saves){
            Label(x+669,y+69,329,44,link?.Error!=null?"СЕРВЕР НЕДОСТУПЕН":link?.Seconds>5?"ЗАПУСК СЕРВЕРА":"ПОДКЛЮЧЕНИЕ",18,oldGold,2);
        }
        if(RouteButton(x+1027,y+65,139,47,"Назад   ESC",false,true,18)){Home();return;}
        float left=x+32,top=y+149;
        RectFill(left,top,365,605,pinePanel,9);
        float a=left+22;
        Label(a,top+15,322,32,"ВАШ ПОЗЫВНОЙ",16,pineMuted);
        RouteInput(1,a,top+54,321,alias,"Лесоруб");
        RectFill(a,top+131,321,1,pineLine);
        Label(a,top+147,321,41,"У МЕНЯ ЕСТЬ КОД",27,linen,0,true);
        RouteInput(2,a,top+198,201,invitation,"XXXX-XXXX");
        if(RouteButton(a+210,top+198,111,51,"Вставить",false,true,17))PasteRoom();
        if(RouteButton(a,top+266,321,51,"Войти по коду",true)){JoinCode();return;}
        RectFill(a,top+344,321,1,pineLine);
        Label(a,top+358,321,42,"СОБРАТЬ БРИГАДУ",27,linen,0,true);
        if(RouteButton(a,top+413,157,44,"По коду",!openParty,true,17))openParty=false;
        if(RouteButton(a+166,top+413,155,44,"Для всех",openParty,true,17))openParty=true;
        Label(a,top+464,321,51,openParty?"Комнату увидят все игроки.":"В списке комнат вас не будет.",16,pineMuted);
        bool canCreate=!ready||link.Free>0;
        if(RouteButton(a,top+524,321,56,canCreate?"Создать комнату":"Все комнаты заняты",canCreate,canCreate)){
            BeginOnline("create");return;
        }
        float rx=x+423;
        if(RouteButton(rx,top,222,52,"Открытые комнаты",!saves,true,18)){
            connectionTab=0;page=0;error="";returnToBook=false;RefreshDirectory();return;
        }
        if(RouteButton(rx+232,top,194,52,"Мои рейсы    "+BookCount,saves,true,18)){
            connectionTab=1;returnToBook=true;page=0;error="";return;
        }
        if(!saves&&RouteButton(rx+589,top,154,52,"Обновить",false,link==null||Time.unscaledTime-lastRefresh>1.8f,17)){
            error="";RefreshDirectory();return;
        }
        RectFill(rx,top+72,743,1,pineLine);
        if(saves)SavedPage(rx,top+90);
        else DirectoryPage(rx,top+90,ready,link);
        string info=error;
        if(info==""&&saves&&book?.Unreadable>0)info="Повреждённые записи пропущены    /    "+book.Unreadable;
        if(info==""&&saves&&book?.Recovered>0)info="Восстановлено из резервной копии    /    "+book.Recovered;
        Label(x+33,y+757,1132,39,info==""?(saves?"Автосохранение на этом ПК. Для сетевого рейса нужен интернет.":"Один код для всей бригады    /    До шести игроков"):info,
            16,info==""?pineMuted:oldGold);
    }
    void DirectoryPage(float x,float y,bool ready,NorthSession link){
        var rooms=link?.Rooms??Array.Empty<NorthSession.Listing>();
        if(!ready||rooms.Length==0){
            drawField.Photo("BaseS",x,y,743,266);
            bool errorNow=link?.Error!=null;
            string header=errorNow?"НЕТ СВЯЗИ С СЕРВЕРОМ":!ready?"ИЩЕМ БРИГАДЫ":link.Free==0?"ВСЕ КОМНАТЫ ЗАНЯТЫ":"ПОКА НЕТ ОТКРЫТЫХ КОМНАТ";
            Label(x,y+277,740,59,header,34,linen,0,true);
            string hint=errorNow?link.Error:!ready?"Первый запуск после простоя может занять около минуты.":
                link.Free==0?"Если друзья уже играют, попросите у них код.":"Создайте открытую комнату или позовите друзей по коду.";
            Label(x,y+332,739,44,hint,19,chill);
            if(errorNow){
                if(RouteButton(x,y+410,306,59,"Повторить подключение",true))RefreshDirectory();
            }else if(ready&&link.Free>0){
                if(RouteButton(x,y+410,326,59,"Создать открытую комнату",true)){openParty=true;BeginOnline("create");}
            }else if(!ready){
                for(int i=0;i<12;i++)RectFill(x+i*31,y+416,25,6,(i+12-(int)(Time.unscaledTime*8)%12)%12<3?oldGold:pineRise,1);
            }
            return;
        }
        const int across=2;
        page=Mathf.Clamp(page,0,(rooms.Length-1)/across);
        bool loose=false;
        for(int i=0;i<rooms.Length;i++){
            var room=rooms[i];loose|=room.Count<N;
            if(i/across!=page)continue;
            float w=rooms.Length-page*across==1?743:363;
            if(PartyTile(x+(i%across)*380,y,w,room)){
                BeginOnline("join",room.Code);return;
            }
        }
        if(RouteButton(x,y+455,236,54,"Быстрый вход",loose,loose)){BeginOnline("quick");return;}
        if(rooms.Length>across)Pager(x+433,y+455,rooms.Length,across);
        else Label(x+251,y+457,489,48,"Список обновляется автоматически",17,pineMuted,2);
    }
    bool PartyTile(float x,float y,float w,NorthSession.Listing room){
        bool join=room.Count<N;
        bool hover=join&&new Rect(x,y,w,431).Contains(routePointer);
        RectFill(x,y,w,431,hover?pineRise:pinePanel,9);
        string view=room.Phase switch {
            0=>"BaseE",1 or 4=>"AirshipBow",3=>"PierW",
            _=>room.Map==1?"PierW":room.Day==1?"BaseS":"MillS"
        };
        drawField.Photo(view,x+9,y+8,w-18,176);
        var phase=FlightPhaseName(room.Phase);
        bool night=room.Phase==2&&room.Time>=Contract.Dusk;
        if(room.Phase==2)phase=night?"Ночь":"День";
        Stamp(room.Phase==2?night?17:16:room.Phase==0?27:30,x+15,y+191,31);
        Label(x+55,y+186,w-170,40,phase,18,ice);
        for(int i=0;i<N;i++)RectFill(x+w-112+i*16,y+204,12,8,i<room.Count?oldGold:pineLine,2);
        Label(x+19,y+224,w-131,44,room.Name,25,linen);
        Label(x+w-104,y+224,84,44,room.Count+" из 6",19,linen,2);
        Label(x+19,y+267,w-38,35,"Квота "+Mathf.Max(1,room.Tier)+"    /    День "+Mathf.Max(1,room.Day)+
            (room.Phase==2?"    /    "+Clock((night?Contract.Length:Contract.Dusk)-room.Time)+(night?" до утра":" до ночи"):""),17,chill);
        string district=Contract.Regions[Mathf.Clamp(room.Map,0,Contract.Regions.Length-1)];
        string sky=Contract.Forecast[Mathf.Clamp(room.Weather,0,Contract.Forecast.Length-1)];
        Label(x+19,y+304,w-38,38,district+"    /    "+sky,17,pineMuted);
        RectFill(x+17,y+358,w-34,55,!join?pineDark:hover?linen:oldGold,5);
        Label(x+17,y+358,w-34,55,join?"Войти в комнату":"Все места заняты",21,join?pineDark:pineMuted,1);
        return Hit(x,y,w,431,join);
    }
    static string FlightPhaseName(int p)=>p switch{0=>"Сбор бригады",1=>"На борту",3=>"Погрузка",4=>"Расчёт",_=>"В лесу"};
    bool RouteCard(float x,float y,string title,string hint,int phase,string action,bool enabled){
        bool hover=enabled&&new Rect(x,y,743,98).Contains(routePointer);
        RectFill(x,y,743,98,hover?pineRise:pinePanel,7);
        drawField.Photo(phase switch{0=>"BaseE",1 or 4=>"AirshipBow",3=>"PierW",_=>"MillS"},x+10,y+9,143,80);
        Label(x+172,y+10,399,39,title,24,linen);
        Label(x+172,y+52,411,34,hint,17,pineMuted);
        RectFill(x+588,y+24,139,50,!enabled?pineDark:hover?linen:oldGold,5);
        Label(x+591,y+24,133,50,action,18,enabled?pineDark:pineMuted,1);
        return Hit(x,y,743,98,enabled);
    }
    void Pager(float x,float y,int count,int perPage=PageSize){
        int pages=Math.Max(1,(count+perPage-1)/perPage);
        page=Mathf.Clamp(page,0,pages-1);
        if(RouteButton(x,y,91,51,"Раньше",false,page>0,17))page--;
        Label(x+96,y,117,53,(page+1)+"  /  "+pages,19,linen,1);
        if(RouteButton(x+217,y,93,51,"Дальше",false,page+1<pages,17))page++;
    }
    void SavedPage(float x,float y){
        int count=BookCount,n=book?.Entries.Count??0;
        if(count==0){
            drawField.Photo("AirshipBow",x,y,743,260);
            Label(x,y+286,738,57,"ЗДЕСЬ БУДУТ ВАШИ РЕЙСЫ",34,linen,0,true);
            Label(x,y+342,739,43,"Новый рейс сохраняется отдельно. Начните соло или соберите бригаду.",18,chill);
            if(RouteButton(x,y+422,284,55,"Начать соло",true))DepartFromShip(0);
            return;
        }
        for(int i=0;i<PageSize&&i+page*PageSize<count;i++){
            int index=page*PageSize+i;
            if(index>=n){
                bool oldCrew=index-n>0||soloSlot?.Tier<1;
                if(RouteCard(x,y+i*109,oldCrew?"Архив бригады   /   0.9":"Соло   /   0.9","Старая квота откроется в отдельном сольном рейсе",1,"Открыть",true)){
                    var slot=oldCrew?crewSlot:soloSlot;
                    InitContract();
                    try{
                        slot.Restore(game);flightId=Guid.NewGuid().ToString("N");game.OnRenewed=SaveQuota;
                        game.Add(0,ResinNet.CleanName(alias));game.OpenBridge(savedRoutes,savedNotes);
                        game.instructions=savedTips;game.gathering=false;Show(ScreenMode.Play);EnterPhase();SoloSave();
                    }catch(Exception){game=null;OpenDirectory(true,"Не удалось открыть старую квоту.");}
                    return;
                }
                continue;
            }
            var item=book.Entries[index];
            string kind=item.Online?"Бригада  "+NorthSession.FormatCode(item.code):"Соло  /  "+item.name;
            string subtitle="Квота "+item.tier+"    /    День "+item.day+"    /    "+item.Date.ToString("dd.MM.yyyy   HH:mm");
            if(RouteCard(x,y+i*109,kind,subtitle,item.phase,item.ended?"Завершён":"Продолжить",!item.ended)){
                ResumeRun(item);return;
            }
        }
        Label(x,y+452,423,54,"На этом компьютере    /    "+count,17,pineMuted);
        if(count>PageSize)Pager(x+433,y+454,count);
    }
    void Lobby(){
        float x=(W-1096)/2,y=(H-720)/2;
        RectFill(x,y,1096,720,pineDark,11);
        RectFill(x+26,y,1044,4,oldGold);
        Brand(x+32,y+24);Label(x+32,y+65,700,60,"СБОР БРИГАДЫ",47,linen,0,true);
        Bars(x+795,y+74,net.Ping);
        Label(x+833,y+62,234,44,net.Region+"    /    "+net.PingText,19,LatencyColor(net.Ping));
        float a=x+33,b=y+154;
        drawField.Photo("AirshipBow",a,b,392,214);
        RectFill(a,b+214,392,192,pinePanel,5);
        Label(a+16,b+224,361,31,net.Public?"ОТКРЫТАЯ КОМНАТА":"ТОЛЬКО ПО КОДУ",16,ice,1);
        Label(a+16,b+258,361,65,net.Invitation,49,linen,1,true);
        if(RouteButton(a+17,b+333,358,53,Time.unscaledTime<copiedUntil?"Код скопирован":"Скопировать код",false,!net.Closing))CopyRoom();
        Label(a,b+417,392,35,"Отправьте этот код друзьям",17,pineMuted,1);
        float right=x+452;
        for(int i=0;i<N;i++){
            var p=game.crew[i];
            float v=b+i*69;
            RectFill(right,v,611,61,p==null?new Color32(20,32,39,255):pinePanel,5);
            Label(right+16,v,49,61,"0"+(i+1),22,p==null?pineLine:oldGold,0,true);
            Label(right+69,v,276,61,p?.name??"Свободно",21,p==null?pineMuted:linen);
            if(p==null)continue;
            if(voice?.Speaking(i)==true)VoiceMeter(right+336,v+20,i);
            string role=i==net.Leader?i==local?"Вы ведёте":"Ведущий":i==local?"Вы":"";
            Label(right+382,v,116,61,role,16,ice,2);
            int ms=net.GuestPing(i);
            Label(right+506,v,90,61,ms>0?ms+" мс":"Замер…",17,LatencyColor(ms),2);
        }
        string message=voice?.Problem;
        if(string.IsNullOrEmpty(message))message=notice>0?toast:net.Closing?"Записываем рейс…":"Квота "+game.cycle+"    /    "+game.target+" кр.    /    День "+game.day+" из 3";
        Label(right,b+418,610,35,message,18,chill);
        if(RouteButton(a,y+626,156,56,"Выйти",false,!net.Closing)){ExitRun();return;}
        if(RouteButton(a+167,y+626,225,56,"Голосовой чат",false,voice!=null&&!net.Closing))voiceMenu=true;
        if(net.Captain){
            bool ready=net.Ready&&!net.Started&&!net.Closing;
            if(RouteButton(right,y+626,611,56,net.Started?"Запускаем…":"Начать рейс",ready,ready,23))net.Command("start");
        }else Label(right,y+626,611,56,"Ждём старта от ведущего",22,oldGold,1);
    }
}
