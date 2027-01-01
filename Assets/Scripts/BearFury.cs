using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // An angry animal remembers the last noise, not a moving player's
    // coordinates. An attacking paw cannot home in on a different worker.
    public const float SweepReach=8.3f,RootWidth=1.623f;
    public const float SweepDot=.15f;
    public static float WindupOf(Instinct skill)=>skill==Instinct.Sweep?1.46f:1.9f;
    public static float RecoveryOf(Instinct skill)=>skill==Instinct.Sweep?.76f:1.12f;
    public float TellLength=>WindupOf(woods.move);
    public float WardPeriod=>12.8f+Fury*3.3f;
    public float SapPace(int i)=>woods.resin[i]>0?.54f:1;
    float RushPace=>16.4f+Fury*2.35f;
    bool LockedOn=>rushing||windup>0||brace>0||impactTime>0||feint>0||breach>0||woods.move!=Instinct.None;
    float Cooldown=>Mathf.Lerp(night?9.2f:10.4f,5.25f,Fury)+.39f*(specials%3);
    void ForestLoss(int id,V spot,Breed kind){
        var g=woods;
        g.losses=Math.Min(ushort.MaxValue,g.losses+1);g.sinceDawn++;
        int was=g.rage;
        g.rage=Math.Min(100,g.rage+(kind==Breed.Raven?17:kind==Breed.Boar?37:30));
        woodsDirty=true;
        if(kills>0)return;
        g.blood=spot;g.grudge=23;g.remembered=id;
        BearNoise(id,19,spot);
        if(hunting){
            specialDelay=Math.Min(specialDelay,2.1f);
            nextCharge=Math.Min(nextCharge,3.8f);
        }else if(!night&&time<Dusk-65&&visits<3){
            // Picking a fight can end the opening grace, but the normal
            // eight-second warning and safe spawn distance are never skipped.
            scent=100;nextVisit=Mathf.Min(time+7,nextVisit);
        }
        if(g.heard<=0||was<85&&g.rage>=85){
            V answer=hunting?bear:spot+FlatDir(spot-crew[id].p)*24;
            AtWood(g.rage>=85?ForestCue.Rage:ForestCue.Wrath,answer+V.up*2);
            g.heard=8;
        }
        News("Ярость Хозяина   "+g.rage+" / 100    /    "+(g.rage>=85?"Панцирь крепче":"Он взял след"),"");
    }
    void QuietDawn(){
        var g=woods;
        if(g.sinceDawn==0){
            g.quietDays++;
            if(g.rage>0){g.rage=Math.Max(0,g.rage-12);woodsDirty=true;}
        }
        g.sinceDawn=0;g.grudge=0;g.remembered=-1;
    }
    void WipeFocus(int slot){
        ReturnTrap(slot);FieldTape.Remove(slot);
        var g=woods;
        if(g.remembered==slot){g.remembered=-1;g.grudge=0;}
        if(g.previous==slot){g.previous=-1;g.merciful=0;}
        g.resin[slot]=g.attention[slot]=0;
        if(prey==slot){g.focus=0;EndStare();}
        woodsDirty=true;
    }
    void ChaseClock(float dt){
        var g=woods;
        g.grudge=Mathf.Max(0,g.grudge-dt);g.heard=Mathf.Max(0,g.heard-dt);
        g.merciful=Mathf.Max(0,g.merciful-dt);g.call=Mathf.Max(0,g.call-dt);
        if(g.grudge<=0)g.remembered=-1;
        if(g.merciful<=0)g.previous=-1;
        if(!hunting){g.focus=0;g.brake=0;g.baited=0;}
        if(!hunting||stun>0||LockedOn||withdraw>0||lureTime>0||g.brake>0)EndStare();
        else if(g.stare>0){
            g.stare=Mathf.Max(0,g.stare-dt);if(g.stare==0)woodsDirty=true;
        }
        if(g.brake>0)g.brake=Mathf.Max(0,g.brake-dt);
        if(g.baited>0)g.baited=Mathf.Max(0,g.baited-dt);
        for(int i=0;i<Limit;i++){
            g.resin[i]=Mathf.Max(0,g.resin[i]-dt);
            bool chasing=spotted&&hunting&&stun<=0&&i==prey;
            g.attention[i]=Mathf.Clamp(g.attention[i]+(chasing?1:-.79f)*dt,0,20);
        }
        if(hunting&&spotted&&stun<=0&&lureTime<=0)g.focus=Mathf.Min(900,g.focus+dt);
        else g.focus=Mathf.Max(0,g.focus-dt*1.6f);
    }
    float Challenger(int slot,Crew p,float d){
        var g=woods;
        // Someone who actually has line of sight can peel the bear off a
        // carrier by aiming a torch or shooting. A wall cancels this bid.
        float bid=0;
        if(p.Lamp&&d<p.BeamRange&&V.Dot(p.Aim,(Heart-AtEyes(p)).normalized)>.89f)bid+=p.tool==1?10:4;
        if(HeldBale(slot)!=null)bid+=7;
        if(g.remembered==slot&&g.grudge>0)bid+=8;
        if(g.previous==slot&&g.merciful>0&&d>3.1f)bid-=18;
        if(decisionTime>0||LockedOn)return bid;
        // At long range the most immediate threat wins. At similar ranges
        // boredom and each worker's recent share of the hunt matter too.
        if(slot==prey&&spotted){
            float pressure=Mathf.Max(0,g.focus-(6.1f-1.6f*Fury));
            bid-=Mathf.Min(37,pressure*9.5f);
        }
        if(d<34)bid-=Mathf.Min(16,g.attention[slot]*1.18f);
        return bid;
    }
    void SwitchPrey(int previous,int next){
        if(previous==next)return;
        var g=woods;
        if(spotted&&g.focus>1.3f){
            g.previous=previous;g.merciful=3.45f;
            if(g.call<=0){AtWood(ForestCue.Scent,bear+V.up*2.12f);g.call=6;}
        }
        g.focus=0;decisionTime=2.58f;
        g.attention[next]=Mathf.Min(5.1f,g.attention[next]);
        if(g.merciful>0&&g.previous==next)g.merciful=0;
    }
    void CancelInstinct(){
        if(woods.move==Instinct.None)return;
        woods.move=Instinct.None;woods.tell=woods.after=0;woodsDirty=true;
    }
    // Telegraph and hits share this ground projection. A wall, a closed
    // gate or a separate storey protects the worker.
    public bool InSwipe(Crew p){
        if(woods.move==Instinct.None||p==null||p.Dead)return false;
        V a=woods.north,b=woods.target,unit=FlatDir(b-a),to=p.p-a;
        float z=V.Dot(to,unit);
        if(woods.move==Instinct.Sweep){
            if(Flat(to)>SweepReach||V.Dot(FlatDir(to),unit)<SweepDot||Mathf.Abs(to.y)>3.1f)return false;
        }else{
            if(z<.64f||z>Flat(b-a)+.65f||Mathf.Abs(V.Dot(V.Cross(V.up,unit),to))>RootWidth||
               Mathf.Abs(p.p.y-District.Height(p.p.x,p.p.z))>2.42f)return false;
        }
        return StrikeReaches(p.p);
    }
    public bool StrikeReaches(V foot)=>!AcrossClosedGate(woods.north,foot)&&ClearReach(woods.north+V.up*1.41f,foot+V.up*.895f);
    bool StartInstinct(Crew p,float distance,float beam){
        if(!ForestEnabled||woods.brake>0||!CanStrike(p)||!spotted)return false;
        // Keep the first classic stomp / howl. The second pass reads how
        // the crew dodges. At high rage a ranged punish can open the hunt.
        if(specials==0&&distance<=21&&Rage<55)return false;
        var g=woods;
        bool sweep=distance<=7.62f&&(specials==0||specials%3!=0||distance<2.6f);
        bool roots=distance>=8.22f&&distance<31.4f&&(distance>21||specials==0&&Rage>=55||specials%2==1||lastWasHowl&&distance>13);
        if(!sweep&&!roots||roots&&beam>1.18f&&CanBlind&&Rage<55)return false;
        V goal=p.p+V.ClampMagnitude(velocity*(sweep?.18f:.52f),sweep?.87f:2.55f);
        V direction=FlatDir(goal-bear);
        if(direction.sqrMagnitude<.5f)direction=face;
        g.north=District.Ground(bear);
        float extent=sweep?SweepReach:Mathf.Min(32,Flat(goal-bear)+3);
        if(roots){
            V last=g.north;
            for(float z=.75f;z<=extent;z+=.75f){
                V next=District.Ground(g.north+direction*z);
                if(Mathf.Abs(last.y-next.y)>.94f||AcrossClosedGate(last,next)||
                    !ClearReach(last+V.up*.74f,next+V.up*.74f)){
                    extent=z-.75f;break;
                }
                last=next;
            }
            if(extent<distance-1.4f)return false;
        }
        face=direction;
        g.target=District.Ground(g.north+face*extent);
        g.move=sweep?Instinct.Sweep:Instinct.Roots;
        g.tell=TellLength;g.after=0;woodsDirty=true;
        specials++;specialDelay=Cooldown;
        stalk=0;nextCharge=g.tell+2.6f;ResetPath();
        AtWood(sweep?ForestCue.Snort:ForestCue.Bough,bear+V.up*2.7f);
        return true;
    }
    bool InstinctStep(float dt){
        var g=woods;
        if(g.move==Instinct.None)return false;
        if(g.tell>0){
            g.tell=Mathf.Max(0,g.tell-dt);
            if(g.tell>0)return true;
            bool sweep=g.move==Instinct.Sweep;
            g.after=RecoveryOf(g.move);rest=g.after+1.13f;woodsDirty=true;
            AtWood(sweep?ForestCue.Impact:ForestCue.Planks,sweep?bear+face*2:V.Lerp(g.north,g.target,.61f));
            for(int i=0;i<Limit;i++){
                var p=crew[i];if(!InSwipe(p)||!sweep&&!GroundedDuringWave(i))continue;
                Hurt(p,sweep?23+WrathLevel*3:11+WrathLevel*2);
                p.panic=sweep?.54f:.36f;
                if(!p.Dead){
                    if(sweep)Stagger(i,p.p-bear,.94f);
                    else g.resin[i]=2.31f+Fury*.91f;
                }
                Tell(i,p.Dead?"Нужна помощь":sweep?"Взмах лапы":"Смола на ногах   /   X   Сбросить вспышкой","hurt");
            }
        }else if((g.after=Mathf.Max(0,g.after-dt))==0)CancelInstinct();
        return true;
    }
}
