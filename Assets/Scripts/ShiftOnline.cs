using UnityEngine;

public sealed partial class Shift
{
    int connectionTab;
    float copiedUntil;
    bool alternateCopied;
    void ConnectMenu(){
        float x=(W-820)/2,y=(H-724)/2;
        Shade(x,y,820,724);x+=45;
        Brand(x,y+30);
        Label(x,y+70,710,73,"ИГРАТЬ ВМЕСТЕ",54,Snow,0,true);
        Label(x,y+144,710,29,"ПОЗЫВНОЙ  /  ДО ШЕСТИ ИГРОКОВ",16,Gold);
        alias=GUI.TextField(new Rect(x,y+178,730,50),alias,20,inputStyle);
        void Tab(int id,float dx,float width,string title){
            if(Btn(x+dx,y+258,width,50,title,connectionTab==id)){
                connectionTab=id;GUI.FocusControl(null);error="";
            }
        }
        Tab(0,0,222,"Создать бригаду");
        Tab(1,234,217,"Ретранслятор");
        Tab(2,463,267,"По приглашению");
        bool guest=connectionTab==2,proxy=connectionTab==1;
        string vpn=guest||proxy?null:ResinNet.RadminIP();
        string first=guest?"Вставьте всю строку приглашения, которую прислал ведущий.":
            proxy?"Если ведущий за NAT, всем достаточно одного сервера ResinRelay.":vpn!=null?"Выберите сеть, в которой вы видите друг друга.":"В одной сети оставьте поле пустым. Игра подставит "+ResinNet.LocalIP()+".";
        string second=guest?"Она содержит адрес и секретный код вашей бригады.":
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
                if(CrewAddress.Parse(code,true,out _))addr=code;
                else error="В буфере обмена нет приглашения этой версии игры.";
                GUI.FocusControl(null);
            }
        }else if(proxy)relayHost=GUI.TextField(input,relayHost,176,inputStyle);
        else publicEndpoint=GUI.TextField(input,publicEndpoint,176,inputStyle);
        string dest=proxy?"@"+relayHost.Trim().TrimStart('@'):guest?addr:publicEndpoint;
        bool valid=!proxy&&!guest&&string.IsNullOrWhiteSpace(dest)||
            CrewAddress.Parse(dest,guest,out var entry)&&(guest||entry.viaRelay==proxy);
        string hint=valid?guest?"Приглашение распознано":"В лобби вы сможете скопировать приглашение.":
            guest?"Формат   адрес:порт#код":proxy?"Например   relay.example.org:37118":"Укажите IPv4 или имя узла и порт.";
        if(error!=""&&!valid)hint=error;
        Label(x,y+519,730,33,hint,17,valid?Teal:Dim);
        if(Btn(x,y+580,465,60,guest?"Подключиться":"Создать бригаду",valid,"",valid)){StartContract(guest?2:proxy?3:1);return;}
        if(Btn(x+485,y+580,245,60,"Назад",false,"ESC"))Home();
        Label(x,y+660,730,29,"Доступ по приглашению    •    FishNet    /    "+Application.version+"    •    Все участники на одной версии",16,Dim);
    }
    void InviteButton(float x,float y,float width,float height){
        bool ready=net.Ready&&net.RelayReady;
        bool copied=Time.unscaledTime<copiedUntil;
        string alt=null;
        bool two=ready&&!net.ThroughRelay&&CrewAddress.ForAdapter(net.Invitation,ResinNet.RadminIP(),out alt);
        float other=two?(width>520?264:157):0;
        string label=two&&width<=520?"Приглашение":"Скопировать приглашение";
        if(Btn(x,y,width-(two?other+12:0),height,ready?copied&&!alternateCopied?"Скопировано":label:
            net.ThroughRelay?"Подключение к ретранслятору…":"Открываем порт…",false,"",ready)){
            GUIUtility.systemCopyBuffer=net.Invitation;alternateCopied=false;copiedUntil=Time.unscaledTime+2.8f;
        }
        if(two&&Btn(x+width-other,y,other,height,copied&&alternateCopied?"Скопировано":
            width>520?"Скопировать для Radmin":"Radmin VPN")){
            GUIUtility.systemCopyBuffer=alt;alternateCopied=true;copiedUntil=Time.unscaledTime+2.8f;
        }
    }
    void Lobby(){
        float x=(W-752)/2,y=(H-822)/2;
        Shade(x,y,752,822);x+=45;
        Brand(x,y+31);
        Label(x,y+70,660,69,"СБОР БРИГАДЫ",52,Snow,0,true);
        Label(x,y+141,662,36,(net.ThroughRelay?"Ретранслятор   ":"Прямое соединение   ")+net.Endpoint.TrimStart('@')+
            (client?"   /   "+net.Ping+" мс":""),19,Teal);
        if(net.IsHost)InviteButton(x,y+196,662,50);
        else Label(x,y+196,662,50,"Смена начнётся по команде ведущего",20,Snow);
        for(int i=0;i<N;i++){
            float v=y+272+48*i;
            RectFill(x,v,662,41,Panel,5);
            var member=game.crew[i];
            Label(x+16,v,451,41,"0"+(i+1)+"     "+(member?.name??"Свободно"),19,member==null?Dim:Snow);
            if(member!=null&&voice?.Speaking(i)==true)VoiceMeter(x+458,v+11,i);
            Label(x+503,v,139,41,i==0?"ВЕДУЩИЙ":i==local?"ВЫ":"",16,Gold,2);
        }
        if(voice!=null&&voice.Problem!="")Label(x,y+567,662,43,voice.Problem,18,Coral);
        else if(voice?.Starting==true)Label(x,y+567,662,43,"Подключаю микрофон…",20,Gold);
        else if(voice?.Capturing==true)Label(x,y+567,662,43,"Говорю   /   слышит вся бригада",20,Teal);
        else Label(x,y+567,662,43,"Общий долг   "+game.target+" кр.     /     3 смены",21,Snow);
        VoiceButton(x,y+627,662,47);
        if(net.IsHost){
            bool ready=net.Ready&&net.RelayReady;
            if(Btn(x,y+711,406,60,"Начать смену",ready,"",ready)){
                game.gathering=false;sendAt=0;Show(ScreenMode.Play);sound.Play("dawn");
            }
        }else Label(x,y+711,406,60,"Ждём старта от ведущего…",20,Gold);
        if(Btn(x+428,y+711,234,60,"Выйти",false,"ESC"))Home();
    }
}
