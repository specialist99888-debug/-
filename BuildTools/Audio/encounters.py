"""Print the creature effects from the original dry Sound foley reel.

The 18s source comprises six isolated calls and a second reel of close bear sounds. All material added to the
cut comes from that reel and the project's existing field recordings.
Use the checked-in Ogg files directly when building a client or server.
"""
from pathlib import Path
import argparse

import numpy as np
from scipy import signal
from sever import ffmpeg, levels, write_clip

RATE=32000
ROOT=Path("Assets/Resources/FieldAudio")


def read(path):
    return np.frombuffer(ffmpeg("-i",path,"-f","f32le","-ar",RATE,"-ac",1,"pipe:1"),"<f4").astype(float)


def band(x,low=55,high=11000):
    return signal.sosfilt(signal.butter(2,[low,high],btype="bandpass",fs=RATE,output="sos"),x)


def trim(x,start,end):
    take=x[int(RATE*start):int(RATE*end)].copy()
    n=len(take)
    t=np.arange(n)/RATE
    envelope=np.clip(t/.004,0,1)*np.clip((t[-1]-t)/.069,0,1)
    take*=envelope
    return take/max(.01,np.max(abs(take)))


def bank(reel,bear):
    if abs(len(reel)/RATE-18)>.01:
        raise ValueError("Expected the six isolated effects on the original timeline")
    wood=trim(reel,.58,1.76)
    hit=trim(reel,.963,1.74)
    throat=trim(reel,3.184,4.76)
    breath=trim(reel,6.99,7.89)
    water=trim(reel,9.054,10.795)
    antlers=trim(reel,11.93,13.23)
    lunge=trim(reel,13.286,14.064)
    wing=trim(reel,14.963,16.765)
    claw=trim(reel,15.79,16.806)
    jaw=trim(read(ROOT/"maul_3.ogg"),.004,1.84)
    body=trim(read(ROOT/"tread_4.ogg"),.003,.843)
    huff=trim(read(ROOT/"sniff_3.ogg"),.045,1.15)
    splash=trim(read(ROOT/"splash_0.ogg"),.004,1.37)
    if abs(len(bear)/RATE-13.5)>.01:
        raise ValueError("Expected three close bear recordings, 13.5 seconds")
    nose=trim(bear,.567,1.66)
    snip=trim(bear,1.677,2.19)
    warning=trim(bear,2.303,3.124)
    teeth=trim(bear,5.24,7.99)
    snarl=trim(bear,6.45,7.891)
    lead=trim(bear,9.084,10.03)
    bellow=trim(bear,10.004,11.136)
    tail=trim(bear,11.136,12.129)
    rumble=band(snarl,43,285)
    recipes={
        # Transients at a world position, normally separated by long silences.
        "twig_0":(-22,[(wood,1.,.88,0),(hit,.27,.54,.49)]),
        "twig_1":(-22,[(hit,1.,.69,.01),(wood,.21,1.07,.148)]),
        "chitter_0":(-22,[(antlers,1,.85,0),(breath,.28,1.11,.302)]),
        "chitter_1":(-22,[(breath,.28,.8,0),(antlers,.88,1.09,.043)]),
        "inhale_0":(-21,[(breath,.89,.76,.006),(huff,.37,.98,0)]),
        "inhale_1":(-21,[(huff,.23,.74,0),(breath,.96,1.11,.094)]),
        # Warnings are distinct from impacts so that dodging still works.
        "gasp_0":(-16,[(breath,.81,.61,.006),(claw,.57,.72,.036),(hit,.46,1.34,.033)]),
        "charge_0":(-16,[(antlers,1.,1.43,0),(lunge,.69,.79,.483),(hit,.34,.6,.51)]),
        "surge_0":(-16,[(splash,.59,.831,.027),(water,.92,1.07,0),(body,.34,.9,.008)]),
        "wings_0":(-17,[(wing,.9,1.17,0),(claw,.57,.72,.202)]),
        "decoy_0":(-16,[(claw,.73,.92,.01),(breath,.39,1.04,0),(lunge,.5,.677,.154)]),
        "huff_0":(-20,[(nose,.84,.777,0),(huff,.29,.94,.045),(snip,.46,.83,1.29)]),
        "huff_1":(-20,[(snip,.65,.79,.016),(warning,.83,.75,.91),(huff,.27,.87,.819)]),
        "huff_2":(-20,[(nose,.8,.882,0),(huff,.3,.81,.204),(warning,.54,.88,1.032)]),
        "grudge_0":(-17,[(teeth,.87,.813,0),(nose,.56,.63,.3),(rumble,.4,.7,.415)]),
        "grudge_1":(-17,[(snarl,.91,.68,.007),(warning,.41,.69,.14),(rumble,.61,.88,0)]),
        "grudge_2":(-17,[(snip,.61,.868,.01),(teeth,.86,1.02,.16),(nose,.56,.72,.464)]),
        "rush_0":(-14,[(lead,.78,.71,.018),(jaw,.61,.85,0),(bellow,.65,.845,.39),(rumble,.61,1.,0),(body,.49,.93,.027)]),
        "rush_1":(-14,[(tail,.72,.709,.014),(bellow,.76,.699,.15),(body,.54,.882,0),(throat,.29,.746,.028),(jaw,.59,.944,.015)]),
        "rush_2":(-14,[(hit,.51,.765,.018),(lead,.83,.85,0),(snarl,.79,.99,.02),(tail,.63,.877,.513),(huff,.29,.87,.398)]),
    }
    for name,(loud,layers) in recipes.items():
        seconds=max(len(src)/RATE/speed+delay for src,_,speed,delay in layers)
        time=np.arange(int(RATE*(seconds+.218)))/RATE
        mix=np.zeros_like(time)
        for src,vol,speed,delay in layers:
            mix+=vol*np.interp((time-delay)*speed*RATE,np.arange(len(src)),src,left=0,right=0)
        dry=band(mix,43,9900)
        # Scatter into branches once. No endless reverb bed or repeating bass.
        out=dry.copy()
        for ms,weight in [(37,.137),(71,-.089),(114,.068),(177,-.041)]:
            k=round(ms*RATE/1000)
            out[k:]+=weight*band(dry[:-k],182,3980)
        out=np.tanh(out*2.08)
        yield name,loud,out[:,None]


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("input",type=Path)
    parser.add_argument("bear",type=Path)
    args=parser.parse_args()
    for name,target,pcm in bank(read(args.input),read(args.bear)):
        write_clip(ROOT,name,pcm,RATE,target)
        result=read(ROOT/(name+".ogg"))
        loud,peak=levels(result[:,None],RATE)
        if abs(len(pcm)-len(result))>512 or peak>-.87 or loud>-12 or loud< -32.5:
            raise ValueError((name,peak,loud))
