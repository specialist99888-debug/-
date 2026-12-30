using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class ProbeBuild
{
    // One-use standalone build. The release does not compile the test driver.
    public static string Run()
    {
        if(!Application.isBatchMode||EditorApplication.isPlaying||BuildPipeline.isBuildingPlayer)throw new System.Exception("Only in an idle batch editor");
        File.WriteAllText("Logs/ProbeBuild.txt","Queued");
        EditorApplication.delayCall+=Build;
        return "Queued test driver";
    }
    static void Build()
    {
        try {
            EditorUserBuildSettings.standaloneBuildSubtarget=StandaloneBuildSubtarget.Player;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{"Assets/Scenes/District17.unity"},target=BuildTarget.StandaloneWindows64,
                subtarget=(int)StandaloneBuildSubtarget.Player,
                locationPathName="Builds/NetProbe/PinePanicProbe.exe",
                extraScriptingDefines=new[]{"RESIN_TEST_DRIVER"},options=BuildOptions.None});
            var info=report.summary;
            File.WriteAllText("Logs/ProbeBuild.txt",info.result+" "+info.totalErrors+" errors, "+info.totalWarnings+" warnings, "+info.totalSize+" bytes");
        }catch(System.Exception e){File.WriteAllText("Logs/ProbeBuild.txt",e.ToString());}
    }
}
