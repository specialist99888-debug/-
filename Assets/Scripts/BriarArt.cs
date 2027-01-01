using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Strike=Contract.Instinct;

// A diegetic telegraph stamped onto the actual soil, including steep roads.
// No colliders, particles, screen distortion or changes to the player's aim.
public sealed class BriarArt
{
    const int Sides=3,Steps=42;
    const string Mud="30222a",Pitch="191823",Bark="57302a",Vein="!dc461e",Light="!fc9639",Wood="9c4830";
    static V Y=>V.up;
    public readonly Transform root;
    readonly Geo g=new();
    readonly Mesh mesh;
    readonly V[,] feet=new V[Sides,Steps+1];
    readonly V[,] normal=new V[Sides,Steps+1];
    readonly bool[,] clear=new bool[Sides,Steps+1];
    int count,gateMask;
    Strike showing;
    V first,last;
    bool flat;
    public BriarArt(Transform parent){
        root=g.Moving(parent,"След Хозяина");
        mesh=root.GetComponent<MeshFilter>().sharedMesh;
        root.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public void Hide(){
        showing=Strike.None;
        if(root.gameObject.activeSelf)root.gameObject.SetActive(false);
    }
    static float Roll(int i)=>Mathf.Repeat(i*.618034f+i*i*.000063243f,.99999f);
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static V Soil(V v){
        v=District.Ground(v);
        if(District.Site(v,33)==1)v.y=Mathf.Max(v.y,District.Sites[1].y+.29f);
        return v;
    }
    void Mark(Strike mode,V origin,V target,Contract c,int mask){
        first=origin;last=target;showing=mode;flat=c==null;gateMask=mask;
        V front=target-origin;front.y=0;
        float range=front.magnitude;
        front=range>.01f?front/range:V.forward;
        V right=V.Cross(Y,front);
        bool slash=mode==Strike.Sweep;
        count=slash?36:Mathf.Clamp(Mathf.CeilToInt(range/.792f),11,Steps);
        float arc=Mathf.Acos(Contract.SweepDot)*Mathf.Rad2Deg;
        for(int i=0;i<=count;i++){
            float v=(float)i/count;
            V outwards=slash?Q.AngleAxis(Mathf.Lerp(-arc,arc,v),Y)*front:right;
            V span=slash?V.zero:front*Mathf.Lerp(.66f,range+.61f,v);
            for(int j=0;j<Sides;j++){
                float jitter=Roll(i*13+j*191)-.5f;
                float width=slash?Contract.SweepReach-j*(1.304f+.174f*j):Contract.RootWidth*(j-1);
                V p=origin+span+outwards*(width+jitter*(j==1?.41f:.118f));
                if(!flat)p=Soil(p);
                feet[j,i]=p;
                normal[j,i]=outwards;
                clear[j,i]=flat||c.StrikeReaches(p);
            }
        }
    }
    void Crack(V a,V b,V across,float power,float heat,float seed){
        // A broken edge in the leaf litter, glowing deep in the fissure.
        float size=.045f+power*.164f;
        V up=Y*(.022f+heat*.031f);
        V da=across*(size*(.6f+seed)),db=across*size*(.7f+seed*.647f);
        a+=up;b+=up;
        V bone=V.Lerp(a,b,.352f+seed*.315f)+Y*(.011f+power*.054f)+da*(seed-.5f);
        g.Tri(a-da,bone,b-db,Pitch);g.Tri(a+da,b+db,bone,seed<.52f?Bark:Mud);
        g.Tri(a-da,a+da,bone,Mud);g.Tri(b-db,bone,b+db,Mud);
        V lift=Y*.014f;
        V vein=da*(.16f+.166f*power);
        g.Quad(a+lift,bone-vein+lift,b+lift,bone+vein+lift,heat>.59f?Light:Vein);
        if(heat>.26f)ShiftArt.Lock(g,bone,bone+db*(1.25f+seed)+Y*.037f,(b-a)*.084f,Y*.085f,Wood,Pitch);
    }
    // A crooked woody hook with a splinter, a bark seam and an amber cut.
    // The branch narrows at its knuckles and draws itself back under the soil.
    void Hook(V p,V side,V run,float seed,float k,float w){
        float size=w*(.82f+seed*.4f);
        V low=p-Y*.067f;
        V ankle=low+(Y*(size*.42f)+side*.144f)*k;
        V elbow=ankle+(Y*(size*.52f)+run*(.17f+seed*.18f)-side*.14f)*k;
        V hook=elbow+(Y*(size*.34f)-side*(.29f+seed*.19f)+run*.11f)*k;
        V spur=ankle+(side*.426f-run*.221f+Y*.548f)*k;
        float r=.032f+.126f*k;
        g.Rod(low,ankle,r*1.77f,r*1.08f,Mud,6);
        g.Rod(ankle,elbow,r*1.13f,r*.689f,Bark,6);
        g.Rod(elbow,hook,r*.723f,0,Pitch,6);
        g.Rod(ankle,spur,r*.584f,0,Wood,5);
        V edge=run*(r*.917f);
        ShiftArt.Lock(g,ankle-edge,hook,side*(r*.476f),-edge*.936f,Vein,Wood);
        ShiftArt.Lock(g,low+edge,elbow+edge*.559f,side*(r*.51f),side*r,Light,Vein);
        ShiftArt.Lock(g,ankle,spur+Y*.098f,side*(r*.238f),run*(r*.601f),Bark,Pitch);
    }
    void Scatter(V p,V across,V along,float seed,float time){
        float t=Mathf.Clamp01((time-.019f*seed)*1.84f);
        if(t<=0||t>=1)return;
        float curve=4*t*(1-t);
        V a=p+Y*curve*(.312f+.91f*seed)+t*(across*(seed-.5f)*2+along*.618f);
        ShiftArt.Lock(g,a,a+Y*.139f+along*(.122f+seed*.094f),across*.065f,-Y*.11f,Bark,Mud);
        V c=a+Y*curve*.41f-along*.158f;
        g.Tri(c,c+across*.047f,c+Y*(.088f*curve),Light);
    }
    public void Show(Strike move,V origin,V target,float prepare,float recover,Contract c=null){
        if(move==Strike.None){Hide();return;}
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
        int mask=0;
        if(c!=null)for(int i=0;i<4;i++)if(c.gates[i]>0&&!c.open[i])mask|=1<<i;
        if(showing!=move||first!=origin||last!=target||flat!=(c==null)||mask!=gateMask)Mark(move,origin,target,c,mask);
        bool slash=move==Strike.Sweep;
        float age=Contract.WindupOf(move)-prepare;
        float hit=prepare>0?0:Contract.RecoveryOf(move)-recover;
        float fade=prepare>0?1:Ease(.01f,.43f,recover);
        float heat=Ease(.22f,Contract.WindupOf(move),age)*fade;
        for(int j=0;j<Sides;j++)for(int i=1;i<=count;i++){
            if(!clear[j,i]||!clear[j,i-1])continue;
            float seed=Roll(1327+j*213+i*13);
            float at=(float)i/count;
            float delay=slash?.23f*(1-at)+j*.134f:.55f*at+(j==1?0:.1f);
            float gather=Ease(delay,delay+.223f,age)*fade;
            if(gather<.016f)continue;
            V a=feet[j,i-1],b=feet[j,i],side=normal[j,i];
            V dir=b-a;
            if(Mathf.Abs(dir.y)>.93f)continue;
            V along=dir.normalized;
            float wave=.65f+.35f*Mathf.Cos(15*age-at*9+j*2);
            float intensity=gather*(.389f+.61f*heat)*(.58f+wave*.42f);
            Crack(a,b,side,intensity,heat*wave,seed);
            if(!slash&&((i+j)%3==0||j==1)){
                float force=(.083f+.21f*intensity+Ease(-.054f,.123f,hit)*(j==1?.654f:.85f))*gather;
                Hook(a,side*(j==2||j==1&&i%2==1?-1:1),along,seed,force,j==1?.687f:1.027f);
            }else if(slash&&hit>0&&hit<.354f){
                // Three curling claw marks. A low sheet of soil travels along the sweep.
                float pass=(1-at)*.17f;
                float crest=Ease(pass-.035f,pass+.042f,hit)*(1-Ease(pass+.036f,pass+.175f,hit));
                if(crest>.008f){
                    V peak=side*.49f*crest+Y*(.174f+seed*.307f)*crest;
                    g.Quad(a,b,b+peak,a+peak*.91f,Mud);
                    g.Tri(a+peak*.91f,b+peak,b+peak*1.35f,seed>.75f?Light:Vein);
                }
            }
            if(hit>0)Scatter(a,side,along,seed,hit-(slash?.176f*(1-at):.056f*at));
        }
        g.Refill(mesh);
    }
}

public sealed partial class Shift
{
    BriarArt briar;
    void ShowBriar(bool title){
        if(title||!game.hunting||!game.ForestEnabled||game.woods.move==Contract.Instinct.None||!me.Near(game.bear,77)){
            briar?.Hide();return;
        }
        briar??=new BriarArt(transform);
        var w=game.woods;
        briar.Show(w.move,w.north,w.target,w.tell,w.after,game);
    }
}
