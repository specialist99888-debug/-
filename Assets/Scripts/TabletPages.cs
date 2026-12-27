using UnityEngine;
using Op=Contract.ActionId;
using P=UnityEngine.Vector2;
using V=UnityEngine.Vector3;

internal sealed partial class TabletScreen
{
    static string Cash(int n)=>n.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture).Replace(',',' ');
    void Pay(float x,Op command,int cap){
        int n=c.Payment(command,p);
        bool ready=n>0,hover=Touch(x,399,245,101,Act(command),ready);
        Color32 bg=hover?Bright:ready?Cream:C(0x938e77);
        ink.Tile(x,407,238,101,10,ready?Fire:Dark,7);
        ink.Tile(x,399,238,100,10,bg,7);
        ink.Coins(x+55,447,1.04f,Coal,bg);
        Label(x+92,402,137,37,"ВНЕСТИ",29,Coal,1,true);
        Label(x+92,432,137,64,(ready?n:cap).ToString(),53,Dark,1,true);
    }
    void Debt(){
        ink.Coins(86,236,1.16f,Cream,Coal);
        Label(132,182,367,74,Cash(c.paid)+" / "+Cash(c.target),52,Cream,1,true);
        float fill=c.paid/(float)c.target;
        for(int i=0;i<10;i++){
            float x=108+i*37,lit=Mathf.Clamp01(10*fill-i);
            ink.Stripe(x,256,34,41,20,C(0x807d6b));
            if(lit>0)ink.Stripe(x,256,34*lit,41,20,c.paid>=c.target?Cool:Fire);
        }
        ink.Tile(29,314,478,71,12,Line);ink.Tile(32,317,472,65,10,Coal);
        ink.Tile(57,337,45,28,4,Cream,-3);
        ink.Stripe(62,329,46,6,6,Cream);
        ink.Stripe(65,345,20,5,0,Coal);
        Label(124,317,178,61,"КАССА",33,Cream,0,true);
        Label(273,317,201,60,Cash(c.cash),40,Cream,2,true);
        if(c.paid>=c.target){
            ink.Tile(21,400,494,99,9,Dark);
            Label(28,404,480,45,"КВОТА ВЫПОЛНЕНА",35,Cool,1,true);
            Label(28,451,480,38,c.Landed?"Новая квота после отлёта":"Следующая квота   "+Cash(c.Quota(c.cycle+1))+" кр.",21,Cream,1);
        }else{Pay(18,Op.Pay100,100);Pay(273,Op.Pay500,500);}
        int all=c.Payment(Op.Deposit,p);
        if(all>0)Chip(19,518,499,36,"ВНЕСТИ ВСЁ    /    "+Cash(all)+" КР.",Act(Op.Deposit),false,true,18);
        else Label(17,515,503,40,!Contract.InCamp(p)?"Для расчёта вернитесь на базу":c.paid>=c.target?"Продайте лишний груз во вкладке «Груз»":"Принесите ресурсы в лагерь для оплаты",17,Cream,1);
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
        bool here=Contract.InCamp(p);
        Label(22,409,496,28,"На счету за сырьё    "+Cash(c.receipts)+" кр.     Броня    "+p.armor,16,Cream,1);
        Chip(18,444,242,47,"СДАТЬ  +"+p.haul+" КР.",Act(Op.Sell),here&&p.haul>0,here&&p.haul>0);
        Chip(270,444,248,47,"ОСТАВИТЬ 45 КР.",Act(Op.Reserve),false,c.Payment(Op.Reserve,p)>0);
        if(Contract.AtDesk(p))
            Chip(18,502,500,50,p.insured?"ГРУЗ ЗАСТРАХОВАН":"ЗАСТРАХОВАТЬ ГРУЗ    /    45 КР.",Act(Op.Insure),!p.insured&&c.cash>=45,!p.insured&&c.cash>=45);
        else{
            Label(24,498,488,30,"[L] Аккумулятор  ×"+p.banks+"       [K] Маяк  ×"+p.beacons+"       [H] Бинты  ×"+c.meds,16,Muted,1);
            Label(24,526,488,29,p.insured?"Груз останется с вами при первом падении":"Страховка в конторе   /   45 кр. за одну потерю",15,p.insured?Cool:Hot,1);
        }
    }
    void Order(){
        Label(25,182,490,49,"НАРЯД   /   "+c.ShiftNumber.ToString("00"),36,Cream,0,true);
        Label(25,233,490,36,"Сдайте на базе до темноты",20,Muted);
        for(int i=0;i<2;i++){
            ink.Tile(23,275+48*i,490,43,7,Soot);
            bool ok=c.delivered[c.OrderKind(i)]>=c.OrderCount(i);
            ink.Disc(46,297+48*i,7,7,ok?Cool:Fire);
            Label(68,275+48*i,421,43,c.OrderLine(i),23,ok?Cool:Cream);
        }
        bool ready=c.CanClaim&&Contract.InCamp(p);
        Chip(23,376,490,51,c.orderClaimed?"ЗАКАЗ ЗАКРЫТ":"ПРЕМИЯ    +"+c.Premium+" КР.   И БИНТ",Act(Op.Claim),ready,ready,24);
        Label(26,443,481,33,c.day==3?"ПЛАН К ВЫЛЕТУ":"ПЛАН К РАССВЕТУ",22,Hot,0,true);
        Label(230,440,280,38,c.paid+" / "+c.AuditGoal+" КР.",23,c.paid>=c.AuditGoal?Cool:Cream,2,true);
        Label(26,479,486,36,c.day==3?"Последняя смена. Сдайте квоту до отлёта.":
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
            Label(124,262,386,30,c.AtCounter(p)?"«В лесу держись ближе к свету».":c.Landed?"Поднимитесь по трапу к прилавку":"Прилёт после каждой третьей ночи",16,Muted);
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
    void Flight(){
        Photo(portrait,18,187,172,121);
        Label(204,182,311,42,"МИРА   /   ПИЛОТ",26,Cream,0,true);
        Label(204,224,309,42,c.state==Contract.Result.Evacuation?c.Landed?"До отлёта   "+Timer():"Иду на посадку":"Осталось смен    "+c.DaysLeft+" из 3",18,Hot);
        Label(204,263,309,43,c.CanBoard?"Квота "+c.cycle+" принята":"До квоты  "+Cash(c.Shortfall)+" кр.",17,c.CanBoard?Cool:Muted);
        Label(20,315,495,38, "СЛЕДУЮЩАЯ КВОТА    /    "+c.Quota(c.cycle+1)+" КР.",23,Cream,0,true);
        Label(20,354,495,28,"3 смены     Премия за новый рейс  "+c.NextBonus+" кр.",16,Muted);
        Label(20,383,495,30,"Сохранятся касса, снаряжение и оборона базы.",16,Muted);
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
        string call=!c.Landed?"Рейс после ночи "+(3*c.cycle)+"     Трап к югу от базы":!c.CanBoard?
            "Сдайте квоту на базе до отлёта":!c.Signed?"Один из голосующих должен быть у трапа":"Без большинства за вылет игра продолжится.";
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
            for(int i=0;i<16;i++)if(c.Opened(i)){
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
