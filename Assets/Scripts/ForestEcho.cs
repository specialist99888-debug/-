using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CrewVoice
{
    // Only the host keeps a short, explicitly permitted excerpt. Store the Opus
    // packets verbatim. Start at a pause and expire even when nobody disconnects.
    sealed class Phrase
    {
        const int Capacity=160;
        readonly byte[][] data=new byte[Capacity][];
        int start;
        public int Count {get;private set;}
        public float Last {get;private set;}
        ushort last;
        public void Add(byte[] packet,float time){
            ushort seq=(ushort)(packet[2]|packet[3]<<8);
            if(time-Last>.47f){Clear();}
            if(Count>0&&(short)(seq-last)<=0)return;
            last=seq;Last=time;
            if(Count==Capacity){
                Erase(start);start=(start+1)%Capacity;Count--;
            }
            data[(start+Count++)%Capacity]=(byte[])packet.Clone();
        }
        public bool Usable(float now)=>Count>=19&&now-Last>=.7f&&now-Last<45;
        public byte[] Take(int index)=>data[(start+index)%Capacity];
        void Erase(int index){
            var packet=data[index];
            if(packet!=null)Array.Clear(packet,0,packet.Length);
            data[index]=null;
        }
        public void Clear(){
            for(int i=0;i<Count;i++)Erase((start+i)%Capacity);
            Count=start=0;
        }
    }
    readonly Phrase[] history=new Phrase[N];
    readonly bool[] permit=new bool[N];
    readonly float[] sighted=new float[N];
    int mimic=-1,stolen=-1,read;
    float echoDue,cooldown;
    ushort echoSequence;
    public bool Echoing=>echo.Playing;
    public bool CanRepeat=>permitted;
    bool permitted;
    public void PermitEcho(bool on){
        permitted=on;
        if(!on)Erase(local);
        if(net.IsHost)permit[local]=on;
        else net.Speak(new byte[]{Permission,(byte)local,(byte)(on?1:0)},reliable:true);
    }
    void Erase(int id){
        history[id].Clear();
        permit[id]=false;
        if(stolen==id)stolen=mimic=-1;
        if(echo.Talker==id)echo.Clear();
        if(net.IsHost)net.Speak(new byte[]{Permission,(byte)id,0},reliable:true);
    }
    void Imitate(float now){
        for(int i=0;i<N;i++){
            if(history[i].Count>0&&now-history[i].Last>=45)history[i].Clear();
            if(!world.MimicPosition(i,out var mouth)){sighted[i]=0;continue;}
            if(sighted[i]==0)sighted[i]=now;
            if(mimic>=0||now<cooldown||now-sighted[i]<1.35f||Audience(mouth,false)==0)continue;
            int first=(i+1)%N;
            for(int j=0;j<N;j++){
                int speaker=(first+j)%N;
                if(!permit[speaker]||world.crew[speaker]==null||!history[speaker].Usable(now))continue;
                mimic=i;stolen=speaker;read=0;echoDue=now;cooldown=now+12.7f;
                break;
            }
        }
        if(mimic<0)return;
        var phrase=history[stolen];
        if(!world.MimicPosition(mimic,out var pos)||!permit[stolen]||read>=phrase.Count){
            phrase.Clear();stolen=mimic=-1;return;
        }
        if(now-echoDue>.15f)echoDue=now;
        int listeners=Audience(pos,false);
        while(read<phrase.Count&&echoDue<=now){
            var packet=(byte[])phrase.Take(read++).Clone();
            packet[0]=Echo;packet[2]=(byte)echoSequence;packet[3]=(byte)(echoSequence++>>8);
            packet[4]=(byte)mimic;
            net.Speak(packet,audience:listeners);
            if((listeners&1)!=0&&!muted[stolen])echo.Push(packet,stolen,mimic,false,now);
            echoDue+=.020f;
        }
    }
}
