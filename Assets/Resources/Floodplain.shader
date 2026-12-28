Shader "Pine/Floodplain"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-180" "RenderType"="Transparent"}
  Pass
  {
   Cull Off ZTest LEqual ZWrite On
   // Only the visible water surface masks the opaque depth contour.
   Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp Always Pass Replace }
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   #include "Shelter.hlsl"
   #include "RainRings.hlsl"
   float _PineReflections;
   float _Night,_Twilight,_Torch,_Rain,_Optics,_FallClock,_WaterCapture,_Haze;
   float3 _Mist,_Eye,_Aim;
   float4 _Lamps[12],_Ripples[10];
   int _Count;
   TEXTURE2D(_PineGrain);
   SAMPLER(sampler_PineGrain);
   float4 grain(float2 uv){return SAMPLE_TEXTURE2D(_PineGrain,sampler_PineGrain,uv);}
   #include "PineSky.hlsl"
   struct Surface {float4 p:SV_POSITION; float3 w:TEXCOORD0; float2 info:TEXCOORD1;};
   Surface vert(float3 v:POSITION,float4 tint:COLOR){
       Surface o;o.w=TransformObjectToWorld(v);o.p=TransformWorldToHClip(o.w);
       o.info=float2(tint.r*1.65-.36,tint.g);
       return o;
   }
   float2 projectToScreen(float3 w){
       float4 projected=ComputeScreenPos(TransformWorldToHClip(w));
       return projected.xy/max(.01,projected.w);
   }
   // Depth-marched reflection of the real geometry: banks, pilings, windows,
   // trees and figures. Reflection rays leaving the viewport blend into the
   // horizon. The water has its own analytic sky at grazing angles.
   float3 mirrorAt(float3 p,float3 direction,float3 background,float distance,float rough){
       float3 reflectedColour=background;
       [branch] if(_WaterCapture>=.5&&distance<=82.&&direction.y>=.002){
           float stepSize=.34+distance*.017;
           float along=.18,prev=.13;
           float2 result=0;
           float confidence=0.;
           [loop] for(int stepIndex=0;stepIndex<(int)_PineReflections;stepIndex++){
               along+=stepSize;
               float3 probe=p+direction*along;
               float2 uv=projectToScreen(probe);
               if(any(uv<=.003)||any(uv>=.997))break;
               float target=-TransformWorldToView(probe).z;
               float closest=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
               if(closest<target&&closest>1.){
                   [unroll] for(int refine=0;refine<3;refine++){
                       float mid=(prev+along)*.5;
                       float3 pt=p+direction*mid;
                       float2 sub=projectToScreen(pt);
                       float wall=LinearEyeDepth(SampleSceneDepth(sub),_ZBufferParams);
                       if(wall< -TransformWorldToView(pt).z)along=mid;else prev=mid;
                   }
                   float3 reflected=p+direction*along;
                   result=projectToScreen(reflected);
                   float behind=-TransformWorldToView(reflected).z-LinearEyeDepth(SampleSceneDepth(result),_ZBufferParams);
                   float2 border=min(result,1.-result);
                   confidence=smoothstep(.001,.08,min(border.x,border.y))*(1.-smoothstep(.42+stepSize*.4,3.+stepSize,behind));
                   confidence*=1.-smoothstep(39.,82.,distance);
                   break;
               }
               prev=along;stepSize*=(_PineReflections<8.?1.77:_PineReflections<13.?1.45:1.307);
           }
           if(confidence>=.005){
               float3 sampleColour=sqrt(clamp(SampleSceneColor(result),0.,3.12));
               // Reject the sea bed and very close first-person geometry.
               float3 reflectedPoint=p+direction*along;
               confidence*=smoothstep(-.03,.22,reflectedPoint.y-p.y);
               reflectedColour=lerp(background,sampleColour,confidence*(1.-rough));
           }
       }
       return reflectedColour;
   }
   float4 frag(Surface i):SV_Target{
       float2 uv=GetNormalizedScreenSpaceUV(i.p);
       float3 w=i.w,eye=_WorldSpaceCameraPos;
       float3 vec=eye-w;
       float dist=max(.03,length(vec));
       float3 view=vec/dist;
       float t=_FallClock;
       float depth=max(.0,i.info.x);
       float peat=i.info.y;
       float2 at=w.xz;
       float wind=(1.-.41*peat)*(.58+_Rain*.42);
       float4 longWave=grain(at*float2(.055,.122)+float2(.023,.011)*t);
       float4 shortWave=grain(at*float2(.18,.443)+float2(.027,-.058)*t);
       float2 crossWave=grain(at.yx*float2(.058,.17)+float2(-.017,.041)*t).rg;
       float wave=sin(dot(at,float2(.8,2.1))+longWave.r*4.8-t*1.63);
       float bob=sin(dot(at,float2(-1.37,4.3))+crossWave.r*4.2+t*1.86);
       float2 roll=(longWave.rg+shortWave.gr*.52+crossWave*.64-1.08)*.104;
       roll+=float2(.0097*bob+.006*wave,.012*wave+.0061*bob);
       roll*=wind;
       float circles=0;
       if(dist<37.){
           float3 wake=0;
           if(_Rain>.01){
               // Offset two scales so small raindrops do not form the same
               // repeated bright discs as footsteps or a shot in the water.
               float2 drops=at+(crossWave-.5)*.136;
               wake=rainCircle(drops,t,2.48)*.53+rainCircle(drops+.37,t*.93,3.54)*.27;
               wake*=exposed(w)*_Rain*(.61+.74*shortWave.b)*(1.-smoothstep(7.,20.,dist));
           }
           [unroll] for(int j=0;j<10;j++){
               float4 mark=_Ripples[j];
               float age=(t-mark.z)/max(mark.w,.01);
               [branch] if(mark.w>0 && age>=0. && age<1.6){
                   float2 q=at-mark.xy;
                   float l=length(q);
                   // Ripples travel across existing wavelets. Vary their
                   // crest and continuity instead of stamping perfect rings.
                   float front=l/mark.w-age*1.18+(shortWave.g-crossWave.x)*.13*saturate(age*3.);
                   float foam=smoothstep(.12,.67,shortWave.b+.31*crossWave.r);
                   float a=(1.-smoothstep(.0,.082,abs(front)))-.54*(1.-smoothstep(.018,.112,abs(front+.112)));
                   a+=.39*(1.-smoothstep(.012,.065,abs(front+.274)));
                   wake+=float3(q/max(.01,l),1.)*(a*(1.-smoothstep(0.,1.6,age))*(.36+.44*foam));
               }
           }
           roll+=wake.xy*.088;
           circles=wake.z;
       }
       float3 normal=normalize(float3(roll.x,1.,roll.y));
       float3 reflection=reflect(-view,normal);
       float sunAmount=pow(saturate(dot(reflection,_MainLightPosition.xyz)),92.)*(1.-_Night)*(1.-_Rain);
       float3 sky=pineSky(reflection,true)*float3(.813,.874,.933);
       sky+=sunAmount*float3(.49,.29,.12);
       float3 mirror=mirrorAt(w,reflection,sky,dist,.11+.29*peat+.074*_Rain);
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(w));
       float day=1.-_Night*.76;
       float3 clear=lerp(float3(.114,.351,.347),float3(.068,.164,.214),smoothstep(.0,.85,depth));
       float3 marsh=lerp(float3(.238,.281,.163),float3(.108,.177,.156),smoothstep(.0,.33,depth));
       float3 tint=lerp(clear,marsh,peat)*day*(.73+.27*shadow);
       float3 bottom=tint;
       [branch] if(_WaterCapture>.5&&dist<44.){
           float2 fetch=clamp(uv+roll*(.18*saturate(depth*3.)),.002,.998);
           float bed=LinearEyeDepth(SampleSceneDepth(fetch),_ZBufferParams);
           float z=-TransformWorldToView(w).z;
           float3 below=sqrt(saturate(SampleSceneColor(bed>z?fetch:uv)));
           float clarity=exp2(-max(.06,depth)*(2.83+peat*5.7)/max(.18,view.y));
           bottom=lerp(tint,below*float3(.71,.93,.84),clarity*.71);
       }
       float fresnel=pow(1.-saturate(dot(view,normal)),2.51);
       float reflectivity=lerp(.258,.939,fresnel)-peat*.086;
       float3 col=lerp(bottom,mirror*float3(.86,.95,1.04),reflectivity);
       // Strings of foam follow the actual bathymetry instead of the tile grid.
       float shoreline=depth+.031*(longWave.g-.48)+.013*wave+.012*(shortWave.g-.5);
       float fringe=1.-smoothstep(.0,.012,abs(shoreline-.019));
       float edge=1.-smoothstep(.0,.021,abs(shoreline-.051-.011*bob));
       float filament=(fringe*.69+edge*.52)*smoothstep(.32,.68,shortWave.b+.12*wave);
       // The bed is visible between transient foam threads along the shore.
       col=lerp(bottom,col,lerp(.42,1.,smoothstep(.0,.053,depth)));
       float crest=smoothstep(.76,.985,wave)*smoothstep(.42,.66,longWave.r)*smoothstep(.51,.68,shortWave.g);
       col+=float3(.388,.493,.438)*(filament*.92+crest*.56)*day*(1.-.46*peat);
       col+=circles*float3(.12,.18,.19)*(.32+.68*day);
       float beam=pow(saturate(dot(-view,_Aim)),25.)*saturate(1.-dist/24.)*_Torch;
       col+=float3(.29,.204,.082)*beam*(.46+.64*shortWave.r+circles*.22);
       [loop] for(int j=0;j<_Count;j++){
           float3 light=_Lamps[j].xyz-w;
           if(light.y<.03)continue;
           float len=length(light);
           float factor=saturate(1.-len/(abs(_Lamps[j].w)*1.8));
           float3 hue=_Lamps[j].w<0?float3(.058,.663,.648):float3(1.,.493,.126);
           float alignment=saturate(dot(normalize(light/len+view),normal));
           float2 h=normalize(float2(light.x,light.z)+.0001);
           float flare=saturate(dot(-h,normalize(view.xz+.0001))-abs(roll.x)*.21);
           float streak=pow(alignment,94.)*factor*(.61+1.12*shortWave.g);
           streak+=pow(flare,107.)*factor*(.084+.63*smoothstep(.46,.656,shortWave.b+.12*wave));
           col+=hue*(streak+.09*factor*factor+filament*.28*factor);
       }
       col=lerp(col,_Mist*.94,1.-exp2(-pow(abs(dist*(.019+.019*_Night)*(1.+_Haze*.34)),1.72)));
       col=clamp(col,0.,1.62);
       return float4(col*col,1);
   }
   ENDHLSL
  }
 }
}
