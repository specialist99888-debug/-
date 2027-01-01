using System;
using UnityEngine;
using UnityEditor;
using Unity.Collections;
using System.Collections.Generic;
using V=UnityEngine.Vector3;

public static class PeltTests{
    public static string Run(){
        if(!Application.isBatchMode||Application.isPlaying||UnityEngine.Rendering.GraphicsDeviceType.Null!=SystemInfo.graphicsDeviceType)
            throw new Exception("Only in hidden editor");
        var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        GameObject root=new GameObject("Clearance");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
        var verts=new Dictionary<Transform,V[]>();
        var report=new Dictionary<string,(float min,int frame,V vertex,int count)>();
        try{
            var b=new BearArt(root.transform);
            b.SapPlates(3);
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
                var m=f.sharedMesh;
                if(m==null)continue;
                using var buffer=MeshUtility.AcquireReadOnlyMeshData(m);
                using var arr=new NativeArray<V>(m.vertexCount,Allocator.Temp);
                buffer[0].GetVertices(arr);verts[f.transform]=arr.ToArray();
            }
            int frames=0,n=0;
            void Survey(){
                frames++;
                foreach(var pair in verts){
                    var part=pair.Key;
                    if(!part.gameObject.activeInHierarchy)continue;
                    var m=part.localToWorldMatrix;
                    foreach(var vertex in pair.Value){
                        var world=m.MultiplyPoint3x4(vertex);n++;
                        if(!float.IsFinite(world.sqrMagnitude))throw new Exception("Invalid mesh "+part.name);
                        if(world.y>-.025f)continue;
                        string name=part.name;
                        report.TryGetValue(name,out var low);
                        if(world.y<low.min)low=(world.y,frames,vertex,low.count);
                        low.count++;report[name]=low;
                    }
                }
            }
            const float dt=1f/60;
            for(int i=0;i<226;i++){
                bool run=i>80&&i<187;
                float pace=i<187?(run?18.75f:6.23f):0;
                b.root.position+=V.forward*(pace*dt);
                b.Pose(i*dt,Mathf.Min(1,pace/8),false,false,run,null,false,dt);
                b.SapPlates(3);Survey();
            }
            string text=$"{frames} frames, {n} vertex poses";
            foreach(var x in report)text+=" / "+x.Key+" "+x.Value;
            if(report.Count>0)throw new Exception(text);
            return "PASS "+text;
        }finally{
            var meshes=new HashSet<Mesh>();
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh)meshes.Add(f.sharedMesh);
            foreach(var m in meshes)UnityEngine.Object.DestroyImmediate(m);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
