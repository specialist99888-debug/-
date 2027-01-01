using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

// Only creatures in the final seconds of their collapse receive an
// override. Reset the renderer before reusing a puppet for another spawn.
sealed class ResinAsh
{
    static readonly int Slot=Shader.PropertyToID("_ResinAsh");
    readonly Renderer[] renderers;
    MaterialPropertyBlock block;
    static readonly int Boundary=Shader.PropertyToID("_BeastRoom");
    static readonly int Ceiling=Shader.PropertyToID("_BeastCeiling");
    bool active;
    Vector4 room;
    public ResinAsh(Transform root){renderers=root.GetComponentsInChildren<Renderer>(true);}
    public void Show(float fraction,float ground,bool large){
        if(fraction<=0){Clear();return;}
        active=true;block??=new MaterialPropertyBlock();
        block.SetVector(Slot,new Vector4(fraction,large?1.41f:4.29f,ground,large?.235f:.791f));
        foreach(var r in renderers)r.SetPropertyBlock(block);
    }
    public void Clear(){
        if(!active)return;
        active=false;
        block.SetVector(Slot,Vector4.zero);
        foreach(var r in renderers)r.SetPropertyBlock(room.z>0?block:null);
    }
    // A final guard for outstretched claws, the fall and delayed snapshots.
    // Share the override with the dissolution so neither clears the other.
    public void Guard(BearRoom area){
        Vector4 box=area==null?Vector4.zero:new Vector4(area.center.x,area.center.z,area.x,area.z);
        if(box==room)return;
        room=box;
        block??=new MaterialPropertyBlock();
        block.SetVector(Boundary,box);
        block.SetFloat(Ceiling,area?.top??0);
        foreach(var r in renderers)r.SetPropertyBlock(active||room.z>0?block:null);
    }
}

public sealed partial class Contract
{
    // Age comes from the authoritative simulation. Late joiners see a resting body
    // and never play a kill over again. The old pose is blended for the first 95 ms.
    public const float FallDuration=7.6f, BearFallDuration=13;
    public bool Fallen(int id,out int kind,out float elapsed,out V point,out V forward)
    {
        if(id==Limit){
            kind=5;elapsed=BearFallDuration-bearFall;point=bear;forward=face;return bearFall>0;
        }
        Horror h=horrors[id];
        kind=(int)h.species;elapsed=FallDuration-h.left;point=h.pos;forward=h.Facing;
        return h.mode==Hunt.Collapse;
    }

    sealed partial class HorrorPuppet
    {
        bool dying;
        ResinAsh ash;
        struct PoseSample {
            public Transform joint;
            public V pos;
            public Q turn;
            public void Capture(Transform t){
                joint=t;
                if(t){pos=t.localPosition;turn=t.localRotation;}
            }
            public void Blend(float f){
                if(!joint)return;
                joint.localPosition=V.Lerp(pos,joint.localPosition,f);
                joint.localRotation=Q.Slerp(turn,joint.localRotation,f);
            }
        }
        readonly PoseSample[] before=new PoseSample[10];

        void Collapse(Horror h,bool start)
        {
            float t=FallDuration-h.left;
            float S(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float Pulse(float a,float b,float c)=>S(a,b)*(1-S(b,c));
            if(!dying||start){
                before[0].Capture(torso);before[1].Capture(head);
                before[2].Capture(jaw);before[3].Capture(tail);
                for(int i=0;i<2;i++){
                    before[4+i].Capture(arms[i]);before[6+i].Capture(tips[i]);before[8+i].Capture(feet[i]);
                }
                dying=true;
            }
            if(t>FallDuration-2.03f){
                ash??=new ResinAsh(root);
                ash.Show(Mathf.InverseLerp(FallDuration-2.03f,FallDuration,t),h.pos.y,false);
            }else ash?.Clear();
            float jolt=Pulse(0,.115f,.37f);
            V n=Y;
            if(t>.31f&&Mathf.Abs(h.pos.y-District.Height(h.pos.x,h.pos.z))<.19f){
                float dx=District.Height(h.pos.x-.42f,h.pos.z)-District.Height(h.pos.x+.42f,h.pos.z);
                float dz=District.Height(h.pos.x,h.pos.z-.42f)-District.Height(h.pos.x,h.pos.z+.42f);
                n=V.Slerp(Y,new V(dx,.84f,dz).normalized,S(.31f,1.3f));
            }
            root.SetPositionAndRotation(h.pos,Q.FromToRotation(Y,n)*Q.Euler(0,h.yaw,0));
            float shudder=Mathf.Sin(t*37)*(1-S(.12f,.64f));
            switch(h.species){
                case Species.Watcher:{
                    // The rear roots buckle, long forearms catch the trunk, then give out.
                    float knee=S(.14f,.54f),tip=S(.42f,1.08f),bounce=Pulse(1.07f,1.15f,1.33f);
                    torso.localPosition=new V(-.13f*knee,pivot-.91f*knee-.84f*tip+.073f*bounce,.16f*knee+1.06f*tip);
                    torso.localRotation=Q.Euler(-14*jolt+17*knee+68*tip-4*bounce,9*tip,6*shudder-5*tip);
                    head.localRotation=Q.Euler(-32*jolt+12*knee-19*tip,22*tip,17+11*shudder-58*tip);
                    for(int i=0;i<2;i++){
                        float s=2*i-1;
                        float slip=S(.62f+.08f*s,1.14f+.065f*s);
                        arms[i].localRotation=Q.Euler(23*jolt-46*knee+51*slip,8*s*slip,s*(12+30*knee+28*slip));
                        tips[i].localRotation=Q.Euler(-14-21*knee+47*slip+14*Pulse(1.23f,1.29f,1.56f),0,s*(32*slip-5));
                        feet[i].localRotation=Q.Euler(53*knee-51*tip,11*s*knee,s*14*tip);
                    }
                    break;
                }
                case Species.Rattle:{
                    // Momentum carries it sideways. The tail and feet whip after the ribs.
                    float roll=S(.055f,.57f),drag=S(.07f,.88f),settle=S(.55f,.81f);
                    float kick=Pulse(.3f,.53f,.91f)+.36f*Pulse(.94f,1.05f,1.18f);
                    torso.localPosition=new V(.56f*drag,pivot+.19f*jolt-.535f*roll+.084f*Pulse(.56f,.65f,.82f),-.68f*drag);
                    torso.localRotation=Q.Euler(-13*jolt+7*roll,39*drag,-116*roll+24*settle);
                    head.localRotation=Q.Euler(-38*jolt+9*settle,22*roll-15*settle,12*shudder+9*settle);
                    jaw.localRotation=Q.Euler(43-31*settle+8*shudder,0,0);
                    tail.localRotation=Q.Euler(13-39*kick,64*Pulse(.2f,.47f,.88f)-16*settle,10*roll);
                    for(int i=0;i<2;i++){
                        float s=i*2-1;
                        arms[i].localRotation=Q.Euler(-37*jolt-46*roll+29*s*kick,0,-12*roll);
                        feet[i].localRotation=Q.Euler(52*roll+34*s*kick,6*s*roll,0);
                        tips[i].localRotation=Q.Euler(-26*roll,21*s*kick,12*roll);
                    }
                    break;
                }
                case Species.Drowned:{
                    // A last grab for the surface, then the ballast pulls the diver down.
                    float slump=S(.1f,.88f),reach=Pulse(.21f,.74f,1.85f),drop=S(.71f,2.38f);
                    float depth=District.Depth(h.pos);
                    float submerged=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.52f,depth));
                    torso.localPosition=new V(.25f*drop,pivot-.51f*slump-(.255f+1.9f*submerged)*drop,-.45f*drop);
                    torso.localRotation=Q.Euler(-17*jolt-22*slump-53*drop,17*drop,-12*slump-14*drop);
                    head.localRotation=Q.Euler(-29*reach+25*drop,16*drop,-17*reach);
                    for(int i=0;i<2;i++){
                        float s=i*2-1;
                        arms[i].localRotation=Q.Euler(-21-(i==0?83:151)*reach+31*S(1.63f,2.28f),0,s*(12+37*drop));
                        feet[i].localRotation=Q.Euler(-31*slump+24*drop,0,s*13*slump);
                    }
                    hook.localPosition=V.down*.48f*(1-S(.11f,.7f));chain.localScale=new V(1,.01f-hook.localPosition.y/1.86f,1);
                    bool swell=submerged>0&&t<2.77f;
                    if(wake.gameObject.activeSelf!=swell)wake.gameObject.SetActive(swell);
                    wake.localScale=V.one*(.53f+.95f*slump+.23f*Mathf.Sin(7*t))*(1-S(2.1f,2.77f));
                    wake.localPosition=Y*(depth+.044f);wake.localRotation=Q.Euler(0,t*56,0);
                    break;
                }
                case Species.Moth:{
                    // One wing loses lift first. Spin slows on contact and membranes curl in.
                    float down=Mathf.Pow(Mathf.Clamp01((t-.155f)/.72f),1.85f);
                    float roll=S(.02f,.894f),fold=S(.82f,1.32f),flutter=Mathf.Sin(t*43)*(1-S(.2f,1.11f));
                    torso.localPosition=new V(-.44f*roll,pivot+.1f*jolt-1.56f*down+.113f*Pulse(.87f,.95f,1.12f),-.29f*roll);
                    torso.localRotation=Q.Euler(-66*roll-13*fold,313*roll+9*fold,-43*jolt+14*roll-12*fold);
                    head.localRotation=Q.Euler(16*roll+13*flutter,0,-12*roll);
                    for(int i=0;i<2;i++){
                        float s=i*2-1;
                        arms[i].localRotation=Q.Euler(0,s*((i==0?24:66)+22*flutter)*(1-fold)-s*32*fold,s*14*roll);
                        tips[i].localRotation=Q.Euler(0,s*(47+31*flutter)*(1-fold)-s*59*fold,s*6);
                    }
                    break;
                }
                case Species.Mimic:{
                    // A hand goes to the throat. A false recovery ends on the left shoulder.
                    float gasp=Pulse(.12f,.38f,1.25f),sinkToKnees=S(.27f,.71f),rise=Pulse(.75f,.98f,1.22f);
                    float side=S(1.02f,1.56f),last=Pulse(1.6f,1.72f,1.94f);
                    torso.localPosition=new V(-.54f*side,pivot-.56f*sinkToKnees+.18f*rise-.301f*side+.04f*last,-.23f*gasp+.28f*side);
                    torso.localRotation=Q.Euler(-22*jolt+23*sinkToKnees-29*rise-18*side,16*side,8*shudder+11*gasp+86*side-7*last);
                    head.localPosition=new V(0,.37f+.15f*gasp,.04f+.12f*gasp);
                    head.localRotation=Q.Euler(8-32*gasp+26*side,28*side,18+39*gasp+10*shudder-34*side);
                    jaw.localRotation=Q.Euler(53*gasp+28*rise+16*side+5*last,0,-11*gasp);
                    for(int i=0;i<2;i++){
                        float s=i*2-1;
                        arms[i].localRotation=Q.Euler((i==0?-128:-54)*gasp-42*side,32*s*gasp,-s*33*gasp+13*side);
                        tips[i].localScale=new V(1,.27f+.69f*gasp+.17f*last,1);
                        feet[i].localRotation=Q.Euler(70*sinkToKnees-38*side+9*s*last,0,s*9*side);
                    }
                    break;
                }
            }
            if(t<.095f&&!start)for(int i=0;i<before.Length;i++)before[i].Blend(S(0,.095f));
        }
    }
}

public sealed partial class BearArt
{
    readonly ResinAsh ash;
    public void GuardRoom(bool inWorld){
        BearRoom area=default;
        if(inWorld)BearRoom.Closest(root.position,10.5f,out area);
        ash.Guard(area);
    }
    bool falling;
    readonly Transform[] fallJoints=new Transform[15];
    readonly V[] fallStart=new V[15];
    readonly Q[] turnStart=new Q[15];
    public void Fall(float t){
        ShowMarks(Contract.Threat.None);SapPlates(0);
        float S(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        float bend=S(.18f,.89f),crush=S(.94f,1.97f),hit=S(1.96f,2.12f)*(1-S(2.12f,2.38f));
        if(!falling){
            falling=true;
            fallJoints[0]=chest;fallJoints[1]=head;fallJoints[2]=jaw;
            for(int i=0;i<2;i++){
                fallJoints[i+3]=shoulders[i];fallJoints[i+5]=forearms[i];fallJoints[i+7]=legs[i];fallJoints[i+9]=shanks[i];fallJoints[i+11]=feet[i];fallJoints[i+13]=wrists[i];
            }
            for(int i=0;i<fallJoints.Length;i++){
                fallStart[i]=fallJoints[i].localPosition;turnStart[i]=fallJoints[i].localRotation;
            }
        }
        var ground=root.position;
        ash.Show(Mathf.InverseLerp(Contract.BearFallDuration-4.08f,Contract.BearFallDuration,t),ground.y,true);
        if(t>.39f&&Mathf.Abs(ground.y-District.Height(ground.x,ground.z))<.32f){
            float dx=District.Height(ground.x-2,ground.z)-District.Height(ground.x+2,ground.z);
            float dz=District.Height(ground.x,ground.z-2)-District.Height(ground.x,ground.z+2);
            var tilt=Q.FromToRotation(V.up,new V(dx,4,dz).normalized);
            root.rotation=Q.Slerp(Q.identity,tilt,S(.52f,1.923f))*Q.Euler(0,root.eulerAngles.y,0);
        }
        float twitch=S(2.19f,2.44f)*(1-S(2.47f,2.974f));
        float roar=S(0,.29f)*(1-S(.45f,1.23f));
        chest.localPosition=new V(-.46f*crush,5.84f-1.95f*bend-2.18f*crush+.18f*hit,.58f*bend+2.28f*crush);
        chest.localRotation=Q.Euler(-8-9*roar+39*bend+42*crush-6*hit,-11*crush,8*crush);
        head.localPosition=new V(0,1.56f,1.45f);
        head.localRotation=Q.Euler(4-34*roar-26*crush,12*crush,-18+49*crush+4*twitch);
        jaw.localRotation=Q.Euler(14+32*roar-9*crush+6*twitch,0,0);
        heart.gameObject.SetActive(t<1.6f);
        heart.localScale=V.one*(1-S(.63f,1.59f));
        for(int i=0;i<2;i++){
            float s=i*2-1;
            float brace=S(.39f+.1f*s,.91f+.1f*s);
            shoulders[i].localRotation=Q.Euler(-9-31*brace+22*crush,-s*11,s*(8+9*roar+49*crush));
            forearms[i].localRotation=Q.Euler(-8-23*bend+28*crush,-s*17,s*(21*crush+7*twitch));
            legs[i].localPosition=new V(HipWidth*s,3.54f-1.92f*bend-.44f*crush,-.52f+.53f*crush);
            legs[i].localRotation=Q.Slerp(turnStart[i+7],Q.Euler(62*bend+17*crush,s*9,s*9*crush),bend);
            shanks[i].localRotation=Q.Slerp(turnStart[i+9],Q.Euler(19+6*crush,0,0),bend);
            wrists[i].localRotation=Q.Slerp(turnStart[i+13],Q.identity,bend);
            feet[i].localRotation=Q.Slerp(turnStart[i+11],Q.Euler(-22,0,-13*s),bend);
        }
        if(t<.182f){
            float blend=S(0,.182f);
            for(int i=0;i<fallJoints.Length;i++){
                var j=fallJoints[i];
                j.localPosition=V.Lerp(fallStart[i],j.localPosition,blend);
                j.localRotation=Q.Slerp(turnStart[i],j.localRotation,blend);
            }
        }
    }
}
