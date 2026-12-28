using UnityEngine;

public sealed partial class Shift
{
    int connectionTab=3;
    float copiedUntil;
    bool alternateCopied;
    void ConnectMenu(){
        float x=(W-820)/2,y=(H-724)/2;
        Shade(x,y,820,724);x+=45;
        Brand(x,y+30);
        Label(x,y+70,382,73,"ИГРАТЬ ВМЕСТЕ",54,Snow,0,true);
        if(connectionTab!=2&&crewSlot?.Tier>0){
            if(Btn(x+403,y+80,127,49,"Новая",!resumeCrew))resumeCrew=false;
            if(Btn(x+540,y+80,190,49,"Квота "+crewSlot.Tier,resumeCrew,"Загрузить"))resumeCrew=true;
        }
        Label(x,y+144,710,29,"ПОЗЫВНОЙ  /  ДО ШЕСТИ ИГРОКОВ",16,Gold);
        alias=GUI.TextField(new Rect(x,y+178,730,50),alias,20,inputStyle);
        void Tab(int id,float dx,float width,string title){
            if(Btn(x+dx,y+258,width,50,title,connectionTab==id)){
                connectionTab=id;GUI.FocusControl(null);error="";
            }
        }
        Tab(3,0,153,"Интернет");
        Tab(0,162,180,"LAN / Radmin");
        Tab(1,351,144,"Сервер");
        Tab(2,504,226,"По приглашению");
        if(connectionTab==3){
            Label(x,y+326,730,40,"ЗАКРЫТАЯ КОМНАТА    /    ДО 6 ИГРОКОВ",18,Gold);
            Label(x,y+372,730,38,"1    Создайте комнату и скопируйте код в лобби.",21,Snow);
            Label(x,y+414,730,38,"2    Друзья выберут «По приглашению» и вставят код.",21,Snow);
            Label(x,y+465,730,32,"PeerServer Cloud связывает игроков. Мир работает на ПК ведущего.",17,Dim);
            Label(x,y+498,730,32,"Прямой UDP     Участники видят сетевые адреса друг друга.",17,Dim);
            if(Btn(x,y+580,465,60,"Создать комнату",true,"ПО КОДУ")){DepartFromShip(4,resumeCrew);return;}
            if(Btn(x+485,y+580,245,60,"Назад",false,"ESC"))Home();
            Label(x,y+660,730,29,"Если не получается войти, выберите LAN / Radmin или свой сервер.",16,Dim);
            return;
        }
        bool guest=connectionTab==2,proxy=connectionTab==1;
        string vpn=guest||proxy?null:ResinNet.RadminIP();
        string first=guest?"Вставьте код комнаты или полное приглашение ведущего.":
            proxy?"Используйте адрес запущенного ретранслятора ResinRelay.":vpn!=null?"Выберите сеть, в которой вы видите друг друга.":"В одной сети оставьте поле пустым. Игра подставит "+ResinNet.LocalIP()+".";
        string second=guest?"Код BR17 открывает интернет-комнату. Для LAN нужен адрес с кодом.":
            proxy?"Укажите адрес запущенного сервера. Стандартный порт UDP 37118.":"Для интернета укажите доступный извне адрес и откройте UDP 37117.";
        Label(x,y+331,730,33,first,19,Snow);
        if(vpn==null)Label(x,y+366,730,32,second,18,Dim);
        else {
            if(Btn(x,y+368,347,40,"Моя сеть",string.IsNullOrWhiteSpace(publicEndpoint),ResinNet.LocalIP())){
                publicEndpoint="";GUI.FocusControl(null);error="";
            }
            if(Btn(x+359,y+368,371,40,"Radmin VPN",publicEndpoint.Trim()==vpn,vpn)){
                publicEndpoint=vpn;GUI.FocusControl(null);error="";
            }
        }
        Label(x,y+418,725,29,guest?"ПРИГЛАШЕНИЕ":proxy?"АДРЕС РЕТРАНСЛЯТОРА":"АДРЕС ВЕДУЩЕГО  /  НЕОБЯЗАТЕЛЬНО",16,Gold);
        Rect input=new Rect(x,y+454,guest?577:730,51);
        if(guest){
            addr=GUI.TextField(input,addr,210,inputStyle);
            if(Btn(x+588,y+454,142,50,"Вставить")){
                string code=GUIUtility.systemCopyBuffer?.Trim()??"";
                if(CrewAddress.Parse(code,true,out _)){addr=code;error="";}
                else {addr="";error="В буфере обмена нет приглашения этой версии игры.";}
                GUI.FocusControl(null);
            }
        }else if(proxy)relayHost=GUI.TextField(input,relayHost,176,inputStyle);
        else publicEndpoint=GUI.TextField(input,publicEndpoint,176,inputStyle);
        string dest=proxy?"@"+relayHost.Trim().TrimStart('@'):guest?addr:publicEndpoint;
        bool valid=!proxy&&!guest&&string.IsNullOrWhiteSpace(dest)||
            CrewAddress.Parse(dest,guest,out var entry)&&(guest||entry.viaRelay==proxy);
        string hint=valid?guest?"Приглашение распознано":"В лобби вы сможете скопировать приглашение.":
            guest?"Ожидается код BR17 или адрес с кодом бригады":proxy?"Например   relay.example.org:37118":"Укажите IPv4 или имя узла и порт.";
        if(error!=""&&!valid)hint=error;
        Label(x,y+519,730,33,hint,17,valid?Teal:Dim);
        if(Btn(x,y+580,465,60,guest?"Подключиться":"Создать бригаду",valid,"",valid)){DepartFromShip(guest?2:proxy?3:1,!guest&&resumeCrew);return;}
        if(Btn(x+485,y+580,245,60,"Назад",false,"ESC"))Home();
        Label(x,y+660,730,29,"Доступ по приглашению     FishNet    /    "+Application.version+"     Все участники на одной версии",16,Dim);
    }
    void InviteButton(float x,float y,float width,float height){
        bool ready=net.Ready&&net.RelayReady;
        bool copied=Time.unscaledTime<copiedUntil;
        string alt=null;
        bool two=ready&&!net.Online&&!net.ThroughRelay&&CrewAddress.ForAdapter(net.Invitation,ResinNet.RadminIP(),out alt);
        float other=two?(width>520?264:157):0;
        string label=net.Online?"Скопировать код комнаты":two&&width<=520?"Приглашение":"Скопировать приглашение";
        if(Btn(x,y,width-(two?other+12:0),height,ready?copied&&!alternateCopied?"Скопировано":label:
            net.Online?net.Reconnecting?"Возвращаем связь с сервисом…":"Создаём комнату…":net.ThroughRelay?"Подключение к ретранслятору…":"Открываем порт…",false,"",ready)){
            GUIUtility.systemCopyBuffer=net.Invitation;alternateCopied=false;copiedUntil=Time.unscaledTime+2.8f;
        }
        if(two&&Btn(x+width-other,y,other,height,copied&&alternateCopied?"Скопировано":
            width>520?"Скопировать для Radmin":"Radmin VPN")){
            GUIUtility.systemCopyBuffer=alt;alternateCopied=true;copiedUntil=Time.unscaledTime+2.8f;
        }
    }
    static Color LatencyColor(int ms)=>ms==0?Dim:ms<110?Teal:ms<200?Gold:Coral;
    void Lobby(){
        float x=(W-752)/2,y=(H-822)/2;
        Shade(x,y,752,822);x+=45;
        Brand(x,y+31);
        Label(x,y+70,660,69,"СБОР БРИГАДЫ",52,Snow,0,true);
        Label(x,y+141,662,36,(net.Online?"Интернет    /    По коду":(net.ThroughRelay?"Ретранслятор   ":"Прямое соединение   ")+net.Endpoint.TrimStart('@'))+
            (client?"   /   "+net.PingText:""),19,Teal);
        if(net.IsHost)InviteButton(x,y+196,662,50);
        else Label(x,y+196,662,50,"Смена начнётся по команде ведущего",20,Snow);
        for(int i=0;i<N;i++){
            float v=y+272+48*i;
            RectFill(x,v,662,41,Panel,5);
            var member=game.crew[i];
            Label(x+16,v,451,41,"0"+(i+1)+"     "+(member?.name??"Свободно"),19,member==null?Dim:Snow);
            if(member!=null&&voice?.Speaking(i)==true)VoiceMeter(x+458,v+11,i);
            if(net.IsHost&&member!=null&&i!=0){
                int ms=net.GuestPing(i);
                Label(x+503,v,139,41,ms>0?ms+" мс":"Замер…",17,LatencyColor(ms),2);
            }else Label(x+503,v,139,41,i==0?"ВЕДУЩИЙ":i==local?"ВЫ":"",16,Gold,2);
        }
        if(voice!=null&&voice.Problem!="")Label(x,y+567,662,43,voice.Problem,18,Coral);
        else if(voice?.Starting==true)Label(x,y+567,662,43,"Подключаю микрофон…",20,Gold);
        else if(voice?.Capturing==true)Label(x,y+567,662,43,"Говорю   /   слышит вся бригада",20,Teal);
        else Label(x,y+567,662,43,"Квота бригады   "+game.target+" кр.     /     3 смены",21,Snow);
        VoiceButton(x,y+627,662,47);
        if(net.IsHost){
            bool ready=net.Ready&&(net.RelayReady||net.Reconnecting&&net.HasGuests);
            if(Btn(x,y+711,406,60,"Начать смену",ready,"",ready)){
                game.gathering=false;sendAt=0;Show(ScreenMode.Play);sound.Play("dawn");
            }
        }else Label(x,y+711,406,60,"Ждём старта от ведущего…",20,Gold);
        if(Btn(x+428,y+711,234,60,"Выйти",false,"ESC"))Home();
    }
}
