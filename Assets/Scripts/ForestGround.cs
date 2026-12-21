using UnityEngine;
using V=UnityEngine.Vector3;
using Cell=UnityEngine.Vector2Int;
using static District;

public sealed partial class ResinField
{
    // Districts bleed into one another along irregular treelines, independent of tile LOD.
    enum Stand { Hemlock, Birch, Scorched, Ridge, Thicket, Fen, Quarantine }
    static readonly Color32[] forestFloor={
        new(79,83,56,48),new(121,89,52,48),new(79,70,69,48),new(79,91,76,48),
        new(100,82,57,48),new(62,74,60,48),new(67,69,59,48)
    };
    static Stand Grove(V p,int basin)
    {
        if(basin>=0)return Stand.Fen;
        float z=p.z+24*Mathf.Sin(p.x*.024f)+14*Mathf.Sin(p.z*.035f+p.x*.018f);
        float x=p.x+31*Mathf.Sin(p.z*.017f)+19*Mathf.Sin(p.x*.018f-p.z*.021f);
        if(z< -143&&x< -152)return Stand.Quarantine;
        if(x< -318&&z>182)return Stand.Scorched;
        if(z>495||p.y>39)return Stand.Ridge;
        if(x>115&&z>14)return Stand.Birch;
        if(z< -76&&x>0||x< -585)return Stand.Thicket;
        return Stand.Hemlock;
    }
    const int Subdivisions=2;
    const int Pitch=Tile/District.Grid*Subdivisions+1;
    const float Spacing=District.Grid/(float)Subdivisions;
    readonly V[] landPoints=new V[Pitch*Pitch],landNormals=new V[Pitch*Pitch];
    readonly Color32[] landTint=new Color32[Pitch*Pitch];
    readonly Vector2[] lane=new Vector2[Pitch*Pitch];
    readonly Vector4[] landData=new Vector4[Pitch*Pitch];
    readonly int[] landFaces=new int[(Pitch-1)*(Pitch-1)*6];
    MaterialPropertyBlock pine;
    static Texture2D grain;

    // UV.xy is a signed distance field. The fragment program blends loam, moss, wheel
    // tracks and flooded ruts continuously, even over edges shared by separate meshes.
    void Land(Cell cell,Transform tile,Material common)
    {
        V origin=Base(cell);
        int face=0;
        for(int y=0;y<Pitch;y++)for(int x=0;x<Pitch;x++){
            int i=y*Pitch+x;
            V p=landPoints[i]=Ground(origin+new V(Spacing*x,0,Spacing*y));
            int pool=Pool(p,.12f);
            float wet=pool<0?0:Mathf.Clamp01(1-(p.y-Lakes[pool].origin.y)*.65f);
            float d=Road(p,out float width,out lane[i]);
            float clearing=Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z+1));
            float yard=Mathf.InverseLerp(15,10,clearing);
            int site=Site(p,40);
            if(site>=0){
                V off=p-Sites[site];
                float reach=Mathf.Max(Mathf.Abs(off.x)*.91f,Mathf.Abs(off.z));
                yard=Mathf.InverseLerp(34,21,reach);
            }
            int camp=CampAt(p,8);
            if(camp>=0)yard=Mathf.InverseLerp(7,3,Contract.Flat(p-Camps[camp]));
            int stop=Trails.Near(p,8);
            if(stop>=0)yard=Mathf.InverseLerp(7,3,Contract.Flat(p-Trails.Points[stop]));
            landData[i]=new Vector4(Mathf.Min(d,4),width,yard,wet);
            landTint[i]=forestFloor[(int)Grove(p,pool)];
            // Both sides of a streaming seam use the same height derivatives.
            landNormals[i]=new V(Height(p.x-1,p.z)-Height(p.x+1,p.z),2,Height(p.x,p.z-1)-Height(p.x,p.z+1)).normalized;
            if(x==Pitch-1||y==Pitch-1)continue;
            landFaces[face++]=i;landFaces[face++]=i+Pitch+1;landFaces[face++]=i+1;
            landFaces[face++]=i;landFaces[face++]=i+Pitch;landFaces[face++]=i+Pitch+1;
        }
        var ground=Child(tile,"Лесная почва");
        var mesh=new Mesh{name="Почва, хвоя, колея"};
        mesh.vertices=landPoints;mesh.normals=landNormals;mesh.colors32=landTint;
        mesh.SetUVs(0,landData);mesh.SetUVs(1,lane);mesh.triangles=landFaces;mesh.UploadMeshData(true);
        ground.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=ground.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=common;
        r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void SurfaceFinish(Transform stand)
    {
        if(!grain){
            grain=MakeGrain();
            Shader.SetGlobalTexture("_PineGrain",grain);
        }
        pine??=new MaterialPropertyBlock();
        pine.SetFloat("_Woodland",1);
        stand.GetComponent<MeshRenderer>().SetPropertyBlock(pine);
    }
    // One mipmapped, tileable texture for the district, made once. Independent linear
    // masks carry washes of pigment, bark furrows, fine broken stone and needle litter.
    static Texture2D MakeGrain()
    {
        const int size=256;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
            filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat,anisoLevel=4,
            name="Смоляные борозды",hideFlags=HideFlags.HideAndDontSave};
        var dots=new Color32[size*size];
        var random=new System.Random(1787);
        var noise=new float[size*size];
        for(int i=0;i<noise.Length;i++)noise[i]=(float)random.NextDouble();
        float Layer(float u,float v,int fx,int fy){
            float a=u*fx,b=v*fy;
            int ix=Mathf.FloorToInt(a),iy=Mathf.FloorToInt(b);
            a-=ix;b-=iy;a=a*a*(3-2*a);b=b*b*(3-2*b);
            int x0=ix&(fx-1),x1=(ix+1)&(fx-1);
            int y0=(iy&(fy-1))*size,y1=((iy+1)&(fy-1))*size;
            return Mathf.Lerp(Mathf.Lerp(noise[x0+y0],noise[x1+y0],a),Mathf.Lerp(noise[x0+y1],noise[x1+y1],a),b);
        }
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float u=x/(float)size,v=y/(float)size;
            float broad=Layer(u,v,4,4)*.50f+Layer(u,v,8,8)*.25f+Layer(u,v,16,16)*.16f+Layer(u,v,32,32)*.09f;
            float chip=Layer(u,v,64,64)*.68f+Layer(u,v,128,128)*.19f+noise[x+y*size]*.13f;
            float bend=u+Layer(u,v,8,8)*.025f+chip*.006f;
            float groove=Layer(bend,v,32,8)*.64f+Layer(bend,v,128,32)*.36f;
            dots[x+y*size]=new Color32((byte)(255*broad),(byte)(255*groove),(byte)(255*chip),128);
        }
        for(int k=0;k<1100;k++){
            int x=random.Next(size),y=random.Next(size);
            float a=(float)random.NextDouble()*6.28f;
            int len=random.Next(2,9);
            byte pen=(byte)(k%3==0?218:44);
            for(int j=0;j<len;j++){
                int u=(x+Mathf.RoundToInt(Mathf.Cos(a)*j))&255;
                int v=(y+Mathf.RoundToInt(Mathf.Sin(a)*j))&255;
                dots[u+v*size].a=pen;
            }
        }
        tex.SetPixels32(dots);tex.Apply(true,true);return tex;
    }
}
