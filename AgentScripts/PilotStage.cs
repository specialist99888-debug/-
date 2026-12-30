using System;
using UnityEngine;
using V=UnityEngine.Vector3;

// Mesh budget check for the hidden editor. Render the portrait and lid poses
// with ProbeViews and Checks/PilotShots.txt on a real graphics device.
public static class PilotStage {
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Hidden Play mode only");
        var holder=new GameObject("Проверка кроя");
        var pilot=Activator.CreateInstance(typeof(Shift).Assembly.GetType("Mira"),new object[]{holder.transform,true});
        var body=holder.GetComponentInChildren<SkinnedMeshRenderer>();
        var renderers=holder.GetComponentsInChildren<Renderer>(true);
        var uniform=body.sharedMesh;
        int n=uniform.vertexCount,tri=uniform.triangles.Length/3;
        foreach(V point in uniform.vertices)
            if(point.y<-.004f||point.y>1.935f||Mathf.Abs(point.z)>.78f||Mathf.Abs(point.x)>.52f)
                throw new Exception("Invalid fitted pose "+point);
        try{
            if(tri>90000||tri<67000||renderers.Length!=2)throw new Exception("Unexpected pilot data");
            return "PASS fitted uniform, "+n+" vertices, "+tri+" triangles, 2 renderers";
        } finally {
            UnityEngine.Object.DestroyImmediate(uniform);UnityEngine.Object.DestroyImmediate(body.sharedMaterial);
            foreach(var f in holder.GetComponentsInChildren<MeshFilter>(true))UnityEngine.Object.DestroyImmediate(f.sharedMesh);
            UnityEngine.Object.DestroyImmediate(holder);
        }
    }
}
