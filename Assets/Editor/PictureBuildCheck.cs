using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine.Rendering.Universal;

// Opening the quality preview can make URP 17 cache the temporary camera
// pipeline in CoreBuildData. After Play mode the clone no longer exists.
// Refresh stale build data before CorePreprocessBuild (+50) does stripping.
internal sealed class PictureBuildCheck : IPreprocessBuildWithReport
{
    public int callbackOrder => int.MinValue + 40;
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.StandaloneWindows64) return;
        var data = CoreBuildData.instance;
        if (data.renderPipelineAssets.Exists(asset => !asset || !EditorUtility.IsPersistent(asset)))
        {
            data.Dispose();
            data = CoreBuildData.instance;
        }
        var desktop = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if (!desktop || !data.renderPipelineAssets.Contains(desktop) ||
            desktop.upscalingFilter != UpscalingFilterSelection.STP)
            throw new BuildFailedException("Missing desktop URP profile or STP resources. Run Prepare.Run before building.");
    }
}
