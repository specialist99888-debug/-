using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    // Woodcut squares this linearised pigment before output. URP's soft
    // bloom knee starts at one half of the threshold converted to linear.
    public const float ToolPeak=.935f;
    PictureOptions savedPicture,picture;
    readonly PictureScale resolutionBudget=new();
    UniversalRenderPipelineAsset rendererCopy;
    RenderPipelineAsset previousPipeline;
    VolumeProfile districtLook;
    Transform viewGrip;
    Bloom bloom;
    Tonemapping tonemap;
    ColorAdjustments grade;
    WhiteBalance balance;
    SplitToning split;
    Vignette falloff;
    FilmGrain grain;
    MotionBlur shutter;
    DepthOfField bokeh;
    ChromaticAberration fringe;
    float statsTimer,refreshRate;
    int statsCount,frameRate;
    bool pictureOpen;

    void InitPicture(){
        // Render settings belong to a client. Never dirty the pipeline on disk
        // or leak a user's options into the editor after leaving play mode.
        var source=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(source){
            previousPipeline=QualitySettings.renderPipeline;
            rendererCopy=Instantiate(source);
            rendererCopy.name="Участок 17 / Графика";
            rendererCopy.hideFlags=HideFlags.DontSave;
            QualitySettings.renderPipeline=rendererCopy;
        }
        var volume=gameObject.AddComponent<Volume>();
        volume.isGlobal=true;volume.priority=8;volume.weight=1;
        viewSettings.volumeLayerMask=1<<gameObject.layer;
        districtLook=volume.profile;
        bloom=districtLook.Add<Bloom>();
        tonemap=districtLook.Add<Tonemapping>();
        grade=districtLook.Add<ColorAdjustments>();
        balance=districtLook.Add<WhiteBalance>();
        split=districtLook.Add<SplitToning>();
        falloff=districtLook.Add<Vignette>();
        grain=districtLook.Add<FilmGrain>();
        shutter=districtLook.Add<MotionBlur>();
        bokeh=districtLook.Add<DepthOfField>();
        fringe=districtLook.Add<ChromaticAberration>();
        savedPicture=Application.isBatchMode?PictureOptions.Preset(2):
            PictureOptions.Decode(PlayerPrefs.GetString(PictureOptions.Key,""),SystemInfo.graphicsMemorySize);
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(Application.isBatchMode){
            savedPicture=PictureOptions.Preset(Option("-graphicsTier") switch {"low"=>0,"medium"=>1,"ultra"=>3,_=>2});
            if(Option("-graphicsTier")=="max")savedPicture.glow=100;
            if(Option("-graphicsTier")=="clean")savedPicture.effects=false;
            if(Option("-graphicsTier")=="glow")savedPicture.glow=0;
            if(Option("-graphicsTier")=="lens"){
                savedPicture.blur=30;savedPicture.grain=48;savedPicture.fringe=45;savedPicture.focus=true;
            }
            if(int.TryParse(Option("-viewAngle"),out int angle))savedPicture.fov=angle;
            Debug.Log("PICTURE "+JsonUtility.ToJson(savedPicture));
        }
#endif
        ApplyPicture(savedPicture);
    }

    void ReleasePicture(){
        if(rendererCopy){
            if(QualitySettings.renderPipeline==rendererCopy)QualitySettings.renderPipeline=previousPipeline;
            Destroy(rendererCopy);
        }
        if(districtLook){
            foreach(var effect in districtLook.components)Destroy(effect);
            Destroy(districtLook);
        }
    }

    void ApplyPicture(PictureOptions p){
        p.Validate();
        picture=p;
        resolutionBudget.Reset(p.scale);
        SetFramePolicy();
        if(rendererCopy){
            float shadowReach=p.shadows switch {0=>0,1=>23,2=>32,3=>45,_=>64};
            rendererCopy.mainLightShadowmapResolution=p.shadows>=4?4096:p.shadows==3?2048:1024;
            rendererCopy.shadowDistance=shadowReach;
            rendererCopy.shadowCascadeCount=p.shadows>=4?3:p.shadows>=2?2:1;
            rendererCopy.cascade2Split=.312f;
            rendererCopy.cascade3Split=new Vector2(.175f,.452f);
            rendererCopy.cascadeBorder=.16f;
            rendererCopy.fsrOverrideSharpness=true;
            rendererCopy.fsrSharpness=.58f;
            SetScale();
        }
        sun.shadows=p.shadows==0?LightShadows.None:LightShadows.Hard;
        eye.farClipPlane=p.range switch {0=>120,1=>163,2=>196,_=>210};
        field.SetDetail(p.range,p.grass,p.shadows);
        Shader.SetGlobalVector("_PineInk",new Vector4(p.contour*.01f,p.occlusion,
            p.shadows==0?0:p.shafts switch {0=>0,1=>3,2=>5,_=>9},p.rain switch {0=>.38f,1=>.68f,_=>1}));
        Shader.SetGlobalFloat("_PineReflections",p.water switch {0=>0,1=>6,2=>11,_=>16});
        viewSettings.antialiasing=p.aa switch {0=>AntialiasingMode.None,
            1=>AntialiasingMode.FastApproximateAntialiasing,_=>AntialiasingMode.SubpixelMorphologicalAntiAliasing};
        viewSettings.antialiasingQuality=AntialiasingQuality.High;
        // FXAA and SMAA share URP's post path and work with the grading switch off.
        viewSettings.renderPostProcessing=p.effects||p.aa!=0;
        bloom.active=p.effects&&p.glow>0;
        Shader.SetGlobalFloat("_HeldPeak",ToolPeak);
        bloom.threshold.Override(1.34f);
        bloom.clamp.Override(4f);
        bloom.intensity.Override(p.glow*.023f);
        bloom.scatter.Override(.744f);
        bloom.highQualityFiltering.Override(p.bloomQuality==2);
        bloom.downscale.Override(p.bloomQuality==0?BloomDownscaleMode.Quarter:BloomDownscaleMode.Half);
        bloom.maxIterations.Override(4+p.bloomQuality);
        tonemap.active=p.effects&&p.tone!=0;
        tonemap.mode.Override(p.tone switch {2=>TonemappingMode.ACES,1=>TonemappingMode.Neutral,_=>TonemappingMode.None});
        grade.active=balance.active=split.active=p.effects;
        grade.postExposure.Override(p.exposure*.01f);
        grade.contrast.Override(p.contrast);
        grade.saturation.Override(p.saturation);
        balance.temperature.Override(p.warmth);
        split.shadows.Override(new Color(.465f,.498f,.539f));
        split.highlights.Override(new Color(.546f,.514f,.466f));
        split.balance.Override(-14f);
        falloff.active=p.effects&&p.vignette>0;
        falloff.intensity.Override(p.vignette*.01f);
        falloff.smoothness.Override(.485f);
        falloff.color.Override(new Color(.015f,.012f,.026f));
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(.006f*p.grain);
        grain.response.Override(.77f);
        shutter.mode.Override(MotionBlurMode.CameraOnly);
        shutter.quality.Override(MotionBlurQuality.Medium);
        shutter.intensity.Override(.007f*p.blur);
        shutter.clamp.Override(.028f);
        fringe.intensity.Override(p.fringe*.004f);
        bokeh.mode.Override(DepthOfFieldMode.Gaussian);
        bokeh.gaussianStart.Override(27);
        bokeh.gaussianEnd.Override(69);
        bokeh.gaussianMaxRadius.Override(1.23f);
        LensEffects();
    }

    void SetFramePolicy(){
        if(picture==null||Application.isBatchMode)return;
        refreshRate=(float)Screen.currentResolution.refreshRateRatio.value;
        bool title=mode==ScreenMode.Title&&!pictureOpen;
        QualitySettings.vSyncCount=picture.vsync?1:0;
        Application.targetFrameRate=picture.vsync?-1:title&&(picture.fps>60||picture.fps<0)?60:picture.fps;
    }
    void SetScale(){
        if(!rendererCopy)return;
        float value=resolutionBudget.Value*.01f;
        rendererCopy.renderScale=value;
        rendererCopy.upscalingFilter=picture.upscale&&value<.999f?
            UpscalingFilterSelection.FSR:UpscalingFilterSelection.Linear;
    }
    void LensEffects(){
        // Preserve the text on the physical tablet and aiming through a scope.
        bool clear=mode==ScreenMode.Tablet||running&&(me.ThroughScope||me.panel!=Contract.PanelKind.None);
        bool show=picture.effects&&!clear;
        bokeh.active=show&&picture.focus;
        shutter.active=show&&picture.blur>0;
        fringe.active=show&&picture.fringe>0;
        grain.active=show&&picture.grain>0;
    }
    void PictureTick(){
        float delta=Time.unscaledDeltaTime;
        statsTimer+=delta;
        statsCount++;
        if(statsTimer>=.5f){
            frameRate=Mathf.RoundToInt(statsCount/statsTimer);
            statsTimer=0;statsCount=0;
        }
        if(picture.adaptive>0&&locked&&Application.isFocused&&
            resolutionBudget.Sample(delta,picture.Goal(refreshRate),picture.scale))SetScale();
    }
}
