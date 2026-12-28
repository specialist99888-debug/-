using System;
using UnityEngine;

// Per-client presentation only. Nothing here changes the rules, replication,
// collision distance, weather, the charge of a lamp or detection by the bear.
[Serializable]
public sealed class PictureOptions
{
    public const int Version=1;
    public const string Key="PinePicture01";
    public static readonly int[] Limits={30,45,60,75,90,100,120,144,165,180,240,-1};
    public static readonly int[] Goals={0,45,60,75,90,120,144};
    public int version=Version;
    public bool vsync,showFPS;
    public int fps=120,scale=100,adaptive,fov=68;
    public PineFilter filter=PineFilter.FSR1;
    public int precision,sharpness=48,latency,dlssPreset;
    public int aa,shadows,range,grass,water,occlusion,shafts,rain;
    public bool effects=true;
    public int glow,tone=1,exposure=5,contrast=6,saturation=8,warmth=2,vignette=22;
    public int contour=92,blur,grain,fringe;
    public bool focus;
    public int bloomQuality;

    public static PictureOptions Default(int videoMemory){
        return Preset(videoMemory>0&&videoMemory<=3072?0:videoMemory>0&&videoMemory<=5120?1:2);
    }
    public static PictureOptions Preset(int tier){
        var p=new PictureOptions{filter=tier<2?PineFilter.FSR1:PineFilter.Linear};
        p.SetQuality(tier);
        return p;
    }
    // Changing detail never silently changes display mode, input comfort,
    // the frame limiter, accessibility settings or the manual colour grade.
    public void SetQuality(int tier){
        switch(tier){
            case 0:
                scale=75;aa=1;shadows=0;range=0;grass=0;water=0;occlusion=0;shafts=0;rain=0;
                bloomQuality=0;glow=0;
                break;
            case 1:
                scale=90;aa=1;shadows=2;range=1;grass=1;water=1;occlusion=1;shafts=1;rain=1;
                bloomQuality=0;glow=43;
                break;
            case 3:
                scale=100;aa=2;shadows=4;range=3;grass=3;water=3;occlusion=2;shafts=3;rain=2;
                bloomQuality=2;glow=58;
                break;
            default:
                scale=100;aa=1;shadows=3;range=2;grass=2;water=2;occlusion=2;shafts=2;rain=2;
                bloomQuality=1;glow=52;
                break;
        }
    }
    public int DetailTier(){
        for(int i=0;i<4;i++){
            PictureOptions q=Preset(i);
            if(q.scale==scale&&q.aa==aa&&q.shadows==shadows&&q.range==range&&q.grass==grass&&
               q.water==water&&q.occlusion==occlusion&&q.shafts==shafts&&q.rain==rain&&
               q.bloomQuality==bloomQuality&&q.glow==glow)return i;
        }
        return -1;
    }
    public void Validate(){
        if(Array.IndexOf(Limits,fps)<0)fps=120;
        if(Array.IndexOf(Goals,adaptive)<0)adaptive=0;
        scale=Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(scale,50,125)*.2f)*5,50,125);
        fov=Mathf.Clamp(fov,55,90);
        if((uint)filter>(int)PineFilter.STP)filter=PineFilter.FSR1;
        precision=Mathf.Clamp(precision,0,PineGPU.Native);sharpness=Mathf.Clamp(sharpness,0,100);
        if((uint)latency>4)latency=0;
        if(!PineGPU.ValidModel(dlssPreset,int.MaxValue))dlssPreset=0;
        aa=Mathf.Clamp(aa,0,3);shadows=Mathf.Clamp(shadows,0,4);
        range=Mathf.Clamp(range,0,3);grass=Mathf.Clamp(grass,0,3);water=Mathf.Clamp(water,0,3);
        occlusion=Mathf.Clamp(occlusion,0,2);shafts=Mathf.Clamp(shafts,0,3);rain=Mathf.Clamp(rain,0,2);
        glow=Mathf.Clamp(glow,0,100);tone=Mathf.Clamp(tone,0,2);
        exposure=Mathf.Clamp(exposure,-75,75);contrast=Mathf.Clamp(contrast,-30,30);
        saturation=Mathf.Clamp(saturation,-50,50);warmth=Mathf.Clamp(warmth,-40,40);
        vignette=Mathf.Clamp(vignette,0,55);contour=Mathf.Clamp(contour,0,125);
        blur=Mathf.Clamp(blur,0,100);grain=Mathf.Clamp(grain,0,100);
        fringe=Mathf.Clamp(fringe,0,100);bloomQuality=Mathf.Clamp(bloomQuality,0,2);
    }
    public PictureOptions Copy()=>(PictureOptions)MemberwiseClone();
    public static PictureOptions Decode(string data,int memory){
        var fallback=Default(memory);
        if(string.IsNullOrEmpty(data)||data.Length>4096)return fallback;
        try{
            var output=fallback.Copy();
            JsonUtility.FromJsonOverwrite(data,output);
            if(output.version!=Version)return fallback;
            output.Validate();
            return output;
        }catch(ArgumentException){return fallback;}
    }
    public int Goal(float hz){
        if(adaptive==0)return 0;
        int limit=vsync?Mathf.RoundToInt(hz):fps;
        return limit>0?Mathf.Min(limit,adaptive):adaptive;
    }
}

// Use measured, unscaled frame times. Discard hitches, e.g. alt-tab, and
// require sustained spare capacity before spending another step of resolution.
public sealed class PictureScale
{
    float time,slack;
    int frames;
    public int Value{get;private set;}
    public void Reset(int ceiling){Value=ceiling;time=slack=0;frames=0;}
    public bool Sample(float dt,int goal,int maximum){
        if(goal<=0||dt<=0||dt>.115f)return false;
        time+=dt;frames++;
        if(time<1.6f)return false;
        float fps=frames/time;
        int previous=Value;
        if(fps<goal*.913f){
            Value=Mathf.Max(Mathf.Min(65,maximum),Value-(fps<goal*.74f?10:5));slack=0;
        }else if(fps>=goal*.982f&&Value<maximum){
            slack+=time;
            if(slack>=(fps>=goal*1.12f?3f:10f)){Value=Mathf.Min(maximum,Value+5);slack=0;}
        }else slack=0;
        frames=0;time=0;
        return Value!=previous;
    }
}
