using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    const int RainDrops=5200;
    Transform shower;
    Mesh showerMesh;
    Material rainGlass;
    UniversalAdditionalCameraData viewSettings;
    float weatherClock;
    int rippleIndex;
    readonly Vector4[] circles=new Vector4[10];
    readonly bool[] leftWake=new bool[N+1];
    readonly V[] lastWake=new V[N+1];

    // Seed, velocity and volume are baked once. The shader wraps the volume
    // around the viewpoint, but each drop falls in world space under a roof test.
    void PrepareWeather(UniversalAdditionalCameraData settings){
        viewSettings=settings;
        var random=new System.Random(17037);
        float Next()=>(float)random.NextDouble();
        int n=RainDrops;
        var centres=new V[4*n];
        var corners=new Vector2[4*n];
        var motion=new Vector4[4*n];
        var limit=new Vector4[4*n];
        int[] index=new int[n*6];
        for(int i=0;i<n;i++){
            int v=i*4,t=i*6;
            float size=i<1500?13:44;
            float height=i<1500?11:24;
            V p=new V(size*Next(),height*Next(),size*Next());
            var d=new Vector4(.88f+Next()*.47f,-9.6f-4.9f*Next(),-.36f-Next()*.32f,.178f+Next()*.338f);
            var extent=new Vector4(size,height,size,Next());
            for(int j=0;j<4;j++){
                centres[v+j]=p;motion[v+j]=d;limit[v+j]=extent;
            }
            corners[v]=Vector2.zero;corners[v+1]=Vector2.up;corners[v+2]=Vector2.one;corners[v+3]=Vector2.right;
            index[t]=v;index[t+1]=v+1;index[t+2]=v+2;
            index[t+3]=v;index[t+4]=v+2;index[t+5]=v+3;
        }
        shower=Piece("Ливень");
        showerMesh=new Mesh{name="Капли дождя"};
        showerMesh.SetVertices(centres);showerMesh.SetUVs(0,corners);showerMesh.SetUVs(1,motion);showerMesh.SetUVs(2,limit);
        showerMesh.SetTriangles(index,0);showerMesh.bounds=new Bounds(V.zero,V.one*56);
        showerMesh.UploadMeshData(true);
        shower.gameObject.AddComponent<MeshFilter>().sharedMesh=showerMesh;
        var drop=shower.gameObject.AddComponent<MeshRenderer>();
        drop.shadowCastingMode=ShadowCastingMode.Off;drop.receiveShadows=false;drop.allowOcclusionWhenDynamic=false;
        drop.sharedMaterial=rainGlass=new Material(Resources.Load<Shader>("Downpour"));
        shower.gameObject.SetActive(false);
    }
    void SplashRing(V point,float size){
        circles[rippleIndex++%circles.Length]=new Vector4(point.x,point.z,weatherClock,size);
    }
    void Ripples(V p,int index,float stride,float size){
        float depth=District.Depth(p);
        V travel=p-lastWake[index];travel.y=0;
        if(depth<.026f||travel.sqrMagnitude>36||(p-eye.transform.position).sqrMagnitude>46*46){
            lastWake[index]=p;return;
        }
        if(travel.sqrMagnitude<stride*stride)return;
        // A left and a right foot disturb separate patches. Keep the wake
        // attached to the visible actor, including locally predicted motion.
        leftWake[index]=!leftWake[index];
        V across=V.Cross(V.up,travel.normalized)*(leftWake[index]?1:-1);
        lastWake[index]=p;
        SplashRing(p+across*(index==N?.94f:.166f),size*Mathf.Lerp(.76f,1.083f,depth));
    }
    void WeatherFront(bool title,float rain,float dt){
        if(!shower)return;
        weatherClock+=dt;
        shower.position=eye.transform.position;
        if(shower.gameObject.activeSelf!=(rain>.017f))shower.gameObject.SetActive(rain>.017f);
        Shader.SetGlobalFloat("_FallClock",weatherClock);
        bool water=false;
        foreach(var lake in District.Lakes){
            var v=eye.transform.position-lake.origin;
            if(Mathf.Abs(v.x)<lake.rx*1.14f+113 && Mathf.Abs(v.z)<lake.rz*1.14f+113){water=true;break;}
        }
        bool capture=water&&picture.water!=0;
        if(viewSettings.requiresColorTexture!=capture)viewSettings.requiresColorTexture=capture;
        Shader.SetGlobalFloat("_WaterCapture",capture?1:0);
        if(!title&&water){
            for(int i=0;i<N;i++)if(game.crew[i]!=null&&!game.crew[i].Dead)
                Ripples(i==local?bodies[local].transform.position:workers[i].root.position,i,.87f,.741f);
            if(game.BearVisible)Ripples(beast.root.position,N,2.1f,2.2f);
        }
        Shader.SetGlobalVectorArray("_Ripples",circles);
    }
}
