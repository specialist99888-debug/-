Shader "Pine/Ink" {
 SubShader {
 Tags{"Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off ZTest Always
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 float _Night,_Twilight,_Grid,_Torch,_Burst,_Rain,_Optics;
 float3 _Enemy,_Mist,_Aim;
 float4 _Lamps[12];
 int _Count;
 float hash(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
 float4 vert(float4 p:POSITION):SV_POSITION{return float4(p.xy,0,1);}
 float depth(float2 uv){return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);}
 float4 frag(float4 p:SV_POSITION):SV_Target{
   float2 uv=GetNormalizedScreenSpaceUV(p);
   float2 dx=float2(1./_ScreenParams.x,0)*max(.91,_ScreenParams.y/790.);
   float2 dy=float2(0,dx.x*_ScreenParams.x/_ScreenParams.y);
   float z=depth(uv),u=depth(uv+dy),d=depth(uv-dy),l=depth(uv-dx),r=depth(uv+dx);
   float front=min(min(min(u,d),min(l,r)),z);
   float diff=max(abs(u+d-2*z),abs(l+r-2*z))/max(.01,front);
   float ink=smoothstep(.017,.077,diff)*(.94-.94*smoothstep(3,43,front));
   float3 world=ComputeWorldSpacePosition(uv,SampleSceneDepth(uv),UNITY_MATRIX_I_VP);
   float3 dir=normalize(world-_WorldSpaceCameraPos);
   float rain=0;
   if(_Rain>.01&&z>3.){
     float2 sheet=float2(uv.x*_ScreenParams.x/_ScreenParams.y+uv.y*.14,uv.y);
     sheet*=float2(262.,13.);
     sheet.y-=_Time.y*16.+hash(float2(floor(sheet.x),13.1))*49.;
     float2 local=frac(sheet);
     float seed=hash(floor(sheet));
     rain=smoothstep(.91,1.,seed)*(1.-smoothstep(.04,.27,abs(local.x-.5)))*smoothstep(0.,.47,local.y)
         *(1.-smoothstep(.45,.8,local.y))*smoothstep(3.,16.,z)*.34*_Rain*(1.-_Optics*.67);
   }
   if(z>195 && front>100){
     float3 sky=lerp(float3(.34,.47,.59),float3(.017,.028,.08),_Night);
     sky=lerp(sky,float3(.48,.30,.57),_Twilight*.86);
     float3 horizon=lerp(_Mist,float3(1,.70,.48),_Twilight*.87);
     float3 col=lerp(horizon,sky,saturate(dir.y*1.72));
     float2 co=dir.xz/max(.01,dir.y+.08);
     float cloud=sin(co.x*5+co.y*3+_Time.y*.012)+sin(co.y*9+co.x*1.2)+sin(co.y*18);
     col+=smoothstep(1.0,1.08,cloud)*.075*(1.-_Night*.88);
     float2 star=co*47;
     col+=step(.977,hash(floor(star)))*smoothstep(.15,.03,length(frac(star)-.5))*_Night*.62;
     float sun=length(dir-normalize(float3(.4,.51,1.)));
     col+=float3(1,.86,.54)*(1.-smoothstep(.064,.066,sun)+.28*exp(-sun*6.));
     col=lerp(col,_Mist*(.95-.31*saturate(dir.y)),_Rain*.86);
     col=lerp(col,_Mist,1.-smoothstep(.008,.088,dir.y));
     return float4(col*col+rain*.34,1);
   }
   float glow=0;
   if(_Grid>0&&z>.5){
     float3 origin=float3(4,2,6);
     float3 axis=normalize(_Enemy-origin);
     float3 rel=_WorldSpaceCameraPos-origin;
     float f=dot(axis,dir), s=dot(rel,axis);
     float rayT=clamp((s*f-dot(rel,dir))/max(.001,1.-f*f),0.,length(world-_WorldSpaceCameraPos));
     float3 nearest=rel+dir*rayT;
     float along=dot(nearest,axis);
     float across=length(nearest-axis*along);
     glow=_Grid*smoothstep(.25,.03,across/(max(0.,along)+1.))*saturate(1.-along/29.)*step(0.,along)*.43;
   }
   glow+=_Torch*pow(saturate(dot(_Aim,dir)),24.)*smoothstep(.72,7.,z)*.12;
   [loop] for(int j=0;j<_Count;j++){
     float3 L=_Lamps[j].xyz-_WorldSpaceCameraPos;
     float along=dot(L,dir);
     float d=length(L-dir*along);
     if(along>0 && along<length(world-_WorldSpaceCameraPos)+.58 && _Lamps[j].w>0)
         glow+=.51*exp2(-d*3.4)*(.32+.68*_Night);
   }
   glow=min(.87,glow);
   float a=ink+(1.-ink)*glow;
   float3 lit=lerp(float3(.002,.001,.005),float3(1.48,.65,.16),glow/max(.0001,a));
   float alpha=a+rain*(1.-a);
   return float4((lit*a+rain*(1.-a)*float3(.47,.61,.73))/max(.0001,alpha),alpha);
 }
 ENDHLSL
 }
 }
}
