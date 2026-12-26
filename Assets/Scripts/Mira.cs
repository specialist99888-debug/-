using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

internal sealed partial class Mira
{
    const string Skin="ffab79",Jacket="ea5a17",Rust="ab3612",Work="ffb424",Hair="712b26",
        Shade="41202a",Leather="79371e",Ink="21141f",Brass="edb469",Ivory="ffe0af";
    static readonly V Crown=new(0,50.4f,22.9f);
    readonly Transform root,head,spine;
    Transform tail,curl,smile;
    readonly Transform[] shut=new Transform[2];
    float attentive,nod,yaw,pitch;
    public Mira(Transform hull){
        root=ShiftArt.Joint(hull,"Мира    Пилот рейса 17",new V(0,4.215f,-26.735f));
        spine=ShiftArt.Joint(root,"Плечи",V.zero);
        head=ShiftArt.Joint(spine,"Лицо",PilotForm.World(Crown));
        FlightSuit();Uniform();
        Sleeve(-1);Sleeve(1);
        Face();Coiffure();
    }
    public void Pose(float t,float dt,V eye,bool sale){
        V aim=eye-head.position;
        bool nearby=aim.sqrMagnitude<23&&aim.z>.15f;
        attentive=Mathf.MoveTowards(attentive,nearby?1:0,dt*3);
        nod=Mathf.MoveTowards(nod,sale?1:0,dt*2);
        // Turn about the base of the skull, independently of the shoulders.
        float angle=Mathf.Atan2(aim.x,Mathf.Max(.22f,aim.z))*Mathf.Rad2Deg*attentive;
        float look=Mathf.Atan2(aim.y,Mathf.Max(.22f,new Vector2(aim.x,aim.z).magnitude))*Mathf.Rad2Deg*attentive;
        yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Clamp(angle*.985f,-64,64),dt*143);
        pitch=Mathf.MoveTowards(pitch,Mathf.Clamp(look*.91f,-14,18),dt*80);
        float breath=Mathf.Sin(t*2.15f),beat=Mathf.Sin(nod*Mathf.PI);
        float blink=Mathf.Clamp01((Mathf.Abs(Mathf.Repeat(t+.1f,3.54f)-1.81f)-.025f)*11.5f);
        spine.localPosition=V.up*(breath*.00175f);
        V pivot=PilotForm.World(new V(0,-8,-3.3f));
        head.localRotation=Q.Euler(-pitch+4*beat+.46f*breath,yaw,-5.8f+1.6f*attentive+1.15f*breath+2.25f*beat);
        head.localPosition=PilotForm.World(Crown)+pivot-head.localRotation*pivot;
        for(int i=0;i<2;i++){
            bool closed=blink<.59f;
            if(shut[i].gameObject.activeSelf!=closed)shut[i].gameObject.SetActive(closed);
        }
        tail.localRotation=Q.Euler(1.7f*breath,3*Mathf.Cos(t*1.72f),1.6f*breath);
        curl.localRotation=Q.Euler(-1,1.6f*breath,1.55f*breath);
        smile.localScale=new V(1,.26f+nod*(.51f+.19f*Mathf.Sin(13*t)),1);
        smile.gameObject.SetActive(nod>.05f);
    }
}
