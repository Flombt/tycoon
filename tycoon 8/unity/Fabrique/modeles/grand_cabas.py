"""Le Grand Cabas : caddies, étals, allées, grand froid et rayon géant.

Chaque trajet de visiteur sort de la même ligne que le tapis, l'allée ou l'étal dessiné."""
import communs
import gabarits
from gabarits import *

RAYON = ('rouge', 'jaune', 'turquoise', 'orange', 'vert', 'violet', 'cobalt', 'framboise')
FRUITS = ('rouge', 'orange', 'citron', 'vert', 'violet', 'framboise', 'feuille', 'or_')


# ---------------------------------------------------------------- petites pièces du magasin
def _panier(x0, x1, y0, y1, z0, X0, X1, Y0, Y1, z1, m, fil=.022):
    """corbeille évasée en fil : fond plein, montants et trois cerces"""
    bas = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]; haut = [(X0, Y0), (X1, Y0), (X1, Y1), (X0, Y1)]
    bloc(x0, x1, y0, y1, z0 - .03, z0 + .03, 'argent', b=0)
    P = lambda c, t: tuple(a + (b - a) * t for a, b in zip((*bas[c], z0), (*haut[c], z1)))
    for t in (.34, .68): tube([P(c, t) for c in range(4)], fil, 'argent', 4, False, True)
    tube([P(c, 1) for c in range(4)], fil * 2.1, m, 6, False, True)
    for c, k in ((0, 4), (1, 6), (2, 4), (3, 6)):
        A, B, D, E = V(P(c, 0)), V(P((c + 1) % 4, 0)), V(P(c, 1)), V(P((c + 1) % 4, 1))
        for i in range(k): tube([A.lerp(B, i / k), D.lerp(E, i / k)], fil, 'argent', 4, False)


@module
def caddie(m='corail2', plein=False, recul=0.0, e=1.0):
    """chariot de supermarché ; à e=1 on s'assoit dedans, réduit il se pousse. Avant vers -Y"""
    q = lambda x, y, z: (x * e, y * e - recul, z * e)
    for x in (-.30, .30):
        for y in (-.66, .46):
            a = q(x - .045, y, .10); b = q(x + .045, y, .10); tube([a, b], .10 * e, 'noir', 8, False); tube([q(x, y, .12), q(x, y, .26)], .03 * e, 'acier', 5)
    for x in (-.30, .30): tube([q(x, -.70, .26), q(x, .50, .26), q(x * 1.25, .68, .92)], .035 * e, 'acier', 5)
    _panier(*[v * e for v in (-.33, .33)], -.70 * e - recul, .44 * e - recul, .42 * e, -.45 * e, .45 * e, -.94 * e - recul, .58 * e - recul, .98 * e, m, .022 * e + .003)
    tube([q(-.46, .70, 1.04), q(.46, .70, 1.04)], .05 * e, m, 8, False)
    for x in (-.43, .43): tube([q(x, .56, .98), q(x, .70, 1.04)], .03 * e, 'acier', 5)
    box(q(0, -.95, .88), (.50 * e, .05 * e, .20 * e), 'ivoire', b=.01)
    if plein:
        box(q(-.16, -.52, .80), (.26 * e, .34 * e, .62 * e), 'jaune', b=.02); box(q(.16, -.58, .74), (.26 * e, .24 * e, .48 * e), 'cobalt', b=.02)
        cyl(q(.14, -.18, .48), .15 * e, .50 * e, 'rouge', 9); boule(q(-.14, -.06, .78), .19 * e, 'vert', 8, 5); tube([q(-.06, .16, .55), q(.16, .24, 1.32)], .065 * e, 'panneau', 7)


_monture = gabarits.monture


def monture(sorte='cheval', m='corail', **k):
    if sorte == 'caddie': return caddie(m, **k)
    if sorte == 'caddie-pousse': return caddie(m, True, .98, .80, **k)
    return _monture(sorte, m, **k)


gabarits.monture = monture


@module
def rang_caddies(k=5, m='corail2'):
    """caddies emboîtés dans leur abri à barre"""
    for i in range(k):
        y = -.34 * i * 1.0
        for x in (-.30, .30): tube([(x - .03, y - .5, .09), (x + .03, y - .5, .09)], .09, 'noir', 7, False)
        _panier(-.28, .28, y - .58, y + .30, .40, -.38, .38, y - .78, y + .42, .86, m, .018)
        tube([(-.38, y + .50, .92), (.38, y + .50, .92)], .04, m, 6, False)
    tube([(-.34, .36, .26), (-.34, -.34 * k - .3, .26)], .03, 'acier', 5); tube([(.34, .36, .26), (.34, -.34 * k - .3, .26)], .03, 'acier', 5)


def abri_caddies(x, y0, y1, h, m):
    """couloir à caddies : deux mains courantes et un toit bombé"""
    for sg in (-1, 1):
        tube([(x + sg * .56, y0, 0), (x + sg * .56, y0, .95), (x + sg * .56, y1, .95), (x + sg * .56, y1, 0)], .045, 'argent', 6, False)
        if h: poteaux([(x + sg * .56, y1 - .1), (x + sg * .56, y0 + .4)], 0, h, s.C['bs'], .10)
    if h: toile(x - .78, x + .78, y0 + .2, y1 + .1, h, h + .28, m, pas=.4)


def salade(x, y, z, r):
    boule((x, y, z), r * .8, 'feuille3', 7, 4)
    for i in range(5): a = TAU * i / 5; boule((x + r * .55 * math.cos(a), y + r * .55 * math.sin(a), z - r * .15), r * .55, ('feuille', 'vert')[i % 2], 6, 3, (1, 1, .7))


def cageot(x, y, z, pente=0., genre=0, l=.66, p=.58):
    """cageot de bois garni ; pente en degrés vers le client"""
    a = R(pente); co, si = math.cos(a), math.sin(a)
    q = lambda u, v, w: (x + u, y + v * co - w * si, z + v * si + w * co)
    box(q(0, 0, .03), (l, p, .05), 'panneau2', rot=(pente, 0, 0), b=0, detail=0)
    for v in (-p / 2, p / 2): box(q(0, v, .12), (l, .04, .20), 'panneau', rot=(pente, 0, 0), b=0, detail=0)
    for u in (-l / 2, l / 2): box(q(u, 0, .12), (.04, p, .20), 'panneau2', rot=(pente, 0, 0), b=0, detail=0)
    m = FRUITS[genre % len(FRUITS)]
    if m == 'feuille':
        for u in (-.17, .17): c = q(u, 0, .26); salade(*c, .22)
    elif m == 'or_':
        for j in range(4): boule(q(-.22 + .147 * j, 0, .24), .10, 'orange', 7, 4, (.75, 2.5, .8), rot=(pente, 0, 0))      # carottes alignées, fanes au fond
        box(q(0, .22, .30), (l - .12, .12, .12), 'feuille2', rot=(pente, 0, 0), b=.03)
    else:
        for u, v, w in ((-.19, -.14, .22), (.02, -.15, .23), (.20, -.12, .22), (-.11, .10, .25), (.12, .11, .25), (0, -.02, .36)): boule(q(u, v, w), .135, m, 7, 4)


def legume(sorte, x, y, z, e=1.):
    """légume géant posé comme emblème"""
    if sorte == 'tomate':
        boule((x, y, z + .80 * e), .95 * e, 'rouge', 16, 9, (1, 1, .84)); cyl((x, y, z + 1.52 * e), .09 * e, .34 * e, 'feuille2', 7)
        for i in range(6): a = TAU * i / 6; tube([(x + .03 * e * math.cos(a), y + .03 * e * math.sin(a), z + 1.58 * e), (x + .32 * e * math.cos(a), y + .32 * e * math.sin(a), z + 1.60 * e), (x + .64 * e * math.cos(a), y + .64 * e * math.sin(a), z + 1.38 * e)], [.10 * e, .09 * e, .02 * e], 'feuille2', 6)
    elif sorte == 'carotte':
        loft([(0, .05, .05, 0), (.35, .22, .22, 0), (1.2, .40, .40, 0), (1.75, .46, .46, 0), (1.95, .30, .30, 0)], 'orange', 12, at=(x, y, z)) if e == 1 else loft([(0, .05 * e, .05 * e, 0), (.35 * e, .22 * e, .22 * e, 0), (1.2 * e, .40 * e, .40 * e, 0), (1.75 * e, .46 * e, .46 * e, 0), (1.95 * e, .30 * e, .30 * e, 0)], 'orange', 12, at=(x, y, z))
        for i in range(7): a = TAU * i / 7; tube([(x + .03 * e * math.cos(a), y + .03 * e * math.sin(a), z + 1.85 * e), (x + .18 * e * math.cos(a), y + .18 * e * math.sin(a), z + 2.45 * e), (x + .46 * e * math.cos(a), y + .46 * e * math.sin(a), z + 2.85 * e)], [.08 * e, .09 * e, .03 * e], ('feuille', 'feuille2')[i % 2], 5)


# ---------------------------------------------------------------- articles géants ou de rayon
@module
def conserve(m='rouge', r=.7, h=1.5, motif='ivoire'):
    cyl((0, 0, 0), r, h * .12, 'argent', 16); cyl((0, 0, h * .12), r * .97, h * .76, m, 16); cyl((0, 0, h * .36), r * .995, h * .26, motif, 16); cyl((0, 0, h * .88), r, h * .12, 'argent', 16); cyl((0, 0, h), r * .86, h * .02, 'calcaire3', 16)


@module
def boite(m='jaune', l=1.4, p=.8, h=1.9, m2='ivoire'):
    """paquet de céréales : bandeau, soleil et fenêtre"""
    box((0, 0, h / 2), (l, p, h), m, b=.04); box((0, -p / 2 - .012, h * .80), (l * .86, .03, h * .20), m2, b=0); extr(cercle(0, 0, l * .26, 12), .05, m2, at=(0, -p / 2 - .01, h * .42)); extr(cercle(0, 0, l * .17, 12), .05, 'orange', at=(0, -p / 2 - .05, h * .42)); box((0, 0, h + .01), (l * .9, p * .25, .04), m2, b=0)


@module
def brique(m='cobalt', l=1., h=1.9):
    """brique de lait à pignon"""
    box((0, 0, h * .38), (l, l * .9, h * .76), 'nuage', b=.03); box((0, 0, h * .20), (l + .02, l * .9 + .02, h * .24), m, b=.02)
    emit([(-l / 2, -l * .45, h * .76), (l / 2, -l * .45, h * .76), (l / 2, l * .45, h * .76), (-l / 2, l * .45, h * .76), (-l / 2, 0, h * .95), (l / 2, 0, h * .95)], [(0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4), (3, 2, 1, 0)], m); box((0, 0, h * .97), (l, .06, h * .10), m, b=0)


@module
def bocal_geant(m='framboise', r=.62, h=1.4):
    loft([(0, r * .9, r * .9, 0), (h * .08, r, r, 0), (h * .66, r, r, 0), (h * .80, r * .74, r * .74, 0)], m, 14); cyl((0, 0, h * .78), r * .82, h * .18, 'ivoire', 14); box((0, -r - .0, h * .36), (r * 1.0, .10, h * .30), 'creme', b=.02)


@module
def bouteille(m='vert', r=.42, h=2.0):
    loft([(0, r, r, 0), (h * .55, r, r, 0), (h * .74, r * .36, r * .36, 0), (h * .93, r * .32, r * .32, 0)], m, 12); cyl((0, 0, h * .92), r * .42, h * .08, 'or_', 10); cyl((0, 0, h * .18), r * 1.03, h * .26, 'creme', 12)


@module
def meule(m='or_', r=.72, h=.9):
    cyl((0, 0, 0), r, h * .42, m, 16); cyl((.06, 0, h * .44), r * .80, h * .42, 'creme', 16)


ARTICLES = (lambda q, m, e: boite(m, 1.35 * e, .8 * e, 1.75 * e, at=q), lambda q, m, e: conserve(m, .64 * e, 1.45 * e, at=q), lambda q, m, e: brique(m, .95 * e, 1.8 * e, at=q),
            lambda q, m, e: bocal_geant(m, .62 * e, 1.4 * e, at=q), lambda q, m, e: bouteille(m, .44 * e, 1.85 * e, at=q), lambda q, m, e: meule(m, .74 * e, 1.0 * e, at=q))


@module
def cabas(m='corail2', e=1.):
    """grand sac de courses rayé, poireau, baguette et salade qui dépassent ; 1 m de large à e=1, 1,65 m de haut"""
    n = 6; b, t, d = .42, .52, .30; h = 1.05
    for i in range(n):
        q = m if i % 2 == 0 else 'creme'; u, v = i / n * 2 - 1, (i + 1) / n * 2 - 1
        for sg in (-1, 1): emit([(u * b * e, sg * d * .86 * e, 0), (v * b * e, sg * d * .86 * e, 0), (v * t * e, sg * d * e, h * e), (u * t * e, sg * d * e, h * e)], [(0, 1, 2, 3)], q, sens=(0, sg, 0), detail=0)
    for sg in (-1, 1): emit([(sg * b * e, -d * .86 * e, 0), (sg * b * e, d * .86 * e, 0), (sg * t * e, d * e, h * e), (sg * t * e, -d * e, h * e)], [(0, 1, 2, 3)], m, sens=(sg, 0, 0), detail=0)
    bloc(-b * e, b * e, -d * .86 * e, d * .86 * e, -.04 * e, .02 * e, m, b=0); bloc(-t * .96 * e, t * .96 * e, -d * .94 * e, d * .94 * e, h * .90 * e, h * .94 * e, 'feuille2', b=0)
    tube([(x * t * e, y * d * e, h * e) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], .035 * e, 'ivoire', 6, False, True)
    for sg in (-1, 1): tube(crv([(-.26 * e, sg * (d + .01) * e, h * .80 * e), (-.24 * e, sg * (d + .03) * e, 1.30 * e), (0, sg * (d + .03) * e, 1.48 * e), (.24 * e, sg * (d + .03) * e, 1.30 * e), (.26 * e, sg * (d + .01) * e, h * .80 * e)], 12), .035 * e, 'or_', 6)
    tube([(.30 * e, .06 * e, .9 * e), (.44 * e, .10 * e, 1.62 * e)], .085 * e, 'panneau', 8); tube([(-.30 * e, .04 * e, .9 * e), (-.36 * e, .05 * e, 1.38 * e)], .07 * e, 'nuage', 7); [tube([(-.36 * e, .05 * e, 1.34 * e), (-.36 * e + .16 * e * k, .05 * e, 1.66 * e)], [.06 * e, .03 * e], 'feuille2', 5) for k in (-1, 0, 1)]
    boule((-.05 * e, 0, 1.10 * e), .24 * e, 'feuille3', 9, 5); boule((.16 * e, -.10 * e, 1.10 * e), .15 * e, 'rouge', 8, 5)


def faite(x, y):
    """hauteur de ce qui est déjà construit à cet endroit"""
    haut = 0
    bpy.context.view_layer.update()
    for o in bpy.data.objects:
        if o.type != 'MESH' or not o.users_collection: continue
        inv = o.matrix_world.inverted(); ok, q, *_ = o.ray_cast(inv @ V((x, y, 30)), (inv.to_3x3() @ V((0, 0, -1))).normalized())
        if ok: haut = max(haut, (o.matrix_world @ q).z)
    return haut


def etaler(k, w): return [(-w / 2 + w * (i + .5) / k) for i in range(k)]


def rang(X, y, cap, cx, recul=.78, z=0):
    """des clients debout sur une ligne : couloir de gauche à l'aller, de droite au retour"""
    al = y - recul if cap == 0 else y + recul; q0 = s.F + .75
    for x in X: place((x, y, z), [(-cx, q0, 0), (-cx, al, 0), (x, al, 0), (x, y, z)], [(x, al, 0), (cx, al, 0), (cx, q0, 0)], pose='travail', cap=cap, mode='poste')


# ---------------------------------------------------------------- accueil des caddies
def planche(x0, x1, y0, y1, pas=.80):
    """planche de potager encadrée : réservée à l'étal de fruits et légumes, dont c'est le métier"""
    L, D = x1 - x0, y1 - y0
    if L < .55 or D < .55: return
    g = min(1.5, pas / .52)
    with part('Plate-bande'):
        bloc(x0, x1, y0, y1, -.03, .14, 'panneau2', b=.03); bloc(x0 + .07, x1 - .07, y0 + .07, y1 - .07, .05, .18, 'terre2', b=0)
        a, b = max(1, round(L / pas)), max(1, round(D / pas))
        for i in range(a):
            for j in range(b): salade(x0 + L * (i + .5) / a, y0 + D * (j + .5) / b, .24, .21 * g)


# Chaque commerce a son jardin : des objets du métier de tailles mêlées, posés sans grille sur un sol au contour souple.
def _touffe(m, h=.28):
    def f(x, y, r, q):
        boule((x, y, h * r / .3), r * .92, q.choice(('feuille', 'feuille2')), 7, 4, (1, 1, .85))
        for u in range(4): a = TAU * u / 4 + q.random(); boule((x + .55 * r * math.cos(a), y + .55 * r * math.sin(a), h * r / .3 + .62 * r), .30 * r, m[u % len(m)], 6, 4)
    return f


def _buis(x, y, r, q): cyl((x, y, 0), .12 * r + .03, r * .5, 'bois', 6); boule((x, y, r * .98), r * .96, q.choice(('feuille2', 'vert')), 10, 6)
def _botte(x, y, r, q):
    a = q.uniform(-.5, .5); u, v = .62 * r * math.cos(a), .62 * r * math.sin(a); tube([(x - u, y - v, r * .70), (x + u, y + v, r * .70)], r * .72, 'or_', 12, False); tube([(x - .25 * u, y - .25 * v, r * .70), (x + .25 * u, y + .25 * v, r * .70)], r * .745, 'ocre', 12, False)
def _bidon(x, y, r, q): cyl((x, y, 0), r * .72, r * 1.7, 'argent', 12); cyl((x, y, r * 1.66), r * .69, r * .44, 'argent', 12, r * .42); cyl((x, y, r * 2.06), r * .52, r * .26, 'nuage', 12)
def _tonneau(x, y, r, q): cyl((x, y, 0), r * .74, r * .95, 'panneau2', 12, r * .90); cyl((x, y, r * .92), r * .885, r * .98, 'panneau2', 12, r * .74); [tube([(x + r * .87 * math.cos(TAU * k / 12), y + r * .87 * math.sin(TAU * k / 12), h) for k in range(12)], .025, 'acier', 4, False, True) for h in (r * .55, r * 1.35)]; cyl((x, y, r * 1.88), r * .66, .03, 'bois', 12)
def _bouee(x, y, r, q): P = [(x + r * .62 * math.cos(TAU * k / 16), y + r * .62 * math.sin(TAU * k / 16), r * .28) for k in range(16)]; tube(P, r * .255, 'ivoire', 7, True, True); [tube(P[k:k + 3], r * .28, 'corail2', 7) for k in range(0, 16, 4)]
def _casier(x, y, r, q): box((x, y, r * .45), (r * 1.3, r * 1.1, r * .9), 'panneau', rot=(0, 0, q.uniform(-25, 25)), b=.02); [boule((x + u * r, y + v * r, r * .95), r * .26, 'cobalt', 6, 4, (1.3, .8, .7)) for u, v in ((-.3, -.15), (.25, -.2), (0, .22))]
def _galets(x, y, r, q): [boule((x + r * .5 * math.cos(a), y + r * .5 * math.sin(a), .03), r * e, m, 7, 4, (1.1, .9, .6)) for a, e, m in ((.4, .46, 'calcaire2'), (2.5, .38, 'argent'), (4.4, .42, 'ivoire'))]
def _roseaux(x, y, r, q): [tube([(x + r * .5 * math.cos(a), y + r * .5 * math.sin(a), 0), (x + r * .75 * math.cos(a), y + r * .75 * math.sin(a), .55 + .25 * (k % 3))], [.035, .02], 'feuille3', 5) for k, a in enumerate(TAU * u / 7 for u in range(7))]
def _cafeier(x, y, r, q): cyl((x, y, 0), r * .46, r * .8, 'terre', 10, r * .62); boule((x, y, r * 1.35), r * .82, 'feuille2', 8, 5, (1, 1, .95)); [boule((x + r * .68 * math.cos(a), y + r * .68 * math.sin(a), r * (1.35 + .25 * math.sin(a * 2))), r * .17, 'rouge', 5, 3) for a in (TAU * u / 6 - .3 for u in range(6))]
def _sac(x, y, r, q): sac_cafe(x, y, 0, r * 1.25, q.choice(('panneau', 'ocre3')))
def _cube(x, y, r, q): a, b = q.sample(('rouge', 'cobalt', 'vert', 'orange', 'violet'), 2); cube_jouet(x, y, 0, r * 1.25, a, 'ivoire', q.uniform(-30, 30)); r > .4 and cube_jouet(x, y, r * 1.25, r * .85, b, 'jaune', q.uniform(-30, 30))
def _ballon(x, y, r, q): m = q.choice(('rouge', 'jaune', 'turquoise')); boule((x, y, r * .85), r * .86, m, 12, 8); tube([(x + r * .87 * math.cos(TAU * k / 14), y + r * .87 * math.sin(TAU * k / 14), r * .85) for k in range(14)], r * .09, 'ivoire', 4, True, True)
def _quille(x, y, r, q): cyl((x, y, 0), r * .5, r * 1.3, 'ivoire', 10, r * .28); cyl((x, y, r * 1.05), r * .36, r * .14, 'rouge', 10); boule((x, y, r * 1.55), r * .36, 'ivoire', 8, 5)
def _boites(x, y, r, q): m = q.choice(('rouge', 'cobalt', 'orange', 'vert')); [conserve(m, r * .42, r * .95, 'ivoire', at=(x + u * r, y + v * r, 0)) for u, v in ((-.46, -.22), (.46, -.22), (0, .46))]; conserve(m, r * .42, r * .95, 'ivoire', at=(x, y, r * .97))
def _courge(x, y, r, q):
    m = q.choice(('orange', 'orange', 'or_', 'vert')); [boule((x + r * .36 * math.cos(TAU * k / 6), y + r * .36 * math.sin(TAU * k / 6), r * .48), r * .52, m, 7, 5, (1, 1, .92)) for k in range(6)]; tube([(x, y, r * .8), (x + .06, y, r * 1.2)], r * .11, 'bois', 5)
def _feuilles(x, y, r, q): [boule((x + r * .5 * math.cos(a), y + r * .5 * math.sin(a), .09), r * .48, ('feuille', 'feuille2', 'vert')[k], 7, 3, (1, 1, .35)) for k, a in enumerate((.3, 2.4, 4.5))]
def _congere(x, y, r, q): boule((x, y, 0), r * .95, 'nuage', 9, 5, (1, .85, .5)); boule((x + r * .42, y - r * .2, 0), r * .5, 'ivoire', 8, 4, (1, 1, .6))
def _sapinet(x, y, r, q): cyl((x, y, 0), r * .14, r * .5, 'bois', 6); [(cyl((x, y, r * (.4 + .62 * k)), r * (.9 - .22 * k), r * .8, 'feuille2', 9, .03), cyl((x, y, r * (.93 + .62 * k)), r * (.34 - .08 * k), r * .30, 'nuage', 9, .02)) for k in range(3)]
def _pot(x, y, r, q): cyl((x, y, 0), r * .6, r * .8, 'terre', 12, r * .78); cyl((x, y, r * .78), r * .72, .03, 'terre2', 12); m = q.choice((('feuille', 'feuille3'), ('feuille2', 'vert'), ('feuille3', 'violet'))); [boule((x + r * .36 * math.cos(a), y + r * .36 * math.sin(a), r * 1.05), r * .40, m[k % 2], 7, 4) for k, a in enumerate(TAU * u / 5 for u in range(5))]
def _tuteur(x, y, r, q): h = r * 3.0; tube([(x, y, 0), (x, y, h)], .03, 'bois', 5); [boule((x, y, h * z), r * e, 'feuille2', 8, 5) for z, e in ((.30, .62), (.62, .50))]; [boule((x + r * .55 * math.cos(a), y + r * .55 * math.sin(a), h * (.25 + .1 * k)), r * .20, 'rouge', 6, 4) for k, a in enumerate((-2.6, -1.9, -1.1, -.4))]


def _chou(x, y, r, q): salade(x, y, .05 + r * .34, r * .92)
def _chou_rouge(x, y, r, q): [boule((x + r * .42 * math.cos(TAU * k / 5), y + r * .42 * math.sin(TAU * k / 5), r * .36), r * .50, ('feuille2', 'violet')[k % 2], 7, 4, (1, 1, .7)) for k in range(5)]; boule((x, y, r * .62), r * .56, 'violet', 9, 6)
def _carottes(x, y, r, q):
    for k in range(3): a = TAU * k / 3 + q.random(); u, v = x + r * .48 * math.cos(a), y + r * .48 * math.sin(a); cyl((u, v, 0), r * .22, r * .52, 'orange', 8, r * .28); [tube([(u, v, r * .48), (u + r * .30 * math.cos(b), v + r * .30 * math.sin(b), r * 1.25)], [r * .09, r * .05], 'feuille3', 4) for b in (a, a + 2.1, a + 4.2)]


# sol, puis (pièce, plus petit rayon, plus grand rayon), des plus grosses aux plus fines
JARDINS = dict(
    potager=('terre2', (_tuteur, .28, .34), (_chou, .36, .52), (_chou_rouge, .30, .42), (_carottes, .28, .38)),
    pre=('feuille3', (_botte, .50, .62), (_bidon, .26, .32), (_touffe(('ivoire', 'citron')), .24, .38)),
    port=('sable', (_tonneau, .36, .44), (_casier, .36, .46), (_bouee, .34, .42), (_roseaux, .28, .34), (_galets, .20, .32)),
    cafe=('terre2', (_sac, .40, .48), (_cafeier, .34, .48), (_touffe(('framboise', 'ivoire')), .20, .28)),
    jouets=('menthe', (_cube, .42, .52), (_ballon, .34, .46), (_quille, .22, .28), (_touffe(('rouge', 'citron', 'cobalt')), .22, .32)),
    bain=('calcaire2', (_buis, .46, .58), (_buis, .26, .36), (_touffe(('ivoire', 'turquoise')), .22, .32), (_galets, .20, .26)),
    conserves=('gravier', (_boites, .54, .66), (_buis, .36, .46), (_touffe(('rouge', 'citron')), .24, .36)),
    courges=('terre2', (_courge, .38, .56), (_courge, .22, .30), (_feuilles, .30, .44)),
    neige=('nuage', (_sapinet, .46, .62), (_congere, .40, .62), (_galets, .20, .28)),
    aromates=('gravier', (_tuteur, .26, .32), (_pot, .36, .50), (_pot, .22, .30), (_touffe(('violet', 'rose')), .22, .30)))


def _sol_souple(x0, x1, y0, y1, m, h=.05):
    """tapis au contour arrondi et un peu irrégulier, jamais un cadre"""
    cx, cy, a, b = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2; P = []
    for k in range(28):
        t = TAU * k / 28; c, d = math.cos(t), math.sin(t); e = .955 + .045 * math.sin(3 * t + cx + 2 * cy); P.append((cx + a * e * math.copysign(abs(c) ** .5, c), cy + b * e * math.copysign(abs(d) ** .5, d)))
    prisme(P, -.03, h, m)
    return lambda x, y, r: ((abs(x - cx) + r * .7) / a) ** 4 + ((abs(y - cy) + r * .7) / b) ** 4 < .86


def jardin(x0, x1, y0, y1, genre='pre', pas=None):
    """jardin du commerce : il tient la parcelle tant que le bâtiment n'a pas grandi"""
    L, D = x1 - x0, y1 - y0
    if L < .55 or D < .55: return
    q = random.Random(f"{genre}{s.i['id']}{s.n}{round(x0 * 4)}{round(y0 * 4)}")
    with part('Jardin'):
        if genre in ('ble', 'lavande'):      # un champ d'un seul tenant, en rangs courbes
            dans = _sol_souple(x0, x1, y0, y1, 'ocre' if genre == 'ble' else 'terre2'); u, v = (.36, .42) if genre == 'ble' else (.40, .62)
            for j in range(int(D / v) + 1):
                for i in range(int(L / u) + 1):
                    x, y = x0 + u * (i + .5 * (j % 2)) + .1, y0 + v * j + .18 * math.sin(x0 + i * .55) + .2; h = q.uniform(.48, .70)
                    if not dans(x, y, .22): continue
                    if genre == 'ble': [tube([(x + .08 * c, y + .04 * c, 0), (x + .13 * c + .05, y + .05 * c, h)], [.05, .075], ('or_', 'jaune')[(i + j + c) % 2], 5) for c in (-1, 0, 1)]
                    else: boule((x, y, .12), .19, 'feuille3', 6, 4); [tube([(x + .06 * c, y, .18), (x + .12 * c, y - .03, h * .95)], [.055, .03], ('violet', 'violet', 'rose')[(i + c) % 3], 5) for c in (-1, 0, 1)]
            return
        sol_, *pieces = JARDINS[genre]; dans = _sol_souple(x0, x1, y0, y1, sol_); pris = []; but = L * D
        for k, (f, r0, r1) in enumerate(pieces):
            part_ = (.05 if f is _bidon else (.16, .20, .24, .30, .34)[k]) if k < len(pieces) - 1 else .62; fait = 0
            for _ in range(260):
                if fait >= part_ * but * .8: break
                r = min(q.uniform(r0, r1), min(L, D) * .42); x, y = q.uniform(x0 + r, x1 - r), q.uniform(y0 + r, y1 - r)
                if not dans(x, y, r) or any(math.hypot(x - a, y - b) < r + c + .05 for a, b, c in pris): continue
                f(x, y, r, q); pris.append((x, y, r)); fait += math.pi * r * r


def parcelle(demi, fond, genres, y0=None, y1=None):
    """jardins de part et d'autre et derrière : la parcelle réservée au niveau 5 est tenue dès le premier"""
    l, p, F = s.l, s.p, s.F; y0 = F + 1.5 if y0 is None else y0; y1 = p / 2 - .12 if y1 is None else y1
    def bande(a, b, c, d, genre):
        if genre != 'salade': return jardin(a, b, c, d, genre)
        m = 2 if b - a > 3.4 else 1; q = max(1, round((d - c) / 3.0)); e, h = (b - a + .45) / m, (d - c + .45) / q
        [planche(a + e * i, a + e * (i + 1) - .45, c + h * j, c + h * (j + 1) - .45) for i in range(m) for j in range(q)]
    for c, sg in enumerate((-1, 1)):
        a, b = sorted((sg * (demi + .5), sg * (l / 2 - .12)))
        if b - a > .8: bande(a, b, y0, y1, genres[c % len(genres)])
    if p / 2 - fond > 1.3: bande(-demi, demi, fond + .45, p / 2 - .12, genres[-1])


def marchepied(x, y, z, h=.22):
    """poste de vente : une marche derrière le comptoir, le visage et les mains dépassent les produits"""
    with part('Marchepied'): bloc(x - .40, x + .40, y - .17, y + .30, z, z + h, s.C['bo'], b=.02)
    employe(x, y, z + h)


@gabarit('cabas-caddies')
def caddies(n):
    ardoise = FACADES.ardoise      # au niveau 3, l'ardoise commune tombe devant le premier guichet : elle passe à gauche du parvis
    if n > 3: FACADES.ardoise = lambda *a, **k: None      # le grand panneau suffit : le premier client se tenait contre le chevalet
    elif n == 3: FACADES.ardoise = lambda x, *a, **k: ardoise(-5.85, *a, **k)
    # l'hôte est plus haut que le client et décalé vers le portail ; sans écran, son visage et ses mains se voient
    poste, gabarits.employe = gabarits.employe, lambda x, y, z=0, cap=180: marchepied(x + .16, y, z, .32)
    caisse, gabarits.guichet = gabarits.guichet, lambda l, m, **k: caisse(l, m, ecran=False, **k)
    petite, gabarits.enseigne = gabarits.enseigne, lambda *a, **k: None      # le grand panneau remplace la petite enseigne du portail
    try: accueil(n, (.60, .45, .16, .42, .46)[n - 1])
    finally: FACADES.ardoise = ardoise; gabarits.enseigne = petite; gabarits.employe = poste; gabarits.guichet = caisse
    C, F, l, p = s.C, s.F, s.l, s.p; py = F + .75; Z = min(s.h - 1.55, (3.0, 3.15, 3.4, 3.8, 4.1)[n - 1]); zn = Z + (1.45, 1.5, 1.6, 2.0, 2.05)[n - 1]
    with part('Mâts du nom'):
        box((5.25, py + .10, (Z + zn) / 2), (.16, .16, zn - Z), C['bs'], b=.02); box((6.75, py + .10, zn / 2), (.18, .18, zn), C['bs'], b=.02); box((6.75, py + .10, .16), (.40, .40, .32), 'calcaire2', b=.03)
    gabarits.enseigne_guichet('LE GRAND CABAS', (5.42, py + .04, zn - .05), (4.4, 4.4, 4.45, 4.5, 4.55)[n - 1], (1.05, 1.08, 1.12, 1.16, 1.2)[n - 1], 52, fond=C['b'])
    employe(5.95, F + .75, .06)
    X = l / 2 - .78; k = (4, 5, 6, 7, 8)[n - 1]; y = p / 2 - .75
    with part('Rang de caddies'): rang_caddies(k, C['a'], at=(X, y, .0))
    abri_caddies(X, y - .34 * k - .85, y + .55, 0 if n < 2 else 2.0 + .1 * n, C['b'])
    if n < 3:
        with part('Second rang'): rang_caddies(3, C['b'], at=(-X, y, 0))
        abri_caddies(-X, y - .34 * 3 - .85, y + .55, 0, C['a'])
    else:
        x = -s.l * .12 if n < 5 else -2.35; yy = F + 2.6; z = faite(x, yy); e = (0, 0, .78, .95, 1.10)[n - 1]
        with part('Cabas du toit'): bloc(x - .50 * e, x + .50 * e, yy - .36 * e, yy + .36 * e, z - .22, z + .10, C['bs'], b=.02); cabas(C['a'], e, at=(x, yy, z + .12))


# ---------------------------------------------------------------- fruits et légumes, première installation
def etal(y, large, prof, h, graine, rangs=2):
    """étal à deux pans : cageots inclinés vers chaque rangée de clients"""
    C = s.C; pente = 20
    for sg in (-1, 1):
        for x in [-large / 2 + .25 + (large - .5) * i / max(1, round(large / 1.8)) for i in range(max(1, round(large / 1.8)) + 1)]: box((x, y + sg * prof * .40, h * .35), (.10, .10, h * .7), C['bs'], b=0, detail=0)
        box((0, y + sg * (prof * .5 - .02), h * .62), (large, .05, .26), C['a'] if sg < 0 else C['b'], b=.01); c = (0, y + sg * prof * .25, h * .80)
        box(c, (large, prof * .52, .07), C['bo'], rot=(-sg * pente, 0, 0), b=.01)
        m = max(2, round(large / .74)); pas = large / m
        for i in range(m):
            for r in range(rangs):
                d = prof * (.38 - .245 * r); cageot(-large / 2 + pas * (i + .5), y + sg * d, h * .80 + (prof * .25 - d) * math.tan(R(pente)) + .05, -sg * pente, graine + i // 2 + r * 3 + (sg > 0) * 2, min(.68, pas - .05), .54)
    box((0, y, h * .55), (large, .10, h * 1.02), C['bs'], b=0)


def balance(x, y, z):
    """balance romaine : cadran et plateau pendu"""
    tube([(x, y, z), (x, y, z - .30)], .02, 'anthracite', 5); tube([(x, y - .05, z - .50), (x, y + .05, z - .50)], .22, 'ivoire', 14, False); tube([(x, y - .07, z - .50), (x, y - .05, z - .50)], .16, 'corail2', 12, False)
    for sg in (-1, 1): tube([(x, y, z - .70), (x + sg * .24, y, z - 1.0)], .012, 'anthracite', 4)
    cyl((x, y, z - 1.06), .27, .07, 'or_', 12)


@gabarit('cabas-primeurs')
def primeurs(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    blocs = [(-1.6, (3.6, 5.6, 8.0)[n - 1])] if n < 4 else [(-2.0, (7.4, 9.6)[n - 4]), (2.8, (7.4, 9.6)[n - 4])]
    prof, h = 2.3, 1.02; w = max(b[1] for b in blocs); cx = w / 2 + .85; rangs = [k // 2 + k % 2, k // 2] if n < 4 else [k // 4] * 4
    X1 = min(cx + 1.1, l / 2 - .05); fond = min(p / 2 - .05, blocs[-1][0] + 2.9 + (.35 if n == 5 else 0)); FACADES.parvis(-X1, X1, F + .30, fond, .05, seed=n)
    for b, (y, large) in enumerate(blocs):
        with part('Étal'): etal(y, large, prof, h, b * 3)
        rang(etaler(rangs[2 * b], large * .94), y - prof / 2 - .48, 0, cx); rang(etaler(rangs[2 * b + 1], large * .94), y + prof / 2 + .48, 180, cx)
    employe(cx - .15, blocs[0][0] + .1, .05)
    for b, (y, large) in enumerate(blocs):
        H = (0, 2.55, 2.9, 3.05, 3.2)[n - 1] + .30 * b; X = large / 2 + .18
        if n == 1:
            with part('Parasol du marché'):
                for sg in (-1, 1): cyl((sg * 1.1, y, h), .05, 2.0, C['bs'], 8); chapiteau(sg * 1.1, y, 1.02, h + 1.75, .55, C['a'] if sg < 0 else C['b'], n=8, bord=.20)
            continue
        with part('Halle'):
            poteaux([(sg * X, y) for sg in (-1, 1)] + ([(0, y)] if large > 7 else []), .05, H + .55, C['bs'], .15); poutre((-X - .2, y, H + .5), (X + .2, y, H + .5), .14, .20, C['bs'], 0)
            for sg in (-1, 1): poutre((sg * X, y, H - .35), (sg * (X - .55), y, H + .45), .09, .09, C['bo'], 0)
        with part('Auvent'): toile(-X - .25, X + .25, y - .62, y + .04, H + .18, H + .62, (C['a'], C['b'])[b], pas=.55); toile(-X - .25, X + .25, y + .62, y + .05, H + .185, H + .625, (C['a'], C['b'])[b], pas=.55)
        for sg in ((-1, 1) if n > 2 else (1,)): balance(sg * (large / 2 - .8), y - .36, H + .25)
        if n > 2: FACADES.lanternes([(sg * large * .22, y - .40, H - .15) for sg in (-1, 1)])
    parcelle(X1, p, ('potager',))
    bas = fond - .55
    if n < 4:
        with part('Potager'):
            ya, yb = fond + .30, p / 2 - .15; xa = X1 - .1; rg = max(2, int((yb - ya) / .85))
            bloc(-xa, xa, ya, yb, -.05, .10, 'terre2', b=.03)
            for j in range(rg):
                y = ya + (yb - ya) * (j + .5) / rg; bloc(-xa + .25, xa - .25, y - .26, y + .26, .05, .22, 'terre', b=.05); q = int(2 * (xa - .4) / .62)
                for i in range(q):
                    x = -xa + .55 + i * .62
                    if j % 3 == 0: salade(x, y, .32, .24)
                    elif j % 3 == 1: boule((x, y, .25), .13, 'orange', 7, 4); [tube([(x, y, .30), (x + .13 * c, y, .66)], [.05, .02], 'feuille2', 5) for c in (-1, 0, 1)]
                    else: tube([(x, y, .15), (x, y, .95)], .025, 'bois', 4); boule((x, y, .62), .20, 'feuille', 7, 4, (1, 1, 1.5)); boule((x + .12, y - .14, .55), .09, 'rouge', 6, 4); boule((x - .10, y - .15, .78), .09, 'rouge', 6, 4)
            for sg in (-1, 1): garde([(sg * (xa + .06), ya, 0), (sg * (xa + .06), yb, 0)], .6, C['bo'], 'clair', pas=.9)
    with part('Réserve de cageots'):
        for i in range(2 + n // 2): cageot(-X1 + .55, bas - .05 - .62 * (i // 3), .05 + .24 * (i % 3), 0, i + n)
        if n > 1: cageot(X1 - .55, bas, .05, 0, 6); cageot(X1 - .55, bas, .29, 0, 1)
    FACADES.ardoise(X1 - .45, F + .75, .0, pied=True)
    if n == 2:
        with part('Carotte d’enseigne'): legume('carotte', 0, blocs[0][0], 3.02, .62)
    if n in (3, 4):
        y, H = blocs[-1][0], (2.9, 3.35)[n - 3]
        with part('Légumes d’enseigne'): legume('tomate', 0, y, H + .58, .62 if n == 3 else .74); legume('carotte', -1.5, y, H + .60, .62 if n == 3 else .78); n == 4 and legume('carotte', 1.5, y, H + .60, .78)
    if n >= 3: enseigne('FRUITS & LÉGUMES', 4.4 if n < 5 else 5.2, .52, C['nuit'], lum=n > 3, at=(0, blocs[0][0] - .78, (2.9, 3.05, 3.2)[n - 3] + .48))
    if n == 5:
        y = blocs[1][0]; X = w / 2 + .45
        with part('Charpente'):
            for x in (-X, X): box((x, fond - .25, 2.3), (.20, .20, 4.5), C['bs'], b=.02, detail=0); box((x, y + .0, 2.3), (.18, .18, 4.5), C['bs'], b=.02, detail=0)
            FACADES.toit_long(-X - .1, X + .1, y - .05, fond - .2, 4.5, .95)
        with part('Tomate géante'): cyl((0, y + .85, 5.28), .62, .30, C['bs'], 14); legume('tomate', 0, y + .85, 5.45, .62)
        with part('Carottes géantes'): [legume('carotte', sg * 2.6, y + .85, 5.20, .58) for sg in (-1, 1)]
    if n >= 2: [jardiniere(1.1, .46, .42, n + i, ('rose', 'citron')[i], C['bo'], at=(sg * (X1 - 1.9), F + .58, .05)) for i, sg in enumerate((-1, 1))]


# ---------------------------------------------------------------- allées de l'épicerie
def gondole(x, y0, y1, h, graine, tete=True, larg=1.06):
    """rayon double le long de Y, garni des deux côtés et sur le dessus ; tête de gondole face au client"""
    C = s.C; L = y1 - y0; etages = max(2, round(h / .55)); pas = h / etages
    bloc(x - larg / 2, x + larg / 2, y0, y1, 0, .16, C['bs'], b=0); bloc(x - .05, x + .05, y0 + .05, y1 - .05, .1, h + .06, C['b'], b=0)
    for e in range(1, etages + 1): bloc(x - larg / 2, x + larg / 2, y0, y1, pas * e - .03, pas * e + .03, C['bo'], b=0)
    m = max(3, round(L / .46)); d = L / m
    for e in range(etages + 1):
        z = (.16 if e == 0 else pas * e + .03); hh = pas * .68 if e < etages else .40
        for i in range(m):
            c = RAYON[(graine + e * 3 + i // 2) % len(RAYON)]; y = y0 + d * (i + .5)
            for sg in (-1, 1):
                xx = x + sg * larg * .29; v = (i * 7 + e * 5 + sg) % 3
                if v == 0: cyl((xx, y, z), min(d * .40, .19), hh * .86, c, 8)
                else: box((xx, y, z + hh * (.5 if v == 1 else .40)), (larg * .34, d * .78, hh * (1 if v == 1 else .80)), c, b=0, detail=0)
    if tete:
        for q, a in ((C['a'], .0),):
            bloc(x - larg / 2 - .04, x + larg / 2 + .04, y0 - .50, y0 - .02, 0, .30, q, b=.02)
            for r, kk in enumerate((3, 2, 1)):
                for i in range(kk): cyl((x + (i - (kk - 1) / 2) * .32, y0 - .26, .30 + .34 * r), .15, .32, RAYON[(graine + r) % 8], 9); cyl((x + (i - (kk - 1) / 2) * .32, y0 - .26, .40 + .34 * r), .153, .12, 'ivoire', 9)
            box((x, y0 - .02, h + .56), (larg + .06, .07, .42), C['nuit'], b=.02); box((x, y0 - .065, h + .56), (larg * .62, .03, .14), RAYON[graine % 8], b=0); poteaux([(x - larg * .4, y0 + .04), (x + larg * .4, y0 + .04)], h, h + .40, C['bs'], .06)


@gabarit('cabas-epicerie')
def epicerie(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; e = l / 4
    y0 = F + 2.35; y1 = (.4, 1.9, 2.1, 3.0, 3.5)[n - 1]; larges = n >= 3; h = (1.15, 1.15, 1.65, 1.65, 1.7)[n - 1]
    A = (-5.1, -1.7, 1.7, 5.1) if larges else (-2.4, 2.4)
    P = [(-e, F + .95, .0), ((A[0] - e) / 2, F + 1.5, 0), (A[0], y0 + .5, 0)]
    for j, x in enumerate(A):
        haut = j % 2 == 0; b = A[j + 1] if j + 1 < len(A) else None; r = (b - x) / 2 if b is not None else 0
        ya, yb = (y0 + .5, y1) if haut else (y1, y0 + .5)
        P += [(x, ya + (yb - ya) * t, 0) for t in (.25, .5, .75, 1)]
        if b is not None: d = .75 if haut else -.62; P += [(x + r * .45, yb + d, 0), (b - r * .45, yb + d, 0), (b, yb, 0)]
    P += [((A[-1] + e) / 2, F + 1.5, 0), (e, F + .95, 0)]
    L = crv(P, 120 if larges else 80)
    X = (4.9, 5.2, 7.2, 7.75, 7.85)[n - 1]; fond = min(p / 2 - .05, y1 + 2.3)
    if n < 3: FACADES.parvis(-X, X, F + .30, fond, .04, seed=n)
    else: FACADES.damier(-X, X, F + .30, fond, .04, 'creme', 'ivoire' if n == 3 else clair(C['b']), pas=.9)
    parcelle(X, fond, ('courges',))
    for _ in range(k): place([(q.x, q.y, .04) for q in L], [(-e, F + .6, 0)], [(e, F + .6, 0)], lane=0, pose='marche', mode='visite', prop='caddie-pousse')
    for j in range(len(A) - 1):
        x = (A[j] + A[j + 1]) / 2; larg = 1.06 if larges else 1.9
        if larges:
            with part('Gondole'): gondole(x, y0 + (.72 if j != 1 else 1.05), y1 - .25, h, j * 3 + 1)
        else:
            for sg in (-1, 1):
                with part('Gondole'): gondole(x + sg * .56, y0 + .72, y1 - .2, h, 2 + sg * 2)
    if n in (2, 4, 5):
        xb = (4.35, 0, 0, 7.05, 7.15)[n - 1] if n > 3 else 4.5
        for sg in (-1, 1):
            with part('Rayon mural'): gondole(sg * xb, y0 + .9, y1 + .2, h + .25, 5 + sg, tete=False, larg=.86)
    yb = fond - .22; H = (2.1, 2.5, 3.0, 3.2, 3.4)[n - 1]; W = X - .15
    with part('Mur du fond'):
        FACADES.mur(-W, W, yb - .10, yb + .10, .04, H); FACADES.etageres(-W + .3, W - .3, yb - .12, .75, 2 if n < 3 else 3, RAYON)
        for x in (-W, 0, W): box((x, yb, H / 2), (.22, .30, H), C['bs'], b=.02, detail=0)
    with part('Toiture'):
        if n < 3: toile(-W - .1, W + .1, yb - 1.0, yb + .12, H - .05, H + .40, C['b'], pas=.6)
        else: toit_pente(-W - .1, W + .1, yb - 1.15, yb + .16, H + .02, H + .55, C['toit'], joint=C['toitj'])
        if n == 5:
            for sg in (-1, 1): FACADES.clocheton(sg * W * .62, yb - .42, H + .42, .62, m=C['a'])
    if n >= 3:
        zt = H + .30; e = (.50, .62, .78)[n - 3]
        with part('Articles du toit'):
            for i, sg in enumerate((-1, 1)):
                x = sg * W * (.62 if n < 5 else .40); box((x, yb - .45, H + .33), (1.1 * e + .20, .56, .34), C['bs'], b=.02); (conserve('rouge', .62 * e, 1.35 * e, at=(x, yb - .45, H + .48)) if sg < 0 else boite('jaune', 1.3 * e, .8 * e, 1.7 * e, at=(x, yb - .45, H + .48)))
    if n == 5:
        with part('Verrière'):
            ya = 1.35; poteaux([(x, ya) for x in (-W + .05, -3.4, 0, 3.4, W - .05)], .04, 3.55, C['bs'], .15); poutre((-W, ya, 3.55), (W, ya, 3.55), .16, .22, C['a'], 0); verriere(-W, W, ya, yb - 1.0, 3.62, 3.95, 10, C['b'], .09)
    enseigne('ÉPICERIE' if n < 5 else 'ÉPICERIE FINE', (2.6, 3.0, 3.4, 3.8, 4.6)[n - 1], (.5, .55, .62, .68, .74)[n - 1], C['nuit'], lum=n > 3, at=(0, yb - (1.08 if n < 3 else 1.28), H + (.12 if n < 3 else .30)))
    employe(0 if larges else 0, yb - .62, .04)
    if n >= 4:
        with part('Pyramide de conserves'):
            x0 = 0; yy = y0 + .18
            for r in range(4):
                for i in range(4 - r): conserve(RAYON[r], .24, .46, at=(x0 + (i - (3 - r) / 2) * .50, yy, .04 + .46 * r))
    with part('Caddies en attente'): rang_caddies(3 if n < 4 else 4, C['a'], at=(0, F + 1.75, .04), yaw=90) if n < 4 else None
    if n >= 3: guirlande((-X + .1, F + .55, 2.7), (X - .1, F + .55, 2.7), .45, 19, n == 5); poteaux([(-X + .1, F + .55), (X - .1, F + .55)], 0, 2.8, C['bs'], .1)
    FACADES.ardoise(e - 1.5 if not larges else -e + 1.5, F + .55, .0, pied=True)


# ---------------------------------------------------------------- le Grand Froid
def igloo(x, y, r):
    rangs = 5; cols = 14
    vs, fs, ms = [], [], []
    for j in range(rangs + 1):
        a = math.pi / 2 * j / rangs; q = r * math.cos(a) if j < rangs else .05; z = r * .92 * math.sin(a)
        for i in range(cols): t = TAU * (i + .5 * (j % 2)) / cols; vs.append((x + q * math.cos(t), y + q * math.sin(t), z))
    for j in range(rangs):
        for i in range(cols):
            a, b, c, d = cols * j + i, cols * j + (i + 1) % cols, cols * (j + 1) + (i + 1) % cols, cols * (j + 1) + i; fs.append((a, b, c, d)); ms.append(('nuage', 'vitre2', 'onde1')[(i + 2 * j) % 3 if (i + j) % 4 == 0 else (i + j) % 2])
    emit(vs, fs + [tuple(range(cols - 1, -1, -1)), tuple(cols * rangs + i for i in range(cols))], ms + ['neige', 'nuage'], detail=0)
    w = r * .44; A = [(x + w * math.cos(math.pi * t / 8), y - r * .80, w * 1.25 * math.sin(math.pi * t / 8)) for t in range(9)]
    for d in (0, .20, .40): tube([(a, b - d, c) for a, b, c in A], .13, 'nuage' if d != .2 else 'neige', 7)
    extr([(a - x, c) for a, _, c in A], .06, 'nuit', at=(x, y - r * .80 - .16, 0))


def ours(x, y, z, e=1., m='nuage'):
    boule((x, y, z + .55 * e), .52 * e, m, 11, 7, (1, .9, 1.06)); boule((x, y - .10 * e, z + 1.22 * e), .36 * e, m, 10, 7); boule((x, y - .42 * e, z + 1.14 * e), .16 * e, 'neige', 8, 5); boule((x, y - .56 * e, z + 1.18 * e), .06 * e, 'noir', 6, 4)
    for sg in (-1, 1): boule((x + sg * .25 * e, y - .02 * e, z + 1.52 * e), .12 * e, m, 7, 4); boule((x + sg * .13 * e, y - .41 * e, z + 1.32 * e), .045 * e, 'noir', 6, 4); boule((x + sg * .44 * e, y - .26 * e, z + .62 * e), .17 * e, m, 7, 5, (1, 1.5, 1)); boule((x + sg * .28 * e, y - .36 * e, z + .14 * e), .20 * e, m, 7, 5, (1, 1.5, .8))
    tube([(x + .36 * e * math.cos(TAU * i / 10), y - .05 * e + .32 * e * math.sin(TAU * i / 10), z + .95 * e) for i in range(10)], .08 * e, 'corail2', 6, True, True)


def manchot(x, y, z, e=1.):
    boule((x, y, z + .38 * e), .28 * e, 'nuit', 9, 6, (1, .9, 1.35)); boule((x, y - .08 * e, z + .36 * e), .23 * e, 'nuage', 9, 6, (1, .9, 1.3)); boule((x, y, z + .84 * e), .19 * e, 'nuit', 8, 5); tube([(x, y - .14 * e, z + .84 * e), (x, y - .32 * e, z + .80 * e)], [.06 * e, .01], 'orange', 6)
    for sg in (-1, 1): boule((x + sg * .11 * e, y - .12 * e, z + .03 * e), .09 * e, 'orange', 6, 3, (1, 1.6, .5)); boule((x + sg * .08 * e, y - .15 * e, z + .90 * e), .035 * e, 'ivoire', 5, 3)


def glacon(x, y, h, r, k=0):
    loft([(0, r, r * .9, 0), (h * .55, r * .72, r * .66, 0), (h * .86, r * .34, r * .3, 0), (h, .03, .03, 0)], ['vitre2', 'nuage', 'onde1', 'vitre2', 'neige', 'onde1'] * 3 + ['neige', 'nuage'], 6, False, at=(x, y, -.02), rot=(0, 0, 17 * k))


@gabarit('cabas-froid')
def froid(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; w = (2.9, 4.3, 5.7, 7.7, 9.6)[n - 1]; y = F + 3.55; prof = 1.9; h = .92; cx = w / 2 + .84; av = k // 2 + k % 2
    X1 = min(cx + 1.25, l / 2 - .05); fond = (2.1, 3.0, 4.4, 5.0, 5.45)[n - 1]
    prisme(arrondi(rect(-X1, X1, F + .32, fond), 1.2, 6), -.05, .05, 'vitre2', 'neige', b=.02)
    parcelle(X1, fond, ('neige',))
    with part('Plaques de glace'):      # dalles de banquise séparées par des rigoles, devant et derrière les bacs
        r_ = random.Random(3)
        for y0, y1 in ((F + .62, y - 1.25), (y + 1.25, fond - .30)):
            m = max(3, round((X1 * 2 - .8) / 1.9)); nb = max(1, round((y1 - y0) / 1.5)); lx, ly = (X1 * 2 - .8) / m, (y1 - y0) / nb
            for j in range(nb):
                for i in range(m):
                    x0, yy = -X1 + .4 + lx * i, y0 + ly * j; e_ = lambda: r_.uniform(.05, .26); prisme([(x0 + e_(), yy + .05), (x0 + lx - e_(), yy + .05), (x0 + lx - .05, yy + ly * r_.uniform(.35, .65)), (x0 + lx - e_(), yy + ly - .05), (x0 + e_(), yy + ly - .05), (x0 + .05, yy + ly * r_.uniform(.35, .65))], .02, .056, ('vitre2', 'nuage', 'onde1')[(i + j * 2 + (r_.random() > .7)) % 3] if (i + j) % 2 == 0 else 'nuage')
    with part('Bacs givrés'):
        m = max(2, round(w / 1.42)); d = w / m
        for i in range(m):
            x = -w / 2 + d * (i + .5); box((x, y, h * .42), (d - .05, prof, h * .76), 'nuage', b=.05); box((x, y, .06), (d - .12, prof - .1, .12), 'anthracite', b=0); box((x, y - prof / 2 - .01, h * .46), (d - .20, .04, .20), C['b'] if i % 2 else C['a'], b=0); box((x, y + prof / 2 + .01, h * .46), (d - .20, .04, .20), C['b'], b=0)
            bloc(x - d / 2 + .14, x + d / 2 - .14, y - prof / 2 + .14, y + prof / 2 - .14, h * .78, h * .82, 'onde1', b=0)
            for a in range(3):
                for b in range(4): box((x - d * .28 + d * .28 * a, y - prof * .34 + prof * .227 * b, h * .88), (d * .23, prof * .18, .13), RAYON[(a + 2 * b + i) % 8], b=0, detail=0)
            tube([(x - d / 2 + .08, y - prof / 2 + .08, h * .84), (x + d / 2 - .08, y - prof / 2 + .08, h * .84), (x + d / 2 - .08, y + prof / 2 - .08, h * .84), (x - d / 2 + .08, y + prof / 2 - .08, h * .84)], .05, 'neige', 5, False, True)
    rang(etaler(av, w * .96), y - prof / 2 - .48, 0, cx); rang(etaler(k - av, w * .96), y + prof / 2 + .48, 180, cx); employe(cx - .1, y, .05)
    with part('Banquise'):
        for i, (sx, yy, hh, r) in enumerate(((-1, fond - .75, .9, .46), (1, fond - .8, 1.2, .5), (-1, fond - 1.55, .6, .32), (1, fond - 1.7, .7, .36))): glacon(sx * (X1 - .62), yy, hh * (1 + .22 * n), r * (1 + .06 * n), i)
    if n == 2: ours(0, fond - .75, .05, 1.0)
    if n >= 3:
        r = (1.35, 1.75, 2.0)[n - 3]; yi = fond - r - .12
        with part('Igloo'): igloo(0, yi, r)
        ours(r + .95, fond - .95, .05, 1.0 + .08 * (n - 3)); [manchot(-r - .65 - .62 * i, fond - .85 - .25 * i, .05, .95 - .18 * i) for i in range(n - 1)]
    H = (2.4, 2.7, 3.0, 3.3, 3.6)[n - 1]
    with part('Arche de glace'):
        z_ = H; L_ = crv([(-w / 2 - .04, y, 0), (-w / 2 - .06, y, z_ * .62), (-w * .30, y, z_ * .96), (0, y, z_ + .12), (w * .30, y, z_ * .96), (w / 2 + .06, y, z_ * .62), (w / 2 + .04, y, 0)], 22)
        tube(L_, [.17 + .02 * (i % 3) for i in range(len(L_))], 'nuage', 7)
        for i in range(3, len(L_) - 3):
            q = L_[i]; hh = (.42, .24, .56, .30)[i % 4]; tube([(q.x, q.y, q.z - .05), (q.x, q.y, q.z - .15 - hh)], [.085, .008], ('vitre2', 'onde1')[i % 2], 5)
    enseigne('LE GRAND FROID' if n > 1 else 'SURGELÉS', min(w * .62, 4.4), (.46, .5, .56, .62, .68)[n - 1], 'cobalt', lum=n > 3, at=(0, y - .24, H + .02))
    if n == 5:
        for sg in (-1, 1):
            with part('Aiguille de glace'): glacon(sg * 3.9, fond - 1.05, 6.0, .78, sg + 1); glacon(sg * 4.65, fond - .75, 4.2, .55, sg + 3); glacon(sg * 3.15, fond - .55, 3.5, .5, sg + 5)
        manchot(0, yi, 2.0 * .92 - .03, 1.15)
    for sg in (-1, 1): [boule((sg * (X1 - .40 + .12 * i), F + .75 + .55 * i, .06), .27 - .07 * i, 'nuage', 8, 4, (1.1, 1, .7)) for i in range(2)]


# ---------------------------------------------------------------- le Grand Rayon, attraction vedette
def tapis(L, demi=.74, rampe=True):
    """tapis roulant tiré de la ligne des caddies : bande sombre à chevrons, rives jaunes et mains courantes basses"""
    W = cotes(L); vs, fs, ms = [], [], []; C = s.C; d = 0
    for q, w in zip(L, W): vs += [q - w * demi, q + w * demi, q + w * demi - V((0, 0, .16)), q - w * demi - V((0, 0, .16))]
    for j in range(len(L) - 1):
        d += (L[j + 1] - L[j]).length; a, b = 4 * j, 4 * j + 4; fs += [(a, a + 1, b + 1, b), (a + 1, a + 2, b + 2, b + 1), (a + 2, a + 3, b + 3, b + 2), (a + 3, a, b, b + 3)]; ms += [('anthracite', 'ardoise')[int(d / .9) % 2], 'jaune', 'nuit', 'jaune']
    fs += [(3, 2, 1, 0), tuple(len(vs) - 4 + i for i in range(4))]; ms += ['jaune', 'jaune']; emit(vs, fs, ms, detail=0)
    if rampe:
        for sg in (-1, 1): tube([q + w * sg * (demi + .02) + V((0, 0, .17)) for q, w in zip(L, W)], .06, C['a'], 6)
    return W


@gabarit('cabas-grand-rayon')
def grand_rayon(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; e = l / 4; z0 = .12
    a = (5.7, 6.4, 7.0, 7.6, 8.0)[n - 1]; H = (1.7, 2.7, 3.7, 4.7, 5.6)[n - 1]; yA = F + 3.1; yB = yA + 2.15; yC = (2.1, 2.9, 3.8, 4.7, 5.5)[n - 1]; xr = a + 2.0; ym = (yB + yC) / 2
    P = [(-a, yA, z0), (-a + 1.0, yA, z0 + .01), (-a * .45, yA, .10 * H + z0), (0, yA, .20 * H + z0), (a * .45, yA, .31 * H + z0), (a - 1.0, yA, .41 * H + z0), (a - .12, yA + .42, .44 * H + z0), (a - .12, yB - .42, .47 * H + z0), (a - 1.0, yB, .50 * H + z0),
         (a * .45, yB, .61 * H + z0), (0, yB, .73 * H + z0), (-a * .45, yB, .85 * H + z0), (-a + .7, yB, .96 * H + z0), (-a - .35, yB + .75, H + z0), (-a - .55, ym, H + z0), (-a - .35, yC - .75, .99 * H + z0), (-a + .7, yC, .95 * H + z0),
         (-a * .4, yC, .84 * H + z0), (a * .1, yC, .70 * H + z0), (a * .6, yC, .57 * H + z0), (xr - 1.2, yC, .46 * H + z0), (xr - .2, yC - .55, .42 * H + z0), (xr, yC - 1.6, .37 * H + z0), (xr, ym, .22 * H + z0), (xr, yB, .09 * H + z0), (xr, yB - 1.0, .03 * H + z0), (xr, yA, z0)]
    L = [V(q) for q in crv(P, 168)]
    FACADES.damier(-a - 1.25, xr + .85 if n < 5 else l / 2 - .05, yA - .85, yC + 1.1, .03, 'creme', 'ivoire', pas=1.1) if n > 2 else FACADES.parvis(-a - 1.25, xr + .8, yA - .85, yC + 1.0, .05, seed=n)
    n < 5 and parcelle(xr + .85, yC + 1.1, ('conserves', 'conserves', 'lavande'))
    W = cotes(L); bas = next(i for i, q in enumerate(L) if q.x > -a + 1.35)
    with part('Embarquement'): tapis(L[:bas + 1], rampe=False)
    with part('Tapis roulant'): tapis(L[bas:])
    with part('Appuis du tapis'): chevalets(L, W, C['b'], lambda x, y, z: not (yA - .9 < y < yA + .9 and z > .46 * H + z0 + .05) and not (abs(x - xr) < 1.0 and y < yA + 2 and z < .8), pas=2.1, haut=.55)
    q0, q1 = yA - .80, F + .50
    with part('Quai'): terrasse(-max(a + .9, e + .9), -e + 1.1, q1, q0, .13, m=C['bo'], m2=C['bm'], bord=C['bs']); terrasse(e - 1.1, xr + .8, q1, q0, .13, m=C['bo'], m2=C['bm'], bord=C['bs'])
    for i in range(k): place([(q.x, q.y, q.z + .02) for q in L], [(-e, q0 - .75, .13), (-a, q0 - .55, .13)], [(xr, q0 - .55, .13), (e, q0 - .75, .13)], lane=0, pose='pilote', mode='piste', prop='caddie')
    employe(-e + .75, q0 - .45, .13)
    # le rayonnage géant, entre les deux rampes de façade et la descente
    et = (2, 2, 3, 3, 4)[n - 1]; pas = (2.15, 2.55, 2.45, 2.75, 2.42)[n - 1]; x1 = a - .75; r0 = yB + 1.25; D = min(2.7, yC - 1.15 - r0); r1 = r0 + D; yr = (r0 + r1) / 2; T = et * pas; m = max(4, round(2 * x1 / 2.25)); d = 2 * x1 / m
    with part('Rayonnage géant'):
        for i in range(0, m + 1, 2 if m % 2 == 0 else 1):
            x = -x1 + d * i
            for y in (r0, r1): box((x, y, T / 2 + .1), (.24, .24, T + .2), C['b'], b=.02, detail=0); box((x, y, .07), (.46, .46, .14), 'beton2', b=.02)
            for j in range(et): poutre((x, r0, pas * j + .3), (x, r1, pas * (j + 1) - .1), .09, .09, clair(C['b']), 0)
        for j in range(1, et + 1):
            z = pas * j
            for y in (r0, r1): box((0, y, z), (2 * x1 + .3, .20, .26), C['a'], b=.02, detail=0)
            bloc(-x1, x1, r0, r1, z - .02, z + .10, C['bo'], b=0)
        bloc(-x1, x1, r1 + .05, r1 + .13, .2, T, 'ivoire', b=0)
    with part('Articles géants'):
        r = random.Random(4)
        for j in range(et):
            z = pas * j + (.10 if j else .03); f = min(1.28, (pas - .42) / 1.9)
            for i in range(m):
                c = (i * 2 + j * 3) % 6; x = -x1 + d * (i + .5); ARTICLES[c]((x, yr - D * .14, z), RAYON[(i * 3 + j * 5) % 8], f)
                if n > 2 and c in (1, 3, 4): ARTICLES[c]((x + .45 * f, yr + D * .26, z), RAYON[(i * 3 + j * 5 + 1) % 8], f * .92)
        for j in range(1, et + 1):
            for i in range(m): box((-x1 + d * (i + .5), r0 - .12, pas * j), (.62, .05, .34), 'jaune' if (i + j) % 3 else 'ivoire', b=.01)
    zt = T + .12
    with part('Enseigne géante'):
        w = (5.2, 5.6, 6.2, 6.6, 7.0)[n - 1]; hh = (.9, .95, 1.05, 1.1, 1.15)[n - 1]; poteaux([(sg * w * .40, r0 + .12) for sg in (-1, 1)], zt - .1, zt + hh + .10, C['bs'], .18)
    enseigne('LE GRAND RAYON', w, hh, C['nuit'], lum=n > 2, at=(0, r0 - .04, zt + hh / 2 + .14))
    yt = yr + .35
    with part('Sommet'):
        if n == 1: [conserve(RAYON[i], .42, .85, at=(x, yt, zt)) for i, x in enumerate((-x1 + .8, -x1 + 1.75, x1 - .8))]; conserve('jaune', .42, .85, at=(-x1 + 1.27, yt, zt + .87))
        if n == 2: [boite(RAYON[i], 1.0, .7, 1.45, at=(x, yt, zt)) for i, x in enumerate((-x1 + .8, x1 - 2.0, x1 - .8))]
        if n >= 3:
            for sg in (-1, 1):
                b = 4 if n > 3 else 3; x = sg * (x1 - .25 - b * .46)
                for q in range(b):
                    for i in range(b - q): conserve(RAYON[(q * 2 + (sg > 0)) % 8], .44, .84, at=(x + (i - (b - 1 - q) / 2) * .92, yt, zt + .85 * q))
    if n >= 4:
        with part('Cascade de boîtes'):      # les conserves dévalent un toboggan du rayon vers la descente
            G_ = crv([(x1 - .2, yr, T * .80), (x1 + .55, yr, T * .62), (x1 + 1.0, yr + .1, T * .36), (x1 + 1.05, yr + .1, .5)], 12); tube([q + V((0, -.42, 0)) for q in G_], .07, 'argent', 6); tube([q + V((0, .42, 0)) for q in G_], .07, 'argent', 6)
            for i in range(1, 12, 2): q = G_[i]; tube([q + V((0, -.38, .10)), q + V((0, .38, .10))], .30, RAYON[i % 8], 10, False)
    if n == 5:
        with part('Cabas géant'): cabas(C['a'], 1.95, at=(0, yt + .30, zt + .05))
    X = (-e - 1.9, -e + 1.3)
    with part('Portique'):
        zz = (2.5, 2.6, 2.8, 3.0, 3.2)[n - 1]; yy = q1 + .22; poteaux([(x, yy) for x in X], 0, zz + .2, C['bs'], .16); toile(X[0] - .2, X[1] + .2, yy - .35, yy + .55, zz + .05, zz + .42, C['a'], pas=.45)
        if n > 1: cabas(C['b'], .62 + .05 * n, at=((X[0] + X[1]) / 2, yy + .22, zz + .40))
    if n > 2: [drapeau((C['a'], C['b'])[i], 4.4, at=(x, F + .55, 0)) for i, x in enumerate((-1.6, 1.6))]
    with part('Jardin de façade'): FACADES.massif_fleuri(-2.9, 2.9, F + .9, F + 1.85, n)


# ---------------------------------------------------------------- échoppes : un produit géant par commerce
def croissant(x, y, z, e=1.):
    m = 11; A = [-1.75 + 3.5 * i / m for i in range(m + 1)]
    P = [(x + .95 * e * math.sin(a), y - .18 * e * math.cos(a), z + (.16 + .78 * math.cos(a)) * e) for a in A]; r = [e * (.07 + .43 * max(0, math.cos(a * .88)) ** .85) for a in A]
    for i in range(m): tube([P[i], P[i + 1]], [r[i] * 1.05, r[i + 1] * (.90 if i < m // 2 else .97)], ('ocre', 'or_')[i % 2], 10)


def panier_a_pain(x, y, z, e=1.):
    cyl((x, y, z), .42 * e, .55 * e, 'panneau2', 12, .52 * e); tube([(x + .52 * e * math.cos(TAU * i / 12), y + .52 * e * math.sin(TAU * i / 12), z + .55 * e) for i in range(12)], .06 * e, 'bois', 6, True, True)
    for i, (u, v, h) in enumerate(((-.24, .1, 1.35), (.0, -.12, 1.55), (.24, .08, 1.30), (.05, .24, 1.45))): tube([(x + u * .6 * e, y + v * e, z + .2 * e), (x + u * 1.5 * e, y + v * e, z + h * e)], .12 * e, ('ocre', 'or_')[i % 2], 8); boule((x + u * 1.5 * e, y + v * e, z + h * e), .12 * e, ('ocre', 'or_')[i % 2], 8, 5)


def fromage(x, y, z, e=1.):
    """part de gruyère : tranche claire trouée face au client, croûte orange derrière"""
    P = [(x + u * e, y + v * e) for u, v in ((-1.15, -.50), (1.15, -.50), (.95, .30), (.0, .72), (-.95, .30))]
    prisme([(x + (a - x) * 1.03, y + (b - y) * 1.04) for a, b in P], z, z + .15 * e, 'orange', 'orange', b=0); prisme(P, z + .14 * e, z + 1.10 * e, 'jaune', 'jaune', b=.03)
    for u, w, q in ((-.68, .50, .27), (.32, .52, .30), (-.14, .88, .15), (.86, .82, .17)): boule((x + u * e, y - .50 * e, z + w * e), q * e, 'bois', 10, 5, (1, .16, 1))
    for u, v, q in ((-.48, -.08, .25), (.38, .02, .28), (-.02, .40, .15)): boule((x + u * e, y + v * e, z + 1.10 * e), q * e, 'bois', 10, 5, (1, 1, .12))


def poisson(x, y, z, e=1., m='turquoise', m2='orange'):
    """poisson couché, tête à gauche, sur sa glace"""
    q = lambda u, v, w: (x + u * e, y + v * e, z + w * e)
    loft([(a * e, r * e, d * e, 0) for a, r, d in ((-1.25, .08, .07), (-1.05, .30, .20), (-.55, .55, .33), (.05, .58, .34), (.60, .38, .22), (1.0, .17, .10), (1.10, .13, .07))], m, 12, at=q(0, 0, .66), rot=(0, 90, 0))
    boule(q(-.25, -.04, .42), .46 * e, 'nuage', 10, 6, (1.5, .66, .62))
    extr([(1.0 * e, 0), (1.62 * e, .58 * e), (1.42 * e, 0), (1.62 * e, -.58 * e)][::-1], .12 * e, m2, at=q(0, 0, .66)); extr([(-.55 * e, 0), (.55 * e, 0), (.25 * e, .46 * e), (-.15 * e, .40 * e)], .10 * e, m2, at=q(0, 0, 1.16)); extr([(0, .16 * e), (.52 * e, -.14 * e), (.40 * e, .22 * e)], .08 * e, m2, at=q(-.2, -.36, .56))
    for sg in (-1, 1): boule(q(-.84, sg * .24, .80), .13 * e, 'ivoire', 8, 5); boule(q(-.88, sg * .33, .81), .065 * e, 'noir', 7, 4)
    for u in (-.45, -.1, .25): tube([q(u, -.24, 1.08), q(u + .10, -.36, .80), q(u, -.34, .52)], .03 * e, 'ivoire', 5)


def glaciere(x, y, z, l, d):
    bloc(x - l / 2, x + l / 2, y - d / 2, y + d / 2, z, z + .30, 'cobalt', b=.03); r = random.Random(3)
    for _ in range(int(l * 9)): boule((x + r.uniform(-l / 2 + .1, l / 2 - .1), y + r.uniform(-d / 2 + .1, d / 2 - .1), z + .32), r.uniform(.10, .17), r.choice(('nuage', 'vitre2', 'onde1')), 6, 4)


def tasse(x, y, z, e=1., m='framboise'):
    """tasse de couleur sur une petite soucoupe : bord clair, grande anse, café crème et vapeur"""
    cyl((x, y, z), .84 * e, .09 * e, 'ivoire', 20, .92 * e); cyl((x, y, z + .09 * e), .48 * e, 1.02 * e, m, 20, .80 * e); cyl((x, y, z + 1.08 * e), .84 * e, .09 * e, 'ivoire', 20); cyl((x, y, z + 1.155 * e), .70 * e, .03 * e, 'sombre', 20)
    tube([(x + (.14 + .30 * math.cos(TAU * i / 18)) * e - .14 * e, y + .30 * math.sin(TAU * i / 18) * e, z + 1.19 * e) for i in range(13)], .05 * e, 'creme', 6)
    tube([(x + (.66 + .46 * math.sin(math.pi * i / 8)) * e, y, z + (1.00 - .70 * i / 8) * e) for i in range(9)], .12 * e, m, 8)
    for k, u in enumerate((-.26, .04, .32)): tube(crv([(x + u * e, y, z + 1.18 * e), (x + (u + .13) * e, y, z + 1.42 * e), (x + (u - .07) * e, y, z + 1.66 * e), (x + (u + .05) * e, y, z + (1.90 + .10 * (k == 1)) * e)], 9), [.075 * e * (1 - .085 * j) for j in range(10)], 'nuage', 7)


def sac_cafe(x, y, z, e=1., m='panneau'):
    loft([(0, .36 * e, .28 * e, 0), (.35 * e, .44 * e, .34 * e, 0), (.80 * e, .38 * e, .30 * e, 0), (.92 * e, .28 * e, .22 * e, 0), (1.06 * e, .40 * e, .30 * e, 0)], m, 10, at=(x, y, z)); boule((x, y, z + 1.04 * e), .32 * e, 'sombre', 9, 5, (1, .8, .5)); boule((x, y - .33 * e, z + .46 * e), .15 * e, 'sombre', 8, 5, (.8, .4, 1.1))


def cube_jouet(x, y, z, e, m, m2, rot=0):
    box((x, y, z + e / 2), (e, e, e), m, rot=(0, 0, rot), b=.05 * e); a = R(rot); d = (math.sin(a), -math.cos(a))
    boule((x + d[0] * e * .5, y + d[1] * e * .5, z + e * .5), e * .27, m2, 10, 6, (1, .35, 1), rot=(0, 0, rot)); boule((x, y, z + e), e * .25, m2, 10, 5, (1, 1, .3))


def toupie(x, y, z, e=1.):
    loft([(0, .04 * e, .04 * e, 0), (.42 * e, .55 * e, .55 * e, 0), (.60 * e, .62 * e, .62 * e, 0), (.78 * e, .52 * e, .52 * e, 0), (.98 * e, .14 * e, .14 * e, 0), (1.35 * e, .07 * e, .07 * e, 0)], ['rouge'] * 14 + ['jaune'] * 14 + ['cobalt'] * 14 + ['jaune'] * 14 + ['ivoire'] * 14 + ['ivoire', 'ivoire'], 14, False, at=(x, y, z), rot=(0, 9, 0)); boule((x + .21 * e, y, z + 1.36 * e), .12 * e, 'or_', 8, 5)


def fusee(x, y, z, e=1.):
    loft([(.18 * e, .26 * e, .26 * e, 0), (.55 * e, .42 * e, .42 * e, 0), (1.15 * e, .40 * e, .40 * e, 0)], 'ivoire', 12, at=(x, y, z)); loft([(1.15 * e, .405 * e, .405 * e, 0), (1.55 * e, .24 * e, .24 * e, 0), (1.85 * e, .03 * e, .03 * e, 0)], 'rouge', 12, at=(x, y, z)); boule((x, y - .38 * e, z + .92 * e), .17 * e, 'cobalt', 9, 6, (1, .5, 1))
    for i in range(3): a = -math.pi / 2 + TAU * i / 3 + math.pi; box((x + .46 * e * math.cos(a), y + .46 * e * math.sin(a), z + .30 * e), (.40 * e, .07 * e, .60 * e), 'rouge', rot=(0, 0, math.degrees(a)), b=.02)


# teinte, seconde teinte, produits du comptoir, silhouettes : principale, d'appoint
ECHOPPES = {
    'boulangerie': ('or_', 'creme', ('ocre', 'or_', 'panneau', 'ocre3')),
    'cremerie': ('jaune', 'nuage', ('jaune', 'creme', 'orange', 'nuage')),
    'poissonnerie': ('cobalt', 'nuage', ('turquoise', 'corail', 'argent', 'orange')),
    'cafe': ('framboise', 'creme', ('sombre', 'ivoire', 'framboise', 'panneau')),
    'jouets': ('violet', 'jaune', ('rouge', 'jaune', 'cobalt', 'vert'))}


def article(nom, i, x, y, z, g=1.):
    """une marchandise du métier, posée en (x, y, z)"""
    if nom == 'boulangerie':
        if i % 2: [tube([(x + u * g, y - .13 * g, z - .05), (x + u * g, y + .14 * g, z + .12 * g)], .055 * g, ('ocre', 'or_')[j % 2], 7) for j, u in enumerate((-.13, 0, .13))]
        else: [boule((x + u * g, y + v * g, z + (.05 + v * .5) * g), .115 * g, 'ocre', 7, 4, (1, 1, .75)) for u, v in ((-.1, -.06), (.1, -.06), (0, .08))]
    elif nom == 'cremerie':
        if i % 2: meule(('or_', 'orange')[i // 2 % 2], .17 * g, .20 * g, at=(x, y, z - .03))
        else: [cyl((x + u * g, y, z - .03), .075 * g, .27 * g, 'nuage', 8, .05 * g) for u in (-.1, .1)]
    elif nom == 'poissonnerie':
        m = ('orange', 'corail', 'argent')[i % 3]; boule((x, y, z - .04), .2 * g, 'nuage', 8, 4, (1.1, .8, .4)); tube([(x - .17 * g, y, z + .06 * g), (x + .12 * g, y, z + .08 * g)], .08 * g, m, 7); tube([(x + .12 * g, y, z + .08 * g), (x + .21 * g, y, z + .15 * g)], .055 * g, m, 5)
    elif nom == 'cafe':
        m = ('framboise', 'teal', 'jaune')[i % 3]; cyl((x, y, z - .03), .15 * g, .03, 'ivoire', 12); cyl((x, y, z), .085 * g, .15 * g, m, 10, .12 * g); cyl((x, y, z + .145 * g), .10 * g, .02, 'sombre', 10)
    else:
        if i % 3 == 0: box((x, y, z + .09 * g), (.24 * g, .22 * g, .24 * g), 'rouge', rot=(0, 0, 14), b=.02); boule((x, y - .02, z + .25 * g), .09 * g, 'jaune', 8, 5)
        elif i % 3 == 1: boule((x, y, z + .11 * g), .14 * g, 'cobalt', 9, 6); boule((x, y - .09 * g, z + .13 * g), .07 * g, 'ivoire', 7, 4)
        else: boule((x, y, z + .06 * g), .12 * g, 'ocre', 8, 5); boule((x, y, z + .24 * g), .095 * g, 'ocre', 8, 5); [boule((x + u * g, y, z + .33 * g), .04 * g, 'ocre', 6, 4) for u in (-.075, .075)]


def devanture(nom, w, y, k, pas, vendeurs=()):
    """deux gradins devant les clients : ce que l'on vend se voit sous l'auvent, depuis la caméra du jeu"""
    libre = lambda x: all(abs(x - v) > .36 for v in vendeurs)      # devant chaque vendeur, le comptoir reste nu : on voit ses mains servir
    with part('Présentoir'):
        y1 = y - .19; L = w - .34; q = max(4, round(L / .56)); d = L / q
        box((0, y1 - .13, .30), (L, .24, .50), 'panneau2', b=.02); box((0, y1 - .15, .60), (L, .30, .07), 'panneau', rot=(28, 0, 0), b=.01)
        for i in range(q): article(nom, i, -L / 2 + d * (i + .5), y1 - .14, .71, 1.28)
        if nom != 'boulangerie': [article(nom, i + 1, -L / 2 + d * (i + 1), y - .16, 1.10, 1.20) for i in range(q - 1) if libre(-L / 2 + d * (i + 1))]
    if nom == 'boulangerie':
        with part('Pains du comptoir'):      # pièce à part : posés sur la tablette, les pains n'appartiennent pas au meuble
            for i in range(q - 1): libre(-L / 2 + d * (i + 1)) and article(nom, i + 1, -L / 2 + d * (i + 1), y - .16, 1.10, 1.20)


GENRES = dict(boulangerie='ble', cremerie='pre', poissonnerie='port', cafe='cafe', jouets='jouets')


@gabarit('cabas-echoppe')
def echoppe(n):
    """même comptoir sûr pour cinq commerces ; toit, enseigne et produit géant propres à chacun"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; nom = s.i['id']; t1, t2, prod = ECHOPPES[nom]
    pas = min(1.45, (l - 1.7) / k); w = min(l - .7, max((2.6, 3.7, 4.4, 5.0, 5.9)[n - 1], k * pas + .55)); y = F + 2.35; D = min(p / 2 - .2 - y, (1.7, 1.9, 2.2, 2.5, 2.8)[n - 1]); H = (2.80, 2.86, 2.94, 3.02, 3.34 if nom == 'cafe' else 3.10)[n - 1]; haut = s.h * 1.12 + .20; ym = y + D / 2 - .15
    FACADES.parvis(-w / 2 - .32, w / 2 + .32, F + .35, y + D + .08, .05, seed=n)
    X = [(i - (k - 1) / 2) * pas for i in range(k)]
    for x in X: place((x, y - .78, 0), [(x - .1, y - 1.06, 0), (x, y - .78, 0)], [(x + .1, y - 1.06, 0), (x + .32, F + .75, 0)], cap=0, mode=s.i['mode'])
    with part('Comptoir'): FACADES.comptoir(-w / 2 + .10, w / 2 - .10, y, .05, k, prod, m=t1)
    vendeurs = [x + .28 for x in X]; devanture(nom, w, y, k, pas, vendeurs)
    # chaque vendeur est à son poste, face à ses clients ; rien ne descend sous le toit devant les visages
    for x in vendeurs: marchepied(x, y + .54, .05)      # un vendeur par place, à peine décalé : il sert son client et reste visible à côté de lui
    for sg in (-1, 1) if w / 2 + 1.1 < l / 2 else (): jardin(*sorted((sg * (w / 2 + .46), sg * (l / 2 - .12))), y - .25, p / 2 - .12, GENRES[nom])
    jardin(-w / 2 - .1, w / 2 + .1, y + D + .30, p / 2 - .12, GENRES[nom])
    with part('Structure'):
        bloc(-w / 2, w / 2, y + D - .16, y + D, .02, H, 'ivoire', b=0)
        for sg in (-1, 1):
            q = sg * (w / 2 - .08); bloc(q - .07, q + .07, y + .30, y + D - .12, .03, H - .01, 'creme', b=0); box((q, y - .34, H / 2 + .01), (.17, .17, H - .02), C['bs'], b=.02, detail=0); box((q + sg * .09, y + .30 + (D - .46) / 2, 1.65), (.05, min(.95, D - .8), .80), t1, b=.02); box((q + sg * .12, y + .30 + (D - .46) / 2, 1.65), (.03, min(.75, D - 1.0), .60), 'vitre2', b=0)
        box((0, y + D - .19, 1.85), (w - .45, .05, 1.45), t1, b=0); FACADES.etageres(-w / 2 + .28, w / 2 - .28, y + D - .22, 1.25, 2 if n < 3 else 3, prod)
    zt = H + .18
    with part('Toiture'):
        bloc(-w / 2 - .18, w / 2 + .18, y - .48, y + D + .10, H, zt, 'ivoire', b=.03)
        if nom in ('boulangerie', 'cafe'):      # toit bas à deux pans, le produit sur le faîte
            hp = (.55, .60, .66, .72, .62 if nom == 'cafe' else .78)[n - 1]; toit_deux(-w / 2 - .05, w / 2 + .05, y - .30, y + D + .0, zt, hp, 'orange' if nom == 'boulangerie' else 'bois', 'ivoire', pas=.8)
        elif nom == 'poissonnerie':      # trois vagues parallèles
            hp = .20
            for j in range(3):
                yy = y - .18 + (D - .05) * (j + .5) / 3 * .96; m = max(4, round(w / .8)); L_ = [(-w / 2 + w * i / (m * 4), yy, zt + .16 + .11 * math.sin(i * math.pi / 2)) for i in range(m * 4 + 1)]; tube(L_, .24, ('cobalt', 'turquoise', 'onde1')[j], 7)
        else:
            hp = .0; bordure = [(-w / 2 - .10, y - .40), (w / 2 + .10, y - .40), (w / 2 + .10, y + D + .02), (-w / 2 - .10, y + D + .02)]
            m = max(5, round((w + .2) / .5))
            for i in range(m): box((-w / 2 - .10 + (w + .2) * (i + .5) / m, y - .40, zt + .15), ((w + .2) / m - .02, .12, .30), (t1, t2)[i % 2] if nom == 'cremerie' else RAYON[i % 8], b=.02, detail=0)
            for sg in (-1, 1): bloc(sg * (w / 2 + .10) - .05, sg * (w / 2 + .10) + .05, y - .33, y + D + .02, zt, zt + .28, t1, b=0)
    with part('Bandeau rayé'):
        m = max(5, round((w + .3) / .42)); m += 1 - m % 2; q = (w + .3) / m
        for i in range(m): box((-w / 2 - .15 + q * (i + .5), y - .53, H + .05), (q - .004, .09, .24), t1 if i % 2 == 0 else t2, b=.015, detail=0)
    zs = zt + .05 + hp; titre = s.i['titre'].upper()[:20]; e = (.84 if nom in ('poissonnerie', 'cafe') else .70, .88, .92, .96, 1.0)[n - 1]; ecart = min(w / 2 - .45, 1.75 * e + .30)
    wf = min(w * .92, max(2.2, .20 * len(titre) + .7)); enseigne(titre, wf, (.44, .46, .50, .54, .58)[n - 1], C['nuit'], lum=n > 3, at=(0, y - (.62 if hp < .3 else .98), zt + (.34 if hp < .3 else .30)))
    zp = zs + (.10 if nom not in ('boulangerie', 'cafe') else .14 if nom == 'cafe' and n == 5 else .34); marge = haut - zp
    ce = min(e * 1.62, marge / 1.46)      # croissant : posé sur ses deux pointes
    with part('Socle du produit'):
        if hp > .5: z0 = zs - .20; box((0, ym, (z0 + zp + .04) / 2), (2.0 * ce if nom == 'boulangerie' else 1.15 * e, .33, zp + .04 - z0), C['bs'], b=.02)      # selle posée sur le faîte
        else: cyl((0, ym, zt + (.10 if hp else -.02)), .55 * e, zp - zt + (-.06 if hp else .06), C['bs'], 14)
    with part('Produit géant'):
        if nom == 'boulangerie': croissant(0, ym, zp, ce)
        elif nom == 'cremerie': fromage(0, ym, zp, min((1.14, 1.12, 1.05, 1.05, 1.08)[n - 1] * (1 if n == 1 else e), marge / 1.3))
        elif nom == 'poissonnerie':      # la queue s'arrête avant le panier de droite, la tête avant celui de gauche
            fe = min(e * 1.10, (marge - .2) / 1.7); dx = 0; libre = (ecart if n < 5 else w / 2 - .60) - .47
            if n == 2: fe = min(fe, .92); dx = min(0, libre - 1.62 * fe)
            elif n > 2: fe = min(fe, 2 * libre / 2.95); dx = -.145 * fe
            glaciere(dx, ym, zp - .12, 2.5 * min(e, fe), 1.0 * e); poisson(dx, ym, zp + .12, fe, 'orange', 'citron')
        elif nom == 'cafe': tasse(0, ym, zp, min((.84, .86, .90, .95, 1.25)[n - 1] * 1.05, marge / 1.9))
        else: ours(0, ym, zp, min((.58, 1.0, 1.02, 1.05, 1.10)[n - 1] * 1.35, marge / 1.70), 'ocre')
    if n >= 2:
        with part('Produits d’appoint'):
            for i, sg in enumerate((1, -1)[:1 if n == 2 else 2]):
                x = sg * (ecart if n < 5 else w / 2 - .60); q = (.78, .82, .88, .94)[n - 2]; zb = zt + (.02 if hp < .3 else hp * .30)
                if nom == 'boulangerie': cyl((x, ym, zb), .34 * q, hp, C['bs'], 10); panier_a_pain(x, ym, zb + hp * .9, min(q, (haut - zb - hp) / 1.6))
                elif nom == 'cremerie': bouteille('nuage', .40 * q, min(2.1 * q, haut - zb), at=(x, ym, zb)) if sg > 0 else [meule(('or_', 'orange')[j], .56 * q, .74 * q, at=(x, ym, zb + .66 * q * j)) for j in range(2)]
                elif nom == 'poissonnerie': cyl((x, ym, zb), .40 * q, .60 * q, 'panneau2', 12, .50 * q); [poisson(x + .05 * j, ym + .16 * j, zb + (.42 + .1 * j) * q, .40 * q, ('orange', 'corail')[j], 'jaune') for j in range(2)]
                elif nom == 'cafe': cyl((x, ym, zb), .32 * q, hp, C['bs'], 10); sac_cafe(x, ym, zb + hp * .9, min(q, (haut - zb - hp) / 1.2), ('panneau', 'ocre3')[i])
                else: (cube_jouet(x, ym, zb, .78 * q, 'rouge', 'jaune', 14), cube_jouet(x + .04, ym, zb + .78 * q, .62 * q, 'cobalt', 'ivoire', -18), cube_jouet(x - .02, ym, zb + 1.40 * q, .48 * q, 'vert', 'jaune', 8)) if sg > 0 else (fusee(x, ym, zb, min(1.1 * q, (haut - zb) / 1.9)) if n > 3 else toupie(x, ym, zb, 1.05 * q))
    if n == 5:      # le dernier niveau gagne un volume haut derrière la façade
        xb = -w / 2 + .55
        if nom == 'boulangerie':
            with part('Cheminée du four'): box((w / 2 - .42, y + D - .42, (zt + haut - .35) / 2), (.62, .62, haut - .35 - zt), 'terre2', b=.03); box((w / 2 - .42, y + D - .42, haut - .28), (.80, .80, .16), 'ivoire', b=.02); [boule((w / 2 - .42 + .12 * i, y + D - .42, haut - .15 + .02 * i), .16, 'nuage', 7, 4) for i in (-1, 1)]
        elif nom == 'cafe':
            with part('Torréfacteur'): [(cyl((sg * (w / 2 - .42), y + D - .5, zt), .50, 1.75, 'argent', 14), cyl((sg * (w / 2 - .42), y + D - .5, zt + .55), .48, .34, 'framboise', 14), cyl((sg * (w / 2 - .42), y + D - .5, zt + 1.75), .56, .34, 'framboise', 14, .14), tube([(sg * (w / 2 - .42), y + D - .5, zt + 1.95), (sg * (w / 2 - .42), y + D - .5, zt + 2.24)], .10, 'anthracite', 8)) for sg in (-1, 1)]
        else:
            m = dict(cremerie='nuage', poissonnerie='corail2', jouets='vert')[nom]
            with part('Mâts'): [fanion(sg * (w / 2 + .02), y + D - .05, zt + .25, t1) or tube([(sg * (w / 2 + .02), y + D - .05, zt), (sg * (w / 2 + .02), y + D - .05, zt + .3)], .05, m, 6) for sg in (-1, 1)]
    if n >= 3: FACADES.lanternes([(sg * (w / 2 - .08), y - .44, 1.9) for sg in (-1, 1)])
    if n >= 2: [bac_fleuri(sg * (w / 2 - .12), y - 1.62 if k > 3 else y - 1.35, n + i) for i, sg in enumerate((-1, 1)[:1 if n == 2 else 2]) if abs(sg * (w / 2 - .12)) - max(X) > .85]


def bac_fleuri(x, y, graine=0, l=.80):
    """petit bac en caisse de marché, posé au sol"""
    with part('Bac fleuri'):
        bloc(x - l / 2, x + l / 2, y - .20, y + .20, 0, .40, 'panneau2', b=.02); bloc(x - l / 2 + .05, x + l / 2 - .05, y - .15, y + .15, .36, .43, 'terre2', b=0)
        for i in range(4): u = x - l / 2 + l * (i + .5) / 4; boule((u, y, .50), .14, ('feuille', 'feuille2')[i % 2], 7, 4); boule((u + .03, y - .07, .64), .085, ('corail', 'citron', 'rose', 'ivoire')[(i + graine) % 4], 6, 4)


# ---------------------------------------------------------------- toilettes aux rouleaux géants
def porte_ouverte(x, y, l, h, m, libre):
    """battant poussé vers l'intérieur : une cabine libre se lit comme une cabine, pas comme un trou"""
    a = math.acos(max(.15, min(.79, libre / l)))      # assez ouverte pour laisser passer une personne
    u, v = math.cos(a), math.sin(a); q = .025
    P = [(x + q * v, y - q * u), (x + l * u + q * v, y + l * v - q * u), (x + l * u - q * v, y + l * v + q * u), (x - q * v, y + q * u)]
    prisme(P, .20, .20 + h, m, m, b=0); boule((x + (l - .08) * u + .05 * v, y + (l - .08) * v - .05 * u, .20 + h * .5), .045, 'or_', 6, 4)


@gabarit('cabas-sanitaires')
def sanitaires(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; e = min(1.30, 7.3 / k); w = k * e + .14; h = 2.26 + .06 * n; y0, y1 = -.10, 1.95
    bloc(-w / 2 - .18, w / 2 + .18, F + .35, y1 - .12, -.04, .008, C['pave'], b=0)
    for sg in (-1, 1) if w / 2 + 1.6 < l / 2 else (): jardin(*sorted((sg * (w / 2 + .95), sg * (l / 2 - .12))), -1.2, p / 2 - .12, 'bain')
    jardin(-w / 2, w / 2, y1 + .34, p / 2 - .12, 'bain')
    with part('Pavillon'):
        bloc(-w / 2, w / 2, y1 - .10, y1 + .10, 0, h, 'ivoire', b=0)
        for j in range(k + 1): x = -w / 2 + .07 + e * j; bloc(x - .06, x + .06, y0 + .07, y1 - .10, 0, h, 'creme', b=0); box((x, y0, h / 2), (.14, .14, h), 'turquoise', b=.01, detail=0)
        for j in range(k):
            x = -w / 2 + .07 + e * (j + .5); bloc(x - e / 2 + .07, x + e / 2 - .07, y0 - .06, y1 - .12, .0, .022, ('menthe', 'rose')[j % 2], b=0); box((x, 1.50, .24), (min(.56, e - .3), .56, .42), 'nuage', b=.06); box((x, 1.72, .66), (min(.60, e - .28), .20, .50), 'nuage', b=.04); box((x, y1 - .12, 1.55), (e - .30, .05, .55), ('turquoise', 'menthe')[j % 2], b=0)
            store_cabine((x, y0, h - .28), e - .20, ('turquoise', 'corail')[j % 2]); porte_ouverte(x - e / 2 + .09, y0 + .10, min(.46, e * .46), h - .62, ('turquoise', 'corail')[j % 2], e / 2 - .37); place((x, .45, 0), [(x, -1.35, 0)], [(x, -1.30, 0)], cap=180, mode='cabine')
        box((0, y0 - .02, h - .14), (w + .04, .18, .26), 'turquoise', b=.02)
    with part('Toiture'): bloc(-w / 2 - .16, w / 2 + .16, y0 - .20, y1 + .22, h, h + .14, 'ivoire', b=.03); bloc(-w / 2 - .04, w / 2 + .04, y0 - .08, y1 + .10, h + .14, h + .20, 'menthe', b=0); q = max(5, round(w / .5)); q += 1 - q % 2; [box((-w / 2 - .10 + (w + .20) * (i + .5) / q, y0 - .14, h + .25), ((w + .20) / q - .01, .12, .30), ('turquoise', 'ivoire')[i % 2], b=.02, detail=0) for i in range(q)]; [box((sg * (w / 2 + .10), (y0 + y1) / 2 + .04, h + .22), (.10, y1 - y0 + .26, .24), 'turquoise', b=.02) for sg in (-1, 1)]
    r = (.64, .58, .54, .58, .47)[n - 1]; z = h + .18
    with part('Rouleaux géants'):
        def rouleau(x, y, zc, q, m='turquoise'):
            tube([(x - .48 * q / .5, y, zc), (x + .48 * q / .5, y, zc)], q, 'nuage', 16, False)
            for sg in (-1, 1): tube([(x + sg * .48 * q / .5, y, zc), (x + sg * (.48 * q / .5 + .02), y, zc)], q * .36, 'panneau', 12, False)
            for u in (-.18, .18): tube([(x + u * q / .5, y, zc), (x + (u + .05) * q / .5, y, zc)], q * 1.012, m, 16, False)
        N = (1, 2, 2, 3, 6)[n - 1]; dx = 2.12 * r
        X = [(i - (N - 1) / 2) * dx for i in range(N)]
        for i, x in enumerate(X): rouleau(x, .75, z + r, r, ('turquoise', 'corail')[i % 2])
        if n == 3: rouleau(0, .75, z + r * 2.45, r * .80, 'jaune')
        if n == 5: [rouleau(x, .75, z + r * 2.60, r * .90, 'jaune') for x in (-1.5 * dx, -.5 * dx, .5 * dx, 1.5 * dx)]
    enseigne('TOILETTES' if n > 1 else 'WC', min(w * .80, 2.6) if n > 1 else 1.3, .50, 'nuit', lum=n > 3, at=(0, y0 - .26, h + .30))
    for i, sg in enumerate((-1, 1)):
        x = sg * (w / 2 + .52)
        if abs(x) < l / 2 - .40: bac_fleuri(x, -.80, n + i, .62)
    if n >= 3 and w / 2 + .9 < l / 2: [lampadaire(at=(sg * (l / 2 - .3), F + .6, 0)) for sg in (-1, 1)]


# ---------------------------------------------------------------- démonstration du chef
def toque(x, y, z, e=1.):
    cyl((x, y, z), .78 * e, .95 * e, 'ivoire', 18); cyl((x, y, z + .08 * e), .81 * e, .22 * e, 'corail2', 18)
    for i in range(7): a = TAU * i / 7; boule((x + .62 * e * math.cos(a), y + .62 * e * math.sin(a), z + 1.25 * e), .52 * e, ('nuage', 'ivoire')[i % 2], 10, 6)
    boule((x, y, z + 1.55 * e), .68 * e, 'nuage', 11, 7)


def moulin(x, y, h, m='bois', r=.46):
    loft([(0, r, r, 0), (h * .10, r, r, 0), (h * .22, r * .66, r * .66, 0), (h * .45, r * .86, r * .86, 0), (h * .62, r * .60, r * .60, 0), (h * .70, r * .88, r * .88, 0), (h * .80, r * .92, r * .92, 0), (h * .88, r * .50, r * .50, 0)], m, 14, at=(x, y, 0)); cyl((x, y, h * .66), r * .94, h * .04, 'argent', 14); boule((x, y, h * .93), r * .42, 'argent', 10, 6)


@gabarit('cabas-chef')
def chef(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; w = (6.0, 8.0, 10.0, 12.0, 13.3)[n - 1]; D = (2.3, 2.8, 3.2, 3.5, 3.8)[n - 1]; H = (2.9, 3.5, 4.2, 4.8, 5.3)[n - 1]; yb = p / 2 - .15; ys = yb - D
    R_ = (1, 1, 2, 2, 2)[n - 1]; par = (6, 8, 6, 8, 8)[n - 1]; y0 = ys - 1.75; bas = y0 - (R_ - 1) * 1.72 - .95; demi = .95 + (par / 2 - 1) * 1.0 + .75
    FACADES.parvis(-demi, demi, max(F + .35, bas - .55), ys - .02, .05, seed=n); bas - .6 - F > 1.0 and FACADES.parvis(-l / 4 - .9, l / 4 + .9, F + .35, bas - .6, .04, seed=n + 7)
    for i in range(k):
        g, c = divmod(i, par); y = y0 - g * 1.72; x = (1 if c % 2 else -1) * (.95 + c // 2 * 1.0); al = y + .66
        place((x, y, .06), [(0, bas, 0), (0, al, 0), (x, al, 0), (x, y, .06)], [(x, al, 0), (0, al, 0), (0, bas, 0)], pose='assis', cap=0, mode='siege')
    for g in range(R_):
        ici = min(par, k - g * par); y = y0 - g * 1.72
        for sg in (-1, 1):
            X = [.95 + c // 2 * 1.0 for c in range(ici) if (c % 2 == 1) == (sg > 0)]
            if not X: continue
            a, b = sorted((sg * (X[0] - .32), sg * (X[-1] + .32)))
            with part('Assise'): box(((a + b) / 2, y, .44), (b - a, .38, .10), C['bo'], b=.02); [box((x, y, .20), (.12, .30, .40), C['bs'], b=0) for x in (a + .2, b - .2)]; box(((a + b) / 2, y - .22, .74), (b - a, .07, .30), (C['a'], C['b'], C['c'])[g % 3], b=.02); [box((x, y - .21, .55), (.08, .05, .30), C['bs'], b=0) for x in (a + .2, b - .2)]
    with part('Scène'):
        bloc(-w / 2, w / 2, ys + .02, yb, 0, .50, fonce(C['bs']), b=0); m = round(w / .5)
        for i in range(m): box((-w / 2 + w * (i + .5) / m, ys, .27), (w / m - .03, .06, .40), C['b'] if i % 2 else 'creme', b=.01, detail=0)
        bloc(-w / 2 - .05, w / 2 + .05, ys - .08, yb, .50, .62, C['bo'], b=.02)
        # mur de cuisine : carreaux, étagère à bocaux, casseroles pendues
        bloc(-w / 2 + .05, w / 2 - .05, yb - .18, yb, .62, H, 'ivoire', b=0); nx, nz = round(w / .8), max(2, int((H - 1.0) / .7))
        for i in range(nx):
            for j in range(nz):
                if (i + j) % 2: box((-w / 2 + .1 + (w - .2) * (i + .5) / nx, yb - .19, .85 + .7 * (j + .5)), ((w - .2) / nx - .04, .04, .64), 'menthe', b=0, detail=0)
        bloc(-w / 2 + .5, w / 2 - .5, yb - .55, yb - .18, 1.95, 2.03, C['bo'], b=0)
        for i in range(round(w / .75) - 1): x = -w / 2 + .85 + .75 * i; cyl((x, yb - .36, 2.03), .15, .36 + .10 * (i % 3), RAYON[i % 8], 9); cyl((x, yb - .36, 2.39 + .10 * (i % 3)), .16, .07, 'ivoire', 9)
    with part('Plan de travail'):
        for sg in (-1, 1):
            x = sg * (w * .30); lw = w * .24; bloc(x - lw / 2, x + lw / 2, ys + D * .32, ys + D * .32 + .85, .62, 1.42, C['a'] if sg < 0 else C['b'], b=.02); bloc(x - lw / 2 - .06, x + lw / 2 + .06, ys + D * .32 - .06, ys + D * .32 + .91, 1.42, 1.52, 'ivoire', b=.02)
            for i in range(max(2, round(lw / .55))): boule((x - lw / 2 + .30 + .52 * i, ys + D * .32 + .40, 1.66), .17, FRUITS[(i + (sg > 0) * 3) % 6], 8, 5)
    e = (.95, 1.10, 1.30, 1.48, 1.65)[n - 1]; yp = ys + D * .40
    with part('Fourneau géant'):
        bloc(-.95 * e, .95 * e, yp - .60 * e, yp + .60 * e, .62, 1.34, 'nuit', b=.04); [boule((u * e, yp - .60 * e, 1.14), .09 * e, 'or_', 8, 5) for u in (-.6, -.2, .2, .6)]; box((0, yp - .60 * e, .88), (1.3 * e, .05, .28), 'chaud', b=.02)
        cyl((0, yp, 1.34), .74 * e, .24 * e, 'anthracite', 20, .92 * e); cyl((0, yp, 1.34 + .15 * e), .84 * e, .05 * e, 'sombre', 20); tube([(.85 * e, yp + .1, 1.34 + .17 * e), (1.95 * e, yp + .25, 1.34 + .48 * e)], .10 * e, 'bois', 8)
        boule((-.08 * e, yp - .04, 1.34 + .22 * e), .62 * e, 'nuage', 14, 5, (1, .86, .16)); boule((-.04 * e, yp - .06, 1.34 + .30 * e), .26 * e, 'jaune', 12, 6, (1, 1, .62))
    employe(-1.25 * e - .25, yp - .1, .62)
    if n > 2: employe(w * .30, ys + D * .32 + 1.25, .62)
    yr = ys + D * .58
    with part('Toiture'):
        for x in (-w / 2 + .12, w / 2 - .12): box((x, yr + .05, H / 2 + .31), (.20, .20, H - .62), C['bs'], b=.02, detail=0)
        box((0, yr, H - .05), (w, .18, .26), 'ivoire', b=.02)
        if n == 1: toile(-w / 2 - .15, w / 2 + .15, yr - .35, yb + .0, H + .10, H + .62, C['a'], pas=.6)
        else: FACADES.toit_long(-w / 2 - .05, w / 2 + .05, yr - .05, yb - .02, H + .05, .75)
    et = (.60, .80, 1.0, 1.18, 1.35)[n - 1]; zt = H + (.40 if n == 1 else .86); ym = min((yr + yb) / 2 + .10, p / 2 + .30 - 1.14 * et);      # la toque recule sur le faîte : l'enseigne reste lisible
    et = (.60, .80, 1.0, 1.18, 1.35)[n - 1]
    with part('Toque géante'): cyl((0, ym, zt - .22), .62 * et, .55, C['bs'], 14); toque(0, ym, zt + .30, et)
    enseigne('LA DÉMO DU CHEF', min(w * .66, 5.6), (.56, .62, .70, .78, .86)[n - 1], C['nuit'], lum=n > 2, at=(0, yr - .48, H + .20))
    if n >= 2:      # fourchette et cuillère géantes de chaque côté
        hh = (0, 3.9, 4.9, 5.9, 6.6)[n - 1]; x = w / 2 + .42
        with part('Fourchette géante'): tube([(-x, yb - .6, 0), (-x, yb - .6, hh * .66)], .13, 'argent', 8); bloc(-x - .40, -x + .40, yb - .70, yb - .50, hh * .64, hh * .72, 'argent', b=.03); [tube([(-x + u, yb - .6, hh * .70), (-x + u, yb - .6, hh)], .065, 'argent', 7) for u in (-.33, -.11, .11, .33)]
        with part('Cuillère géante'): tube([(x, yb - .6, 0), (x, yb - .6, hh * .72)], .13, 'argent', 8); boule((x, yb - .6, hh * .86), .50, 'argent', 12, 8, (.82, .30, hh * .15 / .5))
    if n >= 4:
        for sg, m in ((-1, 'bois'), (1, 'ivoire')):
            with part('Moulin géant'): moulin(sg * (w / 2 + .42), ys - .62, 3.5 if n == 4 else 4.4, m, .50 if n == 4 else .58)
    if n >= 3: guirlande((-demi + .2, bas - .2, 2.8), (demi - .2, bas - .2, 2.8), .45, 17, True); poteaux([(-demi + .2, bas - .2), (demi - .2, bas - .2)], 0, 2.9, C['bs'], .12)
    for i, sg in enumerate((-1, 1)): bac_fleuri(sg * (demi - .55), bas - .30 if n < 3 else bas + .10, n + i, .9)
    FACADES.ardoise(1.75, F + .75, .0, pied=True)
    w < 9 and verdure([(sg * (l / 2 - .7), yb - 1.0, 3) for sg in (-1, 1)], n)
    parcelle(max(demi, l / 4 + .9 if bas - .6 - F > 1.0 else 0, w / 2 + (.5 if n == 1 else 1.05)), p, ('aromates',), y1=yb - (2.2 if w < 9 else .2))


# ---------------------------------------------------------------- coin pause sous les tranches d'agrumes
def agrume(x, y, h, r, m='orange'):
    """parasol en tranche d'agrume, penché vers la caméra"""
    cyl((x, y, 0), .24, .10, 'beton2', 12); tube([(x, y, .05), (x, y, h)], .05, 'ivoire', 7)
    d = V((0, -.36, .93)).normalized(); u = V((1, 0, 0)); v = d.cross(u).normalized(); c = V((x, y, h)); tube([c, c + d * .13], r, m, 20, False); tube([c + d * .13, c + d * .145], r * .90, 'ivoire', 20, False)
    for i in range(8):
        a0, a1 = TAU * (i + .09) / 8, TAU * (i + .91) / 8; P = [c + d * .16 + (u * math.cos((a0 + a1) / 2) + v * math.sin((a0 + a1) / 2)) * r * .10] + [c + d * .16 + (u * math.cos(a) + v * math.sin(a)) * r * .82 for a in (a0, (a0 * 2 + a1) / 3, (a0 + a1 * 2) / 3, a1)]; emit(P, [(0, 1, 2, 3, 4)], clair(m), sens=tuple(d), detail=0)


@gabarit('cabas-pause')
def pause(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; R_ = (1, 2, 2, 3, 3)[n - 1]; y0 = p / 2 - 1.75; pas = 1.90; bas = y0 - (R_ - 1) * pas - 1.05; cx = 1.95
    FACADES.parvis(-3.95, 3.95, max(F + .35, bas - .4), p / 2 - .12, .05, seed=n); bas - .45 - F > .9 and FACADES.parvis(-1.25, 1.25, F + .35, bas - .12, .038, seed=n + 4)
    for i in range(k):
        b_ = i % (2 * R_); c = i // (2 * R_); g = b_ // 2; y = y0 - g * pas; x = (-1, 1)[b_ % 2] * (cx + (-.46, .46)[c]); al = y - .68      # un banc chacun avant de partager
        place((x, y, .06), [(0, bas, 0), (0, al, 0), (x, al, 0), (x, y, .06)], [(x, al, 0), (0, al, 0), (0, bas, 0)], pose='assis', cap=180, mode='repos')
    for g in range(R_):
        y = y0 - g * pas
        for j, sg in enumerate((-1, 1)):
            with part('Assise'):      # banc monté sur deux cageots
                box((sg * cx, y, .44), (2.0, .46, .10), C['bo'], b=.02); [box((sg * cx + u, y, .22), (.46, .40, .36), 'panneau2', b=.02) for u in (-.68, .68)]; box((sg * cx, y + .26, .78), (2.0, .07, .32), (C['a'], C['b'], C['c'])[(g + j) % 3], b=.02); [box((sg * cx + u, y + .25, .58), (.09, .05, .36), C['bs'], b=0) for u in (-.7, .7)]
            if True:
                with part('Parasol agrume'): agrume(sg * (3.45, 3.45, 3.66, 3.66, 3.80)[n - 1] + .22 * (sg > 0), y - .20, 2.25 + .08 * n, (.94, .94, 1.16, 1.16, 1.30)[n - 1] - .14 * (sg > 0), ('orange', 'citron', 'vert', 'framboise')[(g * 2 + j) % 4])
    yb = p / 2 - .30
    FACADES.comptoir(-.70, .70, yb - 1.02, .05, 1, ('citron', 'orange', 'menthe'), ecran=False, m='jaune')
    with part('Bar à limonade'):      # comptoir, carafes, tranches d'agrumes et grande enseigne : on voit où l'on commande
        bloc(-.92, .92, yb - .05, yb + .05, .02, 2.18, 'turquoise', b=0); box((0, yb - .15, 1.30), (1.6, .22, .06), 'panneau', b=.01)
        for i in range(5): cyl((-.62 + .31 * i, yb - .15, 1.33), .10, .30, ('citron', 'orange', 'menthe', 'framboise', 'citron')[i], 10, .08); cyl((-.62 + .31 * i, yb - .15, 1.63), .09, .05, 'ivoire', 10)
        for sg, m in ((-1, 'citron'), (1, 'framboise')): cyl((sg * .47, yb - 1.12, 1.085), .17, .36, m, 12, .14); cyl((sg * .47, yb - 1.12, 1.44), .15, .03, 'ivoire', 12); tube([(sg * .47 + .03, yb - 1.12, 1.30), (sg * .47 + .10, yb - 1.16, 1.66)], .02, C['a'], 5)
        [box((sg * .80, yb - .06, 2.33), (.12, .10, .40), C['bs'], b=.01) for sg in (-1, 1)]
    marchepied(0, yb - .46, .05)
    enseigne('BAR À LIMONADE', 3.3, .66, C['nuit'], lum=n > 3, at=(0, yb - .18, 2.52))
    with part('Bouteille géante'):
        h = (.95, 1.0, 1.05, 1.12, 1.25)[n - 1]; box((0, yb, 2.84), (.62, .34, .10), C['bs'], b=.01); bouteille('citron', .19 + .01 * n, h - .16, at=(0, yb, 2.88))
    if n >= 3:
        [lampadaire(at=(sg * 2.95, bas - .75, 0)) for sg in (-1, 1)]
        with part('Haie de cageots'):      # fruits en vrac empilés le long des côtés
            for sg in (-1, 1):
                for i in range(4 * n): cageot(sg * 4.72 + (-.02, .015, -.005, .025)[(i + i // 4) % 4], p / 2 - .9 - .71 * (i // 4) + (.01, -.012, .004)[i % 3], .262 * (i % 4), 0, i // 4 + n + sg, .70, .66)
    if n >= 3:
        with part('Pergola'):
            for sg in (-1, 1): poteaux([(sg * 4.15, p / 2 - .35), (sg * 4.15, y0 + 1.12)], 0, 3.25, C['bs'], .14); poutre((sg * 4.15, p / 2 - .1, 3.3), (sg * 4.15, y0 + .70, 3.3), .16, .18, C['bs'], 0)
            for sg in (-1, 1): poteaux([(sg * 1.85, y0 + .90)], 0, 3.25, C['bs'], .12); poutre((sg * 1.85, p / 2 - .1, 3.3), (sg * 1.85, y0 + .70, 3.3), .10, .14, C['bs'], 0)      # deux tonnelles : l'allée et le bar restent à découvert
            [poutre((sg * 1.75, y0 + .78 + .28 * i, 3.46), (sg * 4.4, y0 + .78 + .28 * i, 3.46), .08, .14, C['bo'], 0) for i in range(4) for sg in (-1, 1)]
            r_ = random.Random(2); [boule(((1, -1)[i % 2] * r_.uniform(2.1, 4.2), y0 + .78 + .28 * r_.randint(0, 3), 3.62), r_.uniform(.24, .36), ('feuille', 'feuille2', 'feuille3')[i % 3], 7, 4) for i in range(26)]
    if n >= 4: guirlande((-3.6, p / 2 - .3, 2.9), (3.6, p / 2 - .3, 2.9), .35, 15, True); poteaux([(-3.6, p / 2 - .3), (3.6, p / 2 - .3)], 0, 3.0, C['bs'], .1)
    for i, sg in enumerate((-1, 1)): bac_fleuri(sg * 2.9, bas - .1, n + i, .7)
    verdure([(sg * (l / 2 - .65), p / 2 - .9 - .5 * (sg > 0), 3) for sg in ((-1,) if n < 2 else (-1, 1))] + [(sg * (l / 2 - .7), -.4, 1.3) for sg in (-1, 1)][:n - 1], n)
    if n == 5:      # l'entrée devient une arche au citron géant, avec deux tables hautes de plus
        with part('Arche au citron'):
            ya = bas - 1.15; poteaux([(-1.45, ya), (1.45, ya)], 0, 2.55, C['bs'], .16); poutre((-1.75, ya, 2.55), (1.75, ya, 2.55), .18, .20, C['bs'], 0)
            tube([(0, ya - .07, 3.42), (0, ya + .07, 3.42)], .92, 'citron', 22, False); tube([(0, ya - .085, 3.42), (0, ya - .07, 3.42)], .82, 'ivoire', 22, False)
            for i in range(8): a0, a1 = TAU * (i + .09) / 8, TAU * (i + .91) / 8; emit([(.07 * math.cos((a0 + a1) / 2), ya - .10, 3.42 + .08 * math.sin((a0 + a1) / 2))] + [(.73 * math.cos(a), ya - .10, 3.42 + .73 * math.sin(a)) for a in (a0, (a0 * 2 + a1) / 3, (a0 + a1 * 2) / 3, a1)], [(0, 1, 2, 3, 4)], 'citron', sens=(0, -1, 0), detail=0)
        with part('Tables hautes'):
            for sg, m in ((-1, 'vert'), (1, 'framboise')): agrume(sg * 3.88 + .18 * (sg > 0), bas - .95, 2.45, 1.26 - .12 * (sg > 0), m); cyl((sg * 3.88, bas - .95, .92), .46, .07, 'ivoire', 16)


# ---------------------------------------------------------------- la ronde des caddies
def couronne(x, y, r0, r1, z, m, m2, k=24):
    """anneau plat à secteurs alternés, avec sa tranche extérieure"""
    P = lambda q, i, h: (x + q * math.cos(TAU * i / k), y + q * math.sin(TAU * i / k), h)
    for i in range(k): emit([P(r0, i, z), P(r1, i, z), P(r1, i + 1, z), P(r0, i + 1, z)], [(0, 1, 2, 3)], m if i % 2 else m2, sens=(0, 0, 1), detail=0); emit([P(r1, i, 0), P(r1, i + 1, 0), P(r1, i + 1, z), P(r1, i, z)], [(0, 1, 2, 3)], m if i % 2 else m2, sens=(math.cos(TAU * (i + .5) / k), math.sin(TAU * (i + .5) / k), 0), detail=0)


@gabarit('cabas-ronde')
def ronde(n):
    """plateau au ras du sol ; chacun est assis dans son caddie, tourné dans le sens du tour"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; rho = max(k * 1.95 / TAU + .16, (2.05, 2.50, 2.95, 3.35, 3.75)[n - 1]); r = rho + .50; tours = 2; H = (2.5, 2.8, 3.1, 3.4, 3.7)[n - 1]; rc = max(.9, rho * (.62, .66, .72, .74, .76)[n - 1])
    with mobile('plateau', 'rotation', (0, 0, 0), tours):
        cyl((0, 0, 0), r, .008, 'panneau', 40); cyl((0, 0, .008), rho - .62, .05, C['b'], 32); cyl((0, 0, .058), .62, H - .05, 'ivoire', 16, .50)
        for j in range(3): cyl((0, 0, .5 + .7 * j), .68 - .03 * j, .22, C['a'], 16)
        N = 16; loft([(H, rc, rc, 0), (H + .18, rc + .02, rc + .02, 0), (H + .55 + .06 * n, rc * .55, rc * .55, 0), (H + .80 + .10 * n, .42, .42, 0)], [(C['a'], 'creme')[j % 2] for j in range(N)] * 3 + ['creme', C['b']], N, False); [boule((rc * math.cos(TAU * j / N), rc * math.sin(TAU * j / N), H + .02), .08, 'lueur', 7, 4) for j in range(N)]
        zt = H + .80 + .10 * n
        for i in range(k):
            a = -math.pi / 2 + TAU * i / k; x, y = rho * math.cos(a), rho * math.sin(a)
            b = a + math.pi / k; caddie(RAYON[(i * 3) % 8] if n > 2 else (C['a'], C['b'])[i % 2], True, 0, .56, at=(rho * math.cos(b), rho * math.sin(b), .01), yaw=math.degrees(b) + 180)      # petit caddie plein entre deux passagers : le manège n'est jamais nu
            if n > 1: tube([((rho - .62) * math.cos(a), (rho - .62) * math.sin(a), .05), (rc * .96 * math.cos(a), rc * .96 * math.sin(a), H)], .045, 'or_', 6)
            T = [(rho * math.cos(a + TAU * j / 40), rho * math.sin(a + TAU * j / 40), .01) for j in range(40 * tours + 1)]; acces, sortie = allees_manege(a, r + 1.12, r + .62); place(T, [*acces, T[0]], [*sortie], pose='pilote', mode='manege', prop='caddie')
        if n < 3: cyl((0, 0, zt - .05), .40, .25, C['bs'], 12); conserve('rouge', .42 + .08 * n, 1.0 + .15 * n, at=(0, 0, zt + .15))
        else: cyl((0, 0, zt - .05), .62, .30, C['bs'], 14); cabas(C['a'], (0, 0, 1.0, 1.2, 1.42)[n - 1], at=(0, 0, zt + .24))
        if n > 1: [conserve(RAYON[j], .22, .42, at=((rho - 1.0) * math.cos(TAU * (j + .5) / 6), (rho - 1.0) * math.sin(TAU * (j + .5) / 6), .058)) for j in range(6)] if rho > 2.2 else None
    with part('Anneau de pavés'): couronne(0, 0, r + .06, r + 1.45, .035, 'creme', 'ivoire', 30)
    with part('Jardin en couronne'):      # quatre croissants de fleurs autour du manège : la parcelle est tenue dès le premier niveau
        q0 = r + 1.75; q1 = min(q0 + 1.05, l / 2 - .30)
        for j, a0 in enumerate((.30, .30 + math.pi / 2 - .02, math.pi - .30 - .62)):
            A_ = [a0 + .62 * u / 6 for u in range(7)]; prisme([(q0 * math.cos(a), q0 * math.sin(a)) for a in A_] + [(q1 * math.cos(a), q1 * math.sin(a)) for a in A_[::-1]], .0, .16, C['a'] if j % 2 else C['b'], 'feuille2', b=0)
            for u in range(14): a = a0 + .62 * (u + .5) / 14; rr = q0 + (q1 - q0) * (.28 if u % 2 else .72); boule((rr * math.cos(a), rr * math.sin(a), .26), .17, ('citron', 'rouge', 'ivoire')[(u // 2 + j) % 3], 7, 4)
    yp = F + .32; X = (1.9, 2.1, 2.3, 2.5, 2.7)[n - 1] + 1.9; z = 2.30 + .05 * n      # bas : il ne passe pas devant les passagers
    with part('Portique'):
        poteaux([(-X - .04, yp), (X + .04, yp)], 0, z, C['bs'], .20); tube([(-X + 2 * X * q / 12, yp, z - .10 + .55 * math.sin(math.pi * q / 12)) for q in range(13)], .11, C['a'], 8)
        for x in (-X, X): conserve(('rouge', 'jaune')[x > 0], .34, .62, at=(x, yp, z))
    enseigne('LA RONDE DES CADDIES', 4.2, .56, C['nuit'], lum=n > 3, at=(0, yp - .12, z + .12))
    employe(-min(l / 2 - .7, r + 1.0) * .78, -min(l / 2 - .7, r + 1.0) * .78, 0)
    q = l / 2 - .85
    for i, (sx, sy) in enumerate(((-1, 1), (1, 1))[:2]):
        if n < 4: verdure([(sx * q, sy * (p / 2 - .9), 3)], i + n)
        else:
            with part('Pile géante'): [conserve(RAYON[(j + i * 3) % 8], .52 - .07 * j, .85, at=(sx * (l / 2 - .68), sy * (p / 2 - .68), .85 * j)) for j in range(n - 1)]
    if n == 5: [guirlande((sg * (l / 2 - .68), p / 2 - .68, 3.3), (sg * X, yp, z), .5, 15, True) for sg in (-1, 1)]


# ---------------------------------------------------------------- événement, décor et lointain
def camion_primeurs():
    communs._plateau('teal')
    for y in (-1.35, -.28):
        for q in (-1, 1):
            box((q * .38, y, .96), (.70, .98, .30), 'panneau2', b=.02)
            m = {(-1, -1): 'orange', (-1, 1): 'rouge', (0, -1): 'feuille', (0, 1): 'citron'}[(-1 if y < -1 else 0, q)]
            for u in (-.18, .18):
                for v in (-.28, .02, .30): boule((q * .38 + u, y + v, 1.20), .19, m, 7, 4)
    for q in (-1, 1):
        for y in (-1.82, .50): cyl((q * .72, y, .80), .045, 1.42, 'bois', 6)
    for j in range(7): box(((j - 3) * .258, -.66, 2.28 - abs(j - 3) * .05), (.262, 2.72, .12), 'creme' if j % 2 else 'corail2', b=.02, detail=0)
    loft([(0, .04, .04, 0), (.25, .15, .15, 0), (.85, .26, .26, 0), (1.02, .16, .16, 0)], 'orange', 10, at=(0, -1.30, 2.60), rot=(-90, 0, 0)); [tube([(0, -.28, 2.60), (.18 * k, .10, 2.72 + .08 * abs(k))], [.07, .03], 'feuille2', 5) for k in (-1, 0, 1)]


def pommier():
    cyl((0, 0, 0), .20, 1.7, 'tronc', 8, .13)
    for i in range(5): a = TAU * i / 5; boule((.72 * math.cos(a), .72 * math.sin(a), 2.15 + .18 * (i % 2)), .80, ('feuille', 'feuille2', 'feuille3')[i % 3], 8, 5); boule((1.22 * math.cos(a + .3), 1.22 * math.sin(a + .3), 2.2 + .25 * (i % 3)), .15, 'rouge', 6, 4); boule((.95 * math.cos(a + .9), .95 * math.sin(a + .9), 2.82), .14, 'rouge', 6, 4)
    boule((0, 0, 2.95), .92, 'feuille3', 9, 5)


def cageots():
    for i, (x, y, z) in enumerate(((-.38, 0, 0), (.38, .05, 0), (0, .02, .25))): cageot(x, y, z, 0, (1, 3, 0)[i])


def village():
    """repère de l'horizon : château d'eau, grange et silos sur leur butte"""
    prisme([(6.4 * math.cos(TAU * i / 14), 5.0 * math.sin(TAU * i / 14)) for i in range(14)], -.3, .35, 'vert', s.C['herbe'], b=.25)
    for a in range(6): t = TAU * a / 6; poutre((-2.6 + 1.5 * math.cos(t), .6 + 1.5 * math.sin(t), .3), (-2.6 + 1.05 * math.cos(t), .6 + 1.05 * math.sin(t), 6.4), .22, .22, 'ivoire', 0)
    for z in (2.4, 4.4): tube([(-2.6 + (1.5 - z * .07) * math.cos(TAU * i / 12), .6 + (1.5 - z * .07) * math.sin(TAU * i / 12), z) for i in range(12)], .08, 'argent', 5, True, True)
    cyl((-2.6, .6, 6.2), 1.9, 2.1, 'corail2', 18); cyl((-2.6, .6, 6.95), 1.93, .65, 'creme', 18); cyl((-2.6, .6, 8.3), 2.1, 1.1, 'sapin', 18, .12); boule((-2.6, .6, 9.45), .16, 'or_', 7, 4); cyl((-2.6, .6, .3), .32, 6.0, 'argent', 10)
    bloc(.3, 4.7, -1.6, 1.6, .3, 2.5, 'rouge', b=.03); toit_deux(.3, 4.7, -1.6, 1.6, 2.5, 1.7, 'sapin', 'ivoire', pas=1.1); box((2.5, -1.64, 1.25), (1.5, .08, 1.8), 'ivoire', b=.02); box((2.5, -1.70, 1.25), (1.2, .06, 1.5), 'sombre', b=0)
    for x, h in ((5.1, 3.6), (4.6, 3.0)): cyl((x - .1, 2.3 if h > 3.2 else 2.9, .2), .75, h, 'argent', 14); boule((x - .1, 2.3 if h > 3.2 else 2.9, .2 + h), .75, 'calcaire3', 12, 6, (1, 1, .6))
    for x, y, t in ((-5.2, -1.2, 2.6), (-.6, 3.0, 3.0), (.1, -3.3, 1.8), (-4.4, 2.6, 2.4)): cyl((x, y, .2), .16, t * .5, 'tronc', 6); boule((x, y, .2 + t * .72), t * .36, 'feuille2', 8, 5); boule((x + .3, y - .2, t * .95), t * .24, 'feuille', 7, 4)


def _carre(m, bois='panneau2', q=.44):
    """planche de potager : cadre de bois et terre"""
    box((0, 0, .09), (2 * q + .10, 2 * q * .8 + .10, .18), bois, b=.02); box((0, 0, .185), (2 * q - .04, 2 * q * .8 - .04, .03), m, b=0)


def _parterre(plants):
    """massif rond à bordure de pierre, trois couronnes : il remplit une grande pelouse sans rien cacher derrière lui"""
    cyl((0, 0, -.02), 1.5, .16, 'calcaire2', 24); cyl((0, 0, .14), 1.38, .03, 'terre2', 24)
    for c, (ray, q) in enumerate(((1.16, 14), (.70, 9), (.16, 2))):
        for j in range(q): a = TAU * (j + .5 * (c % 2)) / q; plants(ray * math.cos(a), ray * math.sin(a), c, j)


def _fleuri(m, e=1.):
    def f(x, y, c, j):
        boule((x, y, .28 + .07 * c), .25, ('feuille', 'feuille2')[j % 2], 7, 4)
        for u, v in ((-.10, -.10), (.11, -.04), (.0, .10)): boule((x + u, y + v, .50 + .07 * c), .095 * e, m[c % len(m)], 6, 4)
    return f


def parterre_marche():
    def f(x, y, c, j):
        if c == 0: salade(x, y, .24, .24)
        elif c == 1: boule((x, y, .32), .24, 'orange', 8, 5, (1, 1, .8)); tube([(x, y, .48), (x, y, .60)], .03, 'bois', 4)
        else: boule((x, y, .46), .30, 'feuille2', 8, 5); [boule((x + .2 * math.cos(a), y + .2 * math.sin(a), .58), .08, 'rouge', 6, 4) for a in (-2.4, -1.5, -.6, 1.2)]
    _parterre(f)


def parterre_lavande():
    def f(x, y, c, j): boule((x, y, .24), .20, 'feuille3', 7, 4); [tube([(x + .07 * math.cos(a), y + .07 * math.sin(a), .26), (x + .15 * math.cos(a), y + .15 * math.sin(a), .66 + .08 * c)], [.055, .03], ('violet', 'rose', 'violet')[c], 5) for a in (.3, 1.9, 3.4, 5.0)]
    _parterre(f)


def parterre_jouets(): _parterre(_fleuri(('rouge', 'citron', 'cobalt'), 1.15))


def carre_salades():
    _carre('terre2')
    for i in range(3):
        for j in range(2): salade(-.28 + .28 * i, -.16 + .32 * j, .30, .15)


def carre_tomates():
    _carre('terre2')
    for i in range(3): x = -.28 + .28 * i; tube([(x, 0, .18), (x, 0, .95)], .022, 'bois', 5); boule((x, 0, .50), .16, 'feuille2', 7, 5, (1, 1, 1.5)); [boule((x + .12 * math.cos(a), .12 * math.sin(a) - .04, h), .06, 'rouge', 6, 4) for a, h in ((-2.2, .40), (-.9, .55), (-1.6, .70))]


def bac_lavande():
    """trois pots de lavande en file, devant le café et la poissonnerie"""
    for i in range(3):
        x = -.38 + .38 * i; cyl((x, 0, 0), .13, .26, 'terre', 10, .17); boule((x, 0, .34), .15, 'feuille3', 7, 4, (1, 1, .7)); [tube([(x + .08 * math.cos(a), .08 * math.sin(a), .34), (x + .15 * math.cos(a), .15 * math.sin(a), .66)], .035, 'violet', 5) for a in (.3, 1.5, 2.8, 4.0, 5.2)]


def bac_aromates():
    """demi-tonneau d'herbes aromatiques"""
    cyl((0, 0, 0), .36, .34, 'panneau2', 14, .42); [tube([(.40 * math.cos(TAU * j / 14), .40 * math.sin(TAU * j / 14), h) for j in range(14)], .022, 'acier', 4, False, True) for h in (.10, .26)]; cyl((0, 0, .33), .38, .03, 'terre2', 14)
    for i in range(6): a = TAU * i / 6; boule((.22 * math.cos(a), .22 * math.sin(a), .44), .16, ('feuille', 'vert', 'feuille3')[i % 3], 7, 4)
    boule((0, 0, .56), .18, 'feuille2', 7, 5)


def conserve_fleurie():
    """boîte de conserve géante devenue pot de fleurs"""
    cyl((0, 0, 0), .34, .07, 'argent', 14); cyl((0, 0, .07), .33, .40, 'rouge', 14); cyl((0, 0, .18), .34, .16, 'ivoire', 14); cyl((0, 0, .47), .34, .06, 'argent', 14); boule((0, 0, .56), .30, 'feuille2', 8, 5, (1, 1, .6))
    for i in range(7): a = TAU * i / 7; boule((.20 * math.cos(a), .20 * math.sin(a), .72), .085, ('citron', 'ivoire', 'rose')[i % 3], 6, 4)
    boule((0, 0, .78), .09, 'citron', 6, 4)


def caddie_fleuri():
    """caddie retiré du service, rempli de fleurs"""
    caddie(s.C['a'], False, 0, .62)
    for i in range(6): boule((-.12 + .24 * (i % 2), -.36 + .22 * (i // 2), .52), .15, ('feuille', 'feuille2')[i % 2], 7, 4); boule((-.12 + .24 * (i % 2), -.38 + .22 * (i // 2), .66), .085, ('citron', 'rose', 'ivoire')[i % 3], 6, 4)


def banc_cageots():
    for x in (-.62, .62): box((x, 0, .20), (.34, .40, .40), 'panneau2', b=.02); [box((x, -.205, h), (.34, .02, .08), 'clair', b=0, detail=0) for h in (.10, .24)]
    for y in (-.13, .05, .23): box((0, y - .05, .43), (1.7, .15, .06), s.C['bo'], b=0, detail=0)


def banc_raye():
    for q in (-1, 1): box((q * .62, 0, .21), (.09, .40, .42), 'ivoire', b=0)
    for i in range(6): box((-.675 + .27 * i, 0, .45), (.26, .42, .07), 'creme' if i % 2 else s.C['b'], b=.01, detail=0); box((-.675 + .27 * i, .22, .70), (.26, .06, .34), 'creme' if i % 2 else s.C['b'], rot=(-10, 0, 0), b=.01, detail=0)


def banc_tapis():
    """banc du grand rayon : un morceau de tapis roulant sur deux boîtes de conserve"""
    for i, x in enumerate((-.56, .56)): cyl((x, 0, 0), .20, .38, ('rouge', 'cobalt')[i], 12); cyl((x, 0, .12), .205, .14, 'ivoire', 12)
    box((0, 0, .42), (1.7, .46, .09), 'nuit', b=.02); [box((-.72 + .24 * i, 0, .47), (.03, .44, .02), 'ardoise', b=0, detail=0) for i in range(7)]; [box((0, q * .25, .42), (1.72, .05, .12), s.C['a'], b=.01) for q in (-1, 1)]


def citronnier():
    """agrume en grand pot, autour du bar à limonade et du café"""
    cyl((0, 0, 0), .46, .58, 'terre', 14, .58); cyl((0, 0, .52), .62, .10, 'terre', 14); cyl((0, 0, .5), .13, 1.3, 'tronc', 8, .09)
    for i in range(5): a = TAU * i / 5; boule((.55 * math.cos(a), .55 * math.sin(a), 2.15 + .14 * (i % 2)), .66, ('feuille', 'feuille3')[i % 2], 8, 5); boule((1.02 * math.cos(a + .3), 1.02 * math.sin(a + .3), 2.1 + .22 * (i % 3)), .15, 'citron' if i % 2 else 'orange', 6, 4); boule((.72 * math.cos(a + .9), .72 * math.sin(a + .9), 2.72), .14, 'citron', 6, 4)
    boule((0, 0, 2.78), .74, 'feuille', 9, 5)


def sucette():
    """arbre taillé en deux boules, rubans du rayon jouets"""
    cyl((0, 0, 0), .15, 1.3, 'tronc', 8, .11); boule((0, 0, 1.75), .88, 'feuille2', 10, 6); cyl((0, 0, 2.45), .09, .6, 'tronc', 6); boule((0, 0, 3.15), .58, 'feuille', 9, 6); tube([(.17 * math.cos(TAU * j / 10), .17 * math.sin(TAU * j / 10), 1.0) for j in range(10)], .07, s.C['a'], 5, False, True)


def repere_marche():
    """repère du premier quartier : le cabas géant et trois conserves sur leur socle rond, visibles du lancement au parc complet"""
    cyl((0, 0, 0), 1.72, .16, 'calcaire3', 24); cyl((0, 0, .16), 1.56, .05, 'feuille2', 24); [boule((1.38 * math.cos(TAU * i / 16), 1.38 * math.sin(TAU * i / 16), .28), .16, ('citron', 'rose', 'ivoire')[i % 3], 6, 4) for i in range(16)]
    cabas(s.C['a'], 2.15, at=(-.18, .30, .20)); conserve('rouge', .44, .92, at=(-.62, -.88, .2)); conserve('cobalt', .44, .92, at=(.30, -.96, .2)); conserve('jaune', .42, .86, at=(1.12, -.50, .2))


communs.ESCALES['camion-primeurs'] = camion_primeurs
communs.COMMUNS.update({'pommier': pommier, 'cabas-cageots': cageots, 'cabas-rang': lambda: rang_caddies(4, s.C['a']), 'cabas-chateau-eau': village, 'cabas-parterre-marche': parterre_marche, 'cabas-parterre-rose': lambda: _parterre(_fleuri(('ivoire', 'rose', 'citron'))), 'cabas-parterre-lavande': parterre_lavande, 'cabas-parterre-jouets': parterre_jouets, 'cabas-salades': carre_salades, 'cabas-tomates': carre_tomates, 'cabas-lavande': bac_lavande, 'cabas-aromates': bac_aromates, 'cabas-conserve-fleurie': conserve_fleurie, 'cabas-caddie-fleuri': caddie_fleuri,
                        'cabas-banc-cageots': banc_cageots, 'cabas-banc-raye': banc_raye, 'cabas-banc-tapis': banc_tapis, 'cabas-citronnier': citronnier, 'cabas-sucette': sucette, 'cabas-repere': repere_marche})
