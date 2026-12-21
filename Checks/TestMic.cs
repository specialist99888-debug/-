using System;
using System.Diagnostics;
using System.Threading;
using System.IO;

public static class TestMic {
    static string fake;
    static int checks,loops;
    static double worst;
    static readonly short[] data=new short[320];
    static void Check(bool value,string name){
        if(!value)throw new Exception(name);
        checks++;
    }
    static int Pump(MicPipe pipe,int limit,bool stopAtData=false,bool pulse=true){
        var watch=Stopwatch.StartNew();
        int received=0;
        while(!pipe.Done&&watch.ElapsedMilliseconds<limit){
            var t=Stopwatch.GetTimestamp();
            if(pulse)pipe.Pulse();
            if(pipe.Read(data)){
                Check(data[0]==6300&&data[319]==-6300,"bad or partial PCM");
                received++;
            }
            worst=Math.Max(worst,(Stopwatch.GetTimestamp()-t)*1000.0/Stopwatch.Frequency);
            loops++;
            if(stopAtData&&received>=3)break;
            Thread.Sleep(4);
        }
        return received;
    }
    static void Cancel(MicPipe child){
        child.Cancel();
        Check(!child.Read(data),"stale data after cancel");
        Pump(child,1150);
        Check(child.Done,"process survived cancellation");
    }
    static void Error(string mode,int expected,int n=0){
        var p=new MicPipe(fake,mode);
        int received=Pump(p,4300);
        Check(p.Done&&p.Error==expected,mode+" error "+p.Error+" done="+p.Done);
        Check(received==n,mode+" count "+received);
    }
    static void Main(string[] args){
        fake=Path.GetFullPath(args[0]);
        if(Path.GetFileName(fake)!="ResinMicSynthetic.exe")throw new Exception("Synthetic input only");
        var missing=new MicPipe(fake+".missing","--tone");
        Pump(missing,400);
        Check(missing.Done&&missing.Error==MicPipe.Missing,"missing helper");
        var pick=new MicPipe(fake,"--list",true);
        Pump(pick,1100);
        Check(pick.Done&&pick.Error==0&&pick.Key=="0102030405060708"&&pick.Label=="Test input","select");
        Error("--denied",MicPipe.Denied);
        Error("--truncated",MicPipe.Failure);
        Error("--stall",MicPipe.Timeout);
        Error("--drop",MicPipe.Timeout,6);
        for(int i=0;i<32;i++){
            var rush=new MicPipe(fake,i%2==0?"--stall":"--tone");
            if(i%3==0)Thread.Sleep(10);
            rush.Cancel();
            Check(!rush.Read(data),"cancel leak");
        }
        var active=new MicPipe(fake,"--tone");
        Check(Pump(active,2300,true)>=3,"restart");
        Thread.Sleep(300);active.Pulse();
        int backlog=0;while(active.Read(data))backlog++;
        Check(backlog>0&&backlog<=6,"unbounded backlog");
        Cancel(active);
        var frozen=new MicPipe(fake,"--stall");
        Pump(frozen,130);Cancel(frozen);
        var absent=new MicPipe(fake,"--tone");
        Pump(absent,2050,false,false);
        Check(absent.Done&&absent.Error==MicPipe.Timeout,"suspended game did not close mic");
        var again=new MicPipe(fake,"--tone");
        Check(Pump(again,1100,true)>=3,"second recovery");
        Cancel(again);
        Check(loops>300&&worst<60,"game thread stalled");
        Console.WriteLine("PASS synthetic mic checks={0} game_polls={1} worst_poll_ms={2:F3} max_backlog={3}",checks,loops,worst,backlog);
    }
}
