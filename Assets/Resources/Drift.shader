Shader "BlackResin/Drift"
{
 Properties { _Tint ("Tint", Color)=(.4,.4,.4,.4) _Seed ("Seed", Float)=0 }
 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
  ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha Cull Off
  HLSLPROGRAM
  #pragma vertex vs
  #pragma fragment ps
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
   float4 _Tint;
   float _Seed;
  CBUFFER_END
  struct Output { float4 vertex:SV_POSITION; float2 lane:TEXCOORD0; };
  Output vs(float4 vertex:POSITION,float2 lane:TEXCOORD0){
   Output o;o.vertex=TransformObjectToHClip(vertex.xyz);o.lane=lane;return o;
  }
  float hash(float2 u){
   float3 v=frac(float3(u.xyx)*float3(.1031,.103,.0973));
   v+=dot(v,v.yzx+33.33);
   return frac((v.x+v.z)*v.y);
  }
  float wisp(float2 p){
   float2 x=floor(p),f=frac(p);f=f*f*(3.-2.*f);
   return lerp(lerp(hash(x),hash(x+float2(1,0)),f.x),lerp(hash(x+float2(0,1)),hash(x+1),f.x),f.y);
  }
  half4 ps(Output i):SV_Target {
   float2 p=(i.lane-.5)*2;
   float n=wisp(2.4*p+_Seed)*.68+wisp(6.7*p+_Seed*3.1)*.32;
   float edge=1.-smoothstep(.15,.95,length(p)+.46*(.5-n));
   return half4(_Tint.rgb*(.62+.72*n),_Tint.a*edge*(.47+n*.59));
  }
  ENDHLSL
 }
 }
}
