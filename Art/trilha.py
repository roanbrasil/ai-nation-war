# Trilha do clipe, sintetizada. python3 trilha.py saida.wav segundos cortes(segundos,separados,por,virgula)
import sys, wave, numpy as np
F=44100; dur=float(sys.argv[2]); cort=[float(x) for x in sys.argv[3].split(',')]; N=int(dur*F); L=np.zeros(N+F*6); R=np.zeros(N+F*6); g=np.random.default_rng(4)
def T(s): return np.arange(int(s*F))/F
def lp(x,c): X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/F); return np.fft.irfft(X/(1+(f/c)**4)**.5,len(x))
def hp(x,c): return x-lp(x,c)
def add(t,x,v=1,pan=0):
    i=int(t*F); 
    if i<0 or i>=N: return
    e=min(len(L),i+len(x)); x=x[:e-i]*v; L[i:e]+=x*np.cos((pan+1)*np.pi/4); R[i:e]+=x*np.sin((pan+1)*np.pi/4)
def saw(f,t,n=14): return sum(np.sin(2*np.pi*f*k*t+k)/k for k in range(1,n) if f*k<9000)
def corda(f,d,corte=1400): t=T(d); x=sum(saw(f*(1+q),t) for q in(-.004,0,.0045)); return lp(x,corte)*np.minimum(1,t/.35)*np.minimum(1,(d-t)/.5)/3
def curto(f,d=.16): t=T(d); return lp(saw(f,t,10)+saw(f*1.006,t,10),1900)*np.exp(-t*16)*np.minimum(1,t*300)/2
def taiko(v=1): t=T(1.5); return np.tanh(2.4*(np.sin(2*np.pi*(46*t+3.2*(1-np.exp(-t*24))))*np.exp(-t*4.2)+lp(g.standard_normal(len(t)),700)*np.exp(-t*26)*.9))*v
def caixa(): t=T(.3); return hp(g.standard_normal(len(t)),1400)*np.exp(-t*20)*.5+np.sin(2*np.pi*190*t)*np.exp(-t*26)*.5
def impacto(): t=T(4); return np.tanh(3*(np.sin(2*np.pi*(29*t+4*(1-np.exp(-t*7))))*np.exp(-t*1.4)+lp(g.standard_normal(len(t)),420)*np.exp(-t*3)*1.6))
def sobe(d): t=T(d); return hp(lp(g.standard_normal(len(t)),5000),500)*(t/d)**3*.5+np.sin(2*np.pi*(120*t+260*t**2/d))*(t/d)**3*.25
def metal(f,d): t=T(d); return np.tanh(1.7*lp(saw(f,t)+saw(f*1.5,t,10)*.6+saw(f*.5,t,16),900+0*f))*np.minimum(1,t/.05)*np.exp(-t*.9)
B=60/120.; D2=36.71*2; no=lambda n: D2*2**(n/12)
ac=[(0,3,7),(-4,0,3),(3,7,10),(-2,2,5)]; a,b=cort[1],cort[-2]; fim=cort[-1]  # a: entra a batida; b: usina; fim: logotipo
t=0; i=0
while t<b+.1:
    c=ac[i%4]; f=.45 if t<a else 1.0; d=8*B if t<a else 4*B
    for n in c: add(t,corda(no(n+12),d+.5,900 if t<a else 1700),.10*f,(n%5-2)/4); add(t,corda(no(n+24),d+.5,1200 if t<a else 2400),.05*f,-(n%5-2)/4)
    add(t,corda(no(c[0]),d+.4,420),.26*f)
    if t>=a:
        for k in range(16): add(t+k*B/4,curto(no(c[[0,0,2,0,1,0,2,0,0,0,2,0,1,2,1,0][k]]+12+(12 if k%8==6 else 0))),.17,.35*(-1)**k)
        for k,v in((0,1),(1.5,.6),(2,.9),(3.5,.55),(3.75,.7)): add(t+k*B,taiko(v),.5)
        if t>cort[2]-.1:
            for k in(1,3): add(t+k*B,caixa(),.42)
            for k in range(8): add(t+k*B/2,hp(g.standard_normal(1800),6000)*np.exp(-np.arange(1800)/330),.07,.4)
        if t>cort[4]-.1: add(t,metal(no(c[0]+12),4*B),.13,-.3); add(t+2.5*B,metal(no(c[2]+12),1.5*B),.10,.3)
    t+=d; i+=1
for q in cort[1:]: add(q,impacto(),.5); add(q-1.2,sobe(1.2),.30)
for n in(0,7,12,15,19,24): add(fim,corda(no(n+12),4.3,2200),.13,(n%5-2)/4)
add(fim,metal(no(12),4),.18); x=np.stack([L,R],1)[:N]
for k,dl in enumerate((.031,.047,.071,.113,.173,.241)): m=int(dl*F); y=np.zeros_like(x); y[m:]=x[:-m,::-1 if k%2 else 1]; x=x+y*.20*.8**k
x=np.tanh(x*1.05); x[-F:]*=np.linspace(1,0,F)[:,None]; x/=np.abs(x).max()*1.12; w=wave.open(sys.argv[1],'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(F); w.writeframes((x*32767).astype('<i2').tobytes())
