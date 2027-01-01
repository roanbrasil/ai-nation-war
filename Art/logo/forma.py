"""Forma da logo do AI Nation WAR: o monograma AI é um elmo (A) cortado por uma espada (I).
Letras desenhadas aqui, sem fonte de terceiros. Gera os SVG e forma.json (usado por metal.py no Blender)."""
import json
from shapely.geometry import Polygon, LineString, box
from shapely.ops import unary_union
from shapely.affinity import translate, scale
CIANO, RUBRO, ACO, NOITE = '#35d6ff', '#ff3b24', '#e9eff3', '#0a1016'
def esp(p): return [(-x, y) for x, y in p]

# ---------- elmo ----------
placa = [(-14,-84),(-40,-70),(-102,62),(-82,108),(-44,108),(-33,60),(-14,46)]
olho = [(-19,21),(-56,-9),(-68,16),(-52,28),(-19,37)]
def furar(o, l):
    f = Polygon(o).buffer(5, join_style=2); return unary_union([f, translate(f, 6*l), translate(f, -14*l)]).convex_hull # a viseira corta a placa de lado a lado
furo = furar(olho, 1)
esq = Polygon(placa).difference(furo)
# lado da máquina: a mesma placa, cortada em segmentos
cortes = unary_union([LineString([(0,-52),(40,-34),(90,-34)]).buffer(2.2, cap_style=2, join_style=2), LineString([(20,66),(64,66),(110,38)]).buffer(2.2, cap_style=2, join_style=2)])
dir_ = Polygon(esp(placa)).difference(furar(esp(olho), -1)).difference(cortes)
# espada de ponta para baixo: pomo, punho, guarda e lâmina
espada = unary_union([Polygon([(0,-142),(8,-134),(8,-128),(4.5,-124),(4.5,-104),(-4.5,-104),(-4.5,-124),(-8,-128),(-8,-134)]), Polygon([(-34,-108),(34,-108),(28,-94),(-28,-94)]), Polygon([(-9,-95),(9,-95),(9,92),(0,126),(-9,92)])])
MARCA = {'aco': [esq, dir_, espada], 'ciano': [Polygon(olho)], 'rubro': [Polygon(esp(olho))]}

# ---------- letras (altura 100, traço e) ----------
def traco(pts, e): return LineString(pts).buffer(e/2, cap_style=2, join_style=2, mitre_limit=8)
def letra(c, L, e):
    h = e/2; q = 16
    if c == 'I': return box(0,0,e,100), e
    if c == 'O': return Polygon([(q,0),(L-q,0),(L,q),(L,100-q),(L-q,100),(q,100),(0,100-q),(0,q)]).difference(Polygon([(e+q*.35,e),(L-e-q*.35,e),(L-e,e+q*.35),(L-e,100-e-q*.35),(L-e-q*.35,100-e),(e+q*.35,100-e),(e,100-e-q*.35),(e,e+q*.35)])), L
    if c == 'T': return unary_union([box(0,0,L,e), box(L/2-h,0,L/2+h,100)]), L
    if c == 'N': d = e*1.25; return unary_union([box(0,0,e,100), box(L-e,0,L,100), Polygon([(0,0),(d,0),(L,100),(L-d,100)])]), L
    if c == 'A':
        t = e*.62; fora = Polygon([(L/2-t,0),(L/2+t,0),(L,100),(0,100)]); k = e*1.06
        vao = Polygon([(L/2,e*1.25),(L-k,100.1),(k,100.1)]); return unary_union([fora.difference(vao), fora.intersection(box(0,60,L,60+e*.72))]), L
    if c == 'W':
        d = e*1.02; m = L/2; return unary_union([Polygon([(0,0),(d,0),(L*.27+d*.42,100),(L*.27-d*.5,100)]), Polygon([(L,0),(L-d,0),(L*.73-d*.42,100),(L*.73+d*.5,100)]), Polygon([(m-d*.45,18),(m+d*.45,18),(L*.27+d*.42,100),(L*.27-d*.5,100)]), Polygon([(m-d*.45,18),(m+d*.45,18),(L*.73+d*.5,100),(L*.73-d*.42,100)])]), L
    if c == 'R':
        v = e*.74; b = 64; u = 4
        corpo = Polygon([(0,0),(L-q,0),(L,q),(L,b-q),(L-q,b),(0,b)]).difference(Polygon([(e,v),(L-e-u,v),(L-e,v+u),(L-e,b-v-u),(L-e-u,b-v),(e,b-v)]))
        return unary_union([corpo, box(0,0,e,100), Polygon([(L*.38,b-4),(L*.38+e*1.2,b-4),(L,100),(L-e*1.2,100)])]), L
def linha(txt, e, larg, esp_, h, par={}):
    x = 0; r = []
    for i, c in enumerate(txt):
        if c == ' ': x += esp_*2.6; continue
        g, w = letra(c, larg.get(c, 76), e); r.append((c, translate(g, x))); x += w + esp_ + par.get(txt[i:i+2], 0)
    x -= esp_; k = h/100; return [(c, scale(g, k, k, origin=(0,0))) for c, g in r], x*k
def juntar(dx, dy, letras): return [(c, translate(g, dx, dy)) for c, g in letras]

P = {'AT': -13, 'TI': 2, 'NA': -5}
def nome_empilhado():
    a, la = linha('AI NATION', 21, {'A': 88, 'T': 74}, 13, 62, P); w, lw = linha('WAR', 29, {'W': 150, 'A': 112, 'R': 92}, 9, 100, {'WA': -20, 'AR': -4})
    k = la/lw; w = [(c, scale(g, k, k, origin=(0,0))) for c, g in w]
    return juntar(-la/2, 0, a), juntar(-la/2, 62+20, w), la, 82+100*k
def pol(g): return list(g.geoms) if g.geom_type == 'MultiPolygon' else [g]
def d(g): return ' '.join('M'+' '.join(f'{x:.2f},{y:.2f}' for x, y in r.coords[:-1])+'Z' for p in pol(g) for r in [p.exterior, *p.interiors])
def svg(nome, grupos, m=24, fundo=None, quadrado=False):
    x0, y0, x1, y1 = unary_union([g for _, g in grupos]).bounds; w, h = x1-x0+2*m, y1-y0+2*m; x0 -= m; y0 -= m
    if quadrado: s = max(w, h); x0 -= (s-w)/2; y0 -= (s-h)/2; w = h = s
    f = f'<rect x="{x0:.2f}" y="{y0:.2f}" width="{w:.2f}" height="{h:.2f}" rx="{w*.2:.1f}" fill="{fundo}"/>' if fundo else ''
    open(nome, 'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{x0:.2f} {y0:.2f} {w:.2f} {h:.2f}" role="img" aria-label="AI Nation WAR">{f}'+''.join(f'<path fill="{c}" fill-rule="evenodd" d="{d(g)}"/>' for c, g in grupos)+'</svg>\n')
def marca(k=1, dx=0, dy=0, aco=ACO): return [({'aco': aco, 'ciano': CIANO, 'rubro': RUBRO}[n], translate(scale(g, k, k, origin=(0,0)), dx, dy)) for n, l in MARCA.items() for g in l]
if __name__ == '__main__':
    a, w, L, H = nome_empilhado(); k = 1.25; y = 124*k+150
    def completa(aco): return marca(k, 0, 0, aco)+[(aco, translate(g, 0, y+30)) for _, g in a]+[(RUBRO, translate(g, 0, y+30)) for _, g in w]
    y = 126*k
    svg('logo.svg', completa(ACO)); svg('logo-fundo-claro.svg', completa(NOITE)); svg('simbolo.svg', marca()); svg('icone.svg', marca(), 26, NOITE, True)
    kh = H/268; hz = marca(kh, 98*kh, 142*kh)+[(c, translate(g, 196*kh+44+L/2, 0)) for c, g in [(ACO, g) for _, g in a]+[(RUBRO, g) for _, g in w]]; svg('logo-horizontal.svg', hz)
    # o chanfro do Blender cresce para fora: a forma vai recuada na mesma medida
    def cru(l, r=0): return [[[list(map(list, a.coords[:-1])) for a in [p.exterior, *p.interiors]] for p in pol(g.buffer(-r, join_style=2))] for g in l]
    json.dump({'marca': {'aco': cru([esq, dir_], 4)+cru([espada], 2.5), 'ciano': cru(MARCA['ciano'], 1), 'rubro': cru(MARCA['rubro'], 1)}, 'nacao': cru([g for _, g in a], 2.5), 'guerra': cru([g for _, g in w], 5), 'L': L, 'H': H, 'k': k, 'y': y+30}, open('forma.json', 'w'))
