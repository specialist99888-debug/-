using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Place=SeverFM.Position;

public sealed partial class Contract
{
    static readonly V fmSize=new(.177f,SeverFM.Radius,.081f);
    // Sweep the body rather than its centre ray. Ignore the releasing capsule,
    // handles, decorative triggers and the other workers' controllers.
    bool RadioCast(V origin,V move,out RaycastHit result){
        result=default;
        float len=move.magnitude;if(len<.000005f)return false;
        int n=Physics.BoxCastNonAlloc(origin,fmSize,move/len,handleHits,Q.Euler(0,fm.yaw,0),
            len+.0015f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        bool found=false;
        for(int i=0;i<n;i++){
            var hit=handleHits[i];
            if(hit.collider is CharacterController||found&&hit.distance>=result.distance)continue;
            if(hit.distance<=0&&hit.point==V.zero)continue;
            if(V.Dot(hit.normal,move)>=0)continue;
            result=hit;found=true;
        }
        return found;
    }
    void ReleaseSet(int i,bool throwIt){
        if(!Tunes(i))return;
        var p=crew[i];if(p==null){fm.Dock();return;}
        fm.owner=fm.offer=-1;fm.offerTime=fm.interest=fm.bounce=0;fm.normal=V.up;
        fm.pose=Place.Flight;fm.yaw=p.yaw;
        V eye=p.p+V.up*(p.Dead?.58f:1.272f);
        V along=Q.Euler(0,p.yaw,0)*V.forward;
        V offset=throwIt?p.Aim*.45f:along*(p.Dead?.32f:.81f);
        if(RadioCast(eye,offset,out var hit))offset=offset.normalized*Mathf.Max(0,hit.distance-.01f);
        fm.point=eye+offset;
        fm.velocity=throwIt?p.Aim*8.15f+V.up*2.36f+Drive(p)*1.25f:V.down*.35f;
        fm.Changed();
    }
    void LandSet(V normal,bool water){
        fm.velocity=V.zero;fm.normal=normal;
        fm.pose=water?Place.Float:Place.Rest;
        fm.bounce=0;fm.Changed();
    }
    void FallSet(float dt){
        const float h=SeverFM.Radius;
        int steps=Mathf.Clamp(Mathf.CeilToInt(dt/.018f),1,16);dt/=steps;
        for(int i=0;i<steps&&fm.Flying;i++){
            fm.bounce+=dt;
            V move=(fm.velocity-V.up*4.905f*dt)*dt;
            fm.velocity-=V.up*(9.81f*dt);
            bool collision=RadioCast(fm.point,move,out var hit);
            V q=fm.point+move.normalized*(collision?Mathf.Max(0,hit.distance-.001f):move.magnitude);
            q.x=Mathf.Clamp(q.x,-District.Limit,District.Limit);
            q.z=Mathf.Clamp(q.z,-District.Limit,District.Limit);
            bool mine=Flat(q-PitOrigin)<38&&q.y<PitOrigin.y-.18f;
            float ground=District.Height(q.x,q.z);
            int pool=mine?-1:District.Pool(q);
            if(pool>=0&&District.Lakes[pool].origin.y>ground+.06f&&q.y<=District.Lakes[pool].origin.y+.035f){
                q.y=District.Lakes[pool].origin.y+.035f;fm.point=q;
                LandSet(V.up,true);break;
            }
            if(!mine&&q.y<ground+h){
                q.y=ground+h;fm.point=q;
                V gradient=new V(District.Height(q.x-.11f,q.z)-District.Height(q.x+.11f,q.z),.22f,
                    District.Height(q.x,q.z-.11f)-District.Height(q.x,q.z+.11f));
                LandSet(gradient.normalized,false);break;
            }
            fm.point=q;
            if(collision){
                var n=hit.normal;
                if(n.y>.55f){
                    // Fit to the plane under the feet, not the downhill corner of the box.
                    if(Mathf.Abs(n.y)>.01f){
                        float y=hit.point.y+(h-n.x*(q.x-hit.point.x)-n.z*(q.z-hit.point.z))/n.y;
                        if(Mathf.Abs(y-q.y)<.22f)fm.point.y=y+.002f;
                    }
                    LandSet(n,false);break;
                }
                fm.velocity=V.Reflect(fm.velocity,n)*.34f;fm.point+=n*.006f;
                fm.dirty=true;
            }
            // Catch a thrown set outside streamed colliders or below the playable world.
            if(fm.bounce>3.4f||fm.point.y<ground-32){fm.Dock();break;}
        }
    }
}
