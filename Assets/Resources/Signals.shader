Shader "Pine/Signals" {
 SubShader {
  Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Blend One OneMinusSrcAlpha
   ZWrite Off ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
   struct Inter { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
   Inter vert(Input i) {
      Inter o; o.vertex=TransformObjectToHClip(i.vertex.xyz);
      o.uv=i.uv; o.tint=i.tint;
      return o;
   }
   half4 frag(Inter i):SV_Target {
      float r=saturate(1.-dot(i.uv,i.uv));
      float a=r*r;
      // Premultiplied charcoal smoke. Zero-alpha quads emit light without
      // cutting a dark hole in the scene or drawing through objects.
      if(i.tint.a>0.) {
         float v=i.uv.x*4.+i.uv.y*6.;
         float billow=sin(v+i.uv.y*.8)+sin(2.4*v+i.uv.x*8.);
         float cloud=smoothstep(.058,.81,r+.117*billow)*saturate(.79+.164*billow);
         return half4(i.tint.rgb,1)*i.tint.a*cloud*a;
      }
      return half4(i.tint.rgb*a*r,0);
   }
   ENDHLSL
  }
 }
}
