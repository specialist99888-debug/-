using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Local impressions have no impact on the authority's hit tests or save.
// One batch for the entire trail; rebuild it on a landing, not every frame.
public sealed class PawTrail
{
    const int Keep=28,Width=192;
    const float Age=21,Step=District.Grid*.5f;
    struct Print {
        public V centre,fore,across;
        public float born,gain;
    }
    readonly Print[] track=new Print[Keep];
    readonly List<V> pos=new(Keep*64);
    readonly List<Vector4> info=new(Keep*64);
    readonly List<int> faces=new(Keep*96);
    readonly Mesh mesh;
    readonly MeshRenderer ink;
    readonly Material material;
    readonly Texture2D mask;
    int head,count;
    float clock;
    bool changed;
    static readonly int TimeParam=Shader.PropertyToID("_Weathering");

    // In metres. Four splayed toes, an inner dewclaw and the broad, uneven
    // pad of the front wrist. The leading claws cut furrows past the toes.
    static float Oval(float x,float z,float a,float b){
        x/=a;z/=b;return (1-x*x-z*z)*Mathf.Min(a,b);
    }
    static float PrintHeight(float x,float z){
        float h=Oval(x+.042f,z+.127f,.553f,.388f);
        h=Mathf.Max(h,Oval(x-.33f,z-.008f,.267f,.283f));
        h=Mathf.Max(h,Oval(x+.413f,z-.025f,.248f,.268f));
        h=Mathf.Max(h,Oval(x+.796f,z+.09f,.116f,.162f));
        for(int i=0;i<4;i++){
            float s=i-1.5f,y=z-(.619f-.076f*s*s),u=x-s*.388f-.107f*y*s;
            h=Mathf.Max(h,Oval(u,y,.157f-.008f*s,.201f-.02f*s*s));
            float r=(y-.207f)/(.445f-.022f*s*s);
            if(r>0&&r<1){
                float half=(1-r)*.052f+.009f;
                float claw=Mathf.Min(half-Mathf.Abs(u+.156f*r*r),r*.15f);
                h=Mathf.Max(h,claw*2);
            }
        }
        return h;
    }
    public static Color32 Tread(float u,float v){
        float x=(u-.5f)*2.22f,z=v*2.18f-.764f;
        float soil=Mathf.PerlinNoise(31+x*13,12+z*13);
        float grit=Mathf.PerlinNoise(57+x*49,43+z*49);
        float d=PrintHeight(x,z)+.077f*(soil-.5f)+.031f*(grit-.5f);
        float rake=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.022f,.051f,d));
        float rim=Mathf.Clamp01(1-Mathf.Abs(d+.044f)*21);
        float dark=rake*(.48f+soil*.214f+grit*.24f);
        float edge=rim*(.15f+soil*.75f);
        float border=Mathf.Clamp01((.497f-Mathf.Max(Mathf.Abs(u-.5f),Mathf.Abs(v-.5f)))*30);
        return new Color(dark*border,edge*border,0,1);
    }
    public PawTrail(Transform parent){
        mask=new Texture2D(Width,Width,TextureFormat.RGBA32,true,true){
            wrapMode=TextureWrapMode.Clamp,name="След передней лапы",filterMode=FilterMode.Trilinear};
        var pixels=new Color32[Width*Width];
        for(int j=0;j<Width;j++)for(int i=0;i<Width;i++)pixels[j*Width+i]=Tread((i+.5f)/Width,(j+.5f)/Width);
        mask.SetPixels32(pixels);mask.Apply(true,true);
        material=new Material(Resources.Load<Shader>("Pawprint")){mainTexture=mask};
        var go=new GameObject("След Хозяина");
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh=new Mesh{name="Влажная колея"};
        mesh.MarkDynamic();ink=go.AddComponent<MeshRenderer>();
        ink.shadowCastingMode=ShadowCastingMode.Off;ink.lightProbeUsage=LightProbeUsage.Off;
        ink.reflectionProbeUsage=ReflectionProbeUsage.Off;ink.sharedMaterial=material;ink.enabled=false;
    }
    public void Release(){
        Object.Destroy(material);Object.Destroy(mask);Object.Destroy(mesh);
    }
    public bool Press(V paw,V heading,int side,float force){
        V p=District.Ground(paw);
        if(Mathf.Abs(p.y-paw.y)>.115f||District.Depth(p)>.025f)return false;
        string terrain=Footing.Under(p);
        if(terrain!="mud"&&terrain!="grass")return false;
        V fore=Vector3.ProjectOnPlane(heading,V.up).normalized;
        if(fore.sqrMagnitude<.5f)return false;
        for(int i=0;i<count;i++){
            ref var prior=ref track[(head+Keep-i-1)%Keep];
            if(clock-prior.born>=Age)break;
            if((p-prior.centre).sqrMagnitude<.91f)prior.gain=0;
        }
        fore=Quaternion.AngleAxis(7*side,V.up)*fore;
        var point=new Print{centre=p,fore=fore,across=V.Cross(V.up,fore)*side,born=clock,
            gain=(terrain=="grass"?.68f:1)*(.78f+.22f*force)};
        track[head]=point;head=(head+1)%Keep;count=Mathf.Min(count+1,Keep);
        changed=true;return true;
    }
    // Project on the very same triangles as ForestGround. A rigid quad
    // would hover above a road shoulder or sink on a change of incline.
    void Corner(Print t,int i,int j){
        V p=District.Ground(new V(i*Step,0,j*Step));
        V delta=p-t.centre;
        pos.Add(p+V.up*.004f);
        info.Add(new Vector4(.5f+V.Dot(t.across,delta)/2.22f,(V.Dot(t.fore,delta)+.764f)/2.18f,t.born,t.gain));
    }
    void Surface(Print t){
        V mid=t.centre+t.fore*.326f;
        float x=Mathf.Abs(t.fore.x)*1.09f+Mathf.Abs(t.fore.z)*1.11f;
        float z=Mathf.Abs(t.fore.z)*1.09f+Mathf.Abs(t.fore.x)*1.11f;
        int a=Mathf.FloorToInt((mid.x-x)/Step),b=Mathf.CeilToInt((mid.x+x)/Step);
        int c=Mathf.FloorToInt((mid.z-z)/Step),d=Mathf.CeilToInt((mid.z+z)/Step);
        for(int j=c;j<d;j++)for(int i=a;i<b;i++){
            int k=pos.Count;
            Corner(t,i,j);Corner(t,i+1,j);Corner(t,i+1,j+1);Corner(t,i,j+1);
            faces.Add(k);faces.Add(k+2);faces.Add(k+1);
            faces.Add(k);faces.Add(k+3);faces.Add(k+2);
        }
    }
    public void Tick(float dt,float rain,bool clear){
        if(clear){
            if(count>0){ink.enabled=false;mesh.Clear();head=count=0;changed=false;}
            clock=0;return;
        }
        if(count==0)return;
        clock+=dt*(1+1.57f*rain);
        while(count>0&&clock-track[(head+Keep-count)%Keep].born>=Age){count--;changed=true;}
        material.SetFloat(TimeParam,clock);
        if(!changed)return;
        pos.Clear();info.Clear();faces.Clear();
        for(int i=0;i<count;i++){
            var t=track[(head+Keep-1-i)%Keep];
            if(t.gain>0)Surface(t);
        }
        mesh.Clear();ink.enabled=pos.Count>0;
        if(ink.enabled){mesh.SetVertices(pos);mesh.SetUVs(0,info);mesh.SetTriangles(faces,0);}
        changed=false;
    }
}

public sealed partial class Shift
{
    // Scatter angular plugs of soil with the momentum of the paw. One
    // transient mesh for all clods, no particle or rigidbody per fragment.
    struct Clod { public V at,speed; public float width,life; public bool moss; }
    readonly Clod[] clods=new Clod[44];
    readonly Geo flecks=new();
    PawTrail tracks;
    Mesh clodMesh;
    MeshRenderer dust;
    int clodSlot;
    Contract traceContract;
    int traceDay,traceQuota;

    void PrepareTracks(Transform root){
        tracks=new PawTrail(root);
        var obj=flecks.Moving(root,"Комья земли");
        dust=obj.GetComponent<MeshRenderer>();dust.enabled=false;
        dust.shadowCastingMode=ShadowCastingMode.Off;
        clodMesh=obj.GetComponent<MeshFilter>().sharedMesh;
    }
    void PawLands(V pad,int side,bool front){
        if(!me.Near(pad,36))return;
        V forward=beast.root.forward;
        float speed=game.rushing?1:game.bearPace*.7f;
        V centre=District.Ground(pad);
        float depth=District.Depth(centre);
        if(depth>.025f&&pad.y<centre.y+depth+.13f){
            V water=centre+V.up*depth;
            SplashRing(water,front?1.83f+speed*.49f:1.04f);
            if(front&&me.Near(water,23))SprayDroplets(water,V.up*(1.71f+speed)-forward,9,1.04f+speed*.31f,true);
            return;
        }
        if(!front||!tracks.Press(pad,forward,side,speed)||!me.Near(centre,25))return;
        for(int i=0;i<7+(int)(speed*7);i++){
            ref var c=ref clods[clodSlot++%clods.Length];
            V dir=Quaternion.AngleAxis(side*Range(33,221),V.up)*forward;
            c.at=District.Ground(centre+dir*Range(.47f,.92f))+V.up*.04f;
            c.speed=(dir*Range(1.11f,3.8f)+V.up*Range(1.55f,4.42f)-forward*.85f)*(.66f+speed*.48f);
            c.width=Range(.029f,.102f);c.life=1.07f;c.moss=i%4==0;
        }
    }
    void ScatterSoil(float dt,bool clear){
        for(int j=0;j<clods.Length;j++){
            ref var c=ref clods[j];
            if(c.life<=0)continue;
            c.life=clear?0:c.life-dt;if(c.life<=0)continue;
            c.speed.y-=13.2f*dt;c.at+=c.speed*dt;
            V p=c.at;
            if(p.y<District.Height(p.x,p.z)||District.Depth(p)>0){c.life=0;continue;}
            var spin=Quaternion.Euler(c.life*651,j*137,c.life*287)*Quaternion.Euler(0,0,j*15);
            V a=p+spin*V.up*c.width,b=p+spin*V.right*c.width,d=p+spin*V.forward*(1.81f*c.width);
            flecks.Tri(a,b,d,c.moss?"94804a":"885031");
            flecks.Tri(p,d,b,"291929");flecks.Tri(p,b,a,"3e241e");flecks.Tri(p,a,d,c.moss?"484a34":"542b21");
        }
        if(flecks.Empty){if(dust.enabled)dust.enabled=false;return;}
        flecks.Refill(clodMesh);if(!dust.enabled)dust.enabled=true;
    }
    void ReadPaws(float dt,bool title){
        bool reset=title||game!=traceContract||traceDay!=game.day||traceQuota!=game.cycle||game.Airborne;
        traceContract=game;traceDay=game?.day??0;traceQuota=game?.cycle??0;
        if(!reset&&game.BearVisible&&game.bearFall<=0&&game.bearPace>0&&beast.Touches!=0){
            for(int i=0;i<2;i++){
                if((beast.Touches&(1<<i))!=0)PawLands(beast.ForeSole(i),i*2-1,true);
                if((beast.Touches&(4<<i))!=0)PawLands(beast.HindSole(i),i*2-1,false);
            }
        }
        tracks.Tick(dt,reset?0:game.Precipitation,reset);ScatterSoil(dt,reset);
    }
}
