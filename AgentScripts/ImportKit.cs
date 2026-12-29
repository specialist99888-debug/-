using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Editor only. Repack the two original illustration sheets in HUD symbol order.
// A small footer outside every UV cell holds the solid UI swatch.
public static class ImportKit {
    const int Side=192, Footer=12;
    static void Sheet(Texture2D atlas,string name,int offset,int[] rows,int[,] cols){
        var cuts=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try {
            if(!cuts.LoadImage(File.ReadAllBytes("BuildTools/Art/"+name+".png"))||
                cuts.width!=1254||cuts.height!=1254)throw new IOException(name);
            var pixels=cuts.GetPixels32();
            for(int j=0;j<16;j++){
                int r=j/4,c=j%4;
                int x0=cols[r,c],x1=cols[r,c+1],y0=cuts.height-rows[r+1],y1=cuts.height-rows[r];
                int l=x1,b=y1,h=y0,w=x0;
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*cuts.width+x].a>=64){
                    l=Math.Min(l,x);w=Math.Max(w,x);b=Math.Min(b,y);h=Math.Max(h,y);
                }
                if(w-l<60||h-b<60)throw new IOException(name+" empty icon "+j);
                float rate=Math.Max(w-l+1,h-b+1)/(Side-10f);
                int n=j+offset;
                for(int y=2;y<Side-2;y++)for(int x=2;x<Side-2;x++){
                    float a=(x+.5f-Side*.5f)*rate+(l+w+1)*.5f;
                    float t=(y+.5f-Side*.5f)*rate+(b+h+1)*.5f;
                    if(a<x0+.5f||a>=x1-.5f||t<y0+.5f||t>=y1-.5f)continue;
                    atlas.SetPixel(n%8*Side+x,Footer+(3-n/8)*Side+y,cuts.GetPixelBilinear(a/cuts.width,t/cuts.height));
                }
            }
        }finally{UnityEngine.Object.DestroyImmediate(cuts);}
    }
    public static string Run(){
        string file="Assets/Resources/ForestTools.png";
        var atlas=new Texture2D(Side*8,Side*4+Footer,TextureFormat.RGBA32,false);
        try{
            atlas.SetPixels32(new Color32[atlas.width*atlas.height]);
            Sheet(atlas,"Equipment",0,new[]{0,314,626,944,1254},new[,]{
                {0,308,630,944,1254},{0,321,639,949,1254},{0,309,630,959,1254},{0,325,627,947,1254}});
            Sheet(atlas,"Supplies",16,new[]{0,315,617,931,1254},new[,]{
                {0,333,619,949,1254},{0,332,629,948,1254},{0,324,617,906,1254},{0,320,593,944,1254}});
            for(int y=0;y<Footer-2;y++)for(int x=0;x<10;x++)atlas.SetPixel(x,y,Color.white);
            atlas.Apply();
            File.WriteAllBytes(file,atlas.EncodeToPNG());
        }finally{UnityEngine.Object.DestroyImmediate(atlas);}
        AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(file);
        imp.mipmapEnabled=false;imp.sRGBTexture=true;imp.alphaIsTransparency=true;
        imp.npotScale=TextureImporterNPOTScale.None;
        imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        Texture2D tex=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        if(!tex||tex.width!=Side*8||tex.height!=Side*4+Footer)throw new Exception("HUD sheet");
        return tex.name+" "+tex.width+"x"+tex.height+" "+tex.format;
    }
}
