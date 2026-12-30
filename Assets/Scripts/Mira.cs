using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// Mira, 28. Pivot positions are the counter pose prepared in BuildTools/Pilot.
// World +z faces customers. Author +x is mirrored when fitting the uniform.
internal sealed partial class Mira
{
    readonly Transform root,head,spine,tail,scribe,rest,nib;
    readonly bool fitting;
    static readonly V paper=new(.064f,1.03527f,.6414f);
    static readonly V freePalm=new(-.176f,1.0451f,.553f);
    float attentive,nod,yaw,pitch,greeting,quiet;
    bool met;
    public Mira(Transform hull,bool fitting=false){
        this.fitting=fitting;
        root=ShiftArt.Joint(hull,"Мира    Пилот рейса 17",new V(0,3.204f,-26.815f-Contract.Cabin));
        spine=ShiftArt.Joint(root,"Корпус",new V(0,1.027f,.046f));
        head=ShiftArt.Joint(spine,"Голова",new V(0,1.45547f,.27066f)-spine.localPosition);
        tail=ShiftArt.Joint(head,"Хвост",new V(-.055f,.309f,-.046f));
        scribe=ShiftArt.Joint(root,"Правая кисть",paper);
        rest=ShiftArt.Joint(root,"Левая кисть",freePalm);
        nib=ShiftArt.Joint(scribe,"Грифель",V.zero);
        var pencil=new Geo();
        V axis=new V(.65f,1,.115f).normalized;
        void Section(float a,float b,float w,float h,string tint){
            pencil.Rod(axis*a,axis*b,w,h,tint,6);
        }
        Section(0,.0048f,.00032f,.00147f,"271c22");
        Section(.0048f,.021f,.00147f,.0044f,"edbe82");
        Section(.021f,.148f,.0044f,.0044f,"fa9618");
        Section(.148f,.163f,.0046f,.0046f,"7c502e");
        for(int i=0;i<3;i++)Section(.149f+i*.005f,.151f+i*.005f,.00483f,.00483f,"dfb56a");
        Section(.163f,.174f,.0043f,.0041f,"c6573b");
        pencil.Make(nib,"Карандаш диспетчера");
        FlightModel();
        OpenLedger();
    }

    // The same mesh lives on the airship between visits. A new landing must
    // not inherit a customer's handshake or gaze from the previous contract.
    public void OpenLedger(){
        met=false;attentive=nod=greeting=quiet=0;
        yaw=fitting?0:9;pitch=fitting?0:-21.4f;
        Pose(0,0,root.position+V.back*9,false);
    }

    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public void Pose(float t,float dt,V eye,bool sale){
        V aim=eye-head.position;
        // A little hysteresis keeps a guest hovering in the doorway from
        // restarting the greeting. Eyes lead the motion, then head and tail.
        bool nearby=!fitting&&aim.sqrMagnitude<(met?18.5f:13.9f)&&aim.z>.21f;
        quiet=Mathf.Max(0,quiet-dt);
        if(nearby&&!met&&quiet<=0){greeting=1.5f;quiet=8;}
        met=nearby;
        attentive=Mathf.MoveTowards(attentive,nearby?1:0,dt*(nearby?2.45f:1.04f));
        nod=Mathf.MoveTowards(nod,sale?1:0,dt*2.08f);
        greeting=Mathf.Max(0,greeting-dt);
        float hello=Mathf.Sin(Mathf.PI*Ease(1.48f,.23f,greeting));
        float focus=fitting?1:Ease(.01f,.99f,attentive);
        float angle=fitting?0:Mathf.Atan2(aim.x,Mathf.Max(.22f,aim.z))*Mathf.Rad2Deg;
        float look=fitting?0:Mathf.Atan2(aim.y-.119f,Mathf.Max(.22f,new Vector2(aim.x,aim.z).magnitude))*Mathf.Rad2Deg;
        float writing=1-focus;
        yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Clamp(angle*.57f,-26,26)*focus+9*writing,dt*99);
        pitch=Mathf.MoveTowards(pitch,Mathf.Clamp(look*.72f,-12,13)*focus-21.4f*writing,dt*92);
        float breath=Mathf.Sin(t*2.15f),beat=Mathf.Sin(nod*Mathf.PI);
        float cycle=t+.17f*Mathf.Sin(t*.83f);
        float blink=Ease(.019f,.125f,Mathf.Abs(Mathf.Repeat(cycle+.1f,3.54f)-1.81f));
        if(greeting>1.17f)blink=Mathf.Min(blink,Ease(.003f,.072f,Mathf.Abs(greeting-1.339f)));
        spine.localRotation=Q.Euler(.34f*breath+.63f*beat-.95f*hello,.09f*yaw,.17f*breath);
        head.localRotation=Q.Inverse(spine.localRotation)*Q.Euler(-pitch+3.46f*beat+.39f*breath-2.78f*hello,
            yaw,1.2f+.68f*breath+1.23f*beat+3.48f*hello-3.1f*writing);
        tail.localRotation=Q.Euler(1.6f*breath+.08f*pitch,-.13f*yaw+2.25f*Mathf.Cos(t*1.72f),1.6f*breath+hello*2.5f);
        // Keep the pivot on the paper while making short strokes. Lift
        // the pencil off the ledger before looking up or serving a guest.
        float line=Mathf.Repeat(t,2.24f),travel=Ease(.04f,1.88f,line)-Ease(1.92f,2.24f,line);
        float shift=Ease(1.75f,1.94f,line)-Ease(2.07f,2.24f,line);
        float stroke=Mathf.Sin(t*31)+.33f*Mathf.Sin(t*19);
        scribe.localPosition=paper+new V((.023f*travel+.0019f*stroke)*writing,
            (.009f*shift+.0006f*Mathf.Max(0,stroke))*writing+.021f*focus+.009f*beat,
            (.004f*stroke-.003f*travel)*writing+.0035f*focus);
        scribe.localRotation=Q.Euler(-2.51f*focus,.92f*stroke*writing+2.3f*beat,3.27f*focus);
        rest.localPosition=freePalm+V.up*(beat*.0048f);
        rest.localRotation=Q.Euler(-1.32f*beat,1.63f*beat,0);
        Expression(blink,(angle-yaw)*focus,(look-pitch)*focus-23*writing,hello,beat);
    }
}
