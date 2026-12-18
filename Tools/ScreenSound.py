"""Movie soundtrack for ScreenTest.gd. Uses the original project samples, NumPy and SciPy."""
import sys
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io import wavfile

rate = 48000
duration = 258 / 24
bus = np.zeros((round(duration * rate), 2))
rng = np.random.default_rng(4512)
samples = {}
for name in ("district", "latch", "glass", "burst", "pave"):
    sr, data = wavfile.read(Path(__file__).resolve().parents[1] / 'Client/art' / (name+'.wav'))
    samples[name] = signal.resample_poly(data/32768.,rate,sr)

def filt(x,hz,kind='lowpass'):
    return signal.sosfilt(signal.butter(2,hz,fs=rate,btype=kind,output='sos'),x)

def add(sound, time, level, pan=0, speed=1, hz=None):
    if isinstance(sound,str): sound=samples[sound]
    if speed!=1:
        sound=np.interp(np.arange(0,len(sound),speed),np.arange(len(sound)),sound)
    if hz: sound=filt(sound,hz)
    start=int(rate*time)
    end=min(len(sound),len(bus)-start)
    if end<=0: return
    amps=np.sqrt([1-pan,1+pan])
    bus[start:start+end]+=sound[:end,None]*amps*level

for side in [-1,1]:
    add(samples['district'][int(rate*(1.8+.91*side)):],0,.162,side)
    breeze=filt(rng.normal(size=len(bus)),[98,580],'bandpass')
    add(breeze,0,.038,side)

for origins, speed, pan in [(27,1.,.04),(143,.55,-.37)]:
    at=origins/24
    add('burst',at,.718,pan,speed)
    t=np.arange(rate*3)/rate
    # low shake and diffuse room reflections under the brief transient
    sub=np.sin(2*np.pi*((39 if speed==1 else 35)*t+1.57*(1-np.exp(-56*t))))
    add(sub*np.exp(-3.9*t*speed)*np.minimum(1,85*t),at+.01,.21)
    for side in [-1,1]:
        noise=rng.normal(size=len(t))
        reflection=filt(noise,[70,1450],'bandpass')*np.exp(-2.8*t*speed)*np.minimum(1.,13*t)
        add(reflection,at+.05,.34,side)
        add('glass',at+.052,.146,side*.87,speed*rng.uniform(.91,1.13))
    for i in range(6):
        add('burst',at+.076+i*.089,.14*np.exp(-i*.42),rng.uniform(-1.,1.),speed*1.07,1520)
    for i in range(63):
        # rubble, scattered hard transients, then a few much lighter settling ticks
        p=rng.uniform(-.93,.93)
        delay=.21+rng.gamma(1.95,.258)
        tm=at+delay*(1 if speed==1 else 2.53)
        amount=.123*np.exp(-delay*.95)
        if i%4==0:
            add('latch',tm,amount*.72,p,speed*rng.uniform(.52,1.4))
        else:
            add('pave',tm,amount*1.41,p,speed*rng.uniform(.49,1.39))
            ring=np.sin(t[:6800]*rng.uniform(6300.,28000.))*np.exp(-t[:6800]*rng.uniform(28.,100.))
            add(ring,tm+.043,amount*.43,p,speed)
    add('glass',at+(.43 if speed==1 else 1.47),.047,-.6,speed*.82)

bus[:6000]*=np.linspace(0,1,6000)[:,None]
bus[-25200:]*=np.linspace(1,0,25200)[:,None]
out=.945*np.tanh(1.72*bus)
wavfile.write(sys.argv[1],rate,np.int16(out*32766))
