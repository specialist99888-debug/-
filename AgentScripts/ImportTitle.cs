using UnityEditor;
using UnityEngine;
public static class ImportTitle {
    public static string Run(){
        if(EditorApplication.isPlaying||BuildPipeline.isBuildingPlayer)throw new System.Exception("Stop play first");
        const string dest="Assets/Resources/PineTitle.png";
        AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(dest);
        imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;
        imp.alphaIsTransparency=true;imp.mipmapEnabled=true;imp.sRGBTexture=true;
        imp.npotScale=TextureImporterNPOTScale.None;
        imp.textureCompression=TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        var logo=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
        if(!logo||logo.width!=1536||logo.height!=1024||!imp.DoesSourceTextureHaveAlpha())
            throw new System.Exception("Missing title or wrong shape");
        return "PASS logo "+logo.width+"x"+logo.height+" "+logo.format;
    }
}
