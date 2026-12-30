using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class Shift
{
    readonly Transform[] fieldBeacons=new Transform[Contract.Limit],flareHeads=new Transform[Contract.Limit];
    readonly SignalCloud particles=new();
    readonly V[] fieldEdges=new V[72];
    V ringOrigin;
    Transform dialArc;
    static V Polar(float angle)=>new V(Mathf.Cos(angle),0,Mathf.Sin(angle));

    // One dynamic batch for the six projectiles, six beacons and the phase
    // boundary. Positions come from the authoritative flight and phase times.
    sealed class SignalCloud
    {
        const int Capacity=630;
        readonly V[] pos=new V[Capacity*4];
        readonly Vector2[] uv=new Vector2[Capacity*4];
        readonly Color32[] col=new Color32[Capacity*4];
        readonly int[] tri=new int[Capacity*6];
        Mesh mesh;
        Material mat;
        Transform owner;
        V eye,right,up;
        int n;

        public void Make(Transform scene){
            owner=new GameObject("Сигналы в лесу").transform;
            owner.SetParent(scene,false);
            var view=owner.gameObject.AddComponent<MeshRenderer>();
            view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;
            mat=new Material(Resources.Load<Shader>("Signals"));
            view.sharedMaterial=mat;
            mesh=new Mesh{name="Дым и свет приборов"};mesh.MarkDynamic();
            owner.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            for(int j=0;j<Capacity;j++){
                int k=j*4,t=j*6;
                uv[k]=new Vector2(-1,-1);uv[k+1]=new Vector2(-1,1);
                uv[k+2]=new Vector2(1,1);uv[k+3]=new Vector2(1,-1);
                tri[t]=k;tri[t+1]=k+1;tri[t+2]=k+2;
                tri[t+3]=k;tri[t+4]=k+2;tri[t+5]=k+3;
            }
            mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetColors(col);
            mesh.SetTriangles(tri,0);
            owner.gameObject.SetActive(false);
        }
        public void Release(){
            if(mat)Object.Destroy(mat);
            if(mesh)Object.Destroy(mesh);
        }
        public void Begin(Transform view){n=0;eye=view.position;up=view.up;right=view.right;}
        public void Dot(V point,float size,Color tint,float height=1){
            if(n>=Capacity||size<.0005f||(eye-point).sqrMagnitude<.21f)return;
            // The additive branch uses a zero alpha sentinel. Prevent a fading
            // smoke particle from rounding into a full-strength light in Color32.
            if(tint.a>0&&tint.a<1f/255)return;
            V x=right*size,y=up*(size*height);
            int k=n*4;n++;
            pos[k]=point-x-y;pos[k+1]=point-x+y;pos[k+2]=point+x+y;pos[k+3]=point+x-y;
            col[k]=col[k+1]=col[k+2]=col[k+3]=tint;
        }
        public void End(){
            Active(owner,n!=0);
            if(n==0)return;
            mesh.SetVertices(pos);mesh.SetColors(col);
            mesh.SetTriangles(tri,0,n*6,0,false);
            mesh.bounds=new Bounds(eye,V.one*270);
        }
    }

    void MakeFieldLights(Transform scene){
        particles.Make(scene);
        var radio=new Geo();
        radio.Rod(V.zero,V.up*.122f,.19f,.17f,"2d2934",9);
        radio.Rod(V.up*.119f,V.up*.166f,.18f,.18f,"ce7623",9);
        radio.Rod(V.up*.154f,V.up*.58f,.077f,.046f,"414354",9);
        radio.Rod(V.up*.464f,V.up*.553f,.064f,.059f,"ebb43d",9);
        radio.Rod(V.up*.562f,V.up*.69f,.071f,.058f,"!43f8de",9);
        radio.Rod(V.up*.679f,V.up*.714f,.082f,.063f,"171c26",9);
        for(int i=0;i<3;i++){
            V d=Polar(i*2.0944f);
            radio.Bar(d*.036f+V.up*.31f,d*.268f+V.up*.026f,.044f,.058f,"bd6529");
            radio.Rod(d*.256f+V.up*.053f,d*.256f-V.up*.08f,.041f,.029f,"252435",5);
        }
        var star=new Geo();
        star.Rod(V.up*-.079f,V.up*.047f,.045f,.035f,"a13626",8);
        star.Rod(V.up*-.079f,V.up*-.066f,.047f,.047f,"5c413a",8);
        star.Rod(V.up*.021f,V.up*.079f,.046f,.044f,"aa8b64",8);
        star.Rod(V.up*.074f,V.up*.115f,.039f,.033f,"!ffb841",8);
        for(int j=0;j<5;j++){
            V foot=V.up*.083f+Polar(1.257f*j)*.021f;
            star.Rod(foot,foot+V.up*(.063f+.032f*Mathf.Cos(9*j)),.021f,.003f,"!ff812f",5);
        }
        for(int i=0;i<Contract.Limit;i++){
            fieldBeacons[i]=i==0?radio.Make(scene,"Переносной маяк"):Instantiate(fieldBeacons[0],scene,false);
            flareHeads[i]=i==0?star.Make(scene,"Сигнальная ракета"):Instantiate(flareHeads[0],scene,false);
            Active(fieldBeacons[i],false);Active(flareHeads[i],false);
        }
    }

    void FireLightAt(Contract.FireStar star,int i,float t,ref int count){
        V p=star.At;
        float age=star.age-star.flight;
        float strength=Mathf.Min(1,star.Left*1.6f)*(.93f+.048f*Mathf.Sin(29*t)+.021f*Mathf.Cos(85*t));
        if(count<pools.Length&&me.Near(p,42)&&strength>.02f){
            pools[count++]=new Vector4(p.x,p.y+.246f,p.z,strength*(age<0?4.7f:9.2f));
        }
        var body=flareHeads[i];body.position=p;
        body.up=age<0?(star.At-star.Point(Mathf.Max(0,star.age-.012f))+V.up*.0001f).normalized:V.up;
        particles.Dot(p+.101f*V.up,.512f*strength,new Color(.29f,.055f,.015f,0),1.16f);
        particles.Dot(p+.128f*V.up,.178f*strength,new Color(.76f,.24f,.033f,0),1.52f);
        for(int j=1;j<=16;j++){
            float a=star.age-.0083f*j;
            if(a<0||a>star.flight)continue;
            float w=1-j/17f;
            particles.Dot(star.Point(a),.16f+.096f*w,new Color(.85f*w,.22f*w,.046f,0));
        }
        if(age<0)return;
        for(int j=0;j<21;j++){
            float f=Mathf.Repeat(1.43f*age+.347f*j,1);
            if(f>age*1.43f)continue;
            V spark=Polar(j*2.41f)*(.43f+.178f*Mathf.Sin(17*j))*f;
            spark.y=.11f+f*(2.65f+.95f*Mathf.Cos(7*j)-3*f);
            if(spark.y>0)particles.Dot(p+spark,.043f*(1-.46f*f)*strength,new Color(.93f,.42f,.08f,0),2.6f);
        }
        for(int j=0;j<18;j++){
            float f=Mathf.Repeat(age/2.32f+j/18f,1);
            if(f>age/2.32f)continue;
            V smoke=new V(.48f*f*f+.11f*Mathf.Sin(j*1.72f+f*3),.15f+2.56f*f,.22f*f);
            particles.Dot(p+smoke,.129f+f*.515f,new Color(.227f-.176f*f,.055f,.046f,.218f*(1-f)*(1-f)*strength),1.32f);
        }
    }

    void FieldLights(bool show,float t,ref int count){
        particles.Begin(eye.transform);
        for(int i=0;i<Contract.Limit;i++){
            var star=show?game.stars[i]:null;
            bool light=star!=null&&star.Left>0&&me.Near(star.At,116)&&(!me.Near(star.At,.55f)||star.Burning);
            Active(flareHeads[i],light);
            if(light)FireLightAt(star,i,t,ref count);

            var beacon=show?game.beacons[i]:null;
            bool on=beacon!=null&&me.Near(beacon.at,116);
            Active(fieldBeacons[i],on);
            if(!on)continue;
            V p=beacon.at;
            fieldBeacons[i].position=p;
            float pulse=Mathf.Repeat(beacon.seconds*.735f,1);
            float gain=.26f+.74f*pulse*pulse;
            particles.Dot(p+.629f*V.up,.52f*gain,new Color(.039f,.41f,.306f,0));
            particles.Dot(p+V.up*(.68f+.52f*(1-pulse)),.055f,new Color(0,.68f*pulse,.49f*pulse,0),3);
            if(count<pools.Length&&me.Near(p,17))pools[count++]=new Vector4(p.x,p.y+.6f,p.z,-(1.7f+gain*2.7f));
        }
    }

    void FieldBoundary(float t){
        if(!me.Near(game.Anomaly,54))return;
        if(game.Anomaly!=ringOrigin){
            ringOrigin=game.Anomaly;
            for(int i=0;i<fieldEdges.Length;i++)
                fieldEdges[i]=District.Ground(ringOrigin+Polar(i*Mathf.PI/36)*Contract.FieldRadius);
        }
        bool protectedNow=me.phase>0;
        Color colour=game.InWindow||protectedNow?new Color(.031f,.67f,.55f,0):new Color(.48f,.128f,.61f,0);
        float gain=protectedNow?.24f:.8f;
        for(int i=0;i<fieldEdges.Length;i++){
            var a=fieldEdges[i];var b=fieldEdges[(i+1)%fieldEdges.Length];
            float f=Mathf.Repeat(t*.6f+Mathf.Sin(3.21f*i),1);
            float jitter=.039f*Mathf.Sin(5*t+i*.51f);
            V start=a+V.up*(.13f+jitter);
            particles.Dot(start,.31f,colour*(gain*.42f));
            particles.Dot(V.Lerp(a,b,.5f)+V.up*(.13f+jitter),.28f,colour*(gain*.43f));
            if(i%2==0){
                particles.Dot(start+V.up*(f*1.35f),.036f+.037f*f,colour*(1-f)*gain,4);
                if(!protectedNow)particles.Dot(start+V.up*.57f,.44f,new Color(colour.r*.24f,colour.g*.22f,colour.b*.37f,.076f),2.52f);
            }
        }
        for(int k=0;k<11;k++){
            float a=k*2.41f+t*.71f;
            V sample=game.Anomaly+Polar(a)*(.75f+.16f*Mathf.Cos(9*k))+V.up*(.32f+Mathf.Repeat(t*.83f+k*.56f,1));
            particles.Dot(sample,.057f,colour,.86f);
        }
        particles.Dot(game.Anomaly+V.up*1.083f,.69f,colour*.53f);
        dialArc.localRotation=Q.Euler(0,-90*game.Pulse,0);
    }
}
