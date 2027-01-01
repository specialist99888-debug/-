using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Unity.Collections;
using UnityEngine.Experimental.Rendering;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using K=Contract.Breed;
using State=Contract.Temper;

// Offline proofs. Read the actual generated meshes in a preview scene.
// No GraphicsDevice, audio, player process, Transform changes in District17,
// or texture dependencies. This is a geometric review, not a URP screenshot.
public static class GrovePlate
{
    const int SS=2;
    static readonly V key=new V(.6f,1,.48f).normalized;
    static float[] depth;
    static Color32[] image,page;
    static int w,h,pw,ph;
    static string folder="Logs/Survey12";
    static int verts,faces;
    static void Begin(int width,int height,int columns=4,int rows=1){
        pw=width*columns;ph=height*rows;w=width*SS;h=height*SS;
        page=new Color32[pw*ph];depth=new float[w*h];image=new Color32[w*h];
    }
    static void Save(string filename){
        Directory.CreateDirectory(folder);
        var bytes=ImageConversion.EncodeArrayToPNG(page,GraphicsFormat.R8G8B8A8_UNorm,(uint)pw,(uint)ph);
        File.WriteAllBytes(Path.Combine(folder,filename+".png"),bytes);
    }
    static byte Byte(float x)=>(byte)Mathf.Clamp(Mathf.RoundToInt(x),0,255);
    static void Tri(V a,V b,V c,Color32 paint,bool shadow){
        V d=b-a,e=c-a;
        float area=d.x*e.y-d.y*e.x;
        if(Mathf.Abs(area)<.0001f)return;
        float inv=1/area;
        int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))));
        int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))));
        int x1=Mathf.Min(w-1,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
        int y1=Mathf.Min(h-1,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
            float u=((x-a.x)*e.y-(y-a.y)*e.x)*inv;
            float v=((y-a.y)*d.x-(x-a.x)*d.y)*inv;
            if(u<0||v<0||u+v>1)continue;
            int k=y*w+x;
            if(shadow){
                if(depth[k]>99000)image[k]=new Color32(55,63,64,255);
                continue;
            }
            float z=a.z+d.z*u+e.z*v;
            if(z>=depth[k])continue;
            depth[k]=z;image[k]=paint;
        }
    }
    static void Frame(Transform rig,V look,float size,float yaw,float pitch,int col,int row,bool cast=true,bool floor=false){
        Q turn=Q.Euler(pitch,yaw+180,0);
        V forward=turn*V.forward,up=turn*V.up,right=turn*V.right;
        V Project(V world){
            V r=(world-look)*(h/size);
            return new V(w*.5f+V.Dot(right,r),h*.5f-V.Dot(up,r),V.Dot(forward,r));
        }
        for(int y=0;y<h;y++){
            var clr=Color32.Lerp(new Color32(44,55,61,255),new Color32(118,127,116,255),y/(float)h);
            V line=look+(up*(h*.5f-y)-right*(w*.5f))*(size/h);
            line-=forward*(line.y/forward.y);
            float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.487f,.677f,y/(float)h));
            if(floor)clr=Color32.Lerp(new Color32(38,57,79,255),new Color32(181,161,127,255),Mathf.SmoothStep(0,1,y/(float)h));
            for(int x=0;x<w;x++){
                int id=x+y*w;depth[id]=1e6f;image[id]=clr;
                if(!floor||fade<=0)continue;
                V q=line+right*(size*x/h);
                float edge=Mathf.Min(Mathf.Abs(q.x-2*Mathf.Round(q.x*.5f)),Mathf.Abs(q.z-2*Mathf.Round(q.z*.5f)));
                if(edge<.026f)image[id]=Color32.Lerp(clr,new Color32(235,197,143,255),fade*.39f);
            }
        }
        foreach(var f in rig.GetComponentsInChildren<MeshFilter>(false)){
            Mesh m=f.sharedMesh;
            if(!m||m.vertexCount==0||!f.TryGetComponent<Renderer>(out var draw)||!draw.enabled)continue;
            using var buffer=MeshUtility.AcquireReadOnlyMeshData(m);
            var part=buffer[0];
            using var src=new NativeArray<V>(m.vertexCount,Allocator.Temp);
            using var cols=new NativeArray<Color32>(m.vertexCount,Allocator.Temp);
            using var indices=new NativeArray<int>((int)m.GetIndexCount(0),Allocator.Temp);
            part.GetVertices(src);part.GetIndices(indices,0);
            bool coloured=m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color);
            if(coloured)part.GetColors(cols);
            verts+=src.Length;faces+=indices.Length/3;
            var world=new V[src.Length];var pixels=new V[src.Length];var shadows=new V[src.Length];
            Matrix4x4 mat=f.transform.localToWorldMatrix;
            for(int i=0;i<world.Length;i++){
                V a=world[i]=mat.MultiplyPoint3x4(src[i]);
                if(!float.IsFinite(a.sqrMagnitude))throw new Exception("Broken vertex "+f.name);
                pixels[i]=Project(a);shadows[i]=Project(a-key*(a.y/key.y));
            }
            for(int i=0;i<indices.Length;i+=3){
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                V normal=V.Cross(world[b]-world[a],world[c]-world[a]).normalized;
                if(cast)Tri(shadows[a],shadows[b],shadows[c],default,true);
                if(V.Dot(normal,forward)>0)normal=-normal;
                Color32 k=coloured?cols[a]:new Color32(150,145,141,0);
                float dot=V.Dot(normal,key);
                float value=k.a==255?1.32f:.742f+.129f*normal.y+Mathf.Max(0,dot)*.323f+(dot>0?.094f:0);
                float rim=Mathf.Clamp01(.29f+V.Dot(forward,normal))*42;
                Color32 paint=new Color32(Byte(value*k.r+rim),Byte(value*k.g+rim),Byte(value*k.b+rim+(dot<0?6:1)),255);
                Tri(pixels[a],pixels[b],pixels[c],paint,false);
            }
        }
        for(int y=0;y<h;y+=SS)for(int x=0;x<w;x+=SS){
            int red=0,green=0,blue=0;
            for(int i=y;i<y+SS;i++)for(int j=x;j<x+SS;j++){
                int k=i*w+j;
                var pen=image[k];float z=depth[k];
                if(i>1&&i<h-2&&j>1&&j<w-2&&z<99000&&
                    Mathf.Max(Mathf.Max(depth[k-2],depth[k+2]),Mathf.Max(depth[k-w*2],depth[k+w*2]))>z+h*.023f)
                    pen=Color32.Lerp(pen,new Color32(26,18,28,255),.81f);
                red+=pen.r;green+=pen.g;blue+=pen.b;
            }
            page[(ph-1-(row*h+y)/SS)*pw+(col*w+x)/SS]=new Color32((byte)(red/(SS*SS)),(byte)(green/(SS*SS)),(byte)(blue/(SS*SS)),255);
        }
    }
    static void Animals(Transform root){
        Begin(408,352,4,4);
        int row=0;
        foreach(K kind in new[]{K.Stag,K.Hind,K.Boar,K.Raven}){
            var model=new WildArt(root,kind,row);
            bool deer=kind==K.Stag||kind==K.Hind,bird=kind==K.Raven;
            var a=new Contract.Animal{kind=kind,mode=State.Alert,p=V.zero,serial=1,vital=1};
            for(int col=0;col<4;col++){
                a.mode=col==3?(bird?State.Flee:State.Graze):State.Alert;
                a.air=bird&&col==3?1:0;
                model.Pose(a,.47f,.005f,false,false);
                if(col==3)for(int n=0;n<34;n++)model.Pose(a,.47f+n*.04f,.04f,false,false);
                float span=bird?(col==3?1.53f:1.04f):deer?2.77f:1.797f;
                Frame(model.root,V.up*(bird?.219f:deer?1.14f:.49f),span,
                    col==0?21:col==1?97:col==2?198:285,bird?15:8,col,row,!bird||col!=3);
            }
            model.Show(false);row++;
        }
        Save("woodland");
    }
    static void Traps(Transform root){
        Begin(372,366,4,3);
        int row=0;
        foreach(var kind in new[]{Contract.Tackle.Brake,Contract.Tackle.Beacon,Contract.Tackle.Drum}){
            bool line=kind==Contract.Tackle.Brake;
            var model=new TrapArt(root,kind,line);
            for(int col=0;col<4;col++){
                model.PlaceAt(V.zero,0,0,col==3?.6f:0,1.31f,true,false);
                float size=line?1.98f:kind==Contract.Tackle.Beacon?1.41f:1.034f;
                Frame(model.root,V.up*(kind==Contract.Tackle.Beacon?.51f:.34f),size,201+col*90,col%2==0?18:9,col,row);
            }
            model.Show(false);row++;
        }
        Save("mechanisms");
    }
    static void Station(Transform root){
        var art=new Structures.RangerArt(root);
        art.Update(null,.1f);
        Begin(638,486,2,2);
        for(int i=0;i<4;i++){
            Frame(art.root,Contract.Ranger+V.up*1.93f,4.914f,90+i*90+11,i==2?-3:8,i%2,i/2);
        }
        Save("station");
        Begin(756,556,1);
        Frame(art.root,Contract.Recorder,1.12f,-90,-10,0,0,false);
        Save("recorder");art.root.gameObject.SetActive(false);
    }
    static void GateWire(Transform root){
        var art=new SnareArt(root);
        Begin(578,286,2,2);
        for(int i=0;i<4;i++){
            art.Show(i<2,true,.046f);
            Frame(art.root,V.up*.538f+V.forward*Contract.WireOffset,3.187f,16+i*90,14,i%2,i/2);
        }
        Save("gate");art.root.gameObject.SetActive(false);
    }
    static void Warden(Transform root){
        var bear=new BearArt(root);
        var track=new BriarArt(root);
        Begin(434,352,4,3);
        for(int i=0;i<4;i++){
            bear.Pose(.465f,0,false,false);
            bear.SapPlates(i);
            Frame(bear.root,V.up*4.519f,10.832f,i<2?11:i==2?-39:22,8,i,0);
        }
        for(int j=0;j<2;j++)for(int i=0;i<4;i++){
            var skill=j==0?Contract.Instinct.Sweep:Contract.Instinct.Roots;
            float age=i==0?.58f:i==1?1.193f:i==2?Contract.WindupOf(skill)-.047f:Contract.WindupOf(skill)+(j==0?.106f:.272f);
            float prep=Mathf.Max(0,Contract.WindupOf(skill)-age);
            float back=age<Contract.WindupOf(skill)?0:Contract.WindupOf(skill)+Contract.RecoveryOf(skill)-age;
            bear.Pose(.465f+age,0,false,false);
            bear.SapPlates(3);
            bear.StrikePose(skill,prep,back);
            track.Show(skill,V.zero,V.forward*(j==0?Contract.SweepReach:13f),prep,back);
            Frame(root,V.up*3.796f+V.forward*(j==0?2.104f:5.887f),
                j==0?14.36f:17.965f,i==0?21:i==1?-29:i==2?48:23,24+i*3,i,j+1);
        }
        Save("warden");track.Hide();
        Begin(536,456,2,2);
        for(int i=0;i<4;i++){
            bear.Pose(.465f,0,false,false);
            Frame(bear.root,V.up*2.345f,5.118f,i==0?0:i==1?66:i==2?164:279,6,i%2,i/2);
        }
        Save("haunches");
        Begin(396,316,4,2);
        for(int pass=0;pass<2;pass++){
            float pace=pass==0?6.2f:18.75f;
            float dt=(pass==0?BearArt.ProwlStride:BearArt.ChargeStride)/(pace*32);
            bear.root.position=V.forward*(pass==0?20:70);
            bear.Pose(1,0,false,false,false,null,false,dt);
            for(int j=1;j<=96;j++){
                bear.root.position+=V.forward*(pace*dt);
                bear.Pose(1+j*dt,pass==0?.775f:1,false,false,pass==1,null,false,dt);
                if(j>=72&&j%8==0){
                    var aim=bear.root.position+V.up*(pass==0?4.42f:3.58f)+V.forward*(pass==0?.423f:1.04f);
                    Frame(bear.root,aim,pass==0?10.39f:9.78f,68,6,j/8-9,pass);
                }
            }
        }
        Save("stride");bear.root.gameObject.SetActive(false);
    }
    // Run in small standalone chunks. A fixed substep replays the same
    // animation before every chunk so that the track has no visible cuts.
    public static string Stride(int start,int count){
        if(!Application.isBatchMode||Application.isPlaying||SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null
           ||start<0||count>90||count<1||start+count>330)throw new InvalidOperationException("Bad proof request");
        var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        GameObject go=new GameObject("Stride proof");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,preview);
        try{
            var b=new BearArt(go.transform);
            folder+="/Stride";
            Begin(800,528,1);
            const float dt=1f/60;
            for(int n=0;n<2*(start+count);n++){
                float t=n*dt;
                float Ramp(float a,float z)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,z,t));
                float walk=Ramp(1.13f,2),run=Ramp(5.47f,6.53f),stop=Ramp(8.54f,9.43f);
                float speed=walk*(6.22f+run*10.48f)*(1-stop);
                b.root.position+=V.forward*(speed*dt);
                b.Pose(t,speed/8,false,false,t>5.85f&&t<9,null,false,dt);
                b.SapPlates(2);
                if(n%2!=1||n/2<start)continue;
                float low=Ramp(5.75f,6.37f)*(1-Ramp(8.77f,9.4f));
                V aim=b.root.position+V.up*(4.354f-low*.737f)+V.forward*(.331f+low*.96f);
                float yaw=8+69*Ramp(.07f,4.1f)-105*Ramp(5.06f,10.45f);
                Frame(b.root,aim,10.777f-low*.889f,yaw,9+4*Ramp(2,5)-5*Ramp(7,10),0,0,true,true);
                Save((n/2).ToString("D4"));
            }
            return $"PASS {start}..{start+count-1}";
        }finally{
            var mesh=new HashSet<Mesh>();
            foreach(var filter in go.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh)mesh.Add(filter.sharedMesh);
            foreach(var item in mesh)UnityEngine.Object.DestroyImmediate(item);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
        }
    }
    public static string Run(){
        if(!Application.isBatchMode||Application.isPlaying||SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
            throw new InvalidOperationException("Run in hidden nographics editor");
        var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        GameObject go=new GameObject("Proof");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,preview);
        try{
            verts=faces=0;
            Animals(go.transform);Traps(go.transform);Station(go.transform);GateWire(go.transform);Warden(go.transform);
            return "PASS "+verts+" submitted vertices, "+faces+" triangles. "+folder;
        }finally{
            var mesh=new HashSet<Mesh>();
            foreach(var filter in go.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh)mesh.Add(filter.sharedMesh);
            foreach(var item in mesh)UnityEngine.Object.DestroyImmediate(item);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
        }
    }
}
