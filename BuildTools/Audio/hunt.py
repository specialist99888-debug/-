"""Rebuild or verify the mono effects for the hunt and the field tools.
Uses only existing CC0 recordings in FieldAudio and generated noise/tones.
No audio device, network or microphone. Requires ffmpeg and numpy.
"""
from pathlib import Path
import functools
import re
import subprocess as sp
import sys
import uuid
import numpy as np

BANK = Path(__file__).resolve().parents[2] / "Assets/Resources/FieldAudio"
RATE = 32000
VERIFY = "--check" in sys.argv
SIMPLE = ("-f", "f32le", "-ac", "1", "-ar", str(RATE))
rng = np.random.default_rng(17934)
stats = []


def ff(*args, raw=None):
    return sp.run(["ffmpeg", "-v", "error", "-nostdin", *args], input=raw,
                  stdout=sp.PIPE, check=True, creationflags=getattr(sp, "CREATE_NO_WINDOW", 0)).stdout


@functools.lru_cache(maxsize=48)
def load(name):
    data = ff("-i", str(BANK / (name + ".ogg")), *SIMPLE, "-")
    return np.frombuffer(data, dtype="<f4").astype(float)


def timeline(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def band(x, lo=39, hi=8200):
    freq = np.fft.rfftfreq(len(x), 1 / RATE)
    shape = 1 / np.sqrt((1 + (lo / np.maximum(freq, 0.1))**6) * (1 + (freq / hi)**6))
    return np.fft.irfft(np.fft.rfft(x) * shape, n=len(x))


def unit(x):
    return x / max(np.percentile(abs(x), 99.6), 1e-6)


def segment(name, t, speed=1., delay=0, start=0):
    x = load(name)
    return unit(np.interp((t-delay)*speed+start, np.arange(len(x))/RATE, x, left=0, right=0))


def air(t, lo, hi):
    return unit(band(rng.normal(size=len(t)), lo, hi))


def edges(t, start=.008, end=.085):
    return np.minimum(1, t/start) * np.minimum(1, (t[-1]-t)/end)


def throat(t, hz):
    # Irregular glottal pulses with turbulent air and non-integer partials.
    flutter = 1 + .061*np.sin(t*81) + .076*np.cos(t*33) + .105*air(t, 3, 21)
    phase = 2*np.pi*np.cumsum(hz*flutter)/RATE
    buzz = np.sin(phase)+.52*np.sin(2.012*phase)+.34*np.cos(3.017*phase)
    rasp = air(t, 170, 1400)*np.maximum(0, .6 + .83*np.sin(phase))
    return unit(np.tanh(buzz*1.14+rasp) + .44*rasp)


def write(name, x, gain=.72):
    path = BANK / (name + ".ogg")
    if not VERIFY:
        x = np.tanh(1.13*unit(band(x)))
        x *= gain * edges(np.arange(len(x))/RATE, .004, .028)
        ff("-y", *SIMPLE, "-i", "-", "-fflags", "+bitexact", "-flags:a", "+bitexact",
           "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", "6", str(path),
           raw=x.astype("<f4").tobytes())
        meta = path.with_suffix(".ogg.meta")
        if not meta.exists():
            base = (BANK / "growl_1.ogg.meta").read_text()
            guid = uuid.uuid5(uuid.NAMESPACE_URL, "pinepanic/fieldaudio/" + path.name).hex
            meta.write_text(re.sub(r"guid: [a-f0-9]+", "guid: " + guid, base), newline="\n")
    y = load(name)
    peak, rms = abs(y).max(), np.sqrt(np.mean(y*y))
    assert np.isfinite(y).all() and .025 < rms < .49 and .18 < peak < .968, (name, peak, rms)
    assert abs(y.mean()) < .006 and abs(y[-1]) < .02, (name, y.mean(), y[-1])
    stats.append((name, peak, rms, len(y)/RATE))


def creature(i):
    low = "growl_" + str(i)
    high = "roar_" + str((i+1) % 3)
    foot = "stride_" + str(i)
    t = timeline(2.38+.127*i)
    edge = edges(t, .088, .58)
    a = segment(high, t, .84+.024*i)
    b = segment(low, t, .73, .13)
    curve = np.interp(t, [0,.16,.49,1.05,2.4], [62,87,73,81,44])+i*2.7
    voice = throat(t, curve)
    pulse = np.interp(t, [0,.12,.43,.72,.92,1.42,t[-1]], [0,.86,1,.46,.91,.51,0])
    write("bellow_"+str(i), (.57*a+.39*b+.34*voice*pulse+.24*band(b,70,540))*edge, .75)

    t = timeline(.96 + i*.04)
    attack = np.interp(t, [0,.026,.13,.28,.45,.6,t[-1]], [0,.8,1,.52,.71,.24,0])
    x = .87*segment(low,t,.93,0,.24) + .47*segment(high,t,1.08,.048,.095)
    x += .41*throat(t, (98+8*i)-41*t) + .25*air(t,530,3200)
    write("maul_"+str(i), x*attack + .26*segment("snap_"+str(i),t,.67,.092)*edges(t), .73)

    t = timeline(1.29+i*.083)
    e = np.interp(t, [0,.17,.24,.31,.52,.72,t[-1]], [0,.3,.04,.68,1,.75,0])
    x = .65*segment(low,t,.82,.23) + .49*throat(t, 63+21*np.sin(t*4)+i)
    write("notice_"+str(i), e*(x+.48*air(t,350,2530))+.16*segment("rustle_"+str(i),t,.83)*edges(t), .55)

    t = timeline(1.64+.07*i)
    e = np.interp(t, [0,.23,.33,.41,.83,1.09,t[-1]], [0,.84,0,.09,1,.22,0])
    write("sniff_"+str(i), e*(.65*segment("breath_"+str(i),t,.73)+air(t,180,1750)+.34*throat(t,53+7*t)),.45)

    t = timeline(.7+.026*i)
    thump = np.sin(2*np.pi*(51*t+.28*(1-np.exp(-150*t))))
    x = .63*segment(foot,t,.78)+1.2*(thump+.4*air(t,50,180))*np.exp(-t*12)
    write("tread_"+str(i), x*edges(t,.007,.13)+.24*segment("dirt_"+str(i),t,.85,.047),.61)


def devices():
    t = timeline(.166)
    x = np.sin(2*np.pi*(1160*t-1830*t*t))+.22*np.sin(2*np.pi*t*2423)
    write("pulse_0", x*edges(t,.007,.13),.245)

    t = timeline(.296)
    x = np.sin(2*np.pi*(510*t+460*t*t))+.19*air(t,300,1200)
    write("lockon_0", x*edges(t,.045,.147),.273)

    t = timeline(.18)
    write("fuse_0", .71*segment("latch_0",t,1.21,.015)+air(t,1700,6000)*np.exp(-t*63),.39)
    t = timeline(.26)
    write("dial_0", edges(t,.004,.2)*(.42*segment("click_0",t,.72)+air(t,420,2900)),.272)
    t = timeline(.142)
    write("pip_0", np.exp(-t*36)*(np.sin(t*4750)+.34*air(t,900,2300)),.28)
    for i in range(2):
        t = timeline(.68)
        sparks = np.maximum(0,np.cos(405*t+3*np.sin(t*178)))**11
        s = .48*air(t,90,620)+sparks*air(t,365,8200)
        write("spark_"+str(i), (.53*segment("flash_0",t,1.24-.22*i)+s)*edges(t,.016,.49),.57)
        t = timeline(1.34+.1*i)
        puff = np.exp(-t*8)*(.74*air(t,100,620)+.31*air(t,650,2400))
        whoosh = air(t,710,5000)*np.exp(-t*1.94)*np.minimum(1,t/.09)
        x = puff+.33*whoosh+.4*segment("wet_"+str(i),t,.7)+.21*segment("release_0",t,.8)
        write("launch_"+str(i), x*edges(t,.005,.36),.64)


if __name__ == "__main__":
    for i in range(3):
        creature(i)
    devices()
    print("Validated %d mono sounds at %d Hz; max decoded peak %.3f, rms %.3f..%.3f, %.2fs"
          % (len(stats), RATE, max(r[1] for r in stats), min(r[2] for r in stats),
             max(r[2] for r in stats), sum(r[3] for r in stats)))
