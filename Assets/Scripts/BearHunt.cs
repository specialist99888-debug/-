using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    public const float AssistedExposure=3.7f,BaseExposure=2.95f;
    public float ExposureTime=>(stations[4]==2?AssistedExposure:BaseExposure)*(1-.24f*Fury);
    public float ward,wound,withdraw,stalk;
    public float bearPace,departure,bearFall;
    public bool rushing;
    public bool BearVisible=>hunting||departure>0||bearFall>0;
    // The stalk is low. Light and shots should aim at the moving chest.
    // Once stunned the weak point returns to the upright, exposed sternum.
    public const float LookDuration=1.84f;
    public float LookHold=>.69f-.26f*Fury;
    public float StareAge=>LookDuration-woods.stare;
    public bool Prowling=>ForestEnabled&&hunting&&stun<=0&&windup<=0&&breach<=0&&snarl<=0&&
        threat==Threat.None&&woods.move==Instinct.None&&woods.brake<=0;
    public V Heart=>bear+V.up*(rushing?3.15f:Prowling?3.43f:4.74f)+face*(rushing?2.16f:Prowling?1.57f:1.14f);
    void EndStare(){if(woods.stare>0){woods.stare=0;woodsDirty=true;}}
    float crouch,runLeft,nextCharge,nextFlank;
    bool onWatch;
    int shoulder,wayOut=-1;
    V exit,escapeStep;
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
                float risk=p.tar*22+Mathf.Min(Flat(p.p),120)*.1f+ruckus[i]+(freight.Holds(i)||HeldBale(i)!=null?18:0)+(woods.remembered==i?14:0);
                if(risk>value){chosen=i;value=risk;}
            }
            if(chosen<0)return;
            prey=chosen;
        }
        float ceiling=4800+2400*(peak-1)+Mathf.Min(cycle-1,8)*650;
        // Joining workers enlarge the pool, but a second visit never heals him.
        bossHP=Mathf.Min(ceiling,bossHP+Mathf.Max(0,ceiling-bossMax)+(preparedDay!=day?180:0));
        bossMax=ceiling;preparedDay=day;
        bool bell=scout&&Recording;
        if(scout)dayVisit=bell?RecordingWindow:37+4*day;
        lastSeen=bell?Engine:crew[prey].p;
        bear=FindEntry(bell?new Crew{p=V.zero,yaw=crew[prey].yaw}:crew[prey],scout);
        face=FlatDir(lastSeen-bear);shoulder=(day+visits)%2==1?1:-1;
        CancelCharge();PickUpTrail();onWatch=true;snarl=nextSnarl=0;
        escapeStep=V.zero;
        lampTrip=stun=scorch=ward=wound=withdraw=departure=bearPace=bearFall=waveRadius=trailLost=0;
        woods.focus=0;woods.previous=-1;System.Array.Clear(woods.attention,0,Limit);
        specialDelay=(scout?7.4f:9.72f)-Fury*3;specials=escapes=0;lastWasHowl=false;decisionTime=3;
        rest=3;stalk=scout?2.45f:4.4f;nextFlank=24;nextCharge=5.1f;ResetPath();
        if(bell){rest=1.36f;stalk=0;News("Защищайте дизель   /   Дайте Хозяину взреветь","growl");return;}
        News(scout?"Хозяин на следу   /   Ослепите его или спрячьтесь":"Хозяин вышел на охоту   /   Смола ×2","roar");
    }
    bool Expose(){
        if(!CanBlind)return false;
        CancelCharge();EndStare();snarl=0;escapeStep=V.zero;
        stun=ExposureTime;ward=WardPeriod;wound=0;windup=0;scorch=0;rest=.8f;
        return true;
    }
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
    void LeaveForest(int nearest,float dt){
        if(onWatch){
            onWatch=false;CancelCharge();stun=withdraw=ward=scorch=0;
            if(bossHP<=0)return;
            departure=12;wayOut=-1;ResetPath();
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
        WalkTo(target,10.5f,dt);
    }

    // A view of the high chest over a barricade isn't enough to land a paw.
    bool CanStrike(Crew p){
        V eyes=AtEyes(p);
        return !AcrossClosedGate(p.p,bear)&&Visible(eyes,bear+V.up*1.52f)&&Visible(eyes,Heart);
    }
    // A real bite, with a target locked at impact, not a camera or UI effect.
    public const float SnapDuration=.78f;
    public float snarl,snarlReach;
    float nextSnarl;
    bool SnapAt(float distance){
        if(nextSnarl>0||distance<3.12f||distance>7.7f)return false;
        nextSnarl=21f;snarl=SnapDuration;snarlReach=distance;
        return true;
    }
    void Maul(int id){
        var victim=crew[id];
        Hurt(victim,36+(day-1)*5+WrathLevel*3);
        woods.previous=id;woods.merciful=4;woods.focus=12;decisionTime=0;victim.panic=.72f;
        Tell(id,victim.Dead?"Нужна помощь":"Удар Хозяина",SnapAt(Flat(victim.p-bear))?"maul":"hurt");
    }
    void Rush(float dt){
        if(crouch>0){crouch=Mathf.Max(0,crouch-dt);return;}
        runLeft-=dt;
        V next=District.Ground(bear+face*(RushPace*dt));
        if(!ClearRun(bear,next,.025f)||AcrossClosedGate(bear,next)){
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

    // The first hit earns space. After repeated flashes the bear learns
    // to move across the beam. Pick a clear side before committing, without
    // turning through a wall or acquiring a fresh target while blinded.
    void Recoil(){
        bool hard=wound>=90;
        escapes++;
        bool sidestep=night&&(escapes>1||day>1&&hard||InSearchlight);
        withdraw=hard?2.36f:1;
        escapeStep=-face;
        if(sidestep){
            V right=V.Cross(V.up,face);
            int side=V.Dot(bear-LampOrigin,right)>.1f?1:-1;
            if(!TrackingLamp)side=-shoulder;
            for(int j=0;j<6;j++,side=-side){
                V test=(right*side-face*(j>=4?.9f:hard?.44f:.19f)).normalized;
                float length=j<2&&hard?7.4f:4.65f;
                if(!ClearRun(bear,bear+test*length))continue;
                shoulder=side;escapeStep=test;
                withdraw=length/6.4f;
                huntingMode=HuntingMode.Circling;
                break;
            }
            nextCharge=Mathf.Min(nextCharge,withdraw+.33f);
            nextFlank=Mathf.Max(nextFlank,6);
            stalk=0;
        }
        rest=withdraw+(sidestep?.27f:.7f);
        if(dayVisit>0&&!Recording&&(escapes>=2||hard))dayVisit=Mathf.Min(dayVisit,1.3f);
        if(hard)Tell(-1,"","roar");
        ResetPath();
    }

    void StepHunt(int nearest,float dt){
        bearPace=0;
        snarl=Mathf.Max(0,snarl-dt);nextSnarl-=dt;
        if(bearFall>0)bearFall=Mathf.Max(0,bearFall-dt);
        ChaseClock(dt);DayTrail(dt,nearest);
        AdvanceWave(dt);
        if(!hunting){LeaveForest(nearest,dt);return;}
        LeaveTracks(dt);
        nextProbe-=dt;
        if(specialDelay>0)specialDelay-=dt;
        if(ward>0)ward=Mathf.Max(0,ward-dt);
        if(stun>0){
            stun=Mathf.Max(0,stun-dt);
            if(stun==0)Recoil();
            return;
        }
        if(woods.brake<=0&&TripSnare())return;
        rest-=dt;stalk-=dt;nextFlank-=dt;nextCharge-=dt;
        if(snarl>SnapDuration-.34f)return;
        if(withdraw>0){
            withdraw=Mathf.Max(0,withdraw-dt);
            V retreat=escapeStep==V.zero?-face:escapeStep;
            WalkTo(bear+retreat*Mathf.Min((withdraw+dt)*6.4f,4.7f),6.4f,dt,true);
            if(withdraw<=0){escapeStep=V.zero;ResetPath();}
            return;
        }
        Sense(nearest,dt);
        huntingMode=spotted?HuntingMode.Pursuit:HuntingMode.Tracking;
        var victim=crew[prey];
        V diff=victim.p-bear;diff.y=0;float distance=diff.magnitude;
        float beam=InSearchlight?1.18f:0;
        beam+=FireLight();
        foreach(var p in crew)if(p!=null&&p.Lamp){
            var ray=Heart-AtEyes(p);
            if(ray.sqrMagnitude<p.BeamRange*p.BeamRange&&V.Dot(p.Aim,ray.normalized)>.84f&&Visible(AtEyes(p),Heart))beam+=p.tool==1?1.3f:.63f;
        }
        scorch=!CanBlind?0:Mathf.Clamp(scorch+(beam>0?beam:-1.6f)*dt,0,4);
        if(scorch>=4&&Expose()){Tell(-1,"Свет прожёг панцирь","flash");return;}

        if(woods.brake>0){
            huntingMode=HuntingMode.Listening;
            if(spotted)Turn(diff,dt);
            return;
        }
        if(InstinctStep(dt))return;
        if(lureTime>0&&Flat(decoy-bear)<85){
            huntingMode=HuntingMode.Listening;
            if(Flat(decoy-bear)>4)WalkTo(decoy,8,dt);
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

        if(woods.stare>0){
            if(!spotted||distance<10.5f||LockedOn)EndStare();
            else if(StareAge<LookHold){Turn(diff,dt);return;}
        }
        if(AnswerBell())return;
        if(FollowSpeaker(dt))return;
        bool hindered=beam>0&&ward<=0;
        // A feint or rush already in progress is a commitment. Do not
        // cancel the sidestep midway just because the next howl is ready.
        if(spotted&&feint<=0&&PickThreat(victim,distance,beam))return;
        if(!spotted)feint=0;
        if(CutAcross(victim,distance,dt))return;

        // A retreat and flank are real movement through the fog, audible from
        // their actual direction. The bait, siege and beam can interrupt them.
        if(spotted&&distance<5.55f&&rest<=0&&breach<=0&&CanStrike(victim)){
            Turn(diff,dt);
            if(distance>.72f&&V.Dot(diff.normalized,face)<.79f)return;
            windup=1.27f;AtWood(ForestCue.Snort,bear+V.up*2.7f);return;
        }
        if(rest>2.6f){Turn(lastSeen-bear,dt);return;}
        V destination=Recording&&!spotted?Engine:enteringCamp?V.zero:lastSeen;
        if(Siege(ref destination,dt)){
            if(breach>0)Turn(destination-bear,dt);
            else if(stun<=0&&withdraw<=0)WalkTo(destination,beam>0&&ward<=0?3.7f:7.8f,dt);
            return;
        }
        if(!spotted){
            if(Recording&&Flat(bear)>23){Turn(Engine-bear,dt);WalkTo(Engine,8.85f,dt);}
            else SearchTrail(dt);
            return;
        }
        if(WatchDoor(dt))return;
        if(nextFlank<=0&&rest<=0&&!hindered&&distance>7.5f&&distance<29){
            shoulder=-shoulder;stalk=6.9f;nextFlank=24;nextCharge=6-Fury*1.52f;
        }
        if(stalk>0&&distance>12&&!hindered){
            huntingMode=HuntingMode.Circling;
            V side=V.Cross(V.up,diff.normalized)*shoulder;
            V dir=FlatDir(side+diff.normalized*(distance>43?.35f:stalk>3?-1.35f:.06f));
            WalkTo(bear+dir*6,nextFlank>18?5f:8.7f,dt);
            return;
        }
        if(nextCharge<=0&&rest<=0&&distance>=11&&distance<=24&&!hindered&&CanStrike(victim)&&ClearRun(bear,bear+diff.normalized*6)){
            if(escapes>0||specials>0||day==3){
                // Don't fake to the side of a tree, shed, or closed gate.
                // Keep a line back to the last observed position or charge straight.
                V side=V.Cross(V.up,diff.normalized);
                for(int pass=0;pass<4;pass++){
                    int sign=(pass&1)==0?-shoulder:shoulder;
                    float length=pass<2?6.48f:3.14f;
                    V edge=Footing(bear+side*(sign*length));
                    if(!ClearRun(bear,edge)||!ClearRun(edge,lastSeen)||
                       !ClearReach(edge+V.up*HuntingEye,AtEyes(victim)))continue;
                    shoulder=sign;intercept=edge;
                    feint=length/8.65f;nextCharge=3;Tell(-1,"","growl");return;
                }
            }
            StartRush(diff.normalized,distance);return;
        }
        if(distance<=4.65f&&CanStrike(victim)){Turn(diff,dt);return;}
        float rate=distance>37?11.2f:distance>16?7.4f+day*.43f:5.7f+day*.55f;
        if(distance<13&&victim.Near(V.zero,10)&&powered)rate*=.69f;
        rate*=1+.17f*Fury;
        if(hindered)rate*=.43f;
        else if(ward>0&&distance>8&&escapes>0)rate*=1.08f;
        if(woods.stare>0){
            // Deliberate first step, then close the remaining distance.
            float first=Mathf.InverseLerp(LookHold,LookDuration,StareAge);
            rate*=Mathf.SmoothStep(.43f,1,first)+.38f*Mathf.Sin(Mathf.PI*first)*first;
        }
        WalkTo(Lead(distance),rate,dt);
    }
}
