# Cenário futurista: cidade no horizonte e equipamentos espalhados pelo mapa, no acabamento da base Bastião.
# blender -b --factory-startup --python-exit-code 1 -P Art/cenario_hd.py
import os
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'predios_hd.py')
_t = open(SRC).read(); exec(compile(_t[:_t.index('\nrandom.seed(31)')].replace('__file__', repr(SRC)), SRC, 'exec'))
random.seed(77)
def faixa(b, x, y, z, w, d, m='Posicao', h=.12):  # anel de luz em volta de um andar
    for q in (-1, 1): b.box((x, y + q * d / 2, z), (w + .06, .08, h), m, bev=0); b.box((x + q * w / 2, y, z), (.08, d + .06, h), m, bev=0)
def andares(b, x, y, z, w, d, h, passo=1.5):  # corpo de torre: vidro escuro, lajes claras e janelas acesas
    b.box((x, y, z + h / 2), (w, d, h), 'Optica', bev=.05); n = int(h / passo)
    for i in range(n + 1): b.box((x, y, z + i * h / n), (w + .22, d + .22, .2), 'Porcelana' if i % 4 else 'Grafite', bev=0)
    for f, (L, D) in enumerate(((w, d), (d, w), (w, d), (d, w))):
        a = f * H; c, s = math.cos(a), math.sin(a); k = max(2, int(L / 1.3))
        for i in range(n):
            for j in range(k):
                if random.random() < .34:
                    u = -L / 2 + (j + .5) * L / k; b.box((x + u * c + (D / 2 + .02) * s, y + u * s - (D / 2 + .02) * c, z + (i + .5) * h / n), (L / k * .8, .05, h / n * .5), 'Farol' if random.random() < .6 else 'Posicao', (0, 0, a), 0)
    for q in (-1, 1):
        for r in (-1, 1): b.box((x + q * w / 2, y + r * d / 2, z + h / 2), (.42, .42, h + .3), 'Porcelana', bev=0)
def base(b, w, d): b.box((0, 0, .3), (w, d, 1.6), 'Deck', bev=.15); faixa(b, 0, 0, .95, w, d)

# Torre escalonada com heliponto
b = P('base'); base(b, 9, 9); andares(b, 0, 0, 1, 7, 7, 10); faixa(b, 0, 0, 11.3, 7.3, 7.3); andares(b, -.6, .5, 11, 5.2, 5.2, 8); andares(b, -1.1, .9, 19, 3.2, 3.2, 6); faixa(b, -1.1, .9, 25.2, 3.4, 3.4); b.cyl((1.9, -1.9, 11.5), 1.7, .25, 'Grafite', n=28); b.ring((1.9, -1.9, 11.66), 1.5, .06, 'Farol', 28, 4)
b.rod((-1.1, .9, 25), (-1.1, .9, 30), .1, 'Aco', .03, 6); b.ball((-1.1, .9, 30), .2, 'Rubi', seg=8); save('torre0', b)
# Torre cilíndrica com anéis flutuantes
b = P('base'); b.cyl((0, 0, .4), 4.6, 1.6, 'Deck', n=32, bev=.15); b.ring((0, 0, 1.2), 4.4, .07, 'Posicao', 40, 4); b.cyl((0, 0, 11), 2.7, 20, 'Optica', n=28, r2=2.0)
for i in range(14): r = 2.7 - .7 * i / 14; b.cyl((0, 0, 1.4 + i * 1.42), r + .16, .24, 'Porcelana' if i % 3 else 'Grafite', n=28)
for i in range(13):
    for j in range(14):
        if random.random() < .33: a = j * pi / 7; r = 2.68 - .7 * i / 14; b.box((r * math.cos(a), r * math.sin(a), 2.1 + i * 1.42), (.06, .85, .7), 'Farol' if random.random() < .6 else 'Posicao', (0, 0, a), 0)
for z, R in ((9, 4.0), (15.5, 3.5)): b.ring((0, 0, z), R, .2, 'Porcelana', 44, 6); b.ring((0, 0, z - .2), R, .08, 'Posicao', 44, 4); [b.rod((0, 0, z), (R * math.cos(k * H), R * math.sin(k * H), z), .08, 'Aco', n=5) for k in range(4)]
b.cyl((0, 0, 21.6), 2.5, 1.4, 'Porcelana', n=28, r2=1.2, bev=.1); b.rod((0, 0, 22), (0, 0, 27), .09, 'Aco', .03, 6); b.ball((0, 0, 27), .2, 'Rubi', seg=8); save('torre1', b)
# Torres gêmeas ligadas por passarela
b = P('base'); base(b, 12, 7); andares(b, -3.6, 0, 1, 3.8, 4.8, 17); andares(b, 3.6, 0, 1, 3.8, 4.8, 13); faixa(b, -3.6, 0, 18.2, 4, 5); faixa(b, 3.6, 0, 14.2, 4, 5); b.box((0, 0, 9.4), (4, 1.8, 1.5), 'Porcelana', bev=.1); [b.box((0, q * .93, 9.5), (3.5, .05, .7), 'Farol', bev=0) for q in (-1, 1)]; tecnico(b, -3.6, 0, 18.1, 3.4, 4.2); tecnico(b, 3.6, 0, 14.1, 3.4, 4.2); save('torre2', b)
# Domo habitado, baixo: não tampa a vista de quem está perto da câmera
b = P('base'); b.cyl((0, 0, .3), 5.2, 1.5, 'Deck', n=36, bev=.12); b.ring((0, 0, 1.08), 5.0, .06, 'Posicao', 44, 4); b.cyl((0, 0, 1.4), 4.5, .8, 'Porcelana', n=36, bev=.08); b.ball((0, 0, 1.5), 4.1, 'Optica', (1, 1, .72), 32)
for k in range(6): a = k * pi / 6; pts = [(4.16 * math.cos(t) * math.cos(a), 4.16 * math.cos(t) * math.sin(a), 1.5 + 3.0 * math.sin(t)) for t in [i * pi / 12 for i in range(13)]]; [b.rod(p, q, .08, 'Porcelana', n=5) for p, q in zip(pts, pts[1:])]
b.ring((0, 0, 3.0), 3.62, .07, 'Farol', 40, 4); b.cyl((0, 0, 4.55), .8, .35, 'Grafite', n=20); b.ball((0, 0, 4.8), .2, 'Posicao', seg=8); [vidros(b, 0, q * 4.46, 1.4, 1.8, .45, 3, 0 if q < 0 else 2) for q in (-1, 1)]; save('domo', b)
# Gerador de fusão, baixo
b = P('base'); base(b, 7, 7); b.ball((0, 0, 2.7), 1.25, 'Posicao', seg=20); [b.ring((0, 0, 2.7 + z), R, .16, 'Porcelana', 36, 6) for z, R in ((-.8, 1.5), (0, 1.85), (.8, 1.5))]
for k in range(4): a = k * H + pi / 4; c, s = math.cos(a), math.sin(a); b.box((2.0 * c, 2.0 * s, 2.5), (.5, .7, 3.2), 'Porcelana', (0, 0, a), .08); b.box((2.27 * c, 2.27 * s, 2.5), (.05, .16, 2.4), 'Farol', (0, 0, a), 0); b.rod((2.2 * c, 2.2 * s, 1.1), (3.3 * c, 3.3 * s, 1.1), .16, 'Aco', n=8)
save('gerador', b)

# ---------- peças pequenas, dentro do mapa ----------
b = P('base'); b.cyl((0, 0, .1), .32, .3, 'Grafite', n=12, bev=.03); b.box((0, 0, 1.6), (.16, .2, 2.9), 'Porcelana', bev=.03, t=.7); b.box((0, -.11, 1.5), (.05, .03, 2.2), 'Posicao', bev=0); b.box((0, -.42, 3.02), (.2, 1.0, .1), 'Grafite', bev=.03); b.box((0, -.5, 2.95), (.13, .75, .04), 'Posicao', bev=0); save('luminaria', b)
b = P('base'); b.cyl((0, 0, .08), .34, .22, 'Deck', n=8, bev=.03); b.cyl((0, 0, .34), .2, .36, 'Porcelana', n=8, r2=.14, bev=.02); b.ring((0, 0, .46), .19, .035, 'Posicao', 16, 4); b.ball((0, 0, .58), .09, 'Posicao', seg=8); save('baliza', b)
b = P('base'); b.cyl((0, 0, .15), .85, .4, 'Deck', n=6, bev=.05); b.ring((0, 0, .36), .72, .03, 'Posicao', 24, 4); b.box((0, 0, 1.9), (.62, .62, 3.2), 'Carbono', bev=.06, t=.6)
for k in range(4): a = k * H; b.box((.27 * math.cos(a), .27 * math.sin(a), 1.9), (.05, .12, 2.5), 'Posicao', (0, -.04, a), 0)
b.ring((0, 0, 2.5), .75, .06, 'Porcelana', 28, 5); b.ring((0, 0, 3.05), .58, .05, 'Porcelana', 28, 5); b.ball((0, 0, 3.85), .22, 'Posicao', seg=10); save('obelisco', b)
b = P('base'); b.cyl((0, 0, .15), .7, .4, 'Deck', n=8, bev=.05); b.rod((0, 0, .3), (0, 0, 2.2), .11, 'Porcelana', .07, 8); X = Euler((.7, 0, .4)).to_matrix(); c = Vector((0, 0, 2.4)); b.cyl(c, .28, .4, 'Porcelana', X, 24, 1.15, 0); b.cyl(c + X @ Vector((0, 0, .21)), 1.05, .03, 'Grafite', X, 24, None, 0); b.rod(c, c + X @ Vector((0, 0, 1.0)), .03, 'Aco', n=5); b.ball(c + X @ Vector((0, 0, 1.0)), .09, 'Rubi', seg=8); b.box((.45, .3, .6), (.5, .4, .7), 'Ceramica', bev=.04); b.box((.45, .09, .7), (.3, .03, .14), 'Posicao', bev=0); save('sensor', b)

# ---------- árvores futuristas: tronco de estrutura branca e copa viva ----------
def tufo(b, p, R, n):
    for _ in range(n):
        d = Vector((rnd(1), rnd(1), rnd(.6) + .45)).normalized(); c = Vector(p) + Vector((d.x, d.y, d.z * .6)) * R * random.uniform(.55, 1.0); q = (d + Vector((rnd(.5), rnd(.5), rnd(.4)))).normalized(); u = q.cross(Vector((rnd(1), rnd(1), rnd(1)))).normalized(); v = q.cross(u); L = random.uniform(.17, .28); bm = bmesh.new(); ps = [c - u * L, c + v * L * .6, c + u * L * 1.1, c - v * L * .6]
        for f in (ps, ps[::-1]): bm.faces.new([bm.verts.new(x) for x in f])
        b.put(bm, 'leaf' if random.random() < .7 else 'leaf2', (0, 0, 0), (0, 0, 0), 0, False)
# superárvore: costelas que se abrem em leque, com anel de luz
random.seed(91); b = P('arvore'); N = 9; perfil = [(.34, 0), (.2, .9), (.17, 1.9), (.34, 2.8), (.85, 3.5), (1.45, 3.85)]
for k in range(N): a = k * 2 * pi / N; pts = [(r * math.cos(a + z * .22), r * math.sin(a + z * .22), z) for r, z in perfil]; [b.rod(p, q, .045, 'Porcelana', .04, 5) for p, q in zip(pts, pts[1:])]
b.cyl((0, 0, 1.4), .13, 2.8, 'Grafite', n=8); b.ring((0, 0, 1.0), .22, .03, 'Posicao', 14, 4); b.ring((0, 0, 1.9), .2, .03, 'Posicao', 14, 4); b.ring((0, 0, 3.83), 1.42, .045, 'Posicao', 26, 4); tufo(b, (0, 0, 3.75), .9, 70)
for k in range(7): a = k * 2 * pi / 7 + .3; tufo(b, (1.0 * math.cos(a), 1.0 * math.sin(a), 3.85), .55, 38)
save('arvore4', b)
# pinheiro em discos: andares de folhas com luz por baixo
random.seed(92); b = P('arvore'); b.cyl((0, 0, 2.4), .15, 4.8, 'Porcelana', n=8, r2=.05); b.cyl((0, 0, .12), .28, .3, 'Grafite', n=8)
for i, (z, R) in enumerate(((1.3, 1.25), (2.2, 1.05), (3.1, .8), (3.95, .55), (4.65, .3))): b.ring((0, 0, z - .1), R * .62, .03, 'Posicao', 18, 4); [b.rod((0, 0, z - .1), (R * .62 * math.cos(k * 2.1 + i), R * .62 * math.sin(k * 2.1 + i), z - .1), .025, 'Porcelana', n=4) for k in range(3)]; [tufo(b, (R * .62 * math.cos(k * 2 * pi / 6 + i), R * .62 * math.sin(k * 2 * pi / 6 + i), z), R * .42, 16) for k in range(6)]
b.ball((0, 0, 5.1), .09, 'Posicao', seg=8); save('arvore5', b)

for f, obs in FILES.items():
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]
    bpy.ops.export_scene.gltf(filepath=f'{JOGO}/models/{f}.glb', use_selection=True, export_apply=True, export_vertex_color='NONE', export_texcoords=False, export_animations=False, export_yup=True)
    print('CENARIO', f, sum(len(o.data.polygons) for o in obs), flush=True)
