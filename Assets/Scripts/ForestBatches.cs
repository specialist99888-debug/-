using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using Cell=UnityEngine.Vector2Int;

// The physics ring and the deterministic tree samples stay on the host. A
// graphical client stores just the transforms, sharing one GPU mesh per type
// and LOD across the whole district. Felled trees still have individual poses.
public sealed partial class ResinField
{
    GroveRenderer groves;
    public void AttachCamera(Camera camera){
        if(!SystemInfo.supportsInstancing||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
        var bark=Resources.Load<Material>("ForestBatch");
        if(bark&&bark.enableInstancing)groves=new GroveRenderer(camera,bark);
    }
    public void ReleaseForest(){groves?.Dispose();groves=null;}
    void Plant(Geo geo,Geo model,V at,float scale,Quaternion turn,Geo simpler=null){
        if(groves==null)geo.Stamp(model,at,scale,turn);
        else groves.Add(model,at,scale,turn,simpler);
    }

    sealed class GroveRenderer
    {
        sealed class Stack
        {
            Matrix4x4[] items=new Matrix4x4[32];
            int count;
            public void Push(in Matrix4x4 pose){
                if(count==items.Length)System.Array.Resize(ref items,count*2);
                items[count++]=pose;
            }
            public void Draw(in RenderParams rp,Mesh prototype){
                for(int start=0;start<count;start+=480)
                    Graphics.RenderMeshInstanced(rp,prototype,0,items,Mathf.Min(count-start,480),start);
                count=0;
            }
        }
        sealed class Model
        {
            public readonly Mesh mesh;
            public readonly Stack colour=new(),caster=new();
            public Model(Geo geo){
                mesh=geo.Bake("Лесной ярус");
                var bounds=mesh.bounds;
                bounds.Expand(.32f);mesh.bounds=bounds;
            }
        }
        readonly struct Stem
        {
            public readonly Matrix4x4 pose;
            public readonly V centre;
            public readonly float radius,reach;
            public readonly Model main,distant;
            public Stem(Model hi,Model lo,V p,Quaternion rotation,float scale){
                pose=Matrix4x4.TRS(p,rotation,V.one*scale);
                var b=hi.mesh.bounds;
                if(hi!=lo)b.Encapsulate(lo.mesh.bounds);
                centre=pose.MultiplyPoint3x4(b.center);
                radius=b.extents.magnitude*scale;
                reach=Mathf.Sqrt(b.extents.x*b.extents.x+b.extents.z*b.extents.z)*scale;
                main=hi;distant=lo;
            }
        }
        readonly Dictionary<Geo,Model> models=new();
        readonly Dictionary<Cell,List<Stem>> cells=new();
        readonly Stack<List<Stem>> pool=new();
        readonly Camera camera;
        readonly Plane[] planes=new Plane[6];
        readonly RenderParams colour,shadow;
        List<Stem> active;
        public float range=176,detail=77,shadowDetail=27;

        public GroveRenderer(Camera view,Material bark){
            camera=view;
            colour=new RenderParams(bark){camera=view,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=true,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off};
            shadow=new RenderParams(bark){camera=view,shadowCastingMode=ShadowCastingMode.ShadowsOnly,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off};
            RenderPipelineManager.beginCameraRendering+=Render;
        }
        public void Dispose(){
            RenderPipelineManager.beginCameraRendering-=Render;
            foreach(var m in models.Values)Drop(m.mesh);
            models.Clear();cells.Clear();pool.Clear();
        }
        public void Begin(Cell key){
            active=pool.Count>0?pool.Pop():new List<Stem>(240);
            cells.Add(key,active);
        }
        public void Remove(Cell key){
            if(cells.Remove(key,out var list)){list.Clear();pool.Push(list);}
        }
        Model Lookup(Geo source){
            if(!models.TryGetValue(source,out var model))models.Add(source,model=new Model(source));
            return model;
        }
        public void Add(Geo source,V position,float scale,Quaternion turn,Geo simpler){
            Model a=Lookup(source),b=simpler==null?a:Lookup(simpler);
            active.Add(new Stem(a,b,position,turn,scale));
        }
        bool Visible(V centre,float radius){
            for(int i=0;i<6;i++)if(planes[i].GetDistanceToPoint(centre)< -radius)return false;
            return true;
        }
        void Render(ScriptableRenderContext context,Camera eye){
            if(eye!=camera)return;
            GeometryUtility.CalculateFrustumPlanes(eye,planes);
            var position=eye.transform.position;
            var sun=RenderSettings.sun;
            float limit=sun&&sun.shadows!=LightShadows.None?
                UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.shadowDistance+22:0;
            float detailed=detail*detail,crisp=shadowDetail*shadowDetail;
            float outer=(range+41)*(range+41);
            foreach(var pair in cells){
                V off=Base(pair.Key)+new V(24,0,24)-position;
                if(off.x*off.x+off.z*off.z>outer)continue;
                var stems=pair.Value;
                for(int j=0;j<stems.Count;j++){
                    var plant=stems[j];
                    float x=plant.centre.x-position.x,z=plant.centre.z-position.z;
                    float dist=x*x+z*z;
                    if(dist>(range+plant.reach)*(range+plant.reach))continue;
                    if(Visible(plant.centre,plant.radius))
                        (dist<detailed?plant.main:plant.distant).colour.Push(plant.pose);
                    // Casters outside the camera frustum can still shadow a visible road.
                    if(limit>0&&dist<(limit+plant.reach)*(limit+plant.reach))
                        (dist<crisp?plant.main:plant.distant).caster.Push(plant.pose);
                }
            }
            foreach(var model in models.Values){
                model.colour.Draw(colour,model.mesh);
                model.caster.Draw(shadow,model.mesh);
            }
        }
    }
}
