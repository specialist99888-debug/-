using UnityEngine;
using System.IO;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    public readonly byte[] gates=new byte[4];
    public readonly bool[] traps=new bool[4],open=new bool[4],ruin=new bool[4];
    public static readonly string[] Sides={"Север","Восток","Юг","Запад"};
    public int boards=4,steel=2;
    public bool broken,rig,cell;
    public float breach,backup;
    public int assault=-1;
    float raidDelay,chargeDelay;
    public const float WireOffset=1.89f,WinchHalfWidth=2.58f;
    public static V TripWire(int side)=>Outside(side,WireOffset);
    public static V Gate(int i)=>Quaternion.Euler(0,90*i,0)*V.forward*11.74f;
    public static int GateAt(V p){
        for(int i=0;i<4;i++){
            var local=Quaternion.Euler(0,-90*i,0)*p;
            if(Mathf.Abs(local.z-11.74f)<3.05f&&Mathf.Abs(local.x)<4.4f)return i;
        }
        return -1;
    }
    bool Occupied(int gate){
        if(hunting&&GateAt(bear)==gate&&Mathf.Abs(V.Dot(bear-Gate(gate),Gate(gate).normalized))<1.28f)return true;
        foreach(var p in crew)if(p!=null){
            V q=Quaternion.Euler(0,-90*gate,0)*p.p;
            if(Mathf.Abs(q.z-11.74f)<.94f&&Mathf.Abs(q.x)<4.36f)return true;
        }
        return false;
    }
    public static bool InCamp(Crew p)=>p!=null&&Mathf.Abs(p.p.x)<11.88f&&Mathf.Abs(p.p.z)<11.88f&&Mathf.Abs(p.p.y)<3;
    public int Planks(int i)=>gates[i]>0?1:2;
    public void Recycle(Crew p)
    {
        int n=p.timber,m=p.load[2];
        boards+=n*(stations[0]==2?3:2);steel+=m;
        p.haul-=n*30+p.premiumWood*30+90*m;
        p.timber=p.premiumWood=0;p.load[0]=p.load[2]=0;p.cargo-=m+n;
    }
    void CampOrder(int id,Op op)
    {
        Crew p=crew[id];
        if(op==Op.Radio){
            if(!transmitter||radioDelay>0||p.charge<18){Tell(id,"Передатчик недоступен");return;}
            PlayHands(p,Gesture.Beacon);radioDelay=64;p.charge-=18;
            V position=District.Ground(p.p+Quaternion.Euler(0,p.yaw,0)*V.forward*33);
            Lure(position,id);News("Ложный вызов в эфире","lure");return;
        }
        if(op==Op.Bandage){
            if(p.hp>=100||p.actionTime>0||p.task>=0||p.reload>0||p.cycling||Carrying(id))return;
            if(FreeDressings<1){Tell(id,meds==0?"Нет бинтов":"Последний бинт у напарника");return;}
            PlayHands(p,Gesture.Wrap);p.sprint=false;Tell(id,"","cloth");return;
        }
        if(op==Op.GateLever){
            int i=GateAt(p.p);if(i<0||gates[i]==0)return;
            if(open[i]&&Occupied(i)){Tell(id,"Отойдите от створок");return;}
            PlayHands(p,Gesture.Pull);open[i]=!open[i];Tell(id,open[i]?"Ворота открыты":"Ворота закрыты","repair");return;
        }
        if(!InCamp(p)&&!AtCabinBench(p))return;
        if(op==Op.Recycle){
            if(p.timber+p.load[2]<=0){Tell(id,"Нет дров или деталей");return;}
            Recycle(p);Tell(id,"Материалы на складе","repair");return;
        }
        bool Pay(int logs,int parts,int coins=0){
            if(boards<logs||steel<parts||cash<coins){Tell(id,"Не хватает материалов или денег");return false;}
            boards-=logs;steel-=parts;Spend(coins);return true;
        }
        if(op>=Op.GateN&&op<=Op.GateW){
            int side=op-Op.GateN;
            if(gates[side]>=3)return;
            if(gates[side]==0&&Occupied(side)){Tell(id,"Освободите проём ворот");return;}
            if(!Pay(Planks(side),0))return;
            if(gates[side]==0)open[side]=false;
            gates[side]=3;ruin[side]=false;
            Tell(-1,Sides[side]+"   /   Ворота укреплены","repair");return;
        }
        if(op>=Op.SnareN&&op<=Op.SnareW){
            int side=op-Op.SnareN;
            if(traps[side]||!Pay(1,1))return;
            traps[side]=true;AtWood(ForestCue.Stake,TripWire(side));Tell(-1,Sides[side]+"   /   Растяжка взведена","");return;
        }
        switch(op){
            case Op.Stock: if(!Pay(0,0,85))return;boards+=3;steel++;break;
            case Op.Repair:
                if(!broken)return;
                if(steel>0)steel--;
                else if(cash>=45)Spend(45);
                else if(p.load[2]>0){p.load[2]--;p.haul-=90;p.cargo--;}
                else {Tell(id,"Нужна деталь или 45 кр.");return;}
                PlayHands(p,Gesture.Repair);broken=false;raidDelay=18;break;
            case Op.Battery: if(cell||!Pay(0,1,55))return;cell=true;break;
            case Op.Shells:
                if(!p.shellGun&&!p.longGun){Tell(id,"Нужно оружие");return;}
                if(!CanCraftAmmo(p)){Tell(id,"В подсумке нет места для партии");return;}
                if(!Pay(0,1))return;
                Refill(p,8,5,0);break;
            case Op.FlarePack:
                if(FlashRoom(p)<3){Tell(id,"Нужны три свободных места для вспышек");return;}
                if(!Pay(1,1))return;
                Refill(p,0,0,3);break;
            case Op.Rig: if(rig||!Pay(2,2,70))return;rig=true;break;
            default:return;
        }
        Tell(id,"Склад обновлён","repair");
    }
    void ShiftSystems(float dt)
    {
        if(!hunting||stun>0||withdraw>0){assault=-1;breach=0;}
        // The recorder brings a real siege into daylight. Tripping a snare,
        // discharging the fence and breaking a plank still buy recovery time.
        if(!night&&!Recording)raidDelay=0;
        if(!night&&!open[2]&&state==Result.Evacuation)open[2]=true;
        if(raidDelay>0)raidDelay-=dt;
        if(chargeDelay>0)chargeDelay-=dt;
        if(backup>0)backup=Mathf.Max(0,backup-dt);
        if(backup<=0&&cell&&(broken||fuel<=0)){
            cell=false;backup=relay?105:65;News("Включён резервный аккумулятор","bell");
        }
        lampTrip=Mathf.Max(0,lampTrip-dt);
        if(rig&&powered&&lampTrip<=0&&chargeDelay<=0&&hunting&&Flat(bear)<20&&ward<=0&&stun<=0&&
            ClearReach(LampOrigin+V.up*.57f,Heart)){
            if(Expose()){chargeDelay=36;News("Сработала дуговая лампа","flash");}
        }
        FieldTick(dt);
    }
    // The host may simulate the same frame the gate is built. Check its plane
    // directly as the view updates the matching BoxCollider after the tick.
    bool AcrossClosedGate(V a,V b)
    {
        for(int i=0;i<4;i++){
            if(gates[i]==0||open[i])continue;
            V gate=Gate(i),normal=gate.normalized;
            float start=V.Dot(a-gate,normal),end=V.Dot(b-gate,normal);
            if(start*end>0||Mathf.Abs(start-end)<.001f)continue;
            V hit=V.Lerp(a,b,start/(start-end));
            if(Flat(hit-gate)<4.1f)return true;
        }
        return false;
    }

    // A tripwire is independent of the wooden gate, the chosen siege target
    // and the attack cooldown. A charge or decoy can run into it too.
    bool TripSnare()
    {
        if(TripField())return true;
        for(int i=0;i<4;i++){
            if(!traps[i])continue;
            V axis=Gate(i).normalized,offset=bear-TripWire(i);
            // A forepaw reaches a little farther than the chest, especially
            // on all fours. Do not trigger at the previous six-metre radius.
            float travel=V.Dot(axis,offset);
            if(travel< -1.742f||travel>(rushing?2.16f:1.821f))continue;
            if(Mathf.Abs(V.Dot(V.Cross(V.up,axis),offset))>WinchHalfWidth+1.327f)continue;
            traps[i]=false;ward=0;Expose();raidDelay=4;
            AtWood(ForestCue.Chain,TripWire(i));News(Sides[i]+"   /   Сработала растяжка","");return true;
        }
        return false;
    }

    // A gate blocks an animal as well as a worker. An animal charging a
    // newly built wall still hits it if construction finished before contact.
    int flankingGate=-1,patrolSide=-1;
    float routeHold,patrolTime,quietTime,nextProbe;
    void ResetPerimeter(){
        flankingGate=patrolSide=-1;routeHold=patrolTime=quietTime=nextProbe=0;
    }
    bool Sealed(int i)=>gates[i]>0&&!open[i];
    int NearestWall()=> (Mathf.RoundToInt(Mathf.Atan2(bear.x,bear.z)*Mathf.Rad2Deg/90)+4)%4;
    static float SquareRange(V p)=>Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z));
    static V Outside(int i,float extra=4.2f)=>Gate(i)*(1+extra/11.74f);

    // Check an adjoining doorway only after learning the ordinary approach
    // is defended. Commit to one side long enough to actually get there.
    bool FlankDefendedGate(ref V destination,float dt,int n){
        if(flankingGate<0&&nextProbe<=0&&Sealed(n)&&!traps[n]&&gates[n]==3&&
            (day>1||cycle>1||escapes>1)&&Flat(bear)>17.2f&&breach==0){
            nextProbe=28;
            for(int j=0;j<2;j++){
                int k=(n+4+(j==0?shoulder:-shoulder))%4;
                // The west workshop only leaves a person-sized opening.
                if(k==3||Sealed(k))continue;
                flankingGate=k;routeHold=9;break;
            }
        }
        if(flankingGate<0)return false;
        int side=flankingGate;
        routeHold-=dt;
        if(routeHold<=0||Flat(bear-Outside(side))<2.1f||Sealed(side)||SquareRange(bear)<11){
            flankingGate=-1;return false;
        }
        assault=-1;breach=0;
        huntingMode=HuntingMode.Circling;
        destination=Outside(side);return true;
    }

    // A lost trail leads to a slow inspection of exits, with occasional
    // silent pauses. Only seeing or hearing a worker can restart pursuit.
    void Patrol(float dt){
        if(patrolSide<0){patrolSide=NearestWall();patrolTime=6;}
        V aim=SquareRange(bear)<11?Gate(patrolSide)*.67f:Outside(patrolSide,5.4f);
        patrolTime-=dt;
        if(quietTime>0){
            quietTime-=dt;
            huntingMode=HuntingMode.Listening;
            Turn(-bear,dt*.48f);
            if(quietTime<=0){
                patrolSide=(patrolSide+4+shoulder)%4;patrolTime=7;
            }
            return;
        }
        if(Flat(aim-bear)<1.9f||patrolTime<=0||stoppedAtCover){
            quietTime=1.6f+.42f*((patrolSide+day)%4);
            ResetPath();return;
        }
        huntingMode=HuntingMode.Circling;
        WalkTo(aim,6.6f,dt);
    }

    // The host chooses between raiding the diesel and pursuing exposed prey.
    // The approach is different from the object struck: no aiming for a point
    // inside a building and no striking the motor through the back wall.
    bool Siege(ref V destination,float dt)
    {
        if(!Recording&&(!night||time<Dusk+2)||raidDelay>0||Flat(destination)>18||Flat(bear)>46||windup>0||
            !spotted&&breach<=0&&SquareRange(destination)>11.88f&&trailLost<6||
            spotted&&breach<=0&&(!InCamp(crew[prey])||Flat(destination-bear)<9.2f&&CanStrike(crew[prey]))){
            assault=-1;breach=0;flankingGate=-1;return false;
        }
        if(assault<0||assault==4){
            int n=NearestWall();
            if(SquareRange(bear)>=11.74f&&FlankDefendedGate(ref destination,dt,n))return true;
            if(SquareRange(bear)>=11.74f&&(traps[n]||Sealed(n))){
                assault=n;breach=0;
            }else if(assault<0){
                if(broken||Flat(destination-bear)<=6.2f&&spotted)return false;
                assault=4;
            }
        }
        int side=assault;
        huntingMode=HuntingMode.Siege;
        V strike=side<4?Gate(side):Engine;
        if(side<4){
            destination=traps[side]?TripWire(side):Outside(side,3.35f);
            if(traps[side]){breach=0;return true;}
            if(!Sealed(side)){assault=-1;breach=0;return false;}
            V axis=strike.normalized;
            float lateral=Mathf.Abs(V.Dot(bear,V.Cross(V.up,axis)));
            if(Flat(bear-strike)>6.1f||lateral>4f){breach=0;return true;}
        }else{
            bool south=bear.z< -1.96f&&bear.x>.38f;
            destination=south?new V(3,0,-3.68f):new V(-.46f,0,2.1f);
            if(Flat(bear-strike)>6.1f||Flat(bear-destination)>2.1f||AcrossClosedGate(bear,strike)){
                breach=0;return true;
            }
        }
        destination=strike;
        if(breach<=0){breach=1.94f;Tell(-1,"","roar");return true;}
        breach=Mathf.Max(0,breach-dt);
        if(breach>0)return true;
        if(side<4){
            gates[side]--;ruin[side]=gates[side]==0;
            News(Sides[side]+(ruin[side]?"   /   Прорыв":"   /   Створки трещат"),"crash");
            if(ruin[side]&&SnapAt(Flat(strike-bear)+.75f))Tell(-1,"","maul");
            raidDelay=ruin[side]?8:1.75f;
        }else{
            broken=true;News("Генератор разбит","poweroff");raidDelay=19;
        }
        withdraw=1.01f;rest=1.75f;assault=-1;return true;
    }
    void WriteRun(BinaryWriter w){
        w.Write(boards);w.Write(steel);w.Write(gates);
        for(int i=0;i<4;i++){w.Write(open[i]);w.Write(traps[i]);w.Write(ruin[i]);}
        w.Write(broken);w.Write(cell);w.Write(rig);w.Write(backup);w.Write(assault);w.Write(breach);
        w.Write(scavenged);w.Write(perks);w.Write(sawTime);w.Write(sawLoad);w.Write(sawReady);
        w.Write(courier);w.Write(meds);w.Write(keyring);w.Write(radioDelay);w.Write(wheels);w.Write(surge);
    }
    void ReadRun(BinaryReader r){
        boards=r.ReadInt32();steel=r.ReadInt32();
        for(int i=0;i<4;i++){gates[i]=r.ReadByte();if(gates[i]>3)throw new InvalidDataException();}
        for(int i=0;i<4;i++){open[i]=r.ReadBoolean();traps[i]=r.ReadBoolean();ruin[i]=r.ReadBoolean();}
        broken=r.ReadBoolean();cell=r.ReadBoolean();rig=r.ReadBoolean();backup=r.ReadSingle();assault=r.ReadInt32();breach=r.ReadSingle();
        scavenged=r.ReadUInt64();perks=r.ReadByte();sawTime=r.ReadSingle();sawLoad=r.ReadInt32();sawReady=r.ReadBoolean();
        courier=r.ReadInt32();meds=r.ReadInt32();keyring=r.ReadInt32();radioDelay=r.ReadSingle();wheels=r.ReadByte();surge=r.ReadSingle();
        if(!(surge>=0&&surge<=SurgeDelay))throw new InvalidDataException("Периметр");
        if(assault< -1||assault>4||courier< -1||courier>=Limit)throw new InvalidDataException();
    }
}
