"""Attraction vedette sur mesure : montagnes russes. À copier dans Fabrique/modeles/ du jeu, puis `"decor3d": "montagnes-russes"`,
`"mode": "circuit"`, `"monture": "wagon"`, emprise conseillée 21 × 16, hauteur 11.

Ce fichier sert aussi d'exemple : un parcours unique (`voie`) donne à la fois les rails, la charpente et le trajet des visiteurs,
donc rien ne peut se désaligner. Chaque niveau ajoute une chose qu'on voit de loin."""
from gabarits import *


def _voie(n):
    F, l, p = s.F, s.l, s.p
    f = (.70, .78, .86, .93, 1)[n - 1]; H = min((3.4, 4.6, 6.0, 7.4, 8.8)[n - 1], s.h - 1.6); z0 = .30
    a, ys = (l / 2 - 1.0) * f, F + 3.0; yb = ys + (p / 2 - 1.6 - ys) * f; ym = (ys + yb) / 2
    P = [(-1.9, ys, z0), (-a + 2.2, ys, z0), (-a + .35, ys + .75, z0 + .15), (-a, ys + 2.6, z0 + .2 * H), (-a, ym + .6, .66 * H), (-a + .1, yb - 1.7, .97 * H), (-a + 1.7, yb - .1, H),
         (-a * .42, yb, .52 * H), (0, yb, .34 * H + .4), (a * .42, yb, .62 * H), (a - 1.7, yb - .1, .70 * H), (a - .1, yb - 1.7, .60 * H)]
    if n < 3:
        P += [(a, ym, .30 * H + .2)]
    else:      # une boucle intérieure passe sous la grande descente
        P += [(a - .3, ym + .2, .42 * H), (a - 2.4, ym - .9, .36 * H), (a * .25, ym - .6, .46 * H), (-a * .28, ym - .2, .50 * H), (-a * .34, ym + 1.5, .44 * H), (0, yb - 2.9, .32 * H), (a * .45, yb - 2.9, .22 * H + .3), (a - 1.9, ym + .4, .16 * H + .3)]
    P += [(a, ys + 2.4, z0 + .35), (a - .35, ys + .75, z0 + .05), (a - 2.2, ys, z0), (1.9, ys, z0)]
    return [V(q) for q in crv(P, len(P) * 7)], ys, a, yb, H


def _rails(L):
    """deux rails, une poutre centrale et des traverses, tous tirés de la même ligne"""
    C = s.C; cote = []
    for i, q in enumerate(L):
        t = L[min(i + 1, len(L) - 1)] - L[max(i - 1, 0)]; cote.append(V((t.y, -t.x, 0)).normalized())
    for sg in (-1, 1):
        tube([q + w * .36 * sg + V((0, 0, .02)) for q, w in zip(L, cote)], .055, C['a'], 6)
    tube([q - V((0, 0, .2)) for q in L], .085, C['b'], 6)
    for q, w in list(zip(L, cote))[::2]:
        poutre(q - w * .4 - V((0, 0, .07)), q + w * .4 - V((0, 0, .07)), .1, .06, 'ivoire', 0)
    return cote


def _charpente(L, cote, m, libre):
    """des chevalets à croisillons sous les parties hautes, jamais au travers d'une autre voie"""
    d = 9
    for i, (q, w) in enumerate(zip(L, cote)):
        d += (q - L[i - 1]).length if i else 0
        if q.z < 1.0 or d < 1.75: continue
        A, B = q - w * .95, q + w * .95
        if not all(libre(x, y, q.z) for x, y in ((A.x, A.y), (B.x, B.y))): continue
        d = 0; h = q.z - .22; a, b = q - w * .4, q + w * .4
        for bas, haut in ((A, a), (B, b)):
            poutre((bas.x, bas.y, 0), (haut.x, haut.y, h), .13, .13, m, 0); cyl((bas.x, bas.y, 0), .2, .1, 'beton2', 8)
        nb = max(1, round(h / 1.7))
        for k in range(nb):
            u, v = k / nb, (k + 1) / nb; pt = lambda S, T, t: (S.x + (T.x - S.x) * t, S.y + (T.y - S.y) * t, h * t)
            poutre(pt(A, a, u), pt(B, b, v), .06, .06, m, 0); poutre(pt(A, a, v), pt(B, b, v), .08, .08, m, 0)


@gabarit('montagnes-russes')
def montagnes_russes(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    L, ys, a, yb, H = _voie(n)
    aplat(decale(arrondi(rect(-a - .8, a + .8, ys - .9, yb + .8), 1.6, 5), 0), .05, C['herbe'] if n < 4 else 'gazon2')
    with part('Rails'): cote = _rails(L); _rails([V((x, ys, .30)) for x in (1.9, 1.2, .5, -.2, -.9, -1.9)])

    def libre(x, y, z):      # pas de poteau sur une voie plus basse ni sur le quai
        return y > ys + .9 and all((q.x - x) ** 2 + (q.y - y) ** 2 > .9 or q.z > z - .6 for q in L)
    with part('Charpente'): _charpente(L, cote, 'ivoire' if n > 1 else C['bo'], libre)

    # le quai : on monte à gauche, on descend à droite, comme partout dans le parc
    q0, q1 = ys - .62, F + .55
    with part('Quai'):
        terrasse(-4.3, 4.3, q1, q0, .17, m=C['bo'], m2=C['bm'], bord=C['bs']); garde([(-1.0, q0 - .35, .17), (1.0, q0 - .35, .17)], .8, C['bs'], 'ivoire')
    for i in range(k):
        place([tuple(q) for q in L], [(-l / 4, q0 - .75, .17), (-1.9, q0 - .5, .17)], [(1.9, q0 - .5, .17), (l / 4, q0 - .75, .17)], lane=0, pose='pilote', mode='piste', prop='wagon')
    employe(0, q0 - .8, .17)
    if n >= 2:          # la gare se couvre
        with part('Gare'):
            poteaux([(-3.9, q1 + .2), (3.9, q1 + .2), (-3.9, ys + 1.0), (3.9, ys + 1.0)], 0, 3.0, C['bs'], .13); toile(-4.2, 4.2, q1 - .1, ys + 1.2, 2.95, 3.5, C['a'])
            enseigne(s.i['titre'].upper()[:20], 4.6, .62, C['nuit'], lum=n > 3, at=(0, q1 - .16, 3.42))
    if n >= 3:          # la voie traverse un rocher au point bas
        with part('Rocher'):
            z = .34 * H + .4      # hauteur de la voie ; deux piles de part et d'autre, un linteau posé dessus, passager compris
            for y, e, sd in ((yb - 1.5, .7, 3), (yb + 1.25, .6, 5)): rocher((0, y, 0), 1.5, e, z + 2.5, seed=sd, dessus=C['herbe'])
            rocher((0, yb - .1, z + 1.85), 1.75, 1.9, 1.0, seed=8, dessus=C['herbe'])
    if n >= 4:          # tours pavoisées aux deux sommets
        for x, y, z in ((-a + 1.7, yb - .1, H), (a - 1.7, yb - .1, .70 * H)):
            with part('Portique'):
                for sg in (-1, 1): poutre((x, y + sg * .85, z - .2), (x, y + sg * .85, z + 1.75), .13, .13, C['c'], 0)
                poutre((x, y - .95, z + 1.75), (x, y + .95, z + 1.75), .18, .22, C['a'], 0); fanion(x, y - .85, z + 1.85, C['b']); fanion(x, y + .85, z + 1.85, C['a'])
    if n == 5:          # la nuit tombe sur une voie illuminée
        with part('Lumières'):
            for q, w in list(zip(L, cote))[::3]:
                for sg in (-1, 1): boule(q + w * .5 * sg + V((0, 0, .02)), .1, 'lueur', 6, 4)
            for sg in (-1, 1): guirlande((sg * 4.1, q1 + .1, 3.0), (sg * (l / 2 - .5), F + .7, 2.5), .4, 11, True); poteaux([(sg * (l / 2 - .5), F + .7)], 0, 2.6, C['bs'], .1)
    ym = (ys + yb) / 2
    if n < 3: verdure([(-1.8, ym + .4, 2.8), (1.9, ym - .3, 1.2), (.4, ym + 1.6, .7)], n)      # le cœur attend la boucle du niveau 3
    verdure([(-l / 2 + .6, F + .8, .7), (l / 2 - .6, F + .8, .7), (-l / 2 + .7, F + 2.0, 1.2), (l / 2 - .7, F + 2.0, 1.2)][:n], n)
