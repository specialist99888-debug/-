using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class ImportBadge {
    // All icon sizes are reduced directly from the master. Weight colour by
    // coverage so that a partly transparent fringe never turns into a dark halo.
    static byte[] Scale(Color32[] src,int pitch,int size){
        var result=new Color32[size*size];
        float f=pitch/(float)size;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float l=x*f,b=y*f,r=(x+1)*f,t=(y+1)*f;
            float a=0,red=0,green=0,blue=0;
            for(int j=(int)b;j<t&&j<pitch;j++)for(int i=(int)l;i<r&&i<pitch;i++){
                var c=src[i+j*pitch];
                float w=(Math.Min(i+1,r)-Math.Max(i,l))*(Math.Min(j+1,t)-Math.Max(j,b))*c.a;
                red+=c.r*w;green+=c.g*w;blue+=c.b*w;a+=w;
            }
            if(a>0)result[y*size+x]=new Color32((byte)Math.Round(red/a),(byte)Math.Round(green/a),
                (byte)Math.Round(blue/a),(byte)Math.Round(a/(f*f)));
        }
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
        try{tex.SetPixels32(result);tex.Apply();return tex.EncodeToPNG();}
        finally{UnityEngine.Object.DestroyImmediate(tex);}
    }
    static void Ico(Color32[] pixels,int width){
        int[] sizes={256,128,96,64,48,40,32,24,20,16};
        byte[][] data=sizes.Select(s=>Scale(pixels,width,s)).ToArray();
        using var ico=new BinaryWriter(File.Create("BuildTools/Art/NightWatch.ico"));
        ico.Write((ushort)0);ico.Write((ushort)1);ico.Write((ushort)data.Length);
        int start=6+16*data.Length;
        for(int i=0;i<data.Length;i++){
            int n=sizes[i]%256;
            ico.Write((byte)n);ico.Write((byte)n);ico.Write((ushort)0);
            ico.Write((ushort)1);ico.Write((ushort)32);
            ico.Write(data[i].Length);ico.Write(start);
            start+=data[i].Length;
        }
        foreach(var bytes in data)ico.Write(bytes);
    }
    public static string Run(){
        if(EditorApplication.isPlaying||BuildPipeline.isBuildingPlayer)throw new Exception("Stop play first");
        const string dest="Assets/Resources/NightWatch.png";
        var src=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try{
            if(!src.LoadImage(File.ReadAllBytes("BuildTools/Art/NightWatch.png"))||src.width!=src.height)throw new IOException("Missing master");
            var pixels=src.GetPixels32();
            if(pixels[0].a!=0||pixels[(pixels.Length+src.width)/2].a<230)throw new IOException("Expected a masked emblem");
            Ico(pixels,src.width);
            File.WriteAllBytes(dest,Scale(pixels,src.width,1024));
        } finally {UnityEngine.Object.DestroyImmediate(src);}
        AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(dest);
        imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;
        imp.alphaIsTransparency=true;imp.mipmapEnabled=true;imp.sRGBTexture=true;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        var badge=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
        if(!badge||badge.width!=1024)throw new IOException("Import failed");
        string result="";
        foreach(var target in new[]{NamedBuildTarget.Unknown,NamedBuildTarget.Standalone}){
            var sizes=PlayerSettings.GetIconSizes(target,IconKind.Any);
            if(sizes.Length==0)continue;
            PlayerSettings.SetIcons(target,Enumerable.Repeat(badge,sizes.Length).ToArray(),IconKind.Any);
            var saved=PlayerSettings.GetIcons(target,IconKind.Any);
            if(saved.Length==0||saved.Any(icon=>icon!=badge))throw new Exception("Missing build icon");
            result+=" "+target.TargetName+" "+string.Join(",",sizes);
        }
        if(result.Length==0)throw new Exception("No Windows icon slots");
        AssetDatabase.SaveAssets();
        return "PASS badge:"+result;
    }
}
