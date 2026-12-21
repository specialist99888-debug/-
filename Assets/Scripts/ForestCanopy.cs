using UnityEngine;
using V=UnityEngine.Vector2;

public sealed partial class ResinField
{
    // One mipmapped branch texture shared by all firs. Alpha follows the
    // individual sprays and needles, red holds shade and green the light tips.
    static Texture2D needles;
    static void PrepareCanopy()
    {
        if(!needles){
            const int w=256,h=384;
            needles=new Texture2D(w,h,TextureFormat.RGBA32,true,true){
                name="Пихтовая ветвь",wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,anisoLevel=2,hideFlags=HideFlags.HideAndDontSave};
            var px=new Color32[w*h];var rnd=new System.Random(13751);
            float U(float min,float max)=>min+(float)rnd.NextDouble()*(max-min);
            void Stroke(V a,V b,float diameter,byte tone,byte edge){
                float extent=(b-a).magnitude;
                int count=Mathf.Max(1,Mathf.CeilToInt(extent*1.5f));
                for(int i=0;i<=count;i++){
                    float t=i/(float)count;
                    V mid=V.Lerp(a,b,t);
                    float r=Mathf.Max(.72f,diameter*(1-.82f*t));
                    int x0=Mathf.Max(1,(int)(mid.x-r)),x1=Mathf.Min(w-2,(int)(mid.x+r));
                    int y0=Mathf.Max(0,(int)(mid.y-r)),y1=Mathf.Min(h-2,(int)(mid.y+r));
                    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                        float v=(x-mid.x)*(x-mid.x)+(y-mid.y)*(y-mid.y);
                        if(v<r*r)px[y*w+x]=new Color32(tone,edge,0,255);
                    }
                }
            }
            V Stem(float t)=>new(128+Mathf.Sin(t*6.7f)*6,t*377);
            for(int j=0;j<20;j++)Stroke(Stem(j*.05f),Stem((j+1)*.05f),6-j*.21f,70,0);
            for(int row=0;row<25;row++)for(int side=-1;side<=1;side+=2){
                float t=.015f+row*.0382f+U(0,.026f);
                V a=Stem(t);
                float len=(1-t)*U(.68f,1.16f);
                V tip=a+new V(side*len*101,Mathf.Min(150*len+16,(1-t)*366)*U(.59f,.99f));
                V mid=V.Lerp(a,tip,.46f)+new V(side*U(2,7),-8);
                byte dark=(byte)U(70,174);
                Stroke(a,mid,6.3f,dark,0);Stroke(mid,tip,4,dark,25);
                for(int k=0;k<12;k++){
                    float f=k/12f;
                    V root=f<.46f?V.Lerp(a,mid,f/.46f):V.Lerp(mid,tip,(f-.46f)/.54f);
                    V sprig=root+new V(side*(k%2==0?U(4,32):U(-11,6)),U(13,49))*Mathf.Sqrt(1-t);
                    byte tint=(byte)U(121,242);
                    Stroke(root,sprig,U(2,6),tint,(byte)(70*f));
                    for(int n=0;n<6;n++){
                        V bud=V.Lerp(root,sprig,n/6f);
                        var end=bud+new V(U(-10,10),U(4,19))*(1-.61f*t);
                        Stroke(bud,end,U(.91f,2.4f),tint,(byte)U(32,169));
                    }
                }
            }
            needles.SetPixels32(px);needles.Apply(true,true);
        }
        Shader.SetGlobalTexture("_FirNeedles",needles);
    }
}
