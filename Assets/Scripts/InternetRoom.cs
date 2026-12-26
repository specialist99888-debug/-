using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

// One helper per session. The room code is supplied on stdin and never placed
// in the command line, log, PlayerPrefs or the service's public room name.
internal sealed class InternetRoom : IDisposable
{
    readonly string executable;
    readonly ushort hosting;
    readonly byte[] request;
    volatile bool cancelled;
    volatile int exitCode;
    volatile int bound;
    internal ushort Port=>(ushort)bound;
    internal bool Failed=>exitCode!=0;
    internal string Failure=>exitCode switch{
        11=>"Сервис комнат недоступен. Попробуйте ещё раз или выберите LAN.",
        12=>"Комната не найдена. Проверьте код и версию у ведущего.",
        13=>"Прямой UDP недоступен. Попробуйте Radmin или ретранслятор.",
        14=>"Нет ResinOnline.exe. Распакуйте весь архив игры.",
        _=>"Не удалось открыть интернет-комнату. Попробуйте LAN или сервер."
    };
    public InternetRoom(string folder,ushort port,string code){
        executable=Path.Combine(folder,"ResinOnline.exe");
        hosting=port;
        request=Encoding.ASCII.GetBytes((port==0?"JOIN 0 ":"HOST "+port+" ")+code+"\n");
        ThreadPool.QueueUserWorkItem(Run);
    }
    void Read(StreamReader reader){
        try{
            while(!cancelled){
                string line=reader.ReadLine();if(line==null)return;
                if(line=="RETRY 0"){bound=0;continue;}
                if(line.StartsWith("READY ",StringComparison.Ordinal)&&ushort.TryParse(line.Substring(6),out var port)&&port>=1024&&(hosting==0||port==hosting))bound=port;
            }
        }catch(Exception){if(!cancelled)exitCode=11;}
    }
    void Run(object unused){
        try{
            if(cancelled)return;
            if(!File.Exists(executable)){exitCode=14;return;}
            using var child=new Process{StartInfo=new ProcessStartInfo(executable,"--pipe"){
                UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                RedirectStandardInput=true,RedirectStandardOutput=true
            }};
            if(!child.Start()){exitCode=14;return;}
            try{
                if(cancelled)return;
                var stream=child.StandardInput.BaseStream;
                stream.Write(request,0,request.Length);stream.Flush();
                Array.Clear(request,0,request.Length);
                var reader=new Thread(()=>Read(child.StandardOutput)){IsBackground=true,Name="Resin room events"};
                reader.Start();
                while(!child.WaitForExit(60)&&!cancelled&&!Failed){}
                if(!child.HasExited){
                    child.StandardInput.Close();
                    if(!child.WaitForExit(750))child.Kill();
                }
                if(!child.WaitForExit(500)){exitCode=11;return;}
                reader.Join(300);
                if(!cancelled)exitCode=child.ExitCode==0?11:child.ExitCode;
            }finally{
                if(!child.HasExited)child.Kill();
            }
        }catch(Exception){if(!cancelled)exitCode=15;}
        finally{Array.Clear(request,0,request.Length);bound=0;}
    }
    public void Dispose(){cancelled=true;}
}
