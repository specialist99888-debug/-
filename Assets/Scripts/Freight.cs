using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Op=Contract.ActionId;

// A sealed delivery shared by the crew. Only the server grants handles,
// moves the load, resolves a handoff and commits payment or supplies.
public sealed partial class Contract
{
    public const float CaseLift=.64f;
    public const int CaseParts=3,CasePlanks=5;
    public enum Shipment:byte { Field, Credit, Supplies }
    public sealed class Manifest
    {
        public int day,lead=-1,mate=-1;
        public float bearing,lift,noise,bump;
        public V centre;
        public Shipment status;
        public bool Available=>status==Shipment.Field;
        public bool Tandem=>mate>=0;
        public bool Holds(int id)=>id>=0&&(id==lead||id==mate);
        public int Price=>230+day*90;
        public V Across=>Q.Euler(0,bearing,0)*V.right;
        public V Forward=>Q.Euler(0,bearing,0)*V.forward;
        public static V DropSite(int shift)=>District.Ground(shift switch{
            1=>new V(-42,0,75),2=>new V(157,0,24),_=>new V(-237,0,-73)
        });
        public string Sector=>day switch {1=>"Северная развилка",2=>"Дорога к посёлку",_=>"Старый тракт на запад"};
        public void Place(int number){
            day=number;lead=mate=-1;status=Shipment.Field;lift=noise=bump=0;
            centre=DropSite(number)+V.up*.395f;bearing=day==1?-27:day==2?76:203;
        }
    }
    public readonly Manifest freight=new();
    public int FreightTask=>FirstMachine+21;
    public bool InReceiving=>freight.Available&&freight.lead>=0&&Flat(freight.centre)<9.8f&&Mathf.Abs(freight.centre.y)<3;
    public bool CanReachCase(int id){
        var p=crew[id];
        if(!freight.Available||p==null||p.Dead||freight.Holds(id)||courier==id||freight.Tandem)return false;
        V delta=freight.centre-p.p;
        if(delta.sqrMagnitude>2.65f*2.65f||Mathf.Abs(delta.y)>1.85f)return false;
        if(freight.lead>=0){
            var leader=crew[freight.lead];
            if(leader==null)return false;
            V span=p.p-leader.p;
            if(Flat(span)<.86f||Flat(span)>2.53f||Mathf.Abs(span.y)>1.1f)return false;
        }
        V ray=freight.centre-AtEyes(p);
        return (Flat(delta)<1.07f||V.Dot(p.Aim,ray.normalized)>.34f)&&ClearReach(p.p+V.up*.93f,freight.centre);
    }
    readonly RaycastHit[] handleHits=new RaycastHit[16];
    bool ClearReach(V start,V end,float skin=.03f){
        V d=end-start;
        float length=d.magnitude;
        if(length<=skin+.017f)return true;
        int n=Physics.RaycastNonAlloc(start,d/length,handleHits,length-skin,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!(handleHits[i].collider is CharacterController))return false;
        return true;
    }
    // Only trim the last centimetres occupied by the target itself. Using the
    // contact point, instead of the centre of its collider, keeps walls solid.
    internal bool Touch(Crew p,V contact,float skin=.052f)=>ClearReach(AtEyes(p),contact,skin);
    void TakeCase(int id){
        if(!CanReachCase(id))return;
        var p=crew[id];
        if(freight.lead<0){
            freight.lead=id;freight.noise=7;freight.bearing=p.yaw;
            Tell(-1,p.name+" несёт груз   /   E рядом, чтобы помочь","lock");
        }else{
            freight.mate=id;
            Tell(-1,"Несёте вдвоём   /   Идите в одну сторону","latch");
        }
        p.beam=p.Lamp;
        if(p.tool==1)p.tool=0;
        p.reload=0;p.actionTime=0;p.cycling=p.scoped=p.sprint=false;
    }
    float OnSurface(V v){
        float h=District.Height(v.x,v.z);
        int pool=District.Pool(v);
        if(pool>=0)h=Mathf.Max(h,District.Lakes[pool].origin.y-.095f);
        int n=Physics.RaycastNonAlloc(v+V.up*.54f,V.down,handleHits,3.8f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            var hit=handleHits[i];
            if(hit.collider is CharacterController||hit.normal.y<.59f)continue;
            if(hit.point.y>h&&hit.point.y<v.y+.17f)h=hit.point.y;
        }
        return h;
    }
    void DropCase(int id,bool notify){
        var m=freight;
        if(!m.Holds(id))return;
        if(m.lead==id)m.lead=m.mate;
        m.mate=-1;
        if(m.lead<0){
            m.centre.y=OnSurface(m.centre)+.395f;
            m.lift=0;m.bump=.34f;
        }else m.bearing=crew[m.lead].yaw;
        if(notify)Tell(-1,m.lead>=0?"Один за рукояти   /   Груз тяжелее":"Груз на земле   /   Удерживайте E","release");
    }
    void UnloadCase(int id,bool unseal){
        var m=freight;
        if(!InReceiving||id!=m.lead||!m.Available||!InCamp(crew[id]))return;
        m.lead=m.mate=-1;m.lift=m.bump=0;
        m.status=unseal?Shipment.Supplies:Shipment.Credit;
        PlayHands(crew[id],unseal?Gesture.Unlock:Gesture.Press);
        if(unseal){
            boards+=CasePlanks;steel+=CaseParts;meds+=2;
            foreach(var p in crew)if(p!=null)Refill(p,0,0,1);
            News("Пломба сорвана   /   5 досок, 3 детали, 2 бинта и по вспышке","loot");
        }else{
            int deduction=Math.Min(m.Price,Math.Max(0,target-paid)),change=m.Price-deduction;
            paid+=deduction;cash+=change;receipts+=change;
            News("Груз принят   /   В квоту "+deduction+" кр."+(change>0?"     В кассу "+change+" кр.":""),"sale");
        }
    }
    bool HandleLoad(int id,Op op){
        var m=freight;
        if(!m.Holds(id))return false;
        if(op==Op.DropCase){DropCase(id,true);return true;}
        if(op==Op.Lamp||op==Op.GateLever||op==Op.SignalPing)return false;
        if(op==Op.Flash){
            if(crew[id].flashes>0&&crew[id].blind<=0)DropCase(id,true);
            return false;
        }
        if(op==Op.Use||op==Op.BreakSeal){
            if(!InReceiving)Tell(id,"Донесите груз в лагерь. G   Поставить");
            else if(id!=m.lead)Tell(id,"Решение за "+crew[m.lead].name);
            else UnloadCase(id,op==Op.BreakSeal);
        }else if(op!=Op.Attack)Tell(id,"Руки заняты    /    G   Поставить груз");
        return true;
    }
    static V Drive(Crew p)=>Q.Euler(0,p.yaw,0)*V.ClampMagnitude(new V(p.strafe,0,p.move),1);
    V PorterMotion(int id){
        var m=freight;
        if(!m.Tandem)return Drive(crew[id])*2.68f;
        // A shared push lets one worker guide at walking speed. Equal and opposite
        // inputs cancel. No steering is ever applied to either player's camera.
        V together=(Drive(crew[m.lead])+Drive(crew[m.mate]))*2.91f;
        V line=crew[id].p-crew[id==m.mate?m.lead:m.mate].p;line.y=0;
        float len=line.magnitude;
        if(len>2.05f)together-=line.normalized*Mathf.Max(0,V.Dot(line.normalized,together));
        if(len<1.38f)together+=line.normalized*((1.38f-len)*2f);
        return together;
    }
    bool Unfit(int id)=>id>=0&&(crew[id]==null||crew[id].Dead||Knocked(id)||Dragged(id));
    void FreightTick(float dt){
        var m=freight;
        m.bump=Mathf.Max(0,m.bump-dt);
        if(!m.Available)return;
        if(Unfit(m.mate))DropCase(m.mate,true);
        if(Unfit(m.lead))DropCase(m.lead,true);
        if(m.lead<0)return;
        var front=crew[m.lead];
        if(m.Tandem){
            var back=crew[m.mate];V span=back.p-front.p;
            if(Flat(span)>2.74f||Flat(span)<.65f||Mathf.Abs(span.y)>1.42f||
               !ClearReach(front.p+V.up*.92f,back.p+V.up*.92f))DropCase(m.mate,true);
        }
        m.lift=Mathf.Min(1,m.lift+dt*2.7f);
        V spot;
        if(m.Tandem){
            var rear=crew[m.mate];V side=rear.p-front.p;
            m.bearing=Heading(side)-90;
            spot=(rear.p+front.p)*.5f+V.up*.974f;
        }else{
            m.bearing=Mathf.DeltaAngle(0,Mathf.MoveTowardsAngle(m.bearing,front.yaw,dt*305));
            spot=front.p+m.Forward*1.04f+V.up*.986f;
            if(!ClearReach(front.p+V.up*.91f,spot))spot=front.p+m.Forward*.375f+V.up*.813f;
        }
        if((spot-m.centre).sqrMagnitude<16f&&m.lift<1)
            spot=V.Lerp(m.centre,spot,1-Mathf.Exp(-dt*12));
        m.centre=spot;
        if(front.speed>.1f&&Flat(spot)>26){
            m.noise-=dt;
            if(m.noise<=0){
                Attract(spot,m.lead);m.noise=night?9:17;
                Tell(m.lead,"Контейнер гремит. Слушайте лес.","lock");
                if(m.mate>=0)Tell(m.mate,"Контейнер гремит. Слушайте лес.","lock");
            }
        }
    }
    void WriteFreight(BinaryWriter w){
        var m=freight;
        w.Write((byte)m.day);w.Write((byte)m.status);w.Write((sbyte)m.lead);w.Write((sbyte)m.mate);
        Write(w,m.centre);w.Write(m.bearing);w.Write(m.lift);w.Write(m.bump);
    }
    void ReadFreight(BinaryReader r){
        var m=freight;
        m.day=r.ReadByte();m.status=(Shipment)r.ReadByte();m.lead=r.ReadSByte();m.mate=r.ReadSByte();
        m.centre=Read(r);m.bearing=r.ReadSingle();m.lift=r.ReadSingle();m.bump=r.ReadSingle();
        if(m.day<1||m.day>3||m.status>Shipment.Supplies||m.lead< -1||m.lead>=Limit||m.mate< -1||m.mate>=Limit||
           m.mate>=0&&(m.lead<0||m.mate==m.lead)||!m.Available&&m.lead>=0||
           !(m.centre.sqrMagnitude<3500000&&Mathf.Abs(m.bearing)<=540&&m.lift>=0&&m.lift<=1&&m.bump>=0&&m.bump<=.35f))
            throw new InvalidDataException("Invalid freight state");
    }
}
