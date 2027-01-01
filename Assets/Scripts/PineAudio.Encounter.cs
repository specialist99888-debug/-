using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class PineAudio
{
    // One trace per replicated creature. Movement and attack transitions are
    // authoritative, mix and distance falloff are local to the listener.
    struct Ears {
        public V point;
        public float travelled,stayQuiet;
        public bool entered,windup;
    }
    readonly Ears[] ears=new Ears[N];
    float relief,quietBed,trailDelay;
    bool lastRush,lastBite,heldBreath;
    float scrapeDelay,pawDelay;

    void ResetCreatures(){
        Array.Clear(ears,0,N);
        relief=quietBed=trailDelay=0;
        lastRush=lastBite=heldBreath=false;
        scrapeDelay=pawDelay=0;
    }

    void InCover(string id,V at,float gain){
        if(listener==null)return;
        if(!Contract.DirectSound(listener,at))gain*=.38f;
        At(id,at,gain);
    }

    // A close attack has a short mix priority window. A second monster
    // still gets a directional warning but cannot stack a second stinger.
    void Strike(string clip,V at,float radius){
        if(listener==null||listener.Dead||!listener.Near(at,25))return;
        float range=Contract.Flat(at-listener.p);
        bool inSight=Contract.DirectSound(listener,at);
        bool sharp=Startles&&inSight&&range<radius&&relief<=0;
        float gain=sharp?1:Startles?.56f:.38f;
        At(clip,at,inSight?gain:gain*.42f);
        urgency=Mathf.Max(urgency,sharp?2.36f:.98f);
        if(!sharp)return;
        quietBed=1.31f;relief=Vary(12,18);
    }

    void WindUp(int index,in Contract.CreatureCue cue){
        ref var ear=ref ears[index];
        // An early personal warning may precede the attack snapshot by several
        // network frames. The snapshot also works when the short event was lost.
        if(ear.windup)return;
        ear.windup=ear.entered=true;
        ear.point=cue.point;ear.stayQuiet=2.12f;ear.travelled=0;
        Strike(cue.strike,cue.point,9.1f);
    }

    bool ThreatEvent(string id){
        if(id is "gasp" or "charge" or "surge" or "wings" or "decoy"){
            if(world==null||listener==null)return true;
            int best=-1;float range=24;
            for(int i=0;i<N;i++){
                if(!world.SoundOf(i,out var current)||current.strike!=id)continue;
                float r=Contract.Flat(current.point-listener.p);
                if(r<range){best=i;range=r;}
            }
            if(best>=0&&world.SoundOf(best,out var cue))WindUp(best,cue);
            return true;
        }
        if(id is not ("notice" or "maul" or "growl" or "stride" or "roar"))return false;
        if(world==null||listener==null)return true;
        // A warning on a trail, before the bear has emerged, is local foley.
        if(!world.BearVisible){
            if(id=="growl"&&trailDelay<=0){
                InCover("twig",listener.p-Vector3.ProjectOnPlane(listener.Aim,V.up).normalized*4.5f+V.up,.67f);
                trailDelay=11;
            }
            return true;
        }
        if(world.bearFall>0)return true;
        if(id=="stride"){InCover("stride",world.bear+V.up*.53f,.95f);return true;}
        if(id=="maul"){
            if(!lastBite&&Startles&&relief<=0)Strike("rush",world.Heart,10);
            else if(listener.Near(world.bear,12))Emit("hurt",null,.58f);
            lastBite=true;roarDelay=1.62f;
            return true;
        }
        if(roarDelay>0)return true;
        float distance=Contract.Flat(world.bear-listener.p);
        if(distance>75)return true;
        if(id=="notice"){
            if(distance<24){
                quietBed=.77f;
                InCover("huff",world.Heart,Startles?1f:.72f);
            }else InCover("twig",world.bear+V.up,1f);
            roarDelay=2.46f;
        }else if(world.rushing||world.windup>0){
            if(distance<=25&&!lastRush)Strike("rush",world.Heart,10);
            lastRush=true;
            roarDelay=2.12f;
        }else{
            InCover("grudge",world.Heart,id=="roar"?.94f:.71f);
            roarDelay=Vary(3.82f,5.4f);
        }
        growl=Vary(11,19);
        return true;
    }

    float Creatures(float dt){
        float nearest=100;
        for(int i=0;i<N;i++){
            ref var ear=ref ears[i];
            if(!world.SoundOf(i,out var cue)){ear=default;continue;}
            float d=Contract.Flat(cue.point-listener.p);
            nearest=Mathf.Min(nearest,d);
            if(d>36){ear=default;continue;}
            ear.stayQuiet-=dt;
            if(cue.attacking){WindUp(i,cue);continue;}
            if(ear.windup&&ear.stayQuiet<=0)ear.windup=false;
            if(!ear.entered||(ear.point-cue.point).sqrMagnitude>100){
                ear.entered=true;ear.point=cue.point;ear.travelled=0;
                ear.stayQuiet=Vary(3.6f,6.1f);
                if(urgency<=0&&!(cue.arrival=="lure"&&Echoing))
                    InCover(cue.arrival,cue.point,cue.arrival=="splash"?.62f:.89f);
                continue;
            }
            if(cue.moving)ear.travelled+=Contract.Flat(ear.point-cue.point);
            ear.point=cue.point;
            // A watcher that is genuinely standing still cannot give its
            // position away on an endless loop. Only motion disturbs the brush.
            if(!cue.moving||ear.travelled<6||ear.stayQuiet>0||urgency>0||d>21||trailDelay>0)continue;
            InCover(cue.step,cue.point,.725f);
            ear.stayQuiet=Vary(5.3f,9.4f);ear.travelled=0;trailDelay=1.4f;
        }
        return nearest;
    }

    // The local rig knows when each paw actually plants, including
    // interpolation, turns and the pause at first sight. Never tick a
    // second unsynchronised walking loop from the network position.
    void PawSounds(BearArt actor,float distance,float dt){
        if(actor==null)return;
        float age=world.StareAge;
        bool inhale=world.woods.stare>0&&world.spotted&&world.stun<=0&&world.hunting;
        if(inhale&&!heldBreath&&distance<53&&age<world.LookHold){
            InCover("pineDraw",actor.Nose,Startles?1f:.74f);
            growl=Mathf.Max(4.2f,growl);quietBed=Mathf.Max(quietBed,1.21f);roarDelay=1.6f;
        }
        heldBreath=inhale;
        scrapeDelay-=dt;pawDelay-=dt;
        if(!stalking||world.bearPace<=0||world.stun>0||distance>62||actor.Touches==0)return;
        if((actor.Touches&3)!=0&&pawDelay<=0){
            int i=(actor.Touches&1)!=0?0:1;
            var at=actor.ForeSole(i)+V.up*.24f;
            InCover("pinePaw",at,(world.rushing?1:.86f)*(.86f+.14f*world.bearPace));
            pawDelay=.104f;
        }else if((actor.Touches&12)!=0&&scrapeDelay<=0&&distance<27){
            int i=(actor.Touches&4)!=0?0:1;
            InCover("pineScrape",actor.HindSole(i)+V.up*.23f,world.rushing?.84f:.67f);
            scrapeDelay=world.rushing?.32f:.22f;
        }
    }

    float Predators(float dt,BearArt actor=null){
        relief=Mathf.Max(0,relief-dt);quietBed=Mathf.Max(0,quietBed-dt);trailDelay-=dt;
        float nearest=Creatures(dt);
        if(!world.BearVisible||world.bearFall>0){
            stalking=lastBite=lastRush=heldBreath=false;
            return nearest;
        }
        float distance=Contract.Flat(world.bear-listener.p);
        bool attack=world.rushing||world.windup>0;
        if(attack&&!lastRush&&distance<22||world.snarl>0&&!lastBite&&distance<9.5f){
            if(Startles&&relief<=0||roarDelay<=0)Strike("rush",world.Heart,12);
            roarDelay=2.41f;
        }
        lastRush=attack&&distance<22;lastBite=world.snarl>0;
        if(!stalking)growl=Vary(9,16);
        PawSounds(actor,distance,dt);
        sniffDelay-=dt;growl-=dt;
        bool listening=world.huntingMode==Contract.HuntingMode.Listening&&world.hunting;
        if(world.stun<=0&&world.departure<=0&&roarDelay<=0&&!attack){
            if(listening&&sniffDelay<=0&&distance<26){
                InCover("huff",world.Heart,.74f);sniffDelay=Vary(8,14);roarDelay=2.25f;
            }else if(!listening&&growl<=0&&distance<44&&world.bearPace>.06f){
                InCover("grudge",world.Heart,.64f);growl=Vary(12,19);roarDelay=4.2f;
            }
        }
        stalking=true;
        return Mathf.Min(nearest,distance);
    }
}
