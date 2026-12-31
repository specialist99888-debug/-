using UnityEngine;
using Fx=Contract.Fixture;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    bool RelayHint(Fx at,ref string hint,ref string extra){
        if(at!=Fx.Relay&&at!=Fx.Post)return false;
        var b=game.band;
        hint=at==Fx.Relay?"Передатчик":"Маяк   /   "+Contract.PostNames[game.FacingPost(me)];
        if(b.claimed)extra="Радиокейс уже выдан";
        else if(game.stations[3]<2)extra="Восстановите питание вышки";
        else if(!game.DrawerOpen(3))extra="Найдите ленту в будке связи";
        else if(b.jam>0)extra="Помехи    "+Mathf.CeilToInt(b.jam)+" с    /    Следите за лесом";
        else if(at==Fx.Post){
            if(!b.Live)extra="Включите передатчик на площадке";
            else{
                hint+="    /    E   Запросить кейс";
                extra="Сверьте ритм    /    "+(b.errors<3?"Ошибка стоит "+Contract.CallPenalty+" кр.":"Не зовите Подражателя");
            }
        }else if(!b.Live){
            hint="G   Назад     E   Сменить канал     R   Передать";
            extra="Совместите ритм двух дорожек. Громкий сигнал врёт.";
        }else{
            hint=b.repeat>0?"Повторный пеленг через "+Mathf.CeilToInt(b.repeat)+" с":"R   Указать маяк всей бригаде на 6 с";
            extra="Спуститесь по трапу    /    [9]   Детектор";
        }
        return true;
    }
    void WaveRow(float x,float y,string title,int code,Color32 ink){
        var b=drawField.ink;
        Label(x,y,89,29,title,15,ink);
        for(int i=0;i<5;i++){
            float u=x+91+i*41;
            bool high=Contract.LongBeat(code,i);
            b.Box(u,y+4,37,22,game.LitBeat(code,i)?bronze:strip,3);
            b.Bar(u+4,y+(high?8:17),8,high?14:5,ink,1.3f);
            Label(u+13,y,22,29,high?"2":"1",16,vellum,1,true);
        }
    }
    bool RelayHud(){
        var m=game.band;
        if(game.stations[3]!=2||m.claimed||game.Carrying(local))return false;
        bool tape=game.DrawerOpen(3);
        if(!m.Live){
            V next=tape?Contract.RelayDesk:game.ServiceDesk(3);
            float d=V.Distance(me.p,next);
            if(d>3&&(d<25||me.signal>0))TagAt(next+V.up*2.35f,(tape?"ПУЛЬТ   ":"ЛЕНТА   ")+Mathf.RoundToInt(d)+" м",Teal,139,me.signal>0);
        }
        bool desk=game.FixtureAt(me)==Fx.Relay;
        int post=m.Live?game.FacingPost(me):-1;
        if(!tape||!m.Live&&!desk)return false;
        if(m.Live&&m.fix>0&&m.jam<=0){
            V spot=Contract.RelayPost(game.GoodPost);
            float range=Contract.Flat(spot-me.p);
            if(range>3)TagAt(spot+V.up*3.2f,"МАЯК   "+Mathf.RoundToInt(range)+" м",Teal,153,true);
        }
        float x=26,y=H-338;
        var art=drawField.ink;
        Plaque(x,y,326,161,soot,9);
        Stamp(8,x+11,y+9,27);
        Label(x+46,y+6,173,32,"СВЯЗЬ   /   "+game.CallSign.ToUpperInvariant(),17,vellum,0,true);
        Color32 tint=m.jam>0?poppy:m.Live?ice:ember;
        Label(x+215,y+5,96,34,m.jam>0?Clock(m.jam):m.Live?Clock(m.left):"КАНАЛ   "+(m.dial+1),17,tint,2,true);
        art.Bar(x+15,y+41,296,3,strip,1);
        float fill=m.jam>0?m.jam/8:m.Live?m.left/Contract.RelayLimit:game.SignalLevel(m.dial)/100f;
        art.Bar(x+15,y+41,Mathf.Max(1,296*fill),3,tint,1);
        if(m.jam>0){
            Label(x+15,y+51,296,32,"ЧУЖОЙ ПОЗЫВНОЙ",19,poppy,0,true);
            Label(x+15,y+83,296,27,"Кто-то откликнулся в лесу",16,vellum);
            Label(x+15,y+119,296,30,"Цена кейса   /   "+game.RelayPay+" кр.",16,chalk);
        }else if(!m.Live||post>=0){
            WaveRow(x+15,y+52,"ЛЕНТА",game.CallCode,ice);
            WaveRow(x+15,y+85,post>=0?"МАЯК":"ЭФИР",post>=0?game.PostCode(post):game.Wave(m.dial),ember);
            Label(x+15,y+120,296,29,post>=0?Contract.PostNames[post]+"   /   "+game.RelayPay+" кр.":
                "Сила   "+game.SignalLevel(m.dial)+"%     /     Сверьте ритм",16,chalk);
        }else{
            bool finder=me.tool==Contract.Finder;
            float strength=game.FinderLevel(me);
            bool ready=finder&&!game.Dimmed(local)&&me.charge>=2;
            string msg=m.fix>0?"Маяк   /   "+Contract.PostNames[game.GoodPost]:desk?"Дайте пеленг напарнику":finder?"Ищите пик сигнала":"[9]   Достать детектор";
            Label(x+15,y+51,242,31,msg,17,vellum);
            if(finder)Label(x+254,y+51,57,31,Mathf.RoundToInt(strength*100)+"%",16,ice,2);
            if(finder){
                for(int k=0;k<23;k++){
                    float h=6+.71f*k;
                    art.Bar(x+15+13*k,y+111-h,10,h,k<strength*23?ice:strip,1.5f);
                }
            }else WaveRow(x+15,y+84,"ЛЕНТА",game.CallCode,ice);
            Label(x+15,y+120,296,29,desk?"R   Пеленг для бригады":
                ready?"ЛКМ   Пеленг всем за 2%":finder?"Проверьте питание прибора":"Сверьте ритм у маяка",16,ready?ice:chalk);
        }
        return true;
    }
}
