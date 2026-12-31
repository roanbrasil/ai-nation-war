# Efeitos sonoros e trilha ambiente sintetizados. python3 sons.py ../Game/snd
import sys, wave, numpy as np
o=sys.argv[1]; F=44100; R=np.random.default_rng(3)
def T(s): return np.arange(int(s*F))/F
def lp(x,fc): X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/F); return np.fft.irfft(X/(1+(f/fc)**4)**.5,len(x))
def bp(x,a,b): X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/F); return np.fft.irfft(X*np.exp(-((np.log2(np.maximum(f,1)/((a*b)**.5)))/(np.log2(b/a)/2))**2),len(x))
def n(t): return R.standard_normal(len(t))
def save(name,x,g=.8,loop=False):
    x=x/np.abs(x).max()*g
    if not loop: k=min(400,len(x)//8); x[-k:]*=np.linspace(1,0,k)
    w=wave.open(f'{o}/{name}.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(F); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
t=T(.35); save('tiro',np.tanh(3*(bp(n(t),500,5000)*np.exp(-t*45)*2+np.sin(2*np.pi*(90*t+3*(1-np.exp(-t*60))))*np.exp(-t*22)+lp(n(t),900)*np.exp(-t*14)*.8)),.7)
t=T(.32); save('laser',(np.sin(2*np.pi*(380*t+26*(1-np.exp(-t*24))))*np.exp(-t*13)+.35*np.sign(np.sin(2*np.pi*(190*t+13*(1-np.exp(-t*24)))))*np.exp(-t*18)+bp(n(t),2000,8000)*np.exp(-t*50)),.55)
t=T(1.6); save('canhao',np.tanh(4*(np.sin(2*np.pi*(38*t+4*(1-np.exp(-t*18))))*np.exp(-t*5)+lp(n(t),1400)*np.exp(-t*9)*2+lp(n(t),260)*np.exp(-t*2.8)*2)),.9)
t=T(2.2); save('explosao',np.tanh(3*(lp(n(t),700)*np.exp(-t*4)*3+np.sin(2*np.pi*(30*t+5*(1-np.exp(-t*9))))*np.exp(-t*3)+bp(n(t),1500,6000)*np.exp(-t*7)*(R.random(len(t))>.97)*4)),.95)
t=T(.09); save('clique',np.sin(2*np.pi*1150*t)*np.exp(-t*70)+.4*np.sin(2*np.pi*1725*t)*np.exp(-t*90),.35)
t=T(.16); save('ordem',np.sin(2*np.pi*620*t)*np.exp(-t*35)+np.where(t>.06,np.sin(2*np.pi*930*t)*np.exp(-(t-.06)*35),0),.35)
t=T(.9); save('resgate',sum(np.where(t>i*.1,np.sin(2*np.pi*f*t)*np.exp(-(t-i*.1)*5),0) for i,f in enumerate((523,659,784,1047))),.4)
t=T(.8); save('alerta',np.sin(2*np.pi*(520+90*np.sign(np.sin(2*np.pi*5*t)))*t)*np.minimum(1,(0.8-t)*6),.3)
t=T(1.1); save('missil',bp(n(t),300,2600)*np.minimum(1,t*30)*np.exp(-t*3.2)+.5*lp(n(t),300)*np.exp(-t*4),.6)
t=T(1.4); save('invasao',sum(np.sin(2*np.pi*f*t)*(np.sin(2*np.pi*r*t)>0)*np.exp(-t*2.2) for f,r in((880,11),(1320,17),(440,7)))+.5*np.sin(2*np.pi*(200*t+400*t*t))*np.exp(-t*2),.45)
t=T(.18); save('machado',lp(n(t),1800)*np.exp(-t*60)+.8*np.sin(2*np.pi*170*t)*np.exp(-t*38),.5); save('picareta',(np.sin(2*np.pi*2350*t)+.6*np.sin(2*np.pi*3710*t))*np.exp(-t*42)*.5+bp(n(t),1500,6000)*np.exp(-t*90),.35)
t=T(.7); save('pronto',sum(np.where(t>i*.12,np.sin(2*np.pi*f*t)*np.exp(-(t-i*.12)*7),0) for i,f in enumerate((587,880))),.4)
# ambiente de 32 s em laço: frequências múltiplas de 1/32 Hz e ruído periódico, sem emenda
t=T(32); q=lambda f: round(f*32)/32; m=lambda f,p=0: .5+.5*np.sin(2*np.pi*q(f)*t+p)
x=sum(a*np.sin(2*np.pi*q(f)*t+2*np.sin(2*np.pi*q(.06)*t))*m(s,p) for f,a,s,p in((55,.5,.0625,0),(82.4,.32,.09375,1),(110,.2,.03125,2),(130.8,.13,.0625,3),(164.8,.08,.125,4),(41.2,.5,.03125,1)))
x=x+lp(n(t),350)*(.3+.7*m(.09375))*.55+bp(n(t),300,900)*m(.0625,2)**3*.25; save('ambiente',x,.5,True)
# virada de era: tambor grave e acorde que sobe
t=T(3.2); save('era',np.sin(2*np.pi*(46*t+4*(1-np.exp(-t*14))))*np.exp(-t*3.2)*1.6+lp(n(t),500)*np.exp(-t*5)*.8+sum(np.where(t>.18+i*.16,(np.sin(2*np.pi*f*t)+.4*np.sin(4*np.pi*f*t)+.2*np.sin(6*np.pi*f*t))*(1-np.exp(-np.maximum(t-.18-i*.16,0)*14))*np.exp(-np.maximum(t-.18-i*.16,0)*1.5),0) for i,f in enumerate((196,294,392,494,587)))*.5,.7)
