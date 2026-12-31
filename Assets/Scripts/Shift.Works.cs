using UnityEngine;
using Fx=Contract.Fixture;

public sealed partial class Shift
{
    string SiteTitle(int post){
        if(post==1){
            if(game.stations[1]==0)return "Ищите снимок в будке";
            if(game.stations[1]==1)return Contract.HouseNames[game.MarkedHouse];
            return game.PierOn?"Фонари привлекли Моль":game.tide.winch?game.tide.delivered?"Посылка на причале":"Кран у лодки":"Свет или посылка с лодки";
        }
        if(post==2&&game.stations[2]==1)return "Спустите клеть";
        if(post==2&&game.stations[2]==2)return game.pit.core?"Выход по южной лестнице":"Геода или сердечник";
        if(post==0){
            if(game.stations[0]==0)return game.Belt?"Натяните приводной ремень":"Разблокируйте ролик";
            var m=game.mill;
            return m.Exhausted?"Брус на поддонах":m.power?"Шум привлекает Щелкуна":m.cooldown>1?"Срабатывание защиты":"Ручной ход или мотор";
        }
        if(post==5&&game.fieldOps&&game.stations[5]==2&&!game.sluice.looted)
            return game.sluice.Bridge?"Ячейка за мостом":game.sluice.Dry?"К сейфу по дну канала":"Шлюз у правой подстанции";
        if(post==4&&game.fieldOps&&game.stations[4]==2&&!game.culture.claimed)
            return game.culture.Ready?"Выберите награду":game.culture.running?"Давление   "+Mathf.RoundToInt(game.culture.gauge):"Пульт под кардиограммой";
        if(post==3&&game.fieldOps&&game.stations[3]==2&&!game.band.claimed)
            return game.band.Live?"Позывной «"+game.CallSign+"»   "+Clock(game.band.left):
                game.DrawerOpen(3)?"Передатчик наверху":"Лента в будке связи";
        return game.stations[post]==2?"Линия запущена":Contract.Jobs[post,game.stations[post]];
    }
    string SiteDetail(int post,string previous){
        if(post==0){
            var m=game.mill;
            if(game.stations[0]==0)return "[6]   Ключ на левом ролике";
            if(m.power)return "Партия  "+(m.boxes+1)+" / 3     "+Mathf.FloorToInt(m.load*100)+"%     G   Стоп";
            if(!m.Exhausted)return "На выдаче   "+m.boxes+" / 3     Цех 2";
        }
        if(post==1)return game.stations[1]==1?"Код  "+game.PhotoCode+"   /   Сейф на столе":
            game.PierOn?"Фонарь заряжается":game.tide.winch?game.tide.delivered?"Заберите оба груза":"Берегитесь Топляка":"Батарея под часами";
        if(post==2)return game.pit.core?"Ищите зелёные стрелки":game.stations[2]==0?"[6]   Замкните три контакта":game.stations[2]==1?"У вагонетки направо":"За сердечник отключат свет";
        if(post==3&&game.fieldOps&&game.stations[3]==2&&!game.band.claimed)
            return game.band.Live?"[9]   Поиск маяка   /   "+game.RelayPay+" кр.":game.DrawerOpen(3)?"Радиокейс   "+game.RelayPay+" кр.":previous;
        if(post==4&&game.fieldOps&&game.stations[4]==2){
            if(game.culture.cells>0)return "Разряды периметра   ×"+game.culture.cells;
            if(!game.culture.claimed)return "Капсула   "+game.CulturePay+" кр.   /   Питание";
        }
        if(post==5&&game.fieldOps&&game.stations[5]==2&&!game.sluice.looted)
            return game.sluice.committed?game.sluice.drain?"Сейф    "+game.VaultPay+" кр.":"Груз    "+game.BridgePay+" кр.":"Выберите мост или откачку";
        return previous;
    }
    bool DockHint(Fx at,ref string hint,ref string extra){
        var m=game.tide;
        if(at==Fx.Trunk){
            if(!game.DrawerOpen(1)){
                hint="Личный сейф   /   Где код?";
                extra="Снимок в будке у входа на причал";return true;
            }
            if(game.HutAt(me)!=game.MarkedHouse){
                hint="На снимке другой дом";extra=game.PhotoHint;return true;
            }
            if(m.accepted==2){hint="Сейф открыт";extra="Посылка связиста    "+game.CaseReward+" кр.";return true;}
            string number=m.accepted==0?"[ "+m.digit+" ]    _":game.Combination(0)+"    [ "+m.digit+" ]";
            hint="Замок    "+number+"         E   Крутить     R   Принять";
            extra="Снимок связиста    /    "+game.PhotoHint;return true;
        }
        if(at!=Fx.Winch)return false;
        if(!m.winch){
            hint=game.PierOn?"Энергия ушла на свет":"Лебёдка   "+game.SalvagePay+" кр.    /    Нужна батарея";
            extra=game.PierOn?"Посылка останется в лодке":"Аккумулятор в часовне   /   Под часами";
        }else if(m.delivered){hint="Лодка пуста";extra="Посылка на настиле у крана";}
        else if(m.running){
            hint=(m.Stage==0?"Крюк вверх":m.Stage==1?"На причал":"Крюк вниз")+"   "+Mathf.RoundToInt((m.haul-m.Stage)*100)+"%     G    Тормоз";
            extra="Шум слышно под водой. Отойдёте далеко, кран встанет.";
        }else{
            hint=m.Stage==0?"E   Поднять посылку из лодки":m.Stage==1?"R   Перевести тележку на причал":"E   Опустить посылку";
            extra="Шум привлечёт Топляка   /   G   Тормоз";
        }
        return true;
    }
    bool MineHint(Fx at,ref string hint,ref string extra){
        var m=game.pit;
        if(at==Fx.Fuses){
            if(game.stations[2]>0){
                hint=m.core?"Питание снято":"Питание подключено";
                extra=m.core?"Уходите через южную лестницу":"По рельсам до вагонетки, затем направо";
            }else{
                hint=me.tool!=5?"[6]   Ключ для контактов":m.fuse==game.FuseOrder(m.bridged)?
                   "R   Зажать контакт  "+(m.fuse+1):"E   Перейти к следующей клемме";
                extra="Замкнуто   "+m.bridged+" / 3      Найдите зелёную клемму   "+(game.FuseOrder(m.bridged)+1);
            }
            return true;
        }
        if(at==Fx.Lift){
            bool inside=game.AtCage(me);
            if(m.core){hint="Клеть обесточена";extra="За зелёными стрелками до лестницы на юге";}
            else if(game.stations[2]==0){hint="Нет тока";extra="Подключите щит у входа в шахту";}
            else if(m.moving){hint=m.bottom?"Поднимаемся":"Спускаемся";extra="Глубина   "+(-m.Height).ToString("F1")+" м";}
            else if(m.delay>0){hint=(m.bottom?"Вверх":"Вниз")+" через  "+Mathf.CeilToInt(m.delay)+" с";extra=game.Carrying(local)?"Встаньте в центре клети":"Отойдите от порога     G    Отмена";}
            else{
                bool below=me.p.y<Contract.PitOrigin.y-3;
                hint="E   "+(inside?m.bottom?"Подняться":"Спуститься":below!=m.bottom?"Вызвать клеть":m.bottom?"Поднять клеть":"Опустить клеть");
                extra=inside?"Встаньте в центре платформы":below!=m.bottom?"Удерживать кнопку не нужно":"R   Пуск с задержкой 6 с   /   Успейте войти";
            }
            return true;
        }
        if(at==Fx.Geode){
            hint=m.strikes==3?"Жила разобрана":me.tool==6?"E   Отбить породу   "+m.strikes+" / 3":"[7]   Нужна кирка";
            extra=m.strikes==3?"Контейнер справа":"Геода   "+game.GeodePrice+" кр.    /    Теряет цену при падении";
            return true;
        }
        if(at==Fx.Release){
            hint=m.open?"Засов снят":"E   Отпереть аварийный выход";
            extra="Лестница выводит к вагонетке";return true;
        }
        if(at!=Fx.Core)return false;
        hint=m.core?"Питания нет":m.Busy?"Клеть в пути":m.Ready?"R   Извлечь за "+game.HeartPrice+" кр.    /    E   Закрыть":m.Guard?"Кожух поднимается":"E   Открыть кожух   "+game.HeartPrice+" кр.";
        extra=m.core?"Запасной выход на юге":"Без сердечника погаснет свет и встанет клеть";
        return true;
    }
    bool FixtureHint(ref string hint,ref string extra){
        if(game.Carrying(local)||me.task>=0)return false;
        var at=game.FixtureAt(me);
        if(at==Fx.None)return false;
        if(at==Fx.Drawer){
            int s=District.Site(me.p);
            hint=game.DrawerLooted(s)?"E   Перечитать запись":game.DrawerOpen(s)?"E   Полевой набор   +"+game.DrawerPrice(s)+" кр.":"E   Выдвинуть ящик";
            extra=game.DrawerLooted(s)?"Пусто    /    J   Пометки бригады":game.DrawerOpen(s)?"Бинт для бригады   /   Припасы займут одно место":"Документы и припасы";
            if(s==1){
                if(!game.DrawerOpen(1))hint="E   Посмотреть фотографию связиста";
                else extra=game.PhotoHint+"     /     J   Журнал";
            }
            if(s==3){
                if(!game.DrawerOpen(3))hint="E   Снять ленту с позывным";
                else extra=game.Clue(3)+"    /    J";
            }
            return true;
        }
        if(RelayHint(at,ref hint,ref extra)||CultureHint(at,ref hint,ref extra)||ChannelHint(at,ref hint,ref extra))return true;
        if(DockHint(at,ref hint,ref extra)||MineHint(at,ref hint,ref extra))return true;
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
