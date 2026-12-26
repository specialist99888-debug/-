using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

// No Unity APIs, COM calls, pipe waits, process management or blocking locks
// on the game thread. One instance belongs to one press or one device query.
internal sealed class MicPipe
{
    internal const string Default="0000000000000000";
    internal const int Unavailable=11,Denied=12,Failure=13,Timeout=14,Missing=15;
    const int Bytes=640,Capacity=6;
    static readonly object deviceGate=new object();
    readonly byte[] pcm=new byte[Bytes*Capacity];
    readonly string executable,arguments;
    readonly bool query;
    readonly Stopwatch clock=Stopwatch.StartNew();
    int head,size;
    volatile bool stopped,done;
    volatile int beat,progress,error;
    string key,label;
    internal int Error=>error;
    internal bool Done=>done;
    internal string Key=>key;
    internal string Label=>label;

    internal MicPipe(string path,string arg,bool select=false){
        executable=path;arguments=arg;query=select;
        ThreadPool.QueueUserWorkItem(Run);
    }
    int Now=>(int)clock.ElapsedMilliseconds;
    internal void Pulse(){beat=Now;}
    internal void Cancel(){stopped=true;}
    internal bool Read(short[] result){
        if(stopped||error!=0||!Monitor.TryEnter(pcm))return false;
        try{
            if(size==0)return false;
            Buffer.BlockCopy(pcm,head*Bytes,result,0,Bytes);
            Array.Clear(pcm,head*Bytes,Bytes);
            head=(head+1)%Capacity;size--;
            return true;
        }finally{Monitor.Exit(pcm);}
    }
    void Write(byte[] frame){
        lock(pcm){
            if(stopped)return;
            if(size==Capacity){head=(head+1)%Capacity;size--;}
            Buffer.BlockCopy(frame,0,pcm,((head+size)%Capacity)*Bytes,Bytes);
            size++;
        }
    }
    static void Signal(Process process,byte code){
        var input=process.StandardInput.BaseStream;
        input.WriteByte(code);input.Flush();
    }
    void Receive(Stream stream){
        var data=new byte[query?1040:Bytes];
        try{
            int offset=0;
            while(!stopped){
                int n=stream.Read(data,offset,data.Length-offset);
                if(n==0)break;
                offset+=n;
                if(offset!=data.Length)continue;
                if(query)break;
                progress=Now;
                Write(data);offset=0;
                Array.Clear(data,0,data.Length);
            }
            if(query&&offset>=16&&offset<data.Length){
                string id=Encoding.ASCII.GetString(data,0,16);
                foreach(char ch in id)if("0123456789abcdef".IndexOf(ch)<0)return;
                key=id;
                label=Encoding.UTF8.GetString(data,16,offset-16).Replace('\n',' ').Replace('\r',' ').Replace('<','‹').Replace('>','›').Trim();
            }
        }finally{Array.Clear(data,0,data.Length);}
    }
    void Run(object unused){
        bool acquired=false;
        try{
            while(!stopped&&!acquired&&Now<3100)acquired=Monitor.TryEnter(deviceGate,25);
            if(stopped)return;
            if(!acquired||Now-beat>900){error=Timeout;return;}
            if(!File.Exists(executable)){error=Missing;return;}
            using(var child=new Process()){
                child.StartInfo=new ProcessStartInfo(executable,arguments){
                    UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                    RedirectStandardInput=true,RedirectStandardOutput=true
                };
                if(!child.Start()){error=Failure;return;}
                try{
                    if(stopped||Now-beat>900){error=Timeout;return;}
                    progress=Now;
                    Signal(child,(byte)'!');
                    // A blocked Read or a wedged COM call cannot prevent the
                    // controller from terminating this press's own process.
                    var reader=new Thread(()=>{
                        try{Receive(child.StandardOutput.BaseStream);}
                        catch(Exception){if(!stopped)error=Failure;}
                    }){IsBackground=true,Name="Resin microphone input"};
                    reader.Start();
                    int sent=Now;
                    while(!child.WaitForExit(12)){
                        if(stopped||error!=0)break;
                        int t=Now;
                        if(t-beat>900||t-progress>3000){error=Timeout;break;}
                        if(t-sent>=200){
                            try{Signal(child,(byte)'+');}catch(IOException){break;}
                            sent=t;
                        }
                    }
                    if(!child.HasExited){
                        try{child.StandardInput.Close();}catch(IOException){}
                        if(!child.WaitForExit(170))child.Kill();
                    }
                    if(!child.WaitForExit(400)||!reader.Join(350)){error=Timeout;return;}
                    if(stopped||error!=0)return;
                    int status=child.ExitCode;
                    if(status==0&&query&&key!=null)return;
                    error=status>=Unavailable&&status<=Timeout?status:Failure;
                }finally{
                    if(!child.HasExited)child.Kill();
                }
            }
        }catch(Exception){if(!stopped&&error==0)error=Failure;}
        finally{
            lock(pcm){Array.Clear(pcm,0,pcm.Length);size=0;}
            if(acquired)Monitor.Exit(deviceGate);
            done=true;
        }
    }
}
