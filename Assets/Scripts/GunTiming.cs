using UnityEngine;

// The view, sounds, HUD, host and remote crew all use these same intervals.
public static class GunTiming
{
    public const float Pump=.86f,Bolt=1.37f;
    public const float Reach=.33f,Insert=.565f,Seat=.39f,Finish=.39f;
    public const float DropMag=.74f,LiftMag=.91f,NewMag=1.17f,Latch=1.495f,Lock=2.245f;
    public const float RifleLoad=2.51f;
    public static float Duration(int gun,int count,int before) =>
        gun==3?RifleLoad:Reach+Insert*count+Finish+(before==0?.46f:0);
    public static int Seated(float age,int count) =>
        Mathf.Clamp(1+Mathf.FloorToInt((age-Reach-Seat)/Insert),0,count);
    public static float SlideAge(int gun)=>gun==2?.27f:.49f;
    public static float Recoil(float age,int gun){
        if(age<0||age>.35f)return 0;
        float fall=Mathf.Max(0,age-.048f);
        return (1-Mathf.SmoothStep(0,1,fall/(gun==2?.28f:.19f)))*
            Mathf.Clamp01(.43f+age*14)-.061f*Mathf.Sin(29*age)*Mathf.Sin(Mathf.PI*age/.35f);
    }
}
public sealed partial class Contract
{
    void StepReload(Crew p,float dt){
        if(p.reload<=0)return;
        p.reload=Mathf.Max(0,p.reload-dt);
        if(p.tool==2){
            int n=GunTiming.Seated(p.ReloadAge,p.reloadCount);
            p.tube=Mathf.Min(p.ammo,p.reloadStart+n);
        }
        if(p.tool==3&&p.ReloadAge>=GunTiming.Latch)
            p.mag=Mathf.Min(p.rounds,p.reloadStart+p.reloadCount);
    }
}

// A guest sees its own muzzle flash and starts the action on the input frame.
// A reliable host volley later supplies the impacts. The input serial pairs
// them even when a newer movement snapshot or gun swap has already arrived.
public sealed class TriggerFeedback
{
    readonly uint[] early=new uint[6];
    readonly int[] gun=new int[6];
    int written;
    float began;
    bool active;
    public void Clear(){
        written=0;active=false;
        System.Array.Clear(gun,0,gun.Length);
    }
    public bool Pull(Contract game,int slot,uint sequence,float now){
        var p=game.crew[slot];
        if(p==null||p.Dead||p.Dressing||!game.live||game.gathering||game.Knocked(slot)||game.Dragged(slot)||
            game.courier==slot||game.freight.Holds(slot)||p.task>=0||p.reload>0||
            p.tool!=2&&p.tool!=3||p.Loaded<=0||p.cool>0)return false;
        if(active&&now-began<(gun[written]==2?GunTiming.Pump:GunTiming.Bolt))return false;
        written=(written+1)%gun.Length;gun[written]=p.tool;early[written]=sequence;
        active=true;began=now;p.viewShotAge=0;
        return true;
    }
    public bool Predicted(Contract.Volley shot){
        if(shot.weapon!=2&&shot.weapon!=3)return false;
        for(int i=0;i<gun.Length;i++)
            if(gun[i]==shot.weapon&&early[i]==shot.trigger)return true;
        return false;
    }
    public void Animate(Contract.Crew p,float now){
        float age=now-began;
        if(active&&(p.Dead||p.tool!=gun[written]||p.task>=0||p.reload>0||
            age>(p.tool==2?GunTiming.Pump:GunTiming.Bolt)&&!p.cycling))active=false;
        p.viewShotAge=active?age:-1;
    }
}
