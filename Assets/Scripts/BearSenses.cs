using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Private information only on the host. A snapshot contains the animation
    // state, never a hidden worker's trail. A sound points to where it happened.
    public enum HuntingMode:byte { Listening, Tracking, Pursuit, Circling, Siege }
    public HuntingMode huntingMode;
    public bool spotted;
    public V LastEvidence=>lastSeen;
    struct BearPrint { public V spot; public float born,reach,life; public int owner; }
    readonly BearPrint[] tracks=new BearPrint[Limit*27];
    int traceCursor,searchStep;
    float senseClock,lastEvidence,trailSample,lookCooldown,alertDelay;
    V velocity,searchPoint;
    float searchLeft,previousSight;
    int seenId;
    bool enteringCamp;

    void PickUpTrail(){
        spotted=enteringCamp=false;woods.stare=0;
        huntingMode=HuntingMode.Tracking;
        traceCursor=searchStep=0;seenId=-1;
        senseClock=lastEvidence=trailSample=lookCooldown=alertDelay=searchLeft=0;
        previousSight=-2;velocity=V.zero;
        System.Array.Clear(tracks,0,tracks.Length);
        ResetPerimeter();
    }

    void LeavePrint(int id,V spot,float reach,float life){
        if(!hunting||reach<=0)return;
        tracks[traceCursor]=new BearPrint{owner=id,born=senseClock,spot=spot,reach=reach,life=life};
        traceCursor=(traceCursor+1)%tracks.Length;
    }
    void LeaveTracks(float dt){
        senseClock+=dt;trailSample-=dt;
        if(trailSample>0)return;
        trailSample=.72f;
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null||p.Dead)continue;
            bool load=freight.Holds(i),run=p.sprint&&p.speed>.66f;
            // A runner can turn the corner before the animal reaches a footfall.
            // Resin leaves longer-lived scent than a boot print on wet ground.
            if(p.tar>0||load)LeavePrint(i,p.p,load?32:17+3*Mathf.Min(4,p.tar),15);
            else if(p.speed>.16f)LeavePrint(i,p.p,run?23:7.5f,run?5.4f:2.1f);
        }
    }

    // Trace from just ahead of the spine so the projecting muzzle cannot see
    // through a fence. Keep the low stance steady between footfalls. Bobbing
    // with the exact skull would flicker the lock along a log pile or sill.
    float HuntingEye=>rushing?3.5f:Prowling?4.03f:5.76f;
    bool Sees(Crew p,float dist){
        if(dist>(p.Lamp?71:night?48:62))return false;
        V ray=FlatDir(p.p-bear);
        float dot=V.Dot(ray,face);
        // Wide peripheral vision up close. Turning off a lamp behind cover
        // actually breaks contact, even for the worker the hunt began on.
        if(dist>3.1f&&dot<(dist<10?-.41f:p.Lamp?.02f:.27f))return false;
        if(AcrossClosedGate(bear,p.p))return false;
        // Ignore player capsules on this ray. An ally standing one step
        // in front of the resin carrier is not a wall to a six-metre animal.
        return ClearReach(AtEyes(p),bear+V.up*HuntingEye+face*.75f);
    }

    void Sense(int nearest,float dt){
        alertDelay-=dt;decisionTime-=dt;lookCooldown-=dt;
        if(crew[prey]==null||crew[prey].Dead){
            prey=nearest;spotted=false;decisionTime=lookCooldown=0;
            feint=windup=0;velocity=V.zero;
        }
        // At paw range recheck cover on the very same simulation tick.
        if(lookCooldown>0&&Flat(crew[nearest].p-bear)>8&&Flat(lastFoot-bear)<1.9f)return;
        lookCooldown=.094f;
        int choice=-1;
        float best=float.NegativeInfinity;
        bool committed=LockedOn;
        for(int i=0;i<Limit;i++){
            var p=crew[i];
            if(p==null||p.Dead||committed&&i!=prey)continue;
            float d=Flat(p.p-bear);
            if(!Sees(p,d))continue;
            // Hysteresis holds an ordinary pursuit, but an immediate
            // interception at paw range beats a distant running target.
            float priority=-d+Mathf.Clamp01((8.5f-d)/2.5f)*22f+Mathf.Min(p.tar*4,11)+ruckus[i]*.7f+(freight.Holds(i)?10:0);
            priority+=Challenger(i,p,d);
            if(i==prey&&spotted)priority+=decisionTime>0?21:4;
            if(priority>best){best=priority;choice=i;}
        }

        bool hadSight=spotted;
        spotted=choice>=0;
        if(spotted){
            V now=crew[choice].p;
            float since=senseClock-previousSight;
            if(choice==seenId&&hadSight&&since>.001f)
                velocity=V.Lerp(velocity,V.ClampMagnitude((now-lastSeen)/since,8.75f),.51f);
            else velocity=V.zero;
            if(!hadSight||choice!=prey){
                decisionTime=1.65f;
                if(choice!=prey)SwitchPrey(prey,choice);
                if(!committed){
                    ResetPath();
                    stalk=0;
                    float range=Flat(now-bear);
                    if(alertDelay<=0&&range<53&&lureTime<=0&&woods.brake<=0){
                        // Once per clean sighting. A switch between visible
                        // teammates or a quick peek around a trunk never
                        // buys a second pause. Light and snares still work.
                        if(!hadSight&&range>14&&since>1.31f&&ForestEnabled&&!InCamp(crew[choice])){
                            woods.stare=LookDuration;woodsDirty=true;
                        }else Tell(choice,"","notice");
                        alertDelay=13;
                    }
                }
            }
            seenId=prey=choice;previousSight=senseClock;
            lastSeen=now;lastEvidence=senseClock;trailLost=0;
            searchLeft=0;searchStep=0;enteringCamp=false;
        }else{
            EndStare();
            // A noise can update the search, not grant vision through a wall.
            float freshest=lastEvidence;
            int record=-1;
            for(int k=0;k<tracks.Length;k++){
                var t=tracks[k];float age=senseClock-t.born;
                if(t.life<=0||t.born<=freshest||age>t.life||crew[t.owner]==null||crew[t.owner].Dead)continue;
                if(committed&&prey!=t.owner)continue;
                if(Flat(t.spot-bear)>t.reach*(1-.38f*age/t.life))continue;
                freshest=t.born;record=k;
            }
            if(record>=0){
                var t=tracks[record];
                prey=t.owner;lastSeen=t.spot;lastEvidence=t.born;
                searchStep=0;searchLeft=0;enteringCamp=false;velocity=V.zero;
            }else if(hadSight){
                // Reduce to a single extrapolated step rather than secretly
                // following inputs. The previous visual contact stays fixed.
                velocity=V.ClampMagnitude(velocity,5.2f);
                searchLeft=0;searchStep=0;
            }
            trailLost=senseClock-lastEvidence;
        }
    }

    V Lead(float distance){
        V movement=velocity;movement.y=0;
        return lastSeen+V.ClampMagnitude(movement*Mathf.Clamp((distance-4)*.045f,0,.62f),3.1f);
    }

    void SearchTrail(float dt){
        // A running tape is a continuous signal. Losing visual contact with
        // the worker still leaves a live beacon at the camp for the hunt.
        if(!night&&!Recording&&trailLost>14&&Flat(lastSeen-bear)<28){
            dayVisit=Mathf.Min(dayVisit,.12f);return;
        }
        // If a hunt goes cold during a long night, noisy camp machinery
        // becomes an objective. No player coordinates are used for that trip.
        if(night&&trailLost>14)enteringCamp=true;
        if(WatchDoor(dt))return;
        V focus=enteringCamp?V.zero:lastSeen+velocity*.48f;
        focus.y=bear.y;
        float range=Flat(focus-bear);
        if(enteringCamp&&range<20){
            Patrol(dt);return;
        }
        if(range>3.1f&&searchStep==0&&!stoppedAtCover){
            huntingMode=HuntingMode.Tracking;
            WalkTo(focus,range>33?10.3f:trailLost<2.1f?7.4f:5.4f,dt);
            return;
        }

        // Sniff at the end of the actual trail, stop and listen, then widen
        // the search in distinct arcs. Don't circle a single spot forever.
        searchLeft-=dt;
        if(searchLeft<=0||stoppedAtCover&&searchLeft<1.4f){
            int arc=searchStep++%6;
            V from=face;
            if(from.sqrMagnitude<.1f)from=V.forward;
            float sweep=arc==0?-62:arc%2==1?91:-137;
            searchPoint=focus+Quaternion.Euler(0,shoulder*sweep,0)*from*(arc==0?3:6+arc*2.35f);
            searchLeft=arc==0?1.12f:2.55f;
            ResetPath();
        }
        if(searchStep%6==1||Flat(searchPoint-bear)<1.9f){
            huntingMode=HuntingMode.Listening;
            Turn(searchPoint-bear,dt*.57f);return;
        }
        huntingMode=HuntingMode.Tracking;
        WalkTo(searchPoint,6.45f,dt);
    }
}
