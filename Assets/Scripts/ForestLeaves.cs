using UnityEngine;
using V=UnityEngine.Vector2;

public sealed partial class ResinField
{
    static Texture2D leaves;
    static void PrepareLeaves(){
        if(!leaves){
            const int w=256,h=320;
            leaves=new Texture2D(w,h,TextureFormat.RGBA32,true,true){
                name="Ветка с мелкой листвой",wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,anisoLevel=2,hideFlags=HideFlags.HideAndDontSave};
            var px=new Color32[w*h];var r=new System.Random(147751);
            float F(float a,float b)=>a+(float)r.NextDouble()*(b-a);
            void Paint(V a,V b,float width,float pigment,bool leaf){
                V along=(b-a).normalized;
                V side=new(-along.y,along.x);
                float length=V.Distance(a,b);
                for(float s=0;s<length;s+=.71f){
                    float t=s/length;
                    V mid=a+along*s;
                    float radius=leaf?.62f+width*(1.12f-.22f*t)*Mathf.Sin(t*3.141593f):width*(1-.64f*t);
                    for(float u=-radius;u<radius;u+=.73f){
                        V at=mid+side*u;
                        int x=(int)at.x,y=(int)at.y;
                        if(x<1||y<0||x>w-2||y>h-2)continue;
                        float vein=Mathf.Abs(u)<.93f?.31f:0;
                        float tone=leaf?pigment+(u<0?.12f:-.066f)+vein:.29f;
                        px[y*w+x]=new Color32((byte)(Mathf.Clamp01(tone)*255),(byte)(leaf?t*84:0),0,255);
                    }
                }
            }
            V stem(float p)=>new(128+Mathf.Sin(p*7)*4,302*p);
            Paint(stem(0),stem(.481f),4,.2f,false);Paint(stem(.481f),stem(1),2,.2f,false);
            for(int j=0;j<21;j++){
                float level=.079f+j*.042f;
                V foot=stem(level);
                V end=foot+new V((j%2==0?1:-1)*F(67,106)*Mathf.Sin((level+.146f)*2.75f),F(31,83)*(1-level*.66f));
                Paint(foot,end,2,.32f,false);
                int n=r.Next(10,18);
                for(int k=0;k<n;k++){
                    V basePoint=V.Lerp(foot,end,F(.042f,1));
                    V tip=basePoint+new V(F(-22,25),F(-9,33));
                    Paint(basePoint,tip,F(4,10),F(.315f,.953f),true);
                }
            }
            leaves.SetPixels32(px);leaves.Apply(true,true);
        }
        Shader.SetGlobalTexture("_Alder",leaves);
    }
}
