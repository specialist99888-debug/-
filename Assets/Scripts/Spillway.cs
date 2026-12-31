using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // One irreversible diversion per landing. A failed drain can be repeated.
    // Once the barrier is up it never closes on a worker, crate or backpack.
    public const float DamX=20.53f,Gallery=1.22f,Intake=-12.82f,Sill=.066f,FullPool=1.026f;
    public const float CrossTime=4.8f,PumpTime=4.5f,DryTime=23,RefillTime=5.5f;
    public static V DamOrigin=>District.Sites[5];
    public static readonly V SelectorAt=new(16.863f,Gallery,-13.492f);
    public static V Selector=>DamOrigin+SelectorAt;
    public static V ChannelEnd=>DamOrigin+new V(DamX,0,.865f);
    public V LockBase=>ChannelEnd+V.up*(sluice.drain?Sill:Gallery);
    public V SpillCase=>LockBase+new V(0,.314f,-1.56f);
    public int BridgePay=>430+(RouteRoll(64)>>3)%5*32;
    public int VaultPay=>1160+(RouteRoll(106)>>3)%4*55-65*sluice.failures;
    public sealed class Sluice
    {
        public bool drain,committed,boosted,looted,awake;
        public float start,left,flood,delay,needle,reset;
        public int pins,failures;
        public bool Dry=>drain&&left>0&&start<=0;
        public bool Bridge=>!drain&&committed&&start<=0;
        public bool Running=>start>0||left>0||flood>0||delay>0||reset>0;
        public float Water=>!drain?FullPool:start>0?FullPool*start/PumpTime:
            left>0?0:FullPool*(1-flood/RefillTime);
        public float Deck=>!committed||drain?0:1-start/CrossTime;
        public bool Open=>committed&&(start<=0||failures>0);
        public float Pointer=>Mathf.PingPong(needle,1);
        public void Write(BinaryWriter w){
            w.Write((byte)((drain?1:0)|(committed?2:0)|(boosted?4:0)|(looted?8:0)|(awake?16:0)));
            w.Write((byte)pins);w.Write((byte)failures);
            w.Write(start);w.Write(left);w.Write(flood);w.Write(delay);w.Write(needle);w.Write(reset);
        }
        public void Read(BinaryReader r){
            int flags=r.ReadByte();drain=(flags&1)!=0;committed=(flags&2)!=0;boosted=(flags&4)!=0;
            looted=(flags&8)!=0;awake=(flags&16)!=0;
            pins=r.ReadByte();failures=r.ReadByte();
            start=r.ReadSingle();left=r.ReadSingle();flood=r.ReadSingle();delay=r.ReadSingle();needle=r.ReadSingle();reset=r.ReadSingle();
            if(flags>31||pins>3||failures>3||looted!=(pins==3)||
               !committed&&(start>0||pins>0||failures>0)||
               (!drain||!committed)&&(boosted||awake||failures>0||flood>0||left>0||reset>0)||
               start>0&&(left>0||flood>0||pins>0)||left>0&&flood>0||
               !(start>=0&&start<=(drain?PumpTime:CrossTime)&&left>=0&&left<=DryTime+9&&
               flood>=0&&flood<=RefillTime&&delay>=0&&delay<=1.5f&&needle>=0&&needle<=2&&reset>=0&&reset<=9))
                throw new InvalidDataException("Состояние затвора");
        }
    }
    public Sluice sluice=new();
    public float CatchPoint{
        get{
            int i=sluice.pins;
            float mid=i==1?.5f:((RouteRoll(79)>>3)%2==0)==(i==0)?.255f:.745f;
            return mid+((RouteRoll(80+i)>>3)%5-2)*.018f;
        }
    }
    public const float CatchRadius=.148f;
    public bool CanLatch=>Mathf.Abs(sluice.Pointer-CatchPoint)<=CatchRadius;
    public static bool InTrough(V v){
        var d=v-DamOrigin;
        return Mathf.Abs(d.x-DamX)<2.091f&&d.z>Intake&&d.z<.296f;
    }
    public float SpillDepth(V v)=>fieldOps&&sluice.drain&&InTrough(v)?
        Mathf.Max(0,DamOrigin.y+sluice.Water-v.y):0;
    public float WalkWater(V v){float local=SpillDepth(v);return local>0?local:District.Depth(v);}
    Fixture CanalFixture(Crew p){
        if(Front(p,Selector,2.52f,1.112f,.574f))return Fixture.Selector;
        if(!sluice.committed||sluice.looted||!sluice.Open)return Fixture.None;
        return Front(p,LockBase,2.58f,sluice.drain?.806f:1.04f,.624f)?Fixture.DamLock:Fixture.None;
    }
    void UseCanal(int id,Crew p,Fixture f,Op op){
        var m=sluice;
        if(stations[5]!=2){Tell(id,"Запустите оба щита дамбы");return;}
        if(m.delay>0||m.start>0)return;
        if(f==Fixture.Selector){
            if(m.Dry){
                if(op!=Op.Use||m.boosted||m.left>DryTime-3)return;
                m.boosted=true;m.left+=9;fieldDirty=true;
                PlayHands(p,Gesture.Turn);News("Второй насос   /   Ещё 9 с на отход","latch");
                return;
            }
            if(m.looted||m.Bridge||m.flood>0||m.reset>0)return;
            if(!m.committed&&op==Op.Use){
                m.drain=!m.drain;m.delay=.41f;fieldDirty=true;
                PlayHands(p,Gesture.Turn);Tell(id,"","dial");return;
            }
            if(op!=Op.AltUse)return;
            if(!m.drain){
                foreach(var other in crew)if(other!=null&&InTrough(other.p)){
                    Tell(id,"В канале человек. Выведите его на галерею.");return;
                }
            }
            m.start=m.drain?PumpTime:CrossTime;m.committed=true;
            m.boosted=m.awake=false;m.needle=0;m.pins=0;fieldDirty=true;
            PlayHands(p,Gesture.Pull);
            News(m.drain?"Откачка   /   К сейфу по дну канала":"Подъём моста   /   Пройдите до грузовой ячейки","damPump");
            return;
        }
        if(op!=Op.Use||m.looted||!m.Bridge&&!m.Dry)return;
        if(m.Dry&&!CanLatch){
            m.left=Mathf.Max(.035f,m.left-2);m.delay=.89f;fieldDirty=true;
            PlayHands(p,Gesture.Turn);Tell(id,"Срыв   −2 с   /   Ловите белую риску","poweroff");return;
        }
        if(m.Dry&&m.pins<2){
            m.pins++;m.delay=.46f;fieldDirty=true;
            PlayHands(p,Gesture.Turn);Tell(id,"Засов   "+m.pins+" / 3","latch");return;
        }
        if(!PlaceFind(SpillCase,m.drain?PackageKind.Vault:PackageKind.Wild,m.drain?VaultPay:BridgePay)){
            Tell(id,"Освободите одно место для груза");return;
        }
        m.pins=3;m.looted=true;fieldDirty=true;
        PlayHands(p,Gesture.Pull);
        News(m.drain?"Сейф на настиле   /   Выход на юге":"Груз на мосту   /   "+BridgePay+" кр.","loot");
    }
    void SpillEncounter(){
        // A single tell, well outside a worker's reach. Leave existing
        // encounters in place. On the way out the dry ramp breaks a hook.
        for(int i=0;i<Limit;i++){
            var p=crew[i];var h=horrors[i];
            if(p==null||p.Dead||SpillDepth(p.p)<.22f||h.Active||h.mode==Hunt.Collapse)continue;
            for(int j=0;j<6;j++){
                var spot=DamOrigin+new V(DamX+(j%2==0?-.63f:.63f),0,j<2?-8.65f:j<4?-1.57f:-4.8f);
                bool clear=true;
                foreach(var other in crew)if(other!=null&&other.Near(spot,3.8f))clear=false;
                if(!clear||TooCloseToWall(spot,1.1f))continue;
                var old=h.species;h.species=Species.Drowned;
                if(!CreatureSpace(h,spot)){h.species=old;continue;}
                h.Appear(i,spot,p.p,2.29f);sluice.awake=fieldDirty=true;
                News("Под водой цепь   /   Светите в Топляка","damHook");return;
            }
        }
    }
    void CanalTick(float dt){
        var m=sluice;
        if(!m.Running)return;
        m.delay=Mathf.Max(0,m.delay-dt);
        if(m.start>0){
            m.start=Mathf.Max(0,m.start-dt);
            if(m.start==0){
                if(m.drain)m.left=DryTime;
                fieldDirty=true;News(m.drain?"Канал сухой   /   23 с до сброса":"Мост готов   /   Ячейка на другом конце","latch");
            }
            Outposts.SyncChannel(this);
        }else if(m.left>0){
            if(!m.looted)m.needle=Mathf.Repeat(m.needle+dt*(.356f+m.pins*.059f),2);
            float before=m.left;
            m.left=Mathf.Max(0,m.left-dt);
            if(before>7&&m.left<=7)News("Сброс через 7 с   /   Выход к жёлтым перилам","damBell");
            if(m.left<=0){
                m.flood=RefillTime;
                if(!m.looted){m.failures=Math.Min(3,m.failures+1);m.pins=0;m.reset=9;}
                fieldDirty=true;News("Подъём воды   /   Уходите по пандусу","damFlood");
            }
        }else if(m.flood>0){
            m.flood=Mathf.Max(0,m.flood-dt);
            if(!m.awake&&m.Water>.35f)SpillEncounter();
            if(m.flood==0)fieldDirty=true;
        }else if(m.reset>0)m.reset=Mathf.Max(0,m.reset-dt);
        if(!m.Running)fieldDirty=true;
    }
}
