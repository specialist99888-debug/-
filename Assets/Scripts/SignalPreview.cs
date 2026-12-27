using UnityEngine;
using V=UnityEngine.Vector3;

// Meshes stay pooled across days. The host clock drives the needles and phase halo.
public sealed partial class Shift
{
    Transform previewAnomaly,previewCache,previewCore,previewLid;
    void MakeSignals(Transform scene)
    {
        MakeFieldLights(scene);
        previewAnomaly=Piece("Resin anomaly",scene);
        var shell=new Geo();
        shell.Rod(V.zero,V.up*.15f,.78f,.78f,"302c36",12);
        shell.Rod(-V.up*.24f,V.zero,.58f,.72f,"2d2932",12);
        shell.Rod(V.up*.138f,V.up*.28f,.61f,.584f,"95613c",10);
        shell.Rod(V.up*.267f,V.up*.33f,.58f,.58f,"181a29",10);
        shell.Rod(V.up*.319f,V.up*.92f,.37f,.37f,"24444c",10);
        for(int i=0;i<12;i++){
            V d=Polar(i*Mathf.PI/6);
            shell.Rod(V.up*.04f+d*.73f,V.up*.178f+d*.69f,.038f,.032f,"b59470",6);
            shell.Bar(d*.365f+V.up*.34f,d*.365f+V.up*.87f,.047f,.035f,"!25e3bd");
        }
        for(int i=0;i<8;i++){
            V d=Quaternion.Euler(0,45*i,0)*V.forward;
            shell.Bar(d*.58f+V.up*.1f,d*.46f+V.up*.92f,.11f,.12f,"b57a38");
        }
        shell.Rod(V.up*.95f,V.up*1.04f,.59f,.59f,"292631",10);
        shell.Rod(V.up*.908f,V.up*.956f,.565f,.59f,"c36a23",10);
        shell.Rod(V.up*1.04f,V.up*1.064f,.456f,.436f,"765337",10);
        shell.Rod(V.up*1.062f,V.up*1.087f,.334f,.334f,"151822",10);
        shell.Make(previewAnomaly,"Capsule housing");
        var turn=new Geo();
        for(int i=0;i<4;i++){
            V d=Polar(i*Mathf.PI*.5f);
            turn.Rod(d*.55f+V.up*.718f,d*.55f+V.up*1.086f,.06f,.058f,"2b2435",7);
            turn.Rod(d*.55f+V.up*.974f,d*.55f+V.up*1.062f,.061f,.063f,"!fdb53f",7);
        }
        dialArc=turn.Make(previewAnomaly,"Стабилизатор");
        previewCore=Piece("Resin pulse",previewAnomaly);
        var core=new Geo(); core.Rod(V.up*.847f,V.up*1.38f,.285f,.06f,"!3acfa2",8);
        for(int i=0;i<5;i++){
            V d=Polar(i*1.258f)*.139f;
            core.Rod(d+V.up*1.01f,d*1.41f+V.up*(1.17f+i*.042f),.084f,.018f,i%2==0?"!74ecde":"326574",5);
        }
         core.Make(previewCore,"Signal core");
        previewCache=Piece("Radio cache",scene);
        var box=new Geo(); box.Box(V.up*.27f,new V(.96f,.54f,.64f),"765139",Quaternion.identity);
        for(int i=-1;i<=1;i+=2)box.Box(new V(i*.34f,.27f,0),new V(.075f,.57f,.66f),"39383b",Quaternion.identity);
        for(int i=0;i<3;i++)box.Box(new V(.154f,.171f+.055f*i,-.327f),new V(.17f,.021f,.017f),"bd8d51");
        box.Box(new V(0,.438f,-.328f),new V(.215f,.139f,.054f),"262637");
        box.Box(new V(0,.438f,-.358f),new V(.122f,.049f,.018f),"!72e4b7");
        box.Box(new V(0,.012f,0),new V(.99f,.09f,.69f),"312c36");
        box.Make(previewCache,"Cache box");
        previewLid=Piece("Cache lid",previewCache);previewLid.localPosition=new V(0,.54f,.32f);
        var lid=new Geo();lid.Box(new V(0,.035f,-.32f),new V(1,.09f,.69f),"926542",Quaternion.identity);lid.Make(previewLid,"Lid");
        Active(previewAnomaly,false);Active(previewCache,false);
    }
    void ShowSignals(bool title,float t,float dt,ref int count)
    {
        bool show=!title&&game!=null&&me!=null;
        FieldLights(show,t,ref count);
        bool anomaly=show&&game.LiveField&&me.Near(game.Anomaly,185);
        bool cache=show&&game.cacheKnown&&me.Near(game.Cache,185);
        Active(previewAnomaly,anomaly);Active(previewCache,cache);
        if(anomaly){
            previewAnomaly.position=game.Anomaly;
            FieldBoundary(t);
            previewCore.localScale=V.one*(.92f+.08f*Mathf.Sin(t*4));
            if(count<pools.Length&&me.Near(game.Anomaly,35)){
                V p=game.Anomaly+V.up*.85f;pools[count++]=new Vector4(p.x,p.y,p.z,game.InWindow?-4.8f:-2.5f);
            }
        }
        if(show)DrawAsh();
        particles.End();
        if(cache){previewCache.position=game.Cache;previewLid.localRotation=Quaternion.Euler(game.cacheTaken?75:0,0,0);}
    }
}
