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
        if(!freight.Available||p==null||p.Dead||Carrying(id)||freight.Tandem)return false;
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
        if(!unseal&&!Pack(PackageKind.Freight,m.Price)){Tell(id,"Стеллаж занят");return;}
        m.lead=m.mate=-1;m.lift=m.bump=0;
        m.status=unseal?Shipment.Supplies:Shipment.Credit;
        PlayHands(crew[id],unseal?Gesture.Unlock:Gesture.Press);
        if(unseal){
            boards+=CasePlanks;steel+=CaseParts;meds+=2;
            foreach(var p in crew)if(p!=null)Refill(p,0,0,1);
            News("Пломба сорвана   /   5 досок, 3 детали, 2 бинта и по вспышке","loot");
        }else{
            News("Груз 17 под навесом   /   "+m.Price+" кр. после погрузки","latch");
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
    static readonly V caseHalf=new(.589f,.342f,.383f);
    readonly Collider[] caseTouch=new Collider[16];
    // Sweep the actual width of the box. This lets a porter slide along a
    // fence while stopping the far corner before it enters the timber.
    V CaseSlide(V velocity,float dt)=>CaseSlide(velocity,dt,freight.centre,freight.bearing,freight.lift);
    V CaseSlide(V velocity,float dt,V centre,float bearing,float lift){
        float speed=velocity.magnitude;
        if(speed<.01f||lift<.9f)return velocity;
        int n=Physics.BoxCastNonAlloc(centre,caseHalf,velocity/speed,handleHits,
            Q.Euler(0,bearing,0),speed*dt+.049f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            var hit=handleHits[i];
            if(hit.collider is CharacterController||hit.distance<.0001f||hit.normal.y>.65f)continue;
            V normal=new V(hit.normal.x,0,hit.normal.z);normal.Normalize();
            float into=V.Dot(velocity,normal);
            if(into<0)velocity-=normal*into;
        }
        return velocity;
    }
    bool FitsCase(Crew p,float yaw,out V point,float tuck=0){
        var q=Q.Euler(0,yaw,0);
        V along=q*V.forward;
        float drop=Mathf.SmoothStep(0,.166f,Mathf.InverseLerp(2,26,p.pitch));
        point=p.p+along*(1.008f-drop*.39f-tuck)+V.up*(.912f-drop);
        point.y=Mathf.Max(point.y,OnSurface(point)+.438f);
        if(point.y>p.p.y+1.072f||!ClearReach(p.p+V.up*.935f,point))return false;
        int n=Physics.OverlapBoxNonAlloc(point,caseHalf,caseTouch,q,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            if(caseTouch[i] is CharacterController)continue;
            if(map.IsTerrain(caseTouch[i]))continue;
            return false;
        }
        return n<caseTouch.Length;
    }
    bool GuideCase(Crew p,float dt,out V spot){
        var m=freight;
        float aim=Mathf.DeltaAngle(0,Mathf.MoveTowardsAngle(m.bearing,p.yaw,dt*335));
        if(FitsCase(p,aim,out spot)){m.bearing=aim;return true;}
        if(FitsCase(p,m.bearing,out spot))return true;
        // A turn requested at arm's length from a post: keep the load beside
        // the post. Never pop it into the camera or rotate the camera for it.
        for(int j=1;j<=6;j++)for(int k=-1;k<=1;k+=2){
            float slip=Mathf.DeltaAngle(0,aim+k*14*j);
            if(FitsCase(p,slip,out spot)){m.bearing=slip;return true;}
        }
        return false;
    }
    V PorterMotion(int id,float dt){
        var m=freight;
        if(!m.Tandem)return CaseSlide(Drive(crew[id])*2.68f,dt);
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
        }else if(!GuideCase(front,dt,out spot)){
            // Move back through a narrow gap without leaving the load inside a wall.
            if(Flat(front.p-m.centre)<1.64f&&ClearReach(front.p+V.up*.93f,m.centre))return;
            int id=m.lead;DropCase(id,false);
            Tell(id,"Груз остался у преграды   /   Подойдите с другой стороны","release");
            return;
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
