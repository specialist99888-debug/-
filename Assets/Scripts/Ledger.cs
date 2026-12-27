using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // Receipts are the portion of the common till backed by cargo delivered at
    // camp. Cash advances and mission pay by themselves cannot settle a bill.
    public int receipts,cycle=1;
    public const int PolicyPrice=45;
    public static readonly V Lodge=new(-8.40f,0,6.12f);
    public static readonly V Office=Lodge+new V(-1.66f,.25f,0);
    public static readonly V Bench=Lodge+new V(0,.12f,-4.674f);
    // The switches and screens have an actual working side. The player
    // can look down at the keys without losing focus, or turn away to fight.
    static bool Facing(Crew p,V place){
        V d=place-p.p;d.y=0;
        return d.sqrMagnitude<.16f||V.Dot(d.normalized,Quaternion.Euler(0,p.yaw,0)*V.forward)>.32f;
    }
    public static bool AtDesk(Crew p)=>p!=null&&p.Near(Office,2.38f)&&p.p.x>Office.x+.29f&&
        Mathf.Abs(p.p.y-Office.y)<1.9f&&Facing(p,Office);
    public static bool AtEngine(Crew p)=>p!=null&&p.Near(Engine,2.8f)&&Mathf.Abs(p.p.y-Engine.y)<1.85f&&Facing(p,Engine);
    public static bool AtBench(Crew p)=>p!=null&&p.Near(Bench,2.42f)&&p.p.z<Bench.z-.33f&&Mathf.Abs(p.p.y-Bench.y)<1.45f&&Facing(p,Bench);
    public int BaseQuota=>1900+Math.Max(0,peak-1)*650;
    // The target stays fixed throughout the rotation. A larger roster can
    // raise it, a missed intermediate delivery never does. After tier 21
    // the growth is linear to avoid runaway arithmetic in very long games.
    public int Quota(int tier){
        int steps=Math.Clamp(tier-1,0,FinalTier-1),mates=Math.Max(0,peak-1);
        return BaseQuota+steps*(475+125*mates+(85+25*mates)*Math.Min(steps,20));
    }
    public int AuditGoal=>day==DaysPerQuota?target:(int)(((long)target*day+29)/30*10);
    public int DaysLeft=>state==Result.Evacuation?0:DaysPerQuota+1-day;
    public int Shortfall=>Math.Max(0,target-paid);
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
        if(amount<=0){Tell(id,paid>=target?"Квота выполнена":"Нужны ресурсы для сдачи");return;}
        CashIn(id,p,false);
        paid+=amount;receipts-=amount;Spend(amount);
        Tell(id,"Внесено   "+amount+" кр.","sale");
        News("Квота   "+paid+" / "+target,"bell");
    }
    void Audit(){
        Claim();
        int due=AuditGoal;
        string message;
        if(paid<due){
            message="До квоты ещё "+Shortfall+" кр.    /    Остаётся смен   "+(DaysPerQuota-day);
        }else{
            steel++;meds++;
            message="Опережаете план   /   Деталь и бинт";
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
        w.Write((byte)peak);w.Write(receipts);w.Write(cycle);w.Write(orders);
        w.Write((byte)seal);w.Write(orderClaimed);w.Write(delivered);
    }
    void ReadLedger(BinaryReader r){
        peak=r.ReadByte();receipts=r.ReadInt32();cycle=r.ReadInt32();orders=r.ReadInt32();
        seal=r.ReadByte();orderClaimed=r.ReadBoolean();
        if(peak<1||peak>Limit||cycle<1||cycle>10000||receipts<0||receipts>cash||
           target<=0||paid<0||paid>target||day<1||day>DaysPerQuota||r.Read(delivered,0,5)!=5)throw new InvalidDataException("Счёт бригады");
    }
}
