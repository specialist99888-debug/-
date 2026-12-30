using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class PineAudio
{
    // A listener's volume slider never changes the loudspeaker's in-world
    // radius. Only the player operating the mechanical switch can change it.
    public float Music=.78f;
    public bool InMenu,PausedFM,Talking;
    public float Shelter;

    // Noise from the IF amplifier, the contact wiper and the latch. This is
    // deliberately independent of the forest and combat random sequences.
    // No DSP callbacks, allocations during playback, or network audio data.
    static float[] Mechanical(int kind){
        const int sr=24000;
        var rng=new System.Random(17007+kind);
        var x=new float[kind switch {0=>sr*4,1=>3100,2=>1690,_=>5400}];
        float f=0,h=0,ring=0,old=0,burst=0,recover=0;
        for(int i=0;i<x.Length;i++){
            float s=i/(float)sr;
            float a=(float)rng.NextDouble()*2-1;
            f+=.61f*(a-f);h+=.059f*(f-h);
            if(rng.NextDouble()<.00049){burst=.73f;recover=1;}
            burst*=.991f;recover*=.9994f;
            float grit=f-h,value;
            if(kind==0){
                float intermittent=1-.28f*recover+.076f*Mathf.Sin(9.42f*s)+.042f*Mathf.Sin(52*s);
                value=grit*(.31f*intermittent+burst);
            }else{
                float strike=kind==1?.023f:kind==2?.013f:.037f;
                float r=s-strike;
                float impact=Mathf.Exp(-s*(kind==3?61:225))+
                    (r<0?0:Mathf.Exp(-r*(kind==3?66:170))*.59f);
                float hz=kind==3?139:kind==1?465:1184;
                // Resonant case struck twice, with a damped plastic stop.
                float damp=kind==3?.9985f:.9943f;
                float next=2*damp*Mathf.Cos(2*Mathf.PI*hz/sr)*ring-damp*damp*old+grit*impact;
                old=ring;ring=next;
                value=grit*impact*(kind==3?.43f:.82f)+next*(kind==3?.011f:.034f);
            }
            x[i]=Mathf.Clamp(value,-.93f,.93f)*Mathf.Min(1,Mathf.Min((i+1)/7f,(x.Length-i)/53f));
        }
        return x;
    }
    readonly AudioClip[] noises=new AudioClip[4];
    readonly AudioSource[] decks=new AudioSource[2];
    readonly AudioLowPassFilter[] tone=new AudioLowPassFilter[2];
    readonly AudioHighPassFilter[] smallSpeaker=new AudioHighPassFilter[2];
    readonly float[] deckAge=new float[2];
    AudioSource squelch,knobs,trees,opening;
    AudioLowPassFilter fuzz;
    int which,level,dial,owner,lastCry;
    bool power,obstructed;
    float wallTime,wall,tuning,duck,fadeOut,dropout;
    SeverFM receiver;
    SeverFM.Position oldPlace;
    string lastSong;
    ResourceRequest loading;

    void BuildReceiver(){
        AudioSource Bed(string name){
            var b=Source(name);
            b.loop=true;b.volume=0;
            return b;
        }
        opening=Bed("Softly, the forest waits");trees=Bed("Верхушки");
        for(int i=0;i<2;i++){
            var deck=decks[i]=Source("Север 17   /   "+(i+1));
            deck.volume=0;deck.priority=102;
            smallSpeaker[i]=deck.gameObject.AddComponent<AudioHighPassFilter>();
            tone[i]=deck.gameObject.AddComponent<AudioLowPassFilter>();
            tone[i].lowpassResonanceQ=1.08f;
        }
        knobs=Source("Контакты");
        squelch=Bed("Помехи");squelch.priority=139;
        fuzz=squelch.gameObject.AddComponent<AudioLowPassFilter>();
    }
    AudioClip Mechanism(int index){
        if(!noises[index]){
            float[] data=Mechanical(index);
            var clip=AudioClip.Create("Север 17   /   Механика "+index,data.Length,1,24000,false);
            clip.SetData(data,0);noises[index]=clip;
        }
        return noises[index];
    }
    void ReleaseReceiver(){
        foreach(var c in noises)if(c){
            if(Application.isPlaying)UnityEngine.Object.Destroy(c);
            else UnityEngine.Object.DestroyImmediate(c);
        }
    }

    // Only the two adjacent programmes can be live during a station change.
    // Seek once the streaming clip is loaded. Polling .time on a compressed
    // stream can return rounded packets, so use the sample cursor instead.
    void SelectTrack(SeverFM.Track track,float seconds,float dt){
        if(lastSong!=track.id){
            which=1-which;
            decks[which].Stop();decks[which].clip=null;decks[which].volume=0;
            lastSong=track.id;
            loading=Resources.LoadAsync<AudioClip>("SeverFM/"+track.id);
            deckAge[which]=0;
        }
        var a=decks[which];
        if(loading!=null&&loading.isDone){
            a.clip=loading.asset as AudioClip;
            loading=null;
            // Streaming sources may unload automatically when stopped.
        }
        var c=a.clip;
        if(c&&c.loadState==AudioDataLoadState.Unloaded)c.LoadAudioData();
        if(!c||c.loadState!=AudioDataLoadState.Loaded||seconds>c.length-.028f)return;
        deckAge[which]+=dt;
        float delta=seconds-a.timeSamples/(float)c.frequency;
        if(!a.isPlaying||deckAge[which]>.78f&&Mathf.Abs(delta)>.49f){
            int sample=Mathf.Clamp((int)(seconds*c.frequency),0,c.samples-1);
            a.timeSamples=sample;
            if(!a.isPlaying){a.volume=0;a.Play();}
            deckAge[which]=0;
        }
        // Oscillator drift is intentionally small at a locked frequency.
        a.pitch=1f+Mathf.Clamp(delta*.055f,-.009f,.009f)+
            .00175f*Mathf.Sin(seconds*3.91f)+dropout*.006f*Mathf.Sin(seconds*21f);
    }

    static void PositionSpeaker(AudioSource a,V point,bool own,float range){
        a.spatialBlend=own?.17f:1;
        a.maxDistance=range;a.minDistance=1.65f;
        a.transform.position=point;
    }
    static void Layer(AudioSource a,string file,float volume,float dt,float rate){
        if(!a.clip&&volume>.0001f)a.clip=Resources.Load<AudioClip>("SeverFM/"+file);
        if(!a.clip)return;
        a.volume=Mathf.MoveTowards(a.volume,volume,dt*rate);
        if(a.volume<.0005f){
            if(a.isPlaying)a.Pause();
        }else if(!a.isPlaying){
            a.UnPause();
            if(!a.isPlaying)a.Play();
        }
    }
    void Airwaves(float dt,float bed,float night){
        if(Silent)return;
        duck=Mathf.MoveTowards(duck,Talking||intercom.isPlaying||Echoing?.33f:1,dt*(Talking||intercom.isPlaying?7:1.75f));
        Layer(opening,"softly",InMenu?.42f*Music*duck:0,dt,InMenu?.36f:1.37f);
        var fm=world==null||world.Airborne?null:world.fm;
        float forest=0;
        if(fm!=null){
            float outside=Mathf.InverseLerp(6,23,Contract.Flat(listener.p));
            forest=.132f*outside*bed*(1-.62f*wetness)*(1-.75f*Shelter)*(.74f+.26f*night);
            if(receiver!=fm)lastCry=-1;
            if(world.day!=lastCry&&world.time>=Contract.Dusk-52&&world.time<Contract.Dusk-28&&
               !world.hunting&&!PausedFM&&pressure<.28f){
                lastCry=world.day;
                V direction=Quaternion.Euler(0,world.day*137+86,0)*V.forward;
                At("farBear",listener.p+direction*39+V.up*6,.89f);
            }
        }
        Layer(trees,"canopy",forest,dt,.123f);
        bool changed=receiver!=fm;
        if(changed){
            receiver=fm;obstructed=false;wall=wallTime=tuning=0;
            foreach(var deck in decks){deck.Stop();deck.volume=0;deck.clip=null;}
            lastSong=null;loading=null;squelch.Stop();squelch.volume=0;
            if(fm==null)return;
        }
        if(fm==null)return;
        bool own=fm.owner>=0&&world.crew[fm.owner]==listener;
        V point=fm.point;
        if(fm.owner>=0&&world.crew[fm.owner] is Contract.Crew holder)
            point=holder.p+V.up*1.1f+Quaternion.Euler(0,holder.yaw,0)*V.forward*.405f;
        else if(fm.pose==SeverFM.Position.Shelf)point-=V.forward*.19f;
        V ear=listener.p+V.up*(listener.Dead?.54f:1.61f);
        float distance=V.Distance(point,ear);
        float radius=fm.RadiusOfSound;
        float gain=fm.level==1?.195f:fm.level==2?.43f:.69f;

        if(!changed&&!PausedFM&&distance<11){
            int click=oldPlace==SeverFM.Position.Flight&&!fm.Flying?3:
                power!=fm.power||owner!=fm.owner?1:dial!=fm.dial||level!=fm.level?2:-1;
            if(click>0){
                PositionSpeaker(knobs,point,own,11);
                knobs.pitch=click==3?.93f:click==1?(fm.power?1.06f:.84f):.94f+(fm.dial%5)*.032f;
                knobs.PlayOneShot(Mechanism(click),click==2?.21f:click==3?.61f:.35f);
                if(click!=3&&fm.power&&owner==fm.owner)tuning=1;
            }
        }
        owner=fm.owner;oldPlace=fm.pose;level=fm.level;dial=fm.dial;power=fm.power;
        tuning=Mathf.MoveTowards(tuning,0,dt*4.3f);
        bool audible=power&&!PausedFM&&Music>.0001f&&distance<radius;
        float hiss=0,music=0;
        if(audible){
            fadeOut=0;
            if((wallTime-=dt)<=0){
                wallTime=.104f;
                obstructed=!own&&!world.Touch(listener,point,.115f);
            }
            wall=Mathf.MoveTowards(wall,obstructed?1:0,dt*5.2f);
            float strength=world.Reception();
            float t=(float)(fm.air%6400);
            float interference=Mathf.Clamp01((Mathf.PerlinNoise(t*4.7f,.73f)-.41f)*3.29f);
            dropout=1-strength;
            float channel=strength*(1-dropout*interference*.9f)*(1-.68f*tuning);
            float volume=gain*Music*(1-.68f*wall)*duck*(1-.56f*pressure);
            // Fade before the distance cutoff. Actual attenuation and stereo
            // positioning are handled by Unity in the same space as footsteps.
            volume*=Mathf.Clamp01((radius-distance)/2.5f);
            music=volume*channel;
            hiss=volume*(.023f+dropout*(.29f+.44f*interference)+.34f*tuning);
            if(!squelch.clip)squelch.clip=Mechanism(0);
            PositionSpeaker(squelch,point,own,radius);
            fuzz.cutoffFrequency=Mathf.Lerp(6200,1190,wall);
            squelch.pitch=1+.016f*Mathf.Sin(t*.94f)+.048f*tuning;
            if(strength>.002f){
                var song=fm.Programme(out float seconds);
                SelectTrack(song,seconds,dt);
            }
            for(int j=0;j<2;j++){
                PositionSpeaker(decks[j],point,own,radius);
                smallSpeaker[j].cutoffFrequency=Mathf.Lerp(142,350,dropout);
                tone[j].cutoffFrequency=Mathf.Lerp(Mathf.Lerp(1130,5670,channel),745,wall);
            }
        }else fadeOut+=dt;
        Fade(squelch,hiss,dt,2.1f);
        for(int j=0;j<2;j++){
            var a=decks[j];
            if(!a.clip)continue;
            float target=j==which?music:0;
            a.volume=Mathf.MoveTowards(a.volume,target,dt*(target>a.volume?4.7f:5.5f));
            if(a.volume==0&&target==0&&a.isPlaying){
                a.Stop();
                if(j==which){lastSong=null;a.clip=null;}
            }
            if(fadeOut>1.5f||j!=which&&a.volume==0){
                a.clip=null;
                if(j==which)lastSong=null;
            }
        }
    }
}
