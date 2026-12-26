using System;
using UnityEngine;
using System.IO;
using System.Reflection;
using V=UnityEngine.Vector3;

// Turntable of the same meshes in an upright stance. Nothing from the
// desktop is read. There is deliberately no post-processing on this camera.
public static class PilotStage {
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Hidden Play mode only");
        var holder=new GameObject("Проверка кроя");
        var obj=new GameObject("Камера");
        var cam=obj.AddComponent<Camera>();cam.enabled=false;
        var before=RenderTexture.active;
        var pilot=Activator.CreateInstance(typeof(Shift).Assembly.GetType("Mira"),new object[]{holder.transform,true});
        var anchor=holder.transform.GetChild(0);
        var filters=holder.GetComponentsInChildren<MeshFilter>(true);
        int n=0,tri=0;
        foreach(var f in filters){
            f.gameObject.layer=29;
            var mesh=f.sharedMesh;
            n+=mesh.vertexCount;tri+=mesh.triangles.Length/3;
            if(mesh.uv.Length!=0)throw new Exception("A projected face or garment is present");
            foreach(V v in mesh.vertices){
                if(!(v.sqrMagnitude<9))throw new Exception(f.name+" invalid coordinate");
                V p=anchor.InverseTransformPoint(f.transform.TransformPoint(v));
                if(p.y< -.004f||p.y>1.935f||Mathf.Abs(p.z)>.429f||Mathf.Abs(p.x)>.52f)
                    throw new Exception(f.name+" incorrect scale "+p);
            }
        }
        try{
            cam.cullingMask=1<<29;cam.orthographic=true;
            cam.nearClipPlane=.1f;cam.farClipPlane=8;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.176f,.207f,.229f);
            void View(string file,int width,int height,float centre,float radius,params float[] views){
                var rt=RenderTexture.GetTemporary(width*2,height*2,24,RenderTextureFormat.ARGB32);
                var down=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
                var snap=new Texture2D(width*views.Length,height,TextureFormat.RGB24,false);
                try{
                    cam.orthographicSize=radius;cam.targetTexture=rt;cam.aspect=(float)width/height;
                    V mid=anchor.position+V.up*centre;
                    for(int i=0;i<views.Length;i++){
                        V direction=Quaternion.Euler(0,views[i],0)*V.forward;
                        cam.transform.SetPositionAndRotation(mid+direction*3.15f,Quaternion.LookRotation(-direction));
                        cam.Render();Graphics.Blit(rt,down);RenderTexture.active=down;
                        snap.ReadPixels(new Rect(0,0,width,height),width*i,0);
                    }
                    snap.Apply();File.WriteAllBytes("Logs/"+file+".png",snap.EncodeToPNG());
                }finally{
                    cam.targetTexture=null;RenderTexture.active=before;
                    RenderTexture.ReleaseTemporary(rt);RenderTexture.ReleaseTemporary(down);UnityEngine.Object.DestroyImmediate(snap);
                }
            }
            View("PilotCut",385,760,.94f,.99f,0,90,180);
            View("PilotReference",526,780,1.2745f,.63725f,0);
            View("PilotFace",530,498,1.59f,.28f,0,-44);
            View("PilotTurn",433,624,1.264f,.617f,28,-62,142);
            if(filters.Length<28)throw new Exception("Missing separate pieces");
            return "PASS turntable "+filters.Length+" components, "+n+" vertices, "+tri+" triangles, no portrait UV";
        } finally {
            foreach(var f in filters)UnityEngine.Object.DestroyImmediate(f.sharedMesh);
            UnityEngine.Object.DestroyImmediate(obj);UnityEngine.Object.DestroyImmediate(holder);
        }
    }
}
