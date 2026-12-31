using UnityEngine;
using Fx=Contract.Fixture;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    bool ChannelHint(Fx at,ref string hint,ref string extra){
        if(at!=Fx.Selector&&at!=Fx.DamLock)return false;
        var m=game.sluice;
        hint="Канал 03";
        if(game.stations[5]!=2)extra="Подайте ток на оба щита дамбы";
        else if(at==Fx.DamLock){
            if(m.Bridge){hint="E   Открыть верхнюю ячейку";extra="Груз за "+game.BridgePay+" кр.";}
            else if(m.Dry){
                hint=m.delay>0?"Поворот замка":game.CanLatch?"E   Снять засов":"Следите за риской";
                extra="Нажимайте E в зелёной зоне    /    Промах стоит 2 с";
            }else extra="Сейф под водой    /    Запустите насос на галерее";
        }else if(!m.committed){
            hint="E   Выбрать     R   Запустить";
            extra="После запуска маршрут не изменить";
        }else if(m.start>0)extra=m.drain?"Идёт откачка":"Поднимается мост";
        else if(m.Bridge)extra=m.looted?"Верхняя ячейка пуста":"Перейдите по мосту к ячейке";
        else if(m.Dry){
            hint=m.boosted?"Оба насоса работают":m.left>Contract.DryTime-3?"Набор давления":"E   Включить второй насос";
            extra=m.boosted?"До сброса   "+Clock(m.left):"Даёт напарнику ещё 9 секунд";
        }else if(m.looted)extra="Сейф снят с креплений";
        else if(m.flood+m.reset>0)extra="Насос остынет через "+Clock(m.flood+m.reset);
        else{hint="R   Повторить откачку";extra="Цена сейфа   "+game.VaultPay+" кр.";}
        return true;
    }
    bool ChannelHud(){
        var v=game.sluice;
        if(game.stations[5]<2)return false;
        bool inside=Contract.InTrough(me.p);
        float at=V.Distance(me.p,Contract.Selector);
        if(at>4.5f&&at<40&&!v.committed&&!game.Carrying(local))
            TagAt(Contract.Selector+V.up*2.83f,"ШЛЮЗ   "+Mathf.RoundToInt(at)+" м",Teal,139,me.signal>0);
        if(!inside&&at>4.86f||v.looted&&!inside&&!v.Dry)return false;
        float x=26,y=H-338;
        var ink=drawField.ink;
        Plaque(x,y,326,161,soot,9);
        Stamp(5,x+11,y+8,28);
        Label(x+46,y+6,161,31,"КАНАЛ 03",18,vellum,0,true);
        Label(x+206,y+6,105,31,v.Dry?Clock(v.left):v.start>0?Clock(v.start):v.drain?"СЕЙФ":"МОСТ",
            18,v.Dry&&v.left<7?poppy:ember,2,true);
        ink.Bar(x+14,y+41,298,1.3f,edge);
        if(!v.committed){
            for(int i=0;i<2;i++){
                bool selected=v.drain==(i==1);
                float y0=y+53+i*49;
                ink.Box(x+13,y0,300,42,selected?ember:strip,5);
                Stamp(i==0?24:10,x+22,y0+7,27);
                Label(x+56,y0+4,245,34,i==0?"Мост    "+game.BridgePay+" кр.":"На дно    "+game.VaultPay+" кр.",17,selected?soot:vellum);
            }
            return true;
        }
        float px=x+16,py=y+85;
        if(v.Dry&&!v.looted&&inside){
            Label(x+15,y+45,295,31,"ЗАСОВЫ    "+v.pins+" / 3",17,vellum,0,true);
            ink.Bar(px,py,294,12,strip,2);
            ink.Bar(px+(game.CatchPoint-Contract.CatchRadius)*294,py,Contract.CatchRadius*588,12,reed,1);
            ink.Bar(px+v.Pointer*294-4,py-5,8,22,soot,1);
            ink.Bar(px+v.Pointer*294-2,py-5,4,22,vellum,1);
            Label(x+16,y+114,295,31,game.FixtureAt(me)==Fx.DamLock?"E   На зелёной отметке":"К замку в конце канала",17,game.CanLatch?ice:chalk);
            return true;
        }
        string msg=v.start>0?v.drain?"ОТКАЧКА":"ПОДЪЁМ МОСТА":v.Bridge?v.looted?"ГРУЗ СНЯТ":"МОСТ ГОТОВ":
            v.Dry?v.left<7?"СКОРО СБРОС":"ДО ПОДЪЁМА ВОДЫ":v.flood>0?"СБРОС ВОДЫ":"КАНАЛ ЗАТОПЛЕН";
        Label(x+15,y+45,295,31,msg,18,v.flood>0||v.Dry&&v.left<7?poppy:vellum,0,true);
        ink.Bar(px,py,294,12,strip,2);
        float fraction=v.Dry?v.left/(Contract.DryTime+9):v.drain?v.Water/Contract.FullPool:v.Deck;
        ink.Bar(px,py,Mathf.Max(1,294*fraction),12,v.Dry?ember:ice,2);
        string label=v.looted||v.flood>0?"Выход к жёлтым перилам":v.Bridge?"Ячейка в конце моста":
            v.Dry?"Второй насос   "+(v.boosted?"включён":"+9 с"):v.reset>0?"Остывание   "+Clock(v.reset):"Подождите у решётки";
        Label(x+15,y+113,295,34,label,16,chalk);
        return true;
    }
}
