using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CrewVoice : IDisposable
{
    const int N=Contract.Limit;
    const byte Live=10,Permission=11,Echo=12;
    internal const int Header=5;
    readonly FishSession net;
    readonly Contract world;
    readonly bool[] muted=new bool[N];
    readonly VoiceLine[] lines=new VoiceLine[N];
    readonly VoiceLine echo;
    readonly SpeechCodec codec=new();
    readonly byte[] encoded=new byte[SpeechCodec.Max];
    readonly string[] roster=new string[N];
    ushort sequence;
    int local=>net.LocalId;
    bool broken,closed;
    public string Problem {get;private set;}="";
    public float Mix=.86f;
    public float Level(int i)=>i==local?meter:lines[i].Level;
    public bool Speaking(int i)=>i==local?Capturing:lines[i].Playing;
    public bool Radio(int i)=>i==local?radio:lines[i].Radio;
    public bool Muted(int i)=>muted[i];
    public void Mute(int i){
        muted[i]=!muted[i];lines[i].Clear();
        if(echo.Talker==i)echo.Clear();
    }
    public CrewVoice(FishSession connection,Contract game,Transform root){
        net=connection;world=game;
        for(int i=0;i<N;i++){lines[i]=new VoiceLine(root,i);history[i]=new Phrase();}
        echo=new VoiceLine(root,N);
        net.Heard=Receive;
    }
    void Unavailable(){
        broken=true;StopCapture();
        Problem="Недоступен модуль Opus. Проверьте комплектность игры.";
    }
    int Audience(V point,bool radio){
        int result=0;
        for(int i=0;i<N;i++){
            var p=world.crew[i];
            if(p!=null&&(radio||world.gathering||(point-p.p).sqrMagnitude<30*30))result|=1<<i;
        }
        return result;
    }
    void Route(int i,byte[] packet,float now){
        packet[1]=(byte)i;
        bool global=(packet[4]&1)!=0;
        if(permit[i]&&(packet[4]&2)!=0&&stolen!=i&&world.live&&!world.gathering)
            history[i].Add(packet,now);
        int listeners=Audience(world.crew[i].p,global);
        net.Speak(packet,i,audience:listeners);
        if(i!=local&&(listeners&1)!=0&&!muted[i]&&!broken)
            lines[i].Push(packet,i,-1,global||world.gathering,now);
    }
    void Receive(int sender,byte[] packet){
        if(closed||packet==null||packet.Length<3||local<0)return;
        int i=net.IsHost?sender:packet[1];
        if((uint)i>=N)return;
        if(packet[0]==Permission){
            if(packet.Length!=3)return;
            if(packet[2]==0)Erase(i);
            else if(net.IsHost&&packet[2]==1&&world.crew[i]!=null)permit[i]=true;
            return;
        }
        if(!world.live||packet.Length<=Header||packet.Length>Header+SpeechCodec.Max||world.crew[i]==null)return;
        float now=Time.realtimeSinceStartup;
        try{
            if(packet[0]==Live&&packet[4]<=3){
                if(net.IsHost)Route(i,packet,now);
                else if(!muted[i]&&i!=local&&!broken)lines[i].Push(packet,i,-1,(packet[4]&1)!=0||world.gathering,now);
            }
            if(packet[0]==Echo&&!net.IsHost&&!broken&&!muted[i]&&(local!=i||permitted)&&
                world.MimicPosition(packet[4],out _))echo.Push(packet,i,packet[4],false,now);
        }catch(Exception e)when(CodecError(e)){Unavailable();}
    }
    static bool CodecError(Exception e)=>e is DllNotFoundException||e is EntryPointNotFoundException||e is BadImageFormatException||e is InvalidOperationException;
    void SendFrame(float[] mono,bool global,bool voiced){
        int count=codec.Encode(mono,encoded);
        if(count==0||local<0)return;
        byte[] packet=new byte[Header+count];
        packet[0]=Live;packet[1]=(byte)local;packet[2]=(byte)sequence;packet[3]=(byte)(sequence++>>8);
        packet[4]=(byte)((global?1:0)+(permitted&&voiced?2:0));
        Buffer.BlockCopy(encoded,0,packet,Header,count);
        Array.Clear(encoded,0,count);
        if(net.IsHost)Route(local,packet,Time.realtimeSinceStartup);
        else net.Speak(packet);
    }
    public void Left(int slot){
        Erase(slot);lines[slot].Clear();muted[slot]=false;roster[slot]=null;
    }
    public void Tick(bool controls){
        if(!net.Ready||local<0||world.crew[local]==null){
            if(mic!=null||Selecting)StopCapture();
            return;
        }
        float now=Time.realtimeSinceStartup;
        try{
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
            if(probeMic==null)
#endif
            Capture(controls&&world.live&&Application.isFocused&&!Application.isBatchMode,now);
            for(int i=0;i<N;i++){
                var p=world.crew[i];
                if(roster[i]!=null&&roster[i]!=p?.name)Left(i);
                roster[i]=p?.name;
                if(p!=null)lines[i].Tick(now,p.p+V.up*1.52f,Mix);
            }
            if(net.IsHost&&!world.gathering&&world.live)Imitate(now);
            if(echo.Creature>=0){
                if(world.MimicPosition(echo.Creature,out var at))echo.Tick(now,at,Mix);
                else echo.Clear();
            }
        }catch(Exception e)when(CodecError(e)){Unavailable();}
    }
    public void Dispose(){
        if(closed)return;
        closed=true;net.Heard=null;StopCapture();codec.Dispose();echo.Dispose();
        for(int i=0;i<N;i++){history[i].Clear();lines[i].Dispose();}
    }
}
