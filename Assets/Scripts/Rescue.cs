using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // One slot per simultaneous casualty, plus a second set for a return trip.
    // The host keeps the original resources. Clients only need their total.
    public const int PackSlots=Limit*2;
    public const float PackLife=360, AidTime=1.65f, RecallWait=35, RecallTime=2;
    public int FirstAid=>SurgeTask+1;
    public int FirstPack=>FirstAid+Limit;
    public int RecoveryEnd=>FirstPack+PackSlots;
    public sealed class LostPack {
        public string owner;
        public V point;
        public float seconds;
        public int Count=>goods.cargo;
        public int Value=>goods.haul;
        internal readonly Crew goods=new();
    }
    public readonly LostPack[] lost=new LostPack[PackSlots];

    // The host keeps the controller on the lake bed. Use the same seated
    // position on both ends for the face, flash origin and assisting hands.
    internal static V Seated(V foot)=>foot+V.up*Mathf.Max(0,District.Depth(foot)-.32f);
    internal static V Viewpoint(V foot,bool down,float lean=0){
        if(down)return Seated(foot)+V.up*.57f;
        float height=1.62f-lean;
        if(lean>0)height=Mathf.Max(height,District.Depth(foot)+.22f);
        return foot+V.up*height;
    }

    // Check both the ground level and the actual line of reach. In particular
    // an arm cannot go through a shed wall, pier, or a shut gate.
    bool ReachDown(Crew p,V foot){
        return Mathf.Abs(p.p.y-foot.y)<1.17f&&p.Near(foot,2.4f)&&
            !AcrossClosedGate(p.p,foot)&&ClearReach(p.p+V.up*.97f,foot+V.up*.37f);
    }
    public int Rescue(Crew p){
        if(p==null||p.Dead)return -1;
        int found=-1;float best=float.MaxValue;
        for(int i=0;i<Limit;i++){
            var target=crew[i];
            if(target==null||!target.Dead||!ReachDown(p,Seated(target.p)))continue;
            float d=(target.p-p.p).sqrMagnitude;
            if(d<best){found=i;best=d;}
        }
        return found;
    }
    public int FindPack(Crew p){
        if(p==null||p.Dead)return -1;
        int found=-1;float best=float.MaxValue;
        for(int i=0;i<lost.Length;i++){
            var bag=lost[i];
            if(bag==null||!ReachDown(p,bag.point))continue;
            V ray=bag.point-p.p;
            float cost=ray.sqrMagnitude-1.6f*V.Dot(ray.normalized,p.Aim);
            if(cost<best){found=i;best=cost;}
        }
        return found;
    }
    public bool RecoveryNear(Crew p)=>Rescue(p)>=0||p.cargo<p.Capacity&&FindPack(p)>=0;
    public int Helper(int who){
        for(int i=0;i<Limit;i++)
            if(crew[i]!=null&&!crew[i].Dead&&crew[i].task==FirstAid+who)return i;
        return -1;
    }
    void CancelRescue(int job){
        foreach(var p in crew)if(p!=null&&p.task==job){p.task=-1;p.progress=0;}
    }
    bool CanRecover(Crew p,int job){
        if(job>=FirstPack){
            var bag=lost[job-FirstPack];
            return bag!=null&&p.cargo<p.Capacity&&ReachDown(p,bag.point);
        }
        var q=crew[job-FirstAid];
        return q!=null&&q.Dead&&ReachDown(p,Seated(q.p));
    }
    bool TryRecovery(int id,Crew p){
        int who=Rescue(p);
        if(who>=0){
            int other=Helper(who);
            if(other>=0&&other!=id)Tell(id,crew[other].name+" уже оказывает помощь");
            else BeginWork(id,p,FirstAid+who);
            return true;
        }
        int slot=FindPack(p);
        if(slot<0||p.cargo>=p.Capacity)return false;
        BeginWork(id,p,FirstPack+slot);
        return true;
    }
    void FinishRecovery(int id,Crew p,int job){
        if(!CanRecover(p,job))return;
        if(job>=FirstPack){
            int i=job-FirstPack;
            var bag=lost[i];
            int value=p.haul,amount=p.cargo;
            TransferGoods(bag.goods,p,p.Capacity-p.cargo);
            CancelRescue(job);
            if(bag.Count==0)lost[i]=null;
            Tell(id,"Спасено   "+(p.cargo-amount)+" мест   /   "+(p.haul-value)+" кр."+
                (bag.Count>0?"   /   Осталось "+bag.Count:""),"loot");
            return;
        }
        int who=job-FirstAid;
        var q=crew[who];
        Wake(who,50);
        News(p.name+" поднял "+q.name,"upgrade");
    }
    // Wood, bio-samples and scrap may be spent separately in the workshop.
    // Preserve each of those exact prices, including pre-sawmill wood.
    // The remaining goods can only be sold together. Share their historical
    // value pro rata when splitting a large load across several backpacks.
    static void TransferGoods(Crew from,Crew to,int capacity){
        int moved=Math.Min(from.cargo,capacity);
        if(moved<=0)return;
        int n=moved;
        int wood=Math.Min(n,from.timber),premium=Math.Min(wood,from.premiumWood);
        n-=wood;
        int parts=Math.Min(n,from.load[2]);n-=parts;
        int samples=Math.Min(n,from.load[4]);n-=samples;
        int fixedPrice=30*(from.timber+from.premiumWood)+90*from.load[2]+ResinField.Prices[4]*from.load[4];
        int variable=from.cargo-from.timber-from.load[2]-from.load[4];
        int price=moved==from.cargo?from.haul:30*(wood+premium)+90*parts+ResinField.Prices[4]*samples+
            (variable>0?(from.haul-fixedPrice)*n/variable:0);
        int resin=Math.Min(n,from.load[1]);n-=resin;
        int black=Math.Min(n,from.load[3]);n-=black;
        int scent=resin+black+Math.Min(n,Math.Max(0,from.tar-from.load[1]-from.load[3]));
        void Move(int k,int count){from.load[k]-=(byte)count;to.load[k]+=(byte)count;}
        Move(0,wood);Move(1,resin);Move(2,parts);Move(3,black);Move(4,samples);
        from.timber-=wood;to.timber+=wood;from.premiumWood-=premium;to.premiumWood+=premium;
        from.tar-=scent;to.tar+=scent;from.oddments-=n;to.oddments+=n;
        from.haul-=price;to.haul+=price;from.cargo-=moved;to.cargo+=moved;
    }
    void LeavePack(Crew p){
        if(p.cargo<=0)return;
        if(p.insured){
            p.insured=false;
            News(p.name+"   /   Страховка сохранила весь груз","lock");
            return;
        }
        int slot=0;
        for(int i=0;i<lost.Length;i++){
            if(lost[i]==null){slot=i;break;}
            if(lost[i].seconds<lost[slot].seconds)slot=i;
        }
        CancelRescue(FirstPack+slot);
        V spot=p.p;
        // Put it beside the worker where possible, never on the far side of a wall.
        V right=Quaternion.Euler(0,p.yaw,0)*V.right;
        for(int sign=1;sign>=-1;sign-=2){
            V t=p.p+right*(sign*.62f);t.y=OnSurface(t);
            if(Mathf.Abs(t.y-Seated(p.p).y)>.46f||!ReachDown(p,t))continue;
            if(Physics.CheckSphere(t+V.up*.345f,.235f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            spot=t;break;
        }
        spot.y=OnSurface(spot);
        var bag=lost[slot]=new LostPack{owner=p.name,point=spot,seconds=PackLife};
        TransferGoods(p,bag.goods,p.cargo);
        News("Рюкзак   /   "+p.name+"    "+bag.Value+" кр.    /    Найдите за 6 минут","release");
    }
    void Fall(Crew p){
        int id=Array.IndexOf(crew,p);if(id<0)return;
        ReleaseSet(id,false);DropCase(id,false);if(courier==id)courier=-1;
        CancelRescue(FirstAid+id);
        ClearPanel(p,true);ClearControl(id);ClearRest();
        p.down=p.recall=p.signal=p.callDelay=0;
        p.move=p.strafe=p.speed=p.fall=p.progress=p.actionTime=p.reload=0;
        p.task=-1;p.stroke=SwingKind.Rest;p.sprint=p.scoped=p.holding=p.aimHeld=p.cycling=p.beam=p.device=false;
        if(p.tool==1)p.tool=0;
        LeavePack(p);
    }
    void Wake(int id,float health){
        var p=crew[id];
        CancelRescue(FirstAid+id);
        p.hp=health;p.down=p.recall=p.callDelay=p.fall=p.move=p.strafe=0;
        p.holding=p.sprint=false;p.stamina=Mathf.Max(p.stamina,40);
        ClearControl(id);
    }
    void GroundInput(int id,Crew p,ActionId op,bool held){
        // No movement, sales or weapon changes while down. The aim still
        // controls a finite magnesium flash with the same line-of-sight test.
        p.holding=held;
        if(!held)p.recall=0;
        if(op==ActionId.Flash&&!OnDeck(p))UseFlash(id,p);
        else if(op==ActionId.CallCrew&&p.callDelay<=0){
            p.callPoint=p.p;p.callDelay=24;
            BearNoise(id,8);
            Tell(-1,"SOS   /   "+p.name+" просит помощи","bell");
        }
    }
    void TickDown(int id,Crew p,float dt){
        ClearPanel(p,true);p.device=false;ballot[id]=Vote.None;
        p.speed=0;p.task=-1;p.scoped=false;p.reload=0;p.cycling=false;
        p.down=Mathf.Min(RecallWait,p.down+dt);
        if(p.recalled||p.down<RecallWait||!p.holding||Helper(id)>=0){p.recall=0;return;}
        p.recall+=dt;
        if(p.recall<RecallTime)return;
        p.recalled=true;Wake(id,30);
        var body=bodies[id];
        body.enabled=false;p.p=Spawn(id);body.transform.position=p.p;body.enabled=true;
        News(p.name+" вернулся на базу   /   30 ОЗ","bell");
    }
    void TickPacks(float dt){
        for(int i=0;i<lost.Length;i++){
            var bag=lost[i];if(bag==null)continue;
            if((bag.seconds-=dt)>0)continue;
            CancelRescue(FirstPack+i);lost[i]=null;
            Tell(-1,"Пропал рюкзак   /   "+bag.owner+"   −"+bag.Value+" кр.","click");
        }
    }
    void WritePacks(BinaryWriter w){
        int bits=0;for(int i=0;i<lost.Length;i++)if(lost[i]!=null)bits|=1<<i;
        w.Write((ushort)bits);
        foreach(var bag in lost)if(bag!=null){
            w.Write(bag.owner);WritePlace(w,bag.point);w.Write((ushort)Mathf.CeilToInt(bag.seconds*10));
            w.Write((byte)bag.Count);w.Write(bag.Value);
        }
    }
    void ReadPacks(BinaryReader r){
        int bits=r.ReadUInt16();
        if(bits>=(1<<PackSlots))throw new InvalidDataException("Сумки");
        for(int i=0;i<lost.Length;i++){
            if((bits&(1<<i))==0){lost[i]=null;continue;}
            var bag=lost[i]??=new LostPack();
            bag.owner=ResinNet.CleanName(r.ReadString());bag.point=ReadPlace(r);
            bag.seconds=r.ReadUInt16()*.1f;bag.goods.cargo=r.ReadByte();bag.goods.haul=r.ReadInt32();
            if(bag.Count<1||bag.Count>16||bag.Value<0||bag.Value>100000||bag.seconds<=0||bag.seconds>PackLife)
                throw new InvalidDataException("Груз");
        }
    }
    static void WriteAid(BinaryWriter w,Crew p){
        w.Write(p.recalled);
        if(p.Dead){w.Write((ushort)Mathf.RoundToInt(p.down*100));w.Write((byte)Mathf.RoundToInt(p.recall*100));}
    }
    static void ReadAid(BinaryReader r,Crew p){
        p.recalled=r.ReadBoolean();
        p.down=p.Dead?r.ReadUInt16()*.01f:0;
        p.recall=p.Dead?r.ReadByte()*.01f:0;
        if(p.down>RecallWait||p.recall>RecallTime)throw new InvalidDataException("Помощь");
    }
}
