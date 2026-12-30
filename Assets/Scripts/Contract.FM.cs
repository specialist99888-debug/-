using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Place=SeverFM.Position;

public sealed partial class Contract
{
    public readonly SeverFM fm=new();
    public bool Tunes(int id)=>fm.Held(id);
    bool FreeForSet(int i){
        var p=crew[i];
        return p!=null&&!p.Dead&&!Airborne&&p.task<0&&p.reload<=0&&p.actionTime<=0&&
            !p.cycling&&p.panel==PanelKind.None&&!Riding(i)&&!Knocked(i)&&!Dragged(i)&&!Carrying(i);
    }
    public bool SeesSet(int i){
        if(!live||gathering||!FreeForSet(i)||fm.Flying||fm.owner>=0)return false;
        var p=crew[i];bool shelf=fm.pose==Place.Shelf;
        if(shelf&&p.p.z>=Bench.z-.19f)return false;
        V contact=fm.point-(shelf?V.forward*.217f:V.zero),d=contact-AtEyes(p);
        if(d.sqrMagnitude>6.36f||AcrossClosedGate(p.p,contact))return false;
        float precision=Mathf.Lerp(.70f,.976f,Mathf.InverseLerp(.2f,2.1f,d.magnitude));
        return (d.sqrMagnitude<.20f||V.Dot(p.Aim,d.normalized)>precision)&&Touch(p,contact,.103f);
    }
    public int OfferTarget(int id){
        if(!Tunes(id)||crew[id]==null||crew[id].Dead)return -1;
        V eye=AtEyes(crew[id]);float best=.74f;int found=-1;
        for(int i=0;i<Limit;i++){
            if(!FreeForSet(i))continue;
            V target=crew[i].p+V.up*1.25f,d=target-eye;
            float score=V.Dot(crew[id].Aim,d.normalized)-d.magnitude*.027f;
            if(d.sqrMagnitude<6.76f&&score>best&&!AcrossClosedGate(eye,target)&&ClearReach(eye,target)){
                best=score;found=i;
            }
        }
        return found;
    }
    public bool CanAcceptSet(int i){
        if(i!=fm.offer||fm.offerTime<=0||!FreeForSet(i)||fm.owner<0)return false;
        var giver=crew[fm.owner];if(giver==null||giver.Dead)return false;
        V eye=AtEyes(crew[i]),to=giver.p+V.up*1.19f,d=to-eye;
        return d.sqrMagnitude<7.3f&&V.Dot(crew[i].Aim,d.normalized)>.46f&&
            !AcrossClosedGate(eye,to)&&ClearReach(eye,to);
    }
    void TakeSet(int i){
        var p=crew[i];
        p.aimHeld=p.scoped=p.holding=p.device=false;p.stroke=SwingKind.Rest;p.actionTime=p.progress=0;
        fm.owner=i;fm.offer=-1;fm.offerTime=fm.bounce=fm.interest=0;fm.normal=V.up;
        fm.pose=Place.Hands;fm.velocity=V.zero;fm.yaw=p.yaw;fm.point=SpeakerInHand(p);
        if(!fm.started)fm.started=fm.power=true;
        fm.cooldown=0;fm.Changed();
    }
    static V SpeakerInHand(Crew p)=>p.p+V.up*1.14f+Quaternion.Euler(0,p.yaw,0)*new V(.075f,0,.395f);
    // Server alone resolves ownership and throws. The receiver is never
    // inserted in an inventory, so two simultaneous grabs cannot duplicate it.
    bool SetControl(int i,Crew p,ActionId op){
        if(op==ActionId.TakeFM){
            if(CanAcceptSet(i)||SeesSet(i))TakeSet(i);
            return true;
        }
        bool held=Tunes(i);
        if(!held&&(op<ActionId.PowerFM||op>ActionId.DownFM||!SeesSet(i)))return op>=ActionId.TakeFM;
        if(held){
            if(op==ActionId.PlaceFM||op==ActionId.ThrowFM||op==ActionId.Flash){
                ReleaseSet(i,op==ActionId.ThrowFM);
                return op!=ActionId.Flash;
            }
            if(op==ActionId.Jump||op==ActionId.Lamp||op==ActionId.SignalPing||op==ActionId.CallCrew)return false;
            if(op==ActionId.OfferFM){
                int who=OfferTarget(i);
                if(who<0){Tell(i,"Подойдите к напарнику со свободными руками");return true;}
                fm.offer=who;fm.offerTime=4;fm.Changed();
                Tell(who,p.name+" предлагает приёмник    /    Посмотрите на напарника и нажмите E");
                return true;
            }
        }
        if(fm.cooldown>0)return true;
        switch(op){
            case ActionId.PowerFM:fm.power=!fm.power;break;
            case ActionId.VolumeFM:fm.level=fm.level%3+1;break;
            case ActionId.SeekFM:
                fm.dial=fm.TuningError>4?fm.Frequency:fm.Frequency==SeverFM.North?SeverFM.Grove:SeverFM.North;
                fm.power=true;break;
            case ActionId.UpFM:case ActionId.DownFM:fm.Tune(op==ActionId.UpFM?1:-1);fm.power=true;break;
            default:return true;
        }
        if(fm.power)fm.started=true;
        fm.cooldown=op is ActionId.UpFM or ActionId.DownFM?.045f:.102f;
        fm.Changed();return true;
    }
    void TickSet(float dt){
        if(fm.started)fm.air+=dt;
        fm.cooldown=Mathf.Max(0,fm.cooldown-dt);
        fm.immunity=Mathf.Max(0,fm.immunity-dt);
        fm.interest=Mathf.Max(0,fm.interest-dt);
        if(fm.offer>=0){
            fm.offerTime=Mathf.Max(0,fm.offerTime-dt);
            if(fm.offerTime<=0||crew[fm.offer]==null){fm.offer=-1;fm.offerTime=0;fm.Changed();}
        }
        if(fm.owner>=0){
            var p=crew[fm.owner];
            if(p==null)fm.Dock();
            else if(p.Dead||Dragged(fm.owner)||Knocked(fm.owner))ReleaseSet(fm.owner,false);
            else {fm.point=SpeakerInHand(p);fm.yaw=p.yaw;}
        }
        if(fm.Flying)FallSet(dt);
        if(!fm.power||Airborne||state!=Result.Live)return;
        fm.notice-=dt;
        if(fm.notice>0)return;
        fm.notice=1.6f;
        if(fm.owner>=0){
            BearNoise(fm.owner,fm.level==1?.25f:fm.level==2?1.06f:2.55f);
            return;
        }
        if(fm.Flying||fm.pose==Place.Shelf||fm.immunity>0)return;
        float range=fm.RadiusOfSound;
        if(hunting&&Flat(fm.point-bear)<range&&!spotted&&windup<=0&&breach<=0&&!rushing){
            fm.interest=5.8f;fm.immunity=27;
        }
        foreach(var h in horrors){
            if(!h.Active||h.mode==Hunt.Blind||h.attention>0||Flat(h.pos-fm.point)>range*.66f)continue;
            h.noiseTarget=fm.point;h.investigate=2.75f;
        }
    }
    bool FollowSpeaker(float dt){
        if(!fm.power||fm.owner>=0||fm.interest<=0||breach>0||spotted||feint>0||rushing||windup>0||
           Flat(fm.point-bear)>fm.RadiusOfSound+4||Mathf.Abs(fm.point.y-bear.y)>3.6f)return false;
        huntingMode=HuntingMode.Listening;
        if(Flat(fm.point-bear)>3.7f)WalkTo(fm.point,6.35f,dt);
        else if(ClearReach(bear+V.up*1.2f,fm.point)){
            Turn(FlatDir(fm.point-bear),dt);fm.power=false;fm.interest=0;
            fm.pose=Place.Flight;fm.normal=V.up;fm.velocity=face*2.35f+V.up*2.1f;
            fm.Changed();
            Tell(-1,"Хозяин сбил приёмник","snap");
        }else return false;
        return true;
    }
    public float Reception(){
        if(!fm.power)return 0;
        float loss=weatherId==2?.095f:0;
        if(BearVisible&&bearFall<=0)loss+=.46f*Mathf.InverseLerp(30,3,Flat(fm.point-bear));
        if(fm.pose==Place.Float)loss+=.39f;
        if(District.Height(fm.point.x,fm.point.z)>fm.point.y+1)loss+=.38f;
        if(stations[3]==2)loss*=.42f;
        return fm.Signal*Mathf.Clamp01(1-loss);
    }
}
