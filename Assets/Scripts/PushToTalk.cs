using System;
using System.IO;
using UnityEngine;

public sealed partial class CrewVoice
{
    readonly string micPath=Path.Combine(Application.streamingAssetsPath,"ResinMic.exe");
    readonly float[] mono=new float[SpeechCodec.Samples];
    readonly short[] input=new short[SpeechCodec.Samples];
    MicPipe mic,selection;
    string deviceKey=MicPipe.Default,device="По умолчанию Windows";
    float meter,gateUntil,bias,began;
    bool radio,armed,retry,streaming;
    public bool Enabled=>armed;
    public bool Capturing=>streaming;
    public bool Starting=>mic!=null&&!streaming;
    public bool Selecting=>selection!=null;
    public string Device=>Selecting?"Поиск устройств…":device;
    public void Enable(bool value){
        StopCapture();
        retry=false;
        armed=value&&!Application.isBatchMode&&!broken&&!closed;
        if(!broken)Problem="";
        if(!armed&&permitted)PermitEcho(false);
    }
    public void SelectDevice(){
        if(!armed||Selecting||Application.isBatchMode)return;
        StopCapture();retry=false;Problem="";
        selection=new MicPipe(micPath,"--next "+deviceKey,true);
        began=Time.realtimeSinceStartup;
    }
    public void StopCapture(){
        selection?.Cancel();selection=null;
        mic?.Cancel();mic=null;streaming=false;
        Array.Clear(input,0,input.Length);
        Array.Clear(mono,0,mono.Length);
        Array.Clear(encoded,0,encoded.Length);codec.Dispose();
        meter=began=gateUntil=bias=0;
    }
    void CaptureError(int cause){
        StopCapture();retry=true;
        if(permitted)PermitEcho(false);
        Problem=cause switch{
            MicPipe.Missing=>"Нет ResinMic.exe. Распакуйте весь архив.",
            MicPipe.Denied=>"Разрешите микрофон для игр в Windows.",
            MicPipe.Unavailable=>"Микрофон не найден. Смените устройство.",
            MicPipe.Timeout=>"Микрофон не ответил. Нажмите ещё раз.",
            _=>"Нет сигнала. Смените микрофон в Esc."
        };
    }
    void Capture(bool controls,float now){
        if(!armed||broken){if(mic!=null||Selecting)StopCapture();return;}
        if(Selecting){
            selection.Pulse();
            if(selection.Done){
                if(selection.Error!=0){CaptureError(selection.Error);return;}
                deviceKey=selection.Key;
                string name=selection.Label;
                device=deviceKey==MicPipe.Default?"По умолчанию Windows":name.Length>25?name.Substring(0,24)+"…":name;
                selection=null;
            }else if(now-began>3.5f)CaptureError(MicPipe.Timeout);
            return;
        }
        bool wide=controls&&Input.GetKey(KeyCode.C);
        Held(wide||controls&&Input.GetKey(KeyCode.V),wide,now);
    }
    void Held(bool down,bool wide,float now){
        if(!down){if(mic!=null)StopCapture();retry=false;return;}
        if(retry)return;
        // Never forward the tail of proximity speech over the long-range radio.
        if(mic!=null&&radio!=wide)StopCapture();
        if(mic==null){
            radio=wide;began=now;Problem="";
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
            if(Application.isBatchMode){
                if(string.IsNullOrEmpty(probeMic))return;
                mic=new MicPipe(probeMic,probeMode);
            }else
#endif
            mic=new MicPipe(micPath,"--capture "+deviceKey);
        }
        mic.Pulse();
        if(mic.Error!=0||mic.Done){CaptureError(mic.Error);return;}
        // Bound catch-up work, even after a slow render frame.
        for(int frame=0;frame<4&&mic.Read(input);frame++){
            streaming=true;began=now;
            float peak=0;
            for(int j=0;j<mono.Length;j++){
                float value=input[j]*(1f/32768);
                bias+=(value-bias)*.012f;
                float sample=Mathf.Clamp((value-bias)*1.3f,-.97f,.97f);
                mono[j]=sample;peak=Mathf.Max(peak,Mathf.Abs(sample));
            }
            Array.Clear(input,0,input.Length);
            meter=Mathf.Max(meter*.78f,Mathf.Clamp01(peak*4));
            if(peak>.011f)gateUntil=now+.2f;
            SendFrame(mono,radio,now<=gateUntil);
            Array.Clear(mono,0,mono.Length);
        }
        if(now-began>3.5f)CaptureError(MicPipe.Timeout);
    }
}
