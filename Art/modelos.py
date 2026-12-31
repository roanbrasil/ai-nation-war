# Modelos do jogo, 100% por código. blender -b -P modelos.py -- ../Game/models [previa.png]
# Frente = -Y (vira +Z no Godot). Cor de vértice: R = aresta gasta, G = variação de tom por peça.
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix, Euler
A=sys.argv[sys.argv.index('--')+1:]; OUT=A[0]; PRE=A[1] if len(A)>1 else None
bpy.ops.wm.read_factory_settings(use_empty=True); C=bpy.context.scene.collection
COL=dict(sov=(.05,.055,.065),plate=(.2,.2,.22),rust=(.25,.11,.05),olive=(.14,.16,.08),tan=(.33,.26,.16),dark=(.03,.03,.033),conc=(.3,.29,.27),cloth=(.16,.15,.12),orange=(.6,.2,.04),yellow=(.6,.4,.05),skin=(.4,.24,.16),red=(1,.05,.02),cyan=(.1,.7,1),warm=(1,.45,.12),glass=(.03,.05,.06),time=(.1,.5,.9),luz=(.2,.8,1),white=(.7,.7,.68),leaf=(.09,.16,.05),leaf2=(.2,.2,.06),bark=(.12,.08,.05),gold=(.8,.5,.1),crystal=(.35,.6,.75),solar=(.02,.05,.18),uran=(.3,1,.2),graph=(.05,.05,.06),fur=(.3,.19,.1),fur2=(.12,.11,.1),meat=(.5,.08,.06),earth=(.2,.15,.1),stone=(.35,.34,.32),wall=(.42,.45,.48),lava=(1,.4,.1))
MATS={}
def M(n):
    if n not in MATS:
        m=MATS[n]=bpy.data.materials.new(n); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*COL[n],1); b.inputs['Roughness'].default_value=.55
        if n in('red','cyan','warm','luz','uran'): b.inputs['Emission Color'].default_value=(*COL[n],1); b.inputs['Emission Strength'].default_value=6
    return MATS[n]
class P:
    def __init__(s,name): s.n=name; s.b=bmesh.new(); s.c=s.b.loops.layers.color.new('Col'); s.m=[]; s.X=Matrix()
    def at(s,p=(0,0,0),r=(0,0,0),k=1): s.X=Matrix.Translation(p)@Euler(r).to_matrix().to_4x4()@Matrix.Scale(k,4); return s
    def put(s,b,mat,p,r,bev,smooth):
        if mat not in s.m: s.m.append(mat)
        bf=set(); b.normal_update()
        if bev:
            es=[e for e in b.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>.6]
            bf=set(bmesh.ops.bevel(b,geom=es,offset=bev,segments=1,affect='EDGES',profile=.5,clamp_overlap=True)['faces'])
        R=r.to_4x4() if hasattr(r,'to_4x4') else Euler(r).to_matrix().to_4x4()
        X=s.X@Matrix.Translation(p)@R; g=random.random(); vm={v:s.b.verts.new(X@v.co) for v in b.verts}
        for f in b.faces:
            try: q=s.b.faces.new([vm[v] for v in f.verts])
            except ValueError: continue
            q.material_index=s.m.index(mat); q.smooth=bool(bev) or smooth
            for l in q.loops: l[s.c]=(1 if f in bf else 0,g,0,1)
        b.free(); return s
    def box(s,p,z,m,r=(0,0,0),bev=.02,t=1,ty=None,sh=0):       # t/ty: afunilamento no topo; sh: desloca o topo em y
        ty=t if ty is None else ty; x,y,h=[v/2 for v in z]; b=bmesh.new()
        v=[b.verts.new((i*x*(t if k>0 else 1),j*y*(ty if k>0 else 1)+(sh if k>0 else 0),k*h)) for k in(-1,1) for j in(-1,1) for i in(-1,1)]
        for f in((0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)): b.faces.new([v[i] for i in f])
        return s.put(b,m,p,r,min(bev,min(z)*.3),False)
    def cyl(s,p,r,h,m,rot=(0,0,0),n=16,r2=None,bev=.012):
        r2=r if r2 is None else r2; b=bmesh.new(); V=[[b.verts.new((R*math.cos(2*math.pi*i/n),R*math.sin(2*math.pi*i/n),z)) for i in range(n)] for R,z in((r,-h/2),(r2,h/2))]
        for i in range(n): b.faces.new((V[0][i],V[0][(i+1)%n],V[1][(i+1)%n],V[1][i]))
        b.faces.new(V[0][::-1]); b.faces.new(V[1]); 
        if n<=8 or not bev: return s.put(b,m,p,rot,bev,False)
        return s.put(b,m,p,rot,min(bev,r*.3,h*.3),True)
    def rod(s,p,q,r,m,r2=None,n=10): p,q=Vector(p),Vector(q); d=q-p; return s.cyl((p+q)/2,r,d.length,m,d.to_track_quat('Z','Y').to_matrix(),n,r2,.006)
    def ball(s,p,r,m,k=(1,1,1),seg=14):
        b=bmesh.new(); bmesh.ops.create_uvsphere(b,u_segments=seg,v_segments=seg//2+1,radius=r); bmesh.ops.scale(b,vec=k,verts=b.verts); return s.put(b,m,p,(0,0,0),0,True)
    def ring(s,p,R,r,m,n=40,k=6):
        b=bmesh.new(); V=[[b.verts.new(((R+r*math.cos(2*math.pi*j/k))*math.cos(2*math.pi*i/n),(R+r*math.cos(2*math.pi*j/k))*math.sin(2*math.pi*i/n),r*math.sin(2*math.pi*j/k))) for j in range(k)] for i in range(n)]
        for i in range(n):
            for j in range(k): b.faces.new((V[i][j],V[(i+1)%n][j],V[(i+1)%n][(j+1)%k],V[i][(j+1)%k]))
        return s.put(b,m,p,(0,0,0),0,True)
    def greeb(s,p,w,d,n,m='dark',h=.12):        # miudezas técnicas sobre uma superfície horizontal
        for _ in range(n):
            a,b_=random.uniform(.06,.22),random.uniform(.06,.25); s.box((p[0]+random.uniform(-w,w)/2,p[1]+random.uniform(-d,d)/2,p[2]+h/3),(a,b_,random.uniform(.4,1)*h),random.choice([m,'plate','dark']),bev=.01)
        return s
    def done(s):
        if s.n!='arvore' or len(s.b.faces)<700: bmesh.ops.recalc_face_normals(s.b,faces=s.b.faces)
        me=bpy.data.meshes.new(s.n); s.b.to_mesh(me); s.b.free(); o=bpy.data.objects.new(s.n,me); C.objects.link(o)
        for m in s.m: me.materials.append(M(m))
        w=o.modifiers.new('w','WEIGHTED_NORMAL'); w.keep_sharp=False; w.weight=80; return o
FILES={}
def save(f,*ps): FILES[f]=[p.done() for p in ps]
pi=math.pi; H=pi/2
def rnd(a): return random.uniform(-a,a)
import os
COL['vivo']=(.5,.5,.5); DIR=os.path.dirname(os.path.abspath(__file__)); exec(open(DIR+'/organico.py').read())

# ---------- Soberanos ----------
def leg(L1,L2,k,tag=''):
    u=P('coxa'+tag).at(k=k); a,b=L1/k,L2/k
    u.cyl((0,0,0),.23,.4,'dark',(0,H,0)); u.box((0,.02,a*.5),(.24,.3,a*.85),'sov',bev=.05,t=.8); u.box((0,.17,a*.5),(.34,.09,a*.7),'plate',(.03,0,0),.03,.75); u.rod((.14,-.12,.1),(.1,-.16,a*.8),.035,'plate'); u.rod((-.14,-.12,.1),(-.1,-.16,a*.8),.035,'plate'); u.box((0,.22,a*.62),(.06,.03,a*.22),'luz',bev=0)
    l=P('canela'+tag).at(k=k); l.cyl((0,0,0),.2,.42,'plate',(0,H,0)); l.cyl((0,0,0),.11,.46,'dark',(0,H,0)); l.box((0,0,b*.3),(.22,.26,b*.55),'sov',bev=.05,t=.65); l.box((0,.13,b*.27),(.28,.08,b*.42),'plate',(-.02,0,0),.03,.6); l.rod((0,0,b*.5),(0,0,b*.96),.075,'plate',.055); l.rod((0,-.14,.12),(0,-.03,b*.72),.03,'dark')
    l.cyl((0,0,b*.965),.2,.1,'dark',n=12,r2=.13)
    for i in range(3): t=i*2*pi/3+.5; l.box((.2*math.cos(t),.2*math.sin(t),b*.98),(.26,.1,.09),'plate',(0,.25,t),.02)
    return u,l
b=P('corpo')
b.cyl((0,0,-.42),.6,.26,'dark',n=20); b.cyl((0,0,-.26),.72,.12,'plate',n=20)
b.box((0,.1,0),(1.25,1.7,.5),'sov',bev=.09,t=.8,ty=.86); b.box((0,-.92,-.02),(.95,.7,.42),'sov',(.12,0,0),.09,.72,.6,.08); b.box((0,-.6,.24),(.72,.6,.12),'plate',(.2,0,0),.03,.8)
b.box((0,.28,.3),(.82,1.0,.16),'time',bev=.04,t=.86); b.greeb((0,.35,.38),.6,.75,14); b.box((0,-1.27,.02),(.56,.06,.075),'luz',(.12,0,0),0); b.box((0,-1.25,-.12),(.7,.1,.1),'dark',bev=.02)
for x in(-.15,.15): b.box((x,-1.22,.13),(.07,.08,.05),'luz',(.12,0,0),0)
for s in(-1,1):
    b.box((.68*s,.1,.02),(.16,1.3,.34),'time',(0,.18*s,0),.04,.9); b.box((.74*s,.55,.06),(.05,.34,.06),'luz',bev=0); b.box((.38*s,.98,.05),(.3,.18,.26),'dark',bev=.03)
    for i in range(4): b.box((.38*s,1.08,-.04+i*.06),(.24,.04,.025),'luz' if i%2 else 'plate',bev=0)
    b.cyl((.62*s,.45,.42),.13,.3,'dark',(H,0,0)); b.rod((.5*s,.8,.3),(.56*s,.95,1.05),.012,'dark',n=6)
    for y in(-.52,.52): b.cyl((.62*s,y,-.22),.26,.3,'dark',(0,H,0)); b.cyl((.79*s,y,-.22),.17,.05,'plate',(0,H,0))
g=P('arma'); 
for s in(-1,1):
    g.box((.86*s,.1,.2),(.3,1.0,.34),'sov',bev=.05,t=.85); g.box((.86*s,.15,.39),(.18,.6,.08),'plate',bev=.02); g.cyl((.86*s,-.75,.2),.085,.95,'dark',(H,0,0)); g.cyl((.86*s,-.6,.2),.12,.35,'plate',(H,0,0)); g.cyl((.86*s,-1.22,.2),.12,.2,'plate',(H,0,0)); g.cyl((.86*s,-1.33,.2),.05,.03,'luz',(H,0,0)); g.box((1.02*s,.2,.2),(.05,.5,.05),'luz',bev=0)
save('caminhante',b,g,*leg(1.15,2.25,1))
# artilharia soberana: seis pernas, canhão de trilho
b=P('corpo').at(k=1.3)
b.cyl((0,0,-.36),.8,.3,'dark',n=24); b.box((0,.1,0),(1.7,2.3,.5),'sov',bev=.1,t=.82,ty=.88); b.box((0,-1.2,-.02),(1.2,.7,.4),'sov',(.15,0,0),.09,.7,.6); b.box((0,-1.56,0),(.8,.06,.07),'luz',(.12,0,0),0); b.greeb((0,.6,.25),1.2,1.0,22)
for s in(-1,1):
    b.box((.95*s,.1,0),(.2,1.9,.4),'time',(0,.2*s,0),.05,.9); b.box((1.0*s,-.3,.08),(.05,.6,.05),'luz',bev=0)
    for y in(-.8,0,.8): b.cyl((.82*s,y,-.2),.26,.34,'dark',(0,H,0))
g=P('arma').at(k=1.3); g.cyl((0,.25,.34),.62,.2,'dark',n=24); g.box((0,.35,.68),(.95,1.4,.55),'sov',bev=.09,t=.75,ty=.8); g.box((0,.4,1.0),(.6,.8,.12),'plate',bev=.03); g.greeb((0,.4,1.05),.5,.6,10)
for s in(-1,1): g.box((.15*s,-1.6,.72),(.11,2.9,.24),'plate',bev=.03); g.box((.09*s,-1.6,.72),(.03,2.7,.08),'luz',bev=0); g.box((.55*s,.4,.68),(.08,.7,.1),'luz',bev=0)
for i in range(6): g.box((0,-.5-i*.42,.72),(.52,.13,.36),'sov',bev=.03)
g.box((0,1.15,.7),(.7,.35,.4),'dark',bev=.05); save('cerco',b,g,*leg(1.3,2.7,1.25))
# coletor: drone de carga
b=P('corpo'); b.box((0,0,0),(.9,1.15,.34),'sov',bev=.08,t=.75); b.box((0,.05,.2),(.5,.7,.1),'time',bev=.03); b.greeb((0,.1,.25),.4,.5,8); b.box((0,-.58,.02),(.36,.06,.06),'luz',bev=0); b.cyl((0,0,-.25),.2,.2,'dark')
for s in(-1,1):
    for q in(-1,1): b.rod((.3*s,.35*q,.05),(.95*s,.85*q,.12),.05,'plate'); b.ring((.95*s,.85*q,.14),.42,.045,'sov',24); b.cyl((.95*s,.85*q,.12),.09,.2,'dark')
    b.rod((.18*s,0,-.28),(.42*s,0,-.6),.04,'plate'); b.rod((.42*s,0,-.6),(.24*s,0,-.92),.03,'dark'); b.rod((.2*s,-.3,-.2),(.3*s,-.5,-.7),.03,'dark')
r=P('rotor'); r.cyl((0,0,0),.05,.08,'dark'); 
for i in range(3): r.box((.19*math.cos(i*2.094),.19*math.sin(i*2.094),0),(.36,.07,.012),'plate',(.25,0,i*2.094),0)
c=P('carga'); c.box((0,0,-.85),(.55,.55,.4),'rust',(0,0,.3),.03); c.box((.1,.1,-.6),(.3,.4,.2),'plate',(.2,.1,.8),.02); save('coletor',b,r,c)
# ---------- Resistência ----------
def torso(k):
    work=k=='operario'; cl={'operario':'tan','medico':'white','comando':'dark','atirador':'leaf2','foguete':'olive'}.get(k,'olive'); t=P('tronco')
    t.box((0,0,.06),(.34,.24,.16),'cloth',bev=.05); t.box((0,0,.3),(.42,.26,.4),cl,(.05,0,0),.08,1.12); t.box((0,-.13,.34),(.34,.08,.32),'orange' if work else 'dark',(.05,0,0),.03,1.08); t.box((0,-.175,.4),(.16,.03,.12),'time',(.05,0,0),0)
    for x in(-.12,0,.12): t.box((x,-.18,.2),(.1,.07,.13),'tan',bev=.02)
    t.box((0,.2,.36),(.34,.2,.4),'rust' if work else 'white' if k=='medico' else 'tan',bev=.05); t.cyl((0,-.01,.56),.07,.1,'skin'); t.ball((0,-.02,.69),.115,'skin',(1,1.08,1.15))
    if k=='medico': t.box((0,.31,.38),(.06,.02,.22),'red',bev=0); t.box((0,.31,.38),(.2,.02,.07),'red',bev=0)
    if work: t.ball((0,-.01,.73),.15,'yellow',(1,1.12,.9)); t.cyl((0,-.03,.72),.18,.025,'yellow',n=18); t.box((0,-.17,.79),(.06,.06,.05),'warm',bev=0)
    elif k=='atirador': t.ball((0,.02,.71),.17,'leaf2',(1,1.15,1.05)); t.box((0,.2,.42),(.5,.12,.7),'leaf2',(.12,0,0),.05,.8); t.box((0,-.13,.7),(.12,.05,.05),'luz',bev=0)
    else: t.ball((0,0,.72),.16,'dark' if k=='comando' else 'white' if k=='medico' else 'olive',(1,1.12,.95)); t.box((0,-.13,.7),(.2,.06,.06),'luz',bev=0); t.ring((0,-.0,.58),.11,.045,'time',14); t.rod((.14,.26,.5),(.17,.28,1.05),.008,'dark',n=5)
    for s in(-1,1):
        t.ball((.27*s,0,.46),.1,cl); e=(.33*s,-.1,.22); h=(.1*s-.02,-.36-(.12 if s>0 else 0),.27); t.rod((.27*s,0,.46),e,.065,cl,.055); t.rod(e,h,.055,cl,.045); t.ball(h,.05,'dark')
        if not work: t.box((.31*s,-.01,.48),(.13,.17,.13),'time',(0,.3*s,0),.03)
    if work: t.rod((-.12,-.36,.1),(.16,-.5,.6),.02,'bark'); t.box((.17,-.52,.62),(.08,.32,.06),'plate',(.3,0,0),.01)
    elif k=='foguete': t.cyl((.2,-.15,.66),.085,1.3,'olive',(H,0,0),14); t.cyl((.2,-.84,.66),.11,.12,'dark',(H,0,0),14); t.cyl((.2,.55,.66),.11,.14,'dark',(H,0,0),14); t.box((.2,-.2,.78),(.05,.18,.08),'dark',bev=.01)
    elif k=='medico': t.box((-.03,-.42,.27),(.3,.18,.22),'white',bev=.03); t.box((-.03,-.52,.27),(.05,.02,.14),'red',bev=0); t.box((-.03,-.52,.27),(.14,.02,.05),'red',bev=0)
    else:
        L=1.7 if k=='atirador' else 1; t.box((-.03,-.42,.29),(.06,.5,.1),'dark',bev=.015); t.box((-.03,-.1,.27),(.05,.2,.12),'dark',(.1,0,0),.015); t.cyl((-.03,-.64-.18*L,.31),.018,.36*L,'plate',(H,0,0),8); t.box((-.03,-.45,.2),(.045,.08,.18),'plate',(-.2,0,0),.01); t.cyl((-.03,-.38,.38),.025*(1+.5*(L>1)),.16*L,'dark',(H,0,0),8)
        if k=='comando': t.cyl((-.03,-.98,.31),.032,.22,'dark',(H,0,0),10); t.box((.24,.14,.2),(.1,.14,.2),'rust',bev=.02)
    return t
def limbs(work):
    c='cloth' if not work else 'olive'; u=P('coxa'); u.cyl((0,0,.21),.098,.42,c,n=12,r2=.075); u.box((.08,0,.18),(.05,.13,.15),'dark',bev=.01)
    l=P('canela'); l.cyl((0,0,.18),.075,.4,c,n=12,r2=.06); l.box((0,-.07,.02),(.1,.05,.12),'plate',bev=.02); l.box((0,-.04,.41),(.12,.27,.1),'dark',bev=.03); l.cyl((0,0,.33),.075,.14,'dark',n=12); return u,l
c=P('carga'); c.box((0,.36,.42),(.42,.26,.4),'rust',(0,0,.1),.03); c.rod((-.1,.4,.5),(.1,.5,1.0),.03,'plate'); c.box((.1,.4,.68),(.2,.2,.18),'plate',(.3,.2,.4),.02)
save('operario',torso('operario'),*limbs(True),c)
for k in('soldado','foguete','atirador','medico','comando'): save(k,torso(k),*limbs(False))
b=P('corpo'); b.box((0,0,.82),(1.35,4.5,.3),'dark',bev=.04); b.box((0,-1.35,1.45),(1.85,1.35,1.0),'olive',bev=.1,t=.84,ty=.82,sh=.12); b.box((0,-2.15,1.12),(1.6,.8,.55),'olive',bev=.08,t=.92,ty=.85)
b.box((0,-1.95,1.68),(1.4,.05,.34),'glass',(-.32,0,0),.01); 
for i in range(6): b.box((0,-1.99-.012*i,1.52+i*.055),(1.44,.05,.02),'plate',(-.3,0,0),0)
b.box((0,-2.68,.8),(2.0,.16,.36),'rust',(.1,0,0),.03); b.box((0,-2.58,1.15),(1.2,.06,.38),'dark',bev=.02)
for i in range(7): b.box((-.5+i*.167,-2.62,1.15),(.05,.05,.36),'plate',bev=.01)
b.box((0,1.0,1.02),(2.0,2.75,.12),'plate',bev=.02); b.box((0,-1.3,2.02),(1.1,.8,.08),'time',bev=.02); b.box((.45,-1.35,2.1),(.4,.3,.12),'tan',bev=.03)
for s in(-1,1):
    b.box((.62*s,-2.62,1.2),(.24,.06,.16),'warm',bev=0); b.box((1.0*s,-2.0,1.0),(.12,1.1,.12),'olive',bev=.03); b.box((.94*s,-1.32,1.45),(.06,.8,.55),'rust',(0,-.12*s,0),.02); b.box((.955*s,-1.32,1.52),(.05,.4,.14),'dark',(0,-.12*s,0),.01)
    for i in range(4): b.box((1.02*s,-.15+i*.7,1.32),(.06,.64,.52+rnd(.06)),random.choice(['rust','plate','olive','rust']),(0,.05*s,rnd(.03)),.015)
    for y in(-1.9,.55,1.75): b.box((.98*s,y,1.02),(.36,1.15,.06),'olive',bev=.02)
    b.cyl((.78*s,-.55,.72),.2,.8,'plate',(H,0,0)); b.rod((.85*s,-.7,1.1),(.85*s,-.7,2.5),.05,'dark'); b.box((.62*s,2.3,1.15),(.2,.05,.1),'luz',bev=0); b.cyl((0,-1.9+1.225*(s+1),.55),.09,1.7,'dark',(0,H,0))
b.cyl((-.7,2.05,1.38),.24,.6,'rust'); b.cyl((-.2,2.1,1.38),.24,.6,'olive'); b.box((.5,2.05,1.3),(.7,.45,.45),'tan',(0,0,.06),.03); b.cyl((0,2.42,1.3),.4,.2,'dark',(H,0,0),20,None,.05); b.cyl((.6,-.6,2.6),.06,.12,'dark'); b.cyl((0,.8,1.12),.78,.12,'dark',n=24)
w=P('roda'); w.cyl((0,0,0),.55,.38,'dark',(0,H,0),24,None,.07); w.cyl((0,0,0),.3,.4,'olive',(0,H,0),16); w.cyl((0,0,0),.12,.46,'plate',(0,H,0),10)
for i in range(20): t=i*2*pi/20; w.box((0,.545*math.cos(t),.545*math.sin(t)),(.36,.07,.06),'dark',(t,0,0),.01)
for i in range(6): t=i*pi/3; w.cyl((0,.21*math.cos(t),.21*math.sin(t)),.03,.43,'plate',(0,H,0),6)
g=P('arma'); g.cyl((0,0,.12),.7,.24,'olive',n=24); g.box((0,.1,.5),(1.05,1.3,.6),'olive',bev=.09,t=.78,ty=.85); 
for s in(-1,1): g.box((.62*s,-.1,.45),(.07,1.3,.62),'rust',(0,.12*s,rnd(.05)),.02); g.box((.42*s,-.62,.5),(.4,.08,.6),'plate',(.15,0,-.35*s),.02)
g.rod((0,-.4,.55),(0,-1.4,.72),.15,'dark',.12,16); g.rod((0,-1.4,.72),(0,-3.1,1.0),.095,'dark',.085,16); g.rod((0,-3.0,.985),(0,-3.4,1.05),.14,'plate',.14,12); g.rod((0,-.5,.75),(0,-1.5,.9),.05,'plate'); g.cyl((.25,.35,.84),.2,.1,'plate'); g.box((-.25,.4,.86),(.3,.4,.16),'tan',bev=.03); g.rod((-.4,.6,.8),(-.45,.75,2.2),.012,'dark',n=5); g.box((0,.85,.45),(.8,.3,.35),'tan',bev=.05)
save('caminhao',b,w,g)
# ---------- construções ----------
def sandbags(p,cx,cy,R,a0,a1,rows=3):
    for j in range(rows):
        n=int((a1-a0)*R/.62)
        for i in range(n): t=a0+(i+.5*(j%2))*(a1-a0)/n; p.box((cx+R*math.cos(t),cy+R*math.sin(t),.13+j*.2),(.62,.34,.22),'tan',(rnd(.06),rnd(.06),t+H),.08)
b=P('base'); b.box((0,0,.1),(8.9,8.9,.24),'sov',bev=.06); b.box((0,0,.225),(8.1,8.1,.03),'wall',bev=0)
for q in(-1,1):
    b.box((0,q*4.25,.24),(6.8,.08,.03),'luz',bev=0); b.box((q*4.25,0,.24),(.08,6.8,.03),'luz',bev=0)
    for r in(-1,1): b.box((q*3.85,r*3.85,.95),(.8,.8,1.6),'plate',bev=.1,t=.7); b.box((q*3.85,r*3.85,1.8),(.62,.62,.16),'time',bev=.03); b.ball((q*3.85,r*3.85,1.98),.16,'luz')
b.box((0,.9,1.5),(7.0,5.4,2.6),'white',bev=.32,t=.9,ty=.88); b.box((0,.9,2.92),(6.1,4.6,.34),'time',bev=.1); b.box((0,.9,3.1),(5.4,4.0,.12),'dark',bev=.02); b.box((-.6,1.1,3.7),(3.8,3.0,1.2),'sov',bev=.16,t=.86); b.box((-.6,-.32,3.72),(3.1,.1,.5),'glass',(.1,0,0),.02); b.box((-.6,1.1,4.36),(3.4,2.6,.16),'time',bev=.04); b.box((-2.3,-.6,3.42),(1.3,1.3,.6),'plate',bev=.08)
b.box((0,-1.78,1.55),(3.0,.3,2.3),'plate',bev=.08); b.box((0,-1.95,1.3),(1.9,.08,1.8),'glass',bev=.02); [b.box((1.12*s,-1.97,1.35),(.13,.08,2.0),'luz',bev=0) for s in(-1,1)]; b.box((0,-1.97,2.42),(2.4,.08,.13),'luz',bev=0); b.box((0,-2.3,2.72),(3.3,1.1,.14),'time',(.1,0,0),.04); b.box((0,-3.0,.24),(1.9,1.9,.06),'dark',bev=.01); [b.box((.85*s,-3.0,.28),(.07,1.8,.04),'luz',bev=0) for s in(-1,1)]
for s in(-1,1):
    b.box((2.35*s,-1.72,1.7),(1.1,.1,.55),'glass',(-.12,0,0),.02); b.box((2.35*s,-1.78,1.25),(1.1,.08,.08),'luz',(-.12,0,0),0)
    for i in range(4): b.box((3.36*s,-.7+i*1.05,1.55),(.16,.55,2.0),'sov',(0,-.13*s,0),.04); b.box((3.46*s,-.7+i*1.05,1.75),(.05,.12,1.3),'luz',(0,-.13*s,0),0)
b.cyl((2.2,1.7,4.7),.95,4.2,'white',n=8,r2=.72,bev=.07); [b.box((2.2+.86*math.cos(t),1.7+.86*math.sin(t),4.6),(.05,.16,2.9),'luz',(0,-.055,t),0) for t in(pi/8,pi/8+H,pi/8+pi,pi/8+3*H)]; b.cyl((2.2,1.7,6.95),1.35,.3,'time',n=8,r2=1.5,bev=.05); b.cyl((2.2,1.7,7.45),1.38,.75,'glass',n=8,r2=1.2,bev=.03); b.cyl((2.2,1.7,7.95),1.42,.26,'white',n=8,r2=1.0,bev=.05); b.ring((2.2,1.7,7.12),1.5,.05,'luz',8,4); b.rod((2.2,1.7,8),(2.2,1.7,10.2),.08,'plate',.03); [b.ring((2.2,1.7,8.6+i*.5),.5-.12*i,.035,'luz',24,4) for i in range(3)]; b.ball((2.2,1.7,10.3),.12,'luz')
b.greeb((-.6,1.1,4.45),2.8,2.0,12,h=.35); b.greeb((0,2.7,3.18),5,.7,12,h=.4); b.rod((-3.0,3.2,3.0),(-3.0,3.2,5.6),.05,'plate'); b.box((-2.45,3.2,5.15),(1.1,.04,.75),'time',(0,0,.06),0); b.box((3.3,-3.0,.62),(1.0,.8,.75),'olive',(0,0,.2),.05); b.box((-3.2,-3.0,.62),(.9,.9,.75),'plate',(0,0,-.1),.06)
d=P('radar'); d.cyl((0,0,.2),.16,.5,'dark'); d.rod((0,0,.4),(0,-.15,.8),.09,'plate'); 
for i in range(10): t=(i-4.5)*.16; d.box((1.5*math.sin(t),-.2-1.5*(1-math.cos(t))*-.6-.0,1.0),(.25,.05,.95),'plate',(.1,0,t*.8),.01)
d.rod((0,-.2,.85),(0,-.95,1.0),.025,'dark'); d.box((0,-1.0,1.0),(.16,.12,.12),'luz',bev=0); save('base_resistencia',b,d)
b=P('base'); b.cyl((0,0,.25),5.0,.5,'conc',n=8,r2=4.7,bev=.08); b.cyl((0,0,.6),3.6,.4,'sov',n=8,r2=3.2,bev=.08); b.ring((0,0,.62),3.75,.05,'luz',8,4); b.cyl((0,0,4.2),2.0,7.2,'sov',n=8,r2=1.15,bev=.1); b.cyl((0,0,9.2),.95,3.2,'plate',n=8,r2=.5,bev=.06); b.cyl((0,0,7.9),1.75,.35,'dark',n=8,bev=.05); b.cyl((0,0,11.2),.2,1.4,'dark',r2=.05); b.ball((0,0,11.95),.16,'luz')
for i in range(8):
    t=(i+.5)*pi/4; c,s=math.cos(t),math.sin(t)
    if i%2: b.box((1.62*c,1.62*s,3.9),(.08,.22,4.6),'luz',(0,-.115,t),0)
    else:
        for z in(1.6,2.7,3.8,4.9,6.0): b.box(((1.93-.115*(z-.6))*c,(1.93-.115*(z-.6))*s,z),(.22,1.05-.07*z,.8),'plate',(0,-.115,t),.04)
for i in range(4):
    t=i*pi/2+pi/4; c,s=math.cos(t),math.sin(t); b.rod((4.1*c,4.1*s,.4),(1.35*c,1.35*s,6.6),.28,'sov',.2,8); b.box((3.3*c,3.3*s,2.4),(.9,.22,2.6),'plate',(0,-.42,t),.06,.5); b.box((4.15*c,4.15*s,.75),(1.1,1.1,.7),'sov',(0,0,t),.1,.75); b.box((4.6*c,4.6*s,.8),(.08,.7,.08),'luz',(0,0,t),0)
    b.at((4.0*math.cos(i*pi/2),4.0*math.sin(i*pi/2),.5),(0,0,i*pi/2)); b.greeb((0,0,0),1.0,1.6,9,h=.5); b.at()
d=P('anel'); d.ring((0,0,0),2.5,.13,'sov',48,6); d.ring((0,0,0),2.36,.04,'luz',48,4)
for i in range(6): t=i*pi/3; d.box((2.5*math.cos(t),2.5*math.sin(t),0),(.5,.7,.4),'plate',(0,0,t),.06)
save('base_soberana',b,d)
b=P('base'); b.box((0,0,.08),(10,10,.2),'conc',bev=.05)
for i in range(4):
    b.at(r=(0,0,i*H)); b.box((4.7,4.7,1.9),(.75,.75,3.6),'sov',bev=.1,t=.7); b.box((4.7,4.7,3.8),(.9,.9,.25),'plate',bev=.05); b.box((4.7,4.7,4.0),(.3,.3,.2),'red',bev=0)
    for z in(.5,1.0,1.5,2.0,2.5): b.rod((4.62,-4.35,z),(4.62,4.35,z),.022,'red',n=5) if i!=3 else None
    b.box((4.62,0,.32),(.35,8.6,.3),'conc',bev=.05); b.box((4.62,0,1.4),(.22,.25,2.6),'dark',bev=.04)
b.at()
for x,y,f in((-2.6,2.6,3),(1.4,3.1,2)):
    for z in range(f):
        b.box((x+rnd(.08),y,1.0+z*1.65),(3.6,2.3,1.55),'plate' if z%2 else 'sov',bev=.06)
        for i in range(4): b.box((x-1.3+i*.87,y-1.17,1.0+z*1.65),(.6,.06,.9),'dark',bev=.01); [b.rod((x-1.5+i*.87+k*.13,y-1.22,.6+z*1.65),(x-1.5+i*.87+k*.13,y-1.22,1.4+z*1.65),.014,'plate',n=4) for k in range(4)]
        b.box((x,y-1.2,1.68+z*1.65),(3.3,.05,.05),'red',bev=0)
    b.greeb((x,y,.2+f*1.65),3,1.8,12,h=.4)
b.cyl((3.4,-3.2,2.6),.4,5,'sov',n=8,r2=.28,bev=.04); b.cyl((3.4,-3.2,5.3),.9,.7,'sov',n=8,r2=.7,bev=.06); b.ring((3.4,-3.2,5.3),.86,.05,'red',8,4); b.box((-3.2,-1.2,.55),(1.4,.8,.7),'rust',bev=.04); b.box((-3.3,-.2,.5),(1.0,.7,.6),'tan',(0,0,.3),.04)
save('cidade',b)
def person():
    p=P('refem'); p.cyl((-.08,0,.4),.07,.8,'cloth',n=8,r2=.09); p.cyl((.08,.05,.4),.07,.8,'cloth',n=8,r2=.09); p.box((0,0,1.08),(.4,.24,.58),'orange',bev=.08,t=1.1); p.ball((0,-.02,1.52),.12,'skin',(1,1,1.2),10); p.ball((0,.02,1.57),.12,'dark',(1,1,.9),8)
    for s in(-1,1): p.rod((.24*s,0,1.3),(.27*s,-.06,.85),.055,'orange',n=7)
    return p
save('refem',person())
b=P('monte'); random.seed(4)
def car(p,x,y,z,r,m,sq=1):
    p.at((x,y,z),r); p.box((0,0,.45),(1.6,3.7,.55),m,bev=.12); p.box((0,.2,.9*sq+.1),(1.4,1.9,.5*sq),m,bev=.1,t=.8); p.box((0,.2,.92*sq+.1),(1.43,1.6,.3*sq),'dark',bev=.02,t=.85)
    for s in(-1,1):
        for q in(-1.15,1.2): p.cyl((.72*s,q,.3),.3,.2,'dark',(0,H,0),14); 
        p.box((.5*s,-1.86,.5),(.3,.05,.14),'plate',bev=.01)
    p.at()
car(b,-1.1,.2,.05,(0,0,.4),'rust'); car(b,1.2,.7,.1,(.05,.12,-.7),'plate',.7); car(b,.1,.3,.95,(.12,-.18,1.3),'rust',.6)
for _ in range(70): s=random.uniform(.2,.9); t=random.uniform(0,6.28); k=random.random()**.6*2.7; b.box((k*math.cos(t),k*math.sin(t),max(.1,(2.7-k)*.42)),(s,s*random.uniform(.4,1.4),s*random.uniform(.08,.5)),random.choice(['rust','rust','plate','dark','olive','conc']),(rnd(.7),rnd(.7),rnd(3)),.02)
for _ in range(16): t=random.uniform(0,6.28); b.rod((1.6*math.cos(t),1.6*math.sin(t),.4),(rnd(1.5),rnd(1.5),random.uniform(1.4,2.8)),.05,random.choice(['rust','plate']),n=6)
save('sucata',b)
# ruínas: módulos de 3x3 m para os ladrilhos bloqueados e prédios altos para fora do mapa
def rubble(p,R,n,s0=.7):
    for _ in range(n): s=random.uniform(.12,s0)**1.2; t=random.uniform(0,6.28); k=R*random.uniform(.45,1.1); p.box((k*math.cos(t),k*math.sin(t),s*.2),(s,s*random.uniform(.5,1.5),s*random.uniform(.3,.8)),random.choice(['conc']*6+['rust','plate']),(rnd(.6),rnd(.6),rnd(3)),.02)
def ruin(p,w,d,fl,fh=2.3,brk=.5):
    nx,ny=max(1,round(w/2)),max(1,round(d/2)); hx,hy=w/2,d/2
    for f in range(fl):
        z=f*fh; top=f==fl-1; cut=random.uniform(.35,.8) if top else (1-brk*.35*f/fl); W=w*cut; ox=-(w-W)/2
        p.box((ox,0,z+fh-.1),(W,d,.2),'conc',(rnd(.02),rnd(.04 if top else .01),0),.03)
        for i in range(nx+1):
            for j in range(ny+1):
                x=-hx+i*w/nx; y=-hy+j*d/ny
                if (0<i<nx and 0<j<ny) or x>ox+W/2+.3 and random.random()<.7: continue
                h=fh if x<ox+W/2+.1 else random.uniform(.5,fh*.8); p.box((x*.96,y*.96,z+h/2),(.3,.3,h),'conc',(rnd(.01),rnd(.01),0),.03)
                for ax in(0,1):
                    if (ax==0 and (i==nx or j not in(0,ny))) or (ax==1 and (j==ny or i not in(0,nx))) or x>ox+W/2-.2 or random.random()<.22: continue
                    L=(w/nx if ax==0 else d/ny)-.3; cx,cy=(x+w/nx/2,y*.96) if ax==0 else (x*.96,y+d/ny/2); r=(0,0,0) if ax==0 else (0,0,H)
                    if random.random()<.45: p.box((cx,cy,z+.42),(L,.16,.84),'conc',r,.02); p.box((cx,cy,z+fh-.35),(L,.16,.3),'conc',r,.02); [p.rod((cx+(q*L/3 if ax==0 else 0),cy+(q*L/3 if ax else 0),z+.8),(cx+(q*L/3 if ax==0 else 0),cy+(q*L/3 if ax else 0),z+fh-.4),.025,'rust',n=4) for q in(-1,0,1) if random.random()<.7]
                    else: h=random.choice([.7,1.1,1.6,fh]); p.box((cx,cy,z+h/2),(L,.18,h),'conc',(r[0]+rnd(.03),r[1],r[2]),.03,random.uniform(.7,1))
        for _ in range(int(3+w)): y=rnd(hy); q=(ox+W/2-.1,y,z+fh-.1); m=(q[0]+random.uniform(.2,.7),y+rnd(.15),q[2]+rnd(.12)); p.rod(q,m,.018,'rust',n=4); p.rod(m,(m[0]+random.uniform(.05,.4),m[1]+rnd(.2),m[2]-random.uniform(.1,.6)),.018,'rust',n=4)
        if random.random()<.6: p.box((ox+rnd(W*.3),rnd(hy*.5),z+fh+.25),(random.uniform(.5,1.2),.6,.5),random.choice(['rust','plate','tan']),(rnd(.1),rnd(.1),rnd(3)),.03)

# ---------- veículos ----------
def trac(b,x,L,h=.95,w=.62):    # esteira
    for s in(-1,1):
        b.box((x*s,0,h*.5),(w,L,h*.72),'dark',bev=.16); b.box((x*s,0,h*.98),(w*1.12,L*1.02,.09),'olive',bev=.03); b.box((x*s*1.16,0,h*.8),(.06,L*.9,.34),'time',(0,.1*s,0),.02)
        for i in range(6): b.cyl((x*s,-L*.38+i*L*.152,h*.36),h*.3,w*1.08,'plate',(0,H,0),16)
        for i in range(22): t=i/22*L*.94-L*.47; b.box((x*s,t,.07),(w*1.04,.1,.07),'dark',bev=0)
b=P('corpo'); trac(b,1.25,5.2); b.box((0,.1,.95),(2.1,4.7,.6),'olive',bev=.1,t=.92,ty=.9); b.box((0,-2.1,.95),(2.0,.9,.5),'olive',(.5,0,0),.08,.95); b.greeb((0,1.7,1.28),1.6,1.0,12); b.box((0,1.9,1.3),(1.5,.8,.16),'dark',bev=.03)
for s in(-1,1): b.box((.75*s,-2.45,1.0),(.24,.08,.12),'warm',bev=0); b.cyl((.7*s,2.5,1.0),.12,.3,'dark',(H,0,0)); b.box((.8*s,2.45,.85),(.24,.05,.08),'luz',bev=0)
g=P('arma'); g.cyl((0,0,.08),1.0,.2,'dark',n=28); g.box((0,.1,.45),(1.9,2.3,.62),'olive',bev=.12,t=.78,ty=.82); g.box((0,-1.0,.42),(1.3,.6,.5),'plate',(.25,0,0),.08,.85); g.box((0,.25,.8),(1.0,1.0,.1),'time',bev=.03); g.cyl((.42,.2,.88),.3,.14,'dark',n=20); g.rod((0,-1.2,.45),(0,-1.9,.46),.17,'dark',.15,16); g.rod((0,-1.9,.46),(0,-3.9,.48),.1,'dark',.095,16); g.cyl((0,-3.8,.48),.16,.4,'plate',(H,0,0),14); g.box((0,1.35,.45),(1.5,.4,.4),'tan',bev=.06); g.box((-.5,.1,1.0),(.16,.5,.16),'dark',bev=.02); g.rod((-.5,-.1,1.02),(-.5,-.9,1.04),.03,'dark'); g.rod((-.8,.9,.7),(-.85,1.0,2.2),.012,'dark',n=5); g.box((0,-1.35,.62),(.3,.06,.08),'luz',bev=0)
save('tanque',b,g)
b=P('corpo'); b.box((0,0,1.15),(2.2,5.6,1.0),'olive',bev=.16,t=.8,ty=.94); b.box((0,-2.6,1.05),(1.9,1.0,.75),'olive',(.35,0,0),.1,.85); b.box((0,.6,1.7),(1.5,3.2,.12),'time',bev=.04); b.greeb((0,1.2,1.75),1.2,1.6,10); b.box((0,2.82,1.1),(1.5,.08,.85),'dark',bev=.02); b.box((0,-2.62,1.45),(1.3,.05,.2),'glass',(-.5,0,0),.01)
for s in(-1,1):
    b.box((1.05*s,.1,1.2),(.08,4.2,.42),'time',(0,.2*s,0),.03); b.box((.7*s,-3.0,1.05),(.24,.06,.13),'warm',bev=0); b.box((.75*s,2.86,1.35),(.2,.04,.1),'luz',bev=0)
    for i in range(3): b.box((1.08*s,-.8+i*1.0,1.42),(.05,.4,.1),'dark',(0,.2*s,0),0)
g=P('arma'); g.cyl((0,0,.1),.5,.2,'dark',n=20); g.box((0,.05,.35),(.8,.9,.35),'olive',bev=.07,t=.8); g.rod((0,-.4,.36),(0,-1.5,.38),.045,'dark'); g.box((.25,-.4,.42),(.16,.1,.12),'luz',bev=0)
w=P('roda'); w.cyl((0,0,0),.52,.42,'dark',(0,H,0),22,None,.07); w.cyl((0,0,0),.27,.46,'olive',(0,H,0),12)
for i in range(18): t=i*2*pi/18; w.box((0,.515*math.cos(t),.515*math.sin(t)),(.4,.08,.05),'dark',(t,0,0),0)
save('transporte',b,w,g)
b=P('corpo'); b.box((0,.1,.72),(.34,1.3,.34),'time',bev=.08,t=.7); b.box((0,-.35,.95),(.3,.5,.22),'time',(.3,0,0),.06,.8); b.box((0,.45,.98),(.28,.7,.1),'dark',bev=.04); b.box((0,.1,.5),(.4,.6,.3),'dark',bev=.05); b.greeb((0,.1,.5),.4,.5,5); b.rod((0,-.55,.95),(0,-.92,.42),.05,'plate'); b.rod((-.38,-.45,1.15),(.38,-.45,1.15),.025,'dark'); b.box((0,-.72,.95),(.2,.08,.12),'warm',bev=0); b.box((0,.86,.92),(.2,.05,.06),'luz',bev=0); b.rod((0,.5,.5),(0,.85,.42),.06,'plate')
b.at((0,.25,.95),(.25,0,0)); b.box((0,0,.3),(.4,.26,.5),'olive',bev=.08); b.ball((0,-.02,.72),.16,'dark',(1,1.12,1)); b.box((0,-.17,.72),(.2,.05,.09),'luz',bev=0); b.box((0,.2,.32),(.32,.18,.36),'tan',bev=.04)
for s in(-1,1): b.rod((.24*s,0,.48),(.36*s,-.62,.32),.055,'olive'); b.rod((.14*s,.05,.05),(.24*s,-.42,-.12),.08,'cloth'); b.rod((.24*s,-.42,-.12),(.22*s,-.2,-.55),.065,'cloth')
w=P('roda'); w.cyl((0,0,0),.42,.2,'dark',(0,H,0),24,None,.06); w.cyl((0,0,0),.26,.22,'plate',(0,H,0),14); w.ring((0,0,0),.01,.01,'dark',4,3); save('moto',b,w)
# ---------- robôs ----------
def bot(k,big):
    t=P('tronco'); c='plate' if not big else 'sov'
    t.box((0,0,.05),(.3,.2,.16),'dark',bev=.04); t.cyl((0,0,.16),.09,.16,'dark',n=12); t.box((0,-.01,.4),(.46,.28,.4),c,(.04,0,0),.09,1.16); t.box((0,-.16,.42),(.3,.05,.26),'time',(.06,0,0),.03,1.1); t.cyl((0,-.19,.42),.05,.03,'luz',(H,0,0),14); t.box((0,.18,.42),(.3,.14,.36),'dark',bev=.04); [t.box((x,.26,.42),(.05,.03,.26),'luz',bev=0) for x in(-.08,.08)]
    t.cyl((0,0,.64),.06,.08,'dark'); t.box((0,-.01,.76),(.2,.24,.2),c,bev=.07,t=.85); t.box((0,-.13,.77),(.17,.03,.05),'luz',bev=0); t.rod((.09,.05,.82),(.11,.08,1.02),.008,'dark',n=5)
    for s in(-1,1):
        t.ball((.31*s,0,.52),.1,'dark'); t.box((.34*s,0,.56),(.17,.22,.14),'time',(0,.3*s,0),.04); e=(.37*s,-.03,.24); h=(.12*s,-.38,.28); t.rod((.31*s,0,.5),e,.05,'dark'); t.box((.35*s,-.02,.37),(.12,.13,.18),c,bev=.03); t.rod(e,h,.05,c,.04); t.box(h,(.09,.1,.09),'dark',bev=.02)
    if big:
        for s in(-1,1): t.box((.42*s,-.32,.3),(.2,.62,.2),'dark',bev=.04); [t.cyl((.42*s+.05*math.cos(q*H),-.78,.3+.05*math.sin(q*H)),.022,.5,'plate',(H,0,0),6) for q in range(4)]; t.box((.3*s,.12,.78),(.2,.36,.2),'sov',bev=.04); [t.cyl((.3*s+x,-.07,.78),.035,.05,'luz',(H,0,0),8) for x in(-.05,.05)]
    else: t.box((-.02,-.42,.3),(.07,.56,.11),'dark',bev=.02); t.cyl((-.02,-.82,.32),.022,.34,'plate',(H,0,0),8); t.box((-.02,-.45,.37),(.03,.3,.02),'luz',bev=0)
    u=P('coxa'); u.ball((0,0,0),.09,'dark'); u.box((0,0,.22),(.14,.15,.34),c,bev=.04,t=.8); u.box((0,-.08,.2),(.1,.03,.22),'time',bev=.01); l=P('canela'); l.cyl((0,0,0),.075,.16,'dark',(0,H,0)); l.box((0,.01,.2),(.12,.13,.32),c,bev=.04,t=.75); l.box((0,-.05,.41),(.14,.3,.09),'dark',bev=.03); save(k,t,u,l)
bot('humanoide',False); bot('tita',True)
b=P('corpo'); b.box((0,0,0),(.42,1.05,.3),'plate',bev=.09,t=.85); b.box((0,.05,.15),(.3,.7,.08),'time',bev=.03); b.box((0,-.72,.18),(.24,.38,.2),'plate',(.1,0,0),.06,.8); b.box((0,-.92,.2),(.16,.03,.05),'luz',bev=0); b.rod((0,-.5,.02),(0,-.62,.14),.07,'dark'); b.box((0,-.8,.05),(.18,.26,.05),'dark',(-.2,0,0),.01); b.rod((0,.5,.08),(0,.85,.3),.025,'dark'); b.greeb((0,.1,.2),.2,.4,4,h=.06); [b.box((.215*s,.1,.02),(.02,.5,.04),'luz',bev=0) for s in(-1,1)]
u=P('coxa'); u.cyl((0,0,0),.1,.12,'dark',(0,H,0)); u.box((0,0,.2),(.1,.15,.36),'plate',bev=.03,t=.7); l=P('canela'); l.cyl((0,0,0),.06,.12,'dark',(0,H,0),10); l.rod((0,0,0),(0,0,.42),.045,'dark',.03); l.ball((0,0,.43),.055,'dark'); save('cao',b,u,l)
# ---------- aeronaves ----------
b=P('corpo'); b.box((0,-.3,0),(1.0,3.0,1.0),'olive',bev=.25,t=.75,ty=.8); b.box((0,-1.7,.12),(.75,1.2,.62),'glass',(.25,0,0),.14,.7,.7); b.box((0,-1.95,-.25),(.7,.9,.4),'olive',(.1,0,0),.12); b.rod((0,1.0,.15),(0,4.2,.45),.3,'olive',.12,14); b.box((0,4.2,.85),(.08,.7,1.1),'time',(-.35,0,0),.03,.7); b.box((0,3.8,.45),(1.5,.4,.06),'olive',bev=.02); b.box((0,-.1,.62),(.7,1.5,.36),'dark',bev=.1,t=.8); b.cyl((0,-.1,.92),.09,.4,'dark'); b.box((0,-2.3,-.42),(.2,.3,.18),'dark',bev=.04); b.rod((0,-2.4,-.45),(0,-3.0,-.5),.035,'dark'); b.box((0,.3,.05),(1.03,.5,.4),'time',bev=.03)
for s in(-1,1): b.box((.95*s,-.1,-.12),(1.1,.55,.08),'olive',(0,.12*s,0),.03); b.cyl((1.2*s,-.25,-.3),.16,.9,'dark',(H,0,0),14); b.cyl((1.2*s,-.71,-.3),.12,.02,'rust',(H,0,0),12); b.rod((.75*s,-.5,-.25),(.75*s,-1.0,-.25),.06,'plate'); b.rod((.5*s,-.9,-.5),(.62*s,-.95,-.95),.03,'dark'); b.cyl((.62*s,-.95,-.98),.14,.09,'dark',(0,H,0)); b.box((1.5*s,-.1,-.08),(.05,.3,.08),'luz',bev=0)
r=P('rotor'); r.cyl((0,0,0),.16,.12,'dark'); [r.box((1.55*math.cos(i*H),1.55*math.sin(i*H),.02),(2.9,.2,.025),'dark',(.05,0,i*H),0) for i in range(4)]; q=P('cauda'); q.cyl((0,0,0),.06,.1,'dark',(0,H,0)); [q.box((0,.33*math.cos(i*pi/2),.33*math.sin(i*pi/2)),(.02,.62 if i%2==0 else .09,.09 if i%2==0 else .62),'dark',bev=0) for i in range(4)]
save('helicoptero',b,r,q)
b=P('corpo'); b.box((0,0,0),(1.7,5.2,1.6),'olive',bev=.3,t=.85,ty=.92); b.box((0,-2.7,-.05),(1.5,1.1,1.1),'olive',(.2,0,0),.25,.8); b.box((0,-2.95,.3),(1.25,.6,.5),'glass',(.4,0,0),.1,.85); b.box((0,2.9,.3),(1.4,1.2,.8),'olive',(-.3,0,0),.2,.8); b.box((0,2.3,1.0),(.2,1.6,1.1),'time',bev=.05,t=.6); b.box((0,0,-.45),(1.75,4.2,.16),'time',bev=.03); b.box((0,2.75,-.35),(1.2,.1,.8),'dark',bev=.02); b.greeb((0,-.4,.85),1.2,2.6,14)
for s in(-1,1):
    b.box((1.7*s,-.6,.7),(2.0,.5,.12),'olive',bev=.04); b.box((1.7*s,1.9,.8),(2.0,.4,.1),'olive',bev=.03)
    for y in(-.6,1.9): b.ring((2.9*s,y,.72),1.0,.09,'dark',30); b.cyl((2.9*s,y,.72),.2,.5,'dark'); b.box((2.9*s,y+.98,.72),(.3,.06,.08),'luz',bev=0)
    for y in(-1.6,1.4): b.rod((.75*s,y,-.7),(.85*s,y,-1.15),.05,'dark'); b.cyl((.85*s,y,-1.2),.2,.14,'dark',(0,H,0))
r=P('rotor'); r.cyl((0,0,0),.1,.1,'plate'); [r.box((.46*math.cos(i*2.094),.46*math.sin(i*2.094),0),(.86,.14,.02),'dark',(.25,0,i*2.094),0) for i in range(3)]; save('cargueiro',b,r)
b=P('corpo'); b.box((0,-.3,0),(.8,4.6,.6),'plate',bev=.2,t=.7,ty=.9); b.rod((0,-2.4,0),(0,-4.0,-.08),.3,'plate',.04,14); b.ball((0,-1.4,.32),.3,'glass',(1,2.2,.9)); b.box((0,1.3,.1),(1.5,1.9,.5),'plate',bev=.15,t=.8); b.box((0,.2,.3),(.4,2.2,.2),'time',bev=.06)
for s in(-1,1):
    b.at((1.0*s,.5,0),(0,0,-.5*s)); b.box((.75*s,0,0),(2.4,1.3,.1),'plate',bev=.03,ty=.9); b.box((.95*s,.45,.06),(1.5,.3,.03),'time',bev=0); b.at(); b.box((.55*s,2.2,.7),(.07,.9,1.1),'time',(-.4,.3*s,0),.02,1,.6); b.box((1.0*s,2.3,.05),(1.0,.7,.06),'plate',(0,0,-.4*s),.02); b.cyl((.38*s,2.35,.05),.26,.5,'dark',(H,0,0),16); b.cyl((.38*s,2.6,.05),.2,.03,'warm',(H,0,0),14); b.box((.55*s,-.9,-.05),(.3,1.0,.4),'dark',bev=.06); b.rod((1.4*s,.5,-.15),(1.4*s,-.7,-.15),.06,'white')
save('caca',b)
b=P('corpo'); b.box((0,0,0),(.5,1.2,.24),'sov',bev=.08,t=.7); b.box((0,.05,.13),(.3,.6,.07),'time',bev=.02); b.box((0,-.62,0),(.26,.05,.06),'luz',bev=0); b.rod((0,-.3,-.18),(0,-1.0,-.18),.035,'dark'); b.box((0,-.2,-.18),(.16,.4,.12),'dark',bev=.02)
for s in(-1,1):
    for z in(-1,1): b.rod((.2*s,.3*z,.02),(.8*s,.72*z,.08),.035,'plate'); b.ring((.8*s,.72*z,.1),.36,.03,'sov',20); b.cyl((.8*s,.72*z,.08),.07,.14,'dark')
r=P('rotor'); [r.box((.16*math.cos(i*2.094),.16*math.sin(i*2.094),0),(.3,.06,.012),'plate',(.25,0,i*2.094),0) for i in range(3)]; save('drone',b,r)
# ---------- navios ----------
def hull(b,L,W,Hh,m='plate',fl=.35):
    n=10; pr=[(-.5,.0),(-.42,.45),(-.28,.82),(-.05,1),(.3,1),(.5,.86)]; bm=bmesh.new(); rings=[]
    for y,k in pr: rings.append([bm.verts.new((x*W/2*max(k,.03)*q,y*L,z)) for x,z,q in((-1,Hh,1),(-1,-.35,1-fl),(1,-.35,1-fl),(1,Hh,1))])
    for a,c in zip(rings,rings[1:]):
        for i in range(4): bm.faces.new((a[i],a[(i+1)%4],c[(i+1)%4],c[i]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1][::-1]); b.put(bm,m,(0,0,0),(0,0,0),.05,False)
b=P('corpo'); hull(b,7,2.3,.8); b.box((0,.6,1.15),(1.4,2.2,.8),'plate',bev=.12,t=.8); b.box((0,-.35,1.35),(1.2,.4,.35),'glass',(.35,0,0),.05); b.box((0,.2,.84),(1.9,5,.06),'time',bev=.02,t=.9); b.rod((0,1.2,1.5),(0,1.4,3.0),.05,'dark'); b.box((0,1.35,2.6),(.8,.15,.12),'dark',bev=.02); b.box((0,3.4,.6),(1.4,.08,.12),'luz',bev=0); [b.cyl((.6*s,2.9,.95),.22,.6,'dark',(H,0,0)) for s in(-1,1)]
g=P('arma'); g.cyl((0,0,.1),.42,.25,'dark',n=18); g.box((0,.05,.4),(.7,.7,.4),'plate',bev=.08,t=.75); [g.rod((.14*s,-.3,.42),(.14*s,-1.3,.46),.045,'dark') for s in(-1,1)]; save('lancha',b,g)
b=P('corpo'); hull(b,15,3.6,1.3); b.box((0,.8,1.36),(2.9,11.5,.08),'dark',bev=.02,t=.95); b.box((0,.3,2.2),(2.5,4.2,1.7),'plate',bev=.16,t=.75,ty=.85); b.box((0,-.1,3.6),(1.8,2.2,1.3),'plate',bev=.14,t=.7); b.box((0,-1.2,3.7),(1.5,.1,.3),'glass',(.2,0,0),.02); b.box((0,.3,2.6),(2.4,2.2,.3),'time',bev=.04); b.box((0,-.1,4.6),(.5,.5,1.3),'sov',bev=.06,t=.5); b.rod((0,-.1,5.2),(0,-.1,6.6),.04,'dark'); b.ring((0,-.1,5.3),.5,.04,'luz',20); b.greeb((0,.6,3.1),2,3,14); b.box((0,3.4,1.9),(1.8,1.6,1.0),'plate',bev=.1,t=.8); [b.cyl((x,5.0+y,1.5),.16,.3,'dark',n=8) for x in(-.6,-.2,.2,.6) for y in(0,.4,.8)]; b.cyl((0,6.4,1.42),1.0,.05,'white',n=30); b.box((0,7.35,1.0),(2.4,.08,.14),'luz',bev=0)
g=P('arma'); g.cyl((0,0,.1),.8,.25,'dark',n=22); g.box((0,.1,.55),(1.4,1.6,.75),'plate',bev=.14,t=.7,ty=.75); [g.rod((.25*s,-.6,.6),(.25*s,-2.9,.85),.09,'dark',.075,12) for s in(-1,1)]; save('destroier',b,g)
b=P('corpo'); hull(b,11,4.2,1.0,'olive',.2); b.box((0,-.6,1.02),(3.5,7.4,.06),'dark',bev=.01); [b.box((1.95*s,-.2,1.5),(.18,8.4,.9),'olive',bev=.04) for s in(-1,1)]; [b.box((2.06*s,-.2,1.5),(.05,5,.35),'time',bev=.01) for s in(-1,1)]; b.box((0,-5.0,1.35),(2.4,.2,1.6),'plate',(.5,0,0),.04); b.box((0,4.2,2.0),(3.2,1.8,1.9),'olive',bev=.12,t=.85); b.box((0,3.25,2.5),(2.6,.08,.4),'glass',bev=.02); b.rod((0,4.4,2.9),(0,4.4,4.6),.06,'dark'); b.box((0,5.2,1.6),(2.6,.08,.12),'luz',bev=0); b.cyl((-1,4.8,3.1),.22,.7,'dark'); save('balsa',b)
# ---------- construções novas (3 m por ladrilho) ----------
def slab(b,w,d,m='sov'):       # plataforma com friso de neon e cantos na cor da nação
    b.box((0,0,.06),(w-.15,d-.15,.16),'sov',bev=.04); b.box((0,0,.15),(w-.7,d-.7,.03),'wall' if m=='sov' else m,bev=0)
    for q in(-1,1):
        b.box((0,q*(d/2-.2),.155),(w-1.5,.07,.03),'luz',bev=0); b.box((q*(w/2-.2),0,.155),(.07,d-1.5,.03),'luz',bev=0)
        for r in(-1,1): b.box((q*(w/2-.36),r*(d/2-.36),.2),(.5,.5,.2),'time',bev=.05)
def teto(b,x,y,z,w,d):       # painel recuado, dutos, claraboia e friso
    b.box((x,y,z+.03),(w*.80,d*.80,.10),'dark',bev=.02); b.box((x-w*.18,y,z+.10),(w*.34,d*.66,.10),'plate',bev=.03); [b.box((x-w*.18,y-d*.26+i*d*.13,z+.16),(w*.28,.06,.05),'dark',bev=0) for i in range(5)]
    b.box((x+w*.2,y+d*.16,z+.15),(w*.28,d*.30,.2),'glass',bev=.05); b.box((x+w*.2,y-d*.2,z+.22),(w*.24,d*.24,.36),'white',bev=.05); b.cyl((x+w*.2,y-d*.2,z+.42),min(w,d)*.085,.08,'dark',n=16); b.box((x+w*.38,y,z+.09),(.07,d*.7,.05),'luz',bev=0)
def lampada(b,x,y,h=2.6): b.rod((x,y,.1),(x,y,h),.05,'dark'); b.box((x,y,h),(.3,.3,.12),'warm',bev=0)
b=P('base'); slab(b,6,6)
for x,y,r,h in((-1.25,1.1,1.35,1.5),(1.35,1.3,1.15,1.2),(-1.2,-1.45,1.05,1.1)):
    b.cyl((x,y,.15+h/2),r,h,'white',n=28,bev=.05); b.ball((x,y,.15+h),r*.97,'time',(1,1,.62),24); b.ring((x,y,.2+h),r*1.0,.06,'luz',32,4); b.cyl((x,y,.2+h+r*.6),r*.32,.16,'glass',n=16); b.box((x,y-r*.98,.7),(.62,.14,1.05),'dark',bev=.02)
    for t in(-.55,.55,-2.4,-.9+pi): b.box((x+r*.99*math.sin(t),y-r*.99*math.cos(t),.35+h*.55),(.5,.08,.3),'warm',(0,0,t),0)
b.box((0,1.2,.7),(1.0,.8,1.0),'plate',bev=.08); b.box((-1.2,-.2,.65),(.8,1.0,.9),'plate',bev=.08); b.box((1.5,-1.5,.55),(1.5,1.3,.75),'plate',bev=.08); b.greeb((1.5,-1.5,.95),1.2,1.0,7,h=.35); b.rod((2.4,2.4,.1),(2.4,2.4,4.0),.05,'plate',.025); b.ball((2.4,2.4,4.05),.09,'luz'); save('alojamento',b)
b=P('base'); slab(b,6,6); b.box((-.6,.5,1.5),(4.2,4.4,2.8),'plate',bev=.08); b.box((-.6,.5,3.0),(4.5,4.7,.3),'time',bev=.06,t=.9); teto(b,-.6,.5,3.15,4.0,4.2); b.box((-.6,-1.74,1.2),(2.4,.1,2.1),'dark',bev=.02); [b.box((-.6,-1.8,.35+i*.32),(2.3,.06,.26),'plate' if i%3 else 'plate',bev=.01) for i in range(6)]; [b.box((2.1+rnd(.2),-2+i*1.0,.5),(.9,.8,.8),random.choice(['tan','plate','olive']),(0,0,rnd(.2)),.04) for i in range(4)]; b.box((2.1,-1.6,1.25),(.7,.7,.6),'tan',(0,0,.3),.04); b.cyl((1.9,2.2,1.4),.6,2.6,'wall',n=20); b.box((-.6,-1.95,2.6),(1.2,.08,.25),'luz',bev=0); lampada(b,-2.6,-2.5); save('armazem',b)
b=P('base'); b.box((0,0,.05),(8.7,8.7,.14),'earth',bev=.03)
for i in range(9):
    y=-3.8+i*.95; b.box((-.8,y,.16),(6.6,.42,.18),'earth',bev=.05)
    for j in range(15): b.box((-3.9+j*.44+rnd(.08),y+rnd(.08),.42),(.22,.2,random.uniform(.35,.6)),random.choice(['leaf','leaf','leaf2']),(rnd(.2),rnd(.2),rnd(1)),.02,.4)
b.box((3.4,2.5,1.0),(1.6,2.6,1.8),'white',bev=.06); b.box((3.4,2.5,2.0),(1.8,2.8,.25),'time',bev=.08,t=.6); b.cyl((3.4,-.4,1.3),.7,2.4,'plate',n=18); b.cyl((3.4,-.4,2.7),.75,.5,'plate',n=18,r2=.1); b.rod((3.4,-3.4,.1),(3.4,-3.4,2.4),.05,'plate'); b.rod((3.4,-3.4,2.3),(-3.8,-3.4,2.3),.04,'plate'); [b.rod((-3.6+i*1.4,-3.4,2.3),(-3.6+i*1.4,-3.4,1.7),.015,'dark',n=4) for i in range(5)]; [b.rod((-3.9,y,.1),(-3.9,y,1.5),.05,'plate') or b.rod((2.3,y,.1),(2.3,y,1.5),.05,'plate') or b.box((-.8,y,1.5),(6.3,.12,.09),'plate',bev=.02) or b.box((-.8,y,1.44),(6.1,.07,.05),'luz',bev=0) for y in(-2.4,.45,3.3)]; save('plantacao',b)
b=P('base'); slab(b,9,9); b.box((-1.6,1.2,1.7),(5.2,5.6,3.2),'wall',bev=.12,t=.9); b.box((-1.6,1.2,3.4),(5.0,5.3,.3),'time',bev=.06); teto(b,-1.6,1.2,3.55,5.0,5.3); b.box((-1.6,-1.65,1.1),(1.8,.12,2.0),'dark',bev=.03); b.box((-1.6,-1.85,2.35),(2.6,.5,.12),'plate',bev=.03); [b.box((-1.6+2*s,-1.6,2.4),(.7,.06,.25),'luz',bev=0) for s in(-1,1)]; sandbags(b,2.6,-3.0,1.3,pi*.9,pi*2.1); b.rod((3.6,3.4,.1),(3.6,3.4,6.4),.06,'plate'); b.box((2.9,3.4,5.9),(1.4,.04,.9),'time',(0,0,.06),0)
for i in range(3): b.box((2.8,2.4-i*1.5,.5),(1.4,.9,.8),'olive',(0,0,rnd(.1)),.05); 
for i in range(3): b.rod((-4+i*1.0,-3.6,.1),(-4+i*1.0,-3.6,1.4),.05,'dark'); b.cyl((-4+i*1.0,-3.6,1.5),.3,.08,'white',(H,0,0),18); b.cyl((-4+i*1.0,-3.66,1.5),.12,.05,'red',(H,0,0),12)
save('quartel',b)
b=P('base'); slab(b,9,9); b.box((-.6,.8,2.0),(6.6,6.2,3.8),'white',bev=.35,t=.9); b.box((-.6,.8,4.05),(5.4,5.0,.4),'plate',bev=.12,t=.85); b.box((-.6,-2.35,1.5),(3.2,.12,2.7),'glass',bev=.03); [b.box((-.6+1.75*s,-2.4,1.6),(.14,.1,3.0),'luz',bev=0) for s in(-1,1)]; b.box((-.6,-2.42,3.1),(3.6,.1,.14),'luz',bev=0); [b.box((2.78,-1.4+i*1.2,2.0),(.1,.5,2.6),'time',(0,-.08,0),.03) for i in range(4)]; teto(b,-.6,.8,4.25,4.8,4.4)
b.rod((3.2,-3.2,.1),(3.2,-3.2,1.2),.25,'yellow',.2,14); b.rod((3.2,-3.2,1.2),(2.5,-3.0,2.9),.16,'yellow'); b.ball((2.5,-3.0,2.9),.22,'dark'); b.rod((2.5,-3.0,2.9),(1.2,-3.3,2.2),.12,'yellow'); b.rod((1.2,-3.3,2.2),(1.2,-3.3,1.7),.06,'dark'); b.cyl((1.2,-3.3,.35),.7,.4,'plate',n=24); b.ring((1.2,-3.3,.56),.62,.03,'luz',24); d=P('arma'); save('robotica',b)
b=P('base'); slab(b,12,12); b.box((-1,1.5,2.4),(8.6,7.4,4.6),'plate',bev=.12); 
for i in range(4): b.box((-1,-1.2+i*1.85,5.0),(8.4,.9,1.1),'time' if i%2 else 'plate',(.5,0,0),.05); b.box((-1,-1.65+i*1.85,5.05),(8,.06,.7),'glass',(.3,0,0),0)
b.box((-2.2,-2.28,1.9),(4.4,.14,3.5),'dark',bev=.03); [b.box((-2.2,-2.38,.5+i*.55),(4.2,.08,.44),'plate' if i%2 else 'plate',bev=.02) for i in range(6)]; b.box((-2.2,-2.4,3.9),(4.6,.12,.2),'luz',bev=0)
for x,y in((4.3,3.6),(4.3,1.6)): b.cyl((x,y,3.6),.6,7.0,'wall',n=18,r2=.45); b.ring((x,y,6.6),.5,.06,'red',18)
b.box((4.6,-3.4,.9),(1.8,2.8,1.6),'olive',bev=.08); b.rod((2.2,-4.8,.1),(2.2,-4.8,6),.12,'yellow'); b.rod((2.2,-4.8,5.9),(-2.6,-4.8,5.9),.1,'yellow'); b.rod((-1.8,-4.8,5.8),(-1.8,-4.8,3.4),.02,'dark',n=4); b.box((-1.8,-4.8,3.2),(.9,1.6,.4),'olive',bev=.05); save('fabrica',b)
b=P('base'); b.box((0,0,.06),(11.8,11.8,.16),'dark',bev=.03); b.box((1.5,-3.6,.15),(8.6,2.6,.04),'wall',bev=0); [b.box((-2.4+i*1.6,-3.6,.18),(.8,.14,.02),'white',bev=0) for i in range(6)]; [b.box((1.5,-3.6+1.25*s,.18),(8.4,.07,.02),'white',bev=0) for s in(-1,1)]; [b.box((-2.8+i*2.1,-3.6+1.4*s,.22),(.14,.14,.12),'warm',bev=0) for i in range(5) for s in(-1,1)]
b.cyl((3.4,.9,.16),2.1,.05,'wall',n=36); b.ring((3.4,.9,.2),1.8,.05,'white',36,4); [b.box((3.4+.5*s,.9,.2),(.2,1.5,.02),'white',bev=0) for s in(-1,1)]; b.box((3.4,.9,.2),(1.0,.2,.02),'white',bev=0)
b.box((-3,2.8,1.8),(5.2,5.2,3.4),'plate',bev=.2,t=.9); b.box((-3,2.8,3.8),(4.6,5.0,.8),'time',bev=.3,t=.6); b.box((-3,.15,1.6),(4,.12,2.9),'dark',bev=.03); b.box((-3,.05,3.2),(4,.1,.14),'luz',bev=0); b.box((3.6,4.6,2.4),(1.6,1.6,4.6),'wall',bev=.08,t=.85); b.box((3.6,4.6,5.3),(2.3,2.3,1.2),'glass',bev=.1,t=1.15); b.box((3.6,4.6,6.05),(2.8,2.8,.2),'time',bev=.05); b.rod((3.6,4.6,6.1),(3.6,4.6,8),.04,'dark'); save('aeroporto',b)
b=P('base'); b.box((0,1.2,.25),(8.8,6.2,.5),'wall',bev=.06); [b.box((x,-3,.22),(2.0,3.0,.24),'bark',bev=.03) for x in(-3,3)]; [b.cyl((x+q,-2-i*1.1,-.4),.16,1.6,'bark',n=10) for x in(-3,3) for q in(-.9,.9) for i in range(3)]; b.box((-1.8,2.4,2.0),(4.6,3.4,3.0),'plate',bev=.1); b.box((-1.8,2.4,3.7),(4.9,3.7,.35),'time',bev=.08,t=.9); teto(b,-1.8,2.4,3.87,4.4,3.3); b.box((-1.8,.65,1.6),(3.4,.1,2.2),'dark',bev=.02); b.box((-1.8,.55,3.0),(3.6,.1,.16),'luz',bev=0)
b.box((3.0,1.8,3.4),(.7,.7,6),'yellow',bev=.05); b.box((3.0,-1.2,6.3),(.6,8,.5),'yellow',bev=.05); b.box((3.0,3.0,5.9),(1.2,1.2,.9),'dark',bev=.06); b.rod((3,-4,6.1),(3,-4,3.4),.02,'dark',n=4); b.box((3,-4,3.1),(1.2,.9,.6),'plate',bev=.04); [b.box((1.0+i*.1,3.4-i*1.3,.95),(1.4,1.1,.9),random.choice(['plate','olive','time']),bev=.04) for i in range(2)]; save('porto',b)
b=P('base'); slab(b,9,9); b.cyl((-.8,.8,1.6),3.0,3.0,'white',n=32,bev=.12); b.ball((-.8,.8,3.1),2.7,'glass',(1,1,.62),28); b.ring((-.8,.8,3.1),2.85,.12,'time',40); b.ring((-.8,.8,1.2),3.04,.05,'luz',40,4); [b.rod((-.8,.8,4.75),(-.8+2.65*math.cos(t),.8+2.65*math.sin(t),3.2),.05,'plate') for t in[i*pi/4 for i in range(8)]]; b.box((-.8,-2.4,1.1),(1.8,1.0,2.0),'plate',bev=.08); b.box((-.8,-2.94,1.0),(1.0,.06,1.6),'dark',bev=.02); b.box((3.0,2.6,1.3),(1.8,2.6,2.4),'plate',bev=.08); b.greeb((3,2.6,2.55),1.4,2.0,8,h=.4); [b.cyl((3.0,-.8-i*1.1,1.2),.42,2.2,'white',n=16) for i in range(3)]; b.rod((3,-.8,2.2),(3,-3,2.2),.08,'plate'); save('laboratorio',b)
b=P('base'); slab(b,9,9); b.box((-2,1.6,1.8),(4,4.6,3.4),'plate',bev=.1); b.box((-2,1.6,3.6),(4.1,4.7,.25),'time',bev=.05); teto(b,-2,1.6,3.72,4.1,4.7); b.greeb((-2,1.6,3.75),3,3.6,12,h=.5)
for x,y,h in((1.8,2.6,5.6),(3.4,2.6,4.6),(2.6,.8,6.6)): b.cyl((x,y,h/2),.6,h,'plate',n=18); b.ring((x,y,h*.6),.62,.05,'luz',20); b.cyl((x,y,h+.2),.4,.4,'dark',n=14,r2=.25)
b.rod((1.8,2.6,3.6),(-.4,2.0,3.2),.12,'plate'); b.rod((2.6,.8,4.6),(3.4,2.6,3.6),.1,'plate'); b.rod((2.6,.8,1),(-.2,-.2,1),.14,'plate'); [b.cyl((-3+i*1.9,-2.8,1.0),.8,1.8,'white',n=20) or b.ring((-3+i*1.9,-2.8,1.5),.82,.05,'time',20) for i in range(3)]; b.box((3.2,-2.8,.5),(1.4,1.4,.8),'graph',(0,0,.2),.05); save('refinaria',b)
b=P('base'); slab(b,9,9,'white'); b.box((-.3,.6,1.9),(7.2,6.0,3.4),'white',bev=.2); b.box((-.3,.6,3.75),(6.2,5.0,.4),'dark',bev=.06)
for i in range(4):
    for j in range(3): b.box((-2.5+i*1.45,-.9+j*1.5,4.05),(1.0,1.0,.3),'sov',bev=.04); b.box((-2.5+i*1.45,-.9+j*1.5,4.22),(.6,.6,.04),'luz',bev=0)
b.box((-.3,-2.45,2.2),(6.8,.1,.9),'glass',bev=.02); b.box((-.3,-2.5,1.4),(6.8,.08,.1),'luz',bev=0); b.box((-.3,-2.5,3.1),(6.8,.08,.24),'time',bev=.02); b.box((2.2,-2.5,.75),(1.1,.1,1.4),'dark',bev=.02); [b.rod((3.45,-1.5+i*1.0,3.4),(4.1,-1.5+i*1.0,.4),.1,'gold') for i in range(5)]; [b.cyl((-3.6+i*1.5,-3.7,.7),.45,1.2,'plate',n=16) for i in range(3)]; b.rod((-3.4,3.9,.1),(-3.4,3.9,6.2),.3,'plate',.25,14); b.ring((-3.4,3.9,5.6),.34,.05,'luz',16); save('chips',b)
b=P('base'); slab(b,6,6); [b.rod((1.5*sx,1.5*sy,.1),(.4*sx,.4*sy,5.2),.09,'plate') for sx in(-1,1) for sy in(-1,1)]
for i in range(4): q=1.5-i*.27; z=.6+i*1.2; [b.rod((q*a,q*c,z),(q*d,q*e,z),.045,'plate',n=6) for a,c,d,e in((-1,-1,1,-1),(1,-1,1,1),(1,1,-1,1),(-1,1,-1,-1))]
b.box((0,0,5.3),(1.0,1.0,.3),'time',bev=.05); b.cyl((0,0,1.6),.2,3,'dark'); b.cyl((0,0,.35),.8,.4,'plate',n=16); b.box((2.2,-1.6,.8),(1.2,1.8,1.3),'plate',bev=.06); b.cyl((-2.1,-1.9,.9),.7,1.6,'time',n=18); b.rod((0,-.4,.5),(-1.6,-1.8,.5),.1,'plate'); b.ball((0,0,5.7),.12,'luz'); g=P('gira'); g.box((0,-.6,0),(.24,3.2,.3),'yellow',bev=.04); g.box((0,-2.3,-.1),(.4,.5,.8),'yellow',bev=.06,t=.6); g.box((0,1.0,-.1),(.6,.6,.5),'dark',bev=.06); save('petroleo',b,g)
b=P('base'); b.cyl((0,0,.12),1.1,.24,'wall',n=20); b.rod((0,0,.2),(0,0,9),.26,'white',.14,18); b.box((0,.25,9.1),(.5,1.3,.5),'white',bev=.12); b.box((0,.95,9.1),(.52,.1,.3),'time',bev=.02); b.box((.6,.6,.4),(.6,.5,.6),'plate',bev=.05); b.ball((0,.3,9.42),.07,'red'); g=P('gira'); g.ball((0,-.1,0),.26,'white',(1,1.4,1)); 
for i in range(3): t=i*2*pi/3; g.box((1.95*math.sin(t),-.1,1.95*math.cos(t)),(.34,.07,3.7),'white',(0,t,0),.02,.35)
save('eolica',b,g)
b=P('base'); slab(b,6,6)
for i in range(3):
    for j in range(2): b.at((-1.45+j*2.9,-1.9+i*1.9,1.0),(.5,0,0)); b.box((0,0,0),(2.6,1.6,.08),'plate',bev=.02); b.box((0,0,.05),(2.5,1.5,.03),'solar',bev=0); [b.box((x,0,.07),(.03,1.5,.02),'plate',bev=0) for x in(-.8,0,.8)]; b.box((0,0,.07),(2.5,.03,.02),'plate',bev=0); b.at(); b.rod((-1.45+j*2.9,-1.9+i*1.9,.1),(-1.45+j*2.9,-1.9+i*1.9,1.0),.08,'dark')
b.box((0,2.7,.5),(1.2,.4,.8),'time',bev=.04); b.box((0,2.48,.7),(.5,.05,.1),'luz',bev=0); save('solar',b)
b=P('base'); slab(b,9,9); b.box((-1.5,1.0,2.2),(5,5.4,4.2),'plate',bev=.1); b.box((-1.5,1.0,4.4),(5.1,5.5,.25),'time',bev=.05); teto(b,-1.5,1.0,4.52,5.1,5.5); [b.cyl((3.0,2.8-i*2.4,4.6),.65,9,'wall',n=20,r2=.48) or b.ring((3.0,2.8-i*2.4,8.4),.52,.07,'red',20) or b.cyl((3.0,2.8-i*2.4,7.2),.56,.7,'time',n=20,r2=.55) for i in range(2)]; b.rod((1,2,3),(3,2.8,3),.3,'plate'); b.rod((1,.4,3),(3,.4,3),.3,'plate'); [b.cyl((-3+i*2.3,-3.1,.95),.95,1.7,'plate',n=22) for i in range(3)]; b.box((-1.5,-1.75,1.6),(3.6,.08,.7),'warm',bev=0); b.greeb((-1.5,1,4.55),4,4.4,12,h=.6); save('termica',b)
b=P('base'); slab(b,12,12)
def torre(x,y,R,h):
    bm=bmesh.new(); n=36; V=[]
    for i in range(9): z=i/8; q=R*(.62+.38*((z-.72)/.72)**2); V.append([bm.verts.new((q*math.cos(2*pi*j/n),q*math.sin(2*pi*j/n),z*h)) for j in range(n)])
    for i in range(8): V[i+1]; q=R*.9
    top=[bm.verts.new((v.co.x*.9,v.co.y*.9,h)) for v in V[8]]; ins=[bm.verts.new((v.co.x*.8,v.co.y*.8,h*.6)) for v in V[8]]; V+= [top,ins]
    for a,c in zip(V,V[1:]): [bm.faces.new((a[j],a[(j+1)%n],c[(j+1)%n],c[j])) for j in range(n)]
    bm.faces.new(ins); b.put(bm,'wall',(x,y,.1),(0,0,0),0,True); b.ring((x,y,h*.3),R*.79,.08,'time',40); b.ring((x,y,h+.1),R*.62*1.0+.62,.05,'red',40,4)
torre(-3.1,2.9,2.6,8.5); torre(3.0,2.9,2.6,8.5); b.cyl((-2.4,-3.0,1.8),2.1,3.4,'white',n=36,bev=.1); b.ball((-2.4,-3.0,3.5),2.1,'white',(1,1,.8),28); b.ring((-2.4,-3.0,3.4),2.14,.1,'time',40); b.ring((-2.4,-3.0,2.2),2.12,.05,'uran',40,4); b.box((2.6,-3.2,1.5),(4.4,3.6,2.8),'plate',bev=.1); b.box((2.6,-3.2,3.0),(4.5,3.7,.2),'time',bev=.05); b.greeb((2.6,-3.2,3.1),3.6,2.8,14,h=.5); b.rod((-.4,-3,2),(.8,-3,2),.3,'plate'); b.cyl((2.6,-5.05,1.7),.5,.05,'yellow',(H,0,0),24); save('nuclear',b)
b=P('base'); b.box((0,0,1.25),(3.06,1.0,2.5),'wall',bev=.06,ty=.7); b.box((0,0,2.6),(3.06,.9,.24),'plate',bev=.04); b.box((0,0,.3),(3.06,1.4,.6),'wall',bev=.06,ty=.8); [b.box((0,.42*s,1.9),(2.6,.06,.14),'time',(-.12*s,0,0),0) for s in(-1,1)]; save('muro',b)
b=P('base'); b.box((0,0,1.4),(1.5,1.5,2.8),'wall',bev=.1,t=.85); b.box((0,0,2.9),(1.6,1.6,.26),'plate',bev=.05); b.box((0,0,3.1),(.5,.5,.2),'luz',bev=0); save('pilar',b)
b=P('base'); [b.box((1.25*s,0,1.7),(.55,1.4,3.4),'wall',bev=.07,ty=.8) or b.box((1.25*s,-.6,2.6),(.2,.1,.3),'luz',bev=0) for s in(-1,1)]; b.box((0,0,3.4),(3.06,1.2,.5),'time',bev=.06); g=P('gira'); g.box((0,0,1.5),(1.95,.24,2.9),'plate',bev=.04); [g.box((0,-.15,.5+i*.6),(1.8,.06,.14),'dark',bev=0) for i in range(5)]; save('portao',b,g)
b=P('base'); b.cyl((0,0,.9),1.2,1.7,'wall',n=8,r2=.95,bev=.08); b.cyl((0,0,1.85),1.1,.25,'time',n=8,bev=.04); b.ring((0,0,1.5),1.06,.04,'luz',8,4); g=P('arma'); g.cyl((0,0,.15),.6,.3,'dark',n=20); g.box((0,.1,.6),(1.1,1.3,.65),'plate',bev=.1,t=.8); [g.rod((.22*s,-.5,.62),(.22*s,-1.9,.66),.07,'dark',.06,12) for s in(-1,1)]; g.box((0,-.58,.8),(.5,.05,.08),'luz',bev=0); g.box((0,.85,.55),(.9,.3,.45),'olive',bev=.05); save('torre',b,g)
b=P('base'); slab(b,6,6); b.cyl((0,0,.7),1.6,1.2,'wall',n=8,r2=1.3,bev=.08); b.ring((0,0,1.0),1.5,.05,'luz',8,4); b.box((2.1,1.8,.8),(1.2,1.4,1.3),'olive',bev=.06); g=P('arma'); g.cyl((0,0,.1),.8,.3,'dark',n=20); g.box((0,.2,.7),(.7,1.0,.9),'plate',bev=.08)
for s in(-1,1): g.box((.95*s,-.1,1.0),(.9,2.0,.9),'time',(-.5,0,0),.06); [g.cyl((.95*s+x*.22,-1.02,1.28+z*.2),.13,.3,'dark',(H-.5,0,0),10) or g.cyl((.95*s+x*.22,-1.16,1.37+z*.2),.08,.1,'white',(H-.5,0,0),8) for x in(-1,1) for z in(-1,1)]
save('antiaerea',b,g)
b=P('base'); slab(b,6,6); b.cyl((0,0,1.6),1.5,3.0,'sov',n=8,r2=.9,bev=.08); [b.box((1.6*math.cos(t),1.6*math.sin(t),.9),(.9,.3,1.6),'time',(0,0,t),.06,.5) for t in(0,H,pi,3*H)]; [b.box((1.22*math.cos(t),1.22*math.sin(t),1.7),(.05,.2,2.2),'luz',(0,-.2,t),0) for t in[pi/4+i*H for i in range(4)]]; g=P('arma'); g.cyl((0,0,.1),.8,.3,'dark',n=20); g.box((0,.2,.7),(.8,1.4,.8),'sov',bev=.12,t=.8); g.rod((0,-.4,.75),(0,-2.2,.8),.12,'plate',.08); [g.ring((0,0,0),.01,.01,'dark',4,3)]; [g.cyl((0,-.8-i*.45,.77),.26-.03*i,.1,'luz',(H,0,0),18) for i in range(3)]; g.ball((0,-2.3,.8),.13,'luz'); save('laser',b,g)
b=P('base'); slab(b,6,6); b.cyl((0,0,1.8),1.1,3.4,'white',n=16,r2=.7,bev=.08); b.box((1.9,1.4,.9),(1.6,2.0,1.5),'plate',bev=.06); b.ring((0,0,2.6),.95,.06,'time',24); b.cyl((0,0,3.7),.5,.4,'dark'); g=P('gira'); g.rod((0,0,0),(0,0,.7),.14,'dark'); 
for i in range(11): t=(i-5)*.2; g.box((2.3*math.sin(t),.3-1.6*(1-math.cos(t)),1.5),(.48,.07,1.7-.09*abs(i-5)),'white',(.15,0,t),.02)
g.rod((0,.2,1.0),(0,-1.1,1.5),.035,'dark'); g.box((0,-1.15,1.5),(.2,.16,.16),'luz',bev=0); save('radar',b,g)
b=P('base'); slab(b,6,6,'sov'); [b.box((-1.7+i*1.15,.7,1.5),(.85,2.2,2.7),'dark',bev=.05) or [b.box((-1.7+i*1.15,-.42,.6+k*.32),(.7,.05,.1),'luz' if (i+k)%3 else 'warm',bev=0) for k in range(7)] for i in range(4)]; b.box((0,.7,3.0),(5.0,2.6,.3),'time',bev=.08); b.box((0,-1.9,.7),(3.4,.8,1.1),'plate',bev=.08); b.rod((0,.7,3.1),(0,.7,4.6),.12,'plate'); b.ball((0,.7,4.8),.34,'luz'); g=P('gira'); [g.ring((0,0,.35*k),1.5-.35*abs(k),.045,'luz',36,4) for k in(-1,0,1)]; save('firewall',b,g)
b=P('base'); slab(b,9,9,'sov'); b.box((0,.4,1.2),(7.4,6.8,2.2),'sov',bev=.25,t=.92); b.box((0,.6,3.2),(5.4,5.0,2.0),'dark',bev=.2,t=.9); b.box((0,.8,4.9),(3.4,3.2,1.6),'sov',bev=.18,t=.85); [(b.box((q*(3.42-.93*k),.4+.2*k,2.34+1.9*k),(.09,6.3-1.7*k,.09),'luz',bev=0), b.box((0,.4+.2*k+q*(3.13-.86*k),2.34+1.9*k),(6.84-1.86*k,.09,.09),'luz',bev=0)) for k in range(2) for q in(-1,1)]; b.box((0,-3.02,1.1),(1.8,.14,1.8),'glass',bev=.03); [b.box((1.3*s,-3.06,1.2),(.12,.1,2.0),'luz',bev=0) for s in(-1,1)]; [b.box((3.72*s,.4,1.2),(.1,4.4,1.0),'time',(0,-.08*s,0),.04) for s in(-1,1)]; b.box((0,-2.02,3.3),(3.6,.1,.9),'time',(.1,0,0),.03); b.rod((0,.8,5.6),(0,.8,8.6),.14,'plate',.04); [b.ring((0,.8,6.3+i*.7),.7-.17*i,.05,'luz',26) for i in range(3)]; b.greeb((0,.8,4.2),4.4,4.2,18,h=.4); [b.rod((3.4*s,3.4,.1),(3.4*s,3.4,3.4),.18,'plate') or b.ball((3.4*s,3.4,3.5),.22,'luz') for s in(-1,1)]; save('cyber',b)
b=P('base'); [b.box((q*s,p*s2,.9),(.14,.14,1.8),'yellow',bev=.01) for q,p in((.46,.46),) for s in(-1,1) for s2 in(-1,1)]; [b.box((0,.46*s,z),(1,.08,.05),'bark',bev=0) or b.box((.46*s,0,z),(.08,1,.05),'bark',bev=0) for s in(-1,1) for z in(.5,1.1,1.7)]; save('andaime',b)
# ---------- natureza ----------
random.seed(8)
for i in range(2):
    b=P('arvore'); _st=random.getstate(); random.seed(11+i); h=5.6+i*.9; cano(b,[(0,0,-.1),(rnd(.04),rnd(.04),h*.45),(0,0,h)],[.19,.11,.012],'bark',7,2)      # galhos caídos em andares irregulares, com agulhas em leque
    def folha(q,mat):
        bm=bmesh.new(); bm.faces.new([bm.verts.new(x) for x in q]); b.put(bm,mat,(0,0,0),(0,0,0),0,False)
    na=15+2*i
    for k in range(na):
        f=k/(na-1); z=h*(.13+.84*f); R=(1.45+.15*i)*(1-f)**.80+.10; m=max(4,int(9-5*f))
        for j in range(m):
            t=2*pi*j/m+k*1.9+rnd(.22); r=R*random.uniform(.78,1.12); u=Vector((math.cos(t),math.sin(t),0)); l=Vector((-u.y,u.x,0)); z0=z+rnd(.07); P0=Vector((0,0,z0)); cur=lambda s_: P0+u*r*s_+Vector((0,0,1))*r*(-.16*s_-.34*s_*s_+.18*s_**4)
            n=max(3,int(3+5*r/1.5))
            for q in range(n):
                s_=(q+.35)/n; c=cur(s_); d=(cur(min(1,s_+.08))-c).normalized(); w=r*(.40*(1-s_)+.13)*random.uniform(.85,1.2); mt='leaf' if random.random()<.70 else 'leaf2'
                for sg in(-1,1): tip=c+d*w*.75+l*sg*w-Vector((0,0,w*random.uniform(.18,.42))); a2=c-d*w*.20; b2=c+d*w*.42; folha([a2,b2,tip] if sg>0 else [b2,a2,tip],mt)
            e2=cur(1); folha([e2-l*.05,e2+l*.05,e2+u*.17-Vector((0,0,.05))],'leaf2')
    random.setstate(_st)
    save(f'arvore{i}',b)
b=P('arvore'); _st=random.getstate(); random.seed(3); cano(b,[(0,0,-.1),(.03,.0,.5),(.12,.05,1.4),(.06,.02,2.3),(.10,0,3.2)],[.26,.17,.14,.11,.05],'bark',9); copas=[]      # tronco torto, galhos e folhas soltas em tufos
for k in range(11): t=k*2.4+.3; z=1.35+k*.17; R=1.30-.045*k*(k>5)-(.0 if k<8 else .35); q=(.1+R*math.cos(t),R*math.sin(t),z+.75+rnd(.15)); cano(b,[(.09,.03,z),(.1+R*.5*math.cos(t),R*.5*math.sin(t),z+.30),q],[.06,.04,.018],'bark',6,2); copas.append((q,random.uniform(.62,.86)))
copas+=[((.1,0,3.75),.80),((.1,0,3.0),.95)]
for (cx,cy,cz),R in copas:
    for i in range(78):
        d=Vector((rnd(1),rnd(1),rnd(1)+.25)).normalized(); c_=Vector((cx,cy,cz))+Vector((d.x,d.y,d.z*.72))*R*random.uniform(.62,1.05); n=(d+Vector((rnd(.55),rnd(.55),rnd(.55)))).normalized(); u=n.cross(Vector((rnd(1),rnd(1),rnd(1)))).normalized(); v=n.cross(u); L=random.uniform(.13,.23); bm=bmesh.new(); ps=[c_-u*L,c_+v*L*.55+n*.03,c_+u*L*1.1-n*.04,c_-v*L*.55+n*.03]
        for f in(ps,ps[::-1]): bm.faces.new([bm.verts.new(x) for x in f])
        b.put(bm,'leaf' if random.random()<.72 else 'leaf2',(0,0,0),(0,0,0),0,False)
random.setstate(_st)
save('arvore2',b)
b=P('arvore'); b.rod((0,0,0),(.15,.05,3.0),.19,'graph',.08,8)
for k in range(8): t=k*2.1; z=1.2+k*.26; p=(.8*math.cos(t),.8*math.sin(t),z+.7); b.rod((.1,.03,z),p,.05,'graph',.025,5); b.rod(p,(p[0]*1.5,p[1]*1.3,p[2]+.5),.025,'graph',.01,4)
save('arvore3',b)
def mina(nome,m,k=1,glow=None):
    b=P('mina')
    for i in range(9):
        bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=1,radius=random.uniform(.45,.85)*k); [setattr(v,'co',v.co*random.uniform(.7,1.12)) for v in bm.verts]; t=i*.9; b.put(bm,'stone' if i%3 else m,(1.0*math.cos(t)*(i%3)*.55,1.0*math.sin(t)*(i%3)*.55,.3+.25*(i%2)),(rnd(1),rnd(1),rnd(3)),.03,False)
    for i in range(12): t=random.uniform(0,6.28); q=random.uniform(.2,1.15); b.box((q*math.cos(t),q*math.sin(t),.62+rnd(.25)),(.26,.22,.24),glow or m,(rnd(1),rnd(1),rnd(3)),.03)
    return b
save('mina_pedra',mina('p','stone',1.15)); save('mina_ferro',mina('f','rust')); save('mina_ouro',mina('o','gold')); save('mina_grafite',mina('g','graph'))
for nome,m in(('mina_silicio','crystal'),('mina_uranio','uran')):
    b=mina(nome,'stone',.8)
    for i in range(9): t=i*2.4; q=.25+.09*i; hh=random.uniform(.9,2.0)*(1.15-q*.5); b.cyl((q*math.cos(t),q*math.sin(t),.4+hh*.35),.17,hh,m,(rnd(.5),rnd(.5),rnd(3)),6,.05,0)
    save(nome,b)
b=P('mina'); bm=bmesh.new(); 
b.cyl((0,0,.06),1.9,.08,'graph',n=26,r2=1.7,bev=0); [b.box((2.0*math.cos(t)+rnd(.2),2.0*math.sin(t)+rnd(.2),.14),(.6,.5,.4),'stone',(rnd(.5),rnd(.5),rnd(3)),.04) for t in[i*.5 for i in range(13)]]; b.ball((0,0,.05),.5,'graph',(1,1,.7)); b.ball((.5,.3,.05),.25,'graph'); save('nascente',b)
b=P('mina'); b.box((0,0,.3),(.9,1.4,.5),'meat',bev=.16,t=.7); [b.rod((.05,-.5+i*.24,.45),(.5,-.5+i*.24,.62),.035,'white',n=5) or b.rod((-.05,-.5+i*.24,.45),(-.5,-.5+i*.24,.62),.035,'white',n=5) for i in range(5)]; save('carne',b)
def bicho(nome,m,L,Hh,w,chifre=False,presa=False):
    b=P('corpo'); b.ball((0,0,Hh),w,m,(1,L/w*.62,1.05)); b.ball((0,-L*.42,Hh+.08),w*.86,m,(1,1.1,1.1)); b.rod((0,-L*.5,Hh+.1),(0,-L*.78,Hh+.38*(1.4 if chifre else .5)),w*.5,m,w*.34); hy,hz=-L*.86,Hh+.45*(1.4 if chifre else .4); b.ball((0,hy,hz),w*.44,m,(1,1.3,1)); b.rod((0,hy-.05,hz-.03),(0,hy-w*.9,hz-.1),w*.27,m,w*.17); [b.box((.6*w*s*.5,hy+.1,hz+w*.45),(.08,.05,.2),m,(0,.4*s,0),.02,.4) for s in(-1,1)]; [b.ball((w*.28*s,hy-.12,hz+.06),.035,'red' if presa else 'dark',(1,1,1),6) for s in(-1,1)]; b.rod((0,L*.52,Hh+.1),(0,L*(.7 if chifre else .85),Hh-.05),.06,m,.03,6)
    if chifre: [b.rod((.07*s,hy+.05,hz+.15),(.3*s,hy+.12,hz+.6),.03,'bark',.02,5) or b.rod((.2*s,hy+.09,hz+.42),(.42*s,hy-.1,hz+.62),.022,'bark',.01,5) or b.rod((.3*s,hy+.12,hz+.6),(.26*s,hy+.05,hz+.9),.02,'bark',.01,5) for s in(-1,1)]
    if presa: [b.rod((.12*s,hy-w*.7,hz-.12),(.2*s,hy-w*.95,hz+.12),.03,'white',.008,6) for s in(-1,1)]; [b.box((0,-L*.4+i*.16,Hh+w*1.0),(.05,.14,.22),'fur2',(rnd(.2),0,0),.01,.3) for i in range(7)]
    u=P('coxa'); u.rod((0,0,-.05),(0,0,Hh*.5),w*.27,m,w*.16,8); l=P('canela'); l.rod((0,0,0),(0,0,Hh*.48),w*.15,m,w*.1,7); l.box((0,-.03,Hh*.5),(w*.24,w*.34,.07),'dark',bev=.02); save(nome,b,u,l)
bicho('cervo','fur',1.35,.95,.27,True); bicho('javali','fur2',1.4,.72,.4,False,True); bicho('lobo','graph',1.3,.78,.26,False)

random.seed(21)
for i,fl in enumerate((1,2,2,3,1,3)): b=P('ruina'); ruin(b,2.9,2.9,fl); rubble(b,1.7,26); save(f'ruina{i}',b)
for i,(w,d,fl) in enumerate(((8,6,5),(6,8,7),(10,6,4))): b=P('predio'); ruin(b,w,d,fl,2.6,.9); rubble(b,w*.6,60,1.3); save(f'predio{i}',b)
b=P('carro'); car(b,0,0,-.05,(0,.04,0),'rust',.8); save('carro',b)
b=P('poste'); b.rod((0,0,0),(.1,0,4.6),.09,'plate',.06); b.rod((.1,0,4.6),(1.3,0,5.0),.05,'plate'); b.box((1.5,0,4.98),(.6,.2,.12),'dark',(0,-.1,0),.02); b.cyl((0,0,.15),.22,.3,'conc'); save('poste',b)
b=P('barreira'); b.box((0,0,.45),(2.2,.6,.9),'conc',bev=.06,ty=.4); b.box((.2,-.24,.55),(1.4,.04,.16),'orange',(-.22,0,0),0); save('barreira',b)
for i in range(3): b=P('pedra'); bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=1,radius=.5); [setattr(v,'co',v.co*random.uniform(.65,1.15)) for v in bm.verts]; bmesh.ops.scale(bm,vec=(1,1,.6),verts=bm.verts); b.put(bm,'conc',(0,0,.1),(0,0,0),.03,False); save(f'pedra{i}',b)

for q in('gente','maquinas','escultura','pessoas','bichos','androides','frota','ciberneticos','tropas_era'): exec(open(f'{DIR}/{q}.py').read())

def unico(o):       # exporta com um só material; o tipo de cada face vai no UV
    me=o.data; ids=[MVI.index(m.name) if m.name in MV else 0 for m in me.materials]; uv=me.uv_layers.new(name='UVMap'); mi=[p.material_index for p in me.polygons]
    for p in me.polygons:
        for l in p.loop_indices: c=me.color_attributes[0].data[l].color; b=ids[p.material_index]; uv.data[l].uv=((b+.02+.96*c[0])/64,c[2]) if MVI[b]=='bandeira' else ((b+.5)/64,.5)
    ms=list(me.materials); me.materials.clear(); me.materials.append(M('vivo')); return lambda: (me.materials.clear(),[me.materials.append(m) for m in ms],[setattr(p,'material_index',i) for p,i in zip(me.polygons,mi)])
SO=os.environ.get('SO','').split()
for f,os_ in FILES.items():
    if SO and f not in SO: continue
    if f in CORPOS: os_=[o for o in os_ if o.name.split('.')[0] not in('tronco','cabeca','braco','ante','coxa','canela','pe','corpo','refem')]
    if not os_: continue
    volta=[unico(o) for o in os_] if f in VIVOS else []
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os_]
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/{f}.glb',use_selection=True,export_apply=True,export_vertex_color='ACTIVE',export_texcoords=f in VIVOS,export_animations=False,export_yup=True)
    [v() for v in volta]
    print('MODELO',f,sum(len(o.data.polygons) for o in os_))
if PRE:
    S=bpy.context.scene; import json
    ord_=[n for n in FILES if (len(A)<3 or n in A[2:]) and not n.startswith(('ruina','predio','pedra','base_soberana'))]
    for o in [o for v in FILES.values() for o in v]: o.location=(0,0,-500)
    w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes[0].inputs[0].default_value=(.55,.65,.8,1); s=bpy.data.lights.new('s','SUN'); s.energy=4.5; o=bpy.data.objects.new('s',s); C.objects.link(o); o.rotation_euler=(.8,0,-.9)
    c=bpy.data.cameras.new('c'); c.type='ORTHO'; co=bpy.data.objects.new('c',c); C.objects.link(co); S.camera=co; S.render.engine='CYCLES'; S.cycles.samples=12; S.cycles.use_denoising=True; S.render.film_transparent=True; S.render.resolution_x=S.render.resolution_y=int(os.environ.get('LADO','128')); S.view_settings.view_transform='AgX'; S.view_settings.exposure=.5; S.render.threads_mode='FIXED'; S.render.threads=6
    H1={'caminhante':2.25,'cerco':2.75}
    POS=json.load(open(PRE+'/pose.json'))
    for f in ord_:
        ps=[]
        if f in CORPOS and f in POSE: ps.append(CORPOS[f].objeto(getattr(CORPOS[f],"fixo",None) or (pose_para(f) if "tronco" in POSE[f] else {})))
        if f=="moto": ps.append(CORPOS["soldado"].objeto(CORPOS["soldado"].piloto))
        for o in FILES[f]:
            nm=o.name.split('.')[0]
            if f in CORPOS and nm in('tronco','cabeca','braco','ante','coxa','canela','pe','corpo','refem'): continue
            PM=POSE.get(f,{}).get(nm)
            if PM is not None:
                for i,q in enumerate(PM):
                    x=o if i==0 else o.copy()
                    if i: C.objects.link(x)
                    x.matrix_world=q; ps.append(x)
                continue
            L=POS.get(f,{}).get(nm,[[0,0,0,0]])
            for i,q in enumerate(L):
                x=o if i==0 else o.copy(); 
                if i: C.objects.link(x)
                x.location=q[:3]; x.rotation_euler=(q[3] if len(q)>3 else 0,0,0); ps.append(x)
        bpy.context.view_layer.update(); P3=[x.matrix_world@Vector(v) for x in ps for v in x.bound_box]; mn=Vector([min(p[i] for p in P3) for i in range(3)]); mx=Vector([max(p[i] for p in P3) for i in range(3)]); m=(mn+mx)/2; d=Vector(eval(os.environ.get('LADO3','(-.75,-1,.62)'))).normalized(); co.location=m+d*60; co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); q=co.rotation_euler.to_quaternion().inverted(); E=[q@(p-m) for p in P3]; c.ortho_scale=1.06*2*max(max(abs(e.x),abs(e.y)) for e in E)
        S.render.filepath=f'{PRE}/{f}.png'; bpy.ops.render.render(write_still=True)
        for x in ps: x.matrix_world=Matrix.Translation((0,0,-500))
