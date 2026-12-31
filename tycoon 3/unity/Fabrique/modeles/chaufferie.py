"""Chaufferie : on pompe la vapeur d'une source chaude. Marmite, chaudière, puis centrale à trois panaches."""
from nuage import *


def soufflet(x, y, c):
    """poste d'un visiteur, sous la ceinture : la poignée est tournée vers lui"""
    box((x, y + .62, .16), (.62, .56, .14), s.C['bm'], b=.03)
    for i in range(4): box((x, y + .66, .30 + .10 * i), (.52 - .03 * (i % 2) * 2, .44 - .03 * (i % 2) * 2, .09), c if i % 2 == 0 else 'ivoire', b=.02)
    poutre((x, y + .78, .74), (x, y + .30, .82), .07, .06, s.C['bs'], 0); tube([(x - .22, y + .30, .82), (x + .22, y + .30, .82)], .035, 'or_', 6)


def chaudiere(x, y, r, h, foyer=True):
    """tonneau de cuivre debout, dôme, cadran et foyer"""
    cyl((x, y, .08), r * 1.12, .36, 'ardoise', 22); loft([(.40, r, r, 0), (h * .5, r * 1.04, r * 1.04, 0), (h, r * .98, r * .98, 0)], CUIVRE, 22, at=(x, y, 0)); boule((x, y, h), r * .98, CUIVRE, 22, 7, (1, 1, .62), True)
    for k in (.18, .55, .95): cyl((x, y, .1 + h * k), r * 1.07, .12, 'or_', 22)
    for i in range(12):
        t = TAU * i / 12; boule((x + r * 1.05 * math.cos(t), y + r * 1.05 * math.sin(t), h * .78), .05, 'or_', 6, 4)
    cadran(x, y - r * 1.02, h * .74, min(.42, r * .30))
    if foyer:
        box((x, y - r * 1.0, .74), (r * .9, .26, .70), 'nuit', b=.05); box((x, y - r * 1.0 - .14, .74), (r * .66, .04, .44), 'lueur', b=.02)
        for i in range(3): box((x - r * .2 + i * r * .2, y - r * 1.0 - .17, .74), (.05, .03, .46), 'nuit', b=0)


def panache(nom, x, y, z, r, seed):
    with mobile(nom, 'houle', (x, y, z), .55 + .12 * (seed % 3)): nuee(x, y, z, r, seed); boule((x - r * .25, y + .1, z - r * 1.05), r * .40, 'nuage', 9, 6); boule((x, y, z - r * 1.55), r * .24, 'neige', 8, 5)


@gabarit('chaufferie')
def chaufferie(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    rangs = 1 if k <= 7 else 2; par = -(-k // rangs); pas = min(1.75, (l - 3.6) / max(1, par - 1)); w = min(l / 2 - .15, max((par - 1) * pas / 2 + 1.75, l / 4 + .9))
    yh, yb = -.55, -3.15; bas = F + .35; fond = p / 2 - .15; ch = 1.75      # rang du haut, rang du bas, axe de la chaufferie en y
    if n < 3: prisme(arrondi(rect(-w, w, bas, .6), .5, 5), -.05, .13, C['bs'], C['bo'], b=.02); [box((x, (bas + .6) / 2, .135), (.05, .5 - bas, .012), C['bm'], b=0) for x in [-w + .5 + .55 * i for i in range(int((2 * w - .6) / .55))]]
    if n == 2: dalle(arrondi(rect(-2.3, 3.5, .61, fond), .4), .13, 'gravier')      # la chaudière et sa cheminée reposent sur leur propre dalle
    if n > 2: dalle(arrondi(rect(-w, w, bas, fond), .5), .13, C['pave'], CUIVRE if n > 3 else 'beton2', .9)
    X = lambda i, m: (i - (m - 1) / 2) * pas
    z = .13; couloir = -4.55; cote = w - .55
    for i in range(k):
        r, c = divmod(i, par); m = min(par, k - r * par); x, y = X(c, m), (yh if r == 0 else yb); soufflet(x, y, (C['a'], C['b'], C['c'])[(c + r) % 3])
        if rangs == 1:
            A = [(-l / 4, couloir, z), (x, couloir if abs(x) < .1 else couloir + .5, z), (x, y - .6, z)]; B = [(x, y - .6, z), (x, couloir + .5, z), (l / 4, couloir, z)]
        elif r == 1: A = [(-l / 4, couloir, z), (x, couloir, z)]; B = [(x, couloir, z), (l / 4, couloir, z)]
        else: A = [(-l / 4, couloir, z), (-cote, couloir, z), (-cote, y - .85, z), (x, y - .85, z)]; B = [(x, y - .85, z), (cote, y - .85, z), (cote, couloir, z), (l / 4, couloir, z)]
        place((x, y, z), A, B, pose='travail', cap=0, mode='jeu')
    if rangs == 2:      # la conduite passe sous un caniveau de cuivre : les visiteurs l'enjambent sans la voir
        xc = X(par - 1, par) + .34
        for sg in (-1, 1): bloc(sg * (cote + .42) - .13, sg * (cote + .42) + .13, yb + .53, .42, z - .02, z + .028, CUIVRE, b=0); bloc(min(sg * xc, sg * (cote + .28)), max(sg * xc, sg * (cote + .28)), yb + .53, yb + .79, z - .02, z + .028, CUIVRE, b=0)
    with part('Conduites'):      # un collecteur au ras du sol devant les machines, un piquage par soufflet
        m = min(par, k); a = X(0, m); tuyau([(a - .3, .72, .30), (X(m - 1, m) + .3, .72, .30)], .12)
        for i in range(m): boule((X(i, m), .72, .30), .17, 'or_', 9, 6)
        if rangs == 2:
            for sg in (-1, 1): tuyau([(sg * (X(m - 1, m) + .3), .72, .30), (sg * (cote + .42), .72, .30), (sg * (cote + .42), .30, .12)], .09)
    if n == 1:
        with part('Source'):
            aplat(cercle(0, ch + 1.2, 2.5, 26), .05, 'gravier')
            for i in range(9): t = TAU * i / 9; rocher((2.25 * math.cos(t), ch + 1.2 + 1.75 * math.sin(t), 0), .62, .5, .42 + .16 * (i % 3), seed=i)
            bassin(cercle(0, ch + 1.2, 1.7, 22), .26, 0)
        with part('Marmite'):
            for i in range(3): t = R(90 + 120 * i); poutre((1.35 * math.cos(t), ch + 1.2 + 1.35 * math.sin(t), 0), (.15 * math.cos(t), ch + 1.2 + .15 * math.sin(t), 3.7), .14, .14, C['bs'])
            loft([(1.0, .30, .30, 0), (1.15, .78, .78, 0), (1.6, 1.02, 1.02, 0), (2.1, .92, .92, 0), (2.2, 1.0, 1.0, 0)], CUIVRE, 20, at=(0, ch + 1.2, 0)); cyl((0, ch + 1.2, 2.18), .84, .04, 'vitre2', 20); tube([(0, ch + 1.2, 2.3), (0, ch + 1.2, 3.6)], .04, 'nuit', 6)
        tuyau([(0, .72, .30), (0, .72, .95), (0, ch + .45, 1.42)], .12); panache('panache', 0, ch + 1.35, 4.9, .95, 1)
    else:
        G_ = {2: [(0, 1.45, 2.7)], 3: [(-2.35, 1.35, 2.9), (2.35, 1.35, 2.9)], 4: [(-2.7, 1.35, 3.1), (2.7, 1.35, 3.1)], 5: [(-3.9, 1.25, 3.2), (3.9, 1.25, 3.2), (0, 1.75, 4.1)]}[n]; yc = p / 2 - 2.15
        for j, (x, r, h) in enumerate(G_):
            with part('Chaudière'): chaudiere(x, yc, r, h)
            tuyau([(x, .72, .30), (x, yc - r - .28, .30)] if abs(x) <= X(par - 1, par) + .3 else [(math.copysign(X(par - 1, par), x), .72, .30), (x, .95, .30), (x, yc - r - .28, .30)], .13)
        H = (0, 0, 5.4, 6.2, 7.1, 7.6)[n]
        if n == 2: L = [(2.5, 5.4)]
        elif n == 3: L = [(0, H)]
        elif n == 4: L = [(-.95, H - .5), (0, H), (.95, H - .5)]
        else: L = [(-2.0, H - .7), (2.0, H - .7)]
        with part('Cheminées'):
            for x, h in L: cheminee(x, yc + .55, .08, h, .46 if n < 4 else .42)
            if n == 2: tuyau([(1.3, yc + .3, 2.2), (2.2, yc + .5, 2.2)], .16)
            if n == 3: [tuyau([(sg * 1.3, yc + .4, 2.4), (sg * .4, yc + .5, 2.4)], .16) for sg in (-1, 1)]
            if n == 4: [tuyau([(sg * 1.7, yc + .4, 2.5), (sg * 1.25, yc + .5, 2.5)], .15) for sg in (-1, 1)]
            if n == 5: [tuyau([(sg * 3.0, yc + .5, 3.0), (sg * 2.35, yc + .55, 3.0)], .16) for sg in (-1, 1)]; cheminee(0, yc, 5.0, 6.7, .5)
        S = [(L[0][0], L[0][1])] if n < 4 else [(0, H - .25)] if n == 4 else [(-2.0, H - .7), (2.0, H - .7), (0, 6.7)]
        for j, (x, h) in enumerate(S): panache(f'panache{j}', x, yc + (.55 if x or n < 5 else 0), min(s.h + .35, h + 1.75) if n < 5 else h + 1.55, (0, 0, 1.0, 1.15, 1.25, .95)[n], j + n)
        if n >= 4:
            with part('Passerelle'):
                zz = 3.55; x1 = w - .3
                for sg in (-1, 1): poteaux([(sg * x1, yc - 1.65), (sg * x1, p / 2 - .3)], 0, zz, C['bs'], .13)
                poutre((-x1, yc - 1.72, zz - .1), (x1, yc - 1.72, zz - .1), .12, .22, C['a']); enseigne('CHAUFFERIE', 3.4, .56, C['nuit'], lum=True, at=(0, yc - 1.86, zz + .02))
                guirlande((-x1, yc - 1.75, zz - .1), (x1, yc - 1.75, zz - .1), .45, 15)
        if n == 3: enseigne('CHAUFFERIE', 2.6, .46, C['nuit'], at=(0, yc - .05, 2.5))
        if n == 5:
            for sg in (-1, 1): lampadaire(at=(sg * (l / 2 - .45), F + .6, 0))
    employe(-w + .45 if rangs == 1 else 0, -.35 if rangs == 1 else -1.95, z, 180)
    verdure([(-l / 2 + .55, F + .9, .7), (l / 2 - .55, F + .9, .7)] if n in (2, 3, 4) else [], n)
