# Ícones dos modos Fora de Controle e Colônias. python3 icones_modos.py ../Game/ico
import sys, math
from PIL import Image, ImageDraw
O=sys.argv[1]; S=4
def ico(n,f):
    i=Image.new('RGBA',(128*S,128*S)); d=ImageDraw.Draw(i); f(d,128*S); i.resize((128,128),Image.LANCZOS).save(f'{O}/{n}.png')
def P(d,q,c,U): d.polygon([(x*U,y*U) for x,y in q],fill=c)
def escudo(d,U,c,e):
    q=((.5,.06),(.86,.18),(.84,.56),(.5,.94),(.16,.56),(.14,.18)); P(d,q,e,U); P(d,[(.5+(x-.5)*.84,.5+(y-.5)*.84) for x,y in q],c,U)
B=(240,250,250)
def caixas(d,U):
    for x,y in((.32,.5),(.52,.5),(.42,.3)): d.rectangle((x*U,y*U,(x+.17)*U,(y+.17)*U),fill=B)
def mira(d,U):
    d.ellipse((.3*U,.27*U,.7*U,.67*U),outline=B,width=int(.05*U)); d.line((.5*U,.2*U,.5*U,.74*U),fill=B,width=int(.04*U)); d.line((.23*U,.47*U,.77*U,.47*U),fill=B,width=int(.04*U))
def olho(d,U):
    d.ellipse((.26*U,.33*U,.74*U,.61*U),outline=B,width=int(.05*U)); d.ellipse((.42*U,.39*U,.58*U,.55*U),fill=B)
def nucleo(d,U):
    d.rectangle((.36*U,.33*U,.64*U,.61*U),fill=B)
    for k in(.41,.5,.59):
        for a in((k,.24,k,.7),(.27,k-.03,.73,k-.03)): d.line([v*U for v in a],fill=B,width=int(.03*U))
for n,c,e,s in((0,(28,108,140),(110,225,255),caixas),(1,(140,52,34),(255,150,100),mira),(2,(98,46,140),(215,150,255),olho),(3,(34,112,66),(130,255,170),nucleo)):
    ico(f'cura{n}',lambda d,U:(escudo(d,U,c,e),s(d,U)))
def estrada(d,U):
    P(d,((.38,.08),(.62,.08),(.94,.94),(.06,.94)),(58,66,76),U); P(d,((.38,.08),(.42,.08),(.16,.94),(.06,.94)),(110,225,255),U); P(d,((.58,.08),(.62,.08),(.94,.94),(.84,.94)),(110,225,255),U)
    for a,b,w in((.16,.28,.015),(.38,.54,.025),(.66,.88,.035)): P(d,((.5-w,a),(.5+w,a),(.5+w*1.3,b),(.5-w*1.3,b)),B,U)
ico('estrada',estrada)
def invencao(d,U):
    for k in range(7): a=math.radians(180+30*k); d.line((U*(.5+.38*math.cos(a)),U*(.42+.38*math.sin(a)),U*(.5+.47*math.cos(a)),U*(.42+.47*math.sin(a))),fill=(255,214,110),width=int(.04*U))
    d.ellipse((.23*U,.14*U,.77*U,.68*U),fill=(255,206,84)); P(d,((.36,.58),(.64,.58),(.6,.76),(.4,.76)),(255,206,84),U); d.rounded_rectangle((.39*U,.77*U,.61*U,.92*U),.04*U,fill=(130,142,152)); d.line([(.4*U,.44*U),(.46*U,.54*U),(.5*U,.42*U),(.54*U,.54*U),(.6*U,.44*U)],fill=(150,96,20),width=int(.03*U))
ico('invencao',invencao)
def mercado(d,U):
    for y,c,s in((.34,(120,240,170),1),(.66,(255,206,84),-1)):
        q=[(.12,-.06),(.62,-.06),(.62,-.17),(.9,0),(.62,.17),(.62,.06),(.12,.06)]; P(d,[((x if s>0 else 1-x),y+v) for x,v in q],c,U)
ico('mercado',mercado)
