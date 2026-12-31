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
braco(b, -1.8, -2.0, -H); braco(b, .3, -2.0, -H - .3); braco(b, 3.3, -3.0, pi, 1.25); [caixote(b, 3.3, 3.2 - k * 1.3, .28, m) for k, m in enumerate(('Porcelana', 'time', 'Ceramica'))]; save('robotica', b)
# Porto: cais de concreto, píeres iluminados e pórtico de contêineres
random.seed(42); b = P('base'); b.box((0, 1.3, .1), (8.9, 6.2, .5), 'Deck', bev=.08); b.box((0, 1.3, .36), (8.3, 5.6, .05), 'Ceramica', bev=0); [b.box((0, 1.3 + q * 3.02, .33), (8.2, .07, .05), 'Posicao', bev=0) for q in (-1, 1)]
for x in (-3.2, 3.2):
    b.box((x, -3.0, .12), (1.9, 3.0, .3), 'Grafite', bev=.05); b.box((x, -3.0, .28), (1.6, 2.8, .04), 'Ceramica', bev=0); [b.cyl((x + q * .8, -2.0 - i * 1.15, -.5), .17, 1.5, 'Aco', n=12) for q in (-1, 1) for i in range(3)]; [b.box((x + q * .9, -3.0, .3), (.06, 2.7, .05), 'Farol', bev=0) for q in (-1, 1)]; [b.cyl((x + q * .65, -4.2, .42), .1, .26, 'Sinal', n=10) for q in (-1, 1)]
t = bloco(b, -2.2, 2.4, 4.0, 3.2, 2.0, .36); tecnico(b, -2.2, 2.4, t, 3.6, 2.8); porta(b, -2.2, .76, 2.0, 1.6, .36); vidros(b, -.18, 2.4, 1.6, 2.6, .5, 4, 1); vidros(b, -4.22, 2.4, 1.6, 2.6, .5, 4, 3); b.cyl((-3.4, 3.2, t + .9), .5, 1.8, 'Porcelana', n=20, r2=.42); b.cyl((-3.4, 3.2, t + 2.1), .7, .6, 'Optica', n=20, r2=.8); b.cyl((-3.4, 3.2, t + 2.46), .86, .14, 'Grafite', n=20); b.ball((-3.4, 3.2, t + 2.65), .13, 'Rubi', seg=8)
for x in (1.0, 3.9):
    for y in (3.6, -.9): b.box((x, y, 2.3), (.26, .26, 4.0), 'Sinal', bev=.04)
    b.box((x, 1.35, 4.35), (.26, 4.8, .3), 'Sinal', bev=.04)
for q in (-.35, .35): b.box((2.45 + q, -.5, 4.62), (.18, 8.0, .26), 'Porcelana', bev=.03)
b.box((2.45, -2.8, 4.35), (.9, .8, .4), 'Grafite', bev=.05); [b.rod((2.45 + q, -2.8, 4.2), (2.45 + q, -2.8, 2.6), .02, 'Carbono', n=4) for q in (-.3, .3)]; caixote(b, 2.45, -2.8, 1.8, 'time'); [caixote(b, 2.45, 3.0 - i * 1.1, .38 + z * .8, m) for i, z, m in ((0, 0, 'Oliva'), (1, 0, 'Porcelana'), (2, 0, 'Sinal'), (0, 1, 'time'), (1, 1, 'Ceramica'))]; save('porto', b)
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
