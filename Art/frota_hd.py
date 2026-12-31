# Frota de transporte e naves no acabamento do Atlas e das construções: cascos curvos, vidros e faixas que seguem a superfície.
# blender -b --factory-startup -P Art/frota_hd.py -- [levitador sentinela barco aviao nave interceptor]
import sys, os
AQUI = os.path.dirname(os.path.abspath(__file__)); _args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
_src = open(AQUI + '/predios_hd.py').read(); exec(_src[:_src.index('\nrandom.seed(31)')].replace('__file__', repr(AQUI + '/predios_hd.py'))); QUAIS = _args
random.seed(7)
def _em(S, y):  # seção do casco na posição y: meia largura, base, topo, quadratura
    y = max(S[0][0], min(S[-1][0], y))
    for A, B in zip(S, S[1:]):
        if y <= B[0]: t = (y - A[0]) / (B[0] - A[0]); return [A[i] + (B[i] - A[i]) * t for i in range(1, 5)]
def _pt(S, y, a, off=0):
    w, z0, z1, e = _em(S, y); c, s = math.cos(a), math.sin(a); f = lambda v: math.copysign(abs(v) ** (2 / e), v); h = (z1 - z0) / 2; return Vector(((w + off) * f(c), y, (z0 + z1) / 2 + (h + off) * f(s)))
def casco(b, S, m, n=28):
    bm = bmesh.new(); V = [[bm.verts.new(_pt(S, s[0], 2 * pi * i / n)) for i in range(n)] for s in S]
    for A, B in zip(V, V[1:]): [bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i])) for i in range(n)]
    bm.faces.new(V[0][::-1]); bm.faces.new(V[-1]); b.put(bm, m, (0, 0, 0), (0, 0, 0), 0, True)
def placa(b, S, y0, y1, a0, a1, m, off=.02, dois=True, na=5):  # chapa colada no casco entre dois ângulos (0 = direita, pi/2 = topo)
    ys = [y0] + [s[0] for s in S if y0 + .01 < s[0] < y1 - .01] + [y1]
    for lado in ((0, 1) if dois else (0,)):
        g = lambda k: (lambda a: pi - a if lado else a)(a0 + (a1 - a0) * k / na); bm = bmesh.new(); F, D = [[[bm.verts.new(_pt(S, y, g(k), o)) for k in range(na + 1)] for y in ys] for o in (off, -.04)]
        for i in range(len(ys) - 1):
            for k in range(na): bm.faces.new((F[i][k], F[i][k + 1], F[i + 1][k + 1], F[i + 1][k])); bm.faces.new((D[i][k], D[i + 1][k], D[i + 1][k + 1], D[i][k + 1]))
            for k in (0, na): bm.faces.new((F[i][k], F[i + 1][k], D[i + 1][k], D[i][k]))
        for i in (0, -1): [bm.faces.new((F[i][k], D[i][k], D[i][k + 1], F[i][k + 1])) for k in range(na)]
        b.put(bm, m, (0, 0, 0), (0, 0, 0), 0, False)
def torno(b, p, Q, m, rot=(0, 0, 0), n=28):  # perfil fechado [(raio, altura)] girado em volta do eixo z
    bm = bmesh.new(); V = [[bm.verts.new((r * math.cos(2 * pi * i / n), r * math.sin(2 * pi * i / n), z)) for r, z in Q] for i in range(n)]; q = len(Q)
    for i in range(n): [bm.faces.new((V[i][k], V[(i + 1) % n][k], V[(i + 1) % n][(k + 1) % q], V[i][(k + 1) % q])) for k in range(q)]
    b.put(bm, m, p, rot, 0, True)
def aba(b, p, c0, q, c1, t, m, t1=None):  # asa ou leme em perfil fino, da raiz p à ponta q (bordo de ataque), cordas c0 e c1 para trás
    p, q = Vector(p), Vector(q); d = (q - p); d.y = 0; nrm = d.normalized().cross(Vector((0, 1, 0))); t1 = t * .5 if t1 is None else t1; bm = bmesh.new()
    A, B = [[bm.verts.new(o + Vector((0, c * u, 0)) + nrm * h * v) for u, v in ((0, 0), (.18, .8), (.5, 1), (1, .12), (1, -.12), (.5, -1), (.18, -.8))] for o, c, h in ((p, c0, t), (q, c1, t1))]
    [bm.faces.new((A[k], A[(k + 1) % 7], B[(k + 1) % 7], B[k])) for k in range(7)]; bm.faces.new(A[::-1]); bm.faces.new(B); b.put(bm, m, (0, 0, 0), (0, 0, 0), 0, False)
L2 = (-1, 1)
def colchao(b, x, y, z, r):  # sustentador magnético
    torno(b, (x, y, z), [(r * .55, .12), (r * .92, .13), (r, .04), (r, -.08), (r * .85, -.16), (r * .55, -.12)], 'Grafite'); b.cyl((x, y, z + .02), r * .56, .2, 'Porcelana', n=24, bev=.03); b.ring((x, y, z - .13), r * .8, .05, 'Posicao', 28, 5); b.ring((x, y, z + .125), r * .74, .022, 'Posicao', 28, 4); b.cyl((x, y, z + .13), r * .22, .05, 'time', n=16, bev=0)

# Transporte magnético: vagão panorâmico para oito
b = P('corpo'); C_ = [(-3.2, .72, .62, .98, 2.6), (-2.95, .98, .46, 1.24, 3), (-2.2, 1.12, .4, 1.86, 3.4), (-1.5, 1.16, .38, 2.2, 3.8), (1.9, 1.16, .38, 2.22, 3.8), (2.75, 1.08, .46, 2.08, 3.6), (3.1, .86, .62, 1.8, 3)]
casco(b, C_, 'Porcelana'); placa(b, C_, -3.1, 3.0, -1.35, -.42, 'Grafite', .025); placa(b, C_, -2.6, -1.62, .5, pi - .5, 'Optica', .03, False, 10); placa(b, C_, -1.42, 2.6, .16, .78, 'Carbono', .02)
for i in range(5): placa(b, C_, -1.34 + i * .78, -.68 + i * .78, .2, .74, 'Optica', .045)
placa(b, C_, -2.7, 2.9, -.3, -.12, 'time', .03); placa(b, C_, -3.12, -2.98, -.1, .5, 'Posicao', .03); placa(b, C_, 2.98, 3.09, -.2, .5, 'Rubi', .03); placa(b, C_, .28, 1.0, -.4, .1, 'Aco', .04)
b.box((0, .3, 2.24), (1.2, 2.5, .1), 'Grafite', bev=.03); [b.box((0, -.55 + k * .85, 2.3), (1.0, .72, .05), 'Solar', bev=0) for k in range(3)]; b.box((0, 2.05, 2.26), (.7, .5, .14), 'Aco', bev=.04); b.rod((.4, 2.1, 2.3), (.4, 2.1, 2.95), .018, 'Aco', n=5)
for s in L2:
    for y in (-1.75, 1.75): b.box((s * 1.15, y, .56), (.7, .5, .2), 'Aco', bev=.05); colchao(b, s * 1.5, y, .5, .68)
save('levitador', b)

# Tanque magnético: casco baixo em cunha e torre de canhões duplos (arma em y ,25 e z 1,32)
b = P('corpo'); C_ = [(-3.1, .85, .5, .78, 4), (-2.6, 1.12, .38, 1.0, 5), (-1.5, 1.24, .34, 1.26, 5), (1.8, 1.26, .34, 1.34, 5), (2.75, 1.15, .45, 1.24, 5), (3.05, .95, .6, 1.08, 4)]
casco(b, C_, 'Porcelana'); placa(b, C_, -3.0, 3.0, -1.3, -.5, 'Carbono', .03); placa(b, C_, -2.9, -1.7, .9, pi - .9, 'Grafite', .035, False, 6); placa(b, C_, -1.4, 1.7, 1.0, pi - 1.0, 'Grafite', .02, False, 6); placa(b, C_, -2.4, 2.6, -.2, .12, 'time', .03); placa(b, C_, -3.02, -2.86, -.1, .7, 'Posicao', .03); placa(b, C_, 2.9, 3.04, -.2, .6, 'Rubi', .03)
for k in range(5): b.box((0, 1.95 + k * .17, 1.34 - k * .012), (1.3, .08, .07), 'Carbono', bev=0)
for s in L2:
    for y in (-1.8, 0, 1.8): colchao(b, s * 1.46, y, .46, .62); b.box((s * 1.2, y, .62), (.6, .7, .24), 'Grafite', bev=.05)
    b.box((s * 1.62, 0, .86), (.12, 4.6, .4), 'Porcelana', (0, s * .22, 0), .04); [b.box((s * 1.69, -1.5 + k * 1.0, .86), (.05, .7, .1), 'Grafite', (0, s * .22, 0), 0) for k in range(4)]
g = P('arma'); T_ = [(-1.0, .5, .1, .42, 4), (-.55, .82, .04, .66, 4.4), (.7, .86, .04, .74, 4.4), (1.25, .66, .1, .64, 4)]; casco(g, T_, 'Porcelana', 24); g.cyl((0, .1, -.0), .78, .16, 'Carbono', n=28); placa(g, T_, -.5, .7, .95, pi - .95, 'Grafite', .025, False, 6); placa(g, T_, -.4, 1.0, -.1, .3, 'time', .025)
for s in L2: g.box((s * .42, -1.0, .36), (.36, .7, .34), 'Grafite', bev=.06); g.rod((s * .42, -1.2, .36), (s * .42, -3.1, .36), .1, 'Aco', .085, 14); [g.cyl((s * .42, -1.75 - k * .42, .36), .135, .16, 'Grafite', (H, 0, 0), 14) or g.cyl((s * .42, -1.96 - k * .42, .36), .108, .05, 'Posicao', (H, 0, 0), 14, None, 0) for k in range(3)]; g.cyl((s * .42, -3.1, .36), .14, .22, 'Carbono', (H, 0, 0), 14)
g.box((0, -.82, .56), (.34, .3, .2), 'Carbono', bev=.03); g.box((0, -.98, .57), (.24, .02, .1), 'Rubi', bev=0); g.cyl((.35, .35, .8), .2, .14, 'Grafite', n=16); g.box((-.35, .3, .86), (.26, .3, .2), 'Aco', bev=.04); g.rod((-.6, .95, .6), (-.6, 1.05, 1.5), .016, 'Aco', n=5); save('sentinela', b, g)

# Barco expresso: proa fina, cabine panorâmica e ponte de comando (linha d'água em z 0)
b = P('corpo'); C_ = [(-4.3, .06, .5, 1.02, 2), (-3.5, .55, -.1, 1.0, 2.2), (-2.4, 1.0, -.42, .95, 2.6), (-1.0, 1.28, -.5, .9, 3.2), (3.4, 1.36, -.5, .88, 3.6), (3.95, 1.28, -.3, .84, 3.6)]
casco(b, C_, 'Porcelana'); placa(b, C_, -4.0, 3.9, -1.4, -.55, 'Grafite', .02); placa(b, C_, -3.7, 3.9, -.18, .1, 'time', .025); placa(b, C_, -3.3, 3.85, .85, pi - .85, 'Ceramica', .03, False, 6)
K_ = [(-2.3, .5, .85, 1.1, 3), (-1.6, .92, .8, 1.75, 3.6), (-1.0, 1.02, .8, 1.98, 4), (2.6, 1.04, .8, 1.98, 4), (3.0, .95, .8, 1.8, 3.6)]; casco(b, K_, 'Porcelana', 24); placa(b, K_, -2.15, -1.3, .45, pi - .45, 'Optica', .03, False, 8); placa(b, K_, -.95, 2.5, -.02, .62, 'Carbono', .02); [placa(b, K_, -.88 + i * .68, -.3 + i * .68, .04, .56, 'Optica', .04) for i in range(5)]
U_ = [(-.8, .45, 1.9, 2.1, 3), (-.35, .68, 1.9, 2.5, 3.6), (.9, .72, 1.9, 2.58, 3.8), (1.15, .6, 1.9, 2.45, 3.4)]; casco(b, U_, 'Porcelana', 20); placa(b, U_, -.68, -.2, .3, pi - .3, 'Optica', .03, False, 8); placa(b, U_, -.15, .7, .1, .75, 'Optica', .03); b.box((0, 2.0, 2.0), (1.4, 1.2, .08), 'Solar', bev=.02)
b.rod((0, .8, 2.5), (0, 1.0, 3.5), .05, 'Aco', .03, 8); b.box((0, .85, 3.0), (.9, .1, .07), 'Grafite', bev=.02); b.cyl((0, .85, 3.1), .26, .08, 'Porcelana', n=18); b.ball((0, 1.0, 3.54), .07, 'Rubi', seg=8); [b.ball((s * 1.2, -.6, 1.15), .07, m, seg=8) for s, m in ((-1, 'Rubi'), (1, 'Uranio'))]
for s in L2:
    ps = [(.42, -3.4), (.86, -2.5), (1.18, -1.2), (1.24, .4), (1.24, 2.0), (1.22, 3.6)]; [b.rod((s * x, y, .9), (s * x, y, 1.3), .02, 'Aco', n=5) for x, y in ps]; [b.rod((s * p[0], p[1], z), (s * q[0], q[1], z), .016, 'Aco', n=4) for p, q in zip(ps, ps[1:]) for z in (1.1, 1.3)]
    b.cyl((s * .7, 3.98, .1), .3, .36, 'Grafite', (H, 0, 0), 20); b.cyl((s * .7, 4.17, .1), .22, .03, 'Posicao', (H, 0, 0), 18, None, 0); b.box((s * 1.0, 3.35, 1.05), (.36, .8, .3), 'Sinal', bev=.06)
save('barco', b)

# Avião de transporte: asa alta, quatro turbinas e cauda em T
b = P('corpo'); C_ = [(-4.9, .16, -.12, .16, 2), (-4.6, .5, -.48, .42, 2), (-4.0, .82, -.78, .78, 2.1), (-3.1, .98, -.92, .98, 2.2), (2.0, .98, -.92, .98, 2.2), (3.4, .74, -.42, .98, 2.1), (4.6, .36, .3, .94, 2), (5.0, .14, .56, .84, 2)]
casco(b, C_, 'Porcelana', 32); placa(b, C_, -4.7, 4.2, -1.45, -.62, 'Grafite', .02); placa(b, C_, -4.42, -3.75, .52, pi - .52, 'Optica', .03, False, 8); placa(b, C_, -3.4, 4.2, -.12, .02, 'time', .022); [placa(b, C_, -3.1 + i * .52, -2.86 + i * .52, .16, .36, 'Optica', .025) for i in range(11)]; placa(b, C_, -3.75, -3.35, -.4, .5, 'Aco', .025); placa(b, C_, 2.2, 3.6, -1.5, -.75, 'Aco', .035)
b.box((0, -.55, 1.02), (1.5, 2.2, .3), 'Porcelana', bev=.12)
for s in L2:
    aba(b, (s * .5, -1.6, 1.06), 2.0, (s * 6.4, .15, 1.3), .85, .15, 'Porcelana', .05); aba(b, (s * 5.6, -.09, 1.29), .97, (s * 6.42, .15, 1.32), .86, .09, 'time', .08); aba(b, (s * 6.38, .2, 1.3), .8, (s * 6.6, .7, 1.95), .4, .05, 'time'); b.ball((s * 6.5, .3, 1.34), .07, 'Rubi' if s < 0 else 'Uranio', seg=8); aba(b, (s * .9, .02, 1.1), .5, (s * 5.4, .9, 1.27), .3, .05, 'Grafite')
    for x, y in ((2.3, -1.75), (4.1, -1.2)): torno(b, (s * x, y, .72), [(.3, -.75), (.42, -.78), (.47, -.6), (.46, .1), (.34, .75), (.26, .75), (.3, 0)], 'Porcelana', (-H, 0, 0)); b.cyl((s * x, y - .5, .72), .31, .08, 'Carbono', (H, 0, 0), 24); [b.box((s * x, y - .56, .72), (.58, .02, .05), 'Aco', (0, k * pi / 6, 0), 0) for k in range(6)]; b.ball((s * x, y - .58, .72), .1, 'Grafite', (1, 1.6, 1), 10); b.cyl((s * x, y + .72, .72), .25, .05, 'Posicao', (H, 0, 0), 20, None, 0); b.box((s * x, y + .2, 1.06), (.12, 1.0, .4), 'Grafite', bev=.03); b.ring((s * x, y, .72), .02, .01, 'Carbono', 6, 3)
    aba(b, (0, 4.2, 2.75), .95, (s * 1.9, 4.75, 2.85), .5, .08, 'time', .04); b.box((s * .98, .3, -.72), (.5, 1.9, .5), 'Porcelana', bev=.16)
aba(b, (0, 3.0, .85), 2.0, (0, 4.1, 2.8), 1.15, .12, 'Porcelana', .09); b.ball((0, 4.8, 2.88), .07, 'Rubi', seg=8); b.box((0, -.4, 1.2), (.12, .5, .16), 'Grafite', bev=.03); save('aviao', b)

# Nave de transporte: quatro hélices carenadas, porão de carga e lemes duplos (rotores em NAVE)
NAVE = [(q * 2.62, y, .1) for q in L2 for y in (-1.95, 1.95)]
b = P('corpo'); C_ = [(-4.4, .4, -.3, .1, 2.4), (-4.0, .82, -.62, .36, 3), (-3.1, 1.12, -.8, .86, 3.4), (-2.2, 1.24, -.86, 1.14, 4), (2.6, 1.24, -.86, 1.16, 4), (3.6, 1.05, -.5, 1.08, 3.6), (4.1, .8, -.1, .9, 3)]
casco(b, C_, 'Porcelana'); placa(b, C_, -4.2, 3.9, -1.4, -.5, 'Grafite', .03); placa(b, C_, -3.9, -2.7, .42, pi - .42, 'Optica', .035, False, 10); placa(b, C_, -3.3, -2.5, .06, .36, 'Optica', .035); placa(b, C_, -1.0, .9, -.38, .55, 'Aco', .035); placa(b, C_, -.8, .7, .1, .4, 'Optica', .05); placa(b, C_, 1.1, 3.4, -.12, .12, 'time', .035); placa(b, C_, -4.2, -4.05, -.4, .3, 'Posicao', .03); placa(b, C_, 2.7, 4.0, -1.5, -.8, 'Aco', .045)
b.box((0, .3, 1.18), (1.5, 3.6, .16), 'Grafite', bev=.05); [b.box((0, -1.0 + k * .9, 1.27), (1.1, .6, .06), 'Aco' if k % 2 else 'Carbono', bev=.01) for k in range(4)]; b.box((0, -1.75, 1.22), (.5, .4, .18), 'Porcelana', bev=.05)
for s in L2:
    aba(b, (s * .75, 2.3, .95), 1.7, (s * 1.25, 3.6, 2.5), .85, .11, 'time', .07); b.ball((s * 1.25, 4.4, 2.5), .06, 'Rubi', seg=8); b.cyl((s * .55, 4.05, .42), .32, .5, 'Grafite', (H, 0, 0), 22); b.cyl((s * .55, 4.31, .42), .24, .03, 'Posicao', (H, 0, 0), 20, None, 0); b.rod((s * .85, -2.6, -.95), (s * .85, 2.4, -.95), .09, 'Aco', n=8); [b.box((s * .85, y, -.85), (.12, .3, .3), 'Grafite', bev=.02) for y in (-2, 1.8)]
for x, y, z in NAVE:
    s = 1 if x > 0 else -1; b.box((s * 1.45, y, z + .08), (.9, .75, .3), 'Porcelana', bev=.09); torno(b, (x, y, z), [(.98, .2), (1.06, .27), (1.2, .22), (1.26, .02), (1.18, -.2), (1.0, -.22)], 'Porcelana', n=36); b.ring((x, y, z - .2), 1.06, .045, 'Posicao', 36, 5); torno(b, (x, y, z), [(1.235, .1), (1.275, .08), (1.275, -.05), (1.235, -.07)], 'time', n=36); [b.box((x, y, z - .1), (2.0, .09, .09), 'Grafite', (0, 0, a), .02) for a in (pi / 4, 3 * pi / 4)]
g = P('rotor'); g.cyl((0, 0, 0), .17, .24, 'Grafite', n=18, bev=.03); g.ball((0, 0, .12), .13, 'Porcelana', (1, 1, .6), 10)
for k in range(5): a = k * 2 * pi / 5; g.box((.54 * math.cos(a), .54 * math.sin(a), .02), (.84, .17, .025), 'Carbono', Euler((.32, 0, a)).to_matrix(), 0)
save('nave', b, g)

# Interceptora: asa em flecha, duas turbinas e canhões na raiz das asas
b = P('corpo'); C_ = [(-4.8, .05, -.05, .08, 2), (-3.9, .32, -.2, .26, 2.2), (-2.6, .56, -.34, .5, 2.4), (-1.0, .86, -.42, .66, 2.8), (1.2, 1.0, -.42, .64, 3.2), (3.2, .92, -.32, .54, 3.4), (3.7, .8, -.22, .44, 3.4)]
casco(b, C_, 'Porcelana'); placa(b, C_, -4.5, 3.6, -1.4, -.45, 'Grafite', .02); V_ = [(-3.0, .1, .3, .5, 2), (-2.5, .32, .3, .82, 2), (-1.7, .4, .3, 1.02, 2), (-.7, .34, .3, .96, 2), (.3, .12, .3, .72, 2)]; casco(b, V_, 'Optica', 18); placa(b, V_, -1.15, -1.05, .1, pi - .1, 'Porcelana', .02, False, 8); placa(b, C_, .5, 3.4, 1.1, pi - 1.1, 'Grafite', .025, False, 5); [b.box((0, 1.0 + k * .4, .665 - k * .012), (.5, .2, .04), 'Carbono', bev=0) for k in range(5)]; placa(b, C_, -3.8, -1.2, -.05, .15, 'time', .02)
for s in L2:
    aba(b, (s * .7, -1.6, .08), 3.9, (s * 3.9, 1.7, .02), 1.0, .15, 'Porcelana', .05); aba(b, (s * 2.9, .67, .045), 1.9, (s * 3.92, 1.7, .02), 1.02, .1, 'time', .07); aba(b, (s * .9, 1.75, .13), .95, (s * 3.3, 2.35, .06), .4, .1, 'Grafite', .05); aba(b, (s * .75, 1.9, .5), 1.6, (s * 1.55, 3.2, 1.85), .75, .1, 'time', .06); aba(b, (s * .5, -3.0, .12), .7, (s * 1.35, -2.45, .1), .3, .05, 'Porcelana')
    b.box((s * .98, -1.0, .1), (.5, 1.1, .5), 'Porcelana', bev=.1); b.box((s * .98, -1.56, .1), (.36, .04, .36), 'Carbono', bev=0); b.cyl((s * .5, 3.75, .12), .36, .6, 'Grafite', (H, 0, 0), 24, bev=.03); torno(b, (s * .5, 4.05, .12), [(.28, -.1), (.37, -.1), (.33, .16), (.27, .16)], 'Aco', (-H, 0, 0), 24); b.cyl((s * .5, 4.0, .12), .27, .06, 'Posicao', (H, 0, 0), 22, None, 0)
    b.box((s * 1.45, -.45, -.1), (.3, 1.2, .26), 'Grafite', bev=.06); b.rod((s * 1.45, -.9, -.1), (s * 1.45, -2.4, -.1), .07, 'Aco', .055, 12); b.cyl((s * 1.45, -2.4, -.1), .09, .18, 'Carbono', (H, 0, 0), 12); b.cyl((s * 1.45, -1.5, -.1), .085, .06, 'Posicao', (H, 0, 0), 12, None, 0); b.ball((s * 3.9, 2.2, .03), .06, 'Rubi' if s < 0 else 'Uranio', seg=8)
save('interceptor', b)

# ---------- saída ----------
src = open(AQUI + '/modelos_hd.py').read(); exec('R=%r\n' % os.path.dirname(JOGO) + src[src.index('def icone('):src.index('\nfor n in sys.argv')])
POS = {'sentinela': {'arma': [(0, .25, 1.32)]}, 'nave': {'rotor': NAVE}}; todos = [o for v in FILES.values() for o in v]
for f, obs in FILES.items():
    if QUAIS and f not in QUAIS: continue
    for o in todos: o.hide_render = True
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True); o.location = (0, 0, 0)
    bpy.ops.export_scene.gltf(filepath=f'{JOGO}/models/{f}.glb', use_selection=True, export_apply=True, export_vertex_color='NONE', export_texcoords=False, export_animations=False, export_yup=True)
    antes = set(bpy.data.objects)
    for o in obs:
        o.hide_render = False; l = POS.get(f, {}).get(o.name.split('.')[0])
        if l:
            o.location = l[0]
            for q in l[1:]: c = o.copy(); C.objects.link(c); c.location = q
    icone(f, obs, 1, {}, None)
    for o in set(bpy.data.objects) - antes: bpy.data.objects.remove(o)
    print('FROTA', f, {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs}, flush=True)
