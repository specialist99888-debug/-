using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // One crew, one manifest. The freighter sets down after nights 3, 6, 9...
    public const float Landing=5;
    public const int FinalTier=10000;
    public enum Vote:byte { None, Extract, Renew }
    public readonly Vote[] ballot=new Vote[Limit];
    public int serviceBonus,previousKills;
    public int ShiftNumber=>DaysPerQuota*(cycle-1)+day;
    public int SigningBonus=>190+Math.Min(16,cycle-1)*65+70*(peak-1);
    public int NextBonus=>190+Math.Min(16,cycle)*65+70*(Math.Max(1,Alive)-1);
    public bool Landed=>state==Result.Evacuation&&time>=Landing&&time<Boarding;
    public bool OnDeck(Crew p)=>Landed&&p!=null&&!p.Dead&&Mathf.Abs(p.p.x)<3.14f&&
        p.p.z<=-19.72f&&p.p.z>=-26.2f&&p.p.y>=2.95f&&p.p.y<=5;
    public bool AtCounter(Crew p)=>OnDeck(p)&&p.p.z< -23.44f&&Mathf.Abs(p.p.x)<2.57f;
    public bool AtFlight(Crew p)=>Landed&&p!=null&&!p.Dead&&(OnDeck(p)||p.Near(Pier,3.8f)&&Mathf.Abs(p.p.y)<3||
        Mathf.Abs(p.p.x)<3.15f&&p.p.z<=-13&&p.p.z> -19.75f&&Mathf.Abs(p.p.y+(.364f*(p.p.z+11)))<1.6f);
    public int Votes(Vote option){
        int count=0;
        for(int i=0;i<Limit;i++)if(crew[i]!=null&&!crew[i].Dead&&ballot[i]==option)count++;
        return count;
    }
    public int Alive {
        get{int n=0;foreach(var p in crew)if(p!=null&&!p.Dead)n++;return n;}
    }
    public int Majority=>Alive/2+1;
    public bool Signed {
        get{for(int i=0;i<Limit;i++)if(ballot[i]!=Vote.None&&AtFlight(crew[i]))return true;return false;}
    }
    public bool ReadyToVote=>CanBoard&&Landed;
    void Choose(int id,Op op){
        if(!ReadyToVote||op==Op.Renew&&cycle>=FinalTier)return;
        AwardFlight();
        // A field worker can vote remotely. At least one voter must sign at
        // the ramp or aboard the ship before the crew decision takes effect.
        ballot[id]=op==Op.Evacuate?Vote.Extract:Vote.Renew;
        if(!Signed)Tell(id,"Один из голосующих должен подойти к трапу");
        else Tell(id,op==Op.Evacuate?"Голос за вылет":"Голос за новый контракт");
        ResolveBallot();
    }
    void ResolveBallot(){
        if(!ReadyToVote||!Signed)return;
        if(Votes(Vote.Extract)>=Majority)LeaveForest();
        else if(Votes(Vote.Renew)>=Majority)NextContract();
    }
    void LeaveForest(){state=Result.Escaped;News("Бригада на борту","win");}
    void AwardFlight(){
        if(ReadyToVote&&serviceBonus==0){
            serviceBonus=SigningBonus;cash+=serviceBonus;
            News("Рейс принят   /   Премия "+serviceBonus+" кр.   /   Голосуйте в TAB","sale");
        }
    }
    bool Stopover(float dt){
        if(state!=Result.Evacuation)return false;
        AwardFlight();
        ResolveBallot();
        if(state!=Result.Evacuation)return true;
        if(time+dt<Boarding)return false;
        // Completing a quota keeps the campaign alive even when nobody
        // signs at the ramp. Only a paid, signed majority can end it early.
        if(CanBoard){
            if(cycle>=FinalTier)LeaveForest();else NextContract();
        }else{time=Boarding;state=Result.Defaulted;Tell(-1,"","loss");}
        return true;
    }
    void NextContract(){
        // All connected players keep personal kit, loose supplies in reach,
        // common funds, repairs, and surviving defences. Reset assignments,
        // exhausted supplies in the world and timers from the previous hunt.
        previousKills+=kills;
        kills=paid=serviceBonus=0;
        ClearRest();
        ClearAbsentees();Array.Clear(lost,0,lost.Length);lockers=null;
        cycle++;day=1;state=Result.Live;time=0;peak=0;
        Array.Clear(stations,0,stations.Length);Array.Clear(ballot,0,Limit);
        scavenged=0;looted=0;perks=wheels=0;keyring=0;
        courier=-1;sawLoad=2;sawReady=false;sawTime=radioDelay=surge=0;
        Array.Clear(stars,0,Limit);Array.Clear(beacons,0,Limit);freight.Place(1);NextOrder();ResetLoot();ResetSignals();
        preparedDay=prey=0;CancelCharge();NightReset();InitHorrors();
        bossMax=bossHP=stun=scorch=withdraw=stalk=rest=ward=wound=departure=bearFall=bearPace=0;
        bear=face=V.zero;onWatch=false;raidDelay=chargeDelay=0;
        fuel=Mathf.Min(100,fuel+28);
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null)continue;peak++;
            if(!InCamp(p)&&!AtLoadingZone(p)&&p.cargo>0){
                if(p.insured)p.insured=false;else EmptyLoad(p);
            }
            p.down=p.recall=0;p.recalled=false;
            p.fall=p.cold=p.progress=p.panic=p.speed=p.cool=p.blind=p.receiver=p.callDelay=p.signal=p.reload=p.move=p.strafe=p.actionTime=0;
            p.device=p.sprint=p.holding=p.scoped=p.cycling=p.aimHeld=false;p.beam=false;
            p.task=-1;p.hp=p.charge=p.stamina=100;p.yaw=0;p.pitch=-3;p.flashes=Math.Max(2,p.flashes);
            p.p=Spawn(i);
            var controller=bodies[i];controller.enabled=false;controller.transform.position=p.p;controller.enabled=true;
        }
        target=Quota(cycle);
        News("Квота "+cycle+"   /   "+target+" кр. за 3 смены   /   Снаряжение сохранено","dawn");
        OnRenewed?.Invoke();
    }
    static bool AtLoadingZone(Crew p)=>p.p.z< -11&&p.p.z> -27&&Mathf.Abs(p.p.x)<3.25f&&p.p.y> -1&&p.p.y<5;
    void WriteFlight(BinaryWriter w){
        w.Write((byte)readyForNight);w.Write(restWindow);
        w.Write(serviceBonus);w.Write(previousKills);
        int bits=0;for(int i=0;i<Limit;i++)bits|=(int)ballot[i]<<(i*2);
        w.Write((ushort)bits);
    }
    void ReadFlight(BinaryReader r){
        readyForNight=r.ReadByte();restWindow=r.ReadSingle();
        if(readyForNight>=1<<Limit||!(restWindow>=0&&restWindow<=60))throw new InvalidDataException("Сумерки");
        serviceBonus=r.ReadInt32();previousKills=r.ReadInt32();
        int bits=r.ReadUInt16();
        for(int i=0;i<Limit;i++){
            ballot[i]=(Vote)((bits>>(i*2))&3);
            if(ballot[i]>Vote.Renew)throw new InvalidDataException("Голосование");
        }
    }
}
