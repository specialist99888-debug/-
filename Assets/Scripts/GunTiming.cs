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
