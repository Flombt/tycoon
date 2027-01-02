"""Moulin à nuages : chacun pousse une barre du cabestan, le nuage s'enroule et grossit au milieu, comme une barbe à papa."""
from nuage import *


def ailes(x, y, z, r, nb=4):
    """ailes de toile face à la caméra ; elles tournent autour de leur moyeu"""
    with mobile('ailes', 'helice', (x, y, z), .32):
        tube([(x, y + (.75 if nb == 4 else .35), z), (x, y - .22, z)], .17, 'or_', 12); boule((x, y - .24, z), .23, s.C['a'], 12, 7)
        for i in range(nb):
            a = TAU * i / nb + .3; u = V((math.cos(a), 0, math.sin(a))); w = V((-u.z, 0, u.x)); o = V((x, y, z))
            poutre(o, o + u * r, .10, .10, s.C['bs'], 0)
            P = [o + u * r * .24 + w * .05, o + u * r * .97 + w * .05, o + u * r * .97 + w * r * .30, o + u * r * .24 + w * r * .22]; Q = [q + V((0, -.05, 0)) for q in P]
            emit(P + Q, [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], (s.C['a'], 'ivoire')[i % 2], detail=0)
            for t in (.24, .48, .72, .97): poutre(o + u * r * t + V((0, -.08, 0)), o + u * r * t + w * r * (.22 + .08 * t) + V((0, -.08, 0)), .05, .05, s.C['bs'], 0)


@gabarit('moulin')
def moulin(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    r = (2.40, 3.15, 3.65, 4.0, 4.25)[n - 1]; cy = F + r + 1.45; Rd = (.95, 1.25, 1.5, 1.7, 1.85)[n - 1]; tours = 1; R0 = r + .77; z = .12
    prisme(cercle(0, cy, r + .98, 36), -.05, z, C['bs'] if n < 3 else CUIVRE, C['bo'] if n < 3 else C['pave'], b=.02)
    if n >= 3: [aplat([(q * math.cos(TAU * (i + u) / 12), cy + q * math.sin(TAU * (i + u) / 12)) for q, u in ((Rd + .35, .06), (r + .85, .02), (r + .85, .48), (Rd + .35, .44))], z + .012, 'panneau') for i in range(12)]
    ext = k - 4 if k > 8 else k; S = [(r, i, ext) for i in range(ext)] + [(r - 1.2, i, k - ext) for i in range(k - ext)]
    barres = [-math.pi / 2 + TAU * (i + .5) / ext + .62 / r for i in range(ext)]     # le second rang se place au milieu des intervalles entre les barres du premier
    ecart_ = lambda u: min(abs((u + TAU * i / 4 - b + math.pi) % TAU - math.pi) for i in range(4) for b in barres); demi = max((TAU * j / 720 for j in range(180)), key=lambda u: round(ecart_(u), 4))
    angle = lambda q, i, m: -math.pi / 2 + TAU * (i + .5) / m if q == r else demi + TAU * i / 4
    zn = Rd * .62 + 1.55; rn = (.80, 1.20, 1.50, 1.70, 2.25)[n - 1]
    with part('Cuve'):
        loft([(z, Rd * .72, Rd * .72, 0), (.36, Rd * .92, Rd * .92, 0), (.80, Rd, Rd, 0)], CUIVRE, 26, at=(0, cy, 0)); tube([(Rd * math.cos(TAU * i / 26), cy + Rd * math.sin(TAU * i / 26), .82) for i in range(26)], .08, 'or_', 8, True, True)
        cyl((0, cy, .79), Rd * .93, .03, 'vitre2', 26)
    with mobile('cabestan', 'rotation', (0, cy, 0), tours):
        cyl((0, cy, .8), .16, zn - .5, 'or_', 12); cyl((0, cy, .98), Rd * .62, .14, C['bs'], 20)
        for q, i, m in S:
            a = angle(q, i, m) + .62 / q; e = V((math.cos(a), math.sin(a), 0)); c = V((0, cy, 1.05)); poutre(c + e * Rd * .4, c + e * (q + .32), .09, .09, (C['a'], C['b'], C['c'])[i % 3], 0); boule(c + e * (q + .34), .085, 'or_', 7, 5)
        nuee(0, cy, zn, rn, n, nb=7)
        if n >= 3: nuee(.12, cy + .05, zn + rn * .72, rn * .62, n + 5, nb=6)
        if n == 5: nuee(-.08, cy, zn + rn * 1.28, rn * .36, 3, nb=5)
    P_ = lambda rayon, angle, h=0: (rayon * math.cos(angle), cy + rayon * math.sin(angle), h)
    for q, i, m in S:
        a = angle(q, i, m); T = [P_(q, a + TAU * j / 24, z + .012 * (n > 2)) for j in range(24 * tours + 1)]
        d = (a + math.pi / 2) % TAU; d -= TAU if d > math.pi else 0; pas = max(1, math.ceil(abs(d) / R(9)))
        arc = [P_(R0, -math.pi / 2 + d * j / pas, z) for j in range(pas + 1)]
        place(T, [(-l / 4, F + .17, 0), *arc, T[0]], [*arc[::-1], (l / 4, F + .17, 0)], pose='marche', mode='jeu')
    # la tour, derrière le cercle : elle grandit à chaque niveau et ses ailes entraînent la cuve
    H = (3.4, 5.2, 7.0, 8.0, 8.8)[n - 1]; ty = p / 2 - 1.55; ra = (1.45, 2.0, 2.4, 2.6, 3.3)[n - 1]; b = 1.0 + .06 * n
    if n == 1:
        with part('Chevalet'):
            for x in (-.8, .8):
                for y in (-.7, .7): poutre((x, ty + y, 0), (x * .35, ty + y * .5, H), .15, .15, C['bs'])
            for t in (.3, .62): poutre((-.8 + .5 * t, ty - .7 + .3 * t, H * t), (.8 - .5 * t, ty - .7 + .3 * t, H * t), .10, .12, C['bo'], 0)
            box((0, ty, H), (.95, 1.0, .5), C['bo'], b=.05)
    else:
        with part('Tour'):
            m1, m2 = (('ivoire', C['bo']) if n == 2 else ('ivoire', C['b']) if n == 3 else ('creme', CUIVRE)); h = H - .7
            cyl((0, ty, 0), b * 1.18, .35, 'ardoise', 16); nb = 5
            for i in range(nb):
                u, v = i / nb, (i + 1) / nb; f = lambda t: b * (1.08 - .32 * t); cyl((0, ty, .35 + (h - .35) * u), f(u), (h - .35) / nb, m1 if i % 2 == 0 else m2, 16, f(v), smooth=False)
            for t in (.30, .66): box((0, ty - b * (1.0 - .32 * t), h * t), (.52, .22, .72), 'vitre', b=.04); box((0, ty - b * (1.0 - .32 * t) - .03, h * t - .42), (.70, .24, .09), 'or_', b=0)
            cyl((0, ty, h - .02), b * .98, .16, 'or_', 16)
            if n < 4: cyl((0, ty, h + .12), b * .98, 1.0 + .1 * n, C['toit'], 16, .06, smooth=False)
            else: boule((0, ty, h + .12), b * .94, C['toit'], 18, 8, (1, 1, 1.02), True); cyl((0, ty, h + .1 + b * .92), .07, .6, 'or_', 8)
        with part('Conduites'):
            for sg in ((1,) if n == 2 else (-1, 1)): tuyau([(sg * b * .7, ty - .5, .9), (sg * (b + .75), ty - .5, .9), (sg * (b + .75), cy + math.sqrt(max(.1, (r + 1.1) ** 2 - (b + .75) ** 2)) + .1, .3)], .13)
    ailes(0, ty - (1.02 if n == 1 else b * .82 + .34), (H + .05) if n == 1 else H - 1.25 if n > 2 else H - 1.0, ra)
    employe(-r - 1.5 if n < 4 else -r - 1.55, cy + 1.2, 0, 100)
    if n >= 3:
        for sg in (-1, 1): lampadaire(at=(sg * (l / 2 - .5), F + 1.0, 0))
        hg = 4.7 if n == 5 else 3.3      # au niveau 5 la guirlande passe au-dessus des réserves
        poteaux([(sg * (l / 2 - .4), ty) for sg in (-1, 1)], 0, hg, C['bs'], .12); [guirlande((sg * (l / 2 - .4), ty, hg - .1), (sg * b * .8, ty - .5, hg + .7), .45, 9, n > 3) for sg in (-1, 1)]
    if n >= 4:
        with part('Réserve'):
            for sg in (-1, 1):
                x = sg * 4.4; cyl((x, ty, 0), 1.0, .22, 'ardoise', 16); cyl((x, ty, .2), .86, 1.9 if n == 4 else 3.3, CUIVRE, 18); boule((x, ty, 2.1 if n == 4 else 3.5), .86, CUIVRE, 18, 6, (1, 1, .55), True); [cyl((x, ty, h), .92, .1, 'or_', 18) for h in (.45, 1.75)]; cadran(x, ty - .88, 1.2, .3)
    if n == 5: dalle(arrondi(rect(-3.0, 3.0, F + .12, F + 1.0), .2), .128, C['pave'], CUIVRE, .9)     # petit parvis sous l'enseigne
    if n == 5: enseigne('MOULIN À NUAGES', 6.6, .6, C['nuit'], lum=True, at=(0, F + .32, 3.0)); poteaux([(-3.2, F + .45), (3.2, F + .45)], 0, 3.35, 'ivoire', .15)
    verdure([(-l / 2 + .55, F + .7, .7), (l / 2 - .55, F + .7, .7)][:n] if n < 3 else [], n)
