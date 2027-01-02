"""Matière commune de l'Usine à Nuages : le nuage lui-même, la tuyauterie de cuivre, le décor de lisière,
la nacelle de la Tour d'envol et le dirigeable de l'événement. Les quatre machines importent ce fichier."""
import communs
from gabarits import *

CUIVRE, CUIVRE2 = 'ocre2', 'ocre4'


def nuee(x, y, z, r, seed=0, m='nuage', m2='vitre2', nb=6, plat=.62, fin=10):
    """nuage rond : un coeur, une couronne de bourrelets, un dessous plus bleu"""
    a = random.Random(seed + 11)
    boule((x, y, z + r * .16), r * .74, m, fin + 2, 7, (1, .9, .82))
    for i in range(nb):
        t = TAU * i / nb + a.uniform(-.2, .2); q = r * a.uniform(.40, .52)
        boule((x + r * .62 * math.cos(t), y + r * .56 * math.sin(t), z - r * .10 + a.uniform(-.05, .10) * r), q, m, fin, 6, (1, 1, .84))
    boule((x, y, z - r * .20), r * .80, m2, fin + 2, 6, (1.08, .98, plat * .55))


def cumul(r, h, seed=0, etages=1):
    """nuage posé au sol, bord large et tête ronde ; tient lieu d'arbre sur la mer de nuages"""
    a = random.Random(seed)
    for e in range(etages):
        k = 1 - .30 * e; z = h * e / max(1, etages) * .82; nb = 5 - e
        for i in range(nb):
            t = TAU * i / nb + a.uniform(-.25, .25) + e; q = r * k * a.uniform(.44, .54)
            boule((r * k * .56 * math.cos(t), r * k * .52 * math.sin(t), z + q * .62), q, 'nuage' if (i + e) % 3 else 'neige', 9, 5, (1, 1, .88))
        boule((0, 0, z + r * k * .62), r * k * .66, 'nuage', 10, 6, (1, 1, 1.02))


def tuyau(L, r=.11, m=CUIVRE, brides=True):
    """conduite de cuivre à coudes doux, avec une bride claire à chaque bout"""
    L = [V(q) for q in L]; P = [L[0]]
    for a, b, c in zip(L, L[1:], L[2:]):
        u, w = (a - b), (c - b); d = min(.38, u.length * .45, w.length * .45); u, w = b + u.normalized() * d, b + w.normalized() * d
        P += [u.lerp(b, 0).lerp(b.lerp(w, 0), 0), (u + b * 2 + w) / 4, w]
    P.append(L[-1]); tube(P, r, m, 9)
    if brides:
        for a, b in ((P[0], P[1]), (P[-1], P[-2])):
            t = (b - a).normalized(); tube([a, a + t * .10], r * 1.55, 'or_', 10)


def cadran(x, y, z, r=.32):
    """manomètre tourné vers la caméra"""
    tube([(x, y, z), (x, y - .10, z)], r, 'or_', 18); tube([(x, y - .09, z), (x, y - .125, z)], r * .82, 'ivoire', 18)
    poutre((x, y - .14, z), (x + r * .42, y - .14, z + r * .45), .05, .03, 'corail', 0); boule((x, y - .13, z), r * .16, 'nuit', 8, 5)


def cheminee(x, y, z0, z1, r=.42, m=CUIVRE, coiffe='or_'):
    loft([(z0, r * 1.18, r * 1.18, 0), (z0 + .35, r, r, 0), (z1 - .45, r * .86, r * .86, 0), (z1 - .22, r * 1.2, r * 1.2, 0), (z1, r * 1.12, r * 1.12, 0)], m, 16, at=(x, y, 0))
    cyl((x, y, z1 - .30), r * 1.26, .16, coiffe, 16); cyl((x, y, z1 - .01), r * .86, .03, 'nuit', 16)
    for k in (.35, .68): cyl((x, y, z0 + (z1 - z0) * k), r * 1.02, .10, coiffe, 16)


# ---------------------------------------------------------------- décor
def manche_a_air():
    cyl((0, 0, 0), .16, .12, 'beton2', 10); cyl((0, 0, 0), .05, 3.5, 'ivoire', 8); boule((0, 0, 3.54), .09, 'or_', 8, 5)
    for i in range(5):
        a, b = .06 + .3 * i, .06 + .3 * (i + 1); r = lambda x: .26 - .10 * x
        tube([(a, 0, 3.3 - .16 * a), (b, 0, 3.3 - .16 * b)], [r(a), r(b)], 'ivoire' if i % 2 else 'corail', 10)


def bonbonne():
    """réserve de vapeur sur son chariot"""
    box((0, 0, .24), (1.5, .84, .12), 'clair', b=.03)
    for x in (-.5, .5):
        for y in (-.44, .44): tube([(x, y - .05, .19), (x, y + .05, .19)], .19, 'nuit', 12)
    tube([(-.62, 0, .72), (-.52, 0, .72), (.52, 0, .72), (.62, 0, .72)], [.22, .42, .42, .22], CUIVRE, 14)
    for x in (-.32, .32): tube([(x - .04, 0, .72), (x + .04, 0, .72)], .44, 'or_', 14)
    cyl((0, 0, 1.1), .08, .26, 'or_', 8); cyl((0, 0, 1.34), .2, .05, 'corail', 12)


def arbre_rose(h=3.4, seed=0):
    """le feuillage d'aurore du plateau, dans le parc comme autour : tronc clair, houppes à facettes, jamais deux pareilles"""
    a = random.Random(seed + 31); cyl((0, 0, 0), .15, h * .52, 'ardoise', 7, .09)
    for dx, dy, z, r, m in ((0, 0, .80, .36, 'rose'), (-.26, .05, .62, .27, 'rose'), (.27, -.04, .60, .29, 'rose'), (.06, -.24, .52, .23, 'corail'), (.05, .25, .68, .25, 'rose')):
        boule((dx * h + a.uniform(-.08, .08), dy * h, z * h), r * h * a.uniform(.84, 1.0), m, 7, 4, (1, 1, .86))


communs.COMMUNS.update({
    'arbre-rose': lambda: arbre_rose(3.5, 0), 'arbre-rose-bas': lambda: arbre_rose(2.5, 5),
    'cumulus': lambda: cumul(1.42, 1.7, 1), 'cumulus-haut': lambda: cumul(1.45, 2.6, 4, 2), 'cumulus-bas': lambda: cumul(.66, .6, 7),
    'manche-a-air': manche_a_air, 'bonbonne': bonbonne})


# ---------------------------------------------------------------- la nacelle qui porte un visiteur (assise à 0,55 m, regard vers -Y)
def nacelle(m='corail'):
    for i in range(8):
        t = TAU * (i + .5) / 8; boule((.46 * math.cos(t), .06 + .66 * math.sin(t), .30), .30 if i % 2 else .34, 'nuage', 10, 6, (1, 1, .82))
    boule((0, .05, .24), .56, 'vitre2', 12, 6, (.95, 1.3, .42)); prisme(arrondi(rect(-.30, .30, -.32, .46), .14, 3), .34, .50, m, b=.03)
    box((0, .50, .74), (.56, .12, .50), m, rot=(-10, 0, 0), b=.04); tube([(-.26, -.36, .74), (.26, -.36, .74)], .04, 'or_', 7)
    for x in (-.26, .26): tube([(x, -.34, .42), (x, -.36, .74)], .03, 'or_', 6)


MONTURES['nuee'] = nacelle


# ---------------------------------------------------------------- l'événement : un dirigeable vient chercher la rosée
def dirigeable():
    Y = [-2.62, -2.35, -1.75, -.95, 0, .95, 1.75, 2.35, 2.68]; Q = [.10, .40, .66, .79, .83, .80, .68, .42, .05]; z = 2.46
    for i in range(8):
        tube([(0, Y[i], z), (0, Y[i + 1], z)], [Q[i], Q[i + 1]], 'ivoire' if i % 2 else 'corail', 20)
    tube([(0, -1.72, z - .02), (0, -1.55, z - .02)], .74, 'or_', 20); tube([(0, 1.55, z - .02), (0, 1.72, z - .02)], .75, 'or_', 20)
    for a in (90, 210, 330):      # empennage
        c, q = math.cos(R(a)), math.sin(R(a)); P = [(.30, -2.45), (.80, -2.78), (.80, -2.20), (.55, -1.75)]
        emit([(r * c + e * q * .035, y, z + r * q - e * c * .035) for e in (-1, 1) for r, y in P], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], 'cobalt', detail=0)
    prisme(arrondi(rect(-.46, .46, -1.15, 1.25), .3, 4), .46, 1.02, 'clair', b=.04); prisme(arrondi(rect(-.50, .50, -1.2, 1.3), .32, 4), .98, 1.09, CUIVRE, b=.02)
    box((0, .62, 1.30), (.74, 1.0, .46), 'vitre', b=.08); box((0, .62, 1.55), (.84, 1.12, .09), 'corail', b=.03)
    for x in (-.40, .40):
        for y in (-1.0, 1.05): tube([(x, y, 1.05), (x * 1.25, y * 1.05, 1.92)], .025, 'corde', 5)
        tube([(x, -1.0, .06), (x, 1.15, .06), (x, 1.38, .2)], .05, 'or_', 7)
        for y in (-.7, .8): cyl((x, y, .06), .035, .42, 'or_', 6)
    for y, c in ((-.85, 'cobalt'), (-.42, 'rose')): cyl((0, y, 1.04), .22, .44, c, 12); cyl((0, y, 1.46), .24, .06, 'ivoire', 12)
    tube([(0, -1.18, .78), (0, -1.42, .78)], .08, 'nuit', 8)
    for a in (0, 90): box((0, -1.44, .78), (.86, .04, .13), 'or_', rot=(0, a + 20, 0), b=0)
    boule((0, 1.34, .82), .09, 'lueur', 8, 5)


communs.ESCALES['dirigeable'] = dirigeable
