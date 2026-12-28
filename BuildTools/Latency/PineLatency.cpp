// Windows x64, Unity's own graphics device only. No driver installation,
// presentation hooks, global profiles, process inspection or frame injection.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <dxgi1_6.h>
#include <d3d11.h>
#include <d3d12.h>
#include <mutex>
#pragma warning(push, 0)
#include "IUnityInterface.h"
#include "IUnityGraphics.h"
#include "IUnityGraphicsD3D11.h"
#include "IUnityGraphicsD3D12.h"
#include "ffx_antilag2_dx11.h"
#include "ffx_antilag2_dx12.h"
#include "nvapi.h"
#pragma warning(pop)

namespace {
    enum class Backend { None=0, Radeon11=1, Radeon12=2, GeForce=3 };
    std::mutex guard;
    IUnityInterfaces* api=nullptr;
    IUnityGraphics* graphics=nullptr;
    IUnknown* device=nullptr;
    Backend active=Backend::None;
    int mode=0;
    AMD::AntiLag2DX11::Context dx11{};
    AMD::AntiLag2DX12::Context dx12{};

    bool SetNV(int next){
        NV_SET_SLEEP_MODE_PARAMS set{};
        set.version=NV_SET_SLEEP_MODE_PARAMS_VER;
        set.bLowLatencyMode=next!=0;
        set.bLowLatencyBoost=next==2;
        // Let the driver use its own scheduling. Unity's actual Present
        // timestamps are not observable here. Never fabricate latency markers.
        return NvAPI_D3D_SetSleepMode(device,&set)==NVAPI_OK;
    }

    bool Step(int next){
        bool success=false;
        switch(active){
        case Backend::Radeon11:
            success=AMD::AntiLag2DX11::Update(&dx11,next!=0,0)==S_OK;
            break;
        case Backend::Radeon12:
            success=AMD::AntiLag2DX12::Update(&dx12,next!=0,0)==S_OK;
            break;
        case Backend::GeForce:
            if(mode!=next&&!SetNV(next))return false;
            mode=next;
            success=next==0||NvAPI_D3D_Sleep(device)==NVAPI_OK;
            break;
        default:return false;
        }
        if(success)mode=next;
        return success;
    }

    void Clear(){
        if(mode)Step(0);
        if(active==Backend::Radeon11)AMD::AntiLag2DX11::DeInitialize(&dx11);
        if(active==Backend::Radeon12)AMD::AntiLag2DX12::DeInitialize(&dx12);
        if(active==Backend::GeForce)NvAPI_Unload();
        dx11={};dx12={};
        if(device){device->Release();device=nullptr;}
        mode=0;active=Backend::None;
    }
    void UNITY_INTERFACE_API OnGraphics(UnityGfxDeviceEventType event){
        if(event==kUnityGfxDeviceEventShutdown||event==kUnityGfxDeviceEventBeforeReset){
            std::lock_guard<std::mutex> lock(guard);
            Clear();
        }
    }
}

extern "C" {
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginLoad(IUnityInterfaces* unity){
        api=unity;
        graphics=api->Get<IUnityGraphics>();
        if(graphics)graphics->RegisterDeviceEventCallback(OnGraphics);
    }
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginUnload(){
        if(graphics)graphics->UnregisterDeviceEventCallback(OnGraphics);
        std::lock_guard<std::mutex> lock(guard);
        Clear();graphics=nullptr;api=nullptr;
    }

    __declspec(dllexport) int __cdecl PineBegin(int vendor){
        std::lock_guard<std::mutex> lock(guard);
        if(active!=Backend::None)return static_cast<int>(active);
        if(!graphics||!api||!(vendor==0x1002||vendor==0x10de))return 0;
        IUnknown* unityDevice=nullptr;
        ID3D12Device* d12=nullptr;
        auto backend=graphics->GetRenderer();
        if(backend==kUnityGfxRendererD3D12){
            auto* p=api->Get<IUnityGraphicsD3D12v7>();
            if(p)unityDevice=d12=p->GetDevice();
        }else if(backend==kUnityGfxRendererD3D11){
            auto* p=api->Get<IUnityGraphicsD3D11>();
            if(p)unityDevice=p->GetDevice();
        }
        if(!unityDevice)return 0;
        if(vendor==0x1002){
            if(d12){
                if(AMD::AntiLag2DX12::Initialize(&dx12,d12)==S_OK)active=Backend::Radeon12;
            }else if(AMD::AntiLag2DX11::Initialize(&dx11)==S_OK)active=Backend::Radeon11;
        }else if(NvAPI_Initialize()==NVAPI_OK){
            NV_GET_SLEEP_STATUS_PARAMS status{};
            status.version=NV_GET_SLEEP_STATUS_PARAMS_VER;
            if(NvAPI_D3D_GetSleepStatus(unityDevice,&status)==NVAPI_OK)active=Backend::GeForce;
            else NvAPI_Unload();
        }
        if(active!=Backend::None){device=unityDevice;device->AddRef();}
        return static_cast<int>(active);
    }
    __declspec(dllexport) int __cdecl PineBeforeInput(int next){
        std::lock_guard<std::mutex> lock(guard);
        if(next<0||next>2)return 0;
        if(Step(next))return 1;
        Clear();return 0;
    }
    __declspec(dllexport) void __cdecl PineEnd(){
        std::lock_guard<std::mutex> lock(guard);
        Clear();
    }
}
