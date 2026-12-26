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
    public static V Gate(int i)=>Quaternion.Euler(0,90*i,0)*V.forward*11.74f;
    public static int GateAt(V p){
        for(int i=0;i<4;i++){
            var local=Quaternion.Euler(0,-90*i,0)*p;
            if(Mathf.Abs(local.z-11.74f)<3.05f&&Mathf.Abs(local.x)<4.4f)return i;
        }
        return -1;
    }
    bool Occupied(int gate){
        foreach(var p in crew)if(p!=null){
            V q=Quaternion.Euler(0,-90*gate,0)*p.p;
            if(Mathf.Abs(q.z-11.74f)<.94f&&Mathf.Abs(q.x)<4.36f)return true;
        }
        return false;
    }
    public static bool InCamp(Crew p)=>Mathf.Abs(p.p.x)<13.4f&&Mathf.Abs(p.p.z)<13.4f;
    public int Planks(int i)=>gates[i]>0?1:2;
    public int Payment(Op op)=>Mathf.Max(0,Mathf.Min(target-paid,op==Op.Pay100?Mathf.Min(100,cash):
         op==Op.Pay500?Mathf.Min(500,cash):op==Op.Reserve?cash-45:cash));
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
            if(meds<1||p.hp>=100)return;meds--;p.hp=Mathf.Min(100,p.hp+42);PlayHands(p,Gesture.Wrap);Tell(id,"Перевязка","repair");return;
        }
        if(op==Op.GateLever){
            int i=GateAt(p.p);if(i<0||gates[i]==0)return;
            if(open[i]&&Occupied(i)){Tell(id,"Отойдите от створок");return;}
            PlayHands(p,Gesture.Pull);open[i]=!open[i];Tell(id,open[i]?"Ворота открыты":"Ворота закрыты","repair");return;
        }
        if(!InCamp(p))return;
        if(op==Op.Sell){
            if(p.Near(Dock)&&p.cargo>0&&Rescue(p)<0)Do(id,Op.Use);
            return;
        }
        if(op>=Op.Pay100&&op<=Op.Reserve){
            if(!p.Near(Dock))return;
            int amount=Payment(op);if(amount<=0)return;
            paid+=amount;cash-=amount;News("Взнос принят   +"+amount+" кр.","sale");return;
        }
        if(op==Op.Recycle){
            if(p.timber+p.load[2]<=0){Tell(id,"Нет дров или деталей");return;}
            Recycle(p);Tell(id,"Материалы на складе","repair");return;
        }
        bool Pay(int logs,int parts,int coins=0){
            if(boards<logs||steel<parts||cash<coins){Tell(id,"Не хватает материалов или денег");return false;}
            boards-=logs;steel-=parts;cash-=coins;return true;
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
            traps[side]=true;Tell(-1,Sides[side]+"   /   Растяжка взведена","trap");return;
        }
        switch(op){
            case Op.Stock: if(!Pay(0,0,85))return;boards+=3;steel++;break;
            case Op.Repair:
                if(!broken)return;
                if(steel>0)steel--;
                else if(cash>=45)cash-=45;
                else if(p.load[2]>0){p.load[2]--;p.haul-=90;p.cargo--;}
                else {Tell(id,"Нужна деталь или 45 кр.");return;}
                PlayHands(p,Gesture.Repair);broken=false;raidDelay=18;break;
            case Op.Battery: if(cell||!Pay(0,1,55))return;cell=true;break;
            case Op.Shells:
                if(!p.shellGun&&!p.longGun){Tell(id,"Нужно оружие");return;}
                if(!Pay(0,1))return;
                if(p.shellGun)p.ammo+=8;if(p.longGun)p.rounds+=5;break;
            case Op.FlarePack: if(!Pay(1,1))return;p.flashes+=3;break;
            case Op.Rig: if(rig||!Pay(2,2,70))return;rig=true;break;
            default:return;
        }
        Tell(id,"Склад обновлён","repair");
    }
    void ShiftSystems(float dt)
    {
        if(!hunting||stun>0||withdraw>0){assault=-1;breach=0;}
        if(!night){raidDelay=0;if(open[2]==false&&state==Result.Evacuation)open[2]=true;}
        if(raidDelay>0)raidDelay-=dt;
        if(chargeDelay>0)chargeDelay-=dt;
        if(backup>0)backup=Mathf.Max(0,backup-dt);
        if(backup<=0&&cell&&(broken||fuel<=0)){
            cell=false;backup=relay?105:65;News("Включён резервный аккумулятор","bell");
        }
        if(rig&&powered&&chargeDelay<=0&&hunting&&Flat(bear)<20&&ward<=0&&stun<=0){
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
        for(int i=0;i<4;i++){
            if(!traps[i])continue;
            V gate=Gate(i),offset=bear-gate;
            if(Flat(offset)>=6.9f||V.Dot(gate,offset)<0)continue;
            if(Mathf.Abs(V.Dot(V.Cross(V.up,gate.normalized),offset))>4.5f)continue;
            traps[i]=false;ward=0;Expose();raidDelay=4;
            News(Sides[i]+"   /   Сработала растяжка","trap");return true;
        }
        return false;
    }

    // Called by the host during pursuit. Hold the same objective until contact or a retreat.
    bool Siege(ref V destination,float dt)
    {
        if(!night||time<Dusk+2||raidDelay>0||Flat(destination)>18||Flat(bear)>46||windup>0){
            assault=-1;breach=0;return false;
        }
        // The crew can close a gate while the bear is heading for the generator.
        if(assault<0||assault==4){
            int n=(Mathf.RoundToInt(Mathf.Atan2(bear.x,bear.z)*Mathf.Rad2Deg/90)+4)%4;
            if(Mathf.Max(Mathf.Abs(bear.x),Mathf.Abs(bear.z))>=11.74f&&(traps[n]||gates[n]>0&&!open[n])){
                assault=n;breach=0;
            }else if(assault<0){
                if(broken||Flat(destination-bear)<=6.2f)return false;
                assault=4;
            }
        }
        int side=assault;
        destination=side<4?Gate(side):Engine;
        float range=Flat(bear-destination);
        // Keep closing on an armed wire until the bear crosses its lane.
        if(side<4&&traps[side]){breach=0;return true;}
        if(side<4&&(open[side]||gates[side]==0)){assault=-1;breach=0;return false;}
        if(range>6.1f){breach=0;return true;}
        if(breach<=0){breach=1.94f;Tell(-1,"","roar");return true;}
        breach=Mathf.Max(0,breach-dt);
        if(breach>0)return true;
        if(side<4){
            gates[side]--;ruin[side]=gates[side]==0;
            News(Sides[side]+(ruin[side]?"   /   Прорыв":"   /   Створки трещат"),"crash");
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
