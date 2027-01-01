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
        if(net?.Stalled==true){
            RectFill(W*.5f-182,104,364,42,Panel,6);
            Label(W*.5f-178,104,356,42,"Связь прервалась. Ждём сервер…",18,Gold,1);
        }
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
        if(quiet&&drawField!=null)ClockFace(camp,depart,left);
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
            if(camp&&!depart&&game.time<54&&drawField!=null&&!TapeVisible())FreightPlaque(parcel.Sector,parcel.Price);
        }
        if(quiet&&post>=0&&game.stations[post]<2&&game.NearbyJob(me)<0){
            var spot=game.ConsolePos(post);
            if(me.Near(spot,24)&&(post!=1||game.stations[1]==0))TagAt(spot+up*2.45f,(post==1?"ФОТО   ":post==0?game.stations[0]==0?"РОЛИК  ":"ПУЛЬТ  ":post==2&&game.stations[2]==1?"КЛЕТЬ   ":"ЩИТ   ")+Mathf.RoundToInt(Contract.Flat(me.p-spot))+" м",Teal,124);
        }
        if(quiet&&drawField!=null){
            if(post>=0&&!depart)LocationPlaque(post);
            else if(camp||depart||game.day==1&&game.time<32||game.restWindow>0)QuotaPlaque(camp,depart);
            Compass(mx);
        }
        if(game.breach>0&&game.assault>=0&&(camp||me.Near(V.zero,27))){
            string weak=game.assault==4?"ДИЗЕЛЬ":Contract.Sides[game.assault].ToUpperInvariant()+"   /   ВОРОТА";
            RectFill(mx-115,61,230,33,Ink,5);Label(mx-110,61,220,32,weak,17,Coral,1);
            Meter(mx-100,90,200,4,1-game.breach/1.94f,Coral);
        }else BearAlert(mx);
        if(game.news>0){
            bool working=game.FixtureAt(me)!=Contract.Fixture.None||game.Portage(local)||Contract.AtShed(me)||
                         me.task>=game.hits.Length&&me.task<game.FirstAid;
            float y=game.AtRanger(me)?193:working?165:111,w=Mathf.Min(744,W-702);
            RectFill(mx-w*.5f,y,w,47,Ink,5);
            Label(mx-w*.5f+6,y,w-12,47,game.bulletin,17,Gold,1);
        }
        string hint="",extra="";
        bool rifle=me.tool==2||me.tool==3;
        bool inCombat=me.panic>0||me.ShotAge>=0||me.reload>0||
            (rifle||me.tool==Contract.Launcher||me.tool==Contract.Prod)&&game.hunting&&me.Near(game.bear,30);
        int who=game.Rescue(me),item=game.Find(me),job=game.NearbyJob(me);
        int bagIndex=game.FindPack(me);
        if(me.Dead){if(quiet)RescuePanel(mx,my);}
        else if(settingTrap&&RangerHint(ref hint,ref extra)){}
        else if(SetHint(ref hint,ref extra)){}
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
        else if(RangerHint(ref hint,ref extra)){}
        else if(FixtureHint(ref hint,ref extra)){}
        else if(game.NearCache(me))hint="E     Забрать груз из тайника";
        else if(game.PanelAt(me)==Contract.PanelKind.Pressure)hint="E     Подключиться к капсуле";
        else if(game.OnDeck(me)){hint="E     Мира   /   Проверить ведомость";extra="На борту "+game.Aboard+" / "+game.Alive;}
        else if(game.AtFlight(me)){hint="E     Ведомость рейса";extra="Груз несите по трапу до жёлтой площадки";}
        else if(inReach){
            hint=parcel.lead<0?"Красный ящик   /   "+parcel.Price+" кр.":"Помочь нести   /   "+game.crew[parcel.lead].name;
            extra=parcel.lead<0?"Удерживайте E     Вдвоём быстрее":"Встаньте рядом и удерживайте E";
        }
        else if(game.TrophyAt(me) is Contract.Animal trophy){
            hint="E   "+Contract.TrophyLabel(trophy)+"    /    "+Contract.TrophyPrice(trophy)+" кр.";
            extra=me.cargo>=me.Capacity?"Освободите одно место":"Ярость Хозяина   "+game.Rage+" / 100";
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
        } else if(game.FieldJob(me) is var opened&&game.ChestReady(opened)){
            hint="E   Забрать припасы";
            extra=game.ChestContents(opened);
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
            int box=game.FirstLocker+game.Locker(me);
            bool unsealed=game.ChestReady(box);
            hint=unsealed?"E   Забрать припасы":"Ящик пропавшей бригады";
            extra=unsealed?game.ChestContents(box):me.tool==5?"Удерживайте E   /   Вскрыть ящик":"[6]    Ключ     /     удерживайте E";
        } else if(job>=0||item>=0){
            int k=job>=0? -1:field.nodes[item].kind;
            int need=job>=0?Contract.JobTool(job,game.stations[job]):ResinField.Tool[k];
            hint=job>=0?Contract.Jobs[job,game.stations[job]]:ResinField.Names[k]+"    "+game.Price(k)+" кр.";
            extra=need<0||me.tool==need?"Удерживайте E стоя на месте":"["+ (need+1)+"]    "+ResinField.Gear[need]+"     /     удерживайте E";
        }
        if(hint==""&&bagIndex>=0&&me.cargo>=me.Capacity){
            hint="Рюкзак полон";extra="Освободите место    /    "+Clock(game.lost[bagIndex].seconds);
        }
        if(quiet&&!me.Dead&&!carrying&&!game.Tunes(local)&&who<0&&bagIndex<0){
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
            bool instruments=drawField!=null&&!depart&&game.fieldOps&&
                ((post==3||game.OnRescueBand(me))&&RelayHud()||post==4&&CultureHud()||post==5&&ChannelHud());
            if(!instruments&&(me.tool==Contract.Finder||me.phase>0))DetectorHud();
        }
        if(carrying&&!game.InReceiving&&quiet){
            float bx=W-387;
            RectFill(bx,132,365,61,Panel,6);
            Label(bx+13,133,339,29,hint,18,Gold);
            Label(bx+13,161,339,26,extra,15,Snow);
            hint="";
        }
        if(quiet&&inCombat&&!settingTrap&&!game.AtRanger(me)&&me.task<0&&!carrying&&!me.Dead&&hint!=""){
            EdgePrompt(hint,Gold,234);hint="";
        }
        if(!me.Dead&&quiet&&rifle&&!carrying&&!game.Tunes(local)&&me.task<0&&(me.reload>0||me.Loaded==0)){
            string status=me.reload<=0?(me.Stock==0?"Патроны закончились":"R    Перезарядить"):
                me.tool==3?(me.ReloadAge<GunTiming.Latch?"Смена магазина":"Досылание патрона"):
                me.reloadStart==0&&me.tube>=me.reloadCount?"Досылание патрона":
                "Зарядка   "+me.tube+" / 6"+(me.tube<=me.reloadStart?"":me.reloadStart==0?"     ЛКМ   Дослать":"     ЛКМ   Выстрел");
            EdgePrompt(status,me.Stock==0?Coral:Gold,H-194);
        }
        if(quiet){RangerLabels(mx,my,inCombat);if(!carrying&&TapeVisible())TapeReadout();}
        if(me.Dressing)hint="";
        if(hint!=""&&quiet&&drawField!=null)Prompt(hint,extra,mx,my);
        if(notice>0){RectFill(mx-221,H-248,442,41,Ink,6);Label(mx-218,H-248,436,41,toast,19,dangerToast?Coral:Teal,1);}
        if(quiet&&drawField!=null){Vitals();if(game.Tunes(local)&&!me.Dead)SetHud();else Belt(carrying);}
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
