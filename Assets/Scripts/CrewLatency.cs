using System;
using UnityEngine;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Transporting;

public struct ResinBeat : IBroadcast { public byte[] message; }

public sealed partial class FishSession
{
    // Time to receive a real reply through both game loops. A host responds on
    // an unreliable channel. Movement, snapshots and voice never wait for it.
    readonly float[] lastBeat=new float[Seats];
    // Each guest attaches its measured median to the next request, for display
    // in the host's roster only. A client's report never affects simulation.
    readonly int[] rosterPing=new int[Seats];
    readonly uint[] rosterSequence=new uint[Seats];
    public int GuestPing(int slot)=>IsHost&&slot>0&&slot<Seats&&peers[slot]!=null&&Now-lastBeat[slot]<3?rosterPing[slot]:0;
    readonly double[] departures=new double[8];
    readonly int[] samples=new int[5];
    readonly int[] sorted=new int[5];
    int measureCount;
    uint pulse,answered;
    double nextBeat,lastAnswer;
    public long Ping {get;private set;}
    public bool Measured=>measureCount!=0&&Time.realtimeSinceStartupAsDouble-lastAnswer<3;
    public string PingText=>Measured?Ping+" мс":"Замер…";
    void Beat(){
        if(IsHost||!Ready||closed)return;
        double now=Time.realtimeSinceStartupAsDouble;
        if(now<nextBeat)return;
        nextBeat=now+.65;
        departures[++pulse%8]=now;
        var request=new byte[6];
        BitConverter.GetBytes(pulse).CopyTo(request,0);
        BitConverter.GetBytes((ushort)(Measured?Math.Min(Ping,5000):0)).CopyTo(request,4);
        manager.ClientManager.Broadcast(new ResinBeat{message=room.Seal(request)},Channel.Unreliable);
    }
    void Answer(NetworkConnection conn,ResinBeat request,Channel channel){
        int i=Slot(conn);
        if(!IsHost||closed||i<1||Now-lastBeat[i]<.24f)return;
        var msg=room.Open(request.message,6);
        if(msg?.Length!=6)return;
        uint serial=BitConverter.ToUInt32(msg,0);
        if(!MovementWire.Later(serial,rosterSequence[i]))return;
        rosterSequence[i]=serial;lastBeat[i]=Now;
        rosterPing[i]=Math.Min(5000,(int)BitConverter.ToUInt16(msg,4));
        manager.ServerManager.Broadcast(conn,new ResinBeat{message=room.Seal(msg)},true,Channel.Unreliable);
    }
    void EchoTime(ResinBeat reply,Channel channel){
        if(IsHost||closed||!Ready)return;
        var decoded=room.Open(reply.message,6);
        if(decoded?.Length!=6)return;
        uint serial=BitConverter.ToUInt32(decoded,0);
        if(!MovementWire.Later(serial,answered)||unchecked(pulse-serial)>=8)return;
        answered=serial;
        lastAnswer=Time.realtimeSinceStartupAsDouble;
        samples[measureCount++%5]=Math.Max(1,(int)Math.Round((lastAnswer-departures[serial%8])*1000));
        int size=Math.Min(5,measureCount);
        Array.Copy(samples,sorted,size);
        Array.Sort(sorted,0,size);
        Ping=sorted[size/2];
    }
}
