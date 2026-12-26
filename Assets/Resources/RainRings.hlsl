#ifndef BLACK_RESIN_WET
#define BLACK_RESIN_WET
// One impact per warped square. A narrow bright ridge travels outwards with
// a darker trough just inside. The window fades before it reaches the edge.
float3 rainCircle(float2 p,float time,float scale){
    float2 tile=floor(p*scale),cell=frac(p*scale)-.5;
    float3 h=frac(float3(tile.xyx)*float3(.1531,.4021,.0953));
    h+=dot(h,h.yzx+31.7);
    h=frac((h.xxy+h.yzz)*h.zyx);
    cell-=(h.xy-.5)*.49;
    float age=frac(time*(1.29+h.x)+h.z);
    float radius=length(cell);
    float delta=radius-age*.299;
    float k=(1.-smoothstep(.006,.026,abs(delta)))-.64*(1.-smoothstep(.006,.024,abs(delta+.034)));
    k*=(1.-age)*smoothstep(0.,.042,age);
    return float3(k*cell/max(.001,radius),k);
}
#endif
