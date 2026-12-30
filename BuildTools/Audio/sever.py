"""Prepare the supplied recordings for the field receiver and the forest.
Run from the project root with the folder containing the original recordings.
No network, playback, embedded artwork or ID3 metadata.
"""
import argparse
import hashlib
import pathlib
import subprocess
import uuid
import re
import sys
import json
import numpy as np

CLIPS = {
    'home': ('7bfefba0215ef28f941b', 'FM', 0, 233.04, -16.8),
    'quota': ('3ff0a16f361eb82933d4', 'FM', 0, 185.92, -16.8),
    'tea': ('d38d0d311ee3a8663dfc', 'FM', 0, 202.4, -16.8),
    'north': ('35fe71199fb9f21a7795', 'FM', 0, 5.2, -16.8),
    'swing': ('cb6854af43dfddb408fe', 'FM', 0, 193.32, -16.8),
    'farBear_0': ('d43030ddbb872fc2f81e', 'forest', 0.1, 7.3, -22),
    'sniff_3': ('d6bf31495c1b0b76809b', 'forest', 0.108, 2.4, -20),
    'notice_3': ('6948ba2dc145fec9838e', 'forest', 0, 1.92, -16),
    'above': ('5b5f3593ffbf4d077c43', 'FM', 0, 238.4, -16.8),
    'campfire': ('533a13c04c7f7ed3cbd7', 'FM', 0, 235.76, -16.8),
    'lanterns': ('c8358491bf3494948fe6', 'FM', 0, 272.6, -16.8),
    'growl_3': ('e24eb5c0818b543f7393', 'forest', 0, 2.57, -18),
    'maul_3': ('0d66dde1cfcbcb64095e', 'forest', 0, 1.35, -16),
    'bellow_3': ('2d03d1a8b59a42d00913', 'forest', 0, 1.88, -16),
    'tread_3': ('aad58a3433e8a44772ea', 'forest', 1.77, 2.63, -20),
    'tread_4': ('aad58a3433e8a44772ea', 'forest', 7.94, 8.805, -20),
    'softly': ('ae60484d46414b74870e', 'stereo', 0, 74.16, -17),
    'canopy': ('04003c27d9b22077adab', 'stereo', 0, 20.7735, -24),
    'river': ('abb996eb219640fd1583', 'FM', 0, 278.52, -16.8),
    'way': ('4d1a7a45d7b7c8ce570e', 'FM', 0, 259.6, -16.8),
}
RATE = 32000


def ffmpeg(*args, samples=None):
    cmd = ["ffmpeg", "-hide_banner", "-nostdin", "-loglevel", "error", *map(str, args)]
    result = subprocess.run(cmd, check=True, input=samples, stdout=subprocess.PIPE)
    return result.stdout


def audio(data, channels, hz):
    return ["-f", "f32le", "-ar", hz, "-ac", channels, "-i", "pipe:0"]


def levels(x, hz):
    out = subprocess.run(["ffmpeg","-v","info","-nostdin",*map(str,audio(x,x.shape[1],hz)),
                          "-filter:a","ebur128=peak=true:framelog=verbose","-f","null","-"],
                         input=x.astype("<f4").tobytes(),stderr=subprocess.PIPE,check=True)
    s=out.stderr.decode(errors="ignore")
    lufs=float(re.findall(r"I:\s+(-?[0-9.]+) LUFS",s)[-1])
    peak=float(re.findall(r"Peak:\s+(-?[0-9.]+) dBFS",s)[-1])
    return lufs,peak


def write_clip(dest, name, signal, hz, target, streaming=False):
    loud,peak=levels(signal,hz)
    gain=min(-2.1-peak, target-loud)
    signal=signal*10**(gain/20)
    if not np.all(np.isfinite(signal)) or np.max(np.abs(signal))>1:
        raise ValueError(name)
    dest.mkdir(parents=True,exist_ok=True)
    path=dest/(name+".ogg")
    ffmpeg(*audio(signal,signal.shape[1],hz),"-map_metadata","-1","-c:a","libvorbis",
           "-q:a",6 if streaming else 7,"-y",path,samples=signal.astype("<f4").tobytes())
    meta=path.with_suffix(".ogg.meta")
    if not meta.exists():
        guid=uuid.uuid5(uuid.NAMESPACE_URL,'pine:air/'+name).hex
        template=pathlib.Path("Assets/Resources/FieldAudio/arcPick_0.ogg.meta").read_text()
        template=re.sub("guid: [0-9a-f]{32}","guid: "+guid,template)
        if streaming:
            template=template.replace('loadType: 0','loadType: 2').replace('quality: 1','quality: 0.78')
            template=template.replace('loadInBackground: 0','loadInBackground: 1')
        meta.write_text(template,encoding='utf-8')
    print(f"{name:15} {len(signal)/hz:8.3f}s  {loud+gain:6.1f}LUFS  peak {peak+gain:4.1f}dBTP  {path.stat().st_size/1e6:4.2f}MB",flush=True)


def import_file(p,name,mode,start,end,target):
    # The speaker and IF stage shape just the songs. Creature calls keep their low end.
    stereo=mode=='stereo'
    ch=2 if stereo else 1
    hz=44100 if stereo or mode=='forest' else RATE
    if mode=='FM':
        filt="highpass=f=106:p=2,equalizer=f=510:width_type=o:w=1.35:g=1.7,equalizer=f=1720:width_type=o:w=1.1:g=2.4,lowpass=f=6720:p=2"
    else:
        filt="highpass=f=31"
    raw=ffmpeg("-i",p,"-vn","-map","0:a:0","-af",filt,"-ac",ch,"-ar",hz,"-f","f32le","pipe:1")
    x=np.frombuffer(raw,'<f4').reshape((-1,ch))[round(start*hz):round(end*hz)].copy()
    if mode=='FM':
        # Light speaker saturation, followed by a low, fixed amount of headroom.
        x=np.tanh(1.37*x)
    if name=='canopy':
        # Constant-power wrap with the original stereo relationship.
        n=int(1.32*hz)
        w=np.linspace(0,np.pi/2,n,dtype=np.float32)[:,None]
        out=x[n:].copy()
        out[-n:]=x[-n:]*np.cos(w)+x[:n]*np.sin(w)
        x=out
    else:
        a=int((.004 if mode=='forest' else .025)*hz)
        b=int((.13 if name=='north' or mode=='forest' else .6)*hz)
        x[:a]*=np.linspace(0,1,a)[:,None]
        x[-b:]*=np.linspace(1,0,b)[:,None]
    write_clip(pathlib.Path("Assets/Resources")/("FieldAudio" if mode=='forest' else 'SeverFM'),
               name,x,hz,target,mode!='forest')


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("directory",type=pathlib.Path)
    parser.add_argument("--manifest",type=pathlib.Path)
    args=parser.parse_args()
    sources={}
    wanted={x[0] for x in CLIPS.values()}
    paths=(args.directory/pathlib.Path(row['name']).name for row in json.loads(
        args.manifest.read_text(encoding="utf-8-sig"))) if args.manifest else args.directory.glob("*.mp3")
    for p in paths:
        if not (p.is_file() and p.stat().st_size <= 18000000): continue
        with p.open('rb') as f:
            k=hashlib.file_digest(f,"sha256").hexdigest()[:20]
        if k in wanted: sources[k]=p
    if sources.keys()!=wanted:
        sys.exit("Missing recordings: "+", ".join(name for name,v in CLIPS.items() if v[0] not in sources))
    for name,(k,*args) in CLIPS.items():
        import_file(sources[k],name,*args)
