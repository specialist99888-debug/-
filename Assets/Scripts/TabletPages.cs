using UnityEngine;
using Op=Contract.ActionId;
using P=UnityEngine.Vector2;
using V=UnityEngine.Vector3;

internal sealed partial class TabletScreen
{
    static string Cash(int n)=>n.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture).Replace(',',' ');
    void Debt(){
        bool arrival=c.state==Contract.Result.Evacuation;
        int progress=arrival?c.boardValue:c.Packed;
        Label(132,177,367,32,arrival?"НА БОРТУ":"СОБРАНО ДЛЯ ПОГРУЗКИ",18,Muted,1,true);
        ink.Coins(81,234,.97f,Cream,Coal);
        Label(132,200,367,62,Cash(progress)+" / "+Cash(c.target),48,Cream,1,true);
        float fill=progress/(float)c.target;
        for(int i=0;i<10;i++){
            float x=47+i*45,lit=Mathf.Clamp01(10*fill-i);
            ink.Stripe(x,269,41,31,14,Line);
            if(lit>0)ink.Stripe(x,269,41*lit,31,14,progress>=c.target?Cool:Fire);
        }
        void Row(int index,string name,int value,Color32 colour){
            int y=316+42*index;
            ink.Tile(21,y,494,39,6,index==3?Dark:Soot);
            Label(36,y,245,39,name,21,Cream,0,true);
            Label(278,y,219,39,Cash(value)+" КР.",24,colour,2,true);
        }
        Row(0,"ПОД НАВЕСОМ",c.GroundValue,Hot);
        Row(1,"В ПЕРЕНОСКЕ",c.MovingValue,Cream);
        Row(2,"В ТРЮМЕ",c.boardValue,Cool);
        Row(3,"КАССА БРИГАДЫ",c.cash,Cream);
        Label(20,488,496,33,c.Assessing?"Премия за рейс   +"+c.serviceBonus+" кр.":c.Planning?"Выберите район на карте рейса":arrival?
            "Отнесите ящики по трапу на весы в трюме":"E под навесом у южных ворот   /   Сложить",17,Cream,1);
        Label(17,519,502,31,c.Assessing?"Выберите, лететь ли дальше":c.Landed?"Квота зависит только от груза на борту":"Погрузка после третьей ночи",16,Hot,1);
    }
    void Pack(){
        Label(21,176,302,51,"РЮКЗАК   "+p.cargo+" / "+p.Capacity,30,Cream,0,true);
        Label(302,177,212,51,Cash(p.haul)+" КР.",29,Cool,2,true);
        for(int i=0;i<6;i++){
            int y=226+30*i;
            ink.Stripe(18,y,500,28,0,i%2==0?Soot:Coal);
            Label(27,y,176,28,(i==5?"Находки":ResinField.Names[i])+"  ×"+(i==5?p.oddments:p.load[i]),16,Cream);
            int k=i==5?0:ResinField.Tool[i];
            Label(210,y,188,28,i==5?"Поиск в лесу":"["+(k+1)+"]  "+ResinField.Gear[k],15,Muted);
            Label(406,y,98,28,i==5?"Особые":c.Price(i)+" кр.",15,Hot,2);
        }
        Label(22,410,496,29,"Броня    "+p.armor+"     На продажу    "+(p.haul>0?c.BagPrice(p):0)+" кр.",17,Cream,1);
        Label(20,443,496,28,"У навеса    E   Сложить     R   Продать дешевле",17,Hot,1);
        Label(20,469,496,28,"Проданное сырьё не пойдёт в квоту",16,Muted,1);
        if(Contract.AtDesk(p))
            Chip(18,502,500,50,p.insured?"ГРУЗ ЗАСТРАХОВАН":"ЗАСТРАХОВАТЬ ГРУЗ    /    45 КР.",Act(Op.Insure),!p.insured&&c.cash>=45,!p.insured&&c.cash>=45);
        else{
            Label(24,498,488,30,"[L] Аккумулятор  ×"+p.banks+"       [K] Маяк  ×"+p.beacons+"       [H] Бинты  ×"+c.meds,16,Muted,1);
            Label(24,526,488,29,p.insured?"Груз останется с вами при первом падении":"Страховка в конторе   /   45 кр. за одну потерю",15,p.insured?Cool:Hot,1);
        }
    }
    void Order(){
        Label(25,182,490,49,"НАРЯД   /   "+c.ShiftNumber.ToString("00"),36,Cream,0,true);
        Label(25,233,490,36,"Сложите под навесом до темноты",20,Muted);
        for(int i=0;i<2;i++){
            ink.Tile(23,275+48*i,490,43,7,Soot);
            bool ok=c.delivered[c.OrderKind(i)]>=c.OrderCount(i);
            ink.Disc(46,297+48*i,7,7,ok?Cool:Fire);
            Label(68,275+48*i,421,43,c.OrderLine(i),23,ok?Cool:Cream);
        }
        bool ready=c.CanClaim&&Contract.InCamp(p);
        Chip(23,376,490,51,c.orderClaimed?"ЗАКАЗ ЗАКРЫТ":"ПРЕМИЯ    +"+c.Premium+" КР.   И БИНТ",Act(Op.Claim),ready,ready,24);
        Label(26,443,481,33,c.day==3?"ПЛАН К ВЫЛЕТУ":"ПЛАН К РАССВЕТУ",22,Hot,0,true);
        Label(230,440,280,38,c.Packed+" / "+c.AuditGoal+" КР.",23,c.Packed>=c.AuditGoal?Cool:Cream,2,true);
        Label(26,479,486,36,c.day==3?"Последняя смена. Соберите груз у трапа.":
            "Успеете к рассвету — получите деталь и бинт.",17,Cream);
        Label(26,518,486,30,"Заказов сдано   "+c.orders+"     Квота "+c.cycle+"   /   "+Cash(c.target)+" кр.",16,Muted);
    }
    void Shop(){
        bool onboard=shelf>=3;
        float top=onboard?300:266;
        Chip(18,183,45,39,"<",Prev);Chip(473,183,45,39,">",Next);
        Label(71,181,394,43,Contract.Aisles[shelf]+"    "+(shelf+1)+"/5",24,Cream,1,true);
        if(onboard){
            Photo(portrait,18,231,96,67);
            Label(124,229,385,32,"МИРА    /    Касса   "+Cash(c.cash)+" кр.",19,Hot);
            Label(124,262,386,30,c.Planning?c.AtCounter(p)?"«В лесу держись ближе к свету».":"Подойдите к стойке Миры":"Снабжение перед следующей высадкой",16,Muted);
        }else Label(19,229,496,31,"Общая касса   "+Cash(c.cash)+" кр.     "+(Contract.InCamp(p)?"База на связи":"Покупки на базе"),17,Hot,1);
        float dy=onboard?51:57;
        for(int i=0;i<Contract.Rows;i++){
            var item=Contract.Goods[shelf*Contract.Rows+i];
            string issue=c.TradeIssue(p,item.sku);
            bool can=issue=="";
            float y=top+dy*i;
            bool hover=Touch(18,y,500,dy-3,Act(item.sku),can);
            bool focus=focused==shelf*Contract.Rows+i;
            if(focus)ink.Tile(16,y-1,504,dy,6,Hot);
            ink.Tile(18,y,500,dy-3,5,hover?Cream:focus?C(0x51331f):i%2==1?Coal:Soot);
            ink.Stripe(22,y+6,3,dy-15,0,can?Fire:Line);
            int quote=Contract.Quote(p,item.sku,item.cost);
            string title=item.sku==Op.Cells?"Магний    +"+Mathf.Min(Contract.SaleFlash,Contract.FlashRoom(p)):item.name;
            Label(34,y,347,dy*.54f,title,20,hover?Coal:Cream);
            Label(34,y+dy*.46f,347,dy*.47f,Contract.PackNote(p,item.sku,item.use),15,hover?Coal:Muted);
            float small=can?0:8;
            Label(392,y-small,114,dy-3,quote>0?quote+" кр.":"",can?24:20,hover?Dark:can?Hot:Beige,2,true);
            if(!can)Label(384,y+dy*.46f,122,dy*.49f,issue,14,issue=="Есть"?Cool:Muted,2);
        }
    }
    void Chart(){
        int n=c.territory;
        Label(22,183,490,40,"КАРТА РАЙОНОВ    /    "+Cash(c.target)+" КР.",29,Cream,0,true);
        for(int i=0;i<Contract.AvailableDistricts;i++){
            bool active=n==i,locked=i>c.clearances;
            Chip(19,225+i*46,216,41,Contract.Regions[i].ToUpperInvariant(),
                Act((Op)((int)Op.Region0+i)),active,!locked&&slot==c.Captain,19);
        }
        if(Contract.AvailableDistricts==1){
            ink.Tile(19,273,215,176,6,Soot);
            Label(28,281,196,30,"ПЛАН РЕЙСА",20,Hot,1,true);
            Label(32,316,190,42,"3 дня и 3 ночи",18,Cream,1);
            Label(32,353,190,40,"Погрузка  3:30",18,Cream,1);
            Chip(26,398,200,42,"СХЕМА ЛЕСА",(int)Page.Map,false,true,19);
        }
        ink.Tile(244,225,272,224,6,Dark);
        Label(253,230,252,31,"ПРОГНОЗ",18,Hot,1,true);
        Label(251,261,258,35,c.Weather,16,Cream,1);
        Label(251,301,258,28,"СЫРЬЁ   /   ЕД.",17,Hot,1,true);
        Label(251,326,258,37,c.AreaPrice+" кр.",25,Cool,1,true);
        Label(251,370,258,28,"ОПАСНОСТИ",17,Hot,1,true);
        Label(251,402,258,35,c.AreaThreat,16,Cream,1);
        bool ready=c.ballot[slot]==Contract.Vote.Extract;
        Chip(18,462,500,54,(ready?"ОТОЗВАТЬ ГОЛОС":"НА ВЫСАДКУ")+"    "+c.Votes(Contract.Vote.Extract)+" / "+c.Majority,Act(Op.Launch),true,true,24);
        Label(18,522,500,31,slot==c.Captain?"Три дня на земле. Сложите добычу под навесом.":"Район выбирает ведущий. Решение за большинством.",16,Muted,1);
    }
    void Takeoff(){
        Photo(portrait,18,187,172,121);
        Label(203,184,309,39,"МИРА   /   ПОГРУЗКА",25,Cream,0,true);
        Label(204,226,307,37,c.Landed?"До вылета   "+Timer():"Иду на посадку",21,Hot);
        Label(204,264,307,37,"На борту   "+c.Aboard+" / "+c.Alive,19,Cream);
        Label(24,321,489,48,"В ТРЮМЕ   "+Cash(c.boardValue)+" / "+Cash(c.target),31,c.CanBoard?Cool:Hot,1,true);
        Label(18,375,500,39,"Под навесом  "+Cash(c.GroundValue)+"     Несут  "+Cash(c.MovingValue),17,Cream,1);
        bool pending=confirm==Op.Launch&&Time.unscaledTime<confirmUntil;
        Chip(19,428,498,61,(pending?"ПОДТВЕРДИТЬ":"ПОДНЯТЬ ТРАП")+"    "+c.Votes(Contract.Vote.Extract)+"/"+c.Majority,Act(Op.Launch),pending||c.ballot[slot]!=Contract.Vote.None,c.ReadyToVote,23);
        Label(18,493,500,31,!c.CanBoard?"Нужно погрузить ещё "+Cash(c.Shortfall)+" кр.":c.Signed?"Оставленная добыча пропадёт":"Для раннего вылета все должны подняться на борт",16,Hot,1);
        Label(18,524,500,29,"Оставшиеся внизу теряют снаряжение без страховки",15,Muted,1);
    }
    void Flight(){
        if(c.Planning){Chart();return;}
        if(!c.Assessing&&c.state==Contract.Result.Evacuation){Takeoff();return;}
        Photo(portrait,18,187,172,121);
        Label(204,182,311,42,"МИРА   /   ПИЛОТ",26,Cream,0,true);
        Label(204,224,309,42,c.Assessing?"Премия  +"+Cash(c.serviceBonus)+" кр.":"Осталось смен    "+c.DaysLeft+" из 3",18,Hot);
        Label(204,263,309,43,c.Assessing?"Погружено  "+Cash(c.boardValue)+" кр.":"На складе  "+Cash(c.GroundValue)+" кр.",17,c.CanBoard?Cool:Muted);
        Label(20,315,495,38, "СЛЕДУЮЩАЯ КВОТА    /    "+c.Quota(c.cycle+1)+" КР.",23,Cream,0,true);
        Label(20,354,495,28,"3 смены     Премия за новый рейс  "+c.NextBonus+" кр.",16,Muted);
        Label(20,383,495,30,"Сохранятся припасы, касса и снаряжение на борту.",16,Muted);
        if(c.state==Contract.Result.Live){
            bool ready=c.RestReady(slot),confirming=confirm==Op.RestAtCamp&&Time.unscaledTime<confirmUntil;
            string button=ready?"ОТМЕНИТЬ ГОЛОС":confirming?"ПОДТВЕРДИТЬ":"ДОЖДАТЬСЯ СУМЕРЕК";
            Chip(18,427,500,56,button+"   "+c.RestVotes+" / "+c.Alive,Act(Op.RestAtCamp),ready||confirming,c.CanRest(p)||ready,21);
            string info=c.night?"До рассвета   "+Timer():c.time<30?"Можно отдохнуть через "+Mathf.CeilToInt(30-c.time)+" с":
                c.time>=Contract.Dusk-60?"Скоро стемнеет":!Contract.InCamp(p)?"Вернитесь в лагерь для отдыха":
                !c.SafeToRest?"Сначала избавьтесь от угрозы и освободите руки":
                "Всем нужно проголосовать на базе"+(c.restWindow>0?" за "+Mathf.CeilToInt(c.restWindow)+" с":"");
            Label(18,489,500,32,info,16,Hot,1);
            Label(18,521,500,31,"Рейс после ночи "+(3*c.cycle)+"     /     Пропускается только день",16,Muted,1);
            return;
        }
        for(int i=0;i<2;i++){
            var choice=i==0?Contract.Vote.Extract:Contract.Vote.Renew;
            var op=i==0?Op.Evacuate:Op.Renew;
            bool voted=c.ballot[slot]==choice;
            bool pending=confirm==op&&Time.unscaledTime<confirmUntil;
            string label=i==0?(pending?"ДА, ЗАВЕРШИТЬ":"УЛЕТЕТЬ ДОМОЙ"):(pending?"ДА, ПРОДОЛЖИТЬ":"НОВАЯ КВОТА");
            Chip(18+255*i,428,244,61,label+"    "+c.Votes(choice)+"/"+c.Majority,Act(op),voted||pending,c.ReadyToVote&&(i==0||c.cycle<Contract.FinalTier),20);
        }
        string call="Выберите следующий рейс или вернитесь домой";
        bool ending=confirm==Op.Evacuate&&Time.unscaledTime<confirmUntil;
        bool extending=confirm==Op.Renew&&Time.unscaledTime<confirmUntil;
        if(ending)call="Вылет завершит игру для всей бригады";
        if(extending)call="Продолжить ещё 3 смены с новой квотой?";
        Label(18,496,500,32,call,16,ending?C(0xff9876):Hot,1);
        Label(18,526,500,30,ending?"Нажмите слева ещё раз, чтобы проголосовать за вылет.":
            "При продлении оставленный в лесу груз пропадёт.",15,Muted,1);
    }
    void Journal(Texture map){
        Chip(18,566,116,43,"ОБЪЕКТЫ",2,page==Page.Log);
        Chip(140,566,110,43,"СХЕМА",(int)Page.Map,page==Page.Map);
        Chip(256,566,127,43,"ЗАПИСИ",(int)Page.Stories,page==Page.Stories);
        Chip(389,566,129,43,"ПРИБОРЫ",(int)Page.Instruments,page==Page.Instruments);
        if(page==Page.Map){
            Photo(map,18,188,340,340);
            void Pin(V point,string label,Color32 tint,int size=11){
                P at=new P(188+170*point.x/District.Limit,358-170*point.z/District.Limit);
                mapInk.Disc(at.x,at.y,size+2,size+2,Dark);
                mapInk.Disc(at.x,at.y,size,size,tint);
                Label(at.x-size,at.y-size,size*2,size*2,label,14,Dark,1);
            }
            Pin(V.zero,"Б",Hot);
            for(int i=0;i<6;i++){
                var site=District.Sites[i];bool ok=c.stations[i]==2;
                Pin(site,(i+1).ToString(),ok?Cool:Cream);
                Label(368,198+i*45,151,41,(i+1)+". "+District.Names[i],15,ok?Cool:Cream);
            }
            if(c.freight.Available){
                V drop=Contract.Manifest.DropSite(c.freight.day);
                Pin(drop,"",Red,5);
            }
            for(int i=0;i<Contract.Limit;i++)if(c.beacons[i]!=null)Pin(c.beacons[i].at,"",Cool,6);
            Label(367,468,159,29,"Б   База     Сев. ↑",15,Hot);
            Label(367,496,159,29,"Маяк   /   K",15,Cool);
            Label(18,529,500,29,c.freight.Available?"Груз   /   "+c.freight.Sector+"     "+c.freight.Price+" кр.":"Груз принят. Q — короткий пеленг на базу.",16,Red,1);
        }else if(page==Page.Instruments){
            string[] lines={"[9] Детектор    /    двигайтесь на частый сигнал","[L] Аккумулятор    /    [K] Переносной маяк","[0] Ракетница    /    [Y] Дубинка","[X] Ослепить    /    [F] Фонарь","[Q] Пеленг лагеря    /    [Z] Позвать бригаду","[T] Ложный вызов после настройки вышки","[H] Бинт    /    [G] Опустить груз","Красный ящик несите в лагерь за обе ручки.","[E] Сдать груз    /    [R] Вскрыть на припасы"};
            for(int i=0;i<lines.Length;i++)Label(22,187+i*40,492,38,lines[i],18,i<7?Cream:Hot);
        }else if(page==Page.Stories){
            int count=0;
            for(int i=0;i<16;i++)if(c.ReadNote(i)){
                Label(19,186+23*count++,497,22,(i+1).ToString("00")+"    "+Contract.logs[i],15,Cream);
            }
            if(count==0){
                Label(24,222,482,47,"ЖУРНАЛ ПРОПАВШЕЙ СМЕНЫ",28,Hot,1,true);
                Label(22,289,492,37,"Записи спрятаны на старых стоянках.",19,Cream,1);
                Label(22,329,492,37,"Ищите ящики с жёлтыми лампами.",19,Cream,1);
                Label(22,385,492,37,"[6] Ключ     [J] Читать записи",18,Muted,1);
            }
        }else{
            Label(21,179,496,42,"ОБЪЕКТЫ   "+c.Completed+" / 6     ПО 200 КР.",24,Hot,0,true);
            for(int j=0;j<6;j++){
                int y=226+j*55;int phase=c.stations[j];
                ink.Tile(18,y,500,51,6,phase==2?Dark:Soot);
                Label(30,y+1,351,26,(j+1)+"    "+District.Names[j],18,Cream);
                Label(388,y+1,114,26,phase==2?"В сети":phase+" / 2",17,phase==2?Cool:Hot,2);
                Label(30,y+26,476,24,phase==2?Contract.Benefits[j]:Contract.Jobs[j,phase],15,Muted);
            }
        }
    }
}
