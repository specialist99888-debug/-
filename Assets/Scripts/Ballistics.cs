using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // One small reliable report per shot. Guests receive the *resolved* contacts,
    // never submit their own hits, and need no copies of distant terrain colliders.
    public enum Contact:byte { Air, Soil, Timber, Stone, Steel, Water, Blood, Armour }
    public struct Hit {
        public Contact surface;
        public V point,normal;
        public Hit(Contact type,V p,V n){surface=type;point=p;normal=n;}
    }
    public sealed class Volley {
        public int shooter,weapon;
        public uint trigger;
        public V eye;
        public Hit[] impacts;
        public byte[] Pack(){
            using var b=new MemoryStream(194);using var w=new BinaryWriter(b);
            w.Write((byte)3);w.Write((byte)shooter);w.Write((byte)weapon);w.Write(trigger);Write(w,eye);
            foreach(Hit h in impacts){
                w.Write((byte)h.surface);Write(w,h.point);
                w.Write((sbyte)(h.normal.x*127));w.Write((sbyte)(h.normal.y*127));w.Write((sbyte)(h.normal.z*127));
            }
            return b.ToArray();
        }
        public static Volley Decode(BinaryReader r){
            var v=new Volley{shooter=r.ReadByte(),weapon=r.ReadByte(),trigger=r.ReadUInt32(),eye=Read(r)};
            if(v.shooter>=Limit||v.weapon!=0&&v.weapon!=2&&v.weapon!=3||!(v.eye.sqrMagnitude<3800000))throw new InvalidDataException();
            v.impacts=new Hit[v.weapon==2?9:1];
            for(int i=0;i<v.impacts.Length;i++){
                Contact surface=(Contact)r.ReadByte();V p=Read(r);
                V n=new V(r.ReadSByte(),r.ReadSByte(),r.ReadSByte()).normalized;
                if(surface>Contact.Armour||!((v.eye-p).sqrMagnitude<160*160)||n.sqrMagnitude<.9f)throw new InvalidDataException();
                v.impacts[i]=new Hit(surface,p,n);
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
            return v;
        }
    }
    public Action<Volley> Shot;
    int pattern;
    readonly float[] trauma=new float[Limit];
    void Cut(int id,V eye,V point,V dir)=>Shot?.Invoke(new Volley{shooter=id,weapon=0,eye=eye,impacts=new[]{new Hit(Contact.Blood,point,-dir)}});
    static V Vital(Horror h,int j){
        float head=h.species switch{Species.Watcher=>3.13f, Species.Rattle=>1.15f, Species.Drowned=>1.92f, Species.Mimic=>1.67f,_=>1.99f};
        V p=h.pos+V.up*(j==0?head:j==1?h.Chest:h.Chest*(h.species==Species.Moth?.89f:.56f));
        if(h.species==Species.Rattle&&j==0)p+=h.Facing*.61f;
        return p;
    }
    static float RadiusOf(Horror h,int j)=>(j==0?.76f:1)*(h.species==Species.Moth?.51f:h.species==Species.Watcher?.485f:.625f);
    static bool Sphere(V origin,V dir,V centre,float radius,float limit,out float hit){
        V d=centre-origin;
        float z=V.Dot(d,dir),chord=radius*radius-(d.sqrMagnitude-z*z);
        hit=0;
        if(z<=0||chord<=0)return false;
        hit=Mathf.Max(.014f,z-Mathf.Sqrt(chord));
        return hit<limit;
    }
    static Contact SurfaceOf(RaycastHit hit){
        V p=hit.point;
        if(hit.normal.y>.65f){
            switch(global::Footing.Under(p)){
                case "metal":return Contact.Steel;
                case "wood":return Contact.Timber;
            }
        }
        if(hit.collider is MeshCollider){
            if(p.y-District.Height(p.x,p.z)<.124f)return Contact.Soil;
            return Mathf.Abs(hit.normal.y)<.22f?Contact.Timber:Contact.Stone;
        }
        if(hit.collider is CharacterController)return Contact.Air;
        int site=District.Site(p,48);
        if(site==2)return Contact.Stone;
        if(site>=3||Flat(p-Engine)<1.86f||Flat(p-Dock)<1.54f)return Contact.Steel;
        return Contact.Timber;
    }
    static Hit Trace(V eye,V dir,ref float depth){
        Hit hit=new Hit(Contact.Air,eye+dir*depth,-dir);
        if(Physics.Raycast(eye,dir,out var obstacle,depth,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            depth=obstacle.distance;
            hit=new Hit(SurfaceOf(obstacle),obstacle.point,obstacle.normal);
        }
        if(dir.y<-.00001f)foreach(var lake in District.Lakes){
            float d=(lake.origin.y-eye.y)/dir.y;
            if(d<=0||d>=depth)continue;
            V p=eye+dir*d;
            if(lake.Radius(p.x,p.z)>1.02f||District.Height(p.x,p.z)>lake.origin.y)continue;
            depth=d;hit=new Hit(Contact.Water,p,V.up);
        }
        return hit;
    }
    bool FireRound(Crew p,int id){
        bool shell=p.tool==2;
        V eye=AtEyes(p),aim=p.Aim;
        if(!shell)map.CoverShot(eye,aim);
        V side=V.Cross(V.up,aim).normalized,high=V.Cross(aim,side);
        float phase=(pattern++%127)*2.399963f;
        var volley=new Volley{shooter=id,weapon=p.tool,trigger=p.acceptedEvent,eye=eye,impacts=new Hit[shell?9:1]};
        float bossLoss=0;int strikes=0;
        bool plate=false,hitAny=false;
        Array.Clear(trauma,0,trauma.Length);
        Array.Clear(wildDamage,0,wildDamage.Length);
        for(int i=0;i<volley.impacts.Length;i++){
            // Centre pellet plus eight independently occluded rays through the choke.
            float a=phase+i*2.399963f;
            V dir=i==0?aim:(aim+.051f*Mathf.Sqrt(i*.125f)*(Mathf.Cos(a)*side+Mathf.Sin(a)*high)).normalized;
            float depth=shell?31:155;
            Hit hit=Trace(eye,dir,ref depth);
            int focus=-1;bool head=false;
            for(int k=0;k<Limit;k++){
                Horror h=horrors[k];
                if(!h.Active)continue;
                for(int j=0;j<3;j++){
                    V centre=Vital(h,j);
                    if(!Sphere(eye,dir,centre,RadiusOf(h,j),depth,out float d))continue;
                    if(!Visible(eye,centre))continue;
                    focus=k;head=j==0;depth=d;
                    V strike=eye+dir*d;
                    hit=new Hit(Contact.Blood,strike,(strike-centre).normalized);
                }
            }
            int wild=WildContact(eye,dir,ref depth,ref hit,out bool vulnerable);
            if(wild>=0)focus=-1;
            int striker=Striker(eye,dir,ref depth,ref hit);
            if(striker>=0)focus=wild=-1;
            if(hunting&&V.Distance(Heart,eye)<=(shell?31:155)&&Sphere(eye,dir,Heart,2.84f,depth,out float impact)
                &&Visible(eye,Heart)){
                focus=wild=striker=-1;
                float offset=V.Cross(Heart-eye,dir).magnitude;
                bool fragile=WeakSpot&&offset<=1.82f;
                if(fragile){
                    float damage=shell?Mathf.Lerp(58,9,Mathf.InverseLerp(6,31,V.Dot(Heart-eye,dir)))/9:
                        (p.scoped&&offset<1.12f?108:66)+(calibrated?18:0);
                    bossLoss+=damage;
                }else plate=true;
                V point=eye+dir*impact;
                hit=new Hit(fragile?Contact.Blood:Contact.Armour,point,(point-Heart).normalized);
            }
            if(striker>=0){strikes|=1<<striker;hitAny=true;}
            if(wild>=0){
                hitAny=true;
                wildDamage[wild]+=shell?Mathf.Lerp(89,14,Mathf.InverseLerp(6,31,depth))/9:vulnerable?154:82;
            }
            if(focus>=0){
                hitAny=true;
                trauma[focus]+=shell?Mathf.Lerp(85,15,Mathf.InverseLerp(6,31,depth))/9:head?151:79;
            }
            volley.impacts[i]=hit;
        }
        Shot?.Invoke(volley);
        Scatter(eye,shell?41:59);
        for(int k=0;k<wildDamage.Length;k++)if(wildDamage[k]>0)HarmAnimal(id,k,wildDamage[k]);
        for(int k=0;k<Limit;k++)if(trauma[k]>0)Wound(p,id,horrors[k],trauma[k]);
        if(strikes>0)for(int k=0;k<woods.devices.Length;k++)if((strikes&(1<<k))!=0)TriggerDevice(woods.devices[k],id,true);
        if(bossLoss>0)BreakHeart(id,bossLoss);
        else if(plate)Tell(id,WeakSpot?"Броня":"Рикошет","");
        return hitAny||bossLoss>0||plate;
    }
}
