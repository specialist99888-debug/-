using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class BearArt
{
    // Paw phase is a function of distance travelled. The forepaw follows the
    // hind paw on the same side, then takes the weight of the moving shoulder.
    // The brief rush uses its own tighter diagonal rhythm.
    public const float ProwlStride=6.48f,ChargeStride=6.76f;
    float low,loaded,watch,lookYaw,lookPitch,neckCant,scent;
    bool resetStep;
    public int Touches {get;private set;}
    public float ProwlWeight=>low;
    public V Nose=>head.TransformPoint(0,.137f,1.824f);
    public V Looking=>head.forward;

    static float Damp(float from,float to,float rate,float dt)=>Mathf.Lerp(from,to,1-Mathf.Exp(-rate*dt));
    float ForePhase(int i)=>Mathf.Repeat(gait+i*.5f-Mathf.Lerp(.183f,.387f,bound),1);
    float Settling=>Mathf.SmoothStep(1,0,Mathf.InverseLerp(.044f,.39f,idle));

    static bool Watching(Contract c)=>c!=null&&c.hunting&&c.spotted&&c.stun<=0&&
        (uint)c.prey<Contract.Limit&&c.crew[c.prey]!=null&&!c.crew[c.prey].Dead&&
        c.huntingMode!=Contract.HuntingMode.Listening;

    void ReadTrail(float dt,float speed,Contract c,bool strike,bool exposed){
        bool live=c!=null&&c.BearVisible;
        bool want=live?(c.Prowling||c.departure>0):c==null&&speed>.32f;
        bool prowling=want&&!exposed&&!strike;
        if(resetStep){
            low=prowling?1:0;loaded=watch=scent=0;
            lookYaw=neckCant=0;lookPitch=5;
        }
        // With a sweep or warning underway the arms are free to leave the
        // ground. Roll back onto the feet instead of popping to a tall pose.
        low=Mathf.MoveTowards(low,prowling?1:0,dt*(prowling?2.45f:exposed?6.6f:3.71f));
        loaded=Mathf.Max(bound,low);
        Touches=0;
        bool sees=Watching(c);
        bool freeze=sees&&c.woods.stare>0&&c.StareAge<c.LookHold;
        watch=Damp(watch,freeze?1:0,freeze?19:6.7f,dt);
        scent=Damp(scent,!sees&&live&&c.huntingMode==Contract.HuntingMode.Listening?1:0,7.2f,dt);
    }

    float FlatRange(Contract c)=>Contract.Flat(c.crew[c.prey].p-root.position);
    static float RampMuzzle(float range)=>1-Progress(range,6.1f,13.8f);

    // Push into the planted side, pause at the bottom of the compression,
    // unload the hip, then let the spine stretch forward. The head aims
    // independently: the worker sees a fixed stare between rolling shoulders.
    void Stalk(Contract c,float time,float speed,float dt){
        if(loaded<=0)return;
        float amount=Mathf.SmoothStep(0,1,loaded);
        float rush=bound;
        float seed=time*.713f;
        float wind=c!=null&&c.rushing?c.ChargeReady:0;
        float coil=wind<=0?0:Progress(.93f-wind,.006f,.49f)*Progress(wind,0,.127f);
        float movement=Settling*Mathf.Clamp01(weight*1.3f+speed*.28f);
        float grip=ForePhase(0),phase=grip*6.2831853f;
        float side=-Mathf.Sin(phase+.19f)*movement;
        float count=Mathf.Repeat(grip*2,1);
        // Heel strike and a much slower recovery. Both sides are deliberately
        // unequal, so he never looks like a person marching in a suit.
        float impact=(Progress(count,0,.167f)-Progress(count,.167f,.82f))*movement;
        float shove=Mathf.Sin(phase*2-1.11f)*movement;
        float inhale=(Mathf.Sin(time*1.742f)+.37f*Mathf.Sin(time*3.48f-.88f))*(1-watch*.96f)*(1-coil);
        float sideLoad=watch*(-.66f)+side+coil*.64f;
        float height=4.315f-.229f*impact+.077f*shove+.081f*inhale-.16f*watch-.211f*rush-.55f*coil;
        float protract=.62f+.102f*shove+.092f*impact+.185f*watch-.513f*coil+.14f*rush;
        float incline=38+2.7f*impact+1.47f*shove+2*watch+rush*3+coil*7;
        V ribs=new V(.192f*sideLoad,height,protract);
        chest.localPosition=V.Lerp(chest.localPosition,ribs,amount);
        chest.localRotation=Q.Slerp(chest.localRotation,
            Q.Euler(incline,4.27f*Mathf.Cos(phase-.37f)*movement+3.45f*watch,-4.24f*sideLoad),amount);
        for(int i=0;i<2;i++){
            int s=2*i-1;
            float stage=ForePhase(i);
            float plant=(Progress(stage,0,.101f)-Progress(stage,.101f,.53f))*movement;
            float forward=Mathf.Cos(stage*6.2831853f+.073f)*movement;
            var arm=new V(2.237f*s,.385f,-.019f);
            arm+=new V(-s*.149f*plant,.105f*forward-.162f*plant,.237f*forward+.076f*plant)*amount;
            shoulders[i].localPosition=arm;
            float hip=Mathf.Cos(stride+i*Mathf.PI-.13f)*movement;
            legs[i].localPosition=V.Lerp(legs[i].localPosition,new V(s*HipWidth-.165f*side,
                3.35f+.098f*hip-.292f*coil-.129f*impact,
                -1.087f+.207f*hip-.379f*coil),amount);
        }
        float noseDown=scent*(.28f+.14f*Mathf.Sin(time*3.4f));
        // Let the muzzle slip beneath the line of the hackles. The eyes
        // drop before he springs. The rest of the pelt catches up later.
        V neck=new V(-side*.087f-.154f*watch,1.03f+.029f*inhale+.056f*shove-.14f*watch-.165f*coil-noseDown,
            1.96f+.092f*impact+.191f*watch+.17f*coil);
        head.localPosition=V.Lerp(head.localPosition,neck,amount);
        float yaw=(5+13*scent)*Mathf.Sin(seed)+scent*8*Mathf.Sin(time*2.7f);
        float pitch=7+16*scent+.95f*inhale;
        bool focus=Watching(c);
        if(focus){
            V aim=root.InverseTransformDirection(Contract.Viewpoint(c.crew[c.prey].p,false)-head.position);
            yaw=Mathf.Clamp(Mathf.Atan2(aim.x,Mathf.Max(.12f,aim.z))*Mathf.Rad2Deg,-56,56);
            pitch=Mathf.Clamp(-Mathf.Atan2(aim.y,Mathf.Max(.1f,Contract.Flat(aim)))*Mathf.Rad2Deg,-26,24);
        }
        if(c!=null&&c.rushing){yaw=0;pitch=6-3*coil;}
        float cant=watch*(-11f)+coil*5.2f+1.1f*side+(focus?-2.8f:3.2f*Mathf.Sin(seed*1.57f));
        float lookSpeed=focus?19:5.7f;
        lookYaw=resetStep?yaw:Damp(lookYaw,yaw,lookSpeed,dt);
        lookPitch=resetStep?pitch:Damp(lookPitch,pitch,lookSpeed,dt);
        neckCant=resetStep?cant:Damp(neckCant,cant,9.3f,dt);
        head.rotation=Q.Slerp(head.rotation,root.rotation*Q.Euler(lookPitch,lookYaw,neckCant),amount);
        // Clamp the mouth during the silent beat. The jaws open on release.
        float gape=-9.85f+.93f*inhale+1.14f*impact-4.9f*watch+rush*(33-34*coil);
        if(focus&&rush<.01f)gape+=10*RampMuzzle(FlatRange(c));
        jaw.localRotation=Q.Slerp(jaw.localRotation,Q.Euler(gape,0,0),amount);
    }
}
