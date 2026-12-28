using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
using AMD=UnityEngine.AMD;
using NV=UnityEngine.NVIDIA;
#endif

public enum PineFilter { Linear, FSR1, FSR2, DLSS, STP }

// Local to this player's adapter. A settings file may come from another PC.
// Never infer that a particular GPU supports DLSS just from the vendor name.
public sealed class PineGPU
{
    // Never serialise hardware or borrow the host's card in multiplayer.
    public string Name=>string.IsNullOrWhiteSpace(SystemInfo.graphicsDeviceName)||Api==GraphicsDeviceType.Null
        ?"Видеокарта не определена":SystemInfo.graphicsDeviceName;
    public string Memory=>SystemInfo.graphicsMemorySize>0?SystemInfo.graphicsMemorySize+" МБ":"";
    public readonly GraphicsDeviceType Api=SystemInfo.graphicsDeviceType;
    public bool Spatial{get;private set;}
    public bool Fsr{get;private set;}
    public bool Dlss{get;private set;}
    public bool Stp{get;private set;}
    public PineFilter Active{get;private set;}
    public int Quality{get;private set;}
    public int Sharpness{get;private set;}
    public int Completed{get;internal set;}
    public bool Temporal=>Active>=PineFilter.FSR2;
    public bool Vendor=>Active==PineFilter.FSR2||Active==PineFilter.DLSS;
    public bool Retry{get;private set;}
    public bool CanQueue=>Api==GraphicsDeviceType.Direct3D11||Api==GraphicsDeviceType.Direct3D12||Api==GraphicsDeviceType.Vulkan;
    public Vector2Int Input{get;private set;}
    public Vector2Int Output{get;private set;}
    public int CameraId{get;private set;}
    int initialQueue;
    bool oneFrame,queueChanged;
    public readonly PinePacing Pacing=new();
    public const int Native=4;
    // Each DLSS performance level has its own mask. Library and driver
    // versions may expose different models, including no manual override.
    readonly int[] masks=new int[Native+1];
    readonly bool[] levels=new bool[Native+1];
    public int Model{get;private set;}
    public bool CanDLAA=>Dlss&&levels[Native];
    public bool AllowsQuality(int value)=>Active!=PineFilter.DLSS||levels[value];
    public bool AllowsModel(int model)=>model==0||Active==PineFilter.DLSS&&ValidModel(model,masks[Quality]);
    public static bool ValidModel(int model,int mask)=>model>0&&(model&(model-1))==0&&(model&mask)!=0;
    public static int[] Models(int mask){
        var items=new System.Collections.Generic.List<int>{0};
        for(int i=1;i>0;i<<=1)if(ValidModel(i,mask))items.Add(i);
        return items.ToArray();
    }
    public int[] CurrentModels()=>Models(masks[Quality]);
    public static string ModelName(int value){
#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
        if(value>0){
            string suffix=((NV.DLSSPreset)value).ToString().Replace("Preset_","");
            return "Профиль "+suffix;
        }
#endif
        return "Авто";
    }
    public int QualityFor(PineFilter mode,int requested)=>mode==PineFilter.DLSS&&!levels[requested]?0:requested;


    public static bool Supports(PineFilter filter,bool spatial,bool fsr,bool dlss,bool stp)=>filter switch {
        PineFilter.Linear=>true,PineFilter.FSR1=>spatial,PineFilter.FSR2=>fsr,PineFilter.DLSS=>dlss,
        PineFilter.STP=>stp,_=>false
    };
    public bool Supports(PineFilter filter)=>Supports(filter,Spatial,Fsr,Dlss,Stp);
    public static PineFilter Choose(PineFilter request,bool spatial,bool fsr,bool dlss,bool stp){
        if(Supports(request,spatial,fsr,dlss,stp))return request;
        // A missing library, an adapter switch or old drivers must never give
        // a black screen. Stick to a single-frame filter with manual scale.
        return spatial?PineFilter.FSR1:PineFilter.Linear;
    }
    public static float Ratio(int level)=>level switch {1=>1/1.7f,2=>.5f,3=>1/3f,Native=>1,_=>2/3f};

#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
    internal readonly PineHistory history=new();
    internal static NV.DLSSQuality DLSSMode(int level)=>level switch {
        1=>NV.DLSSQuality.Balanced,2=>NV.DLSSQuality.MaximumPerformance,3=>NV.DLSSQuality.UltraPerformance,
        Native=>NV.DLSSQuality.DLAA,_=>NV.DLSSQuality.MaximumQuality
    };
    static AMD.FSR2Quality FSRMode(int level)=>level switch {
        1=>AMD.FSR2Quality.Balanced,2=>AMD.FSR2Quality.Performance,3=>AMD.FSR2Quality.UltraPerformance,
        _=>AMD.FSR2Quality.Quality
    };
    static bool Size(PineFilter method,int preset,Vector2Int output,out Vector2Int input){
        input=output;
        if(method==PineFilter.FSR2){
            if(preset!=Native){
                AMD.GraphicsDevice.device.GetRenderResolutionFromQualityMode(FSRMode(preset),
                    (uint)output.x,(uint)output.y,out uint w,out uint h);
                input=new((int)w,(int)h);
            }
        }else{
            NV.GraphicsDevice.device.GetOptimalSettings((uint)output.x,(uint)output.y,DLSSMode(preset),out var optimal);
            input=new((int)optimal.outRenderWidth,(int)optimal.outRenderHeight);
        }
        return input.x>0&&input.y>0&&input.x<=output.x&&input.y<=output.y&&
            (preset!=Native||input==output);
    }
    void Detect(){
        Vector2Int output=new(1920,1080);
        if(Api==GraphicsDeviceType.Direct3D12){
            try{
                if(AMD.AMDUnityPlugin.IsLoaded()&&
                    (AMD.GraphicsDevice.device??AMD.GraphicsDevice.CreateGraphicsDevice())!=null)
                    Fsr=Size(PineFilter.FSR2,0,output,out _);
            }catch(Exception e){Debug.LogWarning("FSR 2 / "+e.Message);}
        }
        if((Api==GraphicsDeviceType.Direct3D12||Api==GraphicsDeviceType.Direct3D11)&&
            SystemInfo.graphicsDeviceVendorID==0x10de){
            try{
                if(!NV.NVUnityPlugin.IsLoaded())return;
                var device=NV.GraphicsDevice.device??NV.GraphicsDevice.CreateGraphicsDevice();
                if(device==null||!device.IsFeatureAvailable(NV.GraphicsDeviceFeature.DLSS))return;
                for(int i=0;i<=Native;i++){
                    var level=DLSSMode(i);
                    try{
                        levels[i]=Size(PineFilter.DLSS,i,output,out _);
                        if(levels[i])masks[i]=(int)NV.GraphicsDevice.GetAvailableDLSSPresetsForQuality(level);
                    }catch(Exception e){Debug.LogWarning("DLSS preset / "+level+" / "+e.Message);}
                }
                Dlss=levels[0];
            }catch(Exception e){Debug.LogWarning("DLSS / "+e.Message);}
        }
    }
    internal Vector2Int Negotiate(Vector2Int output){
        if(Output==output&&Input.x>0)return Input;
        if(output.x<16||output.y<16)return output;
        try{
            if(Size(Active,Quality,output,out Vector2Int input)){
                Input=input;Output=output;
                return input;
            }
            Failed("unsupported image size");
        }catch(Exception e){Failed(e.Message);}
        return output;
    }
#endif
    public void Start(UniversalRenderPipelineAsset asset,Camera eye){
        CameraId=eye.GetInstanceID();
#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
        PineUpscaler.Install(this);
#endif
        if(Api==GraphicsDeviceType.Null)return;
        Pacing.Start(Api);
        Spatial=FSRUtils.IsSupported();
        Stp=STP.IsSupported();
#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
        if(SystemInfo.supportsComputeShaders&&SystemInfo.supportsMotionVectors){
            if(asset.upscalerName==PineUpscaler.Id)Detect();
        }
#endif
        Debug.Log($"GPU {Name} {Api} FSR1={Spatial} FSR2={Fsr} DLSS={Dlss} STP={Stp}");
    }
    public void Apply(PictureOptions p){
        var next=Choose(p.filter,Spatial,Fsr,Dlss,Stp);
        int quality=QualityFor(next,p.precision);
        int model=next==PineFilter.DLSS&&ValidModel(p.dlssPreset,masks[quality])?p.dlssPreset:0;
        if(next!=Active||Quality!=quality||Model!=model||Retry){
            Reset();Input=Output=default;
        }
        Active=next;Quality=quality;Model=model;Sharpness=p.sharpness;
        Retry=false;
        Pacing.Select(p.latency);
        oneFrame=p.latency==1;
    }
    // DX12 has no swap chain in batch mode. Writing maxQueuedFrames before
    // presentation is ready can fault inside the native player, even if the
    // value hasn't changed. Leave the driver's default untouched at startup.
    public void PresentQueue(){
        if(oneFrame==queueChanged||!CanQueue||Application.isBatchMode||Application.isEditor||
            !Application.isFocused||Time.renderedFrameCount<2||Screen.width<=1||Screen.height<=1)return;
        if(oneFrame)initialQueue=QualitySettings.maxQueuedFrames;
        int desired=oneFrame?1:initialQueue;
        if(QualitySettings.maxQueuedFrames!=desired)QualitySettings.maxQueuedFrames=desired;
        queueChanged=oneFrame;
    }
    public void Failed(string reason){
        if(Retry)return;
        Debug.LogWarning("GPU "+Active+" / "+reason+" / using single-frame scaling");
        if(Active==PineFilter.DLSS)Dlss=false;
        if(Active==PineFilter.FSR2)Fsr=false;
        Retry=true;
    }
    void Reset(){
#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
        history.Release();
#endif
    }
    public void Dispose(){
        Pacing.Dispose();
        Reset();
#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN && ENABLE_AMD && ENABLE_NVIDIA
        PineUpscaler.Uninstall(this);
#endif
    }
}
