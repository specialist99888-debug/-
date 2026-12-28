using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;

public static class PictureTests
{
    public static string Run(){
        int n=0;
        void Require(bool ok,string reason){if(!ok)throw new Exception(reason);n++;}
        for(int i=0;i<4;i++){
            PictureOptions q=PictureOptions.Preset(i);
            Require(q.DetailTier()==i,"Preset detection "+i);
            q.vsync=true;q.adaptive=90;q.fov=81;q.showFPS=true;q.exposure=15;
            string json=JsonUtility.ToJson(q);
            var result=PictureOptions.Decode(json,2048);
            Require(JsonUtility.ToJson(result)==json,"Persistence "+i);
            Require(result.Goal(59.94f)==60&&result.Goal(165)==90,"Refresh rate "+i);
            result.vsync=false;result.fps=45;
            Require(result.Goal(165)==45,"Limit "+i);
            result.SetQuality((i+1)%4);
            Require(result.exposure==15&&result.showFPS&&result.fov==81,"Keep personal preferences");
            var copy=result.Copy();
            copy.grass=(copy.grass+1)%4;
            Require(copy.DetailTier()==-1&&copy.grass!=result.grass,"Independent edit");
        }
        foreach(string value in new[]{"","bad data","{\"version\":-1}","{}"})
            Require(PictureOptions.Decode(value,8192).DetailTier()==2,"Bad prefs");
        var bad=PictureOptions.Decode("{\"scale\":-88,\"fov\":111,\"glow\":5555,\"fps\":-2,\"adaptive\":-2,\"shadows\":22}",4096);
        Require(bad.scale==50&&bad.fov==90&&bad.fps==120&&bad.glow==100&&bad.shadows==4&&bad.adaptive==0,"Sanitise");
        foreach(int max in new[]{50,65,75,90,100,125}){
            var budget=new PictureScale();
            budget.Reset(max);
            for(int i=0;i<240;i++)budget.Sample(i==32?1f:1/60f,60,max);
            Require(budget.Value==max,"Brief hitch");
            for(int i=0;i<780;i++)budget.Sample(1/34f,60,max);
            Require(budget.Value==Math.Min(65,max),"Resolution floor");
            for(int i=0;i<6600;i++)budget.Sample(1/120f,60,max);
            Require(budget.Value==max,"Resolution restore");
            for(int i=0;i<300;i++)budget.Sample(1/30f,0,max);
            Require(budget.Value==max,"Adaptive off");
        }
        foreach(var desktop in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(3440,1440)}){
            var trial=Shift.WindowSize(1555,833,desktop.x,desktop.y);
            var list=Shift.MonitorSizes(trial,desktop);
            Require(Array.IndexOf(list,trial)>=0,"Preserve user window");
            for(int i=0;i<list.Length;i++){
                var size=list[i];
                Require(size==Shift.WindowSize(size.x,size.y,desktop.x,desktop.y),"Window fits");
                Require(Array.IndexOf(list,size)==i,"Duplicate size");
            }
        }
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        Require(pipeline.upscalingFilter==UpscalingFilterSelection.STP,"Keep STP resources");
        Require(pipeline.upscalerName==PineUpscaler.Id,"Bind temporal adapter");
        foreach(PineFilter filter in Enum.GetValues(typeof(PineFilter))){
            for(int flags=0;flags<16;flags++){
                bool spatial=(flags&1)!=0,amd=(flags&2)!=0,nvidia=(flags&4)!=0,stp=(flags&8)!=0;
                var actual=PineGPU.Choose(filter,spatial,amd,nvidia,stp);
                Require(PineGPU.Supports(actual,spatial,amd,nvidia,stp),"Unsupported selection");
                Require(filter==actual||!PineGPU.Supports(filter,spatial,amd,nvidia,stp),"Unnecessary fallback");
            }
        }
        Require(PineGPU.Choose(PineFilter.DLSS,true,true,false,true)==PineFilter.FSR1,"RTX settings on Radeon");
        Require(PineGPU.Choose(PineFilter.DLSS,true,true,true,true)==PineFilter.DLSS,"RTX device");
        var invalid=PictureOptions.Decode("{\"filter\":77,\"sharpness\":200,\"precision\":-7,\"latency\":19}",4096);
        Require(invalid.filter==PineFilter.FSR1&&invalid.sharpness==100&&invalid.precision==0&&invalid.latency==0,"Invalid device settings");
        for(int i=0;i<5;i++){
            var profile=PictureOptions.Preset(2);
            profile.filter=PineFilter.FSR2;profile.latency=2;profile.precision=i;profile.sharpness=35;
            var copy=PictureOptions.Decode(JsonUtility.ToJson(profile),4096);
            Require(copy.filter==profile.filter&&copy.precision==i&&copy.latency==2&&copy.sharpness==35,"GPU persistence");
        }
        foreach(int mask in new[]{0,1,4,7,10,31,128,4096}){
            int seen=0;
            foreach(int model in PineGPU.Models(mask)){
                Require(model==0||PineGPU.ValidModel(model,mask),"Preset matches device");
                seen|=model;
            }
            Require(seen==mask&&!PineGPU.ValidModel(3,mask),"No compound or hidden presets");
        }
        bool low=false,high=false,tone=false,grain=false,motion=false,focus=false,fringe=false;
        foreach(var id in AssetDatabase.FindAssets("t:VolumeProfile",new[]{"Assets"})){
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(AssetDatabase.GUIDToAssetPath(id));
            if(profile.TryGet(out Bloom b)){
                if(b.highQualityFiltering.value)high=true;else low=true;
            }
            tone|=profile.Has<Tonemapping>();grain|=profile.Has<FilmGrain>();motion|=profile.Has<MotionBlur>();
            focus|=profile.Has<DepthOfField>();fringe|=profile.Has<ChromaticAberration>();
        }
        Require(low&&high&&tone&&grain&&motion&&focus&&fringe,"Missing build-time volume features for URP stripping");
        return "PASS "+n+" picture profiles, JSON fallback, frame policy, adaptive resolution, display sizes and build variants";
    }
}
