# Trilha do jogo, composta e sintetizada aqui, sem amostras de terceiros. python3 musica.py ../Game/snd [faixa ...]
# Cada faixa é um laço circular: caudas e reverberação que passam do fim voltam para o começo, então não há emenda.
import sys, subprocess, tempfile, os, re, wave, zlib, numpy as np
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
F=44100; TAU=2*np.pi
NOTA={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def midi(s): m=re.match(r'([A-G])([#b]?)(-?\d)',s); return NOTA[m[1]]+{'#':1,'b':-1,'':0}[m[2]]+12*(int(m[3])+1)
def hz(m): return 440*2**((m-69)/12)
def T(d): return np.arange(int(d*F))/F
def env(t,d,a,r): return np.minimum(1,t/a)*np.clip((d+r-t)/r,0,1)**1.6   # ataque a, segura até d, solta em r
def filt(x,lo=None,hi=None):
    X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/F); H=np.ones_like(f)
    if hi: H=H/(1+(f/hi)**4)**.5
    if lo: H=H*(f/lo)**2/(1+(f/lo)**4)**.5
    return np.fft.irfft(X*H,len(x))
def rn(k): return np.random.default_rng(zlib.crc32(repr(k).encode()))
def harm(f,t,amp,g,vib=0,vf=5.2,teto=11000):
    fase=TAU*f*t+(vib*np.sin(TAU*vf*t+g.random()*6)*np.minimum(1,t/.6)*f/vf if vib else 0); x=np.zeros(len(t))
    for k in range(1,60):
        if f*k>teto: break
        a=amp(k,f*k)
        if np.max(np.abs(a))>1e-4: x+=a*np.sin(k*fase+g.random()*TAU)
    return x
@lru_cache(900)
def som(inst,m,d):
    f=hz(m); g=rn((inst,m,round(d,3)))
    if inst=='pad':
        t=T(d+1.6); y=[sum(harm(f*(1+q*s),t,lambda k,h:1/k/(1+(h/900)**2),g) for q in(.0011,-.0024,.0038)) for s in(1,-1)]; e=env(t,d,.9,1.6)*(.85+.15*np.sin(TAU*.13*t+m)); return np.stack(y)*e*.16
    if inst=='cordas':
        t=T(d+.7); y=[sum(harm(f*(1+q),t,lambda k,h:1/k/(1+(h/2300)**2)*(1+.5*np.exp(-((h-1200)/500)**2)),g,.0032+.001*g.random(),5+g.random()) for q in(g.normal(0,.0016),g.normal(0,.0016),g.normal(0,.0016))) for _ in(0,1)]; return np.stack(y)*env(t,d,.16,.7)*.15
    if inst=='stac':
        t=T(.34); y=[sum(harm(f*(1+q),t,lambda k,h:1/k/(1+(h/2600)**2),g) for q in(g.normal(0,.002),g.normal(0,.002))) for _ in(0,1)]; return np.stack(y)*np.minimum(1,t/.008)*np.exp(-t*13)*.30
    if inst=='metais':
        t=T(d+.35); b=np.minimum(1,t/.09)*(.72+.28*np.exp(-t*3))*np.clip((d+.35-t)/.35,0,1); y=[sum(harm(f*(1+q),t,lambda k,h:b**(1+k*.22)/k**.75/(1+(h/3000)**3),g,.003) for q in(g.normal(0,.0014),g.normal(0,.0014))) for _ in(0,1)]; return np.stack(y)*.13
    if inst=='coro':
        t=T(d+1.1); fm=lambda h:np.exp(-((h-640)/190)**2)+.7*np.exp(-((h-1080)/220)**2)+.28*np.exp(-((h-2650)/420)**2)+.10; y=[sum(harm(f*(1+g.normal(0,.0028)),t,lambda k,h:fm(h)/k**.35,g,.0045,4.6+g.random()*1.2,5000) for _ in range(4)) for _ in(0,1)]; return np.stack(y)*env(t,d,.45,1.1)*.075
    if inst=='flauta':
        t=T(d+.3); s=(np.sin(TAU*f*t+.0055*np.sin(TAU*5.1*t)*np.minimum(1,t/.5)*f/5.1)+.22*np.sin(2*TAU*f*t)+.10*np.sin(3*TAU*f*t)); r=filt(g.standard_normal(len(t)),f*.9,f*2.4)*.05; s=(s+r)*env(t,d,.07,.3)*.27; return np.stack([s,s])
    if inst=='piano':
        t=T(min(5,d+2.2)); s=np.zeros(len(t))
        for k in range(1,22):
            h=f*k*(1+.00032*k*k)**.5
            if h>9000: break
            for q in(-.0004,.0005): s+=np.sin(TAU*h*(1+q)*t+g.random()*6)/k**1.25/(1+(h/2600)**2)*(.75*np.exp(-t*(1.6+.35*k+f/420))+.25*np.exp(-t*(.5+.12*k)))
        s*=np.minimum(1,t/.004)*np.clip((len(t)/F-t)/.5,0,1)*.33; o=np.roll(s,int(.0006*F)); return np.stack([s,o])
    if inst=='harpa':
        t=T(2.6); s=sum(np.sin(TAU*f*k*t)*np.sin(np.pi*k*.23)/k*np.exp(-t*(1.5+.75*k+f/700)) for k in range(1,18) if f*k<9000); s*=np.minimum(1,t/.002)*np.clip((2.6-t)/.4,0,1)*.42; return np.stack([s,s])
    if inst=='marimba':
        t=T(1.5); s=np.sin(TAU*f*t)*np.exp(-t*5.5)+.30*np.sin(TAU*f*3.93*t)*np.exp(-t*17)+.10*np.sin(TAU*f*9.2*t)*np.exp(-t*42); s*=np.minimum(1,t/.0015)*.40; return np.stack([s,s])
    if inst=='kalimba':
        t=T(2.2); s=np.sin(TAU*f*t)*np.exp(-t*3)+.2*np.sin(TAU*f*2.01*t)*np.exp(-t*6)+.14*np.sin(TAU*f*5.42*t)*np.exp(-t*20); s*=np.minimum(1,t/.0015)*np.clip((2.2-t)/.3,0,1)*.38; return np.stack([s,s])
    if inst=='sino':
        t=T(4.5); s=np.sin(TAU*f*t+1.5*np.exp(-t*2.2)*np.sin(TAU*f*3.5*t))*np.exp(-t*1.2)+.3*np.sin(TAU*f*2*t)*np.exp(-t*2); s*=np.minimum(1,t/.003)*np.clip((4.5-t)/.8,0,1)*.17; return np.stack([s,s])
    if inst=='baixo':
        t=T(d+.25); s=np.sin(TAU*f*t)+harm(f,t,lambda k,h:.55/k/(1+(h/420)**2),g); s=np.tanh(s*.9)*env(t,d,.02,.25)*.40; return np.stack([s,s])
    if inst=='pulso':
        t=T(.30); s=harm(f,t,lambda k,h:(1/k if k%2 else .35/k)*np.exp(-t*(6+h/260)),g)*np.minimum(1,t/.004)*np.clip((.3-t)/.05,0,1)*.34; return np.stack([s,s])
    if inst=='taiko':
        t=T(1.9); s=np.sin(TAU*(f*t+2.6*(1-np.exp(-t*26))))*np.exp(-t*3.8)+.35*np.sin(TAU*f*1.59*t)*np.exp(-t*8)+filt(g.standard_normal(len(t)),None,900)*np.exp(-t*34)*1.1; s=np.tanh(1.7*s)*.62*np.clip((1.9-t)/.3,0,1); return np.stack([s,s])
    if inst=='caixa':
        t=T(.42); y=[(filt(g.standard_normal(len(t)),900,7500)*np.exp(-t*15)*.55+np.sin(TAU*195*t)*np.exp(-t*30)*.5) for _ in(0,1)]; return np.stack(y)*.42
    if inst=='chocalho':
        t=T(.13); s=filt(g.standard_normal(len(t)),5200,11000)*np.minimum(1,t/.018)*np.exp(-t*38)*.30; return np.stack([s,s])
    if inst=='madeira':
        t=T(.16); s=(np.sin(TAU*f*t)+.4*np.sin(TAU*f*2.6*t))*np.exp(-t*55)*.40; return np.stack([s,s])
    if inst=='conga':
        t=T(.5); s=(np.sin(TAU*(f*t+.7*(1-np.exp(-t*40))))*np.exp(-t*12)+filt(g.standard_normal(len(t)),500,3000)*np.exp(-t*75)*.35)*.48; return np.stack([s,s])
    if inst=='prato':  # sobe até d e abre
        t=T(d+2.6); y=[filt(g.standard_normal(len(t)),2600,12000)*np.where(t<d,(t/d)**2.6,np.exp(-(t-d)*1.9)) for _ in(0,1)]; return np.stack(y)*.17*np.clip((d+2.6-t)/.5,0,1)
    if inst=='metal':
        t=T(1.6); s=sum(np.sin(TAU*f*r*t+r)*np.exp(-t*(3+r)) for r in(1,1.47,2.09,2.56,3.91,5.3))*np.minimum(1,t/.002)*.14; return np.stack([s,s])
    raise KeyError(inst)
class Faixa:
    def __init__(s,bpm,compassos,sem,laco=True,cauda=0): s.B=60/bpm; s.N=int(round(compassos*4*s.B*F+cauda*F)); s.seco=np.zeros((2,s.N)); s.molhado=np.zeros((2,s.N)); s.g=np.random.default_rng(sem); s.laco=laco
    def n(s,c,b,inst,m,d=1,v=1,pan=0,rev=.3,solto=.006):
        if isinstance(m,str): m=midi(m)
        x=som(inst,m,round(d*s.B,3))*v*(1+s.g.normal(0,.05)); i=int((((c-1)*4+b)*s.B+s.g.normal(0,solto))*F); gl,gr=np.cos((pan+1)*np.pi/4)*1.414,np.sin((pan+1)*np.pi/4)*1.414; x=x*np.array([[gl],[gr]])
        if s.laco: ix=np.arange(i,i+x.shape[1])%s.N; np.add.at(s.seco,(slice(None),ix),x); np.add.at(s.molhado,(slice(None),ix),x*rev)
        else: i=max(0,i); e=min(s.N,i+x.shape[1]); s.seco[:,i:e]+=x[:,:e-i]; s.molhado[:,i:e]+=x[:,:e-i]*rev
    def mel(s,c,inst,txt,v=1,pan=0,rev=.35,oit=0):   # "D5:2 F5:1 -:1" a partir do compasso c
        b=0
        for w in txt.split():
            m,d=w.split(':'); d=float(d)
            if m!='-': s.n(c,b,inst,midi(m)+12*oit,d*.96,v*(1.06 if b%4==0 else .96),pan,rev)
            b+=d
    def fim(s,arq,lufs,seg=2.6):
        n=int(seg*1.5*F); t=np.arange(n)/F; g=np.random.default_rng(9); y=s.seco.copy(); tam=s.N if s.laco else s.N+n
        for k in(0,1):
            ir=g.standard_normal(n)*np.exp(-t*6.9/seg)*np.minimum(1,t/.012); ir=filt(ir,180,5200); ir/=np.sqrt((ir**2).sum()); p=int(.018*F); h=np.zeros(max(tam,n+p)); h[p:p+n]=ir
            if s.laco and len(h)>s.N: q=np.zeros(s.N); np.add.at(q,np.arange(len(h))%s.N,h); h=q
            y[k]+=np.fft.irfft(np.fft.rfft(s.molhado[k],tam)*np.fft.rfft(h[:tam],tam),tam)[:s.N]*1.1
        y=np.stack([filt(c,32,15000) for c in y])
        if not s.laco: y*=np.clip((s.N-np.arange(s.N))/(1.2*F),0,1)
        y/=np.sqrt((y**2).mean()); y=np.tanh(y*.30)/.30; tmp=tempfile.mktemp('.wav'); mede=lambda a:float(re.findall(r'I:\s+(-?[\d.]+) LUFS',subprocess.run(['ffmpeg','-hide_banner','-i',a,'-af','ebur128','-f','null','-'],capture_output=True,text=True).stderr)[-1])
        def grava(z): w=wave.open(tmp,'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(F); w.writeframes((np.clip(z,-1,1).T*32767).astype('<i2').tobytes()); w.close()
        z=y/np.abs(y).max()*.9; grava(z); z=z*10**((lufs-mede(tmp))/20); pico=np.abs(z).max(); z=z if pico<.92 else z*.92/pico; grava(z)
        subprocess.run(['ffmpeg','-v','error','-y','-i',tmp,'-c:a','libvorbis','-q:a','4',arq],check=True); L=mede(tmp); os.remove(tmp); return f'{os.path.basename(arq)}: {s.N/F:.1f} s, {L:.1f} LUFS, pico {np.abs(z).max():.2f}, {os.path.getsize(arq)//1024} KB'
AC={'':(0,4,7),'m':(0,3,7),'maj7':(0,4,7,11),'m7':(0,3,7,10),'m9':(0,3,7,10,14),'add9':(0,4,7,14),'sus':(0,5,7),'6':(0,4,7,9),'7':(0,4,7,10),'5':(0,7,12),'fr':(0,1,7)}
def acorde(s): m=re.match(r'([A-G][#b]?)(.*)',s); return midi(m[1]+'2'),AC[m[2]]
def voz(r,q,centro): return sorted((r+i-centro+6)%12+centro-6 for i in q)
def base(f,ac,c0,cada=1,pad=.8,baixo=.8,centro=60,inst='pad'):
    for i,a in enumerate(ac):
        r,q=acorde(a); c=c0+i*cada
        if pad:
            for k,m in enumerate(voz(r,q,centro)): f.n(c,0,inst,m,4*cada-.1,pad,(k-1.5)*.3,.45)
        if baixo: f.n(c,0,'baixo',r if r>=36 else r+12,4*cada-.4,baixo,0,.06)
A1='D5:2 F5:1 A5:1 Bb5:1.5 A5:.5 F5:2 A5:1.5 G5:.5 F5:1 C5:1 E5:3 C5:1 D5:2 F5:1 A5:1 D6:2 C6:1 Bb5:1 Bb5:1.5 A5:.5 G5:2 A5:3 C#5:1'   # o tema do jogo, citado em todas as faixas
B1='F5:2 D5:1 F5:1 G5:2 E5:1 G5:1 A5:3 F5:1 C6:2 A5:2 Bb5:2 G5:1 Bb5:1 A5:2 F5:2 G5:2 E5:2 E5:2 C#5:2'
CA=['Dm','Bb','F','C','Dm','Bb','Gm','A']; CB=['Bb','C','Dm','F','Gm','Dm','C','A']
def tema():
    f=Faixa(84,24,1); base(f,CA,1,1,.7,.55); base(f,CA,9,1,.6,.8); base(f,CB,17,1,.6,.8)
    for i,a in enumerate(CA+CA+CB):
        r,q=acorde(a); v=voz(r,q,64); v=v+[v[0]+12]; c=i+1
        for k in range(8): f.n(c,k/2,'harpa',v[[0,1,2,3,2,1,2,1][k]],.5,.42 if i<8 else .34,.35*(-1)**k,.4)
        if i>=8:
            for m in v[:3]: f.n(c,0,'cordas',m,3.9,.42,(m%5-2)*.2,.4)
            for b,w in((0,1),(1.5,.45),(2,.7),(3.5,.5)): f.n(c,b,'taiko',29,1,.42*w,0,.35)
        if i>=16:
            for m in v[:3]: f.n(c,0,'coro',m,3.9,.55,(m%5-2)*.25,.6)
            for k in range(8): f.n(c,k/2,'stac',r+12 if k%4 else r+24,.5,.30,-.3,.3)
    f.mel(1,'flauta',A1,.62,.1,.55); f.mel(9,'metais',A1,.85,-.1,.45,-1); f.mel(9,'cordas',A1,.5,.2,.4); f.mel(17,'metais',B1,.9,-.1,.45,-1); f.mel(17,'cordas',B1,.6,.2,.4)
    for c in(8,16): f.n(c,0,'prato',49,4,.6,0,.4)
    return f,-18
def planicie():
    f=Faixa(76,32,2); ac=['Fmaj7','Dm9','Bbmaj7','Csus']*4; base(f,ac,1,2,.75,.5,62)
    for i,a in enumerate(ac):
        r,q=acorde(a); v=voz(r,q,65); v=(v+[x+12 for x in v])[:6]; c=1+i*2
        for k in range(16):
            if f.g.random()<.86: f.n(c+k//8,(k%8)/2,'harpa',v[[0,2,4,3,1,3,5,2][k%8]],.5,.30+.06*(k%4==0),.4*np.sin(k),.5)
        if i>=4:
            for k in range(16): f.n(c+k//8,(k%8)/2,'chocalho',60,.2,.22 if k%2 else .12,.3,.15)
        if i>=8:
            for b in(0,2.5): f.n(c,b,'taiko',31,1,.16,0,.4); f.n(c+1,b,'taiko',31,1,.13,0,.4)
    f.mel(5,'piano','-:1 A5:1 C6:1 A5:1 G5:3 F5:1 -:1 F5:1 A5:1 F5:1 E5:4 -:1 D5:1 F5:1 A5:1 G5:2 F5:2 G5:3 E5:1 C5:4',.62,-.15,.5)
    f.mel(13,'flauta','A5:3 C6:1 E6:2 C6:2 A5:3 G5:1 F5:4 D5:2 F5:1 A5:1 Bb5:3 A5:1 G5:4 -:4',.46,.15,.6)
    f.mel(21,'piano','C6:2 A5:1 F5:1 E5:2 C5:2 D5:2 F5:1 A5:1 A5:1.5 G5:.5 F5:2 D5:2 F5:2 A5:2 Bb5:1 A5:1 G5:3 F5:1 G5:4',.60,-.15,.5); f.mel(21,'cordas','F4:8 F4:8 F4:8 G4:8',.42,.2,.5)
    f.mel(29,'flauta','D5:2 F5:1 A5:1 Bb5:1.5 A5:.5 F5:2 G5:3 E5:1 C5:4',.42,.1,.6)
    return f,-20.5
def oficina():
    f=Faixa(92,32,3); ac=['Gm7','Ebmaj7','Bb','F']*4+['Cm7','Gm7','Ebmaj7','F']*2+['Gm7','Ebmaj7','Bb','F']*2; base(f,ac,1,1,.55,.75,62)
    for i,a in enumerate(ac):
        r,q=acorde(a); v=voz(r,q,67); v=(v+[x+12 for x in v])[:5]; c=i+1
        for k,j in enumerate([0,2,1,3,2,4,1,2]):
            if i<16 or i>=24 or k%2==0: f.n(c,k/2,'marimba',v[j],.5,.36,.45*(-1)**k,.28)
        if i>=4:
            for k in range(16): f.n(c,k/4,'chocalho',60,.2,(.24,.09,.16,.09)[k%4],.35,.12)
            for b,m in((.75,76),(2.25,79),(3,76)): f.n(c,b,'madeira',m,.2,.30,-.45,.3)
        if i>=8:
            for b,w in((0,1),(1.75,.5),(2.5,.75)): f.n(c,b,'conga',43 if w>.6 else 48,.5,.55*w,-.1,.2)
            if i%4==3: f.n(c,3,'metal',62,1,.35,.5,.5)
        if i>=16:
            for k in range(8): f.n(c,k/2,'stac',r+12,.4,.24,-.25,.25)
    f.mel(9,'piano','D5:1.5 F5:.5 G5:2 G5:1.5 F5:.5 D5:2 F5:1 D5:1 C5:1 Bb4:1 C5:4 D5:1.5 F5:.5 G5:2 Bb5:1.5 A5:.5 G5:2 F5:1 G5:1 F5:1 D5:1 C5:4',.60,-.1,.4)
    f.mel(17,'cordas','Eb5:2 G5:2 D5:3 F5:1 G5:2 Bb5:2 A5:4 C6:2 G5:2 Bb5:3 A5:1 G5:2 Eb5:2 F5:4',.62,.15,.45); f.mel(25,'flauta','D5:1.5 F5:.5 G5:2 G5:1.5 F5:.5 D5:2 F5:1 D5:1 C5:1 Bb4:1 C5:4 G5:2 F5:1 D5:1 Eb5:2 G5:2 F5:3 D5:1 C5:4',.44,.1,.5)
    return f,-20
def batalha():
    f=Faixa(132,32,4); ac=CA+CA+CB+CA; base(f,ac,1,1,.35,0,60,'cordas')
    for i,a in enumerate(ac):
        r,q=acorde(a); v=voz(r,q,58); c=i+1; cheio=i>=8
        for k in range(16): f.n(c,k/4,'stac',[r+12,r+12,v[1],r+12,r+12,v[2],r+12,v[1]][k%8]+(12 if i>=16 and k%8==5 else 0),.25,.46 if k%4==0 else .32,.3*(-1)**k,.2,.003)
        for k in range(8): f.n(c,k/2,'baixo',r if r>=36 else r+12,.4,.62 if k%2==0 else .45,0,.03,.003)
        for b,w in((0,1),(.75,.5),(1.5,.8),(2.5,.9),(3.25,.55),(3.5,.75)) if i%2==0 else ((0,1),(.75,.5),(1.5,.8),(2,.6),(2.5,.9),(3,.7),(3.25,.6),(3.5,.8),(3.75,.8)): f.n(c,b,'taiko',29 if w>.75 else 34,1,.62*w,.2 if w<.75 else 0,.25,.004)
        if cheio:
            for b in(1,3): f.n(c,b,'caixa',60,.3,.55,.05,.25,.003)
            for k in range(8): f.n(c,k/2,'chocalho',60,.2,.28 if k%2 else .18,.4,.1,.003)
        if i>=16:
            for m in v[:3]: f.n(c,0,'coro',m+12,3.9,.5,(m%5-2)*.25,.5)
        if i%8==7:
            for k in range(8): f.n(c,2+k/4,'caixa',60,.2,.22+.045*k,0,.25,.003)
            f.n(c,0,'prato',49,4,.7,0,.35)
    for c in(1,5): f.mel(c,'metais','D3:3 A3:1 Bb3:3 F3:1 C4:3 A3:1 G3:4' if c==1 else 'D3:3 A3:1 D4:3 Bb3:1 G3:2 Bb3:2 A3:4',.95,-.15,.35)
    f.mel(9,'metais',A1,1.0,-.1,.35,-1); f.mel(17,'metais',B1,1.0,-.1,.35,-1); f.mel(17,'cordas',B1,.7,.2,.35); f.mel(25,'metais',A1,1.0,-.1,.35,-1); f.mel(25,'cordas',A1,.75,.2,.35)
    return f,-17.5
def rebelde():
    f=Faixa(80,28,5); ac=['Cm','Cfr','Ab','Gm','Cm','Fm','Dbmaj7','G7','Cm','Cfr','Abmaj7','Gm','Dbmaj7','G']; base(f,ac,1,2,.62,.62,57)
    for i,a in enumerate(ac):
        r,q=acorde(a); v=voz(r,q,60); c=1+2*i
        for k in range(32):
            if (k%16) in(0,3,6,8,11,14) or i>=6 and k%2==0: f.n(c+k//16,(k%16)/4,'pulso',[r+12,r+24,v[1],r+12,v[-1],r+24][k%6],.25,.42 if k%8==0 else .30,.5*np.sin(k*1.3),.35,.002)
        for d in(0,1): f.n(c+d,0,'taiko',26,1,.44,0,.5); f.n(c+d,.5,'taiko',26,1,.22,0,.5)
        if i%2: f.n(c,2,'metal',61,1,.38,-.5,.7); f.n(c+1,3,'metal',56,1,.30,.5,.7)
        if i>=4:
            for k in range(16): f.n(c+k//8,(k%8)/2,'madeira',88 if k%8 else 83,.2,.16,.5,.3)
        if i>=8:
            for m in v[:3]: f.n(c,0,'coro',m,7.8,.48,(m%5-2)*.3,.7)
    f.mel(5,'sino','-:2 G5:2 Ab5:2 G5:2 Eb5:4 D5:4',.55,.3,.7); f.mel(9,'cordas','C5:4 Eb5:2 D5:2 Ab4:4 C5:4 Db5:4 F5:4 D5:4 B4:4',.6,-.2,.5); f.mel(17,'metais','C4:2 Eb4:1 G4:1 Ab4:1.5 G4:.5 Db4:4 -:2 C4:2 Eb4:3 C4:1 D4:4 G4:2 F4:1 D4:1',.7,-.1,.5); f.mel(25,'cordas','F5:3 Ab5:1 G5:2 F5:2 D5:4 B4:4',.62,.1,.5); f.mel(21,'sino','G5:4 Eb5:4 D5:4 -:4',.45,.3,.7)
    return f,-19.5
def colonias():
    f=Faixa(104,32,6); ac=['G','D','Em7','Cadd9','G','D','Cadd9','D']*2+['Em7','Cadd9','G','D','Am7','Cadd9','D','D']+['G','D','Em7','Cadd9','G','D','Cadd9','G']; base(f,ac,1,1,.5,.7,62)
    for i,a in enumerate(ac):
        r,q=acorde(a); v=voz(r,q,67); v=(v+[x+12 for x in v])[:5]; c=i+1
        for k,j in enumerate([0,2,3,1,4,2,3,1]): f.n(c,k/2+(.04 if k%2 else 0),'kalimba',v[j%len(v)],.5,.38 if k%4==0 else .29,.4*(-1)**k,.3)
        if i>=4:
            for b,m,w in((0,43,1),(1,55,.5),(1.5,50,.7),(2.5,43,.8),(3,55,.6),(3.5,50,.6)): f.n(c,b,'conga',m,.5,.46*w,-.25,.18)
            for k in range(8): f.n(c,k/2,'chocalho',60,.2,.26 if k%2 else .14,.35,.12)
        if i>=8:
            for b in(0,1.5,2.5,3): f.n(c,b,'harpa',v[1]-12,.5,.36,.2,.25); f.n(c,b,'harpa',v[2]-12,.5,.32,.25,.25)
    M='B5:1.5 A5:.5 G5:1 D5:1 F#5:1.5 G5:.5 A5:2 G5:1.5 F#5:.5 E5:1 B4:1 E5:2 D5:2 B5:1.5 A5:.5 G5:1 B5:1 D6:2 A5:2 C6:1 B5:1 A5:1 G5:1 A5:4'
    f.mel(9,'flauta',M,.50,.05,.4); f.mel(17,'piano','E5:1 G5:1 B5:2 C6:1.5 B5:.5 G5:2 B5:1 A5:1 G5:1 D5:1 F#5:4 E5:1 A5:1 C6:2 B5:1.5 G5:.5 E5:2 F#5:2 G5:1 F#5:1 A5:4',.62,-.1,.4); f.mel(25,'flauta',M.rsplit(' ',5)[0]+' C6:1 B5:1 A5:1 F#5:1 G5:4',.50,.05,.4); f.mel(25,'cordas','B4:4 A4:4 G4:4 G4:4 D5:4 D5:4 E5:4 D5:4',.45,.2,.45)
    return f,-20
def vitoria():
    f=Faixa(96,3,7,False,4); 
    for b,m in((0,'D4'),(.75,'D4'),(1,'F#4'),(2,'A4'),(3,'D5')): f.n(1,b,'metais',m,.7 if b<3 else 5,1,-.1,.5); f.n(1,b,'metais',midi(m)-12,.7 if b<3 else 5,.7,.1,.5)
    for m in('D3','A3','D4','F#4','A4','D5'): f.n(1,3,'cordas',m,6,.6,(midi(m)%5-2)*.2,.5); f.n(1,3,'coro',m,6,.5,-(midi(m)%5-2)*.2,.6)
    for b,w in((0,.6),(1,.6),(2,.7),(2.5,.6),(2.75,.7),(3,1),(5,.6),(7,.8)): f.n(1,b,'taiko',29,1,.8*w,0,.4)
    f.n(1,0,'prato',49,3,.8,0,.4); f.mel(2,'sino','D6:1 A5:1 F#5:1 D6:2',.6,.3,.6); return f,-16
def derrota():
    f=Faixa(66,3,8,False,3); f.mel(1,'cordas','A4:2 F4:1 E4:1 D4:2 C4:2 Bb3:3 A3:1',.9,.1,.5); f.mel(1,'piano','A5:2 F5:1 E5:1 D5:4 D5:4',.6,-.1,.6)
    for c,a in((1,'Dm'),(2,'Bb'),(3,'Gm')):
        r,q=acorde(a); f.n(c,0,'taiko',26,1,.6,0,.5)
        for m in voz(r,q,57): f.n(c,0,'pad',m,3.8,.9,(m%5-2)*.2,.5); f.n(c,0,'coro',m,3.8,.4,(m%5-2)*.2,.6)
    return f,-18
FAIXAS=dict(tema=tema,planicie=planicie,oficina=oficina,batalha=batalha,rebelde=rebelde,colonias=colonias,vitoria=vitoria,derrota=derrota)
def faz(x): n,o=x; f,l=FAIXAS[n](); return f.fim(f'{o}/m_{n}.ogg',l)
if __name__=='__main__':
    with ProcessPoolExecutor(4) as p:
        for r in p.map(faz,[(n,sys.argv[1]) for n in(sys.argv[2:] or FAIXAS)]): print(r,flush=True)
