Shader "Pine/Woodcut"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  HLSLINCLUDE
  // The same displacement is used in all three passes, so the ink edge and
  // shadow of a bending fern stay attached to the colour image.
  float _Woodland;
  float3 Wind(float3 p,float3 tint,float t) {
    if(_Woodland>.5&&tint.g>tint.r*1.04&&tint.g>tint.b){
      float a=sin(dot(p.xz,float2(.37,.21))+p.y*.48-t*1.54);
      float b=sin(dot(p.xz,float2(-.83,.63))-t*2.35);
      p.xz+=float2(.024,.012)*(a+b*.35);
    }
    return p;
  }
  ENDHLSL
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
   struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 tint:COLOR; float4 data:TEXCOORD0; float2 lane:TEXCOORD1; };
   struct Inter { float4 vertex:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 tint:COLOR; float4 data:TEXCOORD2; float3 meta:TEXCOORD3; };
   float _Night, _Twilight, _Grid, _Torch, _Burst, _Rain, _Haze, _Optics, _Powered;
   float3 _Mist, _Aim, _Eye, _Enemy;
   float4 _Lamps[12];
   int _Count;
   Inter vert(Input i) {
     Inter o;
     o.w=Wind(TransformObjectToWorld(i.vertex.xyz),i.tint.rgb,_Time.y);
     o.vertex=TransformWorldToHClip(o.w);
     o.n=TransformObjectToWorldNormal(i.normal);
     o.tint=i.tint;
     o.data=i.data;
     float3 sx=mul((float3x3)GetObjectToWorldMatrix(),float3(1,0,0));
     o.meta=float3(i.lane,step(dot(sx,sx),.43));
     return o;
   }
   TEXTURE2D(_PineGrain);
   SAMPLER(sampler_PineGrain);
   float4 grain(float2 uv){return SAMPLE_TEXTURE2D(_PineGrain,sampler_PineGrain,uv);}
   float spot(float3 ray,float3 axis,float width,float range){
     float d=length(ray);
     return smoothstep(1.-width,1.-width*.55,dot(ray,axis)/max(d,.001)) * saturate(1.-d/range);
   }
   float4 frag(Inter i):SV_Target {
      float3 p=i.w;
      float3 ray=p-_WorldSpaceCameraPos;
      float dist=length(ray);
      float3 view=-ray/max(.001,dist);
      float3 n=normalize(dot(i.n,view)<0?-i.n:i.n);
      float3 raw=i.tint.rgb;
      float3 sun=_MainLightPosition.xyz;
      float nd=dot(n,sun);
      float hand=i.meta.z*(1.-smoothstep(.72,1.14,dist));
      bool land=i.tint.a>.1&&i.tint.a<.25;
      bool water=i.tint.a>.3&&i.tint.a<.5;
      float2 uv=abs(n.y)>.65?p.xz:float2(abs(n.z)>.66?p.x:p.z,p.y);
      float4 fine=grain(uv*.38);
      float4 wash=grain(p.xz*.052);
      float blemish=smoothstep(.22,.37,fine.b)*smoothstep(.33,.51,wash.r);
      float film=0;
      float2 ripple=0;
      if(land){
         // The land carries metric signed distances, not an approximated road
         // colour. Tyre marks remain narrow even on steep switchbacks.
         float4 grit=grain(p.xz*.87);
         float edge=(wash.r-.5)*.84+(fine.r-.5)*.69+(fine.b-.5)*.32;
         float path=max(1.-smoothstep(-.33,.24,i.data.x+edge),i.data.z);
         float axle=min(.85,.51*i.data.y);
         float lateral=abs(length(i.meta.xy)-axle+edge*.21);
         float rut=(1.-smoothstep(.092,.24,lateral))*path*step(1.,i.data.y)*(1.-smoothstep(.0,.44,i.data.x));
         float moss=smoothstep(.49,.59,wash.r*.54+fine.r*.33+fine.b*.13);
         float chips=smoothstep(.61,.74,fine.b*.75+grit.b*.25);
         float stains=smoothstep(.45,.59,grit.r*.41+fine.r*.42+wash.r*.17);
         float3 duff=lerp(raw,raw*float3(.74,1.09,.88),moss);
         duff=lerp(duff,float3(.26,.26,.23),i.data.w*.61);
         duff+=float3(.286,.21,.115)*(grit.a-.50);
         float3 clay=lerp(float3(.39,.284,.215),float3(.57,.438,.307),stains);
         clay*=1.-rut*.33;
         raw=lerp(duff,clay,path);
         raw=lerp(raw,float3(.46,.421,.37),chips*.61);
         raw*=.48+.38*wash.r+.41*fine.r+.35*grit.b+.15*grit.a;
         raw*=.94+.10*blemish;
         float wet=i.data.w*.53+_Rain*.34+rut*.22;
         float waterline=fine.r*.61+wash.r*.31+grit.b*.08;
         float puddle=smoothstep(.635,.665,waterline+wet*.25);
         film=saturate(wet*.56+puddle*max(path,i.data.w)*.87)*smoothstep(.68,.96,n.y);
         raw*=1.-film*.23;
      } else if(water){
         float t=_Time.y;
         float2 flow=p.xz*float2(1.37,3.8);
         float rip=sin(flow.y+sin(flow.x+t*.51)*2.-t*1.6)+.66*sin(dot(p.xz,float2(3.2,9.3))+t*1.8);
         float2 chop=grain(p.xz*float2(.13,.33)+float2(.015,-.03)*t).rb-.5;
         ripple=float2(sin(flow.x*2.+t)*.18+chop.y,rip+chop.x*.53);
         n=normalize(float3(ripple.x*.055,1.,ripple.y*.034));
         film=1.;
      } else {
         // Bark follows the trunk; stone, chipped paint and fabric receive a
         // quieter version of the same pigment so tools stay readable.
         float timber=_Woodland*(1.-smoothstep(.51,.89,abs(n.y)));
         float grooves=1.-smoothstep(.22,.37,fine.g);
         float stripe=step(.73,fine.g)*.125-grooves*.32;
         float scuff=(fine.b-.5)*.24+(fine.r-.5)*.31;
         raw*=1.+(1.-hand*.69)*(scuff+timber*(stripe+.46*(wash.r-.5))-.09*step(fine.b,.22));
         film=_Rain*smoothstep(.52,.65,fine.r)*saturate(n.y)*(1.-hand)*.62;
      }
      float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(p+n*.013));
      shadow=lerp(shadow,1,smoothstep(35,50,dist));
      float key=(.15+.45*saturate(nd)+.40*smoothstep(.22,.285,nd))*shadow;
      float3 ambient=lerp(float3(.51,.54,.59),float3(.145,.211,.35),_Night);
      ambient+=_Twilight*float3(.052,.006,.096);
      float3 keyCol=lerp(float3(.58,.50,.345),float3(.119,.16,.265),_Night);
      keyCol*=(1.-.52*_Rain)*lerp(float3(1.,1.,1.),float3(1.32,.81,.80),_Twilight);
      float3 lighting=ambient*(.87+.18*n.y)+keyCol*key;
      float3 extra=0;
      float3 glints=0;
      [loop] for(int j=0;j<_Count;j++){
         float3 L=_Lamps[j].xyz-p;
         float radius=max(.001,abs(_Lamps[j].w));
         float len=max(.001,length(L));
         float att=saturate(1.-len/radius);
         float3 ldir=L/len;
         att=att*att*(.40+.8*saturate(dot(ldir,n)));
         if(film>.06){
            float3 H=normalize(ldir+view);
            float spec=pow(saturate(dot(H,n)),64.)*saturate(1.-len/(radius*1.6));
            glints+=spec*(_Lamps[j].w<0?float3(.12,.85,.82):float3(1.,.58,.18));
         }
         extra+=att*(_Lamps[j].w<0?float3(.12,1.12,.97):float3(1.64,.89,.28));
      }
      float v=spot(p-_Eye,_Aim,.084,29.)*_Torch;
      v+=_Grid*spot(p-float3(4,2,6),normalize(_Enemy-float3(4,2,6)),.064,38.);
      extra+=(v*1.35+_Burst*saturate(1.-dist/24.))*float3(1.12,.84,.49);
      // Camera-mounted geometry is rendered at 0.23–0.45 world scale.
      // A carried resin light at the player's chest mustn't bleach the gloves.
      float3 gloveLight=lerp(float3(.88,.846,.80),float3(.51,.465,.50),_Night);
      lighting=lerp(lighting,gloveLight+.19*n.y+.09*n.x,hand);
      extra=lerp(extra,float3(1.,.685,.32)*(.137*_Torch+.26*_Burst),hand);
      float3 col=raw*(lighting+extra)+extra*.059;
      float fres=pow(saturate(1.-dot(n,view)),4.);
      col+=fres*(.043+.053*key)*float3(1.15,.88,.61);
      if(water){
         float edge=pow(1.-saturate(dot(n,view)),2.);
         float2 reflected=reflect(-view,n).xz;
         float silhouettes=grain(reflected*1.64+ripple*.013).r;
         col=lerp(col*.85,_Mist*(.32+.78*silhouettes),.24+.56*edge)+glints;
         float thread=smoothstep(1.38,1.51,ripple.y);
         col+=thread*(.22+.48*edge)*(_Mist+.16+extra*.27);
         col+=v*float3(.29,.19,.09)*smoothstep(.72,1.23,ripple.y);
      }else if(i.tint.a>.5){
         col=pow(saturate(i.tint.rgb),1.55)*lerp(1.29,1.45,_Night);
         if(max(abs(p.x),abs(p.z))<13.&&dist>1.3&&raw.r>raw.b*1.38&&p.y>1.2)
            col*=.22+.78*_Powered;
      }else if(film>.001){
         float glaze=saturate(.104+.85*fres+.11*key);
         col=lerp(col,col*.76+glaze*(_Mist*.73+extra*.19)+glints*.83,film);
      }
      float density=lerp(.0133,.032,_Night)*(1.+_Haze*.34+_Rain*.16)*(1.-_Optics*.21);
      float drift=grain((p.xz+_Eye.xz)*.009+float2(.004,.001)*_Time.y).r;
      float layer=saturate(1.-abs(p.y-_Eye.y+1.)*.135);
      float falloff=.89+layer*(.08+drift*.49);
      float veil=1.-exp2(-pow(abs(dist*density),1.56)*falloff);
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
   float4 vert(float4 vertex:POSITION,float3 n:NORMAL,float4 tint:COLOR):SV_POSITION{
     float3 p=Wind(TransformObjectToWorld(vertex.xyz),tint.rgb,_Time.y);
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
   float4 vert(float4 vertex:POSITION,float4 tint:COLOR):SV_POSITION {
     return TransformWorldToHClip(Wind(TransformObjectToWorld(vertex.xyz),tint.rgb,_Time.y));
   }
   float4 frag(float4 p:SV_POSITION):SV_Target{return p.z;}
   ENDHLSL
  }
 }
}
