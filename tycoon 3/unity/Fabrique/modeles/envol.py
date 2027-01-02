"""Tour d'envol : on embarque dans un nuage teint, on monte en spirale autour de la tour, on lâche tout au sommet et on plane en rond.
Une seule ligne donne le rail, ses appuis et le trajet des passagers."""
from nuage import *


def _ligne(n):
    """montée serrée autour de la tour, descente large ; tout tourne dans le même sens, du quai au quai"""
    H = (4.3, 6.0, 7.8, 9.3, 10.8)[n - 1]; T = (2, 3, 4, 5, 6)[n - 1]; r2 = (5.2, 5.7, 6.2, 6.6, 7.0)[n - 1]; r1 = (2.5, 2.6, 2.7, 2.8, 2.9)[n - 1]; cy = .55; z0 = .20
    P = []; N = T * 24; mi = T / 2; doux = lambda t: t * t * (3 - 2 * t)
    for i in range(2, N - 1):
        u = i / 24; a = -math.pi / 2 - TAU * u
        if u < mi: q = r2 + (r1 - r2) * doux(min(1, u / .50)); h = z0 + (H - z0) * doux(min(1, max(0, (u - .06) / (mi - .06)))) ** .92
        else:
            v = u - mi; q = r1 + (r2 * .84 - r1) * doux(min(1, v / .42)) + r2 * .16 * max(0, min(1, (v - .42) / max(.1, mi - .42))); h = z0 + (H - z0) * (1 - doux(min(1, v / (mi - .06))) ** 1.0)
        P.append((q * math.cos(a), cy + q * math.sin(a), h))
    ys = cy - r2
    return [V(q) for q in crv([(-.9, ys, z0), (-1.5, ys + .02, z0), *P, (1.5, ys + .02, z0), (.9, ys, z0)], (len(P) + 3) * 2)], H, cy, r2, r1, ys


@gabarit('envol')
def envol(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    L, H, cy, r2, r1, ys = _ligne(n); cote = []
    for i, q in enumerate(L): t = L[min(i + 1, len(L) - 1)] - L[max(i - 1, 0)]; cote.append(V((t.y, -t.x, 0)).normalized())
    with part('Rail'):
        for sg in (-1, 1): tube([q + w * .24 * sg - V((0, 0, .085)) for q, w in zip(L, cote)], .05, C['a'], 6)
        tube([V((q.x, q.y, max(q.z - .24, .10))) for q in L], .09, CUIVRE, 7); tube([(-.95, ys, .11), (.95, ys, .11)], .05, C['a'], 6)
        for q, w in list(zip(L, cote))[::3]: poutre(q - w * .26 - V((0, 0, .10)), q + w * .26 - V((0, 0, .10)), .08, .05, 'ivoire', 0); poutre(q - V((0, 0, .08)), V((q.x, q.y, max(q.z - .26, .02))), .06, .06, 'or_', 0)
    base = (.95, 1.30, 1.50, 1.65, 1.80)[n - 1]; Ht = H + (1.4, 1.5, 1.5, 1.4, .9)[n - 1]; ray = lambda z: base * (1 - .30 * min(1, z / Ht))
    with part('Tour'):
        cyl((0, cy, 0), base * 1.35, .22, 'ardoise', 24); cyl((0, cy, .2), base * 1.16, .22, CUIVRE if n > 2 else C['bo'], 24)
        if n == 1:
            for i in range(4):
                a = R(45 + 90 * i); poutre((base * math.cos(a), cy + base * math.sin(a), .2), (.22 * math.cos(a), cy + .22 * math.sin(a), Ht), .15, .15, C['bs'])
            for j in range(1, 5):
                h = Ht * j / 5; e = base + (.22 - base) * j / 5; Q = [(e * math.cos(R(45 + 90 * i)), cy + e * math.sin(R(45 + 90 * i)), h) for i in range(4)]; [poutre(a, b, .09, .10, C['bo'], 0) for a, b in zip(Q, Q[1:] + Q[:1])]
        else:
            nb = 5 + n; m1, m2 = ('ivoire', C['a']) if n == 2 else ('ivoire', CUIVRE) if n == 3 else ('creme', C['b']) if n == 4 else ('ivoire', C['b'])
            for i in range(nb): a, b = .4 + (Ht - .4) * i / nb, .4 + (Ht - .4) * (i + 1) / nb; cyl((0, cy, a), ray(a), b - a, m1 if i % 2 == 0 else m2, 20, ray(b))
            for i in range(nb):
                h = .4 + (Ht - .4) * (i + .5) / nb; t = R(-90 + 38 * ((i % 3) - 1)); box((ray(h) * math.cos(t), cy + ray(h) * math.sin(t), h), (.10, .44, .62), 'lueur' if n > 3 else 'vitre', rot=(0, 0, math.degrees(t)), b=.03) if i % 2 == 0 else None
    with part('Sommet'):
        if n == 1: cyl((0, cy, Ht), .5, .16, C['bo'], 14); fanion(0, cy, Ht + .1, C['a'])
        elif n == 2: cyl((0, cy, Ht - .05), .88, .62, 'ivoire', 14); chapiteau(0, cy, 1.35, Ht, 1.3, C['a'], n=12, bord=.25); fanion(0, cy, Ht + 1.3, C['b'])
        elif n == 3: cyl((0, cy, Ht), 1.25, .18, 'or_', 20); boule((0, cy, Ht + .15), 1.02, CUIVRE, 20, 8, (1, 1, .95), True); cyl((0, cy, Ht + 1.05), .06, 1.0, 'or_', 8); boule((0, cy, Ht + 2.1), .16, 'or_', 9, 6)
        else:
            cyl((0, cy, Ht), 1.45, .18, 'or_', 22); garde([(1.38 * math.cos(TAU * i / 12), cy + 1.38 * math.sin(TAU * i / 12), Ht + .18) for i in range(13)], .55, 'or_', 'ivoire'); cyl((0, cy, Ht + .18), .78, 1.05, 'lueur', 16)
            [cyl((.80 * math.cos(TAU * i / 8), cy + .80 * math.sin(TAU * i / 8), Ht + .18), .05, 1.05, CUIVRE, 6) for i in range(8)]; cyl((0, cy, Ht + 1.22), 1.05, .12, CUIVRE, 20); cyl((0, cy, Ht + 1.34), .98, .9 if n == 4 else 1.7, C['toit'], 20, .05); boule((0, cy, Ht + (2.3 if n == 4 else 3.1)), .14, 'or_', 9, 6)
    if n >= 2:      # le nuage que la tour souffle à son sommet
        with mobile('couronne', 'toupie', (0, cy, 0), .10):
            rc, zc = ((1.30, 1.40, 1.35, 1.40)[n - 2], Ht + (.80, 1.05, 1.55, 2.0)[n - 2])
            for i in range(n): a = TAU * i / n; nuee(rc * math.cos(a), cy + rc * math.sin(a), zc + .2 * (i % 2), (.46, .60, .72, .82)[n - 2], i, nb=5, fin=9)
    # appuis : consoles depuis la tour pour la montée, mâts inclinés pour la descente
    d1 = d2 = 0; m = len(L) // 2
    with part('Consoles'):
        for i in range(1, m):
            d1 += (L[i] - L[i - 1]).length; q = L[i]; e = V((q.x, q.y - cy, 0)); rr = e.length
            if d1 > 1.9 and rr < r1 + .25 and q.z > .9: d1 = 0; e.normalize(); h = max(.5, q.z - .8); poutre(V((0, cy, h)) + e * ray(h) * .85, q - V((0, 0, .26)), .10, .12, CUIVRE, 0)
    with part('Mâts'):
        for j in range(8):
            a = R(22.5 + 45 * j)
            if abs((math.degrees(a) % 360) - 270) < 40: continue
            e = V((math.cos(a), math.sin(a), 0)); Q = [q for q in L[m:] if q.z > .9 and (V((q.x, q.y - cy, 0)).normalized() - e).length < .09]
            if not Q: continue
            haut = max(Q, key=lambda q: q.z); rh = V((haut.x, haut.y - cy, 0)).length + .62; pied = V((0, cy, 0)) + e * (r2 + .85); tete = V((0, cy, haut.z + .1)) + e * rh; poutre(pied, tete, .17, .17, 'ivoire' if j % 2 else C['b']); cyl((pied.x, pied.y, 0), .3, .14, 'ardoise', 10); boule(tete, .15, 'or_', 8, 5)
            vus = []
            for q in sorted(Q, key=lambda q: -q.z):
                if all(abs(q.z - v) > .8 for v in vus): vus.append(q.z); t = (q.z - .24) / tete.z; poutre(pied.lerp(tete, t), q - V((0, 0, .25)), .09, .10, CUIVRE, 0)
    # au sol : une mer de nuages dans une margelle, comme si la tour en sortait
    with part('Margelle'):
        ri = r1 - .75
        for i in range(5 + 2 * n): a = TAU * i / (5 + 2 * n); nuee((ri + .1) * math.cos(a), cy + (ri + .1) * math.sin(a), .16, .46 + .10 * (i % 2), i, nb=5, plat=.4, fin=8)
        if n >= 3: [nuee((r2 - 1.5) * math.cos(R(t)), cy + (r2 - 1.5) * math.sin(R(t)), .12, .62, t, nb=5, plat=.4, fin=8) for t in (20, 62, 105, 150)]
    q0, q1 = ys - .66, F + .35; w = (3.6, 4.2, 5.4, 6.0, 6.4)[n - 1]; w = max(w, l / 4 + .7)
    with part('Quai'):
        for sg in (-1, 1): bloc(sg * .9 - .24, sg * .9 + .24, q0 - .08, q0 + .16, 0, .21, C['bs'], b=0)     # marche d'embarquement
        terrasse(-w, w, q1, q0, .17, m=C['bo'], m2=C['bm'], bord=C['bs']); garde([(-.55, q0 - .12, .17), (.55, q0 - .12, .17)], .8, C['bs'], 'ivoire')
    ym = max(q1 + .45, q0 - .62)
    for i in range(k): place([tuple(q) for q in L], [(-l / 4, ym, .17), (-.9, ym, .17), (-.9, q0 - .16, .17), (-.9, q0 + .02, .21)], [(.9, q0 + .02, .21), (.9, q0 - .16, .17), (.9, ym, .17), (l / 4, ym, .17)], lane=0, pose='pilote', mode='piste', prop='nuee')
    employe(0, ym, .17)
    if n >= 3:
        for sg in (-1, 1): poteaux([(sg * (w - .2), q0 - .15)], 0, 3.0, C['bs'], .13); chapiteau(sg * (w - .2), q0 - .15, .62, 2.95, .6, C['a'], n=8, bord=.18)
        if n == 3: guirlande((-w + .2, q0 - .15, 2.95), (w - .2, q0 - .15, 2.95), .5, 17, True)
        else: [guirlande((sg * (w - .2), q0 - .15, 2.95), (sg * 2.1, q0 - .05, 2.8), .3, 7) for sg in (-1, 1)]      # d'un mât à l'enseigne : jamais au travers des lettres
    if n == 5:
        with part('Lumières'): [boule(q + w_ * .34 * sg - V((0, 0, .02)), .085, 'lueur', 6, 4) for q, w_ in list(zip(L, cote))[::4] for sg in (-1, 1) if q.z > .42]
    if n >= 4: enseigne("TOUR D'ENVOL", 4.0, .6, C['nuit'], lum=True, at=(0, q0 - .2, 2.5 if n == 5 else 2.4)); poteaux([(-2.1, q0 - .05), (2.1, q0 - .05)], 0, 2.85, 'ivoire', .13)
    verdure([(-l / 2 + .7, F + 1.0, .7), (l / 2 - .7, F + 1.0, .7), (-l / 2 + .9, p / 2 - 1.0, 2.8), (l / 2 - .9, p / 2 - 1.0, 3.2)][:n + 1], n)
