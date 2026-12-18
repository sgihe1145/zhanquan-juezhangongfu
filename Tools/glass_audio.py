from pathlib import Path
import random, wave, math, struct
rng = random.Random(908)
frames=[0.]*31800
for i in range(87):
    t0=int((rng.random()**2)*18700)
    f=rng.uniform(1170.,7870.)
    gain=rng.uniform(.016,.105)
    for k in range(5000):
        t=k/32000.
        frames[t0+k]+=gain*math.exp(-t*32.)*(math.sin(math.tau*f*t)+rng.uniform(-1.,1.)*.41)
with wave.open(str(Path(__file__).resolve().parent.parent/'Client/art/glass.wav'),'wb') as stream:
    stream.setparams((1,2,32000,0,'NONE','not compressed'))
    stream.writeframes(b''.join(struct.pack('<h',int(29500*math.tanh(v*2.))) for v in frames))
