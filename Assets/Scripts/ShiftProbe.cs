#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using Op=Contract.ActionId;

// Launch separate, real clients in batch mode. They use isolated run books,
// simulated input and synthetic Opus frames only. Never open a microphone.
public sealed partial class Shift
{
    string probeDir,probeRole,profile,qaStatus;
    bool watchProbe,probedLobby,probedForest;
    int voiceBeforeDrop,heardSet;
    bool walkedToBench,receiverShot;
    float trySwitch;
    bool ReceiverLanded=>game.fm.owner<0&&game.fm.power&&game.fm.dial==SeverFM.Grove&&game.fm.level==3&&game.fm.pose==SeverFM.Position.Rest;
    void NoteReceiver(){
        var x=game.fm;
        if(x.owner==0&&x.power)heardSet|=1;
        if(x.power&&x.dial==SeverFM.Grove)heardSet|=2;
        if(x.Flying)heardSet|=4;
        if(ReceiverLanded)heardSet|=8;
    }
    // Use real movement and the public input codec for the shelf. No
    // teleportation, test-only messages or administrative server commands.
    void TryReceiver(float now){
        var fm=game.fm;
        int direction=0;
        var op=Op.None;
        if(fm.pose==SeverFM.Position.Shelf){
            var goal=SeverFM.Shelf-Vector3.forward*1.52f;
            Vector3 delta=goal-me.p;delta.y=0;
            if(delta.sqrMagnitude<.34f)walkedToBench=true;
            if(!walkedToBench){
                direction=1;yaw=Quaternion.LookRotation(delta).eulerAngles.y;pitch=3;
            }else{
                var a=Quaternion.LookRotation(SeverFM.Shelf-me.p-Vector3.up*1.62f).eulerAngles;
                yaw=a.y;pitch=Mathf.DeltaAngle(0,a.x);
                op=Op.TakeFM;
            }
        }else if(fm.owner==local){
            yaw=128;pitch=-6;
            if(now>=trySwitch){
                op=fm.dial!=SeverFM.Grove?Op.SeekFM:fm.level!=3?Op.VolumeFM:Op.ThrowFM;
                trySwitch=now+.34f;
            }
        }
        net.Send(Contract.Command(0,direction,yaw,pitch,false,-1,op));
        if(watchProbe)travel.Record(net.InputSequence,Time.unscaledTime,0,direction,yaw,false,false,false,false);
    }
    void WatchProbe(float dt){
        if(!watchProbe||probeDone)return;
        RenderWorld(dt);
        if(!running||net==null)return;
        if(!probedLobby&&mode==ScreenMode.Lobby&&Array.FindAll(game.crew,p=>p!=null).Length==probeCount){
            viewKind=7;viewName="Crew";Measure(ProbePath("Crew"));probedLobby=true;
        }
        if(!receiverShot&&game.Tunes(local)&&game.fm.dial==SeverFM.Grove&&mode==ScreenMode.Play){
            viewKind=2;viewName="FM";Measure(ProbePath("FM"));receiverShot=true;
        }
        if(!probedForest&&mode==ScreenMode.Play&&!game.Airborne&&game.time>1.55f){
            viewKind=2;viewName="Landing";Measure(ProbePath("Landing"));probedForest=true;
        }
    }
    bool probing,probeDone,probeExit,probeReturn,probeLeader,probeAsked,probeVoted,probeMoved,probeCheck;
    int probeCount,probeSeat,probeMaxGap;
    bool broke,restored;string originalId;
    float probeStart,probeReady,probeStep,probeFlight,probeNet;
    uint probeFrame;
    Vector3 probePoint;
    FlightBook.Record beforeFlight;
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
        probeCount=int.Parse(Option("-players"));
        probeLeader=probeRole=="p0";probeReturn=probeRole=="resume";
        watchProbe=probeLeader&&Option("-watchClient")=="yes";
        AudioListener.volume=0;
        VoiceOutput.renderTest=true;
        var id=probeReturn?"p"+(probeCount-1):probeRole;
        profile=ProbePath(id);
        book=new FlightBook(profile);
        alias="Проверка "+id;
        Application.targetFrameRate=48;
        if(probeReturn){
            if(book.Entries.Count!=1){ProbeEnd(false,"lost book");return true;}
            beforeFlight=book.Entries[0];
            ResumeRun(beforeFlight);
        }else OpenDirectory();
        return true;
    }
    void ProbeEnd(bool ok,string detail){
        if(probeDone)return;
        probeDone=true;
        VoiceOutput.renderTest=false;
        var result=(ok?"PASS ":"FAIL ")+probeRole+" "+detail;
        Debug.Log(result);
        File.WriteAllText(ProbePath(probeRole+".result"),result);
        Application.Quit(ok?0:3);
    }
    void ProbeTick(){
        if(probeDone)return;
        if(!AudioListener.pause||AudioListener.volume!=0||!PineAudio.Silent||
           (Time.frameCount%30==0&&!NoAudioObjects())){
            AudioListener.volume=0;ProbeEnd(false,"live sound in automation");return;
        }
        float now=Time.realtimeSinceStartup;
        if(now-probeStart>138){
            ProbeEnd(false,$"timeout mode={mode} seats={game?.Alive} frame={probeFrame} moved={probeMoved} voted={probeVoted} op={voice?.ProbeDecoded} t={game?.time} stored={book.Entries.Count}");return;
        }
        if(!string.IsNullOrEmpty(error)||directory?.Error!=null){ProbeEnd(false,error+" "+directory?.Error);return;}
        if(probeExit){
            if(net!=null)return;
            if(!book.Flush()||book.Entries.Count!=1){ProbeEnd(false,"flight write failed");return;}
            var r=book.Entries[0];
            var disk=new FlightBook(profile).Find(r.id);
            if(disk==null||disk.ended||disk.seconds<1||disk.code!=r.code||disk.body.Length==0){ProbeEnd(false,"missing disk checkpoint");return;}
            ProbeEnd(true,qaStatus+" disk="+disk.seconds+"s");return;
        }
        if(directory!=null){
            if(!directory.DirectoryReady||!directory.Measured)return;
            if(probeLeader)BeginOnline("create");
            else{
                string code=NorthSession.Normalize(File.ReadAllText(ProbePath("invite")));
                if(code.Length!=8||Array.Exists(directory.Rooms,row=>row.Code==code)){
                    ProbeEnd(false,"invalid or publicly listed private room");return;
                }
                invitation=NorthSession.FormatCode(code);JoinCode();
            }
            return;
        }
        if(net==null){ProbeEnd(false,"no session");return;}
        if(!net.Ready||!running||voice==null||!net.Measured)return;
        if(probeReady==0){
            probeReady=now;probeSeat=local;originalId=net.Id;
            Debug.Log($"Ready {local} lobby={game.gathering} ping={net.Ping}ms");
            if(probeLeader)File.WriteAllText(ProbePath("invite"),net.Invitation);
            if(probeReturn){
                if(!net.Captain||!game.gathering||beforeFlight.id!=net.Id||beforeFlight.code!=net.Code||
                   Mathf.FloorToInt(game.time)!=beforeFlight.seconds||me.tool!=1||
                   File.ReadAllText(ProbePath("seat"))!=local.ToString()){
                    ProbeEnd(false,$"resume mismatch leader={net.Captain} paused={game.gathering} item={me.tool} t={game.time} expected={beforeFlight.seconds} slot={local}");return;
                }
                Debug.Log("Restored same time, tool, crew seat, party and leadership");
            }
        }
        if(broke&&!restored&&net.Frame!=probeFrame&&net.InputSequence==0){
            if(net.Id!=originalId||local!=probeSeat||me.tool!=1||game.gathering){
                ProbeEnd(false,"lost live session during reconnect");return;
            }
            restored=true;
            Debug.Log("Restored live session and loadout after broken socket");
        }
        if(net.Frame!=probeFrame){
            if(probeNet>0)probeMaxGap=Mathf.Max(probeMaxGap,Mathf.RoundToInt((now-probeNet)*1000));
            probeFrame=net.Frame;if(!game.gathering)probeNet=now;
        }
        if(game.gathering){
            if(!probeAsked&&net.Captain&&(probeReturn||Array.FindAll(game.crew,p=>p!=null).Length==probeCount)&&now-probeReady>.55f){
                if(watchProbe&&!probedLobby)return;
                probeAsked=true;net.Command("start");
            }
            return;
        }
        if(game.Planning&&!probeVoted){
            net.Send(Contract.Command(0,0,0,0,false,-1,Op.Launch));probeVoted=true;
        }
        if(game.Airborne||game.time<=.13f)return;
        if(probeFlight==0){probeFlight=now;probeStep=now;probePoint=me.p;}
        float elapsed=now-probeFlight;
        if(elapsed>19&&!probeCheck){
            ProbeEnd(false,$"field check timeout {me.p}, observer={heardSet}, FM={game.fm.pose} holder={game.fm.owner} dial={game.fm.dial}, op={voice?.ProbeDecoded}, input={me.acceptedInput}");return;
        }
        if(now>=probeStep&&probeLeader&&elapsed>1.0f){
            probeStep=now+.024f;
            TryReceiver(now);
            if(elapsed<2.6f)voice.ProbeSignal(elapsed>1.3f);
        }else if(now>=probeStep){
            probeStep=now+.024f;
            int direction=elapsed<.82f?1:0;
            net.Send(Contract.Command(0,direction,local*60,0,false,me.tool==1?-1:1,Op.None));
            if(watchProbe){
                yaw=elapsed<1?0:Mathf.Min(1,(elapsed-1)*1.8f)*176;
                pitch=3;
                travel.Record(net.InputSequence,Time.unscaledTime,0,direction,local*60,false,false,false,false);
            }
            if(!probeReturn&&elapsed<2.6f)voice.ProbeSignal(elapsed>1.3f);
        }
        probeMoved|=(me.p-probePoint).sqrMagnitude>.19f;
        if(!probeCheck&&ReceiverLanded&&(probeReturn?heardSet==10:heardSet==15)&&elapsed>2.9f&&me.acceptedInput>10&&me.tool==1&&probeMoved&&book.Entries.Count==1&&
           (probeReturn||voice.ProbeVerified(probeCount))){
            probeCheck=true;
            Debug.Log($"Verified movement and item, decoded={voice.ProbeDecoded}");
            if(probeRole=="p"+(probeCount-1))File.WriteAllText(ProbePath("seat"),local.ToString());
            File.WriteAllText(ProbePath(probeRole+".ready"),"ok");
        }
        if(!probeCheck)return;
        if(probeRole=="p"+(probeCount-1)&&Option("-dropLink")=="yes"){
            if(!broke){
                broke=true;probeNet=0;voiceBeforeDrop=voice.ProbeDecoded;net.SimulateBlackout();
                return;
            }
            if(!restored||me.acceptedInput<8)return;
            File.WriteAllText(ProbePath("returned"),"ok");
        }
        if(!probeReturn&&Option("-dropLink")=="yes"&&!File.Exists(ProbePath("returned")))return;
        if(!probeReturn){
            if(Directory.GetFiles(probeDir,"p*.ready").Length!=probeCount)return;
            if(!probeLeader&&(game.crew[0]!=null||net.Leader==0))return;
            if(probeRole=="p"+(probeCount-1)&&(!net.Captain||Array.FindAll(game.crew,p=>p!=null).Length!=1))return;
        }
        if(watchProbe&&(!probedForest||!probedLobby||!receiverShot)){ProbeEnd(false,"missing graphics");return;}
        qaStatus=$"seat={probeSeat} startup={probeReady-probeStart:0.0}s median={net.Ping}ms jitter={net.Jitter}ms fm={heardSet} flightTime={game.fm.air:0.00}s tick={probeFrame} maxGap={probeMaxGap}ms input={me.acceptedInput} opus={voiceBeforeDrop+voice.ProbeDecoded} filters={VoiceOutput.calls} leader={net.Captain}";
        probeExit=true;ExitRun();
    }
}

public sealed partial class CrewVoice
{
    string probeMic,probeMode;
    readonly float[] probeSignal=new float[SpeechCodec.Samples];
    internal int ProbeDecoded{
        get{int n=0;foreach(var line in lines)n+=line.Decoded;return n;}
    }
    internal bool ProbeVerified(int size){
        for(int i=0;i<size;i++)if(i==local?lines[i].Decoded!=0:lines[i].Decoded<15)return false;
        return VoiceOutput.spatialBlocks>0&&VoiceOutput.radioBlocks>0;
    }
    internal void ProbeSignal(bool wide){
        for(int i=0;i<probeSignal.Length;i++)probeSignal[i]=.08f*Mathf.Sin((i+sequence*probeSignal.Length)*.1349f);
        SendFrame(probeSignal,wide,false);
    }
    internal bool ProbeInput(bool down,bool wide,string mode,float now){
        probeMic=Path.Combine(Path.GetDirectoryName(Application.dataPath),"ResinMicSynthetic.exe");
        probeMode=mode;Held(down,wide,now);return Capturing;
    }
}
#endif
