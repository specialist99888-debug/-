using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    public const float FlareCycle=1.86f,ProdCycle=1.05f,PulseCycle=.77f;
    public static float DeviceAge(Crew p) => p==null||!p.device||p.cool<=0?-1:
        (p.tool==Launcher?FlareCycle:p.tool==Prod?ProdCycle:PulseCycle)-p.cool;
    static float Ramp(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public static float DeviceMotion(Crew p){
        float t=DeviceAge(p);if(t<0)return 0;
        if(p.tool==Launcher)return 1-Ramp(.041f,.315f,t);
        if(p.tool==Prod)return Ramp(0,.122f,t)*(1-Ramp(.212f,.614f,t));
        return Ramp(0,.115f,t)*(1-Ramp(.26f,PulseCycle,t));
    }
    public static float OpenBreech(Crew p){
        float t=DeviceAge(p);return Ramp(.32f,.668f,t)*(1-Ramp(1.397f,1.643f,t));
    }
    public sealed class FireStar {
        public V start,end;
        public float age,flight;
        public const float Life=12;
        public float Left=>Life+flight-age;
        public V Point(float sec){
            float t=Mathf.Clamp01(sec/flight);
            return V.Lerp(start,end,t)+V.up*(9.4f*flight*flight*t*(1-t));
        }
        public V At=>Point(age);
        public bool Burning=>age>=flight&&Left>0;
    }
    public readonly FireStar[] stars=new FireStar[Limit];

    void ActivateDevice(int id,Crew p){
        if(p.cool>0||p.reload>0||p.task>=0||p.actionTime>0||!CanUse(p,p.tool))return;
        if(p.tool==Finder){
            if(!(OnRescueBand(p)?SweepRelay(id,p):Scan(id,p)))return;
            p.cool=PulseCycle;
        }else if(p.tool==Launcher){
            if(p.rockets<=0){Tell(id,"Ракеты закончились   /   Магазин, вылазка");return;}
            p.rockets--;p.cool=FlareCycle;
            Launch(id,p);
        }else{
            if(p.coils<=0){Tell(id,"Нет катушек   /   Магазин, вылазка");return;}
            p.coils--;p.cool=ProdCycle;
            Discharge(id,p);
        }
        p.device=true;
    }
    void Launch(int id,Crew p){
        var star=stars[id]=new FireStar{start=AtEyes(p)};
        V a=star.start,velocity=p.Aim*31.5f;
        // Sweep every arc segment on the host. A flare sticks to the first
        // solid surface. Clients reconstruct the same parabola from 2 points.
        map.CoverShot(a,p.Aim);
        for(int i=1;i<=166;i++){
            float t=i*.03f;
            V b=star.start+velocity*t-V.up*(9.4f*t*t);
            if(Physics.Raycast(a,(b-a).normalized,out var hit,(b-a).magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                star.end=hit.point+hit.normal*.078f;
                star.flight=Mathf.Max(.035f,t-.03f+.03f*hit.distance/(b-a).magnitude);
                break;
            }
            a=b;
        }
        BearNoise(id,4);Attract(p.p,id);
        // At the world edge there may be no ground under the arc.
        if(star.flight==0){stars[id]=null;Tell(id,"Ракета улетела за границу леса","");return;}
        Tell(id,"Сигнальный огонь   /   12 с","");
    }
    void Discharge(int id,Crew p){
        BearNoise(id,3.8f);
        V eye=AtEyes(p);
        Horror victim=null;float best=3.23f;
        foreach(var h in horrors){
            if(!h.Active)continue;
            V ray=h.Body-eye;
            if(ray.magnitude>best||V.Dot(p.Aim,ray.normalized)<.74f||!Visible(eye,h.Body))continue;
            best=ray.magnitude;victim=h;
        }
        if(victim!=null){
            victim.Set(Hunt.Recover,3.2f);
            victim.investigate=victim.revenge=0;
            for(int i=0;i<Limit;i++)if(hooks[i]==victim)towTime[i]=0;
            Tell(id,"Разряд   /   Тварь оглушена на 3 с","");return;
        }
        V reach=bear+V.up*1.6f-eye;
        if(hunting&&threat==Threat.Howl&&brace>0&&reach.magnitude<5.06f&&V.Dot(p.Aim,reach.normalized)>.66f&&Visible(eye,eye+reach)){
            CancelCharge();specialDelay=7.6f;rest=1.24f;withdraw=1.03f;
            News("Разряд сорвал рёв Хозяина","snap");return;
        }
        Tell(id,"Разряд мимо","");
    }

    bool DrawnToFlare(Horror h,float dt){
        if(h.mode==Hunt.Blind||h.mode==Hunt.Recover||h.mode==Hunt.Surface)return false;
        bool moth=h.species==Species.Moth;
        foreach(var star in stars){
            if(star==null||!star.Burning)continue;
            V bulb=star.end+V.up*.25f,ray=bulb-h.Body;
            if(ray.sqrMagnitude>(moth?324:47)||!Visible(h.Body,bulb))continue;
            if(moth){
                h.Set(Hunt.Chase);
                if(Flat(ray)>1.24f)Advance(h,FlatDir(ray),dt*6.4f);
                else{
                    h.Set(Hunt.Listen);
                    h.yaw=Mathf.DeltaAngle(0,h.yaw+Mathf.DeltaAngle(h.yaw,Heading(ray))*dt*4);
                }
            }else{
                h.Set(Hunt.Recover,.65f);
                Advance(h,-FlatDir(ray),dt*6.4f);
                for(int i=0;i<Limit;i++)if(hooks[i]==h)towTime[i]=0;
            }
            return true;
        }
        return false;
    }
    float FireLight(){
        foreach(var f in stars)
            if(f!=null&&f.Burning&&(f.end-bear).sqrMagnitude<77&&Visible(f.end+V.up*.18f,Heart))return .91f;
        return 0;
    }

    // Positions are sent to the nearest 1/16 m. Only the authoritative host
    // uses the unsnapped contact to calculate line of sight.
    static void WritePlace(BinaryWriter w,V point){
        w.Write((short)Mathf.RoundToInt(point.x*16));w.Write((short)Mathf.RoundToInt(point.y*16));
        w.Write((short)Mathf.RoundToInt(point.z*16));
    }
    static V ReadPlace(BinaryReader r){
        V p=new V(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())/16;
        if(p.sqrMagnitude>3500000)throw new InvalidDataException("Положение");
        return p;
    }
    void WriteStars(BinaryWriter w){
        int mask=0;for(int i=0;i<Limit;i++)if(stars[i]!=null)mask|=1<<i;
        w.Write((byte)mask);
        foreach(var f in stars)if(f!=null){
            WritePlace(w,f.start);WritePlace(w,f.end);
            w.Write((ushort)Mathf.RoundToInt(f.age*1000));w.Write((ushort)Mathf.RoundToInt(f.flight*1000));
        }
    }
    void ReadStars(BinaryReader r){
        int mask=r.ReadByte();
        for(int i=0;i<Limit;i++){
            if((mask&(1<<i))==0){stars[i]=null;continue;}
            var f=stars[i]??=new FireStar();
            f.start=ReadPlace(r);f.end=ReadPlace(r);f.age=r.ReadUInt16()*.001f;f.flight=r.ReadUInt16()*.001f;
            if(f.flight<.025f||f.flight>5f||f.Left<-.01f||(f.start-f.end).sqrMagnitude>32400)
                throw new InvalidDataException("Сигнальная ракета");
        }
    }
}
