"""The lute in the Mona Lisa's loggia: plucked strings (Karplus-Strong), a small wooden body, and a short piece of our own.

    <a python with numpy> art/sound/lute.py <folder>

It writes lute.wav, the piece, which runs round, and lute-0 to lute-5, the six open courses. ship.py packs them."""
import sys, numpy as np, wave
from pathlib import Path
R=44100; out=Path(sys.argv[1]); rng=np.random.default_rng(1503)
def string(f, secs, bright=.55, at=.17, loud=1.):
    n=int(secs*R); period=R/f; N=int(period-.5); frac=period-.5-N
    a=(1-frac)/(1+frac); e=rng.uniform(-1,1,N)
    # a fingertip, not a nail: the noise is softened; where the finger is takes out some partials
    k=np.exp(-np.arange(12)*(.35+bright)); k/=k.sum(); e=np.convolve(np.tile(e,2),k)[N:2*N]
    p=max(1,int(at*N)); e=e-np.roll(e,p); e/=np.abs(e).max()+1e-9
    y=np.zeros(n+N+2); y[:N]=e; loss=.5**(1/(f*(1.15*(196/f)**.55)))
    # block by block, a period less one at a time
    x=np.zeros(n+N+2); x[:N]=e; y[:]=0; prev_in=0.; prev_out=0.
    buf=e.tolist(); o=[0.]*n; i=0; last=0.; ai=ao=0.
    for t in range(n):
        v=buf[i]; s=loss*(.5*v+.5*last); last=v; q=a*s+ai-a*ao; ai=s; ao=q; buf[i]=q; o[t]=v; i+=1
        if i==N: i=0
    o=np.array(o)*loud; o[:40]*=np.linspace(0,1,40); o[-2000:]*=np.linspace(1,0,2000); return o
def body(x):
    # a few wooden resonances, and the room of a loggia
    n=len(x)+int(1.4*R); X=np.fft.rfft(x,n); f=np.fft.rfftfreq(n,1/R)
    H=.55+0j
    for f0,q,g in((118,7,1.0),(212,9,.9),(335,10,.55),(520,9,.35),(910,6,.25)): H=H+g*(1j*f*f0/q)/(f0*f0-f*f+1j*f*f0/q+1e-9)
    H=H/(1+(f/5200)**2); m=int(1.1*R); t=np.arange(m)/R; ir=rng.normal(0,1,m)*np.exp(-t*6.5); ir=np.convolve(ir,np.ones(5)/5,'same'); ir[:int(.011*R)]=0; ir*=.035
    return np.fft.irfft(X*H*(1+np.fft.rfft(ir,n)),n)
def save(n,x,peak=.8):
    x=x/np.abs(x).max()*peak; w=wave.open(str(out/(n+'.wav')),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close(); print(n,round(len(x)/R,2))
hz=lambda m:440*2**((m-69)/12)*2**(-1/12)
# six courses in the old tuning, fourths around a third, highest first as the scene counts them
for i,m in enumerate((67,62,57,53,48,43)):
    x=string(hz(m),3.2,.6)
    if i:
        d=int(.007*R); x[d:]+=.8*string(hz(m)*1.0011,3.2,.5)[:-d]
    b=body(x); b=b[:int(3.6*R)]; b[-6000:]*=np.linspace(1,0,6000); save(f'lute-{i}',b)
# the piece: ours, in G dorian, a walking pavan in three strains with divisions on the repeats
B=60/72.
strains=[
 [((43,58,62,67),[(67,1),(69,.5),(70,.5)]),((48,60,63,67),[(72,1),(70,1)]),((50,57,62,69),[(69,1.5),(67,.5)]),((50,57,62,66),[(66,2)]),((43,55,62,70),[(70,1),(69,.5),(67,.5)]),((53,57,60,69),[(65,1),(69,1)]),((46,58,62,70),[(70,1),(67,1)]),((50,57,62,66),[(66,1),(69,1)])],
 [((46,58,65,70),[(74,1),(72,.5),(70,.5)]),((53,57,65,69),[(72,1.5),(69,.5)]),((51,58,63,67),[(70,1),(67,1)]),((50,57,62,66),[(69,2)]),((48,55,63,67),[(67,1),(70,1)]),((43,58,62,67),[(69,.5),(70,.5),(67,1)]),((50,57,62,66),[(66,1.5),(67,.5)]),((43,55,59,67),[(67,2)])],
 [((55,58,62,67),[(74,2)]),((53,60,65,69),[(72,1),(74,.5),(72,.5)]),((46,58,62,70),[(70,1),(74,1)]),((50,57,62,66),[(69,2)]),((51,58,63,67),[(67,.5),(69,.5),(70,1)]),((48,55,63,67),[(72,1),(70,.5),(69,.5)]),((50,57,62,66),[(67,.5),(66,1),(64,.5)]),((43,55,59,67),[(67,2)])]]
ev=[]; t=.0
for s in strains:
    for rep in (0,1):
        for j,(ch,mel) in enumerate(s):
            ev.append((t,ch[0],.62)); ev.append((t+B*1.0,ch[1],.30))
            if rep: ev.append((t+B*.5,ch[2],.26)); ev.append((t+B*1.5,ch[2],.28))
            else: ev.append((t+B*.02,ch[2],.24))
            u=t
            for k,(m,d) in enumerate(mel):
                nxt=mel[k+1][0] if k+1<len(mel) else s[(j+1)%len(s)][1][0][0]
                if rep and d>=1 and (j%4)!=3:
                    step=1 if nxt>=m else -1; sc=[x for x in range(40,90) if x%12 in (7,9,10,0,2,4 if step>0 else 3,5)]
                    q=min(range(len(sc)),key=lambda z:abs(sc[z]-m)); line=[m,sc[q+1],m,sc[q-1]] if abs(nxt-m)<2 else [m,sc[q+step],sc[q+2*step],sc[q+step]]
                    for z,l in enumerate(line): ev.append((u+z*d*B/4,l,.62 if z==0 else .44))
                else: ev.append((u,m,.72))
                u+=d*B
            t+=2*B*(1.09 if j==7 else 1.03 if j==3 else 1.)
L=t; n=int((L+4)*R); mix=np.zeros(n); cache={}
for (u,m,v) in ev:
    d=2.6 if m<56 else 2.0; key=(m,v>.5,rng.integers(3))
    if key not in cache:
        x=string(hz(m),d,.62 if key[1] else .42)
        if m<67: q=int(.006*R); x[q:]+=.7*string(hz(m)*1.0010,d,.42)[:-q]
        cache[key]=x
    x=cache[key]; at=int(max(0,u+rng.normal(0,.007))*R); mix[at:at+len(x)]+=x*v*(1+rng.normal(0,.09))*(1. if m<60 else .92)
y=body(mix); loop=int(L*R); y=np.concatenate([y,np.zeros(max(0,2*loop-len(y)))]); z=y[:loop].copy(); tail=y[loop:2*loop]; z+=tail  # it runs round
save('lute',z,.72)
