using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using Cell=UnityEngine.Vector2Int;
using static District;

public sealed partial class ResinField
{
    // Independent of the 48 m forest cells and the authoritative collision ring.
    const int MeadowSize=12;
    int patchRadius2=13,clumps=23;
    readonly Dictionary<Cell,int> plantDensity=new();
    public void SetDetail(int range,int foliage,int shadows)
    {
        if(groves!=null){
            groves.range=range switch {0=>100,1=>136,2=>164,_=>178};
            groves.detail=range switch {0=>36,1=>52,2=>69,_=>85};
            groves.shadowDetail=shadows switch {0=>0,1=>9,2=>16,3=>23,_=>31};
        }
        // Stop the blades short of the closest missing corner. Repair changes
        // one patch per step, retaining the old mesh until its replacement exists.
        Shader.SetGlobalFloat("_GrassReach",foliage switch {0=>15,1=>22,2=>30,_=>35});
        int density=foliage switch {0=>13,1=>18,2=>23,_=>27};
        if(clumps==density)return;
        clumps=density;
        patchRadius2=foliage switch {0=>5,1=>9,2=>13,_=>17};
        lastPatch=new Cell(-999,-999);
    }
    readonly Dictionary<Cell,Transform> meadow=new();
    readonly List<Cell> sow=new();
    Cell lastPatch=new(-999,-999);
    static Material grassMaterial;
    GrassMesh grass;

    void Meadows(V eye)
    {
        Cell next=new(Mathf.FloorToInt(eye.x/MeadowSize),Mathf.FloorToInt(eye.z/MeadowSize));
        int budget=1;
        if(next!=lastPatch){
            if((next-lastPatch).sqrMagnitude>2)budget=5;
            lastPatch=next;
            expired.Clear();
            foreach(var pair in meadow){
                if((pair.Key-next).sqrMagnitude<=patchRadius2)continue;
                if(pair.Value)Clear(pair.Value);
                expired.Add(pair.Key);
            }
            foreach(var key in expired){meadow.Remove(key);plantDensity.Remove(key);}
            sow.Clear();
            for(int x=-4;x<=4;x++)for(int z=-4;z<=4;z++){
                Cell key=next+new Cell(x,z);
                if(x*x+z*z<=patchRadius2&&(!plantDensity.TryGetValue(key,out int n)||n!=clumps))sow.Add(key);
            }
            var centre=new Vector2(eye.x/MeadowSize-.5f,eye.z/MeadowSize-.5f);
            sow.Sort((a,b)=>((Vector2)b-centre).sqrMagnitude.CompareTo(((Vector2)a-centre).sqrMagnitude));
        }
        while(budget-->0&&sow.Count>0){
            int index=sow.Count-1;
            var key=sow[index];sow.RemoveAt(index);
            grass??=new GrassMesh();
            var replacement=grass.Plant(scene,key,clumps);
            if(meadow.TryGetValue(key,out var old)&&old)Clear(old);
            meadow[key]=replacement;plantDensity[key]=clumps;
        }
    }

    sealed class GrassMesh
    {
        // One mesh per patch, shared scratch storage, no objects or updates per plant.
        readonly List<V> positions=new(24576);
        readonly List<Vector2> motion=new(24576);
        readonly List<Color32> colours=new(24576);
        readonly List<int> indices=new(45056);
        readonly Color32[,] leaf=new Color32[7,4];
        static readonly Color32 straw=Geo.C("d6af60"),cream=Geo.C("f4dca5"),gold=Geo.C("eda941");
        System.Random random;

        public GrassMesh(){
            for(int i=0;i<7;i++)for(int k=0;k<4;k++)leaf[i,k]=Geo.C(grasses[i,k]);
        }
        float R(float a=0,float b=1)=>a+(b-a)*(float)random.NextDouble();
        void Vertex(V p,float bend,float rise,Color32 colour){
            positions.Add(p);motion.Add(new Vector2(bend,rise));colours.Add(colour);
        }
        void Face(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        // Two tapering segments. UV.y stores true vertical displacement from the
        // root, so a blade folds into its own slope at the edge of view.
        void Blade(V root,V lean,V side,float height,Color32 tint,bool bloom)
        {
            int v=positions.Count;
            float mid=height*.60f;
            V elbow=root+lean*.24f+up*mid;
            V tip=root+lean+up*height;
            Vertex(root-side,0,0,tint);
            Vertex(root+side,0,0,tint);
            Vertex(elbow-side*.69f,.56f,mid,tint);
            Vertex(elbow+side*.69f,.56f,mid,tint);
            Vertex(tip,1,height,tint);
            Face(v,v+1,v+2);Face(v+2,v+1,v+3);Face(v+2,v+3,v+4);
            if(!bloom)return;

            // Four cupped petals or a pair of dry awns. All start on the tip,
            // with matching motion weights so wind never detaches a seed head.
            bool flower=R()<.33f;
            Color32 colour=flower?(R()<.66f?cream:gold):straw;
            int heads=flower?4:2;
            float angle=R(0,6.28f);
            for(int j=0;j<heads;j++){
                V direction=Dir(angle+6.283185f*j/heads);
                V offset=flower?direction*.032f+up*R(.006f,.023f):direction*.023f+up*R(.046f,.089f);
                V wing=V.Cross(direction,up)*(flower?.018f:.011f);
                int i=positions.Count;
                Vertex(tip,1,height,gold);
                Vertex(tip+offset*.65f-wing,1,height+offset.y*.65f,colour);
                Vertex(tip+offset,1,height+offset.y,colour);
                Vertex(tip+offset*.65f+wing,1,height+offset.y*.65f,colour);
                Face(i,i+1,i+2);Face(i,i+2,i+3);
            }
        }

        void Tuft(V p)
        {
            if(ClearOfPlants(p,false))return;
            float road=Road(p);
            if(road<-.21f)return;
            int pool=Pool(p,.12f);
            float wet=pool<0?-2f:Lakes[pool].origin.y-p.y;
            if(wet>.17f)return;
            var stand=Grove(p,pool);
            float band=Mathf.Sin(p.z*.49f+p.x*.18f)*Mathf.Cos(p.z*.28f-p.x*.47f);
            float cover=Mathf.Clamp01(.61f+.39f*band+.27f*Mathf.Sin(p.z*1.1f-p.x*.87f)+R(-.15f,.15f));
            float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.21f,.54f,road));
            bool rush=wet>-.13f;
            float density=stand==Stand.Scorched?.32f:rush?.51f:1;
            if(R()>(.24f+.91f*cover)*edge*density)return;
            int count=random.Next(7,12);
            int biome=(int)stand,shade=cover<.36f?0:random.Next(3);
            var main=leaf[biome,shade];
            float height=(rush?.54f:.17f+.29f*cover)*(.5f+.5f*edge)*R(.75f,1.22f);
            float spin=R(0,6.283185f);
            bool bloom=!rush&&stand!=Stand.Scorched&&R()<.076f*cover;
            for(int i=0;i<count;i++){
                V dir=Dir(spin+i*2.39996f);
                V root=Ground(p+dir*R(.018f,.135f))-up*.039f;
                bool head=bloom&&i==0;
                V side=V.Cross(dir,up)*(head?.006f:R(.008f,.019f));
                V lean=dir*height*(rush||head?R(.07f,.29f):R(.18f,.76f));
                Color32 tint=Color32.Lerp(main,leaf[biome,random.Next(4)],R(.32f,.92f));
                if(i==1&&cover>.71f)tint=leaf[biome,3];
                tint.a=(byte)(128+dir.x*116);
                Blade(root,lean,side,height*(head?1.26f:R(.57f,1.06f)),tint,head);
            }
        }

        public Transform Plant(Transform parent,Cell key,int clumps)
        {
            positions.Clear();indices.Clear();motion.Clear();colours.Clear();
            random=new System.Random(unchecked(Seed(key)+371));
            V basePoint=new(key.x*MeadowSize,0,key.y*MeadowSize);
            for(int x=0;x<clumps;x++)for(int z=0;z<clumps;z++){
                V p=basePoint+new V(x+R(.04f,.96f),0,z+R(.04f,.96f))*(MeadowSize/(float)clumps);
                Tuft(Ground(p));
            }
            if(positions.Count==0)return null;
            if(!grassMaterial)grassMaterial=new Material(Resources.Load<Shader>("Meadow"));
            var model=new Mesh{name="Осока и луговые травы"};
            if(positions.Count>65534)model.indexFormat=IndexFormat.UInt32;
            model.SetVertices(positions);model.SetColors(colours);model.SetUVs(0,motion);
            model.SetTriangles(indices,0);
            var bounds=model.bounds;
            bounds.Expand(new V(.92f,.27f,.92f));
            model.bounds=bounds;
            model.UploadMeshData(true);
            var patch=Child(parent,"Травы "+key);
            patch.gameObject.AddComponent<MeshFilter>().sharedMesh=model;
            var renderer=patch.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=grassMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return patch;
        }
    }
}
