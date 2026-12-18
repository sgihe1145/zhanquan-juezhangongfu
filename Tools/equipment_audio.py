"""Original game sound effects, generated at build time. Uses numpy and scipy."""
from pathlib import Path
import wave,numpy as np
from scipy.signal import butter,sosfilt
d=Path(__file__).resolve().parent.parent/'Client/art'
sr=44100
rng=np.random.default_rng(422)
t=np.arange(sr)/sr
def band(lo,hi):
    x=sosfilt(butter(3,[lo,hi],'bandpass',fs=sr,output='sos'),rng.normal(size=sr))
    return x/np.std(x)
def impulse(when,k):
    return (t>=when)*np.exp(-k*np.maximum(0.,t-when))
def write(name,x):
    with wave.open(str(d/(name+'.wav')),'wb') as out:
        out.setparams((1,2,sr,sr,'NONE','NONE'))
        out.writeframes(np.int16(np.tanh(x)*30300.).tobytes())
s=band(1400,11700)*impulse(0,194)*1.4 + band(490,4300)*impulse(.001,52)*.72 + band(90,510)*impulse(.002,29)*.62
s+=np.sin(6.28318*(91*t-3*np.exp(-84*t)))*impulse(.003,36)*.8
for tm in (.047,.081,.147,.226):
    s+=np.roll(s,int(tm*sr))*.176
write("report",s+.082*band(138,3300)*impulse(.046,4.4))
write("latch",band(800,7340)*(.37*impulse(.01,107)+.51*impulse(.053,83))+.42*band(140,772)*impulse(.054,38)+.18*band(2200,2700)*impulse(.137,120))
write("cloth",band(320,4900)*(.095*np.exp(-((t-.21)*9)**2)+.035*np.exp(-((t-.61)*15)**2)))
