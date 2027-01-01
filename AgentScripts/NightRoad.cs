using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Unity.Collections;
using UnityEngine.Experimental.Rendering;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Obj=UnityEngine.Object;

// Offline motion review at worker eye height. The silhouettes, planting,
// stance changes, gaze and attack all use BearArt. The clearing and lighting
// are a fixed software test scene, independent of any desktop or GPU.
public sealed class NightRoad
{
    const int W=1152,H=648,Frames=330;
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Folder="Logs/Survey12/Night";
    readonly V feet=V.forward*17;
    readonly float[] depth=new float[W*H],soilZ=new float[W*H];
    readonly Color32[] pixels=new Color32[W*H],forest=new Color32[W*H];
    readonly V key=new V(.48f,.64f,.75f).normalized;
    readonly V rim=new V(-.58f,.78f,.21f).normalized;
    readonly V sun=new V(-.57f,.44f,1.73f).normalized;
    readonly V torch=new V(-.088f,.061f,1).normalized;
    readonly Q view=Q.Euler(-8.1f,0,0);
    V camera;
    Q into;
    float focal;
    static byte Byte(float x)=>(byte)Mathf.Clamp(Mathf.RoundToInt(x),0,255);
    static Color32 Paint(float r,float g,float b)=>new Color32(Byte(r),Byte(g),Byte(b),255);
    static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    V Pixel(V p){
        V d=into*(p-camera);
        if(d.z<.28f)return new V(0,0,-1);
        float r=focal/d.z;
        return new V(W*.5f+d.x*r,H*.5f-d.y*r,1/d.z);
    }
    void Raster(V p,V q,V u,Color32 ink,bool cast){
        if(p.z<=0||q.z<=0||u.z<=0)return;
        float a=q.x-p.x,b=q.y-p.y,c=u.x-p.x,d=u.y-p.y;
        float area=a*d-b*c;
        if(Mathf.Abs(area)<.05f)return;
        int x0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(p.x,Mathf.Min(q.x,u.x))));
        int y0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(p.y,Mathf.Min(q.y,u.y))));
        int x1=Mathf.Min(W-1,Mathf.FloorToInt(Mathf.Max(p.x,Mathf.Max(q.x,u.x))));
        int y1=Mathf.Min(H-1,Mathf.FloorToInt(Mathf.Max(p.y,Mathf.Max(q.y,u.y))));
        if(x1<x0||y1<y0)return;
        float iz=1/area,db=d*iz,bb=b*iz;
        for(int y=y0;y<=y1;y++){
            float s=(x0-p.x)*db-(y-p.y)*c*iz;
            float t=(y-p.y)*a*iz-(x0-p.x)*bb;
            int k=(H-1-y)*W+x0;
            for(int x=x0;x<=x1;x++,s+=db,t-=bb,k++){
                if(s<0||t<0||t+s>1)continue;
                float z=p.z+(q.z-p.z)*s+(u.z-p.z)*t;
                if(cast){
                    if(depth[k]>0&&Mathf.Abs(soilZ[k]-z)<.008f&&depth[k]==soilZ[k]&&pixels[k].a==255){
                        var pick=pixels[k];
                        pixels[k]=new Color32((byte)(pick.r*.53f),(byte)(pick.g*.628f),(byte)(pick.b*.726f),254);
                    }
                }else if(z>depth[k]){
                    pixels[k]=ink;depth[k]=z;
                }
            }
        }
    }
    Color32 Shade(Color32 k,V mid,V normal,bool animal){
        V ray=mid-camera;
        float distance=ray.magnitude;
        ray/=Mathf.Max(distance,.04f);
        if(V.Dot(normal,ray)>0)normal=-normal;
        float moon=Mathf.Max(0,V.Dot(normal,key));
        float sunlit=Mathf.Max(0,V.Dot(normal,rim));
        float torchlight=Ramp(.91f,.994f,V.Dot(ray,torch))*Mathf.Clamp01(14/(distance+5f))*(.2f+.8f*Mathf.Max(0,-V.Dot(ray,normal)));
        float glancing=Mathf.Clamp01(1+V.Dot(normal,ray));
        float edge=glancing*glancing*(.36f*sunlit+.84f*moon);
        float fill=.28f+.24f*normal.y+.31f*moon+.082f*sunlit+(moon>.4f?.093f:0);
        float red,green,blue;
        if(k.a==255){
            red=1.73f*k.r;green=1.39f*k.g;blue=1.08f*k.b;
        }else{
            float contrast=animal?.86f:1;
            float back=edge*(animal?1:.32f);
            float near=(animal?.654f:.85f)*torchlight;
            red=k.r*(fill*.68f*contrast+near)+back*46f;
            green=k.g*(fill*.94f*contrast+near*.87f)+back*75f;
            blue=k.b*(fill*1.14f*contrast+near*.48f)+back*107f;
            if(animal&&k.a==82){red+=1.1f;blue+=4.2f;}
        }
        float mist=Ramp(6,54,distance)*.83f+.087f*Mathf.Clamp01((distance-3)*.07f);
        if(animal)mist*=k.a==255?.09f:.48f;
        float pool=.15f+.85f*Mathf.Clamp01(.61f+.39f*Mathf.Sin(mid.z*.342f+mid.x*.15f)-.054f*mid.y);
        return Paint(Mathf.Lerp(red,38+18*pool,mist),Mathf.Lerp(green,61+26*pool,mist),Mathf.Lerp(blue,93+24*pool,mist));
    }
    sealed class Skin
    {
        public Transform source;
        public V[] vertices,at,frame,shadow;
        public Color32[] paint;
        public int[] indices;
        public bool cast;
        public Skin(MeshFilter f,bool actor){
            source=f.transform;Mesh mesh=f.sharedMesh;
            using var raw=MeshUtility.AcquireReadOnlyMeshData(mesh);
            int n=mesh.vertexCount;
            using var p=new NativeArray<V>(n,Allocator.TempJob);
            using var c=new NativeArray<Color32>(n,Allocator.TempJob);
            using var j=new NativeArray<int>((int)mesh.GetIndexCount(0),Allocator.TempJob);
            raw[0].GetVertices(p);raw[0].GetIndices(j,0);
            if(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))raw[0].GetColors(c);
            vertices=p.ToArray();paint=c.ToArray();indices=j.ToArray();
            at=new V[n];frame=new V[n];cast=actor;
            if(cast)shadow=new V[n];
        }
    }
    void MeshPass(Skin s,bool actor){
        if(!s.source.gameObject.activeInHierarchy)return;
        Matrix4x4 mat=s.source.localToWorldMatrix;
        for(int i=0;i<s.vertices.Length;i++){
            V v=s.at[i]=mat.MultiplyPoint3x4(s.vertices[i]);s.frame[i]=Pixel(v);
            if(s.cast)s.shadow[i]=Pixel(v-key*(v.y/key.y));
        }
        for(int k=0;k<s.indices.Length;k+=3){
            int a=s.indices[k],b=s.indices[k+1],c=s.indices[k+2];
            V f=s.frame[a],g=s.frame[b],h=s.frame[c];
            if(s.cast)Raster(s.shadow[a],s.shadow[b],s.shadow[c],default,true);
            if(f.x<0&&g.x<0&&h.x<0||f.x>=W&&g.x>=W&&h.x>=W||f.y<=0&&g.y<=0&&h.y<=0||f.y>=H&&g.y>=H&&h.y>=H)continue;
            V p=s.at[a],q=s.at[b],r=s.at[c];
            Color32 ink=Shade(s.paint[a],(p+q+r)/3,V.Cross(q-p,r-p).normalized,actor);
            Raster(f,g,h,ink,false);
        }
    }
    // The stand, boulders and litter use the same source meshes as District17.
    // Keep an open centre lane, plus a side opening for the crossing shot.
    void Set(Transform parent,ResinField field,bool crossing){
        camera=feet+V.up*1.62f;
        into=Q.Inverse(view);focal=H*.5f/Mathf.Tan((crossing?49:58)*Mathf.Deg2Rad*.5f);
        var rand=new System.Random(53788);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rand.NextDouble());
        var tree=(Geo[,,])typeof(ResinField).GetField("trees",Hidden).GetValue(field);
        var stone=(Geo[])typeof(ResinField).GetField("stones",Hidden).GetValue(field);
        var g=new Geo();
        for(int i=0;i<176;i++){
            int side=(i%2)*2-1;
            float z=R(5,54);
            float x=R(4.5f,z*.91f+3.1f);
            if(z>(crossing?26:43))x-=3.9f;
            if(crossing&&z>10&&z<23&&x<15)continue;
            int k=rand.Next(9);
            g.Stamp(tree[z>19||i>50?1:0,rand.Next(9)==0?2:rand.Next(2)==0?3:0,k],new V(x*side,0,z)+feet,R(.79f,1.31f),Q.Euler(0,R(-180,180),0));
        }
        for(int i=0;i<2;i++){
            float side=2*i-1;
            g.Stamp(tree[0,0,i+2],feet+new V((crossing?6.32f:6.79f)*side,-.11f,5.97f+i*.29f),1.08f,Q.Euler(0,317,0));
            g.Stamp(tree[0,2,i+3],feet+new V((crossing?7.46f:7.17f)*side,-.12f,8.4f+i*1.3f),1.038f,Q.Euler(0,37,0));
        }
        for(int i=0;i<800;i++){
            float z=R(2.4f,29);
            float x=R(-z,z);
            var p=feet+new V(x,.01f,z);
            float s=R(.021f,.146f);
            if(Mathf.Abs(x)>3.72f&&(!crossing||z<11||z>19)&&i<118)g.Stamp(stone[i%9],p,R(.3f,1.27f),Q.Euler(0,R(0,360),0));
            else g.Ball(p,new V(s,s*.493f,s*.7f),"66605e",5,3);
            if(Mathf.Abs(x)<2.57f||crossing&&z>10&&z<18)continue;
            for(int j=0;j<7;j++){
                float angle=R(0,6.283f);
                V stem=new V(Mathf.Cos(angle),0,Mathf.Sin(angle));
                V side=.055f*V.Cross(stem,V.up);
                g.Tri(p+side,p-side,p+stem*R(.12f,.58f)+V.up*R(.11f,.54f),"59613e");
            }
        }
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            int i=(H-1-y)*W+x;
            var ray=view*new V(x+.5f-W*.5f,H*.5f-y-.5f,focal).normalized;
            float haze=Mathf.Clamp01(1-2*ray.y);
            float dot=Mathf.Clamp01(V.Dot(ray,sun));
            float glow=Mathf.Pow(dot,45)+.5f*Mathf.Pow(dot,237);
            pixels[i]=Paint(25+34*haze+52*glow,36+53*haze+62*glow,69+57*haze+55*glow);
            if(ray.y>=-.025f)continue;
            var p=-ray*(1.62f/ray.y);
            float noise=Mathf.PerlinNoise(p.x*3,p.z*3)*.65f+.35f*Mathf.PerlinNoise(p.x,p.z)+R(-.12f,.12f);
            float edge=Mathf.Abs(p.x+Mathf.Sin(p.z*.53f)*.49f);
            float rut=Ramp(.195f,.018f,Mathf.Abs(edge-1.11f));
            float light=Ramp(.76f,.984f,V.Dot(ray,torch))*Mathf.Clamp01(1.34f-p.z*.061f);
            float gray=(.58f+noise*.81f)*(.66f+.48f*light);
            bool wet=noise>.67f&&edge<2||rut>.24f;
            float tint=edge<3.51f?1:.64f;
            var clay=Paint((74+54*light)*gray*tint,(69+22*light)*gray,(77-7*light)*gray);
            if(wet)clay=Color32.Lerp(clay,Paint(72,88,121),.24f+.46f*noise);
            pixels[i]=Color32.Lerp(clay,Paint(56,85,115),Ramp(8,41,p.z));
            depth[i]=Pixel(camera+p).z;
        }
        Array.Copy(depth,soilZ,W*H);
        var group=g.Make(parent,"Сосновая просека");
        MeshPass(new Skin(group.GetComponent<MeshFilter>(),false),false);
        Array.Copy(pixels,forest,W*H);Array.Copy(depth,still,W*H);
    }
    readonly float[] still=new float[W*H];
    readonly Color32[] result=new Color32[W*H];
    readonly List<Skin> skins=new();
    void Draw(int frame){
        Array.Copy(forest,pixels,W*H);Array.Copy(still,depth,W*H);
        foreach(var part in skins)MeshPass(part,true);
        for(int i=0;i<result.Length;i++){
            var clr=pixels[i];
            int x=i%W,y=i/W;
            float f=x/(float)W-.5f,g=y/(float)H-.5f;
            float v=1.045f-.76f*(f*f+g*g);
            if(i>=W&&i<result.Length-W&&depth[i]>.029f){
                float near=depth[i]*.944f;
                if(depth[i-1]<near||depth[i+1]<near||depth[i+W]<near||depth[i-W]<near)v*=.59f;
            }
            result[i]=Paint(clr.r*v,clr.g*v,clr.b*v);
        }
        var png=ImageConversion.EncodeArrayToPNG(result,GraphicsFormat.R8G8B8A8_UNorm,W,H);
        File.WriteAllBytes(Path.Combine(Folder,frame.ToString("D4")+".png"),png);
    }

    // Fixed positions, no forced movement of the session camera. Shot one
    // studies weight transfer. Shot two holds the worker on the charge line.
    static readonly FieldInfo Wind=typeof(Contract).GetField("crouch",Hidden);
    void Take(int start,int count,int skip,Transform stage){
        bool crossing=start<150;
        var field=new ResinField(stage);
        var c=new Contract(field,new CharacterController[6]);
        c.crew[0]=new Contract.Crew{hp=100,p=feet};
        c.bossHP=c.bossMax=4800;c.time=Contract.Dusk+4;c.woods.rage=crossing?36:89;
        var b=new BearArt(stage);
        foreach(var f in b.root.GetComponentsInChildren<MeshFilter>(true))
            if(f.sharedMesh&&f.sharedMesh.vertexCount>0)skins.Add(new Skin(f,true));
        Set(stage,field,crossing);
        const float dt=1f/60;
        V p=crossing?new V(-12,0,32.4f):new V(0,0,55.25f);
        float heading=crossing?90:180;
        int offset=crossing?0:150;
        for(int i=0;i<(start+count-offset)*2;i++){
            float t=i*dt;
            float speed;
            if(crossing){
                speed=4.46f*(1-Ramp(2.44f,2.95f,t));
                c.spotted=t>=2.61f;
                c.woods.stare=c.spotted?Mathf.Max(0,Contract.LookDuration+2.61f-t):0;
                heading=90+90*Ramp(2.59f,3.257f,t);
                if(t>=3.257f)speed=5.86f*Ramp(3.257f,3.92f,t);
            }else{
                c.spotted=t>=.59f;
                c.woods.stare=c.spotted?Mathf.Max(0,Contract.LookDuration+.59f-t):0;
                speed=5.4f*(1-Ramp(.37f,.59f,t))+6.33f*Ramp(1.03f,1.8f,t)*(1-Ramp(4.01f,4.499f,t));
                c.rushing=t>=4.5f;
                if(c.rushing){
                    float wait=Mathf.Max(0,5.43f-t);
                    Wind.SetValue(c,wait);speed=wait==0?18.49f:0;
                }
            }
            c.huntingMode=c.spotted?Contract.HuntingMode.Pursuit:Contract.HuntingMode.Tracking;
            c.face=Q.Euler(0,heading,0)*V.forward;
            p+=c.face*(dt*speed);c.bear=p;c.bearPace=Mathf.Clamp01(speed/8);
            b.root.SetPositionAndRotation(p,Q.Euler(0,heading,0));
            b.Pose(t,c.bearPace,false,false,c.rushing,c,true,dt);
            int k=i/2+offset;
            if((i&1)==1&&k>=start&&(k-start)%skip==0)Draw(k);
        }
    }

    public static string Film(int start,int count,int skip){
        if(!Application.isBatchMode||Application.isPlaying||SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null||
            start<0||count<1||skip<1||start+count>Frames||start<150&&start+count>150)throw new InvalidOperationException("Bad proof request");
        Directory.CreateDirectory(Folder);
        var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var go=new GameObject("Ночной дозор");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,preview);
        try{
            new NightRoad().Take(start,count,skip,go.transform);
            return $"PASS {start}..{start+count-1} every {skip}";
        }finally{
            var mesh=new HashSet<Mesh>();
            foreach(var f in go.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh&&!EditorUtility.IsPersistent(f.sharedMesh))mesh.Add(f.sharedMesh);
            foreach(var f in go.GetComponentsInChildren<MeshCollider>(true))if(f.sharedMesh&&!EditorUtility.IsPersistent(f.sharedMesh))mesh.Add(f.sharedMesh);
            foreach(var item in mesh)Obj.DestroyImmediate(item);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
        }
    }
}
