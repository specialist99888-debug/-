using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // An early return only advances daylight. Every living player must
    // consent from inside the yard. A hunt, leaving, or a casualty cancels it.
    int readyForNight;
    public float restWindow;
    public bool RestReady(int id)=>(readyForNight&(1<<id))!=0;
    public int RestVotes {
        get{int n=0;for(int i=0;i<Limit;i++)if(RestReady(i))n++;return n;}
    }
    public bool SafeToRest=>state==Result.Live&&!Airborne&&!gathering&&time>=30&&time<Dusk-60&&
        !Warning&&!BearVisible&&!FieldTape.Busy&&courier<0&&freight.lead<0;
    public bool CanRest(Crew p)=>SafeToRest&&p!=null&&!p.Dead&&InCamp(p)&&
        p.panel==PanelKind.None&&HeldBale(System.Array.IndexOf(crew,p))==null&&p.task<0&&p.reload<=0&&p.panic<=0;
    void ClearRest(){restWindow=0;readyForNight=0;}
    void UpdateRest(float dt){
        if(readyForNight==0)return;
        restWindow=Mathf.Max(0,restWindow-dt);
        if(!SafeToRest||restWindow<=0){ClearRest();return;}
        for(int i=0;i<Limit;i++)
            if(RestReady(i)&&!CanRest(crew[i]))readyForNight&=~(1<<i);
        if(readyForNight==0)ClearRest();
    }
    void RestAtCamp(int id){
        if(RestReady(id)){
            readyForNight&=~(1<<id);
            if(readyForNight==0)ClearRest();
            Tell(id,"Вы остаётесь на дневной смене");return;
        }
        // Re-evaluate old votes on this tick even if several packets arrived together.
        UpdateRest(0);
        if(!CanRest(crew[id])){Tell(id,"Для отдыха вернитесь на базу вне погони");return;}
        if(readyForNight==0)restWindow=60;
        readyForNight|=1<<id;
        if(RestVotes<Alive){
            News("До сумерек    "+RestVotes+" / "+Alive+"    TAB    Рейс 17","bell");return;
        }
        ClearRest();
        // Keep a twilight warning. No night rewards are granted by the vote.
        time=Dusk-38;
        News("Сумерки    /    До охоты 38 с    /    Проверьте дизель","horn");
    }
}
