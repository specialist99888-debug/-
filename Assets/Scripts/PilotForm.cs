using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Centimetres as seen from the service aisle. X to the right, Y above
// the countertop, Z towards the customer. Mirror X only at mesh upload.
internal sealed class PilotForm
{
    internal const float Unit=.01f;
    public static V World(V p)=>new V(-p.x,p.y,p.z)*Unit;
    readonly List<V> positions=new();
    readonly List<Color32> colours=new();
    readonly List<int> faces=new();
    readonly List<V> ink=new();
    static Material material;
    void Vertex(V a,Color32 tone){
        positions.Add(World(a));colours.Add(tone);ink.Add(default);
    }
    void Face(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
    public void Tri(V a,V b,V c,string tint){
        int n=positions.Count;var col=Geo.C(tint);
        Vertex(a,col);Vertex(b,col);Vertex(c,col);Face(n,n+1,n+2);
    }
    public void Quad(V a,V b,V c,V d,string tint){
        int n=positions.Count;var col=Geo.C(tint);
        Vertex(a,col);Vertex(b,col);Vertex(c,col);Vertex(d,col);
        Face(n,n+1,n+2);Face(n,n+2,n+3);
    }
    public void Patch(int across,int sections,Func<float,float,V> position,Func<float,float,Color32> shade,bool join=true,Func<float,float,V> print=null){
        int stride=join?across:across+1;
        for(int i=0;i<=sections;i++){
            int row=positions.Count;
            float t=i/(float)sections;
            for(int j=0;j<stride;j++){
                float u=j/(float)across;
                Vertex(position(t,u),shade(t,u));
                if(print!=null){
                    V p=print(t,u);
                    ink[ink.Count-1]=new V(p.x*(1f/1024),1-p.y*(1f/1536),Mathf.Clamp01(p.z));
                }
            }
            if(i==0)continue;
            for(int j=0;j<across;j++){
                int a=row+j,b=row+(j+1)%stride;
                Face(a-stride,a,b);Face(a-stride,b,b-stride);
            }
        }
    }
    public void Ball(V c,float w,float h,float d,string tint,float tilt=0,int n=18){
        var q=Quaternion.AngleAxis(tilt,V.forward);var col=Geo.C(tint);
        Patch(n,n/2,(t,u)=>{
            float r=Mathf.Sin(t*Mathf.PI),a=u*2*Mathf.PI;
            return c+q*new V(r*w*Mathf.Cos(a),h*Mathf.Cos(t*Mathf.PI),d*r*Mathf.Sin(a));
        },(t,u)=>col);
    }
    public static float Spline(float a,float b,float c,float d,float t)=>
        .5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*(b-c)+d-a)*t*t*t);
    public static V Curve(V[] p,float t){
        int last=p.Length-1,i=Mathf.Min((int)(t*last),last-1);
        V a=p[Math.Max(i-1,0)],b=p[i],c=p[i+1],d=p[Math.Min(i+2,last)];
        t=t*last-i;
        return new V(Spline(a.x,b.x,c.x,d.x,t),Spline(a.y,b.y,c.y,d.y,t),Spline(a.z,b.z,c.z,d.z,t));
    }
    public readonly struct Ring{
        public readonly V c;
        public readonly float r,z;
        public Ring(V centre,float radius,float thickness=0){
            c=centre;r=radius;z=thickness==0?radius:thickness;
        }
        public Ring(float x,float y,float depth,float radius,float thickness=0){
            c=new V(x,y,depth);r=radius;z=thickness==0?radius:thickness;
        }
    }
    // Sweep an elliptical section along the curve. sleeve vents and seams
    // use exactly the same curve as the rest of the garment.
    public void Sweep(string tone,params Ring[] points)=>Sweep((t,a)=>Geo.C(tone),points);
    public void Sweep(Func<float,float,Color32> colour,params Ring[] points){
        var path=new V[points.Length];var profile=new V[points.Length];
        for(int i=0;i<points.Length;i++){
            path[i]=points[i].c;profile[i]=new V(points[i].r,points[i].z);
        }
        var dims=profile[profile.Length/2].x;
        int n=dims>4?24:dims>1?16:9;
        V guide=V.zero;
        V ax=default,bx=default,c=default,h=default;
        Patch(n,(path.Length-1)*(dims>1?5:3),(t,u)=>{
            if(u==0){
                c=Curve(path,t);h=Curve(profile,t);
                V tangent=(Curve(path,Mathf.Min(1,t+.002f))-Curve(path,Mathf.Max(0,t-.002f))).normalized;
                if(t==0)guide=V.Cross(Mathf.Abs(tangent.z)>.78f?V.up:V.forward,tangent).normalized;
                ax=V.ProjectOnPlane(guide,tangent).normalized;
                guide=ax;
                bx=V.Cross(tangent,ax);
            }
            return c+ax*(Mathf.Cos(u*2*Mathf.PI)*Mathf.Max(0,h.x))+bx*(Mathf.Sin(u*2*Mathf.PI)*Mathf.Max(0,h.y));
        },colour);
    }
    public void Line(string colour,float width,params V[] coords){
        var p=new Ring[coords.Length];
        for(int i=0;i<p.Length;i++){
            V v=coords[i];p[i]=new Ring(v.x,v.y,v.z,i==0||i==p.Length-1?.34f*width:width);
        }
        Sweep(colour,p);
    }
    public void Ribbon(string tint,V[] a,V[] b,int density=18){
        var col=Geo.C(tint);
        Patch(1,density,(t,v)=>Curve(v<.5f?a:b,t),(t,v)=>col,false);
    }
    public Transform Make(Transform parent,string label,V anchor,V parentAnchor=default,bool outline=true,bool rest=false){
        var node=ShiftArt.Joint(parent,label,World(anchor-parentAnchor));
        var vertices=new V[positions.Count];
        for(int k=0;k<positions.Count;k++){
            V v=positions[k];
            if(rest){
                // Contact pad deforms slightly where the glove rests on wood.
                if(v.y<.012f)v.y=.00028f+.01172f*Mathf.Exp((v.y-.012f)/.0052f);
            }
            vertices[k]=v-World(anchor);
        }
        Mesh mesh=new Mesh{name=label,indexFormat=vertices.Length>65533?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.vertices=vertices;mesh.SetColors(colours);mesh.SetUVs(0,ink);faces.Reverse();mesh.SetTriangles(faces,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        #if UNITY_EDITOR
        mesh.UploadMeshData(!Application.isBatchMode);
#else
        mesh.UploadMeshData(true);
#endif
        var filter=node.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
        var renderer=node.gameObject.AddComponent<MeshRenderer>();
        if(!material){
            material=new Material(Resources.Load<Shader>("Woodcut"));
            material.SetTexture("_FlightSheet",Resources.Load<Texture2D>("MiraFlight"));
        }
        var props=new MaterialPropertyBlock();
        props.SetFloat("_CrewPortrait",outline?2:1);
        renderer.SetPropertyBlock(props);renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.TwoSided;
        renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return node;
    }
}
