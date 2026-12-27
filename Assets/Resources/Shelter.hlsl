#ifndef RESIN_COVER_INCLUDED
#define RESIN_COVER_INCLUDED
float4 _ShelterRect[8],_ShelterTop[2];
int _RoofCount;
float exposed(float3 p){
    float outInRain=1.;
    [loop] for(int k=0;k<_RoofCount;k++){
        float2 delta=abs(p.xz-_ShelterRect[k].xy)-_ShelterRect[k].zw;
        outInRain=min(outInRain,smoothstep(-.19,.13,max(max(delta.x,delta.y),p.y-_ShelterTop[k >> 2][k & 3])));
    }
    return outInRain;
}
#endif
