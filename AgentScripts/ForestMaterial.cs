using UnityEngine;
using UnityEditor;

public static class ForestMaterial
{
    // Keep the instanced shader passes in standalone builds even though all
    // terrain and trees are created when the player joins the district.
    public static string Run()
    {
        const string path="Assets/Resources/ForestBatch.mat";
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Woodcut.shader");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new System.Exception("Woodcut not ready");
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){
            m=new Material(shader);
            AssetDatabase.CreateAsset(m,path);
        }
        m.enableInstancing=true;
        m.SetFloat("_Woodland",1);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);
        return "PASS "+m.name+" "+m.enableInstancing+" "+m.GetFloat("_Woodland");
    }
}
