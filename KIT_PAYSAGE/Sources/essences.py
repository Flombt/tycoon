"""Les modèles du premier lot. Identifiant stable -> (famille, strate, fonction).

Strates : arbre, rocher, buisson, sol. Ajouter un modèle : une fonction décorée par @modele, puis relancer batir.py."""
import math

from formes import HAUT, TAU, V

MODELES = {}


def modele(ident, famille, strate, graine):
    def d(f):
        MODELES[ident] = (famille, strate, graine, f)
        return f
    return d


def tour(n, r, z, dec=0., aplat=1.):
    return [V((math.cos(dec + TAU * i / n) * r, math.sin(dec + TAU * i / n) * r * aplat, z)) for i in range(n)]


# ================================================================ pin parasol : couronne large
@modele("pin-parasol-a", "pin parasol", "arbre", 11)
def _(f):
    L = [(0, 0, 0), (.14, .05, 1.7), (.02, .12, 3.3), (.18, .1, 4.3)]
    f.tronc(L, [.24, .19, .17, .15], cotes=7, pied=1.45)
    c = V(L[-1])
    for (x, y, z), t in (((2.05, .35, 5.1), (1.4, 1.2, .40)), ((.55, 1.75, 5.2), (1.4, 1.15, .40)), ((-1.65, 1.0, 5.05), (1.35, 1.15, .38)), ((-1.45, -1.05, 5.0), (1.35, 1.1, .38)), ((.75, -1.45, 5.0), (1.4, 1.05, .38)), ((.15, .15, 5.32), (1.85, 1.6, .46))):
        f.branche(c - HAUT * .45, V((x * .8, y * .8, z - .18)), .11, .05, .06)
        f.masse((x, y, z), t, relief=.16, dessous=.35)


@modele("pin-parasol-b", "pin parasol", "arbre", 12)
def _(f):          # couché par le vent, deux étages décalés
    L = [(0, 0, 0), (.35, .0, 1.4), (.95, .1, 2.5), (1.75, .15, 3.3)]
    f.tronc(L, [.25, .2, .17, .13], cotes=7, pied=1.5)
    f.branche((.8, .1, 2.2), (-.35, .4, 3.0), .11, .05, .08)
    for c, t in (((2.35, .1, 3.95), (1.9, 1.45, .42)), ((3.75, -.35, 3.75), (1.15, .9, .32)), ((1.2, .95, 3.85), (1.2, 1.0, .34)), ((-.65, .45, 3.2), (1.25, 1.05, .36)), ((1.9, -1.2, 3.7), (1.15, .85, .32))):
        f.masse(c, t, relief=.18, dessous=.35)
    f.branche((1.75, .15, 3.3), (3.5, -.3, 3.65), .1, .05, .04)


@modele("pin-parasol-c", "pin parasol", "arbre", 13)
def _(f):          # jeune sujet, couronne déjà en ombrelle
    L = [(0, 0, 0), (-.06, .04, 1.1), (.05, 0, 2.0)]
    f.tronc(L, [.16, .13, .11], pied=1.4)
    for c, t in (((.1, 0, 2.62), (1.35, 1.2, .5)), ((.95, .5, 2.3), (.75, .65, .3)), ((-.95, -.25, 2.2), (.8, .7, .32))):
        f.masse(c, t, relief=.18, dessous=.35)


# ================================================================ palmiers
def _couronne(f, c, n, L, haut=.34, bas=.10, tombe=.5, large=.36):
    dec = f.r.random() * 6
    for i in range(n):
        a = dec + TAU * i / n + f.r.uniform(-.16, .16)
        h = i % 2
        f.palme(c, a, L * f.r.uniform(.9, 1.1), haut if h else bas, tombe * (.85 if h else 1.12), large, ton=2 if h else 1)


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


# ================================================================ cyprès : élancés
def _fuseau(f, base, h, r, ventre=.32, courbe=0., seg=8, cotes=7, role="feuillage2"):
    base = V(base)
    seg, cotes = seg - 3 * f.loin, cotes - 2 * f.loin
    dec, anneaux = f.r.random() * 6, []
    for i in range(seg + 1):
        t = i / seg
        rr = r * (min(1, .55 + t / ventre * .45) if t < ventre else (1 - ((t - ventre) / (1 - ventre)) ** 1.7))
        c = base + HAUT * h * t + V((courbe * t * t, 0, 0))
        anneaux.append([c + V((math.cos(dec + TAU * (k + .5 * (i % 2)) / cotes), math.sin(dec + TAU * (k + .5 * (i % 2)) / cotes), 0)) * max(.0, rr * f.r.uniform(.86, 1.14)) + HAUT * f.r.uniform(-.07, .07) * h / seg for k in range(cotes)])
    for i in range(seg):
        for k in range(cotes):
            a, b, q = anneaux[i], anneaux[i + 1], (k + 1) % cotes
            T = ([a[k], a[q], b[k]], [a[q], b[q], b[k]]) if i % 2 == 0 else ([a[k], a[q], b[q]], [a[k], b[q], b[k]])
            for t3 in T:
                if (t3[1] - t3[0]).cross(t3[2] - t3[0]).length < 1e-4:
                    continue
                n = (t3[1] - t3[0]).cross(t3[2] - t3[0]).normalized()
                f.face(t3, role, 1.5 - n.x * .75 - n.y * .95 + n.z * .9 + f.r.uniform(-.35, .35))


@modele("cypres-a", "cyprès", "arbre", 31)
def _(f):
    f.tronc([(0, 0, 0), (0, 0, .7)], [.13, .12], pied=1.3)
    _fuseau(f, (0, 0, .35), 6.2, .72)


@modele("cypres-b", "cyprès", "arbre", 32)
def _(f):          # deux fuseaux de hauteurs différentes
    f.tronc([(-.25, 0, 0), (-.25, 0, .6)], [.12, .11], pied=1.3)
    f.tronc([(.6, .2, 0), (.62, .2, .5)], [.09, .08], pied=1.3)
    _fuseau(f, (-.25, 0, .3), 4.9, .66)
    _fuseau(f, (.62, .2, .25), 3.3, .5, .4, .15)


@modele("cypres-c", "cyprès", "arbre", 33)
def _(f):          # large à la base, tête inclinée
    f.tronc([(0, 0, 0), (0, 0, .5)], [.14, .13], pied=1.3)
    _fuseau(f, (0, 0, .2), 4.0, .95, .22, .45)


# ================================================================ tamaris : bas, plumets
def _plumet(f, c, d, L, r, ton=0.):
    c, d = V(c), V(d).normalized()
    n = 3 if not f.loin else 1
    for i in range(n):
        t = (i + .5) / n
        f.masse(c + d * L * t - HAUT * L * .22 * t * t, (r * (1.15 - .5 * t), r * (1.0 - .45 * t), r * (1.0 - .4 * t)) if n > 1 else (r * 1.15, r * 1.05, r * 1.1), "feuillage3", .3, .8, i, 2 if i else 2, ton, "plumet")


@modele("tamaris-a", "tamaris", "arbre", 41)
def _(f):
    for i, (dx, dy, h, r) in enumerate(((1.0, .15, 2.35, .62), (-.95, .45, 2.1, .6), (.1, -.95, 1.95, .56), (.05, .8, 2.75, .66), (-.15, -.1, 2.6, .6))):
        f.tronc([(dx * .06, dy * .06, 0), (dx * .35, dy * .35, h * .45), (dx * .7, dy * .7, h * .75)], [.1, .07, .05], cotes=5, pied=1.4)
        _plumet(f, (dx * .72, dy * .72, h * .74), (dx * .7, dy * .7, .75), 1.05, r)


@modele("tamaris-b", "tamaris", "arbre", 42)
def _(f):          # étalé au ras du sol, incliné
    for i, (dx, dy, h, r) in enumerate(((1.75, .2, 1.45, .6), (.9, -.65, 1.6, .58), (.75, .85, 1.75, .6), (-.35, .15, 1.55, .55))):
        f.tronc([(0, 0, 0), (dx * .45, dy * .45, h * .5), (dx * .8, dy * .8, h * .78)], [.12, .08, .05], cotes=5, pied=1.3)
        _plumet(f, (dx * .8, dy * .8, h * .78), (dx * .8 + .3, dy * .6, .5), .95, r)


# ================================================================ olivier : bas, tronc tordu
@modele("olivier-a", "olivier", "arbre", 51)
def _(f):
    f.tronc([(0, 0, 0), (.16, -.05, .5), (-.05, .1, 1.0), (.1, .05, 1.35)], [.3, .23, .22, .16], cotes=7, pied=1.4)
    for c, t in (((.95, .2, 2.05), (.85, .8, .62)), ((-.75, .55, 2.15), (.85, .75, .62)), ((.05, -.7, 1.95), (.85, .7, .56)), ((.15, .2, 2.65), (.9, .85, .6))):
        f.branche((.05, .05, 1.2), V(c) * .88, .12, .05, .02)
        f.masse(c, t, "feuillage3", .24, .6)


@modele("olivier-b", "olivier", "arbre", 52)
def _(f):          # souche fendue en deux
    f.tronc([(-.12, 0, 0), (-.45, .1, .7), (-.95, .15, 1.25)], [.24, .17, .11], cotes=6, pied=1.5)
    f.tronc([(.15, .02, 0), (.4, -.1, .6), (.75, -.05, 1.2)], [.2, .15, .1], cotes=6, pied=1.4)
    for c, t in (((-1.2, .15, 1.75), (.95, .85, .6)), ((-.45, .55, 2.05), (.7, .65, .5)), ((.95, -.1, 1.7), (.9, .8, .58)), ((.45, .55, 1.95), (.6, .6, .45)), ((1.45, .35, 1.5), (.55, .5, .4))):
        f.masse(c, t, "feuillage3", .24, .6)


# ================================================================ épicéa
def _epicea(f, h, r, n, base=.55, pointes=8, serre=.92, jeu=.14, penche=0., maigre=None):
    f.tronc([(0, 0, 0), (penche * .3, 0, h * .5), (penche, 0, h * .9)], [.17, .11, .03], cotes=6, pied=1.35)
    n -= f.loin
    for i in range(n):
        t = i / (n - 1)
        z = base + (h - base) * (t ** serre) * .86
        rr = r * (1 - t) ** .85 + .24
        if maigre and i in maigre and not f.loin:
            rr *= .62
        f.etage((penche * t * t, 0, z), rr, (h - z) * .26 + .5 + (.35 if i == n - 1 else 0), rr * .30, pointes - (t > .6), i * .7, jeu=jeu, ton=t * .5)


@modele("epicea-a", "épicéa", "arbre", 61)
def _(f):
    _epicea(f, 5.9, 1.65, 7)


@modele("epicea-b", "épicéa", "arbre", 62)
def _(f):          # très élancé
    _epicea(f, 7.4, 1.15, 9, .8, 7, .95)


@modele("epicea-c", "épicéa", "arbre", 63)
def _(f):          # vieux sujet, étages manquants
    _epicea(f, 4.9, 1.75, 6, 1.15, 7, 1.0, .3, .35, (1, 3))


@modele("epicea-d", "épicéa", "arbre", 64)
def _(f):          # jeune, large au sol
    _epicea(f, 2.5, 1.05, 4, .18, 7)


# ================================================================ feuillus
@modele("feuillu-a", "feuillu", "arbre", 71)
def _(f):          # chêne large
    f.tronc([(0, 0, 0), (.08, .02, 1.0), (.0, .08, 1.75)], [.31, .24, .2], cotes=7, pied=1.5)
    for c, t in (((1.35, .15, 2.75), (1.25, 1.15, .95)), ((-1.25, .5, 2.7), (1.2, 1.1, .92)), ((.15, -1.1, 2.55), (1.15, 1.05, .85)), ((.1, 1.15, 3.0), (1.15, 1.05, .9)), ((.05, .1, 3.7), (1.3, 1.2, .95))):
        f.branche((0, .05, 1.5), V(c) * .8, .14, .06, .03)
        f.masse(c, t, relief=.2, dessous=.62)


@modele("feuillu-b", "feuillu", "arbre", 72)
def _(f):          # ovale et haut
    f.tronc([(0, 0, 0), (-.05, .03, 1.3), (.04, 0, 2.4)], [.21, .16, .13], pied=1.45)
    for c, t in (((.1, 0, 2.7), (1.15, 1.1, 1.0)), ((-.3, .25, 3.75), (1.15, 1.05, 1.05)), ((.3, -.1, 4.75), (.85, .8, .95)), ((.75, .1, 3.45), (.7, .7, .75))):
        f.masse(c, t, relief=.18, dessous=.75)


@modele("feuillu-c", "feuillu", "arbre", 73)
def _(f):          # fourche basse, deux masses inégales
    f.tronc([(0, 0, 0), (.05, 0, .7)], [.25, .21], cotes=7, pied=1.45)
    f.tronc([(.05, 0, .6), (.6, .1, 1.5), (1.0, .15, 2.1)], [.17, .13, .09], cotes=6)
    f.tronc([(.02, 0, .6), (-.45, .1, 1.7), (-.65, .15, 2.9)], [.17, .13, .09], cotes=6)
    for c, t in (((1.25, .15, 2.55), (1.05, 1.0, .8)), ((1.7, -.25, 2.15), (.65, .6, .5)), ((-.75, .15, 3.55), (1.2, 1.1, 1.0)), ((-1.35, .1, 2.85), (.75, .75, .65))):
        f.masse(c, t, "feuillage2", .2, .62)


# ================================================================ bouleau
def _bouleau(f, L, R, masses):
    f.tronc(L, R, "tronc_clair", 6, 1.3)
    if not f.loin:
        f.marques(L, R, 6)
    for c, t in masses:
        f.masse(c, t, "feuillage3", .26, .75)


@modele("bouleau-a", "bouleau", "arbre", 81)
def _(f):
    _bouleau(f, [(0, 0, 0), (.1, 0, 1.8), (.02, .08, 3.6), (.16, .05, 5.0)], [.15, .12, .09, .04],
             (((.55, .1, 2.85), (.62, .55, .42)), ((-.5, .2, 3.45), (.72, .62, .5)), ((.45, -.1, 4.1), (.72, .65, .52)), ((.08, .1, 4.95), (.62, .58, .62))))


@modele("bouleau-b", "bouleau", "arbre", 82)
def _(f):          # cépée de trois
    _bouleau(f, [(-.12, 0, 0), (-.5, .05, 1.7), (-.95, .1, 3.5)], [.11, .09, .04], (((-1.0, .1, 3.7), (.72, .65, .7)), ((-.55, .2, 2.85), (.5, .5, .36))))
    _bouleau(f, [(.1, .08, 0), (.35, .2, 2.0), (.5, .3, 4.1)], [.12, .09, .04], (((.52, .3, 4.3), (.78, .7, .75)), ((.75, .2, 3.35), (.55, .5, .4))))
    _bouleau(f, [(.08, -.12, 0), (.55, -.45, 1.4), (1.1, -.7, 2.6)], [.09, .07, .03], (((1.2, -.72, 2.8), (.68, .6, .58)),))


# ================================================================ rochers
@modele("dalle-a", "affleurement", "rocher", 101)
def _(f):          # strates inclinées qui sortent du sol
    for i, (x, y, z, sx, sy, sz) in enumerate(((0, .1, .05, 2.3, 1.45, .42), (-.35, .25, .52, 1.75, 1.1, .28), (-.8, .35, .92, 1.05, .8, .22))):
        f.bloc((x, y, z), (sx, sy, sz), .12 * i, (-.10, .17), 14, .8, ((V((.9, -.25, 0)), sx * (.78 - .05 * i)),), .28 if i else 0)


@modele("dalle-b", "affleurement", "rocher", 102)
def _(f):          # marche longue et basse
    f.bloc((-.75, 0, .0), (1.8, 1.0, .46), .1, (.06, -.1), 14, .82, ((V((1, .25, 0)), 1.2),), .3)
    f.bloc((1.0, .1, -.08), (1.45, .9, .42), .1, (.06, -.1), 14, .82, ((V((.9, -.3, .3)), 1.05),))
    f.bloc((-1.05, .3, .46), (1.0, .6, .24), -.05, (.06, -.1), 13, .82, ((V((1, -.2, 0)), .75),), .3)


@modele("bloc-a", "bloc", "rocher", 111)
def _(f):          # gros bloc fendu, les deux moitiés écartées
    n = V((.94, .3, .12))
    f.bloc((-.42, 0, .62), (1.25, 1.05, 1.0), .2, (0, -.05), 15, .5, ((n, .28),), .3)
    f.bloc((.98, .12, .42), (.95, .9, .85), .2, (.05, .17), 14, .5, ((-n, .3),))
    f.bloc((.35, -1.1, .08), (.38, .3, .26), .8, (0, 0), 9, .5)


@modele("bloc-b", "bloc", "rocher", 112)
def _(f):          # bloc bas, épaule cassée
    f.bloc((0, 0, .35), (1.15, .85, .72), .5, (.04, .08), 14, .55, ((V((.5, -.6, .62)), .62),), .25)
    f.bloc((-1.15, .25, .1), (.5, .45, .36), .2, (0, .1), 10, .5)


@modele("dent-a", "dent", "rocher", 121)
def _(f):          # lames dressées, même pendage
    f.bloc((0, .15, 1.45), (.8, .46, 2.3), .35, (.10, .20), 17, .9, ((V((.8, 0, .62)), 1.62),))
    f.bloc((.85, -.3, .6), (.7, .38, 1.25), .35, (.12, .28), 16, .93, ((V((.8, 0, .7)), .85),))
    f.bloc((-.95, .3, .35), (.6, .36, .85), .4, (.1, .22), 15, .92, ((V((.8, 0, .7)), .6),), .3)
    f.bloc((.1, -.75, .1), (.45, .35, .3), .1, (0, .1), 10, .6)


@modele("dent-b", "dent", "rocher", 122)
def _(f):
    f.bloc((0, 0, .7), (.95, .5, 1.3), .5, (-.08, -.32), 17, .92, ((V((-.8, 0, .7)), .95),))
    f.bloc((.95, .3, .25), (.65, .45, .62), .4, (0, -.28), 14, .9, ((V((-.8, 0, .7)), .45),), .35)


@modele("eboulis-a", "éboulis", "rocher", 131)
def _(f):
    for x, y, t in ((0, 0, .42), (.72, .25, .3), (-.6, .4, .33), (.28, -.62, .26), (-.75, -.42, .22), (1.15, -.28, .19), (-.1, .85, .2)):
        f.bloc((x, y, t * .28), (t, t * .85, t * .72), x * 3, (y * .2, x * .2), 9, .5)


# ================================================================ sous-bois
@modele("buisson-a", "buisson", "buisson", 201)
def _(f):
    for c, t in (((0, 0, .48), (.72, .65, .55)), ((.58, .2, .34), (.5, .46, .4)), ((-.5, -.22, .32), (.52, .45, .38))):
        f.masse(c, t, "feuillage2", .24, .8)


@modele("buisson-b", "buisson", "buisson", 202)
def _(f):          # nappe basse et longue
    for c, t in (((-.75, 0, .24), (.62, .5, .3)), ((.05, .15, .32), (.7, .55, .4)), ((.85, -.05, .22), (.6, .48, .28))):
        f.masse(c, t, "feuillage3", .24, .8)


@modele("laurier-a", "arbuste fleuri", "buisson", 211)
def _(f):
    T = [((0, 0, .8), (.6, .55, .75)), ((.55, .25, .6), (.45, .42, .55)), ((-.5, .2, .65), (.45, .42, .6)), ((.05, -.45, .5), (.45, .4, .45))]
    for c, t in T:
        f.masse(c, t, "feuillage", .24, .85)
    for i in range(6 if f.loin else 15):
        c, t = T[i % 4]
        a, b = f.r.uniform(0, TAU), f.r.uniform(.25, 1.25)
        d = V((math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b)))
        p = V(c) + V((d.x * t[0], d.y * t[1], d.z * t[2])) * 1.05
        u = d.cross(HAUT).normalized() * (.15 if f.loin else .105)
        w = u.cross(d).normalized() * u.length
        f.face([p - u, p - w, p + u, p + w], "fleur", 2 + i % 2)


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


@modele("graminee-a", "graminée", "sol", 231)
def _(f):
    for i in range(9 if f.loin else 24):
        a = f.r.uniform(0, TAU)
        f.lame(V((math.cos(a), math.sin(a), 0)) * f.r.uniform(0, .22), a, f.r.uniform(.6, 1.05), .055 * (2 if f.loin else 1), f.r.uniform(.12, .8), .25, ton=1 + i % 2)


@modele("graminee-b", "graminée", "sol", 232)
def _(f):          # touffes basses groupées
    for x, y, s in ((0, 0, 1), (.6, .22, .8), (-.42, .4, .75), (.18, -.5, .7)):
        for i in range(4 if f.loin else 10):
            a = f.r.uniform(0, TAU)
            f.lame((x, y, 0), a, .62 * s * f.r.uniform(.8, 1.2), .055 * (1.8 if f.loin else 1), f.r.uniform(.2, .95), .22, ton=1 + i % 2)


@modele("roseau-a", "roseau", "buisson", 241)
def _(f):
    for i in range(7 if f.loin else 15):
        a, d = f.r.uniform(0, TAU), f.r.uniform(.05, .5)
        p, h = V((math.cos(a) * d, math.sin(a) * d, 0)), f.r.uniform(1.15, 1.8)
        f.lame(p, a, h, .04 * (1.7 if f.loin else 1), .14, .05, "herbe", 1 + i % 2)
        if i % 3 == 0:
            f.masse(p + V((math.cos(a) * h * .16, math.sin(a) * h * .16, h * .97)), (.05, .05, .17), "bois_mort", .1, 1, 0, 1)


@modele("tapis-a", "couvre-sol", "sol", 251)
def _(f):          # coussins jointifs, contour découpé
    for i in range(8):
        a = TAU * i / 8 + f.r.uniform(-.2, .2)
        d = (.35, .95)[i % 2] * f.r.uniform(.8, 1.15)
        t = f.r.uniform(.36, .58)
        f.masse((math.cos(a) * d * 1.25, math.sin(a) * d, .05), (t, t * .85, .2), "couvre_sol", .3, .4, a, 2 if i % 2 == 0 else 1)


@modele("tapis-b", "couvre-sol", "sol", 252)
def _(f):
    for x, y, t in ((0, 0, .5), (.7, .25, .42), (-.62, .28, .38), (1.25, -.05, .28), (-.2, -.55, .34)):
        f.masse((x, y, .04), (t, t * .85, .17), "couvre_sol", .3, .4, x, 1 if t < .4 else 2)


@modele("fougere-a", "fougère", "sol", 261)
def _(f):
    for i in range(6 if f.loin else 9):
        f.palme((0, 0, .04), TAU * i / (6 if f.loin else 9) + f.r.uniform(-.2, .2), f.r.uniform(.7, .95), .62, .42, .42, "feuillage", 1 + i % 2, 4)


@modele("souche-a", "bois mort", "buisson", 271)
def _(f):          # tronc couché et sa souche
    f.tronc([(-1.35, -.15, .16), (-.2, .05, .2), (1.15, .3, .2)], [.17, .2, .22], "bois_mort", 7)
    f.tronc([(-.1, .06, .3), (.0, -.3, .75)], [.07, .03], "bois_mort", 4)
    f.tronc([(1.75, .55, 0), (1.78, .55, .42)], [.3, .24], "bois_mort", 7, 1.3)
