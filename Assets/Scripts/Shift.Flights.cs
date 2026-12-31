using System;
using UnityEngine;
using Flight=FlightBook.Record;

public sealed partial class Shift
{
    FlightBook book;
    QuotaFile soloSlot,crewSlot;
    NorthSession directory;
    string flightId,pass,cachedCode,returnAddress;
    float nextSoloSave,lastSaved,returnUntil,nextDirectory,lastRefresh;
    bool returnToBook,archived,writeFailure,recovering;
    float retryAfter;
    bool snapshotFailure,leavingSolo;
    int connectionTab,page;
    string invitation="";
    bool openParty;
    void OpenSlots(){
        if(Application.isBatchMode)return;
        ReadRouteBook();
        book=new FlightBook(Application.persistentDataPath);
        soloSlot=new QuotaFile(Application.persistentDataPath,false);
        crewSlot=new QuotaFile(Application.persistentDataPath,true);
    }
    void OpenDirectory(bool saves=false,string reason=""){
        Home(reason);
        connectionTab=saves?1:0;page=0;returnToBook=saves;
        Show(ScreenMode.Connect);
        if(!saves)RefreshDirectory();
    }
    void RefreshDirectory(){
        if(directory==null||directory.Error!=null){
            directory?.Dispose();
            directory=new NorthSession();
        }
        directory.Command("list");
        lastRefresh=Time.unscaledTime;nextDirectory=lastRefresh+6;
    }
    void TickDirectory(){
        if(directory==null)return;
        directory.Poll();
        if(directory.Error!=null)return;
        if(Time.unscaledTime>=nextDirectory&&directory.Online&&directory.DirectoryReady)RefreshDirectory();
    }
    void BeginOnline(string method,string code="",Flight record=null){
        // Keep the directory socket. The first request after joining promotes
        // that connection to a game, without another TLS round trip.
        var link=directory?.Error==null?directory:null;
        if(link!=null)directory=null;
        if(method=="join"&&record==null){
            record=book?.ByCode(code);
            // Reclaim this player's seat even when a proxy still holds a stale socket.
            if(record!=null)method="resume";
        }
        string key=record?.pass??(method=="join"&&cachedCode==code&&pass!=null?pass:Guid.NewGuid().ToString("N"));
        InitContract();
        game.fieldOps=false;game.woods.ready=false;Outposts.SyncField(game);
        alias=ResinNet.CleanName(alias);
        pass=key;
        flightId=record?.id;
        net=link??new NorthSession();
        net.Changed=()=>{
            int previous=game.Captain;
            local=net.LocalId;game.Captain=net.Leader;
            cachedCode=net.Code;flightId=net.Id;
            if(previous!=game.Captain&&net.Captain&&running)Feedback("Вы теперь ведущий бригады","bell");
        };
        net.Received=Receive;net.Archive=OnlineSave;
        net.Finished=EndRun;
        Show(ScreenMode.Waiting);
        net.RequestRoom(new NorthSession.Request{
            op=method,code=code,pass=key,name=alias,open=openParty,
            save=method=="resume"?Convert.ToBase64String(record.body):null,
            map=savedRoutes,notes=savedNotes,tips=savedTips
        });
    }
    void OnlineSave(byte[] data){
        if(book==null||archived||string.IsNullOrEmpty(flightId))return;
        book.Store(new Flight(flightId,net.Code,pass,alias,data[1],BitConverter.ToInt32(data,2),
            BitConverter.ToInt32(data,6),data[10],data.AsSpan(11).ToArray()));
        NoteWrite();
    }
    void NoteWrite(){
        lastSaved=Time.realtimeSinceStartup;
        snapshotFailure=false;
    }
    void ResumeRun(Flight record){
        if(record==null||record.ended)return;
        returnToBook=true;
        if(record.Online){BeginOnline("resume",record.code,record);return;}
        InitContract();
        try{
            game.ReadJournal(record.body);game.OnRenewed=SaveQuota;
            if(me==null)throw new System.IO.InvalidDataException();
            flightId=record.id;me.name=ResinNet.CleanName(alias);
            lastCycle=game.cycle;lastSaved=Time.realtimeSinceStartup;
            nextSoloSave=Time.unscaledTime+10;
            Show(ScreenMode.Play);EnterPhase();WorldRestored();
        }catch(Exception){game=null;OpenDirectory(true,"Запись не открылась. Остальные рейсы доступны.");}
    }
    void WorldRestored(){
        UpdateDetail(true,0);Outposts.SyncCage(game);Outposts.SyncField(game);Physics.SyncTransforms();
    }
    void Reconnect(){
        string code=returnAddress;
        var current=book?.ByCode(code);
        if(current!=null)ResumeRun(current);
        else if(!string.IsNullOrEmpty(code))BeginOnline("join",code);
    }
    void RememberRoom(){
        if(client&&net.Ready&&game!=null&&me!=null&&game.live&&!archived){
            returnAddress=net.Code;
            returnUntil=Time.realtimeSinceStartup+Contract.GracePeriod;
        }
    }
    void ExitRun(){
        if(net==null&&book!=null&&running&&game.live&&!archived){
            // The simulation is paused. Keep the world alive until the exact
            // exit snapshot has been committed, even if the drive is slow.
            if(!leavingSolo)leavingSolo=SoloSave();
            return;
        }
        if(net==null||!net.Ready||game==null||!game.live){
            Home();return;
        }
        if(net.Closing)return;
        voice?.StopCapture();
        net.Leave();
    }
    void NetworkTick(){
        if(leavingSolo){
            if(book.Writing)return;
            if(book.Failed(flightId))leavingSolo=false;
            else Home();
            return;
        }
        if(mode==ScreenMode.Connect)TickDirectory();
        if(net==null)return;
        net.Poll();
        if(net.Left){
            if(book?.Writing==true)return;
            Home(book?.Failed(flightId)==true?"Не удалось записать рейс на этом ПК.":"");
            return;
        }
        var reason=net.Error??error;
        if(string.IsNullOrEmpty(reason))return;
        bool waiting=mode==ScreenMode.Waiting;
        if(net.Reason=="finished"&&flightId!=null)book?.Close(flightId);
        // Retry one interrupted round automatically. Never repeat a purchase,
        // create a spare room, or reconnect after Save and exit.
        if(!waiting&&net.Reason=="link"&&!net.Closing&&game?.live==true&&!archived&&
            Time.realtimeSinceStartup>=retryAfter&&book?.Find(flightId) is { Online:true, ended:false } checkpoint){
            retryAfter=Time.realtimeSinceStartup+30;
            ResumeRun(checkpoint);recovering=true;
            return;
        }
        if(waiting)OpenDirectory(returnToBook,reason);else Home(reason);
    }
    void SaveQuota(){
        if(SoloSave())game.bulletin+="    /    Сохраняем рейс";
    }
    bool SoloSave(){
        if(book==null||client||archived||!running||!game.live||string.IsNullOrEmpty(flightId))return false;
        nextSoloSave=Time.unscaledTime+10;
        try{
            var data=game.Journal();
            int phase=game.Planning?1:game.Assessing?4:game.state==Contract.Result.Evacuation?3:2;
            book.Store(new Flight(flightId,"","",me.name,game.day,game.cycle,(int)game.time,phase,data));
            NoteWrite();return true;
        }catch(Exception){snapshotFailure=true;return false;}
    }
    void EndRun(){
        if(archived||string.IsNullOrEmpty(flightId))return;
        archived=true;book?.Close(flightId);
        returnUntil=0;returnAddress=null;
    }
    void FinishQuota(){
        if(!game.live)EndRun();
        else if(!client&&mode!=ScreenMode.Pause&&Time.unscaledTime>=nextSoloSave)SoloSave();
        bool failed=snapshotFailure||book?.Failed(flightId)==true;
        if(failed&&!writeFailure)Feedback("Запись не удалась. Проверьте место на диске.","hurt");
        writeFailure=failed;
    }
    string SaveHint(){
        if(net?.Closing==true||book?.Writing==true)return "Сохраняем рейс…";
        if(snapshotFailure||writeFailure||book?.Failed(flightId)==true)return "Ошибка записи. Освободите место и повторите.";
        if(net?.Stalled==true)return "Ждём ответ сервера…";
        if(lastSaved>0)return "Сохранено на этом ПК    /    "+Mathf.FloorToInt(Time.realtimeSinceStartup-lastSaved)+" с назад";
        return "Автосохранение каждые 10 секунд и при выходе";
    }
    void OnApplicationQuit(){
#if !PINE_WORKER
        SoloSave();book?.Flush();
#endif
    }
}
