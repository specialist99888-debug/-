using UnityEngine;
using Op=Contract.ActionId;

public sealed partial class Shift
{
    void CabinWorkshop(){
        float x=(W-726)*.5f,y=(H-582)*.5f;
        Shade(x,y,726,582);x+=40;
        Label(x,y+24,644,57,"БОРТОВОЙ ВЕРСТАК",37,Snow,0,true);
        Label(x,y+84,644,38,"Доски   "+game.boards+"       Детали   "+game.steel+"       Касса   "+game.cash+" кр.",21,Gold);
        Label(x,y+122,664,40,"Здесь готовимся к высадке. Укрепления ставим в лагере.",18,Dim);
        void Row(int index,Op op,string text,string price,bool ready){
            if(Btn(x,y+181+index*59,646,51,text,false,price,ready))Submit(op);
        }
        Row(0,Op.Stock,"3 доски и деталь","85 кр.",game.cash>=85);
        Row(1,Op.Shells,"Снарядить патроны",me.shellGun||me.longGun?"1 дет.":"Нет оружия",game.steel>=1&&Contract.CanCraftAmmo(me));
        Row(2,Op.FlarePack,"3 вспышки",Contract.FlashRoom(me)<3?"Нет места":"1 доска + 1 дет.",game.steel>0&&game.boards>0&&Contract.FlashRoom(me)>=3);
        Row(3,Op.Battery,"Резервная батарея",game.cell?"Готово":"1 дет. + 55 кр.",!game.cell&&game.steel>0&&game.cash>=55);
        Row(4,Op.Rig,"Дуговая лампа",game.rig?"Готово":"2 доски + 2 дет. + 70 кр.",!game.rig&&game.steel>=2&&game.boards>=2&&game.cash>=70);
        if(notice>0)Label(x,y+499,390,44,toast,18,Teal);
        if(Btn(x+425,y+493,221,53,"Закрыть",true,"B"))Show(ScreenMode.Play);
    }
    void Workshop(){
        if(game.Airborne){CabinWorkshop();return;}
        float x=(W-1030)*.5f,y=(H-810)*.5f;
        Shade(x,y,1030,810);x+=40;
        Label(x,y+21,540,60,"ВЕРСТАК",43,Snow,0,true);
        Label(x+365,y+25,580,46,"Доски   "+game.boards+"      Детали   "+game.steel+"      Касса   "+game.cash+" кр.",23,Gold,2);
        Label(x,y+84,940,36,"Дрова и детали из рюкзака можно разобрать до сдачи груза. Ворота открываются клавишей G рядом с ними.",17,Dim);
        void Choice(Op op,float dx,float dy,string text,string cost,bool ready=true){
            if(Btn(x+dx,y+dy,464,47,text,false,cost,ready))Submit(op);
        }
        Choice(Op.Recycle,0,133,"Разобрать груз","+"+(me.timber*(game.stations[0]==2?3:2))+" д.   +"+me.load[2]+" дет.",me.timber+me.load[2]>0);
        Choice(Op.Stock,484,133,"Купить 3 доски и деталь","85 кр.",game.cash>=85);
        for(int i=0;i<4;i++){
            int hp=game.gates[i];
            float dy=204+i*57;
            string condition=hp==0?game.ruin[i]?"Восстановить":"Строить":hp==3?"Построено":"Чинить";
            Choice((Op)((int)Op.GateN+i),0,dy,Contract.Sides[i]+"   /   "+condition,hp==3?"3 / 3":game.Planks(i)==1?"1 доска":"2 доски",hp<3);
            Choice((Op)((int)Op.SnareN+i),484,dy,"Растяжка   /   "+Contract.Sides[i],game.traps[i]?"Взведена":"1 доска + 1 дет.",!game.traps[i]);
        }
        Label(x,y+431,943,35,"ЭЛЕКТРОСЕТЬ И СНАРЯЖЕНИЕ",17,Gold);
        Choice(Op.Repair,0,476,"Ремонт дизеля",game.broken?"1 дет. или 45 кр.":"Исправен",game.broken);
        Choice(Op.Battery,484,476,"Резервная батарея",game.cell?"Готово":"1 дет. + 55 кр.",!game.cell);
        bool fit=Contract.CanCraftAmmo(me);
        Choice(Op.Shells,0,535,"Снарядить патроны",fit?"1 дет.":me.shellGun||me.longGun?"Нет места":"Нет оружия",fit);
        Choice(Op.FlarePack,484,535,"Собрать 3 вспышки",Contract.FlashRoom(me)<3?"Нет места":"1 доска + 1 дет.",Contract.FlashRoom(me)>=3);
        Choice(Op.Rig,0,594,"Дуговая лампа",game.rig?"Готово":"2 д. + 2 дет. + 70 кр.",!game.rig);
        Label(x+485,y+594,463,49,"Лампа срабатывает сама при приближении Хозяина.",16,Dim);
        Label(x,y+660,947,42,"Батарея включается при аварии на "+(game.relay?"105":"65")+" с. Растяжка одноразовая. Смена продолжается.",18,Snow);
        if(notice>0)Label(x,y+720,610,47,toast,20,Teal);
        if(Btn(x+656,y+715,292,55,"Закрыть",true,"B"))Show(ScreenMode.Play);
    }
    static readonly string[] pages={
        "Не давай ему зайти за спину. Антон ударил первым. Зря.",
        "Бег слышно за полкилометра. А меня он прошёл мимо.",
        "Трос на ноге. Нас спасла только вспышка Лёхи.",
        "Если слышишь крылья, лучше переждать без света.",
        "Тот в каске звал нас по рации. У него нет позывного.",
        "После вспышки осталась трещина в груди. Видел пульс.",
        "Ключи от служебных комнат хранились на почте и у егеря."
    };
    void Notes(){
        float x=(W-1120)*.5f,y=(H-766)*.5f;
        Shade(x,y,1120,766);x+=40;
        Label(x,y+24,511,59,"РАДИОЖУРНАЛ   /   17",39,Snow,0,true);
        if(game.ForestEnabled){
            Label(x+526,y+22,508,32,"ЯРОСТЬ ХОЗЯИНА   "+game.Rage+" / 100",20,game.Rage>=55?Coral:Gold,0,true);
            Label(x+526,y+53,508,27,"Убитые звери злят его. Сутки без охоты снимают 12 очков.",15,Dim);
        }
        Label(x,y+90,495,30,"ЗАПИСИ ПРОШЛОЙ СМЕНЫ",17,Gold);
        int row=0;
        for(int i=0;i<16;i++)if(game.ReadNote(i)){
            Label(x,y+126+row*32,493,29,(i+1).ToString("00")+"    "+Contract.logs[i],16,Snow);row++;
        }
        if(row==0)Label(x,y+129,490,50,"Ищите ящики с жёлтыми лампами у стоянок.",17,Dim);
        Label(x+526,y+90,505,30,game.instructions!=0?"ПОМЕТКИ БРИГАДЫ":"НА ПОЛЯХ СХЕМЫ",17,Gold);
        for(int i=0;i<pages.Length;i++)
            Label(x+526,y+126+i*37,508,34,game.Knows(i)&&i<Contract.Tips.Length?game.Clue(i):i==0||i==6||row>=i?pages[i]:"Нужна следующая запись",17,game.Knows(i)?Teal:i==0||i==6||row>=i?Snow:Dim);
        Label(x+526,y+412,500,35,"МОДЕРНИЗАЦИИ БРИГАДЫ",17,Gold);
        for(int i=0;i<6;i++)Label(x+526,y+452+i*30,509,30,District.Names[i]+"    /    "+Contract.Rewards[i],16,game.Perk(i)?Green:Dim);
        Label(x,y+664,1020,36,"Карты доступа   "+(game.keyring>>12)+"        H    Бинты   "+game.meds+"        T    Ложный вызов   "+(game.transmitter?Clock(game.radioDelay):"нет частоты"),18,Teal);
        Label(x,y+704,1020,37,"Запитайте объект или найдите карту, чтобы войти в служебку на юго-востоке. Отпустите J для выхода.",16,Dim);
    }
}
