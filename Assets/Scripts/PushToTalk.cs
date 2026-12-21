using System;
using UnityEngine;

public sealed partial class CrewVoice
{
    AudioClip mic;
    string device;
    readonly float[] mono=new float[SpeechCodec.Samples];
    float[] input;
    float meter,began,gateUntil,smooth,bias;
    int offset,chunk;
    bool radio,armed,retry;
    public bool Enabled=>armed;
    public bool Capturing=>mic;
    public string Device=>device??"Выбор устройства";
    public void Enable(bool value){
        StopCapture();
        armed=false;
        if(!value){PermitEcho(false);return;}
        if(Application.isBatchMode||broken)return;
        SelectDevice(false);
    }
    public void SelectDevice(bool cycle=true){
        if(Application.isBatchMode)return;
        StopCapture();retry=false;
        var devices=Microphone.devices;
        if(devices.Length==0){device=null;armed=false;if(permitted)PermitEcho(false);Problem="Микрофон не найден. Проверьте доступ в Windows.";return;}
        int index=Array.IndexOf(devices,device);
        device=devices[index<0?0:cycle?(index+1)%devices.Length:index];
        armed=true;Problem="";
    }
    public void StopCapture(){
        if(mic){
            Microphone.End(device);
            UnityEngine.Object.Destroy(mic);mic=null;
        }
        if(input!=null)Array.Clear(input,0,input.Length);
        Array.Clear(mono,0,mono.Length);
        Array.Clear(encoded,0,encoded.Length);codec.Dispose();
        meter=began=gateUntil=smooth=bias=0;offset=0;
    }
    void StartCapture(float now){
        try{
            Microphone.GetDeviceCaps(device,out int low,out int high);
            int frequency=high>0?Mathf.Clamp(SpeechCodec.Rate,Math.Max(1,low),high):SpeechCodec.Rate;
            mic=Microphone.Start(device,true,1,frequency);
            if(!mic)throw new InvalidOperationException();
            chunk=mic.frequency/50;
            if(chunk<80||mic.channels<=0)throw new InvalidOperationException();
            int size=chunk*mic.channels;
            if(input?.Length!=size)input=new float[size];
            began=now;offset=0;Problem="";
        }catch(Exception){CaptureError();}
    }
    void CaptureError(){
        StopCapture();retry=true;if(permitted)PermitEcho(false);
        Problem="Нет сигнала. Выберите микрофон и проверьте доступ в Windows.";
    }
    void Capture(bool controls,float now){
        if(!armed||broken||!controls){if(mic)StopCapture();return;}
        bool wide=Input.GetKey(KeyCode.C);
        if(!wide&&!Input.GetKey(KeyCode.V)){
            if(mic)StopCapture();retry=false;return;
        }
        if(mic&&radio!=wide)StopCapture();
        radio=wide;
        if(!mic&&!retry)StartCapture(now);
        if(!mic)return;
        int cursor=Microphone.GetPosition(device);
        if(cursor<0||now-began>1&&!Microphone.IsRecording(device)){CaptureError();return;}
        int available=(cursor-offset+mic.samples)%mic.samples;
        if(available>chunk*6){
            offset=(cursor+mic.samples-chunk*3)%mic.samples;available=3*chunk;
        }
        while(available>=chunk){
            if(!mic.GetData(input,offset)){CaptureError();return;}
            offset=(offset+chunk)%mic.samples;available-=chunk;
            int channels=mic.channels,k=0;
            float peak=0;
            for(int j=0;j<mono.Length;j++){
                int end=(j+1)*chunk/mono.Length;
                while(k<end){
                    float v=0;
                    for(int c=0;c<channels;c++)v+=input[k*channels+c];
                    v/=channels;k++;
                    bias+=(v-bias)*.012f;
                    smooth+=(v-bias-smooth)*Mathf.Min(1,640f/chunk);
                }
                float sample=Mathf.Clamp(smooth*1.3f,-.97f,.97f);
                mono[j]=sample;peak=Mathf.Max(peak,Mathf.Abs(sample));
            }
            meter=Mathf.Max(meter*.78f,Mathf.Clamp01(peak*4));
            if(peak>.011f)gateUntil=now+.2f;
            SendFrame(mono,radio,now<=gateUntil);
        }
    }
}
