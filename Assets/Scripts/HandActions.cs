using UnityEngine;

public sealed partial class Contract
{
    // Tool jobs and bare-hand jobs share the same authoritative time line.
    public enum Gesture:byte {
        Idle, Press, Pull, Turn, Wheel, Lift, Carry, Install, Feed, Boards, Unlock, Search,
        Wrap, Help, Give, Fuel, Repair, Beacon, Flare, Freight, Broadcast,
        CellSwap, PlantMark, Sample, Stake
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
        Gesture.Wrap=>1.98f,Gesture.Help=>1.06f,Gesture.Fuel=>.99f,Gesture.Repair=>.48f,
        Gesture.Turn=>.37f,Gesture.Give=>.86f,Gesture.Beacon=>.89f,Gesture.Flare=>.55f,_=>.687f
    };
    // Only consume the shared bandage when the loose end is tucked in. Reservations
    // follow the gesture, so interruption, a disconnect or a save frees them naturally.
    public const float TieAt=.82f;
    static float KnotTime=>GestureDuration(Gesture.Wrap)*(1-TieAt);
    public int FreeDressings {
        get {
            int free=meds;
            foreach(var worker in crew)if(worker!=null&&worker.Dressing&&worker.actionTime>KnotTime)free--;
            return Mathf.Max(0,free);
        }
    }
    void AdvanceGesture(int id,Crew p,float dt){
        bool tying=p.Dressing&&p.actionTime>KnotTime;
        p.actionTime=Mathf.Max(0,p.actionTime-dt);
        if(!tying||p.actionTime>KnotTime||meds<1||p.hp>=100)return;
        meds--;float gain=Mathf.Min(42,100-p.hp);p.hp+=gain;
        Tell(id,"Повязка наложена   +"+Mathf.RoundToInt(gain),"cloth");
    }
    void PlayHands(Crew p,Gesture kind){
        p.action=kind;p.actionTime=GestureDuration(kind);p.scoped=false;p.reload=0;
    }
    public HandPose Hands(int id){
        var p=crew[id];
        if(p==null||p.Dead)return default;
        int work=p.task;
        if(Tunes(id))return new HandPose(Gesture.Broadcast,1);
        if(Portage(id))return new HandPose(Gesture.Freight,1);
        if(work>=FirstAid)return new HandPose(work>=FirstPack?Gesture.Search:Gesture.Help,p.progress/Duration(work),p.progress,true);
        if(work==SurgeTask)return new HandPose(Gesture.Pull,p.progress/Duration(work),p.progress,true);
        if(work==FreightTask)return new HandPose(Gesture.Freight,p.progress/CaseLift,p.progress,true);
        if(courier==id&&work!=FirstMachine+7)return new HandPose(Gesture.Carry,1);
        if(work<0){
            if(p.actionTime<=0)return default;
            // A timed gesture uses an existing wire value. The carried cell and
            // parcel are separate long-running jobs handled above.
            var instant=p.action switch{
                Gesture.Install=>Gesture.CellSwap,Gesture.Carry=>Gesture.PlantMark,
                Gesture.Lift=>Gesture.Sample,Gesture.Boards=>Gesture.Stake,_=>p.action
            };
            return new HandPose(instant,1-p.actionTime/GestureDuration(p.action));
        }
        float phase=p.progress/Duration(work);
        Gesture job=Gesture.Idle;
        if(work>=FirstMachine){
            job=(work-FirstMachine) switch{
                0=>Gesture.Feed,1=>Gesture.Lift,3=>Gesture.Beacon,5 or 6=>Gesture.Wheel,7=>Gesture.Install,
                8=>Gesture.Boards,>=15=>Gesture.Search,>=9=>Gesture.Unlock,_=>Gesture.Idle};
        }else if(work>=FirstTrail){
            job=Trails.Type(work-FirstTrail) switch{
                2=>Gesture.Beacon,1 or 4 or 6=>Gesture.Search,_=>Gesture.Idle};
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
        if(w<0&&p.actionTime>0&&p.action is Gesture.Turn or Gesture.Repair or Gesture.Pull or Gesture.Search or Gesture.Press){
            if(p.action==Gesture.Press&&AtRecorder(p))return Recorder+new Vector3(-.122f,-.208f,-.384f);
            if(AtRanger(p))return p.action==Gesture.Turn?Ranger+new Vector3(-.698f,1.08f,-1.794f):
                RackPoint(TrapChoice(p))+new Vector3(.431f,.151f,0);
            int site=District.Site(p.p);
            if(site==3&&fieldOps){
                if(p.Near(RelayDesk,2.77f))return RelayDesk+new Vector3(p.action==Gesture.Turn?-.57f:.57f,1.083f,-.535f);
                int post=FacingPost(p);
                if(post>=0)return RelayPost(post)+new Vector3(0,.961f,-.51f);
            }
            if(site==4&&fieldOps){
                if(p.Near(Still,2.7f)&&Facing(p,Still))return Still+new Vector3(p.action==Gesture.Turn?-.4f:.431f,1.126f,-.576f);
                if(p.Near(Bypass,2.7f)&&Facing(p,Bypass))return Bypass+new Vector3(0,1.232f,-.557f);
            }
            if(site==5&&fieldOps){
                if(p.Near(Selector,2.77f)&&Facing(p,Selector))return Selector+new Vector3(0,1.112f,-.574f);
                if(p.Near(LockBase,2.65f)&&Facing(p,LockBase))return LockBase+new Vector3(0,sluice.drain?.806f:1.04f,-.624f);
            }
            if(site>=0&&(site<3||site<=5&&fieldOps)){
                Vector3 pad=District.Sites[site]+Outposts.Station(site,0);
                if(p.action==Gesture.Repair&&p.Near(pad,3.55f)){
                    if(site==0)return pad+new Vector3(-.073f,1.256f,-.771f);
                    if(site==2)return pad+new Vector3((pit.fuse-1.5f)*.38f,.933f,-.80f);
                }
                if(p.action==Gesture.Turn){
                    if(site==0)return District.Sites[0]+Outposts.Station(0,1)+new Vector3(.131f,.792f,-.567f)+
                        Quaternion.AngleAxis(32*(2-mill.gear),Vector3.forward)*new Vector3(0,.222f,-.146f);
                    if(site==1)return Wharf+Strongbox(MarkedHouse)+new Vector3(0,1.215f,-.719f);
                    if(site==2)return pad+new Vector3((pit.fuse-1.5f)*.38f,.842f,-.764f);
                }
                var desk=ServiceDesk(site);
                if(p.Near(desk,2.77f))return desk+new Vector3(0,.962f,-.57f-.42f*LeverPhase(1-p.actionTime/GestureDuration(p.action)));
            }
        }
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
