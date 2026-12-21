using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Reflection;
using System.Globalization;
using V=UnityEngine.Vector3;

// Offline inspection of the game camera. No desktop capture, input or player preferences.
public static class Views {
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
            throw new Exception("Needs a graphical batch editor in Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var render=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var hand=(HandArt)typeof(Shift).GetField("hands",Hidden).GetValue(shift);
        var body=((CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift))[0];
        var cam=shift.eye; var before=RenderTexture.active;
        var log="";
        shift.StartContract(0); var c=shift.game;var p=c.crew[0];
        p.longGun=p.shellGun=true;
        var vol=shift.GetComponent<Volume>();
        bool prior=vol.enabled;
        void Set(object obj,string key,object value)=>obj.GetType().GetField(key,Hidden).SetValue(obj,value);
        foreach(var line in File.ReadAllLines("Logs/Views.txt")){
            var a=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            if(a.Length==0||a[0].StartsWith("#"))continue;
            float F(int i,float d=0)=>i<a.Length?float.Parse(a[i],CultureInfo.InvariantCulture):d;
            int width=(int)F(8,960),height=width*9/16;
            string name=Path.GetFileName(a[0]);
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
            var prev=cam.targetTexture;
            try {
                cam.targetTexture=rt;cam.aspect=width/(float)height;
                var point=District.Ground(new V(F(1),0,F(2)))+V.up*F(9,.04f);
                body.enabled=false;p.p=point;body.transform.position=p.p;body.enabled=true;
                c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
                Set(shift,"yaw",p.yaw=F(3));Set(shift,"pitch",p.pitch=F(4));
                p.tool=(int)F(5);c.time=F(6,35);p.beam=F(7)>0;
                vol.enabled=F(10)==0;
                c.stations[0]=2;c.sawTime=F(11);p.tar=(int)F(12);c.bossHP=c.bossMax=4800;
                c.bear=District.Ground(p.p+Quaternion.Euler(0,p.yaw,0)*V.forward*16);
                c.face=Quaternion.Euler(0,p.yaw,0)*V.back;
                p.task=-1;p.reload=0;
                if(F(13)>0)p.reload=F(13);
                for(int i=0;i<60;i++)c.map.Render(p.p,c.hits,.04f);
                for(int i=0;i<6;i++)render.Invoke(shift,new object[]{.04f});
                Set(hand,"swap",0f);
                render.Invoke(shift,new object[]{0f});
                cam.Render();RenderTexture.active=rt;
                shot.ReadPixels(new Rect(0,0,width,height),0,0);shot.Apply();
                int bright=0,glare=0;
                var pixels=shot.GetPixels32();
                for(int y=0;y<height*.72f;y++)for(int x=width/2;x<width;x++){
                    var px=pixels[y*width+x];if(px.r>238&&px.g>238&&px.b>238)bright++;
                    if(px.r>249&&px.g>249&&px.b>249)glare++;
                }
                log+=name+" "+bright+"/"+glare+"  ";
                File.WriteAllBytes("Logs/"+name+".png",shot.EncodeToPNG());
            } finally {
                vol.enabled=prior;cam.targetTexture=prev;cam.ResetAspect();RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(shot);
            }
        }
        return log;
    }
}
