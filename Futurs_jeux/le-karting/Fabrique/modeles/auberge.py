"""La terrasse des champions : le restaurant du catalogue, avec des allées droites entre les tables."""
from gabarits import *


@gabarit('auberge')
def auberge(n):
    from equipement import table_ronde      # le parasol y est une pièce à part
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    D = (1.7, 2.2, 2.4, 2.5, 2.7)[n - 1]; H = (2.2, 2.5, 2.6, 2.8, 3.0)[n - 1]; w = min(l - .6, (3.4, 5.8, 7.4, 8.8, 10.8)[n - 1]); yk = p / 2 - .15 - D
    tables = -(-k // 4); par = min(tables, max(1, int((l - .6) / 2.55))); rangs = -(-tables // par); T = max(par * 2.55, 3.2)
    y1 = yk - .15; y0 = max(F + .55, y1 - rangs * 2.35 - .5)
    sol(-max(T, w) / 2 - .15, max(T, w) / 2 + .15, y0, p / 2 - .05, n)
    ch = ('corail', 'turquoise')[n % 2]; reste = k
    for t in range(tables):
        r, c = divmod(t, par); ici = min(par, tables - r * par); x = (c - (ici - 1) / 2) * 2.55; y = y1 - 1.35 - r * 2.35
        nb = min(4, reste); reste -= nb
        table_ronde(C['a'] if (r + c) % 2 else C['b'], ch=4, at=(x, y, .13), par=(C['c'] if (r + c) % 2 else C['a']) if n < 3 else None)
        for i in range(nb):
            a = TAU * i / 4 + .5; sx, sy = x + .72 * math.cos(a), y + .72 * math.sin(a); ax, ay = x + 1.2 * math.cos(a), y + 1.2 * math.sin(a); ya = y - 1.18; cote = math.copysign(1.27, math.cos(a))      # on longe la table avant de s'asseoir
            seat = (sx, sy, .06)
            place(seat, [(x + cote, ya, 0), (x + cote, ay, 0), seat], [(x + cote, ay, 0), (x + cote, ya, 0)], pose='assis', cap=(270 - math.degrees(a)) % 360, mode='table')
    with part('Cuisine'):
        murs(-w / 2, w / 2, yk + .35, p / 2 - .15, .1, H, C['bs'], C['bo'] if n < 4 else 'ivoire', C['bm'] if n < 4 else 'creme'); bloc(-w / 2, w / 2, yk, yk + .4, .1, 1.0, C['bm']); bloc(-w / 2 - .06, w / 2 + .06, yk - .06, yk + .42, 1.0, 1.07, 'ivoire')
        if n > 2:
            for i in range(int(w / 1.1)):
                box((-w / 2 + .6 + i * 1.1, yk + .32, 1.75), (.85, .06, .8), 'lueur' if i % 2 else 'chaud', b=.02)
        [employe(x, yk + .2 + .35, .1) for x in ((0,) if n < 3 else (-w / 4, w / 4))]
        box((w * .3, yk + .15, 1.2), (.5, .35, .25), 'argent'); cyl((-w * .3, yk + .15, 1.07), .16, .22, C['a'], 9)
    with part('Toiture'):
        if n <= 2:
            toile(-w / 2 - .3, w / 2 + .3, yk - .6, p / 2, H, H + .5, C['a'])
        elif n == 3:
            toit_pente(-w / 2 - .3, w / 2 + .3, yk - .3, p / 2 + .05, H + .1, H + .7, C['toit'], joint=C['toitj'])
        else:
            toit_deux(-w / 2, w / 2, yk + .1, p / 2 - .5, H, 1.25 + .25 * (n - 4), C['paille'], 'clair', .45, .22, .5, C['paille2'])
            extr([(-w / 2, H), (w / 2, H), (0, H + 1.25 + .25 * (n - 4))], .1, C['bm'], at=(0, yk + .3, 0))
            if n == 5:
                cyl((-w * .32, yk + 1.7, H + .3), .3, 1.7, 'roche', 8)
    if n >= 4:      # paillote ouverte au-dessus de la terrasse : poteaux et guirlandes, la vue reste dégagée
        with part('Pergola'):
            q = min(l / 2 - .12, T / 2 + .38); poteaux([(-q, y0 + .2), (q, y0 + .2), (-q, y1 - .1), (q, y1 - .1)], 0, 2.7, C['bs'], .13)
            for t in range(4):
                guirlande((-q, y0 + .2 + (y1 - y0 - .3) * t / 3, 2.65), (q, y0 + .2 + (y1 - y0 - .3) * t / 3, 2.65), .3, 11)
            [poutre((x, y0 + .2, 2.7), (x, y1 - .1, 2.7), .1, .14, C['bo']) for x in (-q, q)]
    if n > 1:
        enseigne(s.i['titre'].upper()[:20], min(w - .5, 3.6), .52, C['nuit'], lum=n == 5, at=(0, (yk - .62) if n < 3 else yk - .34 if n == 3 else yk + .2, H + (.05 if n < 3 else .1 if n == 3 else .42)))
    if n > 2:
        verdure([(-l / 2 + .5, y1 - 1, .8), (l / 2 - .5, y1 - 1, .8), (-l / 2 + .7, p / 2 - .8, 3)][:n - 1], n)
    if n == 5:
        totem(s.i.get('totem', 'burger'), (w * .32, yk + 1.4, H + 1.1), .75)


# ---------------------------------------------------------------- repos


@gabarit('sanitaires-lavande')
def sanitaires_lavande(n):
    """les cabines du catalogue ; une touffe ne pousse pas dans la jardinière posée au bord du plancher"""
    libre = VEGETAUX['fougere']; VEGETAUX['fougere'] = lambda t, k, at, yaw: None if n > 2 else libre(t, k, at, yaw)
    try: GABARITS['cabines'](n)
    finally: VEGETAUX['fougere'] = libre
