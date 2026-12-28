Shader "Pine/Ink" {
 SubShader {
 Tags{"Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off ZTest Always
 // Camera depth was copied before the water pass. Never ink the bed or
 // the submerged half of a worker over the reflection.
 Stencil { Ref 1 ReadMask 1 WriteMask 0 Comp NotEqual Pass Keep }
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Shelter.hlsl"
 #include "SearchBeam.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 float _Night,_Twilight,_Torch,_Burst,_Rain,_Optics;
 float3 _Enemy,_Mist,_Aim;
 float4 _PineInk;
 float4 _Lamps[12];
 int _Count;
 TEXTURE2D(_PineGrain);
 SAMPLER(sampler_PineGrain);
 float4 grain(float2 uv){return SAMPLE_TEXTURE2D(_PineGrain,sampler_PineGrain,uv);}
 float hash(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
 float4 vert(float4 p:POSITION):SV_POSITION{return float4(p.xy,0,1);}
 float depth(float2 uv){return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);}
 float crease(float2 uv,float2 span,float z,float radius){
   float a=depth(uv+span)-z,b=depth(uv-span)-z;
   float fade=1.-smoothstep(radius*.7,radius*2.,max(abs(a),abs(b)));
   return saturate(-(a+b)/radius*1.83)*fade;
 }
 float4 frag(float4 p:SV_POSITION):SV_Target{
   float2 uv=GetNormalizedScreenSpaceUV(p);
   float2 dx=float2(1./_ScaledScreenParams.x,0)*max(.91,_ScaledScreenParams.y/790.);
   float2 dy=float2(0,dx.x*_ScaledScreenParams.x/_ScaledScreenParams.y);
   float z=depth(uv),u=depth(uv+dy),d=depth(uv-dy),l=depth(uv-dx),r=depth(uv+dx);
   float front=min(min(min(u,d),min(l,r)),z);
   float diff=max(abs(u+d-2*z),abs(l+r-2*z))/max(.01,front);
   float ink=smoothstep(.025,.107,diff)*(.94-.94*smoothstep(2.5,35,front));
   ink*=1.-.33*smoothstep(2.,7.,front);
   ink=saturate(ink*_PineInk.x);
   float3 world=ComputeWorldSpacePosition(uv,SampleSceneDepth(uv),UNITY_MATRIX_I_VP);
   float3 dir=normalize(world-_WorldSpaceCameraPos);
   float search=PineMist(_WorldSpaceCameraPos,dir,length(world-_WorldSpaceCameraPos));
   // Rain is rendered as depth-tested falling geometry by Downpour.
   if(z>_ProjectionParams.z*.985){
     float3 sky=lerp(float3(.112,.263,.439),float3(.017,.028,.08),_Night);
     sky=lerp(sky,float3(.318,.196,.48),_Twilight*.86);
     float3 horizon=lerp(_Mist,float3(1,.70,.48),_Twilight*.87);
     float3 col=lerp(horizon,sky,saturate(dir.y*1.72));
     float2 co=dir.xz/max(.08,dir.y+.08);
     float2 drift=float2(.0028,.00061)*_Time.y;
     float cloud=grain(co*.16+drift).r*.69+grain(co*.43+drift*1.4).r*.31;
     float cover=smoothstep(.403,.586,cloud);
     float breaks=smoothstep(.528,.598,cloud)*.48+smoothstep(.607,.658,cloud)*.52;
     float2 star=co*47;
     float spark=step(.982,hash(floor(star)))*(1.-smoothstep(.03,.15,length(frac(star)-.5)));
     col+=spark*_Night*.57*smoothstep(.11,.47,dir.y);
     float3 axis=normalize(lerp(float3(-.54,.68,.49),float3(-.47,.37,.57),_Twilight));
     float sun=length(dir-axis);
     float3 silver=lerp(float3(1.,.823,.53),float3(.64,.77,.94),_Night);
     col+=silver*(.26*exp(-sun*6.)+.18*exp(-sun*16.));
     col+=silver*(1.-smoothstep(.046,.048,sun))*(.91+.14*grain(co*4.).b);
     float3 clouds=lerp(float3(.815,.824,.79),float3(.101,.147,.26),_Night);
     clouds=lerp(clouds,float3(.892,.55,.49),_Twilight*.77);
     col=lerp(col,clouds*(1.-breaks*.39),cover*(.45+breaks*.41));
     col=lerp(col,_Mist*(.95-.31*saturate(dir.y))*(.88+.25*cloud),_Rain*.84);
     // Long faded ridges break the horizon beyond the last streamed stand.
     float ridge=grain(dir.xz*.84).r*.22+grain(dir.xz*4.3).r*.034-.045;
     col=lerp(col,_Mist*.94,1.-smoothstep(ridge-.005,ridge+.013,dir.y));
     col=lerp(col,_Mist,1.-smoothstep(.004,.057,dir.y));
     return float4(lerp(col*col,float3(1.05,.53,.18),search)*(1.-ink*.88),1);
   }
   float occlusion=0;
   [branch] if(z<17.5&&_PineInk.y>.5){
     float radius=z<.64?.016:.24;
     float span=clamp(radius/(z+.05)*.59,.0028,.023);
     float2 ds=float2(span*_ScaledScreenParams.y/_ScaledScreenParams.x,span);
     occlusion=crease(uv,float2(ds.x,0),z,radius)+crease(uv,float2(0,ds.y),z,radius);
     if(_PineInk.y>1.5)occlusion+=crease(uv,ds*.62,z,radius)+crease(uv,ds*float2(-.62,.62),z,radius);
     occlusion=saturate(occlusion*.156)*(1.-smoothstep(8.,17.5,z));
   }
   ink=1.-(1.-ink)*(1.-occlusion);
   float glow=search;
   float beam=pow(saturate(dot(_Aim,dir)),24.)*smoothstep(.72,7.,z);
   glow+=_Torch*beam*.032;
   float surfaceDepth=length(world-_WorldSpaceCameraPos);
   [loop] for(int j=0;j<_Count;j++){
     float3 L=_Lamps[j].xyz-_WorldSpaceCameraPos;
     float along=dot(L,dir);
     float d=length(L-dir*along);
     if(along>.52 && along<surfaceDepth+.32 && _Lamps[j].w>0){
         float visible=smoothstep(-.32,.04,surfaceDepth-along)*smoothstep(.52,1.92,along);
         glow+=.36*exp2(-d*3.85)*(.32+.68*_Night)*visible;
     }
   }
   glow=clamp(glow,0.,.77)*smoothstep(.66,1.67,z);
   float a=saturate(ink+(1.-ink)*glow);
   float3 lit=lerp(float3(.002,.001,.005),float3(1.39,.581,.135),glow/max(.0001,a));
   float alpha=a;
   float shafts=0;
   #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
   [branch] if(_PineInk.z>.5&&z>4.5&&_Night<.96&&_Rain<.81){
     float3 sun=_MainLightPosition.xyz;
     float facing=saturate(dot(dir,sun));
     float range=min(32.,length(world-_WorldSpaceCameraPos));
     float jitter=.28+.44*frac(52.982*frac(dot(floor(p.xy),float2(.06711056,.00583715))));
     float light=0;
     [loop] for(int stepIndex=0;stepIndex<(int)_PineInk.z;stepIndex++){
       float travel=range*((float)stepIndex+jitter)/max(_PineInk.z,1.);
       float3 samplePoint=_WorldSpaceCameraPos+dir*travel;
       float4 coord=TransformWorldToShadowCoord(samplePoint);
       // Directional cascades are orthographic, never divide by homogeneous w.
       coord.w=1.;
       light+=MainLightRealtimeShadow(coord);
     }
     shafts=saturate((light/max(_PineInk.z,1.)-.14)*1.163)*smoothstep(4.5,26.,z)*(.013+.165*pow(facing,4.2));
     shafts*=(1.-_Night)*(1.-smoothstep(.35,.81,_Rain))*(1.-ink);
   }
   #endif
   float3 sunGlow=lerp(float3(1.,.751,.422),float3(1.,.519,.25),_Twilight);
   float3 overlay=lit*a+sunGlow*shafts*(1.-alpha);
   alpha+=shafts*(1.-alpha);
   return float4(overlay/max(.0001,alpha),alpha);
 }
 ENDHLSL
 }
 }
}
