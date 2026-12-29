using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;

// X east, Z north. Height and routes must agree on every machine and in all streaming cells.
public static class District
{
    public const int Limit=1200, Tile=48, Grid=3;
    public static readonly string[] Names={"Старая лесопилка","Затопленный посёлок","Шахта «Глубина»","Радиовышка","Карантинная лаборатория","Заброшенная дамба"};
    public static readonly V[] Sites={new(-184,6,208),new(264,-4,116),new(-535,36,512),new(132,48,796),new(-428,12,-332),new(656,11,-284)};
    // Remnants of the survey crew, deliberately omitted from the public map.
    public static readonly V[] Camps={
        new(-89,0,95),new(153,0,38),new(-222,0,-177),new(67,0,96),
        new(208,0,-190),new(-409,0,340),new(74,0,252),new(452,0,156),
        new(-59,0,553),new(506,0,-343),new(-408,0,-397),new(-247,0,616),
        new(-630,0,-138),new(347,0,-792),new(697,0,631),new(-743,0,676)
    };
    static readonly SiteGrid outposts=new SiteGrid(Camps);
    public static int CampAt(V p,float distance)=>outposts.Near(p,distance);
    // XZ only. The order of source IDs is retained, including overlapping sites.
    internal sealed class SiteGrid
    {
        const int Side=64,Border=36;
        readonly V[] centres;
        readonly List<int>[] buckets=new List<int>[Side*Side];
        static int Slot(float c)=>Mathf.FloorToInt(c/Tile)+Side/2;
        public SiteGrid(V[] source){
            centres=source;
            for(int i=0;i<source.Length;i++){
                var p=source[i];
                for(int x=Slot(p.x-Border);x<=Slot(p.x+Border);x++)
                    for(int z=Slot(p.z-Border);z<=Slot(p.z+Border);z++)
                        if((uint)x<Side&&(uint)z<Side)(buckets[x*Side+z]??=new List<int>(3)).Add(i);
            }
        }
        public int Near(V p,float radius){
            int x=Slot(p.x),z=Slot(p.z);
            bool local=radius>=0&&radius<=Border&&(uint)x<Side&&(uint)z<Side;
            var ids=local?buckets[x*Side+z]:null;
            int n=local?ids?.Count??0:centres.Length;
            for(int j=0;j<n;j++){
                int i=local?ids[j]:j;
                float dx=p.x-centres[i].x,dz=p.z-centres[i].z;
                if(dx*dx+dz*dz<radius*radius)return i;
            }
            return -1;
        }
    }
    // Water is laid at the local shoreline plane. Forest floor dips beneath it.
    public readonly struct Basin {
        public readonly V origin;
        public readonly float rx,rz;
        public readonly bool bog;
        public Basin(float x,float z,float y,float a,float b,bool swamp=false){origin=new V(x,y,z);rx=a;rz=b;bog=swamp;}
        public float Radius(float x,float z){
            float a=(x-origin.x)/rx,b=(z-origin.z)/rz;
            float m=a*a+b*b;
            if(m>2.7f)return 3;
            return Mathf.Sqrt(m)+.07f*Mathf.Sin(x*.063f+z*.048f)+.05f*Mathf.Sin(z*.109f-x*.033f);
        }
    }
    public static readonly Basin[] Lakes={
        new(283,143,-3.88f,121,99),new(-286,436,9,119,76),new(665,-141,11.98f,141,150),
        new(-704,-503,20,155,122),new(504,694,11,166,107),new(-391,931,26,125,98),
        new(882,-721,21,139,92),new(68,-505,8,105,126),new(-963,68,24,71,141),
        new(-135,-122,0,85,74,true),new(382,-104,3,111,85,true),new(-732,261,21,127,95,true),
        new(99,511,14,129,83,true),new(843,361,12,100,146,true),new(-215,-827,18,142,101,true)
    };
    // Basin.Radius short-circuits to 3 outside squared radius 2.7.
    // Index that whole extent, including every toleranced shoreline and the
    // larger smooth transition used for BaseHeight. Keep the first match.
    const int MapSide=64;
    static readonly List<int>[] lakeCells=IndexLakes();
    static int BasinCell(float x)=>Mathf.FloorToInt(x/Tile)+MapSide/2;
    static List<int>[] IndexLakes(){
        var cells=new List<int>[MapSide*MapSide];
        for(int i=0;i<Lakes.Length;i++){
            var lake=Lakes[i];
            float dx=lake.rx*1.65f,dz=lake.rz*1.65f;
            for(int x=BasinCell(lake.origin.x-dx);x<=BasinCell(lake.origin.x+dx);x++)
                for(int z=BasinCell(lake.origin.z-dz);z<=BasinCell(lake.origin.z+dz);z++)
                    if((uint)x<MapSide&&(uint)z<MapSide)
                        (cells[x*MapSide+z]??=new List<int>(2)).Add(i);
        }
        return cells;
    }
    static List<int> NearLakes(float x,float z){
        int u=BasinCell(x),v=BasinCell(z);
        return (uint)u<MapSide&&(uint)v<MapSide?lakeCells[u*MapSide+v]:null;
    }
    public static int Site(V p,float distance=46){
        for(int i=0;i<Sites.Length;i++)if(Mathf.Max(Mathf.Abs(p.x-Sites[i].x),Mathf.Abs(p.z-Sites[i].z))<distance)return i;
        return -1;
    }
    public static bool Clearing(V p){
        if(Mathf.Abs(p.x)<14.6f&&Mathf.Abs(p.z)<14.6f)return true;
        if(Mathf.Abs(p.x)<25&&p.z>=-37&&p.z<-12)return true;
        return Site(p,35)>=0||CampAt(p,6.6f)>=0||Trails.Near(p,7)>=0;
    }
    // The woodland "no tree" footprint leaves room for visitors and doors.
    // The actual worn yard is much smaller. Wet grass, sound and the soil
    // material all consult this same edge, including the cut through the mine.
    public static float YardWear(int i,V p){
        V d=p-Sites[i];
        float x=Mathf.Abs(d.x),z=Mathf.Abs(d.z);
        float edge=i switch{
            0=>Mathf.Max(x-18.7f,z-16),
            1=>Mathf.Min(Mathf.Max(Mathf.Abs(d.x+.4f)-2.7f,z-34),Mathf.Max(x-19,Mathf.Abs(d.z-4)-14.9f)),
            2=>Mathf.Min(Mathf.Max(Mathf.Abs(d.x-4)-26,Mathf.Abs(d.z-10)-21),Mathf.Max(x-5.8f,z-29)),
            3=>Mathf.Max(Mathf.Abs(d.x+1)-15.4f,Mathf.Abs(d.z-3.1f)-13.2f),
            4=>Mathf.Max(x-16,Mathf.Abs(d.z+1.6f)-21.83f),
            _=>Mathf.Min(Mathf.Max(x-18.4f,z-15.69f),Mathf.Max(x-32.21f,Mathf.Abs(d.z-10.69f)-7.37f))
        };
        float v=edge+Mathf.Sin(d.z*.47f+d.x*.59f)*1.23f+Mathf.Sin(d.z*.819f-d.x*.122f)*.8f;
        return Mathf.SmoothStep(1,0,Mathf.InverseLerp(-1.984f,6.21f,v));
    }
    public static bool ClearOfPlants(V p,bool taller){
        if(!Clearing(p))return false;
        int i=Site(p,35);
        if(i<0)return true;
        V a=p-Sites[i];
        if(i==1){
            float x=Mathf.Abs(a.x),z=a.z;
            if(x<3&&z<24||x<22.26f&&Mathf.Abs(z+3)<2.78f||
                Mathf.Abs(x-14)<2.75f&&z> -6&&z<16||x<7&&z<14&&z> -16||
                Mathf.Abs(x-14)<5.35f&&Mathf.Abs(z-(a.x>0?12:5.48f))<5.2f)return true;
        }
        return YardWear(i,p)>(taller?.17f:.55f);
    }
    public static int Pool(V p,float tolerance=0){
        if(Mathf.Abs(p.x-656)<46&&p.z< -270)return -1;
        if(tolerance>2){
            for(int i=0;i<Lakes.Length;i++)if(Lakes[i].Radius(p.x,p.z)<1+tolerance)return i;
            return -1;
        }
        var near=NearLakes(p.x,p.z);
        if(near==null)return -1;
        for(int j=0;j<near.Count;j++){
            int i=near[j];
            if(Lakes[i].Radius(p.x,p.z)<1+tolerance)return i;
        }
        return -1;
    }
    public static bool Wet(V p){
        int i=Pool(p,.11f);
        return i>=0&&Height(p.x,p.z)<Lakes[i].origin.y-.01f&&p.y<Lakes[i].origin.y+.08f;
    }
    public static bool Marsh(V p){int i=Pool(p);return i>=0&&Lakes[i].bog;}
    public static float Depth(V p){int i=Pool(p,.12f);return i<0?0:Mathf.Max(0,Lakes[i].origin.y-p.y);}
    // Pre-index winding trails. Neighbouring cells see the same segments across their borders.
    public readonly struct Span {
        public readonly Vector2 a,b;
        public readonly float width;
        readonly Vector2 direction;
        readonly float inverseLengthSquared;
        public Span(Vector2 a,Vector2 b,float width){
            this.a=a;this.b=b;this.width=width;
            direction=b-a;
            inverseLengthSquared=1/Mathf.Max(direction.sqrMagnitude,.01f);
        }
        public Vector2 Offset(Vector2 p){
            var v=p-a;
            return v-direction*Mathf.Clamp01(Vector2.Dot(v,direction)*inverseLengthSquared);
        }
        public float Distance(Vector2 p)=>Offset(p).magnitude-width;
    }
    public static readonly List<Span> Roads=new();
    // The paint shader only needs four metres beyond the verge. Short buckets
    // avoid projecting every single terrain vertex onto a whole tile of roads.
    const int RoadCell=12;
    static readonly Dictionary<Vector2Int,List<Span>> sections=new();
    public static Vector2Int Cell(V p)=>new(Mathf.FloorToInt(p.x/Tile),Mathf.FloorToInt(p.z/Tile));
    static readonly V[] trailCenters;
    static District()
    {
        for(int i=0;i<Camps.Length;i++)Camps[i].y=BaseHeight(Camps[i].x,Camps[i].z);
        trailCenters=(V[])Trails.Points.Clone();
        for(int i=0;i<trailCenters.Length;i++)
            trailCenters[i].y=BaseHeight(trailCenters[i].x,trailCenters[i].z);
        Path(3,0,0, 0,36,-42,75, -98,84,-136,149,-184,168,-184,208);
        Path(2.6f,0,0,42,0,98,36,157,24,217,46,264,75,264,116);
        Path(2.2f,0,0,-49,0,-105,38,-180,17,-237,-73,-231,-188,-308,-257,-402,-385,-428,-370,-428,-332);
        Path(2.5f,-184,208,-245,228,-321,287,-418,329,-459,399,-540,447,-535,512);
        Path(2.1f,0,36,53,96,55,194,-12,314,-20,415,-73,553,32,658,132,747,132,796);
        Path(2.7f,0,0,0,-75,88,-110,199,-201,296,-245,412,-222,505,-329,620,-349,656,-325,656,-284);
        Path(1.7f,157,24,196,-54,199,-201,139,-308,9,-279,-120,-310,-231,-188);
        Path(1.6f,-418,329,-519,225,-453,72,-237,-73,-320,-135,-503,-202,-631,-124);
        Path(1.85f,-184,208,-117,239,55,194,88,254,182,289,313,282,411,159,426,132,418,45,264,75);
        Path(1.7f,132,747,303,641,267,443,369,372,313,282);
        Path(1.6f,-535,512,-428,635,-237,607,-73,553,32,658,-28,818);
        Path(1.9f,443,145,568,58,652,61,853,-50,857,-248,656,-325);
        Path(1.45f,412,-222,428,-420,311,-565,333,-792,180,-821,-26,-670,-264,-620,-402,-385);
        Path(1.4f,-459,399,-631,483,-757,676,-937,594,-913,340,-786,152,-631,-124,-804,-213);
        Path(1.35f,-117,239,-156,343,-20,415,88,254,53,96);
        Path(1.4f,-428,635,-674,825,-529,961);
        Path(1.5f,313,282,582,359,656,493,707,622,849,614,971,879);
        Path(1.5f,88,-110,99,-38,42,0,0,36, -49,0,-79,-54);
        Path(1.4f,-180,17,-167,96,-98,84,-105,38);
    }
    static void Path(float w,params int[] pts)
    {
        for(int j=0;j+3<pts.Length;j+=2){
            Vector2 a=new(pts[j],pts[j+1]),b=new(pts[j+2],pts[j+3]);
            float d=(b-a).magnitude;
            var side=Vector2.Perpendicular((b-a).normalized);int count=Mathf.CeilToInt(d/8);
            Vector2 start=a;
            for(int k=1;k<=count;k++){
                float f=(float)k/count;
                var end=Vector2.Lerp(a,b,f)+side*(Mathf.Sin(f*6.283185f)*Mathf.Min(d*.042f,6));
                Span seg=new(start,end,w); Roads.Add(seg);
                float border=w+5;
                Vector2Int lo=Vector2Int.FloorToInt((Vector2.Min(start,end)-Vector2.one*border)/RoadCell);
                Vector2Int hi=Vector2Int.FloorToInt((Vector2.Max(start,end)+Vector2.one*border)/RoadCell);
                for(int u=lo.x;u<=hi.x;u++)for(int v=lo.y;v<=hi.y;v++){
                    Vector2Int q=new(u,v);
                    if(!sections.TryGetValue(q,out var list))sections[q]=list=new List<Span>();
                    list.Add(seg);
                }
                start=end;
            }
        }
    }
    public static float Road(V p)=>Road(p,out _,out _);
    // Keep an offset vector too. Interpolating a signed distance by itself
    // makes the pair of ruts merge as they cross the centre of a triangle.
    public static float Road(V p,out float width,out Vector2 offset)
    {
        float min=100;width=0;offset=Vector2.zero;
        var bucket=new Vector2Int(Mathf.FloorToInt(p.x/RoadCell),Mathf.FloorToInt(p.z/RoadCell));
        if(sections.TryGetValue(bucket,out var list)){
            Vector2 point=new(p.x,p.z);
            for(int i=0;i<list.Count;i++){
                var span=list[i];
                Vector2 v=span.Offset(point);
                float d=v.magnitude-span.width;
                if(d<min){min=d;width=span.width;offset=v;}
            }
        }
        return min;
    }
    const int Mid=480;
    static readonly float[,] cache=new float[Mid*2+1,Mid*2+1];
    static readonly bool[,] known=new bool[Mid*2+1,Mid*2+1];
    public static float Level(int x,int z)
    {
        int i=x+Mid,j=z+Mid;
        if((uint)i>Mid*2||(uint)j>Mid*2)return 0;
        if(known[i,j])return cache[i,j];
        known[i,j]=true;
        return cache[i,j]=Sample(x*Grid,z*Grid);
    }
    public static float Height(float x,float z)
    {
        float a=x/Grid,b=z/Grid;
        int i=Mathf.FloorToInt(a),j=Mathf.FloorToInt(b);
        a-=i;b-=j;
        float lo=Level(i,j),hi=Level(i+1,j+1);
        return a>b ? (1-a)*lo+(a-b)*Level(i+1,j)+b*hi
                   : (1-b)*lo+(b-a)*Level(i,j+1)+a*hi;
    }
    public static V Ground(V p)=>new V(p.x,Height(p.x,p.z),p.z);
    static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    static float Sample(float x,float z)
    {
        // Only terrain vertices underneath the sealed eastern gallery
        // are cut down. The steel deck above is a second, walkable surface.
        V mine=Sites[2];float dx=x-mine.x,dz=z-mine.z;
        if(dx>=10&&dx<=22&&dz>=-2&&dz<=19)return mine.y-Contract.SeamDepth;
        float h=BaseHeight(x,z);
        var p=new V(x,0,z);
        int i=CampAt(p,19);
        if(i>=0)h=Mathf.Lerp(Camps[i].y,h,Smooth(7,19,Contract.Flat(p-Camps[i])));
        int stop=Trails.Near(p,19);
        if(stop<0)return h;
        V center=trailCenters[stop];
        return Mathf.Lerp(center.y,h,Smooth(7,19,Contract.Flat(p-center)));
    }
    static float BaseHeight(float x,float z)
    {
        float radius=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
        if(radius<=38)return 0;
        float h=6+Smooth(85,780,radius)*16+9*Mathf.Sin(x*.015f+z*.009f)+5*Mathf.Sin(x*.035f-z*.013f)+
            9*Mathf.Cos(z*.024f+x*.007f)+1.6f*Mathf.Sin(z*.077f)*Mathf.Sin(x*.081f)+.51f*Mathf.Sin(x*.19f-z*.174f);
        h=h*Smooth(38,140,radius)+Smooth(1104,1216,radius)*75;
        var near=NearLakes(x,z);
        if(near!=null)for(int j=0;j<near.Count;j++){
            var l=Lakes[near[j]];
            float r=l.Radius(x,z);
            if(r>1.6f)continue;
            float floor=l.origin.y-(l.bog?.35f:1.04f)*Smooth(1,.72f,r);
            float bank=Mathf.Lerp(floor,Mathf.Max(h,l.origin.y+2.45f),Smooth(.96f,1.56f,r));
            h=Mathf.Lerp(bank,h,Smooth(1.25f,1.6f,r));
        }
        foreach(var p in Sites){
            float d=Mathf.Max(Mathf.Abs(p.x-x),Mathf.Abs(p.z-z));
            if(d>=144)continue;
            if(d<39)return p.y;
            h=Mathf.Lerp(p.y,h,Smooth(39,144,d));
        }
        return h;
    }

}
