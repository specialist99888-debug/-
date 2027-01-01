using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class TrackTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("След Хозяина",1);
        var s=t.scene;
        object On(Shift scene,string name)=>typeof(Shift).GetField(name,Hidden).GetValue(scene);
        var trail=(PawTrail)On(s,"tracks");
        var mesh=(Mesh)typeof(PawTrail).GetField("mesh",Hidden).GetValue(trail);
        var ink=(MeshRenderer)typeof(PawTrail).GetField("ink",Hidden).GetValue(trail);
        var stage=typeof(Shift).GetMethod("PawLands",Hidden);
        var dust=(MeshRenderer)On(s,"dust");
        var marks=new List<Vector4>();
        float worst=0;
        int n=0,floor=0;
        void Geometry(){
            mesh.GetUVs(0,marks);
            var vertices=mesh.vertices;
            var order=mesh.triangles;
            t.Check(marks.Count==vertices.Length&&marks.Count<=28*64,"projected stamp limit");
            for(int i=0;i<order.Length;i+=3){
                V a=vertices[order[i]],b=vertices[order[i+1]],c=vertices[order[i+2]];
                V centre=(a+b+c)/3;
                float delta=centre.y-District.Height(centre.x,centre.z)-.004f;
                worst=Mathf.Max(worst,Mathf.Abs(delta));
                t.Check(V.Cross(b-a,c-a).y>0,"backfacing trail");
                n++;
            }
        }
        try{
            trail.Tick(0,0,true);
            t.Check(ink.sharedMaterial.shader.name=="Pine/Pawprint","loaded material");
            for(int i=0;i<192;i++){
                float p=(i+.5f)/192;
                const float l=.5f/192,h=1-l;
                bool Clear(Color32 c)=>c.r==0&&c.g==0;
                t.Check(Clear(PawTrail.Tread(l,p))&&Clear(PawTrail.Tread(h,p))&&Clear(PawTrail.Tread(p,l))&&Clear(PawTrail.Tread(p,h)),"mask edge");
            }
            t.Check(!trail.Press(District.Ground(V.forward*19),V.up,1,1),"degenerate heading");
            foreach(var basin in District.Lakes)
                t.Check(!trail.Press(District.Ground(basin.origin),V.forward,1,.6f),"wet ground");
            t.Check(!trail.Press(District.Sites[2]+new V(2.978f,.039f,4.14f),V.forward,1,1),"steel floor");
            t.Check(!trail.Press(District.Sites[0]+new V(13.54f,3.8f,8.59f),V.forward,1,1),"wood deck");
            t.Check(!trail.Press(V.up*2,V.forward,1,1),"airborne");
            for(int i=0;i<52;i++){
                V ground=District.Ground(new V(-61-i*1.04f,0,29+i*2.317f));
                V face=Quaternion.Euler(0,37*i,0)*V.forward;
                if(!trail.Press(ground,face,i%2==0?1:-1,.8f))continue;
                floor++;trail.Tick(.03f,0,false);Geometry();
            }
            t.Check(floor>34&&n>2900&&worst<.00015f,"slope "+worst+" n "+n+" floor "+floor);
            trail.Tick(9.5f,0,false);t.Check(ink.enabled,"dry print");
            trail.Tick(4.6f,1,false);t.Check(!ink.enabled&&mesh.vertexCount==0,"washed away");
            t.Move(0,V.forward*16);
            stage.Invoke(s,new object[]{V.forward*19,-1,true});t.Draw();
            t.Check(ink.enabled&&dust.enabled,"dirt and mark at touchdown");
            for(int i=0;i<36;i++)t.Draw();
            t.Check(!dust.enabled&&ink.enabled,"clods fell before stamp vanished");
            t.Begin(1);t.Check(!ink.enabled,"fresh contract");
            t.Move(0,District.Lakes[0].origin+V.right*1.2f);
            int before=(int)On(s,"rippleIndex");
            var point=District.Ground(District.Lakes[0].origin);
            stage.Invoke(s,new object[]{point,-1,true});
            stage.Invoke(s,new object[]{point+V.right*1.4f,1,false});
            t.Check((int)On(s,"rippleIndex")==before+2&&!ink.enabled,"one ripple per paw");
            return $"PASS {t.checks} checks, {floor} placements, {n} triangles, projection error {worst:F6} m.";
        }finally{trail.Tick(0,0,true);t.Begin(1);}
    }
}
