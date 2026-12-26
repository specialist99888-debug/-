using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    public float ward,wound,withdraw,stalk;
    public float bearPace,departure,bearFall;
    public bool rushing;
    public bool BearVisible=>hunting||departure>0||bearFall>0;
    public V Heart=>bear+V.up*(rushing?3.15f:4.74f)+face*(rushing?2.16f:1.14f);
    float crouch,runLeft,nextCharge,nextFlank,skirt,stalled;
    bool onWatch;
    int shoulder,wayOut=-1;
    V around,anchor,exit;
    void CancelCharge(){
        crouch=runLeft=windup=breach=0;
        assault=-1;rushing=false;ClearSpecial();
    }
    void BeginHunt(bool scout=false)
    {
        if(!scout){
            warning=dayVisit=0;
            if(kills>0){News("Смола ×2   /   Тихая ночь","dawn");return;}
            int chosen=-1;float value=float.MinValue;
            for(int i=0;i<Limit;i++){
                var p=crew[i];if(p==null||p.Dead)continue;
                float risk=p.tar*22+Mathf.Min(Flat(p.p),120)*.1f+ruckus[i]+(freight.Holds(i)?18:0);
                if(risk>value){chosen=i;value=risk;}
            }
            if(chosen<0)return;
            prey=chosen;
        }
        float ceiling=4800+2400*(peak-1)+Mathf.Min(cycle-1,8)*650;
        // Joining workers enlarge the pool, but a second visit never heals him.
        bossHP=Mathf.Min(ceiling,bossHP+Mathf.Max(0,ceiling-bossMax)+(preparedDay!=day?180:0));
        bossMax=ceiling;preparedDay=day;
        if(scout)dayVisit=37+4*day;
        lastSeen=crew[prey].p;
        bear=FindEntry(crew[prey],scout);
        face=FlatDir(lastSeen-bear);shoulder=(day+visits)%2==1?1:-1;
        CancelCharge();onWatch=true;
        stun=scorch=ward=wound=withdraw=skirt=stalled=departure=bearPace=bearFall=waveRadius=trailLost=0;
        specialDelay=scout?7.4f:10.1f;specials=escapes=0;lastWasHowl=false;decisionTime=3;
        rest=3;stalk=scout?2.45f:4.4f;nextFlank=24;nextCharge=5.1f;anchor=bear;
        News(scout?"Хозяин на следу   /   Ослепите его или спрячьтесь":"Хозяин вышел на охоту   /   Смола ×2","roar");
    }
    bool Expose(){
        if(!CanBlind)return false;
        CancelCharge();
        stun=stations[4]==2?3.7f:2.95f;ward=12.8f;wound=0;windup=0;scorch=0;rest=.8f;
        return true;
    }
    // The Host steps over low rails and pushes through trees but skirts full-height buildings.
    readonly Collider[] obstacles=new Collider[32];
    // The departure route normally uses an open gate. If all four are shut
    // the bear bounds over the chosen gate, without breaking the crew's work.
    V Footing(V point){
        V floor=District.Ground(point);
        if(departure>0&&wayOut>=0&&gates[wayOut]>0&&!open[wayOut]){
            V gate=Gate(wayOut);
            float along=V.Dot(floor-gate,gate.normalized)/4.3f;
            floor.y+=2.72f*Mathf.Max(0,1-along*along);
        }
        return floor;
    }
    bool BearSpace(V at){
        int n=Physics.OverlapCapsuleNonAlloc(at+V.up*2.52f,at+V.up*5.45f,1.08f,obstacles,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(obstacles[i] is BoxCollider)return false;
        return true;
    }

    // Pick a clear arc and hold it for several metres. Alternating clockwise and
    // counterclockwise at each post used to trap the animal at the lookout.
    bool Sidestep(V desired,float step,bool stuck){
        for(int i=0;i<12;i++){
            int side=(i%2==0?1:-1)*shoulder;
            float angle=(stuck?68:32)+(i/2)*23;
            V dir=Quaternion.Euler(0,side*angle,0)*desired;
            if(!BearSpace(Footing(bear+dir*step))||
               !BearSpace(Footing(bear+dir*1.4f))||
               !BearSpace(Footing(bear+dir*2.65f)))continue;
            shoulder=side;around=dir;skirt=stuck?6.6f:3.4f;
            return true;
        }
        return false;
    }

    void Turn(V dir,float dt){
        if(dir.sqrMagnitude<.001f)return;
        float heading=Mathf.MoveTowardsAngle(Heading(face),Heading(dir),dt*185);
        face=Quaternion.Euler(0,heading,0)*V.forward;
    }
    void Stride(V dir,float speed,float dt,bool backing=false)
    {
        if(speed<=0||dir.sqrMagnitude<.0001f)return;
        float step=speed*dt;
        if(Flat(bear-anchor)>2.7f){stalled=0;anchor=bear;}
        else stalled+=dt;
        bool stuck=stalled>1.85f;
        V steer=skirt>0?around:dir;
        V next=Footing(bear+steer*step);
        if(stuck||!BearSpace(next)){
            if(stuck){stalled=0;shoulder=-shoulder;}
            if(Sidestep(dir,step,stuck)){
                steer=around;
                next=Footing(bear+steer*step);
            }else if(BearSpace(bear))return;
            // A streamed building can materialize around an already moving bear.
            // In that case walk out, without teleporting in view of a player.
        }
        skirt=Mathf.Max(0,skirt-step);
        if(!backing)Turn(steer,dt);
        bear=next;bearPace=Mathf.Clamp01(speed/8);
    }

    void LeaveForest(int nearest,float dt){
        if(onWatch){
            onWatch=false;CancelCharge();stun=withdraw=ward=scorch=skirt=0;
            if(bossHP<=0)return;
            departure=12;wayOut=-1;stalled=0;anchor=bear;
            V away=FlatDir(bear-crew[nearest].p);
            if(away.sqrMagnitude<.01f)away=-face;
            if(Mathf.Max(Mathf.Abs(bear.x),Mathf.Abs(bear.z))<11.74f){
                float best=float.MaxValue;
                for(int i=0;i<4;i++){
                    V gate=Gate(i);
                    float cost=Flat(gate-bear)-3*V.Dot(gate.normalized,away);
                    if(gates[i]>0&&!open[i])cost+=100;
                    if(cost<best){best=cost;wayOut=i;}
                }
                away=Gate(wayOut).normalized;
            }
            exit=bear+away*132;
        }
        if(departure<=0)return;
        departure=Mathf.Max(0,departure-dt);
        V target=exit;
        if(wayOut>=0){
            V gate=Gate(wayOut),normal=gate.normalized;
            if(V.Dot(bear-gate,normal)>4.4f)wayOut=-1;
            else target=gate+normal*4.9f;
        }
        Stride(FlatDir(target-bear),10.5f,dt);
    }

    // A view of the high chest over a barricade isn't enough to land a paw.
    bool CanStrike(Crew p){
        V eyes=AtEyes(p);
        return !AcrossClosedGate(p.p,bear)&&Visible(eyes,bear+V.up*1.52f)&&Visible(eyes,Heart);
    }
    void Maul(int id){
        var victim=crew[id];
        Hurt(victim,36+(day-1)*5);victim.panic=.72f;
        Tell(id,victim.Dead?"Нужна помощь":"Удар Хозяина","hurt");
    }
    void Rush(float dt){
        if(crouch>0){crouch=Mathf.Max(0,crouch-dt);return;}
        runLeft-=dt;
        V next=District.Ground(bear+face*(16.4f*dt));
        if(!BearSpace(next)||AcrossClosedGate(bear,next)){
            runLeft=0;Tell(-1,"","crash");
            // A dodged rush into solid cover can also crack the armour.
            if(Expose()){Tell(-1,"Хозяин врезался   /   Сердце открыто","snap");return;}
        }
        else {
            bear=next;bearPace=1;
            if(TripSnare())return;
            for(int i=0;i<Limit;i++){
                var p=crew[i];if(p==null||p.Dead||!p.Near(bear,3.8f))continue;
                if(V.Dot(face,p.p-bear)<-.6f||!CanStrike(p))continue;
                Maul(i);runLeft=0;break;
            }
        }
        if(runLeft<=0){CancelCharge();rest=2.8f;withdraw=.78f;}
    }

    void StepHunt(int nearest,float dt){
        bearPace=0;
        if(bearFall>0)bearFall=Mathf.Max(0,bearFall-dt);
        DayTrail(dt,nearest);
        AdvanceWave(dt);
        if(!hunting){LeaveForest(nearest,dt);return;}
        if(specialDelay>0)specialDelay-=dt;
        if(ward>0)ward=Mathf.Max(0,ward-dt);
        if(stun>0){
            stun=Mathf.Max(0,stun-dt);
            if(stun==0){
                withdraw=wound>=90?2.7f:1;
                rest=withdraw+.7f;
                escapes++;
                if(dayVisit>0&&(escapes>=2||wound>=90))dayVisit=Mathf.Min(dayVisit,1.3f);
                if(wound>=90)Tell(-1,"Хозяин отшатнулся","roar");
            }
            return;
        }
        if(TripSnare())return;
        rest-=dt;stalk-=dt;nextFlank-=dt;nextCharge-=dt;
        if(withdraw>0){
            withdraw=Mathf.Max(0,withdraw-dt);
            Stride(-face,6.4f,dt,true);
            return;
        }
        prey=Track(nearest,dt);
        var victim=crew[prey];
        V diff=victim.p-bear;diff.y=0;float distance=diff.magnitude;
        float beam=lampOn&&Flat(bear-new V(4,0,6))<27?1.18f:0;
        foreach(var p in crew)if(p!=null&&p.Lamp){
            var ray=Heart-AtEyes(p);
            if(ray.sqrMagnitude<p.BeamRange*p.BeamRange&&V.Dot(p.Aim,ray.normalized)>.84f&&Visible(AtEyes(p),Heart))beam+=p.tool==1?1.3f:.63f;
        }
        scorch=!CanBlind?0:Mathf.Clamp(scorch+(beam>0?beam:-1.6f)*dt,0,4);
        if(scorch>=4&&Expose()){Tell(-1,"Свет прожёг панцирь","flash");return;}

        if(lureTime>0&&Flat(decoy-bear)<85){
            if(Flat(decoy-bear)>4)Stride(FlatDir(decoy-bear),8,dt);
            else Turn(FlatDir(decoy-bear),dt);
            return;
        }
        if(rushing){Rush(dt);return;}
        if(Special(dt))return;
        if(windup>0){
            windup=Mathf.Max(0,windup-dt);
            if(windup==0){
                if(distance<7.2f&&V.Dot(face,diff.normalized)>.3f&&CanStrike(victim))Maul(prey);
                rest=3.45f;withdraw=.62f;
            }
            return;
        }

        if(PickThreat(victim,distance,beam))return;
        if(CutAcross(victim,distance,dt))return;

        // A retreat and flank are real movement through the fog, audible from
        // their actual direction. The bait, siege and beam can interrupt them.
        if(distance<5.55f&&rest<=0&&breach<=0&&CanStrike(victim)){
            face=diff.sqrMagnitude>.001f?diff.normalized:face;
            windup=1.27f;Tell(-1,"","roar");return;
        }
        if(rest>2.6f){Turn(diff,dt);return;}
        V destination=victim.p;
        if(Siege(ref destination,dt)){
            if(breach>0)Turn(destination-bear,dt);
            else if(stun<=0&&withdraw<=0)Stride(FlatDir(destination-bear),beam>0&&ward<=0?3.7f:7.8f,dt);
            return;
        }
        if(SearchTrail(victim,distance,dt))return;
        if(nextFlank<=0&&rest<=0&&beam<=0&&distance>7.5f&&distance<29){
            shoulder=-shoulder;stalk=6.9f;nextFlank=27;nextCharge=8;
        }
        if(stalk>0&&distance>12&&beam<=0){
            V side=V.Cross(V.up,diff.normalized)*shoulder;
            V dir=FlatDir(side+diff.normalized*(distance>43?.35f:stalk>3?-1.35f:.06f));
            Stride(dir,nextFlank>18?5f:8.7f,dt);
            return;
        }
        if(nextCharge<=0&&rest<=0&&distance>=11&&distance<=24&&beam<=0&&Visible(AtEyes(victim),Heart)){
            if(escapes>0||specials>0||day==3){
                shoulder=-shoulder;
                intercept=bear+V.Cross(V.up,diff.normalized)*(7.8f*shoulder);
                feint=.78f;nextCharge=3;Tell(-1,"","growl");return;
            }
            StartRush(diff.normalized,distance);return;
        }
        if(distance<=4.65f&&CanStrike(victim)){Turn(diff,dt);return;}
        float rate=distance>37?11.2f:4.7f+day*.69f;
        if(distance<13&&victim.Near(V.zero,10)&&powered)rate*=.69f;
        if(beam>0)rate*=ward>0?.81f:.38f;
        Stride(diff.normalized,rate,dt);
    }
}
