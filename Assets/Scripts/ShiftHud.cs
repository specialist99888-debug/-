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
    void Hud()
    {
        if(Input.GetKey(KeyCode.Tab)){Journal();return;}
        float mx=W/2,my=H/2;
        bool depart=game.state==End.Evacuation;
        float left=depart?Contract.Boarding-game.time:(game.night?Contract.Length:Contract.Dusk)-game.time;
        if(me.scoped&&!me.Dead)Sight();
        if(me.panic>0)RectFill(0,0,W,H,new Color(.96f,.03f,.02f,me.panic*.34f));
        if(flare>0)RectFill(0,0,W,H,new Color(1,.89f,.66f,flare*.43f));
        if(!me.Dead){
            for(int j=-1;j<=1;j+=2){
                RectFill(mx+5*j-(j<0?8:0),my-1,8,2,Snow);
                RectFill(mx-1,my+5*j-(j<0?8:0),2,8,Snow);
            }
            RectFill(mx-1,my-1,2,2,Snow);
        }
        RectFill(26,24,297,57,Ink,9);
        Color phase=game.night?new Color(.74f,.85f,1):Gold;
        RectFill(44,40,25,25,phase,13);
        if(game.night)RectFill(51,35,21,21,Ink,11);
        else for(int i=0;i<8;i++){
            float a=i*Mathf.PI/4;
            Line(56.5f+Mathf.Cos(a)*15,52+Mathf.Sin(a)*15,4,2.5f,i*45,Gold);
        }
        Label(84,24,127,55,depart?"ВЫЛЕТ":(game.night?"НОЧЬ ":"ДЕНЬ ")+"0"+game.day,28,Snow,0,true);
        Label(197,24,109,55,Clock(left),31,left<15?Coral:phase,2,true);
        RectFill(27,89,297,35,Panel,6);
        Label(40,88,279,35,(game.powered?"ТОПЛИВО  "+Mathf.CeilToInt(game.fuel)+"%":"НЕТ ТОПЛИВА")+"   /   "+(game.boosted?"ОБЕ ЛИНИИ":game.lampOn?"ПРОЖЕКТОР":"ЗАРЯДКА"),15,game.powered?Snow:Coral);
        RectFill(W-312,24,286,99,Ink,9);
        Label(W-292,31,247,30,"ПОГАШЕНО",15,Dim);
        Label(W-292,30,247,32,game.paid+" / "+game.target,21,game.paid>=game.target?Green:Snow,2);
        Meter(W-292,70,247,7,game.paid/(float)game.target,Gold);
        Label(W-292,83,247,32,"КАССА",15,Dim);Label(W-292,81,247,32,game.cash+" кр.",22,Gold,2);
        int row=0;
        for(int i=0;i<N;i++){
            var p=game.crew[i];if(i==local||p==null)continue;
            float y=137+row++*47;
            RectFill(27,y,217,41,Panel,6);
            Label(38,y,193,26,p.name,16,p.Dead?Coral:Snow);Meter(38,y+29,189,5,p.hp*.01f,Green);
            if(p.Dead||me.Near(p.p,32))TagAt(p.p+up*2.35f,p.Dead?"SOS   "+p.name:p.name,p.Dead?Coral:Snow,145,p.Dead);
        }
        if(net!=null&&net.IsHost)Label(31,134+row*47,360,29,"IP   "+ResinNet.LocalIP(),16,Snow);
        int post=District.Site(me.p,50);
        if(me.signal>0||depart||me.Near(Contract.Dock,30)&&me.cargo>0){
            bool exit=depart&&game.CanBoard;
            V target=exit?Contract.Pier:Contract.Dock;
            if(!me.Near(target,4))TagAt(target+up*2.7f,(exit?"ТРАП   ":"БАЗА   ")+Mathf.RoundToInt(Contract.Flat(me.p-target))+" м",Gold,153,true);
        }
        if(post>=0&&game.stations[post]<2&&!me.Near(game.ConsolePos(post),3.3f)){
            var spot=game.ConsolePos(post);
            if(me.Near(spot,24))TagAt(spot+up*2.45f,"ЩИТ   "+Mathf.RoundToInt(Contract.Flat(me.p-spot))+" м",Teal,124);
        }
        RectFill(W-312,132,286,post>=0?100:67,Panel,8);
        Label(W-295,137,252,31,"ЗАПУЩЕНО   "+game.Completed+" / 3      TAB   ПЛАН",16,game.Completed>=3?Green:Gold);
        Label(W-295,165,252,29,post>=0?District.Names[post]:me.receiver>0?"МАЯК   "+Clock(me.receiver):"Q    ПЕЛЕНГ БАЗЫ   /   6%",16,Snow);
        if(post>=0)Label(W-295,193,252,27,game.stations[post]==2?"Линия запущена":Contract.Jobs[post,game.stations[post]],15,Teal);
        bool close=game.hunting&&me.Near(game.bear,38);
        if(close){
            var col=game.stun>0?Gold:Coral;
            string state=game.stun>0?"СЕРДЦЕ   "+game.stun.ToString("0.0")+" с":
                game.windup>0?"УДАР!  В СТОРОНУ":game.ward>0?"НЕВОСПРИИМЧИВ   "+Mathf.CeilToInt(game.ward)+" с":"ХОЗЯИН";
            RectFill(mx-195,24,390,72,Ink,8);
            Label(mx-180,26,360,33,state,20,col,1);
            Meter(mx-175,61,350,10,game.bossHP/Mathf.Max(1,game.bossMax),Coral);
            Meter(mx-175,77,350,5,game.stun>0?game.stun/(game.stations[4]==2?3.7f:2.95f):game.scorch/4,Gold);
        } else {
            var names=new[]{"С","СВ","В","ЮВ","Ю","ЮЗ","З","СЗ"};
            int heading=Mathf.RoundToInt(Mathf.Repeat(yaw,360))%360;
            RectFill(mx-78,28,156,34,Panel,7);
            Label(mx-77,28,154,34,names[((heading+22)/45)%8]+"    "+heading.ToString("000")+"°",18,Snow,1);
        }
        string directive=game.Danger(me);
        if(directive=="")directive=depart?!game.CanBoard?"Закройте долг и запустите 3 объекта":"К трапу на юге лагеря":
            close?game.ward>0&&game.stun<=0?"Не тратьте вспышки • Уходите":"X   Вспышка    /    Цельтесь в сердце":
            game.night?"Смола ×2   /   Избегайте шума":
            me.cargo>=me.Capacity?"Рюкзак полон • Вернитесь на базу":
            game.time>Contract.Dusk-52?"Темнеет • Проверьте заряд фонаря":
            post>=0&&game.stations[post]!=2?Contract.Jobs[post,game.stations[post]]:
            me.Near(Contract.Dock,35)&&me.cargo>0?"E   Сдать груз у терминала «Долг»":
            me.Near(V.zero,32)&&game.day==1?"Бирюзовая смола   /   5   +   держать E":
            game.CanBoard?"Продержитесь до третьего рассвета":
            "TAB   Маршруты и снаряжение";
        RectFill(mx-231,H-198,462,36,Panel,7);
        Label(mx-229,H-198,458,36,directive,18,Snow,1);
        if(game.news>0){
            RectFill(mx-372,111,744,47,Ink,5);Label(mx-368,111,736,47,game.bulletin,17,Gold,1);
        }
        string hint="",extra="";
        int who=game.Rescue(me),item=game.Find(me),job=game.NearbyJob(me);
        if(me.Dead)hint="Ждите помощи напарника или рассвета";
        else if(who>=0)hint="E     Поднять  "+game.crew[who].name;
        else if(depart&&me.Near(Contract.Pier,4.6f))hint="E     Подняться на борт";
        else if(me.Near(Contract.Dock))hint=me.cargo>0?"E     Сдать груз   +"+me.haul+" кр.":"E     Открыть терминал";
        else if(me.Near(Contract.Engine)){
            hint="E   Заправить дровами   /   R   Режим сети";
            extra=me.timber+" ед. дров   •   "+(game.charger?"Идёт зарядка фонаря":"Зарядка отключена");
        } else if(game.Locker(me)>=0){
            hint="Ящик пропавшей бригады";
            extra=me.tool==5?"Удерживайте E   /   Вскрыть ящик":"[6]    Ключ     /     удерживайте E";
        } else if(job>=0||item>=0){
            int k=job>=0? -1:field.nodes[item].kind;
            int need=job>=0?Contract.JobTool(job,game.stations[job]):ResinField.Tool[k];
            hint=job>=0?Contract.Jobs[job,game.stations[job]]:ResinField.Names[k]+"    "+game.Price(k)+" кр.";
            extra=need<0||me.tool==need?"Удерживайте E стоя на месте":"["+ (need+1)+"]    "+ResinField.Gear[need]+"     /     удерживайте E";
        } else if(me.reload>0)hint="Перезарядка…";
        else if((me.tool==2||me.tool==3)&&me.Loaded==0)hint=me.Stock==0?"Патроны закончились":"R    Перезарядить";
        if(hint!=""){
            RectFill(mx-242,my+86,484,extra==""?46:84,Ink,7);
            Label(mx-234,my+86,468,42,hint,21,Gold,1);
            if(extra!="")Label(mx-232,my+122,464,31,extra,17,Snow,1);
            if(me.task>=0)Meter(mx-207,my+155,414,6,me.progress/game.Duration(me.task),Gold);
        }
        if(notice>0){RectFill(mx-221,H-248,442,41,Ink,6);Label(mx-218,H-248,436,41,toast,20,Teal,1);}
        RectFill(26,H-133,293,109,Ink,10);
        Label(43,H-126,105,30,"ЗДОРОВЬЕ",15,Snow);Meter(148,H-116,150,12,me.hp*.01f,Coral);
        Label(43,H-96,105,30,"СИЛЫ",15,Snow);Meter(148,H-86,150,12,me.stamina*.01f,Green);
        Label(43,H-66,110,30,"F   ФОНАРЬ",15,me.Lamp?Gold:Snow);Meter(148,H-56,150,12,me.charge*.01f,Gold);
        float start=W-490;
        RectFill(start,H-150,464,45,Panel,6);
        Label(start+12,H-150,222,45,"Груз  "+me.cargo+"/"+me.Capacity+"    •    "+me.haul+" кр.",17,Snow);
        string tool=ResinField.Gear[me.tool];
        if(me.tool==2||me.tool==3)tool+="   "+me.Loaded+"/"+(me.Stock-me.Loaded);
        Label(start+175,H-150,201,45,tool,17,Gold,2);
        Label(start+377,H-150,75,45,"X  ×"+me.flashes,18,me.flashes>0?Gold:Coral,2);
        for(int i=0;i<8;i++){
            float x=start+i*59,y=H-98;
            bool available=game.CanUse(me,i),selected=me.tool==i;
            RectFill(x,y,52,73,selected?Gold:Panel,7);RectFill(x+2,y+2,48,69,Ink,6);
            if(available)Icon(x+26,y+28,i,true);
            else {RectFill(x+18,y+13,16,19,Dim,8);RectFill(x+21,y+16,10,13,Ink,4);RectFill(x+14,y+23,24,16,Dim,2);}
            Label(x+1,y+47,50,24,(i+1).ToString(),15,selected?Gold:Snow,1);
        }
        if(!me.Dead&&me.scoped){
            Line(mx-144,my,125,2,0,Ink);Line(mx+19,my,125,2,0,Ink);
            Line(mx,my-144,125,2,90,Ink);Line(mx,my+19,125,2,90,Ink);
            RectFill(mx-2,my-2,4,4,Coral,2);
            for(int i=-3;i<=3;i++)if(i!=0){
                RectFill(mx+i*30,my-6,2,12,Ink);RectFill(mx-6,my+i*30,12,2,Ink);
            }
        }

    }
}
