"""Versão em metal da logo: blender -b --factory-startup --python-exit-code 1 -P metal.py -- <completa|horizontal|simbolo> <saida.png> <largura>"""
import bpy, json, sys, os, math
qual, saida, larg = sys.argv[sys.argv.index('--')+1:]; larg = int(larg); F = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'forma.json')))
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; E = .01
def no(m, t): return next(n for n in m.node_tree.nodes if n.type == t)
def metal(nome, cor, rug, topo, base):
    """Metal escovado: risco fino na rugosidade e degradê de cima (claro) para baixo, pela altura na logo."""
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = no(m, 'BSDF_PRINCIPLED'); b.inputs['Metallic'].default_value = 1; t = m.node_tree; N, K = t.nodes.new, t.links.new
    c = N('ShaderNodeTexCoord'); p = N('ShaderNodeMapping'); p.inputs['Scale'].default_value = (1.2, 60, 1); p.inputs['Rotation'].default_value = (0, 0, math.radians(28)); n = N('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 3; n.inputs['Detail'].default_value = 4; r = N('ShaderNodeMapRange'); r.inputs['To Min'].default_value = rug-.07; r.inputs['To Max'].default_value = rug+.1
    K(c.outputs['Object'], p.inputs['Vector']); K(p.outputs[0], n.inputs['Vector']); K(n.outputs[0], r.inputs['Value']); K(r.outputs[0], b.inputs['Roughness'])
    s = N('ShaderNodeSeparateXYZ'); g = N('ShaderNodeMapRange'); g.inputs['From Min'].default_value = -base*E; g.inputs['From Max'].default_value = -topo*E; g.interpolation_type = 'SMOOTHSTEP'; h = N('ShaderNodeValToRGB'); e = h.color_ramp.elements; e[0].color = (*[x*.34 for x in cor], 1); e[1].color = (*[min(1, x*1.35) for x in cor], 1)
    K(c.outputs['Object'], s.inputs[0]); K(s.outputs[1], g.inputs['Value']); K(g.outputs[0], h.inputs[0]); K(h.outputs[0], b.inputs['Base Color']); return m
def luz(nome, cor, f):
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = no(m, 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Specular IOR Level'].default_value = 0; b.inputs['Emission Color'].default_value = (*cor, 1); b.inputs['Emission Strength'].default_value = f; return m
k = F['k']; y = F['y']; MX = MY = TX = 0
if qual == 'horizontal': k = F['H']/268; y = 0; MX, MY, TX = 98*k, 142*k, 196*k+44+F['L']/2
ACO = metal('aco', (.72,.78,.83), .27, y, y+66); AZUL = metal('elmo', (.42,.60,.74), .28, MY-80*k, MY+112*k); ESCURO = metal('maquina', (.25,.25,.29), .28, MY-80*k, MY+112*k); LAM = metal('lamina', (.86,.9,.94), .18, MY-120*k, MY+150*k); RUBRO = metal('rubro', (.95,.07,.025), .28, y+78, y+F['H']+12)
FUNDO = metal('fundo', (.03,.03,.04), .5, 0, 1); CI, RU = luz('ciano', (.02,.58,1), 1.0), luz('olho', (1,.03,.012), 1.0)
def peca(aneis, mat, alt, chanfro, dx=0, dy=0, k=1, z=0):
    c = bpy.data.curves.new('p', 'CURVE'); c.dimensions = '2D'; c.fill_mode = 'BOTH'; c.extrude = alt-chanfro; c.bevel_depth = chanfro; c.bevel_resolution = 0; c.offset = 0
    for a in aneis:
        s = c.splines.new('POLY'); s.points.add(len(a)-1); s.use_cyclic_u = True
        for p, (x, y) in zip(s.points, a): p.co = ((x*k+dx)*E, -(y*k+dy)*E, 0, 1)
    o = bpy.data.objects.new('p', c); sc.collection.objects.link(o); c.materials.append(mat); o.location.z = z; return o
M = F['marca']
def marca(k):
    for i, (g, m) in enumerate(zip(M['aco'], (AZUL, ESCURO, LAM))):
        for p in g: peca(p, m, .17 if i < 2 else .24, .04*k if i < 2 else .025*k, k=k, dx=MX, dy=MY, z=0 if i < 2 else .05)
    for n, m in (('ciano', CI), ('rubro', RU)):
        for g in M[n]:
            for p in g: peca(p, m, .06, .01*k, k=k, dx=MX, dy=MY, z=-.02)
    for lado in (-1, 1): # fundo escuro atrás dos vãos dos olhos
        peca([[(lado*12,12),(lado*55,-18),(lado*75,18),(lado*55,35),(lado*12,46)]], FUNDO, .03, .005, k=k, dx=MX, dy=MY, z=-.1)
marca(k); x0, x1, y0, y1 = MX-104*k, MX+104*k, MY-142*k, MY+126*k
if qual != 'simbolo':
    for g in F['nacao']:
        for p in g: peca(p, ACO, .12, .025, dx=TX, dy=y)
    for g in F['guerra']:
        for p in g: peca(p, RUBRO, .2, .05, dx=TX, dy=y)
    x0, x1, y1 = (x0 if MX else -F['L']/2), TX+F['L']/2, max(y1 if MX else 0, y+F['H'])
m = 34; L, A = (x1-x0+2*m)*E, (y1-y0+2*m)*E; cx, cy = (x0+x1)/2*E, -(y0+y1)/2*E
if qual == 'simbolo': L = A = max(L, A)
cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = max(L, A); co = bpy.data.objects.new('c', cam); co.location = (cx, cy, 20); sc.collection.objects.link(co); sc.camera = co
def area(x, y, z, t, f, cor, alvo=(0, 0, 0)):
    from mathutils import Vector
    l = bpy.data.lights.new('l', 'AREA'); l.size = t; l.energy = f; l.color = cor; o = bpy.data.objects.new('l', l); o.location = (cx+x, cy+y, z); o.rotation_euler = (Vector((cx+alvo[0], cy+alvo[1], 0))-o.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
area(0, 7, 6, 4, 900, (1,1,1)); area(-7, 1, 4, 3, 700, (.35,.8,1)); area(7, 0, 4, 3, 700, (1,.45,.3)); area(0, -7, 5, 3, 260, (.8,.85,1))
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; t = w.node_tree; bg = next(n for n in t.nodes if n.type == 'BACKGROUND')
# céu de estúdio em degradê: dá leitura às faces planas do metal
g = t.nodes.new('ShaderNodeTexCoord'); s = t.nodes.new('ShaderNodeSeparateXYZ'); r = t.nodes.new('ShaderNodeValToRGB'); t.links.new(g.outputs['Generated'], s.inputs[0]); t.links.new(s.outputs[1], r.inputs[0]); r.color_ramp.elements[0].color = (.05,.06,.08,1); r.color_ramp.elements[0].position = -0.0; r.color_ramp.elements[1].color = (.75,.82,.9,1); r.color_ramp.elements[1].position = .5; t.links.new(r.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = .7
sc.render.engine = 'CYCLES'; sc.cycles.samples = 128; sc.cycles.use_denoising = True
try:
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    sc.cycles.device = 'GPU'
except Exception as e: print('sem placa de vídeo:', e)
sc.render.film_transparent = True; sc.render.resolution_x = larg; sc.render.resolution_y = round(larg*A/L); sc.view_settings.view_transform = 'Standard'
sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = os.path.abspath(saida); bpy.ops.render.render(write_still=True)
