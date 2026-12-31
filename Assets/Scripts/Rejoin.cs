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
        public int seat;
        public Crew worker;
        public float seconds;
    }
    readonly Absent[] absent=new Absent[Limit*2];

    public void Depart(int seat,Guid key)
    {
        if(seat<0||seat>=Limit||crew[seat]==null)return;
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
        absent[free]=new Absent{key=key,worker=worker,seconds=GracePeriod,seat=seat};
        if(!gathering)News(worker.name+(PersistentParty?" покинул бригаду":" потерял связь    /    Возврат в течение 3 минут"),"click");
    }

    public bool Arrive(int seat,string name,Guid key)
    {
        if(seat<0||seat>=Limit||crew[seat]!=null)return false;
        for(int i=0;i<absent.Length;i++){
            var entry=absent[i];
            if(entry.worker==null||entry.seconds<=0||entry.key!=key)continue;
            absent[i]=default;
            var worker=entry.worker;
            if(gathering&&!PersistentParty||worker.p==Spawn(entry.seat))worker.p=Spawn(seat);
            else if(!Airborne)ReturnToCage(seat,worker);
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
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null)continue;
            bool down=p.Dead;
            Restock(p);
            if(down)Wake(i,p.hp);
        }
        foreach(var entry in absent)Restock(entry.worker);
    }
    void ClearAbsentees()=>Array.Clear(absent,0,absent.Length);
    void UpdateAbsentees(float dt)
    {
        for(int i=0;i<absent.Length;i++){
            var p=absent[i].worker;if(p==null)continue;
            if(!PersistentParty&&(absent[i].seconds-=dt)<=0){absent[i]=default;continue;}
            p.cool=Mathf.Max(0,p.cool-dt);p.blind=Mathf.Max(0,p.blind-dt);
            p.cold=Mathf.Max(0,p.cold-dt);p.panic=Mathf.Max(0,p.panic-dt);
            p.receiver=Mathf.Max(0,p.receiver-dt);
        }
    }
}
