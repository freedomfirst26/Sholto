
# Deterministic synthetic drum-and-bass-line loop for the native beat tracker's golden test.
# 48 kHz mono 16-bit WAV, 33 s, 124 BPM, 4/4, music starts at 0.5 s. Ours, no third-party audio.
import numpy as np, wave, sys
sr=48000; dur=33.0; bpm=124.0; start=0.5; beat=60/bpm
n=int(sr*dur); x=np.zeros(n); rng=np.random.RandomState(0)
def add(sig,t):
    i=int(round(t*sr)); j=min(n,i+len(sig))
    if i<n: x[i:j]+=sig[:j-i]
tk=np.arange(int(0.35*sr))/sr
kick=np.sin(2*np.pi*np.cumsum(50+70*np.exp(-tk/0.04))/sr)*np.exp(-tk/0.18)
ts=np.arange(int(0.2*sr))/sr
snare=(rng.randn(len(ts))*0.6+np.sin(2*np.pi*190*ts))*np.exp(-ts/0.07)
th=np.arange(int(0.06*sr))/sr
hat=np.diff(rng.randn(len(th)+1))*np.exp(-th/0.015)*0.25
tc=np.arange(int(1.2*sr))/sr
crash=np.diff(rng.randn(len(tc)+1))*np.exp(-tc/0.4)*0.25
chords=[(220.0,277.18,329.63),(196.0,246.94,293.66),(174.61,220.0,261.63),(196.0,246.94,293.66)]
nbeats=int((dur-start)/beat)
for b in range(nbeats):
    t=start+b*beat; bar=b//4; pos=b%4
    add(kick*0.9,t)
    if pos in (1,3): add(snare*0.5,t)
    add(hat,t); add(hat*0.6,t+beat/2)
    if pos==0:
        tb=np.arange(int(beat*1.5*sr))/sr; f0=chords[bar%4][0]/4
        add(np.sign(np.sin(2*np.pi*f0*tb))*0.18*np.exp(-tb/0.5),t)
        tp=np.arange(int(beat*4*sr))/sr
        add(sum(np.sin(2*np.pi*f*tp) for f in chords[bar%4])*0.05*np.minimum(1,tp/0.05),t)
        if bar%4==0: add(crash,t)
x=x/np.max(np.abs(x))*0.8
pcm=(x*32767).astype('<i2')
with wave.open(sys.argv[1],'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(pcm.tobytes())
print('beats', nbeats, 'first', start, 'period', beat)
