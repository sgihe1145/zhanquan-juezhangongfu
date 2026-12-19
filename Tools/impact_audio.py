"""Rebuild the Unity shot bank from the project's original mono effects. Standard library only."""
from array import array
from math import sin, exp, tau, tanh
from pathlib import Path
from random import Random
import wave

ROOT = Path(__file__).resolve().parents[1]
BANK = ROOT / 'Unity/Assets/Northline/Resources'
RATE = 44100


def read(name, pitch):
    with wave.open(str(ROOT / 'Client/art' / (name + '.wav')), 'rb') as f:
        data = array('h', f.readframes(f.getnframes()))
        step = pitch * f.getframerate() / RATE
    def sample(i):
        j = i * step
        k = int(j)
        return (data[k] + (j-k)*(data[k+1]-data[k])) / 32768 if 0 <= k < len(data)-1 else 0
    return sample


def build(index, pitch, bass, life, snap, bolt):
    rng = Random(7620+index)
    blast = index == 4
    duration = 2.1 if blast else 1.14
    body = read('burst' if blast else 'report', pitch)
    action = read('latch', 1.21*pitch)
    delayed = [int(RATE*d) for d in (.053,.084,.149,.222)]
    raw = []
    low = mid = previous = 0
    out = array('h')
    for i in range(int(RATE*duration)):
        t = i/RATE
        n = rng.uniform(-1,1)
        low += .026*(n-low)
        mid += .196*(n-mid)
        edge = n - previous
        previous = n
        # A sharp attack, short descending low transient, and less tonal midrange.
        phase = tau*bass*(t+.013*(1-exp(-t*122)))
        thud = (.44*sin(phase)+.27*sin(phase*1.47)+2.1*low)*exp(-t/life)
        transient = snap*(.3*edge*exp(-t*163)+mid*2.25*exp(-t*35))
        direct = body(i)*.76 + transient + thud
        if blast:
            direct += (2.8*low+.65*mid)*exp(-t*3.8)
        else:
            direct += .22*action(i-int(RATE*bolt))
        raw.append(direct)
        tail = sum(raw[i-d]*weight for d,weight in zip(delayed,(.14,-.115,.084,.043)) if i>=d)
        result = tanh(1.43*(direct+tail))*min(1.,t*5400,(duration-t)*24)
        out.append(round(result*29490))
    with wave.open(str(BANK/('Impact'+str(index)+'.wav')), 'wb') as f:
        f.setparams((1,2,RATE,0,'NONE','not compressed'))
        f.writeframes(out.tobytes())


if __name__ == '__main__':
    for idx, args in enumerate(((.92,94,.058,1.02,.035), (1.26,136,.035,.89,.022),
                                (.69,72,.092,1.28,.19), (1.12,118,.046,1.17,.048),
                                (.92,57,.164,.77,0), (1.04,84,.067,.98,.042))):
        build(idx,*args)
