using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Mode=Shift.ScreenMode;

// Exercise the same hit rectangles and handlers used by the desktop player.
// Neither a real display change nor PlayerPrefs writes are allowed in batch.
public static class PicturePlayTests
{
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Read(object target,string key)=>target.GetType().GetField(key,Any).GetValue(target);
    static object Invoke(object target,string method,params object[] args)=>target.GetType().GetMethod(method,Any).Invoke(target,args);
    public static string Run()
    {
        var scene=UnityEngine.Object.FindFirstObjectByType<Shift>();
        if(!Application.isBatchMode||!Application.isPlaying||!scene)throw new Exception("Hidden Play Mode required");
        string pref=PlayerPrefs.GetString(PictureOptions.Key,"test");
        int checks=0;
        var source=(PictureOptions)Read(scene,"savedPicture");
        string expected=JsonUtility.ToJson(source);
        PictureOptions P()=>(PictureOptions)Read(scene,"picture");
        bool Open()=>(bool)Read(scene,"pictureOpen");
        void Check(bool state,string note){if(!state)throw new Exception(note);checks++;}
        void Click(float x,float y){
            var v=new Vector2(x,y);
            int id=(int)Invoke(Read(scene,"board"),"Hit",v);
            Check(id>=0,"No button at "+v);
            Invoke(scene,"ActivatePicture",id,v);
        }
        try{
            Invoke(scene,"Home","");
            Invoke(scene,"OpenPicture",0);
            Check(Open()&&scene.mode==Mode.Title,"Title graphics");
            object board=Read(scene,"board");
            var gpu=(PineGPU)Read(scene,"gpu");
            Check(!expected.Contains("graphicsDevice")&&!expected.Contains(gpu.Name),"Local hardware leaked into settings");
            Check(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null?gpu.Name=="Видеокарта не определена":
                string.IsNullOrWhiteSpace(SystemInfo.graphicsDeviceName)||gpu.Name==SystemInfo.graphicsDeviceName,"Wrong adapter");
            foreach(var shape in new[]{new Vector2Int(960,540),new Vector2Int(1024,768),new Vector2Int(1920,1080),new Vector2Int(3440,1440)}){
                Invoke(board,"Resize",shape.x,shape.y);
                var scale=(float)Read(board,"scale");var margin=(float)Read(board,"left");var top=(float)Read(board,"top");
                Check(margin>10&&top>10&&scale*(746+margin)<shape.x&&scale*(top+852)<shape.y,"Case clipped");
                for(int i=0;i<5;i++){
                    var local=(Vector2)Invoke(board,"Local",new Vector2((margin+77+i*137.6f)*scale,shape.y-(top+179)*scale));
                    Check((int)Invoke(board,"Hit",local)==20+i,"Tab hit "+i);
                }
            }
            var asset=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            var settings=scene.eye.GetUniversalAdditionalCameraData();
            Check(asset!=null&&asset!=Read(scene,"previousPipeline") as UniversalRenderPipelineAsset,"Runtime pipeline");
            for(int i=0;i<4;i++){
                Click(211+140*i,114);
                Check(P().DetailTier()==i&&Mathf.Abs(asset.renderScale-P().scale*.01f)<.001f,"Quality selection");
                Check(asset.shadowCascadeCount==(i==3?3:i==0?1:2),"Shadow cascades");
                Check((RenderSettings.sun.shadows==LightShadows.None)==(i==0),"Sun");
                var shade=Shader.GetGlobalVector("_PineShade");
                Check(asset.cascadeBorder>=.38f&&Mathf.Approximately(asset.shadowDistance,shade.w),"Shared near and distant taper");
                Check(Mathf.Abs(shade.x-asset.shadowCascadeCount)<.01f&&Mathf.Abs(shade.y*asset.mainLightShadowmapResolution-1)<.01f,"Cascade data");
                Check(Shader.GetGlobalFloat("_GrassReach")>0,"Grass fade");
                Check((Shader.GetGlobalFloat("_PineReflections")>0)==(i>0),"Water reflections");
            }
            Click(96,174);
            Click(534,612);
            Check((int)Read(scene,"pictureTab")==4,"GPU shortcut");
            Click(383,393);
            Check(P().scale==50&&Mathf.Abs(asset.renderScale-.5f)<.001f,"Manual resolution");
            Click(611,393);
            Check(P().scale==125,"Supersampling");
            int before=P().precision;
            Click(649,290);
            Check(P().precision==before,"Locked temporal presets");
            Click(337,174);
            Check((int)Read(scene,"pictureTab")==2,"Light tab");
            var bloom=(Bloom)Read(scene,"bloom");
            Click(390,234);
            Check(!P().effects&&!bloom.active&&settings.renderPostProcessing,"AA is independent");
            int glow=P().glow;
            Click(383,288);Check(P().glow==glow,"Disabled slider");
            Click(390,234);
            Click(383,288);Check(!bloom.active&&P().glow==0,"Bloom off");
            Invoke(scene,"DragValue",611f);
            Check(bloom.active&&P().glow==100&&bloom.intensity.overrideState,"Live bloom");
            Click(420,801);
            Check(!Open()&&JsonUtility.ToJson(P())==expected,"Decline draft");
            scene.StartContract(0);Invoke(scene,"Show",Mode.Pause);
            Invoke(scene,"OpenPicture",3);
            Click(611,235);
            Invoke(scene,"RenderWorld",.08f);Invoke(scene,"RenderWorld",.08f);
            Check(P().fov==90&&Mathf.Abs(scene.eye.fieldOfView-90)<.01f,"FOV preview");
            Click(556,394);Click(587,801);
            Check(!Open()&&P().fov==90&&P().focus,"Apply from pause");
            Invoke(scene,"Show",Mode.Tablet);
            Invoke(scene,"LensEffects");
            Check(!((DepthOfField)Read(scene,"bokeh")).active,"Reading tablet");
            Invoke(scene,"Show",Mode.Pause);Invoke(scene,"OpenPicture",0);
            Click(80,804);Check(P().fov==68,"Reset");
            Invoke(scene,"Show",Mode.Play);
            Check(!Open()&&P().fov==90,"Leaving pause discards draft");
            Check(PlayerPrefs.GetString(PictureOptions.Key,"test")==pref,"Batch modified user prefs");
        }finally{
            if(Open())Invoke(scene,"ClosePicture",false);
            typeof(Shift).GetField("savedPicture",Any).SetValue(scene,source);
            Invoke(scene,"ApplyPicture",source);
            Invoke(scene,"Home","");
        }
        return "PASS "+checks+" UI, tab scale, profiles, lens, apply, reset, cancellation and save isolation";
    }
}
