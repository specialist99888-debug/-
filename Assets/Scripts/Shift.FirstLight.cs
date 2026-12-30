using UnityEngine;
using V=UnityEngine.Vector3;

// The masthead, buttons and film run at native UI resolution. The scene
// behind them is the live camp, driven independently of a contract or save.
public sealed partial class Shift {
    enum Choice {None,Solo,Resume,Crew,Watch,Guide,Picture,Exit,Window,Rejoin,Cancel,Confirm,Back,Skip,Volume}
    enum Dialog {None,Replace,Quit}
    readonly struct Seat {
        public readonly Choice key;
        public readonly Rect rect;
        public Seat(Choice key,Rect rect){this.key=key;this.rect=rect;}
    }
    const float StampAt=3.72f,ReadyAt=4.23f;
    float opening,stageClock,menuGrow;
    readonly Seat[] links=new Seat[14];
    int linkCount;
    Choice markMenu=Choice.None,pressMenu=Choice.None;
    Dialog question;
    Vector2 pointer;
    bool useMouse;
    bool MainDeck=>!pictureOpen&&!voiceMenu&&mode is ScreenMode.Title or ScreenMode.Waiting;
    bool Curtain=>opening<ReadyAt&&mode==ScreenMode.Title;
    int SavedTier=>book?.LatestSolo?.tier??(book?.Entries.Count>0?book.Entries[0].tier:Mathf.Max(soloSlot?.Tier??0,crewSlot?.Tier??0));
    float SeatTime=>string.IsNullOrEmpty(returnAddress)?0:returnUntil-Time.realtimeSinceStartup;
    float MenuLeft=>Mathf.Min(W*.065f,134);
    float MenuTop=>(H-900)*.5f;
    float WatchAspect=>Mathf.Clamp(eye.aspect,1.26f,2.4f);
    void WatchReset(){
        pressMenu=markMenu=Choice.None;menuGrow=0;useMouse=false;question=Dialog.None;linkCount=0;
        pointer=Input.mousePosition;
        if(!Application.isBatchMode&&mode!=ScreenMode.Title)opening=ReadyAt;
    }
    void TitleBeat(float dt){
        if(!Application.isFocused&&!Application.isBatchMode||filming)return;
        stageClock+=dt;
        menuGrow=Mathf.MoveTowards(menuGrow,1,dt*9);
        if(!Curtain)return;
        float last=opening;
        opening=Mathf.Min(ReadyAt,opening+dt);
        void Cue(float at,string id,float gain){
            if(last<at&&opening>=at)sound.TitleSound(id,gain);
        }
        Cue(.26f,"radio",.37f);Cue(.86f,"snap",.78f);
        Cue(1.43f,"tread",.61f);Cue(2.07f,"growl",sound.Startles?.66f:.32f);
        Cue(3.41f,"arcWood",.76f);Cue(3.72f,"chop",.82f);
    }
    // A restrained dolly and a slightly lower light on the workers leave
    // the face of the bear framed in the gap between the two rooftops.
    void WatchCamera(float t,out float night,out float dusk){
        float wide=Mathf.Clamp(WatchAspect/1.778f,.83f,1.25f);
        float hold=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,3.825f,opening));
        float angle=stageClock*.264f;
        float drift=.12f*Mathf.Sin(angle);
        float cameraX=-.18f+drift;
        eye.fieldOfView=55.2f+Mathf.Max(0,1-wide)*12-9.5f*hold+(pictureOpen?(picture.fov-68)*.7f:0);
        var pos=new V(cameraX+.72f*hold,1.04f+hold*1.41f,-5.01f+.077f*Mathf.Sin(.61f*angle)+1.2f*hold);
        var look=Quaternion.Euler(-10.1f-10.2f*hold+.28f*Mathf.Sin(angle),-15.15f*wide+.37f*Mathf.Cos(angle),0);
        eye.transform.SetPositionAndRotation(pos,look);
        beast.root.SetPositionAndRotation(new V(1.14f,0,10.76f+hold*1.8f),Quaternion.Euler(0,187,0));
        beast.Pose(t,.28f*hold,false,false);
        night=.872f+.1f*hold;dusk=.199f-.125f*hold;
    }
    void WatchWorker(WorkerArt a,int i,float t){
        bool first=i==0;
        V anchor=first?new V(.848f,0,.341f):new V(-.81f,0,.86f);
        float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,3.32f,opening));
        float stare=(1+Mathf.Sin(stageClock*.63f+i))*.5f;
        a.root.SetPositionAndRotation(anchor,Quaternion.Euler(0,first?218-stare*14:Mathf.Lerp(103,14,turn)+stare*7,0));
        a.Focus(null);a.Act(0);a.Pose(t+i,0,first?0:1,false,false);
        a.LookBack(first?3:28,first?-12+stare*15:2+stare*9);
        if(first)a.Speak(.52f+.14f*stare);
        else a.PointLight(beast.Throat+V.up*(.08f+.37f*stare),turn);
    }
    static readonly Color32 tar=new(13,25,30,246),oldGold=new(255,172,54,255),linen=new(255,241,211,255),
        chill=new(188,208,218,255),pane=new(19,38,44,240),slip=new(96,114,128,175);
    void LayoutWatch(int width,int height,int tier,float back){
        float scale=Mathf.Min(width/1260f,height/900f);W=width/scale;H=height/scale;
        float x=MenuLeft,y=MenuTop;
        linkCount=0;
        void Link(Choice c,float a,float b,float w,float h){links[linkCount++]=new Seat(c,new Rect(a,b,w,h));}
        if(Curtain){Link(Choice.Skip,W-233,H-78,200,48);return;}
        if(question!=Dialog.None){
            Link(Choice.Back,x,y+613,216,66);
            Link(Choice.Confirm,x+230,y+613,231,66);return;
        }
        if(mode==ScreenMode.Waiting){Link(Choice.Cancel,x,y+574,461,68);return;}
        float row=y+(tier>0?374:407);
        if(back>0){Link(Choice.Rejoin,W-401,H-231,359,78);}
        if(tier>0){Link(Choice.Resume,x,row,461,75);row+=85;}
        Link(Choice.Solo,x,row,461,75);row+=85;
        Link(Choice.Crew,x,row,461,75);row+=87;
        Link(Choice.Picture,x,row,222,58);Link(Choice.Guide,x+235,row,226,58);
        Link(Choice.Exit,x,row+69,167,47);
        Link(Choice.Watch,W-496,H-128,454,91);
        Link(Choice.Volume,W-296,32,55,47);
        Link(Choice.Window,W-230,32,188,47);
    }
    Choice FindChoice(Vector2 point){
        for(int i=0;i<linkCount;i++)if(links[i].rect.Contains(point))return links[i].key;
        return Choice.None;
    }
    void SelectWatch(Choice next){
        if(next==markMenu)return;
        menuGrow=0;markMenu=next;
    }
    void WatchInput(){
        if(filming){FilmControl();return;}
        bool key=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space);
        bool esc=Input.GetKeyDown(KeyCode.Escape);
        bool press=Input.GetMouseButtonDown(0);
        if(Curtain){
            if(key||esc||press){
                opening=ReadyAt;ignoreClick=Time.frameCount+1;
                stageClock=ReadyAt;WatchReset();sound.EndTitleSound();
            }
            return;
        }
        if(esc){UseChoice(mode==ScreenMode.Waiting?Choice.Cancel:question==Dialog.None?Choice.Exit:Choice.Back);return;}
        LayoutWatch(Screen.width,Screen.height,SavedTier,SeatTime);
        Vector2 cursor=Input.mousePosition;
        float k=W/Screen.width;
        var hit=FindChoice(new Vector2(cursor.x,Screen.height-cursor.y)*k);
        if((cursor-pointer).sqrMagnitude>1||press){pointer=cursor;useMouse=true;}
        bool tab=Input.GetKeyDown(KeyCode.Tab);
        int delta=(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.A)||tab&&Input.GetKey(KeyCode.LeftShift))?-1:
            (Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.D)||tab)?1:0;
        int now=-1;
        for(int i=0;i<linkCount;i++)if(links[i].key==markMenu)now=i;
        if(delta!=0){
            pressMenu=Choice.None;useMouse=false;
            int dest=now<0?(delta>0?0:linkCount-1):(now+delta+linkCount)%linkCount;
            SelectWatch(links[dest].key);
        }else if(useMouse)SelectWatch(hit);
        else if(now<0)SelectWatch(links[0].key);
        if(press&&Time.frameCount>=ignoreClick)pressMenu=hit;
        Choice go=Choice.None;
        if(Input.GetMouseButtonUp(0)){if(hit==pressMenu)go=hit;pressMenu=Choice.None;}
        if(key){
            if(markMenu==Choice.None){useMouse=false;SelectWatch(links[0].key);return;}
            go=markMenu;
        }
        if(go!=Choice.None)UseChoice(go);
    }
    float beforeMute=.72f;
    void UseChoice(Choice choice){
        sound.Play("click");
        pressMenu=Choice.None;
        switch(choice){
            case Choice.Solo:
                DepartFromShip(0);break;
            case Choice.Resume:if(SavedTier>0)OpenDirectory(true);break;
            case Choice.Rejoin:if(SeatTime>0)Reconnect();break;
            case Choice.Crew:OpenDirectory();break;
            case Choice.Watch:PlayBriefing();break;
            case Choice.Guide:beforeHelp=ScreenMode.Title;Show(ScreenMode.Guide);break;
            case Choice.Picture:OpenPicture();break;
            case Choice.Volume:
                if(volume>.001f){beforeMute=volume;volume=0;}else volume=beforeMute;
                AudioListener.volume=Application.isBatchMode?0:volume;
                Save();break;
            case Choice.Exit:Ask(Dialog.Quit);break;
            case Choice.Window:ToggleDisplay();break;
            case Choice.Back:WatchReset();break;
            case Choice.Cancel:OpenDirectory(returnToBook);break;
            case Choice.Confirm:
                if(question==Dialog.Quit)ExitGame();
                else if(question==Dialog.Replace)DepartFromShip(0);
                break;
        }
    }
    void Ask(Dialog what){
        question=what;SelectWatch(Choice.Back);pressMenu=Choice.None;useMouse=false;
    }
    void PaintWatch(int width,int height,int tier,float back){
        if(overlay==null){EnsureFonts();overlay=new FieldOverlay(heavy,bold);}
        LayoutWatch(width,height,tier,back);
        overlay.Begin(width/W,W,H);drawField=overlay;
        try{
            if(filming){FilmFrame();return;}
            var pen=overlay.ink;
            float stamp=Mathf.SmoothStep(0,1,Mathf.InverseLerp(StampAt-.24f,StampAt+.1f,opening));
            float x=MenuLeft,y=MenuTop;
            // Keep the title legible even with the bright furnace on the left.
            pen.Wash(0,0,x+245,H,new Color32(5,11,22,(byte)(233*stamp)),new Color32(10,17,28,(byte)(195*stamp)));
            pen.Wash(x+245,0,Mathf.Min(W*.365f,581),H,new Color32(10,17,28,(byte)(195*stamp)),new Color32(10,13,22,0));
            pen.Wash(0,H-184,W,184,new Color32(5,11,18,0),new Color32(4,8,15,211),true);
            if(opening<StampAt){
                float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.37f,1.66f,opening));
                pen.Bar(0,0,W,H,new Color32(4,9,16,(byte)(254*alpha)));
                float m=Mathf.Min(Mathf.InverseLerp(0,.29f,opening),1-Mathf.InverseLerp(.8f,1.29f,opening));
                if(m>0){
                    for(int i=0;i<3;i++)pen.Bar(W*.5f-62+38*i,H*.5f-59,29,61,new Color(1,.58f,.147f,m),24);
                    Label(0,H*.5f+16,W,54,"С Е В Е Р",34,new Color(1,.96f,.86f,m),1,true);
                }
            }
            if(stamp>0){
                float punch=1+.249f*(1-stamp)-.02f*Mathf.Sin(3.14f*stamp);
                float w=(tier>0?443:479)*punch;
                overlay.Emblem(x+228-w/2,y+(tier>0?184:204)-w/3,w,stamp);
            }
            if(mode==ScreenMode.Waiting){
                Label(x,y+434,504,55,recovering?"ВОЗВРАЩАЕМСЯ":net?.Opening==true?"СОЕДИНЯЕМСЯ":net?.LocalId>=0?"ГОТОВИМ РЕЙС":"ИЩЕМ БРИГАДУ",40,linen,0,true);
                Label(x,y+534,668,31,net?.Opening==true&&net.Seconds>4?"Запускаем сервер после простоя. Это может занять минуту.":net?.LocalId>=0?net.Region+"    /    Комната "+net.Invitation:"Подключаемся к серверу",18,chill);
                for(int i=0;i<12;i++)
                    pen.Bar(x+1+i*38,y+518,30,7,(i+12-(int)(stageClock*8)%12)%12<3?oldGold:slip,3);
            }else if(question!=Dialog.None){
                bool leave=question==Dialog.Quit;
                Label(x,y+392,508,62,leave?"ВЫЙТИ ИЗ ИГРЫ?":"НАЧАТЬ ЗАНОВО?",42,linen,0,true);
                Label(x,y+477,566,33,leave?"Рейсы записываются отдельно на этом ПК.":"У каждого рейса своя запись.",20,chill);
                Label(x,y+510,558,33,leave?"До встречи на борту!":"Прошлые рейсы останутся доступны.",20,chill);
            }else if(!Curtain){
                if(error!=""){
                    float widthBox=Mathf.Min(W-520-x,766);
                    pen.Box(x,H-122,widthBox,55,new Color32(56,20,20,251),6);
                    pen.Bar(x,H-115,4,42,poppy);
                    Label(x+20,H-122,widthBox-38,55,error,19,linen);
                }
                for(int i=0;i<3;i++)pen.Bar(x+3+13*i,H-52,9,20,oldGold,7);
                Label(x+55,H-62,435,39,"С Е В Е Р     /     УЧАСТОК 17     /     V "+Application.version,15,chill);
            }
            for(int i=0;i<linkCount;i++)PaintChoice(links[i],tier,back);
        }finally{drawField=null;overlay.End();}
    }
    void PaintChoice(Seat s,int tier,float back){
        var b=drawField.ink;
        bool on=markMenu==s.key;
        bool main=s.key is Choice.Resume or Choice.Rejoin or Choice.Confirm||s.key==Choice.Solo&&tier<1;
        bool warm=on||main;
        float slide=on?Mathf.SmoothStep(0,6,menuGrow):0;
        float x=s.rect.x,y=s.rect.y+(on&&pressMenu==s.key?3:0),w=s.rect.width,h=s.rect.height;
        var fg=warm?tar:linen;var sub=warm?tar:oldGold;
        if(s.key==Choice.Skip){
            b.Box(x,y,w,h,new Color32(7,13,21,166),6);
            Label(x,y,w,h,"Пропустить    ESC",17,linen,1);
            return;
        }
        if(s.key==Choice.Exit){
            Color c=on?oldGold:chill;
            b.Line(x+6,y+14,x+6,y+33,2,c);
            b.Line(x+6,y+14,x+17,y+14,2,c);b.Line(x+6,y+33,x+17,y+33,2,c);
            b.Line(x+13,y+23.5f,x+29,y+23.5f,2.4f,c);
            b.Line(x+23,y+17,x+29,y+23.5f,2.4f,c);b.Line(x+23,y+30,x+29,y+23.5f,2.4f,c);
            Label(x+44+slide,y,w-52,h,"Выйти",21,c);
            return;
        }
        if(s.key==Choice.Volume||s.key==Choice.Window){
            b.Box(x,y,w,h,on?linen:new Color32(12,21,36,195),6);
            if(s.key==Choice.Window){
                Label(x+11,y,w-65,h,Screen.fullScreen?"В окно":"Во весь экран",17,fg,1);
                Label(x+w-56,y,44,h,"F11",18,sub,1,true);
            }else{
                b.Box(x+13,y+19,9,10,fg,1);b.Triangle(x+16,y+24,x+27,y+13,x+27,y+35,fg);
                if(volume>.001f){
                    for(int j=0;j<2;j++)for(int k=0;k<8;k++){
                        float a=-.77f+.1925f*k,r=9+j*5;
                        b.Line(x+26+r*Mathf.Cos(a),y+24+r*Mathf.Sin(a),x+26+r*Mathf.Cos(a+.193f),y+24+r*Mathf.Sin(a+.193f),2,sub);
                    }
                }else{b.Line(x+31,y+19,x+41,y+29,2.4f,sub);b.Line(x+31,y+29,x+41,y+19,2.4f,sub);}
            }
            return;
        }
        if(s.key==Choice.Watch){
            b.Box(x,y,w,h,new Color32(9,17,28,234),9);
            b.Box(x+13,y+13,66,65,on?linen:oldGold,5);
            b.Triangle(x+38+slide*.5f,y+31,x+38+slide*.5f,y+60,x+61+slide*.5f,y+45,tar);
            for(int side=0;side<2;side++)for(int j=0;j<6;j++)
                b.Bar(x+19+9.3f*j,y+18+side*52,5.25f,3.8f,tar);
            Label(x+100,y+10,w-115,26,"СМОТРЕТЬ ИНСТРУКТАЖ",16,on?linen:oldGold);
            Label(x+99,y+29,w-115,52,"ДОБРО ПОЖАЛОВАТЬ НА БОРТ!",27,on?oldGold:linen,0,true);
            return;
        }
        string title=s.key switch {
            Choice.Resume=>"МОИ РЕЙСЫ",Choice.Solo=>tier>0?"НОВЫЙ РЕЙС":"НАЧАТЬ РЕЙС",Choice.Crew=>"ИГРАТЬ ВМЕСТЕ",
            Choice.Rejoin=>"ВЕРНУТЬСЯ В РЕЙС",Choice.Confirm=>question==Dialog.Quit?"Выйти":"Начать",Choice.Back=>"Назад",
            Choice.Picture=>"Графика",Choice.Guide=>"Как играть",Choice.Cancel=>"Отменить",_=>""
        };
        string code=s.key switch {Choice.Resume=>"ПРОДОЛЖИТЬ",Choice.Crew=>"СЕТЬ   1–6",Choice.Solo=>"СОЛО",Choice.Rejoin=>Clock(back),_=>""};
        bool pair=s.key is Choice.Picture or Choice.Guide or Choice.Back or Choice.Confirm;
        Color32 face=on?linen:main?oldGold:pane;
        if(on&&pressMenu==s.key)face=oldGold;
        float cut=pair?7:10;
        b.Box(x,y+4,w,h,main?new Color32(181,67,18,255):new Color32(3,8,13,214),cut);
        b.Box(x,y,w,h,face,cut);
        if(!warm)b.Bar(x+cut,y,w-2*cut,1.5f,slip);
        if(on&&!pair){
            b.Triangle(x-17+slide,y+h*.5f,x-29+slide,y+h*.5f-10,x-29+slide,y+h*.5f+10,oldGold);
        }
        if(pair){
            if(s.key==Choice.Picture){
                for(int j=0;j<3;j++){
                    float a=x+23,d=y+20+j*9;
                    b.Line(a,d,a+24,d,2,sub);
                    b.Disc(a+(j==0?8:j==1?18:5),d,3.3f,fg,12);
                }
            }else if(s.key==Choice.Guide){
                for(int j=-1;j<=1;j+=2){
                    float a=x+36,d=y+20;
                    b.Line(a,d,a+12*j,d-3,2,sub);b.Line(a,d+20,a+12*j,d+17,2,sub);
                    b.Line(a+12*j,d-3,a+12*j,d+17,2,sub);b.Line(a,d,a,d+20,2,sub);
                }
            }
            bool icon=s.key==Choice.Picture||s.key==Choice.Guide;
            Label(x+(icon?56:10),y,w-(icon?74:20),h,title,21,fg,1);return;
        }
        bool compact=s.key==Choice.Rejoin;
        Label(x+24+slide,y-1,w-171,h,title,compact?24:32,fg,0,true);
        Label(x+w-138,y+1,112,h,code,17,sub,2);
    }
}
