using UnityEngine;
using System.IO;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Between hunts the same animal keeps its wounds. Only the host chooses a
    // trail, a point of entry and the outcome of an attack.
    public const float TrailWarning=8,StampWindup=1.62f,HowlWindup=2.25f,WaveEnd=15.5f,WaveSpeed=11.2f;
    public enum Threat:byte { None, Stamp, Howl }
    public Threat threat;
    public float warning,dayVisit,brace,impactTime,waveRadius;
    public V waveOrigin;
    public float ChargeReady=>crouch;
    public float AttackDuration=>threat==Threat.Howl?HowlWindup:StampWindup;
    public bool Warning=>warning>0&&state==Result.Live&&!night;
    public bool TrailHunt=>dayVisit>0&&!night&&state==Result.Live;
    public bool ChargingUp=>brace>0&&threat!=Threat.None;
    public float WoundLimit=>(200+70*(peak-1))*(1-.38f*Fury);
    public bool WeakSpot=>hunting&&stun>0&&wound<WoundLimit-.001f;
    public bool CanBlind=>hunting&&stun<=0&&(ward<=0||threat==Threat.Howl&&brace>0);
    readonly float[] ruckus=new float[Limit];
    float scent,nextVisit,specialDelay,decisionTime,feint,trailLost;
    int visits,preparedDay,escapes,specials,waveTouched;
    bool lastWasHowl;
    V lastSeen,intercept;
    string TraceCause=>freight.Holds(prey)?"Гремит груз":crew[prey]?.tar>0?"Запах смолы":ruckus[prey]>4?"Шум в лесу":"Следы бригады";

    void BearNoise(int id,float strength,V? source=null)
    {
        if(id<0||id>=Limit||crew[id]==null||state!=Result.Live||gathering)return;
        LeavePrint(id,source??crew[id].p,14+strength*4.8f,3.8f);
        if(strength>=11&&hunting&&Flat(crew[id].p-bear)<60)lureTime=0;
        ruckus[id]=Mathf.Min(28,ruckus[id]+strength);
        if(!night&&dayVisit<=0&&time>=28&&warning<=0)
            scent=Mathf.Min(100,scent+strength*.71f);
    }

    // Don't spawn in sealed rooms, deep pools or within a companion's torch radius.
    V FindEntry(Crew target,bool scout){
        float heading=target.yaw+(day-1)*127+(scout?visits%2==1?-67:83:0);
        V entry=default;
        float best=float.MinValue;
        for(int i=0;i<32;i++){
            float yaw=heading+137.508f*i;
            V trial=target.p+Quaternion.Euler(0,yaw,0)*V.forward*((scout?41:46)+i%4*3.1f);
            if(Mathf.Max(Mathf.Abs(trial.x),Mathf.Abs(trial.z))>District.Limit-2)continue;
            trial=District.Ground(trial);
            float score=-i*.06f-2*Mathf.Abs(target.p.y-trial.y)-20*District.Depth(trial);
            if(!BearSpace(trial)||Flat(trial)<22)score-=150;
            foreach(var p in crew){
                if(p==null||p.Dead)continue;
                if(p.Near(trial,27))score-=160;
                if(scout&&V.Dot(FlatDir(p.Aim),FlatDir(trial-p.p))>.65f)score-=25;
            }
            if(score>best){best=score;entry=trial;}
            if(score>=-.04f)break;
        }
        return entry;
    }
    void DayTrail(float dt,int nearest){
        for(int i=0;i<Limit;i++)ruckus[i]=crew[i]==null?0:Mathf.Max(0,ruckus[i]-dt);
        if(night||kills>0||state!=Result.Live){
            warning=dayVisit=0;return;
        }
        if(dayVisit>0){
            dayVisit=Mathf.Max(0,dayVisit-dt);
            if(dayVisit<=0||time>=Dusk-28){
                dayVisit=0;nextVisit=time+78;
                News("Хозяин отступает   /   След потерян","growl");
            }
            return;
        }
        if(warning>0){
            warning=Mathf.Max(0,warning-dt);
            if(time>Dusk-54){warning=0;return;}
            if(warning<=0){
                if(crew[prey]==null||crew[prey].Dead)prey=nearest;
                visits++;scent=0;
                BeginHunt(true);
            }
            return;
        }
        if(visits>=3||time<nextVisit||time>Dusk-63||departure>0)return;
        // A solo worker can spend the first minute finding their feet. Multiple
        // players don't add their individual noise to the passive rate.
        float pressure=0;int selected=nearest;
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null||p.Dead)continue;
            float risk=(Flat(p.p)>30?.52f:.11f)+(p.sprint&&p.speed>.6f?.21f:0)
                +Mathf.Min(p.tar,3)*.95f+(freight.Holds(i)?2.4f:0)
                +Mathf.Min(.58f,p.haul*.0013f)+ruckus[i]*.05f;
            if(risk>pressure){pressure=risk;selected=i;}
        }
        scent=Mathf.Min(100,scent+dt*pressure*(1+Mathf.Min(cycle-1,6)*.14f));
        if(woods.remembered>=0&&woods.grudge>0&&crew[woods.remembered]!=null&&!crew[woods.remembered].Dead)
                selected=woods.remembered;
        else if(time<(day==1?66:48)||scent<100&&(visits!=0||time<232-day*9))return;
        prey=selected;warning=TrailWarning;
        News("Хруст веток   /   "+TraceCause+"   /   Он идёт","growl");
    }

    void ClearSpecial(){
        threat=Threat.None;brace=impactTime=feint=0;CancelInstinct();
    }
    void NightReset(){
        lampTrip=0;visits=0;nextVisit=scent=warning=dayVisit=waveRadius=0;
        System.Array.Clear(ruckus,0,Limit);ClearSpecial();
    }
    // Each wave front can cross a worker once. The hit test follows the floor,
    // including the upper face of wooden piers, instead of raw terrain height.
    bool GroundedDuringWave(int i){
        var p=crew[i];if(bodies[i].isGrounded)return true;
        return Physics.Raycast(p.p+V.up*.14f,V.down,.41f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }
    // The local warning and the authoritative hit use the same line across
    // the floor. A wave should not prompt a jump behind a concrete wall.
    public bool WaveReaches(Crew p,V from)=>Mathf.Abs(p.p.y-from.y)<=3.6f&&
        !AcrossClosedGate(p.p,from)&&ClearReach(p.p+V.up*.86f,from+V.up*.91f);
    public bool HeartInView(Crew p)=>hunting&&Visible(AtEyes(p),Heart);
    public bool FlashOnTarget(Crew p){
        V ray=Heart-AtEyes(p);
        return ray.sqrMagnitude<25*25&&V.Dot(ray.normalized,p.Aim)>.59f&&HeartInView(p);
    }
    void AdvanceWave(float dt){
        if(waveRadius<=0)return;
        if(!hunting){waveRadius=0;return;}
        waveRadius+=WaveSpeed*dt;
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null||p.Dead||(waveTouched&(1<<i))!=0)continue;
            float radius=Flat(p.p-waveOrigin);
            if(radius>Mathf.Min(waveRadius,WaveEnd))continue;
            waveTouched|=1<<i;
            if(!WaveReaches(p,waveOrigin)||!GroundedDuringWave(i))continue;
            Hurt(p,17+day*2);p.panic=.52f;
            Stagger(i,p.p-waveOrigin,.92f);
            Tell(i,p.Dead?"Нужна помощь":"Ударная волна","hurt");
        }
        if(waveRadius>=WaveEnd)waveRadius=0;
    }
    void Howl(){
        if(Recording&&HeardAtPost&&powered&&!broken&&HearingGuard()&&!FieldTape.roar){
            FieldTape.roar=true;woodsDirty=true;AtWood(ForestCue.Needle,Recorder);
            News("Рёв на плёнке   /   Удерживайте Хозяина у поста","click");
        }
        // Roaring straight into an active beam trips the shared photocell.
        // Manual perimeter discharge and player-held flares remain available.
        if(InSearchlight){
            lampTrip=7;
            News("Рёв погасил прожектор и дугу на 7 с","poweroff");
        }
        for(int i=0;i<Limit;i++){
            var p=crew[i];
            if(p==null||p.Dead||!p.Near(bear,24)||AcrossClosedGate(p.p,bear)||!Visible(AtEyes(p),Heart))continue;
            p.charge=Mathf.Max(0,p.charge-14);p.panic=.39f;outageTime[i]=3.4f;
            p.beam=false;
            if(p.tool==1)p.tool=0;
            Tell(i,"Рёв заглушил свет   /   3 с","poweroff");
        }
    }
    bool Special(float dt){
        if(brace>0){
            brace=Mathf.Max(0,brace-dt);
            if(brace<=0){
                impactTime=.86f;
                if(threat==Threat.Stamp){
                    waveOrigin=District.Ground(bear+face*2.72f);
                    if(AcrossClosedGate(waveOrigin,bear)||!ClearReach(bear+V.up*.91f,waveOrigin+V.up*.91f))waveOrigin=bear;
                    waveRadius=.02f;waveTouched=0;AtWood(ForestCue.Impact,waveOrigin);
                }else{AtWood(ForestCue.Rage,bear+V.up*3);Howl();}
                rest=2.3f;
            }
            return true;
        }
        if(impactTime<=0)return false;
        impactTime=Mathf.Max(0,impactTime-dt);
        if(impactTime<=0)ClearSpecial();
        return true;
    }
    bool PickThreat(Crew p,float distance,float beam){
        if(specialDelay>0||rest>0||assault>=0||distance>32||!CanStrike(p))return false;
        if(StartInstinct(p,distance,beam))return true;
        if(distance>21||distance<2.6f)return false;
        bool howl=!lastWasHowl&&(distance>13||beam>0||ward>2.9f||specials==0&&day==2);
        if(!howl&&distance>13)return false;
        lastWasHowl=howl;specials++;face=FlatDir(p.p-bear);
        threat=howl?Threat.Howl:Threat.Stamp;
        brace=AttackDuration;
        specialDelay=Cooldown;
        nextCharge=brace+3.45f;
        stalk=0;ResetPath();
        Tell(-1,"",howl?"growl":"stride");
        return true;
    }

    // He turns off the first line and cuts across the prey's direction.
    // Once he drops onto all fours, direction is locked, even if the player sidesteps.
    bool CutAcross(Crew p,float distance,float dt){
        if(feint<=0)return false;
        feint=Mathf.Max(0,feint-dt);
        if(distance<7||distance>30){feint=0;return false;}
        if(feint>0){
            WalkTo(intercept,8.65f,dt,true);
            Turn(p.p-bear,dt);return true;
        }
        ResetPath();
        // Predict from the last observed stride. A key press behind cover
        // cannot redirect the attack. The final crouch still locks the line.
        V drop=lastSeen+V.ClampMagnitude(velocity*.86f,5.25f);
        if(CanStrike(p)&&ClearRun(bear,bear+FlatDir(drop-bear)*3.1f)){
            StartRush(FlatDir(drop-bear),Flat(drop-bear));return true;
        }
        return false;
    }
    void StartRush(V dir,float distance){
        EndStare();rushing=true;crouch=.93f;runLeft=(distance+4)/RushPace;
        nextCharge=10.63f-3*Fury;ResetPath();face=dir;AtWood(ForestCue.Rush,bear+V.up*2);
    }
    void WriteThreat(BinaryWriter w){
        w.Write(lampTrip);w.Write(warning);w.Write(dayVisit);w.Write((byte)threat);w.Write(brace);w.Write(impactTime);
        w.Write(waveRadius);if(waveRadius>0)Write(w,waveOrigin);
        w.Write(crouch);w.Write((byte)huntingMode);w.Write(spotted);w.Write(snarl);if(snarl>0)w.Write(snarlReach);
    }
    void ReadThreat(BinaryReader r){
        lampTrip=r.ReadSingle();warning=r.ReadSingle();dayVisit=r.ReadSingle();threat=(Threat)r.ReadByte();brace=r.ReadSingle();
        impactTime=r.ReadSingle();waveRadius=r.ReadSingle();waveOrigin=waveRadius>0?Read(r):V.zero;
        crouch=r.ReadSingle();huntingMode=(HuntingMode)r.ReadByte();spotted=r.ReadBoolean();
        snarl=r.ReadSingle();snarlReach=snarl>0?r.ReadSingle():0;
        if(!(lampTrip>=0&&lampTrip<=7&&warning>=0&&warning<=TrailWarning&&dayVisit>=0&&dayVisit<=60&&threat<=Threat.Howl&&
            brace>=0&&brace<=AttackDuration&&impactTime>=0&&impactTime<=.86f&&waveRadius>=0&&
            waveRadius<=WaveEnd&&waveOrigin.sqrMagnitude<3500000&&crouch>=0&&crouch<=1&&huntingMode<=HuntingMode.Siege&&
            snarl>=0&&snarl<=SnapDuration&&snarlReach>=0&&snarlReach<=7.7f))
            throw new InvalidDataException("Состояние охоты вне диапазона");
    }
}
