#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using System.IO;
using System.Globalization;
using UnityEngine;
using Unity.Collections;
using Op=Contract.ActionId;
using V=UnityEngine.Vector3;

// Deterministic scene lengths for reviewing animation timing. No OS capture,
// cursor, microphone, persistence, HUD or network connection. The harness is
// stripped entirely from retail. All actions run through the game simulation.
public sealed partial class Shift
{
    const int fps=30;
    const float frameStep=1f/fps;
    bool reel,soundOffline;
    RenderTexture filmRT,filmLinear;
    Texture2D filmFrame;
    byte[] frameData,pcm;
    float[] samples;
    FileStream rgb,stereo;
    int frameIndex,frameLimit,totalFrames;
    string take;
    int targetId;
    float basePitch;
    void ReelBegin(){
        reel=true;
        Time.captureFramerate=fps;
        Application.targetFrameRate=20;
        var width=int.Parse(Option("-shotWidth"));
        var height=int.Parse(Option("-shotHeight"));
        portraitFrame=width<height;
        filmLinear=new RenderTexture(width,height,24,TestFormat,RenderTextureReadWrite.Linear);
        filmLinear.Create();
        filmRT=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        filmRT.Create();
        filmFrame=new Texture2D(width,height,TextureFormat.RGB24,false);
        eye.targetTexture=filmLinear;eye.aspect=width/(float)height;
        frameData=new byte[width*height*3];
        rgb=new FileStream(Path.Combine(viewOutput,"frames.rgb"),FileMode.Create,FileAccess.Write,FileShare.Read,512*1024);
        stereo=new FileStream(Path.Combine(viewOutput,"audio.f32"),FileMode.Create,FileAccess.Write,FileShare.Read,65536);
        var config=AudioSettings.GetConfiguration();
        if(Option("-fileSound")=="yes"){
            soundOffline=BeginOfflineMix();
            if(!soundOffline){
                ReelFinish();
                Debug.LogError("File sound needs an isolated worker with no output devices.");
                Application.Quit(3);return;
            }
        }
        Debug.Log($"FILM {width} {height} {fps} audio={soundOffline} rate={AudioSettings.outputSampleRate} mode={config.speakerMode}");
    }
    void ReelFinish(){
        EndOfflineMix();
        soundOffline=false;
        eye.targetTexture=null;rgb?.Dispose();stereo?.Dispose();
        if(filmRT){filmRT.Release();Destroy(filmRT);}
        if(filmLinear){filmLinear.Release();Destroy(filmLinear);}
        if(filmFrame)Destroy(filmFrame);
        reel=false;viewRows=Array.Empty<string>();
    }
    void ReelSound(bool print){
        if(!soundOffline)return;
        int n=AudioRenderer.GetSampleCountForCaptureFrame()*2;
        if(n<2||n>44100)return;
        if(samples==null||samples.Length!=n){samples=new float[n];pcm=new byte[4*n];}
        using(var audio=new NativeArray<float>(n,Allocator.Temp)){
            if(!AudioRenderer.Render(audio))throw new Exception("Mixer capture failed");
            if(print){audio.CopyTo(samples);Buffer.BlockCopy(samples,0,pcm,0,n*4);stereo.Write(pcm,0,n*4);}
        }
    }
    void ReelPlace(V point){
        var b=bodies[0];
        b.enabled=false;b.transform.position=me.p=point+up*.041f;b.enabled=true;
        field.PhysicsNear(game.crew);Physics.SyncTransforms();
        for(int i=0;i<50;i++)field.Render(me.p,game.hits,.038f);
    }
    void LookAtPoint(V target){
        var turn=Quaternion.LookRotation(target-me.p-up*1.62f).eulerAngles;
        pitch=me.pitch=Mathf.DeltaAngle(0,turn.x);yaw=me.yaw=turn.y;
    }
    void ReelSetup(){
        string[] fields=viewRows[viewIndex].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        float F(int n,float fallback=0f)=>fields.Length>n?float.Parse(fields[n],CultureInfo.InvariantCulture):fallback;
        take=fields[0];frameLimit=(int)F(1);frameIndex=-12;targetId=-1;
        Home();UpdateImpacts(.01f,true);
        game=new Contract(field,bodies);local=0;game.Add(0,"Пихта");Show(ScreenMode.Play);
        game.Signal=Dispatch;game.Shot=Fired;flare=notice=0;
        if(Establish){NewTrack();return;}
        me.longGun=me.shellGun=true;me.mag=5;me.rounds=14;me.tube=6;me.ammo=11;
        game.time=F(2,35);me.tool=(int)F(3);me.beam=F(4)>0;
        float heading=F(7,-71);
        V ahead=Quaternion.Euler(0,heading,0)*V.forward;
        if(take.StartsWith("resource")){
            int kind=int.Parse(take.Substring(8));
            targetId=game.map.nodes.FindIndex(node=>node.kind==kind);
            me.tool=game.WorkTool(targetId);
            ReelPlace(District.Ground(field.nodes[targetId].p-ahead*F(8,2.1f)));
            LookAtPoint(field.HarvestPoint(targetId,me.p));
        }else if(take.StartsWith("machine")){
            int m=int.Parse(take.Substring(7));
            targetId=game.FirstMachine+m;
            game.stations[Contract.Area(m)]=2;
            V centre=Contract.Machine(m);
            ReelPlace(centre-ahead*F(8,1.81f));
            LookAtPoint(centre+up*F(9,1.16f));
            if(m==0){me.load[0]=1;me.cargo=me.timber=1;}
            if(m==7)game.courier=0;
            if(m==8)game.sawReady=true;
        }else{
            ReelPlace(District.Ground(new V(F(5,-61),0,F(6,78))));
            yaw=me.yaw=heading;pitch=me.pitch=F(8,2);
            if(take=="saw"){
                game.stations[0]=2;game.sawTime=F(9,5.9f);
            }
            if(take=="armour"){
                LookAtPoint(game.ReelTarget(6,District.Ground(me.p+ahead*F(9,16)),-ahead));
                game.Shot+=shot=>Debug.Log($"PLATE {shot.impacts[0].surface} hp={game.bossHP}");
            }
            if(take.StartsWith("target")){
                targetId=int.Parse(take.Substring(6));
                V spot=District.Ground(me.p+ahead*F(9,5.4f));
                LookAtPoint(game.ReelTarget(targetId,spot,-ahead));
                if(me.tool==2)me.ammo=8;
            }
            if(take=="rifle"){me.mag=2;me.rounds=9;}
            if(take=="pump"){me.tube=3;me.ammo=8;}
            if(take=="dress"){me.hp=40;game.meds=1;}
        }
        basePitch=pitch;
        for(int i=0;i<7;i++)RenderWorld(.034f);
        Debug.Log($"TAKE {take} start={totalFrames} at={me.p} gear={me.tool} aim={yaw:0.0}/{pitch:0.0}");
    }
    void ReelTick(){
        if(viewIndex==viewRows.Length){
            Debug.Log("FILM DONE "+totalFrames+" frames, "+stereo.Length+" audio bytes");
            ReelFinish();viewFrame=1;Application.Quit(0);return;
        }
        if(frameIndex==0&&viewFrame==0){ReelSetup();viewFrame=1;}
        int f=frameIndex;
        if(Establish)Direct(f/(float)Math.Max(1,frameLimit-1),true);
        else SimulateFilm(f);
        WriteFilmFrame(f);
    }
    void SimulateFilm(int f){
        Op op=Op.None;float move=0;bool held=false;
        if(take.StartsWith("resource")||take.StartsWith("machine")){
            if(f==10)op=Op.Use;
            if(f>=10)held=true;
        }
        if(take=="armour"&&(f==12||f==43||f==74))op=Op.Attack;
        if(take=="dress"&&f==9)op=Op.Bandage;
        if(take=="receiver"&&f==9)op=Op.SignalPing;
        if(take=="walk"&&f>=0)move=1;
        if(take.StartsWith("target")){
            if(f==25)op=Op.Attack;
            if(targetId!=5){
                float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,63,f));
                pitch=Mathf.Lerp(basePitch,Mathf.Max(basePitch,10),settle);
            }
        }
        if(take=="rifle"||take=="pump"){
            if(f==12)op=Op.Attack;
            if(f==(me.tool==2?43:58))op=Op.Reload;
        }
        game.InputFor(0,0,move,yaw,pitch,false,-1,op,held);
        game.Step(frameStep);
        if(f==11&&held)Debug.Log($"JOB {me.task} expected {targetId} {game.Condition(me,targetId)}");
        if(f==27&&take.StartsWith("target"))Debug.Log($"DOWN {game.Fallen(targetId==5?N:0,out _,out _,out _,out _)}");
        RenderWorld(frameStep);
    }
    void WriteFilmFrame(int f){
        if(f>=0){
            var prior=RenderTexture.active;
            eye.Render();CopyForDisplay(filmLinear,filmRT);RenderTexture.active=filmRT;
            filmFrame.ReadPixels(new Rect(0,0,filmRT.width,filmRT.height),0,0,false);
            RenderTexture.active=prior;
            filmFrame.GetRawTextureData<byte>().CopyTo(frameData);
            rgb.Write(frameData,0,frameData.Length);
            totalFrames++;
        }
        ReelSound(f>=0);
        if(++frameIndex>=frameLimit){
            Debug.Log($"END {take} cargo={me.cargo} task={me.task} tube={me.tube} mag={me.mag} courier={game.courier} wheels={game.wheels}");
            frameIndex=viewFrame=0;viewIndex++;
        }
    }
}

public sealed partial class Contract
{
    internal V ReelSettle(V v)=>new V(v.x,OnSurface(v)+.314f,v.z);
    internal V ReelTarget(int species,V pos,V direction){
        if(species==6){
            bear=pos;face=direction;stun=ward=0;rest=5.8f;bossHP=bossMax=4800;
            return Heart;
        }
        if(species==5){
            // Isolate only the last hit of an already wounded exposed boss.
            bear=pos;face=direction;stun=4;ward=10;bossMax=4800;bossHP=9;
            return Heart;
        }
        var h=horrors[0];
        h.pos=pos;h.species=(Species)species;h.yaw=Heading(direction);h.focus=0;
        h.hp=10;h.Set(Hunt.Recover,1.65f);
        return h.Body;
    }
}
#endif
