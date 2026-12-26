using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Hit=Contract.Hit;
using Contact=Contract.Contact;

public sealed partial class Shift
{
    readonly TriggerFeedback trigger=new();
    // Only the host report can create contacts, tracers or hit markers.
    struct ShotLight {
        internal Transform flame;
        internal V eye,dir;
        internal int gun;
        internal float age;
        internal bool live,ejected,rack;
    }
    struct Cartridge {
        internal Transform brass;
        internal V speed,spin;
        internal int bounces;
        internal float initialScale;
        internal float age;
    }
    struct TraceLine {
        internal Transform line;
        internal Hit impact;
        internal V from;
        internal float age,travel;
        internal bool live,sound;
    }
    struct Smoke {
        internal Transform disk;
        internal MeshRenderer surface;
        internal Color color;
        internal V drift;
        internal float age,life,radius,turn;
    }
    readonly ShotLight[] flashes=new ShotLight[N];
    readonly TraceLine[] rays=new TraceLine[72];
    readonly Cartridge[] cases=new Cartridge[32];
    readonly Transform[] gouges=new Transform[116];
    readonly float[] weathering=new float[116];
    readonly Smoke[] smoke=new Smoke[56];
    readonly Transform[] fireSparks=new Transform[48];
    readonly V[] flying=new V[48];
    readonly float[] sparkTime=new float[48];
    readonly Queue<Contract.Volley> reports=new();
    MaterialPropertyBlock vapor;
    static readonly int Seed=Shader.PropertyToID("_Seed"),Tint=Shader.PropertyToID("_Tint");
    int shells,rounds,rayIndex,dents,drifting,hot;
    float hitMarker;
    bool flesh;
    void InitFireFX(Transform fx){
        vapor=new MaterialPropertyBlock();
        var g=new Geo();
        for(int i=0;i<13;i++){
            var turn=Q.AngleAxis(27.69f*i,V.forward);
            V a=turn*new V(-.024f,.014f,.039f),b=turn*new V(.025f,.014f,.039f);
            V c=turn*new V(0,Range(.07f,.188f),Range(.098f,.34f));
            g.Tri(a,c,b,i%2==0?"!ff981c":"!ffce52");
            g.Tri(b,c,a,"!ff8721");g.Tri(a,b,V.zero,"!ffda72");
            g.Tri(a,c*.57f,b,"!fff2b0");
        }
        g.Ball(V.forward*.05f,new V(.052f,.052f,.093f),"!ffea9c",8,5);
        var flame=Quiet(g.Make(fx,"Вспышка ствола"));
        for(int i=0;i<N;i++)flashes[i].flame=Instantiate(flame,fx);
        g=new Geo();
        g.Rod(V.zero,V.forward,.94f,.03f,"!ffbf62",4);
        var gold=Quiet(g.Make(fx,"След выстрела"));
        for(int i=0;i<rays.Length;i++)rays[i].line=Instantiate(gold,fx);
        for(int i=0;i<fireSparks.Length;i++)fireSparks[i]=Instantiate(gold,fx);
        g=new Geo();
        for(int i=0;i<11;i++){
            V a=Q.AngleAxis(360f*i/11,up)*V.right;
            V b=Q.AngleAxis(360f*(i+1)/11,up)*V.right;
            g.Tri(V.zero,a,b,"23141b");
            g.Tri(a*.91f,a*Range(1.21f,1.81f),b*.93f,i%2==0?"ab8154":"664338");
        }
        var mark=Quiet(g.Make(fx,"Выбоина"));
        for(int i=0;i<gouges.Length;i++)gouges[i]=Instantiate(mark,fx);
        for(int type=0;type<2;type++){
            g=new Geo();EquipmentModels.Case(g,type==0,true);
            var brass=Quiet(g.Make(fx,type==0?"Стреляная гильза":"Латунная гильза"));
            for(int i=0;i<16;i++)cases[i+16*type].brass=Instantiate(brass,fx);
        }
        var mesh=new Mesh{name="Пороховая взвесь"};
        mesh.vertices=new[]{new V(-1,-1),new V(-1,1),new V(1,1),new V(1,-1)};
        mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        mesh.triangles=new[]{0,1,2,0,2,3};mesh.UploadMeshData(true);
        var mat=new Material(Resources.Load<Shader>("Drift"));
        for(int i=0;i<smoke.Length;i++){
            var card=Piece("Дым",fx);
            card.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var billboard=card.gameObject.AddComponent<MeshRenderer>();
            billboard.sharedMaterial=mat;
            billboard.receiveShadows=false;
            smoke[i].disk=Quiet(card);smoke[i].surface=billboard;
        }
    }

    void Fired(Contract.Volley shot){
        if(net!=null&&net.IsHost)net.Broadcast(shot.Pack());
        if(reports.Count<36)reports.Enqueue(shot);
    }
    void SmokeAt(V point,V direction,Color color,float radius,float duration){
        ref var w=ref smoke[drifting++%smoke.Length];
        w.age=0;w.life=duration;w.color=color;w.radius=radius;w.drift=direction;
        w.turn=Range(-170,170);
        w.disk.position=point;w.disk.gameObject.SetActive(true);
    }
    V MuzzlePoint(int id,ShotLight shot){
        if(id==local){
            if(me.ThroughScope||!hands.Showing(shot.gun))return shot.eye+shot.dir*.53f-up*.132f;
            return hands.Muzzle;
        }
        return workers[id].Showing(shot.gun)?workers[id].Bore(shot.gun):shot.eye+shot.dir*.78f-up*.17f;
    }
    V FlashBarrel(int id,int weapon,V origin,V direction){
        bool mine=id==local,shell=weapon==2;
        if(mine){sound.Play(shell?"shotgun":"rifle");flare=.265f;}
        else sound.At(shell?"shotgun":"rifle",origin,.98f);
        ref ShotLight light=ref flashes[id];
        light.eye=origin;light.dir=direction;light.gun=weapon;
        light.live=true;light.age=0;light.ejected=light.rack=false;
        V barrel=MuzzlePoint(id,light);
        var cloud=new Color(.37f,.326f,.294f,.43f);
        for(int k=0;k<4;k++){
            V wind=new V(Range(-.18f,.18f),Range(.099f,.49f),Range(-.1f,.1f));
            SmokeAt(barrel+direction*(.047f+.054f*k),wind+direction*Range(.18f,.73f),
                    cloud,(mine?.126f:.245f)*(shell?1.27f:1),Range(.4f,.86f));
        }
        return barrel;
    }
    void BeginFire(Contract.Volley shot){
        int id=shot.shooter;
        V direction=(shot.impacts[0].point-shot.eye).normalized;
        if(shot.weapon==0){
            ContactEffect(shot.impacts[0],direction,true);return;
        }
        bool mine=id==local,shell=shot.weapon==2;
        if(!mine&&!me.Near(shot.eye,161))return;
        bool predicted=mine&&client&&trigger.Predicted(shot);
        V barrel=predicted?MuzzlePoint(id,flashes[id]):FlashBarrel(id,shot.weapon,shot.eye,direction);
        bool hasBlood=false,armour=false;
        int audible=0;
        for(int k=0;k<shot.impacts.Length;k++)
            if(shot.impacts[k].surface is Contact.Blood or Contact.Armour){audible=k;break;}
        for(int k=0;k<shot.impacts.Length;k++){
            Hit h=shot.impacts[k];
            hasBlood|=h.surface==Contact.Blood;armour|=h.surface==Contact.Armour;
            // The local view has already moved since this trigger. A late
            // tracer from the new muzzle would cross the centre of the view.
            if(predicted&&flashes[id].age>.10f){
                ContactEffect(h,direction,k==audible);continue;
            }
            ref var trace=ref rays[rayIndex++%rays.Length];
            trace.live=true;trace.age=0;trace.from=barrel;trace.impact=h;trace.sound=k==audible;
            trace.travel=Mathf.Clamp(V.Distance(barrel,h.point)/(shell?371:783),.022f,.21f);
            trace.line.gameObject.SetActive(!mine||!me.ThroughScope);
        }
        if(mine&&(hasBlood||armour)){hitMarker=.18f;flesh=hasBlood;}
    }
    void EjectCase(int id,ShotLight shot){
        bool shell=shot.gun==2;
        ref var c=ref cases[shell?shells++%16:16+rounds++%16];
        V side=V.Cross(up,shot.dir).normalized*(shell?1:-1);
        V start=id==local&&!me.ThroughScope&&hands.Showing(shot.gun)?hands.Chamber:
            id!=local&&workers[id].Showing(shot.gun)?workers[id].Eject(shot.gun):shot.eye+shot.dir*.44f-up*.25f;
        c.brass.SetPositionAndRotation(start,Q.LookRotation(shot.dir)*Q.Euler(12,21,0));
        c.initialScale=id==local?(shell?.294f:.186f):1;
        c.brass.localScale=V.one*c.initialScale;c.brass.gameObject.SetActive(true);
        c.speed=side*Range(.85f,1.56f)+up*Range(1.6f,2.1f)+shot.dir*Range(.4f,.82f);
        c.spin=new V(Range(468,742),Range(147,328),Range(579,971));c.age=0;c.bounces=0;
        SmokeAt(start,side*.12f+up*.36f,new Color(.42f,.39f,.35f,.32f),.087f,.32f);
    }

    void ContactEffect(Hit h,V dir,bool play){
        var point=h.point;var n=h.normal;var kind=h.surface;
        if(kind==Contact.Air||!me.Near(point,165))return;
        if(kind==Contact.Blood){
            SprayBlood(point,n*1.35f+dir*.6f,play?12:3,play?.94f:.71f);
            if(play)sound.At("wet",point,1.31f);
            return;
        }
        if(kind==Contact.Water){
            SplashRing(point,play?1.12f:.52f);
            SprayBlood(point,n*3,play?13:3,.87f,true);if(play)sound.At("splash",point,.83f);
            return;
        }
        bool hard=kind==Contact.Steel||kind==Contact.Armour||kind==Contact.Stone;
        if(play)sound.At(hard?"ricochet":kind==Contact.Timber?"snap":"dirt",point,hard?.94f:1.13f);
        if(hard)for(int j=0;j<(play?11:3);j++){
            int i=hot++%fireSparks.Length;
            sparkTime[i]=Range(.047f,.274f);
            flying[i]=V.Reflect(dir,n)*Range(2,7)+up*Range(-.7f,3.8f)+new V(Range(-2,2),0,Range(-2,2));
            fireSparks[i].position=point+n*.028f;fireSparks[i].gameObject.SetActive(true);
        }
        if(kind==Contact.Timber)for(int j=0;j<(play?6:2);j++){
            int i=splinter++&15;
            life[i]=Range(.37f,.63f);drift[i]=n*Range(1.5f,4.1f)+new V(Range(-1,1),Range(.4f,2.34f),Range(-1,1));
            splinters[i].position=point+n*.034f;splinters[i].localScale=V.one*Range(.28f,.83f);
            splinters[i].gameObject.SetActive(true);
        }
        SmokeAt(point+n*.07f,n*Range(.38f,.76f)+up*.174f,hard?new Color(.25f,.235f,.225f,.56f):
            new Color(.32f,.187f,.086f,.74f),play?.39f:.28f,Range(.27f,.64f));
        if(kind==Contact.Armour)return;
        int idx=dents++%gouges.Length;
        var chip=gouges[idx];weathering[idx]=18;
        chip.SetPositionAndRotation(point+n*.012f,Q.FromToRotation(up,n)*Q.AngleAxis(Range(0,360),up));
        chip.localScale=V.one*Range(.018f,.034f);chip.gameObject.SetActive(true);
    }

    void UpdateFireFX(float dt,bool title){
        hitMarker=title?0:Mathf.Max(0,hitMarker-dt);
        if(title)reports.Clear();
        while(reports.Count>0)BeginFire(reports.Dequeue());
        for(int i=0;i<N;i++){
            ref ShotLight sh=ref flashes[i];if(!sh.live)continue;
            bool mine=i==local;
            if(title||game.crew[i]==null||sh.age>1.3f){
                sh.live=false;sh.flame.gameObject.SetActive(false);continue;
            }
            bool visible=sh.age<.061f&&!(mine&&me.ThroughScope)&&game.crew[i].tool==sh.gun;
            if(sh.flame.gameObject.activeSelf!=visible)sh.flame.gameObject.SetActive(visible);
            if(visible){
                sh.flame.SetPositionAndRotation(MuzzlePoint(i,sh),Q.LookRotation(sh.dir)*Q.AngleAxis(Range(0,360),V.forward));
                sh.flame.localScale=V.one*(mine?.34f:1)*(sh.gun==2?1.21f:.77f)*(1-sh.age*12);
            }
            if(sh.age>=(sh.gun==2?.18f:.216f)&&!sh.rack&&game.crew[i].tool==sh.gun){
                if(mine)sound.Play(sh.gun==2?"pump":"bolt");
                else sound.At(sh.gun==2?"pump":"bolt",sh.eye,.81f);
                sh.rack=true;
            }
            if(sh.age>=GunTiming.SlideAge(sh.gun)&&!sh.ejected&&game.crew[i].tool==sh.gun){
                sh.ejected=true;EjectCase(i,sh);
            }
            sh.age+=dt;
        }
        for(int i=0;i<rays.Length;i++){
            ref var r=ref rays[i];if(!r.live)continue;
            V ray=r.impact.point-r.from,axis=ray.normalized;
            float percent=r.age/r.travel;
            if(title||percent>=1||ray.sqrMagnitude<.01f){
                if(!title)ContactEffect(r.impact,axis,r.sound);
                r.line.gameObject.SetActive(false);r.live=false;continue;
            }
            float head=Mathf.Min(1,percent+.56f);
            float tail=Mathf.Max(.035f,head-.53f);
            float w=(r.sound?.0021f:.00082f)*(1+tail*ray.magnitude*.083f);
            r.line.SetPositionAndRotation(r.from+ray*tail,Q.LookRotation(axis));
            r.line.localScale=new V(w,w,ray.magnitude*(head-tail));
            r.age+=dt;
        }
        for(int i=0;i<cases.Length;i++){
            ref var c=ref cases[i];if(!c.brass.gameObject.activeSelf)continue;
            c.age+=dt;
            if(title||c.age>8){c.brass.gameObject.SetActive(false);continue;}
            if(c.bounces>=2)continue;
            c.brass.localScale=V.one*Mathf.Lerp(c.initialScale,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.054f,.427f,c.age)));
            c.speed-=up*(dt*10.6f);c.brass.Rotate(c.spin*dt);
            V p=c.brass.position+c.speed*dt;
            float floor=FloorHeight(p,out V normal,out bool wet)+.018f;
            if(p.y<=floor&&c.speed.y<0){
                p.y=floor;c.bounces++;
                if(c.bounces==1){
                    bool metal=Footing.Under(p)=="metal";
                    sound.At(wet?"water":metal?"brass":"dirt",p,wet?.34f:metal?.67f:.17f);
                    c.speed=V.Reflect(c.speed,normal)*.26f;c.spin*=.3f;
                }
                else c.brass.rotation=Q.FromToRotation(up,normal)*Q.AngleAxis(Range(0,360),up);
            }
            c.brass.position=p;
        }
        for(int i=0;i<smoke.Length;i++){
            ref var w=ref smoke[i];if(w.life<=0)continue;
            float f=w.age/w.life;
            if(title||f>=1){w.life=0;w.disk.gameObject.SetActive(false);continue;}
            w.disk.SetPositionAndRotation(w.disk.position+w.drift*dt,eye.transform.rotation*Q.AngleAxis(w.turn*(1+f*.42f),V.forward));
            w.disk.localScale=V.one*w.radius*(.22f+Mathf.Sqrt(f));
            var color=w.color;color.a*=(1-f)*(1-f);
            vapor.SetColor(Tint,color);vapor.SetFloat(Seed,i*5.73f+f*.49f);w.surface.SetPropertyBlock(vapor);
            w.age+=dt;
        }
        for(int i=0;i<gouges.Length;i++)if(weathering[i]>0&&(title||(weathering[i]-=dt)<=0)){
            gouges[i].gameObject.SetActive(false);weathering[i]=0;
        }
        for(int i=0;i<fireSparks.Length;i++){
            if(sparkTime[i]<=0)continue;
            var s=fireSparks[i];sparkTime[i]-=dt;
            if(title||sparkTime[i]<=0){s.gameObject.SetActive(false);sparkTime[i]=0;continue;}
            flying[i]-=up*dt*14;
            s.SetPositionAndRotation(s.position+flying[i]*dt,Q.LookRotation(flying[i]));
            s.localScale=new V(.007f,.007f,.065f+sparkTime[i]*.62f);
        }
    }
}
