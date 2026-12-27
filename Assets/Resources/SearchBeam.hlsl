#ifndef PINE_SEARCH_BEAM
#define PINE_SEARCH_BEAM
float3 _SearchOrigin;
float4 _SearchBeam;

float PineSpot(float3 rel)
{
    float along=dot(rel,_SearchBeam.xyz);
    float3 away=rel-_SearchBeam.xyz*along;
    float width=.38+max(along,0.)*.153;
    float core=1.-smoothstep(.085,1.,dot(away,away)/(width*width));
    return core*smoothstep(.4,.96,along)*saturate((_SearchBeam.w-along)*1.6)
              *(1.-smoothstep(3.,31.,along)*.78);
}

// Integrate only the air between the eye and the first visible surface.
// The old closest-point test painted the same opacity over the whole forest
// when the eye passed near the bulb and cut the cone off at the sky.
float PineMist(float3 camera,float3 view,float distance)
{
    float span=_SearchBeam.w;
    if(span<.48)return 0.;
    float3 start=camera-_SearchOrigin;
    float3 centre=.5*span*_SearchBeam.xyz-start;
    float proj=dot(centre,view);
    float r2=.27*span*span+.3*span+.2;
    float disc=r2-dot(centre,centre)+proj*proj;
    if(disc<=0.)return 0.;
    float halfChord=sqrt(disc);
    float a=max(.24,proj-halfChord),b=min(distance,proj+halfChord);
    if(b<=a)return 0.;
    float delta=(b-a)/10.;
    float fog=0.;
    [unroll] for(int j=0;j<10;j++){
        float t=a+(j+.5)*delta;
        fog+=PineSpot(start+view*t)*smoothstep(.27,2.,t);
    }
    float axial=abs(dot(view,_SearchBeam.xyz));
    return min(.087,fog*delta*.029)*(1.-.56*smoothstep(.84,1.,axial));
}
#endif
