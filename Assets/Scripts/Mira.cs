using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// Mira, 28. Positions within each part are authored in centimetres. The
// standing fitting pose and the counter pose share outlines, not screen UVs.
internal sealed partial class Mira
{
    const string Skin="ffad7e",Jacket="f36a1c",Rust="ab3612",Work="ffb424",Hair="712b26",
        Shade="41202a",Leather="79371e",Ink="21141f",Brass="edb469",Ivory="ffe0af";
    const float Waist=101, Lean=23.1f;
    static readonly V Crown=new(0,55.76f,3.8f);
    // Shoulder to belt measurements in the upright tailoring pose.
    const float Span=1.107f;
    readonly Transform root,head,spine;
    readonly bool fitting;
    Transform tail,curl,smile;
    readonly Transform[] shut=new Transform[2],eyes=new Transform[2],iris=new Transform[2],brows=new Transform[2];
    float attentive,nod,yaw,pitch,greeting;
    bool met;
    Transform writingHand;
    public Mira(Transform hull,bool fitting=false){
        this.fitting=fitting;
        root=ShiftArt.Joint(hull,"Мира    Пилот рейса 17",new V(0,3.204f,-26.815f-Contract.Cabin));
        if(!fitting){
            spine=ShiftArt.Joint(root,"Позвоночник",new V(0,1.02f,.075f));
            head=ShiftArt.Joint(spine,"Голова",new V(.0341f,1.4612f,.2982f)-spine.localPosition);
            tail=ShiftArt.Joint(head,"Хвост",new V(-.06f,.185f,-.112f));
            FlightModel();
            Sleeve(-1);Sleeve(1);
            Pose(0,0,V.zero,false);
            return;
        }
        spine=ShiftArt.Joint(root,"Позвоночник",PilotForm.World(V.up*Waist));
        head=ShiftArt.Joint(spine,"Голова",PilotForm.World(Crown));
        spine.localScale=new V(.926f,Span,.946f);
        head.localScale=fitting?new V(1.043f,.878f,1.055f):new V(1.192f,.975f,1.164f);
        FlightSuit();Uniform();
        Sleeve(-1);Sleeve(1);
        Face();Coiffure();
        Pose(0,0,V.zero,false);
    }
    static float Sq(float x)=>x*x;
    static float Bell(float t,float centre,float width)=>Mathf.Exp(-Sq((t-centre)/width));
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static Color32 Paint(string a,string b,float t)=>Color32.Lerp(Geo.C(a),Geo.C(b),Mathf.Clamp01(t));
    public void Pose(float t,float dt,V eye,bool sale){
        V aim=eye-head.position;
        bool nearby=!fitting&&aim.sqrMagnitude<23&&aim.z>.15f;
        attentive=Mathf.MoveTowards(attentive,nearby?1:0,dt*3);
        nod=Mathf.MoveTowards(nod,sale?1:0,dt*2);
        if(nearby&&!met)greeting=1.38f;
        met=nearby;greeting=Mathf.Max(0,greeting-dt);
        float hello=Mathf.Sin(Mathf.PI*Ease(1.38f,.34f,greeting));
        float angle=Mathf.Atan2(aim.x,Mathf.Max(.22f,aim.z))*Mathf.Rad2Deg*attentive;
        float look=Mathf.Atan2(aim.y,Mathf.Max(.22f,new Vector2(aim.x,aim.z).magnitude))*Mathf.Rad2Deg*attentive;
        yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Clamp(angle*.45f,-19,19),dt*85);
        pitch=Mathf.MoveTowards(pitch,Mathf.Clamp(look*.69f,-9,10),dt*80);
        float breath=Mathf.Sin(t*2.15f),beat=Mathf.Sin(nod*Mathf.PI);
        float blink=Mathf.Clamp01((Mathf.Abs(Mathf.Repeat(t+.1f,3.54f)-1.81f)-.025f)*11.5f);
        if(!fitting){
            spine.localRotation=Q.Euler(.42f*breath+1.36f*beat-.95f*hello,0,.2f*breath);
            head.localRotation=Q.Inverse(spine.localRotation)*Q.Euler(-pitch*.7f+2.7f*beat+.46f*breath-2.14f*hello+(1-attentive)*7,
                yaw*.88f,1.15f*breath+1.75f*beat+.97f*hello);
            tail.localRotation=Q.Euler(1.7f*breath,3*Mathf.Cos(t*1.72f),1.6f*breath);
            if(writingHand)writingHand.localRotation=Q.Euler(0,2.1f*beat+1.52f*hello,0);
            LeanOnGlove();
            return;
        }
        float bend=fitting?0:Lean+.45f*breath+1.12f*beat-.95f*hello;
        spine.localRotation=Q.Euler(bend,fitting?-4:0,fitting?-.72f:-3.56f);
        V pivot=PilotForm.World(new V(0,-7,-3.3f));
        head.localRotation=Q.Inverse(spine.localRotation)*Q.Euler(-pitch+4*beat+.46f*breath-3.14f*hello+(fitting?0:(1-attentive)*12),fitting?2.36f:yaw,
            fitting?-7.7f:-12.25f+1.32f*attentive+.7f*breath+1.75f*beat+1.46f*hello);
        head.localPosition=PilotForm.World(Crown+(fitting?V.right*.19f:new V(-.87f,-.37f,1.01f)))+pivot-head.localRotation*pivot;
        if(!fitting)LeanOnGlove();
        for(int i=0;i<2;i++){
            bool closed=blink<.49f;
            if(shut[i].gameObject.activeSelf!=closed)shut[i].gameObject.SetActive(closed);
            if(eyes[i].gameObject.activeSelf==closed)eyes[i].gameObject.SetActive(!closed);
            eyes[i].localScale=new V(1,.22f+.78f*blink,1);
            float across=Mathf.Clamp((angle-yaw)*.029f,-.41f,.41f);
            iris[i].localPosition=PilotForm.World(new V(-across,Mathf.Clamp((look-pitch)*.025f,-.21f,.21f),
                across*(i==0?-1:1)*.52f));
            brows[i].localPosition=V.up*(.0026f*beat+.00093f*breath+(i==1?.0032f:.0006f)*hello);
        }
        tail.localRotation=Q.Euler(1.7f*breath,3*Mathf.Cos(t*1.72f),1.6f*breath);
        curl.localRotation=Q.Euler(-1,1.6f*breath,1.55f*breath);
        // A brief glance at the manifest and a small beckoning motion.
        // Rotate about the palm at the worktop. The cuff stays seated.
        if(writingHand)writingHand.localRotation=Q.Euler(0,2.1f*beat+1.52f*hello,0);
        smile.localScale=new V(1,1+(beat+hello)*(.21f+.121f*Mathf.Sin(13*t)),1);
    }
}
