using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // One bank of capacitors belongs to the whole shift. A reserve battery can
    // also discharge it after the diesel has been broken in a raid.
    public const float SurgeDelay=67,SurgeRadius=29,SurgeFuel=12,SurgeBackup=14;
    public static readonly V Switchboard=new(5.85f,.12f,1.98f);
    public float surge;
    public float SurgeLight=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(SurgeDelay-1.6f,SurgeDelay-.2f,surge));
    public int SurgeTask=>FreightTask+1;
    public bool AtSwitch(Crew p)=>p!=null&&p.Near(Switchboard,2.44f)&&p.p.z<Switchboard.z-.13f&&
        Mathf.Abs(p.p.y-Switchboard.y)<1.76f&&Flat(p.p-Switchboard)<Flat(p.p-Engine)&&Facing(p,Switchboard);
    public float SwitchPose{
        get{
            if(surge>SurgeDelay-1.08f)return Mathf.SmoothStep(0,1,Mathf.InverseLerp(SurgeDelay-1.08f,SurgeDelay-.37f,surge));
            foreach(var p in crew)if(p!=null&&p.task==SurgeTask)return LeverPhase(p.progress/Duration(SurgeTask));
            return 0;
        }
    }
    public string SurgeCost=>culture.cells>0?"Автономно   ×"+culture.cells:backup>0?"14 с резерва":"12% топлива";
    public string SurgeLock(){
        if(surge>0)return "Перезарядка   "+Mathf.CeilToInt(surge)+" с";
        if(culture.cells==0&&!powered)return "Восстановите питание";
        if(culture.cells==0&&(backup>0?backup<SurgeBackup:fuel<SurgeFuel))return "Нужно "+SurgeCost;
        if(hunting&&Flat(bear)<=SurgeRadius)return "";
        foreach(var h in horrors)if(h.Active&&Flat(h.pos)<SurgeRadius)return "";
        return "Нет цели в радиусе 29 м";
    }
    void PulseFence(){
        if(SurgeLock()!="")return;
        if(culture.cells>0){culture.cells--;fieldDirty=true;}
        else if(backup>0)backup-=SurgeBackup;else fuel-=SurgeFuel;
        surge=SurgeDelay;
        bool exposed=false;
        if(hunting&&Flat(bear)<=SurgeRadius){
            if(stun<=0){ward=0;exposed=Expose();}
            raidDelay=Mathf.Max(raidDelay,7);
        }
        foreach(var h in horrors)if(h.Active&&Flat(h.pos)<SurgeRadius){
            h.Set(Hunt.Blind,6.6f);h.investigate=h.revenge=0;
            for(int i=0;i<Limit;i++)if(hooks[i]==h)towTime[i]=0;
        }
        News(exposed?"Периметр   /   Бейте в открытое сердце":"Периметр   /   Твари ослеплены","bell");
    }
}
