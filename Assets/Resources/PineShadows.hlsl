#ifndef PINE_SHADOWS_INCLUDED
#define PINE_SHADOWS_INCLUDED
// Cascade count, shadow-atlas texel size, quality tier and receiver range.
float4 _PineShade;
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
half pineTap(float4 uv, float radius) {
    // All supported maps use the same linear comparison sampler. A tiny
    // rotated four tap kernel keeps branch tips stable over a moving texel.
    half sampleValue=1.h;
    [branch] if (_PineShade.z < 2.5) sampleValue=MainLightRealtimeShadow(uv);
    else {
        float4 offsets = _PineShade.y * radius * float4(.72,.29,-.29,.72);
        half s = MainLightRealtimeShadow(uv + float4(offsets.xy,0,0));
        s += MainLightRealtimeShadow(uv - float4(offsets.xy,0,0));
        s += MainLightRealtimeShadow(uv + float4(offsets.zw,0,0));
        s += MainLightRealtimeShadow(uv - float4(offsets.zw,0,0));
        sampleValue=s*.25h;
    }
    return sampleValue;
}
#endif

half pineShadow(float3 world) {
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float fade = GetMainLightShadowFade(world);
    half shade = 1;
    [branch] if (fade<.999){
    #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        uint level = (uint)ComputeCascadeIndex(world);
        [branch] if(level<(uint)_PineShade.x) {
        float4 p = float4(world,1.);
        float4 uv = mul(_MainLightWorldToShadow[level],p);
        shade = pineTap(uv,level==0 ? 1.07 : .821);
        // The next split covers the outer annulus. Avoid crossing an
        // atlas boundary for points behind the next split's near plane.
        [branch] if(level+1 < (uint)_PineShade.x) {
            float4 a = level==0 ? _CascadeShadowSplitSpheres0 : _CascadeShadowSplitSpheres1;
            float4 b = level==0 ? _CascadeShadowSplitSpheres1 : _CascadeShadowSplitSpheres2;
            float3 da = world-a.xyz, db = world-b.xyz;
            float blend = smoothstep(.71,.994,dot(da,da)/max(a.w*a.w,.0001));
            [branch] if(blend>.001 && dot(db,db)<b.w*b.w) {
                float4 farTexel = mul(_MainLightWorldToShadow[level+1],p);
                shade = lerp(shade,pineTap(farTexel,.821),blend);
            }
        }
        }
    #else
        shade=pineTap(TransformWorldToShadowCoord(world),.94);
    #endif
    }
    return lerp(shade,1.,fade*fade*(3.-2.*fade));
#else
    return 1.;
#endif
}

// Compress reflected light and keep its hue. Luminous filaments are
// handled separately so the bloom control still has real sources.
float3 pineSurface(float3 paint){
    float peak=max(paint.r,max(paint.g,paint.b));
    float high=max(0.,peak-.76);
    return max(0.,paint)*(1.-(high*high)/((.328+high)*max(.001,peak)));
}
#endif
