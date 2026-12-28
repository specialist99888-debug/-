#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using System.IO;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Built only for local, hidden render checks. Never uses the OS screen or capture APIs.
public sealed partial class Shift
{
    string[] viewRows;
    int viewIndex,viewFrame;
    string viewOutput,viewName;
    bool ViewInit(){
        viewOutput=Option("-resinShots");
        if(!Application.isBatchMode||!Directory.Exists(viewOutput))return false;
        viewRows=File.ReadAllLines(Path.Combine(viewOutput,"Views.txt"));
        Debug.Log($"VIEW {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} {Screen.width} x {Screen.height}");
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null){
            Debug.LogError("No graphics device for render probe");Application.Quit(3);return true;
        }
        alias="Пихта";publicEndpoint=relayHost=addr="";
        AudioListener.volume=0;
        Application.targetFrameRate=60;
        if(Option("-samples")!="")PrepareBench();
        else if(Option("-reel")=="yes")ReelBegin();
        return true;
    }
    void ViewSetup(string line){
        string[] fields=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        float F(int n,float fallback=0f)=>fields.Length>n?float.Parse(fields[n],CultureInfo.InvariantCulture):fallback;
        viewName=Path.GetFileName(fields[0]);
        if(fields[1]=="menu"){
            Home();connectionTab=(int)F(2,-1);if(connectionTab>=0)Show(ScreenMode.Connect);
            for(int i=0;i<53;i++)field.Render(Vector3.zero,null,.04f);
        }else{
            if(!running)StartContract(0);
            me.shellGun=me.longGun=true;me.mag=5;me.tube=6;me.ammo=12;me.rounds=15;
            var body=bodies[0];
            var point=District.Ground(new V(F(1),0,F(2)))+up*F(9,.04f);
            body.enabled=false;body.transform.position=me.p=point;body.enabled=true;
            game.map.PhysicsNear(game.crew);Physics.SyncTransforms();
            yaw=me.yaw=F(3);pitch=me.pitch=F(4);
            me.tool=(int)F(5);game.time=F(6);me.beam=F(7)>0;
            game.bossHP=game.bossMax=4800;
            var ahead=Quaternion.Euler(0,yaw,0)*V.forward;
            game.bear=District.Ground(point+ahead*F(10,18));game.face=-ahead;
            game.InitHorrors();
            for(int i=0;i<60;i++)field.Render(point,game.hits,.04f);
        }
        for(int i=0;i<7;i++)RenderWorld(.04f);
    }
    void ViewTick(){
        try{
            if(benchTarget){BenchTick();return;}
            if(reel){ReelTick();return;}
            if(viewIndex>=viewRows.Length){
                if(viewFrame++==0){Debug.Log("VIEW DONE "+viewIndex);Application.Quit(0);}
                return;
            }
            if(viewFrame==0)ViewSetup(viewRows[viewIndex]);
            RenderWorld(.018f);
            if(++viewFrame<18)return;
            var filespec=Path.Combine(viewOutput,viewName);
            Measure(filespec);
            viewIndex++;viewFrame=0;
        }catch(Exception e){
            if(reel)ReelFinish();Debug.LogException(e);viewIndex=viewRows.Length;viewFrame=1;Application.Quit(2);
        }
    }
    void Measure(string path){
        int w=int.Parse(Option("-shotWidth")),h=int.Parse(Option("-shotHeight"));
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var before=RenderTexture.active;var prev=eye.targetTexture;
        var shot=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            eye.targetTexture=rt;eye.aspect=(float)w/h;eye.Render();RenderTexture.active=rt;
            shot.ReadPixels(new Rect(0,0,w,h),0,0);shot.Apply();
            var px=shot.GetRawTextureData<byte>();int bright=0,white=0,magenta=0;
            long total=0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int j=3*(y*w+x);byte r=px[j],g=px[j+1],b=px[j+2];total+=r+g+b;
                if(r>230&&b>230&&g<25)magenta++;
                if(y>=h*.72f||x<w/2)continue;
                if(r>238&&g>238&&b>238)bright++;
                if(r>249&&g>249&&b>249)white++;
            }
            float mean=total/(float)(3*w*h);
            File.WriteAllBytes(path+".png",shot.EncodeToPNG());
            Debug.Log($"MEASURE {viewName} white={white} bright={bright} missing={magenta} mean={mean:0.0} size={w}x{h}");
            if(magenta>15||mean<2||white>w*h*.0003f||bright>w*h*.0012f)
                throw new Exception("Invalid or clipped image "+viewName);
        }finally{
            eye.targetTexture=prev;eye.ResetAspect();RenderTexture.active=before;
            RenderTexture.ReleaseTemporary(rt);Destroy(shot);
        }
    }
}
#endif
