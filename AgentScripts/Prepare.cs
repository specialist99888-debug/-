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
            new GameObject("Чёрная смола • Участок 17").AddComponent<Shift>();
            if(!EditorSceneManager.SaveScene(s,path))throw new System.Exception("Scene not saved");
        } else EditorSceneManager.OpenScene(path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        PlayerSettings.productName="Black Resin";
        PlayerSettings.companyName="Pine District";
        PlayerSettings.bundleVersion="0.4.1";
        PlayerSettings.defaultScreenWidth=1600;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.pinedistrict.blackresin");
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.runInBackground=true;
        PlayerSettings.resizableWindow=true;
        AssetDatabase.SaveAssets();
        return path;
    }
}
