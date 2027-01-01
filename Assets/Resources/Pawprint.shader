Shader "Pine/Pawprint"
{
 Properties { _MainTex("Wet soil", 2D) = "black" {} }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-82" "RenderType"="Transparent"}
  Pass
  {
   ZWrite Off ZTest LEqual Offset -1,-1
   Blend DstColor Zero
   ColorMask RGB
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   float _Weathering;
   struct Trail {float4 p:SV_POSITION; float2 uv:TEXCOORD0; half weight:TEXCOORD1;};
   Trail vert(float3 v:POSITION,float4 info:TEXCOORD0){
      Trail o;
      float3 w=TransformObjectToWorld(v);
      o.p=TransformWorldToHClip(w);
      o.uv=info.xy;
      float wear=1.-smoothstep(8.,20.9,_Weathering-info.z);
      o.weight=info.w*wear*(1.-smoothstep(19.,33.,distance(w,_WorldSpaceCameraPos)));
      return o;
   }
   half4 frag(Trail i):SV_Target{
      half2 mask=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rg;
      // Mip filtering near the far edge can spread the border of a
      // clamped texture. Keep the rest of each ground triangle clean.
      clip(.5-max(abs(i.uv.x-.5),abs(i.uv.y-.5)));
      // Coat the existing lit soil instead of putting a bright disc on it.
      half3 tint=mask.g*half3(.24,.17,.072)-mask.r*half3(.806,.864,.883);
      return half4(1.+i.weight*tint,1.);
   }
   ENDHLSL
  }
 }
}
