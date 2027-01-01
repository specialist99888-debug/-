using UnityEngine;

public sealed partial class Shift
{
    void TapeHint(ref string hint,ref string extra){
        var a=game.FieldTape;
        if(a.value>0){
            hint="E   Забрать запись   /   "+a.value+" кр.";
            extra="Отнесите под навес до конца третьей ночи";return;
        }
        if(a.live){
            hint=a.roar?"Рёв на плёнке":"Не прерывайте рёв вспышкой";
            extra="Держите Хозяина в пределах 30 м от поста";return;
        }
        string why=game.RecorderBlock();
        if(why!=""){
            hint="Магнитофон   /   На живца";
            extra=why;return;
        }
        bool mine=a.Signed(local);
        hint=mine?game.Majority==1?"E   Подтвердить вызов Хозяина":"E   Отозвать голос":
            game.Majority==1?"E   Подготовить вызов Хозяина":"E   Голосовать за вызов Хозяина";
        extra="Запишите рёв    /    Топливо −12    /    Груз "+game.TapePay+" кр.";
    }
    bool TapeVisible(){
        if(game==null||!game.ForestEnabled||drawField==null||game.state!=Contract.Result.Live||
           game.Airborne||me.Dead||game.Tunes(local)||!me.Near(Contract.Ranger,46))return false;
        return game.FieldTape.Busy||game.FieldTape.value>0&&Contract.InCamp(me)&&!game.Carrying(local);
    }
    void TapeReadout(){
        var a=game.FieldTape;
        float x=W-340;
        string title="НА ЖИВЦА",side,note;
        Color colour=Gold;
        float fraction=0;
        if(a.value>0){
            side=a.value+" кр.";colour=Teal;
            note="Заберите радиокейс на посту";fraction=1;
        }else if(a.ballot>0){
            side=Clock(a.ballot);
            note=game.Majority==1?"Подтвердите вызов на посту":
                "Голоса  "+a.Votes+" / "+game.Majority+"     Пост егеря";
            fraction=a.ballot/Contract.PollTime;
        }else{
            side=game.Warning?Clock(game.warning):Clock(game.dayVisit);
            fraction=a.track/Contract.SpoolTime;
            title="ЗАПИСЬ  "+Mathf.FloorToInt(a.track)+" / 16 с";
            if(a.lost>0){
                colour=Coral;note=(game.powered?"К посту":"Дайте питание")+"    /    "+Clock(Contract.Dropout-a.lost);
            }else if(game.Warning)note="Колокол вызвал Хозяина";
            else if(!game.HeardAtPost)note="Подманите к посту на 30 м";
            else if(a.roar){note="Рёв записан    /    Защитите дизель";colour=Teal;}
            else if(game.threat==Contract.Threat.Howl){note="В укрытие    /    Без вспышек";colour=Coral;}
            else note="Ждите рёва    /    Держите у поста";
        }
        Plaque(x,131,318,55,soot,7);
        Label(x+13,131,211,24,title,16,colour,0,true);
        Label(x+221,131,83,24,side,16,Snow,2,true);
        Label(x+13,153,291,23,note,15,Snow);
        drawField.ink.Bar(x+13,178,291,3,strip,2);
        if(fraction>0)Meter(x+13,178,291,3,Mathf.Clamp01(fraction),colour);
    }
}
