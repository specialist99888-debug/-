using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class WorldBuild
{
    public static string Windows()=>Queue(false);
    public static string Linux()=>Queue(true);
    static string Queue(bool linux){
        if(!Application.isBatchMode||EditorApplication.isPlaying||BuildPipeline.isBuildingPlayer)throw new System.Exception("Only in an idle batch editor");
        File.WriteAllText("Logs/WorldBuild.txt","Queued");
        EditorApplication.delayCall+=()=>Build(linux);
        return "Queued dedicated worker";
    }
    static void Build(bool linux){
        // Unity remembers Server as the default after a worker build.
        var previous=EditorUserBuildSettings.standaloneBuildSubtarget;
        try {
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{"Assets/Scenes/District17.unity"},target=linux?BuildTarget.StandaloneLinux64:BuildTarget.StandaloneWindows64,
                subtarget=(int)StandaloneBuildSubtarget.Server,
                locationPathName=linux?"Builds/WorldLinux/PineWorld.x86_64":"Builds/WorldWindows/PineWorld.exe",
                extraScriptingDefines=new[]{"PINE_WORKER"},options=BuildOptions.CompressWithLz4HC});
            var info=report.summary;
            File.WriteAllText("Logs/WorldBuild.txt",info.result+" "+info.totalErrors+" errors, "+info.totalWarnings+" warnings, "+info.totalSize+" bytes");
        }catch(System.Exception e){File.WriteAllText("Logs/WorldBuild.txt",e.ToString());}
        finally{EditorUserBuildSettings.standaloneBuildSubtarget=previous;}
    }
}
