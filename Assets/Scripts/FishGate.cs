using System;
using System.Collections.Generic;
using System.Text;
using FishNet.Authenticating;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

// These are FishNet broadcasts, serialized by the FishNet weaver.
public struct ResinChallenge : IBroadcast { public byte revision;public byte[] challenge; }
public struct ResinLogin : IBroadcast { public byte revision;public byte[] proof; }
public struct ResinSeat : IBroadcast { public byte id,reason; }
public struct ResinInput : IBroadcast { public byte[] message; }
public struct ResinNotice : IBroadcast { public byte[] message; }
public struct ResinFrame : IBroadcast { public byte[] message; }
public struct ResinSpeech : IBroadcast { public byte[] message; }

// The connection is kept outside the game until FishNet authentication succeeds.
public sealed class FishGate : Authenticator
{
    const byte Revision=10;
    internal uint ticket;
    internal Guid traveller;
    internal RoomEnvelope room;
    internal string alias;
    internal Func<NetworkConnection,string,uint,Guid,int> Reserve;
    internal Action<string> Reject;
    readonly Dictionary<int,byte[]> challenges=new();
    public override event Action<NetworkConnection,bool> OnAuthenticationResult;
    public override void InitializeOnce(NetworkManager manager){
        base.InitializeOnce(manager);
        manager.ServerManager.RegisterBroadcast<ResinLogin>(Respond,false);
        manager.ClientManager.RegisterBroadcast<ResinChallenge>(Identify);
    }
    public override void OnRemoteConnection(NetworkConnection connection){
        byte[] nonce=RoomEnvelope.Random(24);
        challenges[connection.ClientId]=nonce;
        NetworkManager.ServerManager.Broadcast(connection,new ResinChallenge{revision=Revision,challenge=nonce},false);
    }
    internal void Forget(int id)=>challenges.Remove(id);
    void Identify(ResinChallenge hello,Channel channel){
        if(room==null)return;
        if(hello.revision!=Revision||hello.challenge?.Length!=24){Reject?.Invoke("У ведущего другая версия игры.");return;}
        byte[] user=Encoding.UTF8.GetBytes(alias);
        byte[] response=new byte[44+user.Length];
        Buffer.BlockCopy(hello.challenge,0,response,0,24);
        Buffer.BlockCopy(BitConverter.GetBytes(ticket),0,response,24,4);
        Buffer.BlockCopy(traveller.ToByteArray(),0,response,28,16);
        Buffer.BlockCopy(user,0,response,44,user.Length);
        NetworkManager.ClientManager.Broadcast(new ResinLogin{revision=Revision,proof=room.Seal(response)});
    }
    void Respond(NetworkConnection conn,ResinLogin login,Channel channel){
        if(room==null||conn.IsAuthenticated||!challenges.TryGetValue(conn.ClientId,out byte[] challenge))return;
        challenges.Remove(conn.ClientId);
        byte reason=0;
        var response=room.Open(login.proof,128);
        if(login.revision!=Revision)reason=1;
        else if(response==null||response.Length<=44)reason=2;
        else{
            for(int i=0;i<24;i++)if(response[i]!=challenge[i])reason=2;
            if(reason==0){
                string name=ResinNet.CleanName(Encoding.UTF8.GetString(response,44,response.Length-44));
                var returnId=new Guid(response.AsSpan(28,16));
                if(returnId==Guid.Empty||Reserve==null)reason=2;
                else{
                    int seat=Reserve(conn,name,BitConverter.ToUInt32(response,24),returnId);
                    if(seat<=0)reason=(byte)(seat==-2?4:3);
                }
            }
        }
        if(reason!=0)NetworkManager.ServerManager.Broadcast(conn,new ResinSeat{reason=reason},false);
        OnAuthenticationResult?.Invoke(conn,reason==0);
    }
}
