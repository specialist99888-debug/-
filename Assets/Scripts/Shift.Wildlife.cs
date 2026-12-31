using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    readonly WildArt[] fauna=new WildArt[Contract.HabitatCount];
    void ShowWildlife(bool title,float stamp,float dt){
        bool active=!title&&game.ForestEnabled&&game.state==Contract.Result.Live&&!game.Airborne;
        V eyePoint=eye.transform.position;
        for(int i=0;i<fauna.Length;i++){
            var model=fauna[i];
            var a=active?game.woods.den[i]:null;
            if(a==null||!a.Draw||(a.p-eyePoint).sqrMagnitude>125*125){model?.Show(false);continue;}
            if(model==null||model.kind!=a.kind){
                if(model!=null)RemoveAnimal(model);
                model=fauna[i]=new WildArt(transform,a.kind,i);
            }
            model.Pose(a,stamp,dt,client);
        }
    }
    static void RemoveAnimal(WildArt rig){
        if(!rig.root)return;
        rig.Show(false);
        foreach(var f in rig.root.GetComponentsInChildren<MeshFilter>(true))Destroy(f.sharedMesh);
        Destroy(rig.root.gameObject);
    }
    void FreeFauna(){foreach(var model in fauna)if(model!=null)RemoveAnimal(model);}
}
