using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Match the head of the tripod in Structures.Machines. Both the hunt
    // and the renderer clip the cone at its first solid obstacle, including
    // the opaque part of a gate rebuilt on this simulation tick.
    public static readonly V LampOrigin=new V(4,2.045f,6);
    public const float LampRange=27;
    public float lampTrip;
    public bool TrackingLamp=>lampOn&&hunting&&lampTrip<=0;
    public Vector4 SearchCone(out bool onTarget)
    {
        onTarget=false;
        if(!TrackingLamp)return Vector4.zero;
        V offset=Heart-LampOrigin;
        float range=offset.magnitude;
        if(range<.05f)return Vector4.zero;
        V axis=offset/range;
        bool reachable=axis.y<=.899f&&axis.y>=-.259f;
        if(!reachable)axis=V.RotateTowards(FlatDir(axis),axis,(axis.y>0?64:15)*Mathf.Deg2Rad,0);
        // The beam does not continue through the animal to the next hill.
        float span=Mathf.Min(LampRange,range+1.35f);
        const float collar=.74f;
        if(span>collar){
            int n=Physics.RaycastNonAlloc(LampOrigin+axis*collar,axis,handleHits,span-collar,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(!(handleHits[i].collider is CharacterController))
                span=Mathf.Min(span,handleHits[i].distance+collar+.06f);
            for(int i=0;i<4;i++){
                if(gates[i]==0||open[i])continue;
                V g=Gate(i),norm=g.normalized;
                float projection=V.Dot(axis,norm);
                if(projection<.001f)continue;
                float d=V.Dot(g-LampOrigin,norm)/projection;
                V hit=LampOrigin+axis*d;
                if(d>0&&d<span&&hit.y-g.y<2.54f&&Flat(hit-g)<4.1f)span=d+.03f;
            }
        }
        onTarget=reachable&&range<=span;
        return new Vector4(axis.x,axis.y,axis.z,span);
    }
    public bool InSearchlight{get{SearchCone(out bool lit);return lit;}}
}
