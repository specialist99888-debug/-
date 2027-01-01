using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class Shift
{
    // Bounded pools, shared meshes. No prefabs, new meshes or temporary physics
    // objects are created on a shot. The server owns the creature's fall clock.
    struct Drop { internal Transform body;internal V velocity;internal float size,life;internal bool water; }
    struct Stain { internal Transform mark;internal float age,size;internal bool water; }
    readonly Drop[] drops=new Drop[112];
    readonly Stain[] stains=new Stain[88];
    readonly float[] previousFall=new float[N+1];
    static readonly float[] landAt={1.07f,.56f,1.24f,.87f,1.56f,1.96f};
    static readonly float[] chestAt={2.25f,.89f,1.32f,1.82f,1.32f,4.84f};
    static readonly string[] lastSound={"twig","chitter","splash","rustle","inhale","bellow"};
    readonly RaycastHit[] groundHits=new RaycastHit[12];
    int dropIndex,stainIndex;
    static Transform Quiet(Transform obj){
        obj.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        obj.gameObject.SetActive(false);return obj;
    }
    void InitBlood(Transform fx){
        var red=new Geo();
        red.Rod(V.back*.8f,V.zero,0,.68f,"811324",5);
        red.Rod(V.zero,V.forward*.59f,.69f,.12f,"d92624",5);
        var water=new Geo();
        water.Rod(V.back*.8f,V.zero,0,.62f,"71a29e",6);
        water.Rod(V.zero,V.forward*.59f,.62f,.34f,"bcdbd9",6);
        var blood=Quiet(red.Make(fx,"Кровь"));
        var spray=Quiet(water.Make(fx,"Всплеск"));
        var g=new Geo();
        // Ragged lobes, some pinhead specks and a denser centre.
        void Streak(V p,float size,int count,string outer){
            V a=p+V.right*size;
            for(int i=1;i<=count;i++){
                V b=p+Q.AngleAxis(i*360f/count,V.up)*V.right*(i==count?size:size*Range(.54f,1.15f));
                g.Tri(p,a,b,outer);
                if(count>=12)g.Tri(p+V.up*.012f,V.Lerp(p,a,.63f)+V.up*.012f,V.Lerp(p,b,.63f)+V.up*.012f,"58101e");
                a=b;
            }
        }
        Streak(V.zero,.87f,21,"94142a");
        for(int i=0;i<13;i++)Streak(Q.AngleAxis(i*138f,V.up)*V.forward*Range(.62f,1.55f),Range(.046f,.18f),6,"991b2d");
        var stamp=Quiet(g.Make(fx,"След крови"));
        for(int i=0;i<previousFall.Length;i++)previousFall[i]=-1;
        for(int i=0;i<drops.Length;i++)drops[i].body=Instantiate(i<80?blood:spray,fx);
        for(int i=0;i<stains.Length;i++)stains[i].mark=Instantiate(stamp,fx);
    }

    // Reject players and vertical faces. Terrain is present even in distant cells
    // without active colliders. Water wins over the submerged ground only.
    float FloorHeight(V p,out V normal,out bool wet){
        normal=up;wet=false;
        float y=District.Height(p.x,p.z);
        int n=Physics.RaycastNonAlloc(p+up*.48f,V.down,groundHits,1.6f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            var hit=groundHits[i];
            if(hit.collider is CharacterController||hit.normal.y<.46f||hit.point.y<y-.004f)continue;
            normal=hit.normal;y=hit.point.y;
        }
        float depth=District.Depth(new V(p.x,y,p.z));
        if(depth>.01f){wet=true;normal=up;return y+depth;}
        return y;
    }
    void PoolBlood(V p,float size){
        p.y=FloorHeight(p,out V normal,out bool wet);
        ref Stain s=ref stains[stainIndex++%stains.Length];
        s.age=0;s.size=size;s.water=wet;
        s.mark.SetPositionAndRotation(p+normal*(wet?.044f:.014f),Q.FromToRotation(up,normal)*Q.AngleAxis(Range(0,359),up));
        s.mark.localScale=V.one*size*.14f;s.mark.gameObject.SetActive(true);
    }
    int foamIndex;
    void SprayDroplets(V origin,V impulse,int count,float scale=1,bool foam=false){
        if(!eye||(eye.transform.position-origin).sqrMagnitude>95*95)return;
        for(int i=0;i<count;i++){
            ref Drop d=ref drops[foam?80+foamIndex++%32:dropIndex++%80];
            d.body.position=origin+new V(Range(-.11f,.11f),Range(-.09f,.09f),Range(-.11f,.11f))*scale;
            d.velocity=impulse*Range(.15f,.95f)+new V(Range(-2.2f,2.2f),Range(.18f,3.54f),Range(-2.2f,2.2f))*scale;
            d.size=Range(.018f,.062f)*scale;d.life=1.89f;d.water=foam;
            d.body.localScale=new V(d.size,d.size,d.size*2.9f);
            d.body.rotation=Q.LookRotation(d.velocity);d.body.gameObject.SetActive(true);
        }
    }
    void FinalImpact(int kind,V pos,V forward){
        V side=V.Cross(up,forward);
        V spot=pos+(kind switch {
            0=>forward*1.92f,1=>side*.51f-forward*.61f,2=>-forward*.49f,
            3=>-side*.45f,4=>-side*.59f+forward*.25f,_=>forward*3.89f
        });
        bool heavy=kind==5;
        spot.y=FloorHeight(spot,out _,out bool wet);
        sound.At(heavy?"crash":wet?"splash":kind==0?"wood":kind==3?"rustle":"mud",spot,heavy?1.26f:1.55f);
        SprayDroplets(spot+up*.155f,forward*1.88f,heavy?38:14,heavy?1.6f:.73f);
        if(wet)SprayDroplets(spot+up*.047f,up*1.92f,27,1,true);
        PoolBlood(spot,heavy?1.72f:kind==3?.37f:.63f);
        if(heavy){
            PoolBlood(spot+side*1.82f,.9f);
            PoolBlood(spot-side*1.28f,1.24f);
        }
    }
    void DrawAsh(){
        for(int i=0;i<=N;i++){
            if(!game.Fallen(i,out int kind,out float elapsed,out V p,out V dir)||!me.Near(p,66))continue;
            bool big=kind==5;
            float age=(elapsed-(big?Contract.BearFallDuration-4.08f:Contract.FallDuration-2.03f))/(big?4.08f:2.03f);
            if(age<=.07f)continue;
            float fade=Mathf.SmoothStep(0,1,(age-.07f)*5)*Mathf.SmoothStep(0,1,(1-age)*4);
            for(int j=0;j<(big?75:14);j++){
                float f=Mathf.Repeat(j*.381966f+age*2.39f,1);
                float life=4*f*(1-f)*fade;
                V seed=Polar(j*2.39996f)*(big?3.9f:.907f)*(.18f+.81f*Mathf.Repeat(j*.618093f,1));
                V drift=new V(.48f*f+.218f*Mathf.Sin(21*j+4*f),.23f+f*1.14f,.29f*f);
                V at=p+dir*(big?2.36f:.354f)+seed+drift*(big?2.61f:1);
                var color=new Color(.91f*life,life*(j%3==0?.291f:.113f),.019f*life,0);
                particles.Dot(at,(big?.062f:.037f)*(1-.61f*f),color,1.75f);
            }
        }
    }
    void UpdateBlood(float dt,bool title){
        for(int i=0;i<=N;i++){
            if(title||!game.Fallen(i,out int kind,out float t,out V pos,out V dir)){
                previousFall[i]=-1;continue;
            }
            float last=previousFall[i];previousFall[i]=t;
            if(!me.Near(pos,98))continue;
            if((t<last||last<0)&&t<.34f){
                V chest=pos+up*chestAt[kind]+dir*(i==N?1.66f:.14f);
                sound.At(lastSound[kind],chest,kind==4?1.43f:.82f);
                SprayDroplets(chest,-dir*2.44f,i==N?45:24,i==N?1.55f:.94f);
            }
            if(t>=landAt[kind]&&last<landAt[kind]&&t<landAt[kind]+.34f)FinalImpact(kind,pos,dir);
        }
        for(int i=0;i<drops.Length;i++){
            ref Drop d=ref drops[i];if(d.life<=0)continue;
            d.life-=dt;
            V a=d.body.position;
            d.velocity-=up*(dt*12.43f);
            V b=a+d.velocity*dt;
            bool landed=false;
            if(!title&&d.velocity.y<0){
                float ground=FloorHeight(b,out _,out _);
                landed=b.y<=ground;
                if(landed&&!d.water&&d.size>.029f){
                    b.y=ground;PoolBlood(b,d.size*Range(1.09f,2.49f));
                }
            }
            if(d.life<=0||title||landed){
                d.body.gameObject.SetActive(false);d.life=0;
            }else d.body.SetPositionAndRotation(b,Q.LookRotation(d.velocity));
        }
        for(int i=0;i<stains.Length;i++){
            ref Stain s=ref stains[i];if(s.size<=0)continue;
            float duration=s.water?2.16f:23;
            s.age+=dt;
            if(title||s.age>=duration){s.mark.gameObject.SetActive(false);s.size=0;continue;}
            float spread=.14f+.86f*Mathf.SmoothStep(0,1,s.age/(s.water?.79f:.44f));
            float fade=Mathf.SmoothStep(0,1,(duration-s.age)/(s.water?1.35f:3.3f));
            s.mark.localScale=V.one*(s.size*spread*fade);
        }
    }
}
