"""Façades, toits et accessoires partagés par tous les bâtiments : chaque jeu garde un seul style d'architecture,
celui de son office. Un gabarit assemble ces pièces au lieu de poser un comptoir sous une toile."""
from kit import *
from gabarits import s, toile, fanion
import offices as O

STYLE_MUR = dict(mas='enduit', adobe='enduit', chalet='lames', grange='lames', paillote='nattes', pavillon='lisse', capsule='coque')


def style(): return O.style(s.C.get('ambiance_', {}))


def teintes():
    """mur, second ton, encadrement, volets : dérivés du style de l'office et des couleurs du thème"""
    C, st = s.C, style()
    return dict(mas=('panneau3', 'calcaire2', 'ivoire', C['b']), adobe=('ocre3', 'ocre2', 'bois', C['b']), chalet=(C['bo'], C['bm'], 'ivoire', C['a']), grange=(C['a'], C['a'], 'ivoire', 'ivoire'),
                paillote=('panneau', 'panneau2', 'clair', C['b']), pavillon=('creme', 'ivoire', 'ivoire', C['a']), capsule=('ivoire', 'argent', C['a'], C['b']))[st]


def mur(x0, x1, y0, y1, z0, z1):
    """volume bâti dans la matière du thème : enduit et chaînes de pierre, lames, nattes ou coque"""
    m, m2, cadre, _ = teintes(); g = STYLE_MUR[style()]
    if g == 'enduit':
        bloc(x0, x1, y0, y1, z0, z1, m, b=.03); pierre, chaine = ('calcaire2', 'calcaire') if m == 'panneau3' else ('ocre2', 'ocre')
        bloc(x0 - .05, x1 + .05, y0 - .05, y1 + .05, z0, z0 + .32, pierre, b=.02); bloc(x0 - .04, x1 + .04, y0 - .04, y1 + .04, z1 - .12, z1, chaine, b=.02); r = random.Random(int(x0 * 7 + 3)); q = max(2, round((z1 - z0 - .5) / .3))
        if x1 - x0 > .7:
            for x in (x0, x1):
                for i in range(q): box((x, y0, z0 + .46 + i * .3), ((.36, .26)[i % 2], (.26, .36)[i % 2], .23), chaine, b=.02)
        for i in range(int((x1 - x0) * 1.6)): box((r.uniform(x0 + .3, max(x0 + .31, x1 - .3)), y0 - .012, z0 + r.uniform(.5, max(.51, z1 - z0 - .25))), (r.uniform(.14, .28), .03, .10), chaine, b=0, detail=1)
    elif g == 'coque':
        bloc(x0, x1, y0, y1, z0, z1, m, b=.10); [bloc(x0 - .03, x1 + .03, y0 - .03, y1 + .03, z, z + .10, c, b=.02) for z, c in ((z0 + .05, m2), (z1 - .32, s.C['a']))]
    else:
        O.mur_lames(x0, x1, y0, y1, z0, z1, m, m2, fonce(m) if fonce(m) != m else 'ivoire' if g != 'nattes' else 'bois', .20 if g == 'nattes' else .27)


def rive(): return dict(mas='calcaire', adobe='ocre', paillote='clair').get(style(), 'ivoire' if style() in ('grange', 'pavillon', 'capsule') else s.C['bm'])


def toit_long(x0, x1, y0, y1, z, h, m=None, joint=None, deb=.32, ep=.15):
    """deux pans, faîtage parallèle à la façade : c'est la grande pente que le joueur voit. Pignons habillés, faîtière à crans, gouttière."""
    m, joint = m or s.C['toit'], joint or s.C['toitj']; ym = (y0 + y1) / 2; a = h / (ym - y0); zf = z - a * deb
    toit_pente(x0 - deb, x1 + deb, y0 - deb, ym + .02, zf + .07, z + h + .07, m, rive(), ep, .62, joint)
    toit_pente(x0 - deb, x1 + deb, ym - .02, y1 + min(deb, .2), z + h + .07, z - a * min(deb, .2) + .07, m, rive(), ep, 1.2, joint)
    w, _, _, _ = teintes()
    for x, sg in ((x0, -1), (x1, 1)): emit([(x, y0, z - .02), (x, y1, z - .02), (x, ym, z + h)], [(0, 1, 2)], w, sens=(sg, 0, 0), detail=0); box((x + sg * .03, ym, z + h * .42), (.07, .34, .34), 'lueur', b=.02); box((x + sg * .02, ym, z + h * .42), (.07, .46, .46), rive(), b=.02)
    g = max(4, round((x1 - x0 + 2 * deb) / .5)); W = x1 - x0 + 2 * deb
    for i in range(g): box((x0 - deb + W * (i + .5) / g, ym, z + h + .19), (W / g * .92, .30, .12 if i % 2 else .15), joint if i % 2 else clair(joint), b=.03, detail=0)
    for x in (x0 - deb + .03, x1 + deb - .03): boule((x, ym, z + h + .24), .12, rive(), 8, 5)


def fronton(x, y, z, w, h, prof=.9, m=None, titre=None, oeil=True, lum=False):
    """avant-corps à pignon : marque l'entrée, porte l'enseigne, casse la longue rive. y = nu de la façade du pignon"""
    m = m or s.C['toit']; mu, m2, cadre, vol = teintes(); x0, x1 = x - w / 2, x + w / 2
    emit([(x0, y, z), (x1, y, z), (x, y, z + h), (x0, y + prof, z), (x1, y + prof, z), (x, y + prof, z + h)], [(0, 1, 2)], clair(mu) if clair(mu) != mu else mu, sens=(0, -1, 0), detail=0)
    k = max(3, round(w / .30)); H = lambda u: h * (1 - abs(u - x) / (w / 2))
    for i in range(k):
        a, b = x0 + w * i / k + .015, x0 + w * (i + 1) / k - .015; c = (a + b) / 2
        if min(H(a), H(b)) > .05 or a < x < b: extr([(a, z), (b, z), (b, z + max(.02, H(b))), *([(x, z + h)] if a < x < b else []), (a, z + max(.02, H(a)))], .05, mu if i % 2 else m2, at=(0, y - .005, 0))
    toit_deux(x0, x1, y + .12, y + prof, z, h, m, rive(), .20, .13, .5, s.C['toitj'])
    if oeil and h > .62:
        r = min(.24, h * .22); c = (x, y - .06, z + h * .46); cyl_y(c, r * 1.35, .08, cadre, 16); cyl_y((c[0], c[1] - .05, c[2]), r, .05, 'lueur', 16); box((c[0], c[1] - .09, c[2]), (.045, .03, r * 1.9), cadre, b=0); box((c[0], c[1] - .09, c[2]), (r * 1.9, .03, .045), cadre, b=0)
    box((x, y - .05, z - .02), (w + .22, .14, .16), rive(), b=.02)
    if titre: enseigne(titre, min(w - .1, max(1.7, .19 * len(titre) + .5)), .44, s.C['nuit'], lum=lum, at=(x, y - .20, z - .30))


def cyl_y(c, r, e, m, n=14):
    """disque face à la caméra"""
    extr([(r * math.cos(TAU * i / n), r * math.sin(TAU * i / n)) for i in range(n)], e, m, at=(c[0], c[1], c[2]))


def clocheton(x, y, z, t=.8, m=None, epi=True):
    """lanternon posé sur le faîtage : base, claires-voies, toit en pavillon, girouette"""
    C = s.C; m = m or C['toit']; w = t * .5; mu, m2, cadre, vol = teintes()
    box((x, y, z + t * .10), (t * 1.12, t * 1.12, t * .26), rive(), b=.03); box((x, y, z + t * .50), (t * .9, t * .9, t * .62), cadre, b=.03)
    for dx, dy in ((0, -1), (1, 0), (-1, 0)):
        box((x + dx * t * .45, y + dy * t * .45, z + t * .50), (t * .5 if dy else .05, .05 if dy else t * .5, t * .42), 'lueur', b=0)
        for j in (-1, 0, 1): box((x + dx * t * .48, y + dy * t * .48, z + t * (.50 + .13 * j)), (t * .52 if dy else .05, .05 if dy else t * .52, t * .045), vol, b=0, detail=1)
    P = [(-.68, -.68), (.68, -.68), (.68, .68), (-.68, .68)]; vs = [(x + a * t, y + b * t, z + t * .82) for a, b in P] + [(x + a * t * .30, y + b * t * .30, z + t * 1.16) for a, b in P] + [(x, y, z + t * 1.62)]
    emit(vs, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 8), (5, 6, 8), (6, 7, 8), (7, 4, 8), (3, 2, 1, 0)], [m, clair(m), m, fonce(m), clair(m), m, fonce(m), m, rive()], sens=None, detail=0)
    if epi: tube([(x, y, z + t * 1.56), (x, y, z + t * 2.05)], [.035, .02], 'or_', 6); boule((x, y, z + t * 1.72), .075, 'or_', 8, 5); [emit([(x, y + dy, z + t * 2.03), (x + .46, y + dy, z + t * 1.90), (x, y + dy, z + t * 1.76)], [(0, 1, 2)], C['b'], sens=(0, sg, 0), detail=0) for dy, sg in ((-.012, -1), (.012, 1))]


def tourelle(x, y, z0, z1, r=.75, m=None, h=1.5):
    """tour d'angle ronde : soubassement, fenêtres allumées, toit conique à rangs de tuiles"""
    C = s.C; m = m or C['a']; mu, m2, cadre, vol = teintes(); n = 14
    cyl((x, y, z0), r * 1.08, .34, 'calcaire2', n); cyl((x, y, z0 + .30), r, z1 - z0 - .3, mu if clair(mu) == mu else clair(mu), n); cyl((x, y, z1 - .16), r * 1.10, .18, rive(), n); cyl((x, y, z0 + (z1 - z0) * .52), r * 1.04, .10, rive(), n)
    for z in (z0 + (z1 - z0) * .30, z0 + (z1 - z0) * .76):
        for a in (-90, -25, -155):
            q = R(a); c = V((x + r * math.cos(q), y + r * math.sin(q), z)); box(c, (.42, .12, .62), cadre, rot=(0, 0, a + 90), b=.02); box(c + V((math.cos(q), math.sin(q), 0)) * .05, (.28, .06, .48), 'lueur', rot=(0, 0, a + 90), b=0); box(c + V((math.cos(q), math.sin(q), 0)) * .085, (.04, .03, .48), cadre, rot=(0, 0, a + 90), b=0, detail=1)
    k = 5
    for j in range(k):
        a, b = 1 - j / k, 1 - (j + 1) / k; f = r * 1.38; ra, rb = f * a ** .88 + .02, f * b ** .88 + .01
        cyl((x, y, z1 + h * j / k), ra, h / k + .012, (m, clair(m), m, fonce(m))[j % 4], 16, r2=max(.03, rb))
        if j: cyl((x, y, z1 + h * j / k - .02), ra + .035, .05, clair(m), 16)
    tube([(x, y, z1 + h - .05), (x, y, z1 + h + .75)], [.04, .02], 'or_', 6); boule((x, y, z1 + h + .12), .10, 'or_', 8, 6); [emit([(x, y + dy, z1 + h + .72), (x + .62, y + dy, z1 + h + .54), (x, y + dy, z1 + h + .36)], [(0, 1, 2)], C['c'], sens=(0, sg, 0), detail=0) for dy, sg in ((-.012, -1), (.012, 1))]


def comptoir(x0, x1, y, z, k=1, produits=('rose', 'citron', 'menthe', 'orange'), ecran=True, m=None):
    """comptoir habillé : plinthe, panneaux moulurés, tablette épaisse, caisse et bocaux entre les clients"""
    C = s.C; m = m or C['a']; w = x1 - x0; bloc(x0, x1, y - .22, y + .28, z, z + .92, fonce(C['bo']), b=.02); bloc(x0 - .03, x1 + .03, y - .27, y + .28, z, z + .12, C['bs'], b=.02); q = max(3, round(w / .46))
    for i in range(q):
        c = x0 + (i + .5) * w / q; box((c, y - .235, z + .52), (w / q - .05, .05, .72), m if i % 2 else 'creme', b=.012, detail=0); box((c, y - .265, z + .52), (w / q - .19, .03, .54), clair(m) if i % 2 else 'ivoire', b=0, detail=1)
    bloc(x0 - .10, x1 + .10, y - .38, y + .34, z + .92, z + 1.0, C['bo'], b=.03); bloc(x0 - .08, x1 + .08, y - .36, y + .32, z + 1.0, z + 1.035, 'ivoire', b=0)
    for i in range(k):
        x = x0 + (i + .5) * w / k
        if ecran: box((x + .30, y, z + 1.20), (.32, .06, .24), 'nuit', rot=(-14, 0, 0), b=.01); box((x + .30, y - .045, z + 1.205), (.26, .02, .17), 'vitre2', rot=(-14, 0, 0), b=0); box((x + .30, y + .02, z + 1.07), (.12, .10, .10), 'acier', b=0)
        for j in range(2): bocal((x - .22 - j * .20, y + .10, z + 1.035), produits[(i * 2 + j) % len(produits)], .085)


def bocal(p, m, r=.09, h=.22):
    x, y, z = p; cyl((x, y, z), r, h, m, 9); cyl((x, y, z + h * .62), r * 1.05, h * .12, 'ivoire', 9); cyl((x, y, z + h), r * .8, .045, 'ocre', 9)


def etageres(x0, x1, y, z0, rangs=2, teintes_=None, ep=.24):
    """rayonnage garni au mur du fond, devant y : boîtes, bocaux et livres de tailles inégales"""
    C = s.C; T = teintes_ or (C['a'], C['c'], C['b'], 'ivoire', 'menthe'); r = random.Random(int(x0 * 11 + 5))
    for j in range(rangs):
        z = z0 + j * .46; box(((x0 + x1) / 2, y - ep / 2, z), (x1 - x0, ep, .05), 'clair', b=.01); x = x0 + .08
        while x < x1 - .18:
            w, h = r.uniform(.11, .22), r.uniform(.14, .32); m = r.choice(T); t = r.random()
            if t < .55: box((x + w / 2, y - ep * .5, z + .025 + h / 2), (w - .02, ep * .62, h), m, b=.01, detail=0)
            elif t < .85: cyl((x + w / 2, y - ep * .5, z + .025), w * .45, h * .9, m, 8)
            x += w + r.uniform(.01, .07)
        for x in (x0 + .1, x1 - .1): box((x, y - ep * .35, z - .09), (.05, ep * .6, .13), 'bois', b=0, detail=1)


def ardoise(x, y, z, w=.62, h=.8, pied=False):
    """tableau du jour : lignes de craie et une pastille de couleur ; pied=True : chevalet posé au sol"""
    if pied:
        for t in (-1, 1): box((x, y + t * .13, z + h * .52), (w, .05, h), 'bois', rot=(-t * 14, 0, 0), b=.02); box((x, y + t * .155, z + h * .54), (w - .1, .03, h - .14), 'nuit', rot=(-t * 14, 0, 0), b=0)
        q = (x, y - .185, z + h * .54); rot = (14, 0, 0)
    else: box((x, y, z), (w, .06, h), 'bois', b=.02); box((x, y - .03, z), (w - .1, .03, h - .1), 'nuit', b=0); q = (x, y - .05, z); rot = (0, 0, 0)
    for j, (l, m) in enumerate(((.62, s.C['c']), (.46, 'ivoire'), (.54, 'ivoire'), (.38, 'ivoire'))): box((q[0] - (.03 if j % 2 else -.02), q[1] - .004, q[2] + h * (.28 - .17 * j)), (w * l, .02, .035 if j else .06), m, rot=rot, b=0, detail=1)


def lanternes(P):
    for x, y, z in P: O.lanterne(x, y, z)


def damier(x0, x1, y0, y1, z, m1=None, m2='ivoire', pas=.62, bord=None, ep=.10):
    """carrelage à deux tons dans un cadre : l'intérieur d'un pavillon, pas une terrasse de planches de plus"""
    m1 = m1 or s.C['pave']; bloc(x0, x1, y0, y1, -.02, z - .02, bord or 'beton2', b=.02); a, b = max(1, round((x1 - x0 - .24) / pas)), max(1, round((y1 - y0 - .24) / pas)); w, d = (x1 - x0 - .24) / a, (y1 - y0 - .24) / b
    for i in range(a):
        for j in range(b): box((x0 + .12 + (i + .5) * w, y0 + .12 + (j + .5) * d, z - .02), (w - .02, d - .02, .04), m1 if (i + j) % 2 else m2, b=0, detail=0)


def parvis(x0, x1, y0, y1, z=.10, m=None, m2=None, seed=1):
    """grand sol de dalles de tailles inégales, deux ou trois tons, bordure de pierre et angles doux"""
    m, m2 = m or s.C['pave'], m2 or 'calcaire2'; prisme(arrondi(rect(x0, x1, y0, y1), .35), -.05, z - .03, m2, m2, b=.03); r = random.Random(seed); y = y0 + .14
    while y < y1 - .2:
        d = min(r.uniform(.5, .74), y1 - .14 - y); d = y1 - .14 - y if y1 - .14 - y - d < .3 else d; x = x0 + (.14 if y > y0 + .2 and y + d < y1 - .2 else .36); fin = x1 - (.14 if y > y0 + .2 and y + d < y1 - .2 else .36)
        while x < fin - .05:
            w = min(r.uniform(.55, 1.05), fin - x); w = fin - x if fin - x - w < .3 else w; box((x + w / 2, y + d / 2, z - .02), (w - .035, d - .035, .05), r.choice((m, m, m, clair(m), clair(m), fonce(m))), b=0, detail=0); x += w
        y += d


def treille(x0, x1, y0, y1, z, poteau=None, pas=.42, feuilles=True, seed=0):
    """pergola : poteaux moisés, longerons, lattes et plante grimpante qui déborde ; laisse voir les visiteurs"""
    C = s.C; m = poteau or C['bs']; L = max(2, round((x1 - x0) / 3) + 1)
    for i in range(L):
        for y in (y0, y1): x = x0 + (x1 - x0) * i / (L - 1); box((x, y, z / 2), (.15, .15, z), m, b=.02, detail=0); box((x, y, .12), (.26, .26, .24), 'calcaire2', b=.02); poutre((x, y, z - .55), (x + (.42 if i < L - 1 else -.42), y, z - .06), .08, .08, m, 0)
    for y in (y0, y1): poutre((x0 - .25, y, z), (x1 + .25, y, z), .12, .18, C['bo'], 0)
    k = max(3, round((x1 - x0) / pas)); r = random.Random(seed)
    for i in range(k + 1): x = x0 + (x1 - x0) * i / k; box((x, (y0 + y1) / 2, z + .13), (.08, y1 - y0 + .55, .10), C['bm'] if i % 2 else C['bo'], b=0, detail=0)
    if feuilles:
        for i in range(k * 2): x = r.uniform(x0, x1); touffe((x, y1 + r.uniform(-.5, .15), z + r.uniform(.16, .26)), r.uniform(.20, .34), FEU, i + seed, (1, 1, .6)); i % 3 or boule((x, y1 - .45, z + .02), .07, ('framboise', 'violet', 'rose')[i % 9 // 3], 6, 4)
        for x in (x0, x1): touffe((x, y1, z * .55), .24, FEU, 3, (.7, .7, 1.8))


def massif_fleuri(x0, x1, y0, y1, seed=0, fleur=None, z=0):
    """plate-bande bordée de pierres : terre, touffes et deux couleurs de fleurs"""
    P = arrondi(rect(x0, x1, y0, y1), min(.3, (y1 - y0) * .45)); prisme(P, z - .03, z + .13, 'calcaire2', 'terre2', b=.03); prisme(decale(P, -.10), z + .10, z + .16, 'feuille2', 'feuille2'); r = random.Random(seed); A = (x1 - x0) * (y1 - y0); F = fleur or ('rose', 'citron', 'ivoire')
    q, k = max(2, round((x1 - x0 - .3) / .36)), max(1, round((y1 - y0 - .25) / .36))
    for i in range(q * k):      # planté serré, en rangs décalés : le massif couvre toute sa terre
        x, y, t = x0 + .15 + (x1 - x0 - .3) * (i % q + .5 + .35 * (i // q % 2) - .17) / q + r.uniform(-.05, .05), y0 + .12 + (y1 - y0 - .24) * (i // q + .5) / k + r.uniform(-.05, .05), r.uniform(.17, .25); touffe((x, y, z + .15), t, FEU, seed + i, (1, 1, .85))
        for j in range(3): boule((x + r.uniform(-t, t), y + r.uniform(-t, .5 * t), z + .17 + t * r.uniform(.55, .95)), r.uniform(.045, .07), F[(i + j // 2) % len(F)], 5, 3)


def guirlande_fanions(a, b, f=.3, n=11): guirlande(a, b, f, n, True)
