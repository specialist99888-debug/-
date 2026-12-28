#ifndef PINE17_SKY
#define PINE17_SKY
// Sky and lake share a solar direction, weather, cloud speed and palette.
// The final output of both passes is squared, like the pigment in Woodcut.
float skyHash(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}
float3 pineSky(float3 dir,bool ripple){
    float height=max(.0,dir.y);
    float3 sky=lerp(float3(.106,.333,.572),float3(.025,.046,.126),_Night);
    sky=lerp(sky,float3(.339,.243,.517),_Twilight*.79);
    float3 lower=lerp(_Mist*float3(1.43,1.31,1.24),float3(.992,.633,.406),_Twilight);
    float3 col=lerp(lower,sky,smoothstep(.018,.771,height));
    float3 sun=_MainLightPosition.xyz;
    float arc=length(dir-sun);
    float2 co=dir.xz/(height+.12);
    float2 drift=float2(.0028,.00061)*_Time.y;
    float2 uv=co*float2(.138,.172)+drift;
    float billow=grain(uv).r;
    float fleck=grain(uv*2.85-drift*1.72).r;
    float cloud=billow*.64+fleck*.36;
    if(!ripple)cloud+=.11*(grain(uv*7.56+drift*4.).g-.5);
    float mass=smoothstep(.478,.569,cloud);
    float rim=(1.-smoothstep(.497,.555,cloud))*smoothstep(.417,.515,cloud);
    float3 honey=lerp(float3(1.,.809,.468),float3(.573,.797,1.),_Night);
    float3 edge=lerp(float3(1.,.943,.857),float3(.194,.264,.441),_Night);
    edge=lerp(edge,float3(1.13,.683,.474),_Twilight*.79);
    float3 core=lerp(float3(.443,.557,.696),float3(.046,.089,.174),_Night);
    if(!ripple){
        float2 star=co*41.;
        float seed=skyHash(floor(star));
        float spark=step(.979,seed)*(1.-smoothstep(.01,.13,length(frac(star)-.5)));
        col+=spark*float3(.68,.77,.9)*_Night*smoothstep(.12,.43,height);
    }
    float backlight=exp2(-arc*4.55);
    col+=honey*(.34*backlight+.22*exp2(-arc*14.));
    float disc=1.-smoothstep(.041,.045,arc);
    col=lerp(col,lerp(edge,core,.87*smoothstep(.519,.704,cloud)),mass*.84);
    col+=honey*(rim*.41+mass*.19)*backlight;
    col+=honey*disc*(1.46-mass*.87);
    col=lerp(col,_Mist*(1.09-.33*height)*(.82+.41*cloud),_Rain*.84);
    // Two distant ink-wash ridges. Curves use the unit direction, avoiding
    // discontinuities at the back of a panoramic camera or in the lake.
    float2 sweep=dir.xz;
    float ridge=grain(sweep*.81).r*.29+grain(sweep*3.4).r*.061-.045;
    float foothill=grain(sweep*1.25+.17).r*.236+grain(sweep*6.8).r*.044-.065;
    col=lerp(col,_Mist*float3(.94,1.008,1.09),1.-smoothstep(ridge-.003,ridge+.006,height));
    col=lerp(col,_Mist*float3(.76,.876,.97),1.-smoothstep(foothill-.004,foothill+.003,height));
    return lerp(_Mist,col,smoothstep(.014,.092,height));
}
#endif
