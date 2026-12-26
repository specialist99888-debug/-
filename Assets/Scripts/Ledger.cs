using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // Receipts are the portion of the common till backed by cargo delivered at
    // camp. Cash advances and mission pay by themselves cannot settle a bill.
    public int receipts,cycle=1,fines;
    public const int PolicyPrice=45;
    public static readonly V Office=new(-10.23f,.25f,3);
    public static readonly V Bench=new(-3.53f,.12f,1.635f);
    public static bool AtDesk(Crew p)=>p!=null&&p.Near(Office,2.38f)&&Mathf.Abs(p.p.y-Office.y)<1.9f;
    public static bool AtBench(Crew p)=>p!=null&&p.Near(Bench,2.6f)&&p.p.z<Bench.z-.22f;
    public int BaseQuota=>1900+Math.Max(0,peak-1)*650;
    public int Quota(int tier)=>BaseQuota+(tier-1)*(520+150*(peak-1));
    public int RequiredSites=>Math.Min(5,3+(cycle-1)/2);
    public int AuditGoal=>day==3?target:((target*(day==1?24:57)+999)/1000)*10;
    public int LateFee=>90+(peak-1)*24;
    public readonly byte[] delivered=new byte[5];
    public int orders,seal;
    public bool orderClaimed;
    public int OrderKind(int n)=>day switch{
        1=>n==0?0:1,2=>n==0?2:(seal%2==0?4:1),_=>n==0?3:(seal%2==0?1:4)
    };
    public int OrderCount(int n)=>(n==0&&day<3?2:1)+(n==0?(peak-1)/2:(peak-1)/4)+(cycle>=4?1:0);
    public bool OrderComplete=>delivered[OrderKind(0)]>=OrderCount(0)&&delivered[OrderKind(1)]>=OrderCount(1);
    public int Premium=>95+day*40+(peak-1)*28+(cycle-1)*35;
    public bool CanClaim=>OrderComplete&&!orderClaimed;
    public string OrderLine(int n){
        int kind=OrderKind(n);
        return ResinField.Names[kind]+"   "+Math.Min((int)delivered[kind],OrderCount(n))+" / "+OrderCount(n);
    }
    void Spend(int price){
        cash-=price;receipts=Mathf.Clamp(receipts,0,cash);
    }
    public int Payment(Op op,Crew owner){
        if(owner==null||owner.Dead||!InCamp(owner))return 0;
        int cargo=owner.cargo>0?owner.haul:0;
        int stock=Math.Min(receipts,cash)+cargo;
        int limit=op switch{Op.Pay100=>100,Op.Pay500=>500,Op.Reserve=>cash+cargo-45,_=>stock};
        return Math.Max(0,Math.Min(target-paid,Math.Min(stock,limit)));
    }
    public static void EmptyLoad(Crew p){
        p.cargo=p.haul=p.timber=p.tar=p.premiumWood=p.oddments=0;
        Array.Clear(p.load,0,p.load.Length);
    }
    void CashIn(int id,Crew p,bool show){
        if(!InCamp(p)||p.cargo<=0||p.haul<=0)return;
        if(!orderClaimed&&!night&&state==Result.Live)
            for(int i=0;i<5;i++)delivered[i]=(byte)Math.Min(99,delivered[i]+p.load[i]);
        cash+=p.haul;receipts+=p.haul;
        if(show)Tell(id,"Ресурсы приняты   +"+p.haul+" кр.","sale");
        EmptyLoad(p);PlayHands(p,Gesture.Give);
    }
    void Claim(){
        if(!CanClaim)return;
        orders++;orderClaimed=true;cash+=Premium;receipts+=Premium;meds++;
    }
    void Book(int id,Op op){
        var p=crew[id];
        if(!InCamp(p)){Tell(id,"Расчёт доступен на базе");return;}
        if(op==Op.Claim){
            if(!CanClaim)return;
            Claim();News("Премия за заказ   +"+Premium+" кр. и бинт","sale");return;
        }
        if(op==Op.Insure){
            if(!AtDesk(p)||p.insured||cash<PolicyPrice)return;
            Spend(PolicyPrice);p.insured=true;PlayHands(p,Gesture.Press);
            Tell(id,"Рюкзак застрахован до первой потери","sale");return;
        }
        if(op==Op.Sell){CashIn(id,p,true);return;}
        int amount=Payment(op,p);
        if(amount<=0){Tell(id,paid>=target?"Долг погашен":"Нужны ресурсы для сдачи");return;}
        CashIn(id,p,false);
        paid+=amount;receipts-=amount;Spend(amount);
        Tell(id,"Внесено   "+amount+" кр.","sale");
        News("Взнос принят   "+paid+" / "+target,"bell");
    }
    void Audit(){
        Claim();
        int due=AuditGoal;
        string message;
        if(paid<due){
            fines+=LateFee;target+=LateFee;
            message="Недостача   /   Штраф "+LateFee+" кр.";
        }else{
            steel++;meds++;
            message="План выполнен   /   Деталь и бинт";
        }
        day++;NextOrder();
        ResetLoot();if(freight.lead<0)freight.Place(day);
        News("Рассвет   /   "+message,"dawn");
    }
    void NextOrder(){
        Array.Clear(delivered,0,delivered.Length);
        orderClaimed=false;seal=(seal*65+29+day*7)&255;
    }
    void WriteLedger(BinaryWriter w){
        w.Write((byte)peak);w.Write(receipts);w.Write(cycle);w.Write(fines);w.Write(orders);
        w.Write((byte)seal);w.Write(orderClaimed);w.Write(delivered);
    }
    void ReadLedger(BinaryReader r){
        peak=r.ReadByte();receipts=r.ReadInt32();cycle=r.ReadInt32();fines=r.ReadInt32();orders=r.ReadInt32();
        seal=r.ReadByte();orderClaimed=r.ReadBoolean();
        if(peak<1||peak>Limit||cycle<1||cycle>10000||receipts<0||receipts>cash||
           fines<0||day<1||day>3||r.Read(delivered,0,5)!=5)throw new InvalidDataException("Счёт бригады");
    }
}
