"""Cloud Post — original score and procedural effects. Requires Python 3 + numpy."""
from pathlib import Path
import wave
import numpy as np

out=Path(__file__).resolve().parent
(out/'SFX').mkdir(exist_ok=True)
R=48000
tau=2*np.pi
rng=np.random.default_rng(625)
def T(seconds): return np.arange(round(R*seconds))/R
def hz(n): return 440*2**((n-69)/12)
def osc(f): return np.sin(tau*np.cumsum(f)/R)
def env(t,a,r):
    return np.clip(t/a,0,1)*np.clip((t[-1]-t)/r,0,1)
def air(t,lo,hi):
    f=np.fft.rfftfreq(len(t),1/R)
    b=np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))*np.exp(-(f/hi)**2)*(1-np.exp(-(f/lo)**2)),n=len(t))
    return b/(b.std()+1e-9)
def place(y,a,s,vol=1,p=0):
    i=round(a*R)%len(y)
    if y.ndim==2 and s.ndim==1:
        s=s[:,None]*np.sqrt([1-p,1+p])
    v=s*vol
    k=min(len(y)-i,len(v))
    y[i:i+k]+=v[:k]
    if k<len(v):y[:len(v)-k]+=v[k:]
def room(y,amount=.13,loop=False):
    z=y.copy()
    for d in [.033,.052,.071,.086,.103,.141,.158,.195,.237,.272,.306,.363,.422,.477,.534,.657]:
        f=amount*np.exp(-d*5)
        for c in range(2):
            shift=int((d+rng.uniform(0,.008))*R)
            b=np.roll(y[:,1-c],shift)
            if not loop:b[:shift]=0
            z[:,c]+=f*b
    return z
def master(x,peak):
    y=np.tanh(x*1.1/np.max(abs(x)))
    return y*peak/np.max(abs(y))
def write(name,y):
    assert np.isfinite(y).all() and np.max(abs(y))<1
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((1 if y.ndim==1 else 2,2,R,len(y),'NONE',''))
        f.writeframes(np.rint(y*32767).astype('<i2').tobytes())
    print(name,round(len(y)/R,3),round(20*np.log10(np.sqrt(np.mean(y*y))),1),'dB RMS')

def pluck(n,d,kind):
    t=T(d);f=hz(n);low=kind=='bass'
    h=[1,.64,.29,.23,.12,.07,.04] if low else [.86,.51,.29,.22,.14,.08,.06,.03]
    phase=tau*f*(t-(.0002 if low else .00006)*np.exp(-t/.011))
    x=sum(v*np.sin(phase*j*(1+.000045*j*j)+j*.3)*np.exp(-t*(2+.8*j if low else 4+1.9*j)) for j,v in enumerate(h,1))
    x+=air(t,850,4400)*.11*np.exp(-t*135)
    return x*env(t,.003,.055)
def mallet(n,d=.55):
    t=T(d);w=tau*hz(n)*t
    return env(t,.002,.07)*(np.sin(w)*np.exp(-t*6.8)+.37*np.sin(3.98*w)*np.exp(-31*t)+.13*np.sin(6.05*w)*np.exp(-60*t))
def whistle(n,d):
    t=T(d);f=hz(n)*(1-.036*np.exp(-t/.021)+.0038*np.sin(tau*5.45*t)*np.clip((t-.05)*6,0,1))
    w=tau*np.cumsum(f)/R
    x=np.sin(w)+.099*np.sin(2*w)+.044*np.sin(3*w)+.018*air(t,1200,5800)
    return x*env(t,.025,.066)*(.76+.24*np.exp(-t*6))*(1-.12*t/d)
def reed(n,d):
    t=T(d);w=hz(n)*tau*t
    return env(t,.06,.085)*sum(a*np.sin(w*i*q+.3*i) for q in [.997,1.003] for i,a in enumerate([1,.38,.21,.11,.09,.035],1))*.5
def kit(k):
    t=T(.31)
    if k==0:return osc(62+113*np.exp(-t/.019))*np.exp(-t*17)*env(t,.002,.03)
    if k==1:return (air(t,550,4000)*.6+.43*osc(182+60*np.exp(-t/.02)))*np.exp(-t*24)*env(t,.004,.02)
    return air(t,4900,9800)*env(t,.012,.03)*np.exp(-t*34)

# Root, second bass note, compact offbeat voicing. 120 BPM, swung eighths.
chart=[
 (36,43,[55,60,64,69]),(33,40,[55,57,61,64]),(38,45,[53,57,60,65]),(31,38,[53,57,59,62]),
 (36,43,[52,55,60,64]),(40,35,[56,59,62,64]),(33,40,[55,57,60,64]),(43,38,[53,57,59,62]),
 (41,36,[53,57,60,64]),(42,39,[54,57,60,63]),(43,40,[52,55,60,64]),(33,40,[55,57,61,64]),
 (38,45,[53,57,60,65]),(31,38,[53,57,59,62]),(36,43,[52,57,60,64]),(38,43,[53,57,60,62])]
# Each triple gives swung eighth, MIDI pitch and held beats.
lead=[
 [(0,67,.42),(1,69,.30),(2,72,.82),(5,76,.32),(6,74,.38),(7,72,.31)],
 [(0,73,.77),(2,69,.46),(5,64,.3),(6,67,.32),(7,69,.29)],
 [(0,74,.84),(2,72,.32),(3,69,.30),(4,65,.68),(6,69,.36)],
 [(0,67,1.05),(3,62,.29),(4,64,.40),(5,65,.28),(6,67,.72)],
 [(0,67,.41),(1,69,.31),(2,72,.8),(5,76,.32),(6,74,.38),(7,72,.31)],
 [(0,71,.85),(2,68,.38),(3,71,.32),(4,76,1.08)],
 [(0,76,.49),(1,74,.32),(2,72,.7),(4,69,.46),(5,72,.29),(6,67,.82)],
 [(0,65,.45),(1,64,.30),(2,62,.76),(4,59,.4),(6,62,.39),(7,64,.3)],
 [(0,65,.82),(3,69,.32),(4,72,.49),(5,76,.31),(6,77,.81)],
 [(0,75,.65),(2,72,.42),(3,69,.31),(4,66,.41),(6,69,.57)],
 [(0,67,.41),(1,69,.29),(2,72,.8),(4,76,.72),(6,72,.33)],
 [(0,73,1.13),(3,76,.31),(4,79,.44),(5,76,.32),(6,73,.65)],
 [(0,74,.72),(2,69,.40),(3,72,.33),(4,77,.80),(6,76,.45),(7,74,.32)],
 [(0,71,.82),(2,67,.44),(3,69,.28),(4,71,.36),(5,74,.32),(6,77,.70)],
 [(0,76,.44),(1,72,.32),(2,67,.72),(4,69,.41),(5,67,.29),(6,64,.71)],
 [(0,62,.5),(1,65,.32),(2,69,.8),(4,67,.53),(6,59,.29),(7,62,.29)]]
y=np.zeros((32*R,2))
def beat(i):return (i//2+.585*(i%2))*.5
for b,(bass,fifth,ch) in enumerate(chart):
    def play(q,x,v,p=0):place(y,b*2+q+rng.uniform(-.004,.004),x,v*rng.uniform(.94,1.04),p)
    play(0,pluck(bass,.85,'bass'),.23)
    play(1,pluck(fifth,.72,'bass'),.204)
    if b%4 in (1,3):play(1.79,pluck(chart[(b+1)%16][0]-1,.205,'bass'),.104)
    for i in ([1,2,5,6] if b%2==0 else [2,3,5,6,7]):
        chord=[53,55,59,62] if b==15 and i>=4 else ch
        for j,n in enumerate(chord if i%2==0 else chord[::-1]):
            play(beat(i)+.008*j,pluck(n,.195 if i%2 else .265,'uke'),.052 if i%2 else .081,-.34)
    for i in range(8):
        if b==15 and i>=4:continue
        if i%2==0:play(beat(i),kit((i//2)%2),.161 if i%4==0 else .088)
        play(beat(i),kit(2),.031 if i%2 else .018,.42)
    for i,n,d in lead[b]:
        if 8<=b<12:
            play(beat(i),mallet(n,.78),.219,.25)
            play(beat(i),reed(n-12,d*.5+.08),.096,-.12)
        else:
            play(beat(i),whistle(n,d*.5+.029),.168*(.86 if n>=76 else 1),-.06)
            if i==0 or b in (6,12,14):play(beat(i),mallet(n-12,.69),.097,.32)
    if b in [1,3,5,7,9,11,13,15]:
        for j,n in enumerate([ch[1],ch[2],ch[3]]):
            play(beat(5+j),mallet(n+12),.091,.32)
    if 4<=b<8 or 12<=b<15:
        for n in ch[1:]:play(.29,reed(n-12,1.43),.026,.25)
music=master(room(y,.19),.67)
write('01_SunnySidePost_Loop',music)

# UI cues, tactile layers and bird calls. No sampled audio.
cues={}
def fx(name,d,peak=.68):
    s=np.zeros(len(T(d)))
    cues[name]=(s,peak)
    return s
def blip(start,end,d,decay=5):
    t=T(d)
    return osc(end+(start-end)*np.exp(-4.7*t/d))*env(t,.003,.02)*np.exp(-decay*t/d)
def rustle(d,lo,hi):
    t=T(d)
    return air(t,lo,hi)*np.sin(np.pi*t/d)**1.65*(.73+.27*np.cos(119*t))
def chime(n,d):
    t=T(d);w=tau*hz(n)*t
    return env(t,.002,.07)*(np.sin(w)+.31*np.sin(2.006*w)*np.exp(-4*t)+.25*np.sin(3.9*w)*np.exp(-9*t))*np.exp(-4*t/d)
for j,n in enumerate([72,76,79]):
    s=fx('Pick_'+str(j+1),.48)
    place(s,.003,blip(400,110,.135),.71)
    place(s,.017,rustle(.035,1200,5500),.17)
    place(s,.025,mallet(n,.41),.77)
    place(s,.045,chime(n+12,.38),.23)
s=fx('Undo',.27,.52)
place(s,0,blip(760,240,.23,2.9),.74)
place(s,.09,blip(420,157,.155),.61)
s=fx('Wrong_Bird',.59,.54)
for start,f in [(0,905),(.192,668)]:
    t=T(.18)
    place(s,start,osc(f*(.68+.37*np.sin(19*t)+.03*np.sin(88*t)))*env(t,.023,.07))
    place(s,start,rustle(.14,1050,5000),.052)
s=fx('Page',.375,.43)
for a,d in [(0,.175),(.081,.196),(.19,.12)]:place(s,a,rustle(d,1050,6800),.46)
place(s,.241,blip(210,111,.115),.91)
s=fx('Stamp',.32,.84)
place(s,0,blip(910,362,.065),.63)
place(s,.043,blip(235,86,.23),1.13)
place(s,.044,rustle(.067,540,4700),.38)
place(s,.11,blip(430,197,.088),.35)
s=fx('Cash',.91,.54)
for i,n in enumerate([79,84,88]):place(s,i*.071,chime(n,.72),.55 if i<2 else .36)
s=fx('Depart',1.83,.68)
t=T(1.72)
place(s,0,air(t,170,1700)*np.sin(t*np.pi/1.72)**2*(.55+.45*np.sin(tau*(10*t+5*t*t))),.245)
for start,d,f in [(.12,.24,392),(.4,.63,523.25)]:
    t=T(d)
    w=np.cumsum(f*(1-.145*np.exp(-t/.028)-.105*(t/d)**5))*tau/R
    place(s,start,(np.sin(w)+.27*np.sin(w*2)+.12*np.sin(w*3))*env(t,.026,.13),.71)
    place(s,start,np.sin(w*.5)*env(t,.035,.14),.35)
s=fx('Hatch',.68,.81)
place(s,.01,blip(330,68,.31),.81)
place(s,.092,rustle(.39,160,2200),.32)
place(s,.11,blip(95,550,.48,2.87),.49)
for j in range(3):
    s=fx('Burst_'+str(j+1),.42,.51)
    place(s,0,rustle(.25,380,3200),[.14,.27,.19][j])
    for i in range([5,3,4][j]):
        f=rng.uniform(200,605)
        a=.009+i*.044+rng.uniform(0,.014)
        if j==0:place(s,a,blip(f*.68,f*1.38,.13,4.4),.62-i*.058)
        if j==1:
            place(s,a,rustle(.055,1150,4900),.18)
            place(s,a,blip(f*1.3,f*.7,.12),.8-i*.1)
        if j==2:place(s,a,mallet([72,67,79,76][i],.215),.58-i*.075)
s=fx('LastParcel',.72,.62)
for a,f in [(0,166),(.22,211),(.351,274),(.428,337)]:
    place(s,a,blip(f*1.3,f,.159),.8*np.exp(-a*3))
place(s,.495,blip(629,1120,.165),.24)
for k,(s,lev) in cues.items():
    cues[k]=master(s,lev);write('SFX/'+k,cues[k])

# Audition: page, three goods, bird complaint, seal, departure, reward, overflow.
demo=music[:16*R].copy()
duck=np.ones(len(demo))
for a,b in [(1.8,5.4),(6.05,8.83),(10,13.75)]:
    m=np.arange(len(demo))/R
    duck-=.25*np.clip((m-a+.13)/.13,0,1)*np.clip((b+.32-m)/.32,0,1)
demo*=duck[:,None]*.78
events=[(1.9,'Page',.58,-.32),(2.48,'Pick_1',.66,-.22),(3.02,'Wrong_Bird',.55,.25),(3.92,'Pick_2',.65,0),(4.46,'Pick_3',.65,.21),(5.04,'Stamp',.69,0),(6.04,'Depart',.66,.17),(8.02,'Cash',.64,.26),(9.96,'Hatch',.75,0),(13.01,'LastParcel',.77,0),(14.12,'Cash',.57,-.1)]
for i in range(10):events.append((10.19+i*.25,'Burst_'+str([1,3,2,1,2,3,2,1,3,1][i]),[.49,.39,.36,.35,.35,.30,.30,.29,.31,.24][i],np.sin(i*1.6)*.55))
for a,k,v,p in events:place(demo,a,cues[k],v,p)
demo=master(room(demo,.066,False),.87)
demo[-R:]*=np.linspace(1,0,R)[:,None]**1.4
demo[:900]*=np.linspace(0,1,900)[:,None]
write('00_CloudPost_Preview',demo)
