using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Op=Contract.ActionId;

// A tag has one owner: the rack, porters or a particular spot in the world.
// A client never reports a price, a handle, an item or a landing position.
public sealed partial class Contract
{
    public const int Slots=12;
    public static readonly V Shed=new(-5.43f,0,-5.56f);
    public static readonly V RampScale=new(0,3.24f,-21.22f);
    public enum PackageKind:byte { Mixed, Timber, Freight, Crystal, Cell, Vessel, Diving, Survey, Vault, Wild, Post }
    public static string PackageName(PackageKind kind)=>kind switch {
        PackageKind.Timber=>"Брус",PackageKind.Freight=>"Груз 17",PackageKind.Crystal=>"Геода",
        PackageKind.Cell=>"Сердечник",PackageKind.Vessel=>"Живая капсула",PackageKind.Diving=>"Груз с лодки",PackageKind.Post=>"Посылка связиста",
        PackageKind.Survey=>"Радиокейс",PackageKind.Vault=>"Сейф",PackageKind.Wild=>"Редкий груз",_=>"Сырьё"
    };
    public sealed class Bale
    {
        public int value,lead=-1,mate=-1;
        public float bearing;
        public bool stored;
        public PackageKind kind;
        public V centre;
        public bool Pair=>mate>=0;
        public bool Heavy=>kind==PackageKind.Freight||kind==PackageKind.Timber||kind==PackageKind.Cell||
            kind==PackageKind.Diving||kind==PackageKind.Vault||value>=740;
        public bool Fragile=>kind==PackageKind.Vessel||kind==PackageKind.Crystal;
        public bool Held(int id)=>id>=0&&(id==lead||id==mate);
        public void Clear(){value=0;lead=mate=-1;stored=false;kind=0;bearing=0;centre=V.zero;}
    }
    public readonly Bale[] crates=CreateTags();
    static Bale[] CreateTags(){
        var boxes=new Bale[Slots+18];
        for(int i=0;i<boxes.Length;i++)boxes[i]=new Bale();
        return boxes;
    }
    public int boardValue,boardCount,soldValue,droppedValue;
    public int GroundValue=>CargoSum(false);
    public int MovingValue=>CargoSum(true);
    int CargoSum(bool moving){
        int sum=0;
        foreach(var b in crates)if(moving?b.lead>=0:b.stored)sum+=b.value;
        return sum;
    }
    public int Packed=>GroundValue+MovingValue+boardValue;
    public int NeededOnGround=>Math.Max(0,target-Packed);
    public static bool AtShed(Crew p)=>InCamp(p)&&p.p.x>=Shed.x+.46f&&p.p.x<Shed.x+2.92f&&
        Mathf.Abs(p.p.z-Shed.z)<2.77f&&Mathf.Abs(p.p.y)<1.17f&&
        V.Dot(Q.Euler(0,p.yaw,0)*V.forward,V.left)>.46f;
    public static V Shelf(int index)=>Shed+new V(.057f,.486f+(index/4)*.727f,(index%4-1.5f)*1.055f);
    public bool AtScale(Crew p)=>Landed&&OnDeck(p)&&p.p.z>=-22.97f&&Mathf.Abs(p.p.x)<2.33f;
    public Bale HeldBale(int id){
        foreach(var b in crates)if(b.Held(id)&&b.value>0)return b;
        return null;
    }
    public bool Carrying(int id)=>Tunes(id)||HeldBale(id)!=null||freight.Holds(id)||courier==id;
    public bool Portage(int id)=>HeldBale(id)!=null||freight.Holds(id);
    int RackIndex(PackageKind kind,int amount){
        int empty=-1,best=-1;
        for(int i=0;i<Slots;i++){
            var b=crates[i];
            if(b.value==0){if(empty<0)empty=i;continue;}
            if(!b.stored||b.kind!=kind)continue;
            if(kind==PackageKind.Mixed&&b.value+amount<=710)return i;
            if(best<0||crates[best].value>b.value)best=i;
        }
        // Full rack: consolidate loads of the same kind, preserving their value.
        return empty>=0?empty:best;
    }
    bool Pack(PackageKind kind,int amount){
        if(amount<=0)return false;
        int k=RackIndex(kind,amount);
        if(k<0)return false;
        var b=crates[k];b.kind=kind;b.value+=amount;
        b.stored=true;b.centre=Shelf(k);b.bearing=90;
        return true;
    }
    public int RackChoice(Crew p){
        if(!AtShed(p))return -1;
        int pick=-1;float best=-9;
        V eye=AtEyes(p);
        for(int i=0;i<Slots;i++){
            var b=crates[i];if(!b.stored||b.value<=0)continue;
            V d=Shelf(i)-eye;
            float score=V.Dot(p.Aim,d.normalized)-d.magnitude*.021f;
            if(score>best){pick=i;best=score;}
        }
        return pick;
    }
    public Bale ReachBale(int id){
        var p=crew[id];if(p==null||p.Dead||Carrying(id))return null;
        Bale chosen=null;float best=-9;
        foreach(var b in crates){
            if(b.value==0||b.stored||b.Pair||b.lead>=0&&!b.Heavy)continue;
            V reach=b.centre-(p.p+V.up*.94f);
            if(reach.sqrMagnitude>5.85f||Mathf.Abs(reach.y)>1.62f)continue;
            if(b.lead>=0){
                var lead=crew[b.lead];if(lead==null)continue;
                V delta=p.p-lead.p;
                if(Flat(delta)<1f||Flat(delta)>2.53f||Mathf.Abs(delta.y)>1.04f)continue;
            }
            float look=V.Dot(p.Aim,(b.centre-AtEyes(p)).normalized);
            if(look<.49f&&Flat(reach)>.98f||!ClearReach(p.p+V.up*.95f,b.centre))continue;
            float score=look-reach.magnitude*.094f;
            if(score<=best)continue;
            chosen=b;best=score;
        }
        return chosen;
    }
    public bool PlaceFind(V point,PackageKind kind,int price,float yaw=0){
        if(price<=0)return false;
        for(int i=Slots;i<crates.Length;i++){
            var b=crates[i];if(b.value!=0)continue;
            b.Clear();b.kind=kind;b.value=price;
            b.centre=point;b.bearing=yaw;
            return true;
        }
        return false;
    }
    void TakeBale(int id,Bale b){
        var p=crew[id];
        if(b.lead<0){
            // Start with a clear grip. A tabletop or cupboard edge may occupy
            // the normal extended hold even when we can reach over it.
            if(!FitBale(p,p.yaw,out var v)){
                Tell(id,"Тесно   /   Отступите на шаг от ящика","cloth");return;
            }
            b.centre=v;b.bearing=p.yaw;b.stored=false;b.lead=id;
        }else b.mate=id;
        p.beam=p.Lamp;if(p.tool==1)p.tool=0;
        p.actionTime=p.progress=p.reload=0;p.task=-1;p.scoped=p.cycling=p.sprint=false;
        Tell(id,b.Pair?"Вместе   /   Идите в одну сторону":b.Heavy?"Тяжёлый ящик   /   Напарник может помочь":"Груз в руках   /   G   Поставить","latch");
    }
    void ReleaseBale(int id,bool dropped=true){
        var b=HeldBale(id);if(b==null)return;
        if(b.lead==id)b.lead=b.mate;
        b.mate=-1;
        if(b.lead>=0){b.bearing=crew[b.lead].yaw;return;}
        float floor=OnSurface(b.centre);
        if(b.Fragile&&dropped&&b.centre.y-floor>.68f&&b.value>=22){
            int loss=Math.Max(1,b.value/8);b.value-=loss;droppedValue+=loss;
            News("Удар   /   Цена груза снизилась на "+loss+" кр.","crash");
        }
        b.centre.y=floor+.314f;
        Tell(id,"Ящик на земле","release");
    }
    V CarryVelocity(int id,Bale b,float dt){
        if(!b.Pair)return CaseSlide(Drive(crew[id])*(b.Heavy?2.45f:4.15f),dt,b.centre,b.bearing,1);
        V v=(Drive(crew[b.lead])+Drive(crew[b.mate]))*2.83f;
        V line=crew[id].p-crew[id==b.mate?b.lead:b.mate].p;line.y=0;
        if(line.magnitude>2.08f)v-=line.normalized*Mathf.Max(0,V.Dot(line.normalized,v));
        if(line.magnitude<1.46f)v+=line.normalized*(1.46f-line.magnitude)*2;
        return CaseSlide(v,dt,b.centre,b.bearing,1);
    }
    bool FitBale(Crew p,float yaw,out V v)=>FitsCase(p,yaw,out v)||FitsCase(p,yaw,out v,.283f)||FitsCase(p,yaw,out v,.435f);
    void MoveBales(float dt){
        foreach(var b in crates){
            if(b.lead<0)continue;
            if(Unfit(b.mate))ReleaseBale(b.mate);
            if(Unfit(b.lead))ReleaseBale(b.lead);
            if(b.lead<0)continue;
            var p=crew[b.lead];
            if(b.Pair){
                V d=crew[b.mate].p-p.p;
                if(Flat(d)>2.75f||Flat(d)<.62f||Mathf.Abs(d.y)>1.35f||!ClearReach(p.p+V.up*.9f,crew[b.mate].p+V.up*.9f))
                    ReleaseBale(b.mate);
                else{b.bearing=Heading(d)-90;b.centre=p.p+d*.5f+V.up*.943f;continue;}
            }
            float yaw=Mathf.MoveTowardsAngle(b.bearing,p.yaw,350*dt);
            if(FitsCase(p,yaw,out var v)){b.centre=v;b.bearing=yaw;continue;}
            if(FitsCase(p,b.bearing,out v)){b.centre=v;continue;}
            // Backing away from a wall must not push the box through the wall.
            V flat=b.centre-p.p;flat.y=0;
            if(flat.magnitude<.35f||flat.magnitude>1.63f||!ClearReach(p.p+V.up*.92f,b.centre)){
                if(flat.magnitude<.35f){
                    b.centre=p.p+V.up*.82f;
                    if(FitsCase(p,p.yaw+180,out v)){b.centre=v;b.bearing=p.yaw+180;continue;}
                }
                ReleaseBale(b.lead,false);
            }
        }
    }
    public bool CanStow(int id){
        var b=HeldBale(id);
        return b!=null&&b.lead==id&&AtScale(crew[id])&&(!b.Pair||OnDeck(crew[b.mate]))&&
            b.centre.y>=3.30f&&b.centre.z< -19.74f&&Mathf.Abs(b.centre.x)<2.78f;
    }
    void MarkBoard(int id,int amount){
        bool already=CanBoard;
        boardValue+=amount;boardCount++;paid=Math.Min(boardValue,target);
        PlayHands(crew[id],Gesture.Give);
        News("Мира   /   Приняла "+amount+" кр.    На борту "+boardValue+" / "+target,!already&&CanBoard?"miraDone":boardCount==1?"miraBox":"sale");
    }
    public bool CanSellBag(Crew p)=>AtShed(p)&&p.cargo>0&&p.haul>0;
    public int BagPrice(Crew p)=>Math.Max(1,p.haul*7/10);
    public float[] sellUntil=new float[Limit];
    float freightClock;
    public bool ConfirmSale(int id)=>sellUntil[id]>freightClock;
    readonly int[] offered=new int[Limit];
    void SellBag(int id,Crew p){
        if(!CanSellBag(p))return;
        if(!ConfirmSale(id)||offered[id]!=p.haul){
            offered[id]=p.haul;sellUntil[id]=freightClock+4;
            Tell(id,"В кассу "+BagPrice(p)+" кр.    /    Из квоты уйдёт "+p.haul+" кр.    /    R ещё раз","bell");return;
        }
        sellUntil[id]=0;
        int amount=BagPrice(p);cash+=amount;soldValue+=p.haul;
        EmptyLoad(p);PlayHands(p,Gesture.Give);
        News("Продажа   /   В кассе +"+amount+" кр.    Груз снят с рейса","sale");
    }
    void StoreBag(int id,Crew p){
        int value=p.haul;
        if(value<=0||p.cargo<=0)return;
        if(!Pack(PackageKind.Mixed,value)){Tell(id,"Стеллаж занят   /   Освободите место");return;}
        if(!orderClaimed&&!night&&state==Result.Live)
            for(int i=0;i<5;i++)delivered[i]=(byte)Math.Min(99,delivered[i]+p.load[i]);
        EmptyLoad(p);PlayHands(p,Gesture.Give);sellUntil[id]=0;
        News("Под навесом   +"+value+" кр.    /    Погрузка после третьей ночи","latch");
    }
    bool CargoAction(int id,Crew p,Op op){
        var b=HeldBale(id);
        if(b!=null){
            if(op==Op.DropCase){ReleaseBale(id);return true;}
            if(op==Op.Flash&&p.flashes>0&&p.blind<=0){ReleaseBale(id);return false;}
            if(op==Op.Lamp||op==Op.GateLever||op==Op.CallCrew||op==Op.SignalPing)return false;
            if(op!=Op.Use)return true;
            if(b.lead!=id){Tell(id,"Ящик передаёт "+crew[b.lead].name);return true;}
            if(CanStow(id)){MarkBoard(id,b.value);b.Clear();return true;}
            if(AtShed(p)){
                int price=b.value;
                if(Array.IndexOf(crates,b)<Slots){
                    int home=Array.IndexOf(crates,b);
                    b.lead=b.mate=-1;b.stored=true;b.centre=Shelf(home);b.bearing=90;
                }else if(Pack(b.kind,b.value))b.Clear();
                else{Tell(id,"Стеллаж занят");return true;}
                PlayHands(p,Gesture.Give);News("На складе  +"+price+" кр.","latch");return true;
            }
            Tell(id,Landed?"Поднимитесь по трапу до жёлтой площадки":"Отнесите под навес   /   G   Поставить");
            return true;
        }
        if(op!=Op.Use&&op!=Op.Sell)return false;
        if(freight.Holds(id)||courier==id||p.task>=0||RecoveryNear(p))return false;
        if(op==Op.Sell){SellBag(id,p);return true;}
        if(op!=Op.Use)return false;
        if(AtScale(p)&&p.cargo>0&&p.haul>0){
            MarkBoard(id,p.haul);EmptyLoad(p);return true;
        }
        if(AtShed(p)){
            if(p.cargo>0){StoreBag(id,p);return true;}
            int slot=RackChoice(p);
            if(slot<0){Tell(id,"Стеллаж пуст   /   Принесите добычу");return true;}
            if(!Landed){Tell(id,"Груз опечатан до посадки   /   "+GroundValue+" кр.");return true;}
            TakeBale(id,crates[slot]);return true;
        }
        var found=ReachBale(id);
        if(found==null)return false;
        TakeBale(id,found);return true;
    }
    void ResetCargo(){
        boardValue=boardCount=soldValue=droppedValue=0;
        foreach(var b in crates)b.Clear();
        Array.Clear(sellUntil,0,Limit);freightClock=0;
    }
    void WriteCargo(BinaryWriter w){
        w.Write(boardValue);w.Write((ushort)boardCount);w.Write(soldValue);w.Write(droppedValue);
        uint mask=0;for(int i=0;i<crates.Length;i++)if(crates[i].value!=0)mask|=1u<<i;
        w.Write(mask);
        for(int i=0;i<crates.Length;i++){
            var b=crates[i];if(b.value<=0)continue;
            w.Write(b.value);w.Write((byte)((int)b.kind+(b.stored?128:0)));
            if(b.stored)continue;
            w.Write((byte)(b.lead+1+(b.mate+1)*8));Write(w,b.centre);w.Write((short)(Mathf.DeltaAngle(0,b.bearing)*100));
        }
        for(int i=0;i<Limit;i++)w.Write((byte)Mathf.Clamp(Mathf.CeilToInt((sellUntil[i]-freightClock)*10),0,40));
    }
    void ReadCargo(BinaryReader r){
        boardValue=r.ReadInt32();boardCount=r.ReadUInt16();soldValue=r.ReadInt32();droppedValue=r.ReadInt32();
        uint mask=r.ReadUInt32();
        if(boardValue<0||boardValue>50000000||soldValue<0||droppedValue<0||mask>>crates.Length!=0)
            throw new InvalidDataException("Грузовая ведомость");
        int carriers=0;
        for(int i=0;i<crates.Length;i++){
            var b=crates[i];b.Clear();
            if((mask&(1u<<i))==0)continue;
            b.value=r.ReadInt32();int code=r.ReadByte();b.kind=(PackageKind)(code&127);b.stored=code>=128;
            if(b.value<=0||b.value>20000000||b.kind>PackageKind.Post||b.stored&&i>=Slots)
                throw new InvalidDataException("Место груза");
            if(b.stored){b.centre=Shelf(i);b.bearing=90;continue;}
            int ids=r.ReadByte();b.lead=(ids&7)-1;b.mate=(ids>>3)-1;b.centre=Read(r);b.bearing=r.ReadInt16()*.01f;
            if(b.lead>=Limit||b.mate>=Limit||b.mate>=0&&(b.lead<0||b.lead==b.mate||!b.Heavy)||
                !(b.centre.sqrMagnitude<3500000))throw new InvalidDataException("Носильщик");
            int bits=(b.lead>=0?1<<b.lead:0)|(b.mate>=0?1<<b.mate:0);
            if((carriers&bits)!=0)throw new InvalidDataException("Два груза в руках");
            carriers|=bits;
        }
        for(int i=0;i<Limit;i++)sellUntil[i]=freightClock+r.ReadByte()*.1f;
    }
}
