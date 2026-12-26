#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using Op=Contract.ActionId;

public sealed partial class Shift
{
    bool probeRevoke,heardVoice,heardEcho;
    bool haulStage,hostLift,leadLift,leadSignal,sawPair,sawCall,handedOff,leadSettled;
    int micPhase,blockedTicks;
    float micWait;
    bool micTest;
    int renderedSamples, audible;
    string probeDir,probeRole;
    bool probing,probeDone,probeRelay,probeShot,probeReload;
    int probeCount;
    bool cycle,cycled;
    float awayUntil;int lastSeat=-1;
    float probeStart,probeReady,probeStep;
    string ProbePath(string name)=>Path.Combine(probeDir,name);
    static string Option(string key){
        string[] args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,key);
        return i<0||i+1>=args.Length?"":args[i+1];
    }
    bool ProbeInit(){
        probeRole=Option("-resinProbe");probeDir=Option("-qaDir");
        if(!Application.isBatchMode||probeRole==""||!Directory.Exists(probeDir))return false;
        probing=true;probeStart=Time.realtimeSinceStartup;
        micTest=Option("-micProbe")=="synthetic";
        if(micTest){
            Time.captureFramerate=30;
            AudioListener.volume=0;
            VoiceOutput.renderTest=AudioSettings.speakerMode==AudioSpeakerMode.Stereo&&AudioRenderer.Start();
            if(!VoiceOutput.renderTest){ProbeEnd(false,"offline DSP unavailable");return true;}
            AudioListener.volume=.8f;
        }
        probeRelay=Option("-via")=="relay";
        probeCount=int.Parse(Option("-players"));cycle=Option("-cycle")=="yes";
        alias="Проверка "+probeRole;
        publicEndpoint="127.0.0.1:"+Option("-qaPort");
        relayHost=publicEndpoint;
        if(probeRole=="host"){
            StartContract(probeRelay?3:1);
            if(!probeRelay&&net!=null){
                // Validate address selection without logging IPs or opening a second socket.
                string ip=ResinNet.RadminIP();
                if(ip!=null&&(!CrewAddress.ForAdapter(net.Invitation,ip,out var other)||
                   !CrewAddress.Parse(other,true,out var entry)||entry.host!=ip||
                   !other.EndsWith("#"+net.Invitation.Split('#')[1]))){
                    ProbeEnd(false,"incorrect address selection");return true;
                }
                Debug.Log("Alternate VPN invitation: "+(ip!=null?"verified":"adapter absent"));
            }
        }
        else {
            addr=File.ReadAllText(ProbePath("invite"));
            if(!addr.StartsWith((probeRelay?"@":"")+"127.0.0.1:")){ProbeEnd(false,"local test only");return true;}
            if(probeRole=="reject")addr=addr.Substring(0,addr.Length-1)+(addr.EndsWith("A")?"B":"A");
            StartContract(2);
        }
        Application.targetFrameRate=micTest?30:40;
        return true;
    }
    void ProbeEnd(bool ok,string detail){
        if(probeDone)return;
        probeDone=true;
        if(VoiceOutput.renderTest){
            AudioListener.volume=0;AudioRenderer.Stop();VoiceOutput.renderTest=false;
            detail+=$" samples={renderedSamples} audible={audible} filters={VoiceOutput.calls} dsp={VoiceOutput.spatialBlocks}/{VoiceOutput.radioBlocks}/{VoiceOutput.mimicBlocks}";
        }
        var result=(ok?"PASS ":"FAIL ")+probeRole+" "+detail;
        Debug.Log(result);
        File.WriteAllText(ProbePath(probeRole+".result"),result);
        Application.Quit(ok?0:3);
    }
    void ProbeTick(){
        if(probeDone)return;
        if(VoiceOutput.renderTest){
            Application.targetFrameRate=30;
            int count=AudioRenderer.GetSampleCountForCaptureFrame()*2;
            if(Time.frameCount==9||Time.frameCount==59)Debug.Log($"AUDIO count={count} rate={AudioSettings.outputSampleRate} cap={Time.captureFramerate} dt={Time.deltaTime} volume={AudioListener.volume}");
            if(count>0){
                using var buffer=new Unity.Collections.NativeArray<float>(count,Unity.Collections.Allocator.Temp);
                if(!AudioRenderer.Render(buffer)){ProbeEnd(false,"offline mix failed");return;}
                renderedSamples+=count;
                for(int s=0;s<count;s++)if(Mathf.Abs(buffer[s])>.003f){audible++;break;}
            }
        }
        float now=Time.realtimeSinceStartup;
        if(net==null&&awayUntil>0){
            if(now<awayUntil)return;
            alias="Возврат";awayUntil=0;StartContract(2);return;
        }
        if(net==null){
            bool rejected=probeRole=="reject"&&(error.Contains("приглашение")||error.Contains("Комната не найдена"))||
                probeRole=="extra"&&error.Contains("уже заполнена");
            ProbeEnd(rejected,error);return;
        }
        if(now-probeStart>45){
            ProbeEnd(false,$"timeout ready={net.Ready} relay={net.RelayReady} mode={mode} slot={local} frames={net.Frame} reports={reports.Count} ammo={me?.ammo} pos={me?.p} voice={voice?.ProbeDetails} haul={haulStage} lead={game?.freight.lead} pair={sawPair} point={game?.freight.centre}");return;
        }
        if(!net.Ready||!net.RelayReady)return;
        if(probeRole=="reject"||probeRole=="extra"){ProbeEnd(false,"unexpected admission");return;}
        if(!client&&probeReady==0){
            File.WriteAllText(ProbePath("invite"),net.Invitation);probeReady=now;
        }
        if(!running)return;
        int n=0;foreach(var p in game.crew)if(p!=null)n++;
        if(game.gathering){
            if(cycle){
                if(!client&&n==probeCount&&!File.Exists(ProbePath("full")))File.WriteAllText(ProbePath("full"),"full");
                if(!File.Exists(ProbePath("extra.result"))||voice==null)return;
                if(probeRole=="guest1"){
                    if(!cycled){
                        if(!voice.CanRepeat){voice.PermitEcho(true);lastSeat=local;return;}
                        if(!File.Exists(ProbePath("permit")))return;
                        cycled=true;Home();awayUntil=now+.53f;return;
                    }
                    if(local!=lastSeat||voice.CanRepeat||voice.Enabled){ProbeEnd(false,"rejoin leaked consent or wrong slot");return;}
                }
                if(!client){
                    if(!cycled){
                        for(int i=1;i<N;i++)
                            if(game.crew[i]?.name=="Проверка guest1"&&voice.ProbePermit(i)){
                                lastSeat=i;cycled=true;File.WriteAllText(ProbePath("permit"),"ready");
                            }
                        return;
                    }
                    if(game.crew[lastSeat]?.name!="Возврат")return;
                    if(voice.ProbePermit(lastSeat)||voice.Muted(lastSeat)){ProbeEnd(false,"stale preferences");return;}
                    Debug.Log("REJOINED, fresh preferences, slot="+lastSeat);
                }
            }
            if(client||n<probeCount)return;
            for(int i=1;i<n;i++){
                var p=game.crew[i];p.shellGun=true;p.tube=6;p.ammo=12;p.weapon=p.tool=2;
            }
            game.gathering=false;sendAt=0;Show(ScreenMode.Play);
            Debug.Log("START crew="+n+" target="+game.target);
        }
        if(haulStage){ProbeHaul();return;}
        if(n!=probeCount||game.target!=1900+650*(probeCount-1)){
            ProbeEnd(false,"state mismatch "+n+" target "+game.target);return;
        }
        if(probeStep==0)probeStep=now;
        float elapsed=now-probeStep;
        if(client){
            var action=Op.None;
            if(!probeShot&&elapsed>.52f){action=Op.Attack;probeShot=true;}
            if(!probeReload&&me.tube==5&&me.cool<=0){action=Op.Reload;probeReload=true;}
            net.Send(0,Contract.Command(0,elapsed<.5f?1:0,local*5,56,false,-1,action));
        }
        if(voice==null)return;
        if(voice.Enabled){ProbeEnd(false,"unexpected input device");return;}
        if(local==1&&!voice.CanRepeat&&!probeRevoke)voice.PermitEcho(true);
        if(micTest&&micPhase==0){
            blockedTicks++;
            if(!voice.ProbeInput(true,false,"--stall",now)){
                if(voice.Problem=="")return;
                if(!voice.Problem.Contains("не ответил")||blockedTicks<10||net.Frame<12){
                    ProbeEnd(false,"mic timeout gameplay "+blockedTicks+" "+voice.Problem);return;
                }
                voice.ProbeInput(false,false,"",now);
                micWait=elapsed;micPhase=1;
            }else {ProbeEnd(false,"unexpected data from stalled input");return;}
        }
        elapsed-=micWait;
        if(micPhase<3&&elapsed>.22f){
            bool wide=micPhase==2;
            if(voice.ProbeInput(true,wide,"--tone",now)){
                if(voice.ProbeSent>=40&&!wide)micPhase=2;
                if(voice.ProbeSent>=80&&wide){
                    voice.ProbeInput(false,false,"",now);micPhase=3;
                    if(voice.Capturing||voice.Starting){ProbeEnd(false,"speech continued after release");return;}
                }
            }else if(voice.Problem!=""){ProbeEnd(false,"mic "+voice.Problem);return;}
        }
        heardVoice|=voice.ProbeLoud;
        heardEcho|=voice.Echoing;
        if(elapsed>=5f&&local==1&&!probeRevoke){
            voice.PermitEcho(false);probeRevoke=true;
        }
        if(elapsed<5.7f||micPhase!=3||!heardVoice||!heardEcho||!voice.ProbeOK(n)||reports.Count<probeCount-1||net.Frame<30)return;
        for(int i=1;i<n;i++){
            var p=game.crew[i];
            if(p.ammo!=11||p.tube!=6||p.reload>0||p.p.z< -6-(i/3)*1.34f+.5f||Math.Abs(p.yaw-5*i)>.1f)return;
        }
        if(micTest&&Math.Min(VoiceOutput.spatialBlocks,Math.Min(VoiceOutput.radioBlocks,VoiceOutput.mimicBlocks))<2){ProbeEnd(false,"missing DSP path");return;}
        if(!File.Exists(ProbePath(probeRole+".ready")))File.WriteAllText(ProbePath(probeRole+".ready"),"ready");
        if(Directory.GetFiles(probeDir,"*.ready").Length!=n)return;
        haulStage=true;
        if(!client){
            for(int i=0;i<2;i++){
                var p=game.crew[i];
                p.p=District.Ground(new Vector3(i==0?.875f:-.875f,0,20))+Vector3.up*.053f;
                bodies[i].enabled=false;bodies[i].transform.position=p.p;bodies[i].enabled=true;
                p.move=p.strafe=p.cool=p.fall=p.speed=0;
            }
            game.freight.centre=District.Ground(new Vector3(0,0,19))+Vector3.up*.395f;
            game.map.PhysicsNear(game.crew);Physics.SyncTransforms();
            sendAt=0;
        }
    }
    void ProbeHaul(){
        var m=game.freight;
        if(m.centre.z>24)return;
        sawPair|=m.lead==1&&m.mate==0;
        sawCall|=game.crew[1]?.Calling==true;
        if(m.Available){
            if(local==1){
                Op op=Op.None;
                if(!leadSignal){op=Op.CallCrew;leadSignal=true;}
                else if(!leadLift&&me.Calling){leadLift=true;op=Op.Use;}
                if(m.Tandem&&m.centre.z<14&&!handedOff){handedOff=true;op=Op.DropCase;}
                net.Send(0,Contract.Command(0,m.Tandem&&m.centre.z>12?1:0,m.Tandem?180:153,22,false,-1,op,leadLift&&!handedOff));
            }
            if(local==0){
                Op op=Op.None;
                if(!hostLift&&m.lead==1&&m.lift>=1){hostLift=true;op=Op.Use;}
                if(sawPair&&m.lead==0&&game.InReceiving&&!leadSettled){op=Op.Use;leadSettled=true;}
                game.InputFor(0,0,sawPair&&m.centre.z>8.6f?1:0,180,22,false,-1,op,hostLift);
            }
            return;
        }
        if(!sawCall||!sawPair||game.paid!=320||m.status!=Contract.Shipment.Credit){
            ProbeEnd(false,$"freight mismatch pair={sawPair} beacon={sawCall} paid={game.paid}");return;
        }
        string flag=ProbePath(probeRole+".delivered");
        if(!File.Exists(flag))File.WriteAllText(flag,"ok");
        if(Directory.GetFiles(probeDir,"*.delivered").Length!=probeCount)return;
        if(!client&&Directory.GetFiles(probeDir,"guest*.result").Length<probeCount-1)return;
        ProbeEnd(true,$"seat={local} crew={probeCount} frames={net.Frame} size={net.LastFrameBytes} shots={reports.Count} blockedUpdates={blockedTicks} {voice.ProbeDetails} ping={net.Ping}ms tandem={sawPair} beacon={sawCall} paid={game.paid}");
    }
}
public sealed partial class Contract
{
    internal void ProbeMimic(){
        var h=horrors[0];
        h.pos=new Vector3(3,0,9);h.species=Species.Mimic;h.hp=92;h.Set(Hunt.Listen,6);h.focus=0;
    }
}
public sealed partial class CrewVoice
{
    string probeMic,probeMode;
    internal int ProbeSent=>sequence;
    internal bool ProbeInput(bool down,bool wide,string mode,float now){
        probeMic=Path.Combine(Path.GetDirectoryName(Application.dataPath),"ResinMicSynthetic.exe");
        probeMode=mode;
        Held(down,wide,now);
        return Capturing;
    }
    internal string ProbeDetails{
        get{
            int count=0;
            foreach(var l in lines)count+=l.Decoded;
            return $"sent={ProbeSent} opus={count} mimic={echo.Decoded} echoOwner={stolen} consent={permit[1]}";
        }
    }
    internal bool ProbePermit(int slot)=>permit[slot];
    internal bool ProbeLoud=>Array.Exists(lines,l=>l.Level>.035f);
    internal bool ProbeOK(int count){
        for(int i=0;i<count;i++){
            if(history[i].Count>0||permit[i]||i!=local&&lines[i].Decoded<50)return false;
        }
        return lines[local].Decoded==0&&echo.Decoded>=19;
    }
}
#endif
