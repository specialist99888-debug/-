Shader "Pine/CabinPilot" {
 Properties { [MainTexture] _MainTex("Uniform",2D)="white"{} }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  ENDHLSL
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   float4 _Gaze;
   struct Vertex { float3 pos:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 rest:TEXCOORD1; };
   struct Pixel {
      float4 clipPos:SV_POSITION;
      float3 w:TEXCOORD0;
      float3 n:TEXCOORD1;
      float2 uv:TEXCOORD2;
      float4 rest:TEXCOORD3;
   };
   Pixel vert(Vertex v) {
      Pixel o;
      o.w=TransformObjectToWorld(v.pos);
      o.clipPos=TransformWorldToHClip(o.w);
      o.n=TransformObjectToWorldNormal(v.n);
      o.rest=v.rest;
      o.uv=v.uv;
      return o;
   }
   float mark(float d,float size,float fuzz){return 1-smoothstep(size-fuzz,size+fuzz,d);}
   float gauss(float2 uv){return exp2(-dot(uv,uv)*1.44);}
   // Rest-space measurements in centimetres. The eyes keep their authored
   // lash and brow. The iris rolls under the eyelid within the sclera.
   float3 look(float3 tint,float3 p,float aa){
       float u=abs(p.x);
       if(u<1.36||u>7.5||p.y<68.2||p.y>72.9||p.z<7.3||p.z>12.54)return tint;
       float side=p.x<0?-1:1;
       float q=(u-4.2)/2.34;
       float arch=pow(saturate(1-q*q),.79);
       float mid=69.81+.439*q;
       float low=mid-.777*arch;
       float top=mid+.975*arch;
       float a=_Gaze.z;
       float lid=lerp(low,top,a);
       float inside=mark(abs(q),.998,aa*.49)*mark(-p.y,-low,aa)*mark(p.y,lid,aa);
       float2 d=p.xy-float2(side*3.911+_Gaze.x,69.92+_Gaze.y);
       d.y*=.866;
       float iris=length(d);
       float3 black=float3(.065,.037,.063);
       float3 green=lerp(float3(.025,.153,.127),float3(.65,.922,.52),saturate(.49-d.y*.88));
       green+=.16*mark(abs(iris-.787),.078,aa)*smoothstep(.2,.6,-d.y);
       green=lerp(green,float3(.056,.118,.089),smoothstep(.824,1.,iris));
       green=lerp(green,black,mark(iris,.514,aa));
       float3 white=lerp(float3(.99,.961,.92),float3(.62,.49,.5),.67*smoothstep(-.48,-.14,p.y-lid));
       float3 eye=lerp(white,green,mark(iris,1.055,aa));
       float glint=max(mark(length(d-float2(-.456,.321)),.222,aa*.65),mark(length(d-float2(.412,-.335)),.106,aa*.7));
       glint=max(glint,.86*mark(length(d-float2(-.187,.127)),.064,aa*.54));
       eye=lerp(eye,float3(1,.997,.97),glint);
       tint=lerp(tint,eye,inside);
       // Lower the lid across the existing eye paint, not the loose fringe.
       float shut=1-a;
       float cover=mark(abs(q),1.08,.085)*mark(-p.y,-(lid-.17),aa)*mark(p.y,top+1.01,.26)*saturate(5*shut);
       float3 eyelid=lerp(float3(.962,.621,.525),float3(.99,.768,.668),smoothstep(0,.82,p.y-lid));
       tint=lerp(tint,eyelid,cover);
       float thick=.116+.089*saturate(q+.4);
       float lash=mark(abs(p.y-lid),thick,aa)*mark(abs(q),1.036,aa*.5);
       return lerp(tint,black,lash);
   }
   float4 frag(Pixel i):SV_Target {
       float3 p=i.rest.xyz;
       float aa=clamp(.6*max(fwidth(p.x),fwidth(p.y)),.03,.22);
       float3 n=normalize(i.n);
       float3 v=normalize(_WorldSpaceCameraPos-i.w);
       if(dot(n,v)<0)n=-n;
       float3 tint=sqrt(max(0,SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb));
       // Replace the broken edge of the scanned piping with one clean
       // sewn binding. Keep the centre zipper and the original knit.
       float seamDist=p.y-43.21-.036*p.x*p.x-.0015*pow(abs(p.x),3.);
       if(abs(p.x)<6.94&&p.z>14.1&&abs(seamDist)<1.31){
           float width=1-smoothstep(5.39,6.91,abs(p.x));
           float edge=mark(abs(seamDist),.61,aa+.085)*width;
           float3 knit=float3(.214,.179,.209)+.052*mark(abs(seamDist+.326),.095,.076+aa);
           tint=lerp(tint,knit,edge);
           if(abs(p.x)<.49)tint=lerp(tint,float3(.69,.426,.173),mark(abs(p.x),.318,.07+aa)*mark(seamDist,-.168,aa));
       }
       float skin=smoothstep(.70,.876,tint.r)*smoothstep(.555,.74,tint.g)*smoothstep(.4,.6,tint.b);
       float head=smoothstep(52.,63.,p.y);
       float main=dot(n,normalize(float3(.44,.67,.73)));
       float band=.42*smoothstep(-.16,.065,main)+.32*smoothstep(.47,.661,main)+.26*saturate(main+.06);
       float rim=pow(saturate(1.-dot(v,n)),3.)*saturate(.56+n.y);
       float3 fill=lerp(float3(.731,.599,.623),float3(1.13,1.023,.983),band);
       fill=lerp(fill,lerp(float3(.82,.666,.622),float3(1.045,1.01,1.),.39*band+.61*smoothstep(-.26,.78,main)),skin);
       float face=head*smoothstep(7.,10.,p.z)*(1.-smoothstep(11.,14.,abs(p.x)));
       tint=look(tint,p,aa);
       // When greeting someone, lift the outer corners of the smile.
       float2 lip=float2(abs(p.x)-2.38,p.y-63.89);
       float crease=gauss(float2(lip.x/.37,(lip.y-.48*lip.x-.1)/.113))*_Gaze.w;
       tint=lerp(tint,float3(.448,.119,.074),face*.64*crease);
       float3 col=tint*fill;
       col*=1.-i.rest.w*float3(.53,.657,.636)*(1.-.44*skin-.147*face);
       col+=rim*float3(.184,.072,.036)*(1.-.42*skin);
       col=lerp(col,col*float3(.68,.53,.58),.68*smoothstep(.866,.988,1.-dot(n,v)));
       col=saturate(col);
       return float4(col*col,1);
   }
   ENDHLSL
  }
  Pass {
   Tags {"LightMode"="ShadowCaster"}
   ColorMask 0
   ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection;
   float4 vert(float3 p:POSITION,float3 n:NORMAL):SV_POSITION{
      float3 wn=TransformObjectToWorldNormal(n);
      wn=dot(wn,_LightDirection)<0?-wn:wn;
      return TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p),wn,_LightDirection));
   }
   float frag():SV_Target{return 0;}
   ENDHLSL
  }
  Pass {
   Tags {"LightMode"="DepthOnly"}
   ColorMask R
   ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   float4 vert(float3 p:POSITION):SV_POSITION{return TransformObjectToHClip(p);}
   float frag(float4 p:SV_POSITION):SV_Target{return p.z;}
   ENDHLSL
  }
  UsePass "Pine/Woodcut/MotionVectors"
 }
}
