"""Generate an original short game impact sound with a low tail and rubble ticks."""
from pathlib import Path
import math, random, struct, wave
rng=random.Random(490)
hz=32000
with wave.open(str(Path(__file__).resolve().parents[1]/'Client/art/burst.wav'),'wb') as w:
    w.setparams((1,2,hz,0,'NONE','NONE'))
    samples=[]
    low=mid=0.
    for i in range(int(hz*1.61)):
        t=i/hz
        x=rng.uniform(-1.,1.)
        low+=.028*(x-low)
        mid+=.22*(x-mid)
        value=(x*.51*math.exp(-42*t)+(.38*math.sin(6.28318*(42*t+3.5*(1-math.exp(-30*t))))+low*3.3)*math.exp(-4.9*t)+mid*.73*math.exp(-6*t))
        for s in [.16,.22,.245,.31,.42,.48,.59,.71,.748,.91]:
            if 0<t-s<.053:value+=.26*(1-s)*mid*math.exp(-68*(t-s))
        samples.append(round(math.tanh(value*1.4)*29500))
    w.writeframes(struct.pack('<%dh'%len(samples),*samples))
