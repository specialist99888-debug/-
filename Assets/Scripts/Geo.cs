using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Most meshes use Woodcut. The Floodplain water mesh carries bed depth and marsh type.
public sealed class Geo
{
    readonly List<Vector3> pos = new(), norm = new();
    readonly List<Color32> col = new();
    readonly List<int> idx = new();
    readonly List<int> sprigs=new();
    public void Frond(Vector3 foot,Vector3 tip,Vector3 halfWidth,string tint,bool broadleaf=false){
        // Keep the four corners together for the procedural needle mask (UV0).
        int i=pos.Count;
        var k=C(tint);k.a=(byte)(broadleaf?168:204);
        Vector3 n=Vector3.Cross(tip-foot,halfWidth).normalized;
        if(n==Vector3.zero)return;
        sprigs.Add(i);
        V(foot-halfWidth,n,k);V(tip-halfWidth,n,k);V(tip+halfWidth,n,k);V(foot+halfWidth,n,k);
        idx.Add(i);idx.Add(i+1);idx.Add(i+2);idx.Add(i);idx.Add(i+2);idx.Add(i+3);
    }
    static readonly Dictionary<string,Color32> swatch = new();
    static Material shared;
    public static Color32 C(string text)
    {
        if(swatch.TryGetValue(text,out var c)) return c;
        bool glow = text[0]=='!';
        if(!ColorUtility.TryParseHtmlString("#"+text.TrimStart('!','#','~','^'), out Color rgb)) rgb=Color.magenta;
        c=rgb;
        // The alpha byte is a material tag in Woodcut. 82 selects coarse guard hair.
        c.a=(byte)(glow?255:text[0]=='~'?112:text[0]=='^'?82:0);
        if(swatch.Count<4096) swatch[text]=c;
        return c;
    }
    void V(Vector3 p,Vector3 n,Color32 color){ pos.Add(p); norm.Add(n); col.Add(color); }
    public void Tri(Vector3 a,Vector3 b,Vector3 c,string hex)
    {
        Vector3 n=Vector3.Cross(b-a,c-a).normalized;
        if(n==Vector3.zero)return;
        var k=C(hex); int i=pos.Count;
        V(a,n,k); V(b,n,k); V(c,n,k);
        idx.Add(i); idx.Add(i+1); idx.Add(i+2);
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,string hex)
    {
        Vector3 n=Vector3.Cross(c-a,d-b).normalized;
        var k=C(hex); int i=pos.Count;
        V(a,n,k); V(b,n,k); V(c,n,k); V(d,n,k);
        idx.Add(i); idx.Add(i+1); idx.Add(i+2); idx.Add(i); idx.Add(i+2); idx.Add(i+3);
    }
    // The same interpolated height field is used by swimming, feet and the
    // near-shore colour transition. The surface never floats above dry land.
    public void Lake(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float level,bool bog)
    {
        int begin=pos.Count;
        void Corner(Vector3 point){
            float delta=level-point.y;
            point.y=level;
            V(point,Vector3.up,new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01((delta+.36f)/1.65f)*255),bog?(byte)255:(byte)0,0,112));
        }
        Corner(a);Corner(b);Corner(c);Corner(d);
        idx.Add(begin);idx.Add(begin+1);idx.Add(begin+2);
        idx.Add(begin);idx.Add(begin+2);idx.Add(begin+3);
    }
    public void Box(Vector3 center,Vector3 size,string hex,Quaternion rot=default)
    {
        Vector3 x=rot*(Vector3.right*(size.x*.5f)), y=rot*(Vector3.up*(size.y*.5f)), z=rot*(Vector3.forward*(size.z*.5f)), p=center;
        Quad(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z,hex);
        Quad(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,hex);
        Quad(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z,hex);
        Quad(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,hex);
        Quad(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z,hex);
        Quad(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,hex);
    }
    public void Bar(Vector3 a,Vector3 b,float width,float depth,string hex)
    {
        Vector3 dir=(b-a).normalized;
        if(dir==Vector3.zero)return;
        Box((a+b)*.5f,new Vector3(width,depth,(b-a).magnitude),hex,Quaternion.LookRotation(dir, Mathf.Abs(dir.y)>.999f?Vector3.forward:Vector3.up));
    }
    public void Rod(Vector3 a,Vector3 b,float ra,float rb,string hex,int sides=8)
    {
        Vector3 dir=(b-a).normalized;
        if(dir==Vector3.zero) return;
        Vector3 x=Vector3.Cross(dir,Mathf.Abs(dir.y)>.99f?Vector3.forward:Vector3.up).normalized,y=Vector3.Cross(dir,x);
        Vector3 p=x;
        for(int i=1;i<=sides;i++){
            float t=6.2831853f*i/sides;
            Vector3 q=i==sides?x:x*Mathf.Cos(t)+y*Mathf.Sin(t);
            if(ra>0 && rb>0)Quad(a+p*ra,a+q*ra,b+q*rb,b+p*rb,hex);
            else if(rb>0)Tri(a,b+q*rb,b+p*rb,hex);
            else Tri(a+p*ra,a+q*ra,b,hex);
            if(ra>0)Tri(a,a+q*ra,a+p*ra,hex);
            if(rb>0)Tri(b,b+p*rb,b+q*rb,hex);
            p=q;
        }
    }
    public void Ball(Vector3 center,Vector3 radii,string hex,int sides=10,int rings=6,Quaternion rot=default)
    {
        Vector3 At(int i,int j){
            float a=6.2831853f*(i%sides)/sides, b=3.14159265f*(j/(float)rings-.5f);
            float r=(j==0||j==rings)?0:Mathf.Cos(b);
            return center+rot*Vector3.Scale(radii,new Vector3(r*Mathf.Cos(a),Mathf.Sin(b),r*Mathf.Sin(a)));
        }
        for(int i=0;i<sides;i++){
            Vector3 a=At(i,0),b=a;
            for(int j=1;j<=rings;j++){
                var c=At(i+1,j); var d=At(i,j);
                if(j==1)Tri(a,d,c,hex);
                else if(j==rings)Tri(a,c,b,hex);
                else Quad(a,d,c,b,hex);
                a=d;b=c;
            }
        }
    }
    public void Reset(){pos.Clear();norm.Clear();col.Clear();idx.Clear();sprigs.Clear();}
    public bool Empty=>pos.Count==0;
    public void Stamp(Geo model,Vector3 at,float scale,Quaternion turn)
    {
        int begin=pos.Count;
        foreach(var i in model.sprigs)sprigs.Add(i+begin);
        for(int i=0;i<model.pos.Count;i++)
            V(at+turn*(model.pos[i]*scale),turn*model.norm[i],model.col[i]);
        for(int i=0;i<model.idx.Count;i++)idx.Add(begin+model.idx[i]);
    }
    public MeshCollider Collider(Transform parent,string label){
        if(Empty)return null;
        var mesh=new Mesh{name=label,indexFormat=pos.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(pos);mesh.SetTriangles(idx,0);
        MeshCollider c=parent.gameObject.AddComponent<MeshCollider>();
        c.sharedMesh=mesh;return c;
    }
    public Mesh Bake(string name)
    {
        var mesh=new Mesh{name=name, indexFormat=pos.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(pos);mesh.SetNormals(norm);mesh.SetColors(col);mesh.SetTriangles(idx,0);
        if(sprigs.Count>0){
            var uv=new Vector2[pos.Count];
            foreach(int i in sprigs){
                uv[i+1]=Vector2.up;uv[i+2]=Vector2.one;uv[i+3]=Vector2.right;
            }
            mesh.uv=uv;
        }
        mesh.UploadMeshData(true);
        return mesh;
    }
    public Transform Make(Transform parent,string name)=>Surface(parent,name,false);
    // Geometry that changes shape every frame keeps its buffers on both
    // sides. Static scenery still discards its CPU copy after upload.
    public Transform Moving(Transform parent,string name)=>Surface(parent,name,true);
    public void Refill(Mesh mesh){
        mesh.Clear(false);
        if(idx.Count!=0){
            mesh.SetVertices(pos);mesh.SetNormals(norm);mesh.SetColors(col);mesh.SetTriangles(idx,0);
        }
        pos.Clear();norm.Clear();col.Clear();idx.Clear();sprigs.Clear();
    }
    Transform Surface(Transform parent,string name,bool live)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
#if !PINE_WORKER
        var mesh=live?new Mesh{name=name}:Bake(name);
        if(live)mesh.MarkDynamic();
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        if(!shared)shared=new Material(Resources.Load<Shader>("Woodcut"));
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=shared;
        r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        r.shadowCastingMode=ShadowCastingMode.TwoSided;
#endif
        return t;
    }
}
