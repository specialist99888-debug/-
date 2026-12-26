using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector2;

// A single batch of cut vinyl, indicator lines, segmented meters and symbols.
// Local positive Y points down in the printed coordinate system.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TabletInk:MaskableGraphic
{
    public TabletInk(){useLegacyMeshGeneration=false;}
    public override Texture mainTexture=>Texture2D.whiteTexture;
    readonly List<UIVertex> verts=new(1500);
    readonly List<int> indices=new(2500);
    readonly V[] rim=new V[8];
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();
        foreach(var v in verts)vh.AddVert(v);
        for(int i=0;i<indices.Count;i+=3)vh.AddTriangle(indices[i],indices[i+1],indices[i+2]);
    }
    public void Begin(){verts.Clear();indices.Clear();}
    public void Finish()=>SetVerticesDirty();
    void Vertex(V p,Color32 tint){
        var v=UIVertex.simpleVert;
        v.position=new Vector3(p.x,-p.y,0);v.color=tint;verts.Add(v);
    }
    void Face(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
    public void Triangle(V a,V b,V c,Color32 colour){
        int n=verts.Count;Vertex(a,colour);Vertex(b,colour);Vertex(c,colour);
        Face(n,n+1,n+2);
    }
    public void Quad(V a,V b,V c,V d,Color32 colour){
        int n=verts.Count;Vertex(a,colour);Vertex(b,colour);Vertex(c,colour);Vertex(d,colour);
        Face(n,n+1,n+2);Face(n,n+2,n+3);
    }
    public void Stripe(float x,float y,float w,float h,float rake,Color32 c)=>
        Quad(new(x+rake,y),new(x+w+rake,y),new(x+w,y+h),new(x,y+h),c);
    public void Line(V a,V b,float width,Color32 c){
        V side=V.Perpendicular((b-a).normalized)*(.5f*width);
        Quad(a+side,b+side,b-side,a-side,c);
    }
    public void Disc(float x,float y,float rx,float ry,Color32 colour,int sides=18){
        int n=verts.Count;
        for(int i=0;i<sides;i++){
            float a=i*(Mathf.PI*2/sides);
            Vertex(new(x+rx*Mathf.Cos(a),y+ry*Mathf.Sin(a)),colour);
            if(i>=2)Face(n,n+i-1,n+i);
        }
    }
    public void Tile(float x,float y,float w,float h,float cut,Color32 tint,float slope=0){
        cut=Mathf.Min(cut,w*.5f,h*.5f);
        rim[0]=new(x+cut+slope,y);rim[1]=new(x+w-cut+slope,y);
        rim[2]=new(x+w+slope,y+cut);rim[3]=new(x+w,y+h-cut);
        rim[4]=new(x+w-cut,y+h);rim[5]=new(x+cut,y+h);
        rim[6]=new(x,y+h-cut);rim[7]=new(x+slope,y+cut);
        int n=verts.Count;
        for(int i=0;i<8;i++){Vertex(rim[i],tint);if(i>=2)Face(n,n+i-1,n+i);}
    }
    public void Tree(float x,float ground,float h,Color32 tint){
        for(int i=0;i<3;i++){
            float y=ground-h*(1-.211f*i),b=h*(.151f+.042f*i);
            Triangle(new(x-b,y+h*.415f),new(x,y),new(x+b,y+h*.415f),tint);
        }
        Stripe(x-h*.033f,ground-h*.294f,h*.066f,h*.294f,0,tint);
    }
    public void Coins(float x,float y,float scale,Color32 colour,Color32 shadow){
        for(int i=0;i<2;i++){
            float u=x+(i==0?11:-11)*scale;
            for(int j=0;j<(i==0?4:2);j++){
                float v=y+scale*(14-j*11-i*(-9));
                Disc(u,v,19*scale,8*scale,shadow);
                Disc(u,v-3*scale,18*scale,7*scale,colour);
                Disc(u,v-7*scale,18*scale,7*scale,colour);
                Disc(u,v-7*scale,14*scale,4*scale,shadow);
            }
        }
    }
}
