Shader "Pine/Woodcut"
{
 Properties { [HideInInspector] _Woodland("Forest",Float)=0 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  HLSLINCLUDE
  // The same displacement is used in all passes, so the ink edge and
  // shadow of a bending fern stay attached to the colour image.
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  float _Woodland, _Held, _PilotCut, _HeldPeak;
  // Ash front is in world space. Colour, shadows and the depth outline
  // must all remove the same fragments, including on a late join.
  float4 _ResinAsh, _BeastRoom;
  float _BeastCeiling;
  float ResinEdge(float3 world){
    [branch] if(_BeastRoom.z>0. && world.y<_BeastCeiling){
      float2 wall=abs(world.xz-_BeastRoom.xy)-_BeastRoom.zw;
      clip(max(wall.x,wall.y));
    }
    float glow=0.;
    [branch] if(_ResinAsh.x>0.){
      float3 q=world*_ResinAsh.y;
      float3 cell=floor(q*2.7);
      float n=frac(dot(frac(cell*.1031),frac(cell.yzx*.143)+19.19));
      float layer=.41*saturate((world.y-_ResinAsh.z)*_ResinAsh.w);
      float wave=.16*sin(q.x+sin(q.z)*1.34+.95*q.y)+.118*sin(q.z*2.12-q.y*.7);
      float crust=.575-layer+.23*n+wave;
      float amount=crust-lerp(-.18,1.14,_ResinAsh.x);
      clip(amount);
      glow=1.-smoothstep(.007,.067,amount);
    }
    return glow;
  }
  TEXTURE2D(_FirNeedles);
  SAMPLER(sampler_FirNeedles);
  TEXTURE2D(_Alder);
  SAMPLER(sampler_Alder);
  bool sprig(float tag){return tag>.6 && tag<.86;}
  float2 Sprays(float2 uv,float tag) {
    float4 pine;
    [branch] if(tag<.74)pine=SAMPLE_TEXTURE2D(_Alder,sampler_Alder,uv);
    else pine=SAMPLE_TEXTURE2D(_FirNeedles,sampler_FirNeedles,uv);
    clip(pine.a-.318);
    return pine.rg;
  }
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
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolodfade nolightprobe nolightmap
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 tint:COLOR; float4 data:TEXCOORD0; float2 lane:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Inter { float4 vertex:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 tint:COLOR; float4 data:TEXCOORD2; float3 meta:TEXCOORD3; float3 obj:TEXCOORD4; };
   #include "SearchBeam.hlsl"
   float _Night, _Twilight, _Throw, _Torch, _Burst, _Rain, _Haze, _Optics, _Powered;
   float3 _Mist, _Aim, _Eye, _Enemy;
   float4 _Lamps[12];
   int _Count;
   Inter vert(Input i) {
     UNITY_SETUP_INSTANCE_ID(i);
     Inter o;
     o.w=Wind(TransformObjectToWorld(i.vertex.xyz),i.tint.rgb,_Time.y);
     o.vertex=TransformWorldToHClip(o.w);
     o.n=TransformObjectToWorldNormal(i.normal);
     o.tint=i.tint;
     o.data=i.data;
     o.meta=float3(i.lane,_Held-_PilotCut);
     o.obj=i.vertex.xyz;
     return o;
   }
   #include "Shelter.hlsl"
   #include "RainRings.hlsl"
   float _FallClock;
   TEXTURE2D(_FlightColour); SAMPLER(sampler_FlightColour);
   TEXTURE2D(_Duff); SAMPLER(sampler_Duff);
   TEXTURE2D(_PineGrain);
   SAMPLER(sampler_PineGrain);
   float4 grain(float2 uv){return SAMPLE_TEXTURE2D(_PineGrain,sampler_PineGrain,uv);}
   float spot(float3 ray,float3 axis,float width,float range){
     float d=length(ray);
     return smoothstep(1.-width,1.-width*.55,dot(ray,axis)/max(d,.001)) * saturate(1.-d/range);
   }
   float4 frag(Inter i):SV_Target {
      float3 p=i.w;
      float coal=ResinEdge(p);
      float3 ray=p-_WorldSpaceCameraPos;
      float dist=length(ray);
      float3 view=-ray/max(.001,dist);
      float3 n=dot(i.n,view)<0?-i.n:i.n;
      n*=rsqrt(max(1.e-6,dot(n,n)));
      float3 raw=i.tint.rgb;
      float3 sun=_MainLightPosition.xyz;
      float nd=dot(n,sun);
      bool fir=sprig(i.tint.a);
      if(fir){
        float2 needles=Sprays(i.data.xy,i.tint.a);
        raw*=.55+.47*needles.r+needles.g*.38;
        raw+=float3(.076,.097,.012)*needles.g;
      }
      // Warm fill from the hatch light leaves the pilot's face legible
      // against the back wall, including the small details of the eyes.
      if(i.meta.z< -3.5){
        float3 fabric=SAMPLE_TEXTURE2D(_FlightColour,sampler_FlightColour,i.data.xy).rgb;
        float window=dot(n,normalize(float3(.45,.63,.82)));
        float roll=smoothstep(-.35,.72,window);
        float3 fill=lerp(float3(.63,.53,.58),float3(1.17,1.08,1.02),roll);
        float rim=pow(1.-saturate(dot(n,view)),3.)*saturate(n.y+.38);
        return float4(saturate(fabric*fill+rim*float3(.093,.047,.021)),1);
      }
      if(i.meta.z<-.5){
         // Sculpted separately in local space. No projected image or baked
         // facial features. Turn the key into a broad band on the canvas
         // and a softer transition across skin.
         n=normalize(n+float3(0,.0001,0));
         float key=dot(n,normalize(float3(.41,.69,.66)));
         float secondary=dot(n,normalize(float3(-.72,.56,-.39)));
         float edge=pow(1.-saturate(dot(view,n)),3.);
         float material=step(.02,raw.b-raw.g);
         float soft=smoothstep(.04,.31,key);
         float3 shadow=lerp(float3(.73,.55,.57),float3(.88,.81,.81),material);
         float3 col=raw*lerp(shadow,float3(1.,.945,.941),soft)*(.953+.144*saturate(key));
         if(i.meta.z< -2.5){
            float bounce=saturate(dot(view,n))*.43+saturate(key+.16)*.57;
            col=raw*lerp(float3(.82,.698,.709),float3(1.055,1.,1.),smoothstep(.07,.81,bounce));
         }
         float rim=dot(n,normalize(float3(.91,.42,-.19)));
         col+=float3(.12,.068,.035)*edge*saturate(secondary*1.41+.38);
         col+=float3(.53,.253,.061)*smoothstep(.751,.867,rim)*saturate(.34+3.3*edge);
         col*=.94+.064*smoothstep(.02,.23,key);
         col=lerp(col,col*float3(.777,.636,.784),.26*(1.-saturate(n.y+.57)));
         col+=smoothstep(.72,.76,secondary)*float3(.144,.071,.036)*saturate(raw.r*1.5);
         col=lerp(col,raw*.995,step(.92,i.tint.a));
         if(i.meta.z< -1.5&&i.meta.z> -2.5)col=lerp(float3(.086,.042,.062),col,smoothstep(.019,.141,saturate(dot(view,n))));
         return float4(col*col,1);
      }
      // No world-space hotspots or HDR on first person hands and tools.
      if(i.meta.z>.5) {
        float2 plane=(abs(n.y)>.65?i.obj.xz:float2(i.obj.x+.6*i.obj.z,i.obj.y));
        float4 texel=grain(plane*4.85);
        float4 weave=grain(plane*15.);
        float light=dot(n,normalize(float3(-.64,.87,-.37)));
        float rim=pow(saturate(1.-abs(dot(n,view))),4.);
        float3 ambient=lerp(float3(.643,.652,.705),float3(.32,.33,.442),_Night);
        float3 lamp=lerp(float3(.365,.315,.247),float3(.158,.191,.262),_Night);
        float3 hue=ambient+lamp*(.27+.38*light+.39*smoothstep(-.05,.08,light));
        float3 bounce=float3(.99,.53,.18)*(.158*_Torch+.164*_Burst);
        float wear=(texel.r-.5)*.51+(weave.b-.5)*.214-.13*step(texel.g,.243);
        float3 pigment=raw*(1.+wear);
        float highlight=pow(saturate(dot(n,normalize(float3(-.62,.76,-.77)+view))),22.);
        float3 lit=pigment*(hue+bounce)+float3(.14,.117,.088)*rim;
        lit+=float3(.13,.105,.065)*highlight*(1.-.72*_Night);
        if(i.tint.a>.92)lit=raw*.91;
        lit=clamp(lit,0.,_HeldPeak);
        return float4(lit*lit,1);
      }
      bool land=i.tint.a>.1&&i.tint.a<.25;
      float2 uv=abs(n.y)>.65?p.xz:float2(abs(n.z)>.66?p.x:p.z,p.y);
      float4 fine=grain(uv*.38);
      float4 wash=grain(p.xz*.052);
      float blemish=smoothstep(.22,.37,fine.b)*smoothstep(.33,.51,wash.r);
      float outside=(_RoofCount>0?exposed(p):1.);
      float film=0;
      float puddles=0;
      float gravel=0;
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
         float3 duff=lerp(raw*float3(.85,.76,.77),raw*float3(.88,.96,.71),moss);
         duff=lerp(duff,float3(.26,.26,.23),i.data.w*.61);
         duff+=float3(.286,.21,.115)*(grit.a-.50);
         float3 clay=lerp(float3(.279,.206,.181),float3(.454,.359,.313),stains);
         clay*=1.-rut*.33;
         raw=lerp(duff,clay,path);
         raw=lerp(raw,float3(.46,.421,.37),chips*.61);
         raw*=.48+.38*wash.r+.41*fine.r+.35*grit.b+.15*grit.a;
         raw*=.94+.10*blemish;
         float4 scatter=SAMPLE_TEXTURE2D(_Duff,sampler_Duff,p.xz*.202+wash.rr*.022);
         float4 small=SAMPLE_TEXTURE2D(_Duff,sampler_Duff,float2(p.z,-p.x)*.413);
         float trackLayer=saturate(.34+.68*path+.31*wash.r);
         gravel=((scatter.r-.502)*.70+(small.r-.502)*.38)*trackLayer;
         float scattering=lerp(.84,.19,path)*(.23+smoothstep(.438,.648,wash.r));
         float leafMask=saturate(scatter.g*scattering+small.g*scattering*.62);
         float vein=lerp(small.b,scatter.b,saturate(scatter.g*2.7));
         float3 decay=lerp(float3(.154,.104,.073),float3(.519,.342,.124),vein);
         raw=lerp(raw,decay,leafMask);
         raw=max(.012,raw+gravel*float3(.62,.67,.69));
         float wet=(i.data.w*.45+_Rain*.31+rut*.19+.038*path)*outside;
         float waterline=fine.r*.61+wash.r*.31+grit.b*.08;
         float puddle=smoothstep(.66,.694,waterline+wet*.201)*outside;
         puddles=puddle*max(path,i.data.w)*saturate(.23+wet)*smoothstep(.73,.97,n.y);
         film=saturate(wet*.56+puddle*max(path,i.data.w)*.87)*smoothstep(.68,.96,n.y);
         raw*=1.-film*.267;
      } else {
         // Bark follows the trunk; stone, chipped paint and fabric receive a
         // quieter version of the same pigment so tools stay readable.
         float timber=_Woodland*(1.-smoothstep(.51,.89,abs(n.y)))*(fir?0.:1.);
         float grooves=1.-smoothstep(.22,.37,fine.g);
         float stripe=step(.73,fine.g)*.125-grooves*.32;
         float scuff=(fine.b-.5)*.24+(fine.r-.5)*.31;
         raw*=1.+scuff+timber*(stripe+.53*(wash.r-.5))-.09*step(fine.b,.22);
         if(_Woodland>.5&&!fir){
             float bark=step(.024,raw.r-raw.g)*(1.-smoothstep(.44,.67,abs(n.y)));
             float4 ridges=grain(uv*float2(.85,.44));
             float split=smoothstep(.33,.51,ridges.g+.076*(fine.r-.5));
             raw*=1.-bark*(.36*(1.-split)+.1*step(.608,ridges.b));
             float lichens=smoothstep(.584,.677,ridges.r*.41+ridges.b*.27+wash.r*.32);
             raw=lerp(raw,float3(.36,.396,.211)*(.78+fine.b*.53),lichens*bark*.74);
         }
         film=_Rain*outside*smoothstep(.52,.65,fine.r)*saturate(n.y)*.54;
      }
      float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(p+n*.013));
      shadow=lerp(shadow,1,GetMainLightShadowFade(p));
      float key=(.15+.45*saturate(nd)+.40*smoothstep(.22,.285,nd))*shadow;
      float3 ambient=lerp(float3(.337,.425,.543),float3(.128,.214,.359),_Night);
      ambient+=_Twilight*float3(.052,.006,.096);
      float3 keyCol=lerp(float3(.914,.669,.401),float3(.125,.166,.277),_Night);
      keyCol*=(1.-.52*_Rain)*lerp(float3(1.,1.,1.),float3(1.32,.81,.80),_Twilight);
      float3 lighting=ambient*(.92+.19*n.y)+keyCol*key;
      if(fir){
        float transmission=pow(saturate(dot(-view,sun)),3.);
        lighting+=float3(.203,.204,.106)*(saturate(.6+nd)+transmission*1.78)*shadow*(1.-_Night);
      }
      // Keep covered rooms distinct from a clearing, even in diffuse daylight.
      lighting*=lerp(float3(.65,.714,.805),float3(1.,1.,1.),outside);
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
      float v=spot(p-_Eye,_Aim,.084,max(29.,_Throw))*_Torch;
      v+=PineSpot(p-_SearchOrigin)*.76;
      extra+=(v*1.35+_Burst*saturate(1.-dist/24.))*float3(1.12,.84,.49);
      float3 col=raw*(lighting+extra)+extra*.059;
      float fres=pow(saturate(1.-dot(n,view)),4.);
      col+=fres*(.043+.053*key)*float3(1.15,.88,.61);
      if(i.tint.a>.92){
         col=pow(saturate(i.tint.rgb),1.55)*lerp(1.76,2.08,_Night);
         if(max(abs(p.x),abs(p.z))<13.&&dist>1.3&&raw.r>raw.b*1.38&&p.y>1.2)
            col*=.22+.78*_Powered;
      }else if(film>.001){
         float glaze=saturate(.062+.63*fres+.081*key);
         float glint=pow(saturate(dot(reflect(-view,n),sun)),69.)*shadow*(1.-.84*_Night);
         glints+=glint*float3(1.,.792,.52)*(.37+.85*fine.g);
         col=lerp(col,col*.76+glaze*(_Mist*.73+extra*.19)+glints*.83,film);
         if(puddles>.01){
            float3 bounce=reflect(-view,n);
            float2 mirror=bounce.xz/max(.13,bounce.y+.09);
            float2 wave=grain(p.xz*.88+float2(0,.035)*_Time.y).gb-.5;
            float dapples=grain(mirror*.18+wave*.015).r;
            float rings=_Rain>.02&&dist<19.?rainCircle(p.xz,_FallClock,2.52).z*_Rain:0.;
            float silhouette=smoothstep(.421,.612,dapples+rings*.22);
            float3 reflectedSky=lerp(_Mist,float3(.271,.468,.671)*(1.-.83*_Night),saturate(bounce.y*1.74));
            float3 reflection=reflectedSky*lerp(.19,1.19,silhouette)+glints*1.09+extra*float3(.39,.284,.183);
            col=lerp(col,reflection,puddles*.67)+rings*puddles*.125;
         }
      }
      // Cool sky grazing the guard hair keeps the two shoulders distinct
      // under a dark canopy. No eye-level halo and no light on held gear.
      if(abs(i.tint.a-.32157)<.006){
         float sky=saturate(.49+.47*n.y-.19*n.x+.082*n.z);
         float fringe=pow(saturate(1.-dot(n,view)),2.);
         col+=float3(.118,.192,.317)*sky*(.23+.82*fringe)*(.3+.70*_Night)*(.89+.25*_Rain);
      }
      float density=lerp(.0192,.035,_Night)*(1.+_Haze*.34+_Rain*.16)*(1.-_Optics*.21);
      float drift=grain((p.xz+_Eye.xz)*.009+float2(.004,.001)*_Time.y).r;
      float layer=saturate(1.-abs(p.y-_Eye.y+1.)*.135);
      float falloff=.68+layer*(.21+drift*1.14);
      float veil=1.-exp2(-pow(abs(dist*density),1.56)*falloff);
      if(i.tint.a>.92)veil*=.72;
      float fog=max(veil,smoothstep(_ProjectionParams.z*.63,_ProjectionParams.z*.835,dist));
      float3 skyHue=lerp(_Mist,_Mist*float3(.69,.85,.98),.45+.36*saturate(p.y*.026));
      float toward=saturate(dot(-view,sun));
      float rayLight=smoothstep(.35,.8,grain((p.xz+p.y*.47)*.029).r)*pow(toward,3.8);
      skyHue+=float3(.53,.364,.194)*(pow(toward,7.)+rayLight*.59)*(1.-_Rain*.83)*(1.-_Night);
      col=lerp(col,float3(1.09,.362,.063),.89*coal);
      col=lerp(col,skyHue,fog);
      col=clamp(col,0.,i.tint.a>.92?2.08:1.42);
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
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolodfade nolightprobe nolightmap
   #pragma vertex vert
   #pragma fragment frag
   struct DepthV {float4 p:SV_POSITION;float3 uv:TEXCOORD0;float3 w:TEXCOORD1;};
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection;
   struct ShadowIn { float4 vertex:POSITION;float3 n:NORMAL;float4 tint:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
   DepthV vert(ShadowIn i){
     UNITY_SETUP_INSTANCE_ID(i);
     float4 vertex=i.vertex,tint=i.tint;float3 n=i.n;float2 uv=i.uv;
     float3 p=Wind(TransformObjectToWorld(vertex.xyz),tint.rgb,_Time.y);
     float3 normal=TransformObjectToWorldNormal(n);
     if(dot(normal,_LightDirection)<0)normal=-normal;
     DepthV o; o.w=p; o.p=TransformWorldToHClip(ApplyShadowBias(p,normal,_LightDirection));
     o.uv=float3(uv,tint.a);return o;
   }
   float4 frag(DepthV i):SV_Target{ResinEdge(i.w);if(sprig(i.uv.z))Sprays(i.uv.xy,i.uv.z);return 0;}
   ENDHLSL
  }
  Pass
  {
   Tags {"LightMode"="DepthOnly"}
   ColorMask R
   ZWrite On
   HLSLPROGRAM
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolodfade nolightprobe nolightmap
   #pragma vertex vert
   #pragma fragment frag
   struct DepthV {float4 p:SV_POSITION;float3 uv:TEXCOORD0;float3 w:TEXCOORD1;};
   struct DepthIn { float4 vertex:POSITION;float4 tint:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
   DepthV vert(DepthIn i) {
     UNITY_SETUP_INSTANCE_ID(i);
     float4 vertex=i.vertex,tint=i.tint;float2 uv=i.uv;
     DepthV o;o.w=Wind(TransformObjectToWorld(vertex.xyz),tint.rgb,_Time.y);o.p=TransformWorldToHClip(o.w);
     o.uv=float3(uv,tint.a);return o;
   }
   float4 frag(DepthV i):SV_Target{ResinEdge(i.w);if(sprig(i.uv.z))Sprays(i.uv.xy,i.uv.z);return i.p.z;}
   ENDHLSL
  }
  Pass
  {
   Name "MotionVectors"
   Tags {"LightMode"="MotionVectors"}
   ColorMask RG
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolodfade nolightprobe nolightmap
   #pragma vertex velocityVertex
   #pragma fragment velocityPixel
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
   struct MVIn {float4 pos:POSITION;float4 tint:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct MVOut {
     float4 pos:SV_POSITION;
     float4 current:TEXCOORD0;
     float4 previous:TEXCOORD1;
     float3 world:TEXCOORD2;
     float3 leaf:TEXCOORD3;
     UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   MVOut velocityVertex(MVIn i){
     UNITY_SETUP_INSTANCE_ID(i);
     MVOut o;
     UNITY_TRANSFER_INSTANCE_ID(i,o);
     float3 basePos=TransformObjectToWorld(i.pos.xyz);
     float3 oldPos=(_Woodland>.5)?basePos:mul(UNITY_PREV_MATRIX_M,i.pos).xyz;
     o.world=Wind(basePos,i.tint.rgb,_Time.y);
     o.pos=TransformWorldToHClip(o.world);
     o.current=mul(_NonJitteredViewProjMatrix,float4(o.world,1));
     o.previous=mul(_PrevViewProjMatrix,float4(Wind(oldPos,i.tint.rgb,_Time.y-unity_DeltaTime.x),1));
     o.leaf=float3(i.uv,i.tint.a);
     return o;
   }
   float4 velocityPixel(MVOut i):SV_Target{
     UNITY_SETUP_INSTANCE_ID(i);
     ResinEdge(i.world);
     if(sprig(i.leaf.z))Sprays(i.leaf.xy,i.leaf.z);
     return float4(CalcNdcMotionVectorFromCsPositions(i.current,i.previous),0,0);
   }
   ENDHLSL
  }
 }
}
