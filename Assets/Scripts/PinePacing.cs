using System;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;
using System.Runtime.InteropServices;

// Per-game low-latency control. The legacy Input Manager reads the keyboard
// and mouse in EarlyUpdate, before MonoBehaviour.Update. Do the driver wait
// immediately before that read, once per frame and only while focused.
public sealed class PinePacing
{
    const string Library="PineLatency";
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern int PineBegin(int vendor);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern int PineBeforeInput(int mode);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void PineEnd();

    public int Backend{get;private set;}
    public int Calls{get;private set;}
    public bool Radeon=>Backend==1||Backend==2;
    public bool Nvidia=>Backend==3;
    public string Name=>Radeon?"AMD Anti-Lag 2":Nvidia?"NVIDIA Low Latency":"";
    public bool Supports(int option)=>option==0||option==1||option==2&&Radeon||option==3&&Nvidia||option==4&&Nvidia;
    public int Effective(int option)=>Supports(option)?option:0;
    int requested,live,last=-1;
    bool installed;
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
    internal bool hiddenTest{get;set;}
#endif

    public void Start(GraphicsDeviceType api){
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(api!=GraphicsDeviceType.Direct3D11&&api!=GraphicsDeviceType.Direct3D12)return;
        if(SystemInfo.graphicsDeviceVendorID!=0x1002&&SystemInfo.graphicsDeviceVendorID!=0x10de)return;
        try{
            Backend=PineBegin(SystemInfo.graphicsDeviceVendorID);
            if(Backend==0)return;
            var loop=PlayerLoop.GetCurrentPlayerLoop();
            if(!Edit(ref loop,BeforeInput)){PineEnd();Backend=0;return;}
            PlayerLoop.SetPlayerLoop(loop);
            installed=true;
            Debug.Log($"PACING {Name} api={api} backend={Backend}");
        }catch(Exception e){
            Debug.LogWarning("Pacing unavailable / "+e.Message);
            Backend=0;
        }
#endif
    }
    // Preserve the rest of the player loop, including changes by FishNet.
    static bool Edit(ref PlayerLoopSystem parent,PlayerLoopSystem.UpdateFunction update){
        var children=parent.subSystemList;
        if(children==null)return false;
        for(int i=0;i<children.Length;i++){
            if(children[i].type==typeof(PinePacing)){
                if(update!=null)return false;
                var fewer=new PlayerLoopSystem[children.Length-1];
                Array.Copy(children,fewer,i);
                Array.Copy(children,i+1,fewer,i,fewer.Length-i);
                parent.subSystemList=fewer;
                return true;
            }
            if(update!=null&&children[i].type==typeof(EarlyUpdate.UpdateInputManager)){
                var more=new PlayerLoopSystem[children.Length+1];
                Array.Copy(children,more,i);
                more[i]=new PlayerLoopSystem{type=typeof(PinePacing),updateDelegate=update};
                Array.Copy(children,i,more,i+1,children.Length-i);
                parent.subSystemList=more;
                return true;
            }
            if(Edit(ref children[i],update))return true;
        }
        return false;
    }
    public void Select(int mode){
        requested=Effective(mode) switch {2 or 3=>1,4=>2,_=>0};
    }
    void BeforeInput(){
        if(Backend==0||last==Time.frameCount)return;
        last=Time.frameCount;
        int desired=Application.isFocused&&!Application.isBatchMode?requested:0;
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(Application.isBatchMode&&hiddenTest)desired=requested;
#endif
        if(desired==0&&live==0)return;
        if(PineBeforeInput(desired)==0){
            Debug.LogWarning("Pacing unavailable / "+Name+" / disabled");
            Backend=0;requested=live=0;return;
        }
        live=desired;
        if(live!=0)Calls++;
    }
    public void Dispose(){
        if(!installed)return;
        installed=false;requested=0;
        var loop=PlayerLoop.GetCurrentPlayerLoop();
        if(Edit(ref loop,null))PlayerLoop.SetPlayerLoop(loop);
        PineEnd();Backend=0;
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(Calls!=0)Debug.Log("PACING complete calls="+Calls);
#endif
    }
}
