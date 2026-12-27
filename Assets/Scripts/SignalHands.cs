using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class HandArt
{
    readonly Transform[] diodes=new Transform[5];
    Transform cartridge,caseRim;
    void MakeSignalParts(){
        for(int i=0;i<diodes.Length;i++){
            var g=new Geo();
            g.Box(V.zero,new V(.016f,.016f,.003f),i==4?"!fff071":"!5dffdd");
            var d=diodes[i]=g.Make(tools[Contract.Finder],"Шкала "+i);
            d.localPosition=new V(-.066f+.021f*i,.117f,-.073f);
            d.gameObject.SetActive(false);
        }
        var barrel=moving[Contract.Launcher];
        var shell=new Geo();
        shell.Rod(V.zero,Z*.109f,.029f,.027f,"c6331f",12);
        shell.Rod(Z*.017f,Z*.026f,.03f,.03f,"f9db99",12);
        shell.Rod(-Z*.005f,Z*.014f,.032f,.032f,"eea043",12);
        shell.Rod(-Z*.007f,V.zero,.012f,.012f,"7a4832",10);
        cartridge=shell.Make(barrel,"Сигнальный патрон");
        var old=new Geo();
        old.Rod(V.zero,.085f*Z,.028f,.026f,"773325",12);
        old.Rod(-Z*.006f,Z*.015f,.031f,.031f,"b77839",12);
        caseRim=old.Make(barrel,"Выброс гильзы");
    }
    public void Tune(float value){
        if(current!=Contract.Finder)return;
        EquipmentModels.Articulate(moving[Contract.Finder],Contract.Finder,value,0);
        for(int i=0;i<5;i++){
            bool active=value>i*.2f+.043f;
            if(diodes[i].gameObject.activeSelf!=active)diodes[i].gameObject.SetActive(active);
        }
    }
    void BreakOpen(Contract.Crew actor){
        float age=Contract.DeviceAge(actor);
        Transform barrel=moving[Contract.Launcher];
        float open=Contract.OpenBreech(actor),tilt=Interval(.17f,.57f,1.52f,1.84f,age);
        EquipmentModels.Articulate(barrel,Contract.Launcher,open,0);
        var pistol=tools[Contract.Launcher];
        var hinge=new V(0,-.106f,-.041f);
        V grip=InView(pistol.TransformPoint(hinge));
        wrists.localRotation*=Q.Euler(-14*tilt,33*tilt,19*tilt);
        wrists.localPosition+=grip-InView(pistol.TransformPoint(hinge))+new V(.074f,-.032f,.116f)*tilt;
        float extract=Smooth(.452f,.79f,age);
        var mouth=new V(0,.051f,-.08f);
        caseRim.gameObject.SetActive(age>=.31f&&age<.85f);
        caseRim.localPosition=mouth+new V(-.26f*extract*extract,-.12f*extract*extract,-.287f*extract);
        caseRim.localRotation=Q.Euler(151*extract,19*extract,0);
        bool hasRound=actor!=null&&actor.rockets>0;
        cartridge.gameObject.SetActive(hasRound&&age>=.734f&&age<1.649f);
        if(!hasRound||age<.62f||age>=1.55f)return;
        float seat=Smooth(.912f,1.243f,age);
        float reach=Interval(.624f,.946f,1.22f,1.55f,age);
        cartridge.localPosition=mouth-V.forward*(.009f+.162f*(1-seat))
            +new V(-.231f,-.316f,-.042f)*(1-Smooth(.734f,.951f,age));
        var hand=InView(cartridge.TransformPoint(new V(-.061f,-.028f,-.031f)));
        Q guide=wrists.localRotation*pistol.localRotation*barrel.localRotation*Q.Euler(-21,45,-64);
        left.Hold(V.Lerp(new V(-.36f,-.635f,.396f),hand,reach),guide,.35f+reach*.22f,.55f);
    }
}
