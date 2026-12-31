# Ferramentas de forma orgânica: corpos por seções curvas, chapas por perfil, cascos de navio, asas. Executado por modelos.py.
import json
MV={ # nome: cor, cor gasta, metal, aspereza, desgaste, poeira, escala, relevo, [2ª cor da camuflagem, quanto], nação, luz, tecido
 'farda':((.095,.105,.055),(.07,.075,.045),0,.92,.15,.15,1.6,.35,(.045,.05,.03),.75,.10,0,1),'farda2':((.022,.024,.03),(.05,.05,.055),0,.9,.15,.1,1.6,.35,(.045,.048,.055),.5,0,0,1),
 'colete':((.13,.105,.065),(.08,.065,.045),0,.9,.2,.2,2.2,.4,(.1,.08,.05),.4,0,0,1),'lona':((.17,.14,.09),(.1,.08,.055),0,.95,.3,.25,1.4,.5,(.13,.11,.075),.4,0,0,1),'jeans':((.05,.075,.13),(.1,.12,.16),0,.92,.3,.25,1.6,.35,(.04,.06,.1),.4,0,0,1),
 'colete2':((.62,.20,.02),(.4,.14,.03),0,.8,.1,.12,1.6,.25,(.5,.16,.02),.3,0,0,1),'bota':((.045,.032,.022),(.09,.065,.045),0,.7,.35,.3,2,.3,(0,0,0),0,0,0,0),'luva':((.03,.03,.03),(.07,.065,.06),0,.85,.2,.1,2,.3,(0,0,0),0,0,0,1),
 'pele':((.44,.25,.165),(.36,.19,.125),0,.55,.1,0,2,.05,(.38,.2,.13),.3,0,0,0),'capacete':((.10,.105,.065),(.05,.05,.04),.05,.62,.3,.15,1.6,.3,(.05,.055,.035),.6,.08,0,0),'amarelo':((.75,.46,.03),(.3,.2,.05),0,.38,.15,.08,1.5,.15,(0,0,0),0,0,0,0),
 'metal':((.028,.029,.032),(.22,.22,.23),.65,.42,.28,.05,1.6,.25,(0,0,0),0,0,0,0),'aco':((.22,.225,.235),(.4,.4,.41),.9,.34,.3,.08,1.0,.25,(0,0,0),0,0,0,0),'casca':((.47,.485,.50),(.25,.255,.26),.05,.30,.10,.06,.9,.12,(0,0,0),0,0,0,0),
 'grafite':((.055,.058,.066),(.2,.2,.21),.35,.38,.2,.06,1.1,.18,(0,0,0),0,0,0,0),'junta':((.014,.014,.016),(.06,.06,.065),.2,.62,.15,.08,1.5,.2,(0,0,0),0,0,0,0),'vidro':((.010,.016,.022),(.02,.03,.04),.35,.20,0,.02,1,0,(0,0,0),0,0,0,0),
 'pintura':((.115,.125,.075),(.2,.19,.16),.1,.6,.30,.25,.55,.4,(.055,.062,.038),.55,.08,0,0),'pintura2':((.07,.077,.05),(.17,.16,.14),.15,.6,.3,.28,.7,.4,(0,0,0),0,.05,0,0),'borracha':((.022,.021,.02),(.07,.062,.052),0,.9,.35,.5,1.2,.5,(0,0,0),0,0,0,0),
 'navio':((.175,.20,.225),(.16,.15,.14),.12,.5,.14,.03,.35,.3,(0,0,0),0,.02,0,0),'conves':((.075,.082,.09),(.12,.12,.12),.1,.85,.25,.05,.7,.5,(0,0,0),0,0,0,0),'antif':((.24,.045,.03),(.16,.06,.045),0,.7,.3,0,.6,.3,(0,0,0),0,0,0,0),'preto':((.012,.013,.015),(.05,.05,.05),0,.6,.2,.02,1,.2,(0,0,0),0,0,0,0),
 'caca':((.20,.215,.235),(.13,.135,.145),.25,.44,.10,.02,.4,.35,(.145,.158,.175),.6,.03,0,0),'nacao':((.5,.5,.5),(.12,.12,.13),.15,.42,.18,.1,.8,.2,(0,0,0),0,.88,0,0),'luzn':((.5,.5,.5),(.5,.5,.5),0,.3,0,0,1,0,(0,0,0),0,.92,1.6,0),
 'verm':((1,.06,.03),(1,.06,.03),0,.3,0,0,1,0,(0,0,0),0,0,2.6,0),'farol':((1,.86,.62),(1,.86,.62),0,.2,0,0,1,0,(0,0,0),0,0,1.7,0),'fogo':((1,.35,.08),(1,.35,.08),0,.4,0,0,1,0,(0,0,0),0,0,1.6,0),'branco':((.7,.7,.69),(.4,.4,.4),0,.5,.12,.1,1,.2,(0,0,0),0,0,0,0),
 'pelo':((.27,.155,.075),(.19,.105,.05),0,.95,.3,.05,2.4,.7,(.34,.215,.12),.6,0,0,1),'pelo2':((.075,.058,.045),(.04,.032,.026),0,.95,.3,.05,2.4,.9,(.12,.09,.065),.5,0,0,1),'pelo3':((.17,.165,.16),(.08,.078,.075),0,.95,.3,.05,2.4,.8,(.28,.26,.235),.6,0,0,1),'clarop':((.5,.42,.32),(.4,.32,.23),0,.95,.2,.05,2.4,.6,(.55,.48,.38),.5,0,0,1),
 'chifre':((.33,.25,.16),(.2,.15,.09),0,.7,.3,.05,2,.5,(0,0,0),0,0,0,0),'pau':((.25,.145,.065),(.16,.09,.04),0,.75,.3,.1,2,.4,(0,0,0),0,0,0,0),'ferrug':((.19,.09,.045),(.09,.045,.025),.3,.8,.6,.3,.9,.5,(0,0,0),0,0,0,0),'bandeira':((.5,.5,.5),(.3,.3,.3),0,.8,.1,.05,2,.1,(0,0,0),0,0,0,0),'nacao2':((.5,.5,.5),(.12,.12,.13),.15,.45,.18,.1,.8,.2,(0,0,0),0,0,0,0),'pelagem':((.5,.5,.5),(.4,.4,.4),0,.9,.15,.03,2.4,0,(0,0,0),0,0,0,0),'cabelo':((.045,.028,.018),(.03,.02,.014),0,.72,.2,0,2.4,0,(0,0,0),0,0,0,0),'olho':((.62,.60,.57),(.6,.58,.55),0,.12,0,0,1,0,(0,0,0),0,0,0,0),
 'cromo':((.30,.31,.33),(.12,.11,.10),.95,.26,.35,.05,1.6,.25,(0,0,0),0,0,0,0),'brasa':((1,.04,.02),(1,.04,.02),0,.3,0,0,1,0,(0,0,0),0,0,4.0,0),'titanio':((.115,.12,.13),(.30,.30,.31),.75,.36,.22,.05,1.2,.2,(0,0,0),0,0,0,0),'negro':((.012,.013,.015),(.05,.05,.055),.1,.16,.05,.03,1,.05,(0,0,0),0,0,0,0),
 'saco':((.21,.175,.115),(.14,.11,.07),0,.95,.3,.25,1.8,.5,(.16,.13,.085),.5,0,0,1),
 'plasma':((.20,1,.10),(.20,1,.10),0,.3,0,0,1,0,(0,0,0),0,0,2.2,0),'farda3':((.115,.135,.16),(.09,.10,.12),0,.8,.12,.08,1.6,.3,(.085,.10,.125),.5,0,0,1),'trapo':((.115,.075,.045),(.17,.13,.09),0,.95,.35,.3,1.6,.5,(.075,.055,.04),.7,0,0,1)}
MVI=list(MV); json.dump([dict(n=k,v=[x if not isinstance(x,tuple) else list(x) for x in v]) for k,v in MV.items()],open(OUT+'/materiais.json','w'))
for k,v in MV.items(): COL[k]=(.1,.5,.9) if k in('nacao','luzn') else (.75,.75,.75) if k in('nacao2','bandeira') else v[0]
VIVOS=set(); POSE={}
def viva(f,*ps):
    for o in FILES.pop(f,[]): bpy.data.objects.remove(o)
    FILES[f]=[p.done() for p in ps]; VIVOS.add(f)
V3=Vector
def _cat(a,b,c,d,t): return .5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)
def _grade(s,rings,mat,T,fecha=True,liso=True,g=None):
    X=s.X@T; g=random.random() if g is None else g; n=len(rings[0]); vs=[[s.b.verts.new(X@V3(c)) for c in r] for r in rings]; m=len(rings)-1
    def F(q,nome,sm):
        try: f=s.b.faces.new(q)
        except ValueError: return
        if nome not in s.m: s.m.append(nome)
        f.material_index=s.m.index(nome); f.smooth=sm
        for l in f.loops: l[s.c]=(0,g,0,1)
    for i in range(m):
        for j in range(n if fecha else n-1): F((vs[i][j],vs[i][(j+1)%n],vs[i+1][(j+1)%n],vs[i+1][j]),mat if isinstance(mat,str) else mat((i+.5)/m,(j+.5)/n),liso)
    if fecha: F(vs[0][::-1],mat if isinstance(mat,str) else mat(0,0),liso); F(vs[-1],mat if isinstance(mat,str) else mat(1,0),liso)
    return s
def _T(p=(0,0,0),r=(0,0,0)): return Matrix.Translation(p)@(r.to_4x4() if hasattr(r,'to_4x4') else Euler(r).to_matrix().to_4x4())
def loft(s,S,mat,n=16,sub=3,ref=(1,0,0),p=(0,0,0),r=(0,0,0),liso=True):
    """S: seções (centro, meia-largura, meia-altura ou (cima, baixo), expoente). Interpola por Catmull-Rom e veste com pele lisa."""
    Q=[]
    for q in S: c,a,b=q[0],q[1],q[2]; e=q[3] if len(q)>3 else 2; b=b if isinstance(b,tuple) else (b,b); Q.append((*c,a,b[0],b[1],e))
    K=[]; m=len(Q)
    for i in range(m-1):
        q=[Q[max(0,i-1)],Q[i],Q[i+1],Q[min(m-1,i+2)]]
        for k in range(sub): K.append([_cat(*[w[j] for w in q],k/sub) for j in range(7)])
    K.append(list(Q[-1])); R=[]; ref=V3(ref)
    for i,k in enumerate(K):
        t=(V3(K[min(i+1,len(K)-1)][:3])-V3(K[max(i-1,0)][:3])).normalized(); x=(ref-t*ref.dot(t)).normalized(); u=t.cross(x)
        if (u.z if abs(t.z)<.7 else u.y)<0: u=-u
        a,bu,bd,e=max(.0015,k[3]),max(.0015,k[4]),max(.0015,k[5]),max(1.2,k[6]); ring=[]
        for j in range(n):
            w=2*pi*(j+.5)/n; c,z=math.cos(w),math.sin(w); f=lambda v: math.copysign(abs(v)**(2/e),v); ring.append(V3(k[:3])+x*a*f(c)+u*(bu if z>0 else bd)*f(z))
        R.append(ring)
    return _grade(s,R,mat,_T(p,r),True,liso)
def mole(s,p,z,mat,r=(0,0,0),e=4,k=.8,n=16):   # caixa de cantos macios
    x,y,h=z[0]/2,z[1]/2,z[2]/2; q=min(h*.45,min(x,y)*.6); return loft(s,[((0,0,-h),x*k*.8,y*k*.8,e),((0,0,-h+q*.25),x*(k+1)/2,y*(k+1)/2,e),((0,0,-h+q),x,y,e),((0,0,h-q),x,y,e),((0,0,h-q*.25),x*(k+1)/2,y*(k+1)/2,e),((0,0,h),x*k*.8,y*k*.8,e)],mat,n,1,p=p,r=r)
def cano(s,pts,r,mat,n=8,sub=3): r=r if isinstance(r,(list,tuple)) else [r]*len(pts); a=V3(pts[-1])-V3(pts[0]); return loft(s,[(q,k,k) for q,k in zip(pts,r)],mat,n,sub,(1,0,0) if abs(a.normalized().x)<.8 else (0,1,0))
def perfil(s,pts,w,mat,wt=None,bev=.04,p=(0,0,0),r=(0,0,0)):   # chapa: perfil lateral (y,z) com largura w embaixo e wt em cima
    wt=w if wt is None else wt; z0,z1=min(q[1] for q in pts),max(q[1] for q in pts); b=bmesh.new(); L=[]
    for sg in(-1,1): L.append([b.verts.new((sg*(w+(wt-w)*(z-z0)/max(1e-6,z1-z0))/2,y,z)) for y,z in pts])
    b.faces.new(L[0]); b.faces.new(L[1][::-1]); k=len(pts)
    for i in range(k): b.faces.new((L[0][i],L[0][(i+1)%k],L[1][(i+1)%k],L[1][i]))
    bmesh.ops.recalc_face_normals(b,faces=b.faces); return s.put(b,mat,p,r,bev,False)
def planta(s,pts,z0,z1,mat,k=.85,bev=.04,p=(0,0,0),r=(0,0,0),dy=0):   # chapa: planta (x,y) que afunila para cima
    b=bmesh.new(); A=[b.verts.new((x,y,z0)) for x,y in pts]; B=[b.verts.new((x*k,y*k+dy,z1)) for x,y in pts]; m=len(pts); b.faces.new(A[::-1]); b.faces.new(B)
    for i in range(m): b.faces.new((A[i],A[(i+1)%m],B[(i+1)%m],B[i]))
    bmesh.ops.recalc_face_normals(b,faces=b.faces); return s.put(b,mat,p,r,bev,False)
def band(s,p,w,r=(0,0,0),h=None,e=.004):   # bandeira da nação colada: placa fina virada para -Y; u e v de cada canto vão na cor
    h=h or w*2/3; n0=len(s.b.faces); T=s.X@_T(p,r); s.box(p,(w,e,h),'bandeira',r,0); s.b.faces.ensure_lookup_table(); I=T.inverted()
    for f in s.b.faces[n0:]:
        for l in f.loops: q=I@l.vert.co; l[s.c]=(1 if q.x>0 else 0,0,0 if q.z>0 else 1,1)
    return s
def cola(s,p,d,w,up=(0,0,1)):   # acha a chapa por um raio e cola a bandeira rente a ela
    from mathutils.bvhtree import BVHTree
    s.b.normal_update(); d=V3(d).normalized(); h,n,_,_=BVHTree.FromBMesh(s.b).ray_cast(V3(p),d)
    if h is None: print('SEM CHAPA',s.n,p); return s
    if n.dot(d)>0: n=-n
    if n.dot(-d)<.6: n=-d
    u=V3(up); u=(u-n*u.dot(n)).normalized(); y=-n; x=y.cross(u); R=Matrix((x,y,u)).transposed(); a=.075 if d.z<-.9 and w>.35 else .016; return band(s,h+n*(a*.5+.004),w,R,e=a)
def meia(pts): return pts+[(-x,y) for x,y in pts[::-1] if abs(x)>1e-6]
def asa(s,a,ca,b,cb,esp,mat,up=(0,0,1)):   # asa: bordo de ataque raiz/ponta, cordas, espessura
    a,b=V3(a),V3(b); up=V3(up); R=[]
    for t in(0,.33,.66,.97,1): c=ca+(cb-ca)*t; o=a.lerp(b,t); h=esp*c*(1 if t<1 else .3); R.append([o+V3((0,1,0))*c*u+up*h*v for u,v in((0,0),(.06,.32),(.3,.5),(.65,.34),(1,.03),(.65,-.2),(.3,-.3),(.06,-.2))])
    return _grade(s,R,mat,Matrix())
def casco(s,E,mat,conves='conves',m=9,sub=4,p=(0,0,0)):
    """E: estações da proa à popa (y, meia-boca no convés, meia-boca na água, fundo z, convés z, lançamento y do convés)."""
    K=[]
    for i in range(len(E)-1):
        q=[E[max(0,i-1)],E[i],E[i+1],E[min(len(E)-1,i+2)]]
        for k in range(sub): K.append([_cat(*[w[j] for w in q],k/sub) for j in range(6)])
    K.append(list(E[-1])); R=[]; D=[]
    for y,bd,bw,zf,zd,ln in K:
        bd,bw=max(.02,bd),max(.012,bw); L=[]
        for k in range(m):
            t=k/(m-1)
            if t<.34: q=t/.34; x=bw*math.sin(q*H)**.75; z=zf*(1-q)**1.3*1.0
            else: q=(t-.34)/.66; x=bw+(bd-bw)*q**1.35; z=zd*q
            L.append((x,y-ln*max(0,z)/max(.1,zd),z))
        R.append([(-x,a,b) for x,a,b in L[::-1]]+L[1:]); D.append(((-bd+.05,y-ln,zd-.10),(bd-.05,y-ln,zd-.10)))
    n=len(R[0]); f=lambda i,j: mat(abs(R[min(len(R)-1,int(i*(len(R)-1)))][int(j*(n-1))][2]),R[min(len(R)-1,int(i*(len(R)-1)))][int(j*(n-1))][2])
    _grade(s,R,f,_T(p),False); _grade(s,D,conves,_T(p),False,False)
    for pp in ([R[-1]] if K[0][1]<.2 else [R[-1],R[0]]): b=bmesh.new(); vs=[b.verts.new(q) for q in pp]; b.faces.new(vs); s.put(b,mat(0,.6),p,(0,0,0),0,False)
    for sg in(0,-1): _grade(s,[[V3(q[sg]),V3(q[sg])+V3((.06 if sg==0 else -.06,0,0)),V3(q[sg])+V3((.06 if sg==0 else -.06,0,-.12))] for q in R],mat(0,.6),_T(p),False)
    return s
def osso(a,b,frente): y=(V3(b)-V3(a)).normalized(); f=V3(frente); z=(f-y*f.dot(y)).normalized(); x=(-z).cross(y); M4=Matrix((( -x.x,-z.x,y.x),(-x.y,-z.y,y.y),(-x.z,-z.z,y.z))).to_4x4(); M4.translation=V3(a); return M4   # peça ao longo de +Z, frente em -Y
def dobra(a,c,l1,l2,para):
    a,c=V3(a),V3(c); d=c-a; l=min(d.length,l1+l2-.005); y=d.normalized(); q=(l1*l1-l2*l2+l*l)/(2*l); h=math.sqrt(max(0,l1*l1-q*q)); f=V3(para); f=(f-y*f.dot(y)).normalized(); return a+y*q+f*h,a+y*l
