using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // Equipment numbers 1 through 8 keep their original bindings.
    public const int Finder=8,Launcher=9,Prod=10,ToolCount=11;
    public static string Key(int tool)=>tool==Launcher?"0":tool==Prod?"Y":(tool+1).ToString();
    public readonly struct Offer {
        public readonly Op sku;
        public readonly int cost;
        public readonly string name,use;
        public Offer(Op op,int price,string label,string benefit){
            sku=op;cost=price;name=label;use=benefit;
        }
    }
    public static readonly string[] Aisles={"СНАБЖЕНИЕ","АРСЕНАЛ","ВЫЛАЗКА","ВИТРИНА МИРЫ","МАСТЕРСКАЯ МИРЫ"};
    public const int Rows=5;
    public static readonly Offer[] Goods={
        new(Op.Backpack,120,"Походный рюкзак","12 мест и больше боезапаса"),
        new(Op.Diesel,55,"Топливо","До полного бака дизеля"),
        new(Op.Flood,180,"Прожектор","Включить свет на базе"),
        new(Op.Servo,175,"Силовой модуль","Свет и зарядка вместе"),
        new(Op.Med,50,"Аптечка","Восстановить 60 здоровья"),
        new(Op.Gun,150,"Помповый дробовик","[3] Ближний бой, 6 + 6"),
        new(Op.Rifle,310,"Винтовка","[4] Оптика, магазин 5 + 10"),
        new(Op.Ammo,45,"Ящик патронов","Дробь ×12, винтовочные ×8"),
        new(Op.Cells,45,"Магний ×3","[X] Ослепляет вблизи"),
        new(Op.Padding,82,"Нагрудник","Смягчает следующие 2 удара"),
        new(Op.FlareGun,135,"Ракетница","[0] Осветить землю, 3 заряда"),
        new(Op.Flares,40,"Сигнальные ракеты","Боезапас ракетницы +3"),
        new(Op.Baton,110,"Индукционная дубинка","[Y] Прервать атаку, 4 разряда"),
        new(Op.Coils,35,"Катушки ×4","Заряд для дубинки"),
        new(Op.PowerBank,40,"Аккумулятор","[L] Вернуть 70% заряда"),
        new(Op.MinerLight,145,"Шахтёрский фонарь","Луч до 42 м, экономит заряд"),
        new(Op.Receiver,135,"Детектор «Иней»","[9] Точный азимут и фаза"),
        new(Op.Transponder,65,"Маяк ×2","[K] Метка и свет на 3 минуты"),
        new(Op.Trapper,185,"Станковый рюкзак","16 мест без штрафа скорости"),
        new(Op.Plate,105,"Композитная броня","Смягчает следующие 5 ударов"),
        new(Op.Bit,125,"Набор инструмента","Добыча быстрее на 35%"),
        new(Op.Sterile,75,"Медицинский набор","[H] Три бинта для бригады"),
        new(Op.Converter,160,"Рекуператор","Заряд в пути при ходьбе"),
        new(Op.SignalKit,65,"Аварийный комплект","2 ракеты и 3 вспышки"),
        new(Op.Warranty,80,"Страховая бирка","Сберечь груз при одной гибели")
    };
    public static int PriceOf(Op op){
        foreach(var offer in Goods)if(op==offer.sku)return offer.cost;
        return 0;
    }
    public string TradeIssue(Crew p,Op op){
        if(p==null||p.Dead||!live||gathering)return "Недоступно";
        if(op>=Op.MinerLight&&op<=Op.Warranty){
            if(!Planning||!AtCounter(p))return "До высадки";
        }else if(!InCamp(p))return "На базе";
        if(op==Op.Ammo&&!p.shellGun&&!p.longGun)return "Нет оружия";
        if(op==Op.Med&&p.hp>=100)return "Здоров";
        if(op==Op.Diesel&&fuel>=99)return "Бак полон";
        if((op==Op.Ammo||op==Op.Cells)&&Quote(p,op,PriceOf(op))==0)return "Запас полон";
        if(op==Op.SignalKit&&FlashRoom(p)<3)return "Нет места";
        if(Own(p,op)||(op switch{
            Op.PowerBank=>p.banks>=4,Op.Transponder=>p.beacons>=5,Op.Trapper=>p.frame,
            Op.MinerLight=>p.lens,Op.Receiver=>p.scanner,Op.Padding=>p.armor>=2,Op.Plate=>p.armor>=5,
            Op.Bit=>p.bits,Op.Converter=>p.dynamo,Op.Warranty=>p.insured,Op.FlareGun=>p.launcher,
            Op.Baton=>p.baton,Op.Flares=>p.rockets>12,Op.Coils=>p.coils>16,Op.SignalKit=>p.rockets>13,
            _=>false}))return "Есть";
        if(op==Op.Flares&&!p.launcher)return "Нет ракетницы";
        if(op==Op.Coils&&!p.baton)return "Нет дубинки";
        int cost=Quote(p,op,PriceOf(op));
        return cost<=0?"Нет товара":cash<cost?"Мало денег":"";
    }
    void Outfitter(int id,Op op){
        var p=crew[id];
        var refusal=TradeIssue(p,op);
        if(refusal.Length>0){Tell(id,refusal);return;}
        switch(op){
            case Op.MinerLight:p.lens=true;break;
            case Op.Receiver:p.scanner=true;break;
            case Op.Transponder:p.beacons+=2;break;
            case Op.Trapper:p.pack=p.frame=true;break;
            case Op.Padding:p.armor=2;break;
            case Op.Plate:p.armor=5;break;
            case Op.Bit:p.bits=true;break;
            case Op.Sterile:meds+=3;break;
            case Op.Converter:p.dynamo=true;break;
            case Op.Warranty:p.insured=true;break;
            case Op.SignalKit:p.rockets=Math.Min(15,p.rockets+2);Refill(p,0,0,3);break;
            case Op.PowerBank:p.banks++;break;
            case Op.FlareGun:p.launcher=true;p.rockets=Math.Min(15,p.rockets+3);break;
            case Op.Flares:p.rockets+=3;break;
            case Op.Baton:p.baton=true;p.coils=4;break;
            case Op.Coils:p.coils+=4;break;
            default:return;
        }
        Spend(PriceOf(op));
        PlayHands(p,Gesture.Give);Tell(id,"Покупка получена","upgrade");
    }
    void Hurt(Crew p,float impact){
        if(p.Dead||impact<=0)return;
        if(p.armor>0){p.armor--;impact=Mathf.Ceil(impact*.44f);}
        p.hp=Mathf.Max(0,p.hp-impact);
        if(p.Dead)Fall(p);
        else if(p.task>=FirstAid&&p.task<RecoveryEnd){p.task=-1;p.progress=0;}
    }
    public sealed class Mark{
        public V at;
        public float seconds;
    }
    // One active beacon per worker. Replacing it costs another cartridge.
    public readonly Mark[] beacons=new Mark[Limit];
    void UseSupplies(int id,Op op){
        var p=crew[id];
        if(p.actionTime>0||p.reload>0||p.task>=0||p.cool>0)return;
        if(op==Op.UseBank){
            if(p.banks==0){Tell(id,"Нет запасной батареи");return;}
            if(p.charge>=99){Tell(id,"Батарея полная");return;}
            p.banks--;p.charge=Mathf.Min(100,p.charge+70);
            PlayHands(p,Gesture.Install);Tell(id,"Батарея заменена","repair");
        }else if(op==Op.Plant){
            if(p.beacons<=0){Tell(id,"Нет переносного маяка");return;}
            if(!bodies[id].isGrounded||District.Depth(p.p)>.32f||AtFlight(p)){
                Tell(id,"Встаньте на сухую землю");return;
            }
            p.beacons--;beacons[id]=new Mark{at=p.p,seconds=180};
            PlayHands(p,Gesture.Carry);News(p.name+" установил маяк   /   3 мин","bell");
        }
    }
    static void WriteEquipment(BinaryWriter w,Crew p){
        w.Write((byte)((p.frame?1:0)|(p.lens?2:0)|(p.scanner?4:0)|(p.bits?8:0)|(p.dynamo?16:0)|(p.baton?32:0)|(p.launcher?64:0)));
        w.Write((byte)(p.beacons*16+p.banks));w.Write((byte)(p.armor*16+p.rockets));w.Write((byte)(p.coils|(p.device&&p.tool>=Finder?32:0)));
    }
    static void ReadEquipment(BinaryReader r,Crew p){
        int bits=r.ReadByte(),charges=r.ReadByte(),ammunition=r.ReadByte();
        p.frame=(bits&1)!=0;p.lens=(bits&2)!=0;p.scanner=(bits&4)!=0;p.bits=(bits&8)!=0;
        p.dynamo=(bits&16)!=0;p.baton=(bits&32)!=0;p.launcher=(bits&64)!=0;
        p.beacons=charges>>4;p.banks=charges&15;p.armor=ammunition>>4;p.rockets=ammunition&15;
        int cell=r.ReadByte();p.coils=cell&31;p.device=(cell&32)!=0;
        if(cell>63||p.device&&p.tool<Finder)throw new InvalidDataException("Прибор");
        if(p.beacons>7||p.banks>4||p.armor>5||p.coils>20||bits>127)throw new InvalidDataException("Снаряжение");
    }
    void BeaconTick(float dt){
        for(int i=0;i<Limit;i++){
            if(beacons[i]!=null&&(beacons[i].seconds-=dt)<=0)beacons[i]=null;
            if(stars[i]!=null){stars[i].age+=dt;if(stars[i].Left<=0)stars[i]=null;}
        }
    }
    void WriteMarks(BinaryWriter w){
        foreach(var m in beacons){
            w.Write(m!=null);if(m==null)continue;Write(w,m.at);w.Write(m.seconds);
        }
    }
    void ReadMarks(BinaryReader r){
        for(int i=0;i<Limit;i++){
            if(!r.ReadBoolean()){beacons[i]=null;continue;}
            var m=beacons[i]??=new Mark();m.at=Read(r);m.seconds=r.ReadSingle();
            if(!(m.at.sqrMagnitude<3500000&&m.seconds>0&&m.seconds<=180))throw new InvalidDataException("Маяк");
        }
    }
}
