using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One shared mesh for the frame, controls and pictograms. Only the text
// has separate renderers. No textures are allocated on a settings change.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PinePaper : MaskableGraphic
{
    readonly List<UIVertex> corners=new(1740);
    readonly List<int> triangles=new(2740);
    Texture2D sheet;
    public void Sheet(Texture2D t){sheet=t;SetMaterialDirty();}
    public override Texture mainTexture=>sheet?sheet:Texture2D.whiteTexture;
    void SpriteCorner(float x,float y,float u,float v,Color32 tint){
        var a=UIVertex.simpleVert;a.position=new Vector3(x,-y,0);a.color=tint;a.uv0=new Vector2(u,v);corners.Add(a);
    }
    public void Badge(int symbol,float x,float y,float w,float h,Color32 tint){
        int n=corners.Count;
        const float dx=.125f,dy=192f/780;
        float u=symbol%8*dx,v=1-symbol/8*dy;
        SpriteCorner(x,y,u,v,tint);SpriteCorner(x+w,y,u+dx,v,tint);
        SpriteCorner(x+w,y+h,u+dx,v-dy,tint);SpriteCorner(x,y+h,u,v-dy,tint);
        Tri(n,n+1,n+2);Tri(n+2,n+3,n);
    }
    public void Begin(){corners.Clear();triangles.Clear();}
    public void Finish()=>SetVerticesDirty();
    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();mesh.AddUIVertexStream(corners,triangles);
    }
    void Vertex(float x,float y,Color32 tint){
        UIVertex v=UIVertex.simpleVert;
        v.position=new Vector3(x,-y,0);v.color=tint;v.uv0=new Vector2(.0025f,.005f);
        corners.Add(v);
    }
    void Tri(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
    public void Triangle(float x,float y,float a,float b,float u,float v,Color32 tint){
        int n=corners.Count;
        Vertex(x,y,tint);Vertex(a,b,tint);Vertex(u,v,tint);
        Tri(n,n+1,n+2);
    }
    public void Wash(float x,float y,float w,float h,Color32 a,Color32 b,bool vertical=false){
        int n=corners.Count;
        Vertex(x,y,a);Vertex(x+w,y,vertical?a:b);Vertex(x+w,y+h,b);Vertex(x,y+h,vertical?b:a);
        Tri(n,n+1,n+2);Tri(n+2,n+3,n);
    }
    public void Bar(float x,float y,float w,float h,Color32 color,float lean=0){
        if(w<=0||h<=0)return;
        int n=corners.Count;
        Vertex(x+lean,y,color);Vertex(x+w+lean,y,color);Vertex(x+w,y+h,color);Vertex(x,y+h,color);
        Tri(n,n+1,n+2);Tri(n+2,n+3,n);
    }
    public void Box(float x,float y,float w,float h,Color32 color,float bevel=5){
        if(w<=0||h<=0)return;
        float b=Mathf.Min(bevel,Mathf.Min(w,h)*.5f);
        int n=corners.Count;
        Vertex(x+b,y,color);Vertex(x+w-b,y,color);Vertex(x+w,y+b,color);Vertex(x+w,y+h-b,color);
        Vertex(x+w-b,y+h,color);Vertex(x+b,y+h,color);Vertex(x,y+h-b,color);Vertex(x,y+b,color);
        for(int i=1;i<7;i++)Tri(n,n+i,n+i+1);
    }
    public void Disc(float x,float y,float radius,Color32 color,int segments=16){
        int n=corners.Count;
        for(int i=0;i<segments;i++){
            float a=2*Mathf.PI*i/segments;
            Vertex(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,color);
        }
        for(int i=1;i<segments-1;i++)Tri(n,n+i,n+i+1);
    }
    public void Line(float x,float y,float x2,float y2,float stroke,Color32 color){
        Vector2 normal=(new Vector2(y-y2,x2-x)).normalized*(stroke*.5f);
        int n=corners.Count;
        Vertex(x+normal.x,y+normal.y,color);Vertex(x2+normal.x,y2+normal.y,color);
        Vertex(x2-normal.x,y2-normal.y,color);Vertex(x-normal.x,y-normal.y,color);
        Tri(n,n+1,n+2);Tri(n+2,n+3,n);
    }
    public void Pine(float centre,float bottom,float size,Color32 tint){
        for(int i=0;i<3;i++){
            float w=size*(.142f+i*.051f),top=bottom-size*(1-.185f*i);
            Triangle(centre,top,centre+w,top+.48f*size,centre-w,top+.48f*size,tint);
        }
        Bar(centre-.044f*size,bottom-size*.181f,size*.088f,size*.182f,tint);
    }
}
