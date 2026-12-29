using UnityEngine;

public sealed partial class Contract
{
    // Tool jobs and bare-hand jobs share the same authoritative time line.
    public enum Gesture:byte {
        Idle, Press, Pull, Turn, Wheel, Lift, Carry, Install, Feed, Boards, Unlock, Search,
        Wrap, Help, Give, Fuel, Repair, Beacon, Flare, Freight
    }
    public readonly struct HandPose {
        public readonly Gesture kind;
        public readonly float phase,progress;
        public readonly bool working;
        public bool Manual=>kind!=Gesture.Idle;
        public const float PickUp=.24f,SetDown=.79f;
        public bool Gripping=>kind switch {
            Gesture.Lift or Gesture.Boards=>phase>=PickUp,
            Gesture.Install=>phase<SetDown,
            _=>true
        };
        public HandPose(Gesture kind,float phase,float progress=0,bool working=false){
            this.kind=kind;this.phase=Mathf.Clamp01(phase);this.progress=progress;this.working=working;
        }
    }
    public static float GestureDuration(Gesture kind)=>kind switch{
        Gesture.Wrap=>1.35f,Gesture.Help=>1.06f,Gesture.Fuel=>.99f,Gesture.Repair=>.94f,
        Gesture.Give=>.86f,Gesture.Beacon=>.89f,Gesture.Flare=>.55f,_=>.687f
    };
    void PlayHands(Crew p,Gesture kind){
        p.action=kind;p.actionTime=GestureDuration(kind);p.scoped=false;p.reload=0;
    }
    public HandPose Hands(int id){
        var p=crew[id];
        if(p==null||p.Dead)return default;
        int work=p.task;
        if(Portage(id))return new HandPose(Gesture.Freight,1);
        if(work>=FirstAid)return new HandPose(work>=FirstPack?Gesture.Search:Gesture.Help,p.progress/Duration(work),p.progress,true);
        if(work==SurgeTask)return new HandPose(Gesture.Pull,p.progress/Duration(work),p.progress,true);
        if(work==FreightTask)return new HandPose(Gesture.Freight,p.progress/CaseLift,p.progress,true);
        if(courier==id&&work!=FirstMachine+7)return new HandPose(Gesture.Carry,1);
        if(work<0)return p.actionTime<=0?default:new HandPose(p.action,1-p.actionTime/GestureDuration(p.action));
        float phase=p.progress/Duration(work);
        Gesture job=Gesture.Idle;
        if(work>=FirstMachine){
            job=(work-FirstMachine) switch{
                0=>Gesture.Feed,1=>Gesture.Lift,3=>Gesture.Turn,5 or 6=>Gesture.Wheel,7=>Gesture.Install,
                8=>Gesture.Boards,>=15=>Gesture.Search,>=9=>Gesture.Unlock,_=>Gesture.Idle};
        }else if(work>=FirstTrail){
            job=Trails.Type(work-FirstTrail) switch{
                2=>Gesture.Turn,1 or 4 or 6=>Gesture.Search,_=>Gesture.Idle};
        }else if(work>=FirstLocker){
            // Break the seal first, stow the spanner, then raise the lid with both hands.
            if(phase>.51f){job=Gesture.Search;phase=(phase-.51f)/.49f;}
        }else if(work>=hits.Length){
            if((work-hits.Length)%2==1)job=Gesture.Pull;
        }
        return new HandPose(job,phase,p.progress,true);
    }
    // World, first-person and remote models must switch on the same simulation tick.
    public bool Transferred(int station){
        int job=FirstMachine+station;
        for(int i=0;i<crew.Length;i++){
            var p=crew[i];
            if(p==null||p.Dead||p.task!=job)continue;
            return Hands(i).Gripping!=(station==7);
        }
        return false;
    }
    public const float BatteryHeight=.873f,BatteryScale=1.72f;
    public Vector3? WorkContact(Crew p){
        int w=p.task;
        if(w<0)return p.stroke==SwingKind.Mining||p.stroke==SwingKind.Fragment?VeinPoint:(Vector3?)null;
        if(w>=FirstPack)return lost[w-FirstPack]?.point+Vector3.up*.39f;
        if(w>=FirstAid){
            var worker=crew[w-FirstAid];
            return worker==null?null:Seated(worker.p)+Vector3.up*.52f;
        }
        if(w==SurgeTask)return Switchboard+new Vector3(0,1.38f,-.395f)+
            Quaternion.Euler(18+133*SwitchPose,0,0)*new Vector3(0,-.31f,-.127f);
        if(w==FreightTask)return freight.centre;
        if(w<hits.Length)return map.HarvestPoint(w,p.p);
        if(w<FirstLocker){
            int site=(w-hits.Length)/2,step=(w-hits.Length)%2;
            float pose=LeverPhase(p.progress/Duration(w));
            return District.Sites[site]+Outposts.Station(site,step)+new Vector3(.28f,1.302f,-.545f)+
                Quaternion.Euler(18+133*pose,0,0)*new Vector3(0,-.31f,-.127f);
        }
        if(w<FirstTrail)return District.Camps[w-FirstLocker]+Vector3.up*.89f;
        if(w<FirstMachine)return Trails.At(w-FirstTrail)+Vector3.up*.89f;
        int j=w-FirstMachine;
        return (j==7&&ByWinch(p)?Wharf+DockMotor+Vector3.up*.84f:Machine(j))+(j switch { 1 or 7=>Vector3.up*BatteryHeight,
            8=>new Vector3(-1.185f,1.696f,.99f),5 or 6=>new Vector3(0,1.34f,-.22f),
            >=9 and <15=>new Vector3(.76f,1.37f,-.31f),>=15=>new Vector3(0,1.137f,-.583f),_=>Vector3.up });
    }
    public static float LeverPhase(float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.68f,t));
    // Shared contact instant for the sound, splinters and animated tool.
    public static int WorkStrikes(float seconds,int tool=-1)=>ToolStroke.Active(tool)?ToolStroke.Count(tool,seconds):Mathf.FloorToInt((seconds+.27f)/.52f);
    public static float WorkBeat(float seconds,int tool=-1){
        if(ToolStroke.Active(tool))return ToolStroke.Bite(ToolStroke.Phase(tool,seconds));
        float t=Mathf.Repeat(seconds,.52f)/.52f;
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.48f,t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,1,t)));
    }
}
