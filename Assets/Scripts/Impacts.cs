using UnityEngine;
using V=UnityEngine.Vector3;

// Small physical cues are local. Only the server can decide damage or award loot.
public sealed partial class Shift
{
    readonly Transform[] splinters=new Transform[32];
    readonly V[] drift=new V[32];
    readonly float[] life=new float[32],lastStrike=new float[N];
    readonly bool[] fragments=new bool[N];
    readonly int[] lastTask=new int[N];

    readonly System.Random scatter=new System.Random(1717);
    int splinter,shard;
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
        InitBlood(fx);PrepareTracks(fx);
        InitFireFX(fx);
    }
    void BreakOff(Contract.Crew worker,ResinField.Deposit deposit)
    {
        bool timber=deposit.kind==0;
        V aim=worker.p-deposit.p;aim.y=0;aim.Normalize();
        V pos=field.HarvestPoint(worker.task,worker.p)+aim*.023f;
        ScatterHit(timber,aim,pos);
    }
    void ScatterHit(bool timber,V aim,V pos){
        for(int j=0;j<7;j++){
            int i=timber?(splinter++&15):16+(shard++&15);
            var piece=splinters[i];
            life[i]=Range(.31f,.49f);
            drift[i]=aim*Range(.47f,1.34f)+V.Cross(aim,up)*Range(-2.2f,2.2f)+up*Range(.65f,3.2f);
            piece.position=pos;piece.localScale=V.one*Range(.57f,1.22f);
            piece.gameObject.SetActive(true);
        }
    }
    float chipsClock;
    void Sawdust(float dt,bool title){
        if(title||!me.Near(District.Sites[0],28)||game.sawTime<=0&&(!game.mill.power||game.mill.gear!=game.MillTarget)||game.MillCycle<.21f||game.MillCycle>.966f){
            chipsClock=0;return;
        }
        // Local ballistic debris emitted where the moving log meets the teeth.
        chipsClock-=dt;
        while(chipsClock<=0){
            chipsClock+=Range(.029f,.054f);
            int i=splinter++&15;
            var chip=splinters[i];
            life[i]=Range(.49f,.84f);
            drift[i]=new V(Range(1.13f,3.8f),Range(1.6f,3.55f),Range(-2.51f,-.79f));
            chip.position=District.Sites[0]+new V(-5.96f,1.88f,1.46f);
            chip.localScale=V.one*Range(.36f,.91f);
            chip.gameObject.SetActive(true);
        }
    }
    void UpdateImpacts(float dt,bool title)
    {
        Sawdust(dt,title);
        UpdateBlood(dt,title);ReadPaws(dt,title);
        UpdateFireFX(dt,title);
        if(!title)for(int i=0;i<N;i++){
            var p=game.crew[i];
            if(p==null)continue;
            int count=Contract.WorkStrikes(p.progress,p.tool);
            bool beat=count>0&&(p.task!=lastTask[i]||Contract.WorkStrikes(lastStrike[i],p.tool)<count);
            if(beat&&p.task>=0&&p.task<field.nodes.Count&&p.Near(me.p,20)){
                var deposit=field.nodes[p.task];
                if(deposit.kind==0||deposit.kind==3)BreakOff(p,deposit);
            }
            bool shardHit=p.stroke==Contract.SwingKind.Fragment;
            if(shardHit&&!fragments[i]&&p.Near(me.p,20))ScatterHit(false,V.back,Contract.VeinPoint);
            fragments[i]=shardHit;
            lastStrike[i]=p.progress;lastTask[i]=p.task;
        }
        for(int i=0;i<32;i++)if(life[i]>0){
            life[i]-=dt;
            var t=splinters[i];
            drift[i]-=up*(dt*10.65f);
            t.position+=drift[i]*dt;t.Rotate(451*dt,i*22*dt,171*dt);
            if(life[i]<=0||title||t.position.y<District.Height(t.position.x,t.position.z)){
                t.gameObject.SetActive(false);life[i]=0;
            }
        }
    }
    void FieldSounds(float dt) => sound.Field(game,local,dt,beast);
}
