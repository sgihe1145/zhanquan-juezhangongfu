from pathlib import Path
import numpy as np, wave
from scipy.signal import butter,sosfilt
d=Path('../Client/art')
sr=32000
rng=np.random.default_rng(4421)
def timeline(t):return np.arange(int(sr*t))/sr
def noise(t,f,mode='lowpass'):
 y=sosfilt(butter(3,f,mode,fs=sr,output='sos'),rng.normal(size=len(t)))
 return y/np.std(y)
def tone(phi):return np.sin(2*np.pi*phi)
def write(n,y,g=.65):
 with wave.open(str(d/(n+'.wav')),'wb') as f:
  f.setparams((1,2,sr,len(y),'NONE',''))
  f.writeframes(np.int16(y/np.max(np.abs(y))*g*32000).tobytes())
t=timeline(.33)
write('step',(.44*noise(t,170)+.24*noise(t,[500,4200],'bandpass'))*np.exp(-t*31)*np.minimum(1,t*390)+noise(t,990)*np.exp(-np.square((t-.064)*44))*.105)
write('pave',(.68*noise(t,260)+.32*noise(t,[1100,6500],'bandpass'))*np.exp(-t*41)*np.minimum(1,t*390)+noise(t,2900)*np.exp(-np.square((t-.041)*53))*.112)
t=timeline(.54)
write('ping',(.4*tone(158*t-23*np.exp(-t*55))+.22*tone(359*t-42*np.exp(-t*27))+.23*noise(t,1580))*np.exp(-t*11)*np.minimum(t*750,1)+.4*noise(t,7570)*np.exp(-t*135))
write('tag',(tone(1140*t)+tone(1460*t))*.22*np.exp(-t*25)+.2*noise(t,6300)*np.exp(-t*90))
write('notice',tone(588*t)*np.exp(-t*12)+tone(880*t)*np.exp(-np.maximum(0,t-.088)*12)*(t>.088))
write('absorb',noise(t,440)*np.exp(-t*13)+.27*noise(t,4600)*np.exp(-t*38))
t=timeline(17)
write('district',(.4*noise(t,[60,188],'bandpass')+.06*noise(t,1100)+.012*noise(t,4800))*(1+.24*tone(t*3/17))+.052*tone(58*t)+.06*tone(t*85+tone(t*.22))*.5*(1+tone(t*2/17)),.29)
