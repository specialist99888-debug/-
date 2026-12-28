Shader "Pine/Downpour"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-35" "RenderType"="Transparent"}
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZTest LEqual ZWrite Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Shelter.hlsl"
   float4 _PineInk;
   float _Night,_Rain,_Torch,_Optics,_FallClock;
   float3 _Aim;
   float4 _Lamps[12];
   int _Count;
   struct V {float4 p:SV_POSITION; float2 st:TEXCOORD0; float4 tint:COLOR;};
   V vert(float3 seed:POSITION,float2 corner:TEXCOORD0,float4 drift:TEXCOORD1,float4 box:TEXCOORD2){
      if(frac(box.w*79.719)>_PineInk.w){
          V empty=(V)0;empty.p=float4(0,0,-1,1);return empty;
      }
      // Head follows gravity in metres, independent of the screen UV convention.
      // Wrap only outside the visible volume. Translation never drags the shower.
      float3 rel=seed+drift.xyz*_FallClock-_WorldSpaceCameraPos;
      rel=(frac(rel/box.xyz+.5)-.5)*box.xyz;
      float3 dropPos=_WorldSpaceCameraPos+rel;
      float distance=max(.08,length(rel));
      float3 view=rel/distance,axis=normalize(drift.xyz);
      float3 edge=cross(view,axis);
      float across=rsqrt(max(.002,dot(edge,edge)));
      float dissolve=1.-smoothstep(.74,.984,max(max(abs(rel.x)/box.x,abs(rel.z)/box.z),abs(rel.y)/box.y)*2.);
      float intensity=smoothstep(.02+box.w*.69,.28+box.w*.71,_Rain);
      float alpha=dissolve*intensity*smoothstep(.64,2.1,distance)*exposed(dropPos);
      float beam=pow(saturate(dot(view,_Aim)),25.)*_Torch;
      float3 lit=lerp(float3(.55,.69,.79),float3(.165,.304,.51),_Night)+beam*float3(.82,.6,.39);
      [loop] for(int k=0;k<min(_Count,6);k++){
          float3 d=dropPos-_Lamps[k].xyz;
          lit+=saturate(1.-dot(d,d)*.075)*(_Lamps[k].w>0?float3(.92,.44,.115):float3(.06,.32,.28));
      }
      dropPos+=edge*across*(corner.x-.5)*max(.0077,distance*2.35/_ScaledScreenParams.y);
      dropPos-=axis*(corner.y*drift.w);
      V o;o.p=TransformWorldToHClip(dropPos);o.st=corner;
      o.tint=float4(lit,alpha*(.23-.005*min(distance,30.))*(1.-_Optics*.65));
      return o;
   }
   float4 frag(V i):SV_Target{
      float w=1.-abs(i.st.x*2.-1.);
      float v=smoothstep(0.,.13,i.st.y)*(1.-smoothstep(.19,1.,i.st.y));
      return float4(i.tint.rgb,i.tint.a*w*v);
   }
   ENDHLSL
  }
 }
}
