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
        public int Hits=>1;
    }
    public static readonly string[] Names={"Дрова","Живая смола","Детали","Чёрная смола","Биопроба"};
    public static readonly int[] Tool={0,4,5,6,7};
    public static readonly string[] Gear={"Топор","Фонарь","Дробовик","Винтовка","Подсочник","Ключ","Кирка","Пробоотборник"};
    public static readonly int[] Prices={30,65,90,145,115};
    public static readonly float[] Seconds={1.45f,1.75f,1.2f,2.1f,1.65f};
    public readonly List<Deposit> nodes=new();
    readonly Dictionary<Cell,List<int>> points=new();
    readonly Dictionary<Cell,Transform> solid=new();
    readonly Dictionary<Cell,TileView> view=new();
    readonly List<Cell> expired=new();
    readonly List<(Cell c,bool detailed)> queue=new();
    readonly HashSet<Cell> needed=new();
    readonly Transform scene;
    readonly Geo[] harvest=new Geo[5],fir=new Geo[6],spruce=new Geo[6];
    // Mesh.SetVertices/SetTriangles copy data, so keep buffers for subsequent chunks.
    readonly Geo visualScratch=new(),liquidScratch=new(),solidScratch=new();
    readonly Cell[] tracked=new Cell[Contract.Limit];
    Cell focus=new(-99,-99);
    bool init;
    public int VisualTiles=>view.Count;
    public int CollisionTiles=>solid.Count;
    readonly struct TileView
    {
        public readonly Transform root;
        public readonly bool detailed;
        public TileView(Transform t,bool full){root=t;detailed=full;}
    }
    public ResinField(Transform parent)
    {
        scene=parent;
        for(int i=0;i<6;i++){
            fir[i]=new Geo();spruce[i]=new Geo();
            Pine(fir[i],V.zero,17,true);Pine(spruce[i],V.zero,17,false);
        }
        for(int i=0;i<harvest.Length;i++)harvest[i]=Resource(i);
        Yard();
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
    public int Nearby(Contract.Crew p,byte[] hits)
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
                if(score<best){best=score;found=i;}
            }
        }
        return found;
    }
    public void PhysicsNear(Contract.Crew[] party)
    {
        bool change=!init||party==null;init=true;
        for(int i=0;i<tracked.Length;i++){
            Cell cell=party==null&&i==0?Cell.zero:party?[i]==null?new Cell(-100,-100):CellAt(party[i].p);
            if(tracked[i]!=cell){change=true;tracked[i]=cell;}
        }
        if(!change)return;
        needed.Clear();
        foreach(Cell c in tracked){
            if(c.x== -100)continue;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)needed.Add(c+new Cell(x,z));
        }
        expired.Clear();
        foreach(var pair in solid)if(!needed.Contains(pair.Key)){Clear(pair.Value);expired.Add(pair.Key);}
        foreach(Cell q in expired)solid.Remove(q);
        foreach(Cell q in needed)LoadSolid(q);
        Physics.SyncTransforms();
    }
    bool LoadSolid(Cell q)
    {
        if(solid.ContainsKey(q))return false;
        var t=solid[q]=Child(scene,"Грунт "+q);
        var g=solidScratch;g.Reset();
        Surface(q,g,true,null);
        Forest(q,g,true,false);
        g.Collider(t);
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
        for(int i=0;i<2&&queue.Count>0;i++){bool close=queue[queue.Count-1].detailed;LoadNext();if(close)break;}
        foreach(var pair in view){
            if(!points.TryGetValue(pair.Key,out var ids))continue;
            foreach(int slot in ids){
                var t=nodes[slot].art;bool active=hits==null||hits[slot]>0;
                if(t&&t.gameObject.activeSelf!=active)t.gameObject.SetActive(active);
            }
        }
    }
    void Unload(Cell key){
        if(points.TryGetValue(key,out var ids))foreach(int i in ids)nodes[i].art=null;
        Clear(view[key].root);
    }
    void LoadNext(){
        var task=queue[queue.Count-1];queue.RemoveAt(queue.Count-1);
        var q=task.c;
        if(view.ContainsKey(q))Unload(q);
        Transform t=Child(scene,"Квартал "+q);
        view[q]=new TileView(t,task.detailed);
        var g=visualScratch;var water=liquidScratch;g.Reset();water.Reset();
        rng=new System.Random(Seed(q));
        Surface(q,g,false,water);
        Forest(q,g,false,task.detailed);
        if(task.detailed)Undergrowth(q,g);
        g.Make(t,"Сосняк");
        if(!water.Empty){
            var r=water.Make(t,"Затон").GetComponent<MeshRenderer>();
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if(points.TryGetValue(q,out var ids))foreach(int id in ids){
            var d=nodes[id];
            d.art=harvest[d.kind].Make(t,Names[d.kind]);d.art.position=d.p;
        }
    }
    void Surface(Cell q,Geo g,bool physics,Geo water)
    {
        V origin=Base(q);
        for(int x=0;x<Tile;x+=District.Grid)for(int z=0;z<Tile;z+=District.Grid){
            V a=Ground(origin+new V(x,0,z)),b=Ground(a+V.right*District.Grid),c=Ground(b+V.forward*District.Grid),d=Ground(a+V.forward*District.Grid);
            V mid=(a+c)*.5f;
            if(physics){g.Tri(a,c,b,"555555");g.Tri(a,d,c,"555555");continue;}
            bool trail=Road(mid)<R(-.68f,.55f)||Clearing(mid);
            var tint=trail?earth:ground;
            int pool=Pool(mid,.15f);
            string baseShade=pool>=0?"52473b":Pick(tint);
            g.Tri(a,c,b,baseShade);g.Tri(a,d,c,R()<.37f?baseShade:Pick(tint));
            if(pool>=0){
                Basin l=Lakes[pool];
                if(Mathf.Min(Mathf.Min(a.y,b.y),Mathf.Min(c.y,d.y))<l.origin.y){
                    a.y=b.y=c.y=d.y=l.origin.y;
                    water.Quad(a,d,c,b,l.bog?"~395354":"~305067");
                }
            }
        }
    }
    bool Exclude(V p,Cell q)
    {
        if(Clearing(p)||Road(p)<.72f)return true;
        if(points.TryGetValue(q,out var ids))foreach(int id in ids)if((p-nodes[id].p).sqrMagnitude<6.2f)return true;
        return false;
    }
    void Forest(Cell q,Geo g,bool physics,bool detailed)
    {
        var origin=Base(q);
        rng=new System.Random(Seed(q)+38);
        // Keep placement draws independent of quality. Collisions use the exact same tree list.
        for(int row=0;row<9;row++)for(int col=0;col<9;col++){
            V p=Ground(origin+new V((col+R(.15f,.85f))*Tile/9,0,(row+R(.15f,.85f))*Tile/9));
            float scale=R(.59f,1.42f),type=R(),yaw=R(0,360);int j=rng.Next(fir.Length);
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
                g.Ball(p,new V(scale,scale*1.1f,scale*.94f),rock[j%rock.Length],7,4);
                g.Ball(p+up*scale*.72f,new V(scale*.73f,scale*.44f,scale*.72f),leaf[j],6,4);
            } else if(bog||type>.924f){
                V top=p+up*(scale*10)+Dir(yaw);
                g.Rod(p-up*.38f,top,.49f*scale,.082f,"36292d",6);
                for(int k=0;k<6;k++){
                    var a=V.Lerp(p,top,.34f+.09f*k);
                    var v=a+Dir(k*2.7f+yaw)*(1+scale)+up*.52f;
                    g.Rod(a,v,.124f,.043f,"433336",5);g.Rod(v,v+up*scale,.06f,0,"352833",4);
                }
            } else g.Stamp((detailed?fir:spruce)[j],p-up*.29f,scale,Quaternion.Euler(0,yaw,0));
        }
        if(points.TryGetValue(q,out var list))foreach(int k in list){
            var n=nodes[k];
            if(n.kind>=2)continue;
            if(physics)g.Box(n.p+up*2.7f,new V(.94f,6,.94f),"554444");
            else g.Stamp((detailed?fir:spruce)[k%6],n.p-up*.15f,1,Quaternion.identity);
        }
    }
    void Undergrowth(Cell q,Geo g){
        V origin=Base(q);
        for(int i=0;i<470;i++){
            var p=Ground(origin+new V(R(0,Tile),0,R(0,Tile)));
            if(Clearing(p))continue;
            int pool=Pool(p,.07f);
            float road=Road(p),s=R(.18f,.67f);
            if(pool>=0){
                float level=Lakes[pool].origin.y;
                if(p.y<level-.48f){
                    if(i%5==1)continue;
                    V a=new(p.x,level+.015f,p.z);
                    if(i%5==0)g.Rod(a,a+up*.012f,.28f,.29f,"55653b",7);
                    else g.Tri(a,a+V.right*R(.25f,1.68f),a+V.forward*.054f,"678691");
                    continue;
                }
                for(int n=0;n<4;n++){
                    var a=p+Dir(n)*.16f;var b=a+up*R(.6f,1.22f);
                    g.Tri(a-V.right*.056f,a+V.right*.048f,b,Pick(leaf));
                    g.Rod(b,b+up*.16f,.028f,.023f,"704434",4);
                }
            }else if(road<0){
                if(i%3==0)g.Ball(p,new V(s*.33f,s*.18f,s*.27f),Pick(rock),5,3);
                else g.Bar(p+up*.034f,p+Dir(R(0,6))*s,.026f,.042f,Pick(bark));
            }else{
                for(int n=0;n<6;n++){
                    float a=R(0,6.283f);
                    var v=Dir(a)*s*R(.4f,1);var side=Dir(a+1.57f)*s*.112f;
                    var mid=p+v*.49f+up*s*.56f;
                    g.Quad(p,mid-side,p+v+up*s*R(.35f,.86f),mid+side,Pick(leaf));
                }
            }
        }
    }
}
