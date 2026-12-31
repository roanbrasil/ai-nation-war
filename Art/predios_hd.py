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
# ---------- indústria, ciência e energia no mesmo acabamento ----------
def tanque(b, x, y, r, h, cor='Porcelana'): b.cyl((x, y, .28 + h / 2), r, h, cor, n=26, bev=.05); b.cyl((x, y, .36), r + .07, .2, 'Grafite', n=26); b.cyl((x, y, .3 + h), r * .8, .12, 'Grafite', n=22, r2=r * .55); [b.ring((x, y, .28 + h * q), r + .01, .03, 'Carbono', 26, 4) for q in (.35, .65)]; b.box((x, y - r - .02, .28 + h * .5), (.09, .05, h * .6), 'Posicao', bev=0)
def tubo(b, *pts, r=.12, m='Aco'): [b.rod(p, q, r, m, n=9) for p, q in zip(pts, pts[1:])]; [b.ball(p, r * 1.25, 'Grafite', seg=8) for p in pts]
def braco(b, x, y, a, k=1):  # braço robótico
    c, s = math.cos(a), math.sin(a); p = lambda u, z: (x + u * c * k, y + u * s * k, .28 + z * k)
    b.cyl((x, y, .28 + .15 * k), .36 * k, .3 * k, 'Grafite', n=18, bev=.03); b.ball(p(0, .45), .24 * k, 'Sinal', seg=12); b.rod(p(0, .45), p(-.35, 1.5), .13 * k, 'Sinal', .1 * k, 10); b.ball(p(-.35, 1.5), .17 * k, 'Carbono', seg=10); b.rod(p(-.35, 1.5), p(.75, 1.85), .1 * k, 'Sinal', .07 * k, 10); b.ball(p(.75, 1.85), .12 * k, 'Carbono', seg=10); b.rod(p(.75, 1.85), p(.95, 1.25), .05 * k, 'Aco', n=8); b.ball(p(.95, 1.2), .08 * k, 'Posicao', seg=8)
# Robótica: salão com vitrine, linha de montagem ao ar livre e braços
random.seed(41); b = P('base'); patio(b, 9, 9); t = bloco(b, -1.1, 1.5, 6.2, 4.9, 2.6); t2 = bloco(b, -2.2, 2.0, 3.4, 3.2, 1.2, t); tecnico(b, -2.2, 2.0, t2, 3.0, 2.8); tecnico(b, .75, 1.6, t, 1.9, 3.6)
vidros(b, -2.2, .37, t + .62, 2.8, .6, 4, 0, 'Posicao'); vidros(b, 2.03, 1.5, 1.75, 4.0, .6, 6, 1); vidros(b, -4.23, 1.5, 1.75, 4.0, .6, 6, 3); porta(b, .7, -.98, 2.0, 1.9); b.box((-2.5, -.98, 1.45), (2.9, .12, 1.7), 'Carbono', bev=.03); b.box((-2.5, -1.04, 1.45), (2.7, .06, 1.5), 'Optica', bev=0); [b.box((-3.4 + k * .9, -1.09, 1.2), (.34, .04, .9), 'Posicao', bev=0) for k in range(3)]; b.box((-1.1, -.98, 2.72), (6.2, .06, .13), 'time', bev=0)
b.box((-.6, -3.0, .42), (6.6, 1.2, .28), 'Grafite', bev=.04); b.box((-.6, -3.0, .58), (6.4, .8, .06), 'Carbono', bev=0); [b.box((-.6, -3.0 + q * .5, .6), (6.4, .06, .05), 'Posicao', bev=0) for q in (-1, 1)]
for k in range(3): x = -2.8 + k * 2.0; b.box((x, -3.0, .95), (.55, .4, .6), 'Porcelana', bev=.08); b.ball((x, -3.0, 1.42), .2, 'Porcelana', seg=12); b.box((x, -3.19, 1.42), (.22, .05, .07), 'Posicao', bev=0)
g = P('gira'); braco(g, 0, 0, -H); [caixote(b, 3.3, 3.2 - k * 1.3, .28, m) for k, m in enumerate(('Porcelana', 'time', 'Ceramica'))]; save('robotica', b, g)  # o jogo monta três braços: BRACOS em Visao.cs
# Porto: cais de concreto, píeres iluminados e pórtico de contêineres
random.seed(42); b = P('base'); b.box((0, 1.3, .1), (8.9, 6.2, .5), 'Deck', bev=.08); b.box((0, 1.3, .36), (8.3, 5.6, .05), 'Ceramica', bev=0); [b.box((0, 1.3 + q * 3.02, .33), (8.2, .07, .05), 'Posicao', bev=0) for q in (-1, 1)]
for x in (-3.2, 3.2):
    b.box((x, -3.0, .12), (1.9, 3.0, .3), 'Grafite', bev=.05); b.box((x, -3.0, .28), (1.6, 2.8, .04), 'Ceramica', bev=0); [b.cyl((x + q * .8, -2.0 - i * 1.15, -.5), .17, 1.5, 'Aco', n=12) for q in (-1, 1) for i in range(3)]; [b.box((x + q * .9, -3.0, .3), (.06, 2.7, .05), 'Farol', bev=0) for q in (-1, 1)]; [b.cyl((x + q * .65, -4.2, .42), .1, .26, 'Sinal', n=10) for q in (-1, 1)]
t = bloco(b, -2.2, 2.4, 4.0, 3.2, 2.0, .36); tecnico(b, -2.2, 2.4, t, 3.6, 2.8); porta(b, -2.2, .76, 2.0, 1.6, .36); vidros(b, -.18, 2.4, 1.6, 2.6, .5, 4, 1); vidros(b, -4.22, 2.4, 1.6, 2.6, .5, 4, 3); b.cyl((-3.4, 3.2, t + .9), .5, 1.8, 'Porcelana', n=20, r2=.42); b.cyl((-3.4, 3.2, t + 2.1), .7, .6, 'Optica', n=20, r2=.8); b.cyl((-3.4, 3.2, t + 2.46), .86, .14, 'Grafite', n=20); b.ball((-3.4, 3.2, t + 2.65), .13, 'Rubi', seg=8)
for x in (1.0, 3.9):
    for y in (3.6, -.9): b.box((x, y, 2.3), (.26, .26, 4.0), 'Sinal', bev=.04)
    b.box((x, 1.35, 4.35), (.26, 4.8, .3), 'Sinal', bev=.04)
for q in (-.35, .35): b.box((2.45 + q, -.5, 4.62), (.18, 8.0, .26), 'Porcelana', bev=.03)
g = P('gira'); g.box((0, 0, 0), (.9, .8, .4), 'Grafite', bev=.05); g.box((0, -.42, 0), (.3, .04, .1), 'Farol', bev=0); [g.rod((q, 0, -.15), (q, 0, -1.75), .02, 'Carbono', n=4) for q in (-.3, .3)]; caixote(g, 0, 0, -2.55, 'time'); [caixote(b, 2.45, 3.0 - i * 1.1, .38 + z * .8, m) for i, z, m in ((0, 0, 'Oliva'), (1, 0, 'Porcelana'), (2, 0, 'Sinal'), (0, 1, 'time'), (1, 1, 'Ceramica'))]; save('porto', b, g)
# Usina nuclear: reator de fusão com anéis magnéticos e torres de resfriamento baixas
random.seed(43); b = P('base'); patio(b, 12, 12)
def torre(x, y, R, h):
    prof = [R * (.66 + .34 * ((i / 10 - .7) / .7) ** 2) for i in range(11)]
    for i in range(10): b.cyl((x, y, .28 + (i + .5) * h / 10), prof[i], h / 10, 'Porcelana' if i % 5 else 'Grafite', n=36, r2=prof[i + 1], bev=0)
    b.cyl((x, y, .3 + h), prof[10] * .86, .06, 'Carbono', n=36, bev=0); b.ring((x, y, .3 + h), prof[10] * .95, .1, 'Grafite', 36, 6); b.ring((x, y, .42 + h), prof[10] * .95, .04, 'Rubi', 36, 4)
    for k in range(12): a = k * pi / 6; [b.rod((x + (prof[i] + .03) * math.cos(a), y + (prof[i] + .03) * math.sin(a), .28 + i * h / 10), (x + (prof[i + 1] + .03) * math.cos(a), y + (prof[i + 1] + .03) * math.sin(a), .28 + (i + 1) * h / 10), .05, 'Ceramica', n=4) for i in range(0, 10)]
torre(-3.4, 3.2, 2.1, 6.2); torre(1.2, 3.6, 2.1, 6.2)
b.cyl((-2.2, -2.3, .55), 3.0, .6, 'Grafite', n=40, bev=.08); b.ring((-2.2, -2.3, .88), 2.85, .06, 'Uranio', 48, 4); b.ball((-2.2, -2.3, 2.3), 1.35, 'Uranio', seg=24)
for k in range(8): a = k * pi / 4 + pi / 8; c, s = math.cos(a), math.sin(a); pts = [(-2.2 + c * (1.65 + .75 * math.cos(u)), -2.3 + s * (1.65 + .75 * math.cos(u)), 2.3 + 1.65 * math.sin(u)) for u in [-1.35 + i * .45 for i in range(7)]]; [b.rod(p, q, .19, 'Porcelana', n=8) for p, q in zip(pts, pts[1:])]
b.ring((-2.2, -2.3, 2.3), 2.42, .16, 'Grafite', 44, 6); b.ring((-2.2, -2.3, 4.0), .95, .15, 'Porcelana', 30, 6); b.cyl((-2.2, -2.3, 4.15), .7, .3, 'Grafite', n=24)
t = bloco(b, 3.6, -2.6, 3.6, 4.6, 2.2); tecnico(b, 3.6, -2.6, t, 3.2, 4.0); porta(b, 3.6, -4.94, 1.5, 1.6); vidros(b, 1.78, -2.6, 1.7, 3.6, .5, 6, 3, 'Uranio'); vidros(b, 5.43, -2.6, 1.7, 3.6, .5, 6, 1); b.box((3.6, -4.94, 2.35), (3.6, .05, .12), 'time', bev=0); tubo(b, (.7, -2.3, 1.2), (1.8, -2.3, 1.2), r=.22); tubo(b, (-3.2, .4, .8), (-3.3, 1.5, .8), r=.25); tubo(b, (3.4, -.2, .8), (3.4, 2.9, .8), (2.9, 3.4, .8), r=.2); tanque(b, 4.6, 1.9, .75, 2.0); tanque(b, 4.6, 4.2, .75, 2.0); save('nuclear', b)
# Laboratório: cúpula com nervuras e anexos
random.seed(44); b = P('base'); patio(b, 9, 9); b.cyl((-.9, .9, 1.2), 3.05, 1.9, 'Porcelana', n=44, bev=.08); b.cyl((-.9, .9, .42), 3.14, .3, 'Grafite', n=44); b.ring((-.9, .9, 2.2), 3.0, .13, 'Grafite', 48, 6); b.ring((-.9, .9, 2.08), 3.08, .04, 'Posicao', 48, 4); b.ball((-.9, .9, 2.15), 2.75, 'Optica', (1, 1, .72), 36)
for k in range(8): a = k * pi / 8; pts = [(-.9 + 2.8 * math.cos(u) * math.cos(a), .9 + 2.8 * math.cos(u) * math.sin(a), 2.15 + 2.03 * math.sin(u)) for u in [i * pi / 14 for i in range(15)]]; [b.rod(p, q, .055, 'Porcelana', n=5) for p, q in zip(pts, pts[1:])]
b.ring((-.9, .9, 3.4), 2.22, .06, 'Farol', 40, 4); b.cyl((-.9, .9, 4.2), .55, .22, 'Grafite', n=20); b.rod((-.9, .9, 4.2), (-.9, .9, 5.3), .04, 'Aco', n=5); b.ball((-.9, .9, 5.3), .1, 'Rubi', seg=8)
for k in range(14):
    a = k * 2 * pi / 14
    if abs(math.sin(a) + 1) > .15: b.box((-.9 + 3.06 * math.cos(a), .9 + 3.06 * math.sin(a), 1.35), (.08, .75, .5), 'Farol' if k % 3 else 'Optica', (0, 0, a), 0)
t = bloco(b, -.9, -2.3, 2.2, 1.3, 1.5); porta(b, -.9, -3.0, 1.2, 1.25, cor='Posicao'); t = bloco(b, 3.1, 2.5, 1.9, 3.2, 1.8); tecnico(b, 3.1, 2.5, t, 1.7, 2.8); vidros(b, 3.1, .88, 1.4, 1.4, .5, 3, 0); vidros(b, 4.07, 2.5, 1.4, 2.6, .5, 4, 1)
for k in range(3): y = -.5 - k * 1.15; b.cyl((3.1, y, 1.2), .42, 1.8, 'Optica', n=20); b.cyl((3.1, y, .45), .5, .4, 'Grafite', n=20); b.cyl((3.1, y, 2.15), .5, .25, 'Porcelana', n=20); b.cyl((3.1, y, 1.2), .2, 1.6, 'Uranio' if k == 1 else 'Posicao', n=10); [b.rod((3.1 + .46 * math.cos(a), y + .46 * math.sin(a), .5), (3.1 + .46 * math.cos(a), y + .46 * math.sin(a), 2.1), .03, 'Aco', n=4) for a in (.8, 2.4, 4.0, 5.5)]
b.box((-.9, -2.98, 1.86), (2.2, .05, .1), 'time', bev=0); save('laboratorio', b)
# Termelétrica: bloco de turbinas, dissipadores e chaminés com filtro
random.seed(45); b = P('base'); patio(b, 9, 9); t = bloco(b, -1.6, 1.3, 4.9, 5.2, 2.5); [b.box((-1.6, -.6 + k * .55, t + .4), (4.0, .14, .8), 'Aco' if k % 2 else 'Grafite', bev=.02) for k in range(8)]; b.box((-1.6, 1.3, t + .84), (4.2, 4.2, .1), 'Porcelana', bev=.03); [b.cyl((-1.6 + q, 1.3 + r, t + .93), .78, .12, 'Carbono', n=26) or b.ring((-1.6 + q, 1.3 + r, t + .97), .8, .05, 'Porcelana', 26, 4) for q in (-1, 1) for r in (-1, 1)]
b.box((-1.6, -1.34, 1.5), (4.1, .1, 1.1), 'Carbono', bev=.02); [b.box((-3.3 + k * .57, -1.4, 1.5), (.4, .06, .9), 'Farol', bev=0) for k in range(7)]; b.box((-1.6, -1.34, 2.55), (4.9, .05, .12), 'time', bev=0)
for y in (2.8, .5):
    b.cyl((3.1, y, .8), .95, 1.0, 'Grafite', n=8, bev=.06); b.cyl((3.1, y, 3.9), .56, 5.4, 'Porcelana', n=24, r2=.44); [b.cyl((3.1, y, z), .64, .26, 'Grafite', n=24) for z in (2.4, 4.4, 6.5)]; b.ring((3.1, y, 6.7), .47, .05, 'Rubi', 24, 4); b.box((3.1, y - .56, 3.4), (.09, .05, 1.5), 'Farol', bev=0); tubo(b, (.8, y, 1.9), (2.6, y, 1.9), r=.26)
[tanque(b, -3.3 + k * 1.9, -3.1, .72, 1.5) for k in range(3)]; tubo(b, (-3.3, -2.3, .6), (.5, -2.3, .6), r=.1); caixote(b, 3.1, -2.6, .28, 'Sinal'); save('termica', b)
# Refinaria de grafeno: colunas, trocadores e forno
random.seed(46); b = P('base'); patio(b, 9, 9); t = bloco(b, -2.2, 1.8, 3.7, 4.0, 2.2); tecnico(b, -2.2, 1.8, t, 3.4, 3.6); porta(b, -2.2, -.24, 1.7, 1.6); vidros(b, -.33, 1.8, 1.7, 3.2, .5, 5, 1); vidros(b, -4.07, 1.8, 1.7, 3.2, .5, 5, 3); b.box((-2.2, -.24, 2.33), (3.7, .05, .12), 'time', bev=0)
for x, y, h, r in ((1.4, 3.0, 5.0, .55), (3.2, 2.9, 4.0, .62), (2.3, 1.1, 6.0, .5)):
    b.cyl((x, y, .5), r + .25, .5, 'Grafite', n=8, bev=.05); b.cyl((x, y, .28 + h / 2), r, h, 'Porcelana', n=24); b.ball((x, y, .28 + h), r, 'Porcelana', (1, 1, .6), 20); n = int(h / 1.1)
    for i in range(1, n + 1): b.ring((x, y, .28 + i * h / (n + .6)), r + .2, .05, 'Aco', 26, 4); b.ring((x, y, .2 + i * h / (n + .6)), r + .02, .04, 'Posicao' if i % 2 else 'Carbono', 24, 4)
    b.rod((x + r + .16, y, .4), (x + r + .16, y, h), .035, 'Aco', n=4)
tubo(b, (1.4, 3.0, 3.6), (3.2, 2.9, 3.6)); tubo(b, (2.3, 1.1, 4.6), (1.4, 3.0, 4.6)); tubo(b, (-.4, .8, 1.2), (1.7, .8, 1.2), (2.3, 1.1, 1.2), r=.15); [tanque(b, -3.3 + k * 1.75, -2.9, .66, 1.4) for k in range(3)]
b.box((2.6, -2.3, .75), (2.6, 2.4, .9), 'Grafite', bev=.08); [b.box((2.6, -3.0 + k * .7, 1.3), (2.1, .4, .25), 'Carbono', bev=.03) or b.box((2.6, -3.0 + k * .7, 1.44), (1.9, .12, .04), 'Posicao', bev=0) for k in range(3)]; b.box((2.6, -3.52, .75), (1.7, .06, .4), 'Farol', bev=0); save('refinaria', b)
# Base aérea: hangares em arco, pista iluminada, heliponto e torre
random.seed(47); b = P('base'); patio(b, 12, 12); b.box((0, -3.9, .3), (11.0, 2.7, .04), 'Carbono', bev=0); [b.box((-4.5 + k * 1.5, -3.9, .33), (.8, .13, .02), 'Porcelana', bev=0) for k in range(7)]; [b.box((-5.0 + k * 1.25, -3.9 + q * 1.25, .35), (.16, .16, .1), 'Posicao' if q > 0 else 'Farol', bev=0) for k in range(9) for q in (-1, 1)]
for x in (-3.7, .1):
    [b.box((x - 1.62 * math.cos(a), 2.8, .9 + 1.75 * math.sin(a)), (.62 if 0 < k < 9 else .3, 4.6, .14), 'Porcelana' if k % 3 else 'Grafite', (0, math.atan2(-1.75 * math.cos(a), 1.62 * math.sin(a)), 0), .02) for k, a in enumerate([pi * i / 9 for i in range(10)])]
    [b.box((x + q * 1.66, 2.8, .6), (.18, 4.6, .7), 'Grafite', bev=.03) for q in (-1, 1)]; b.cyl((x, 5.0, .9), 1.5, .1, 'Ceramica', (H, 0, 0), 28); b.box((x, .75, 1.1), (3.0, .08, 1.6), 'Carbono', bev=.02); [b.box((x - 1.1 + k * .55, .69, 1.0), (.48, .05, 1.35), 'Aco' if k % 2 else 'Ferro', bev=.01) for k in range(5)]; b.box((x, .66, 1.95), (2.7, .06, .09), 'Posicao', bev=0); b.box((x, 2.8, 2.72), (.3, 4.0, .08), 'time', bev=0)
b.cyl((-3.6, -1.2, .32), 1.45, .08, 'Grafite', n=36); b.ring((-3.6, -1.2, .37), 1.25, .05, 'Farol', 36, 4); [b.box((-3.6 + q * .4, -1.2, .38), (.16, 1.1, .02), 'Porcelana', bev=0) for q in (-1, 1)]; b.box((-3.6, -1.2, .38), (.8, .16, .02), 'Porcelana', bev=0)
b.cyl((4.3, 3.6, 2.5), .75, 4.5, 'Porcelana', n=8, r2=.6, bev=.05); [b.ring((4.3, 3.6, z), .74, .05, 'Grafite', 8, 4) for z in (1.6, 3.0)]; b.cyl((4.3, 3.6, 5.2), 1.0, 1.0, 'Optica', n=8, r2=1.35, bev=.03); b.cyl((4.3, 3.6, 5.8), 1.5, .2, 'Porcelana', n=8, bev=.04); b.cyl((4.3, 3.6, 4.65), 1.1, .16, 'Grafite', n=8); b.rod((4.3, 3.6, 5.9), (4.3, 3.6, 7.1), .05, 'Aco', .02, 6); b.ball((4.3, 3.6, 7.1), .12, 'Rubi', seg=8); [tanque(b, 3.4 + k * 1.5, .4, .6, 1.2) for k in range(2)]; save('aeroporto', b)
# Fábrica de chips: sala limpa, resfriadores e fibras de luz
random.seed(48); b = P('base'); patio(b, 9, 9); t = bloco(b, -.3, .9, 7.4, 5.6, 2.3); b.box((-.3, .9, t + .12), (6.4, 4.6, .3), 'Carbono', bev=.04)
for i in range(5):
    for j in range(3): x, y = -2.8 + i * 1.25, -.5 + j * 1.4; b.box((x, y, t + .38), (1.0, 1.1, .28), 'Grafite', bev=.04); b.box((x, y, t + .54), (.62, .7, .05), 'Posicao' if (i + j) % 3 else 'Porcelana', bev=.01); [b.box((x + q * .52, y, t + .3), (.06, .9, .05), 'Ouro', bev=0) for q in (-1, 1)]
b.box((-.3, -1.94, 1.55), (7.0, .1, 1.2), 'Carbono', bev=.02); b.box((-.3, -2.0, 1.55), (6.8, .06, 1.0), 'Optica', bev=0); [b.box((-3.3 + k * .75, -2.04, 1.4), (.08, .04, .8), 'Posicao', bev=0) for k in range(9)]; b.box((-.3, -1.94, 2.4), (7.4, .05, .13), 'time', bev=0); vidros(b, 3.43, .9, 1.55, 4.6, .6, 7, 1, 'Posicao'); vidros(b, -4.03, .9, 1.55, 4.6, .6, 7, 3, 'Posicao'); t = bloco(b, 2.6, -2.7, 1.9, 1.4, 1.5); porta(b, 2.6, -3.46, 1.1, 1.2); [tanque(b, -3.4 + k * 1.5, -3.2, .5, 1.3) for k in range(3)]; tubo(b, (-3.4, -2.5, .5), (.6, -2.5, .5), r=.08, m='Ouro'); save('chips', b)
# ---------- as mesmas seis construções nas outras eras (a do Grafeno é a de cima) ----------
# _e0 Sobrevivência: lona, madeira e chapa | _e1 Indústria: tijolo, concreto e chaminés | _e3 Nuclear: mais alto, com luzes e reator
HD.update(Lona=((.40, .33, .20), 0, .9, 0), Chapa=((.23, .235, .225), .55, .5, 0), Ferrugem=((.23, .085, .03), .35, .75, 0), Tijolo=((.27, .085, .045), 0, .85, 0), Concreto=((.30, .285, .255), 0, .8, 0), Telha=((.085, .09, .095), .4, .55, 0), Terra=((.17, .115, .068), 0, .95, 0), Plasma=((.42, .16, 1), 0, .4, 3))
def prisma(b, pts, y0, y1, m):  # contorno (x, z) estendido de y0 a y1
    bm = bmesh.new(); A = [bm.verts.new((x, y0, z)) for x, z in pts]; B = [bm.verts.new((x, y1, z)) for x, z in pts]; n = len(pts); bm.faces.new(A); bm.faces.new(B[::-1]); [bm.faces.new((A[i], B[i], B[(i + 1) % n], A[(i + 1) % n])) for i in range(n)]; b.put(bm, m, (0, 0, 0), (0, 0, 0), 0, False)
def chao0(b, w, d):  # terra batida com tábuas e estacas
    b.box((0, 0, .08), (w - .2, d - .2, .2), 'Terra', bev=.08); [b.box((rnd(w * .32), rnd(d * .32), .19), (random.uniform(1.0, 1.9), .3, .05), 'Madeira', (0, 0, rnd(.5) + (H if k % 2 else 0)), 0) for k in range(int(w))]
    for q in (-1, 1):
        for r in (-1, 1): b.rod((q * (w / 2 - .3), r * (d / 2 - .3), .1), (q * (w / 2 - .3), r * (d / 2 - .3), 1.1), .07, 'Madeira', n=6); b.box((q * (w / 2 - .3), r * (d / 2 - .3), .95), (.17, .17, .16), 'time', bev=0)
def tenda(b, x, y, w, d, h, z=.18, m='Lona', aba=.55):  # barraca de lona com cumeeira ao longo de y
    prisma(b, [(x - w / 2, z), (x - w / 2, z + aba), (x, z + h), (x + w / 2, z + aba), (x + w / 2, z)], y - d / 2, y + d / 2, m); L_ = math.hypot(w / 2, h - aba); a = math.atan2(h - aba, w / 2)
    for q in (-1, 1): b.box((x + q * w * .26, y, z + aba + (h - aba) * .48 + .05), (L_ * 1.1, d + .3, .05), m, (0, q * a, 0), 0); [b.box((x + q * w * .26, y + t * d, z + aba + (h - aba) * .48 + .085), (L_ * 1.1, .05, .03), 'Terra', (0, q * a, 0), 0) for t in (-.3, 0, .3)]; [b.rod((x + q * w / 2, y + t * d / 2, z + aba), (x + q * (w / 2 + .45), y + t * (d / 2 + .1), z), .02, 'Madeira', n=4) for t in (-1, 1)]
    b.box((x, y - d / 2 - .02, z + h * .36), (w * .3, .05, h * .7), 'Carbono', bev=0); b.box((x, y - d / 2 - .05, z + h * .2), (w * .1, .03, h * .3), 'Farol', bev=0); b.rod((x, y - d / 2 - .2, z + h + .05), (x, y + d / 2 + .2, z + h + .05), .045, 'Madeira', n=5)
def barraco(b, x, y, w, d, h, z=.18, inc=.12, faixa=True):  # chapas ondulada e enferrujada em armação de madeira
    b.box((x, y, z + h / 2), (w, d, h), 'Chapa', bev=0); nx, ny = int(w / .22), int(d / .22)
    for q in (-1, 1): [b.box((x - w / 2 + (i + .5) * w / nx, y + q * d / 2, z + h / 2), (.07, .06, h), 'Ferrugem' if (i // 4 + q) % 3 == 0 else 'Chapa', bev=0) for i in range(nx)]; [b.box((x + q * w / 2, y - d / 2 + (i + .5) * d / ny, z + h / 2), (.06, .07, h), 'Ferrugem' if (i // 5 + q) % 3 == 1 else 'Chapa', bev=0) for i in range(ny)]
    [b.box((x + q * w / 2, y + r * d / 2, z + h / 2 + .06), (.15, .15, h + .12), 'Madeira', bev=0) for q in (-1, 1) for r in (-1, 1)]; T = z + h + .12; n = max(3, int(w / .62))
    for i in range(n): b.box((x - w / 2 + (i + .5) * w / n, y, T + .03 * (i % 2)), (w / n + .05, d + .5, .05), ('Ferrugem', 'Chapa', 'Chapa', 'Madeira')[(i * 3 + int(w * 7)) % 4], (inc, 0, 0), 0)
    [b.box((x + rnd(w * .35), y + rnd(d * .3), T + .13), (.34, .34, .14), 'Carbono', (inc, 0, rnd(1)), .05) for _ in range(3)]
    if faixa: b.box((x, y - d / 2 - .07, z + h * .82), (w * .7, .04, .24), 'time', (0, 0, 0), 0)
    return T
def vao(b, x, y, w, h, z=.18): b.box((x, y, z + h / 2), (w, .14, h), 'Carbono', bev=0); [b.box((x + q * w / 2, y - .03, z + h / 2), (.12, .2, h + .1), 'Madeira', bev=0) for q in (-1, 1)]; b.box((x, y - .03, z + h + .05), (w + .3, .22, .13), 'Madeira', bev=0); b.box((x, y - .08, z + h * .72), (w * .5, .03, .14), 'Farol', bev=0)
def tambor(b, x, y, z=.18, m='Ferrugem'): b.cyl((x, y, z + .36), .25, .72, m, n=12, bev=0); [b.ring((x, y, z + t), .255, .025, 'Carbono', 12, 4) for t in (.2, .5)]
def lenha(b, x, y, a=0): [b.rod((x - .6 * math.cos(a) + t * .2 * -math.sin(a), y - .6 * math.sin(a) + t * .2 * math.cos(a), .28 + k * .18), (x + .6 * math.cos(a) + t * .2 * -math.sin(a), y + .6 * math.sin(a) + t * .2 * math.cos(a), .28 + k * .18), .1, 'Madeira', n=7) for k in range(3) for t in [i - (2 - k) / 2 for i in range(3 - k)]]
def mirante(b, x, y, h, l=1.5):  # torre de vigia de troncos
    for q in (-1, 1):
        for r in (-1, 1): b.rod((x + q * l * .6, y + r * l * .6, .1), (x + q * l * .42, y + r * l * .42, h + 1.3), .08, 'Madeira', n=6)
        b.rod((x + q * l * .57, y - l * .57, .5), (x + q * l * .45, y + l * .45, h * .9), .045, 'Madeira', n=5); b.rod((x - l * .57, y + q * l * .57, .5), (x + l * .45, y + q * l * .45, h * .9), .045, 'Madeira', n=5)
        b.box((x + q * l * .5, y, h + .35), (.07, l * 1.05, .5), 'Chapa', bev=0); b.box((x, y + q * l * .5, h + .35), (l * 1.05, .07, .5), 'Ferrugem' if q < 0 else 'Chapa', bev=0)
    b.box((x, y, h), (l * 1.15, l * 1.15, .12), 'Madeira', bev=0); b.box((x, y, h + 1.42), (l * 1.35, l * 1.35, .1), 'Lona', bev=.03); b.box((x, y - l * .56, h + .35), (l * .5, .04, .34), 'time', bev=0); b.ball((x, y - l * .3, h + 1.2), .1, 'Farol', seg=8)
# indústria
def laje(b, w, d):  # concreto com juntas e faixa de segurança
    b.box((0, 0, .12), (w - .1, d - .1, .28), 'Concreto', bev=.05); b.box((0, 0, .25), (w - .7, d - .7, .06), 'Telha', bev=0); n = round(w / 3) + 1
    for i in range(1, n): t = -w / 2 + i * w / n; b.box((t, 0, .283), (.05, d - .8, .01), 'Concreto', bev=0); b.box((0, t, .283), (w - .8, .05, .01), 'Concreto', bev=0)
    for q in (-1, 1): [b.box((-w / 2 + .5 + (i + .5) * (w - 1) / 12, q * (d / 2 - .22), .27), ((w - 1) / 24, .12, .02), 'Sinal', bev=0) for i in range(12)]; [b.box((q * (w / 2 - .22), r * (d / 2 - .22), .42), (.24, .24, .4), 'Sinal', bev=.03) for r in (-1, 1)]
def oficina(b, x, y, w, d, h, z=.28, andares=1, m='Tijolo'):  # alvenaria com pilares e cornija de concreto
    b.box((x, y, z + h / 2), (w, d, h), m, bev=0); b.box((x, y, z + .2), (w + .14, d + .14, .4), 'Concreto', bev=0); nx, ny = max(1, round(w / 1.3)), max(1, round(d / 1.3))
    for q in (-1, 1): [b.box((x - w / 2 + i * w / nx, y + q * d / 2, z + h / 2), (.2, .2, h), 'Concreto', bev=0) for i in range(nx + 1)]; [b.box((x + q * w / 2, y - d / 2 + i * d / ny, z + h / 2), (.2, .2, h), 'Concreto', bev=0) for i in range(ny + 1)]
    for k in range(andares):
        Z = z + .4 + (k + .5) * (h - .5) / andares; hh = min(.8, (h - .5) / andares * .6)
        for i in range(nx):
            for q in (-1, 1): X = x - w / 2 + (i + .5) * w / nx; b.box((X, y + q * (d / 2 + .03), Z), (w / nx * .56, .06, hh), 'Farol' if (i * 3 + k + q) % 4 < 2 else 'Optica', bev=0); b.box((X, y + q * (d / 2 + .06), Z), (.05, .04, hh), 'Ferro', bev=0); b.box((X, y + q * (d / 2 + .06), Z), (w / nx * .56, .04, .05), 'Ferro', bev=0)
        for i in range(ny):
            for q in (-1, 1): Y = y - d / 2 + (i + .5) * d / ny; b.box((x + q * (w / 2 + .03), Y, Z), (.06, d / ny * .56, hh), 'Farol' if (i * 3 + k + q) % 4 < 2 else 'Optica', bev=0); b.box((x + q * (w / 2 + .06), Y, Z), (.04, .05, hh), 'Ferro', bev=0)
    b.box((x, y, z + h + .06), (w + .3, d + .3, .16), 'Concreto', bev=.03); b.box((x, y, z + h + .15), (w - .1, d - .1, .05), 'Telha', bev=0); return z + h + .17
def serra(b, x, y, z, w, d, n, h=.9):  # telhado de fábrica em dentes, com vidro virado para a frente
    p = d / n
    for i in range(n):
        y0 = y - d / 2 + i * p; bm = bmesh.new(); A = [bm.verts.new((x - w / 2, y0 + u * p, z + v * h)) for u, v in ((0, 0), (0, 1), (1, 0))]; B = [bm.verts.new((x + w / 2, y0 + u * p, z + v * h)) for u, v in ((0, 0), (0, 1), (1, 0))]; bm.faces.new(A); bm.faces.new(B[::-1]); [bm.faces.new((A[k], B[k], B[(k + 1) % 3], A[(k + 1) % 3])) for k in range(3)]; b.put(bm, 'Telha', (0, 0, 0), (0, 0, 0), 0, False)
        b.box((x, y0 - .03, z + h * .5), (w * .94, .05, h * .7), 'Farol' if i % 2 == 0 else 'Optica', bev=0); [b.box((x - w * .47 + k * w * .94 / 6, y0 - .06, z + h * .5), (.05, .04, h * .7), 'Ferro', bev=0) for k in range(7)]
def chamine(b, x, y, z, h, r=.36): b.box((x, y, z + .3), (r * 2.9, r * 2.9, .6), 'Concreto', bev=.03); b.cyl((x, y, z + h / 2), r, h, 'Tijolo', n=16, r2=r * .72, bev=0); [b.cyl((x, y, z + h * t), r * (1.1 - .28 * t), .14, 'Concreto', n=16, bev=0) for t in (.35, .7, .98)]; b.cyl((x, y, z + h + .04), r * .55, .06, 'Carbono', n=14, bev=0); b.ring((x, y, z + h * .86), r * .79, .04, 'Rubi', 16, 4)
_ch = chamine; CHAMINES = []
def chamine(b, x, y, z, h, r=.36): CHAMINES.append((round(x, 2), round(y, 2), round(z + h, 2))); _ch(b, x, y, z, h, r)
_s0 = save
def save(f, *ps):  # mostra onde a fumaça deve sair: FUMO em Visao.cs
    if CHAMINES: print('CHAMINES', f, CHAMINES); CHAMINES.clear()
    _s0(f, *ps)
def chaleira(b, x, y, z, r, h): b.cyl((x, y, z + h / 2), r, h, 'Ferro', n=20, bev=.03); b.ball((x, y, z + h), r * .98, 'Ferro', (1, 1, .5), 16); [b.ring((x, y, z + h * t), r + .02, .04, 'Sinal' if t > .8 else 'Carbono', 20, 4) for t in (.2, .55, .9)]
# nuclear
def nucleo(b, x, y, z, r, h, m='Uranio', aneis=3):  # coluna de energia em gaiola branca
    b.cyl((x, y, z + .12), r * 1.35, .3, 'Grafite', n=24, bev=.04); b.cyl((x, y, z + h / 2 + .2), r * .72, h, m, n=20, bev=0); b.cyl((x, y, z + h + .3), r * 1.25, .28, 'Grafite', n=24, bev=.04)
    for k in range(6): a = k * pi / 3; b.rod((x + r * 1.12 * math.cos(a), y + r * 1.12 * math.sin(a), z + .1), (x + r * 1.12 * math.cos(a), y + r * 1.12 * math.sin(a), z + h + .3), r * .13, 'Porcelana', n=6)
    [b.ring((x, y, z + .2 + h * (k + 1) / (aneis + 1)), r * 1.16, r * .1, 'Grafite', 28, 6) for k in range(aneis)]; return z + h + .44
def agulha(b, x, y, z, h, r=.3, m='Posicao'): b.cyl((x, y, z + h / 2), r, h, 'Porcelana', n=8, r2=r * .18, bev=0); [b.ring((x, y, z + h * t), r * (1.9 - t * 1.2), .035, m, 24, 4) for t in (.3, .5, .7)]; b.ball((x, y, z + h), .1, 'Rubi', seg=8)
def friso(b, x, y, w, d, z, m='Posicao'): [b.box((x, y + q * (d / 2 + .02), z), (w, .05, .09), m, bev=0) or b.box((x + q * (w / 2 + .02), y, z), (.05, d, .09), m, bev=0) for q in (-1, 1)]

# Casa
random.seed(61); b = P('base'); chao0(b, 6, 6); tenda(b, -1.3, .7, 2.3, 3.2, 1.9); tenda(b, 1.45, 1.3, 2.0, 2.4, 1.6, m='Lona'); barraco(b, 1.3, -1.3, 1.9, 1.5, 1.35); vao(b, 1.3, -2.09, .7, 1.0); lenha(b, -1.7, -2.1); tambor(b, -.1, -2.2); tambor(b, .1, .1, m='Chapa'); b.rod((-1.3, -1.2, .1), (-1.3, -1.2, 2.6), .05, 'Madeira', n=5); b.box((-.95, -1.2, 2.3), (.65, .03, .4), 'time', bev=0)
[b.cyl((-.55 + .32 * math.cos(k), -1.35 + .32 * math.sin(k), .24), .1, .14, 'Ceramica', n=6, bev=0) for k in range(6)]; b.cyl((-.55, -1.35, .3), .2, .22, 'Farol', n=7, r2=.03, bev=0); save('alojamento_e0', b)
random.seed(62); b = P('base'); laje(b, 6, 6); T = oficina(b, -.8, .7, 3.6, 3.6, 2.9, andares=2); prisma(b, [(-2.7, T), (-.8, T + 1.0), (1.1, T)], -1.15, 2.55, 'Telha'); b.box((-.8, -1.2, T - .15), (3.6, .05, .16), 'time', bev=0); chamine(b, .5, 2.0, T - .2, 1.9, .24); T = oficina(b, 1.9, -1.5, 1.5, 1.7, 1.5); b.box((1.9, -1.5, T + .05), (1.2, 1.4, .08), 'Ferro', bev=0); porta(b, -.8, -1.18, .8, 1.3, cor='Farol'); chaleira(b, 1.95, 1.6, .28, .5, 1.5); caixote(b, 1.9, .2, .28, 'Ferro', H, .7); save('alojamento_e1', b)
random.seed(63); b = P('base'); patio(b, 6, 6); z = .28
for k, (w, d, h) in enumerate(((3.6, 3.8, 1.7), (3.1, 3.2, 1.5), (2.5, 2.6, 1.4))): z0 = z; z = bloco(b, -.8, .8, w, d, h, z); vidros(b, -.8, .8 - d / 2 - .02, z0 + h * .58, w * .84, .6, 5, 0, 'Posicao'); vidros(b, -.8 + w / 2 + .02, .8, z0 + h * .58, d * .8, .6, 5, 1); vidros(b, -.8 - w / 2 - .02, .8, z0 + h * .58, d * .8, .6, 5, 3); friso(b, -.8, .8, w, d, z0 + h - .02, 'Posicao' if k else 'time')
agulha(b, -.8, .8, z, 1.7, .34); nucleo(b, 1.8, -1.4, .28, .55, 1.5, aneis=2); porta(b, -.8, -1.12, .8, 1.2); b.box((1.7, 1.6, .4), (1.4, 1.8, .2), 'Grafite', bev=.04); [arbusto(b, 1.4 + q * .5, 1.1 + r * .5, .5, .3) for q in range(2) for r in range(3)]; save('alojamento_e3', b)
# Armazém
random.seed(64); b = P('base'); chao0(b, 6, 6)
[b.rod((x, y, .1), (x, y, 2.3 if y > 0 else 1.95), .09, 'Madeira', n=6) for x in (-2.4, -.6, 1.2) for y in (-1.3, 2.3)]; [b.box((-2.2 + k * .72, .5, 2.2 + .03 * (k % 2)), (.76, 4.2, .05), ('Chapa', 'Ferrugem', 'Chapa', 'Lona', 'Chapa', 'Ferrugem')[k], (.09, 0, 0), 0) for k in range(6)]; b.box((-.6, 2.25, 1.1), (3.6, .08, 1.9), 'Madeira', bev=0); [b.box((-2.3 + k * .4, 2.2, 1.1), (.04, .08, 1.9), 'Carbono', bev=0) for k in range(9)]; b.box((-.6, -1.42, 1.85), (2.4, .05, .3), 'time', bev=0)
[b.box((-1.9 + i * .85, 1.4 - j * .85, .5 + k * .62), (.72, .72, .6), ('Madeira', 'Lona', 'Oliva')[(i + j + k) % 3], (0, 0, rnd(.12)), .03) for i in range(3) for j in range(2) for k in range(2 if j == 0 else 1)]; lenha(b, .6, -.4, H); [tambor(b, 1.9 + rnd(.1) + .5 * (k % 2), 1.9 - k * .5, m='Ferrugem' if k % 2 else 'Oliva') for k in range(4)]; [b.ball((1.9 + (k % 3) * .42 - .3, -1.5 - (k // 3) * .4, .3), .26, 'Lona', (1, .8, .6), 8) for k in range(6)]; lenha(b, -1.6, -2.2); save('armazem_e0', b)
random.seed(65); b = P('base'); laje(b, 6, 6); T = oficina(b, -.7, .7, 3.8, 3.8, 1.9); serra(b, -.7, .7, T - .02, 3.8, 3.8, 3); porta(b, -.7, -1.28, 2.0, 1.45, cor='Farol'); b.box((-.7, -1.32, 2.02), (2.6, .06, .2), 'time', bev=0); chamine(b, 1.95, 2.1, .28, 4.0, .3); [caixote(b, 2.05, .6 - k * 1.0, .28, m, 0, .72) for k, m in enumerate(('Ferro', 'time', 'Oliva'))]; [tambor(b, -2.3 + k * .55, -2.25, .28, 'Ferro') for k in range(3)]; b.box((2.05, .1, 2.2), (.14, 3.4, .16), 'Sinal', bev=0); [b.box((2.05, y, 1.2), (.14, .14, 2.0), 'Sinal', bev=0) for y in (-1.5, 1.6)]; save('armazem_e1', b)
random.seed(66); b = P('base'); patio(b, 6, 6); T = bloco(b, -.7, .7, 3.9, 3.9, 2.3); friso(b, -.7, .7, 3.9, 3.9, 2.45, 'time'); T = bloco(b, -.7, .7, 3.0, 3.0, 1.0, T); friso(b, -.7, .7, 3.0, 3.0, T - .16); nucleo(b, -.7, .7, T, .7, 1.1, aneis=1); porta(b, -.7, -1.28, 2.2, 1.7); vidros(b, 1.27, .7, 1.7, 3.0, .5, 5, 1, 'Posicao'); vidros(b, -2.67, .7, 1.7, 3.0, .5, 5, 3, 'Posicao')
for k in range(3): y = 1.9 - k * 1.35; b.cyl((2.1, y, 1.1), .46, 1.5, 'Optica', n=18, bev=0); b.cyl((2.1, y, 1.1), .28, 1.4, ('Uranio', 'Posicao', 'Plasma')[k], n=10, bev=0); [b.cyl((2.1, y, z), .54, .22, 'Porcelana' if z > 1 else 'Grafite', n=18, bev=.03) for z in (.4, 1.9)]
[b.box((x, -2.2, .55), (.9, .8, .5), 'Porcelana', bev=.06) or b.box((x, -2.62, .55), (.6, .04, .12), 'Posicao', bev=0) for x in (-2.0, .6)]; save('armazem_e3', b)
# Plantação
def canteiros(b, m='Terra', alto=(2, 3, 6, 7)):
    b.box((-.95, 0, .12), (6.5, 8.3, .14), m, bev=.02)
    for i in range(8):
        y = -3.65 + i * 1.04; b.box((-.95, y, .2), (6.2, .6, .16), m, bev=.06)
        for j in range(15): x = -3.85 + j * .41 + rnd(.05); h = random.uniform(.55, .8) if i in alto else random.uniform(.3, .42); [b.box((x + rnd(.06), y + rnd(.1), .24 + h / 2), (.3 if i not in alto else .12, .08, h), 'leaf2' if i in alto and j % 3 else 'leaf', (rnd(.35), rnd(.35), k * 1.5 + rnd(.4)), 0, .35) for k in range(2)]
random.seed(67); b = P('base'); b.box((0, 0, .05), (8.7, 8.7, .14), 'Terra', bev=.06); canteiros(b)
[b.rod((x, y, .1), (x, y, .95), .05, 'Madeira', n=5) for x, y in [(-4.25, -4.2 + k * 1.4) for k in range(7)] + [(-4.25 + k * 1.4, 4.25) for k in range(5)]]; [b.rod((-4.25, -4.2, z), (-4.25, 4.2, z), .035, 'Madeira', n=4) or b.rod((-4.25, 4.25, z), (1.4, 4.25, z), .035, 'Madeira', n=4) for z in (.45, .8)]
barraco(b, 3.3, 2.7, 1.7, 2.2, 1.6); vao(b, 3.3, 1.57, .7, 1.1); tenda(b, 3.3, -.3, 1.6, 1.8, 1.3); b.cyl((3.3, -2.3, .5), .55, .8, 'Ceramica', n=14, bev=0); b.cyl((3.3, -2.3, .92), .42, .04, 'Optica', n=14, bev=0); [b.rod((3.3 + q * .6, -2.3, .1), (3.3 + q * .6, -2.3, 1.7), .05, 'Madeira', n=5) for q in (-1, 1)]; b.rod((2.6, -2.3, 1.65), (4.0, -2.3, 1.65), .06, 'Madeira', n=6); b.box((3.3, -2.3, 1.85), (1.7, 1.0, .06), 'Lona', bev=0)
b.rod((-1, 0, .1), (-1, 0, 1.9), .05, 'Madeira', n=5); b.rod((-1.6, 0, 1.45), (-.4, 0, 1.45), .04, 'Madeira', n=5); b.box((-1, 0, 1.3), (.45, .2, .6), 'time', bev=.04); b.ball((-1, 0, 1.85), .19, 'Lona', seg=8); [tambor(b, 3.0 + k * .6, -3.7) for k in range(2)]; save('plantacao_e0', b)
random.seed(68); b = P('base'); b.box((0, 0, .06), (8.8, 8.8, .16), 'Concreto', bev=.05); canteiros(b); T = oficina(b, 3.35, 2.6, 1.7, 2.8, 2.0); prisma(b, [(2.4, T), (3.35, T + .9), (4.3, T)], 1.1, 4.1, 'Telha'); porta(b, 3.35, 1.14, .9, 1.3, cor='Farol'); b.box((3.35, 1.1, 2.2), (1.5, .05, .18), 'time', bev=0); chaleira(b, 3.35, -.1, .15, .75, 3.0); chaleira(b, 3.35, -1.9, .15, .65, 2.3); chamine(b, 4.1, 3.9, .15, 3.6, .22)
b.box((3.3, -3.6, .75), (1.0, 1.5, .6), 'Sinal', bev=.06); b.box((3.3, -3.25, 1.3), (.85, .7, .7), 'Optica', bev=.04); b.box((3.3, -3.25, 1.68), (.95, .8, .08), 'Sinal', bev=0); [b.cyl((3.3 + q * .6, -3.6 + r, .42), .32 if r > 0 else .24, .2, 'Carbono', (0, H, 0), 14) for q in (-1, 1) for r in (.45, -.5)]
[b.rod((x, y, .1), (x, y, 1.4), .06, 'Ferro', n=6) for x in (-4.0, 2.1) for y in (-2.05, 2.1)]; [b.rod((-4.0, y, 1.35), (2.1, y, 1.35), .06, 'Ferro', n=6) for y in (-2.05, 2.1)]; save('plantacao_e1', b)
random.seed(69); b = P('base'); b.box((0, 0, .07), (8.8, 8.8, .16), 'Deck', bev=.06); canteiros(b, 'Carbono')
for y in (-3.1, -1.05, 1.05, 3.1):  # luzes de cultivo
    [b.box((x, y, 1.0), (.12, .12, 1.8), 'Porcelana', bev=.02) for x in (-4.05, 2.15)]; b.box((-.95, y, 1.9), (6.4, .3, .12), 'Porcelana', bev=.03); b.box((-.95, y, 1.82), (6.1, .16, .05), 'Plasma', bev=0); b.box((-.95, y, 1.97), (6.0, .06, .03), 'Posicao', bev=0)
for k in range(4): z = .3 + k * 1.05; b.box((3.35, 2.3, z), (1.9, 3.4, .16), 'Porcelana', bev=.04); b.box((3.35, 2.3, z + .14), (1.6, 3.0, .12), 'Carbono', bev=0); [arbusto(b, 2.9 + q * .8, 1.1 + r * .75, z + .16, .26) for q in range(2) for r in range(4)] if k < 4 else 0; b.box((3.35, .58, z), (1.7, .05, .07), 'Plasma', bev=0); b.box((4.32, 2.3, z), (.05, 3.2, .07), 'Plasma', bev=0)
[b.box((3.35 + q * .85, 2.3 + r * 1.6, 2.3), (.14, .14, 4.2), 'Grafite', bev=0) for q in (-1, 1) for r in (-1, 1)]; b.box((3.35, 2.3, 4.5), (2.0, 3.5, .14), 'Porcelana', bev=.04); b.box((3.35, 2.3, 4.6), (1.7, 3.1, .06), 'Solar', bev=0); b.box((3.35, .56, 4.5), (1.8, .04, .1), 'time', bev=0); nucleo(b, 3.35, -1.2, .15, .62, 2.0, aneis=2); T = bloco(b, 3.35, -3.3, 1.6, 1.5, 1.3, .15); vidros(b, 3.35, -4.07, .95, 1.1, .45, 3, 0, 'Posicao'); save('plantacao_e3', b)
# Quartel
random.seed(70); b = P('base'); chao0(b, 9, 9); tenda(b, -2.5, 1.6, 2.7, 4.6, 2.4, m='Oliva'); tenda(b, .7, 2.2, 2.4, 3.4, 2.1, m='Lona'); barraco(b, -.1, -.9, 2.0, 1.4, 1.5); mirante(b, 3.1, 2.9, 3.6); [b.rod((-4.1 + k * .5, 4.15, .1), (-4.1 + k * .5, 4.15, 1.5 + rnd(.12)), .13, 'Madeira', n=6) for k in range(17)]; [b.rod((-4.15, 3.8 - k * .5, .1), (-4.15, 3.8 - k * .5, 1.5 + rnd(.12)), .13, 'Madeira', n=6) for k in range(12)]
[b.rod((-3.4 + k * 1.3, -2.6, .1), (-3.4 + k * 1.3, -2.6, 1.5), .06, 'Madeira', n=5) or b.rod((-3.75 + k * 1.3, -2.6, 1.15), (-3.05 + k * 1.3, -2.6, 1.15), .045, 'Madeira', n=5) or b.box((-3.4 + k * 1.3, -2.6, 1.0), (.36, .2, .55), 'Lona', bev=.05) or b.ball((-3.4 + k * 1.3, -2.6, 1.55), .16, 'Lona', seg=8) for k in range(3)]; sandbags(b, 2.6, -2.8, 1.2, pi * .9, pi * 2.1); [b.box((2.9, .6 - k * .9, .5), (1.2, .65, .6), m, (0, 0, rnd(.1)), .03) for k, m in enumerate(('Oliva', 'Madeira'))]; lenha(b, .8, -3.6); b.box((-2.5, -.75, 2.0), (1.4, .05, .4), 'time', bev=0); save('quartel_e0', b)
random.seed(71); b = P('base'); laje(b, 9, 9); T = oficina(b, -1.4, 1.5, 5.4, 4.8, 3.2, andares=2); [b.box((-1.4 + q * 2.65, 1.5 + (k - 2.5) * .9, T + .15), (.4, .55, .4), 'Concreto', bev=0) for q in (-1, 1) for k in range(6)]; [b.box((-1.4 + (k - 2.5) * 1.0, 1.5 + q * 2.35, T + .15), (.55, .4, .4), 'Concreto', bev=0) for q in (-1, 1) for k in range(6)]; b.box((-1.4, 1.5, T + .3), (2.6, 2.2, .6), 'Telha', bev=.05); porta(b, -1.4, -1.0, 1.9, 1.75, cor='Farol'); b.box((-1.4, -1.02, 2.5), (3.4, .08, .34), 'time', bev=0)
b.box((3.2, 2.9, 2.7), (1.7, 1.7, 5.0), 'Tijolo', bev=0); [b.box((3.2 + q * .8, 2.9 + r * .8, 2.7), (.24, .24, 5.0), 'Concreto', bev=0) for q in (-1, 1) for r in (-1, 1)]; b.box((3.2, 2.9, 5.3), (2.3, 2.3, .24), 'Concreto', bev=.03); [b.box((3.2 + q * .95, 2.9 + r * .95, 5.65), (.4, .4, .5), 'Concreto', bev=0) for q in (-1, 1) for r in (-1, 1)]; b.cyl((3.2, 2.9, 5.6), .3, .4, 'Ferro', n=12); b.cyl((3.2, 2.5, 5.85), .34, .4, 'Farol', (H, 0, 0), 14); [b.box((3.2, 2.02, z), (.3, .06, .7), 'Optica', bev=0) for z in (2.0, 3.8)]
chamine(b, -3.6, 3.4, T - .3, 2.3, .28); [b.box((2.9, .7 - k * 1.0, .62), (1.6, .75, .66), m, bev=.04) for k, m in enumerate(('Oliva', 'Ferro'))]; b.box((-1.3, -3.0, .3), (5.6, 1.8, .03), 'Areia', bev=0); [b.box((-3.7 + k * 1.2, -2.5, .8), (.12, .12, 1.0), 'Ferro', bev=0) or b.cyl((-3.7 + k * 1.2, -2.58, 1.3), .34, .06, 'Porcelana', (H, 0, 0), 16) or b.cyl((-3.7 + k * 1.2, -2.62, 1.3), .18, .04, 'Rubi', (H, 0, 0), 12) for k in range(5)]; sandbags(b, 2.7, -3.0, 1.0, pi * .9, pi * 2.1); save('quartel_e1', b)
random.seed(72); b = P('base'); patio(b, 9, 9); T0 = bloco(b, -1.4, 1.4, 5.6, 5.0, 2.7); friso(b, -1.4, 1.4, 5.6, 5.0, 2.85, 'time'); T = bloco(b, -1.4, 1.8, 4.0, 3.6, 1.7, T0); friso(b, -1.4, 1.8, 4.0, 3.6, T - .15); vidros(b, -1.4, -.03, T0 + .9, 3.2, .55, 5, 0, 'Posicao'); vidros(b, .63, 1.8, T0 + .9, 2.8, .55, 4, 1, 'Posicao'); tecnico(b, -2.2, 1.8, T, 2.2, 3.0); agulha(b, -.3, 2.4, T, 2.4, .36); porta(b, -1.4, -1.14, 2.2, 1.9); vidros(b, 1.43, 1.4, 1.9, 4.0, .5, 6, 1); vidros(b, -4.23, 1.4, 1.9, 4.0, .5, 6, 3)
[b.box((x, -1.25, 1.55), (.36, .55, 2.7), 'Grafite', (-.1, 0, 0), .06) or b.box((x, -1.56, 1.5), (.1, .05, 2.0), 'Uranio', (-.1, 0, 0), 0) for x in (-4.0, -2.8, 0, 1.2)]; Z = nucleo(b, 3.2, 2.9, .28, .85, 3.6); b.cyl((3.2, 2.9, Z + .4), .95, .7, 'Optica', n=8, r2=1.2, bev=.03); b.cyl((3.2, 2.9, Z + .84), 1.35, .16, 'Porcelana', n=8, bev=.03); b.rod((3.2, 2.9, Z + .9), (3.2, 2.9, Z + 2.0), .04, 'Aco', .02); b.ball((3.2, 2.9, Z + 2.0), .09, 'Rubi', seg=8)
b.box((-1.3, -3.0, .32), (5.6, 1.8, .06), 'Carbono', bev=0); [b.box((-3.6 + k * 1.15, -3.0, .37), (.8, 1.2, .03), 'Posicao' if k % 2 else 'Grafite', bev=0) for k in range(5)]; [b.box((3.0, .8 - k * 1.1, .7), (1.5, .8, .8), 'Porcelana', bev=.08) or b.box((3.0, .8 - k * 1.1, .8), (1.54, .5, .1), 'time' if k == 1 else 'Posicao', bev=0) for k in range(3)]; save('quartel_e3', b)
# Torre: as três giram a arma no mesmo ponto da original
def g_arma(): return P('arma')
random.seed(73); b = P('base'); b.box((0, 0, .08), (2.7, 2.7, .2), 'Terra', bev=.06)
for q in (-1, 1):
    for r in (-1, 1): b.rod((q * 1.0, r * 1.0, .1), (q * .8, r * .8, 1.95), .11, 'Madeira', n=6)
    b.rod((q * .95, -.95, .3), (q * .85, .85, 1.7), .06, 'Madeira', n=5); b.rod((-.95, q * .95, .3), (.85, q * .85, 1.7), .06, 'Madeira', n=5); b.box((q * .95, 0, 1.0), (.08, 1.5, .8), 'Chapa' if q > 0 else 'Ferrugem', bev=0); b.box((0, q * .95, 1.0), (1.5, .08, .8), 'Ferrugem' if q > 0 else 'Chapa', bev=0)
b.box((0, 0, 1.86), (2.1, 2.1, .13), 'Madeira', bev=0); [b.ball((.95 * math.cos(k * pi / 5), .95 * math.sin(k * pi / 5), 2.03), .23, 'Lona', (1, 1, .55), 8) for k in range(10)]; b.box((0, -1.02, 1.5), (.9, .05, .3), 'time', bev=0)
g = g_arma(); g.cyl((0, 0, .2), .13, .5, 'Ferro', n=10); g.box((0, .15, .6), (.34, 1.0, .3), 'Oliva', bev=.04); [g.rod((.13 * s_, -.3, .62), (.13 * s_, -1.7, .66), .055, 'Ferro', n=8) for s_ in (-1, 1)]; g.box((0, -.35, .7), (1.2, .08, .75), 'Chapa', (-.12, 0, 0), 0); g.box((.32, .2, .6), (.3, .4, .34), 'Madeira', bev=.02); g.box((0, -.41, .95), (.5, .03, .16), 'time', (-.12, 0, 0), 0); save('torre_e0', b, g)
random.seed(74); b = P('base'); b.box((0, 0, .12), (2.8, 2.8, .26), 'Concreto', bev=.05); b.cyl((0, 0, 1.0), 1.25, 1.6, 'Concreto', n=12, r2=1.05, bev=.04); [b.box((1.17 * math.cos(a), 1.17 * math.sin(a), 1.15), (.1, .6, .16), 'Carbono', (0, 0, a), 0) for a in [k * H for k in range(4)]]; b.cyl((0, 0, 1.78), 1.14, .22, 'Ferro', n=20, bev=.03); b.ring((0, 0, .55), 1.2, .06, 'Sinal', 12, 4); b.ring((0, 0, 1.6), 1.09, .05, 'time', 20, 4)
g = g_arma(); g.cyl((0, 0, .12), .7, .26, 'Carbono', n=20); g.box((0, .15, .58), (1.2, 1.35, .7), 'Ferro', bev=.05); [g.ball((.55 * q, .15 + r * .55, .88), .06, 'Aco', seg=6) for q in (-1, 1) for r in (-1, 0, 1)]; g.rod((0, -.5, .6), (0, -2.0, .66), .13, 'Ferro', .1, 12); g.rod((0, -1.8, .652), (0, -2.1, .664), .16, 'Carbono', .16, 12); [g.box((.62 * s_, .15, .58), (.06, .9, .3), 'time', bev=0) for s_ in (-1, 1)]; g.cyl((.25, .4, .98), .22, .14, 'Carbono', n=12); save('torre_e1', b, g)
random.seed(75); b = P('base'); b.cyl((0, 0, .15), 1.42, .3, 'Deck', n=8, bev=.05); b.cyl((0, 0, .95), .62, 1.5, 'Uranio', n=16, bev=0); [b.box((1.0 * math.cos(a), 1.0 * math.sin(a), .95), (.34, .36, 1.55), 'Porcelana', (0, -.16, a), .06) or b.box((1.19 * math.cos(a), 1.19 * math.sin(a), .95), (.04, .1, 1.1), 'Posicao', (0, -.16, a), 0) for a in [pi / 6 + k * pi / 3 for k in range(6)]]; b.cyl((0, 0, 1.76), 1.12, .26, 'Grafite', n=12, bev=.05); b.ring((0, 0, 1.9), 1.0, .045, 'time', 24, 4)
g = g_arma(); g.cyl((0, 0, .12), .66, .26, 'Carbono', n=24); g.box((0, .2, .58), (.95, 1.4, .62), 'Porcelana', bev=.14, t=.72)
for s_ in (-1, 1): g.box((.27 * s_, -1.15, .62), (.13, 1.7, .2), 'Porcelana', bev=.03); g.box((.19 * s_, -1.15, .62), (.03, 1.6, .09), 'Uranio', bev=0); g.box((.6 * s_, .2, .62), (.12, .9, .7), 'Grafite', (0, .25 * s_, 0), .04); g.box((.68 * s_, .2, .66), (.04, .6, .14), 'time', (0, .25 * s_, 0), 0)
[g.ring((0, 0, 0), .01, .005, 'Carbono', 3, 3)]; g.ball((0, .3, 1.0), .22, 'Uranio', seg=12); save('torre_e3', b, g)
# Centro de comando (14 x 11 m, como a Bastião). O mastro da bandeira fica em (3,6; -3,6): deixar livre.
random.seed(76); b = P('base'); b.box((0, 0, .02), (13.8, 11.2, .3), 'Terra', bev=.1)
[b.box((rnd(5.5), rnd(4.2), .19), (random.uniform(1.2, 2.2), .32, .05), 'Madeira', (0, 0, rnd(.4) + (H if k % 3 == 0 else 0)), 0) for k in range(20)]
for k in range(26): x = -6.5 + k * .52; b.rod((x, 5.3, .1), (x, 5.3, 1.75 + rnd(.15)), .15, 'Madeira', .1, 6)
for k in range(20):
    for q in (-1, 1): y = 5.0 - k * .52; b.rod((q * 6.6, y, .1), (q * 6.6, y, 1.75 + rnd(.15)), .15, 'Madeira', .1, 6)
[b.rod((-6.5 + k * .52, -5.3, .1), (-6.5 + k * .52, -5.3, 1.6 + rnd(.15)), .15, 'Madeira', .1, 6) for k in list(range(9)) + list(range(17, 26))]; [b.rod((x, -5.3, .1), (x, -5.3, 3.2), .17, 'Madeira', n=7) for x in (-1.9, 2.2)]; b.rod((-2.3, -5.3, 3.0), (2.6, -5.3, 3.0), .13, 'Madeira', n=7); b.box((.15, -5.36, 2.6), (2.4, .05, .6), 'time', bev=0)
tenda(b, -2.6, 2.2, 5.2, 4.4, 3.4, m='Lona', aba=1.1); b.box((-2.6, -.12, 1.9), (3.0, .05, .4), 'time', bev=0); barraco(b, 2.2, 3.2, 2.8, 2.4, 2.2); vao(b, 2.2, 1.95, 1.0, 1.5); barraco(b, 2.5, 3.4, 1.6, 1.5, 1.1, 2.5, .1, False); mirante(b, 5.3, 3.8, 4.2, 1.7); tenda(b, 5.0, .4, 2.1, 2.7, 1.8, m='Oliva'); tenda(b, -5.2, -2.4, 2.0, 2.6, 1.7, m='Lona')
b.rod((1.6, 4.0, 3.5), (1.6, 4.0, 6.6), .06, 'Ferro', .03, 6); [b.rod((1.6 - .7 + .1 * k, 4.0, 5.2 + k * .4), (1.6 + .7 - .1 * k, 4.0, 5.2 + k * .4), .03, 'Ferro', n=4) for k in range(3)]; b.ball((1.6, 4.0, 6.6), .09, 'Rubi', seg=8)
[b.cyl((-1.2 + .55 * math.cos(k * .7), -2.6 + .55 * math.sin(k * .7), .26), .16, .2, 'Ceramica', n=6, bev=0) for k in range(9)]; b.cyl((-1.2, -2.6, .5), .34, .6, 'Farol', n=8, r2=.04, bev=0); [b.rod((-1.2 + 1.3 * math.cos(a) - .5 * math.sin(a), -2.6 + 1.3 * math.sin(a) + .5 * math.cos(a), .3), (-1.2 + 1.3 * math.cos(a) + .5 * math.sin(a), -2.6 + 1.3 * math.sin(a) - .5 * math.cos(a), .3), .14, 'Madeira', n=7) for a in (.4, 2.4, 4.4)]
lenha(b, -3.4, -4.2); lenha(b, 5.4, -2.0, H); [tambor(b, 5.0 + .55 * (k % 2), -3.4 - .55 * (k // 2), m='Ferrugem' if k % 3 else 'Oliva') for k in range(4)]; [b.box((-5.6 + k * .85, .1 - (k % 2) * .2, .5), (.75, .7, .62), ('Madeira', 'Oliva')[k % 2], (0, 0, rnd(.2)), .03) for k in range(2)]; save('bastiao_e0', b)
random.seed(77); b = P('base'); b.box((0, 0, .02), (14.2, 11.2, .34), 'Concreto', bev=.06); b.box((0, 0, .18), (13.4, 10.4, .06), 'Telha', bev=0); [b.box((-6 + k * 2.4, 0, .215), (.06, 10.2, .012), 'Concreto', bev=0) for k in range(6)]; [b.box((0, -4 + k * 2.0, .215), (13.2, .06, .012), 'Concreto', bev=0) for k in range(5)]; [b.box((-6.5 + k * .52, q * 5.4, .2), (.26, .16, .02), 'Sinal', bev=0) for k in range(26) for q in (-1, 1)]
T = oficina(b, -3.4, 2.6, 5.8, 4.2, 2.6, .2, 1); serra(b, -3.4, 2.6, T - .02, 5.8, 4.2, 4, 1.0); porta(b, -3.4, .4, 2.6, 1.9, .2, 'Farol'); b.box((-3.4, .38, 2.62), (4.4, .07, .22), 'time', bev=0); T = oficina(b, 1.6, 2.9, 3.4, 3.4, 4.4, .2, 3, 'Concreto'); T = oficina(b, 1.6, 3.1, 2.2, 2.2, 1.5, T, 1, 'Tijolo'); b.box((1.6, 1.16, 4.1), (2.6, .07, .4), 'time', bev=0); porta(b, 1.6, 1.12, 1.1, 1.3, .2, 'Farol')
[b.rod((1.6 + q * .5, 3.1 + r * .5, T), (1.6, 3.1, T + 2.6), .05, 'Ferro', n=5) for q in (-1, 1) for r in (-1, 1)]; [b.box((1.6, 3.1, T + z), (1.0 - z * .36, 1.0 - z * .36, .05), 'Ferro', bev=0) for z in (.6, 1.2, 1.8)]; b.ball((1.6, 3.1, T + 2.65), .12, 'Rubi', seg=8); chamine(b, 4.6, 4.2, .2, 6.4, .5); chamine(b, 6.0, 4.2, .2, 5.4, .44); T = oficina(b, 5.3, 1.4, 2.4, 3.0, 1.9, .2); b.cyl((5.3, 1.4, T + .1), .7, .3, 'Ferro', n=18); T = oficina(b, 5.4, -2.0, 2.2, 2.0, 1.6, .2); b.box((5.4, -2.0, T + .1), (1.4, 1.2, .25), 'Ferro', bev=.04)
b.cyl((-3.6, -2.7, .24), 1.9, .06, 'Concreto', n=28, bev=0); b.ring((-3.6, -2.7, .28), 1.65, .06, 'Sinal', 30, 4); [b.box((-3.6 + q * .5, -2.7, .29), (.2, 1.4, .02), 'Porcelana', bev=0) for q in (-1, 1)]; b.box((-3.6, -2.7, .29), (1.0, .2, .02), 'Porcelana', bev=0); [chaleira(b, -.4 + k * 1.2, -3.9, .2, .48, 1.3) for k in range(2)]; tubo(b, (-.4, -3.2, .5), (2.0, -3.2, .5), (2.0, 1.0, .5), r=.09, m='Ferro'); [caixote(b, .6, -1.0 - k * .95, .2, m, 0, .8) for k, m in enumerate(('Oliva', 'time'))]
[b.box((q * 6.4, r * 4.8, .7), (.8, .8, 1.1), 'Concreto', bev=.05) or b.ball((q * 6.4, r * 4.8, 1.4), .2, 'Farol', seg=8) for q in (-1, 1) for r in (-1, 1)]; save('bastiao_e1', b)
# Nuclear: peças que se somam à Bastião (reator sobre o hangar, agulha e pilares de energia)
random.seed(78); b = P('base'); Z = 2.3; b.cyl((-3.5, 2.6, Z + .12), 1.95, .34, 'Grafite', n=36, bev=.05); b.ring((-3.5, 2.6, Z + .32), 1.85, .06, 'Posicao', 40, 4); b.ball((-3.5, 2.6, Z + 1.75), 1.05, 'Uranio', seg=24)
for k in range(6): a = k * pi / 3 + .3; c, s = math.cos(a), math.sin(a); pts = [(-3.5 + c * (1.1 + .6 * math.cos(u)), 2.6 + s * (1.1 + .6 * math.cos(u)), Z + 1.75 + 1.5 * math.sin(u)) for u in [-1.35 + i * .45 for i in range(7)]]; [b.rod(p, q, .15, 'Porcelana', n=7) for p, q in zip(pts, pts[1:])]
b.ring((-3.5, 2.6, Z + 1.75), 1.78, .13, 'Grafite', 40, 6); b.ring((-3.5, 2.6, Z + 1.95), 1.8, .04, 'time', 40, 4); b.cyl((-3.5, 2.6, Z + 3.3), .75, .35, 'Grafite', n=24, bev=.04); agulha(b, -3.5, 2.6, Z + 3.45, 3.6, .42, 'Uranio'); agulha(b, 1.9, 2.7, 3.4, 4.2, .42)
for x, y in ((-6.3, -4.9), (6.3, -4.9), (6.3, 4.9), (-6.3, 4.9)): b.box((x, y, 1.4), (.55, .55, 2.6), 'Porcelana', bev=.08, t=.7); b.box((x, y, 1.4), (.2, .6, 2.0), 'Uranio', bev=0, t=.8); b.box((x, y, .2), (.95, .95, .3), 'Grafite', bev=.05); b.ball((x, y, 3.0), .3, 'Uranio', seg=12); b.ring((x, y, 3.0), .48, .045, 'Porcelana', 20, 4)
nucleo(b, 5.2, 2.6, 1.35, .6, 1.5, aneis=2); [b.box((5.0, -2.0 + q * .6, 1.55), (1.5, .16, .16), 'Posicao', bev=0) for q in (-1, 0, 1)]; save('bastiao_e3', b)
# ---------- defesa, energia e segurança no mesmo acabamento. As peças que giram mantêm o ponto de giro usado em Visao.cs ----------
def disco(b, c, inc, w, r, h, m, r2=None, n=36):  # tronco de cone de frente para -y, inclinado para cima
    b.cyl((c[0], c[1] - w * math.cos(inc), c[2] + w * math.sin(inc)), r, h, m, (H - inc, 0, 0), n, r2, 0)
def aro(b, c, inc, w, R, r, m, n=32):
    f = lambda a, w: (c[0] + R * math.cos(a), c[1] + R * math.sin(a) * math.sin(inc) - w * math.cos(inc), c[2] + R * math.sin(a) * math.cos(inc) + w * math.sin(inc))
    [b.rod(f(k * 2 * pi / n, w), f((k + 1) * 2 * pi / n, w), r, m, n=5) for k in range(n)]
# Radar (gira em z 3,9): torre com sala de controle e prato
random.seed(81); b = P('base'); patio(b, 6, 6); b.cyl((0, 0, .5), 1.55, .5, 'Grafite', n=8, bev=.06); b.cyl((0, 0, 1.9), 1.12, 2.6, 'Porcelana', n=8, r2=.78, bev=.06); [b.box((.98 * math.cos(a), .98 * math.sin(a), 1.8), (.14, .1, 2.0), 'Posicao', (0, -.13, a), 0) for a in [pi / 4 + k * H for k in range(4)]]
b.cyl((0, 0, 3.2), 1.25, .55, 'Optica', n=8, r2=1.4, bev=.03); b.cyl((0, 0, 3.52), 1.5, .16, 'Porcelana', n=8, bev=.04); b.ring((0, 0, 2.9), 1.12, .06, 'time', 8, 5); b.cyl((0, 0, 3.72), .55, .3, 'Grafite', n=24)
t = bloco(b, 2.0, 1.7, 1.5, 2.0, 1.3); b.box((2.0, 1.7, t + .12), (1.0, 1.4, .2), 'Aco', bev=.03); vidros(b, 2.0, .68, 1.05, 1.1, .4, 3, 0, 'Posicao'); tubo(b, (1.3, 1.5, .7), (.8, .9, .7), r=.09); [b.box((-2.1, 1.9 - k * .75, .62), (.8, .6, .7), 'Carbono', bev=.04) or b.box((-2.1, 1.59 - k * .75, .7), (.6, .02, .1), 'Posicao', bev=0) for k in range(3)]
g = P('gira'); qC = (0, -.3, 1.55); qI = .32; g.cyl((0, 0, .25), .34, .5, 'Carbono', n=20); g.box((0, .15, .95), (.5, .5, 1.2), 'Porcelana', bev=.08, t=.8); g.box((0, .75, 1.15), (.9, .55, .55), 'Grafite', bev=.06); g.box((0, 1.05, 1.15), (.5, .04, .2), 'time', bev=0)
disco(g, qC, qI, -.12, .35, .3, 'Grafite', .95); disco(g, qC, qI, .12, .95, .2, 'Porcelana', 1.5); disco(g, qC, qI, .3, 1.5, .16, 'Porcelana', 1.78); disco(g, qC, qI, .385, 1.68, .02, 'Ceramica'); disco(g, qC, qI, .4, .5, .03, 'Grafite'); aro(g, qC, qI, .39, 1.78, .06, 'Porcelana'); [aro(g, qC, qI, .4, r, .022, 'Carbono', 28) for r in (.85, 1.27)]; aro(g, qC, qI, .41, .52, .03, 'Posicao', 20)
qF = (0, qC[1] - 1.45 * math.cos(qI), qC[2] + 1.45 * math.sin(qI)); [g.rod((qC[0] + 1.6 * math.cos(a), qC[1] + 1.6 * math.sin(a) * math.sin(qI) - .38 * math.cos(qI), qC[2] + 1.6 * math.sin(a) * math.cos(qI) + .38 * math.sin(qI)), qF, .035, 'Aco', n=5) for a in (H, H + 2 * pi / 3, H + 4 * pi / 3)]; g.ball(qF, .15, 'Rubi', seg=10); save('radar', b, g)
# Torre laser (arma em z 3,1): capacitores em volta de um pilar de luz e canhão de lentes
random.seed(82); b = P('base'); patio(b, 6, 6); b.cyl((0, 0, .55), 1.75, .6, 'Grafite', n=8, bev=.06); b.cyl((0, 0, 1.65), .72, 2.0, 'Posicao', n=20, bev=0); b.cyl((0, 0, 2.8), 1.25, .42, 'Porcelana', n=8, bev=.06); b.ring((0, 0, 2.62), 1.2, .05, 'time', 8, 5); b.cyl((0, 0, 3.05), .95, .14, 'Grafite', n=24)
for k in range(4): a = pi / 4 + k * H; c, s_ = math.cos(a), math.sin(a); b.box((1.12 * c, 1.12 * s_, 1.65), (.5, .62, 2.2), 'Porcelana', (0, -.14, a), .07); b.box((1.4 * c, 1.4 * s_, 1.6), (.05, .2, 1.5), 'Posicao', (0, -.14, a), 0)
[b.ring((0, 0, z), .8, .07, 'Grafite', 24, 5) for z in (1.15, 1.65, 2.15)]
for q in (-1, 1): b.cyl((q * 2.15, 1.3, .95), .42, 1.3, 'Porcelana', n=20, bev=.04); b.cyl((q * 2.15, 1.3, 1.66), .3, .16, 'Grafite', n=18); b.ring((q * 2.15, 1.3, 1.0), .43, .04, 'Posicao', 20, 4); tubo(b, (q * 2.15, .9, .6), (q * 2.15, .2, .6), (q * 1.5, .2, .6), r=.1); b.box((q * 2.1, -1.6, .6), (.8, 1.1, .6), 'Grafite', bev=.05); b.box((q * 2.1, -1.6, .92), (.6, .9, .04), 'Solar', bev=0)
g = P('arma'); g.cyl((0, 0, .12), .78, .26, 'Carbono', n=28); [g.box((q * .56, .1, .6), (.2, .9, .95), 'Grafite', bev=.05) for q in (-1, 1)]; g.box((0, .2, .82), (.86, 1.5, .74), 'Porcelana', bev=.13, t=.8); [g.box((q * .47, .35, .86), (.05, .9, .22), 'time', bev=0) for q in (-1, 1)]; g.box((0, 1.02, .8), (.6, .3, .5), 'Aco', bev=.04); [g.box((q * .3, .55, 1.32), (.06, .7, .36), 'Grafite', bev=.02) for q in (-1, 0, 1)]
g.rod((0, -.4, .8), (0, -2.15, .8), .17, 'Porcelana', .13, 16); [g.cyl((0, -.75 - i * .4, .8), .34 - .035 * i, .13, 'Grafite', (H, 0, 0), 22) or g.cyl((0, -.85 - i * .4, .8), .27 - .03 * i, .06, 'Posicao', (H, 0, 0), 22, None, 0) for i in range(4)]; g.ball((0, -2.22, .8), .16, 'Posicao', seg=12); save('laser', b, g)
# Defesa antiaérea (arma em z 1,3): plataforma baixa e dois casulos de mísseis
random.seed(83); b = P('base'); patio(b, 6, 6); b.cyl((0, 0, .6), 1.75, .66, 'Porcelana', n=8, r2=1.45, bev=.07); b.cyl((0, 0, 1.0), 1.4, .2, 'Grafite', n=8, bev=.04); b.ring((0, 0, .8), 1.62, .04, 'Posicao', 8, 4); b.cyl((0, 0, 1.17), .9, .16, 'Carbono', n=28); [b.box((1.68 * math.cos(a), 1.68 * math.sin(a), .55), (.1, .6, .3), 'Carbono', (0, -.4, a), .02) for a in [pi / 8 + k * pi / 4 for k in range(8)]]
[b.box((2.1, 2.0 - k * .62, .5 + .36 * z), (1.2, .48, .32), 'Oliva', bev=.03) or b.box((1.49, 2.0 - k * .62, .5 + .36 * z), (.02, .3, .12), 'Sinal', bev=0) for k in range(3) for z in range(2 if k < 2 else 1)]; b.box((-2.1, 1.7, .75), (1.1, 1.5, .95), 'Grafite', bev=.06); [b.box((-2.1, 1.2 + k * .25, 1.24), (.8, .1, .05), 'Aco', bev=0) for k in range(5)]; b.box((-2.1, .93, .8), (.6, .03, .3), 'Posicao', bev=0); tubo(b, (-1.9, .95, .5), (-1.3, .5, .5), r=.08); b.rod((-2.2, -2.1, .3), (-2.2, -2.1, 2.4), .05, 'Aco', n=6); b.ball((-2.2, -2.1, 2.45), .1, 'Rubi', seg=8)
g = P('arma'); g.cyl((0, 0, .1), .74, .24, 'Carbono', n=28); g.box((0, .15, .7), (.8, 1.0, 1.1), 'Porcelana', bev=.12, t=.72); g.box((0, -.4, .75), (.44, .06, .3), 'Optica', bev=.02); g.rod((-1.0, .1, 1.05), (1.0, .1, 1.05), .15, 'Grafite', n=12); qA = (-.42, 0, 0)
for q in (-1, 1):
    r_ = lambda y, z: (y * math.cos(-.42) - z * math.sin(-.42), y * math.sin(-.42) + z * math.cos(-.42)); f = lambda x, y, z: (q * .98 + x, r_(y, z)[0], 1.12 + r_(y, z)[1])
    g.box(f(0, -.1, 0), (.78, 1.9, .78), 'Porcelana', qA, .06); g.box(f(0, -.1, .42), (.5, 1.5, .06), 'time', qA, 0); g.box(f(0, -1.06, 0), (.74, .05, .74), 'Grafite', qA, 0); g.box(f(0, .9, 0), (.66, .14, .66), 'Carbono', qA, .03)
    [g.cyl(f(x, -1.1, z), .145, .08, 'Carbono', (H - .42, 0, 0), 16, None, 0) or g.cyl(f(x, -1.1, z), .09, .2, 'Rubi', (H - .42, 0, 0), 12, .01, 0) for x in (-.18, .18) for z in (-.18, .18)]
g.rod((0, .4, 1.2), (0, .4, 1.75), .05, 'Aco', n=6); g.box((0, .36, 1.85), (.62, .1, .34), 'Grafite', (-.2, 0, 0), .03); g.box((0, .3, 1.86), (.5, .03, .22), 'Posicao', (-.2, 0, 0), 0); save('antiaerea', b, g)
# Poço de petróleo (gira em z 3,4): bomba de balancim, tanques e chama de alívio em (2,3; 2,3; 4,6)
random.seed(84); b = P('base'); patio(b, 6, 6); b.box((0, .2, .4), (1.5, 4.4, .24), 'Grafite', bev=.04); [b.rod((q * .75, y, .5), (q * .16, 0, 3.35), .1, 'Porcelana', n=8) for q in (-1, 1) for y in (-.85, .85)]; [b.rod((-.52, y, 1.6), (.52, y, 1.6), .05, 'Aco', n=6) for y in (-.52, .52)]; b.rod((-.34, 0, 3.4), (.34, 0, 3.4), .14, 'Grafite', n=14)
b.box((0, 1.75, .95), (1.1, 1.2, .9), 'Porcelana', bev=.08); b.box((0, 1.13, 1.0), (.7, .03, .4), 'Farol', bev=0); [b.cyl((q * .68, 1.6, 1.15), .5, .12, 'Sinal' if q > 0 else 'Grafite', (0, H, 0), 22) for q in (-1, 1)]; b.cyl((0, -2.2, .55), .3, .6, 'Grafite', n=16, bev=.03); b.cyl((0, -2.2, 1.0), .15, .5, 'Sinal', n=14); b.rod((0, -2.2, 1.2), (0, -2.2, 2.75), .035, 'Aco', n=6); [b.rod((q * .15, -2.2, .7), (q * .5, -2.2, .7), .09, 'Rubi', n=8) for q in (-1, 1)]
tanque(b, -2.05, -1.5, .72, 1.7); tanque(b, -2.05, .4, .72, 1.7); tubo(b, (-.3, -2.2, .55), (-1.4, -2.2, .55), (-1.7, -1.9, .55), r=.09); tubo(b, (-2.05, -.8, 1.0), (-2.05, -.3, 1.0), r=.08); b.cyl((2.3, 2.3, .5), .34, .5, 'Grafite', n=12, bev=.03); b.rod((2.3, 2.3, .5), (2.3, 2.3, 4.3), .1, 'Aco', .08, 10); b.cyl((2.3, 2.3, 4.35), .17, .3, 'Grafite', n=12, r2=.22); [b.rod((2.3, 2.3, 3.0), (2.3 + .55 * math.cos(a), 2.3 + .55 * math.sin(a), .3), .025, 'Aco', n=4) for a in (.5, 2.6, 4.7)]; caixote(b, 2.05, -1.2, .28, 'time', H, .8); caixote(b, 2.05, .3, .28, 'Oliva', H, .8)
g = P('gira'); g.box((0, -.2, .12), (.3, 3.9, .34), 'Sinal', bev=.04); g.box((0, -.2, .12), (.32, 3.2, .08), 'Carbono', bev=0); g.box((0, 1.75, .0), (.7, .55, .75), 'Grafite', bev=.06); [g.rod((q * .3, 1.45, 0), (q * .55, 1.55, -1.7), .05, 'Aco', n=6) for q in (-1, 1)]
[g.box((0, -2.2 - .12 * math.cos(k * .5 - 1), .55 - k * .28), (.34, .42, .32), 'Sinal' if k % 2 else 'Carbono', (.5 - k * .25, 0, 0), .03) for k in range(5)]; g.box((0, -.2, .31), (.12, 2.4, .05), 'time', bev=0); save('petroleo', b, g)
# Centro de AI Security (gira em (0; ,8; 6,2)): cofre de servidores com núcleo e anéis de vigilância. Bandeira em (4; -4): deixar livre.
random.seed(85); b = P('base'); patio(b, 9, 9); t = bloco(b, 0, .8, 7.0, 5.6, 2.1); friso(b, 0, .8, 7.0, 5.6, 2.2); porta(b, 0, -2.02, 1.8, 1.6); b.box((0, -2.1, 2.2), (3.4, .1, .24), 'time', bev=0)
for q in (-1, 1):
    b.box((q * 2.25, -2.06, 1.2), (1.9, .1, 1.35), 'Carbono', bev=.03)
    [b.box((q * 2.25 - .7 + k * .35, -2.13, 1.2), (.26, .05, 1.2), 'Grafite', bev=0) or [b.box((q * 2.25 - .7 + k * .35, -2.17, .78 + i * .2), (.18, .02, .06), ('Posicao', 'Posicao', 'Farol', 'Uranio')[(k * 3 + i * 5) % 4], bev=0) for i in range(5)] for k in range(5)]
    b.box((q * 3.35, .8, 1.5), (.5, 4.6, 2.6), 'Grafite', (0, -.16 * q, 0), .08); [b.box((q * 3.68, -.9 + k * 1.15, 1.5), (.05, .5, 1.6), 'Posicao', (0, -.16 * q, 0), 0) for k in range(4)]
t2 = bloco(b, 0, .8, 4.6, 3.8, 1.3, t); vidros(b, 0, -1.13, t + .7, 3.8, .6, 7, 0, 'Posicao'); [vidros(b, q * 2.33, .8, t + .7, 3.0, .6, 5, 1 if q > 0 else 3, 'Posicao') for q in (-1, 1)]; Z = nucleo(b, 0, .8, t2, .8, 1.3, 'Posicao', 2); b.cyl((0, .8, Z + .1), .5, .3, 'Porcelana', n=20, r2=.3); b.rod((0, .8, Z + .2), (0, .8, Z + 1.9), .07, 'Aco', .03, 8); b.ball((0, .8, Z + 1.95), .13, 'Rubi', seg=10)
for q in (-1, 1): tecnico(b, q * 1.75, 2.0, t2, 1.0, 1.2); b.box((q * 3.9, 3.9, 1.6), (.36, .36, 2.7), 'Porcelana', bev=.05, t=.7); b.ball((q * 3.9, 3.9, 3.15), .22, 'Posicao', seg=12); b.ring((q * 3.9, 3.9, 3.15), .36, .04, 'Grafite', 20, 4)
b.box((-3.9, -3.9, 1.0), (.36, .36, 1.5), 'Porcelana', bev=.05, t=.7); b.ball((-3.9, -3.9, 1.95), .2, 'Posicao', seg=12); [b.box((-2.2 + k * 1.1, -3.4, .55), (.7, .5, .5), 'Grafite', bev=.05) or b.box((-2.2 + k * 1.1, -3.66, .6), (.5, .02, .08), 'Farol' if k % 2 else 'Posicao', bev=0) for k in (0, 4)]
g = P('gira'); [g.ring((0, 0, .38 * k), 1.5 - .3 * abs(k), .05, 'Posicao', 40, 4) for k in (-1, 0, 1)]; [g.box((1.5 * math.cos(a), 1.5 * math.sin(a), 0), (.34, .16, .2), 'Porcelana', (0, 0, a), .04) or g.rod((.1 * math.cos(a), .1 * math.sin(a), 0), (1.4 * math.cos(a), 1.4 * math.sin(a), 0), .025, 'Aco', n=4) for a in (0, 2 * pi / 3, 4 * pi / 3)]; print('CYBER topo', Z); save('cyber', b, g)
# ---- energia e muralha
# Painéis solares: três fileiras inclinadas em suportes, corredor central com inversores
random.seed(86); b = P('base'); patio(b, 6, 6)
for j in (-1, 1):
    for i in range(3):
        X, Y = j * 1.42, -1.72 + i * 1.72; b.box((X, Y, .4), (.5, .5, .24), 'Grafite', bev=.04); b.rod((X, Y, .4), (X, Y, 1.05), .1, 'Porcelana', n=10); b.rod((X - 1.12, Y, 1.05), (X + 1.12, Y, 1.05), .07, 'Aco', n=8); b.at((X, Y, 1.14), (.5, 0, 0))
        b.box((0, 0, 0), (2.42, 1.5, .1), 'Porcelana', bev=.03); b.box((0, 0, .055), (2.3, 1.38, .03), 'Solar', bev=0); [b.box((-1.15 + k * 2.3 / 6, 0, .073), (.022, 1.38, .008), 'Aco', bev=0) for k in range(1, 6)]; [b.box((0, q * .23, .073), (2.3, .018, .008), 'Aco', bev=0) for q in (-1, 1)]; b.box((0, 0, .076), (2.3, .05, .012), 'Porcelana', bev=0); b.box((0, -.755, .0), (1.5, .02, .05), 'Posicao', bev=0); b.at()
b.box((0, 0, .3), (.3, 4.9, .06), 'Carbono', bev=0); [b.box((0, y, .33), (.06, .9, .03), 'Posicao', bev=0) for y in (-1.9, -.6, .7)]
for q in (-1, 1): b.box((q * .62, 2.55, .72), (1.0, .5, .9), 'Porcelana', bev=.06); b.box((q * .62, 2.29, .78), (.7, .04, .5), 'Carbono', bev=0); [b.box((q * .62, 2.26, .62 + k * .15), (.6, .03, .05), 'Posicao' if k == 2 else 'Aco', bev=0) for k in range(3)]; b.box((q * .62, 2.55, 1.2), (.8, .36, .08), 'Grafite', bev=.02)
b.box((0, 2.55, .95), (.22, .34, 1.3), 'Grafite', bev=.04); b.box((0, 2.36, 1.3), (.12, .04, .4), 'time', bev=0); b.ball((0, 2.55, 1.66), .07, 'Rubi', seg=8); save('solar', b)
# Eólica (gira em y -.55, z 9,1): torre afinada, nacele carenada e pás torcidas
def pa(g, t, L=3.85):  # pá em perfil, larga perto do cubo e fina na ponta
    S = [(.16, .13, .13, .5), (.55, .2, .1, .45), (1.0, .29, .075, .32), (2.0, .22, .05, .18), (3.1, .14, .03, .07), (L, .05, .014, 0)]; R = Euler((0, t, 0)).to_matrix(); f = lambda c, e, z, tw: [R @ Vector((x * math.cos(tw) - y * math.sin(tw), x * math.sin(tw) + y * math.cos(tw) - .08, z)) for x, y in ((-c * .75, 0), (-c * .2, e), (c * .5, e * .7), (c * 1.25, 0), (c * .5, -e * .7), (-c * .2, -e))]
    def trecho(S, m):
        bm = bmesh.new(); V = [[bm.verts.new(q) for q in f(c, e, z, tw)] for z, c, e, tw in S]
        for A, B in zip(V, V[1:]): [bm.faces.new((A[k], A[(k + 1) % 6], B[(k + 1) % 6], B[k])) for k in range(6)]
        bm.faces.new(V[0][::-1]); bm.faces.new(V[-1]); g.put(bm, m, (0, 0, 0), (0, 0, 0), 0, True)
    mid = (2.75, .1675, .0364, .105); trecho(S[:4] + [mid], 'Porcelana'); trecho([mid, S[4]], 'Sinal'); trecho(S[4:], 'Porcelana')
random.seed(87); b = P('base'); b.cyl((0, 0, .14), 1.35, .28, 'Deck', n=8, bev=.06); b.cyl((0, 0, .36), 1.0, .24, 'Ceramica', n=8, bev=.05); b.ring((0, 0, .5), .72, .04, 'Posicao', 28, 4); b.cyl((0, 0, .62), .58, .5, 'Grafite', n=24, r2=.42, bev=.03); [b.box((1.12 * math.cos(a), 1.12 * math.sin(a), .33), (.34, .2, .16), 'Grafite', (0, 0, a), .03) for a in [k * pi / 4 + pi / 8 for k in range(8)]]
b.rod((0, 0, .7), (0, 0, 8.85), .33, 'Porcelana', .17, 22); [b.ring((0, 0, z), .335 - .0196 * (z - .7) + .012, .022, 'Carbono', 22, 4) for z in (2.7, 4.7, 6.7)]; b.cyl((0, 0, 7.6), .215, .5, 'time', n=22, r2=.205, bev=0); b.box((0, -.4, 1.35), (.36, .1, .85), 'Carbono', bev=.03); b.box((0, -.46, 1.55), (.2, .02, .1), 'Posicao', bev=0)
b.box((0, .32, 9.12), (.62, 1.75, .62), 'Porcelana', bev=.14); b.box((0, .42, 9.46), (.4, 1.1, .1), 'Grafite', bev=.03); [b.box((q * .315, .35, 9.12), (.02, 1.1, .1), 'Posicao', bev=0) for q in (-1, 1)]; b.box((0, 1.21, 9.12), (.4, .04, .34), 'Carbono', bev=0); b.rod((0, .85, 9.45), (0, .85, 9.95), .025, 'Aco', n=5); b.ball((0, .85, 9.98), .07, 'Rubi', seg=8); b.cyl((0, 0, 8.8), .27, .14, 'Grafite', n=22)
b.box((.95, .75, .72), (.62, .5, .85), 'Porcelana', bev=.05); b.box((.95, .49, .8), (.4, .03, .4), 'Carbono', bev=0); b.box((.95, .47, .88), (.3, .02, .06), 'Posicao', bev=0)
g = P('gira'); g.cyl((0, .02, 0), .32, .3, 'Grafite', (H, 0, 0), 22, bev=.03); g.ball((0, -.12, 0), .29, 'Porcelana', (1, 1.5, 1), 18); [pa(g, k * 2 * pi / 3) for k in range(3)]; [g.cyl((.26 * math.sin(k * 2 * pi / 3), -.08, .26 * math.cos(k * 2 * pi / 3)), .15, .2, 'Grafite', (0, k * 2 * pi / 3, 0), 12) for k in range(3)]; save('eolica', b, g)
# Muro: lance de 3,06 que encaixa no vizinho; pilar nas quinas; portão que desce (gira em z 0)
random.seed(88); b = P('base'); b.box((0, 0, .16), (3.04, 1.3, .34), 'Grafite', bev=.05); b.box((0, 0, 1.2), (3.04, .86, 1.9), 'Ceramica', bev=0, ty=.72)
for q in (-1, 1):
    [b.box((x, q * .4, 1.18), (1.4, .16, 1.62), 'Porcelana', (q * .064, 0, 0), .05) for x in (-.76, .76)]; b.box((0, q * .47, 1.15), (.2, .2, 1.95), 'Grafite', (q * .064, 0, 0), .04); [b.box((x, q * .475, 1.72), (1.0, .03, .06), 'Posicao', (q * .064, 0, 0), 0) for x in (-.76, .76)]; [b.box((x, q * .52, .62), (.7, .03, .14), 'Carbono', (q * .064, 0, 0), 0) for x in (-.76, .76)]
    b.box((0, q * .36, 2.42), (3.04, .13, .42), 'Porcelana', bev=.035); b.box((0, q * .435, 2.4), (.62, .03, .16), 'time', bev=0)
b.box((0, 0, 2.2), (3.04, .84, .16), 'Grafite', bev=.03); [b.box((x, 0, 2.29), (.03, .56, .012), 'Carbono', bev=0) for x in (-1.0, 0, 1.0)]; save('muro', b)
random.seed(89); b = P('base'); b.cyl((0, 0, .2), 1.02, .42, 'Grafite', n=8, bev=.06); b.cyl((0, 0, 1.5), .86, 2.3, 'Porcelana', n=8, r2=.72, bev=.05); [b.box((.8 * math.cos(a), .8 * math.sin(a), 1.45), (.07, .16, 1.5), 'Posicao', (0, -.06, a), 0) for a in [pi / 4 + k * H for k in range(4)]]
b.cyl((0, 0, 2.62), .78, .14, 'time', n=8, bev=0); b.cyl((0, 0, 2.86), .96, .36, 'Grafite', n=8, r2=.88, bev=.05); b.cyl((0, 0, 3.12), .5, .2, 'Porcelana', n=8, bev=.04); b.cyl((0, 0, 3.32), .26, .24, 'Posicao', n=12, bev=0); b.cyl((0, 0, 3.48), .34, .1, 'Grafite', n=12, bev=.02); save('pilar', b)
random.seed(90); b = P('base'); b.box((0, 0, .03), (2.0, 1.5, .1), 'Deck', bev=.02); [b.box((-.8 + k * .4, q * .62, .09), (.2, .12, .02), 'Sinal', bev=0) for k in range(5) for q in (-1, 1)]
for q in (-1, 1):
    b.box((q * 1.24, 0, .2), (.62, 1.62, .42), 'Grafite', bev=.05); b.box((q * 1.24, 0, 1.9), (.54, 1.36, 3.1), 'Porcelana', bev=.07, ty=.84)
    for r in (-1, 1): b.box((q * 1.24, r * .65, 1.75), (.24, .1, 2.2), 'Carbono', (r * .035, 0, 0), .02); b.box((q * 1.24, r * .71, 1.75), (.07, .03, 1.9), 'Posicao', (r * .035, 0, 0), 0); b.box((q * 1.24, r * .6, 3.75), (.2, .16, .16), 'Farol', bev=0)
b.box((0, 0, 3.4), (3.04, 1.24, .5), 'Porcelana', bev=.07); b.box((0, 0, 3.7), (2.5, .86, .16), 'Grafite', bev=.04); [b.box((0, r * .63, 3.4), (1.5, .04, .22), 'time', bev=0) or b.box((0, r * .6, 3.13), (1.7, .05, .05), 'Farol', bev=0) for r in (-1, 1)]; b.rod((.9, 0, 3.75), (.9, 0, 4.4), .025, 'Aco', n=5); b.ball((.9, 0, 4.42), .06, 'Rubi', seg=8)
g = P('gira'); g.box((0, 0, 1.5), (1.94, .26, 2.9), 'Ferro', bev=.03)
for r in (-1, 1): [g.box((q * .48, r * .15, .5 + k * .66), (.88, .08, .56), 'Aco' if k % 2 else 'Grafite', bev=.03) for q in (-1, 1) for k in range(4)]; g.box((0, r * .19, 1.5), (.1, .06, 2.8), 'Carbono', bev=0); [g.box((q * .3, r * .2, 1.16), (.5, .03, .12), 'Sinal', (0, q * .6, 0), 0) for q in (-1, 1)]; g.box((0, r * .22, 1.82), (.24, .05, .24), 'Posicao', bev=0)
save('portao', b, g)
# Firewall (gira em y .7, z 4,8): cofre de servidores com exaustores e escudo de placas em órbita
random.seed(91); b = P('base'); patio(b, 6, 6); b.box((0, .75, .42), (5.0, 2.9, .3), 'Grafite', bev=.05)
for i in range(4):
    x = -1.77 + i * 1.18; b.box((x, .8, 1.75), (1.0, 2.3, 2.4), 'Carbono', bev=.04); b.box((x, -.38, 1.75), (.86, .06, 2.2), 'Ferro', bev=.02)
    for k in range(9): c = ('Posicao', 'Posicao', 'Farol', 'Optica')[(i * 5 + k * 3) % 4]; b.box((x - .1, -.42, .84 + k * .23), (.52, .04, .11), 'Carbono', bev=0); b.box((x - .16 + (k * i % 3) * .06, -.445, .84 + k * .23), (.34, .03, .045), c, bev=0); b.box((x + .29, -.43, .84 + k * .23), (.06, .04, .06), c, bev=0)
[b.box((x, .75, 1.75), (.14, 2.66, 2.6), 'Porcelana', bev=.04) for x in (-2.42, -1.18, 0, 1.18, 2.42)]; [b.box((x, -.6, 1.75), (.05, .03, 2.1), 'Posicao', bev=0) for x in (-2.42, 2.42)]
b.box((0, .75, 3.16), (5.2, 2.95, .3), 'Porcelana', bev=.08); b.box((0, -.74, 3.16), (3.4, .04, .14), 'time', bev=0); b.box((0, .75, 3.34), (4.7, 2.4, .1), 'Grafite', bev=.02); friso(b, 0, .75, 5.2, 2.95, 3.0)
for x in (-1.75, 1.75): b.cyl((x, .75, 3.48), .62, .24, 'Porcelana', n=24, bev=.03); b.cyl((x, .75, 3.61), .5, .02, 'Carbono', n=24, bev=0); [b.box((x, .75, 3.63), (.95, .06, .02), 'Aco', (0, 0, k * pi / 4), 0) for k in range(4)]
b.cyl((0, .7, 3.55), .75, .36, 'Grafite', n=8, bev=.05); b.cyl((0, .7, 4.1), .22, .9, 'Porcelana', n=12, r2=.14); b.ring((0, .7, 3.78), .5, .04, 'Posicao', 24, 4); b.ball((0, .7, 4.8), .36, 'Posicao', seg=16)
b.box((0, -1.85, .62), (2.4, .7, .7), 'Porcelana', bev=.07); b.at((0, -1.98, 1.02), (.5, 0, 0)); b.box((0, 0, 0), (2.1, .6, .08), 'Grafite', bev=.02); [b.box((x, 0, .05), (.58, .44, .02), m, bev=0) for x, m in ((-.68, 'Optica'), (0, 'Posicao'), (.68, 'Optica'))]; b.at(); b.box((0, -2.22, .62), (1.4, .03, .1), 'time', bev=0)
for q in (-1, 1): b.cyl((q * 2.2, -1.85, .5), .36, .44, 'Grafite', n=8, bev=.04); b.cyl((q * 2.2, -1.85, 1.25), .17, 1.2, 'Porcelana', n=8, r2=.12, bev=.02); b.ball((q * 2.2, -1.85, 1.95), .17, 'Posicao', seg=10); b.ring((q * 2.2, -1.85, 1.95), .28, .03, 'Aco', 18, 4)
g = P('gira'); g.ring((0, 0, -.52), 1.45, .05, 'Aco', 40, 5); g.ring((0, 0, .52), 1.45, .05, 'Aco', 40, 5)
for k in range(6):
    a = k * pi / 3; g.at((1.45 * math.cos(a), 1.45 * math.sin(a), 0), (0, 0, a)); hx = [(.42 * math.cos(j * pi / 3 + pi / 6), .48 * math.sin(j * pi / 3 + pi / 6)) for j in range(6)]; [g.rod((0, *hx[j]), (0, *hx[(j + 1) % 6]), .045, 'Porcelana', n=5) for j in range(6)]; g.cyl((0, 0, 0), .3, .03, 'Posicao', (0, H, 0), 6, bev=0); g.at()
save('firewall', b, g)
# ---- muralha nas outras eras: paliçada, alvenaria com arame e barreira nuclear
def tronco(b, x, y, h, r=.19, z=0): b.cyl((x, y, z + h / 2), r, h, 'Madeira', (rnd(.03), rnd(.03), rnd(3)), 8, r * .9, 0); b.cyl((x, y, z + h + .16), r * .9, .34, 'Lona', n=8, r2=.03, bev=0)
def saco(b, x, y, z, a=0): b.ball((x, y, z), .3, 'Lona', (1, .6, .45), 8) if not a else b.ball((x, y, z), .3, 'Lona', (.6, 1, .45), 8)
random.seed(92); b = P('base'); b.box((0, 0, .08), (3.06, 1.1, .2), 'Terra', bev=.05); [tronco(b, -1.34 + k * .383, rnd(.04), 2.15 + rnd(.16)) for k in range(8)]
for q in (-1, 1): [b.box((0, q * .22, z), (3.06, .1, .17), 'Madeira', bev=0) for z in (.75, 1.65)]; [saco(b, -1.2 + k * .6, q * .42, .28) for k in range(5)]; [saco(b, -.9 + k * .6, q * .4, .5) for k in (0, 1, 3)]
b.box((.75, -.29, 1.2), (.85, .05, 1.15), 'Chapa', (0, .04, 0), 0); [b.box((.45 + k * .2, -.325, 1.2), (.06, .04, 1.1), 'Ferrugem' if k % 2 else 'Chapa', (0, .04, 0), 0) for k in range(4)]; b.box((-.7, .29, 1.25), (.8, .05, 1.0), 'Ferrugem', (0, -.05, 0), 0); b.box((-.75, -.29, 1.65), (.5, .03, .3), 'time', bev=0); b.box((.2, .3, 1.65), (.5, .03, .3), 'time', bev=0); save('muro_e0', b)
random.seed(93); b = P('base'); b.box((0, 0, .08), (1.9, 1.9, .2), 'Terra', bev=.06); [tronco(b, q * .42, r * .42, 2.7 + rnd(.1), .24) for q in (-1, 1) for r in (-1, 1)]; [b.box((0, 0, z), (1.2, 1.2, .16), 'Madeira', bev=0) for z in (.8, 1.7, 2.45)]
for q in (-1, 1): b.box((q * .5, 0, 1.25), (.06, .75, .8), 'Chapa', bev=0); b.box((0, q * .5, 1.25), (.75, .06, .8), 'Ferrugem', bev=0); b.box((0, q * .62, 2.1), (.45, .03, .5), 'time', bev=0); b.box((q * .62, 0, 2.1), (.03, .45, .5), 'time', bev=0)
b.rod((0, 0, 2.5), (0, 0, 3.15), .06, 'Madeira', n=6); b.cyl((0, 0, 3.2), .2, .16, 'Ferrugem', n=8, r2=.26, bev=0); b.cyl((0, 0, 3.4), .2, .3, 'Farol', n=8, r2=.03, bev=0); save('pilar_e0', b)
random.seed(94); b = P('base'); b.box((0, 0, .06), (3.06, 1.5, .16), 'Terra', bev=.05)
for q in (-1, 1): [tronco(b, q * 1.22, r * .36, 3.2 + rnd(.1), .25) for r in (-1, 1)]; [b.box((q * 1.22, 0, z), (.62, 1.0, .14), 'Madeira', bev=0) for z in (.8, 1.9)]; [saco(b, q * 1.25, r * .75, .3) for r in (-1, 1)]; b.box((0, q * .3, 2.98), (3.0, .16, .26), 'Madeira', bev=0); b.box((0, q * .41, 2.7), (.8, .03, .55), 'time', bev=0); b.cyl((q * .85, -.45, 2.75), .09, .2, 'Farol', n=8, bev=0)
b.box((0, 0, 3.16), (2.7, .9, .08), 'Chapa', (.05, 0, 0), 0); [b.box((-1.2 + k * .4, 0, 3.21), (.08, .92, .04), 'Ferrugem', (.05, 0, 0), 0) for k in range(7)]
g = P('gira'); [g.box((-.8 + k * .32, 0, 1.4 + rnd(.05)), (.3, .14, 2.6), 'Madeira', bev=.02) for k in range(6)]
for r in (-1, 1): [g.box((0, r * .1, z), (1.9, .07, .16), 'Ferrugem', bev=0) for z in (.5, 2.3)]; g.box((0, r * .1, 1.4), (2.3, .06, .15), 'Lona', (0, .8, 0), 0)
save('portao_e0', b, g)
random.seed(95); b = P('base'); b.box((0, 0, .2), (3.06, 1.1, .42), 'Concreto', bev=.04); b.box((0, 0, 1.25), (3.06, .62, 1.75), 'Tijolo', bev=0)
for q in (-1, 1):
    [b.box((-1.53 + (k + .5) * 3.06 / 5 + (.15 if j % 2 else 0) - .08, q * .315, .56 + j * .22), (.36, .03, .1), 'Ferro' if (k * 3 + j * 5) % 11 == 0 else 'Ferrugem', bev=0) for k in range(5) for j in range(7) if (k + j * 2) % 3]
    b.box((0, q * .34, 1.2), (.34, .16, 1.75), 'Concreto', bev=.03); b.box((0, q * .43, 1.6), (.2, .03, .34), 'time', bev=0); [b.box((x, q * .3, .5), (1.3, .1, .12), 'Concreto', bev=0) for x in (-.8, .8)]
b.box((0, 0, 2.2), (3.06, .86, .2), 'Concreto', bev=.04); [b.rod((x, 0, 2.25), (x, r * .22, 2.85), .03, 'Ferro', n=4) for x in (-1.02, 0, 1.02) for r in (-1, 1)]; [b.rod((-1.53, r * u, z), (1.53, r * u, z), .014, 'Aco', n=3) for r in (-1, 1) for u, z in ((.1, 2.5), (.2, 2.8))]; [b.box((-1.4 + k * .28, (-1) ** k * .2, 2.8), (.02, .1, .1), 'Aco', (.7, 0, .5), 0) for k in range(11)]; save('muro_e1', b)
random.seed(96); b = P('base'); b.box((0, 0, .26), (1.8, 1.8, .54), 'Concreto', bev=.05); b.box((0, 0, 1.55), (1.25, 1.25, 2.3), 'Tijolo', bev=0); [b.box((q * .6, r * .6, 1.55), (.26, .26, 2.3), 'Concreto', bev=.03) for q in (-1, 1) for r in (-1, 1)]; b.box((0, 0, 2.8), (1.65, 1.65, .26), 'Concreto', bev=.05); b.box((0, 0, 3.0), (1.2, 1.2, .16), 'Telha', bev=.03)
for q in (-1, 1): b.box((0, q * .64, 1.75), (.5, .04, .5), 'time', bev=0); b.box((q * .64, 0, 1.75), (.04, .5, .5), 'time', bev=0); b.box((0, q * .64, 1.05), (.5, .04, .12), 'Carbono', bev=0)
b.cyl((0, 0, 3.16), .3, .18, 'Ferro', n=12); b.cyl((0, 0, 3.36), .2, .26, 'Farol', n=10, bev=0); b.cyl((0, 0, 3.54), .28, .1, 'Ferro', n=12, r2=.1, bev=0); save('pilar_e1', b)
random.seed(97); b = P('base'); b.box((0, 0, .06), (3.06, 1.6, .14), 'Concreto', bev=.03)
for q in (-1, 1):
    b.box((q * 1.24, 0, .3), (.62, 1.5, .5), 'Concreto', bev=.04); b.box((q * 1.24, 0, 1.75), (.56, 1.2, 2.9), 'Tijolo', bev=0); [b.box((q * 1.24, r * .6, 1.75), (.24, .12, 2.9), 'Concreto', bev=.02) for r in (-1, 1)]; b.box((q * 1.24, 0, 3.3), (.72, 1.45, .22), 'Concreto', bev=.04); [b.cyl((q * 1.24, r * .4, 3.5), .12, .2, 'Farol', n=8, bev=0) for r in (-1, 1)]
    b.box((0, q * .36, 3.25), (1.9, .1, .42), 'Ferro', bev=.02); [b.box((-.8 + k * .32, q * .42, 3.25), (.07, .04, .4), 'Aco', bev=0) for k in range(6)]; b.box((0, q * .44, 3.25), (.9, .04, .26), 'time', bev=0); [b.box((-.8 + k * .4, q * .66, .14), (.2, .12, .02), 'Sinal', bev=0) for k in range(5)]
b.box((0, 0, 3.48), (2.0, .8, .08), 'Telha', bev=0); g = P('gira'); g.box((0, 0, 1.5), (1.94, .16, 2.9), 'Ferro', bev=.02)
for r in (-1, 1): [g.box((-.88 + k * .16, r * .1, 1.5), (.07, .06, 2.8), 'Aco' if k % 4 == 0 else 'Ferro', bev=0) for k in range(12)]; [g.box((0, r * .14, z), (1.9, .05, .16), 'Carbono', bev=0) for z in (.4, 2.6)]; g.box((0, r * .14, 1.2), (1.9, .05, .3), 'Carbono', bev=0); [g.box((-.76 + k * .38, r * .17, 1.2), (.14, .02, .36), 'Sinal', (0, .6, 0), 0) for k in range(5)]
save('portao_e1', b, g)
random.seed(98); b = P('base'); b.box((0, 0, .2), (3.04, 1.44, .42), 'Carbono', bev=.06); b.box((0, 0, 1.35), (3.04, .5, 2.1), 'Uranio', bev=0)
for q in (-1, 1): [b.box((x, q * .42, 1.32), (.9, .3, 2.0), 'Porcelana', (q * .1, 0, 0), .07) for x in (-1.01, 0, 1.01)]; [b.box((x, q * .57, 1.0), (.5, .04, .5), 'Grafite', (q * .1, 0, 0), .01) for x in (-1.01, 0, 1.01)]; b.box((0, q * .3, 2.46), (3.04, .16, .3), 'Porcelana', bev=.04); [b.box((x, q * .53, 1.75), (.5, .03, .12), 'time', (q * .1, 0, 0), 0) for x in (-1.01, 0, 1.01)]
b.box((0, 0, 2.4), (3.04, .5, .16), 'Grafite', bev=.02); [b.rod((x, 0, 2.4), (x, 0, 3.2), .07, 'Porcelana', .045, 8) for x in (-1.01, 0, 1.01)]; [b.rod((-1.53, 0, z), (1.53, 0, z), .03, 'Uranio', n=5) for z in (2.75, 3.08)]; save('muro_e3', b)
random.seed(99); b = P('base'); b.cyl((0, 0, .22), 1.12, .46, 'Carbono', n=8, bev=.06); b.cyl((0, 0, 1.6), .55, 2.4, 'Uranio', n=12, bev=0); [b.box((.68 * math.cos(a), .68 * math.sin(a), 1.6), (.36, .62, 2.5), 'Porcelana', (0, -.06, a), .06) or b.box((.88 * math.cos(a), .88 * math.sin(a), 1.7), (.05, .14, 1.4), 'Uranio', (0, -.06, a), 0) for a in [pi / 4 + k * H for k in range(4)]]
b.cyl((0, 0, 2.95), 1.0, .36, 'Grafite', n=8, r2=.86, bev=.05); b.cyl((0, 0, 2.72), .93, .1, 'time', n=8, bev=0); b.rod((0, 0, 3.1), (0, 0, 4.1), .22, 'Porcelana', .08, 10); [b.ring((0, 0, z), r, .035, 'Uranio', 20, 4) for z, r in ((3.45, .42), (3.75, .33))]; b.ball((0, 0, 4.2), .17, 'Uranio', seg=12); save('pilar_e3', b)
random.seed(100); b = P('base'); b.box((0, 0, .03), (2.0, 1.6, .1), 'Deck', bev=.02); [b.box((-.8 + k * .4, q * .66, .09), (.2, .12, .02), 'Uranio', bev=0) for k in range(5) for q in (-1, 1)]
for q in (-1, 1):
    b.box((q * 1.24, 0, .24), (.64, 1.8, .5), 'Carbono', bev=.05); b.box((q * 1.24, 0, 2.05), (.56, 1.44, 3.3), 'Porcelana', bev=.08, ty=.76)
    for r in (-1, 1): b.box((q * 1.24, r * .64, 1.9), (.28, .1, 2.5), 'Carbono', (r * .052, 0, 0), .02); b.box((q * 1.24, r * .7, 1.9), (.1, .03, 2.2), 'Uranio', (r * .052, 0, 0), 0)
    b.rod((q * 1.24, 0, 3.7), (q * 1.24, 0, 4.7), .16, 'Porcelana', .05, 8); b.ring((q * 1.24, 0, 4.1), .3, .035, 'Uranio', 18, 4); b.ball((q * 1.24, 0, 4.76), .13, 'Uranio', seg=10); b.box((0, q * .61, 3.6), (1.4, .05, .24), 'time', bev=0)
b.box((0, 0, 3.6), (3.04, 1.2, .56), 'Porcelana', bev=.08); b.box((0, 0, 3.92), (2.0, .8, .14), 'Grafite', bev=.04); g = P('gira'); g.box((0, 0, 1.5), (1.94, .2, 2.95), 'Carbono', bev=.03)
for r in (-1, 1): [g.box((q * .5, r * .14, .55 + k * .95), (.84, .1, .82), 'Grafite', bev=.04) for q in (-1, 1) for k in range(3)]; g.box((0, r * .16, 1.5), (.08, .06, 2.8), 'Uranio', bev=0); [g.cyl((0, r * .2, 1.5), R, .05 + e, m, (H, 0, 0), 6, bev=0) for R, m, e in ((.42, 'Porcelana', 0), (.28, 'Uranio', .02))]
save('portao_e3', b, g)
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
        o.hide_render = False; l = POS.get(f.split('_e')[0], {}).get(o.name.split('.')[0])
        if l: o.location = l[0][:3]
    if f == 'bastiao_e3': continue  # só o acréscimo; o ícone é o da Bastião
    antes = set(bpy.data.objects); icone(f, obs, 1, {}, None)
    for o in set(bpy.data.objects) - antes: bpy.data.objects.remove(o)
    print('PREDIO', f, sum(len(o.data.polygons) for o in obs), flush=True)
