"""Les modèles de la bibliothèque. Identifiant stable -> (famille, strate, fonction).

Strates : arbre, rocher, buisson, sol. Ajouter un modèle : une fonction décorée par @modele, puis relancer batir.py.
Une espèce existe toujours en trois variantes au moins : un sujet adulte, un sujet de silhouette nettement différente
et un jeune. Le placement change ensuite la taille, l'orientation et la nuance de chaque plante."""
import math

from formes import HAUT, JOUR, TAU, V

MODELES = {}


def modele(ident, famille, strate, graine):
    def d(f):
        MODELES[ident] = (famille, strate, graine, f)
        return f
    return d


# ================================================================ pin parasol : large ombrelle sur un fût nu
def _ombrelle(f, c, r, haut, n=13, lobe=.46, clair=0.):
    c = V(c)
    f.houppier(c, (r[0], r[1], haut), n, lobe, bas=.02, relief=.24, creux=.10, clair=clair)
    f.houppier(c - HAUT * haut * .18, (r[0] * .80, r[1] * .80, haut * .34), 1 if f.loin else 5, .62, bas=-.2, clair=clair - .9, plein=False)
    f.feuilles(c, (r[0] * 1.02, r[1] * 1.02, haut), 18, .34, bas=.05)


@modele("pin-parasol-a", "pin parasol", "arbre", 11)
def _(f):
    L = [(0, 0, 0), (.16, .05, 1.7), (.02, .12, 3.2), (.16, .1, 4.0)]
    f.tronc(L, [.27, .20, .17, .15], cotes=7, pied=1.5)
    for x, y, z in ((1.7, .3, 4.75), (.5, 1.5, 4.8), (-1.5, .8, 4.7), (-1.2, -.9, 4.65), (.8, -1.4, 4.65)):
        f.branche(V(L[-1]) - HAUT * .5, (x, y, z), .11, .04, .10)
    _ombrelle(f, (.05, .05, 4.85), (2.95, 2.65), 1.35, 15)


@modele("pin-parasol-b", "pin parasol", "arbre", 12)
def _(f):          # couché par le vent, deux étages décalés
    L = [(0, 0, 0), (.35, .0, 1.4), (.95, .1, 2.5), (1.65, .15, 3.2)]
    f.tronc(L, [.27, .21, .17, .12], cotes=7, pied=1.5)
    f.branche((.75, .1, 2.1), (-.75, .4, 3.05), .11, .05, .08)
    f.branche((1.6, .15, 3.1), (3.2, -.25, 3.6), .10, .04, .06)
    f.branche((1.3, .1, 2.9), (1.4, 1.1, 3.6), .08, .04, .08)
    _ombrelle(f, (2.05, .05, 3.65), (2.15, 1.75), 1.05, 11)
    _ombrelle(f, (-.75, .45, 3.05), (1.25, 1.1), .72, 6, .52, .1)


@modele("pin-parasol-c", "pin parasol", "arbre", 13)
def _(f):          # jeune sujet, couronne encore ronde
    f.tronc([(0, 0, 0), (-.06, .04, .9), (.05, 0, 1.7)], [.17, .13, .10], pied=1.45)
    f.houppier((.03, 0, 2.35), (1.30, 1.18, .92), 9, .52, bas=-.25, relief=.22, creux=.1)
    f.feuilles((.03, 0, 2.35), (1.32, 1.2, .92), 12, .28)


@modele("pin-parasol-d", "pin parasol", "arbre", 14)
def _(f):          # vieux pin à deux têtes
    f.tronc([(0, 0, 0), (.0, .05, 1.2), (.1, .05, 1.9)], [.30, .24, .20], cotes=7, pied=1.5)
    f.tronc([(.05, .05, 1.7), (.85, .15, 3.0), (1.25, .1, 3.9)], [.17, .13, .10])
    f.tronc([(.05, .05, 1.7), (-.65, .1, 3.3), (-.85, .2, 4.7)], [.17, .12, .09])
    _ombrelle(f, (1.55, .05, 4.15), (1.75, 1.5), .95, 9)
    _ombrelle(f, (-.95, .2, 5.05), (1.95, 1.7), 1.05, 10)


# ================================================================ pin en nuages : fût haut, plateaux de feuillage étagés
def _nuages(f, L, R, plateaux, role="feuillage2"):
    f.tronc(L, R, cotes=7, pied=1.45)
    for (x, y, z), (rx, ry, rz), n in plateaux:
        k = min(len(L) - 1, next((i for i, p in enumerate(L) if p[2] > z - .1), len(L) - 1))
        a = V(L[k - 1]).lerp(V(L[k]), max(0, min(1, (z - .45 - L[k - 1][2]) / max(.1, L[k][2] - L[k - 1][2]))))
        if (V((x, y, z)) - a).length > .7:
            f.branche(a, (x * .85, y * .85, z - rz * .4), .09, .04, .05)
        f.houppier((x, y, z), (rx, ry, rz), n, .54, role, bas=-.12, relief=.22, creux=.1, plein=False)
        f.feuilles((x, y, z), (rx, ry, rz), n, .26, role)


@modele("pin-a", "pin en nuages", "arbre", 15)
def _(f):
    _nuages(f, [(0, 0, 0), (.12, 0, 1.6), (-.05, .1, 3.2), (.12, .05, 4.7), (.05, 0, 5.8)], [.24, .19, .15, .11, .06],
            (((.05, 0, 5.95), (1.05, .95, .72), 7), ((1.05, .25, 4.75), (1.0, .85, .52), 6), ((-1.0, .4, 4.15), (1.05, .9, .52), 6), ((.35, -.95, 3.75), (.95, .8, .48), 5)))


@modele("pin-b", "pin en nuages", "arbre", 16)
def _(f):          # penché, un plateau isolé
    _nuages(f, [(0, 0, 0), (-.3, .05, 1.4), (-.45, .1, 2.6), (.0, .1, 3.7), (.3, .1, 4.5)], [.22, .18, .15, .11, .06],
            (((.4, .1, 4.65), (1.15, 1.0, .66), 7), ((-1.35, .2, 3.05), (1.05, .85, .5), 6), ((1.0, -.6, 3.55), (.85, .75, .44), 5)))


@modele("pin-c", "pin en nuages", "arbre", 17)
def _(f):          # jeune
    _nuages(f, [(0, 0, 0), (.05, 0, 1.1), (0, .05, 2.3)], [.15, .12, .06],
            (((0, .05, 2.6), (.85, .8, .72), 6), ((.4, -.3, 1.75), (.75, .65, .42), 4)))


# ================================================================ palmiers
def _couronne(f, c, n, L, haut=.34, bas=.10, tombe=.5, large=.36):
    dec = f.r.random() * 6
    for i in range(n):
        a = dec + TAU * i / n + f.r.uniform(-.16, .16)
        h = i % 2
        f.palme(c, a, L * f.r.uniform(.9, 1.1), haut if h else bas, tombe * (.85 if h else 1.12), large, ton=2 if h else 1)
    if not f.loin:         # les noix, ou les régimes, sous la tête
        for i in range(4):
            a = dec + i * 1.7
            f.masse(V(c) + V((math.cos(a) * .17, math.sin(a) * .17, -.14)), (.12, .12, .14), "bois_mort", .1, 1, 0, 1)


def _stipe(f, L, R, n, pied=1.5):
    f.tronc(L, R, cotes=7, pied=pied)
    if not f.loin:
        f.marques(L, R, n, "marque")


@modele("palmier-a", "palmier", "arbre", 21)
def _(f):          # stipe courbé
    L = [(0, 0, 0), (.12, .02, 1.2), (.42, .05, 2.5), (.95, .1, 3.8), (1.25, .12, 4.5)]
    _stipe(f, L, [.2, .15, .13, .12, .13], 6)
    _couronne(f, L[-1], 11, 2.05)


@modele("palmier-b", "palmier", "arbre", 22)
def _(f):          # deux stipes d'une même souche
    A = [(0, .05, 0), (-.35, .15, 1.4), (-.95, .25, 2.9), (-1.35, .3, 3.9)]
    B = [(.12, -.08, 0), (.55, -.2, 1.0), (1.15, -.35, 1.9), (1.45, -.4, 2.5)]
    _stipe(f, A, [.18, .14, .12, .12], 5)
    _stipe(f, B, [.16, .13, .11, .11], 3)
    _couronne(f, A[-1], 9, 1.85)
    _couronne(f, B[-1], 8, 1.55, .4, .16)


@modele("palmier-c", "palmier", "arbre", 23)
def _(f):          # élancé, tête compacte en éventails, jupe sèche
    L = [(0, 0, 0), (.05, .03, 2.2), (-.04, .06, 4.4), (.03, .04, 6.3)]
    _stipe(f, L, [.23, .15, .13, .13], 5, 1.6)
    c = V(L[-1])
    for i in range(6):
        f.eventail(c - HAUT * .12, .4 + TAU * i / 6, .95, -1.1, .55, "bois_mort", 1)
    for n, dec, long, pente, ton in ((8, 0, 1.45, -.15, 1), (6, .4, 1.3, .55, 2), (4, .1, 1.1, 1.35, 2)):
        for i in range(n):
            f.eventail(c + HAUT * .08, dec + TAU * i / n, long, pente, .85, ton=ton)


@modele("palmier-d", "palmier", "arbre", 24)
def _(f):          # trapu, larges palmes
    L = [(0, 0, 0), (.03, 0, .55), (.02, .03, 1.15)]
    _stipe(f, L, [.34, .31, .24], 2, 1.25)
    _couronne(f, L[-1], 12, 2.0, .55, .28, .62, .3)


# ================================================================ cyprès : colonnes de rameaux dressés, comme des flammes
def _colonne(f, base, h, r, rangs=10, tour=8, role="feuillage2", penche=0., ventre=.30):
    """rangs de rameaux montants qui se recouvrent : pied sombre, pointe claire, silhouette déchiquetée"""
    base, dec = V(base), f.r.random() * 6
    if f.loin:
        rangs, tour = 4, 5
    def axe(t):
        return base + HAUT * h * t + V((penche * t * t, 0, 0))
    def rayon(t):
        return r * (.62 + .38 * min(1, t / ventre)) if t < ventre else r * max(0, 1 - ((t - ventre) / (1 - ventre)) ** 1.45)
    pas = 1 / rangs
    for i in range(rangs):
        t = i * pas
        k_n = max(4, round(tour * (1 if t < .55 else .8 if t < .8 else .55)))
        for k in range(k_n):
            a = dec + TAU * (k + .5 * (i % 2)) / k_n + f.r.uniform(-.10, .10)
            demi = TAU / k_n * .62
            bout = min(1.0, t + pas * f.r.uniform(1.75, 2.35))
            u = V((math.cos(a), math.sin(a), 0))
            cote = [V((math.cos(a + s * demi), math.sin(a + s * demi), 0)) for s in (-1, 1)]
            q = t + pas * .85
            pied = axe(t) + u * rayon(t) * .90
            G, D = (axe(q) + c * rayon(q) * .96 for c in cote)
            pointe = axe(bout) + u * (rayon(bout) * f.r.uniform(1.10, 1.30) + .03 * r)
            for tri, bas in (([pied, D, pointe], (-.75, -.1, .95)), ([pied, pointe, G], (-.75, .95, -.1))):
                x = (tri[1] - tri[0]).cross(tri[2] - tri[0])
                if x.length < 1e-6:
                    continue
                n = x.normalized()
                f.face(tri, role, [.95 + 1.0 * n.dot(JOUR) + .55 * (t - .3) + d for d in bas])
    f.epi(axe(.90), dec, .05, h * .17, r * .17, role, 1.9)


@modele("cypres-a", "cyprès", "arbre", 31)
def _(f):
    f.tronc([(0, 0, 0), (0, 0, .7)], [.15, .13], pied=1.35)
    _colonne(f, (0, 0, .30), 6.5, .60, 14, 7)


@modele("cypres-b", "cyprès", "arbre", 32)
def _(f):          # deux colonnes de hauteurs différentes
    f.tronc([(-.25, 0, 0), (-.25, 0, .6)], [.13, .11], pied=1.3)
    f.tronc([(.60, .2, 0), (.62, .2, .5)], [.09, .08], pied=1.3)
    _colonne(f, (-.25, 0, .28), 5.2, .55, 12, 7)
    _colonne(f, (.62, .2, .22), 3.5, .42, 9, 6, penche=.1)


@modele("cypres-c", "cyprès", "arbre", 33)
def _(f):          # large à la base, tête inclinée
    f.tronc([(0, 0, 0), (0, 0, .5)], [.15, .14], pied=1.3)
    _colonne(f, (0, 0, .16), 4.5, .72, 11, 8, penche=.30, ventre=.24)


@modele("cypres-d", "cyprès", "arbre", 34)
def _(f):          # jeune
    f.tronc([(0, 0, 0), (0, 0, .4)], [.09, .08], pied=1.3)
    _colonne(f, (0, 0, .14), 2.8, .38, 8, 6)


# ================================================================ tamaris : nuages de fleurs sur des tiges basses
def _gerbe(f, tiges, taille):
    for dx, dy, h, r in tiges:
        f.tronc([(dx * .06, dy * .06, 0), (dx * .40, dy * .40, h * .50), (dx * .78, dy * .78, h * .86)], [.11, .08, .05], cotes=5, pied=1.4)
        f.houppier((dx, dy, h), (r, r * .92, r * taille), 5, .56, "feuillage3", bas=-.3, relief=.24, creux=.1, role_haut="plumet", plein=False)
        f.feuilles((dx, dy, h), (r, r * .92, r * taille), 6, .24, "plumet", .1)


@modele("tamaris-a", "tamaris", "arbre", 41)
def _(f):
    _gerbe(f, ((.95, .15, 2.15, .82), (-.9, .45, 2.0, .80), (.1, -.8, 1.8, .74), (.0, .25, 2.85, .92)), .80)


@modele("tamaris-b", "tamaris", "arbre", 42)
def _(f):          # étalé au ras du sol, incliné
    _gerbe(f, ((1.55, .2, 1.45, .84), (.7, -.6, 1.7, .74), (.55, .8, 1.8, .78), (-.4, .1, 1.6, .72)), .74)


@modele("tamaris-c", "tamaris", "arbre", 43)
def _(f):          # jeune
    _gerbe(f, ((.4, .1, 1.45, .66), (-.4, .15, 1.3, .60), (.02, -.35, 1.15, .52)), .84)


# ================================================================ olivier : tronc noueux, feuillage argenté en plusieurs nuages
def _olivier(f, troncs, nuages):
    for L, R in troncs:
        f.tronc(L, R, cotes=7, pied=1.55)
    for c, t, n in nuages:
        dep = min((V(L[-1]) for L, _ in troncs), key=lambda p: (p - V(c)).length)
        if (V(c) - dep).length > .5:
            f.branche(dep - HAUT * .08, V(c) - HAUT * t[2] * .4, .10, .04, .02)
        f.houppier(c, t, n, .52, "feuillage3", bas=-.22, relief=.26, creux=.12, plein=False)
        f.feuilles(c, t, n + 3, .24, "feuillage3")


@modele("olivier-a", "olivier", "arbre", 51)
def _(f):
    _olivier(f, [([(0, 0, 0), (.18, -.06, .5), (-.06, .1, 1.0), (.1, .05, 1.4)], [.36, .27, .25, .17])],
             (((.95, .15, 2.15), (1.05, .95, .72), 7), ((-.90, .45, 2.2), (1.0, .9, .70), 7), ((.05, -.75, 2.0), (.95, .8, .62), 6), ((.05, .25, 2.85), (1.05, .95, .70), 7)))


@modele("olivier-b", "olivier", "arbre", 52)
def _(f):          # souche fendue en deux
    _olivier(f, [([(-.14, 0, 0), (-.45, .1, .7), (-.95, .15, 1.3)], [.27, .19, .12]), ([(.17, .02, 0), (.4, -.1, .6), (.80, -.05, 1.25)], [.23, .17, .11])],
             (((-1.15, .15, 1.95), (1.15, 1.0, .74), 8), ((.95, -.05, 1.9), (1.05, .95, .70), 7), ((.0, .55, 2.3), (.90, .80, .60), 6)))


@modele("olivier-c", "olivier", "arbre", 53)
def _(f):          # très vieux, large et bas
    _olivier(f, [([(0, 0, 0), (.1, .08, .45), (-.02, .0, .95)], [.52, .42, .30])],
             (((1.35, .1, 1.75), (1.15, 1.0, .66), 7), ((-1.35, .2, 1.8), (1.15, 1.0, .68), 7), ((.0, 1.0, 2.05), (1.05, .9, .66), 6), ((.05, -.9, 1.7), (1.0, .85, .58), 6), ((.0, .1, 2.45), (1.1, 1.0, .62), 7)))


@modele("olivier-d", "olivier", "arbre", 54)
def _(f):          # jeune, en boule
    _olivier(f, [([(0, 0, 0), (.05, .02, .6), (.0, .0, 1.0)], [.14, .11, .09])], (((.0, 0, 1.5), (.88, .82, .74), 8),))


# ================================================================ épicéa et sapin
def _epicea(f, h, r, n, base=.62, pointes=8, serre=.92, jeu=.16, penche=0., maigre=(), neige=False, role="feuillage"):
    f.tronc([(0, 0, 0), (penche * .3, 0, h * .5), (penche, 0, h * .9)], [.19, .12, .03], cotes=6, pied=1.4)
    n -= f.loin and n > 4
    for i in range(n):
        t = i / (n - 1)
        z = base + (h - base) * (t ** serre) * .84
        rr = r * (1 - t) ** .86 + .24
        if i in maigre and not f.loin:
            rr *= .66
        f.jupe((penche * t * t, 0, z), rr, (h - z) * .24 + .50 + (.38 if i == n - 1 else 0), rr * .34, max(5, pointes - (t > .4) - (t > .75)), i * .7, role, jeu, t * .55 - .1,
               "mousse" if neige else None, .74 if neige else .62)


@modele("epicea-a", "épicéa", "arbre", 61)
def _(f):
    _epicea(f, 5.9, 1.70, 6)


@modele("epicea-b", "épicéa", "arbre", 62)
def _(f):          # très élancé
    _epicea(f, 7.6, 1.32, 8, .8, 7, .95)


@modele("epicea-c", "épicéa", "arbre", 63)
def _(f):          # vieux sujet, étages manquants
    _epicea(f, 5.0, 1.80, 5, 1.05, 7, 1.0, .28, .32, (1, 3))


@modele("epicea-d", "épicéa", "arbre", 64)
def _(f):          # jeune, large au sol
    _epicea(f, 2.6, 1.05, 4, .22, 7)


@modele("epicea-e", "épicéa", "arbre", 65)
def _(f):          # deux sujets soudés
    _epicea(f, 5.2, 1.35, 5, .6, 7)
    k = len(f.points)
    _epicea(f, 3.4, 1.05, 4, .4, 7)
    for p in f.points[k:]:
        p += V((1.25, .35, 0))


@modele("sapin-neige-a", "sapin enneigé", "arbre", 66)
def _(f):
    _epicea(f, 5.2, 1.75, 5, neige=True)


@modele("sapin-neige-b", "sapin enneigé", "arbre", 67)
def _(f):
    _epicea(f, 6.8, 1.42, 7, .75, 7, .95, neige=True)


@modele("sapin-neige-c", "sapin enneigé", "arbre", 68)
def _(f):
    _epicea(f, 4.3, 1.85, 4, .85, 8, 1.0, .24, .26, neige=True)


@modele("sapin-neige-d", "sapin enneigé", "arbre", 69)
def _(f):
    _epicea(f, 2.3, 1.05, 3, .25, 7, neige=True)


# ================================================================ feuillus
def _charpente(f, base, cimes, r=.13):
    for c in cimes:
        f.branche(base, c, r, .05, .04)


@modele("feuillu-a", "feuillu", "arbre", 71)
def _(f):          # chêne large
    f.tronc([(0, 0, 0), (.08, .02, .9), (.0, .06, 1.7)], [.36, .27, .23], cotes=7, pied=1.6)
    _charpente(f, (0, .05, 1.45), ((1.35, .1, 2.6), (-1.3, .4, 2.6), (.1, -1.1, 2.45)))
    f.houppier((0, .1, 3.15), (2.35, 2.15, 1.70), 15, .44, bas=-.42, relief=.24, creux=.16)
    f.feuilles((0, .1, 3.15), (2.35, 2.15, 1.70), 22, .34)


@modele("feuillu-b", "feuillu", "arbre", 72)
def _(f):          # ovale et haut
    f.tronc([(0, 0, 0), (-.05, .03, 1.2), (.04, 0, 2.2)], [.24, .18, .14], pied=1.5)
    f.houppier((.03, .03, 3.75), (1.45, 1.38, 2.10), 14, .44, bas=-.70, relief=.22, creux=.12)
    f.feuilles((.03, .03, 3.75), (1.45, 1.38, 2.10), 18, .30, bas=-.5)


@modele("feuillu-c", "feuillu", "arbre", 73)
def _(f):          # fourche basse, deux masses inégales
    f.tronc([(0, 0, 0), (.05, 0, .7)], [.28, .23], cotes=7, pied=1.5)
    f.tronc([(.05, 0, .6), (.6, .1, 1.5), (1.05, .15, 2.2)], [.18, .14, .09], cotes=6)
    f.tronc([(.02, 0, .6), (-.45, .1, 1.7), (-.65, .15, 2.9)], [.18, .14, .09], cotes=6)
    f.houppier((1.30, .05, 2.65), (1.30, 1.20, 1.0), 8, .50, "feuillage2", bas=-.4, relief=.22, creux=.12)
    f.houppier((-.80, .15, 3.60), (1.55, 1.42, 1.28), 10, .47, "feuillage2", bas=-.45, relief=.22, creux=.12)
    f.feuilles((-.80, .15, 3.60), (1.55, 1.42, 1.28), 12, .28, "feuillage2")


@modele("feuillu-d", "feuillu", "arbre", 74)
def _(f):          # jeune, en boule
    f.tronc([(0, 0, 0), (.03, 0, .75), (.0, .02, 1.3)], [.15, .12, .09], pied=1.45)
    f.houppier((0, 0, 1.95), (1.05, .98, .95), 8, .50, bas=-.45, relief=.22, creux=.12)
    f.feuilles((0, 0, 1.95), (1.05, .98, .95), 10, .24)


@modele("feuillu-e", "feuillu", "arbre", 75)
def _(f):          # grand sujet dissymétrique, trois étages
    f.tronc([(0, 0, 0), (.12, .02, 1.4), (-.04, .06, 2.8), (.1, .05, 3.7)], [.34, .26, .20, .12], cotes=7, pied=1.55)
    _charpente(f, (0, .05, 2.2), ((1.5, .1, 3.0), (-1.35, .3, 3.35)))
    f.houppier((1.45, .0, 3.35), (1.35, 1.25, .92), 7, .52, bas=-.35, relief=.22, creux=.12, plein=False)
    f.houppier((-1.30, .25, 3.75), (1.40, 1.28, .98), 7, .52, bas=-.35, relief=.22, creux=.12, plein=False)
    f.houppier((.15, .1, 4.85), (1.65, 1.50, 1.18), 10, .48, bas=-.45, relief=.22, creux=.12)
    f.feuilles((.15, .1, 4.85), (1.65, 1.50, 1.18), 12, .30)


@modele("fruitier-a", "arbre fleuri", "arbre", 76)
def _(f):          # cerisier, pommier : les touffes hautes portent la fleur
    f.tronc([(0, 0, 0), (.1, .03, .7), (-.03, .05, 1.35)], [.22, .17, .14], pied=1.5)
    _charpente(f, (0, .04, 1.2), ((.8, .1, 1.9), (-.8, .2, 1.95)), .09)
    f.houppier((0, .05, 2.35), (1.55, 1.42, 1.12), 11, .47, bas=-.38, relief=.22, creux=.12, role_haut="plumet")
    f.feuilles((0, .05, 2.35), (1.55, 1.42, 1.12), 14, .24, "plumet", .0)


@modele("fruitier-b", "arbre fleuri", "arbre", 77)
def _(f):
    f.tronc([(0, 0, 0), (.04, .02, .8)], [.16, .13], pied=1.45)
    f.houppier((.02, .02, 1.65), (1.08, 1.0, 1.02), 8, .52, bas=-.45, relief=.22, creux=.12, role_haut="plumet")


# ================================================================ bouleau
def _bouleau(f, L, R, masses):
    f.tronc(L, R, "tronc_clair", 6, 1.35)
    if not f.loin:
        f.marques(L, R, 6)
    for c, t, n in masses:
        f.houppier(c, t, n, .54, "feuillage3", bas=-.45, relief=.24, creux=.12, plein=False)
        f.feuilles(c, t, n + 2, .22, "feuillage3", -.4)


@modele("bouleau-a", "bouleau", "arbre", 81)
def _(f):
    _bouleau(f, [(0, 0, 0), (.1, 0, 1.8), (.02, .08, 3.6), (.16, .05, 5.0)], [.16, .13, .10, .04],
             (((.55, .05, 2.95), (.78, .70, .60), 5), ((-.55, .15, 3.60), (.86, .76, .68), 6), ((.18, .05, 4.70), (.88, .82, .98), 8)))


@modele("bouleau-b", "bouleau", "arbre", 82)
def _(f):          # cépée de trois
    _bouleau(f, [(-.12, 0, 0), (-.5, .05, 1.7), (-.95, .1, 3.5)], [.12, .10, .04], (((-.95, .1, 3.45), (.88, .80, .92), 7),))
    _bouleau(f, [(.1, .08, 0), (.35, .2, 2.0), (.5, .3, 4.1)], [.13, .10, .04], (((.55, .3, 4.1), (.92, .84, 1.0), 7),))
    _bouleau(f, [(.08, -.12, 0), (.55, -.45, 1.4), (1.1, -.7, 2.6)], [.10, .08, .03], (((1.2, -.72, 2.7), (.78, .70, .74), 6),))


@modele("bouleau-c", "bouleau", "arbre", 83)
def _(f):          # jeune
    _bouleau(f, [(0, 0, 0), (.05, 0, 1.2), (.0, .03, 2.5)], [.09, .07, .03], (((.02, .02, 2.25), (.66, .60, .86), 7),))


# ================================================================ rochers
@modele("dalle-a", "affleurement", "rocher", 101)
def _(f):          # bancs inclinés qui sortent du sol
    f.rocher((0, .1, .02), (2.35, 1.45, .55), .1, (-.08, .12), .26, .62, 3, .22)
    f.rocher((-.65, .35, .42), (1.35, .95, .50), .3, (-.10, .16), .28, .6, 2, .35)
    f.rocher((1.75, -.75, .02), (.55, .45, .34), 1.2, fin=2)


@modele("dalle-b", "affleurement", "rocher", 102)
def _(f):          # marche longue et basse
    f.rocher((-.80, 0, .05), (1.75, 1.0, .58), .1, (.05, -.08), .26, .62, 2, .30)
    f.rocher((1.05, .1, .0), (1.30, .85, .42), -.15, (.05, -.08), .28, .6, 2)
    f.rocher((-.1, -.95, .0), (.42, .34, .26), .8, fin=2)


@modele("bloc-a", "bloc", "rocher", 111)
def _(f):          # gros bloc et son éclat
    f.rocher((-.35, .1, .55), (1.35, 1.15, 1.10), .2, (0, -.05), .34, .42, 0, .40)
    f.rocher((1.15, -.15, .28), (.75, .68, .62), .9, (.05, .15), .34, .42)
    f.rocher((.25, -1.05, .06), (.36, .30, .26), .8, fin=2)


@modele("bloc-b", "bloc", "rocher", 112)
def _(f):          # bloc bas, épaule cassée
    f.rocher((0, 0, .32), (1.10, .86, .72), .5, (.04, .08), .36, .42, 0, .38)
    f.rocher((-1.05, .2, .12), (.50, .44, .36), .2, (0, .1), fin=2)


@modele("bloc-c", "bloc", "rocher", 113)
def _(f):          # rocher rond, usé
    f.rocher((0, 0, .38), (.92, .85, .70), 1.1, relief=.26, carre=.2, coiffe=.32)


@modele("dent-a", "dent", "rocher", 121)
def _(f):          # aiguilles dressées
    f.rocher((0, .15, 1.15), (.92, .72, 2.35), .35, (.05, .12), .34, .55, 5, .10)
    f.rocher((.98, -.2, .55), (.66, .52, 1.30), .75, (.05, .22), .34, .55, 3, .16)
    f.rocher((-.95, .25, .35), (.62, .52, .85), .4, (.05, -.14), .34, .5, 2, .25)
    f.rocher((.15, -.85, .06), (.40, .32, .28), .1, fin=2)


@modele("dent-b", "dent", "rocher", 122)
def _(f):
    f.rocher((0, 0, .75), (.95, .72, 1.45), .5, (-.05, -.18), .34, .55, 3, .16)
    f.rocher((.98, .2, .22), (.62, .50, .60), .4, (0, -.12), .34, .5, 0, .3)


@modele("eboulis-a", "éboulis", "rocher", 131)
def _(f):
    for x, y, t in ((0, 0, .44), (.78, .25, .32), (-.66, .4, .35), (.28, -.66, .28), (-.8, -.42, .24), (1.2, -.28, .2), (-.1, .9, .22)):
        f.rocher((x, y, t * .30), (t, t * .88, t * .78), x * 3, (y * .2, x * .2), .34, .4, fin=2)


@modele("massif-a", "massif", "rocher", 141)
def _(f):          # repère : falaise en gradins, 11 m de large
    f.rocher((0, .4, 2.3), (4.4, 3.0, 4.3), .15, (0, .03), .34, .55, 6, .16, fin=4)
    f.rocher((3.5, -.5, 1.0), (2.3, 1.9, 2.3), .5, (0, .06), .32, .5, 4, .24)
    f.rocher((-3.6, -.2, .8), (2.2, 1.8, 1.9), -.3, (0, -.06), .32, .5, 3, .26)
    f.rocher((.9, -2.7, .3), (1.5, 1.1, .95), .2, (0, 0), .34, .45, 2, .34)
    f.rocher((-1.9, -2.5, .1), (.85, .7, .55), 1.2, fin=2)
    for c, t in (((2.3, -2.3, .35), (.75, .65, .55)), ((-2.9, -1.95, .35), (.80, .70, .60)), ((4.9, -1.7, .3), (.65, .6, .5))):
        f.houppier(c, t, 4, .6, "feuillage2", bas=-.1, plein=False)


@modele("massif-b", "massif", "rocher", 142)
def _(f):          # repère : piton et son épaule
    f.rocher((-.6, .2, 2.6), (2.5, 2.2, 5.1), .4, (.02, -.05), .36, .5, 7, .10, fin=4)
    f.rocher((2.0, -.2, 1.2), (2.2, 1.9, 2.7), .1, (.02, .08), .32, .5, 4, .20)
    f.rocher((-2.6, -.6, .6), (1.5, 1.3, 1.5), .8, (0, -.1), .32, .45, 2, .28)
    f.rocher((.7, -2.1, .2), (1.1, .9, .75), .2, fin=2, coiffe=.35)
    for c, t in (((-1.6, -1.9, .35), (.70, .62, .55)), ((3.4, -1.7, .3), (.72, .62, .52))):
        f.houppier(c, t, 4, .6, "feuillage2", bas=-.1, plein=False)


@modele("massif-c", "massif", "rocher", 143)
def _(f):          # repère : gros dôme coiffé, comme une bosse de montagne
    f.rocher((0, 0, 1.5), (3.9, 3.3, 3.5), .2, (0, .04), .30, .30, 3, .46, fin=4)
    f.rocher((3.2, -1.2, .5), (1.5, 1.25, 1.15), .9, relief=.3, carre=.3, coiffe=.42)
    f.rocher((-2.9, -1.6, .3), (1.05, .9, .75), .3, relief=.3, carre=.3, coiffe=.4)


# ================================================================ sous-bois
@modele("buisson-a", "buisson", "buisson", 201)
def _(f):
    f.houppier((0, 0, .42), (.92, .80, .62), 7, .58, "feuillage2", bas=-.35, relief=.24, creux=.12, plein=False)
    f.houppier((.72, .25, .26), (.52, .48, .40), 3, .66, "feuillage2", bas=.1, plein=False)
    f.feuilles((0, 0, .42), (.92, .80, .62), 9, .22, "feuillage2", .0)


@modele("buisson-b", "buisson", "buisson", 202)
def _(f):          # nappe basse et longue
    for c, t, n in (((-.75, 0, .22), (.66, .55, .36), 4), ((.05, .15, .30), (.74, .60, .46), 5), ((.85, -.05, .20), (.62, .50, .34), 4)):
        f.houppier(c, t, n, .60, "feuillage3", bas=.0, relief=.24, creux=.1, plein=False)


@modele("buisson-c", "buisson", "buisson", 203)
def _(f):          # dressé, feuillage clair au sommet
    f.houppier((0, 0, .62), (.62, .58, .82), 8, .56, "feuillage", bas=-.75, relief=.24, creux=.12, plein=False)
    f.feuilles((0, 0, .62), (.62, .58, .82), 9, .24, "feuillage", .0)


@modele("laurier-a", "arbuste fleuri", "buisson", 211)
def _(f):
    f.houppier((0, 0, .72), (.92, .84, .86), 9, .55, "feuillage", bas=-.75, relief=.22, creux=.12, plein=False)
    for i in range(7 if f.loin else 24):
        z = 1 - (i + .5) / (7 if f.loin else 24) * .95
        a, r = i * 2.39996, math.sqrt(max(0, 1 - z * z))
        d = V((math.cos(a) * r, math.sin(a) * r, z))
        p = V((d.x * .98, d.y * .90, .72 + d.z * .92))
        f.epi(p - d * .08, a, math.acos(max(-1, min(1, z))), .22 if f.loin else .17, .15 if f.loin else .10, "fleur", 1.9)


@modele("laurier-b", "arbuste fleuri", "buisson", 212)
def _(f):          # bas, fleuri sur le dessus
    f.houppier((0, 0, .34), (.88, .72, .46), 6, .60, "feuillage2", bas=-.45, relief=.22, creux=.12, plein=False)
    for i in range(5 if f.loin else 16):
        a, r = i * 2.39996, .82 * math.sqrt((i + .5) / (5 if f.loin else 16))
        f.epi((math.cos(a) * r * .9, math.sin(a) * r * .74, .34 + .42 * math.sqrt(1 - r * r)), a, r * .7, .2, .12 if f.loin else .08, "fleur", 1.9)


@modele("agave-a", "agave", "buisson", 221)
def _(f):
    for k, (n, L, o) in enumerate(((8, .85, 1.18), (7, .8, .78), (5, .68, .36))):
        for i in range(n - 2 * f.loin):
            f.lame((0, 0, .06), k * .4 + TAU * i / (n - 2 * f.loin) + f.r.uniform(-.1, .1), L * f.r.uniform(.9, 1.1), .1, o, -.08 * (k == 0), "succulente", 1 + (k > 0), .05)


@modele("agave-b", "agave", "buisson", 222)
def _(f):          # avec sa hampe fleurie
    for k, (n, L, o) in enumerate(((9, .95, 1.2), (7, .9, .75))):
        for i in range(n - 3 * f.loin):
            f.lame((0, 0, .06), k * .4 + TAU * i / (n - 3 * f.loin), L, .11, o, -.05, "succulente", 1 + k, .05)
    f.tronc([(0, 0, .1), (.05, 0, 1.6), (.18, 0, 3.1)], [.05, .04, .025], "bois_mort", 4)
    for i, z in enumerate((2.0, 2.35, 2.7, 3.0)):
        a = i * 2.4
        q = V((math.cos(a), math.sin(a), .25)) * (.5 - .09 * i) + V((.08, 0, z))
        if not f.loin:
            f.tronc([(.07 + .03 * i, 0, z - .06), q], [.018, .014], "bois_mort", 3)
        f.masse(q, (.2, .2, .09), "fleur", .2, .6, 0, 1, .2)


@modele("cactus-a", "cactus", "buisson", 223)
def _(f):          # candélabre
    def bras(L, r):
        f.tronc(L, [r, r * 1.05, r * .96, r * .55][:len(L)], "succulente", 7)
    bras([(0, 0, -.2), (0, 0, .9), (.02, 0, 1.9), (.02, 0, 2.35)], .21)
    bras([(.12, 0, 1.0), (.55, .02, 1.05), (.62, .02, 1.75)], .13)
    bras([(-.12, 0, .75), (-.50, -.02, .82), (-.58, -.02, 1.35)], .12)
    f.epi((.02, 0, 2.30), 0, 0, .16, .10, "fleur", 2)


@modele("cactus-b", "cactus", "buisson", 224)
def _(f):          # touffe de boules
    for x, y, r in ((0, 0, .36), (.48, .12, .27), (-.38, .24, .24), (.08, -.40, .21)):
        f.masse((x, y, r * .75), (r, r, r * 1.05), "succulente", .08, 1, 0, 2)
        f.epi((x, y, r * 1.7), 0, 0, .12, .07, "fleur", 2)


@modele("graminee-a", "graminée", "sol", 231)
def _(f):
    for i in range(9 if f.loin else 30):
        a = f.r.uniform(0, TAU)
        f.lame(V((math.cos(a), math.sin(a), 0)) * f.r.uniform(0, .26), a, f.r.uniform(.6, 1.1), .055 * (2 if f.loin else 1), f.r.uniform(.12, .8), .25, ton=1 + i % 2)


@modele("graminee-b", "graminée", "sol", 232)
def _(f):          # touffes basses groupées
    for x, y, s in ((0, 0, 1), (.6, .22, .8), (-.42, .4, .75), (.18, -.5, .7)):
        for i in range(4 if f.loin else 11):
            a = f.r.uniform(0, TAU)
            f.lame((x, y, 0), a, .62 * s * f.r.uniform(.8, 1.2), .06 * (1.8 if f.loin else 1), f.r.uniform(.2, .95), .22, ton=1 + i % 2)


@modele("roseau-a", "roseau", "buisson", 241)
def _(f):
    for i in range(7 if f.loin else 18):
        a, d = f.r.uniform(0, TAU), f.r.uniform(.05, .55)
        p, h = V((math.cos(a) * d, math.sin(a) * d, 0)), f.r.uniform(1.15, 1.9)
        f.lame(p, a, h, .045 * (1.7 if f.loin else 1), .14, .05, "herbe", 1 + i % 2)
        if i % 3 == 0:
            f.masse(p + V((math.cos(a) * h * .16, math.sin(a) * h * .16, h * .97)), (.05, .05, .17), "bois_mort", .1, 1, 0, 1)


# ---------------------------------------------------------------- fleurs et couvre-sol
def _touffe_fleurie(f, x, y, r, n, haut=.40, cote=.075, role="couvre_sol", vert="feuillage3"):
    """coussin vert d'où sortent les hampes : la lavande, la bruyère, les massifs de fleurs"""
    f.houppier((x, y, r * .20), (r * .92, r * .92, r * .42), 3, .72, vert, bas=.1, relief=.16, clair=-.95, plein=False)
    f.houppier((x, y, r * .46), (r * .74, r * .74, r * .46), 1 if f.loin else 3, .66, role, bas=.0, relief=.24, clair=-.1, plein=False)
    n = max(5, n // 3) if f.loin else n
    for i in range(n):
        q = math.sqrt((i + .5) / n)
        a = i * 2.39996 + f.r.uniform(-.2, .2)
        f.epi((x + math.cos(a) * r * .72 * q, y + math.sin(a) * r * .72 * q, r * .42 * math.sqrt(1 - .75 * q * q)), a, .85 * q, haut * f.r.uniform(.85, 1.2), cote * (2.1 if f.loin else 1), role, 1.25 + .5 * (1 - q) + f.r.uniform(-.2, .3))


@modele("tapis-a", "couvre-sol", "sol", 251)
def _(f):          # trois touffes inégales
    for x, y, r, n in ((0, 0, .58, 22), (.86, .30, .44, 15), (-.70, .42, .38, 12)):
        _touffe_fleurie(f, x, y, r, n)


@modele("tapis-b", "couvre-sol", "sol", 252)
def _(f):
    for x, y, r, n in ((0, 0, .44, 15), (.62, -.32, .32, 10)):
        _touffe_fleurie(f, x, y, r, n)


@modele("tapis-c", "couvre-sol", "sol", 253)
def _(f):          # une seule grosse touffe ronde
    _touffe_fleurie(f, 0, 0, .74, 34, .46)


@modele("fleurs-a", "fleurs des champs", "sol", 254)
def _(f):          # corolles posées dans l'herbe
    for i in range(6 if f.loin else 16):
        a, r = i * 2.39996, 1.05 * math.sqrt((i + .4) / 16)
        x, y, h = math.cos(a) * r, math.sin(a) * r * .8, f.r.uniform(.20, .36)
        if not f.loin:
            f.lame((x, y, 0), a, h * .9, .022, .1, .0, "feuillage", 1)
        q = .11 if f.loin else .085
        for k in range(1 if f.loin else 2):
            b = a + k * .8
            u, w = V((math.cos(b), math.sin(b), 0)) * q, V((-math.sin(b), math.cos(b), 0)) * q
            f.face([V((x, y, h)) + u, V((x, y, h)) + w, V((x, y, h)) - u, V((x, y, h)) - w], "fleur", 2 + .4 * k)


# ---------------------------------------------------------------- cultures : des tronçons de rang, posés par les recettes « rangs »
def _rang(f, tailles, role="couvre_sol", vert="feuillage3"):
    """un bourrelet de fleurs continu : la couleur se lit de loin, les épis découpent le dessus, le vert dépasse au pied"""
    x = -1.35
    for r, n in tailles:
        x += r * .80
        y = f.r.uniform(-.05, .05)
        if not f.loin:
            f.houppier((x, y, r * .20), (r * 1.02, r * .92, r * .46), 3, .74, vert, bas=.0, relief=.16, clair=-1.0, plein=False)
        f.houppier((x, y, r * .52), (r * (1.2 if f.loin else 1.08), r * (1.12 if f.loin else 1.04), r * .62), 1 if f.loin else 5, .60, role, bas=-.1, relief=.22, creux=.08, clair=.05, plein=False)
        for i in range(0 if f.loin else n):
            q, a = math.sqrt((i + .5) / n), i * 2.39996 + f.r.uniform(-.2, .2)
            f.epi((x + math.cos(a) * r * .78 * q, y + math.sin(a) * r * .66 * q, r * (.52 + .46 * math.sqrt(1 - .8 * q * q))), a, .75 * q, .26 * f.r.uniform(.8, 1.2), .06, role, 1.9 + .5 * (1 - q))
        x += r * .80


@modele("rang-a", "culture en rangs", "sol", 261)
def _(f):
    _rang(f, ((.46, 6), (.52, 8), (.44, 6), (.40, 5)))


@modele("rang-b", "culture en rangs", "sol", 262)
def _(f):
    _rang(f, ((.42, 6), (.40, 5), (.54, 8), (.46, 6)))


@modele("rang-c", "culture en rangs", "sol", 263)
def _(f):          # une plante manque
    _rang(f, ((.50, 8), (.44, 6)))
    _touffe_fleurie(f, 1.05, .03, .42, 7, .30, .07)


@modele("fougere-a", "fougère", "sol", 265)
def _(f):
    for i in range(6 if f.loin else 9):
        f.palme((0, 0, .04), TAU * i / (6 if f.loin else 9) + f.r.uniform(-.2, .2), f.r.uniform(.7, .95), .62, .42, .42, "feuillage", 1 + i % 2, 4)


@modele("souche-a", "bois mort", "buisson", 271)
def _(f):          # tronc couché et sa souche
    f.tronc([(-1.35, -.15, .16), (-.2, .05, .2), (1.15, .3, .2)], [.17, .2, .22], "bois_mort", 7)
    f.tronc([(-.1, .06, .3), (.0, -.3, .75)], [.07, .03], "bois_mort", 4)
    f.tronc([(1.75, .55, 0), (1.78, .55, .42)], [.3, .24], "bois_mort", 7, 1.3)
