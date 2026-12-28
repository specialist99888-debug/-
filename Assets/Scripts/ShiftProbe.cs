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
    bool micTest,probeOnline;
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
        AudioListener.volume=0;
        VoiceOutput.renderTest=micTest;
        probeRelay=Option("-via")=="relay";
        probeOnline=Option("-via")=="online";
        probeCount=int.Parse(Option("-players"));cycle=Option("-cycle")=="yes";
        alias="Проверка "+probeRole;
        publicEndpoint="127.0.0.1:"+Option("-qaPort");
        relayHost=publicEndpoint;
        if(probeRole=="host"){
            StartContract(probeOnline?4:probeRelay?3:1);
            if(!probeOnline&&!probeRelay&&net!=null){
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
            if(!(probeOnline?CrewAddress.Parse(addr,true,out var entry)&&entry.online:addr.StartsWith((probeRelay?"@":"")+"127.0.0.1:"))){
                ProbeEnd(false,"unexpected probe route");return true;
            }
            if(probeRole=="reject")addr=addr.Substring(0,addr.Length-1)+(addr.EndsWith("A")?"B":"A");
            StartContract(2);
        }
        Application.targetFrameRate=40;
        return true;
    }
    void ProbeEnd(bool ok,string detail){
        if(probeDone)return;
        probeDone=true;
        if(VoiceOutput.renderTest){
            VoiceOutput.renderTest=false;
            detail+=$" muted={AudioListener.volume==0} filters={VoiceOutput.calls} dsp={VoiceOutput.spatialBlocks}/{VoiceOutput.radioBlocks}/{VoiceOutput.mimicBlocks}";
        }
        var result=(ok?"PASS ":"FAIL ")+probeRole+" "+detail;
        Debug.Log(result);
        File.WriteAllText(ProbePath(probeRole+".result"),result);
        Application.Quit(ok?0:3);
    }
    void ProbeTick(){
        if(probeDone)return;
        if(AudioListener.volume!=0||PineAudio.OfflineExport){
            AudioListener.volume=0;ProbeEnd(false,"live sound not allowed in automation");return;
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
        if(now-probeStart>(probeOnline?100:75)){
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
                    if(me.banks!=2||me.flashes!=7){ProbeEnd(false,"rejoin lost supplies");return;}
                }
                if(!client){
                    if(!cycled){
                        for(int i=1;i<N;i++)
                            if(game.crew[i]?.name=="Проверка guest1"&&voice.ProbePermit(i)){
                                game.crew[i].banks=2;game.crew[i].flashes=7;
                                lastSeat=i;cycled=true;File.WriteAllText(ProbePath("permit"),"ready");
                            }
                        return;
                    }
                    if(game.crew[lastSeat]?.name!="Возврат")return;
                    if(game.crew[lastSeat].banks!=2||game.crew[lastSeat].flashes!=7){ProbeEnd(false,"return dropped kit");return;}
                    if(voice.ProbePermit(lastSeat)||voice.Muted(lastSeat)){ProbeEnd(false,"stale preferences");return;}
                    Debug.Log("REJOINED, kit restored, fresh preferences, slot="+lastSeat);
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
            if(action==Op.Attack&&!trigger.Pull(game,local,net.InputSequence,Time.unscaledTime)){
                ProbeEnd(false,"local trigger");return;
            }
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
            if(!client&&net.GuestPing(i)==0||client&&!net.Measured)return;
            if(p.ammo!=11||p.tube!=6||p.reload>0||p.p.z<Contract.Spawn(i).z+.5f||Math.Abs(p.yaw-5*i)>.1f)return;
        }
        if(client){
            int matches=0;
            foreach(var report in reports)if(report.shooter==local&&trigger.Predicted(report))matches++;
            if(matches!=1){ProbeEnd(false,"host volley did not match trigger");return;}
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
        if(watchingInvoice){ProbeInvoice();return;}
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
        if(!sawCall||!sawPair||game.GroundValue!=320||game.paid!=0||m.status!=Contract.Shipment.Credit){
            ProbeEnd(false,$"freight mismatch pair={sawPair} beacon={sawCall} stored={game.GroundValue}");return;
        }
        string flag=ProbePath(probeRole+".delivered");
        if(!File.Exists(flag))File.WriteAllText(flag,"ok");
        if(Directory.GetFiles(probeDir,"*.delivered").Length!=probeCount)return;
        ProbeInvoice();
    }
    bool watchingInvoice,rackSent,scaleSent,departureSent,renewSent;
    void ProbeInvoice(){
        void Stamp(string key){
            var file=ProbePath(probeRole+"."+key);if(!File.Exists(file))File.WriteAllText(file,"ok");
        }
        bool Every(string key)=>Directory.GetFiles(probeDir,"*."+key).Length==probeCount;
        if(!watchingInvoice){
            watchingInvoice=true;
            if(!client){
                game.day=3;game.time=Contract.Length-.01f;
                game.crew[0].move=game.crew[1].move=0;sendAt=0;
            }
        }
        if(game.cycle==2&&game.Planning){
            if(game.GroundValue!=0||game.boardValue!=0||game.Aboard!=probeCount||
               !game.crew[1].shellGun||game.target!=game.Quota(2)||!game.ReadNote(3)){
                ProbeEnd(false,"incorrect new contract");return;
            }
            Stamp("renewed");if(!Every("renewed"))return;
            if(!client&&Directory.GetFiles(probeDir,"guest*.result").Length<probeCount-1)return;
            ProbeEnd(true,$"seat={local} crew={probeCount} frames={net.Frame} size={net.LastFrameBytes} shots={reports.Count} blockedUpdates={blockedTicks} {voice.ProbeDetails} ping={net.Ping}ms guest1={net.GuestPing(1)}ms tandem={sawPair} beacon={sawCall} stored=320 delivered=true quota2={game.target}");
            return;
        }
        if(!game.live){ProbeEnd(false,"invoice failed "+game.state);return;}
        void Act(Op op,float heading=180){
            if(client)net.Send(0,Contract.Command(0,0,heading,15,false,-1,op));
            else game.InputFor(0,0,0,heading,15,false,-1,op);
        }
        if(game.Assessing){
            if(game.passengers!=probeCount||game.serviceBonus!=game.SigningBonus||game.boardCount!=2||game.boardValue!=game.target){
                ProbeEnd(false,"incorrect flight bill");return;
            }
            Stamp("invoice");if(!Every("invoice"))return;
            if(!renewSent){renewSent=true;Act(Op.Renew);}
            return;
        }
        if(!game.Landed)return;
        void Position(int i,Vector3 pt,float yaw){
            var p=game.crew[i];bodies[i].enabled=false;
            p.p=pt;p.move=p.strafe=p.fall=p.speed=0;p.yaw=yaw;p.pitch=15;
            bodies[i].transform.position=pt;bodies[i].enabled=true;
        }
        if(!client&&!rackSent){
            rackSent=true;
            ship.localPosition=Vector3.zero;Active(ship,true);Active(holdDoor,false);Active(shipRamp,true);
            game.looted|=8;
            for(int j=0;j<probeCount;j++)Position(j,Contract.DeckSeat(j),180);
            Position(1,Contract.Shed+new Vector3(1.86f,.08f,0),-90);
            Physics.SyncTransforms();
            var leader=game.crew[0];leader.cargo=1;leader.load[2]=1;leader.haul=game.target-320;
            Act(Op.Use);sendAt=0;return;
        }
        if(local==1&&!rackSent&&Contract.AtShed(me)){
            rackSent=true;Act(Op.Use,-90);return;
        }
        if(game.MovingValue==320){
            Stamp("carried");
            if(!client&&!scaleSent&&Every("carried")){
                scaleSent=true;Position(1,Contract.DeckSeat(1),180);Physics.SyncTransforms();
                sendAt=0;
            }
            if(local==1&&!scaleSent&&game.CanStow(1)){
                scaleSent=true;Act(Op.Use);Act(Op.Use);
            }
            return;
        }
        if(!game.CanBoard||!game.Signed)return;
        if(game.boardCount!=2||game.GroundValue!=0||game.boardValue!=game.target){ProbeEnd(false,"duplicate delivery");return;}
        Stamp("weighted");if(!Every("weighted"))return;
        if(!departureSent){departureSent=true;Act(Op.Launch);}
    }
}
public sealed partial class Contract
{
    internal void ProbeMimic(){
        if(Airborne||state!=Result.Live)return;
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
