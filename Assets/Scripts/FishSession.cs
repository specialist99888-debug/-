using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using FishNet.Transporting.Tugboat;
using UnityEngine;

// A dedicated FishNet server in the host process. Local player zero is simulated
// directly. Other seats are granted to authenticated connections, not client IDs.
public sealed partial class FishSession : IDisposable
{
    const int Seats=Contract.Limit;
    readonly NetworkConnection[] peers=new NetworkConnection[Seats];
    readonly string[] names=new string[Seats];
    readonly Guid[] travellers=new Guid[Seats];
    public Guid Traveller(int id)=>travellers[id];
    readonly float[] activeAt=new float[Seats], window=new float[Seats];
    readonly int[] moves=new int[Seats],talk=new int[Seats];
    readonly Dictionary<int,float> waiting=new();
    readonly List<int> timedOut=new();
    public Action<int,string> Connected;
    public Action<int> Disconnected;
    public Action<int,byte[]> Received,Heard;
    public bool IsHost {get;private set;}
    public int LocalId {get;private set;}=-1;
    public bool Ready {get;private set;}
    public string Error {get;private set;}
    public string Invitation {get;private set;}="";
    public string Endpoint {get;private set;}="";
    public uint InputSequence{get;private set;}
    public int LastFrameBytes {get;private set;}
    public uint Frame=>frame;
    public bool HasGuests {get{for(int i=1;i<Seats;i++)if(peers[i]?.IsAuthenticated==true)return true;return false;}}
    GameObject owner;
    NetworkManager manager;
    FishGate gate;
    Tugboat tug;
    RoomEnvelope room;
    float deadline,lastFrame;
    uint frame;
    InternetRoom internet;
    bool closed,joinedLocalBridge,roomOpened;
    public bool Online=>internet!=null;
    public bool Opening=>Online&&internet.Port==0;
    public bool Reconnecting=>Opening&&roomOpened;
    string alias;
    static float Now=>Time.realtimeSinceStartup;
    void Fail(string reason){if(!closed&&string.IsNullOrEmpty(Error))Error=reason;}

    bool Open(CrewAddress address,string user,bool host){
        try{
            IsHost=host;LocalId=host?0:-1;alias=ResinNet.CleanName(user);
            room=new RoomEnvelope(address.code);
            owner=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Brigade"));
            gate=owner.GetComponent<FishGate>();
            gate.room=room;gate.alias=alias;gate.traveller=travellers[0];gate.Reserve=Reserve;gate.Reject=Fail;
            tug=owner.GetComponent<Tugboat>();
            manager=owner.GetComponent<NetworkManager>();
            owner.SetActive(true);
            if(!manager.Initialized)throw new InvalidOperationException("FishNet не инициализирован.");
            var server=manager.ServerManager;var client=manager.ClientManager;
            server.SetStartOnHeadless(false);
            server.SetFrameRate(100);client.SetFrameRate(100);
            manager.TimeManager.SetTickRate(60);
            tug.SetMaximumClients(8);
            server.OnServerConnectionState+=ServerState;
            server.OnRemoteConnectionState+=RemoteState;
            server.OnAuthenticationResult+=Authenticated;
            client.OnClientConnectionState+=ClientState;
            server.RegisterBroadcast<ResinInput>(Input);
            server.RegisterBroadcast<ResinBeat>(Answer);
            client.RegisterBroadcast<ResinBeat>(EchoTime);
            server.RegisterBroadcast<ResinSpeech>(MicrophoneInput);
            client.RegisterBroadcast<ResinSpeech>(Hear);
            client.RegisterBroadcast<ResinSeat>(SeatAssigned);
            client.RegisterBroadcast<ResinFrame>(Snapshot);
            client.RegisterBroadcast<ResinNotice>(Notice);
            deadline=Now+16;
            string dest=address.host;
            ushort port=address.port;
            Endpoint=(address.viaRelay?"@":"")+dest+":"+port;
            Invitation=Endpoint+"#"+room.Name;
            if(address.online){
                Endpoint="Интернет";
                Invitation=CrewAddress.OnlinePrefix+room.Name;
                if(host){
                    using var socket=Pipe();
                    port=(ushort)((System.Net.IPEndPoint)socket.LocalEndPoint).Port;
                }
                else port=0;
                deadline=Now+33;
                internet=new InternetRoom(Application.streamingAssetsPath,port,room.Name);
            }
            if(address.viaRelay){
                if(!Bridge(host,address,room.Route,ref dest,ref port))return false;
            }
            if(host){
                tug.SetServerBindAddress(Application.isBatchMode||address.online||address.viaRelay?"127.0.0.1":"0.0.0.0",IPAddressType.IPv4);
                if(!server.StartConnection(port)){Fail("Не удалось открыть UDP-порт "+port);return false;}
            }else if(!address.online&&!client.StartConnection(dest,port)){Fail("Не удалось открыть подключение.");return false;}
            return true;
        }catch(Exception e){
            Debug.LogError("FishNet     "+e.GetType().Name+" "+e.Message);
            Fail("Сетевой модуль не запустился. Проверьте комплектность сборки.");return false;
        }
    }

    public bool HostInternet(string name)=>Open(CrewAddress.Internet(),name,true);
    public bool Host(string name,string address=null){
        if(string.IsNullOrWhiteSpace(address))address=Application.isBatchMode?"127.0.0.1":ResinNet.LocalIP();
        if(!CrewAddress.Parse(address,false,out var entry)){Fail("Укажите адрес и UDP-порт ведущего.");return false;}
        return Open(entry,name,true);
    }
    public bool Join(string invitation,string name,Guid returnId=default){
        if(!CrewAddress.Parse(invitation,true,out var entry)){
            Fail("Вставьте код BR17 или полное приглашение ведущего.");return false;
        }
        travellers[0]=returnId==Guid.Empty?Guid.NewGuid():returnId;
        return Open(entry,name,false);
    }

    int Reserve(NetworkConnection conn,string name,uint ticket,Guid returnId){
        for(int i=1;i<Seats;i++)if(peers[i]!=null&&travellers[i]==returnId)return -2;
        if(!RelayAdmission(ticket))return -1;
        for(int i=1;i<Seats;i++)if(peers[i]==null){
            travellers[i]=returnId;admissions[i]=ticket;
            peers[i]=conn;names[i]=name;activeAt[i]=window[i]=Now;
            moves[i]=talk[i]=rosterPing[i]=0;rosterSequence[i]=0;lastBeat[i]=0;return i;
        }
        return -1;
    }
    int Slot(NetworkConnection conn){
        for(int i=1;i<Seats;i++)if(ReferenceEquals(peers[i],conn))return i;
        return -1;
    }
    void Authenticated(NetworkConnection conn,bool ok){
        if(!IsHost||closed||!ok)return;
        waiting.Remove(conn.ClientId);
        int i=Slot(conn);
        if(i<1){conn.Disconnect(false);return;}
        manager.ServerManager.Broadcast(conn,new ResinSeat{id=(byte)i});
        Connected?.Invoke(i,names[i]);
    }
    void ServerState(ServerConnectionStateArgs args){
        if(!IsHost||closed)return;
        if(args.ConnectionState==LocalConnectionState.Started)Ready=true;
        if(args.ConnectionState==LocalConnectionState.Stopped)Fail("Сервер остановлен. Проверьте, свободен ли порт.");
    }
    void ClientState(ClientConnectionStateArgs args){
        if(IsHost||closed)return;
        if(args.ConnectionState==LocalConnectionState.Stopped)
            Fail(Ready?"Ведущий отключился.":"Нет ответа от ведущего. Проверьте адрес и UDP-порт.");
    }
    void RemoteState(NetworkConnection conn,RemoteConnectionStateArgs args){
        if(closed||!IsHost)return;
        if(args.ConnectionState==RemoteConnectionState.Started){
            waiting[args.ConnectionId]=Now+9;return;
        }
        waiting.Remove(args.ConnectionId);gate.Forget(args.ConnectionId);
        int i=Slot(conn);
        if(i>0){
            peers[i]=null;admissions[i]=0;names[i]=null;Disconnected?.Invoke(i);travellers[i]=Guid.Empty;
        }
    }
    void SeatAssigned(ResinSeat seat,Channel channel){
        if(closed||Ready)return;
        if(seat.reason!=0||seat.id<1||seat.id>=Seats){
            Fail(seat.reason switch{1=>"У ведущего другая версия игры.",3=>"Бригада уже заполнена.",4=>"Прежнее подключение ещё активно. Повторите через несколько секунд.",_=>"Неверное приглашение. Запросите новый код у ведущего."});return;
        }
        Ready=true;LocalId=seat.id;lastFrame=Now;Connected?.Invoke(LocalId,alias);
    }
    bool Permit(int slot,bool voice){
        if(slot<1||closed)return false;
        if(Now-window[slot]>=1){window[slot]=Now;moves[slot]=talk[slot]=0;}
        return voice?++talk[slot]<=70:++moves[slot]<=115;
    }
    void Input(NetworkConnection conn,ResinInput input,Channel channel){
        int i=Slot(conn);if(!Permit(i,false))return;
        var data=room.Open(input.message,MovementWire.Bytes);
        if(data?.Length!=MovementWire.Bytes||MovementWire.Event(data)!=(channel==Channel.Reliable))return;
        activeAt[i]=Now;Received?.Invoke(i,data);
    }
    void MicrophoneInput(NetworkConnection conn,ResinSpeech voice,Channel channel){
        int i=Slot(conn);if(!Permit(i,true))return;
        var data=room.Open(voice.message,352);if(data==null)return;
        Heard?.Invoke(i,data);
    }
    void Hear(ResinSpeech voice,Channel channel){
        if(!Ready||closed)return;
        var data=room.Open(voice.message,352);if(data!=null)Heard?.Invoke(0,data);
    }
    void Snapshot(ResinFrame state,Channel channel){
        if(!Ready||closed)return;
        if(RoomEnvelope.Expand(room.Open(state.message,8192),ref frame,out byte[] world)){
            lastFrame=Now;LastFrameBytes=state.message.Length;Received?.Invoke(0,world);
        }
    }
    void Notice(ResinNotice note,Channel channel){
        if(!Ready||closed)return;
        byte[] data=room.Open(note.message,2048);
        if(data!=null&&data[0]!=1)Received?.Invoke(0,data);
    }

    public void Send(int id,byte[] payload){
        if(!Ready||closed||payload==null||payload.Length==0)return;
        if(!IsHost){
            if(payload.Length==11){
                var frame=MovementWire.Wrap(payload,++InputSequence);
                var channel=MovementWire.Event(payload)?Channel.Reliable:Channel.Unreliable;
                manager.ClientManager.Broadcast(new ResinInput{message=room.Seal(frame)},channel);
            }
            return;
        }
        if(id<=0||id>=Seats||peers[id]?.IsAuthenticated!=true)return;
        manager.ServerManager.Broadcast(peers[id],new ResinNotice{message=room.Seal(payload)});
    }
    public void Broadcast(byte[] data){
        if(!Ready||!IsHost||closed||!HasGuests||data==null||data.Length==0)return;
        if(data[0]==1){
            var packet=room.Seal(RoomEnvelope.Compress(++frame,data));LastFrameBytes=packet.Length;
            var ch=packet.Length<=1080?Channel.Unreliable:Channel.Reliable;
            var state=new ResinFrame{message=packet};
            for(int i=1;i<Seats;i++)if(peers[i]?.IsAuthenticated==true)
                manager.ServerManager.Broadcast(peers[i],state,true,ch);
        }else{
            var notice=new ResinNotice{message=room.Seal(data)};
            for(int i=1;i<Seats;i++)if(peers[i]?.IsAuthenticated==true)
                manager.ServerManager.Broadcast(peers[i],notice);
        }
    }
    public void Speak(byte[] data,int except=-1,bool reliable=false,int audience=-1){
        if(!Ready||closed||data==null||data.Length>352)return;
        var speech=new ResinSpeech{message=room.Seal(data)};
        var ch=reliable?Channel.Reliable:Channel.Unreliable;
        if(!IsHost){manager.ClientManager.Broadcast(speech,ch);return;}
        for(int i=1;i<Seats;i++)if(i!=except&&(audience&(1<<i))!=0&&peers[i]?.IsAuthenticated==true)
            manager.ServerManager.Broadcast(peers[i],speech,true,ch);
    }
    public void Poll(){
        if(closed)return;
        if(internet!=null){
            if(internet.Failed){Fail(internet.Failure);return;}
            ushort port=internet.Port;
            if(port!=0){
                roomOpened=true;
                if(!IsHost&&!joinedLocalBridge){
                    joinedLocalBridge=true;deadline=Now+12;
                    if(!manager.ClientManager.StartConnection("127.0.0.1",port)){Fail("Ошибка сетевого подключения к комнате.");return;}
                }
            }else if(!roomOpened&&Now>deadline){Fail("Нет ответа от комнаты. Проверьте интернет или выберите LAN.");return;}
        }
        if(!Ready&&Now>deadline)Fail("Время ожидания истекло. Проверьте приглашение.");
        if(!IsHost&&Ready&&Now-lastFrame>13)Fail("Слишком долго нет данных от ведущего.");
        if(IsHost&&Ready){
            timedOut.Clear();
            foreach(var pair in waiting)if(Now>pair.Value)timedOut.Add(pair.Key);
            foreach(int id in timedOut){
                waiting.Remove(id);
                if(manager.ServerManager.Clients.TryGetValue(id,out var conn))conn.Disconnect(true);
            }
            // Drop stuck inputs promptly if the remote game stalls.
            for(int i=1;i<Seats;i++)if(peers[i]!=null&&Now-activeAt[i]>.66f){
                activeAt[i]=Now;
                Stalled?.Invoke(i);
            }
        }
        PollBridge();Beat();
    }
    public Action<int> Stalled;
    public void Dispose(){
        if(closed)return;
        closed=true;Ready=false;
        if(manager&&manager.Initialized){
            var server=manager.ServerManager;var client=manager.ClientManager;
            server.OnServerConnectionState-=ServerState;server.OnRemoteConnectionState-=RemoteState;
            server.OnAuthenticationResult-=Authenticated;client.OnClientConnectionState-=ClientState;
            if(client.Started||!IsHost)client.StopConnection();
            if(server.Started||IsHost)server.StopConnection(true);
        }
        if(owner)UnityEngine.Object.Destroy(owner);
        if(gate){gate.room=null;gate.Reserve=null;gate.Reject=null;}
        internet?.Dispose();internet=null;room?.Dispose();CloseBridge();
        Received=null;Heard=null;Disconnected=null;Connected=null;Stalled=null;
    }
}
