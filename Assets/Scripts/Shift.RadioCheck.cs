#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using UnityEngine;
using Unity.Collections;
using V=UnityEngine.Vector3;

// Samples come from Unity's offline renderer. No system recording, mic,
// per-user saves or real-time audio output are used for these tests.
public sealed partial class Shift
{
    // Only the isolated capture job may ever instantiate a listener. A normal
    // workstation with speakers (even muted ones) must remain mixer-free.
    [System.Runtime.InteropServices.DllImport("winmm.dll",ExactSpelling=true)]
    static extern uint waveOutGetNumDevs();
    static bool NoAudioObjects()=>!FindAnyObjectByType<AudioListener>(FindObjectsInactive.Include)
        &&!FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include);
    AudioListener fileListener;
    bool BeginOfflineMix(){
        if(!Application.isBatchMode||Application.platform!=RuntimePlatform.WindowsPlayer||
           !AudioListener.pause||AudioListener.volume!=0||!NoAudioObjects()||
           waveOutGetNumDevs()!=0||AudioSettings.speakerMode!=AudioSpeakerMode.Stereo||
           !AudioRenderer.Start())return false;
        PineAudio.OfflineExport=true;
        try{
            fileListener=eye.gameObject.AddComponent<AudioListener>();
            sound=new PineAudio(transform){Music=sound.Music,Startles=sound.Startles};
            AudioListener.volume=.78f;
            AudioListener.pause=false;
            return true;
        }catch{EndOfflineMix();throw;}
    }
    void EndOfflineMix(){
        if(!PineAudio.OfflineExport)return;
        AudioListener.pause=true;
        AudioListener.volume=0;
        if(fileListener)fileListener.enabled=false;
        PineAudio.OfflineExport=false;
        AudioRenderer.Stop();
    }
    const int window=72;
    bool checkingRadio;
    int sampleTick,measured;
    double energyL,energyR;
    float highest;
    readonly string[] phases={"jingle","song","voice","hiss","tuned","right","distant","quiet","resume","mute","title","canopy","off","back","static","lock","rapid","intro","next","weak","power"};
    void StartRadioCheck(){
        if(!Application.isBatchMode||AudioSettings.speakerMode!=AudioSpeakerMode.Stereo||AudioListener.volume!=0){
            Debug.LogError("Offline stereo renderer unavailable");Application.Quit(2);return;
        }
        Time.captureFramerate=fps;
        Application.targetFrameRate=140;
        game=new Contract(field,bodies);local=0;game.Add(0,"Пихта");
        me.p=District.Ground(new V(-61,0,78));
        eye.transform.SetPositionAndRotation(me.p+up*1.61f,Quaternion.identity);
        eye.enabled=false;
        if(!BeginOfflineMix()){
            Debug.LogError("Mix test needs an isolated worker with no output devices.");Application.Quit(3);return;
        }
        checkingRadio=true;
    }
    void EndRadioCheck(){
        EndOfflineMix();
        checkingRadio=false;viewRows=Array.Empty<string>();
    }
    void RadioCheck(){
        int phase=sampleTick/window,step=sampleTick%window;
        if(phase>=phases.Length){CheckEncounterMix(phase-phases.Length,step);return;}
        string mode=phases[phase];
        var fm=game.fm;
        if(step==0){
            measured=0;energyL=energyR=highest=0;
            fm.owner=0;fm.pose=SeverFM.Position.Hands;fm.point=me.p+V.up;
            fm.level=2;fm.power=fm.started=phase<10||phase>=13;
            fm.dial=phase<3?SeverFM.North:phase==3?947:SeverFM.Grove;
            if(phase==1||phase==13)fm.air=16;
            if(phase==14)fm.dial=987;
            if(phase==17){fm.dial=SeverFM.North;fm.air=2.8;}
            if(phase==18)fm.dial=SeverFM.North;
            if(phase==19)fm.dial=SeverFM.Grove+3;
            if(phase==5||phase==6){
                fm.owner=-1;fm.pose=SeverFM.Position.Rest;
                fm.point=me.p+up*.13f+V.right*(phase==5?3:40);
            }
            sound.Talking=phase==2;
            sound.InMenu=phase==10;sound.PausedFM=phase==7;
            sound.Music=phase==9?0:.78f;
        }
        if(phase==16&&step<24)fm.dial=step%2==0?SeverFM.North:SeverFM.Grove;
        if(phase==20)fm.power=step>=20;
        if(!sound.PausedFM)fm.air+=frameStep;
        string info=sound.AirTest(game,phase==11?1:0,frameStep,out float drift);
        int n=AudioRenderer.GetSampleCountForCaptureFrame()*2;
        if(n<2||n>44100)throw new Exception("Invalid sample block "+n);
        using(var audio=new NativeArray<float>(n,Allocator.Temp)){
            if(!AudioRenderer.Render(audio))throw new Exception("Offline audio rendering failed");
            if(step>=38){
                for(int j=0;j<n;j+=2){
                    float l=audio[j],r=audio[j+1];
                    highest=Mathf.Max(highest,Mathf.Max(Mathf.Abs(l),Mathf.Abs(r)));
                    energyL+=l*l;energyR+=r*r;
                }
                measured+=n/2;
            }
        }
        sampleTick++;
        if(sampleTick%window!=0)return;
        double left=Math.Sqrt(energyL/measured),right=Math.Sqrt(energyR/measured);
        Debug.Log(FormattableString.Invariant($"AIR {mode} left={left:F6} right={right:F6} peak={highest:F5} drift={drift:F3} {info}"));
        bool expectsSound=phase is not (6 or 7 or 9 or 12);
        double value=Math.Max(left,right);
        if(!double.IsFinite(value)||highest>.97f||expectsSound&&value<.00012||!expectsSound&&value>.0001||
            (phase is 0 or 1 or 2 or 4 or 5 or 8 or 13 or 15 or 16 or 18 or 19 or 20)&&drift>.35f||phase==5&&right<left*1.3)
            throw new Exception("Audio check "+mode);
        if(phase+1==phases.Length)Debug.Log("AIR DONE "+sampleTick+" frames");
    }

    readonly string[] threatMix={"watcher","rattle","hook","moth","mimic","low","cover","bear","quiet","distance","late","right","left"};
    BoxCollider screenTest;
    void CheckEncounterMix(int phase,int step){
        string key=threatMix[phase];
        if(step==0){
            energyL=energyR=highest=measured=0;
            game.InitHorrors();
            game.time=200;game.rushing=false;game.bossHP=game.snarl=0;
            if(key=="bear"){
                game.time=Contract.Dusk+1;game.bossHP=4000;
                game.bear=me.p+V.right*6;game.face=V.left;
                game.rushing=true;
            }else{
                float dist=key=="distance"?33:4;
                game.PlaceThreat(phase<5?phase:0,key=="quiet"?3:4,.69f,me.p+V.right*(key=="left"?-dist:dist),V.left);
            }
            if(!screenTest)screenTest=new GameObject("Offline occlusion").AddComponent<BoxCollider>();
            screenTest.enabled=key=="cover";
            screenTest.center=me.p+V.right*2+V.up*1.6f;
            screenTest.size=new V(.25f,5,8);Physics.SyncTransforms();
            sound.StartHuntMix(game,key!="low");
        }
        sound.HuntMixFrame(key,step,frameStep);
        int n=AudioRenderer.GetSampleCountForCaptureFrame()*2;
        using(var audio=new NativeArray<float>(n,Allocator.Temp)){
            if(!AudioRenderer.Render(audio))throw new Exception("Offline encounter renderer");
            if(step>=3){
                for(int j=0;j<n;j+=2){
                    float l=audio[j],r=audio[j+1];
                    highest=Mathf.Max(highest,Mathf.Max(Mathf.Abs(l),Mathf.Abs(r)));
                    energyL+=l*l;energyR+=r*r;
                }
                measured+=n/2;
            }
        }
        sampleTick++;
        if(sampleTick%window!=0)return;
        double left=Math.Sqrt(energyL/measured),right=Math.Sqrt(energyR/measured);
        Debug.Log(FormattableString.Invariant($"HUNT {key} left={left:F6} right={right:F6} peak={highest:F5} {sound.CheckHuntMix(key)}"));
        if(!double.IsFinite(left+right)||highest>.97f||
            (key=="distance"?highest>.0001f:Math.Max(left,right)<.00015f)||
            key=="right"&&right<left*1.55||key=="left"&&left<right*1.55)throw new Exception("Hunt mix "+key);
        if(phase+1==threatMix.Length){
            EndRadioCheck();Debug.Log("HUNT DONE "+threatMix.Length+" cases");
            Application.Quit(0);
        }
    }
}

public sealed partial class PineAudio
{
    internal void StartHuntMix(Contract game,bool full){
        foreach(var source in group.GetComponentsInChildren<AudioSource>())source.Stop();
        ResetCreatures();stalking=false;urgency=roarDelay=0;
        Startles=full;nextVoice=0;world=game;listener=game.crew[0];
    }
    internal void HuntMixFrame(string key,int step,float dt){
        if(step<5)return;
        if(step==5&&key is "right" or "left")Play("gasp");
        Predators(dt);
        if(step==13&&key=="late")Play("gasp");
        if(step==18&&key=="bear")Play("roar");
        roarDelay-=dt;urgency-=dt;
    }
    internal string CheckHuntMix(string key){
        if(nextVoice!=(key=="distance"?0:1))throw new Exception("Unexpected emitter count "+key+" "+nextVoice);
        if(nextVoice==0)return "inaudible";
        var a=voices[0];
        if(a.spatialBlend<.99f||!a.clip)throw new Exception("Expected spatial strike");
        bool sharp=key is not ("quiet" or "cover" or "low");
        if((relief>0)!=sharp||sharp&&a.volume<.8f||
           key=="low"&&a.volume>.32f||key=="cover"&&a.volume>.21f||
           key=="quiet"&&!a.clip.name.StartsWith("twig"))throw new Exception("Priority "+key+" "+relief+" / "+a.volume);
        return FormattableString.Invariant($"clip={a.clip.name} count={nextVoice} gain={a.volume:F4} cooldown={relief:F3}");
    }
    internal string AirTest(Contract game,float bed,float dt,out float drift){
        world=game;listener=game.crew[0];
        Airwaves(dt,bed,0);
        var a=decks[which];
        var song=game.fm.Programme(out float seconds);
        drift=a.isPlaying&&a.clip&&a.clip.name==song.id?Mathf.Abs(seconds-a.timeSamples/(float)a.clip.frequency):999;
        return FormattableString.Invariant($"level={a.volume:F4} duck={duck:F3} station={a.clip?.name} state={a.clip?.loadState}");
    }
}
#endif
