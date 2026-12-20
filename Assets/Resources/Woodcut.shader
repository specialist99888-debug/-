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
   float _Night, _Twilight, _Grid, _Torch, _Burst, _Rain, _Haze, _Optics, _Powered;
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
      float3 ambient=lerp(float3(.55,.565,.61),float3(.152,.216,.373),_Night);
      ambient+=_Twilight*float3(.065,.006,.12);
      float3 keyCol=lerp(float3(.55,.48,.33),float3(.11,.14,.24),_Night);
      keyCol*=(1.-.45*_Rain)*lerp(1.,float3(1.34,.83,.88),_Twilight);
      float3 lighting=ambient*(.87+.18*n.y)+keyCol*key;
      float3 extra=0;
      bool water=i.tint.a>.3&&i.tint.a<.5;
      float3 glints=0;
      float2 ripple=0;
      if(water){
        float t=_Time.y;
        float2 flow=p.xz*float2(1.37,3.8);
        float rip=sin(flow.y+sin(flow.x+t*.51)*2.-t*1.6)+.66*sin(dot(p.xz,float2(3.2,9.3))+t*1.8);
        ripple=float2(sin(flow.x*2.+t)*.18,rip);
        n=normalize(float3(ripple.x*.055,1.,ripple.y*.034));
      }
      [loop] for(int j=0;j<_Count;j++){
         float3 L=_Lamps[j].xyz-p;
         float att=saturate(1.-length(L)/abs(_Lamps[j].w));
         att=att*att*(.40+.8*saturate(dot(normalize(L),n)));
         if(water){
            float3 H=normalize(normalize(L)+view);
            float spec=pow(saturate(dot(H,n)),64.)*saturate(1.-length(L)/(abs(_Lamps[j].w)*1.6));
            glints+=spec*(_Lamps[j].w<0?float3(.12,.85,.82):float3(1.,.58,.18));
         }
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
      if(water){
         float edge=pow(1.-saturate(dot(n,view)),2.);
         float2 reflectDir=reflect(-view,n).xz;
         float silhouettes=.5+.5*sin(reflectDir.x*43.+reflectDir.y*29.+ripple.y*.69);
         col=lerp(col*.85,_Mist*(.53+.35*silhouettes),.24+.56*edge)+glints;
         float thread=smoothstep(1.38,1.51,ripple.y);
         col+=thread*(.22+.48*edge)*(_Mist+.16+extra*.27);
         col+=v*float3(.29,.19,.09)*smoothstep(.72,1.23,ripple.y);
      }else if(i.tint.a>.5){
         col=pow(saturate(raw),1.55)*lerp(1.37,1.68,_Night);
         if(max(abs(p.x),abs(p.z))<13.&&dist>1.3&&raw.r>raw.b*1.38&&p.y>1.2)
            col*=.22+.78*_Powered;
      }else if(_Rain>.01&&n.y>.65&&dist>1){
         float film=smoothstep(.47,.67,stains)*_Rain*n.y;
         col=lerp(col,col*.76+fres*(_Mist*.57+extra*.24),film);
      }
      if (dist<.72) col*=1.09;
      float density=lerp(.0133,.032,_Night)*(1.+_Haze*.34+_Rain*.16)*(1.-_Optics*.21);
      float layer=saturate(1.-abs(p.y-_Eye.y+1.)*.135);
      float veil=1.-exp2(-pow(abs(dist*density),1.56)*(.91+.26*layer));
      if(i.tint.a>.5)veil*=.72;
      float fog=max(veil,smoothstep(142,178,dist));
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
