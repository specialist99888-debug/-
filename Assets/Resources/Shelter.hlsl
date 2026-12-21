#ifndef RESIN_COVER_INCLUDED
#define RESIN_COVER_INCLUDED
float4 _Roofs[4],_RoofY;
int _RoofCount;
float exposed(float3 p){
    float outInRain=1.;
    [loop] for(int k=0;k<_RoofCount;k++){
        float2 delta=abs(p.xz-_Roofs[k].xy)-_Roofs[k].zw;
        outInRain=min(outInRain,smoothstep(-.19,.13,max(max(delta.x,delta.y),p.y-_RoofY[k])));
    }
    return outInRain;
}
#endif
