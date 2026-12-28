#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Scripting;
using AMD=UnityEngine.AMD;
using NV=UnityEngine.NVIDIA;

// URP 17.3 creates every registered upscaler at pipeline construction, even
// on a headless server. Only probe the current adapter and open a feature
// when the player actually selects it. No changes to the package cache.
[Preserve]
public sealed class PineUpscaler:AbstractUpscaler
{
    public const string Id="Pine Reconstruction";
    static PineGPU owner;
    static bool restoreAMD,restoreNV;
    static readonly ProfilingSampler cost=new(Id);
    Vector2 jitter;
    int phases=8;

    [Preserve] public PineUpscaler(){}
    internal static void Install(PineGPU session){
        if(owner==null){
            var registry=UpscalerRegistry.s_RegisteredUpscalers;
            restoreAMD=registry.Remove(typeof(FSR2IUpscaler));
            restoreNV=registry.Remove(typeof(DLSSIUpscaler));
            UpscalerRegistry.Register<PineUpscaler>(Id);
        }
        owner=session;
    }
    internal static void Uninstall(PineGPU session){
        if(owner!=session)return;
        owner=null;
        UpscalerRegistry.s_RegisteredUpscalers.Remove(typeof(PineUpscaler));
        if(restoreAMD)UpscalerRegistry.Register<FSR2IUpscaler,FSR2Options>(FSR2IUpscaler.UPSCALER_NAME);
        if(restoreNV)UpscalerRegistry.Register<DLSSIUpscaler,DLSSOptions>(DLSSIUpscaler.UPSCALER_NAME);
    }
    public override string GetName()=>Id;
    public override bool IsTemporalUpscaler()=>true;
    public override void NegotiatePreUpscaleResolution(ref Vector2Int input,Vector2Int output){
        if(owner==null||!owner.Vendor||owner.Retry)return;
        input=owner.Negotiate(output);
        float ratio=output.x/(float)Mathf.Max(1,input.x);
        phases=Mathf.Clamp((int)(8*ratio*ratio),8,128);
    }
    public override void CalculateJitter(int frameIndex,out Vector2 offset,out bool allowScaling){
        int n=(frameIndex&int.MaxValue)%phases+1;
        allowScaling=false;
        jitter=offset=new Vector2(HaltonSequence.Get(n,2)-.5f,HaltonSequence.Get(n,3)-.5f);
    }

    internal sealed class Frame
    {
        public TextureHandle source,target,depth,motion;
        public PineGPU gpu;
        public Vector2Int input,output;
        public Vector2 mv,jitter;
        public float near,far,fov,dt;
        public bool hdr,inverted,reset,flip;
    }
    public override void RecordRenderGraph(RenderGraph graph,ContextContainer frameData){
        if(owner==null||!owner.Vendor||owner.Retry)return;
        var io=frameData.Get<UpscalingIO>();
        if(io.cameraInstanceID!=owner.CameraId||io.postUpscaleResolution.x<16||io.postUpscaleResolution.y<16)return;
        if(!io.cameraDepth.IsValid()||!io.motionVectorColor.IsValid()||!io.cameraColor.IsValid()){
            owner.Failed("missing depth or motion");return;
        }
        var size=io.preUpscaleResolution;
        if(size.x<1||size.y<1||size.x>io.postUpscaleResolution.x||size.y>io.postUpscaleResolution.y){
            owner.Failed("invalid render size");return;
        }
        // Use a known UAV format even when the game camera resolves to a
        // packed HDR buffer. HUD and display grade run at full resolution.
        var desc=new TextureDesc(io.postUpscaleResolution.x,io.postUpscaleResolution.y){
            format=GraphicsFormat.R16G16B16A16_SFloat,
            filterMode=FilterMode.Bilinear,enableRandomWrite=true,name="_PineReconstructed"
        };
        var target=graph.CreateTexture(desc);
        using(var b=graph.AddUnsafePass<Frame>(Id,out var p,cost)){
            p.source=io.cameraColor;p.depth=io.cameraDepth;p.motion=io.motionVectorColor;p.target=target;
            b.UseTexture(p.source);b.UseTexture(p.depth);b.UseTexture(p.motion);b.UseTexture(target,AccessFlags.Write);
            p.gpu=owner;p.input=size;p.output=io.postUpscaleResolution;
            p.jitter=jitter;p.inverted=io.invertedDepth;p.hdr=io.hdrInput;p.flip=io.flippedY;
            float sign=io.motionVectorDirection==UpscalingIO.MotionVectorDirection.PreviousFrameToCurrentFrame?-1:1;
            p.mv=sign*(io.motionVectorDomain==UpscalingIO.MotionVectorDomain.NDC?(Vector2)io.motionVectorTextureSize:Vector2.one);
            p.near=io.nearClipPlane;p.far=io.farClipPlane;p.fov=io.fieldOfViewDegrees;
            p.dt=Mathf.Clamp(io.deltaTime*1000f,.25f,200);
            p.reset=io.resetHistory;
            b.SetRenderFunc(static (Frame data,UnsafeGraphContext ctx)=>{
                var cmd=CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
                try{data.gpu.history.Submit(data,cmd);}
                catch(Exception e){
                    data.gpu.Failed(e.Message);
                    cmd.Blit((Texture)data.source,(RenderTexture)data.target);
                }
            });
        }
        io.cameraColor=target;
    }
}

// One context for the player's eye. Both internal and display size form
// the key. A 50% -> 100% switch must never write outside the old history.
internal sealed class PineHistory
{
    AMD.FSR2Context amd;
    NV.DLSSContext nv;
    Vector2Int input,output;
    bool hdr;
    float lastFov;
    int lastFrame;
    public void Release(){
        if(amd==null&&nv==null)return;
        var cmd=CommandBufferPool.Get("Pine release history");
        try{Drop(cmd);Graphics.ExecuteCommandBuffer(cmd);}
        finally{CommandBufferPool.Release(cmd);}
    }
    void Drop(CommandBuffer cmd){
        if(amd!=null){AMD.GraphicsDevice.device.DestroyFeature(cmd,amd);amd=null;}
        if(nv!=null){NV.GraphicsDevice.device.DestroyFeature(cmd,nv);nv=null;}
    }
    public void Submit(PineUpscaler.Frame p,CommandBuffer cmd){
        bool fsr=p.gpu.Active==PineFilter.FSR2;
        bool first=(fsr?amd==null:nv==null)||input!=p.input||output!=p.output||hdr!=p.hdr;
        if(first){
            Drop(cmd);input=p.input;output=p.output;hdr=p.hdr;
            if(fsr)CreateFSR(cmd,p.inverted);
            else CreateDLSS(cmd,p.inverted,p.gpu.Quality,(NV.DLSSPreset)p.gpu.Model);
        }
        bool reset=first||p.reset||Mathf.Abs(lastFov-p.fov)>9||Time.frameCount-lastFrame>1;
        lastFov=p.fov;lastFrame=Time.frameCount;
        if(fsr){
            if(amd==null)throw new InvalidOperationException("FSR 2 creation failed");
            amd.executeData=new AMD.FSR2CommandExecutionData{
                renderSizeWidth=(uint)input.x,renderSizeHeight=(uint)input.y,
                enableSharpening=p.gpu.Sharpness>0?1:0,sharpness=p.gpu.Sharpness*.01f,
                jitterOffsetX=p.jitter.x,jitterOffsetY=p.jitter.y,
                MVScaleX=p.mv.x,MVScaleY=p.mv.y,preExposure=1,frameTimeDelta=p.dt,
                cameraNear=p.near,cameraFar=p.far,cameraFovAngleVertical=Mathf.Deg2Rad*p.fov,
                reset=reset?1:0
            };
            AMD.GraphicsDevice.device.ExecuteFSR2(cmd,amd,new AMD.FSR2TextureTable{
                colorInput=p.source,depth=p.depth,motionVectors=p.motion,colorOutput=p.target
            });
        }else{
            if(nv==null)throw new InvalidOperationException("DLSS creation failed");
            nv.executeData=new NV.DLSSCommandExecutionData{
                subrectWidth=(uint)input.x,subrectHeight=(uint)input.y,
                mvScaleX=p.mv.x,mvScaleY=p.mv.y,jitterOffsetX=p.jitter.x,jitterOffsetY=p.jitter.y,
                preExposure=1,invertYAxis=p.flip?1u:0u,reset=reset?1:0
            };
            NV.GraphicsDevice.device.ExecuteDLSS(cmd,nv,new NV.DLSSTextureTable{
                colorInput=p.source,depth=p.depth,motionVectors=p.motion,colorOutput=p.target
            });
        }
        p.gpu.Completed++;
        if(first)Debug.Log($"UPSCALE {p.gpu.Active} preset={p.gpu.Quality} {input.x}x{input.y} -> {output.x}x{output.y} hdr={hdr}");
    }
    void CreateFSR(CommandBuffer cmd,bool inverted){
        var config=new AMD.FSR2CommandInitializationData{
            maxRenderSizeWidth=(uint)input.x,maxRenderSizeHeight=(uint)input.y,
            displaySizeWidth=(uint)output.x,displaySizeHeight=(uint)output.y
        };
        config.SetFlag(AMD.FfxFsr2InitializationFlags.EnableHighDynamicRange,hdr);
        config.SetFlag(AMD.FfxFsr2InitializationFlags.DepthInverted,inverted);
        config.SetFlag(AMD.FfxFsr2InitializationFlags.EnableDisplayResolutionMotionVectors,input==output);
        amd=AMD.GraphicsDevice.device.CreateFeature(cmd,config);
    }
    void CreateDLSS(CommandBuffer cmd,bool inverted,int quality,NV.DLSSPreset preset){
        var config=new NV.DLSSCommandInitializationData{
            inputRTWidth=(uint)input.x,inputRTHeight=(uint)input.y,
            outputRTWidth=(uint)output.x,outputRTHeight=(uint)output.y,
            quality=PineGPU.DLSSMode(quality)
        };
        switch(quality){
            case 1:config.presetBalancedMode=preset;break;
            case 2:config.presetPerformanceMode=preset;break;
            case 3:config.presetUltraPerformanceMode=preset;break;
            case PineGPU.Native:config.presetDlaaMode=preset;break;
            default:config.presetQualityMode=preset;break;
        }
        config.SetFlag(NV.DLSSFeatureFlags.IsHDR,hdr);
        config.SetFlag(NV.DLSSFeatureFlags.DepthInverted,inverted);
        config.SetFlag(NV.DLSSFeatureFlags.MVLowRes,true);
        nv=NV.GraphicsDevice.device.CreateFeature(cmd,config);
    }
}
#endif
