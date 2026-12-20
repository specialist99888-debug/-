using UnityEngine;
using V=UnityEngine.Vector3;

// Small physical cues are local. Only the server can decide damage or award loot.
public sealed partial class Shift
{
    readonly Transform[] splinters=new Transform[32];
    readonly V[] drift=new V[32];
    readonly float[] life=new float[32],lastStrike=new float[N];
    readonly int[] lastTask=new int[N];
    readonly float[] priorCool=new float[N];
    readonly System.Random scatter=new System.Random(1717);
    Transform muzzleStar;
    int splinter,shard;
    float gunBurst,footfall,distantCall;
    float Range(float a,float b)=>a+(float)scatter.NextDouble()*(b-a);
    void InitImpacts()
    {
        Transform fx=Piece("Щепки и осколки");
        for(int i=0;i<32;i++){
            var g=new Geo();
            bool timber=i<16;
            string face=timber?i%3==0?"d59148":"ffce7e":i%3==0?"!ca79f2":"8634af";
            string side=timber?"864124":"46275a";
            V a=new(-.038f,0,-.013f),b=new(.064f,.015f,0),c=new(-.018f,.007f,.022f),d=new(-.012f,.026f,.004f);
            g.Tri(a,c,b,face);g.Tri(a,b,d,side);g.Tri(a,d,c,side);g.Tri(c,d,b,face);
            splinters[i]=g.Make(fx,timber?"Щепа":"Кристалл");
            splinters[i].gameObject.SetActive(false);
        }
        var burst=new Geo();
        for(int i=0;i<8;i++){
            var axis=Quaternion.AngleAxis(i*45,V.forward);
            burst.Tri(V.zero,axis*new V(.012f,.012f,0),axis*new V(0,Range(.031f,.062f),.055f),"!ffb028");
            burst.Tri(V.zero,axis*new V(-.009f,.01f,0),axis*new V(.004f,.027f,.062f),"!fffddb");
        }
        muzzleStar=burst.Make(fx,"Порох");
        muzzleStar.gameObject.SetActive(false);
    }
    void Impact(string clip)
    {
        if(clip=="shotgun"||clip=="rifle")gunBurst=.068f;
    }
    void BreakOff(Contract.Crew worker,ResinField.Deposit deposit)
    {
        bool timber=deposit.kind==0;
        V aim=worker.p-deposit.p;aim.y=0;aim.Normalize();
        V pos=deposit.p+up*(timber?1.12f:.77f)+aim*(timber?.59f:.24f);
        for(int j=0;j<7;j++){
            int i=timber?(splinter++&15):16+(shard++&15);
            var piece=splinters[i];
            life[i]=Range(.31f,.49f);
            drift[i]=aim*Range(.47f,1.34f)+V.Cross(aim,up)*Range(-2.2f,2.2f)+up*Range(.65f,3.2f);
            piece.position=pos;piece.localScale=V.one*Range(.57f,1.22f);
            piece.gameObject.SetActive(true);
        }
    }
    void UpdateImpacts(float dt,bool title)
    {
        bool muzzle=!title&&gunBurst>0&&!me.scoped&&!me.Dead&&(me.tool==2||me.tool==3);
        if(muzzleStar.gameObject.activeSelf!=muzzle)muzzleStar.gameObject.SetActive(muzzle);
        if(muzzle){
            muzzleStar.SetPositionAndRotation(hands.Muzzle,eye.transform.rotation);
            muzzleStar.localScale=V.one*(.27f+gunBurst*2);
        }
        gunBurst=Mathf.Max(0,gunBurst-dt);
        if(!title)for(int i=0;i<N;i++){
            var p=game.crew[i];
            if(p==null)continue;
            bool beat=p.task!=lastTask[i]||(int)(lastStrike[i]/.52f)!=(int)(p.progress/.52f);
            if(beat&&p.task>=0&&p.task<field.nodes.Count&&p.Near(me.p,20)){
                var deposit=field.nodes[p.task];
                if(deposit.kind==0||deposit.kind==3)BreakOff(p,deposit);
            }
            lastStrike[i]=p.progress;lastTask[i]=p.task;
        }
        for(int i=0;i<32;i++)if(life[i]>0){
            life[i]-=dt;
            var t=splinters[i];
            drift[i]-=up*(dt*12.7f);
            t.position+=drift[i]*dt;t.Rotate(451*dt,i*22*dt,171*dt);
            if(life[i]<=0||title||t.position.y<District.Height(t.position.x,t.position.z)){
                t.gameObject.SetActive(false);life[i]=0;
            }
        }
    }
    void FieldSounds(float dt)
    {
        V ear=eye.transform.right;
        for(int i=0;i<N;i++){
            var p=game.crew[i];if(i==local||p==null)continue;
            if(p.cool>priorCool[i]+.13f&&p.cool>.39f){
                V v=p.p-me.p;
                float gain=Mathf.Clamp01(1-v.magnitude/(p.tool==0?24f:115f));
                if(gain>0&&p.tool<=3)sound.Local(p.tool==0?"chop":p.tool==2?"shotgun":"rifle",V.Dot(ear,v.normalized),gain*.8f);
            }
            priorCool[i]=p.cool;
        }
        if(!game.hunting)return;
        V offset=game.bear-me.p;
        float range=offset.magnitude;
        if(range>76||game.stun>0)return;
        float intensity=Mathf.Clamp01(1-range/76);
        float pan=V.Dot(ear,offset.normalized);
        if((footfall-=dt)<=0&&game.windup<=0){
            sound.Local("knock",pan,.17f+intensity*.89f);
            footfall=range>35?.6f:.91f;
        }
        if((distantCall-=dt)<=0){
            sound.Local("rustle",pan,.35f+intensity*.6f);
            distantCall=Range(3.1f,6.6f);
        }
    }
}
