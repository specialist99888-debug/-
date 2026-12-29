using UnityEngine;
using Fx=Contract.Fixture;

public sealed partial class Shift
{
    string SiteTitle(int post){
        if(post==0){
            if(game.stations[0]==0)return game.Belt?"Натяните приводной ремень":"Разблокируйте ролик";
            var m=game.mill;
            return m.Exhausted?"Брус на поддонах":m.power?"Шум привлекает Щелкуна":m.cooldown>1?"Срабатывание защиты":"Ручной ход или мотор";
        }
        return game.stations[post]==2?"Линия запущена":Contract.Jobs[post,game.stations[post]];
    }
    string SiteDetail(int post,string previous){
        if(post==0){
            var m=game.mill;
            if(game.stations[0]==0)return "[6]   Ключ на левом ролике";
            if(m.power)return "Партия  "+(m.boxes+1)+" / 3     "+Mathf.FloorToInt(m.load*100)+"%     G   Стоп";
            if(!m.Exhausted)return "На выдаче   "+m.boxes+" / 3     Цех 2";
        }
        return previous;
    }
    bool FixtureHint(ref string hint,ref string extra){
        if(game.Carrying(local)||me.task>=0)return false;
        var at=game.FixtureAt(me);
        if(at==Fx.None)return false;
        if(at==Fx.Drawer){
            int s=District.Site(me.p);
            hint=game.DrawerLooted(s)?"E   Перечитать запись":game.DrawerOpen(s)?"E   Полевой набор   +"+game.DrawerPrice(s)+" кр.":"E   Выдвинуть ящик";
            extra=game.DrawerLooted(s)?"Пусто    /    J   Пометки бригады":game.DrawerOpen(s)?"Бинт для бригады   /   Припасы займут одно место":"Документы и припасы";
            return true;
        }
        var m=game.mill;
        if(at==Fx.MillBrake){
            hint=m.power?"E    Аварийный стоп":"Аварийный выключатель";
            extra=m.power?"Глушит мотор. Ящики остаются на месте.":"Сейчас мотор выключен";return true;
        }
        if(at==Fx.MillPin){
            hint=me.tool!=5?"[6]    Нужен гаечный ключ":m.pin==game.PinGoal?
                game.Belt?"R    Зафиксировать ремень":"R    Извлечь стопор":"E    Повернуть на одно деление";
            extra="Риска   "+(m.pin+1)+" / 6     Совместите с зелёной меткой";
            return true;
        }
        if(game.stations[0]==0){
            hint=game.Belt?"Привод проскальзывает":"Ролик заклинило";extra="Слева на линии нужен ключ [6]";
        }else if(m.Exhausted){
            hint="Партия закончилась";extra="Унесите брус на склад в лагере";
        }else if(game.sawReady||game.sawTime>0){
            hint="Линия занята";extra="Сначала снимите доски";
        }else if(m.cooldown>0){
            hint="Реле остынет через "+Mathf.CeilToInt(m.cooldown)+" с";extra="Переключайте подачу по левой стрелке";
        }else if(m.power){
            hint="Подача   "+m.gear+"   /   Нужно   "+game.MillTarget+"      Нагрев   "+Mathf.RoundToInt(m.heat*100)+"%";
            extra="R   Меньше     E   Больше     G   Стоп";
        }else if(m.boxes>0){
            hint="R   Пуск мотора   /   Ещё "+(Contract.MillLoads-m.boxes)+" ящ.";
            extra="Шум привлекает Щелкуна";
        }else if(m.cranks==0){
            hint="E   Вручную    /    R   С мотором";
            extra="Один ящик тихо или три с шумом";
        }else{
            hint=m.Safe?"E   Провернуть маховик":"Дождитесь зелёной метки";
            extra="Ход   "+m.cranks+" / "+Contract.Turns+"       R   Перейти на мотор";
        }
        return true;
    }
}
