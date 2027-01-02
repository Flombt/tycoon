"""Teinturerie d'aurore : des cuves de couleur, un nuage plongé dans chacune, et derrière, les nuages teints qui sèchent."""
from nuage import *

TEINTES = [('rose', 'framboise'), ('cobalt', 'bleu'), ('citron', 'or_'), ('violet', 'cobalt'), ('menthe', 'turquoise')]


def cuve(x, y, r, j, n):
    """douelles de bois cerclées de cuivre, bain de couleur, nuage qui tourne dedans"""
    m, m2 = TEINTES[j]; nb = 20
    cyl((x, y, .1), r * .96, .62, s.C['bs'], 24)
    for i in range(nb):
        a = TAU * i / nb; box((x + r * math.cos(a), y + r * math.sin(a), .46), (.09, TAU * r / nb - .02, .72), (s.C['bo'], s.C['bm'])[i % 2] if n < 4 else (CUIVRE, CUIVRE2)[i % 2], rot=(0, 0, math.degrees(a)), b=0, detail=0)
    for z in (.26, .70): tube([(x + (r + .05) * math.cos(TAU * i / 24), y + (r + .05) * math.sin(TAU * i / 24), z) for i in range(24)], .045, 'or_', 6, True, True)
    cyl((x, y, .70), r * .95, .05, m, 24)
    for i in range(3):
        t = 2.1 * i + j; P = [(x + r * q * math.cos(t + 1.9 * q), y + r * q * math.sin(t + 1.9 * q), .765) for q in (.55, .68, .8, .88)]; tube(P, [.03, .06, .05, .02], m2, 5)
    with mobile(f'bain{j}', 'toupie', (x, y, 0), .22 + .05 * j): nuee(x, y, .98, r * .50, j, m, 'nuage', 5)


def sechoir(x0, x1, y, h, nb, dec=0, r=.42):
    """deux mâts, une corde, des nuages teints qui pendent"""
    poteaux([(x0, y), (x1, y)], 0, h + .15, s.C['bs'], .13); L = chainette((x0, y, h), (x1, y, h), .16, 12); tube(L, .025, 'corde', 5)
    for i in range(nb):
        t = (i + .5) / nb; q = V((x0, y, h)).lerp(V((x1, y, h)), t) - V((0, 0, .64 * t * (1 - t))); m, _ = TEINTES[(i + dec) % 5]
        tube([q, q - V((0, 0, .32))], .02, 'corde', 4); nuee(q.x, q.y, q.z - .32 - r * .7, r, i + dec, m, 'nuage', 5)


@gabarit('teinturerie')
def teinturerie(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    nb = n; r = 1.12; pas = min(3.25, (l - 2 * r - 1.6) / max(1, nb - 1)); w = min(l / 2 - .15, max((nb - 1) * pas / 2 + r + 1.1, l / 4 + .9)); yc = -1.15; z = .13; couloir = F + 1.5
    fond = (1.4, 3.2, p / 2 - .15, p / 2 - .15, p / 2 - .15)[n - 1]
    if n < 3: prisme(arrondi(rect(-w, w, F + .35, fond), .5, 5), -.05, z, C['bs'], C['bo'], b=.02); [box((x, (F + .35 + fond) / 2, z + .005), (.05, fond - F - .55, .012), C['bm'], b=0) for x in [-w + .5 + .55 * i for i in range(int((2 * w - .6) / .55))]]
    else: dalle(arrondi(rect(-w, w, F + .35, fond), .5), z, C['pave'], CUIVRE if n > 3 else 'beton2', .9)
    Cx = [(j - (nb - 1) / 2) * pas for j in range(nb)]; reste = k
    for j, x in enumerate(Cx):
        m = math.ceil(reste / (nb - j)); reste -= m; y = yc + (.42 if nb > 2 and j % 2 else 0)
        with part('Cuve'): cuve(x, y, r, j, n)
        ec = 46 if m == 3 else 40
        for i in range(m):
            a = R(-90 + (i - (m - 1) / 2) * ec); px, py = x + (r + .52) * math.cos(a), y + (r + .52) * math.sin(a); cap = math.degrees(math.atan2(x - px, y - py))
            place((px, py, z), [(-l / 4, couloir, z), (px, couloir, z)], [(px, couloir, z), (l / 4 - .13, couloir + .07, z)], pose='travail', cap=cap, mode='jeu')
            tube([(px + (x - px) * .32, py + (y - py) * .32, .92), (px + (x - px) * .62, py + (y - py) * .62, .74)], .03, C['bo'], 6)
    # derrière : du simple fil à la halle vitrée
    if n == 1:
        with part('Séchoir'): sechoir(-2.6, 2.6, .85, 2.6, 4)
    elif n == 2:
        with part('Séchoir'): sechoir(-4.0, 4.0, 1.3, 2.7, 5); sechoir(-4.0, 4.0, 2.7, 3.6, 6, 2)
    else:
        h = (0, 0, 4.4, 5.0, 5.6)[n - 1]; x1 = (0, 0, 5.2, 6.4, 7.9)[n - 1]; y0, y1 = 1.9, p / 2 - .35
        with part('Halle'):
            murs(-x1, x1, y1 - .18, y1, .1, h, C['bs'], C['bo'], C['bm'])
            poteaux([(-x1 + 2 * x1 * i / 4, y0) for i in range(5) if n != 5 or i != 2], .1, h - .5 if n < 5 else h, 'ivoire', .16)
            ya, yb, za, zb = (y0 - .1, y0 + 1.9 if n == 3 else y1 + .1, h - (.45 if n < 5 else .4), h + (.35, 1.0, .8)[n - 3]); ym = min((y0 + y1) / 2, yb - .2)
            poteaux([(sg * x1, ym) for sg in (-1, 1)], .1, za + (zb - za) * (ym - ya) / (yb - ya), 'ivoire', .16)      # les poteaux arrière portent la pente
            poutre((-x1, y0, h - .55), (x1, y0, h - .55), .16, .26, C['a'])
            if n == 3: toile(-x1 - .1, x1 + .1, y0 - .1, y0 + 1.9, h - .45, h + .35, C['a'])
            if n == 4: toit_pente(-x1 - .1, x1 + .1, y0 - .1, y1 + .1, h - .45, h + 1.0, C['toit'], 'ivoire', joint=C['toitj'])
            if n == 5:
                for x0, x2, m in ((-x1, -2.7, C['toit']), (2.7, x1, C['toit'])): toit_pente(x0 - .1, x2, y0 - .1, y1 + .1, h - .4, h + .8, m, 'ivoire', joint=C['toitj'])
                verriere(-2.7, 2.7, y0 - .25, y1, h + .15, h + 1.6, 4, 'ivoire'); [poutre((sg * 2.7, y0 - .25, .1), (sg * 2.7, y0 - .25, h + .2), .18, .18, 'ivoire') for sg in (-1, 1)]
                extr([(3.0 * math.cos(math.pi * i / 16), 1.25 * math.sin(math.pi * i / 16)) for i in range(17)], .16, 'ivoire', at=(0, y0 - .3, h + .1))
                for i, (m, _) in enumerate(TEINTES): tube([((2.6 - .36 * i) * math.cos(math.pi * q / 14), y0 - .42, h + .16 + (1.02 - .15 * i) * math.sin(math.pi * q / 14)) for q in range(15)], .10, m, 6)
        with part('Séchoir'):
            for i, (y, q) in enumerate(((y0 + .55, 0), (y0 + 2.0, 3))[:2 if n > 3 else 1]): sechoir(-x1 + .6, x1 - .6, y, h - 1.35 + .3 * i, (0, 0, 7, 8, 10)[n - 1], q, .40)
        with part('Bidons'):
            for i in range(n + 1): x = -x1 + .7 + i * .62; cyl((x, y0 - .55, .1), .25, .62, TEINTES[i % 5][0], 12); cyl((x, y0 - .55, .72), .26, .06, 'ivoire', 12)
        with part('Conduites'):
            for j, x in enumerate(Cx): y = yc + (.42 if j % 2 else 0); tuyau([(x, y + r + .1, .34), (x, y0 - .15, .34), (x, y0 - .15, 1.5)], .09, TEINTES[j][0])
        enseigne('TEINTURERIE', 3.4, .56, C['nuit'], lum=n > 3, at=(0, y0 - (.24 if n < 5 else .5), h - .5 if n < 5 else h - .3))
        if n > 3: [lampadaire(at=(sg * (l / 2 - .45), F + .7, 0)) for sg in (-1, 1)]
    employe(-w + .5, yc + .2, z, 100)
    verdure([(-l / 2 + .6, F + .9, .7), (l / 2 - .6, F + .9, .7)] if n in (1, 2, 3) else [], n)
