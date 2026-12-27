# Cena-alvo do visual do jogo, 100% procedural (sem assets de terceiros). blender -b -P alvo_visual.py -- saida.png [amostras] [escala%]
import bpy, math, random, sys
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; out=a[0]; spp=int(a[1]) if len(a)>1 else 96; pct=int(a[2]) if len(a)>2 else 100
random.seed(11); bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; C=S.collection

def mat(name, base, dark, metal, rough, scale=3, bump=.25, wear=.5):
    m=bpy.data.materials.new(name); m.use_nodes=True; N=m.node_tree.nodes; L=m.node_tree.links
    b=next(n for n in N if n.type=='BSDF_PRINCIPLED')
    tc=N.new('ShaderNodeTexCoord'); mp=N.new('ShaderNodeMapping'); oi=N.new('ShaderNodeObjectInfo')
    L.new(tc.outputs['Object'],mp.inputs['Vector']); L.new(oi.outputs['Random'],mp.inputs['Location'])
    n=N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=scale; n.inputs['Detail'].default_value=12; n.inputs['Roughness'].default_value=.68
    L.new(mp.outputs['Vector'],n.inputs['Vector'])
    r=N.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position=wear-.09; r.color_ramp.elements[1].position=wear+.09
    r.color_ramp.elements[0].color=(*dark,1); r.color_ramp.elements[1].color=(*base,1); L.new(n.outputs[0],r.inputs[0]); L.new(r.outputs[0],b.inputs['Base Color'])
    rr=N.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value=min(1,rough+.35); rr.inputs['To Max'].default_value=rough; L.new(n.outputs[0],rr.inputs['Value']); L.new(rr.outputs[0],b.inputs['Roughness'])
    b.inputs['Metallic'].default_value=metal
    bp=N.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.05; L.new(n.outputs[0],bp.inputs['Height']); L.new(bp.outputs[0],b.inputs['Normal'])
    return m
def glow(name,c,e):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value=(*c,1); b.inputs['Emission Color'].default_value=(*c,1); b.inputs['Emission Strength'].default_value=e; return m
M=dict(ground=mat('ground',(.115,.10,.088),(.035,.032,.03),0,.8,.35,1,.5), conc=mat('conc',(.22,.21,.20),(.06,.055,.05),0,.8,.8,.6,.47),
 sov=mat('sov',(.035,.038,.045),(.20,.19,.18),.9,.28,5,.08,.40), plate=mat('plate',(.20,.205,.215),(.07,.05,.04),.6,.35,4,.12,.42),
 rust=mat('rust',(.23,.10,.045),(.07,.035,.02),.4,.65,3,.4,.5), olive=mat('olive',(.115,.125,.07),(.13,.07,.04),.3,.5,4,.2,.42), dark=mat('dark',(.02,.02,.022),(.05,.045,.04),.7,.4,6,.1,.4),
 red=glow('red',(1,.05,.02),28), cyan=glow('cyan',(.1,.7,1),14), warm=glow('warm',(1,.42,.1),22))
def fin(o,m,bev,par):
    o.data.materials.append(M[m])
    if bev: b=o.modifiers.new('b','BEVEL'); b.width=bev; b.segments=2; b.limit_method='ANGLE'
    if par: o.parent=par
    return o
def box(p,s,m,rot=(0,0,0),bev=.03,par=None,taper=1):
    x,y,z=[v/2 for v in s]; v=[(sx*x*(taper if sz>0 else 1),sy*y*(taper if sz>0 else 1),sz*z) for sz in(-1,1) for sy in(-1,1) for sx in(-1,1)]
    me=bpy.data.meshes.new('b'); me.from_pydata(v,[],[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)])
    o=bpy.data.objects.new('b',me); C.objects.link(o); o.location=p; o.rotation_euler=rot; return fin(o,m,bev,par)
def cyl(p,r,h,m,rot=(0,0,0),par=None,n=24,r2=None,bev=.015):
    r2=r if r2 is None else r2; v=[(R*math.cos(2*math.pi*i/n),R*math.sin(2*math.pi*i/n),z) for R,z in((r,-h/2),(r2,h/2)) for i in range(n)]
    f=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    me=bpy.data.meshes.new('c'); me.from_pydata(v,[],f); o=bpy.data.objects.new('c',me); C.objects.link(o); o.location=p; o.rotation_euler=rot; return fin(o,m,bev,par)
def rod(p,q,r,m,par): p,q=Vector(p),Vector(q); d=q-p; return cyl((p+q)/2,r,d.length,m,d.to_track_quat('Z','Y').to_euler(),par,16)
def root(x,y,rz,s=1): e=bpy.data.objects.new('r',None); C.objects.link(e); e.location=(x,y,0); e.rotation_euler=(0,0,rz); e.scale=(s,)*3; return e

def walker(x,y,rz,s=1):   # caminhante soberano: quatro pernas, canhão duplo, olho vermelho
    R=root(x,y,rz,s)
    for sx in(-1,1):
        for sy in(-1,1):
            j=random.uniform(-.18,.18); h=(.55*sx,.5*sy,1.75); k=(1.35*sx,1.15*sy+j,2.15); f=(1.75*sx,1.6*sy+j,.12)
            rod(h,k,.16,'sov',R); rod(k,f,.11,'plate',R); cyl(k,.24,.34,'dark',(math.pi/2,0,0),R); cyl(f,.3,.16,'dark',(0,0,0),R,12,.2)
            box(((h[0]+k[0])/2,(h[1]+k[1])/2,2.12),(.75,.42,.12),'plate',(0,-.4*sx,math.atan2(k[1]-h[1],k[0]-h[0]) if sx>0 else math.atan2(h[1]-k[1],h[0]-k[0])),.03,R)
    cyl((0,0,1.75),.62,.4,'dark',(0,0,0),R); box((0,0,2.2),(1.3,1.7,.55),'sov',(0,0,0),.09,R,.82); box((0,-.1,2.52),(.85,1.15,.14),'plate',(0,0,0),.04,R,.85)
    box((0,-.95,2.2),(.8,.45,.42),'plate',(.15,0,0),.07,R,.8); box((0,-1.2,2.22),(.5,.06,.07),'red',(0,0,0),0,R)
    for sx in(-1,1):
        box((.82*sx,-.05,2.42),(.32,.95,.36),'sov',(0,0,0),.05,R); cyl((.82*sx,-1.05,2.42),.075,1.2,'dark',(math.pi/2,0,0),R); cyl((.82*sx,-1.6,2.42),.11,.22,'plate',(math.pi/2,0,0),R)
        box((.62*sx,.88,2.2),(.12,.05,.28),'red',(0,0,0),0,R)
    cyl((.3,.5,2.95),.015,.9,'dark',(0,0,0),R,8)
def drone(x,y,z,rz):
    R=root(x,y,rz,.75); R.location.z=z; box((0,0,0),(.8,1,.26),'sov',(0,0,0),.07,R,.75); box((0,-.5,0),(.3,.05,.06),'red',(0,0,0),0,R)
    for sx in(-1,1):
        for sy in(-1,1): rod((0,0,.05),(.85*sx,.8*sy,.1),.04,'dark',R); cyl((.85*sx,.8*sy,.12),.36,.09,'plate',(0,0,0),R); cyl((.85*sx,.8*sy,.13),.3,.11,'dark',(0,0,0),R)
def truck(x,y,rz):        # carro de combate improvisado da Resistência
    R=root(x,y,rz,1.05); box((0,0,.75),(1.7,3.9,.35),'dark',(0,0,0),.05,R)
    for sx in(-1,1):
        for yy in(-1.35,.35,1.3): cyl((.92*sx,yy,.48),.48,.36,'dark',(0,math.pi/2,0),R,28,None,.05); cyl((1.1*sx,yy,.48),.22,.06,'rust',(0,math.pi/2,0),R)
        box((.95*sx,.6,1.25),(.08,2.3,.75),'rust',(0,.08*sx,0),.02,R); box((.5*sx,-2.0,.95),(.24,.06,.14),'warm',(0,0,0),0,R); box((.98*sx,.2,1.35),(.06,.8,.5),'olive',(.05,0,0),.02,R)
    box((0,-1.2,1.35),(1.65,1.35,.95),'olive',(0,0,0),.1,R,.84); box((0,-1.8,1.5),(1.15,.1,.28),'dark',(-.12,0,0),.02,R); box((0,-2.05,.75),(1.75,.16,.4),'rust',(.1,0,0),.03,R)
    cyl((0,.75,1.5),.6,.3,'olive',(0,0,0),R); box((0,.6,1.85),(.75,.9,.45),'olive',(0,0,0),.07,R,.85); rod((0,.2,1.9),(0,-2.3,2.25),.085,'dark',R); cyl((-.55,1.7,1.35),.25,.7,'rust',(0,0,0),R); box((.4,1.65,1.2),(.7,.5,.45),'olive',(0,0,.2),.04,R)
def soldier(x,y,rz):
    R=root(x,y,rz,.62); 
    for sx in(-1,1): rod((.14*sx,0,.95),(.2*sx,-.12*sx,.08),.1,'dark',R); box((.2*sx,-.12*sx-.05,.07),(.17,.34,.14),'dark',(0,0,0),.03,R); rod((.3*sx,0,1.5),(.12*sx,-.42,1.28),.075,'olive',R)
    box((0,0,1.3),(.52,.32,.68),'olive',(.08,0,0),.09,R); box((0,.24,1.35),(.4,.22,.5),'rust',(0,0,0),.05,R)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.18,location=(0,-.03,1.84)); o=bpy.context.object; [setattr(p,'use_smooth',True) for p in o.data.polygons]; fin(o,'olive',0,R)
    box((0,-.19,1.83),(.2,.05,.07),'cyan',(0,0,0),0,R); rod((.1,-.2,1.28),(.02,-1.0,1.34),.035,'dark',R)
def ruin(x,y,w,d,fl,rz):  # prédio destruído: lajes, pilares e paredes quebradas
    R=root(x,y,rz); fh=1.9
    for f in range(fl):
        z=f*fh; keep=1-.55*(f/max(1,fl))**1.3; W=w*keep; ox=-(w-W)/2
        box((ox,0,z+fh),(W,d,.16),'conc',(random.uniform(-.012,.012),random.uniform(-.012,.012),0),.03,R)
        nx=max(2,round(W/1.7)); ny=max(2,round(d/1.7))
        for i in range(nx+1):
            for j in range(ny+1):
                if 0<i<nx and 0<j<ny: continue
                px=ox-W/2+i*W/nx; py=-d/2+j*d/ny; box((px*.98,py*.98,z+fh/2),(.24,.24,fh),'conc',(0,0,0),.02,R)
                if random.random()<.62-.06*f and i<nx and j in(0,ny): h=random.choice([.6,.8,1.0,fh*.9]); box((px+W/nx/2,py,z+h/2),(W/nx-.2,.13,h),'conc',(0,0,0),.02,R)
                if random.random()<.62-.06*f and j<ny and i in(0,nx): h=random.choice([.6,.8,1.0,fh*.9]); box((px,py+d/ny/2,z+h/2),(.13,d/ny-.2,h),'conc',(0,0,0),.02,R)
        for _ in range(5): q=(ox+W/2+random.uniform(-.1,.2),random.uniform(-d/2,d/2),z+fh); rod(q,(q[0]+random.uniform(.3,.9),q[1]+random.uniform(-.2,.2),q[2]+random.uniform(-.5,.25)),.018,'rust',R)
    for _ in range(int(w*d*2.2)):
        s=random.uniform(.12,.75)**1.3; t=random.uniform(0,2*math.pi); k=random.uniform(.45,.8)
        box((w*k*math.cos(t)+w*.15,d*k*math.sin(t),s*.25),(s,s*random.uniform(.5,1.4),s*random.uniform(.25,.7)),random.choice(['conc']*5+['rust']),[random.uniform(-.6,.6) for _ in range(3)],.02,R)
def tower(x,y):           # nó de controle dos Soberanos
    R=root(x,y,.3); cyl((0,0,.3),2.4,.6,'conc',(0,0,0),R,8,2.1,.06); cyl((0,0,2.6),1.05,4.2,'sov',(0,0,0),R,8,.6,.05); cyl((0,0,5.4),.45,1.8,'plate',(0,0,0),R,8,.25,.04)
    for i in range(4):
        t=i*math.pi/2+math.pi/8; c,s=math.cos(t),math.sin(t); rod((2*c,2*s,.4),(.75*c,.75*s,3.9),.14,'plate',R); box((1.0*c,1.0*s,1.9),(.06,.12,2.0),'red',(0,-.1,t),0,R)
    cyl((0,0,4.75),.85,.14,'dark',(0,0,0),R,32); cyl((0,0,4.75),.88,.05,'red',(0,0,0),R,32); cyl((0,0,6.7),.03,1.2,'dark',(0,0,0),R,8); cyl((0,0,7.3),.09,.09,'red',(0,0,0),R,12)

# terreno
n=170; sz=64; v=[]
from mathutils import noise
def hz(x,y): return .30*noise.fractal(Vector((x*.16,y*.16,3)),1,2,6)+.06*noise.noise(Vector((x*1.6,y*1.6,1)))-.07
for j in range(n+1):
    for i in range(n+1): x=(i/n-.5)*sz; y=(j/n-.5)*sz; v.append((x,y,hz(x,y)))
me=bpy.data.meshes.new('g'); me.from_pydata(v,[],[(j*(n+1)+i,j*(n+1)+i+1,(j+1)*(n+1)+i+1,(j+1)*(n+1)+i) for j in range(n) for i in range(n)]); [setattr(p,'use_smooth',True) for p in me.polygons]
g=bpy.data.objects.new('g',me); C.objects.link(g); me.materials.append(M['ground'])
for _ in range(1100): x,y=random.uniform(-20,20),random.uniform(-16,22); s=random.uniform(.04,.2); box((x,y,hz(x,y)+s*.2),(s,s*1.3,s*.7),random.choice(['conc','conc','ground','rust']),[random.uniform(-1,1) for _ in range(3)],0)
for i in range(9): box((-11+i*2.5,-1.6+.12*i,.06),(2.35,3.0,.1),'conc',(random.uniform(-.03,.03),random.uniform(-.03,.03),random.uniform(-.05,.05)),.03)
ruin(-9.5,7.5,6,5,4,.2); ruin(-1,11.5,7,5,5,-.1); ruin(11.5,3.2,4.5,4,2,-.35); ruin(-12.5,-3.5,4,4,2,.5); ruin(14,12,6,6,4,.2)
tower(6.3,7.6)
for x,y,r,s in[(3.2,2.6,-.55,1.0),(7.6,1.0,-.8,1.05),(-.9,5.2,-.2,.95)]: walker(x,y,r,s)
for q in[(1.2,4.0,3.7,-.4),(5.6,4.4,4.4,-.7),(9.2,4.6,3.9,-.9)]: drone(*q)
truck(-4.3,-2.6,2.35); truck(-1.2,-5.2,2.55)
for x,y in[(-6.6,-.6),(-5.6,.3),(-2.2,-2.0),(-1.2,-2.7),(.9,-4.2),(1.7,-4.9),(-7.2,-3.4),(-3.0,-5.6)]: soldier(x,y,2.45+random.uniform(-.3,.3))
for a_,b_ in[((-2.2,-.9,2.0),(1.8,1.2,1.9)),((2.2,.9,2.1),(-1.0,-2.2,1.2)),((6.2,-.6,2.2),(1.6,-3.9,1.2))]: rod(a_,b_,.022,'warm' if a_[0]<0 else 'red',None)
# luz, névoa e câmera
W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; bg=next(n for n in W.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.20,.27,.38,1); bg.inputs[1].default_value=.55
def light(t,p,e,c,rot=None,size=1):
    l=bpy.data.lights.new('l',t); l.energy=e; l.color=c; o=bpy.data.objects.new('l',l); C.objects.link(o); o.location=p
    if t=='SUN': l.angle=.02
    else: l.shadow_soft_size=size
    if rot: o.rotation_euler=rot
light('SUN',(0,0,20),6.5,(1,.66,.38),(math.radians(56),0,math.radians(-62)))
light('POINT',(6.3,5.2,2.6),130,(1,.06,.03)); light('POINT',(.6,-.2,.6),190,(1,.4,.12),None,.3); light('POINT',(-9,7,1),160,(1,.4,.12),None,.4)
fog=box((0,0,5),(70,70,10.5),'dark',(0,0,0),0); fm=bpy.data.materials.new('fog'); fm.use_nodes=True; T=fm.node_tree; [T.nodes.remove(n) for n in list(T.nodes) if n.type!='OUTPUT_MATERIAL']
vs=T.nodes.new('ShaderNodeVolumePrincipled'); vs.inputs['Density'].default_value=.011; vs.inputs['Anisotropy'].default_value=.35; T.links.new(vs.outputs[0],next(n for n in T.nodes if n.type=='OUTPUT_MATERIAL').inputs['Volume']); fog.data.materials[0]=fm
cam=bpy.data.cameras.new('c'); cam.lens=36; co=bpy.data.objects.new('c',cam); C.objects.link(co); co.location=(1.0,-21.5,15.0); co.rotation_euler=(Vector((.3,1.6,.8))-co.location).to_track_quat('-Z','Y').to_euler(); S.camera=co
S.render.engine='CYCLES'; S.cycles.device='CPU'; S.cycles.samples=spp; S.cycles.use_denoising=True; S.cycles.max_bounces=6; S.cycles.sample_clamp_indirect=4
S.render.resolution_x=1920; S.render.resolution_y=1080; S.render.resolution_percentage=pct; S.render.threads_mode='FIXED'; S.render.threads=6
S.view_settings.view_transform='AgX'
try: S.view_settings.look='AgX - Medium High Contrast'
except TypeError: pass
S.view_settings.exposure=-.05; S.render.filepath=out; bpy.ops.render.render(write_still=True)
