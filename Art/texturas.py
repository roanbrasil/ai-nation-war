# Texturas que se repetem sem emenda, geradas por ruído (numpy). python3 texturas.py ../Game/tex
import sys, numpy as np
from PIL import Image
out=sys.argv[1]; N=1024; R=np.random.default_rng(7)
fx=np.fft.fftfreq(N)[:,None]*N; fy=np.fft.fftfreq(N)[None,:]*N
def noise(beta,lo=1,hi=512,ax=1,ay=1):          # ruído 1/f^beta periódico
    f=np.hypot(fx*ax,fy*ay); a=np.where((f>=lo)&(f<=hi),1/np.maximum(f,1)**beta,0)
    n=np.fft.ifft2(np.fft.fft2(R.standard_normal((N,N)))*a).real
    return norm(n)
def norm(n): lo,hi=np.percentile(n,[.5,99.5]); return np.clip((n-lo)/(hi-lo),0,1)
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def worley(k,seed=0):                           # distância às duas sementes mais próximas, periódica
    r=np.random.default_rng(seed); p=r.random((k,2))*N; y,x=np.mgrid[0:N,0:N]; d1=np.full((N,N),1e9); d2=d1.copy(); wx=(noise(1.6,2,60)-.5)*50; wy=(noise(1.6,2,60)-.5)*50
    for q in p:
        dx=np.abs((x+wx-q[0])%N); dx=np.minimum(dx,N-dx); dy=np.abs((y+wy-q[1])%N); dy=np.minimum(dy,N-dy); d=np.hypot(dx,dy); m=d<d1; d2=np.where(m,d1,np.minimum(d2,d)); d1=np.where(m,d,d1)
    return d1,d2
def save(n,*c): Image.fromarray((np.clip(np.dstack(c),0,1)*255+.5).astype('uint8')).save(f'{out}/{n}.png')
def normal(h,s):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*s; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*s; l=np.sqrt(dx*dx+dy*dy+1); return -dx/l*.5+.5, dy/l*.5+.5, 1/l*.5+.5
# ruídos: manchas grandes, grão, arranhões, escorridos verticais
scr=np.zeros((N,N))
for _ in range(420):
    x,y,t,L=R.random()*N,R.random()*N,R.normal(0,.5)+R.choice([0,1.57]),R.integers(20,170); i=np.arange(L); scr[(y+np.sin(t)*i).astype(int)%N,(x+np.cos(t)*i).astype(int)%N]=R.uniform(.4,1)
scr=np.maximum(scr,.5*np.roll(scr,1,0)); save('ruido',noise(1.5,2),noise(.7,12),scr,noise(1.1,2,400,ax=.12,ay=1))
# painéis de blindagem: subdivisão recursiva com sulcos e rebites
h=np.ones((N,N))*.5; g=np.zeros((N,N))
def split(x,y,w,q,d):
    if d==0 or (d<4 and R.random()<.22) or min(w,q)<70:
        h[y:y+q,x:x+w]+=R.uniform(-.06,.06); g[y:y+3,x:x+w]=1; g[y:y+q,x:x+3]=1
        if R.random()<.55:
            for a in range(x+14,x+w-8,44):
                for b in (y+14,y+q-12): h[b-3:b+3,a-3:a+3]+=.12
        if R.random()<.2 and w>90 and q>60:
            for b in range(y+22,y+q-20,12): h[b:b+5,x+22:x+w-20]-=.22
        return
    if w>q: c=int(w*R.uniform(.3,.7)); split(x,y,c,q,d-1); split(x+c,y,w-c,q,d-1)
    else: c=int(q*R.uniform(.3,.7)); split(x,y,w,c,d-1); split(x,y+c,w,q-c,d-1)
split(0,0,N,N,7); h=h-g*.35+noise(1.2,8)*.03-scr*.03; save('painel_n',*normal(h,3.0)); save('painel_m',1-g*.75,h,g)
# concreto: poros, rachaduras, marcas de fôrma
d1,d2=worley(26,3); crack=1-ss(0,5,(d2-d1)); crack*=ss(.42,.6,noise(1.5,2,30)); pores=ss(.80,.93,noise(.4,40,300)); form=np.zeros((N,N)); form[::256]=1; form[1::256]=1; form[:,::512]=1; form[:,1::512]=1
h=noise(1.3,3)*.35-crack*.55-pores*.25-form*.25; save('concreto_n',*normal(h,4)); save('concreto_m',1-np.maximum(crack*.85,form*.4)-pores*.25,noise(1.7,2,60),noise(.8,10))
# terra: pedras, torrões, marcas
d1,d2=worley(420,5); st=np.random.default_rng(9).random(1); peb=ss(16,4,d1)*ss(.45,.62,noise(1.2,3,60)); base=noise(1.45,2); h=base*.8+peb*.32+noise(.6,40)*.10
a=np.dstack([.30+.17*base,.255+.145*base,.205+.115*base])*(.75+.5*noise(.6,20)[...,None]); a=a*(1-peb[...,None]*.6)+np.dstack([.42,.40,.37]*1)*(peb*.6)[...,None] if False else a*(1-.6*peb[...,None])+np.array([.40,.38,.35])*(.6*peb)[...,None]
save('terra_a',*[a[...,i] for i in range(3)]); save('terra_n',*normal(h,5)); save('terra_h',h/h.max(),peb,noise(1.6,2,40))
# asfalto quebrado
d1,d2=worley(60,11); crack=1-ss(0,6,d2-d1); crack*=ss(.3,.5,noise(1.5,2,20)); gr=noise(.25,60,480); b=noise(1.7,2,80); v=.13+.07*gr+.05*b-.08*crack
save('asfalto_a',v*1.03,v,v*.97); save('asfalto_n',*normal(gr*.22+b*.15-crack*.6,4)); save('asfalto_h',1-crack,gr,b)
