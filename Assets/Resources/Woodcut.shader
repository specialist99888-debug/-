Shader "Pine/Woodcut"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  Pass
  {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 tint:COLOR; };
   struct Inter { float4 vertex:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 tint:COLOR; };
   float _Night, _Twilight, _Grid, _Torch, _Burst;
   float3 _Mist, _Aim, _Eye, _Enemy;
   float4 _Lamps[12];
   int _Count;
   Inter vert(Input i) {
     Inter o;
     o.w=TransformObjectToWorld(i.vertex.xyz);
     o.vertex=TransformWorldToHClip(o.w);
     o.n=TransformObjectToWorldNormal(i.normal);
     o.tint=i.tint;
     return o;
   }
   float hash(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
   float spot(float3 ray,float3 axis,float width,float range){
     float d=length(ray);
     return smoothstep(1.-width,1.-width*.55,dot(ray,axis)/max(d,.001)) * saturate(1.-d/range);
   }
   float4 frag(Inter i):SV_Target {
      float3 ray=i.w-_WorldSpaceCameraPos;
      float dist=length(ray);
      float3 view=-ray/max(.001,dist);
      float3 n=dot(i.n,view)<0?-i.n:i.n;
      float3 raw=i.tint.rgb;
      float3 p=i.w;
      float3 sun=_MainLightPosition.xyz;
      float nd=dot(n,sun);
      float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(p+n*.013));
      shadow=lerp(shadow,1,smoothstep(35,50,dist));
      float key=(.15+.45*saturate(nd)+.40*smoothstep(.22,.27,nd))*shadow;
      float3 ambient=lerp(float3(.61,.60,.64),float3(.21,.26,.45),_Night);
      ambient+=_Twilight*float3(.065,.006,.12);
      float3 keyCol=lerp(float3(.55,.48,.33),float3(.11,.14,.24),_Night);
      keyCol*=lerp(1.,float3(1.34,.83,.88),_Twilight);
      float3 lighting=ambient*(.87+.18*n.y)+keyCol*key;
      float3 extra=0;
      [loop] for(int j=0;j<_Count;j++){
         float3 L=_Lamps[j].xyz-p;
         float att=saturate(1.-length(L)/abs(_Lamps[j].w));
         att=att*att*(.40+.8*saturate(dot(normalize(L),n)));
         extra+=att*(_Lamps[j].w<0?float3(.12,1.35,1.10):float3(1.72,.92,.28));
      }
      float v=spot(p-_Eye,_Aim,.084,29.)*_Torch;
      v+=_Grid*spot(p-float3(4,2,6),normalize(_Enemy-float3(4,2,6)),.064,38.);
      extra+=(v*1.35+_Burst*saturate(1.-dist/24.))*float3(1.12,.84,.49);
      float hand=1.-smoothstep(.59,.91,dist);
      lighting=lerp(lighting,lerp(float3(.92,.9,.93),float3(.62,.54,.56),_Night)+.31*n.y+.16*n.x,hand);
      extra+=hand*float3(.35,.21,.03)*_Torch;
      float3 col=raw*(lighting+extra)+extra*.076;
      float2 uv=abs(n.y)>.65?p.xz:float2(abs(n.z)>.66?p.x:p.z,p.y*2.);
      float stains=hash(floor(uv*5+hash(floor(uv*26))*.73));
      col*=.97+.074*hash(floor(uv*39))-.13*step(stains,.085);
      float fres=pow(saturate(1-dot(n,view)),4);
      col+=fres*(.055+.055*key)*float3(1.15,.88,.61);
      if(i.tint.a>.5)col=pow(saturate(raw),1.55)*lerp(1.37,1.68,_Night);
      if (dist<.72) col*=1.09;
      float fog=1.-exp2(-pow(abs(dist*lerp(.021,.029,_Night)),1.52)*(.96+.32*saturate(1-p.y*.16)));
      if(i.tint.a>.5) fog*=.73;
      col=lerp(col,_Mist,fog);
      return float4(col*col,1);
   }
   ENDHLSL
  }
  Pass
  {
   Tags {"LightMode"="ShadowCaster"}
   ColorMask 0
   ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection;
   float4 vert(float4 vertex:POSITION,float3 n:NORMAL):SV_POSITION{
     float3 p=TransformObjectToWorld(vertex.xyz);
     float3 normal=TransformObjectToWorldNormal(n);
     if(dot(normal,_LightDirection)<0)normal=-normal;
     return TransformWorldToHClip(ApplyShadowBias(p,normal,_LightDirection));
   }
   float4 frag():SV_Target{return 0;}
   ENDHLSL
  }
  Pass
  {
   Tags {"LightMode"="DepthOnly"}
   ColorMask R
   ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 vert(float4 vertex:POSITION):SV_POSITION {return TransformObjectToHClip(vertex.xyz);}
   float4 frag(float4 p:SV_POSITION):SV_Target{return p.z;}
   ENDHLSL
  }
 }
}
