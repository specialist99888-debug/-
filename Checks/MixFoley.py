"""Re-cut action cues from the existing CC0 source cache. Pass its path as the only argument."""
from functools import lru_cache
from pathlib import Path
import subprocess as sp
import sys
import numpy as np

source = Path(sys.argv[1])
output = Path(__file__).resolve().parents[1] / "Assets/Resources/FieldAudio"
hz = 32000

@lru_cache(maxsize=24)
def read(number):
    data = sp.check_output(["ffmpeg", "-v", "error", "-i", str(source/f"{number}.mp3"),
                            "-af", "highpass=f=36", "-ar", str(hz), "-ac", "1", "-f", "f32le", "-"])
    return np.frombuffer(data, dtype="<f4")

def layer(sound, at, length, rate=1, gain=1, delay=0):
    clip = read(sound)[round(hz*at):round(hz*(at+length))]
    scaled = np.interp(np.arange(0,len(clip)-1,rate), np.arange(len(clip)), clip)
    assert len(scaled)>hz*.024 and np.max(np.abs(scaled))>.001, sound
    scaled *= gain / np.max(np.abs(scaled))
    attack, tail = 40, min(len(scaled)//4, 1800)
    scaled[:attack] *= np.linspace(0,1,attack)
    scaled[-tail:] *= np.linspace(1,0,tail)
    return np.pad(scaled, (round(delay*hz),0))

def bake(name, *layers):
    wave = np.zeros(max(len(l) for l in layers))
    for l in layers:
        wave[:len(l)] += l
    wave *= min(.82/np.max(np.abs(wave)), .149/np.sqrt(np.mean(wave**2)))
    sp.run(["ffmpeg","-v","error","-y","-f","f32le","-ar",str(hz),"-ac","1","-i","-",
            "-c:a","libvorbis","-q:a","6",str(output/(name+".ogg"))], input=wave.astype("<f4").tobytes(),check=True)

# Gun reports have no pre-mixed pump or bolt. Motion sounds now run on their own timeline.
for i, speed in enumerate([.91, .978, .858]):
    bake(f"shotgun_{i}",layer(544676,0,2.2,speed),layer(318973,0,1.28,.93-i*.046,.62,.006+i*.003))
    bake(f"rifle_{i}",layer(563015,.625,2.53,1.04+i*.027),layer(710084,.774,1.31,speed,.68,.002))
    bake(f"shell_{i}",layer(263459,1.47,.227,1.38+i*.11),layer(151271,.295,.154,1.49-i*.06,.42,.041))
    bake(f"wet_{i}",layer(611278,[.34,2.68,4.87][i],.44,.94+i*.09),layer(452570,0,.189,.57,.53,.002),
         layer(867463,.039,.41,1.47,.36,.065))
    bake(f"brass_{i}",layer(345070,.546,.195,1.85+i*.16),layer(345070,.59,.19,2.33,.36,.129+i*.02))
    bake(f"dirt_{i}",layer(490951,[.959,1.942,2.939][i],.22,1.43),layer(452570,.018,.137,1.42,.64,.002))
bake("pump_0",layer(500294,.001,1.11,1.89))
bake("bolt_0",layer(263459,1.445,1.63,1.87))
bake("release_0",layer(151271,.285,.32,.82),layer(345070,.522,.22,.93,.6,.095))
bake("lock_0",layer(500294,.405,.48,1.36),layer(263459,1.93,.286,1.05,.48,.035))
bake("latch_0",layer(263459,1.42,1.04,2.35))
# A cut pine creaks first. The crown reaches the ground about 1.93 seconds later.
bake("fell_0",layer(515313,1.04,4.87,1.175,.94),layer(624150,0,.39,1.07,.42,.015))
