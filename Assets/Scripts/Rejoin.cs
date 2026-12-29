using System;
using UnityEngine;

// A seat can be reused by a different connection. Live equipment belongs to
// a single, temporary visitor identity, never to the seat number or nickname.
public sealed partial class Contract
{
    public const float GracePeriod=180;
    struct Absent
    {
        public Guid key;
        public Crew worker;
        public float seconds;
    }
    readonly Absent[] absent=new Absent[Limit*2];

    public void Depart(int seat,Guid key)
    {
        if(seat<=0||seat>=Limit||crew[seat]==null)return;
        var worker=crew[seat];
        bool keep=key!=Guid.Empty&&live;
        Remove(seat);
        if(!keep)return;
        // A dropped input may never release its key. Neither a former aim
        // nor a pending job nor a voice preference can cross the reconnect.
        worker.acceptedInput=worker.acceptedEvent=0;
        worker.strafe=worker.move=worker.speed=worker.progress=worker.fall=0;
        worker.recall=worker.callDelay=worker.signal=worker.reload=worker.actionTime=0;
        worker.task=-1;worker.stroke=SwingKind.Rest;worker.action=Gesture.Idle;worker.callPoint=Vector3.zero;
        worker.aimHeld=worker.scoped=worker.holding=worker.sprint=worker.cycling=worker.device=worker.beam=false;
        int free=0;
        for(int i=0;i<absent.Length;i++){
            if(absent[i].key==key||absent[i].worker==null){free=i;break;}
            if(absent[i].seconds<absent[free].seconds)free=i;
        }
        absent[free]=new Absent{key=key,worker=worker,seconds=GracePeriod};
        if(!gathering)News(worker.name+" потерял связь    /    Возврат в течение 3 минут","click");
    }

    public bool Arrive(int seat,string name,Guid key)
    {
        if(seat<=0||seat>=Limit||crew[seat]!=null)return false;
        for(int i=0;i<absent.Length;i++){
            var entry=absent[i];
            if(entry.worker==null||entry.seconds<=0||entry.key!=key)continue;
            absent[i]=default;
            var worker=entry.worker;
            if(gathering)worker.p=Spawn(seat);
            JoinSeat(seat,name,worker);
            if(!gathering){
                News(name+" снова на связи","bell");
                Tell(seat,"Вещи и место вылазки восстановлены","cloth");
            }
            return true;
        }
        Add(seat,name);
        return false;
    }

    // Apply each dawn once, including the final one where the day number
    // stays at three. Reconnecting on the airship cannot refill supplies.
    void RestockCrew()
    {
        static void Restock(Crew worker)
        {
            if(worker==null)return;
            worker.down=worker.recall=0;worker.recalled=worker.holding=false;
            worker.hp=Mathf.Min(100,worker.hp+38);
            worker.charge=100;Refill(worker,0,0,2);
        }
        foreach(var p in crew)Restock(p);
        foreach(var entry in absent)Restock(entry.worker);
    }
    void ClearAbsentees()=>Array.Clear(absent,0,absent.Length);
    void UpdateAbsentees(float dt)
    {
        for(int i=0;i<absent.Length;i++){
            var p=absent[i].worker;if(p==null)continue;
            if((absent[i].seconds-=dt)<=0){absent[i]=default;continue;}
            p.cool=Mathf.Max(0,p.cool-dt);p.blind=Mathf.Max(0,p.blind-dt);
            p.cold=Mathf.Max(0,p.cold-dt);p.panic=Mathf.Max(0,p.panic-dt);
            p.receiver=Mathf.Max(0,p.receiver-dt);
        }
    }
}

public sealed partial class Shift
{
    // Do not put an invitation, a visitor key, or microphone permission in
    // PlayerPrefs. Changing rooms or exiting the player starts a fresh visit.
    Guid visitor;
    string visitRoom,returnAddress;
    float returnUntil;
    Guid VisitKey(){
        if(!CrewAddress.Parse(addr,true,out var entry))return Guid.Empty;
        if(!string.Equals(visitRoom,entry.code,StringComparison.Ordinal)){
            visitRoom=entry.code;visitor=Guid.NewGuid();returnUntil=0;returnAddress=null;
        }
        return visitor;
    }
    void RememberRoom(){
        if(client&&net.Ready&&game!=null&&me!=null&&game.live){
            returnAddress=addr;
            returnUntil=Time.realtimeSinceStartup+Contract.GracePeriod;
        }
    }
    bool ReturnButton(float x,float y){
        float left=returnUntil-Time.realtimeSinceStartup;
        if(left<=0||string.IsNullOrEmpty(returnAddress))return false;
        RectFill(x,y,395,124,Ink,6);
        Label(x+17,y+8,361,34,"Потеряли связь с бригадой?",18,Snow);
        if(Btn(x+14,y+50,367,55,"Вернуться",true,Clock(left))){
            addr=returnAddress;StartContract(2);return true;
        }
        return false;
    }
}
