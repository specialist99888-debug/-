"""Prepare woodland effects from the six dry Sound reels.

Provide the directory of original, unprocessed recordings. Only mono Vorbis
files go into Unity. No game client, sound device, internet or microphone.
"""
import argparse
import re
from pathlib import Path
import numpy as np
from sever import ffmpeg, write_clip

RATE=32000
LIB=Path('Assets/Resources/FieldAudio')
def decode(path):
    raw=ffmpeg('-i', path, '-af', 'highpass=f=39,lowpass=f=13500',
               '-ac', 1, '-ar', RATE, '-f', 'f32le', 'pipe:1')
    return np.frombuffer(raw,'<f4').astype(np.float64)

def part(reel, start, end, rate=1):
    x=reel[round(start*RATE):round(end*RATE)].copy()
    if rate!=1:
        x=np.interp(np.arange(0,len(x),rate),np.arange(len(x)),x)
    x-=np.mean(x)
    n=len(x)
    x[:160]*=np.sin(np.linspace(0,np.pi/2,160))**2
    fade=min(n//5,3400)
    x[-fade:]*=np.cos(np.linspace(0,np.pi/2,fade))**2
    return x/max(1e-6,np.abs(x).max())

def layer(base, top, start, gain):
    a=round(start*RATE)
    y=np.zeros(max(len(base),a+len(top)))
    y[:len(base)]=base
    y[a:a+len(top)]+=gain*top
    return y

def export(directory,output):
    wild,close,steel,hunt,post=(decode(directory/(name+'.wav')) for name in
        ('groveWild12','groveClose12b','groveTraps12','groveBear12','groveCamp12'))
    names={}
    def cue(name,src,level):
        if len(src)<RATE*.4:src=np.pad(src,(0,round(RATE*.4)-len(src)))
        # A few studio props have peaks 27-32 dB above their body. Ease
        # only those peaks before matching perceived level, especially on
        # the two runs of hoofbeats that take turns in the same emitter.
        shape={'Hooves':3.3 if name not in names else 1.17,'Chain':3.6,'Stake':2.3,
               'Rattle':3.5,'Fold':4.3,'Bough':3.8,'Press':1.72,'Planks':1.99,
               'Crank':1.75,'Flint':1.74,'Turn':1.65,'Needle':1.37}.get(name)
        if shape:
            src=np.tanh(src*shape)
        number=names.get(name,0)
        names[name]=number+1
        write_clip(output,'pine'+name+'_'+str(number),src.reshape(-1,1),RATE,level)
    cue('Stag',part(close,.31,3.54,1.035),-21)
    cue('Hooves',part(wild,3.588,5.97,1.09),-23)
    cue('Hooves',part(wild,12.343,14.986,1.12),-22)
    cue('Sow',part(close,4.679,7.535),-20)
    cue('Boar',part(wild,11.551,14.758,.935),-21)
    cue('Raven',part(wild,.486,1.751),-23)
    cue('Raven',part(wild,7.937,9.831,.978),-23)
    wing=part(close,8.739,10.842)
    cue('Flock',layer(layer(wing,part(close,8.73,10.54,.764),.182,.67),
                      part(wild,.5,1.43,.95),.326,.358),-20)
    cue('Crank',part(steel,.409,2.526),-22)
    cue('Stake',part(steel,3.16,4.76),-21)
    cue('Chain',part(steel,6.486,8.973,.879),-17)
    cue('Flint',layer(part(close,12.327,13.814,.937),part(steel,9.978,11.914,1.246),.061,.47),-18)
    cue('Rattle',part(steel,14.017,17.432,.897),-20)
    cue('Planks',layer(part(steel,18.274,21.385,.805),part(post,18.307,20.44,.744),.272,.83),-18)
    cue('Scent',part(hunt,.65,2.778,1.035),-19)
    cue('Wrath',part(hunt,3.674,7.918),-17)
    cue('Snort',part(hunt,8.239,10.953,1.138),-19)
    cue('Impact',part(hunt,11.71,14.893),-17)
    cue('Rush',part(hunt,15.791,20.181,1.195),-18)
    cue('Rage',part(hunt,20.595,24.241),-16)
    cue('Turn',part(post,.193,1.574),-21)
    cue('Needle',part(post,3.253,5.006),-23)
    cue('Toll',part(post,6.693,10.856,.889),-21)
    cue('Press',layer(part(post,11.061,12.998,1.19),part(steel,1.766,2.547,.917),1.161,1.274),-21)
    cue('Fold',part(post,14.738,16.891),-22)
    cue('Bough',layer(part(post,18.31,20.981,.68),part(steel,18.491,20.61,.723),.133,.399),-20)
    steps(directory,output)

def steps(directory,output):
    # Attacks are cut close to the actual sole contact. Different material
    # and weight for a loaded forepaw and a hind leg driving off the ground.
    reel=decode(directory/'groveStalk12.wav')
    for bank,level,parts in (
            ('Paw',-19,((.166,.93,.852),(2.735,3.54,.826),(12.641,13.512,.898))),
            ('Scrape',-23,((5.282,5.86,1.015),(7.895,8.489,.952),(10.269,10.917,1.047))),
            ('Draw',-21,((15.225,16.75,.833),))):
        for i,(start,end,rate) in enumerate(parts):
            clip=part(reel,start,end,rate)
            if bank!='Draw':
                drive=(3.95,2.4,1.89)[i] if bank=='Paw' else (1.1,1.53,1.77)[i]
                clip=np.tanh(clip*drive)
            write_clip(output,'pine'+bank+'_'+str(i),clip.reshape(-1,1),RATE,level)

def check(output):
    source=Path('Assets/Scripts/Woodland.cs').read_text(encoding='utf-8-sig')
    body=re.search(r'enum ForestCue:byte\s*{([^}]+)}',source).group(1)
    names={x.strip():1 for x in body.split(',') if x.strip()}
    names.update(Hooves=2,Raven=2,Paw=3,Scrape=3,Draw=1)
    onset=0
    for k,count in names.items():
        for i in range(count):
            path=output/('pine'+k+'_'+str(i)+'.ogg')
            x=np.frombuffer(ffmpeg('-i',path,'-f','f32le','pipe:1'),'<f4')
            if not (.35*RATE<=len(x)<6*RATE and np.all(np.isfinite(x)) and .05<np.max(np.abs(x))<.988):
                raise ValueError(path.name)
            if k in ('Paw','Scrape'):
                hit=np.argmax(np.abs(x)>.1*np.max(np.abs(x)))/RATE
                onset=max(hit,onset)
                if hit>.06: raise ValueError(f'{path.name} late attack {hit:.3f}s')
    print(sum(names.values()),'sounds in',len(names),'banks verified, longest paw onset %.1f ms'%(1000*onset))

if __name__=='__main__':
    arg=argparse.ArgumentParser()
    arg.add_argument('source',type=Path,nargs='?')
    controls=arg.add_mutually_exclusive_group()
    controls.add_argument('--check',action='store_true')
    controls.add_argument('--steps',action='store_true')
    arg.add_argument('--dest',type=Path,default=LIB)
    args=arg.parse_args()
    if not args.check:
        if not args.source: arg.error('missing source directory')
        (steps if args.steps else export)(args.source,args.dest)
    check(args.dest)
