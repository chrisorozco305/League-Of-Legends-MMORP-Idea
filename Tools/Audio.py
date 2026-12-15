"""Regenerate the village sound set with Python + NumPy (bundled with Blender).
All synthesis and score here are original. No input samples needed.
"""
from pathlib import Path
import wave
import numpy as np

out=Path(__file__).resolve().parents[1]/'Assets/Resources/Village/Audio'
out.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(62031)
rate=24000
tau=2*np.pi

def time(d):
    return np.arange(round(rate*d))/rate

def noise(t,cut):
    # Interpolated random control signal
    n=max(3,round(len(t)*cut/rate))
    return np.interp(t,np.linspace(0,len(t)/rate,n),rng.normal(size=n))

def env(t,a=.006,d=.3):
    return (1-np.exp(-t/a))*np.exp(-t/d)*np.minimum(1,(t[-1]-t)/.025)

def osc(freq):
    return np.sin(np.cumsum(freq)*tau/rate)

def start(d):
    global track
    track=np.zeros(round(rate*d))

def add(at,y):
    idx=round(at*rate)
    n=min(len(y),len(track)-idx)
    track[idx:idx+n]+=y[:n]
    if n<len(y): track[:len(y)-n]+=y[n:]

def save(name,wet=.11):
    signal=track.copy()
    for i,k in enumerate((.049,.075,.123,.189,.277,.364)):
        signal+=np.roll(track,int(rate*k))*wet*(.81**i)
    signal-=np.mean(signal)
    signal=np.tanh(signal*1.34/max(abs(signal.min()),signal.max()))
    print(name,round(len(track)/rate,3),round(np.std(signal),3))
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((1,2,rate,0,'NONE','NONE'))
        f.writeframes((signal*30000).astype('<i2').tobytes())

def hz(note):
    return 440*2**((note-69)/12)
def pluck(note,damp=.32):
    t=time(damp*6)
    w=t*tau*hz(note)
    y=sum(np.sin(w*h*(1+.00016*h*h))*a*env(t,.002,damp/(1+.38*(h-1)))
          for h,a in enumerate((1,.39,.25,.086,.11,.04,.052),1))
    return y+.1*noise(t,2700)*env(t,.001,.011)

def pipe(note,length):
    t=time(length)
    pitch=hz(note)*(1-.021*np.exp(-t/.021)+.003*np.sin(tau*5.5*t))
    phase=np.cumsum(pitch)*tau/rate
    y=np.sin(phase)+.19*np.sin(phase*2)+.09*np.sin(phase*3)+.023*noise(t,4100)
    return y*env(t,.042,1.9)*np.minimum(1,(t[-1]-t)/.115)

def thud(f,decay):
    t=time(decay*7)
    return osc(f*(1+1.85*np.exp(-t/.026)))*env(t,.002,decay)

# 24 bars in 6/8. The second part answers the pipe with a high plucked melody.
chords={
'D':[38,50,57,62,66,69], 'G':[43,50,55,59,62,67],
'B':[35,47,54,59,62,66], 'A':[45,52,57,61,64,69],
'E':[40,52,55,59,64,67], 'F':[42,49,54,57,61,66]}
melody=[
[74,0,76,78,0,81],[79,0,78,76,74,0],[71,0,74,78,0,76],[73,0,0,0,69,73],
[74,0,76,78,81,83],[79,0,78,76,0,74],[76,0,73,69,0,73],[74,0,0,0,0,0],
[78,0,81,83,0,81],[79,78,74,71,0,0],[69,0,74,76,78,0],[76,0,0,73,0,76],
[78,81,78,74,0,71],[74,0,76,79,0,78],[76,0,71,73,0,0],[69,0,0,0,0,0],
[74,0,0,78,0,81],[83,0,81,79,78,74],[76,0,79,78,0,74],[73,0,0,0,0,69],
[71,0,74,78,0,76],[74,0,71,67,0,71],[69,0,73,76,0,73],[74,0,0,0,0,0]]
start(48)
for i,c in enumerate('DGBADGAD'+'BGDABGEA'+'DG EABGAD'.replace(' ','')):
    at=i*2
    notes=chords[c]
    for j,k in enumerate(([1,3,4,2,4,3],[1,2,3,4,2,3],[1,3,2,5,4,2])[i%3]):
        add(at+j/3+rng.uniform(.001,.013),pluck(notes[k])*rng.uniform(.26,.37))
    add(at,.44*pluck(notes[0],.59))
    if i>=4 and i<23:
        add(at,.25*thud(78,.12))
        add(at+1,.14*thud(127,.106))
        for j in (2,3,5):
            t=time(.17)
            y=noise(t,16000)
            add(at+j/3,.053*np.diff(y,prepend=0)*env(t,.009,.032))
    for j,n in enumerate(melody[i]):
        if not n: continue
        beats=next((k-j for k in range(j+1,6) if melody[i][k]),6-j)
        note=pipe(n,min(1.4,beats/3+.022)) if not 8<=i<16 else pluck(n,.39)
        add(at+j/3+.012,.48*note)
save('music',.206)

start(31)
t=time(31)
track+=(noise(t,310)*.52+noise(t,1660)*.18+noise(t,8000)*.078)*(.9+.28*np.sin(tau*4*t/31)+.12*np.sin(tau*9*t/31))*np.minimum(1,np.minimum(t,31-t)*4)
for at in [1,3.5,9.6,10.9,17,22.1,28]:
    pitch=rng.uniform(1500,2200)
    for j in range(rng.integers(2,6)):
        t=time(rng.uniform(.09,.2))
        u=t/t[-1]
        f=pitch*(1+rng.uniform(.16,.5)*np.sin(u*4)+.035*np.sin(109*t))
        add(at+j*.21,.92*osc(f)*np.sin(np.pi*u)**2)
save('ambience')

def voice(name,sequence,grit=.01):
    start(1.6)
    at=.02
    for f,g,d,formant in sequence:
        t=time(d)
        u=t/d
        pitch=np.linspace(f,g,len(t))*(1+.099*np.sin(4*u)+grit*noise(t,68))
        p=np.cumsum(pitch)*tau/rate
        y=sum(np.sin(h*p)*(.53/h+.49*np.exp(-((h*pitch-formant)/240)**2)+.23*np.exp(-((h*pitch-1760)/336)**2)) for h in range(1,16))
        add(at,(y+noise(t,2900)*grit*2)*np.sin(np.pi*u)**.76)
        at+=d+.036
    save(name,.08)
voice('talk',[(229,275,.133,580),(263,193,.16,800),(253,307,.22,420)])
voice('baker',[(152,194,.21,410),(179,159,.092,670),(154,119,.26,470)])
voice('knight',[(113,138,.19,670),(121,87,.231,510)],.026)
voice('wolf',[(180,322,.31,490),(342,216,.92,390)],.024)
voice('pig',[(124,212,.14,856),(147,89,.27,890)],.16)
voice('hurt',[(156,96,.214,566)],.05)
voice('death',[(174,73,.551,536)],.08)

def air(d,cut,attack,decay):
    t=time(d)
    return noise(t,cut)*env(t,attack,decay)

start(.37)
add(0,.74*thud(104,.05))
add(.01,.5*air(.31,1260,.003,.041))
add(.08,.31*air(.24,5100,.013,.034))
save('step',0)
start(.29)
add(0,pluck(81,.037))
save('click',.025)

for key,notes in [('level',[62,69,74,78,81,86]),('quest',[71,74,81]),('passive',[76,88]),('w',[66,69,73,78,81])]:
    start(2.9)
    for i,n in enumerate(notes):
        add(.106*i,pluck(n,.37))
    if key=='w':
        add(.03,1.6*pipe(66,1.4))
        add(.23,.92*pipe(73,1.32))
    save(key,.2)

start(.85)
add(0,thud(109,.1))
add(0,air(.78,1430,.049,.096))
add(.08,.39*air(.51,7136,.036,.067))
save('attack')

start(.7)
add(0,thud(85,.074))
add(.01,.64*air(.42,4410,.001,.05))
add(.03,.32*air(.56,520,.014,.077))
save('hit')

start(1.3)
t=time(.71)
add(0,osc(241+1912*np.exp(-t/.11))*env(t,.007,.12))
add(0,air(.61,7520,.019,.077))
add(.01,.6*thud(164,.078))
save('q',.17)

start(1.7)
t=time(1.24)
for f in (147,221,294,371,588):
    add(0,.36*osc(f*(1+1.2*np.exp(-t/.092)))*env(t,.004,.251))
add(0,air(.65,2389,.031,.13))
add(.043,1.36*thud(61,.19))
save('e',.19)

start(3.25)
t=time(.8)
add(0,(osc(880-790*t)+noise(t,1250))*t**2)
add(.8,2.1*thud(58,.325))
add(.8,1.12*air(1.03,3902,.001,.185))
add(.8,1.4*air(2.39,452,.021,.47))
for i in range(28):
    add(.81+rng.uniform(0,1.12),.28*air(.28,5621,.001,.027))
save('r',.14)
