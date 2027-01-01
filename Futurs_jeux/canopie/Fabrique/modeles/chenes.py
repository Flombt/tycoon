"""Sous-bois du Parcours des Chênes : des arbres et des rochers autour des passerelles.

Le tracé, les places et la structure restent ceux du gabarit commun. Ce fichier ajoute
seulement le décor, placé à distance du tablier et jamais devant les visiteurs.
"""
import math
import random

import attractions
import gabarits as G
from gabarits import crv, gabarit, part, s
from traces import points

BASE = attractions.parcours


@gabarit('parcours-personnalise')
def parcours_des_chenes(n):
    BASE(n)
    ligne = [tuple(q) for q in crv(points(s.i, n), 72)]
    l, p = s.l, s.p
    r = random.Random(41)
    cases = [(x + r.uniform(-.25, .25), y + r.uniform(-.25, .25), r.random(), r.randrange(40))
             for x in (-l / 2 + .5 + .6 * i for i in range(int((l - 1) / .6) + 1))
             for y in (-p / 2 + 1.5 + .6 * j for j in range(int((p - 2) / .6) + 1))]

    def ecart(x, y):
        return min(math.hypot(x - a, y - b) for a, b, _ in ligne)

    def masque(x, y, rayon, h):
        # La caméra regarde depuis la façade : rien de haut devant le tablier.
        return any(abs(a - x) < rayon + .7 and 0 < b - y < h for a, b, _ in ligne)

    pris = []

    def libre(x, y, rayon):
        return (ecart(x, y) > rayon + .95 and abs(x) + rayon < l / 2 - .05 and y + rayon < p / 2 - .05
                and all(math.hypot(x - a, y - b) > rayon + q for a, b, q in pris))

    with part('Chênes'):
        poses = 0
        for h in (4.4, 3.8, 3.3, 2.9, 2.5, 2.1):
            for x, y, t, g in sorted(cases, key=lambda c: -c[1]):
                if poses < 3 + n and libre(x, y, .40 * h) and not masque(x, y, .40 * h, h):
                    G.feuillu(h, g % 4, at=(x, y, 0), yaw=g * 47 % 360)
                    pris.append((x, y, .34 * h))
                    poses += 1
    with part('Sous-bois'):
        quota = 12 + 2 * n
        for x, y, t, g in sorted(cases, key=lambda c: c[2]):
            if quota <= 0:
                break
            if t < .22 and libre(x, y, .55):
                G.rocher((x, y, 0), .46, .38, .40, seed=g)
                pris.append((x, y, .55))
            elif t < .55 and libre(x, y, .46):
                G.buisson(.34, g % 3, ('rose', 'citron', None)[g % 3], at=(x, y, 0))
                pris.append((x, y, .50))
            elif t < .72 and libre(x, y, .36):
                G.souche(.26, .34, at=(x, y, 0))
                pris.append((x, y, .45))
            elif libre(x, y, .30):
                G.herbes(g % 4, ('citron', None, 'ivoire')[g % 3], at=(x, y, 0), s=1.3)
                pris.append((x, y, .32))
            else:
                continue
            quota -= 1
