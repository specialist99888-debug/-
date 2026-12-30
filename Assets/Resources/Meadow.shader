Shader "Pine/Meadow"
{
 SubShader
 {
  // Ink has already drawn the forest silhouettes. Keep individual blades
  // free of heavy black outlines and still depth-test the falling rain.
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-70" "RenderType"="Transparent"}
  Pass
  {
   Cull Off ZTest LEqual ZWrite On
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "PineShadows.hlsl"

   #include "SearchBeam.hlsl"
   float _GrassReach;
   float _Night,_Twilight,_Torch,_Throw,_Burst,_Rain,_Optics,_FallClock,_Haze,_BendBear;
   float3 _Mist,_Eye,_Aim,_Enemy;
   float4 _Lamps[12];
   int _Count;
   struct Blade {float4 p:SV_POSITION; float3 w:TEXCOORD0; half4 pigment:COLOR;};

   float2 press(float2 delta,float radius){
      float d=length(delta);
      return (delta/max(.12,d))*(1.-smoothstep(.0,radius,d));
   }
   Blade vert(float3 v:POSITION,float2 motion:TEXCOORD0,float4 tint:COLOR){
      float3 w=TransformObjectToWorld(v);
      float t=_FallClock;
      float2 off=w.xz-_Eye.xz;
      float range=length(off);
      float fade=smoothstep(_GrassReach*.63,_GrassReach,range);
      float breeze=sin(dot(w.xz,float2(.37,.21))+w.y*.48-t*1.54);
      float gust=sin(dot(w.xz,float2(-.83,.63))-t*2.35);
      float flutter=sin(dot(w.xz,float2(2.1,3.8))+t*4.3);
      float2 wind=float2(.11,.055)*(breeze+.37*gust+.15*flutter)+float2(.21,-.087)*_Rain;
      float2 touch=press(off,.85)*.85+press(w.xz-_Enemy.xz,2.4)*_BendBear*.79;
      float bend=motion.y*motion.x;
      w.xz+=(wind+touch)*bend*(1.-fade);
      w.y-=lerp(bend*(length(touch)*.38+.10*_Rain),motion.y+.12,fade);
      Blade o;o.p=TransformWorldToHClip(w);o.w=w;
      // The blue-green bases merge into the moss. Sun catches just the tips.
      float3 brush=lerp(float3(.46,.51,.44),float3(1.31,1.25,1.05),motion.x);
      o.pigment=half4(tint.rgb*brush,.79+.21*tint.a+.16*motion.x);
      return o;
   }
   float beam(float3 ray,float3 axis,float width,float reach){
      float d=length(ray);
      return smoothstep(1.-width,1.-width*.55,dot(ray,axis)/max(d,.001))*saturate(1.-d/reach);
   }
   half4 frag(Blade i):SV_Target{
      float3 ray=i.w-_Eye;
      float d=length(ray);
      float shade=pineShadow(i.w);
      float3 ambient=lerp(float3(.36,.45,.52),float3(.133,.216,.349),_Night);
      ambient+=_Twilight*float3(.052,.006,.096);
      float3 sun=lerp(float3(.856,.647,.363),float3(.118,.152,.236),_Night);
      sun*=lerp(float3(1.,1.,1.),float3(1.32,.81,.80),_Twilight)*(1.-.52*_Rain);
      float3 extra=0;
      [loop] for(int k=0;k<_Count;k++){
         float4 lamp=_Lamps[k];
         float a=saturate(1.-length(lamp.xyz-i.w)/max(abs(lamp.w),.001));
         extra+=a*a*(lamp.w<0?float3(.12,1.12,.97):float3(1.64,.89,.28));
      }
      float spot=_Torch*beam(ray,_Aim,.084,max(29.,_Throw));
      spot+=PineSpot(i.w-_SearchOrigin)*.76;
      extra+=(spot*1.35+_Burst*saturate(1.-d/24.))*float3(1.12,.84,.49);
      float3 rgb=pineSurface(i.pigment.rgb*((ambient+shade*sun)*i.pigment.a+extra)+extra*.045);
      float density=lerp(.0192,.035,_Night)*(1.+_Haze*.34+_Rain*.16)*(1.-_Optics*.21);
      float fog=1.-exp2(-pow(abs(d*density),1.56)*1.37);
      rgb=saturate(lerp(rgb,_Mist*float3(.84,.92,.99),fog));
      return half4(rgb*rgb,1);
   }
   ENDHLSL
  }
 }
}
