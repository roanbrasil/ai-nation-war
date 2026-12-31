# Converte os modelos de estúdio (a mesma arte das imagens 4K) em peças leves para o jogo.
# blender -b --factory-startup -P Art/modelos_hd.py -- <tanque_hd|heli_hd|atlas8|forja|bastiao> [...]
# As peças mantêm os nomes que Visao.cs espera: corpo, arma, roda, rotor, cauda, base.
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = os.environ.get('ESTUDIO', os.path.join(R, '../../colab-jogos/producao'))
SEM = {'Skin', 'Sclera', 'Iris', 'Lid', 'Glint'}  # rostos dos pilotos: invisíveis a esta distância
COR = {'Cobre', 'Vanguarda'}                      # detalhes que recebem a cor da nação

def raiz(o):
    while o.parent: o = o.parent
    return o.name
def dentro(o, n):
    while o:
        if o.name == n: return True
        o = o.parent
    return False

def tanque(o): return 'arma' if dentro(o, 'Torre') else 'corpo'
def heli(o): return 'rotor' if dentro(o, 'MainRotor') else 'cauda' if dentro(o, 'TailRotor') else 'corpo'
def atlas(o): return 'roda' if dentro(o, 'Wheel1_1') else None if o.parent and o.parent.name.startswith('Wheel') else 'corpo'
def forja(o): return None if raiz(o).startswith('Vanguarda') else 'base'
def base(o): return 'base'
# arquivo, separador, escala, deslocamento do corpo, orçamento de triângulos por peça, pivôs
M = {
 'tanque_hd': ('tanque-vanguarda/Vanguarda-T01.glb', tanque, .80, (0, 0, 0), {'corpo': 22000, 'arma': 13000}, {'arma': (0, -.08, 1.55)}),
 'heli_hd': ('falcao/Falcao-H01.glb', heli, .62, (0, 0, -2.1), {'corpo': 24000, 'rotor': 2500, 'cauda': 900}, {'rotor': (0, 0, 3.69), 'cauda': (-.28, 7.15, 3.18)}),
 'atlas8': ('atlas/Atlas-A08.glb', atlas, 1, (0, 0, 0), {'corpo': 20000, 'roda': 1500}, {'roda': (1.31, -1.26, .68)}),
 'forja': (os.path.join(R, 'Wave14/base/Forja-F01.glb'), forja, .45, (0, 2.9, 0), {'base': 40000}, {}),
 'bastiao': ('bastiao/Bastiao-B01.glb', base, 0, None, {'base': 64000}, {}),
}

def leve(o, alvo, miudo):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0008)
    # parafusos e outros pedaços soltos menores que 'miudo' somem
    vistos = set(); fora = []
    for v in bm.verts:
        if v in vistos: continue
        pilha = [v]; ilha = []; vistos.add(v)
        while pilha:
            a = pilha.pop(); ilha.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in vistos: vistos.add(b); pilha.append(b)
        c = [[q.co[i] for q in ilha] for i in range(3)]
        if math.sqrt(sum((max(x) - min(x)) ** 2 for x in c)) < miudo: fora += ilha
    bmesh.ops.delete(bm, geom=fora, context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(3), verts=bm.verts, edges=bm.edges, delimit={'MATERIAL'})
    bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    n = len(o.data.polygons)
    if n > alvo:
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = alvo / n; bpy.ops.object.modifier_apply(modifier='d')
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(32))
    w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 100; bpy.ops.object.modifier_apply(modifier='w'); return n  # chapas planas sem triângulos brilhando

def converter(nome):
    arq, sep, esc, desl, orc, piv = M[nome]
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(P, arq))
    ms = [o for o in bpy.data.objects if o.type == 'MESH']; grupos = {}
    for o in ms:
        g = sep(o)
        if g and not all((s.material and s.material.name.split('.')[0] in SEM) for s in o.material_slots): grupos.setdefault(g, []).append(o)
    if esc == 0:  # prédio: cabe num quadrado de 14,4 m (o pátio passa um pouco dos 4 ladrilhos), centrado
        c = [o.matrix_world @ Vector(q) for o in ms for q in o.bound_box]; a = [min(v[i] for v in c) for i in (0, 1)]; b = [max(v[i] for v in c) for i in (0, 1)]
        esc = 14.4 / max(b[0] - a[0], b[1] - a[1]); desl = (-(a[0] + b[0]) / 2, -(a[1] + b[1]) / 2, 0)
    prontos = []
    for g, l in grupos.items():
        t = Matrix.Scale(esc, 4) @ Matrix.Translation(-Vector(piv[g]) if g in piv else Vector(desl)); pecas = []
        for o in l:
            m = o.data.copy(); m.transform(t @ o.matrix_world); x = bpy.data.objects.new('x', m); bpy.context.collection.objects.link(x); pecas.append(x)
            if g == 'roda':  # a mesma roda serve dos dois lados
                m2 = m.copy(); m2.transform(Matrix.Scale(-1, 4, (1, 0, 0))); m2.flip_normals(); y = bpy.data.objects.new('y', m2); bpy.context.collection.objects.link(y); pecas.append(y)
        bpy.ops.object.select_all(action='DESELECT')
        for x in pecas: x.select_set(True)
        bpy.context.view_layer.objects.active = pecas[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = o.data.name = g; n = leve(o, orc[g], .05 if g != 'roda' else .03); prontos.append(o)
        print('PECA', nome, g, n, '->', len(o.data.polygons), [round(v, 2) for v in o.dimensions])
    for o in ms: bpy.data.objects.remove(o)
    for o in list(bpy.data.objects):
        if o not in prontos: bpy.data.objects.remove(o)
    # materiais repetidos (".001") viram um só; o prefixo hd_ avisa Kit.cs para manter o acabamento original
    uni = {}
    for o in prontos:
        for s in o.material_slots:
            b = s.material.name.split('.')[0]; uni.setdefault(b, s.material); s.material = uni[b]
    for b, m in uni.items(): m.name = 'time' if b == 'Vanguarda' and 'Cobre' not in uni or b == 'Cobre' else 'hd_' + b.replace(' ', '')
    for b, m in uni.items():
        if b == 'Vanguarda' and m.name != 'time': m.name = 'hd_Vanguarda'
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.gltf(filepath=f'{R}/Game/models/{nome}.glb', export_format='GLB', use_selection=True, export_animations=False, export_materials='EXPORT', export_yup=True)
    icone(nome, prontos, esc, piv, desl)

def icone(nome, ob, esc, piv, desl):
    pos = {g: (Vector(p) - Vector((0, 0, 0))) * esc for g, p in piv.items()}
    for o in ob:
        if o.name in pos: o.location = pos[o.name] + (Vector(desl) * esc if desl else Vector())
        if o.name == 'roda':
            for x in (-1.31, 1.31):
                for y in (-2.88, -1.26, 1.07, 2.74):
                    c = o.copy(); bpy.context.collection.objects.link(c); c.location = (x, y, .68)
            o.hide_render = True
    for m in bpy.data.materials:
        if m.name == 'time': next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.1, .45, .9, 1)
    bpy.context.view_layer.update(); c = [o.matrix_world @ Vector(q) for o in bpy.data.objects if o.type == 'MESH' and not o.hide_render for q in o.bound_box]
    a = Vector([min(v[i] for v in c) for i in range(3)]); b = Vector([max(v[i] for v in c) for i in range(3)]); s = bpy.context.scene
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 70; d = Vector((.72, -1, .62)).normalized(); cam.location = (a + b) / 2 + d * (b - a).length * 1.95; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); cam.data.clip_end = 500
    for e, r in ((4, (.7, .1, .6)), (1.5, (.9, 0, -1.2))):
        l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = e; l.rotation_euler = r; s.collection.objects.link(l)
    s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; next(n for n in s.world.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.55, .62, .72, 1)
    s.render.engine = 'CYCLES'; s.cycles.samples = 48; s.cycles.use_denoising = False; s.render.film_transparent = True; s.render.threads_mode = 'FIXED'; s.render.threads = 2
    s.render.resolution_x = s.render.resolution_y = 128; s.render.filepath = f'{R}/Game/ico/{nome}.png'; bpy.ops.render.render(write_still=True)
    if os.environ.get('PREVIA'): s.render.resolution_x = s.render.resolution_y = 512; s.render.filepath = f"{os.environ['PREVIA']}/{nome}.png"; bpy.ops.render.render(write_still=True)

for n in sys.argv[sys.argv.index('--') + 1:]: converter(n)
