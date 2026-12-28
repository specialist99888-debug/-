#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using System.IO;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;
using V=UnityEngine.Vector3;

// Offscreen route for comparing release builds. No frame cap, capture or
// network traffic during sampling. The GPU drains before each scene change.
public sealed partial class Shift
{
    RenderTexture benchTarget;
    ProfilerRecorder batches,vertices;
    int warmup,measureCount,renderCount;
    double previous;
    struct Sample { public double time,work;public long allocations,batches,vertices; }
    Sample[] routeSamples;
    string benchMode;
    int simulated,snapshots;
    int dataBytes;
    float nextPacket;
    void GroupStart(){
        snapshots=dataBytes=0;nextPacket=0;
        var heading=Quaternion.Euler(0,yaw,0);
        for(int i=1;i<simulated;i++){
            game.Add(i,"Смена "+i);
            var p=game.crew[i];
            p.shellGun=p.longGun=true;
            var spot=District.Ground(me.p+heading*new V((i-3)*1.69f,0,6+Mathf.Abs(i-3)*1.35f))+.2f*up;
            bodies[i].enabled=false;bodies[i].transform.position=p.p=spot;bodies[i].enabled=true;
        }
        Physics.SyncTransforms();
    }
    void GroupStep(){
        const float dt=1/60f;
        game.InputFor(0,0,0,yaw,pitch,false,me.tool,Contract.ActionId.None);
        for(int i=1;i<simulated;i++){
            float phase=viewFrame*.031f+i*.65f;
            game.InputFor(i,Mathf.Sin(phase)*.36f,.42f*Mathf.Cos(phase),yaw+180+Mathf.Cos(phase)*22,4f*Mathf.Sin(phase),
                false,i%4,Contract.ActionId.None);
        }
        game.Step(dt);
        if(!game.live)throw new Exception("Party simulation ended");
        if(simulated>1&&viewFrame*dt>=nextPacket){
            dataBytes+=game.Snapshot().Length;
            nextPacket+=.04f;snapshots++;
        }
    }

    static double ClockMs()=>Stopwatch.GetTimestamp()*(1000d/Stopwatch.Frequency);
    void CountFrames(ScriptableRenderContext _,Camera target){if(target==eye)renderCount++;}
    void PrepareBench(){
        int width=int.Parse(Option("-shotWidth")),height=int.Parse(Option("-shotHeight"));
        if(int.TryParse(Option("-party"),out int count))simulated=Mathf.Clamp(count,0,N);
        measureCount=Mathf.Clamp(int.Parse(Option("-samples")),60,2000);
        warmup=68;
        benchMode=Option("-benchMode");
        routeSamples=new Sample[measureCount];
        bool legacy=Option("-benchBuffer")=="ldr";
        benchTarget=new RenderTexture(width,height,24,legacy?RenderTextureFormat.ARGB32:TestFormat,
            legacy?RenderTextureReadWrite.sRGB:RenderTextureReadWrite.Linear);
        UnityEngine.Debug.Log("BUFFER "+benchTarget.format);
        benchTarget.Create();
        // Windows batch mode has no swap chain. Submit exactly one real URP
        // render to a persistent target on each step on both D3D11 and D3D12.
        eye.enabled=false;
        eye.targetTexture=benchTarget;
        eye.aspect=(float)width/height;
        QualitySettings.vSyncCount=0; Application.targetFrameRate=-1;
        batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        vertices=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        RenderPipelineManager.endCameraRendering+=CountFrames;
    }
    void BenchTick(){
        if(viewIndex>=viewRows.Length){
            if(viewFrame++==0){
                batches.Dispose();vertices.Dispose();
                RenderPipelineManager.endCameraRendering-=CountFrames;
                eye.targetTexture=null;benchTarget.Release();Destroy(benchTarget);
                UnityEngine.Debug.Log("VIEW DONE "+viewIndex);Application.Quit(0);
            }
            return;
        }
        if(viewFrame==0){
            if(simulated>0&&running)Home();
            ViewSetup(viewRows[viewIndex]);
            if(simulated>0)GroupStart();
            renderCount=0;
            if(benchMode=="plain")eye.transform.Find("Контур").gameObject.SetActive(false);
            if(benchMode=="unlit")sun.shadows=LightShadows.None;
            if(benchMode=="raw")viewSettings.renderPostProcessing=false;
        }
        int index=viewFrame-warmup;
        double now=ClockMs();
        if(index>0)routeSamples[index-1].time=now-previous;
        if(index==measureCount){
            if(gpu.Retry||gpu.Vendor&&gpu.Completed<(viewIndex+1)*viewFrame)
                throw new Exception("Missing temporal submissions "+gpu.Completed);
            if(renderCount!=viewFrame)throw new Exception("Offscreen frames missing: "+renderCount);
            EndSample();
            viewIndex++;viewFrame=0;
            return;
        }
        previous=now;
        long allocated=GC.GetAllocatedBytesForCurrentThread();
        if(viewName.StartsWith("Trail",StringComparison.Ordinal)&&index>=0){
            // Deliberately fast, identical traversal across 48 m forest cells.
            V pos=District.Ground(new V(-61-.28f*index,0,78+.19f*index))+up*.04f;
            me.p=bodies[0].transform.position=pos;
            game.map.PhysicsNear(game.crew);
            yaw=me.yaw=-56+Mathf.Sin(index*.045f)*24;
            me.speed=5;
        }
        if(simulated>0)GroupStep();
        RenderWorld(.016667f);
        if(index>=0){
            routeSamples[index].work=ClockMs()-now;
            routeSamples[index].allocations=GC.GetAllocatedBytesForCurrentThread()-allocated;
            routeSamples[index].batches=batches.Valid?batches.LastValue:0;
            routeSamples[index].vertices=vertices.Valid?vertices.LastValue:0;
        }
        eye.Render();
        viewFrame++;
    }
    void EndSample(){
        // Force completion outside the measured interval and reject empty frames.
        var old=RenderTexture.active;
        var image=RenderTexture.GetTemporary(benchTarget.width,benchTarget.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        CopyForDisplay(benchTarget,image);RenderTexture.active=image;
        var pixels=new Texture2D(48,48,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(benchTarget.width/2-24,benchTarget.height/2-24,48,48),0,0,false);
        double light=0;
        foreach(byte b in pixels.GetRawTextureData<byte>())light+=b;
        Destroy(pixels);RenderTexture.active=old;RenderTexture.ReleaseTemporary(image);
        if(light<1)throw new Exception("Empty camera render");
        double sum=0,cpu=0,bytes=0,draw=0,tris=0;int stalls=0;
        var frames=new double[measureCount];var costs=new double[measureCount];
        for(int i=0;i<measureCount;i++){
            Sample s=routeSamples[i];frames[i]=s.time;costs[i]=s.work;
            sum+=s.time;cpu+=s.work;bytes+=s.allocations;draw+=s.batches;tris+=s.vertices;
            if(s.time>25)stalls++;
        }
        Array.Sort(frames);Array.Sort(costs);
        int n=measureCount;
        int Rank(float p)=>Mathf.Clamp(Mathf.CeilToInt(n*p)-1,0,n-1);
        string line=FormattableString.Invariant($"BENCH {viewName} n={n} fps={1000*n/sum:F1} med={frames[Rank(.5f)]:F2} p95={frames[Rank(.95f)]:F2} p99={frames[Rank(.99f)]:F2} max={frames[n-1]:F2} over25={stalls} cpu={cpu/n:F2} cpu99={costs[Rank(.99f)]:F2} gc={bytes/n:F0} calls={draw/n:F0} tris={tris/n:F0} brightness={light/6912:F1}");
        if(simulated>0)line+=$" party={simulated} packets={snapshots} bytes={dataBytes/Math.Max(1,snapshots)}";
        UnityEngine.Debug.Log(line);
        using var output=new StreamWriter(Path.Combine(viewOutput,viewName+".csv"));
        output.WriteLine("frame,ms,world,bytes,draws,triangles");
        for(int i=0;i<n;i++){
            var s=routeSamples[i];
            output.WriteLine(FormattableString.Invariant($"{i},{s.time:F4},{s.work:F4},{s.allocations},{s.batches},{s.vertices}"));
        }
    }
}
#endif
