using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Item=HandProps.Item;

public sealed partial class HandArt
{
    // One dynamic strip in the same rig as both gloves. The cross-section
    // includes a rolled hem, two red running threads and a shallow crease.
    sealed class Dressing
    {
        const int Segments=104, Stride=10;
        static readonly float[] offsets={-.041f,-.039f,-.037f,-.035f,-.031f,-.013f,.012f,.026f,.039f,.041f};
        static readonly float[] raised={-.0021f,.0016f,.0015f,.001f,.0008f,.0019f,.0006f,.0011f,.0018f,-.0012f};
        static readonly string[] cloth={"8a785f","ffeed1","ac563d","c37959","e5d7b8","f1e5c7","d9c8ac","efe3c4","fff2d6","857964"};
        readonly V[] vertices=new V[(Segments+1)*Stride],normals=new V[(Segments+1)*Stride];
        readonly Mesh mesh;
        readonly GameObject tape;
        public Dressing(Transform parent,Material surface){
            tape=new GameObject("Марлевый бинт");tape.transform.SetParent(parent,false);
            var triangles=new int[Segments*(Stride-1)*6];
            var colors=new Color32[vertices.Length];
            int at=0;
            for(int i=0;i<vertices.Length;i++){
                colors[i]=Geo.C(cloth[i%Stride]);
                if(i>=Segments*Stride||i%Stride==Stride-1)continue;
                triangles[at++]=i;triangles[at++]=i+1;triangles[at++]=i+Stride;
                triangles[at++]=i+Stride;triangles[at++]=i+1;triangles[at++]=i+Stride+1;
            }
            mesh=new Mesh{name="Рулон / перевязка"};mesh.MarkDynamic();
            mesh.vertices=vertices;mesh.colors32=colors;mesh.triangles=triangles;
            mesh.bounds=new Bounds(V.forward*.55f,V.one*2.7f);
            tape.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=tape.AddComponent<MeshRenderer>();renderer.sharedMaterial=surface;
            renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            tape.SetActive(false);
        }
        public void Hide(){if(tape.activeSelf)tape.SetActive(false);}
        public void Lay(V start,V axis,V up,V near,float length,float sweep,float twist,float tighten){
            if(sweep<.003f){Hide();return;}
            if(!tape.activeSelf)tape.SetActive(true);
            for(int row=0;row<=Segments;row++){
                float s=sweep*row/Segments;
                float angle=s+twist;
                V normal=up*Mathf.Cos(angle)+near*Mathf.Sin(angle);
                float slide=Travel(s);
                V middle=start+axis*slide;
                for(int col=0;col<Stride;col++){
                    float a=offsets[col];
                    int ix=row*Stride+col;
                    float ratio=(slide+a)/length;
                    float lift=(1-tighten)*.0035f*Mathf.Clamp01(1-(sweep-s)*1.6f);
                    float radius=.079f-.024f*(ratio-.47f)+s*.00065f+raised[col]+lift;
                    vertices[ix]=middle+axis*a+normal*radius;
                    normals[ix]=normal;
                }
            }
            mesh.vertices=vertices;mesh.normals=normals;
        }
    }

    Dressing dressing;
    const float Turns=2.11f*Mathf.PI*2;
    static float Travel(float angle)=>.342f+.106f*(angle/Turns);
    void WrapHands(float t,float sway){
        float ready=Interval(0,.176f,.87f,1,t);
        float thread=Smooth(.147f,.781f,t),tail=Smooth(.735f,.821f,t);
        float press=Interval(.741f,.828f,.859f,.944f,t);
        float tuck=1-ready;
        V offset=new V(-.037f*tuck,-.49f*tuck+sway*.39f,.016f*thread);
        V elbow=new V(-.449f,-.229f,.399f)+offset;
        V wrist=new V(.078f,-.098f+.013f*thread,.678f)+offset;
        V axis=(wrist-elbow).normalized;
        V up=V.ProjectOnPlane(Y,axis).normalized;
        V near=V.Cross(up,axis);
        // Share the motion between a rolling forearm and the hand feeding the gauze.
        float sweep=thread*Turns;
        float pronation=-.81f*Mathf.Sin(sweep-.63f)-.15f;
        V top=Q.AngleAxis(-pronation*Mathf.Rad2Deg,axis)*up;
        Q fist=Q.LookRotation(axis,top)*Q.Euler(-7,0,-15);
        left.Hold(wrist+fist*Z*.052f,fist,.45f+.33f*thread-.27f*press,.65f,0,elbow);
        dressing.Lay(elbow,axis,up,near,(wrist-elbow).magnitude,sweep,pronation,tail);
        float a=sweep+pronation;
        V radial=up*Mathf.Cos(a)+near*Mathf.Sin(a);
        V tangent=-up*Mathf.Sin(a)+near*Mathf.Cos(a);
        V contact=elbow+axis*Travel(sweep);
        V spool=contact+radial*(.117f+.096f*(1-Smooth(.04f,.16f,t)))+tangent*.007f;
        float wind=Smooth(.24f,.774f,t);
        Q spin=Q.LookRotation(tangent,radial);
        float release=Smooth(.758f,.813f,t);
        Prop(t<.779f?Item.Gauze:Item.Count,spool,spin*Q.AngleAxis(1440*thread,X));
        if(t<.779f)goods[(int)Item.Gauze].localScale=new V(1,1-.34f*wind,1-.34f*wind);
        Q grip=Q.LookRotation((tangent*Mathf.Lerp(.96f,.53f,release)-axis).normalized,radial);
        V palm=spool+radial*(.063f-.009f*wind-.031f*press)+axis*(.039f+.018f*release)-tangent*.014f;
        // The elbow stays below the lens. During the hidden pass tuck it behind
        // the wrist and approach from underneath, away from the dressed arm.
        float under=Smooth(.08f,.75f,radial.z);
        V hinge=V.Lerp(new V(.39f,-.286f,.147f),
            new V(.382f,-.589f,.499f),under)+offset;
        right.Hold(palm,grip,.78f-.65f*release,.82f-.54f*release,0,hinge);
    }
}
