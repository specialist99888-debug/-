using UnityEngine;
using V=UnityEngine.Vector2;

public sealed partial class ResinField
{
    // District-scale washes select patches of these smaller hand-shaped features.
    // R is a faceted gravel relief. G/B are beech leaves and the light on their veins.
    // A is a broken-up cluster mask for the dark ground below the plants.
    static Texture2D litter;
    static void PrepareLitter(){
        if(!litter){
            const int size=512;
            litter=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                name="Осыпь и опавшие листья",filterMode=FilterMode.Trilinear,
                anisoLevel=4,wrapMode=TextureWrapMode.Repeat,hideFlags=HideFlags.HideAndDontSave};
            var px=new Color32[size*size];
            var r=new System.Random(24787);
            float F(float a,float b)=>a+(float)r.NextDouble()*(b-a);
            for(int i=0;i<px.Length;i++)px[i].r=128;
            for(int i=0;i<300;i++){
                V at=new(r.Next(size),r.Next(size));
                int total=r.Next(7,25);
                for(int j=0;j<total;j++){
                    V p=at+new V(F(-1,1),F(-1,1))*F(6,72);
                    bool leaf=j%4==0;
                    float a=F(0,6.28f);
                    V u=new(Mathf.Cos(a),Mathf.Sin(a)),v=new(-u.y,u.x);
                    float radius=leaf?F(4,10):F(1.3f,4.7f);
                    float width=radius*(leaf?F(.29f,.54f):F(.6f,.96f));
                    int extent=Mathf.CeilToInt(radius)+2;
                    float light=F(.27f,.75f),tilt=F(-.5f,.5f);
                    for(int y=(int)p.y-extent;y<=(int)p.y+extent;y++)for(int x=(int)p.x-extent;x<=(int)p.x+extent;x++){
                        V q=new(x-p.x,y-p.y);
                        float s=V.Dot(q,u)/radius,t=V.Dot(q,v)/width;
                        ref var c=ref px[(x&511)+(y&511)*size];
                        if(leaf){
                            t+=s*s*tilt;
                            float curve=Mathf.Abs(t)+Mathf.Abs(s)*(.74f+.3f*Mathf.Abs(s))+.12f*s;
                            if(curve>1.17f)continue;
                            float tone=light+(t>0?.09f:-.13f)+Mathf.Max(0,1-Mathf.Abs(t)*6)*.33f;
                            c.g=(byte)Mathf.Lerp(255,66,Mathf.InverseLerp(.82f,1.1f,curve));
                            c.b=(byte)(Mathf.Clamp01(tone)*255);
                        }else{
                            float shape=Mathf.Max(Mathf.Max(Mathf.Abs(s),Mathf.Abs(t)),.76f*Mathf.Abs(s+t+tilt*.3f));
                            if(shape>1.21f)continue;
                            c.r=shape>.91f?(byte)65:(byte)(q.y+q.x*.44f>0?F(153,170)+light*80:light*72+36);
                        }
                        c.a=255;
                    }
                }
            }
            litter.SetPixels32(px);litter.Apply(true,true);
        }
        Shader.SetGlobalTexture("_Duff",litter);
    }
}
