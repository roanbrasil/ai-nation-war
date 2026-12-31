# Construções no acabamento da base Bastião (porcelana, deck escuro, frisos finos). A cor da nação fica só nos detalhes.
# blender -b --factory-startup -P Art/predios_hd.py -- [nomes...]
import sys, os
AQUI = os.path.dirname(os.path.abspath(__file__)); JOGO = os.path.join(os.path.dirname(AQUI), 'Game'); QUAIS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
sys.argv = ['x', '--', JOGO + '/models']; L = open(AQUI + '/modelos.py').read().split('\n')
exec('\n'.join(L[:next(i for i, l in enumerate(L) if l.startswith('import os'))]))
i = next(i for i, l in enumerate(L) if l.startswith('def sandbags')); exec('\n'.join(L[i:i + 1 + next(k for k, l in enumerate(L[i + 1:]) if l and not l.startswith((' ', '\t')))]))
# cor linear, metal, aspereza, emissão: os mesmos valores de Bastiao-B01
HD = dict(Porcelana=((.54, .57, .59), .15, .34, 0), Ceramica=((.205, .231, .26), .1, .55, 0), Deck=((.073, .096, .124), .3, .5, 0), Grafite=((.046, .071, .104), .45, .4, 0), Carbono=((.011, .015, .021), .3, .45, 0), Aco=((.29, .28, .245), .85, .32, 0), Ferro=((.104, .101, .092), .7, .45, 0), Optica=((.012, .068, .116), .7, .1, 0), Farol=((1, .355, .047), 0, .4, 3), Posicao=((.08, .58, 1), 0, .4, 2.4), Rubi=((.95, .02, .003), 0, .4, 3), Uranio=((.25, 1, .12), 0, .4, 2), Areia=((.36, .28, .17), 0, .9, 0), Oliva=((.13, .15, .075), .1, .65, 0), Sinal=((.78, .42, .03), .1, .45, 0), Solar=((.012, .03, .13), .6, .15, 0), Madeira=((.16, .095, .05), 0, .85, 0), Ouro=((.8, .5, .14), .85, .3, 0))
DE = dict(sov='Deck', wall='Ceramica', plate='Porcelana', white='Porcelana', dark='Carbono', glass='Optica', warm='Farol', luz='Posicao', red='Rubi', cyan='Posicao', uran='Uranio', tan='Areia', olive='Oliva', yellow='Sinal', solar='Solar', bark='Madeira', conc='Ceramica', gold='Ouro', graph='Carbono', rust='Ferro', orange='Sinal')
COL['time'] = (.1, .5, .9)
def M(n):
    n = DE.get(n, n)
    if n in MATS: return MATS[n]
    hd = n in HD; m = MATS[n] = bpy.data.materials.new('hd_' + n if hd else n); m.use_nodes = True; b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); c, me, r, e = HD[n] if hd else (COL.get(n, (.3, .3, .3)), .1, .5, 0)
    b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Metallic'].default_value = me; b.inputs['Roughness'].default_value = r
    if e: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = e
    return m
_put = P.put
def put(s, b, mat, p, r, bev, smooth):  # nas peças antigas, telhado inteiro na cor da nação vira grafite
    if mat == 'time' and b.verts:
        d = [max(v.co[i] for v in b.verts) - min(v.co[i] for v in b.verts) for i in range(3)]
        if sorted(d)[1] > 1.7: mat = 'Grafite'
    return _put(s, b, mat, p, r, bev, smooth)
P.put = put

def patio(b, w, d):  # piso chanfrado com juntas e balizas
    b.box((0, 0, .12), (w - .1, d - .1, .26), 'Deck', bev=.09); b.box((0, 0, .26), (w - .75, d - .75, .05), 'Ceramica', bev=.02)
    n = round(w / 1.5)
    for i in range(1, n): t = -w / 2 + i * w / n; b.box((t, 0, .287), (.035, d - .8, .012), 'Carbono', bev=0); b.box((0, t, .287), (w - .8, .035, .012), 'Carbono', bev=0)
    for q in (-1, 1):
        for r in (-1, 1): b.box((q * (w / 2 - .34), r * (d / 2 - .34), .3), (.42, .42, .16), 'Grafite', bev=.05); b.box((q * (w / 2 - .34), r * (d / 2 - .34), .4), (.16, .16, .06), 'Posicao', bev=0)
        b.box((0, q * (d / 2 - .2), .265), (w * .3, .06, .02), 'Farol', bev=0); b.box((q * (w / 2 - .2), 0, .265), (.06, d * .3, .02), 'time', bev=0)
def bloco(b, x, y, w, d, h, z=.28, passo=1.15, frente=True):  # volume de porcelana com juntas, rodapé e cobertura técnica
    b.box((x, y, z + h / 2), (w, d, h), 'Porcelana', bev=.09); b.box((x, y, z + .16), (w + .08, d + .08, .32), 'Grafite', bev=.04)
    for i in range(1, max(2, round(w / passo))): t = x - w / 2 + i * w / max(2, round(w / passo)); b.box((t, y, z + h * .5), (.03, d + .012, h * .86), 'Carbono', bev=0)
    for i in range(1, max(2, round(d / passo))): t = y - d / 2 + i * d / max(2, round(d / passo)); b.box((x, t, z + h * .5), (w + .012, .03, h * .86), 'Carbono', bev=0)
    T = z + h
    for q in (-1, 1): b.box((x + q * (w / 2 - .1), y, T + .08), (.22, d + .03, .2), 'Porcelana', bev=.03); b.box((x, y + q * (d / 2 - .1), T + .065), (w - .3, .2, .19), 'Porcelana', bev=0)
    b.box((x, y, T + .02), (w - .3, d - .3, .06), 'Grafite', bev=0); return T + .05
def tecnico(b, x, y, z, w, d, sem=1):  # máquinas de cobertura
    b.box((x - w * .22, y + d * .18, z + .2), (w * .34, d * .3, .4), 'Aco', bev=.05); b.cyl((x - w * .22, y + d * .18, z + .43), min(w, d) * .11, .06, 'Carbono', n=20); b.box((x + w * .24, y + d * .05, z + .05), (w * .3, d * .62, .1), 'Solar', bev=.02); b.box((x + w * .24, y + d * .05, z + .105), (.03, d * .62, .012), 'Aco', bev=0)
    b.box((x - w * .2, y - d * .22, z + .1), (w * .36, d * .22, .2), 'Carbono', bev=.03); [b.box((x - w * .2, y - d * .3 + k * d * .05, z + .22), (w * .32, .04, .04), 'Aco', bev=0) for k in range(4)]; b.rod((x + w * .02, y + d * .3, z), (x + w * .02, y + d * .3, z + .7), .05, 'Aco')
def vidros(b, x, y, z, w, h, n, face, luz='Farol'):  # fita de janelas; face: 0 frente, 1 direita, 2 fundo, 3 esquerda
    a = face * H; c, s = math.cos(a), math.sin(a)
    def q(u, v, e, m, g=0): b.box((x + u * c, y + u * s, z + v), (e[0], .07 + g, e[1]), m, (0, 0, a), 0)
    q(0, 0, (w, h), 'Carbono')
    for i in range(n): q(-w / 2 + (i + .5) * w / n, 0, (w / n * .82, h * .74), luz if (i * 7 + face) % 5 in (0, 2) else 'Optica', .03)
def porta(b, x, y, w, h, z=.28, cor='Posicao'):
    b.box((x, y, z + h / 2), (w, .14, h), 'Carbono', bev=.03); [b.box((x, y - .06, z + .22 + k * .34), (w * .9, .06, .27), 'Aco' if k % 3 == 2 else 'Ferro', bev=.015) for k in range(int((h - .1) / .34))]
    [b.box((x + s_ * (w / 2 + .1), y - .03, z + h / 2), (.16, .24, h + .1), 'Grafite', bev=.03) or b.box((x + s_ * (w / 2 + .1), y - .16, z + h / 2), (.05, .03, h * .8), cor, bev=0) for s_ in (-1, 1)]; b.box((x, y - .1, z + h + .12), (w + .5, .42, .22), 'Grafite', bev=.04); b.box((x, y - .32, z + h + .12), (w * .7, .02, .1), 'time', bev=0)
def caixote(b, x, y, z, m, a=0, k=1): b.box((x, y, z + .4 * k), (1.5 * k, .8 * k, .8 * k), m, (0, 0, a), .04); [b.box((x + t * k * math.cos(a), y + t * k * math.sin(a), z + .4 * k), (.05, .84 * k, .84 * k), 'Carbono', (0, 0, a), 0) for t in (-.5, 0, .5)]
def arbusto(b, x, y, z, r): [b.ball((x + rnd(r * .6), y + rnd(r * .6), z + r * .5), r * random.uniform(.5, .8), random.choice(['leaf', 'leaf2']), (1, 1, .8), 8) for _ in range(4)]

random.seed(31)
# Alojamento: módulos empilhados com terraço, janelas acesas e um jardim
b = P('base'); patio(b, 6, 6)
t = bloco(b, -.95, .75, 3.3, 3.7, 1.9); t2 = bloco(b, -1.15, 1.25, 2.9, 2.6, 1.55, t); tecnico(b, -1.15, 1.25, t2, 2.7, 2.4)
vidros(b, -.95, -1.13, 1.35, 2.7, .62, 5, 0); vidros(b, .73, .75, 1.35, 3.0, .62, 5, 1); vidros(b, -1.15, -.08, t + .85, 2.3, .6, 4, 0); vidros(b, .33, 1.25, t + .85, 2.0, .6, 4, 1); vidros(b, -2.63, .75, 1.35, 3, .62, 5, 3)
[b.rod((x, -.95, t), (x, -.95, t + .5), .02, 'Aco', n=5) for x in (-2.4, -1.6, -.8, 0, .55)]; b.rod((-2.45, -.95, t + .5), (.6, -.95, t + .5), .025, 'Aco', n=5); arbusto(b, -2.1, -.6, t, .28); arbusto(b, .2, -.6, t, .25)
t3 = bloco(b, 1.65, -1.2, 1.9, 2.3, 1.7); b.box((1.65, -1.2, t3 + .06), (1.3, 1.7, .1), 'Solar', bev=.02); vidros(b, 1.65, -2.38, 1.55, 1.3, .5, 3, 0); vidros(b, 2.63, -1.2, 1.2, 1.7, .6, 3, 1); porta(b, -.1, -1.16, .7, 1.25)
b.box((1.65, 1.9, .36), (1.7, 1.5, .2), 'Grafite', bev=.04); b.box((1.65, 1.9, .44), (1.45, 1.25, .1), 'earth', bev=0); [arbusto(b, 1.2 + q * .45, 1.6 + r * .6, .46, .3) for q in range(3) for r in range(2)]; b.box((-.95, -1.18, 2.02), (3.3, .05, .1), 'time', bev=0); b.rod((-2.3, 2.3, t2), (-2.3, 2.3, t2 + 1.3), .03, 'Aco', .015); b.ball((-2.3, 2.3, t2 + 1.33), .06, 'Rubi'); save('alojamento', b)
# Armazém: galpão em arco com portão, contêineres e guindaste
b = P('base'); patio(b, 6, 6); bloco(b, -.6, .7, 3.9, 4.0, 1.7)
for k in range(9): a = pi * k / 8; b.box((-.6 - 1.86 * math.cos(a), .7, 1.98 + 1.05 * math.sin(a)), (.8, 3.96, .1), 'Grafite' if k % 2 else 'Porcelana', (0, -(pi / 2 - a) * .9 if False else math.atan2(-1.05 * math.cos(a), 1.86 * math.sin(a) + 1e-6), 0), .02)
[b.box((-.6, y, 2.4), (3.3, .1, .9), 'Porcelana', bev=.03) for y in (-1.2, 2.6)]; b.box((-.6, -1.27, 2.55), (1.6, .05, .3), 'time', bev=0); porta(b, -.6, -1.36, 2.2, 1.55); caixote(b, 2.05, 1.7, .28, 'time', H); caixote(b, 2.05, .0, .28, 'Porcelana', H); caixote(b, 2.05, .85, 1.08, 'Sinal', H + .06); caixote(b, 1.9, -2.0, .28, 'Ferro', .15, .8)
b.box((2.05, 2.55, 1.9), (.24, .24, 3.3), 'Sinal', bev=.03); b.box((2.05, 1.0, 3.5), (.22, 3.3, .24), 'Sinal', bev=.03); b.rod((2.05, .3, 3.4), (2.05, .3, 2.2), .02, 'Carbono', n=4); b.box((2.05, .3, 2.1), (.4, .5, .16), 'Carbono', bev=.03); save('armazem', b)
# Plantação: canteiros cheios, estufa acesa, silo e irrigação
b = P('base'); b.box((0, 0, .07), (8.8, 8.8, .16), 'Deck', bev=.06); b.box((-.95, 0, .12), (6.5, 8.3, .14), 'earth', bev=.02)
for i in range(8):
    y = -3.65 + i * 1.04; b.box((-.95, y, .2), (6.2, .6, .16), 'earth', bev=.06); alto = i in (2, 3, 6, 7)
    for j in range(17):
        x = -3.9 + j * .37 + rnd(.05); h = random.uniform(.62, .85) if alto else random.uniform(.32, .45); m = 'leaf2' if alto and j % 3 else 'leaf'
        for k in range(3): b.box((x + rnd(.06), y + rnd(.1), .24 + h / 2), (.3 if not alto else .12, .08, h), m, (rnd(.35), rnd(.35), k * 1.05 + rnd(.4)), 0, .35)
        if alto and j % 2: b.ball((x, y, .28 + h), .07, 'Sinal', (1, 1, 1.7), 6)
for y in (-2.05, 2.1):
    [b.box((x, y, .85), (.12, .12, 1.5), 'Aco', bev=.02) for x in (-4.05, 2.15)]; b.box((-.95, y, 1.6), (6.4, .16, .12), 'Porcelana', bev=.03); [b.box((-3.6 + k * 1.05, y, 1.5), (.08, .08, .12), 'Posicao', bev=0) for k in range(6)]
b.box((3.35, 1.9, .3), (1.9, 4.3, .3), 'Grafite', bev=.05)
for k in range(7): a = pi * (k + .5) / 7; b.box((3.35 - .86 * math.cos(a), 1.9, .45 + 1.25 * math.sin(a)), (.5, 4.0, .05), 'Optica', (0, math.atan2(-1.25 * math.cos(a), .86 * math.sin(a)), 0), 0)
for y in (-.05, 1.25, 2.55, 3.85):
    for k in range(8): a, c = pi * k / 8, pi * (k + 1) / 8; b.rod((3.35 - .9 * math.cos(a), y, .45 + 1.3 * math.sin(a)), (3.35 - .9 * math.cos(c), y, .45 + 1.3 * math.sin(c)), .045, 'Porcelana', n=6)
b.box((3.35, 1.9, .5), (.12, 3.8, .06), 'Farol', bev=0); b.cyl((3.35, -1.6, 1.5), .78, 2.6, 'Porcelana', n=26, bev=.05); [b.ring((3.35, -1.6, z), .79, .03, 'Carbono', 26, 4) for z in (.9, 1.6, 2.3)]; b.cyl((3.35, -1.6, 3.05), .8, .55, 'Grafite', n=26, r2=.14); b.ring((3.35, -1.6, 2.72), .8, .05, 'time', 26, 4); bloco(b, 3.35, -3.4, 1.6, 1.3, 1.1, .15); vidros(b, 3.35, -4.07, .85, 1.0, .4, 3, 0); save('plantacao', b)
# Quartel: salão blindado, torre de vigia, pátio de treino
b = P('base'); patio(b, 9, 9); t = bloco(b, -1.5, 1.35, 5.4, 5.0, 2.5); tecnico(b, -2.2, 1.9, t, 3.4, 3.2); t2 = bloco(b, .1, 2.3, 1.9, 2.6, 1.0, t); vidros(b, .1, .98, t + .55, 1.4, .45, 3, 0); vidros(b, 1.07, 2.3, t + .55, 2.0, .45, 4, 1)
porta(b, -1.5, -1.24, 2.0, 1.75); [vidros(b, x, -1.17, 1.9, 1.05, .4, 2, 0, 'Posicao') for x in (-3.45, .45)]; vidros(b, 1.23, 1.35, 1.8, 4.0, .42, 6, 1); vidros(b, -4.23, 1.35, 1.8, 4.0, .42, 6, 3)
[b.box((x, -1.3, 1.45), (.34, .5, 2.5), 'Grafite', (-.1, 0, 0), .06) for x in (-4.05, -2.85, -.15, 1.05)]; b.box((-1.5, -1.2, 2.62), (5.4, .06, .12), 'time', bev=0)
b.box((3.2, 2.9, 2.3), (1.5, 1.5, 4.1), 'Ceramica', bev=.1, t=.8); b.box((3.2, 2.9, 4.6), (2.0, 2.0, .25), 'Grafite', bev=.06); b.box((3.2, 2.9, 5.1), (1.7, 1.7, .8), 'Optica', bev=.05, t=1.1); b.box((3.2, 2.9, 5.6), (2.2, 2.2, .2), 'Porcelana', bev=.06); [b.box((3.2, 2.9 + q * 1.0, 4.6), (1.5, .04, .08), 'Farol', bev=0) for q in (-1, 1)]; b.rod((3.2, 2.9, 5.7), (3.2, 2.9, 7.0), .04, 'Aco', .02); b.ball((3.2, 2.9, 7.02), .07, 'Rubi')
b.box((-1.3, -3.05, .3), (5.6, 1.7, .03), 'Areia', bev=0); [b.box((-3.7 + k * 1.2, -2.35, .8), (.12, .12, 1.0), 'Ferro', bev=0) or b.cyl((-3.7 + k * 1.2, -2.42, 1.35), .34, .06, 'Porcelana', (H, 0, 0), 20) or b.cyl((-3.7 + k * 1.2, -2.46, 1.35), .2, .04, 'Rubi', (H, 0, 0), 16) for k in range(5)]
[b.box((2.9, .9 - k * 1.0, .62), (1.6, .75, .66), m, (0, 0, .05 * k), .05) for k, m in enumerate(('Oliva', 'time', 'Oliva'))]; sandbags(b, 2.7, -3.1, 1.0, pi * .9, pi * 2.1); save('quartel', b)
# Torre: casamata com torreta blindada
b = P('base'); b.cyl((0, 0, .15), 1.42, .3, 'Deck', n=8, bev=.05); b.cyl((0, 0, .95), 1.2, 1.4, 'Porcelana', n=8, r2=.92, bev=.09); b.cyl((0, 0, 1.72), 1.08, .24, 'Grafite', n=8, bev=.05); [b.box((1.07 * math.cos(a), 1.07 * math.sin(a), .95), (.12, .5, .5), 'Carbono', (0, -.2, a), .02) or b.box((1.13 * math.cos(a), 1.13 * math.sin(a), 1.0), (.05, .32, .06), 'Posicao', (0, -.2, a), 0) for a in [pi / 8 + k * pi / 4 for k in range(0, 8, 2)]]; b.ring((0, 0, 1.86), .98, .035, 'time', 8, 4)
g = P('arma'); g.cyl((0, 0, .12), .62, .26, 'Carbono', n=24); g.box((0, .1, .55), (1.15, 1.35, .62), 'Porcelana', bev=.12, t=.74); g.box((0, -.5, .52), (.9, .3, .5), 'Grafite', bev=.06, t=.8); [g.rod((.24 * s_, -.55, .56), (.24 * s_, -1.95, .6), .075, 'Ferro', .06, 14) or g.rod((.24 * s_, -1.8, .597), (.24 * s_, -2.05, .603), .1, 'Carbono', .1, 14) or g.box((.62 * s_, .15, .5), (.1, .8, .36), 'time', (0, .2 * s_, 0), .03) for s_ in (-1, 1)]; g.cyl((.0, .25, .95), .2, .18, 'Grafite', n=16); g.box((0, .06, .96), (.24, .08, .08), 'Posicao', bev=0); g.box((0, .85, .5), (.8, .3, .4), 'Aco', bev=.05); save('torre', b, g)
NOVOS = set(FILES)
# as demais construções mantêm a forma e recebem o mesmo acabamento
a = next(i for i, l in enumerate(L) if l.startswith('# ---------- construções novas')); z = next(i for i, l in enumerate(L) if l.startswith('# ---------- natureza'))
_save = save
def save(f, *ps):
    if f in NOVOS or f in ('fabrica', 'andaime'): [p.b.free() for p in ps]; return
    _save(f, *ps)
exec('\n'.join(L[a:z]))

src = open(AQUI + '/modelos_hd.py').read(); exec('R=%r\n' % os.path.dirname(JOGO) + src[src.index('def icone('):src.index('\nfor n in sys.argv')])
import json
POS = json.load(open(JOGO + '/ico/pose.json')); todos = [o for v in FILES.values() for o in v]
for f, obs in FILES.items():
    if QUAIS and f not in QUAIS: continue
    for o in todos: o.hide_render = True
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True); o.location = (0, 0, 0)
    bpy.ops.export_scene.gltf(filepath=f'{JOGO}/models/{f}.glb', use_selection=True, export_apply=True, export_vertex_color='NONE', export_texcoords=False, export_animations=False, export_yup=True)
    extra = []
    for o in obs:
        o.hide_render = False; l = POS.get(f, {}).get(o.name.split('.')[0])
        if l: o.location = l[0][:3]
    antes = set(bpy.data.objects); icone(f, obs, 1, {}, None)
    for o in set(bpy.data.objects) - antes: bpy.data.objects.remove(o)
    print('PREDIO', f, sum(len(o.data.polygons) for o in obs), flush=True)
