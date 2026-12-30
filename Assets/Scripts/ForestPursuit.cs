using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Terrain physics is streamed independently. A capsule must clear an
    // obstacle from shoulders to shins, not just at a single ray height.
    bool CreatureSpace(Horror h,V at,float margin=0){
        if(Mathf.Abs(at.x)>District.Limit-1||Mathf.Abs(at.z)>District.Limit-1||Refuge(at))return false;
        if(h.species==Species.Drowned&&!Bog(at))return false;
        float radius=(h.species==Species.Rattle?.426f:h.species==Species.Moth?.36f:.299f)+margin;
        float baseY=h.species==Species.Moth?1.49f:radius+.171f;
        int n=Physics.OverlapCapsuleNonAlloc(at+V.up*baseY,at+V.up*(h.Chest+.222f),radius,obstacles,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==obstacles.Length)return false;
        for(int i=0;i<n;i++){
            if(obstacles[i] is CharacterController||map.IsTerrain(obstacles[i]))continue;
            return false;
        }
        return true;
    }

    bool CreatureRun(Horror h,V destination,float margin=0){
        int steps=Mathf.Max(1,Mathf.CeilToInt(Flat(destination-h.pos)/.34f));
        V ground=h.pos;
        for(int i=1;i<=steps;i++){
            var next=District.Ground(V.Lerp(h.pos,destination,i/(float)steps));
            if(Mathf.Abs(next.y-ground.y)>.54f||!CreatureSpace(h,next,margin))return false;
            ground=next;
        }
        return true;
    }

    // Only observed feet, a recent noise or a direct hit may update the
    // pursuit. A still player can break contact behind real cover.
    bool TrackCreature(Horror h,Crew target,float d,float dt,out V aim){
        bool sound=Noisy(target)&&d<(target.sprint?24:13);
        bool sees=h.species!=Species.Rattle&&d<35&&ClearReach(AtEyes(target),h.Body);
        if(sees||sound||
            h.species==Species.Drowned&&ExposedToWater(target)&&d<12){
            h.mark=target.p;h.marked=true;h.lost=0;
        }else h.lost+=dt;
        aim=h.mark;
        if(h.lost>0){
            if(!h.marked||h.lost>4.2f||Flat(h.pos-aim)<1.07f){
                if(h.lost>4.2f)h.Set(Hunt.Retreat,2.1f);
                else{
                    h.Set(Hunt.Listen);
                    h.yaw=Mathf.DeltaAngle(0,h.yaw+Mathf.Sin(h.age*3.1f)*dt*43);
                }
                return false;
            }
        }else if(d>5.6f&&h.revenge<=0){
            // The watcher closes over a shoulder, the moth crosses the beam.
            // Neither can sidestep or bend the committed part of an attack.
            float flank=h.species switch{
                Species.Watcher=>h.flank*Mathf.Clamp((d-5.6f)*.39f,0,3.8f),
                Species.Moth=>Mathf.Sin(h.age*2.15f)*Mathf.Min(4,(d-5.6f)*.77f),
                Species.Drowned=>h.flank*Mathf.Min(1.43f,(d-5.6f)*.2f),_=>0};
            aim+=V.Cross(V.up,FlatDir(aim-h.pos))*flank;
        }
        return true;
    }

    bool SeekCreature(Horror h,V goal,float distance){
        V dir=FlatDir(goal-h.pos);
        float gap=Flat(goal-h.pos);
        if(gap<.012f)return false;
        BearPath route=h.route;
        V step=goal;
        if(route!=null&&route.Active){
            if(Flat(route.goal-goal)>3.6f||CreatureRun(h,goal,.023f))route.Clear();
            else if(!route.Next(this,out step))step=goal;
        }
        if((route==null||!route.Active)&&!CreatureRun(h,h.pos+dir*Mathf.Min(gap,1.52f),.034f)){
            if(h.replan>0)return false;
            route=h.route??=new BearPath(h);
            h.replan=.47f;
            if(!route.Plot(this,goal)||!route.Next(this,out step))return false;
        }
        V delta=step-h.pos;
        var end=h.pos+FlatDir(delta)*Mathf.Min(distance,Flat(delta));
        if(!CreatureRun(h,end)){
            route?.Clear();return false;
        }
        h.pos=District.Ground(end);h.yaw=Heading(delta);
        return true;
    }

    bool Advance(Horror h,V direction,float distance,bool committed=false){
        if(direction.sqrMagnitude<.0001f)return false;
        // A dodge or collision ends a charge. Never steer through cover.
        if(!committed)return SeekCreature(h,h.pos+direction*3.8f,distance);
        var end=h.pos+direction*distance;
        if(!CreatureRun(h,end))return false;
        h.pos=District.Ground(end);return true;
    }
}
