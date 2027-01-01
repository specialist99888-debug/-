using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using K=Contract.Tackle;

public sealed partial class Contract
{
    // At right angles to the power bay. The warehouse faces it across the
    // south haul lane. Local -Z is the front of the rack, toward the lane.
    // Leave the full shoulder width between this roof and the diesel.
    // The eastern gate must feed the same path on clients and the server.
    public static readonly V Ranger=new(6.047f,0,-8.23f);
    public const float LineHalf=1.78f,LineDepth=1.91f,TripRange=7.6f,ChimeRange=36;
    public const float DeviceGap=3.45f,ThrowStart=.236f,Touchdown=.68f;
    public static string TrapName(K kind)=>kind switch{
        K.Brake=>"Трос",K.Beacon=>"Фотоловушка",K.Drum=>"Трещотка",_=>"Пусто"};
    public static string TrapUse(K kind)=>kind switch{
        K.Brake=>"Остановит рывок и снимет защиту от света",
        K.Beacon=>"Откроет сердце даже сквозь панцирь",
        K.Drum=>"Уведёт зверя и тварей на шум",_=>""};
    public static int TrapTimber(K k)=>k switch{K.Brake=>2,K.Drum=>3,_=>0};
    public static int TrapParts(K k)=>k switch{K.Brake=>1,K.Beacon=>2,_=>0};
    public static float TrapLife(K kind)=>kind==K.Drum?8:kind==K.Brake?5.7f:1.55f;
    public static float ArmDelay(K kind)=>kind==K.Brake?2.16f:1.48f;
    public static V RackPoint(K kind)=>Ranger+new V(-.575f,1.119f,(2-(int)kind)*1.177f);
    public bool AtRanger(Crew p){
        if(!ForestEnabled||state!=Result.Live||Airborne||p==null||p.Dead||p.p.x>Ranger.x-.42f||
            Mathf.Abs(p.p.y)>1.21f||Mathf.Abs(p.p.z-Ranger.z)>2.24f||!p.Near(Ranger,3.15f))return false;
        V a=p.Aim;
        if(a.x<=.16f)return false;
        float z=p.p.z+a.z*(Ranger.x-p.p.x-.23f)/a.x;
        return Mathf.Abs(z-Ranger.z)<2.178f&&Touch(p,new V(Ranger.x-.668f,1.274f,z));
    }
    public K TrapChoice(Crew p){
        if(!AtRanger(p))return K.Empty;
        float z=p.p.z+p.Aim.z*(Ranger.x-p.p.x-.23f)/p.Aim.x;
        return z>Ranger.z+.587f?K.Brake:z<Ranger.z-.587f?K.Drum:K.Beacon;
    }
    public K Pocket(int id)=>ForestEnabled&&(uint)id<Limit?woods.pocket[id]:K.Empty;
    // The rack, the number carried, and unspent devices form one team pool.
    // Including all three here means six disconnects can never overflow it.
    public int RigStock(K kind){
        int n=woods.kits[(int)kind];
        foreach(var pocket in woods.pocket)if(pocket==kind)n++;
        foreach(var d in woods.devices)if(d.kind==kind&&d.active<=0)n++;
        return n;
    }
    void ReturnTrap(int id){
        var k=woods.pocket[id];if(k==K.Empty)return;
        woods.kits[(int)k]=Mathf.Min(24,woods.kits[(int)k]+1);woods.pocket[id]=K.Empty;woodsDirty=true;
    }
    public bool TrapHands(int id){
        if(!ForestEnabled||(uint)id>=Limit||state!=Result.Live||gathering||Airborne)return false;
        Crew p=crew[id];
        return p!=null&&!p.Dead&&!OnDeck(p)&&p.task<0&&p.reload<=0&&p.actionTime<=0&&p.cool<=0&&!p.cycling&&
            !p.scoped&&p.stroke==SwingKind.Rest&&p.panel==PanelKind.None&&!Riding(id)&&!Carrying(id)&&
            !Dragged(id)&&!Knocked(id)&&!Tunes(id)&&!RecoveryNear(p);
    }
    public Device FindDevice(Crew p){
        if(!ForestEnabled||p==null||p.Dead||state!=Result.Live)return null;
        Device best=null;float score=.69f;
        foreach(var d in woods.devices){
            if(!d.Placed||d.active>0||d.warm>ArmDelay(d.kind)-Touchdown)continue;
            V target=d.point+V.up*.481f;
            V ray=target-AtEyes(p);
            if(ray.sqrMagnitude>3.37f*3.37f||Mathf.Abs(p.p.y-d.point.y)>1.28f)continue;
            float dot=V.Dot(p.Aim,ray.normalized);
            if(dot<=score||!Touch(p,target))continue;
            best=d;score=dot;
        }
        return best;
    }
    bool GroundPatch(V at,float radius){
        if(SquareRange(at)>District.Limit-.72f||WalkWater(at)>.067f)return false;
        int n=Physics.OverlapCapsuleNonAlloc(at+V.up*(radius+.012f),at+V.up*.955f,radius,
            obstacles,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==obstacles.Length)return false;
        for(int i=0;i<n;i++)if(!map.IsTerrain(obstacles[i]))return false;
        foreach(var p in crew)if(p!=null&&DistanceXZ(p.p,at)<.645f*.645f)return false;
        return true;
    }
    public string Stakeout(int id,out V spot,out float bearing,float? look=null,float? down=null){
        spot=default;bearing=0;
        var kind=Pocket(id);
        if(kind==K.Empty)return "Сначала возьмите ловушку на посту";
        var p=crew[id];
        if(p==null)return "Нет игрока";
        bearing=Mathf.DeltaAngle(0,look??p.yaw);
        float reach=Mathf.Lerp(2.84f,1.59f,Mathf.InverseLerp(14,61,down??p.pitch));
        spot=District.Ground(p.p+Arc(bearing)*reach);
        if(!TrapHands(id))return "Освободите руки";
        if(SquareRange(spot)<14.91f)return "Вынесите за ограду";
        if(hunting&&Flat(spot-bear)<4.4f)return "Хозяин слишком близко";
        if(Mathf.Abs(p.p.y-spot.y)>1.06f||p.fall>1||p.fall< -5)return "Найдите ровную площадку";
        if(!ClearReach(AtEyes(p),spot+V.up*.223f))return "Что-то мешает";
        bool space=false;
        foreach(var d in woods.devices){
            if(!d.Placed){space=true;continue;}
            if(Flat(d.point-spot)<DeviceGap)return "Близко к другой ловушке";
        }
        if(!space)return "Уже стоит девять ловушек";
        if(!GroundPatch(spot,.42f))return "Нужна сухая земля без помех";
        V across=Arc(bearing+90);
        int half=kind==K.Brake?4:1;
        V along=Arc(bearing);
        for(int side=-1;side<=1;side+=2){
            for(int i=1;i<=half;i++){
                V test=District.Ground(spot+across*(i*side*(kind==K.Brake?LineHalf/4:.294f)));
                if(Mathf.Abs(test.y-spot.y)>(kind==K.Brake?.277f:.104f)||!GroundPatch(test,.233f))return "Склон или препятствие";
            }
            if(Mathf.Abs(District.Ground(spot+along*(side*.343f)).y-spot.y)>.094f)return "Слишком крутой склон";
        }
        return "";
    }
    // A worker can deliberately shoot the mechanical striker to fire a
    // device early. The photograph or distraction is spent even on a miss.
    int Striker(V eye,V dir,ref float depth,ref Hit hit){
        if(!ForestEnabled||state!=Result.Live)return -1;
        int choice=-1;
        for(int i=0;i<woods.devices.Length;i++){
            var d=woods.devices[i];
            if(!d.Ready||d.kind==K.Brake)continue;
            V centre=d.point+V.up*(d.kind==K.Beacon?.714f:.568f);
            if(!Sphere(eye,dir,centre,.242f,depth,out var z)||!Visible(eye,centre))continue;
            choice=i;depth=z;V point=eye+dir*z;
            hit=new Hit(Contact.Steel,point,-dir);
        }
        return choice;
    }
    void RangerAction(int id,Crew p,Op op){
        if(!TrapHands(id))return;
        if(op==Op.RecordTape){RecordAction(id,p);return;}
        var pocket=Pocket(id);
        if(op>=Op.FetchBrake&&op<=Op.MakeDrum||op==Op.ReturnTrap){
            if(!AtRanger(p))return;
            if(op==Op.ReturnTrap){
                if(pocket==K.Empty)return;
                ReturnTrap(id);PlayHands(p,Gesture.Search);AtWood(ForestCue.Fold,RackPoint(pocket));
                Tell(id,"На стойке   /   "+TrapName(pocket),"");return;
            }
            bool make=op>=Op.MakeBrake;
            var kind=(K)(1+(int)op-(int)(make?Op.MakeBrake:Op.FetchBrake));
            int k=(int)kind;
            if(make){
                if(RigStock(kind)>=6){Tell(id,"У бригады уже шесть таких устройств");return;}
                int wood=TrapTimber(kind),metal=TrapParts(kind);
                if(boards<wood||steel<metal){Tell(id,"Не хватает досок или деталей");return;}
                boards-=wood;steel-=metal;woods.kits[k]++;woodsDirty=true;
                PlayHands(p,Gesture.Turn);AtWood(ForestCue.Press,RackPoint(kind));
                Tell(id,"Собрано   /   "+TrapName(kind)+"   ×"+woods.kits[k],"");return;
            }
            if(pocket==kind){Tell(id,"Уже в подсумке    /    G   Вернуть");return;}
            if(woods.kits[k]<=0){Tell(id,"Стойка пуста    /    R   Собрать");return;}
            ReturnTrap(id);
            woods.kits[k]--;woods.pocket[id]=kind;woodsDirty=true;
            PlayHands(p,Gesture.Search);AtWood(ForestCue.Crank,RackPoint(kind));
            Tell(id,TrapName(kind)+"   /   За оградой нажмите G","");return;
        }
        if(op==Op.SetTrap){
            string reason=Stakeout(id,out V point,out float angle);
            if(reason!=""){Tell(id,reason);return;}
            foreach(var d in woods.devices)if(!d.Placed){
                d.kind=pocket;d.point=point;d.bearing=angle;d.active=0;d.warm=ArmDelay(pocket);
                d.origin=p.p+Arc(angle)*.735f+V.up*.577f;
                woods.pocket[id]=K.Empty;woodsDirty=true;PlayHands(p,Gesture.Boards);
                Tell(id,TrapName(pocket)+"    /    Взводится","");return;
            }
            return;
        }
        var device=FindDevice(p);if(device==null)return;
        if(op==Op.TakeTrap){
            if(pocket!=K.Empty){Tell(id,"Подсумок занят");return;}
            if(device.active>0||hunting&&Flat(device.point-bear)<5.4f){Tell(id,"Не подходите к зверю");return;}
            woods.pocket[id]=device.kind;device.kind=K.Empty;device.warm=0;woodsDirty=true;
            PlayHands(p,Gesture.Search);AtWood(ForestCue.Fold,device.point);
            Tell(id,"В подсумке   /   "+TrapName(woods.pocket[id]),"");
        }else if(op==Op.WakeTrap&&device.Ready&&device.kind!=K.Brake){
            if(TriggerDevice(device,id,true))PlayHands(p,Gesture.Press);
        }
    }
    bool TrapLine(V from,V to)=>!AcrossClosedGate(from,to)&&ClearReach(from+V.up*.671f,to+V.up*1.382f);
    bool AtCable(Device d){
        V to=QInverse(d.bearing,bear-d.point);
        return Mathf.Abs(to.z)<=LineDepth&&Mathf.Abs(to.x)<=LineHalf+.844f&&Mathf.Abs(to.y)<1.9f&&TrapLine(d.point,bear);
    }
    static V QInverse(float yaw,V delta)=>Quaternion.Euler(0,-yaw,0)*delta;
    bool BeaconCanSee(Device d,float range)=>hunting&&stun<=0&&V.Distance(bear,d.point)<=range&&TrapLine(d.point,bear);
    bool TriggerDevice(Device d,int operatorId,bool manual){
        if(!d.Ready||!ForestEnabled||state!=Result.Live)return false;
        if(d.kind==K.Brake){
            if(!hunting||stun>0||woods.brake>0||!AtCable(d))return false;
            bool charge=rushing;
            CancelCharge();withdraw=stalk=snarl=0;ResetPath();
            ward=0;bearPace=0;woods.brake=(charge?5.7f:4.54f)*(1-.294f*Fury);
            specialDelay=Mathf.Max(specialDelay,woods.brake+1.23f);nextCharge=woods.brake+3;
            AtWood(ForestCue.Chain,d.point);
            News(charge?"Трос сорвал рывок   /   Светите в грудь":"Хозяин связан   /   X   Вспышка в грудь","");
        }else if(d.kind==K.Beacon){
            float range=manual?12.4f:TripRange;
            bool caught=BeaconCanSee(d,range),blinded=false;
            foreach(var h in horrors){
                if(!h.Active||h.mode==Hunt.Blind||Flat(h.pos-d.point)>(manual?13:5.7f)||
                    !TrapLine(d.point,h.pos))continue;
                h.Set(Hunt.Blind,4.2f);h.investigate=h.revenge=0;blinded=true;
                for(int k=0;k<Limit;k++)if(hooks[k]==h)towTime[k]=0;
            }
            if(!caught&&!blinded&&!manual)return false;
            if(caught){
                ward=0;Expose();woods.brake=0;
                News("Фотоловушка   /   Сердце открыто","");
            }
            AtWood(ForestCue.Flint,d.point);
            Scatter(d.point,31);
        }else if(d.kind==K.Drum){
            if(!manual){
                if(woods.baited>0||lureTime>0||rushing||windup>0||brace>0||woods.tell>0)return false;
                bool nearby=hunting&&stun<=0&&Flat(d.point-bear)<32;
                if(!nearby)foreach(var h in horrors)if(h.Active&&Flat(h.pos-d.point)<22){nearby=true;break;}
                if(!nearby)return false;
            }
            Lure(d.point,operatorId);woods.baited=lureTime;
            if(woods.baited<=0)return false;
            AtWood(ForestCue.Rattle,d.point);Scatter(d.point,25);
        }else return false;
        d.active=d.kind==K.Brake?woods.brake:TrapLife(d.kind);
        woodsDirty=true;return true;
    }
    bool TripField(){
        if(!ForestEnabled||!hunting||stun>0)return false;
        foreach(var d in woods.devices)if(d.Ready&&(d.kind==K.Brake||d.kind==K.Beacon)&&TriggerDevice(d,prey,false))return true;
        return false;
    }
    void StepRanger(float dt,int nearest){
        var g=woods;
        if(!ForestEnabled||state!=Result.Live)return;
        bool approach=hunting&&Flat(bear)<ChimeRange;
        if(approach&&g.alarm<=0){
            g.alarm=24;woodsDirty=true;
            AtWood(ForestCue.Toll,Ranger+V.up*3);
        }
        g.alarm=Mathf.Max(0,g.alarm-dt);
        if(g.alarm<1&&approach)g.alarm=1;
        foreach(var d in g.devices){
            if(!d.Placed)continue;
            if(d.warm>0){
                float land=ArmDelay(d.kind)-Touchdown;
                if(d.warm>land&&d.warm-dt<=land)AtWood(ForestCue.Stake,d.point);
                d.warm=Mathf.Max(0,d.warm-dt);
                if(d.warm>0)continue;
                AtWood(ForestCue.Turn,d.point);woodsDirty=true;
            }
            if(d.active>0){
                float old=d.active;
                d.active=Mathf.Max(0,d.active-dt);
                if(d.kind==K.Drum&&old>4&&d.active<=4)AtWood(ForestCue.Rattle,d.point);
                if(d.active<=0){d.kind=K.Empty;woodsDirty=true;}
                continue;
            }
            if(d.kind==K.Drum||d.kind==K.Beacon)TriggerDevice(d,nearest,false);
        }
    }
}
