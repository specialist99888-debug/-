using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using UnityEditor.SceneManagement;

public static class Prepare
{
    public static string Run()
    {
        const string path="Assets/Scenes/District17.unity";
        if(!System.IO.File.Exists(path)){
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("PINE & PANIC  17").AddComponent<Shift>();
            if(!EditorSceneManager.SaveScene(s,path))throw new System.Exception("Scene not saved");
        } else EditorSceneManager.OpenScene(path);
        var shift=Object.FindFirstObjectByType<Shift>();
        if(shift&&shift.name!="PINE & PANIC  17"){
            shift.name="PINE & PANIC  17";
            EditorSceneManager.MarkSceneDirty(shift.gameObject.scene);
            if(!EditorSceneManager.SaveScene(shift.gameObject.scene,path))throw new System.Exception("Scene not saved");
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        PlayerSettings.productName="PINE & PANIC";
        PlayerSettings.companyName="Pine District";
        EditorUserBuildSettings.standaloneBuildSubtarget=StandaloneBuildSubtarget.Player;
        PlayerSettings.bundleVersion="0.11.0";
        // Keep the STP compute shaders in Windows builds. The camera gets
        // a runtime copy with the user's own choice in Shift.InitPicture.
        var pc=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        // URP exposes no public setter for the registered upscaler name.
        var serialized=new SerializedObject(pc);
        var binding=serialized.FindProperty("m_IUpscalerName");
        if(binding.stringValue!=PineUpscaler.Id){
            binding.stringValue=PineUpscaler.Id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        if(pc.upscalingFilter!=UpscalingFilterSelection.STP){
            pc.upscalingFilter=UpscalingFilterSelection.STP;
            EditorUtility.SetDirty(pc);
        }
        PlayerSettings.defaultScreenWidth=1600;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.pinedistrict.pinepanic");
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.runInBackground=true;
        PlayerSettings.resizableWindow=true;
        AssetDatabase.SaveAssets();
        return path;
    }
}
