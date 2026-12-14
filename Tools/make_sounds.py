"""Makes every sound and both songs of Flag Wars: Empire from plain maths. Needs numpy and ffmpeg."""
import sys,os,subprocess,wave
import numpy as np
OUT=sys.argv[1]; WAV=sys.argv[2]; SR=44100
R=np.random.default_rng(1914)
t_=lambda s:np.arange(int(s*SR))/SR
noise=lambda s:R.standard_normal(int(s*SR))
def band(x,lo,hi,soft=0.35):          # keep only these tones, with soft edges
    n=len(x); x=np.concatenate([x,np.zeros(SR//4)]) # silence after it, or the end would echo the start
    f=np.fft.rfftfreq(len(x),1/SR); g=np.ones(len(f)); lf=np.log2(np.maximum(f,1))
    if lo: g*=1/(1+np.exp(-(lf-np.log2(lo))/soft*4))
    if hi: g*=1/(1+np.exp((lf-np.log2(hi))/soft*4))
    return np.fft.irfft(np.fft.rfft(x)*g,len(x))[:n]
def conv(x,h):
    n=len(x)+len(h)-1; m=1<<(n-1).bit_length()
    return np.fft.irfft(np.fft.rfft(x,m)*np.fft.rfft(h,m),m)[:n]
def room(sec,lo=80,hi=5000,seed=1):
    r=np.random.default_rng(seed); t=t_(sec); h=r.standard_normal(len(t))*np.exp(-t*6.9/sec); h=band(h,lo,hi); return h/np.sqrt((h**2).sum())
def add(a,b,at=0.0,g=1.0):
    i=int(at*SR); n=min(len(b),len(a)-i)
    if n>0: a[i:i+n]+=b[:n]*g
def fade(x,s=0.02):
    n=int(s*SR); x[-n:]*=np.linspace(1,0,n); return x
def save(name,x,peak=0.9,q=4):
    x=x/np.abs(x).max()*peak; st=x.ndim==2
    d=(np.clip(x,-1,1)*32767).astype('<i2'); p=f"{WAV}/{name}.wav"
    with wave.open(p,'wb') as w: w.setnchannels(2 if st else 1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((d.T.reshape(-1) if st else d).tobytes())
    subprocess.run(["ffmpeg","-v","error","-y","-i",p,"-c:a","libvorbis","-q:a",str(q),f"{OUT}/{name}.ogg"],check=True)

# ---------- Bombs and guns ----------
def blast(sec,deep,drive,crack):
    t=t_(sec); n=len(t)
    f=deep*(0.32+0.68*np.exp(-t*7)); sub=np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-t*3.4/sec*1.6)
    x=noise(sec); low=band(x,25,160)*np.exp(-t*4.2/sec); mid=band(x,180,1400)*np.exp(-t*7/sec); top=band(x,900,7000)*np.exp(-t*26/sec)
    unit=lambda v:v/np.abs(v).max()
    y=0.6*sub+0.8*unit(low)+1.9*unit(mid)+1.5*crack*unit(top)
    rumble=band(noise(0.1+sec),18,90)[:n]; wob=np.abs(band(R.standard_normal(n),None,9)); y+=0.4*unit(rumble)*unit(wob)*np.exp(-t*3/sec)
    for _ in range(int(16*sec)):                       # falling bits
        a=R.uniform(.12,.75)*sec; d=band(noise(.05),600,5000)*np.exp(-t_(.05)*90); add(y,d/np.abs(d).max(),a,R.uniform(.02,.09)*(1-a/sec))
    y[:60]*=np.linspace(0,1,60); y=np.tanh(y*drive)
    w=conv(y,room(sec*.7,50,2200,int(deep)))[:n]; return fade(y+0.35*w/np.abs(w).max(),.25*sec)
for i,a in enumerate([(1.7,95,1.6,.6),(1.9,82,1.8,.5),(1.6,110,1.5,.75),(2.0,75,1.7,.45)]): save(f"boom{i+1}",blast(*a))
for i,a in enumerate([(3.2,66,2.3,.6),(3.5,56,2.5,.5)]): save(f"bigboom{i+1}",blast(*a))
def cannon(deep):
    s=1.5; t=t_(s); f=deep*(.3+.7*np.exp(-t*22)); y=np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-t*7)*1.2
    c=band(noise(s),300,5000)*np.exp(-t*38); b=band(noise(s),60,500)*np.exp(-t*9); y+=c/np.abs(c).max()*.8+b/np.abs(b).max()*.8
    y[:30]*=np.linspace(0,1,30); y=np.tanh(y*1.9); w=conv(y,room(1.2,80,1800,int(deep)))[:len(t)]; return fade(y+.5*w/np.abs(w).max(),.3)
for i,d in enumerate([170,145,195]): save(f"cannon{i+1}",cannon(d))
def rifle(bright,s=.7):
    t=t_(s); c=band(noise(s),bright,11000)*np.exp(-t*140); b=band(noise(s),180,1600)*np.exp(-t*48); th=np.sin(2*np.pi*np.cumsum(60+170*np.exp(-t*60))/SR)*np.exp(-t*40)
    y=c/np.abs(c).max()+.9*b/np.abs(b).max()+.7*th; y[:12]*=np.linspace(0,1,12); y=np.tanh(y*1.8)
    w=conv(y,room(.6,200,3500,int(bright)))[:len(t)]; return fade(y+.42*w/np.abs(w).max(),.2)
for i,b in enumerate([1500,1900,1300,2300]): save(f"rifle{i+1}",rifle(b))
for i,(n,rate,b) in enumerate([(7,11,1500),(11,12.5,1800),(5,9.5,1200),(15,13.5,2000)]):
    y=np.zeros(int((n/rate+.7)*SR))
    for k in range(n): add(y,rifle(b*R.uniform(.92,1.08)),max(0,k/rate+R.uniform(-.005,.005)),R.uniform(.8,1))
    save(f"gun{i+1}",y)
for i,(s,c) in enumerate([(1.3,900),(1.1,1250)]):      # a rocket goes up
    t=t_(s); out=np.zeros(len(t)); u=t/s
    for k in range(6):
        fc=c*(0.5+.35*k); e=np.exp(-((u-(.12+.1*k))/.2)**2); out+=band(noise(s),fc*.75,fc*1.35)*e*(1-.08*k)
    out+=band(noise(s),60,260)*np.exp(-u*5)*1.2; out[:400]*=np.linspace(0,1,400); save(f"rocket{i+1}",fade(out*np.clip((1-u)*3,0,1)))
t=t_(2.2); e=np.clip(t/.18,0,1)*np.clip((2.2-t)/.6,0,1); h=sum(np.sin(2*np.pi*f*k*t+k)/k**1.25 for f in (98,123.5,98.6) for k in range(1,14))
w=conv(h*e,room(1.5,80,1500,5))[:len(t)]; save("horn",band(h*e+.4*w/np.abs(w).max()*np.abs(h).max(),60,1400))
t=t_(.09); save("click",np.sin(2*np.pi*(900*t-2500*t*t))*np.exp(-t*70)+.25*band(noise(.09),1500,6000)*np.exp(-t*160),.5)

# ---------- Instruments for the songs ----------
NOTE={n:i for i,n in enumerate("C C# D D# E F F# G G# A A# B".split())}; NOTE.update({"Db":1,"Eb":3,"Gb":6,"Ab":8,"Bb":10})
hz=lambda s:440*2**((NOTE[s[:-1]]+12*(int(s[-1])+1)-69)/12)
def env(t,d,a,r): return np.clip(t/a,0,1)*np.clip((d+r-t)/r,0,1)
def tone(f,t,amps,vib=0,rate=5.3,ph=0):
    p=2*np.pi*f*t+vib*np.sin(2*np.pi*rate*t+ph)*np.clip(t*2.2,0,1); y=np.zeros(len(t))
    for k,a in enumerate(amps,1):
        if f*k>15000: break
        y+=(a if np.ndim(a) else float(a))*np.sin(k*p+ph*k*1.7)
    return y
def strings(f,d,a=.12,r=.35,bright=1.0):
    t=t_(d+r); y=np.zeros(len(t)); top=max(6,min(40,int(5200*bright/f)))
    amps=[1/k*np.exp(-(k*f/(3000*bright))**1.3) for k in range(1,top)]
    for c in (-7,-3,2,6): y+=tone(f*2**(c/1200),t,amps,.010*f/100,5+c*.06,c*1.3)
    return y*env(t,d,a,r)/4
def brass(f,d,loud=1.0):
    r=.14; t=t_(d+r); b=np.clip(t/.07,0,1)*(0.72+.28*np.exp(-t*5))*loud; n=min(26,int(9000/f)); y=np.zeros(len(t)); p=2*np.pi*f*t+.05*np.sin(2*np.pi*5.4*t)*np.clip(t*2-.5,0,1)
    for det in (0.9985,1.0017):
        for k in range(1,n): y+=np.exp(-(k*f/(900+2600*b))**1.1)*np.sin(k*p*det)/k**.35
    return y*env(t,d,.035,r)/4*loud
def choir(f,d):
    r=.7; t=t_(d+r); y=np.zeros(len(t))
    for c in (-9,0,8):
        n=min(30,int(5000/f)); form=lambda q:np.exp(-((q-600)/170)**2)+.55*np.exp(-((q-1050)/220)**2)+.18*np.exp(-((q-2700)/400)**2)+.10*np.exp(-q/350)
        y+=tone(f*2**(c/1200),t,[form(k*f) for k in range(1,n)],.05,5.0+c*.05,c)
    return y*env(t,d,.45,r)/3
def drum(f,s=1.1,hit=.35):
    t=t_(s); y=np.sin(2*np.pi*np.cumsum(f*(1+.9*np.exp(-t*38)))/SR)*np.exp(-t*5.5)+.35*np.sin(2*np.pi*f*1.59*t)*np.exp(-t*9); n=band(noise(s),150,2500)*np.exp(-t*55); return np.tanh((y+hit*n/np.abs(n).max())*1.3)
def snare(g=1):
    s=.26; t=t_(s); n=band(noise(s),900,9000)*np.exp(-t*24); return (n/np.abs(n).max()*.8+.5*np.sin(2*np.pi*190*t)*np.exp(-t*38))*g
def cymbal(s=2.6):
    t=t_(s); n=band(noise(s),3200,14000)*np.exp(-t*2.2)*np.clip(t/.004,0,1); return n/np.abs(n).max()
class Song:
    def __init__(s,bpm,bars,tail=3.5): s.b=60/bpm; s.n=int((bars*4*s.b+tail)*SR); s.parts={}
    def put(s,part,y,beat,g=1.0): add(s.parts.setdefault(part,np.zeros(s.n)),y,beat*s.b,g)
    def mix(s,levels,wet):
        out=np.zeros((2,s.n))
        for i,(k,y) in enumerate(s.parts.items()):
            g,pan,send=levels[k]; y=y/(np.sqrt(np.mean(y[np.abs(y)>1e-4]**2))+1e-9)*.1*g; a=(pan+1)*np.pi/4
            for c in (0,1):
                out[c]+=y*(np.cos(a) if c==0 else np.sin(a))*1.3+conv(y,room(wet,140,5200,40+i*2+c))[:s.n]*send
        out=np.stack([band(c,28,13000) for c in out]); out/=np.percentile(np.abs(out),99.7); out=np.tanh(out*.95)
        n=int(1.2*SR); out[:,-n:]*=np.linspace(1,0,n)**2; return out
CH={"Dm":["D3","A3","D4","F4"],"Bb":["Bb2","F3","D4","F4"],"F":["F2","C3","A3","F4"],"C":["C3","G3","C4","E4"],"Gm":["G2","D3","Bb3","G4"],"A":["A2","E3","A3","C#4"],"Am":["A2","E3","A3","C4"],"Eb":["Eb3","Bb3","Eb4","G4"]}
low=lambda c:CH[c][0][:-1]
def line(song,part,play,start,text,g=1.0):              # "D4:1.5 F4:.5 -:1" means note:beats
    at=start
    for w in text.split():
        n,d=w.split(":"); d=float(d)
        if n!="-": song.put(part,play(hz(n),d*song.b*.93),at,g)
        at+=d
    return at

# ---------- Song 1: in battle ----------
A1="D4:1.5 D4:.5 F4:1 A4:1  Bb4:1.5 A4:.5 G4:2  A4:1.5 G4:.5 F4:1 E4:1  F4:1 E4:1 D4:2"
A2="D4:1.5 D4:.5 F4:1 A4:1  D5:1.5 C5:.5 Bb4:2  A4:1 Bb4:.5 A4:.5 G4:1 E4:1  C#4:1 E4:1 A4:2"
B1="F4:3 G4:1  A4:3 C5:1  Bb4:2 A4:1 G4:1  A4:4"
B2="D5:3 C5:1  Bb4:3 A4:1  G4:1 A4:1 Bb4:1 G4:1  A4:2 C#5:2"
pA="Dm Gm F Dm Dm Bb Gm A".split(); pB="Bb F Gm Dm Bb Gm Eb A".split()
form=[("intro",["Dm"]*4),("A",pA),("A+",pA),("B",pB),("break",["Dm","Dm","Bb","A"]),("A+",pA),("B+",pB),("end",["Dm","Gm","A","Dm"])]
s=Song(126,sum(len(c) for _,c in form)); bar=0
for name,chords in form:
    b0=bar*4; big="+" in name or name=="end"
    for i,c in enumerate(chords):
        b=b0+i*4; last=name=="end" and i==3
        if last:
            for n in CH[c]: s.put("strings",strings(hz(n),3.2*s.b,.03,1.2,1.3),b); s.put("brass",brass(hz(n),2.6*s.b),b,.8)
            s.put("drums",drum(52,1.8),b,1.3); s.put("drums",drum(78,1.4),b); s.put("cymbal",cymbal(3),b); break
        r=low(c); o2=r+"2"; o1=r+("2" if r in("C","D","Eb","F") else "1")
        pat=[0,.5,.75,1,1.5,2,2.5,2.75,3,3.5]                      # galloping low strings
        for p in pat: s.put("ostinato",strings(hz(o2),.17,.012,.07,.9),b+p,1.25 if p in(0,2) else .85); 
        s.put("bass",strings(hz(o1),3.7*s.b,.05,.2,.5),b)
        for p,f,g in [(0,55,1.2),(1.5,55,.7),(2,62,1),(3,82,.6),(3.5,82,.7)]: s.put("drums",drum(f),b+p,g)
        if name!="intro":
            for p in (1,3): s.put("snare",snare(),b+p)
            for p in (.5,.75,1.5,1.75,2.5,2.75,3.5,3.75): s.put("snare",snare(.32),b+p)
        if name in("intro","break") and i==len(chords)-1:
            for k in range(16): s.put("snare",snare(.2+.8*k/15),b+k/4)
        if name!="intro":
            for n in CH[c][1:]: s.put("strings",strings(hz(n),3.9*s.b,.2,.4),b)
        if big or name in("B","break"):
            for n in CH[c][1:]: s.put("choir",choir(hz(n),3.8*s.b),b)
        if i==0 and name!="intro": s.put("cymbal",cymbal(),b,1 if big else .6)
    if name[0] in "AB":
        for k,m in enumerate((A1,A2) if name[0]=="A" else (B1,B2)):
            line(s,"brass",brass,b0+k*16,m)
            if big: line(s,"high",lambda f,d:strings(f*2,d,.05,.15,1.3),b0+k*16,m)
    bar+=len(chords)
save("battle",s.mix({"ostinato":(1.0,-.15,.12),"bass":(.5,0,.06),"drums":(1.0,0,.2),"snare":(.5,.15,.16),"cymbal":(.28,.2,.15),"strings":(.55,-.3,.3),"choir":(.6,.25,.4),"brass":(1.25,.1,.28),"high":(.42,-.35,.3)},2.0),.8,3)

# ---------- Song 2: before the war ----------
C1="D4:2 E4:1 F4:1  A4:3 G4:1  F4:2 E4:1 D4:1  E4:4"
C2="D4:2 E4:1 F4:1  Bb4:3 A4:1  G4:1 F4:1 E4:1 F4:1  D4:4"
D1="A4:2 C5:2  D5:3 C5:1  Bb4:2 A4:1 G4:1  A4:4"
D2="F4:2 A4:2  G4:3 F4:1  E4:1 F4:1 G4:1 E4:1  D4:4"
pC="Dm F Bb Am Dm Bb Gm Dm".split(); pD="F Bb Gm F Bb C A Dm".split()
s=Song(80,28,4.5); bar=0
for name,chords in [("in",["Dm","Bb"]),("C",pC),("D",pD),("C+",pC),("out",["Gm","Dm"])]:
    b0=bar*4
    for i,c in enumerate(chords):
        b=b0+i*4
        for n in CH[c]: s.put("strings",strings(hz(n),4*s.b,.5,.9,.6),b)
        s.put("bass",strings(hz(low(c)+"2"),3.9*s.b,.25,.5,.4),b)
        s.put("drums",drum(50,1.6,.12),b,1); s.put("drums",drum(50,1.4,.1),b+2.5,.5); s.put("drums",drum(60,1.4,.1),b+3,.6)
        if name in("D","C+"):
            for k in range(8): s.put("pluck",strings(hz(CH[c][[0,1,2,3,2,1,2,1][k]])*2,.10,.006,.22,.8),b+k/2)
            for p in (0,.75,1,2,2.75,3,3.25,3.5): s.put("snare",snare(.6),b+p)
        if name in("D","C+","out"):
            for n in CH[c][1:]: s.put("choir",choir(hz(n),3.8*s.b),b)
    if name[0] in "CD":
        for k,m in enumerate((C1,C2) if name[0]=="C" else (D1,D2)):
            line(s,"horn",lambda f,d:brass(f,d,.55),b0+k*16,m)
            if name!="C": line(s,"high",lambda f,d:strings(f*2,d,.15,.4,.9),b0+k*16,m)
    bar+=len(chords)
save("calm",s.mix({"strings":(.8,-.2,.35),"bass":(.45,0,.1),"drums":(.6,0,.3),"pluck":(.4,.3,.3),"snare":(.16,.2,.3),"choir":(.55,.2,.45),"horn":(.95,.1,.4),"high":(.42,-.3,.4)},2.8),.75,3)

# ---------- Short calls ----------
def call(text,bpm,harm=(),tail=1.6,drums=True):
    beats=sum(float(w.split(":")[1]) for w in text.split()); s=Song(bpm,beats/4,tail); line(s,"a",brass,0,text)
    for h in harm: line(s,"b",brass,0,h,.8)
    lv={"a":(1,0,.3)}
    if harm: lv["b"]=(.8,0,.3)
    if drums: s.put("d",drum(55,1.6),0); s.put("d",drum(55,1.6),beats-float(text.split()[-1].split(":")[1])); lv["d"]=(1,0,.3)
    return s.mix(lv,1.6)
save("war",call("D4:.5 D4:.25 D4:.25 A4:1 D4:.5 D4:.25 D4:.25 Bb4:1 A4:2",132,("D3:.5 D3:.25 D3:.25 D3:1 D3:.5 D3:.25 D3:.25 G3:1 D3:2",)),.85)
save("win",call("F4:.5 F4:.25 F4:.25 Bb4:1 A4:.5 Bb4:.5 C5:1 D5:3",126,("D4:.5 D4:.25 D4:.25 F4:1 F4:.5 F4:.5 A4:1 Bb4:3","Bb2:1 Bb2:1 F3:1 F3:1 Bb3:3"),2),.85)
save("lose",call("A4:1.5 G4:.5 F4:2 E4:1.5 D4:.5 D4:3",76,("F3:2 D3:2 A2:2 D3:3",),2),.75)

# ---------- Before guns: swords, arrows and stones ----------
def sword(f,s=.55,scrape=.5):                           # two blades: many high tones that don't fit together
    t=t_(s); y=np.zeros(len(t))
    for k,(m,d) in enumerate([(1,9),(1.47,11),(2.09,14),(2.56,17),(3.39,22),(4.08,28),(5.2,36)]):
        for w in (0.997,1.004): y+=np.sin(2*np.pi*f*m*w*R.uniform(.985,1.015)*t+k)*np.exp(-t*d)/(1+.35*k)
    hit=band(noise(s),1800,9000)*np.exp(-t*85); y=y/np.abs(y).max()+.9*hit/np.abs(hit).max()
    sc=band(noise(s),2500,8000)*np.exp(-((t-.07)/.05)**2); y+=scrape*.5*sc/np.abs(sc).max(); y[:15]*=np.linspace(0,1,15)
    w=conv(y,room(.5,300,5000,int(f)))[:len(t)]; return fade(np.tanh(y)+.3*w/np.abs(w).max(),.15)
for i,(f,sc) in enumerate([(900,.4),(1150,.2),(760,.7),(1320,.3),(1010,.8)]): save(f"sword{i+1}",sword(f,.55,sc))
y=np.zeros(int(1.1*SR))
for at,f in [(0,980),(.21,1240),(.47,850)]: add(y,sword(f,.55,.5),at,R.uniform(.75,1))
save("sword6",y)
def arrows(n,s=1.15):                                   # many arrows fly past, then they land
    y=np.zeros(int(s*SR))
    for _ in range(n):
        d=R.uniform(.22,.4); t=t_(d); u=t/d; c=R.uniform(1300,2600); a=R.uniform(0,.35)
        x=sum(band(noise(d),c*q,c*q*1.5)*np.exp(-((u-p)/.28)**2) for q,p in ((1.25,.3),(1,.55),(.8,.8)))
        add(y,x/np.abs(x).max(),a,R.uniform(.3,.8))
        tt=t_(.09); h=np.sin(2*np.pi*R.uniform(150,260)*tt)*np.exp(-tt*60)+.4*band(noise(.09),500,3000)*np.exp(-tt*110); add(y,h,a+d*.95,R.uniform(.3,.7))
    return fade(np.tanh(y),.1)
for i,n in enumerate((7,10,5)): save(f"arrows{i+1}",arrows(n))
def thud(f):                                            # a heavy stone hits the ground or a wall
    s=1.3; t=t_(s); y=np.sin(2*np.pi*np.cumsum(f*(.5+.5*np.exp(-t*20)))/SR)*np.exp(-t*8)
    b=band(noise(s),70,600)*np.exp(-t*13); y+=.9*b/np.abs(b).max()
    for _ in range(22):
        a=R.uniform(.03,.7); d=band(noise(.06),350,3000)*np.exp(-t_(.06)*80); add(y,d/np.abs(d).max(),a,R.uniform(.05,.25)*(1-a))
    y[:40]*=np.linspace(0,1,40); y=np.tanh(y*1.5); w=conv(y,room(.8,60,1800,int(f)))[:len(t)]; return fade(y+.35*w/np.abs(w).max(),.3)
for i,f in enumerate((95,78,118)): save(f"thud{i+1}",thud(f))
