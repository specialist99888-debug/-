using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // Both sides of the jacket are cut on the same pattern. The opening
    // flares around the chest and folds inward at the knitted waistband.
    static float Lapel(float h)=>.0998f+.0113f*Bell(h,26.8f,6.53f)-.014f*Bell(h,37.5f,4.14f)
        -.017f*Bell(h,7,3.8f)+.024f*Bell(h,1.3f,3.68f);
    static V Canvas(int side,float height,float u,float rise=0){
        float at=Mathf.Lerp(Lapel(height),.5f,u);
        float folds=1.48f*Bell(height,6.1f+u*14,1.34f)-.83f*Bell(height,7.23f+u*12,.74f)
            +1.12f*Bell(height,11.44f-9.83f*u,1.18f)*Bell(u,.13f,.29f)
            +.55f*Bell(height,23.54f+u*12,1.5f)*Bell(u,.91f,.41f);
        float trim=1.64f+2.39f*Bell(height,10,7.8f)+.53f*Bell(u,0,.056f);
        return Torso(height,side*at,rise+trim+folds);
    }
    void JacketPanels(){
        for(int s=-1;s<=1;s+=2){
            var g=new PilotForm();
            g.Patch(46,66,(t,u)=>Canvas(s,.27f+t*40.48f,u),(t,u)=>{
                float level=.89f-.25f*Bell(u,0,.063f)-.26f*Bell(u,.236f,.138f)
                    -.51f*Bell(t,.96f,.171f)-.56f*Bell(t,.177f+u*.292f,.034f);
                return Paint("9b2b13","ff771e",level);
            },false);
            g.Patch(44,8,(t,u)=>Canvas(s,1.36f+3.45f*t,u,.329f),(t,u)=>Geo.C(t<.2f?"3c2326":"713224"),false);
            g.Patch(6,54,(t,u)=>Canvas(s,1.91f+t*37.4f,0,.24f-2.37f*u),(t,u)=>Geo.C(u<.33f?Rust:"68202a"),false);
            V Zip(float t,float u,float z)=>Canvas(s,1.93f+36.34f*t,u*.022f,z);
            g.Patch(4,51,(t,u)=>Zip(t,u,.18f),(t,u)=>Geo.C("512328"),false);
            for(int j=0;j<35;j++){
                float a=j/36f;
                g.Patch(3,3,(t,u)=>Zip(a+t*.017f,u*.73f,.32f),(t,u)=>Geo.C(t>.7f?"ae5523":"ffb332"),false);
            }
            V tip=Zip(.047f,.43f,.64f);
            g.Sweep(Brass,new(tip,.45f),new(tip+V.down*1.35f,.48f),new(tip+V.down*2.9f,.21f));
            // Flat-felled seam down the back, knit elbow gusset, retaining
            // straps and an adjustable brass slider with a real opening.
            g.Patch(2,34,(t,u)=>Canvas(s,4+35.07f*t,.779f+.042f*t+.011f*u,.087f),
                (t,u)=>Geo.C("8e3518"),false);
            V Web(float t,float u,float pad){
                float height=19.84f+21.53f*t;
                return Canvas(s,height,.026f+.069f*u+.052f*Sq(1-t),.68f+pad+.64f*Ease(.51f,.69f,t));
            }
            g.Patch(12,40,(t,u)=>Web(t,u,0),(t,u)=>Geo.C(u<.15f||u>.85f?"241921":"412c32"),false);
            g.Patch(14,11,(t,u)=>Web(.603f+t*.173f,u,.386f),(t,u)=>Geo.C(t<.14f||t>.86f||u<.16f||u>.84f?"e69743":"352127"),false);
            V line=Canvas(s,36.73f,.016f,1.04f);
            V end=new V(s*18.92f,19.36f,14.01f);
            g.Line("652527",.229f,line,new V(s*18.43f,30.19f,14.04f),new V(s*18.93f,26.61f,14.28f),end);
            g.Sweep("f89129",new(end,.28f),new(end+V.down*1.73f,.45f),new(end+V.down*2.07f,.21f));
            g.Ball(end+V.down*1.97f,.46f,.23f,.46f,"76221c");
            g.Make(spine,s==1?"Левая полочка и лямка":"Правая полочка и лямка",V.zero);
        }
    }
    void Hood(){
        // A single fabric loop draped behind the neck. Each rail defines
        // folds from the right and left lapel to the central rear seam.
        var g=new PilotForm();
        V[][] rails={
            new V[]{new(14,28,12),new(14,33,10.3f),new(14,37,5),
                new(13.9f,36,0),new(12,31,-6),new(9,27,-10),new(0,24,-11)},
            new V[]{new(17,29,14),new(18,33,13),new(19,38,10),
                new(19.5f,40.5f,1.3f),new(17.68f,38,-8),new(10.47f,32.88f,-15.52f),new(0,29.3f,-17.21f)},
            new V[]{new(16,30.69f,14.4f),new(17,35.99f,14.6f),new(19.2f,40.8f,11.33f),
                new(20.1f,45.46f,2.1f),new(18.17f,41,-9.25f),new(10.25f,38.07f,-16.79f),new(0,34.67f,-18.52f)},
            new V[]{new(15,30.88f,14.3f),new(15.7f,36.64f,14.13f),new(17.4f,41.8f,10.72f),
                new(17.33f,46.19f,2.67f),new(16.77f,42.71f,-8.56f),new(9.25f,39.85f,-15.91f),new(0,36.96f,-17.88f)},
            new V[]{new(14,30.91f,14.1f),new(14.55f,36.51f,14.3f),new(15.6f,41.55f,11.08f),
                new(15.48f,45.97f,3.92f),new(14.54f,42.3f,-7.17f),new(8.13f,39.58f,-14.98f),new(0,38.25f,-16.43f)},
            new V[]{new(13.33f,30.93f,14),new(12.05f,36.1f,14),new(10.57f,40.1f,10.6f),
                new(9.48f,44.79f,5.74f),new(8.84f,41.69f,-4.12f),new(5.79f,38.31f,-10.07f),new(0,37.8f,-12.23f)},
            new V[]{new(12.51f,28.33f,11),new(10.84f,34.21f,9.05f),new(8.18f,39.11f,7.07f),
                new(5.41f,41.92f,4.42f),new(4.4f,39.04f,-.33f),new(4.24f,35.21f,-5.94f),new(0,33.24f,-7.06f)}
        };
        var seam=new V[rails.Length];
        for(int s=-1;s<=1;s+=2){
            V Surface(float t,float u){
                for(int j=0;j<seam.Length;j++)seam[j]=PilotForm.Curve(rails[j],t);
                V p=PilotForm.Curve(seam,u);p.x*=s;
                return p;
            }
            g.Patch(32,42,Surface,(t,u)=>Geo.C(u<.19f?"902518":u<.318f?"c34218":u<.46f?"ec6419":
                u<.53f?"ff8526":u<.59f?"c64318":u<.635f?"291c25":u<.79f?"432f39":"2d232e"),false);
            g.Patch(6,36,(t,u)=>Surface(t,.519f+.024f*u)+new V(s*.04f,.08f,.062f),
                (t,u)=>Geo.C("ff9c40"),false);
        }
        g.Make(spine,"Капюшон с подкладкой",V.zero);
    }
}
