using UnityEngine;
using UnityEditor;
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
        PlayerSettings.bundleVersion="0.5.0";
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
