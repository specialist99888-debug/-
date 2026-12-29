using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// Register the very same oriented surfaces as the world geometry.
// Broad phase is by root, contact is checked in each deck's local plane.
// Works for LAN guests without terrain colliders and for the moving airship.
public static class Footing
{
    readonly struct Patch
    {
        public readonly Transform owner;
        public readonly V top,half;
        public readonly Q inv;
        public readonly string sound;
        public Patch(Transform t,V center,V size,Q turn,string id){
            owner=t;half=size*.5f;inv=Q.Inverse(turn);
            top=center+turn*V.up*half.y;sound=id;
        }
    }
    static readonly List<Patch> surfaces=new();
    public static void Register(Transform parent,V center,V size,string id,Q rotation=default){
        if(!parent)return;
        if(rotation==default)rotation=Q.identity;
        surfaces.Add(new Patch(parent,center,size,rotation,id));
    }
    public static string Under(V position){
        string id=null;float best=.186f;
        Transform last=null;V point=default;
        for(int i=surfaces.Count-1;i>=0;i--){
            var patch=surfaces[i];
            if(!patch.owner){surfaces.RemoveAt(i);continue;}
            if(patch.owner!=last){
                last=patch.owner;
                point=last.gameObject.activeInHierarchy?last.InverseTransformPoint(position):V.up*6000;
            }
            V d=patch.inv*(point-patch.top);
            if(Mathf.Abs(d.x)>patch.half.x+.018f||Mathf.Abs(d.z)>patch.half.z+.018f)continue;
            float diff=Mathf.Abs(d.y);
            if(diff>=best)continue;
            best=diff;id=patch.sound;
        }
        if(id!=null)return id;
        if(District.Depth(position)>.08f)return District.Marsh(position)?"mud":"water";
        if(District.Pool(position,.03f)>=0||District.Road(position)<0)return "mud";
        int site=District.Site(position,40);
        if(site>=0)return District.YardWear(site,position)>.51f?"mud":"grass";
        if(District.Clearing(position))return "mud";
        return "grass";
    }
}
