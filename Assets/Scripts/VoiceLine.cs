using System;
using UnityEngine;
using V=UnityEngine.Vector3;

// One decoder per speaker. Leave a small reordering window, then let Opus
// conceal a missing frame. A long pause starts a clean decoder and a new queue.
internal sealed class VoiceLine : IDisposable
{
    readonly Transform root;
    readonly SpeechCodec codec=new();
    readonly float[] mono=new float[SpeechCodec.Samples];
    readonly byte[][] pending=new byte[8][];
    AudioSource source;
    VoiceOutput output;
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
    // The test queue is never attached to a Unity object or an output device.
    readonly SpeechQueue testQueue=new();
#endif
    AudioClip carrier;
    ushort next;
    float lastAt=-10,missingSince=-1;
    bool started;
    readonly int slot;
    public int Decoded {get;private set;}
    public int Concealed {get;private set;}
    public float Level {get;private set;}
    public bool Radio {get;private set;}
    public int Talker {get;private set;}=-1;
    public int Creature {get;private set;}=-1;
    public bool Playing=>started&&Time.realtimeSinceStartup-lastAt<.32f;
    public VoiceLine(Transform parent,int channel){
        root=parent;slot=channel;
    }
    void Open(){
        if(source||Application.isBatchMode||PineAudio.Silent)return;
        var go=new GameObject("Голос "+slot);
        go.transform.SetParent(root,false);
        source=go.AddComponent<AudioSource>();
        source.playOnAwake=false;source.loop=true;source.priority=12;
        source.minDistance=3.5f;source.maxDistance=30;
        source.dopplerLevel=0;source.rolloffMode=AudioRolloffMode.Linear;
        source.reverbZoneMix=.13f;
        int rate=Math.Max(16000,AudioSettings.outputSampleRate);
        carrier=AudioClip.Create("Поток речи",rate/10,1,rate,false);
        source.clip=carrier;
        output=go.AddComponent<VoiceOutput>();
    }
    void Decode(byte[] packet){
        if(!codec.Decode(packet,packet==null?0:CrewVoice.Header,mono))return;
        if(packet==null)Concealed++;else Decoded++;
        float peak=0;
        for(int i=0;i<mono.Length;i++)peak=Mathf.Max(peak,Mathf.Abs(mono[i]));
        Level=Mathf.Max(Level*.55f,Mathf.Clamp01(peak*4));
        if(Application.isBatchMode||PineAudio.Silent){
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
            if(VoiceOutput.renderTest){
                testQueue.Write(mono);
                VoiceOutput.MixInMemory(testQueue,Radio,Creature>=0);
            }
#endif
            Array.Clear(mono,0,mono.Length);
            return;
        }
        output.audioQueue.Write(mono);
        Array.Clear(mono,0,mono.Length);
        if(!source.isPlaying)source.Play();
    }
    public void Push(byte[] packet,int member,int creature,bool radio,float time){
        ushort seq=(ushort)(packet[2]|packet[3]<<8);
        if(!started||time-lastAt>.36f||Talker!=member||Creature!=creature||Radio!=radio){
            Clear();Open();started=true;next=seq;
            Radio=radio;Talker=member;Creature=creature;
            if(output){
                output.radio=radio;output.echo=creature>=0;
                source.spatialBlend=radio?0:1;source.volume=0;
            }
        }
        int lag=(short)(seq-next);
        if(lag<0)return;
        if(lag>=pending.Length){
            Array.Clear(pending,0,pending.Length);
            for(int j=0;j<Math.Min(lag,2);j++)Decode(null);
            next=seq;missingSince=-1;
        }
        pending[seq%pending.Length]=packet;lastAt=time;
        Drain(time);
    }
    void Drain(float time){
        for(int i=0;i<pending.Length;i++){
            int index=next%pending.Length;
            if(pending[index]==null){
                bool future=false;
                for(int j=0;j<pending.Length;j++)future|=pending[j]!=null;
                if(!future){missingSince=-1;return;}
                if(missingSince<0)missingSince=time;
                if(time-missingSince<.035f)return;
            }else missingSince=-1;
            Decode(pending[index]);pending[index]=null;next++;
        }
    }
    public void Tick(float now,V at,float gain){
        if(!started)return;
        if(now-lastAt>.68f){Clear();return;}
        Drain(now);
        if(source){
            source.transform.position=at;
            source.volume=gain*(Creature>=0?.87f:1);
        }
        Level=Mathf.MoveTowards(Level,0,Time.unscaledDeltaTime*2.7f);
    }
    public void Clear(){
        started=false;missingSince=-1;Level=0;Talker=Creature=-1;Radio=false;
        if(source)source.Stop();
        if(output)output.audioQueue.Clear();
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        testQueue.Clear();
#endif
        Array.Clear(pending,0,pending.Length);
        Array.Clear(mono,0,mono.Length);
        codec.Dispose();
    }
    public void Dispose(){
        Clear();
        if(source)UnityEngine.Object.Destroy(source.gameObject);
        if(carrier)UnityEngine.Object.Destroy(carrier);
    }
}
