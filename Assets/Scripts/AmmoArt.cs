using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// The remote and first-person rigs share the same feed geometry and timing.
internal sealed class AmmoArt
{
    readonly Transform[] rack=new Transform[5];
    readonly Transform shell,magazine,round;
    public static V Pocket(int i)=>new(-.078f,.004f,-.072f+i*.039f);
    public AmmoArt(Transform shotgun,Transform rifle){
        var g=new Geo();EquipmentModels.Case(g,true,false);
        for(int i=0;i<rack.Length;i++){
            var item=rack[i]=g.Make(shotgun,"Патрон в патронташе");
            item.localPosition=Pocket(i);item.localRotation=Q.Euler(90,0,0);
        }
        shell=g.Make(shotgun,"Патрон 12 калибра");shell.gameObject.SetActive(false);
        g=new Geo();EquipmentModels.Magazine(g);
        magazine=g.Make(rifle,"Съёмный магазин");
        g=new Geo();EquipmentModels.TopRound(g);
        round=g.Make(magazine,"Верхний патрон");
    }
    static void Visible(Transform t,bool show){
        if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
    }
    static float Ramp(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public V Magazine(Contract.Crew actor){
        float age=actor!=null&&actor.reload>0?actor.ReloadAge:-1;
        float reach=Ramp(.44f,GunTiming.DropMag,age)*(1-Ramp(GunTiming.LiftMag,1.32f,age));
        float removed=Ramp(.44f,GunTiming.DropMag,age)*(1-Ramp(1.315f,GunTiming.Latch,age));
        V off=new V(-.113f*reach,-.165f*removed-.5f*reach,-.152f*reach);
        magazine.localRotation=Q.Euler(5*reach,-21*reach,-19*reach);
        magazine.localPosition=off;
        Visible(magazine,age<.765f||age>.894f);
        Visible(round,actor!=null&&(actor.mag>0||age>.894f&&actor.reloadCount>0));
        return off+magazine.localRotation*new V(-.065f,-.132f,.12f);
    }
    public V Shell(Contract.Crew actor,V pouch,out float push,out float fromSide){
        float age=actor!=null&&actor.reload>0?actor.ReloadAge:-1;
        float when=Mathf.Max(0,age-GunTiming.Reach);
        int i=Mathf.FloorToInt(when/GunTiming.Insert);
        float progress=when-i*GunTiming.Insert;
        bool next=age>=GunTiming.Reach&&i<actor.reloadCount;
        int reserve=actor==null?5:actor.ammo-actor.tube;
        int before=next?actor.ammo-actor.reloadStart-i:0;
        bool side=next&&before>0&&before<=rack.Length;
        int remaining=side&&progress<GunTiming.Seat?before-1:reserve;
        for(int j=0;j<rack.Length;j++)Visible(rack[j],j<remaining);
        float present=next?Ramp(.02f,.25f,progress)*(1-Ramp(.414f,.55f,progress)):0;
        push=next?Ramp(.235f,GunTiming.Seat+.029f,progress)*present:0;
        V entry=new V(-.001f,-.098f,.038f);
        V start=side?Pocket(before-1):pouch;
        fromSide=side?1-present:0;
        V cartridge=V.Lerp(start,entry,present);
        if(side){
            float lift=Mathf.Sin(present*Mathf.PI);
            cartridge+=new V(-.061f,-.076f,0)*lift;
        }
        shell.localPosition=V.Lerp(cartridge,new V(0,-.041f,.145f),push);
        shell.localRotation=Q.Euler((side?90:7)*(1-present),-24*(1-present),side?-19*Mathf.Sin(present*Mathf.PI):0);
        Visible(shell,next&&progress<GunTiming.Seat+.029f);
        return cartridge+V.Lerp(new V(.043f,-.025f,.022f),new V(-.043f,-.013f,-.029f),fromSide)
               +new V(-.012f,.02f,.048f)*push;
    }
}
