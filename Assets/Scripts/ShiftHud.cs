using UnityEngine;
using End=Contract.Result;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    void Meter(float x,float y,float w,float h,float value,Color color)
    {
        RectFill(x-2,y-2,w+4,h+4,Ink,4);
        RectFill(x,y,w,h,new Color(.22f,.19f,.22f),2);
        RectFill(x,y,w*Mathf.Clamp01(value),h,color,2);
    }
    void Icon(float x,float y,int slot,bool enabled)
    {
        Color metal=enabled?Snow:Dim;
        if(slot==0){
            Line(x-14,y+20,48,8,-56,new Color(.75f,.39f,.17f));
            Line(x-3,y-20,29,18,31,metal);Line(x-6,y-19,18,7,111,metal);
        } else if(slot==1){
            Line(x-14,y+7,35,22,-24,Gold);Line(x-15,y+8,11,26,-24,metal);
            Line(x-8,y+18,5,11,-24,Dim);
        } else if(slot<4){
            Line(x-21,y+9,21,13,-21,slot==2?Coral:Green);
            Line(x-6,y+1,slot==3?35:26,slot==3?4:8,-24,metal);
            if(slot==3){Line(x-6,y-6,21,6,-24,Dim);Line(x+9,y-4,14,9,66,metal);}
            else Line(x+3,y+3,17,5,-24,Gold);
        } else if(slot==4||slot==7){
            RectFill(x-10,y-11,20,27,metal,4);RectFill(x-8,y-7,16,19,slot==4?Teal:Green,3);
            RectFill(x-6,y-16,12,5,Gold,1);
            if(slot==4){Line(x,y-15,15,4,-33,Gold);Line(x+12,y-23,9,4,43,Gold);}
            else {Line(x-16,y-16,36,4,85,Dim);Line(x+16,y-16,36,4,95,Dim);}
        } else if(slot==5){
            Line(x-13,y+15,31,9,-51,metal);
            RectFill(x-3,y-17,20,19,metal,6);RectFill(x+4,y-18,9,11,Ink,2);
            RectFill(x-15,y+10,5,5,Ink,3);
        } else if(slot==Contract.Finder){
            RectFill(x-13,y-14,26,26,Gold,4);RectFill(x-10,y-11,20,13,Ink,2);
            Line(x-1,y,9,2,-63,Teal);Line(x-8,y+7,11,3,0,Teal);Line(x+9,y-20,13,4,90,metal);
            Line(x,y+12,7,9,90,metal);
        } else if(slot==Contract.Launcher){
            Line(x-15,y,33,13,-21,Coral);Line(x-13,y,18,10,102,metal);Line(x+9,y-9,8,15,-21,Gold);
            Line(x-5,y+5,9,3,-21,Dim);
        } else if(slot==Contract.Prod){
            Line(x-13,y+15,31,9,-50,metal);Line(x-13,y+15,12,10,-50,Gold);
            Line(x+3,y-10,9,4,-50,Teal);Line(x+9,y-5,9,4,-50,Teal);
            Line(x+7,y-17,9,2,34,Teal);
        } else {
            Line(x-12,y+18,36,7,-54,Gold);Line(x-14,y-20,21,7,24,metal);Line(x+4,y-12,21,7,55,metal);
        }
    }
    static string Clock(float sec)
    {
        int n=Mathf.Max(0,Mathf.CeilToInt(sec));return (n/60).ToString("00")+":"+(n%60).ToString("00");
    }
    void TagAt(V world,string text,Color color,float width,bool pin=false)
    {
        V v=eye.WorldToViewportPoint(world);
        if(!pin&&(v.z<.3f||v.y<.12f||v.y>.91f||v.x<.06f||v.x>.94f))return;
        float x=v.x*W,y=(1-v.y)*H;
        if(v.z<0){x=v.x<.5f?W:0;y=H*.49f;}
        if(x<width*.5f||x>W-width*.5f)text=x<W*.5f?"<  "+text:text+"  >";
        x=Mathf.Clamp(x,width*.5f+22,W-width*.5f-22);y=Mathf.Clamp(y,H*.21f,H*.76f);
        RectFill(x-width*.5f,y-17,width,34,Panel,5);Label(x-width*.5f,y-17,width,34,text,17,color,1);
    }
    void EdgePrompt(string text,Color color,float y){
        RectFill(W-322,y,300,36,Panel,6);
        Label(W-313,y+1,282,33,text,17,color,1);
    }
    bool dangerToast;
    float lowered;
    static readonly string[] directions={"С","СВ","В","ЮВ","Ю","ЮЗ","З","СЗ"};
    void Hud()
    {
        if(me.panel!=Contract.PanelKind.None&&!me.Dead){PanelHud();return;}
        if(game.Airborne){CabinHud();return;}
        if(Input.GetKey(KeyCode.J)){Notes();return;}
        if(Input.GetKey(KeyCode.M)){Journal();return;}
        float mx=W/2,my=H/2;
        bool depart=game.state==End.Evacuation;
        float left=depart?Contract.Boarding-game.time:(game.night?Contract.Length:Contract.Dusk)-game.time;
        if(me.ThroughScope&&!me.Dead)Sight();
        if(me.panic>0)RectFill(0,0,W,H,new Color(.96f,.03f,.02f,me.panic*.34f));
        if(flare>0)RectFill(0,0,W,H,new Color(1,.89f,.66f,flare*.43f));
        if(!me.Dead){
            for(int j=-1;j<=1;j+=2){
                RectFill(mx+5*j-(j<0?8:0),my-1,8,2,Snow);
                RectFill(mx-1,my+5*j-(j<0?8:0),2,8,Snow);
            }
            RectFill(mx-1,my-1,2,2,Snow);
        }
        bool quiet=!me.ThroughScope;
        bool camp=Contract.InCamp(me);
        if(quiet){
            RectFill(22,20,256,47,Ink,6);
            Color phase=game.night?new Color(.72f,.81f,1):Gold;
            RectFill(39,33,20,20,phase,11);
            if(game.night)RectFill(45,28,17,17,Ink,10);
            Label(71,20,112,47,depart?"ВЫЛЕТ":(game.night?"НОЧЬ ":"ДЕНЬ ")+game.ShiftNumber.ToString("00"),23,Snow,0,true);
            Label(181,20,81,47,Clock(left),25,left<18?Coral:phase,2,true);
            if(camp||game.broken||game.fuel<18||game.backup>0){
                RectFill(22,72,256,33,Panel,5);
                string energy=game.lampTrip>0?"Сбой прожектора   "+Clock(game.lampTrip):game.backup>0?"Резерв   "+Clock(game.backup):game.broken?"Дизель разбит":!game.powered?"Бак пуст":
                    "Бак  "+Mathf.CeilToInt(game.fuel)+"%    /    "+(game.boosted?"8 кВт":game.lampOn?"Прожектор":"Зарядка");
                Label(36,72,229,33,energy,16,game.broken?Coral:Snow);
            }
        }
        int row=0;
        for(int i=0;i<N;i++){
            var p=game.crew[i];if(i==local||p==null)continue;
            float y=137+row++*47;
            RectFill(27,y,217,41,Panel,6);
            bool speaking=voice?.Speaking(i)==true;
            Label(38,y,speaking?143:193,26,p.Dead?"SOS    "+p.name:p.name,16,p.Dead?Coral:Snow);
            if(speaking)VoiceMeter(187,y+5,i);
            int medic=p.Dead?game.Helper(i):-1;
            Meter(38,y+29,189,5,medic>=0?game.crew[medic].progress/Contract.AidTime:p.hp*.01f,medic>=0?Teal:Green);
            if(p.Calling&&!p.Dead&&!me.Near(p.callPoint,5)){
                float distance=Contract.Flat(p.callPoint-me.p);
                TagAt(p.callPoint+up*2.7f,"СБОР   "+p.name+"   "+Mathf.RoundToInt(distance)+" м",Teal,222,true);
            }
            else if(p.Dead&&!me.Near(p.p,2.4f))TagAt(Contract.Seated(p.p)+up*1.77f,"SOS   "+p.name+"    "+Mathf.RoundToInt(Contract.Flat(me.p-p.p))+" м",Coral,222,true);
            else if(!p.Dead&&me.Near(p.p,32))TagAt(p.p+up*2.35f,p.name,Snow,145);
        }
        if(voice!=null)MicStatus(137+row*47);
        PackIndicators();
        int post=District.Site(me.p,50);
        if(me.signal>0||depart||me.Near(Contract.Dock,30)&&me.cargo>0){
            bool exit=depart&&(game.Portage(local)||me.haul>0||game.GroundValue==0);
            V target=exit?Contract.Pier:depart||me.cargo>0?Contract.Shed:Contract.Dock;
            if(!me.Near(target,4))TagAt(target+up*2.7f,(exit?"ТРАП   ":target==Contract.Shed?"НАВЕС   ":"БАЗА   ")+Mathf.RoundToInt(Contract.Flat(me.p-target))+" м",Gold,153,true);
        }
        var parcel=game.freight;
        bool carrying=parcel.Holds(local);
        bool inReach=game.CanReachCase(local);
        if(quiet&&parcel.Available&&!carrying){
            float range=Contract.Flat(me.p-parcel.centre);
            if(me.Calling&&range>3.1f&&range<140)
                TagAt(parcel.centre+up*1.4f,"ГРУЗ   "+Mathf.RoundToInt(range)+" м",Gold,164,true);
            if(camp&&!depart&&game.time<54){
                float xr=W-322;
                RectFill(xr,123,300,59,Panel,7);
                Label(xr+15,124,270,29,"ГРУЗ 17    /    "+parcel.Price+" кр. за ящик",16,Coral);
                Label(xr+15,150,270,28,"TAB   "+parcel.Sector+"     Z   сигнал",15,Snow);
            }
        }
        if(quiet&&post>=0&&game.stations[post]<2&&game.NearbyJob(me)<0){
            var spot=game.ConsolePos(post);
            if(me.Near(spot,24)&&(post!=1||game.stations[1]==0))TagAt(spot+up*2.45f,(post==1?"ФОТО   ":post==0?game.stations[0]==0?"РОЛИК  ":"ПУЛЬТ  ":post==2&&game.stations[2]==1?"КЛЕТЬ   ":"ЩИТ   ")+Mathf.RoundToInt(Contract.Flat(me.p-spot))+" м",Teal,124);
        }
        if(quiet){
            bool here=post>=0;
            float right=W-322;
            if(here||camp||depart||game.day==1&&game.time<32||game.restWindow>0){
                RectFill(right,20,300,here||camp?97:67,Panel,7);
                Label(right+15,22,270,31,here?District.Names[post]:(depart?"Трюм   "+game.boardValue:"Собрано   "+game.Packed)+" / "+game.target,18,Snow);
                Label(right+15,51,270,30,here?SiteTitle(post):
                    depart?"Навес  "+game.GroundValue+"    Несут  "+game.MovingValue:"Смена "+game.day+" из 3      Касса "+game.cash+" кр.",16,Gold);
                if(camp&&!here)Label(right+15,80,270,28,depart?"На борту   "+game.Aboard+" / "+game.Alive+"     TAB   Вылет":game.restWindow>0?"Сумерки   "+game.RestVotes+"/"+game.Alive+"     TAB  Рейс 17":game.day==1&&game.time<22&&me.cargo==0&&game.paid==0?
                    "Первая смола    /    за северными воротами":"B   Верстак       TAB   Планшет",16,Dim);
                if(here){
                    int jobId=game.Extra(post,me);
                    string jobText=jobId>=0?(jobId==0&&game.sawTime>0?"Пила   "+Clock(game.sawTime):Contract.MachineNames[jobId]):
                        game.stations[post]==2?Contract.Rewards[post]:"Линия   "+game.stations[post]+" / 2";
                    Label(right+15,80,270,28,SiteDetail(post,jobText),16,Teal);
                    if(jobId>=0&&!me.Near(Contract.Machine(jobId),2.8f)&&me.Near(Contract.Machine(jobId),22))
                        TagAt(Contract.Machine(jobId)+up*2.15f,"+   "+Mathf.RoundToInt(Contract.Flat(me.p-Contract.Machine(jobId)))+" м",Gold,85);
                }
            }
            int heading=Mathf.RoundToInt(Mathf.Repeat(yaw,360))%360;
            RectFill(mx-63,22,126,29,Panel,6);
            Label(mx-62,22,124,29,directions[((heading+22)/45)%8]+"    "+heading.ToString("000")+"°",16,Snow,1);
        }
        if(game.breach>0&&game.assault>=0&&(camp||me.Near(V.zero,27))){
            string weak=game.assault==4?"ДИЗЕЛЬ":Contract.Sides[game.assault].ToUpperInvariant()+"   /   ВОРОТА";
            RectFill(mx-115,61,230,33,Ink,5);Label(mx-110,61,220,32,weak,17,Coral,1);
            Meter(mx-100,90,200,4,1-game.breach/1.94f,Coral);
        }else BearAlert(mx);
        if(game.news>0){
            RectFill(mx-372,111,744,47,Ink,5);Label(mx-368,111,736,47,game.bulletin,17,Gold,1);
        }
        string hint="",extra="";
        bool rifle=me.tool==2||me.tool==3;
        bool inCombat=me.panic>0||me.ShotAge>=0||me.reload>0||
            (rifle||me.tool==Contract.Launcher||me.tool==Contract.Prod)&&game.hunting&&me.Near(game.bear,30);
        int who=game.Rescue(me),item=game.Find(me),job=game.NearbyJob(me);
        int bagIndex=game.FindPack(me);
        if(me.Dead){if(quiet)RescuePanel(mx,my);}
        else if(PortHint(ref hint,ref extra)){}
        else if(carrying){
            if(game.InReceiving&&parcel.lead==local){
                hint="E   На склад   "+parcel.Price+" кр.    /    R   Сорвать пломбу";
                extra="Внутри 5 досок, 3 детали, 2 бинта и вспышки";
            }else if(game.InReceiving){
                hint="Груз в лагере    /    Решает "+game.crew[parcel.lead].name;
                extra="G   Отпустить ручки";
            }else{
                hint=parcel.Tandem?"Несите груз в лагерь вместе":"Несите груз в лагерь";
                extra=parcel.Tandem?"G   Отпустить     X   Бросить и ослепить":"G   Поставить     Z   Позвать напарника";
            }
        }
        else if(game.courier==local&&game.FieldJob(me)<0){
            hint="Свет в восточном доме или кран у лодки";
            extra="Фонари  "+Mathf.RoundToInt(Contract.Flat(me.p-Contract.Machine(7)))+" м     Кран  "+
                Mathf.RoundToInt(Contract.Flat(me.p-Contract.Wharf-Contract.DockMotor))+" м    G   Вернуть";
        }
        else if(who>=0){
            if(me.task>=game.FirstAid&&me.task<game.FirstPack)who=me.task-game.FirstAid;
            int medic=game.Helper(who);
            hint="Помощь   /   "+game.crew[who].name;
            extra=medic>=0&&medic!=local?"Помогает "+game.crew[medic].name+"    /    Прикройте":"Удерживайте E    /    Не двигайтесь";
        }
        else if(bagIndex>=0&&me.cargo<me.Capacity){
            var bag=game.lost[bagIndex];
            int take=Mathf.Min(bag.Count,me.Capacity-me.cargo);
            hint="Рюкзак   /   "+bag.owner+"     "+bag.Value+" кр.";
            extra="Удерживайте E    /    Взять "+take+" из "+bag.Count+"    /    "+Clock(bag.seconds);
        }
        else if(FixtureHint(ref hint,ref extra)){}
        else if(game.NearCache(me))hint="E     Забрать груз из тайника";
        else if(game.PanelAt(me)==Contract.PanelKind.Pressure)hint="E     Подключиться к капсуле";
        else if(game.OnDeck(me)){hint="E     Мира   /   Проверить ведомость";extra="На борту "+game.Aboard+" / "+game.Alive;}
        else if(game.AtFlight(me)){hint="E     Ведомость рейса";extra="Груз несите по трапу до жёлтой площадки";}
        else if(inReach){
            hint=parcel.lead<0?"Красный ящик   /   "+parcel.Price+" кр.":"Помочь нести   /   "+game.crew[parcel.lead].name;
            extra=parcel.lead<0?"Удерживайте E     Вдвоём быстрее":"Встаньте рядом и удерживайте E";
        }
        else if(Contract.AtBench(me))hint="E     Верстак";
        else if(Contract.AtDesk(me))hint="E     Контора   /   Страховка";
        else if(game.AtSwitch(me)){
            hint="Периметр   /   Разряд по кругу";
            extra=game.SurgeLock();
            if(extra=="")extra="Зажмите E     "+game.SurgeCost+"     29 м";
        }
        else if(Contract.AtEngine(me)){
            hint=game.broken?"E    Ремонт   /   Деталь или 45 кр.":game.fuel>=99?"Генератор   /   Полный бак":
                me.timber>0?"E   Заправить дровами   /   В наличии "+me.timber:"Для заправки принесите дрова";
            extra=game.flood&&!game.boosted?"N   Переключить на "+(game.charging?"прожектор":"зарядку"):
                game.charger?"Идёт зарядка фонаря":"Зарядка отключена";
        } else if(game.FieldJob(me)>=0){
            int task=game.FieldJob(me),need=game.WorkTool(task);
            hint=game.FieldName(task);extra=game.Condition(me,task);
            if(extra=="")extra=need<0?"Удерживайте E   /   Свободные руки":me.tool==need?"Удерживайте E":"["+(need+1)+"]    "+ResinField.Gear[need];
            if(task==game.FirstMachine+7){
                hint=game.ByWinch(me)?"Запитать лебёдку":"Включить свет на причале";
                extra=game.ByWinch(me)?"Удерживайте E   /   Тяжёлый груз, останетесь без света":"Удерживайте E   /   Зарядка и свет, груз останется в лодке";
            }
            if(task==game.FirstMachine+3){
                hint="Антенна   /   Курс "+game.Bearing+"°";
                if(game.Condition(me,task)=="")extra="Удерживайте E    /    Откроется ложный вызов [T]";
            }
        } else if(game.Locker(me)>=0){
            hint="Ящик пропавшей бригады";
            extra=me.tool==5?"Удерживайте E   /   Вскрыть ящик":"[6]    Ключ     /     удерживайте E";
        } else if(job>=0||item>=0){
            int k=job>=0? -1:field.nodes[item].kind;
            int need=job>=0?Contract.JobTool(job,game.stations[job]):ResinField.Tool[k];
            hint=job>=0?Contract.Jobs[job,game.stations[job]]:ResinField.Names[k]+"    "+game.Price(k)+" кр.";
            extra=need<0||me.tool==need?"Удерживайте E стоя на месте":"["+ (need+1)+"]    "+ResinField.Gear[need]+"     /     удерживайте E";
        }
        if(hint==""&&bagIndex>=0&&me.cargo>=me.Capacity){
            hint="Рюкзак полон";extra="Освободите место    /    "+Clock(game.lost[bagIndex].seconds);
        }
        if(quiet&&!me.Dead&&!carrying&&who<0&&bagIndex<0){
            var device=game.PanelAt(me);
            // The receiver and the bearing antenna have separate actions.
            // A secondary action must never replace a requirement for E.
            if(me.task<0&&(device==Contract.PanelKind.Power||device==Contract.PanelKind.Radio)){
                string secondary=device==Contract.PanelKind.Power?"I    Щит аварийного питания":"I    Радиопоиск тайника";
                if(hint=="")hint=secondary;
                else EdgePrompt(secondary,Teal,191);
            }
            int side=Contract.GateAt(me.p);
            if(side>=0&&game.gates[side]>0&&game.courier!=local){
                string gate="G   "+(game.open[side]?"Закрыть":"Открыть")+" ворота    "+game.gates[side]+"/3";
                EdgePrompt(gate,Gold,191);
            }
            if(me.tool==Contract.Finder||me.phase>0)DetectorHud();
        }
        if(carrying&&!game.InReceiving&&quiet){
            float bx=W-387;
            RectFill(bx,132,365,61,Panel,6);
            Label(bx+13,133,339,29,hint,18,Gold);
            Label(bx+13,161,339,26,extra,15,Snow);
            hint="";
        }
        if(quiet&&inCombat&&me.task<0&&!carrying&&!me.Dead&&hint!=""){
            EdgePrompt(hint,Gold,234);hint="";
        }
        if(!me.Dead&&quiet&&rifle&&!carrying&&me.task<0&&(me.reload>0||me.Loaded==0)){
            string status=me.reload<=0?(me.Stock==0?"Патроны закончились":"R    Перезарядить"):
                me.tool==3?(me.ReloadAge<GunTiming.Latch?"Смена магазина":"Досылание патрона"):
                me.reloadStart==0&&me.tube>=me.reloadCount?"Досылание патрона":
                "Зарядка   "+me.tube+" / 6"+(me.tube<=me.reloadStart?"":me.reloadStart==0?"     ЛКМ   Дослать":"     ЛКМ   Выстрел");
            EdgePrompt(status,me.Stock==0?Coral:Gold,H-194);
        }
        if(hint!=""&&quiet){
            RectFill(mx-242,my+86,484,extra==""?46:84,Ink,7);
            Label(mx-234,my+86,468,42,hint,21,Gold,1);
            if(extra!="")Label(mx-232,my+122,464,31,extra,17,Snow,1);
            if(me.task>=0)Meter(mx-207,my+(extra==""?122:155),414,6,me.progress/game.Duration(me.task),Gold);
        }
        if(notice>0){RectFill(mx-221,H-248,442,41,Ink,6);Label(mx-218,H-248,436,41,toast,19,dangerToast?Coral:Teal,1);}
        if(quiet){
        if(game.meds>0&&me.hp<100&&!me.Dead){
            RectFill(26,H-163,152,28,Ink,4);Label(36,H-163,135,28,"H    Бинты ×"+game.meds,16,Green);
        }
        RectFill(26,H-133,293,109,Ink,10);
        Label(43,H-126,105,30,"ЗДОРОВЬЕ",15,Snow);Meter(148,H-116,150,12,me.hp*.01f,Coral);
        Label(43,H-96,105,30,"СИЛЫ",15,Snow);Meter(148,H-86,150,12,me.stamina*.01f,Green);
        Label(43,H-66,110,30,"F   ФОНАРЬ",15,me.Lamp?Gold:Snow);Meter(148,H-56,150,12,me.charge*.01f,Gold);
        float spacing=Mathf.Min(59,(W-378)/Contract.ToolCount);
        float start=W-Contract.ToolCount*spacing-19;
        RectFill(start,H-150,W-start-26,45,Panel,6);
        Label(start+12,H-150,164,45,"Груз  "+me.cargo+"/"+me.Capacity+"     "+me.haul+" кр.",17,Snow);
        string tool=ResinField.Gear[me.tool];
        if(game.Hands(local).Manual)tool=carrying?"Груз 17":game.courier==local?"Батарея":"Руки";
        else if(me.tool==2||me.tool==3)tool+="   "+me.Loaded+"/"+(me.Stock-me.Loaded);
        else if(me.tool==Contract.Launcher)tool+="   ×"+me.rockets;
        else if(me.tool==Contract.Prod)tool+="   ×"+me.coils;
        Label(start+164,H-150,187,45,tool,17,Gold,2);
        if(spacing>=50)Label(start+357,H-150,W-start-489,45,me.armor>0?"Броня  ×"+me.armor:me.banks>0?"L  ×"+me.banks:me.beacons>0?"K  ×"+me.beacons:"",16,Teal,1);
        Label(W-114,H-150,75,45,"X  ×"+me.flashes,18,me.flashes>0?Gold:Coral,2);
        for(int i=0;i<Contract.ToolCount;i++){
            float x=start+i*spacing+(spacing-59)*.5f,y=H-98;
            bool available=game.CanUse(me,i),selected=!carrying&&me.tool==i;
            RectFill(x,y,52,73,selected?Gold:Panel,7);RectFill(x+2,y+2,48,69,Ink,6);
            if(available)Icon(x+26,y+28,i,true);
            else {RectFill(x+18,y+13,16,19,Dim,8);RectFill(x+21,y+16,10,13,Ink,4);RectFill(x+14,y+23,24,16,Dim,2);}
            Label(x+1,y+47,50,24,Contract.Key(i),15,selected?Gold:Snow,1);
        }
        }
        if(hitMarker>0&&!me.Dead){
            float k=1-hitMarker/.18f;
            Color hit=flesh?Coral:Gold;hit.a=Mathf.Clamp01(1.44f-1.42f*k);
            for(int j=0;j<4;j++){
                float angle=45+j*90,a=angle*Mathf.Deg2Rad;
                float r=9+7*k;
                Line(mx+Mathf.Cos(a)*r,my+Mathf.Sin(a)*r,9,2,angle,hit);
            }
        }
        if(!me.Dead&&me.ThroughScope){
            Line(mx-144,my,125,2,0,Ink);Line(mx+19,my,125,2,0,Ink);
            Line(mx,my-144,125,2,90,Ink);Line(mx,my+19,125,2,90,Ink);
            RectFill(mx-2,my-2,4,4,Coral,2);
            for(int i=-3;i<=3;i++)if(i!=0){
                RectFill(mx+i*30,my-6,2,12,Ink);RectFill(mx-6,my+i*30,12,2,Ink);
            }
        }

    }
}
