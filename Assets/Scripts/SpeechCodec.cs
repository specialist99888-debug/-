using System;
using System.Runtime.InteropServices;

// Each voice datagram carries one 20 ms, 16 kHz, mono Opus frame.
// No audio enters a file, PlayerPrefs or the regular world snapshots.
public sealed class SpeechCodec : IDisposable
{
    const string Library="opus";
    public const int Rate=16000, Samples=320, Max=152;
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr opus_encoder_create(int rate,int channels,int application,out int error);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr opus_decoder_create(int rate,int channels,out int error);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern int opus_encode_float(IntPtr encoder,float[] samples,int count,[Out]byte[] destination,int capacity);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern int opus_decode_float(IntPtr decoder,byte[] source,int size,[Out]float[] output,int count,int fec);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void opus_encoder_destroy(IntPtr encoder);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]static extern void opus_decoder_destroy(IntPtr decoder);
    IntPtr encoder,decoder;
    readonly byte[] coding=new byte[Max];
    public int Encode(float[] mono,byte[] target){
        if(mono==null||mono.Length!=Samples||target==null||target.Length<Max)return 0;
        if(encoder==IntPtr.Zero){
            encoder=opus_encoder_create(Rate,1,2048,out int err);
            if(err!=0||encoder==IntPtr.Zero)throw new InvalidOperationException("Opus encoder "+err);
        }
        int bytes=opus_encode_float(encoder,mono,Samples,target,Max);
        return Math.Max(0,bytes);
    }
    public bool Decode(byte[] packet,int skip,float[] mono){
        if(mono==null||mono.Length!=Samples)return false;
        int count=packet==null?0:packet.Length-skip;
        if(skip<0||packet!=null&&(count<1||count>Max))return false;
        if(decoder==IntPtr.Zero){
            decoder=opus_decoder_create(Rate,1,out int err);
            if(err!=0||decoder==IntPtr.Zero)throw new InvalidOperationException("Opus decoder "+err);
        }
        if(packet!=null)Buffer.BlockCopy(packet,skip,coding,0,count);
        int n=opus_decode_float(decoder,packet==null?null:coding,count,mono,Samples,0);
        Array.Clear(coding,0,count);
        return n==Samples;
    }
    public void Dispose(){
        if(encoder!=IntPtr.Zero)opus_encoder_destroy(encoder);
        if(decoder!=IntPtr.Zero)opus_decoder_destroy(decoder);
        decoder=encoder=IntPtr.Zero;
    }
}

// Read by the audio thread. No allocations or calls into the engine in Read.
// A short queue absorbs network jitter. Stalls drop stale audio instead of adding latency.
public sealed class SpeechQueue
{
    const int Frame=SpeechCodec.Samples, Capacity=Frame*12;
    readonly float[] queue=new float[Capacity];
    int first,available;
    double phase;
    float last,filtered,dc;
    bool started;
    public void Write(float[] signal){
        lock(queue){
            if(available>Capacity-Frame){
                Drop(available-Frame*4);phase=0;
            }
            int next=(first+available)%Capacity;
            int part=Math.Min(Frame,Capacity-next);
            Array.Copy(signal,0,queue,next,part);
            if(part<Frame)Array.Copy(signal,part,queue,0,Frame-part);
            available+=Frame;
        }
    }
    void Drop(int n){
        n=Math.Min(n,available);
        for(int i=0;i<n;i++)queue[(first+i)%Capacity]=0;
        first=(first+n)%Capacity;available-=n;
    }
    public void Clear(){
        lock(queue){
            first=available=0;phase=last=filtered=dc=0;started=false;
            Array.Clear(queue,0,Capacity);
        }
    }
    public void Read(float[] result,int channels,int rate,bool radio,bool echo){
        if(rate<=0||channels<=0||!System.Threading.Monitor.TryEnter(queue)){
            Array.Clear(result,0,result.Length);return;
        }
        try{
            double step=(double)SpeechCodec.Rate/rate*(echo?.952:1);
            if(!started&&available>=Frame*3)started=true;
            if(available>Frame*7)step*=1.025;
            for(int i=0;i<result.Length;i+=channels){
                if(available<2)started=false;
                if(!started)last*=.97f;
                else{
                    float a=queue[first],b=queue[(first+1)%Capacity];
                    float v=a+(b-a)*(float)phase;
                    phase+=step;
                    int advance=(int)phase;
                    if(advance!=0){Drop(advance);phase-=advance;}
                    if(radio){
                        dc+=.044f*(v-dc);filtered+=.39f*((v-dc)-filtered);
                        v=filtered*1.25f;
                    }else if(echo){
                        filtered+=.265f*(v-filtered);v=filtered;
                    }
                    last=v;
                }
                for(int c=0;c<channels;c++)result[i+c]=last;
            }
        }finally{System.Threading.Monitor.Exit(queue);}
    }
}
