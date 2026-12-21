using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class ResinField
{
    // A harvestable tree has its own moving crown and a short static stump.
    // The full-height collider is replaced with the stump on the authoritative tick.
    public System.Action<V> Timber;
    byte[] harvestState;
    const float BreakHeight=.423f;
    static readonly V trunkSize=new(.94f,6,.94f);
    public void SyncHarvest(byte[] state){
        harvestState=state;
        for(int i=0;i<nodes.Count;i++){
            Deposit d=nodes[i];
            if(d.kind!=0)continue;
            d.lastSeen=-1;d.age=-1;
            if(d.trunk)SetTrunk(d,state[i]!=0);
        }
    }
    public void Harvest(int index){
        var d=nodes[index];
        if(d.trunk)SetTrunk(d,false);
    }
    static void SetTrunk(Deposit d,bool intact){
        d.trunk.size=intact?trunkSize:new V(.877f,BreakHeight+.13f,.877f);
        d.trunk.center=d.p+V.up*(intact?2.7f:(BreakHeight-.13f)*.5f);
    }
    void TimberCollider(Transform root,int index){
        var d=nodes[index];
        d.trunk=root.gameObject.AddComponent<BoxCollider>();
        SetTrunk(d,harvestState==null||harvestState[index]!=0);
    }
    Geo stump;
    Geo Stump(){
        if(stump!=null)return stump;
        var g=stump=new Geo();
        g.Rod(-up*.5f,up*BreakHeight,.62f,.473f,"50332e",9);
        g.Rod(up*BreakHeight,up*(BreakHeight+.009f),.456f,.444f,"c3894a",9);
        for(int j=0;j<4;j++){
            float r=.362f-.085f*j;
            V a=up*(BreakHeight+.009f+.0017f*j);
            g.Rod(a,a+up*.00065f,r,r,"855437",9);
            g.Rod(a+up*.0007f,a+up*.00156f,r-.015f,r-.019f,"d79a5b",9);
        }
        for(int i=0;i<13;i++){
            V dir=Dir(i*2.39f),side=Dir(i*2.39f+1.57f);
            V a=up*BreakHeight+dir*.426f;
            g.Tri(a-side*.045f,a+dir*.022f+up*(.077f+.025f*(i%4)),a+side*.052f,i%2==0?"a96637":"e3ae63");
            if(i%2==0)g.Tri(a+side*.19f,a-side*.18f,dir*1.011f-up*.134f,"603e2b");
        }
        return g;
    }
    void PlantTimber(Transform owner,Deposit d,int index,bool high){
        d.crown=Child(owner,"Раскол");
        d.crown.position=d.p+up*BreakHeight;
        var tree=trees[high?0:1,0,index%Variants].Make(d.crown,"Сосна");
        tree.localPosition=-up*(BreakHeight+.15f);
        SurfaceFinish(tree);
        d.stump=Stump().Make(owner,"Свежий спил");
        d.stump.position=d.p;
        d.stump.gameObject.SetActive(false);
    }
    void CutPose(Deposit d,int index,bool intact,float dt){
        if(!d.crown)return;
        if(intact){
            d.crown.localRotation=Quaternion.identity;d.age=-1;
            d.crown.position=d.p+up*BreakHeight;
            d.crown.gameObject.SetActive(true);d.stump.gameObject.SetActive(false);
        }else{
            if(d.lastSeen==1){
                d.age=0;
                V direction=Dir(2.399963f*index+.36f);
                if(Contract.Flat(d.p)<33)direction=new V(d.p.x,0,d.p.z).normalized;
                d.axis=V.Cross(up,direction);
                V end=District.Ground(d.p+direction*13);
                d.stop=90-Mathf.Clamp(Mathf.Atan2(end.y-d.p.y,13)*Mathf.Rad2Deg,-21,21);
                Timber?.Invoke(d.p+up);
            }
            d.stump.gameObject.SetActive(true);
            if(d.age>=0&&d.age<6.45f){
                d.crown.gameObject.SetActive(true);
                d.age+=dt;
                float t=Mathf.Clamp01(d.age/1.94f);
                float bend=d.stop*t*t*(.67f+.33f*t*t);
                float knock=Mathf.Max(0,d.age-1.94f);
                bend-=Mathf.Abs(Mathf.Sin(knock*8.6f))*Mathf.Exp(-knock*4.4f)*8;
                d.crown.localRotation=Quaternion.AngleAxis(bend,d.axis);
                float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.44f,6.45f,d.age));
                d.crown.position=d.p+up*(BreakHeight-settle*5);
            }else {d.crown.gameObject.SetActive(false);d.age=-1;}
        }
        d.lastSeen=intact?1:0;
    }
}
