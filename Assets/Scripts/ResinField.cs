using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Cell=UnityEngine.Vector2Int;
using static District;

// Coordinates and harvest state live for the whole run. Meshes and PhysX shapes have
// independent lifetimes so a remote miner never needs the host to render the mine.
public sealed partial class ResinField
{
    public sealed class Deposit
    {
        public V p;
        public int kind;
        public Transform art;
        internal Transform crown,stump;
        internal BoxCollider trunk;
        internal V axis;
        internal float age=-1,stop;
        internal int lastSeen=-1;
        internal bool planted;
        public int Hits=>1;
    }
    static Quaternion ResourceTurn(int id)=>Quaternion.Euler(0,(id*137)%90,0);
    static V SapSeam(int side,float v){
        float a=(side-1)*1.5708f;
        return Dir(a)*(.539f-.023f*v)+Dir(a+1.5708f)*(.064f*Mathf.Sin(6*v+2*side))+V.up*(.64f+side*.059f+1.46f*v);
    }
    // Shared by local and remote impacts. Use the same orientation even when the
    // host's render tiles are unloaded near the player who is doing the work.
    public V HarvestPoint(int id,V player){
        Deposit d=nodes[id];
        V toward=player-d.p;toward.y=0;toward.Normalize();
        if(d.kind==0)return d.p+up*1.17f+toward*.535f;
        if(d.kind==2)return d.p+new V(toward.x<0?-.422f:.422f,.45f,toward.z<0?-.383f:.383f);
        Quaternion rotation=ResourceTurn(id);
        V local=Quaternion.Inverse(rotation)*toward;
        V pos=default;float best=float.MinValue;
        if(d.kind==1){
            for(int i=0;i<4;i++){
                V normal=Dir((i-1)*1.5708f);
                float score=V.Dot(normal,local);
                if(score<=best)continue;
                best=score;pos=SapSeam(i,1f/3)+normal*.142f;
            }
        }else if(d.kind==3){
            for(int i=1;i<10;i++){
                Outposts.Crystal(i,out V normal,out V root,out V crown);
                float score=V.Dot(normal,local)+crown.y*.27f;
                if(score<=best)continue;
                best=score;pos=V.Lerp(root,crown,.92f)+normal*(.106f+.032f*(i%4));
            }
        }else return d.p+toward*.22f+up*.48f;
        return d.p+rotation*pos;
    }
    public static readonly string[] Names={"Дрова","Живая смола","Детали","Чёрная смола","Биопроба"};
    public static readonly int[] Tool={0,4,5,6,7};
    public static readonly string[] Gear={"Топор","Фонарь","Дробовик","Винтовка","Подсочник","Ключ","Кирка","Пробоотборник","Детектор","Ракетница","Дубинка"};
    public static readonly int[] Prices={30,65,90,145,115};
    public static readonly float[] Seconds={3*ToolStroke.Chop,1.75f,1.2f,3*ToolStroke.Mine,1.65f};
    public readonly List<Deposit> nodes=new();
    readonly Dictionary<Cell,List<int>> points=new();
    readonly Dictionary<Cell,MeshCollider> solid=new();
    readonly HashSet<Collider> soil=new();
    public bool IsTerrain(Collider surface)=>surface is MeshCollider&&soil.Contains(surface);
    readonly Dictionary<Cell,TileView> view=new();
    readonly List<Cell> expired=new();
    readonly List<(Cell c,bool detailed)> queue=new();
    readonly HashSet<Cell> needed=new();
    readonly Transform scene;
    readonly Geo[] harvest=new Geo[5];
    // Mesh.SetVertices/SetTriangles copy data, so keep buffers for subsequent chunks.
    static Material lakeSurface;
    readonly Geo visualScratch=new(),liquidScratch=new(),solidScratch=new();
    readonly Cell[] tracked=new Cell[Contract.Limit+1];
    Cell focus=new(-99,-99);
    bool init;
    public int VisualTiles=>view.Count;
    public int CollisionTiles=>solid.Count;
    readonly struct TileView
    {
        public readonly Transform root,stand;
        public readonly bool detailed;
        public TileView(Transform t,Transform forest,bool full){root=t;stand=forest;detailed=full;}
    }
    public ResinField(Transform parent)
    {
        scene=parent;
#if !PINE_WORKER
        PrepareNursery();
        for(int i=0;i<harvest.Length;i++)harvest[i]=Resource(i);
        Yard();
#endif
        Add(new V(-3.4f,0,14.4f),1);Add(new V(5.3f,0,15.2f),0);
        Add(new V(-5,0,23),0);Add(new V(3.9f,0,25),1);Add(new V(-5,0,34),2);
        Add(new V(-16,0,3.8f),0);Add(new V(15,0,-3.6f),1);Add(new V(23,0,4),2);
        Add(new V(17,0,32),4);Add(new V(-40,0,31),3);
        int[,] stock={{2,2,3},{4,2,4},{3,3,3},{2,2,4},{4,4,3},{2,3,2}};
        for(int site=0;site<Sites.Length;site++){
            for(int j=0;j<3;j++)Add(Sites[site]+Outposts.Loot(site,j),stock[site,j],false);
        }
        // Every map cell has a fixed seed. No dependency on render order or player count.
        var dice=new System.Random(271817);
        for(int i=-25;i<25;i++)for(int j=-25;j<25;j++){
            for(int pass=0;pass<2;pass++){
                var p=new V(Tile*(i+.1f+.8f*(float)dice.NextDouble()),0,Tile*(j+.1f+.8f*(float)dice.NextDouble()));
                float pick=(float)dice.NextDouble();
                if(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))<40||Clearing(p)||Road(p)<.77f||Site(p,40)>=0)continue;
                int lake=Pool(p);
                if(lake>=0&&!Lakes[lake].bog&&Lakes[lake].Radius(p.x,p.z)<.7f)continue;
                int type=lake>=0?4:pick<.27f?0:pick<.64f?1:pick<.81f?2:pick<.91f?3:4;
                Add(p,type);
                if(dice.NextDouble()>.11)break;
            }
        }
        for(int i=3;i<Roads.Count;i+=5){
            var road=Roads[i];var n=Vector2.Perpendicular((road.b-road.a).normalized);
            Vector2 v=road.b+n*(i%2==1?-5:5);
            V p=new(v.x,0,v.y);
            if(p.sqrMagnitude<46*46||Clearing(p)||Road(p)<.7f||Pool(p)>=0)continue;
            Add(p,i%4==0?2:i%3==0?0:1);
        }
        IndexWarnings();
        PhysicsNear(null);
    }
    void Add(V p,int kind,bool snap=true){
        if(snap)p=Ground(p);
        if(Pool(p)>=0&&snap&&kind==4)p.y=Mathf.Max(p.y,Lakes[Pool(p)].origin.y-.035f);
        Cell key=CellAt(p);
        if(!points.TryGetValue(key,out var list))points.Add(key,list=new List<int>());
        foreach(int id in list)if((nodes[id].p-p).sqrMagnitude<7)return;
        list.Add(nodes.Count);
        nodes.Add(new Deposit{p=p,kind=kind});
    }
    static Cell CellAt(V p)=>District.Cell(p);
    static V Base(Cell c)=>new(c.x*Tile,0,c.y*Tile);
    static int Seed(Cell q)=>unchecked(q.x*674621^q.y*5618057^184321);
    static Transform Child(Transform parent,string name)
    {
        Transform child=new GameObject(name).transform;
        child.SetParent(parent,false);return child;
    }
    static void Drop(Object obj){if(!obj)return;if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);}
    static void Clear(Transform root){
        root.gameObject.SetActive(false);
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))Drop(f.sharedMesh);
        foreach(var c in root.GetComponentsInChildren<MeshCollider>(true))Drop(c.sharedMesh);
        Drop(root.gameObject);
    }
    public int Nearby(Contract.Crew p,byte[] hits,Contract shift)
    {
        float best=3.55f;int found=-1;
        V direction=Quaternion.Euler(0,p.yaw,0)*V.forward;
        Cell cell=CellAt(p.p);
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
            if(!points.TryGetValue(cell+new Cell(x,z),out var list))continue;
            foreach(int i in list){
                if(hits[i]==0)continue;
                V d=nodes[i].p-p.p;
                if(Mathf.Abs(d.y)>2)continue;
                d.y=0;float dist=d.magnitude;
                if(dist>2.95f)continue;
                float dot=V.Dot(direction,d.normalized);
                if(dot<.24f&&dist>1.3f)continue;
                float score=dist+.56f*(1-dot);
                if(score<best&&shift.Touch(p,HarvestPoint(i,p.p),nodes[i].kind<=1?.231f:.083f)){
                    best=score;found=i;
                }
            }
        }
        return found;
    }
    public void PhysicsNear(Contract.Crew[] party,V? predator=null)
    {
        bool change=!init||party==null;init=true;
        for(int i=0;i<tracked.Length;i++){
            Cell cell=i==Contract.Limit?(predator.HasValue?CellAt(predator.Value):new Cell(-100,-100)):
                party==null&&i==0?Cell.zero:party?[i]==null?new Cell(-100,-100):CellAt(party[i].p);
            if(tracked[i]!=cell){change=true;tracked[i]=cell;}
        }
        if(!change)return;
        needed.Clear();
        foreach(Cell c in tracked){
            if(c.x== -100)continue;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)needed.Add(c+new Cell(x,z));
        }
        expired.Clear();
        foreach(var pair in solid)if(!needed.Contains(pair.Key)){soil.Remove(pair.Value);Clear(pair.Value.transform);expired.Add(pair.Key);}
        foreach(Cell q in expired)solid.Remove(q);
        foreach(Cell q in needed)LoadSolid(q);
        Physics.SyncTransforms();
    }
    bool LoadSolid(Cell q)
    {
        if(solid.ContainsKey(q))return false;
        var t=Child(scene,"Грунт "+q);
        var g=solidScratch;g.Reset();
        // Keep ground and tree collision in independent batches. The bear
        // samples the same triangle heights as the player on steep banks.
        soil.Add(solid[q]=GroundCollider(q,t));
        Forest(q,g,true,false);
        if(points.TryGetValue(q,out var local))foreach(int id in local)
            if(nodes[id].kind==0)TimberCollider(t,id);
        g.Collider(t,"Стволы и валуны");
        return true;
    }
    // A sniper can see beyond the normal collision ring. Cover the whole shot,
    // including the adjacent cell when the sight line grazes a corner.
    public void CoverShot(V eye,V aim)
    {
        bool changed=false;
        for(int d=44;d<=160;d+=8){
            V point=eye+aim*d;
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                changed|=LoadSolid(CellAt(point+new V(7*i,0,7*j)));
        }
        if(changed)Physics.SyncTransforms();
    }
    public void Render(V eye,byte[] hits,float dt)
    {
        Meadows(eye);
        Cell center=CellAt(eye);
        if(center!=focus){
            bool first=(center-focus).sqrMagnitude>4;
            focus=center;
            queue.Clear();
            expired.Clear();
            foreach(var pair in view){
                Cell d=pair.Key-center;
                if(d.sqrMagnitude>20){Unload(pair.Key);expired.Add(pair.Key);}
            }
            foreach(Cell q in expired)view.Remove(q);
            for(int x=-4;x<=4;x++)for(int z=-4;z<=4;z++){
                Cell delta=new(x,z),q=center+delta;
                if(delta.sqrMagnitude>20)continue;
                bool full=delta.sqrMagnitude<=6;
                if(!view.TryGetValue(q,out var tile)||tile.detailed!=full)queue.Add((q,full));
            }
            queue.Sort((a,b)=>(b.c-center).sqrMagnitude.CompareTo((a.c-center).sqrMagnitude));
            if(first)while(queue.Count>0&&(queue[queue.Count-1].c-center).sqrMagnitude<=2)LoadNext();
        }
        if(queue.Count>0)LoadNext();
        foreach(var pair in view){
            if(!points.TryGetValue(pair.Key,out var ids))continue;
            foreach(int slot in ids){
                var t=nodes[slot].art;bool active=hits==null||hits[slot]>0;
                if(t&&t.gameObject.activeSelf!=active)t.gameObject.SetActive(active);
                var d=nodes[slot];
                if(d.kind==0&&(d.lastSeen!=(active?1:0)||d.age>=0||d.planted)){
                    CutPose(d,slot,active,dt);d.planted=false;
                }
            }
        }
    }
    void Unload(Cell key){
        groves?.Remove(key);
        if(points.TryGetValue(key,out var ids))foreach(int i in ids){
            var d=nodes[i];
            d.art=d.crown=d.stump=null;
            // Do not resume a stale falling animation after a trip across the map.
            d.age=-1;d.lastSeen=-1;
        }
        Clear(view[key].root);
    }
    void LoadNext(){
        var task=queue[queue.Count-1];queue.RemoveAt(queue.Count-1);
        var q=task.c;
        // A change of canopy LOD does not invalidate the soil, lake bed,
        // harvest state or a tree in the middle of its fall.
        bool swap=view.TryGetValue(q,out var tile);
        if(swap){
            groves?.Remove(q);Clear(tile.stand);
        }
        groves?.Begin(q);
        Transform t=swap?tile.root:Child(scene,"Квартал "+q);
        var g=visualScratch;var water=liquidScratch;g.Reset();water.Reset();
        rng=new System.Random(Seed(q));
        if(!swap&&CanHaveWater(q))WaterSurface(q,water);
        Forest(q,g,false,task.detailed);
        if(task.detailed){
            Undergrowth(q,g);
            Warnings(q,g);
        }
        var trees=g.Make(t,"Сосняк");
        SurfaceFinish(trees);
        view[q]=new TileView(t,trees,task.detailed);
        if(swap)return;
        Land(q,t,trees.GetComponent<MeshRenderer>().sharedMaterial);
        if(!water.Empty){
            var r=water.Make(t,"Затон").GetComponent<MeshRenderer>();
            if(!lakeSurface)lakeSurface=new Material(Resources.Load<Shader>("Floodplain"));
            r.sharedMaterial=lakeSurface;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if(points.TryGetValue(q,out var ids))foreach(int id in ids){
            var d=nodes[id];
            d.art=harvest[d.kind].Make(t,Names[d.kind]);d.art.position=d.p;
            if(d.kind==0){PlantTimber(t,d,id);d.planted=true;}
            if(d.kind==1||d.kind==3)d.art.localRotation=ResourceTurn(id);
        }
    }
    static bool CanHaveWater(Cell q){
        V centre=Base(q)+new V(Tile*.5f,0,Tile*.5f);
        foreach(var b in Lakes){
            // Radius() varies by at most .12 and the shore margin is .15.
            if(Mathf.Abs(centre.x-b.origin.x)<b.rx*1.28f+Tile*.5f&&
               Mathf.Abs(centre.z-b.origin.z)<b.rz*1.28f+Tile*.5f)return true;
        }
        return false;
    }
    // The collision surface and the flooded cell share the same 17 x 17
    // corner heights and the same diagonal used by District.Height.
    const int GroundPitch=Tile/District.Grid+1;
    readonly V[] corners=new V[GroundPitch*GroundPitch];
    static readonly int[] cornerIndices=RegularIndices(GroundPitch);
    static int[] RegularIndices(int side){
        int[] faces=new int[6*(side-1)*(side-1)];
        int f=0;
        for(int z=0;z<side-1;z++)for(int x=0;x<side-1;x++){
            int i=z*side+x;
            faces[f++]=i;faces[f++]=i+side+1;faces[f++]=i+1;
            faces[f++]=i;faces[f++]=i+side;faces[f++]=i+side+1;
        }
        return faces;
    }
    void Corners(Cell q){
        int startX=q.x*(GroundPitch-1),startZ=q.y*(GroundPitch-1);
        for(int z=0,i=0;z<GroundPitch;z++)for(int x=0;x<GroundPitch;x++,i++){
            int gx=startX+x,gz=startZ+z;
            corners[i]=new V(gx*District.Grid,Level(gx,gz),gz*District.Grid);
        }
    }
    MeshCollider GroundCollider(Cell q,Transform parent){
        Corners(q);
        var mesh=new Mesh{name="Рельеф",vertices=corners,triangles=cornerIndices};
        var c=parent.gameObject.AddComponent<MeshCollider>();
        // Regular indices already share edges. This grid has no coincident
        // vertices, zero-area triangles or inconsistent winding.
        c.cookingOptions=MeshColliderCookingOptions.UseFastMidphase|MeshColliderCookingOptions.CookForFasterSimulation;
        c.sharedMesh=mesh;
        return c;
    }
    void WaterSurface(Cell q,Geo water){
        Corners(q);
        for(int x=0;x<GroundPitch-1;x++)for(int z=0;z<GroundPitch-1;z++){
            int i=z*GroundPitch+x;
            V a=corners[i],b=corners[i+1],c=corners[i+GroundPitch+1],d=corners[i+GroundPitch];
            int pool=Pool((a+c)*.5f,.15f);
            if(pool<0)continue;
            Basin l=Lakes[pool];
            if(Mathf.Min(Mathf.Min(a.y,b.y),Mathf.Min(c.y,d.y))<l.origin.y)
                water.Lake(a,d,c,b,l.origin.y,l.bog);
        }
    }
    bool Exclude(V p,Cell q)
    {
        if(Clearing(p)||Road(p)<.72f||NearWarning(q,p))return true;
        if(points.TryGetValue(q,out var ids))foreach(int id in ids)if((p-nodes[id].p).sqrMagnitude<6.2f)return true;
        return false;
    }
    // Field objectives and collision tiles must use the exact same tree candidates.
    static void TreeSample(System.Random rng,V origin,int row,int col,out V p,out float scale,out float type,out float yaw,out int j)
    {
        float Range(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        p=Ground(origin+new V((col+Range(.15f,.85f))*Tile/9,0,(row+Range(.15f,.85f))*Tile/9));
        scale=Range(.59f,1.42f);type=Range(0,1);yaw=Range(0,360);j=rng.Next(Variants);
    }
    void Forest(Cell q,Geo g,bool physics,bool detailed)
    {
        var origin=Base(q);
        rng=new System.Random(Seed(q)+38);
        // Keep placement draws independent of quality. Collisions use the exact same tree list.
        for(int row=0;row<9;row++)for(int col=0;col<9;col++){
            TreeSample(rng,origin,row,col,out V p,out float scale,out float type,out float yaw,out int j);
            if(Exclude(p,q))continue;
            int pool=Pool(p);bool bog=pool>=0&&Lakes[pool].bog;
            if(pool>=0&&(!bog||type<.58f))continue;
            if(type<.07f)continue;
            bool stone=type<.165f;
            float radius=stone?.74f*scale:.42f*scale;
            if(physics){
                float h=stone?scale*.97f:6;
                g.Box(p+up*(h*.5f-.3f),new V(radius*2,h+.58f,radius*2),"777777");
            } else if(stone){
                Plant(g,stones[j],p,scale,Quaternion.Euler(0,yaw,0));
            } else {
                int genus=Species(Grove(p,pool),type);
                Plant(g,trees[detailed||groves!=null?0:1,genus,j],p-up*.29f,scale,Quaternion.Euler(0,yaw,0),trees[1,genus,j]);
            }
        }
        if(points.TryGetValue(q,out var list))foreach(int k in list){
            var n=nodes[k];
            if(n.kind==3){
                if(physics)g.Box(n.p+up*.28f,new V(1.19f,.675f,1.06f),"453947");
                else Outposts.StoneBed(g,n.p,1);
            }
            if(n.kind!=1)continue;
            if(physics)g.Box(n.p+up*2.7f,new V(.94f,6,.94f),"554444");
            else Plant(g,trees[detailed||groves!=null?0:1,0,k%Variants],n.p-up*.15f,1,Quaternion.identity,trees[1,0,k%Variants]);
        }
    }
}
