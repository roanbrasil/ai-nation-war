# Bandeiras simplificadas, ícones de recursos e de comandos. python3 icones.py ../Game/ico
import sys, math, os
from PIL import Image, ImageDraw
O=sys.argv[1]; os.makedirs(O,exist_ok=True); S=4
def star(d,x,y,r,c,n=5,a0=-90): d.polygon([(x+(r if i%2==0 else r*.4)*math.cos(math.radians(a0+i*180/n)),y+(r if i%2==0 else r*.4)*math.sin(math.radians(a0+i*180/n))) for i in range(2*n)],fill=c)
def flag(n,f):
    W,H=96*S,64*S; i=Image.new('RGB',(W,H)); d=ImageDraw.Draw(i); f(d,W,H); i=i.resize((96,64),Image.LANCZOS); i.save(f'{O}/nacao{n}.png')
def br(d,W,H): d.rectangle((0,0,W,H),fill=(0,146,64)); d.polygon([(W*.08,H/2),(W/2,H*.09),(W*.92,H/2),(W/2,H*.91)],fill=(255,216,0)); r=H*.25; d.ellipse((W/2-r,H/2-r,W/2+r,H/2+r),fill=(0,39,118)); d.arc((W/2-r*1.7,H/2-r*.35,W/2+r*1.5,H/2+r*2.4),222,318,fill='white',width=int(H*.05))
def us(d,W,H):
    for k in range(13): d.rectangle((0,H*k/13,W,H*(k+1)/13),fill=(178,34,52) if k%2==0 else 'white')
    d.rectangle((0,0,W*.42,H*7/13),fill=(40,50,110)); [star(d,W*(.045+.082*x),H*(.075+.13*y),H*.035,'white') for x in range(5) for y in range(4)]
def cn(d,W,H): d.rectangle((0,0,W,H),fill=(222,41,16)); star(d,W*.17,H*.26,H*.17,(255,222,0)); [star(d,W*x,H*y,H*.055,(255,222,0)) for x,y in((.34,.1),(.41,.21),(.41,.36),(.34,.47))]
def jp(d,W,H): d.rectangle((0,0,W,H),fill='white'); r=H*.3; d.ellipse((W/2-r,H/2-r,W/2+r,H/2+r),fill=(188,0,45))
def v3(*c): return lambda d,W,H:[d.rectangle((W*k/3,0,W*(k+1)/3,H),fill=c[k]) for k in range(3)]
def h3(*c): return lambda d,W,H:[d.rectangle((0,H*k/3,W,H*(k+1)/3),fill=c[k]) for k in range(3)]
def ca(d,W,H):
    d.rectangle((0,0,W,H),fill='white'); [d.rectangle((a*W,0,b*W,H),fill=(216,6,33)) for a,b in((0,.25),(.75,1))]
    L=[(0,-1),(.18,-.62),(.4,-.72),(.32,-.2),(.6,-.48),(.68,-.3),(.98,-.34),(.86,-.02),(.98,.08),(.48,.46),(.54,.62),(.05,.55),(.05,1)]; L+=[(-x,y) for x,y in L[::-1]]; d.polygon([(W/2+x*H*.33,H/2+y*H*.36) for x,y in L],fill=(216,6,33))
def uk(d,W,H):
    d.rectangle((0,0,W,H),fill=(1,33,105)); 
    for a,b in(((0,0),(W,H)),((0,H),(W,0))): d.line((a,b),fill='white',width=int(H*.2)); d.line((a,b),fill=(200,16,46),width=int(H*.08))
    for w,c in((.32,'white'),(.19,(200,16,46))): d.rectangle((W/2-H*w/2,0,W/2+H*w/2,H),fill=c); d.rectangle((0,H/2-H*w/2,W,H/2+H*w/2),fill=c)
for n,f in enumerate((br,us,cn,jp,v3((0,38,140),'white',(237,41,57)),ca,h3('white',(0,57,166),(213,43,30)),uk)): flag(n,f)
def ia(d,W,H): d.rectangle((0,0,W,H),fill=(14,10,24)); [d.line((W*.5,H*.5,W*(.5+.44*math.cos(a)),H*(.5+.42*math.sin(a))),fill=(120,40,190),width=int(H*.03)) for a in [k*math.pi/4 for k in range(8)]]; d.ellipse((W/2-H*.3,H*.2,W/2+H*.3,H*.8),fill=(170,50,255)); d.ellipse((W/2-H*.2,H*.3,W/2+H*.2,H*.7),fill=(14,10,24)); d.ellipse((W/2-H*.1,H*.4,W/2+H*.1,H*.6),fill=(255,40,60))
flag(8,ia); A=Image.new('RGB',(192,128*9)); [A.paste(Image.open(f'{O}/nacao{n}.png').resize((192,128),Image.LANCZOS),(0,128*n)) for n in range(9)]; A.save(O+'/../tex/bandeiras.png')
def ico(n,f):
    i=Image.new('RGBA',(64*S,64*S)); d=ImageDraw.Draw(i); f(d,64*S); i.resize((64,64),Image.LANCZOS).save(f'{O}/{n}.png')
def P(d,q,c,U): d.polygon([(x*U,y*U) for x,y in q],fill=c)
def comida(d,U): d.ellipse((.12*U,.28*U,.7*U,.86*U),fill=(196,84,52)); d.ellipse((.22*U,.36*U,.5*U,.6*U),fill=(226,122,84)); d.line((.62*U,.38*U,.84*U,.16*U),fill=(240,232,215),width=int(.1*U)); d.ellipse((.76*U,.06*U,.9*U,.2*U),fill=(240,232,215)); d.ellipse((.82*U,.12*U,.96*U,.26*U),fill=(240,232,215))
def madeira(d,U):
    for x,y in((.08,.5),(.4,.5),(.24,.2)): d.rounded_rectangle((x*U,y*U,(x+.52)*U,(y+.3)*U),.14*U,fill=(128,82,44)); d.ellipse((x*U,y*U,(x+.3)*U,(y+.3)*U),fill=(214,168,110)); d.ellipse(((x+.08)*U,(y+.08)*U,(x+.22)*U,(y+.22)*U),outline=(150,100,56),width=int(.025*U))
def pedra(d,U): P(d,((.08,.8),(.2,.42),(.44,.3),(.6,.5),(.66,.82)),(150,150,148),U); P(d,((.5,.84),(.58,.5),(.78,.42),(.94,.64),(.9,.84)),(112,112,112),U); P(d,((.2,.42),(.44,.3),(.42,.56),(.24,.62)),(190,190,186),U)
def barra(c,e): 
    def f(d,U):
        for x,y in((.04,.56),(.46,.56),(.25,.26)): P(d,((x,y+.28),(x+.08,y),(x+.42,y),(x+.5,y+.28)),c,U); P(d,((x+.08,y),(x+.42,y),(x+.38,y+.08),(x+.12,y+.08)),e,U)
    return f
def cristal(c,e): return lambda d,U:(P(d,((.5,.04),(.68,.3),(.6,.94),(.4,.94),(.32,.3)),c,U),P(d,((.5,.04),(.5,.94),(.4,.94),(.32,.3)),e,U),P(d,((.22,.42),(.34,.58),(.36,.94),(.16,.94),(.1,.6)),e,U),P(d,((.8,.36),(.92,.54),(.86,.94),(.66,.94),(.68,.56)),c,U))
def grafite(d,U): P(d,((.1,.7),(.26,.3),(.62,.18),(.9,.46),(.8,.82),(.36,.9)),(62,64,72),U); P(d,((.26,.3),(.62,.18),(.56,.46),(.34,.54)),(110,114,126),U)
def grafeno(d,U):
    for x,y in((.5,.24),(.27,.64),(.73,.64)): d.line([((x+.25*math.cos(math.radians(30+60*k)))*U,(y+.25*math.sin(math.radians(30+60*k)))*U) for k in range(8)],fill=(90,235,215),width=int(.07*U),joint='curve')
def petroleo(d,U): P(d,((.5,.05),(.76,.46),(.24,.46)),(40,38,46),U); d.ellipse((.2*U,.34*U,.8*U,.94*U),fill=(40,38,46)); d.arc((.3*U,.44*U,.7*U,.84*U),100,180,fill=(180,170,200),width=int(.06*U))
def uranio(d,U): d.ellipse((.06*U,.06*U,.94*U,.94*U),fill=(120,230,60)); [d.pieslice((.14*U,.14*U,.86*U,.86*U),a,a+60,fill=(24,40,16)) for a in(0,120,240)]; d.ellipse((.37*U,.37*U,.63*U,.63*U),fill=(120,230,60)); d.ellipse((.42*U,.42*U,.58*U,.58*U),fill=(24,40,16))
def chip(d,U): [d.rectangle((a*U,b*U,(a+.08)*U,(b+.84)*U),fill=(225,185,90)) for a in(.27,.46,.65) for b in(.08,)]; [d.rectangle((.08*U,a*U,.92*U,(a+.08)*U),fill=(225,185,90)) for a in(.27,.46,.65)]; d.rounded_rectangle((.18*U,.18*U,.82*U,.82*U),.06*U,fill=(28,64,74)); d.rectangle((.34*U,.34*U,.66*U,.66*U),fill=(80,220,235))
def raio(d,U): P(d,((.6,.02),(.16,.56),(.46,.56),(.36,.98),(.84,.4),(.52,.4)),(255,220,60),U)
def pop(d,U): d.ellipse((.32*U,.08*U,.68*U,.44*U),fill=(225,230,235)); d.pieslice((.14*U,.5*U,.86*U,1.3*U),180,360,fill=(225,230,235))
def chave(d,U): d.ellipse((.06*U,.3*U,.46*U,.7*U),outline=(255,90,200),width=int(.1*U)); d.rectangle((.44*U,.45*U,.94*U,.55*U),fill=(255,90,200)); [d.rectangle((x*U,.5*U,(x+.08)*U,.72*U),fill=(255,90,200)) for x in(.68,.84)]
for n,f in enumerate((comida,madeira,pedra,barra((120,128,140),(190,198,210)),barra((222,166,40),(255,222,110)),cristal((120,175,215),(180,220,245)),grafite,grafeno,petroleo,uranio,chip)): ico(f'rec{n}',f)
ico('energia',raio); ico('pop',pop); ico('chave',chave); W=(230,240,245)
ico('parar',lambda d,U:d.rounded_rectangle((.2*U,.2*U,.8*U,.8*U),.08*U,fill=(235,90,70))); ico('voltar',lambda d,U:P(d,((.1,.5),(.5,.14),(.5,.36),(.9,.36),(.9,.64),(.5,.64),(.5,.86)),W,U))
ico('consertar',lambda d,U:(d.line((.2*U,.84*U,.66*U,.36*U),fill=(170,120,70),width=int(.12*U)),P(d,((.42,.22),(.6,.06),(.94,.4),(.8,.58)),W,U))); ico('descer',lambda d,U:(P(d,((.5,.72),(.2,.38),(.4,.38),(.4,.08),(.6,.08),(.6,.38),(.8,.38)),W,U),d.rectangle((.14*U,.8*U,.86*U,.9*U),fill=W)))
ico('demolir',lambda d,U:(d.line((.2*U,.2*U,.8*U,.8*U),fill=(235,90,70),width=int(.14*U)),d.line((.8*U,.2*U,.2*U,.8*U),fill=(235,90,70),width=int(.14*U)))); ico('atacar',lambda d,U:(d.ellipse((.16*U,.16*U,.84*U,.84*U),outline=(255,90,70),width=int(.08*U)),d.rectangle((.46*U,.02*U,.54*U,.98*U),fill=(255,90,70)),d.rectangle((.02*U,.46*U,.98*U,.54*U),fill=(255,90,70))))
ico('era',lambda d,U:(star(d,.5*U,.52*U,.46*U,(255,210,80)))); ico('arma',lambda d,U:(P(d,((.44,.7),(.44,.2),(.5,.04),(.56,.2),(.56,.7)),W,U),d.rectangle((.28*U,.66*U,.72*U,.74*U),fill=(222,166,40)),d.rectangle((.45*U,.72*U,.55*U,.95*U),fill=(140,90,50)))); ico('escudo',lambda d,U:P(d,((.5,.06),(.88,.2),(.84,.6),(.5,.95),(.16,.6),(.12,.2)),(110,170,230),U)); ico('coleta',lambda d,U:(d.arc((.1*U,.12*U,.9*U,.9*U),200,340,fill=W,width=int(.12*U)),d.line((.5*U,.16*U,.5*U,.95*U),fill=(170,120,70),width=int(.1*U))))
