using UnityEngine;
using Fx=Contract.Fixture;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    bool CultureHint(Fx at,ref string hint,ref string extra){
        if(at!=Fx.Still&&at!=Fx.Bypass)return false;
        var a=game.culture;
        hint=at==Fx.Still?"Криостат":"Обходной клапан";
        if(game.stations[4]<2)extra="Подайте питание на анализатор";
        else if(at==Fx.Bypass){
            hint=a.relief>0?"Охлаждение   "+Clock(a.relief):a.returnTime>0?"Откроется через "+Clock(a.returnTime):"E   Открыть клапан на 8 с";
            extra="Замедляет поток и расширяет зону стабилизации";
        }else if(a.Ready){
            hint="E   Сменить награду     R   Забрать";
            extra=a.convert?"Два разряда периметра без топлива и сети":"Капсула за "+game.CulturePay+" кр.    /    Хрупкий груз";
        }else if(a.trip>0){
            hint="Сброс давления     "+Clock(a.trip);extra="Проверьте проходы, шум слышен снаружи";
        }else if(a.running){
            hint="G   Снизить     E   Поднять     R   Пауза";
            extra="Держите стрелку в зелёной зоне    /    Клапан слева";
        }else{
            hint="R   "+(a.stage>0||a.hold>0?"Продолжить опыт":"Запустить криостат");
            extra="Риск потери цены   /   Три цикла по 4 секунды";
        }
        return true;
    }
    bool CultureHud(){
        var v=game.culture;
        if(game.stations[4]<2||v.claimed||game.Carrying(local))return false;
        float range=V.Distance(me.p,Contract.Still);
        if(range>3.32f&&(range<25||me.signal>0))
            TagAt(Contract.Still+V.up*2.39f,"ПУЛЬТ   "+Mathf.RoundToInt(range)+" м",Teal,139,me.signal>0);
        if(range>6.04f||!v.running&&!v.Ready&&v.trip<=0&&game.FixtureAt(me)!=Fx.Still&&game.FixtureAt(me)!=Fx.Bypass)return false;
        float x=26,y=H-338;
        var ink=drawField.ink;
        Plaque(x,y,326,161,soot,9);
        Stamp(7,x+11,y+8,28);
        Label(x+46,y+6,161,31,v.Ready?"ПРОБА ГОТОВА":"КРИОСТАТ",18,vellum,0,true);
        Label(x+208,y+6,103,31,game.CulturePay+" кр.",17,ember,2,true);
        ink.Bar(x+14,y+41,298,1.3f,edge);
        if(v.Ready){
            for(int i=0;i<2;i++){
                bool take=v.convert==(i==1);
                float y0=y+53+i*49;
                ink.Box(x+13,y0,300,42,take?ember:strip,5);
                Stamp(i==0?24:13,x+22,y0+7,27);
                Label(x+58,y0+4,245,34,i==0?"Капсула    "+game.CulturePay+" кр.":"Разряды базы   ×2",17,take?soot:vellum);
            }
            return true;
        }
        if(v.trip>0){
            Label(x+15,y+51,292,35,"АВАРИЙНЫЙ СБРОС",19,poppy,0,true);
            Label(x+15,y+87,292,26,"Пуск через "+Mathf.CeilToInt(v.trip)+" с",17,vellum);
            Label(x+15,y+116,292,27,"Циклов сохранено   "+v.stage+" / 3",17,chalk);
            return true;
        }
        Color32 color=game.InBand?ice:ember;
        Label(x+15,y+46,146,31,"ЦИКЛ   "+(v.stage+1)+" / 3",16,vellum,0,true);
        Label(x+151,y+46,159,31,Mathf.RoundToInt(v.gauge)+"   /   Цель  "+game.CultureGoal,17,color,2);
        float px=x+16,py=y+85;
        ink.Bar(px,py,294,12,strip,2);
        for(int i=0;i<2;i++)ink.Bar(px+i*264.6f,py,29.4f,12,sunset,2);
        ink.Bar(px+(game.CultureGoal-game.CultureRadius)*2.94f,py,game.CultureRadius*5.88f,12,reed,1);
        float mx=px+v.gauge*2.94f;
        ink.Bar(mx-5,py-5,10,22,soot,2);
        ink.Bar(mx-3,py-5,6,22,vellum,1);
        for(int i=0;i<3;i++){
            float start=px+i*100;
            ink.Bar(start,y+111,94,5,strip,1);
            if(i<=v.stage)ink.Bar(start,y+111,i==v.stage?Mathf.Max(1,94*v.hold/Contract.CultureHold):94,5,ice,1);
        }
        string label=v.running?(game.FlowRate>0?"Растёт":"Падает"):"Пауза";
        Label(x+15,y+121,110,31,label,16,color);
        Label(x+127,y+121,184,31,v.relief>0?"Охлаждение  "+Clock(v.relief):"Клапан слева",16,v.relief>0?ice:chalk,2);
        return true;
    }
}
