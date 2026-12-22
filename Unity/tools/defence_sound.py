"""Regenerate the seven original mono cues for chapter two (Python 3, numpy, scipy).

The seamless layers have integral cycle counts. Filtering in Fourier space lets the
wind, engine and rotor tails wrap without discontinuities on the loop boundary.
"""
from pathlib import Path
import wave
import numpy as np
from scipy import signal

DEST = Path(__file__).resolve().parents[1]/'Assets/Northline/Resources'
R = np.random.default_rng(927)
SR = 22050
TAU = np.pi * 2


def clock(seconds):
    return np.arange(int(SR * seconds)) / SR


def noise(t, low, high):
    x = np.fft.rfft(R.normal(size=len(t)))
    f = np.fft.rfftfreq(len(t), 1/SR)
    x *= 1/np.sqrt(1+(f/high)**8+(low/np.maximum(f, .001))**8)
    x = np.fft.irfft(x, n=len(t))
    return x / x.std()


def tone(t, hz, phase=0):
    return np.sin(t * (hz * TAU) + phase)


def write(name, x, edge=False, peak=.89):
    if edge:
        n = int(.018*SR)
        x[:n] *= np.linspace(0, 1, n)
        x[-n:] *= np.linspace(1, 0, n)
    x = np.tanh(x / max(.0001, x.std()) * .26)
    with wave.open(str(DEST/('Story'+name+'.wav')), 'wb') as f:
        f.setparams((1, 2, SR, 0, 'NONE', 'not compressed'))
        f.writeframes(np.round(peak * 32767 * x / abs(x).max()).astype('<i2').tobytes())


def landscape():
    t = clock(6)
    # Cold air through branches, a few skittering dry leaves.
    gust = .6 + .12*tone(t, .5) + .23*tone(t, 1/6, 2)
    leaves = np.maximum(noise(t, .7, 11), 0)
    wind = gust*(noise(t, 85, 300) + .23*noise(t, 360, 965) + .077*noise(t, 2300, 6100)*leaves)
    write('Wind', wind, peak=.6)
    envelope = .6+.09*tone(t, 1/3)+.055*tone(t, 1/6)+.08*noise(t,.1,9)
    fire = envelope*(.8*noise(t, 51, 270) + .35*noise(t, 900, 6200))
    for center,level in zip(R.uniform(.1, 5.91, 114), R.uniform(.3, 3, 114)):
        n = int(center*SR)
        attack = clock(.06)
        fire[n:n+len(attack)] += level * noise(attack, 720, 5900)*np.exp(-attack*R.uniform(95,500))
    write('Fire', fire)

    t = clock(4)
    p = TAU * t * 18 + .14*tone(t, .75) + .36*tone(t, 1.25)
    blade = np.exp((np.cos(p)-1)*2.8)
    rotor = (.55+blade)*(.34*tone(t, 54) +.22*tone(t, 90)+.15*noise(t, 65, 420))
    rotor += blade*(.32*noise(t, 90, 135) + .14*noise(t, 700, 1700)) + .029*tone(t, 421, 4*tone(t, .25))
    rotor += .23*tone(t, 36) + .08*noise(t, 70, 140)
    write('Rotor', rotor)
    # Rattling plates over a low engine and a distant rising turbine.
    warp = .43*tone(t,.5) + .15*tone(t,1) + .68*tone(t, .25)
    track = .43*tone(t, 51, warp) + .27*tone(t, 102, 2*warp)+.58*noise(t, 60, 155)
    rattle = np.exp((np.cos(TAU*t*8.25+warp)-1)*4)
    track += rattle*(.3*noise(t,510,1530)+.33*tone(t,229, 4*warp)+.8*noise(t,83,330))
    track += .053*tone(t, 1141, 19*warp) + .087*tone(t, 477, 10*warp)
    write('Tracks', track)


def story():
    t = clock(5.8)
    ring = (.35*noise(t, 75, 420)+tone(t, 2238, 1.5*tone(t,1.1))+.09*tone(t,2480))*np.exp(-t*.55)
    write('Ring',ring,edge=True,peak=.36)
    t = clock(3.6)
    burst = noise(t, 40, 156) + .42*noise(t,80,430)+.3*np.sin(TAU*(t*40+8*(1-np.exp(-t*7))))
    burst = burst*np.exp(-t*1.6)*np.minimum(1,30*t)
    write('Rumble',burst,edge=True)
    t = clock(4)
    # The clocks have slipped out of sync. Leave actual silence in the hall.
    alarm = np.zeros_like(t)
    for start,hz,level in [(.28,1270,.81),(.53,1270,.71),(.66,1574,.24),(1.52,1270,.77),
                           (1.77,1270,.7),(2.21,1574,.25),(2.81,1270,.69),(3.06,1270,.59)]:
        p = np.maximum(0,t-start)
        alarm += level * (tone(p, hz)+.16*tone(p, 2*hz)) * np.minimum(p*155,1) * np.exp(-p*13)
    ir = np.exp(-t*9.5)*R.normal(size=len(t))*.012
    ir[:int(.013*SR)]=0
    write('Alarm',alarm + signal.fftconvolve(alarm,ir)[:len(t)],edge=True,peak=.54)


if __name__ == '__main__':
    landscape()
    story()
