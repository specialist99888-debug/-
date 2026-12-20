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
        } else {
            Line(x-21,y+9,21,13,-21,slot==2?Coral:Dim);
            Line(x-6,y+1,33,7,-24,metal);Line(x-4,y+2,14,7,68,Dim);
            if(slot==3)Line(x+9,y-4,17,8,66,metal);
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
        float mx=W/2,my=H/2;
        bool depart=game.state==End.Evacuation;
        float left=depart?90-game.time:(game.night?Contract.Length:Contract.Dusk)-game.time;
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
            TagAt(p.p+up*2.35f,p.Dead?"SOS   "+p.name:p.name,p.Dead?Coral:Snow,145,p.Dead);
        }
        if(net!=null&&net.IsHost)Label(31,134+row*47,360,29,"IP   "+ResinNet.LocalIP(),16,Snow);
        bool showCamp=!me.Near(Contract.Dock,12)||me.cargo>=me.Capacity||depart;
        if(depart&&game.paid>=game.target)TagAt(Contract.Pier+up*2,"К ТРАПУ",Green,132,true);
        else if(showCamp)TagAt(Contract.Dock+up*3.1f,"БАЗА   "+Mathf.RoundToInt(Contract.Flat(me.p-Contract.Dock))+" м",Gold,153,true);
        else if(!game.night&&!me.Near(Contract.Dock,3.2f)&&me.cargo>0)TagAt(Contract.Dock+up*2.96f,"СДАТЬ",Gold,99);
        if(!game.night&&!depart&&me.cargo==0&&me.p.z<26)TagAt(new V(3,10,46),"ЛЕСОПИЛКА",Teal,139);
        if(game.hunting){
            float d=Contract.Flat(me.p-game.bear);
            var col=game.stun>0?Gold:Coral;
            if(d>10)TagAt(game.bear+up*9.85f,"ХОЗЯИН   "+Mathf.RoundToInt(d)+" м",col,176,true);
            string state=game.stun>0?"УЯЗВИМ   "+game.stun.ToString("0.0")+" с":game.windup>0?"УДАР!  ОТХОДИТЕ":"ХОЗЯИН";
            RectFill(mx-201,24,402,76,Ink,8);
            Label(mx-183,27,366,33,state,21,col,1);
            Meter(mx-180,64,360,10,game.bossHP/game.bossMax,Coral);
            Meter(mx-180,81,360,5,game.stun>0?game.stun/4.3f:game.scorch/4,Gold);
        }
        string directive=depart?game.paid<game.target?"Закройте долг и вернитесь к трапу":"Подойдите к трапу дирижабля":
            game.night?game.hunting?"ПКМ   Ослепить     /     ЛКМ   Бить в грудь":"Хозяин отступил   /   Смола ×2":
            game.time>78?"Скоро стемнеет • Вернитесь в лагерь":
            me.cargo==me.Capacity?"Рюкзак полон • Сдайте груз":
            me.cargo>0?"E   Сдать груз у терминала «Долг»":
            game.paid>=game.target?"Продержитесь до третьего рассвета":
            "E   Собрать смолу у бирюзовых меток";
        RectFill(mx-220,H-71,440,40,Panel,7);
        Label(mx-217,H-71,434,40,directive,19,Snow,1);
        if(game.news>0){
            RectFill(mx-300,125,600,46,Ink,5);Label(mx-295,125,590,46,game.bulletin,22,Gold,1);
        }
        string hint="",extra="";
        int who=game.Rescue(me),item=game.Find(me);
        if(me.Dead)hint="Ждите помощи напарника или рассвета";
        else if(who>=0)hint="E     Поднять  "+game.crew[who].name;
        else if(depart&&me.Near(Contract.Pier,4.6f))hint="E     Подняться на борт";
        else if(me.Near(Contract.Dock))hint=me.cargo>0?"E     Сдать груз   +"+me.haul+" кр.":"E     Открыть терминал";
        else if(me.Near(Contract.Engine)){
            hint="E   Заправить дровами   /   R   Режим сети";
            extra=me.timber+" ед. дров   •   "+(game.charger?"Идёт зарядка фонаря":"Зарядка отключена");
        } else if(item>=0){
            int k=field.nodes[item].kind;
            hint="E     "+ResinField.Names[k]+"     "+game.Price(k)+" кр."+(k==0?"    ×"+game.hits[item]:"");
        }
        if(hint!=""){
            RectFill(mx-250,my+86,500,49,Ink,7);Label(mx-244,my+86,488,49,hint,22,Gold,1);
            if(extra!="")Label(mx-330,my+137,660,36,extra,17,Snow,1);
        }
        if(notice>0){RectFill(mx-201,H-162,402,41,Ink,6);Label(mx-200,H-162,400,41,toast,20,Teal,1);}
        RectFill(26,H-133,293,109,Ink,10);
        Label(43,H-126,105,30,"ЗДОРОВЬЕ",15,Snow);Meter(148,H-116,150,12,me.hp*.01f,Coral);
        Label(43,H-96,105,30,"СИЛЫ",15,Snow);Meter(148,H-86,150,12,me.stamina*.01f,Green);
        Label(43,H-66,110,30,"F   ФОНАРЬ",15,me.Lamp?Gold:Snow);Meter(148,H-56,150,12,me.charge*.01f,Gold);
        float start=W-347;
        RectFill(start,H-165,320,38,Panel,6);
        Label(start+10,H-165,300,38,"Груз  "+me.cargo+"/"+me.Capacity+"    •    "+me.haul+" кр.",17,Snow);
        Label(start+10,H-165,300,38,"ПКМ   ×"+me.flashes,18,me.flashes>0?Gold:Coral,2);
        for(int i=0;i<4;i++){
            float x=start+i*82,y=H-118;
            bool available=i<2||me.weapon>=i, selected=me.tool==i;
            RectFill(x,y,74,92,selected?Gold:Panel,8);RectFill(x+3,y+3,68,86,Ink,6);
            if(available)Icon(x+37,y+35,i,true);
            else {RectFill(x+29,y+26,16,19,Dim,8);RectFill(x+32,y+29,10,13,Ink,4);RectFill(x+25,y+36,24,16,Dim,2);}
            Label(x+7,y+1,22,25,(i+1).ToString(),14,selected?Gold:Snow);
            Label(x+2,y+59,70,29,i==0?"Топор":i==1?"Свет":!available?i==2?"150":"310":me.ammo.ToString(),15,selected?Gold:Dim,1);
        }
    }
}
