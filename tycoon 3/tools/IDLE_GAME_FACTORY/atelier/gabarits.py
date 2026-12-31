"""Catalogue d'archétypes : un bâtiment complet en cinq niveaux, aux dimensions et aux couleurs du concept.

Contrat commun (contrôlé par batir.py) : façade vers -Y, origine au centre de l'emprise, entrée à (-l/4, façade), sortie à (+l/4, façade),
aux mêmes endroits à tous les niveaux. Chaque place déclare comment on y vient, ce qu'on y fait et comment on repart.
Un modèle propre à un jeu s'écrit pareil, dans fabrique/modeles/*.py, avec @gabarit('nom')."""
from kit import *

GABARITS, PLACES, MOBILES = {}, [], []


class s:      # le chantier en cours : dimensions, niveau, couleurs
    l = p = F = E = X = n = k = v = h = 0
    C = {}
    i = {}


def gabarit(*noms):
    def d(f):
        for n in noms:
            GABARITS[n] = f
        return f
    return d


def place(ride, acces=(), sortie=(), lane=None, pose='debout', cap=0, mode='', prop='', vers_parc=False):
    """Un point fixe ou une ligne. Pour la billetterie, vers_parc relie le dernier
    repère au parvis intérieur sans renvoyer le visiteur sur la façade d'entrée."""
    if vers_parc and (s.i.get('role') != 'entrance' or not sortie):
        raise ValueError('vers_parc exige une entrée et un repère de sortie vers le parc')
    ride = [ride] if isinstance(ride[0], (int, float)) else list(ride)
    PLACES.append(dict(lane=len(PLACES) if lane is None else lane, mode=mode, pose=pose, cap=cap, prop=prop,
                       access=[(-s.l / 4, s.F + .15, 0), *acces], ride=ride,
                       leave=list(sortie) if vers_parc else [*sortie, (s.l / 4, s.F + .15, 0)]))


def mobile(nom, sorte, pivot=(0, 0, 0), vitesse=1.0):
    """Rotation (tours par cycle), élévation (course en m), houle, balance ou toupie."""
    MOBILES.append(dict(nom=nom, sorte=sorte, pivot=pivot, vitesse=vitesse))
    return _Mobile('Mobile ' + nom)


class _Mobile(part):
    """tout ce qui est posé dedans bouge avec la pièce, éléments réutilisables compris (chevaux, nacelles)"""
    def __enter__(self): super().__enter__(); MOD[0] += 1
    def __exit__(self, *a): MOD[0] -= 1; return super().__exit__(*a)


def employe(x, y, z=0, cap=180):
    anc('employe', (x, y, z), cap)


# ---------------------------------------------------------------- éléments partagés
def toile(x0, x1, y0, y1, za, zb, m1=None, m2='creme', pas=.55, feston=True):
    """auvent rayé, de l'avant (za) vers l'arrière (zb), bord en festons"""
    m1 = m1 or s.C['a']
    n = max(3, round((x1 - x0) / pas)); n += 1 - n % 2; w = (x1 - x0) / n
    # une seule nappe épaisse et fermée : de profil comme par-dessous, elle reste visible
    vs = [(x0 + i * w, y, z - e) for i in range(n + 1) for y, z, e in ((y0, za, 0), (y1, zb, 0), (y1, zb, .05), (y0, za, .05))]; fs, ms = [], []
    for i in range(n):
        m, q = m2 if i % 2 else m1, 4 * i
        for k in range(4): fs.append((q + k, q + 4 + k, q + 4 + (k + 1) % 4, q + (k + 1) % 4)); ms.append('creme' if k == 2 else m)
    emit(vs, fs + [(0, 1, 2, 3), (4 * n + 3, 4 * n + 2, 4 * n + 1, 4 * n)], ms + [m1, m1], detail=0)
    for i in range(n if feston else 0):
        a, b = x0 + i * w + .001, x0 + (i + 1) * w - .001; extr([(a, za - .004), (b, za - .004), (b, za - .2), ((a + b) / 2, za - .32), (a, za - .2)], .04, m2 if i % 2 else m1, at=(0, y0, 0))


def coursive(L, demi=.72, ep=.12, m=None, m2=None, rive=None, ouvert=2, appui=1.9, libre=None):
    """chemin surélevé tiré d'une ligne de points : plancher à lames, garde-corps des deux côtés, poteaux jusqu'au sol.
    La même ligne sert ensuite à place(...) : le visiteur marche exactement sur le plancher.
    ouvert : sections sans garde-corps à chaque bout ; libre(x, y, z) -> False interdit un poteau à cet endroit."""
    L = [V(q) for q in L]; m, m2, rive = m or s.C['bo'], m2 or s.C['bm'], rive or s.C['bs']; vs, fs, ms, G_, D_, P_ = [], [], [], [], [], []
    for j, q in enumerate(L):
        t = L[min(j + 1, len(L) - 1)] - L[max(0, j - 1)]; w = V((t.y, -t.x, 0)).normalized() * demi
        G_.append(q - w); D_.append(q + w); vs += [q - w, q + w, q + w - V((0, 0, ep)), q - w - V((0, 0, ep))]
    for j in range(len(L) - 1):
        a, b = 4 * j, 4 * j + 4; fs += [(a, a + 1, b + 1, b), (a + 1, a + 2, b + 2, b + 1), (a + 2, a + 3, b + 3, b + 2), (a + 3, a, b, b + 3)]; ms += [(m, m2)[j % 2], rive, rive, rive]
    fs += [(3, 2, 1, 0), tuple(len(vs) - 4 + i for i in range(4))]; ms += [rive, rive]
    with part('Tablier'): emit(vs, fs, ms, detail=0)
    for B in (G_, D_):
        R_ = B[ouvert:len(B) - ouvert]; pas = max(1, round(1.3 / max(.05, (R_[1] - R_[0]).length)))
        with part('Garde-corps'): garde([q - (q - L[i + ouvert]).normalized() * .05 for i, q in enumerate(R_)][::pas], .92, rive, m2, True, 1.4)
    fait = appui
    for j in range(1, len(L) - 1):
        fait += (L[j] - L[j - 1]).length
        if L[j].z - ep < .45 or fait < appui: continue
        A = [G_[j].lerp(L[j], .16), D_[j].lerp(L[j], .16)]
        if libre and not all(libre(q.x, q.y, q.z) for q in A): continue
        fait = 0; P_.append((A, L[j].z))
    with part('Appuis'):
      for A, z in P_:
        for q in A: poutre((q.x, q.y, 0), (q.x, q.y, q.z - ep), .13, .13, rive, 0); cyl((q.x, q.y, 0), .19, .1, 'beton2', 8)
        if z > 1.1: poutre((A[0].x, A[0].y, .25), (A[1].x, A[1].y, z - ep - .12), .07, .07, rive, 0)


def poteaux(P, z0, z1, m=None, e=.14):
    for x, y in P:
        box((x, y, (z0 + z1) / 2), (e, e, z1 - z0), m or s.C['bs'], b=.02, detail=0)


def chapiteau(x, y, r, z, h, m1=None, m2='creme', n=12, bord=.35):
    """grande toile conique à pans alternés"""
    m1 = m1 or s.C['a']
    C = [(x + r * math.cos(TAU * i / n), y + r * math.sin(TAU * i / n)) for i in range(n)]
    B = [(x + r * .42 * math.cos(TAU * i / n), y + r * .42 * math.sin(TAU * i / n)) for i in range(n)]
    for i in range(n):
        j, m = (i + 1) % n, m2 if i % 2 else m1
        emit([(*C[i], z), (*C[j], z), (*B[j], z + h * .42), (*B[i], z + h * .42)], [(0, 1, 2, 3)], m, sens=(0, 0, 1), detail=0)
        emit([(*B[i], z + h * .42), (*B[j], z + h * .42), (x, y, z + h)], [(0, 1, 2)], m, sens=(0, 0, 1), detail=0)
        a, b = V((*C[i], 0)), V((*C[j], 0)); c = (a + b) / 2
        P = [(a.x, a.y, z), (b.x, b.y, z), (b.x, b.y, z - bord * .6), (c.x, c.y, z - bord), (a.x, a.y, z - bord * .6)]; P += [(u + (x - u) * .015, v + (y - v) * .015, w) for u, v, w in P]     # feston en vraie toile, avec un envers
        emit(P, [(4, 3, 2, 1, 0), (5, 6, 7, 8, 9)] + [(q, (q + 1) % 5, (q + 1) % 5 + 5, q + 5) for q in range(5)], m, detail=0)
    boule((x, y, z + h + .05), .13, 'or_', 8, 5)


def fanion(x, y, z, m=None):
    tube([(x, y, z), (x, y, z + 1.1)], .025, 'ivoire', 5)
    for dy, sg in ((-.012, -1), (.012, 1)): emit([(x, y + dy, z + 1.08), (x + .62, y + dy, z + .88), (x, y + dy, z + .68)], [(0, 1, 2)], m or s.C['b'], sens=(0, sg, 0), detail=0)


def totem(sorte, p, t=1.0):
    """grande enseigne en volume, lisible de loin"""
    x, y, z = p; C = s.C
    if sorte == 'cornet':
        cyl((x, y, z), .05 * t, 1.0 * t, 'ocre', 10, r2=.42 * t)
        for dx, dy, dz, m in ((-.22, 0, 1.15, 'rose'), (.22, 0, 1.15, 'menthe'), (0, 0, 1.5, 'creme')):
            boule((x + dx * t, y + dy * t, z + dz * t), .33 * t, m, 10, 7)
        boule((x + .02 * t, y - .05 * t, z + 1.85 * t), .1 * t, 'rouge', 7, 5)
    elif sorte == 'burger':
        cyl((x, y, z), .62 * t, .2 * t, 'ocre3', 14); cyl((x, y, z + .2 * t), .66 * t, .1 * t, 'vert', 14); cyl((x, y, z + .3 * t), .62 * t, .16 * t, 'sombre', 14)
        cyl((x, y, z + .46 * t), .65 * t, .06 * t, 'jaune', 14); boule((x, y, z + .5 * t), .64 * t, 'ocre', 14, 8, (1, 1, .8), True)
    elif sorte == 'tasse':
        loft([(0, .3 * t, .3 * t, 0), (.35 * t, .46 * t, .46 * t, 0), (.85 * t, .5 * t, .5 * t, 0)], 'ivoire', 14, at=(x, y, z)); cyl((x, y, z + .84 * t), .44 * t, .03, 'sombre', 14)
        tube([(x + .46 * t, y, z + .65 * t), (x + .8 * t, y, z + .6 * t), (x + .78 * t, y, z + .3 * t), (x + .42 * t, y, z + .25 * t)], .06 * t, 'ivoire', 6)
    elif sorte == 'verre':      # un grand verre à paille, sa rondelle de citron au bord
        cyl((x, y, z), .30 * t, 1.0 * t, 'citron', 14, r2=.42 * t); cyl((x, y, z + 1.0 * t), .45 * t, .07 * t, 'ivoire', 14)
        tube([(x + .1 * t, y, z + .95 * t), (x + .22 * t, y, z + 1.5 * t), (x + .42 * t, y, z + 1.62 * t)], .045 * t, C['a'], 6)
        for r, e, m in ((.27, .08, 'citron'), (.2, .11, 'ivoire')): extr([(r * t * math.cos(TAU * i / 14), r * t * math.sin(TAU * i / 14)) for i in range(14)], e * t, m, at=(x - .24 * t, y, z + 1.2 * t))
    elif sorte == 'sac':
        box((x, y, z + .5 * t), (.95 * t, .5 * t, 1.0 * t), C['a'], b=.05); box((x, y - .26 * t, z + .5 * t), (.5 * t, .02, .5 * t), 'creme', b=0)
        tube([(x - .22 * t, y, z + t), (x - .2 * t, y, z + 1.35 * t), (x + .2 * t, y, z + 1.35 * t), (x + .22 * t, y, z + t)], .04 * t, 'ivoire', 5)
    elif sorte == 'bouee':
        A = [(x + .55 * t * math.cos(TAU * i / 16), y, z + .75 * t + .55 * t * math.sin(TAU * i / 16)) for i in range(16)]
        for q in range(4):
            tube([A[(q * 4 + j) % 16] for j in range(5)], .19 * t, (C['a'], 'ivoire')[q % 2], 9)
    elif sorte == 'nuage':
        for dx, dz, r in ((-.62, .52, .36), (0, .66, .55), (.62, .5, .38), (-.25, .4, .36), (.3, .38, .36)):
            boule((x + dx * t, y, z + dz * t), r * t, 'nuage', 12, 8, (1, .72, 1))
    elif sorte == 'vague':
        for j, (m, o) in enumerate((('onde3', 0), ('eau2' if False else 'onde2', .16), ('ecume', .3))):
            P = [(-1.3 + o, 0), (1.3 - o, 0), (1.25 - o, .35), (.7, .5), (.35, .95), (.5, 1.35 - o * .4), (.95, 1.45 - o * .5), (.5, 1.75 - o), (-.15, 1.6 - o), (-.6, 1.05 - o * .6), (-1.2 + o, .45 - o * .3)]
            extr([(a * t, b * t) for a, b in P], .34 - j * .02, m, at=(x, y - j * .05, z))
    else:
        P = [((.62 if i % 2 == 0 else .28) * t * math.cos(TAU * i / 10 + math.pi / 2), (.62 if i % 2 == 0 else .28) * t * math.sin(TAU * i / 10 + math.pi / 2) + .65 * t) for i in range(10)]
        extr(P, .22 * t, 'or_', at=(x, y, z))


@module
def palmier(h=4.2, seed=0):
    r = random.Random(seed + 3); a = r.uniform(0, TAU); d = h * .13
    P = [(d * t * t * math.cos(a), d * t * t * math.sin(a), h * t - .05) for t in (0, .2, .4, .6, .8, 1)]
    tube(P, [.19, .15, .13, .12, .11, .12], 'tronc', 8)
    for i in range(1, 6):
        q = V(P[i]).lerp(V(P[i - 1]), .4); cyl((q.x, q.y, q.z), .155 - .008 * i, .07, 'tronc2', 8)
    c = V(P[-1])
    for i in range(3):
        b = TAU * i / 3 + 1; boule(c + V((.15 * math.cos(b), .15 * math.sin(b), -.1)), .1, 'sombre', 7, 5)
    for i in range(10):
        b = TAU * i / 10 + r.uniform(-.15, .15); u = V((math.cos(b), math.sin(b), 0)); w = V((-u.y, u.x, 0)); L = h * r.uniform(.36, .44); up = .34 if i % 2 else .12
        Q = [c + u * (L * t) + HAUT * (up * L * math.sin(t * math.pi * .72) - L * .5 * t ** 2.4) for t in (0, .28, .55, .8, 1)]
        W = (.05, .30, .34, .24, .02); m = ('feuille', 'vert', 'feuille2')[i % 3]
        for k in range(4):
            for sg in (-1, 1):
                A, B = Q[k], Q[k + 1]; A2 = A + w * sg * W[k] - HAUT * W[k] * .45; B2 = B + w * sg * W[k + 1] - HAUT * W[k + 1] * .45
                emit([A, B, B2, A2], [(0, 1, 2, 3), (3, 2, 1, 0)], [m, 'feuille2'], sens=None, detail=0)


@module
def fougere(seed=0):
    r = random.Random(seed)
    for i in range(9):
        b = TAU * i / 9 + r.uniform(-.2, .2); u = V((math.cos(b), math.sin(b), 0)); w = V((-u.y, u.x, 0)); L = r.uniform(.5, .75)
        Q = [V((0, 0, .02)), u * L * .45 + HAUT * .42, u * L * .85 + HAUT * .4, u * L * 1.15 + HAUT * .12]
        for k in range(3):
            a, c = (.05, .13, .1, .01)[k], (.05, .13, .1, .01)[k + 1]
            emit([Q[k] - w * a, Q[k] + w * a, Q[k + 1] + w * c, Q[k + 1] - w * c], [(0, 1, 2, 3), (3, 2, 1, 0)], ('feuille', 'feuille3', 'vert')[i % 3], sens=None, detail=0)


def verdure(L, seed=0):
    """végétation du thème : (x, y, taille) ; >2 arbre, >1 arbuste, sinon fleurs"""
    A, B = s.C['arbres'], s.C['arbustes']      # l'espèce dépend de la place, pas du niveau : un palmier ne devient pas un cactus à l'amélioration
    for i, (x, y, t) in enumerate(L):
        if t > 2:
            VEGETAUX[A[i % len(A)]](t, (i + seed) % 4, (x, y, 0), i * 67)
        elif t > 1:
            VEGETAUX[B[i % len(B)]](t - .7, (i + seed) % 3, (x, y, 0), i * 50)
        else:
            jardiniere(1.1 * t, seed=i % 3, fleur=('rose', 'citron', 'framboise')[(i + seed) % 3], m=s.C['bo'], at=(x, y, 0))


@module
def cactus(t=2.9, seed=0):
    """cactus candélabre, bras à des hauteurs différentes selon la graine"""
    e = t / 2.9; r = random.Random(seed + 11)
    tube(crv([(0, 0, 0), (0, 0, 1.4 * e), (0, 0, t)], 6), [.24, .27, .27, .26, .25, .2, .07], 'pin2', 9)
    for sg in (-1, 1):
        z, h = r.uniform(.95, 1.5) * e, r.uniform(.8, 1.2) * e; tube(crv([(sg * .18, 0, z), (sg * .56, 0, z + .08), (sg * .68, 0, z + .45 * e), (sg * .68, 0, z + h)], 8), [.13, .15, .16, .16, .16, .15, .14, .11, .04], 'pin3', 8)
    boule((0, 0, t + .02), .11, 'framboise', 7, 4)


VEGETAUX = dict(
    cactus=lambda t, k, at, yaw: cactus(round(t, 1), k, at=at, yaw=yaw),
    palmier=lambda t, k, at, yaw: palmier(round(t * 1.15, 1), k, at=at, yaw=yaw),
    feuillu=lambda t, k, at, yaw: feuillu(t, k, at=at, yaw=yaw), pin=lambda t, k, at, yaw: sapin(t, k, at=at, yaw=yaw),
    sapin=lambda t, k, at, yaw: sapin(t, k, at=at, yaw=yaw),
    fougere=lambda t, k, at, yaw: fougere(k, at=at, yaw=yaw, s=1.1), buisson=lambda t, k, at, yaw: buisson(.45, k, 'rose', at=at, yaw=yaw),
    hibiscus=lambda t, k, at, yaw: buisson(.45, k, 'framboise', at=at, yaw=yaw), herbes=lambda t, k, at, yaw: herbes(k, 'citron', at=at, yaw=yaw, s=1.3))


def sol(x0, x1, y0, y1, n, z=.1):
    """sol qui s'ennoblit avec le niveau"""
    if n <= 2 or s.C['sol'] == 'planches':
        terrasse(x0, x1, y0, y1, z + .03, m=s.C['bo'], m2=s.C['bm'], bord=s.C['bs'])
    else:
        dalle(arrondi(rect(x0, x1, y0, y1), .3), z, s.C['pave'], 'beton2', .9 if n < 5 else .7)


def goulotte(L, r, m, ferme=False, bord='ivoire', n=8):
    """toboggan : demi-tube (ou tube) balayé le long d'une ligne"""
    for dr, sens in ((0, 1), (.03, -1)):      # peau intérieure et peau extérieure, jamais confondues
        _coque(L, r, dr, sens, m, ferme, bord if dr else None, n)


def _coque(L, r, dr, sens, m, ferme, bord, n):
    L = [V(q) for q in L]; vs = []; k = len(L); a0, a1 = (0, TAU) if ferme else (math.pi * .97, TAU + math.pi * .03)
    for i, q in enumerate(L):
        t = (L[min(i + 1, k - 1)] - L[max(i - 1, 0)]).normalized(); w = t.cross(HAUT).normalized(); u = w.cross(t)
        vs += [q + u * r + (w * math.cos(a0 + (a1 - a0) * j / n) + u * math.sin(a0 + (a1 - a0) * j / n)) * (r + dr) for j in range(n + 1)]
    F = [(i * (n + 1) + j, i * (n + 1) + j + 1, (i + 1) * (n + 1) + j + 1, (i + 1) * (n + 1) + j) for i in range(k - 1) for j in range(n)]
    c = [m if (q // n) % 6 < 4 or not ferme else 'ivoire' for q in range(len(F))]
    i = n // 4 if not ferme else 0; A, B, D = (vs[j] for j in F[i][:3]); interieur = (B - A).cross(D - A).dot((L[0] + L[1]) / 2 + HAUT * r - A) > 0
    emit(vs, F if interieur == (sens > 0) else [f[::-1] for f in F], c, [True] * len(F), sens=None, detail=0)
    if bord and not ferme:
        for j in (0, n):
            tube([vs[i * (n + 1) + j] for i in range(k)], .05, bord, 5)


def pieds(L, r, m='ivoire', pas=2.4, libre=None):
    """supports du toboggan, jamais au travers d'un autre"""
    L = [V(q) for q in L]; d = 0
    for a, b in zip(L, L[1:]):
        d += (b - a).length
        if d > pas and a.z > .9:
            if libre is None or libre(a):
                cyl((a.x, a.y, 0), .09, a.z - .02, m, 8); cyl((a.x, a.y, 0), .2, .08, 'beton2', 8)
            d = 0


def volees(x, y0, y1, H, w=.9, m=None):
    """escalier à volées alternées sur deux couloirs (x et x+w) ; arrive au nord. Renvoie le trajet."""
    nb = 1 if H <= 3 else 3 if H <= 7.4 else 5
    r = H / nb; L = []; m = m or s.C['bo']
    for i in range(nb):
        cx = x + (i % 2) * (w + .1); a, b = ((y0, y1), (y1, y0))[i % 2]
        escalier((cx, a, i * r + .05), (cx, b, (i + 1) * r), w - .1, m, s.C['bs'])
        L += [(cx, a, i * r), (cx, b, (i + 1) * r)]
        if i < nb - 1:
            e = 1 if b > a else -1
            bloc(x - w / 2, x + w * 1.5 + .1, min(b, b + e * .95), max(b, b + e * .95), (i + 1) * r - .12, (i + 1) * r, m, b=0)
            L += [(cx, b + e * .5, (i + 1) * r), (x + ((i + 1) % 2) * (w + .1), b + e * .5, (i + 1) * r)]
            for px in (x - w / 2 + .08, x + w * 1.5 + .02):
                box((px, b + e * .87, (i + 1) * r / 2), (.12, .12, (i + 1) * r), s.C['bs'], b=0, detail=0)
    return L


# ---------------------------------------------------------------- entrée du parc
@gabarit('accueil')
def accueil(n):
    """guichets à gauche, passage libre à droite pour ceux qui repartent (x de 1,9 à 5,1)"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    g0, g1 = -l / 2 + .5, 1.55; pas = min(1.9, (g1 - g0) / k); x0 = -s.l * .12 - pas * (k - 1) / 2; x0 = max(g0 + pas / 2, min(x0, g1 - pas * (k - .5)))
    y = F + 1.75 + (.35 if n > 2 else 0); H = (2.5, 2.7, 3.0, 3.2, 3.3)[n - 1]
    a, b = x0 - pas / 2 - .25, x0 + pas * (k - .5) + .25
    fond = min(p / 2, y + 2.4 + .3 * n); large = n > 1 and C['monde'].get('dalle')
    sol(max(a - .5 - .5 * (n == 2), -l / 2), 5.2 if large else b + .4, F + .3, fond, n, .06)
    if n > 1 and not large: aplat(rect(b + .45, 5.2, F + .3, fond), .01, C['pave'])      # la sortie du parc passe ici, au ras du sol
    for i in range(k):
        x = x0 + i * pas - .2
        with part('Guichet'):
            guichet(.86, C['a'] if i % 2 == 0 else C['b'], at=(x, y, .06)); employe(x, y + .55, .06)
        # le visiteur paie devant, puis passe par le couloir à droite de son guichet
        place((x, y - .62, 0), [(x, y - .62, 0)], [(x + pas / 2, y - .66, 0), (x + pas / 2, fond + .25, 0), (x + pas / 2, fond + .5, 0)], cap=0, mode='guichet', vers_parc=True)
    if C['monde'].get('dalle'):
        # Le sas et le bandeau couvrent aussi le passage de sortie, libre au sol.
        with part('Portique orbital'):
            haut = min(s.h - .95, 3.32 + .27 * (n - 1))
            largeur = l / 2 - .7
            for cote in (-1, 1):
                pied = cote * largeur
                bloc(pied - .32, pied + .32, y - .78, y + 1.15, 0, haut, 'ivoire', b=.12)
                for h in (.48, haut - .6):
                    box((pied, y - .01, h), (.73, 2.04, .35), C['a'], b=.07)
                box((pied, y - .81, haut / 2), (.24, .12, haut - 1.6), C['b'])
                poutre((pied, y, haut - 1), (pied * .69, y, haut), .45, .6, C['toit'])
            for h, epaisseur, bord, couleur in ((haut - .19, .23, .36, C['toit']), (haut, .16, .45, C['b']), (haut + .23, .36, .55, 'ivoire')):
                box((0, y + .17, h), (2 * (largeur + bord), 2.65 + n * .15, epaisseur), couleur, b=.1)
            enseigne(s.titre, 6.4, .94, C['nuit'], lum=True, at=(0, y - 1.24 - .08 * n, haut))
            with part('Insigne de la station'):
                cyl((0, y + .17, haut + .4), 1.43, .14, C['a'], 32)
                cyl((0, y + .17, haut + .54), 1.21, .08, C['nuit'], 32)
                etoile = []
                for j in range(10):
                    rayon = 1.04 if j % 2 == 0 else .47
                    angle = TAU * j / 10 + math.pi / 2
                    etoile.append((rayon * math.cos(angle), y + .17 + rayon * math.sin(angle)))
                prisme(etoile, haut + .62, haut + .72, 'or_', 'citron')
                for signe in (-1, 1):
                    for j in range(3):
                        box((signe * (2.18 + j * 1.52), y + .17, haut + .455),
                            (1.34, 1.97, .1), C['toit'], b=.04)
                    box((signe * (largeur - .03), y + .17, haut + .45),
                        (.5, 2.64, .1), C['a'], b=.04)
            for cote in (-1, 1):
                for j in range(1 + n):
                    box((cote * (3.6 + j * .37), y - 1.21 - .08 * n, haut + .2), (.19, .14, .29), C['a'])
        return
    with part('Structure'):
        if n == 1:
            poteaux([(a, y + .95), (b, y + .95), (a, y - .3), (b, y - .3)], 0, H)
            with part('Fronton d’entrée'):
                cote = 5.25
                poutre((a, y, H + .35), (cote, y, H + .35), .45, .54, C['bo'])
                poutre((cote, F + .75, H + .35), (cote, y, H + .35), .38, .44, C['bo'])
                enseigne(s.titre, 4.2, .8, C['nuit'], at=((a + cote) / 2, y - .1, H + 1.03))      # debout sur la poutre : le portail ne la coupe pas
        else:
            murs(a, a + .3, y - .3, y + 1.2, .06, H, C['bs'], C['bo'], C['bm'])
            poteaux([(b, y - .35), (b, y + 1.15), (a + .15, y - .35)], 0, H - .03 * (n == 2), C['bs'], .16)
    with part('Toiture'):
        if n <= 2:
            toile(a - .25, b + .25, y - .75, y + 1.3, H - .1, H + .45, C['a'] if n == 1 else C['b'])
            if n == 2:
                [fanion(x, y + 1.2, H + .4, C['c']) for x in (a, b)]
        elif n == 3:
            toile(a - .4, b + .4, y - 1.2, y + 1.6, H - .15, H + .7, C['a']); [fanion(x, y + 1.5, H + .65, C['c']) for x in (a, (a + b) / 2, b)]
        else:
            r = (b - a) / 4 + .55
            for q in (0, 1):
                chapiteau(a + (b - a) * (.25 + .5 * q), y + .35, r, H, 1.5 + .3 * (n - 4), C['a'] if q == 0 else C['b'])
                fanion(a + (b - a) * (.25 + .5 * q), y + .35, H + 1.5 + .3 * (n - 4), C['c'])
            poteaux([(a, y + 1.5), (x0 + pas * (k // 2) - .3, y + 1.5), (b + .13, y + 1.5)], 0, H, 'ivoire', .16)
    # le portail au-dessus du passage libre
    X0, X1, py = 1.75, 5.25, F + .75
    Z = min(s.h - 1.55, (2.9, 3.1, 3.4, 3.8, 4.1)[n - 1])
    with part('Portail'):
        if n < 4:
            poteaux([(X0, py), (X1, py)], 0, Z, C['bs'], .22 + .03 * n); poutre((X0 - .25, py, Z - .1), (X1 + .25, py, Z - .1), .24, .26, C['bo'])
            if n > 1 or C['monde'].get('dalle'): enseigne(s.titre, 3.1, .56, C['nuit'], at=((X0 + X1) / 2, py - .16, Z - .48))      # au départ, le fronton porte déjà le nom
            if n > 1:
                guirlande((X0, py - .1, Z), (X1, py - .1, Z), .3, 9, True)
        else:
            for x in (X0 - .05, X1 + .1):
                soubassement(x - .35, x + .35, py - .35, py + .35, .7); loft([(.6, .34, .34, 0), (Z * .75, .27, .27, 0), (Z, .32, .32, 0)], 'ivoire', 12, at=(x, py, 0))
                for t in range(3):
                    cyl((x, py, 1.0 + t * .85), .345 - .02 * t, .3, C['a'], 12)
                chapiteau(x, py, .62, Z, .66, C['b'], n=8, bord=.2)
            tube([(X0, py, Z - .5), ((X0 * 3 + X1) / 4, py, Z + .15), ((X0 + X1) / 2, py, Z + .35), ((X0 + X1 * 3) / 4, py, Z + .15), (X1, py, Z - .5)], .17, C['a'], 8)
            enseigne(s.titre, 3.0, .62, C['nuit'], lum=n == 5, at=((X0 + X1) / 2, py - .2, Z - .5))
            if n == 5:
                totem(s.i.get('totem', C['totem']), ((X0 + X1) / 2, py, Z + .42), .62)
    if n > 1:
        verdure([(a - .1, F + .6, .8)] + ([(X1 + .8, F + .9, .8) if n < 4 else (X1 + .89, F + .9, .55)] if n > 2 else []) + ([(l / 2 - .7, p / 2 - .8, 2.9)] if n > 2 else []) + ([(-l / 2 + .6, p / 2 - .7, 3.2)] if n > 3 else []), n)
    if n > 3:
        [drapeau(C[c], 4.2 + .4 * (n - 4), at=(x, F + .5, 0)) for x, c in ((X1 + .9, 'c'),)]


# ---------------------------------------------------------------- cabines : vestiaires, sanitaires, essayage
@gabarit('cabines')
def cabines(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    e = 1.3; fond = min(k, int((l - .5) / e)); cote = k - fond; g, d = (cote + 1) // 2, cote // 2
    yb = p / 2 - .75; H = (2.1, 2.2, 2.35, 2.5, 2.6)[n - 1]; larg = max(fond * e, 2.6); bx = larg / 2
    lave = s.i['role'] == 'toilet' and n > 2 and not d      # les lavabos restent sur le plancher
    sol(-l / 2 + .15 if cote else -bx - .4, l / 2 - .15 if cote or lave else bx + .4, F + .5 if n > 2 else yb - 2.6, p / 2 - .05, n)
    m = [C['a'], C['b'], C['c']]; eau = s.i['role'] == 'toilet'

    def cabine(x, y, yaw, c):
        """trois murs, un toit, un rideau tiré sur le côté : on entre par devant"""
        q = Matrix.Rotation(R(yaw), 3, 'Z'); T = lambda a, b, z: V((x, y, 0)) + q @ V((a, b, z)); r = q.to_4x4()
        for c0, d0, w in (((-.6, 0, H / 2), (.07, 1.15, H), C['bo']), ((.6, 0, H / 2), (.07, 1.15, H), C['bo']), ((0, .56, H / 2), (1.2, .07, H), C['bm'])):
            box(T(*c0), d0, w, rot=r.to_3x3(), b=0, detail=0)
        box(T(-.42, -.56, H * .52), (.3, .06, H * .8), 'ivoire' if eau else c, rot=r.to_3x3(), b=.02, detail=0)
        box(T(0, -.6, H - .1), (1.27, .09, .22), c, rot=r.to_3x3(), b=.02, detail=0)
        if eau:
            box(T(0, .35, .25), (.4, .42, .5), 'ivoire', rot=r.to_3x3(), b=.05)
        if n < 3:
            a = R(28)
            for sg in (-1, 1):
                box(T(sg * .34, 0, H + .2), (.78, 1.4, .07), c if n == 2 else C['toit'], rot=(r.to_3x3() @ Matrix.Rotation(sg * a, 3, 'Y')), b=0, detail=0)

    with part('Cabines'):
        for i in range(fond):
            x = (i - (fond - 1) / 2) * e; cabine(x, yb, 0, m[i % 3])
            ya = yb - (.12 if eau else 0)      # debout devant la cuvette, pas dedans
            if n < 3: place((x, ya, 0), [(x * .55, yb - 1.9, 0), (x, yb - 1.35, 0), (x, ya, 0)], [(x, yb - 1.35, 0), (x * .55 + .4, yb - 1.9, 0)], cap=180, mode='cabine')
            else:          # au ras des portes : ni les cabines de côté ni le lavabo ne coupent le passage
                q = max(-l / 2 + 2.0, min(l / 2 - 2.0, x)); w = max(-l / 2 + 2.0, min(l / 2 - 2.0, x * .55)); place((x, ya, 0), [(w, yb - 1.9, 0), (q, yb - 1.08, 0), (x, yb - 1.08, 0), (x, ya, 0)], [(x, yb - 1.08, 0), (q, yb - 1.08, 0), (min(l / 2 - 2.0, w + .4), yb - 1.9, 0)], cap=180, mode='cabine')
        for q, sg in ((g, -1), (d, 1)):
            for i in range(q):
                x, y = sg * (l / 2 - .85), yb - 2.2 - i * e; cabine(x, y, 90 * sg * -1, m[(i + 1) % 3])
                xa = x - sg * (.12 if eau else 0)
                place((xa, y, 0), [(-1.35, F + 2.35, 0), (sg * (l / 2 - 2.5), y, 0), (xa, y, 0)], [(sg * (l / 2 - 2.5), y, 0), (1.35, F + 2.35, 0)], cap=-90 * sg, mode='cabine')      # on contourne la jardinière du parvis
    with part('Toiture'):
        if n >= 3:
            y0 = yb - .95; (verriere if n == 4 else toit_pente)(-bx - .2, bx + .2, y0, p / 2, H + .12, H + .75, **(dict(n=max(3, fond)) if n == 4 else dict(m=C['toit'] if n == 3 else C['a'], joint=C['toitj'] if n == 3 else 'ivoire')))
            for q, sg in ((g, -1), (d, 1)):
                if q:
                    x = sg * (l / 2 - .8); y1 = yb - 2.2 + e / 2; y0 = y1 - q * e
                    toile(x - .85, x + .85, y0, y1, H + .1, H + .35, C['a'] if n == 3 else C['b'], pas=.42, feston=False)
        if n == 5:      # un fronton et des fanions, posés devant la toiture : rien ne la traverse
            y0 = yb - 1.12; poutre((-bx - .25, y0, H + .06), (bx + .25, y0, H + .06), .12, .2, 'ivoire', 0); t = max(.9, min(1.5, s.h - H - .7))
            extr([(-1.9, H + .17), (1.9, H + .17), (0, H + .17 + t)], .14, C['b'], at=(0, y0 + .07, 0)); extr([(t * .2 * math.cos(TAU * i / 16), t * .2 * math.sin(TAU * i / 16)) for i in range(16)], .06, 'ivoire', at=(0, y0 - .03, H + .17 + t * .36))
            [fanion(x, y0, z, C[c]) for x, z, c in ((-bx + .1, H + .15, 'c'), (0, H + .1 + t, 'a'), (bx - .5, H + .15, 'c'))]
    with part('Équipement'):
        if n > 1:
            enseigne(s.i['titre'].upper()[:20], 2.6, .46, C['nuit'], at=(0, yb - .75 - (0, .3, .3, .48)[max(0, n - 2)], H + (.45 if n < 3 else .0 if n < 5 else -.26)))
        if n > 2 and not eau:
            casier(3 if l < 10 else 4, 2, n, C['a'], C['c'], C['b'], at=(-l / 2 + 1.0, F + 2.2, .1)) if not cote else None
        if n > 2:
            jardiniere(.9, .5, .4, 1, 'rose', C['bo'], at=(0, F + .85, .1)); VEGETAUX[C['arbustes'][0]](.5, 0, (0, F + .85, .4), 20) if n < 5 else None
        if eau and n > 2:
            x = l / 2 - .84 if not d else 0
            if not d:
                box((x, yb - 1.7, .5), (1.4, .5, .8), 'beton'); box((x, yb - 1.7, .92), (1.5, .56, .07), 'ivoire'); [cyl((x + t, yb - 1.72, .95), .17, .012, 'eau2', 10) for t in (-.36, .36)]
    verdure([(-l / 2 + .55, F + .9, .7), (l / 2 - .55, F + .9, .7)] if n > 2 else [(min(l / 2 - .5, bx + .95), yb - 2.0, 1.2)], n)
    if n > 3:
        [lampadaire(at=(sg * (l / 2 - 1.1), F + .62, 0)) for sg in (-1, 1)]


# ---------------------------------------------------------------- comptoirs : restauration rapide, boissons, boutique
def medaillon(n, y, z):
    """Enseigne en relief, inclinée vers la caméra, ancrée par son pied en (0, y, z)."""
    from traces import insigne
    contour, fond, face = insigne(s.i['motif'])
    C = s.C
    r = (.52, .60, .67, .75, .83)[n - 1]
    pente = -24
    co, si = math.cos(R(pente)), math.sin(R(pente))

    def point(x, profondeur, hauteur):
        return (r * x, y + r * (co * profondeur - si * (1 + hauteur)),
                z + r * (si * profondeur + co * (1 + hauteur)))

    def relief(points, recul, ep, mat):
        extr([(r * x, r * h) for x, h in points], r * ep, mat,
             at=point(0, recul, 0), rot=(pente, 0, 0))

    with part('Cadre de l’insigne'):
        relief(cercle(0, 0, 1, 24), 0, .18, 'ivoire' if n < 4 else 'or_')
        relief(cercle(0, 0, .87, 24), -.11, .05, C[fond])
        if n >= 3:
            for sens in (-1, 1):
                ruban = [(sens * x, h) for x, h in ((.8, .21), (1.63, .37), (1.44, 0),
                                                       (1.63, -.32), (.8, -.2))]
                relief(ruban, .13, .12, C['a'])
        if n >= 4:
            for k in range(16 if n == 5 else 8):
                angle = TAU * k / (16 if n == 5 else 8)
                boule(point(.93 * math.cos(angle), -.09, .93 * math.sin(angle)),
                      r * .05, 'lueur' if n == 5 else 'ivoire', 7, 4)
    with part('Motif en relief'):
        relief([(x * .79, h * .79) for x, h in contour], -.19, .12, C[face])


@gabarit('kiosque', 'boutique')
def kiosque(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    magasin = s.i['role'] == 'shop'; pas = min(1.45, (l - 1.6) / k); w = max((2.0, 2.8, 3.6, 4.4, 5.2)[n - 1], k * pas + .7); w = min(w, l - .5)
    y = F + 2.35; D = min(p / 2 - .15 - y, (1.5, 1.7, 2.1, 2.4, 2.7)[n - 1]); H = (2.2, 2.35, 2.5, 2.7, 2.8)[n - 1]
    sol(-w / 2 - (.3 if n < 3 else .5), w / 2 + (.3 if n < 3 else .5), F + .4, y + D + .1, n)
    X = [(i - (k - 1) / 2) * pas for i in range(k)]
    for x in X:
        place((x, y - .72, 0), [(x - .1, F + .3, 0), (x - .1, y - 1.0, 0), (x, y - .72, 0)], [(x + .35, F + .75, 0), (x + .35, F + .3, 0)], cap=0, mode='guichet'); employe(x, y + .62, .1)
    if n == 1:
        with part('Triporteur'):
            box((0, y, .72), (1.7, .72, .62), C['a'], b=.05); box((0, y - .01, 1.06), (1.82, .84, .07), 'ivoire'); box((0, y - .375, .72), (1.3, .02, .32), 'creme', b=0)
            for x in (-.6, .6):
                cyl_ = [(x + .0, y - .4 + .0, .3)]; tube([(x, y - .42, .3), (x, y - .34, .3)], .3, 'anthracite', 12); tube([(x, y - .435, .3), (x, y - .42, .3)], .13, 'or_', 8)
            for x, m in ((-.5, 'rose'), (-.15, 'menthe'), (.2, 'citron'), (.55, 'creme')):
                cyl((x, y + .1, 1.09), .13, .1, m, 9)
        parasol(C['b'], 1.25, 2.3, at=(.0, y + .55, 0)); verdure([(w / 2 + .1, y + .9, .7)], 1)
        if 'motif' in s.i:
            with part('Mât du parasol'):
                cyl((0, y + .55, 2.58), .046, .17, C['bs'], 8)
                cyl((0, y + .55, 2.73), .14, .065, C['a'], 10)
            medaillon(n, y + .55, 2.79)
        return
    with part('Comptoir'):
        bloc(-w / 2, w / 2, y - .22, y + .28, .1, 1.0, C['bo']); m = max(3, round(w / .42))
        for i in range(m):
            box((-w / 2 + (i + .5) * w / m, y - .235, .55), (w / m - .05, .04, .78), (C['a'], 'creme')[i % 2], b=0, detail=0)
        bloc(-w / 2 - .09, w / 2 + .09, y - .34, y + .34, 1.0, 1.08, 'ivoire')
        for i, x in enumerate(X):
            box((x + .3, y, 1.25), (.3, .05, .24), 'noir', rot=(-12, 0, 0), b=0); cyl((x - .3, y, 1.08), .1, .18, ('rose', 'citron', 'menthe', 'orange')[i % 4], 8)
    with part('Structure'):
        murs(-w / 2, w / 2, y + D - .18, y + D, .1, H, C['bs'], C['bo'], C['bm'])
        for sg in (-1, 1):
            murs(sg * w / 2 - .08, sg * w / 2 + .08, y + .3, y + D - .1, .1, H, C['bs'], C['bo'], C['bm'])
        poteaux([(-w / 2, y - .44), (w / 2, y - .44)], .05, H, C['bs'])
        for i in range(max(2, int(w / .9))):
            z = 1.35 + .5 * (i % 2); x = -w / 2 + .5 + i * .8
            if x < w / 2 - .3:
                box((x, y + D - .3, z), (.6, .22, .05), 'clair', b=0); [box((x - .2 + .2 * j, y + D - .3, z + .12), (.13, .13, .2), (C['a'], C['c'], C['b'])[(i + j) % 3], b=0, detail=1) for j in range(3)]
    with part('Toiture'):
        if n == 2:
            toit_pente(-w / 2 - .2, w / 2 + .2, y - .1, y + D + .15, H + .45, H + .05, C['toit'], joint=C['toitj'])
        elif n == 3:
            toit_deux(-w / 2, w / 2, y - .1, y + D, H, 1.0, C['toit'], deb=.25, joint=C['toitj']); extr([(-w / 2, H), (w / 2, H), (0, H + 1.0)], .1, C['bm'], at=(0, y - .05, 0))
        else:
            bloc(-w / 2 - .2, w / 2 + .2, y - .2, y + D + .1, H, H + .22, 'ivoire'); zz = H + .22
            if n == 5:
                murs(-w * .3, w * .3, y + .35, y + D - .1, zz, zz + 1.25, 'ivoire', 'ivoire', 'creme'); [fenetre(.7, .7, at=(x, y + .3, zz + .68)) for x in (-w * .17, w * .17)]
                toit_deux(-w * .3, w * .3, y + .35, y + D - .1, zz + 1.25, .75, C['toit'], deb=.25, joint=C['toitj']); extr([(-w * .3, zz + 1.25), (w * .3, zz + 1.25), (0, zz + 2.0)], .1, 'creme', at=(0, y + .4, 0))
            else:
                garde([(-w / 2, y + D, zz), (-w / 2, y - .1, zz), (w / 2, y - .1, zz), (w / 2, y + D, zz)], .5, 'ivoire', C['a'])
    with part('Auvent'):
        toile(-w / 2 - .15, w / 2 + .15, y - 1.15, y - .15, H - .32, H + .05, C['a'], pas=.45)
    t = s.i.get('totem', 'sac' if magasin else 'cornet' if s.i['role'] == 'food' else 'tasse')
    if n >= 3:
        panneau = (0, y - .3 if n > 3 else y - .46, H + (.42 if n == 3 else .48))
        if 'motif' in s.i:
            panneau = (0, y - 1.02, panneau[2])
        enseigne(s.i['titre'].upper()[:20], min(w - .4, 3.4), .5, C['nuit'], lum=n == 5, at=panneau)
    if 'motif' in s.i:
        with part('Support de l’insigne'):
            if n == 2:
                # L'axe du mât est à 45 cm de la rive du toit en pente.
                axe = y + .35
                appui = H + .45 - .4 * .45 / (D + .25)
                cyl((0, axe, appui), .075, .29, C['bs'], 8)
                cyl((0, axe, appui + .28), .17, .08, C['a'], 10)
                pied = appui + .35
            else:
                # Deux montants partent de l'auvent. Le disque recule derrière la
                # plaque pour dégager le nom dans la projection à 46° du jeu.
                _, mur, centre = panneau
                axe, pied = y - .8, centre + .33
                for x in (-1.04, 1.04):
                    bloc(x - .05, x + .05, mur + .015, mur + .085, H - .29, centre - .23, C['bs'], b=.012)
                bloc(-.23, .23, mur + .02, axe + .11, centre + .245, pied, C['bs'], b=.012)
        medaillon(n, axe, pied)
    elif n == 2:
        totem(t, (w / 2 - .5, y + .4, H + .32), .55)
    if n >= 4:
        if 'motif' not in s.i:
            with part('Totem'):
                q = -w / 2 + .75; totem(t, (q, y + .35, H + .22), .8 + .25 * (n - 4)) if n == 4 else totem(t, (w / 2 - .55, y + .15, H + .25), .8)
        guirlande((-w / 2 - .3, F + .55, 2.6), (w / 2 + .3, F + .55, 2.6), .35, 11); poteaux([(-w / 2 - .3, F + .55), (w / 2 + .3, F + .55)], 0, 2.65, C['bs'], .1)
    if n >= 3:
        verdure([(-w / 2 - .1, y - .75, .6), (w / 2 + .1, y - .75, .6)] + ([(-l / 2 + .5, p / 2 - .7, 2.8)] if n > 3 and l - w > 1.6 else []), n)


# ---------------------------------------------------------------- repas assis
@gabarit('restaurant')
def restaurant(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    D = (1.7, 2.2, 2.4, 2.5, 2.7)[n - 1]; H = (2.2, 2.5, 2.6, 2.8, 3.0)[n - 1]; w = min(l - .6, (3.4, 5.8, 7.4, 8.8, 10.8)[n - 1]); yk = p / 2 - .15 - D
    tables = -(-k // 4); par = min(tables, max(1, int((l - .6) / 2.55))); rangs = -(-tables // par); T = max(par * 2.55, 3.2)
    y1 = yk - (.35 if n == 2 else .15); y0 = max(F + .55, y1 - rangs * 2.35 - .5)
    sol(-max(T, w) / 2 - .15, max(T, w) / 2 + .15, y0, p / 2 - .05, n)
    ch = ('corail', 'turquoise')[n % 2]; reste = k; zt = .13 if n <= 2 or s.C['sol'] == 'planches' else .11      # dessus du sol : le dallage est plus bas que le plancher
    for t in range(tables):
        r, c = divmod(t, par); ici = min(par, tables - r * par); x = (c - (ici - 1) / 2) * 2.55; y = y1 - 1.35 - r * 2.35
        nb = min(4, reste); reste -= nb
        table_ronde(C['a'] if (r + c) % 2 else C['b'], ch=4, at=(x, y, zt))
        if n < 3: parasol(C['c'] if (r + c) % 2 else C['a'], at=(x, y, .13))      # pièce à part : la table reste un siège de moins de 1,15 m
        for i in range(nb):
            a = TAU * i / 4 + .5; sx, sy = x + .72 * math.cos(a), y + .72 * math.sin(a); ax, ay = x + 1.26 * math.cos(a), y + 1.26 * math.sin(a); ya = y - 1.18
            seat = (sx, sy, zt - .07)
            place(seat, [(x - 1.27 if math.cos(a) < 0 else x + 1.27, ya, 0), (ax, ay, 0), seat], [(ax, ay, 0), (x + 1.27 if math.cos(a) > 0 else x - 1.27, ya, 0)], pose='assis', cap=(270 - math.degrees(a)) % 360, mode='table')
    with part('Cuisine'):
        murs(-w / 2, w / 2, yk + .35, p / 2 - .15, .1, H, C['bs'], C['bo'] if n < 4 else 'ivoire', C['bm'] if n < 4 else 'creme'); bloc(-w / 2, w / 2, yk, yk + .4, .1, 1.0, C['bm']); bloc(-w / 2 - .06, w / 2 + .06, yk - .06, yk + .42, 1.0, 1.07, 'ivoire')
        if n > 2:
            for i in range(int(w / 1.1)):
                box((-w / 2 + .6 + i * 1.1, yk + .32, 1.75), (.85, .06, .8), 'lueur' if i % 2 else 'chaud', b=.02)
        [employe(x, yk + .2 + .35, .1) for x in ((0,) if n < 3 else (-w / 4, w / 4))]
        box((w * .3, yk + .15, 1.2), (.5, .35, .25), 'argent'); cyl((-w * .3, yk + .15, 1.07), .16, .22, C['a'], 9)
    with part('Toiture'):
        if n <= 2:
            toile(-w / 2 - .3, w / 2 + .3, yk - (.25 if n == 1 else .4), p / 2, H, H + .5, C['a'])
        elif n == 3:
            toit_pente(-w / 2 - .3, w / 2 + .3, yk - .3, p / 2 + .05, H - .1, H + .5, C['toit'], joint=C['toitj'])
        else:
            toit_deux(-w / 2, w / 2, yk + .1, p / 2 - .47, H, 1.25 + .25 * (n - 4), C['paille'], 'clair', .45, .22, .5, C['paille2'])
            extr([(-w / 2, H), (w / 2, H), (0, H + 1.25 + .25 * (n - 4))], .1, C['bm'], at=(0, yk + .3, 0))
            if n == 5:
                cyl((-w * .32, yk + 1.7, H + .3), .3, 1.7, 'roche', 8)
    if n >= 4:      # paillote ouverte au-dessus de la terrasse : poteaux et guirlandes, la vue reste dégagée
        with part('Pergola'):
            q = min(l / 2 - .12, T / 2 + .52); poteaux([(-q, y0 + .2), (q, y0 + .2), (-q, y1 - .1), (q, y1 - .1)], 0, 2.7, C['bs'], .13)
            for t in range(4):
                guirlande((-q, y0 + .2 + (y1 - y0 - .3) * t / 3, 2.65), (q, y0 + .2 + (y1 - y0 - .3) * t / 3, 2.65), .3, 11)
            [poutre((x, y0 + .2, 2.7), (x, y1 - .1, 2.7), .1, .14, C['bo']) for x in (-q, q)]
    if n > 3:      # l'enseigne pend sous la rive du toit, devant le pignon : dessous, elle ne se voyait pas
        with part('Toiture'): [tube([(x, yk - .47, H + .4), (x, yk - .3, H + (1.25 + .25 * (n - 4)) * (1 - 1.2 / (w / 2)) + .08)], .025, 'noir', 5) for x in (-1.2, 1.2)]
    if n > 1:
        enseigne(s.i['titre'].upper()[:20], min(w - .5, 3.6), .52, C['nuit'], lum=n == 5, at=(0, (yk - .5) if n < 3 else yk - .52, H + (.05 if n < 3 else .1 if n == 3 else .25)))
    if n > 2:
        verdure([(-l / 2 + .42, y1 - 1, .7), (l / 2 - .42, y1 - 1, .7), (-l / 2 + .55, p / 2 - .6, 2.05)][:3 if n == 4 else 2], n)
    if n == 5:
        totem(s.i.get('totem', 'burger'), (w * .32, yk + 1.4, H + .78), .75)


# ---------------------------------------------------------------- repos
@gabarit('transats', 'repos')
def transats(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    par = min(k, max(3, min(int((l - 1.6) / 1.15), (4, 3, 4, 5, 6)[n - 1]))); rangs = -(-k // par); w = par * 1.15 + 1.4
    X = lambda c, m: (c - (m - 1) / 2) * 1.15 + (.45 if c >= m / 2 else -.45) + (.0 if m % 2 == 0 else -.575 if c >= m / 2 else -.575)
    prof = 2.25; y1 = p / 2 - .9; bas = y1 - rangs * prof
    z = 0 if n == 1 else .13
    if n == 1:
        prisme(arrondi(rect(-w / 2 - .3, w / 2 + .3, y1 - 2.3, y1 + .4), .8, 5), -.05, .05, 'sable', 'sable')
    else:
        terrasse(-w / 2 - .25, w / 2 + .25, bas - .05, y1 + .55, .13, m=C['bo'], m2=C['bm'], bord=C['bs'])
    for i in range(k):
        r, c = divmod(i, par); ici = min(par, k - r * par); x = X(c, ici); y = y1 - .75 - r * prof
        transat((C['a'], C['b'], C['c'])[(c + r) % 3], at=(x, y, z)); q = (x, y - .28, z - .22); dev = y - 1.12
        al = 0; place(q, [(al, bas - .3, 0), (al, dev, 0), (x, dev, 0), (x, y - .78, 0), q], [(x, y - .78, 0), (x, dev, 0), (al, dev, 0), (al, bas - .3, 0)], pose='allonge', cap=180, mode='repos')
    if n >= 2:
        for r in range(rangs):
            for c in range(0, par, 2):
                x = X(c, par) + .575
                if n < 5 and x < w / 2 - .3 and abs(x + (.575 if par % 2 else 0)) > .4:
                    parasol((C['a'], C['b'], C['c'])[(c // 2 + r) % 3], 1.0, 2.15, at=(x, y1 - .55 - r * prof, z))
    if n >= 3:
        garde([(-w / 2 - .2, bas + .3, z), (-w / 2 - .2, y1 + .5, z), (w / 2 + .2, y1 + .5, z), (w / 2 + .2, bas + .3, z)], .8, C['bs'], 'clair', corde=True); [cyl((x, y1 + .1, z), .22, .5, C['bo'], 9) for x in (-w / 2 + .1, w / 2 - .1)[n > 3:]]
    if n >= 4:
        with part('Bar du solarium'):
            bloc(-w / 2 + .06, -w / 2 + 1.5, y1 - .1, y1 + .32, z, 1.0, C['bo']); bloc(-w / 2, -w / 2 + 1.56, y1 - .18, y1 + .38, 1.0, 1.07, 'ivoire')
    if n == 5:
        with part('Voiles'):
            for j, x in enumerate((-w / 3, 0, w / 3)):
                a, b, c, d = (x - w / 6, y1 + .5, 3.4), (x + w / 6, y1 + .5, 2.8), (x + w / 6, bas + .6, 3.2), (x - w / 6, bas + .6, 2.6)
                P = [a, b, c, d, ((a[0] + c[0]) / 2, (a[1] + c[1]) / 2, 2.75)]; f = [(3, 2, 4), (2, 1, 4), (1, 0, 4), (0, 3, 4)]; emit(P, f, (C['a'], 'creme', C['b'])[j], sens=(0, 0, 1), detail=0); emit([(u, v, h - .04) for u, v, h in P], f, (C['a'], 'creme', C['b'])[j], sens=(0, 0, -1), detail=0)
            poteaux([(-w / 2, y1 + .5), (-w / 6, y1 + .5), (w / 6, y1 + .5), (w / 2, y1 + .5)], 0, 3.45, 'ivoire', .09)
    if n > 1:
        # un arbre seulement s'il pousse à côté du plancher : jamais au travers des parasols ni des voiles
        arbre = lambda t: t if l / 2 - .5 > w / 2 + .9 else .7
        verdure([(-l / 2 + .5, y1 - .4, 1.2 if n < 3 else arbre(3.0)), (l / 2 - .5, y1 - .4, 1.2 if n < 4 else arbre(3.4))] + ([(w / 2 + .5, bas + .2, .7)] if l - w > 1.6 else []), n)


# ---------------------------------------------------------------- eau
def galet(cx, cy, a, b, seed=0, n=36, e=2.6, creux=.05):
    """contour doux, entre l'ellipse et le rectangle"""
    P = []
    for i in range(n):
        t = TAU * i / n; c, q = math.cos(t), math.sin(t); k = 1 - creux * (1 + math.sin(3 * t + seed)) * .8
        P.append((cx + a * k * math.copysign(abs(c) ** (2 / e), c), cy + b * k * math.copysign(abs(q) ** (2 / e), q)))
    return P


def coupe(P, x):
    """ordonnées (bas, haut) du contour à l'abscisse x"""
    Y = [a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]) for a, b in zip(P, P[1:] + P[:1]) if (a[0] - x) * (b[0] - x) <= 0 and a[0] != b[0]]
    return (min(Y), max(Y)) if Y else (min(p[1] for p in P), max(p[1] for p in P))


def contourner(L, obstacles):
    """plus court trajet entre deux points qui passe à côté des obstacles (x, y, rayon), sans quitter le terrain"""
    a, b = tuple(L[0]), tuple(L[-1]); X, Y = s.l / 2 - .25, s.p / 2 - .25
    def libre(u, v):
        m = math.dist(u[:2], v[:2])
        for x, y, r in obstacles:
            k = max(0, min(1, ((x - u[0]) * (v[0] - u[0]) + (y - u[1]) * (v[1] - u[1])) / max(1e-6, m * m)))
            if math.dist((x, y), (u[0] + (v[0] - u[0]) * k, u[1] + (v[1] - u[1]) * k)) < min(r * .97, math.dist((x, y), u[:2]) * .98, math.dist((x, y), v[:2]) * .98): return False
        return True
    if libre(a, b): return [a, b]
    N = [a, b] + [(x + r * 1.15 * math.cos(TAU * i / 8), y + r * 1.15 * math.sin(TAU * i / 8), b[2]) for x, y, r in obstacles for i in range(8)]
    N = N[:2] + [q for q in N[2:] if abs(q[0]) < X and abs(q[1]) < Y and all(math.dist(q[:2], o[:2]) > o[2] for o in obstacles)]
    cout, vient, reste = {0: 0}, {}, set(range(len(N)))
    while reste:
        i = min(reste, key=lambda q: cout.get(q, 1e9)); reste.discard(i)
        if i == 1 or i not in cout: break
        for j in reste:
            c = cout[i] + math.dist(N[i][:2], N[j][:2])
            if c < cout.get(j, 1e9) and libre(N[i], N[j]): cout[j], vient[j] = c, i
    if 1 not in vient: return [a, b]
    C, i = [1], 1
    while i: i = vient[i]; C.append(i)
    return [N[i] for i in C[::-1]]


def repartir(P, k, marge=.75, vides=()):
    """k points bien espacés dans un contour, hors des obstacles (x, y, rayon) ; renvoie aussi l'espacement"""
    Q = decale(P, -marge); x0, x1, y0, y1 = min(p[0] for p in Q), max(p[0] for p in Q), min(p[1] for p in Q), max(p[1] for p in Q); d = 3.4
    while d > .5:
        L = []; j = 0; y = y0 + d * .25
        while y <= y1:
            x = x0 + d * (.25 if j % 2 else .7)
            while x <= x1:
                if dans(Q, x, y) and all(math.hypot(x - a, y - b) > r + .5 for a, b, r in vides):
                    L.append((x, y))
                x += d
            y += d * .87; j += 1
        if len(L) >= k:
            pas = len(L) / k
            return [L[int(i * pas)] for i in range(k)], d
        d *= .96
    raise ValueError(f'{k} places ne tiennent pas dans le bassin')


def baigneurs(P, k, z=.06, marge=.75, vides=(), entree=None, sortie=None, traces=None):
    """des nageurs tournent, les autres barbotent sur place"""
    L, d = repartir(P, k, marge, vides); rho = max(.18, min(.55, d / 2 - .38))
    xe, xs = entree or -s.l / 4, sortie or s.l / 4; ye, yx = coupe(P, xe)[0], coupe(P, xs)[0]
    A = [(xe, ye - .5, 0), (xe, ye + .1, z - .1), (xe, ye + .6, z - .56)]; B = [(xs, yx + .6, z - .56), (xs, yx + .1, z - .1), (xs, yx - .5, 0)]
    if traces is not None:
        A, B = traces
    for i, (x, y) in enumerate(L):
        if i % 5 < 3:
            t0 = i * 2.1; tour = 3 if rho < .4 else 2
            R_ = [(x + rho * math.cos(t0 + TAU * j / 10), y + rho * .8 * math.sin(t0 + TAU * j / 10), z - .5) for j in range(10 * tour + 1)]
            place(R_, [*A, R_[0]], B, pose='nage', mode='nage')
        else:
            place((x, y, z - .6), [*A, (x, y, z - .6)], B, pose='barbote', cap=(i * 73) % 360, mode='barbote')
    return A, B


def descente(x, y, w=1.3):
    """Escalier monobloc et deux mains courantes ancrées dans les marches."""
    marches = ((-.72, -.10, .252), (-.10, .17, .18), (.17, .44, .11), (.44, .71, .04))
    profil = [(marches[0][0], -.10)]
    for debut, fin, haut in marches:
        profil.extend(((debut, haut), (fin, haut)))
    profil.append((marches[-1][1], -.10))
    n = len(profil)
    sommets = [(x + dx, y + p, z) for dx in (-w/2, w/2) for p,z in profil]
    faces = [tuple(range(n)), tuple(range(2*n-1,n-1,-1))]
    couleurs = [s.C['bs'], s.C['bs']]
    for i, (p,z) in enumerate(profil):
        j = (i+1) % n
        faces.append((i,n+i,n+j,j))
        if z == profil[j][1] and z > 0:
            couleurs.append(s.C['bo'] if i % 4 == 1 else s.C['bm'])
        else:
            couleurs.append(s.C['bs'])
    emit(sommets, faces, couleurs, detail=0)
    debut, _, haut = marches[0]
    _, fin, bas = marches[-1]
    ancre_amont, ancre_aval = y + debut + .18, y + fin - .10
    for sens in (-1, 1):
        cote = x + sens * (w*.5 - .08)
        tube([(cote,ancre_amont,haut-.015), (cote,ancre_amont,haut+.62),
              (cote,y-.14,haut+.62), (cote,ancre_aval,bas+.62),
              (cote,ancre_aval,bas-.015)], .032, 'argent', 8)
    stations = [(x,y+debut-.30,0)]
    stations.extend((x,y+(d+f)*.5,h) for d,f,h in marches)
    stations.append((x,y+fin+.28,-.47))
    return stations


def surveillant(x, y, z=0, h=1.7, yaw=0):
    """chaise haute du maître-nageur"""
    m = s.C['a']
    for a, b in ((-.4, -.4), (.4, -.4), (-.4, .4), (.4, .4)):
        poutre((x + a, y + b, z), (x + a * .6, y + b * .6, z + h), .08, .08, 'ivoire')
    box((x, y, z + h), (.7, .7, .08), m, b=.02); box((x, y + .3, z + h + .4), (.7, .06, .7), m, b=.02); [box((x, y - .3, z + t), (.6, .06, .05), 'ivoire', b=0, detail=0) for t in (.4, .8, 1.2)]
    parasol(s.C['c'], .95, 1.7, at=(x + .1, y + .2, z + h)); anc('employe', (x, y - .05, z + h - .46), 180, pose='assis')


def ilot(x, y, r, z=.06, arbre=3.2, seed=0):
    P = galet(x, y, r, r * .8, seed, 14, 2.2, .08); prisme(decale(P, .12), -.1, z + .06, 'sable', 'sable', b=.04); prisme(decale(P, -.16), 0, z + .26, 'herbe2', s.C['herbe'], b=.1)
    VEGETAUX[s.C['arbres'][seed % len(s.C['arbres'])]](arbre, seed % 4, (x, y, z + .2), seed * 70)
    for i in range(3):
        a = 2.1 * i + seed; rocher((x + r * .8 * math.cos(a), y + r * .62 * math.sin(a), z), .28, .24, .24, seed=i + seed)


@gabarit('bassin')
def bassin_(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.6, .74, .86, .94, 1)[n - 1]; a, b = (l / 2 - .65) * f, (p / 2 - .85) * f; cy = p / 2 - .55 - b
    P = galet(0, cy, a, b, 1.2, creux=.06 if n > 1 else .03)
    if n > 2:
        dalle([(x, max(F + .35, y)) for x, y in decale(P, .75)], .05, C['pave'], 'beton2', 1.0)
    plan_eau(lambda d: decale(P, d), .09, ('sable', 'sable') if n < 3 else ('beton', 'ivoire'), .13 if n < 3 else .1, fond=.7, seed=n, galets=0, rides=5 + 2 * n, large=.6)
    vides = []
    if n >= 3:
        with part('Champignon'):
            x, y = a * .42, cy + b * .25; vides.append((x, y, .75)); cyl((x, y, 0), .14, 1.75, 'ivoire', 10); boule((x, y, 1.72), .95, C['a'], 16, 6, (1, 1, .5), True); [boule((x + .5 * math.cos(t), y + .5 * math.sin(t), 2.02), .12, 'ivoire', 7, 4) for t in (0, 1.6, 3.1, 4.7)]
            for i in range(14):
                t = TAU * i / 14; tube([(x + .93 * math.cos(t), y + .93 * math.sin(t), 1.72), (x + 1.02 * math.cos(t), y + 1.02 * math.sin(t), 1.1), (x + 1.04 * math.cos(t), y + 1.04 * math.sin(t), .1)], .035, 'onde1', 4)
    if n >= 4:
        for j, (u, w_, r) in enumerate(((-.48, .28, 1.0), (.02, .5, .8))[:n - 3 + (n == 5)] if n == 5 else ((-.46, .25, 1.0),)):
            ilot(a * u, cy + b * w_, r, .09, 3.0 + .5 * j, j); vides.append((a * u, cy + b * w_, r + .25))
    if n == 5:
        with part('Rocher et cascade'):
            x, y = a * .30, cy + b * .97
            for i, (dx, rx, rz) in enumerate(((-1.5, .9, 1.4), (-.5, 1.0, 2.5), (.7, 1.1, 2.9), (1.8, .9, 1.6))):
                rocher((x + dx, y - .1, 0), rx, .75, rz, seed=i + 3, dessus=C['herbe'])
            cascade(x + .1, y - .75, .1, 2.3, 1.5, .55); vides.append((x, y - 1.0, 1.3))
        with part('Pont'):
            pont((-a * .48, cy + b * .28, .3), (-a * 1.0, cy + b * .35, .15), .0, .8, 'planches', nom=None, m=C['bo'])
    # Garder les mains courantes du petit bassin dans la largeur de la rive.
    xe = min(l*.25, a*.68)
    with part('Descentes'):
        acces = descente(-xe, coupe(P,-xe)[0])
        sortie = descente(xe, coupe(P,xe)[0])
    baigneurs(P, k, .09, vides=vides, traces=(acces, list(reversed(sortie))))
    if n >= 2:
        x = a + .1 if a + .9 < l / 2 else l / 2 - .75; surveillant(x, cy + (0 if n < 3 else -.2), 0, 1.3 + .2 * min(n, 4))
        with part('Ponton'):
            xq = -a * .1; yq = coupe(P, xq)[0]; terrasse(xq - .7, xq + .7, yq - .55, yq + 1.0, .24, m=C['bo'], m2=C['bm'], bord=C['bs'])
        vides.append((xq, yq + .4, .8))
    y1 = cy + b
    verdure([(-l / 2 + .5, p / 2 - .5, 2.6 + .4 * n), (l / 2 - .5, p / 2 - .5, 1.2 if n < 3 else 3.6), (-l / 2 + .5, F + 1.0, 1.2 if n < 4 else .7)] + ([(l / 2 - .45, F + 1.0, .7)] if n > 2 else []), n)
    if n < 3:
        [transat((C['a'], C['b'])[i], at=(l / 2 - .9 - i * .95, F + 1.0 + (.2 if n == 1 else -.0), 0)) for i in range(2)]; parasol(C['c'], 1.0, 2.1, at=(l / 2 - 1.35, F + 1.75, 0))


@gabarit('bains')
def bains(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    nb = (1, 2, 3, 3, 4)[n - 1]; par = -(-k // nb); r = .72 + par * .085 + (.1 if n > 2 else 0); u = r + .75
    pos = {1: [(0, 0)], 2: [(-u, 0), (u, 0)], 3: [(-u * 1.12, -.55), (u * 1.12, -.55), (0, .95)], 4: [(-u * 2 + .35, -.7), (-u * .62, .75), (u * .62, .75), (u * 2 - .35, -.7)]}[nb]
    lim = l / 2 - r - .3; pos = [(max(-lim, min(lim, x)), y + .15) for x, y in pos]
    x0 = min(x for x, _ in pos) - r - .45; x1 = max(x for x, _ in pos) + r + .45; y0 = min(y for _, y in pos) - r - 1.0; y1 = min(p / 2 - .1, max(y for _, y in pos) + r + .5)
    sol(max(-l / 2 + .1, x0), min(l / 2 - .1, x1), max(F + .4, y0), y1, n if n != 2 else 1)
    reste = k
    for t, (x, y) in enumerate(pos):
        m = min(par, reste); reste -= m; z = .42
        with part('Bain'):
            tube([(x + r * math.cos(TAU * i / 20), y + r * math.sin(TAU * i / 20), z) for i in range(20)], .13, 'ivoire' if n > 2 else C['bo'], 8, True, True)
            w = 22
            for i in range(w):
                a = TAU * i / w; box((x + (r + .07) * math.cos(a), y + (r + .07) * math.sin(a), z / 2 + .02), (.06, TAU * (r + .07) / w - .015, z), (C['bo'], C['bm'])[i % 2] if n < 4 else ('roche', 'calcaire2')[i % 2], rot=(0, 0, math.degrees(a)), b=0, detail=0)
            bassin(cercle(x, y, r - .08, 24), z - .06, 0)
            for i in range(16):
                a = i * 2.4; q = r * .8 * math.sqrt((i + .5) / 16); boule((x + q * math.cos(a), y + q * math.sin(a), z - .04), .05 + .03 * (i % 3), 'ecume', 6, 3)
            box((x, y - r - .32, .16), (.9, .34, .2), C['bm'], b=.02)
        for i in range(m):
            a = -math.pi / 2 + TAU * (i + .5) / m; sx, sy = x + (r - .36) * math.cos(a), y + (r - .36) * math.sin(a); q = (sx, sy, z - .92)
            bord = [(x, y - r - .75, 0), (x, y - r - .02, z + .1), (x, y - r + .45, z - .8)]
            place(q, [*bord, q], bord[::-1], pose='assis', cap=(270 - math.degrees(a)) % 360, mode='bain')
    if n == 1:
        parasol(C['a'], 1.2, 2.4, at=(pos[0][0] + r + .3, pos[0][1] + r * .5, 0))
    if n >= 2:
        with part('Claustra'):
            bardage((x1 - .1, y1 - .1), (x0 + .1, y1 - .1), .1, 1.5 + .1 * n, C['bo'], C['bm'], .22, horiz=True); poteaux([(x0 + (x1 - x0) * i / 4, y1 - .1) for i in range(5)], 0, 1.7 + .1 * n, C['bs'], .11)
    if n == 3:
        with part('Pergola'):
            poteaux([(x0 + .3, y1 - .4), (x1 - .3, y1 - .4), (x0 + .3, y1 - 2.6), (x1 - .3, y1 - 2.6)], 0, 2.7, 'ivoire'); [poutre((x0 + .3 + (x1 - x0 - .6) * i / 9, y1 - .2, 2.75), (x0 + .3 + (x1 - x0 - .6) * i / 9, y1 - 2.8, 2.75), .09, .14, 'clair') for i in range(10)]
    if n >= 4:
        with part('Grotte'):
            L = [(-3.1, 1.0, 1.7), (-2.0, 1.1, 2.7), (-.8, 1.0, 3.4), (.5, 1.1, 3.7), (1.7, 1.0, 3.0), (2.8, 1.0, 1.9)]
            for i, (dx, rx, rz) in enumerate(L):
                rocher((dx * l / 12, p / 2 - .75, 0), rx, .7, rz * (1 if n == 4 else 1.18), seed=i + 5, dessus=C['herbe'])
            if n == 5:
                cascade(0, p / 2 - 1.35, .4, 3.4, 1.6, .5); [lampadaire(at=(sg * (l / 2 - .5), F + .6, 0)) for sg in (-1, 1)]
        guirlande((x0, y0 + .5, 2.5), (x1, y0 + .5, 2.5), .35, 11); poteaux([(x0, y0 + .5), (x1, y0 + .5)], 0, 2.55, C['bs'], .1)
    if n >= 2:
        enseigne(s.i['titre'].upper()[:22], 3.4, .46, C['nuit'], lum=n > 3, at=(0, y1 - .22 if n < 4 else F + .62, 1.55 + .1 * n if n < 4 else 2.2))
    verdure([(-l / 2 + .5, p / 2 - .6, 1.2 if n == 1 else 3.0), (l / 2 - .5, p / 2 - .6, 1.2 if n < 3 else 3.4)] + ([(-l / 2 + .55, F + .8, .7), (l / 2 - .55, F + .8, .7)] if n > 2 else []), n)


# ---------------------------------------------------------------- circuits : toboggans
@gabarit('glisse', 'tour')
def glisse(n):
    C, F, l, p, k, v = s.C, s.F, s.l, s.p, s.k, s.v
    H = (s.h - 3.3) * (.42, .56, .70, .85, 1)[n - 1]; x0 = -l / 2 + .62; w = .92; nb = 1 if H <= 3 else 3 if H <= 7.4 else 5
    y1 = p / 2 - 2.35; course = min(y1 - (F + 2.3), H / nb * 1.45); y0 = y1 - course; xp = -l / 2 + 3.1
    if n > 1:
        dalle(arrondi(rect(-l / 2 + .05, xp + .3, max(F + .5, y0 - 1.3), p / 2 - .05), .3), .04, C['pave'], 'beton2', 1.0)
    with part('Escalier'):
        T = volees(x0, y0, y1, H, w)
    with part('Plateforme'):
        bloc(-l / 2 + .12, xp, y1, p / 2 - .15, H - .16, H, C['bo']); st = C['bs'] if n < 4 else 'ivoire'
        poteaux([(-l / 2 + .2, y1 + 1.05), (-l / 2 + .2, p / 2 - .25), (xp - .1, p / 2 - .25), (xp - .1, y1 + .1)], 0, H - .1, st, .2)
        for t in range(int(H / 1.9)):
            z = 1.6 + t * 1.9; [poutre(q0, q1, .1, .12, st) for q0, q1 in (((-l / 2 + .2, p / 2 - .25, z), (xp - .1, p / 2 - .25, z)), ((xp - .1, p / 2 - .25, z), (xp - .1, y1 + .1, z)))]
        garde([(x0 + .5, y1 + .06, H), (xp - 1.25 if v > 2 else xp - .1, y1 + .06, H)], .85, 'ivoire', C['a']); garde([(-l / 2 + .2, y1 + .5, H), (-l / 2 + .2, p / 2 - .25, H), (xp - .1, p / 2 - .25, H)], .85, 'ivoire', C['a'])
    with part('Toiture'):
        cx, cy = (-l / 2 + xp) / 2, (y1 + p / 2) / 2
        if n == 1:
            [fanion(x, p / 2 - .25, H + .6, C['a']) for x in (-l / 2 + .2, xp - .1)]
        else:
            poteaux([(-l / 2 + .25, y1 + .15), (xp - .15, y1 + .15), (-l / 2 + .25, p / 2 - .25), (xp - .15, p / 2 - .25)], H, H + 2.05, 'ivoire', .11)
            if n < 4:
                toit_deux(-l / 2 + .2, xp - .1, y1 + .1, p / 2 - .2, H + 2.05, .75, C['toit'], deb=.2, joint=C['toitj'])
            else:
                chapiteau(cx, cy, 1.75, H + 2.05, 1.05, C['a'], n=10); fanion(cx, cy, H + 3.0, C['c'])
    # voies emboîtées : elles ne se croisent jamais au même niveau
    m = [C['a'], C['b'], C['c']]; ys = p / 2 - .95; r = 1.25; xc = l / 2 - .75 - r; helice = n >= 4; fin = F + 3.35; Lg = []
    A = [(xp - .5, ys), (xc, ys)] + [(xc + r * math.sin(t), ys - r + r * math.cos(t)) for t in [(TAU * (1 if helice else 0) + math.pi / 2) * i / (30 if helice else 8) for i in range(1, (31 if helice else 9))]] + [(l / 2 - .75, (ys - r + fin) / 2), (l / 2 - .75, fin)]
    xb = xc - r - (1.15 if helice else .55); B = [(xp - .5, ys - 1.02), (xb - 1.1, ys - 1.02), (xb - .3, ys - 1.35), (xb, ys - 2.2), (xb + .35, (ys + fin) / 2 - .4), (xb - .1, fin + 1.2), (xb - .1, fin)]
    xs = xp - .62; D = [(xs, y1 + .5), (xs, y1 - .8), (xs + .5, y1 - 2.2), (xs + 1.3, (y1 + fin) / 2 - .4), (xs + 1.5, fin + .9), (xs + 1.5, fin)]
    for q in (A, B, D)[:v]:
        P = [V((*z, 0)) for z in (q if q is A else [tuple(x)[:2] for x in crv([(*z, 0) for z in q], 4)])]; P = [a.lerp(b, t / m) for a, b in zip(P, P[1:]) for m in [max(1, round((b - a).length / .5))] for t in range(m)] + [P[-1]]; d = [0]
        for a, b in zip(P, P[1:]):
            d.append(d[-1] + (b - a).length)
        Lg.append([V((a.x, a.y, .1 + (H - .1) * (1 - t / d[-1]) ** 1.12 + (.10 * math.sin(t * 1.5) * min(1, t / 2) * min(1, (d[-1] - t) / 2.5) if t else 0))) for a, t in zip(P, d)])
    ray = .46 if s.h < 10 else .52
    for j, L in enumerate(Lg):
        with part(f'Voie {j + 1}'):
            i0 = next(i for i, q in enumerate(L) if (q - L[0]).length > .45); fr = len(L) - 1; tunnel = n >= 2 and s.h >= 10 and j == 0 or n >= 4 and j == 1
            if tunnel:
                a, b = max(i0 + 1, int(fr * .25)), int(fr * .8); goulotte(L[i0:a + 1], ray, m[j]); goulotte(L[a:b + 1], ray + .1, m[j], True, n=10); goulotte(L[b:], ray, m[j])
            else:
                goulotte(L[i0:], ray, m[j])
            autres = [q for h, M_ in enumerate(Lg) if h != j for q in M_] + [q for q in L]
            pieds(L[2:], ray, 'ivoire', 2.3, lambda q: all(math.hypot(q.x - o.x, q.y - o.y) > .85 or o.z >= q.z - .05 for o in autres) and q.y < y1 + 2)
    # le bassin d'arrivée
    X = [L[-1].x for L in Lg]; bx0, bx1 = max(xp - .15, min(X) - 1.35), l / 2 - .12; B_ = arrondi(rect(bx0, bx1, F + .95, F + 3.6), .5, 5)
    with part('Bassin'):
        prisme(decale(B_, .16), -.05, .16, 'ivoire' if n > 1 else C['bo'], 'ivoire' if n > 1 else C['bo'], b=.03); plan_eau(lambda e: decale(B_, e), .175, None, fond=.6, seed=n, rides=5, ecume=.3)
        [boule((x + dx, F + 3.1 + dy, .19), .16, 'ecume', 8, 3) for x in X for dx, dy in ((-.3, 0), (.25, .1), (0, -.3))]
    for i in range(k):
        j = i % v; L = Lg[j]; ride = [(q.x, q.y, q.z - .47) for q in L] + [(L[-1].x, F + 2.7, -.35), (L[-1].x, F + 2.0, -.42)]; st = L[0]
        dehors = [(L[-1].x, F + 1.25, -.35), (L[-1].x, F + .72, .02)]
        place(ride, [(x0, y0 - .75, 0), *T, (x0, y1 + .12, H), (x0 + .15, y1 + .45, H), (max(x0 + .4, st.x - .55) if j < 2 else st.x, st.y if j < 2 else st.y + .3, H), (st.x, st.y, H)], dehors, lane=j, pose='glisse', mode='glisse')
    enseigne(s.i['titre'].upper()[:20], 2.6, .5, C['nuit'], at=(cx + (.45 if n == 1 else 0), y1 - .06, H - .32 if n == 1 else H + 2.35))
    if n > 1:
        surveillant(bx0 - .55 if bx0 - .55 > x0 + 1.9 else l / 2 - .55, F + 4.4 if n < 4 else F + 4.4, 0, 1.2)
    verdure([(xc - .3, ys - 2.6 if not helice else ys - 4.1, 2.6)] * (1 if v == 1 or not helice else 0) + ([(l / 2 - .4, F + .5, .7)] if n > 2 else []) + [(xb + .6 if v == 1 else xc + .3, fin + 1.6, 1.2)], n)
    if n >= 4 and s.h >= 10:
        with part('Rocher de la cascade'):
            for i, (dx, rx, rz) in enumerate(((0, 1.0, H * .42), (1.2, .9, H * .3))):
                rocher((xc + .25 + dx - .6, ys - r, 0), rx * .75, .6, rz * .8, seed=i + 2, dessus=C['herbe'])


# ---------------------------------------------------------------- circuits en boucle : rivière, piste, promenade
@gabarit('riviere', 'boucle')
def boucle(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    eau = s.i.get('decor3d') == 'riviere'; f = (.74, .82, .9, .96, 1)[n - 1]; larg = 1.75
    a, b = (l / 2 - .55) * f, (p / 2 - 1.0) * f; cy = p / 2 - .5 - b; P = galet(0, cy, a, b, .6, 44, 2.7, .035); I = decale(P, -larg)
    if eau:
        plan_eau(lambda d: decale(P, d), .09, ('sable', 'sable') if n < 3 else (C['pave'], 'ivoire'), .12, fond=.3, seed=n, galets=0, rides=6 + n)
        for i in range(0, 44, 3):
            q, t = decale(P, -larg * (.3 + .4 * ((i * 7) % 3) / 2))[i], None; u = decale(P, -larg / 2); d = V((u[(i - 1) % 44][0] - u[i][0], u[(i - 1) % 44][1] - u[i][1], 0)); onde(q, d, .7, .08, .115, 'ecume' if i % 2 else 'onde1')
    else:
        prisme(decale(P, .12), -.05, .05, 'beton2', 'beton2'); aplat(P, .06, C.get('piste', 'gravier')); [boule((*q, .12), .14, C['a'] if i % 2 else 'ivoire', 7, 4) for i, q in enumerate(decale(P, .02)) if i % 2 == 0 and q[1] > cy - b * .72]
    prisme(I, -.05, .2, 'sable', 'sable', b=.04); prisme(decale(I, -.22), .1, .38, C['herbe'], C['herbe'], b=.12)
    c = decale(P, -larg / 2); m = len(c); ang = lambda q: math.degrees(math.atan2((q[1] - cy) / b, q[0] / a)) % 360
    G = sorted(((230 - ang(q)) % 360, q) for q in c); L = [q for g, q in G if g <= 281]; z = .09 - .42 if eau else .06
    ride = [(x, y, z) for x, y in crv([(*q, 0) for q in L], 2) and [(q[0], q[1]) for q in L]]
    d0, d1 = ride[0], ride[-1]; yq = min(d0[1], d1[1]); qx0, qx1 = min(d0[0], -l / 4) - .75, max(d1[0], l / 4) + .75
    with part('Ponton'):
        terrasse(qx0, qx1, max(F + .45, yq - 1.75), yq + .1 - .45, .17, m=C['bo'], m2=C['bm'], bord=C['bs']); garde([(max(qx0 + 1.7, min(d0[0], d1[0]) + .5), yq - .42, .17), (min(qx1 - 1.7, max(d0[0], d1[0]) - .5), yq - .42, .17)], .7, C['bs'], 'clair', corde=True)
        xm = (qx0 + qx1) / 2; bloc(xm - .9, xm + .9, yq - .45, yq + 1.6, -.02, .17, C['bo'], b=0)
    prop, pose = ('bouee', 'bouee') if eau else (s.i.get('monture', 'kart'), 'pilote')
    for i in range(k):
        place(ride, [(-l / 4, yq - .75, 0), (d0[0], yq - .6, 0), d0], [(d1[0], yq - .6, 0)], lane=0, pose=pose, mode='bouee' if eau else 'piste', prop=prop)
    employe(xm, yq - .95, .17)
    # l'île raconte la progression
    A, B = min(q[0] for q in I), max(q[0] for q in I); y0, y1 = min(q[1] for q in I), max(q[1] for q in I)
    verdure([(A + .9, (y0 + y1) / 2, 2.7 + .2 * n), (B - .9, (y0 + y1) / 2 + .2, 2.5 + .3 * n)] + ([(A + 2.0, y1 - .8, 1.2), (B - 2.0, y0 + .7, 1.2)] if n > 1 else []) + ([(0, y1 - .7, 3.6), (1.4, y0 + .8, 1.2)] if n > 3 else []), n)
    if n >= 2:
        [rocher((x, y, .25), .45, .4, .5, seed=i) for i, (x, y) in enumerate(((A + 1.7, y0 + .8), (B - 1.6, y1 - .7), (0, y0 + .7))[:n])]
    if n >= 3:
        with part('Passerelle'):
            x = B - (B - A) * .36; q0, q1 = coupe(I, x)[1], coupe(P, x)[1]
            pont((x, q0 - .75, .34), (x, q1 + .42, .06), -1.2, .95, 'planches', nom=None, m=C['bo'])
    if n >= 4:
        with part('Arche'):
            x0, x1 = -a - .05, -a + larg + .05; yy = cy - .1
            for x, sd in ((x0 - .1, 1), (x1 + .25, 2)):
                rocher((x, yy, 0), .55, .8, 2.3, seed=sd, dessus=C['herbe'])
            rocher(((x0 + x1) / 2, yy, 1.75), 1.35, .75, .8, seed=4, dessus=C['herbe'])
            if n == 5 and eau:
                cascade((x0 + x1) / 2, yy - .7, .12, 1.9, 1.3, .3)
    if n == 5 and not eau:
        # Laisser le pont et les trajectoires en périphérie. Le pavillon suit la taille de l'îlot.
        with part('Pavillon des pilotes'):
            x, y = (A + B) / 2, (y0 + y1) / 2 - .25
            r = min(2.15, (B - A) * .23, (y1 - y0) * .32)
            cyl((x, y, .38), r * .88, .24, C['bo'], 12)
            poteaux([(x + sx * .51 * r, y + sy * .51 * r) for sx in (-1, 1) for sy in (-1, 1)], .62, 2.1, C['bs'], .14)
            cyl((x, y, 2.1), r, .12, C['bs'], 12)
            chapiteau(x, y, r, 2.22, .85, C['a'], 'creme', 12, .23)
            totem(C.get('totem'), (x, y, 3.07), .65)
    elif n == 5:
        with part('Phare de l’île'):
            x, y = (A + B) / 2 - .3, (y0 + y1) / 2; loft([(.3, .75, .75, 0), (1.6, .6, .6, 0), (2.7, .5, .5, 0)], 'ivoire', 14, at=(x, y, 0)); [cyl((x, y, t), .66 - .05 * i, .4, C['a'], 14) for i, t in enumerate((.9, 1.9))]; cyl((x, y, 2.7), .62, .1, C['bs'], 14); cyl((x, y, 2.8), .34, .5, 'lueur', 10); chapiteau(x, y, .55, 3.3, .6, C['a'], C['a'], 8, .12)
    if n >= 2:
        enseigne(s.i['titre'].upper()[:20], 2.9, .48, C['nuit'], lum=n == 5, at=(xm, yq - .38 + .0, 1.75)); poteaux([(xm - 1.3, yq - .3), (xm + 1.3, yq - .3)], .1, 1.9, C['bs'], .1)
    verdure([(l / 2 - .4, F + .6, .7), (-l / 2 + .4, F + .6, .7)][:max(0, n - 1)] + ([(l / 2 - .4, p / 2 - .5, 3.0)] if n > 2 and f < 1 else []), n)


# ---------------------------------------------------------------- départs groupés
@gabarit('vagues')
def vagues(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.68, .78, .88, .95, 1)[n - 1]; a = (l / 2 - .55) * f; y1 = p / 2 - 1.15; y0 = F + 2.35 + (5 - n) * .35
    W = [(-a, y0 + .5), (-a * .5, y0 + .05), (0, y0 - .1), (a * .5, y0 + .05), (a, y0 + .5), (a * .96, y1), (-a * .96, y1)]; P = arrondi(W, .5, 4)
    prisme(arrondi([(-a - .45, F + .45), (a + .45, F + .45), (a + .4, y1 + .2), (-a - .4, y1 + .2)], .7, 5), -.05, .05, 'sable', 'sable', b=.02)
    plan_eau(lambda d: decale(P, d), .1, None, fond=1.0, seed=n, rides=10)
    with mobile('houle', 'houle', vitesse=1.0):
        for i in range(3):
            y = y0 + 1.7 + (y1 - y0 - 2.4) * i / 2; w = a * (.8 + .05 * i); m = 14; h = .16 + .08 * i
            Q = [(-w + 2 * w * j / m, y - .28 * math.cos((j / m - .5) * 2.6)) for j in range(m + 1)]
            vs = [(x, yy - .42, .08) for x, yy in Q] + [(x, yy, .1 + h * math.sin(math.pi * (j + .5) / (m + 1))) for j, (x, yy) in enumerate(Q)] + [(x, yy + .5, .08) for x, yy in Q]; o = m + 1
            emit(vs, [(j, j + 1, o + j + 1, o + j) for j in range(m)] + [(o + j, o + j + 1, 2 * o + j + 1, 2 * o + j) for j in range(m)], ['ecume'] * m + ['onde2'] * m, True, sens=(0, 0, 1), detail=0)
    xe = min(l / 4, a - .8); baigneurs(decale(P, 0), k, .1, .7)
    for i, q in enumerate(PLACES):     # en groupe, tout le monde saute avec la vague
        x, y, z = q['ride'][0]; q.update(ride=[(x, y, -.5)], mode='vague', pose='barbote' if i % 3 else 'joie', cap=0); q['access'][-1] = (x, y, -.5)
    H = (1.5, 1.8, 2.3, 2.6, 2.9)[n - 1]
    with part('Mur des vagues'):
        murs(-a - .1, a + .1, y1 + .15, p / 2 - .1, 0, H, 'beton', 'ivoire', 'creme', style='v', pas=.6); bloc(-a - .2, a + .2, y1 + .08, p / 2 - .05, H, H + .12, C['a'])
        m = max(3, int(a * 2 / 2.2)); [tube([(-a + (i + .5) * 2 * a / m, y1 + .12, .62), (-a + (i + .5) * 2 * a / m, y1 + .02, .62)], .42, C['b'], 14) or tube([(-a + (i + .5) * 2 * a / m, y1 + .05, .62), (-a + (i + .5) * 2 * a / m, y1 - .0, .62)], .3, 'nuit', 14) for i in range(m)]
        if n > 1:
            enseigne(s.i['titre'].upper()[:20], 4.0, .62, C['nuit'], lum=n > 3, at=(0, y1 + .05, H - .42))
    if n >= 2:
        surveillant(-a - .1 if a + .6 < l / 2 else -l / 2 + .5, y0 + .6, 0, 1.4)
    with part('Plage'):
        L = [(-a * .55, 'a'), (a * .1, 'c'), (a * .85, 'b')]
        for i, (x, q) in enumerate(L[:min(3, n)]):
            if abs(x + l / 4) > 1.1 and abs(x - l / 4) > 1.1:
                parasol(C[q], 1.1, 2.1, at=(x, F + 1.05, 0)); box((x + .5, F + .85, .07), (.55, 1.1, .03), C['b' if q == 'a' else 'a'], b=0, detail=0)
    if n >= 3:
        with part('Rochers'):
            for i, (x, rx, rz) in enumerate(((-a, 1.0, 2.2), (-a + 1.2, .8, 1.5), (a, 1.05, 2.5), (a - 1.3, .8, 1.6))):
                rocher((x, y1 - .1, 0), rx * .85, .7, rz + .35 * (n - 3), seed=i + 2, dessus=C['herbe'])
    if n >= 4:
        for j, sg in enumerate((-1, 1)):
            VEGETAUX[C['arbres'][0]](3.0, j, (sg * (a - .2), y1 + .45, H + .1), 40 + 90 * j)
        with part('Vigie'):
            garde([(-a, y1 + .2, H + .12), (a, y1 + .2, H + .12)], .7, 'ivoire', C['b'], pas=1.6); [fanion(x, p / 2 - .4, H + .1, C[c]) for x, c in ((-a * .5, 'c'), (0, 'a'), (a * .5, 'c'))]
    if n == 5:
        with part('Phare'):
            x, y, T = a * .62, p / 2 - .95, s.h - 1.5; loft([(H, .85, .85, 0), (H + (T - H) * .6, .62, .62, 0), (T, .52, .52, 0)], 'ivoire', 16, at=(x, y, 0)); [cyl((x, y, H + .25 + i * .95), .84 - .11 * i, .42, C['a'], 16) for i in range(int((T - H) / .95))]
            cyl((x, y, T), .78, .12, C['bs'], 16); cyl((x, y, T + .12), .42, .6, 'lueur', 12); chapiteau(x, y, .68, T + .72, .62, C['a'], C['a'], 10, .14)
    verdure([(l / 2 - .5, F + .7, .7), (-l / 2 + .5, F + .7, .7)] + ([(l / 2 - .4, y0 + 2.2, 3.0), (-l / 2 + .4, y1 - 1, 3.2)] if f < .95 else []), n)


def allees_manege(angle, entree, sortie, cy=0):
    """Accès depuis la gauche, retour à droite. Les deux flux contournent le plateau
    dans le même sens, sur deux anneaux. Les passagers éloignés embarquent d'abord
    sans dupliquer les positions de sortie des deux places symétriques.
    """
    depart = -math.pi / 2
    approche = (depart - angle) % TAU
    def arc(rayon, debut, course):
        pas = max(1, math.ceil(course / .21))
        return [(rayon*math.cos(debut-course*j/pas), cy+rayon*math.sin(debut-course*j/pas), 0)
                for j in range(pas+1)]
    return arc(entree, depart, approche), arc(sortie, angle, TAU-approche)


@gabarit('manege')
def manege(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.66, .76, .86, .94, 1)[n - 1]; r = (min(l, p) / 2 - 1.05) * f; cy = p / 2 - 1.05 - r; tours = 3; H = (2.6, 2.9, 3.2, 3.6, 3.9)[n - 1]; R0 = r + .75
    prisme(cercle(0, cy, r + .45, 28), -.05, .08, 'beton2', C['pave']); [cyl((0, cy, .1), .5, H, 'ivoire', 14)]
    ext = -(-k * 3 // 5) if k > 6 else k; S = [(r - .55, i, ext) for i in range(ext)] + [(r - 1.75, i, k - ext) for i in range(k - ext)]
    with mobile('plateau', 'rotation', (0, cy, 0), tours):
        prisme(cercle(0, cy, r, 28), .1, .24, C['bs'], C['bo'], b=.02)
        for j, (q, i, m) in enumerate(S):
            a = -math.pi / 2 + TAU * (i + .5) / m; x, y = q * math.cos(a), cy + q * math.sin(a); g = (-math.degrees(a)) % 360
            cyl((x, y, .24), .035, H - .5, 'or_', 6); monture(s.i.get('monture', 'cheval'), (C['a'], C['b'], C['c'])[j % 3], at=(x, y, .42), yaw=-g + 90 + 90)
    with mobile('chapeau', 'rotation', (0, cy, 0), tours):
        chapiteau(0, cy, r + .3, H, .9 + .25 * n, C['a'], n=16); [boule((  (r + .25) * math.cos(TAU * i / 16), cy + (r + .25) * math.sin(TAU * i / 16), H - .02), .08, 'lueur', 6, 4) for i in range(16)]
    P_ = lambda rayon, angle, z=0: (rayon * math.cos(angle), cy + rayon * math.sin(angle), z)
    for q, i, m in S:
        a = -math.pi / 2 + TAU * (i + .5) / m; T = [P_(q, a + TAU * j / 24, .22) for j in range(24 * tours + 1)]
        # La rangée intérieure se rejoint entre deux montures de la rangée extérieure.
        e = a if m == ext and q > r - 1 else -math.pi / 2 + TAU * round((a + math.pi / 2) / TAU * ext) / ext
        acces, sortie = allees_manege(e, R0, r+.25, cy)
        couloir = [] if e == a else [P_(r - 1.15, e, .22), P_(r - 1.15, a, .22)]
        place(T, [*acces, *couloir, T[0]], [*couloir[::-1], *sortie], pose='cavalier', mode='manege')
    employe(-r * .2, cy - r - .55, .05)
    if n >= 2:          # portique devant l'entrée, hors du tour des cavaliers
        X, z = min(l / 4 + .9, l / 2 - .3), H - .1; poteaux([(-X, F + .35), (X, F + .35)], 0, z + .1, 'ivoire', .14); poutre((-X, F + .35, z), (X, F + .35, z), .12, .16, C['a']); enseigne(s.i['titre'].upper()[:20], 3.2, .5, C['nuit'], lum=n > 3, at=(0, F + .26, z + .02))
        if n >= 3: guirlande((-X, F + .35, z - .1), (X, F + .35, z - .1), .3, 9, True)
    if n >= 4:
        for sg in (-1, 1): guirlande((sg * X, F + .35, z), (sg * (l / 2 - .2), p / 2 - .3, 2.4), .4, 11, True); poteaux([(sg * (l / 2 - .2), p / 2 - .3)], 0, 2.5, C['bs'], .1)
    verdure([(-l / 2 + .5, p / 2 - .6, 3), (l / 2 - .5, p / 2 - .6, 3)][:n] + [(-l / 2 + .5, F + .9, .7), (l / 2 - .5, F + .9, .7)][:max(0, n - 2)], n)


def cotes(L):
    """pour chaque point d'une ligne, la direction horizontale vers sa droite"""
    return [V((t.y, -t.x, 0)).normalized() for i in range(len(L)) for t in [L[min(i + 1, len(L) - 1)] - L[max(i - 1, 0)]]]


def rails(L, ecart=.36, m='argent', traverses='sombre', pas=2, poutre_=None, ep=.05):
    """deux rails et leurs traverses le long d'une ligne ; la même ligne sert de trajet aux wagons. poutre_ : couleur d'une poutre centrale"""
    W = cotes(L)
    for sg in (-1, 1): tube([q + w * ecart * sg + V((0, 0, .02)) for q, w in zip(L, W)], ep, m, 6)
    if poutre_: tube([q - V((0, 0, .2)) for q in L], .085, poutre_, 6)
    for q, w in list(zip(L, W))[::pas]: poutre(q - w * (ecart + .14) - V((0, 0, .06)), q + w * (ecart + .14) - V((0, 0, .06)), .16, .07, traverses, 0)
    return W


def chevalets(L, W, m, libre=lambda x, y, z: True, pas=1.75, haut=.7):
    """appuis à croisillons sous les parties hautes d'une voie. libre(x, y, z) écarte les pieds gênants"""
    d = 9
    for i, (q, w) in enumerate(zip(L, W)):
        d += (q - L[i - 1]).length if i else 0
        if q.z < haut or d < pas: continue
        A, B = q - w * .8, q + w * .8
        if not all(libre(x, y, q.z) for x, y in ((A.x, A.y), (B.x, B.y))): continue
        d = 0; h = q.z - .21; a, b = q - w * .4, q + w * .4
        for bas, haut_ in ((A, a), (B, b)): poutre((bas.x, bas.y, 0), (haut_.x, haut_.y, h), .13, .13, m, 0)
        poutre((A.x + (a.x - A.x) * .1, A.y + (a.y - A.y) * .1, h * .1), (B.x + (b.x - B.x) * .9, B.y + (b.y - B.y) * .9, h * .9), .06, .06, m, 0); poutre((a.x, a.y, h), (b.x, b.y, h), .12, .12, m, 0)


@gabarit('spectacle')
def spectacle(n):
    """une scène de plus en plus vaste, des bancs en gradins, un toit qui tient dans l'emprise"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    D = (1.8, 2.6, 3.1, 3.5, 3.9)[n - 1]; dispo = p - D - 3.6      # les bancs occupent toute la profondeur, avec une allée au milieu
    rangs = max(-(-k // max(4, int((l - 2.2) / .8))), min(int(dispo / 1.3) + 1, max(1, round(k / 7)))); par = -(-k // rangs); ecart = min(1.15, (l - 2.4) / par); pas = max(.95, min(1.7, dispo / max(1, rangs - 1)))
    e = (rangs - 1) * pas + 3.55; D = min(D, p - e); w = (l - .7) * (.32, .56, .7, .82, .93)[n - 1]
    ys = p / 2 - .15 - D; toit = s.h * (.10, .11, .14, .17, .2)[n - 1]; H = max(2.5, s.h * (.30, .41, .50, .58, .64)[n - 1])
    m = min(l / 2 - .15, max(l / 4 + .8, (l / 2 - .15) * (.66, .82, 1, 1, 1)[n - 1], (par - 1) / 2 * ecart + 1.05)); sol(-m, m, F + .4, ys, n); y0 = ys - 1.1
    with part('Scène'):
        bloc(-w / 2, w / 2, ys, p / 2 - .1, 0, .55, C['bs']); terrasse(-w / 2, w / 2, ys, p / 2 - .1, .62, m=C['bo'], m2=C['bm'], z0=.5); bloc(-w / 2 + .2, w / 2 - .2, p / 2 - .35, p / 2 - .15, .6, H, C['nuit'])
        for i in range(int(w / .42)):           # rideau ouvert au milieu, des deux côtés
            x = -w / 2 + .42 + i * .42
            if abs(x) > w * .24 and abs(x) < w / 2 - .25: cyl((x, p / 2 - .47, .6), .19, H - .7, C['a'], 8)
        box((0, p / 2 - .5, H - .3), (w - .5, .1, .5), C['a'], b=.02); totem('etoile', (0, p / 2 - .5, .9), 1.0 + .12 * n)
        if n >= 2:
            for sg in (-1, 1): box((sg * (w / 2 - .55), ys + .35, .86), (.5, .4, .46), C['nuit'], b=.03); cyl((sg * (w / 2 - .55), ys + .13, .86), .15, .03, 'ivoire', 10)
    with part('Toiture'):
        poteaux([(-w / 2 + .1, ys + .15), (w / 2 - .1, ys + .15), (-w / 2 + .1, p / 2 - .2), (w / 2 - .1, p / 2 - .2)], 0, H, 'ivoire', .16)
        if n < 3:
            toile(-w / 2 - .2, w / 2 + .2, ys - .1, p / 2 - .05, H, H + toit, C['a'])
        else:
            toit_deux(-w / 2 - .05, w / 2 + .05, ys + .1, p / 2 - .3, H, toit + .5, C['toit'], deb=.22, joint=C['toitj']); poutre((-w / 2, ys, H - .05), (w / 2, ys, H - .05), .16, .3, C['a'])
            if n > 3: totem('etoile', (0, ys - .02, H + .2), .9)
        if n == 5:                              # deux tours de coulisses, à l'intérieur de l'emprise
            for sg in (-1, 1):
                x = sg * (w / 2 - .35); murs(x - .75, x + .75, ys + .5, ys + 2.0, .55, H + .5, C['bs'], C['bo'], C['bm']); chapiteau(x, ys + 1.25, 1.15, H + .5, 1.3, C['a'], n=8, bord=.2)
    # l'allée reste au milieu, même quand un rang a un nombre impair de places
    cotes = lambda ici: [-(.86 + j * ecart) for j in reversed(range(ici // 2))] + [.86 + j * ecart for j in range(ici - ici // 2)]
    bas = y0 - (rangs - 1) * pas - .8
    for g in range(rangs):                      # un banc par moitié de rang, l'allée reste libre au milieu
        ici = min(par, k - g * par); y = y0 - g * pas
        for sg in (-1, 1):
            X = [x for x in cotes(ici) if x * sg > 0]
            if not X: continue
            with part('Bancs'):
                x0, x1 = min(X) - .3, max(X) + .3; box(((x0 + x1) / 2, y, .49), (x1 - x0, .36, .1), C['bo'], b=.02); [box((x, y, .24), (.12, .3, .44), C['bs'], b=0) for x in (x0 + .15, x1 - .15)]
                if n >= 3: box(((x0 + x1) / 2, y - .2, .78), (x1 - x0, .06, .3), (C['a'], C['b'], C['c'])[g % 3], b=.02)
    for i in range(k):
        r, c = divmod(i, par); ici = min(par, k - r * par); x = cotes(ici)[c]; y = y0 - r * pas; q = (x, y, .11); al = y + .45
        place(q, [(0, bas, 0), (0, al, 0), (x, al, 0), q], [(x, al, 0), (0, al, 0), (0, bas, 0)], pose='assis', cap=0, mode='siege')
    employe(0, ys + D * .45, .62)
    if n > 1:
        poteaux([(-m + .25, F + .6), (m - .25, F + .6)], 0, 2.9, C['bs'], .1); guirlande((-m + .25, F + .6, 2.8), (m - .25, F + .6, 2.8), .4, 13)
        if n > 2: [guirlande((sg * (m - .25), F + .6, 2.8), (sg * w / 2, ys + .1, H - .1), .4, 11) for sg in (-1, 1)]
        enseigne(s.i['titre'].upper()[:20], min(3.2, w * .6), .5, C['nuit'], lum=n > 3, at=(0, ys - (.34 if n < 3 else .1), H - .1))
    verdure([(-l / 2 + .5, p / 2 - .7, 3), (l / 2 - .5, p / 2 - .7, 3)][:n - 1 if n < 4 else 0] + [(-l / 2 + .5, F + 1.4, .7), (l / 2 - .5, F + 1.4, .7)][:max(0, n - 2)], n)


# ---------------------------------------------------------------- sans eau : aire de jeux, enclos, montures
MONTURES = {}


@module
def monture(sorte='cheval', m='corail'):
    """véhicule ou animal qui porte un visiteur assis (assise à z=0,55, regard vers -Y)"""
    if sorte in MONTURES:      # véhicule propre à un jeu, enregistré par Fabrique/modeles
        return MONTURES[sorte](m)
    if sorte == 'kart':
        prisme(arrondi(rect(-.42, .42, -.85, .75), .22, 4), .14, .36, m, b=.04); box((0, .5, .55), (.5, .12, .5), 'anthracite', rot=(-12, 0, 0)); tube([(-.18, -.32, .62), (.18, -.32, .62)], .04, 'noir', 6); box((0, -.72, .36), (.7, .2, .14), 'ivoire')
        for x in (-.48, .48):
            for y in (-.55, .5):
                tube([(x - .08, y, .19), (x + .08, y, .19)], .19, 'noir', 10)
    elif sorte == 'bouee':
        tube([(.5 * math.cos(TAU * i / 14), .5 * math.sin(TAU * i / 14), .5) for i in range(14)], .17, m, 8, True, True)
        [boule((.5 * math.cos(TAU * (i + .5) / 4), .5 * math.sin(TAU * (i + .5) / 4), .52), .185, 'ivoire', 8, 6) for i in range(4)]
    elif sorte == 'wagon':
        prisme(arrondi(rect(-.46, .46, -.95, .8), .2, 4), .16, .5, m, 'nuit', b=.05); box((0, .62, .62), (.72, .14, .62), 'anthracite', rot=(-10, 0, 0)); box((0, -.86, .52), (.74, .16, .26), 'or_'); tube([(-.34, -.3, .74), (.34, -.3, .74)], .045, 'or_', 6)
        for x in (-.4, .4):
            for y in (-.6, .5): tube([(x - .05, y, .1), (x + .05, y, .1)], .1, 'noir', 8)
    elif sorte == 'barque':
        prisme([(-.45, .8), (-.5, 0), (-.3, -.75), (0, -1.05), (.3, -.75), (.5, 0), (.45, .8)][::-1], .12, .5, m, C_BOIS, b=.05); box((0, .3, .5), (.8, .25, .06), 'clair')
    else:
        corps, crin, patte, cou, tete = dict(cheval=('ivoire', 'ocre', .42, .5, .3), mouton=('creme', 'creme', .26, .18, .22), vache=('ivoire', 'sombre', .34, .2, .3), lama=('ocre3', 'ocre3', .4, .55, .22), girafe=('or_', 'sombre', .6, 1.1, .24), poney=('ocre', 'sombre', .34, .36, .28)).get(sorte, ('ocre', 'sombre', .36, .35, .26))
        boule((0, .05, patte + .16), .3, corps, 11, 7, (.85, 1.55, .85))
        for x in (-.15, .15):
            for y in (-.28, .36):
                cyl((x, y, 0), .055, patte + .1, corps, 7); cyl((x, y, 0), .062, .07, 'sombre', 7)
        a = V((0, -.36, patte + .28)); b = a + V((0, -.16 - cou * .1, cou)); tube([a, b], [.14, .1], corps, 8); boule(b + V((0, -.12, .03)), tete * .62, corps, 9, 6, (.75, 1.35, .85)); [boule(b + V((x, -.02, tete * .62)), .05, corps, 6, 4) for x in (-.08, .08)]; tube([b + V((0, .06, .1)), a + V((0, .16, .02))], .06, crin, 6)
        tube([(0, .5, patte + .25), (0, .62, patte - .05)], .05, crin, 6)
        if sorte in ('cheval', 'poney', 'lama'):
            box((0, .02, patte + .42), (.42, .42, .08), m, b=.03)


C_BOIS = 'clair'


@gabarit('aire')
def aire(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.68, .78, .87, .95, 1)[n - 1]; a, b = (l / 2 - .4) * f, (p / 2 - .7) * f; cy = p / 2 - .35 - b; P = galet(0, cy, a, b, .4, creux=.02, e=3.2)
    prisme(decale(P, .12), -.05, .1, C['bo'] if n < 3 else 'ivoire', C['bo'] if n < 3 else 'ivoire'); aplat(P, .115, C['tapis']); [aplat(galet(x * a, cy + y * b, a * .28, b * .3, i, 18), .125, C['tapis2']) for i, (x, y) in enumerate(((-.45, -.3), (.42, .1)))]
    T = [(-a * .5, cy + b * .45, 1.3 + .25 * n), (a * .45, cy + b * .5, 1.5 + .3 * n), (0, cy + b * .55, 2.2 + .3 * n)][:(1, 1, 2, 3, 3)[n - 1]]; vides = []; ronds = []
    for i, (x, y, h) in enumerate(T):
        with part('Tour de jeu'):
            poteaux([(x + u, y + w) for u in (-.65, .65) for w in (-.65, .65)], .1, h + 1.6, C['bs'], .13); bloc(x - .72, x + .72, y - .72, y + .72, h - .1, h, C['bo']); garde([(x - .65, y + .65, h), (x + .65, y + .65, h), (x + .65, y - .65, h)], .7, 'ivoire', C['b'])
            chapiteau(x, y, 1.15, h + 1.55, .9, (C['a'], C['b'], C['c'])[i], n=8, bord=.2); L = [V((x, y - .7, h)), V((x, y - 1.3, h - .25)), V((x + .1, y - 2.3, h * .35)), V((x + .1, y - 3.0, .18))]; goulotte(crv(L, 4), .34, (C['b'], C['c'], C['a'])[i])
        vides += [(x, y, 1.0), (x + .1, y - 1.7, .55), (x + .1, y - 2.6, .55)]
    if n >= 2:
        for i, (u, w) in enumerate(((.78, -.45), (-.8, -.35))[:n - 1]):
            x, y = a * u * .9, cy + b * w; cyl((x, y, .1), .72, .14, C['a'], 16); cyl((x, y, .24), .56, .02, 'nuit', 16); vides.append((x, y, .72)); ronds.append((x, y, 1.06)); mobile_ = 0
    if n >= 3:
        [boule((-a * .1 + i * .8, cy - b * .72, .1), .3, (C['a'], C['b'], C['c'])[i % 3], 10, 6, demi=True) for i in range(3)]; q = [(-a * .1 + i * .8, cy - b * .72, .57) for i in range(3)]; ronds += q; vides += [(x, y, .62) for x, y, _ in q]
    L, d = repartir(P, k, .55, vides); rho = max(.2, min(.8, d / 2 - .3)); xe, xs = -l / 4, l / 4
    A = [(xe, coupe(P, max(-a * .8, xe))[0] - .15, 0), (max(-a * .8, xe), coupe(P, max(-a * .8, xe))[0] + .5, 0)]; B = [(min(a * .8, xs), coupe(P, min(a * .8, xs))[0] + .5, 0), (xs, coupe(P, min(a * .8, xs))[0] - .15, 0)]
    O = [q for x, y, h in T for q in ((x, y, 1.38), (x + .1, y - 1.8, .82), (x + .1, y - 2.8, .78))] + ronds
    for i, (x, y) in enumerate(L):
        if i % 4 < 2:
            R_ = [(x + rho * math.cos(i + TAU * j / 10), y + rho * math.sin(i + TAU * j / 10), .13) for j in range(41)]; place(R_, [A[0], *contourner([A[1], R_[0]], O)], [*contourner([R_[-1], B[0]], O)[1:], B[1]], pose='marche', mode='jeu')
        else:
            place((x, y, .13), [A[0], *contourner([A[1], (x, y, .13)], O)], [*contourner([(x, y, .13), B[0]], O)[1:], B[1]], pose='joie', cap=(i * 77) % 360, mode='jeu')
    if n > 1:
        enseigne(s.i['titre'].upper()[:20], 3.0, .5, C['nuit'], at=(0, F + .62, 2.1)); poteaux([(-1.46, F + .7), (1.46, F + .7)], 0, 2.35, C['bs'], .1)
    verdure([(-l / 2 + .5, p / 2 - .5, 3), (l / 2 - .5, p / 2 - .5, 3.3)][:n] + [(-l / 2 + .5, F + .6, .7), (l / 2 - .5, F + .6, .7)][:max(0, n - 2)], n)


@gabarit('enclos')
def enclos(n):
    """on regarde les animaux depuis la barrière"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.7, .8, .88, .95, 1)[n - 1]; a = (l / 2 - .35) * f; y1 = p / 2 - .3; y0 = F + 2.1 + (5 - n) * .25; B = s.i.get('animaux', ['mouton', 'poney'])
    prisme(arrondi(rect(-a, a, y0, y1), .5, 4), -.05, .06, 'terre', C['herbe']); aplat(galet(a * .4, (y0 + y1) / 2, a * .35, (y1 - y0) * .25, 1, 18), .075, 'terre')
    sol(-a - .1, a + .1, F + .45, y0 - .12, n)
    Q = [(-a, y0), (a, y0), (a, y1), (-a, y1), (-a, y0)]
    for (x0, a0), (x2, a2) in zip(Q, Q[1:]):
        L = math.dist((x0, a0), (x2, a2)); m = max(1, round(L / 1.5))
        for i in range(m):
            t = (i + .5) / m; barriere(L / m, C['bs'], C['bo'], at=(x0 + (x2 - x0) * t, a0 + (a2 - a0) * t, .05), yaw=math.degrees(math.atan2(a2 - a0, x2 - x0)))
    with part('Abri'):
        w = 1.5 + .45 * n; x = -a + w / 2 + .3; murs(x - w / 2, x + w / 2, y1 - 1.5, y1 - .15, .05, 1.5 + .15 * n, C['bs'], C['bo'], C['bm']); toit_deux(x - w / 2, x + w / 2, y1 - 1.7, y1 - .1, 1.5 + .15 * n, .7 + .12 * n, C['toit'], deb=.25, joint=C['toitj']); box((x, y1 - 1.52, .65), (.9, .08, 1.2), C['nuit'], b=0)
    r = random.Random(7); w = 1.5 + .45 * n; coins = [(-a + w / 2 + .3, y1 - .9, w * .5 + .9)] + ([(a - 1.1, y1 - 1.0, 1.7)] if n >= 4 else [])
    pre, _ = repartir([(-a + .35, y0 + .45), (a - .35, y0 + .45), (a - .35, y1 - .35), (-a + .35, y1 - .35)], 2 + 2 * n, .45, coins)      # le troupeau occupe tout le pré
    for i, (x, y) in enumerate(pre): monture(B[i % len(B)], C['a'], at=(x + r.uniform(-.2, .2), y + r.uniform(-.2, .2), .06), yaw=r.uniform(0, 360), s=r.uniform(.95, 1.15))
    par = max(1, int(2 * a / .72)); rang = -(-k // par)
    for i in range(k):
        q, c = divmod(i, par); ici = min(par, k - q * par); x = (c - (ici - 1) / 2) * .72; y = y0 - .55 - q * .62; al = y0 - .6 - rang * .62
        place((x, y, 0), [(x, al, 0), (x, y, 0)], [(x, al, 0)], pose='joie' if i % 4 == 0 else 'debout', cap=0, mode='regard')
    employe(a * .7, y0 + .7, .06)
    if n > 1:
        enseigne(s.i['titre'].upper()[:20], 3.0, .5, C['nuit'], at=(a - 1.9, y0 + .02, 1.75)); poteaux([(a - 3.3, y0 + .08), (a - .5, y0 + .08)], 0, 2.0, C['bs'], .1)
    if n >= 4:
        with part('Belvédère'):
            x, y, z = a - 1.1, y1 - 1.0, max(1.2, min(2.2, s.h - 2.5)); poteaux([(x + u, y + w) for u in (-.7, .7) for w in (-.6, .6)], 0, z + 1.65, C['bs']); bloc(x - .8, x + .8, y - .7, y + .7, z - .1, z, C['bo']); garde([(x - .7, y - .6, z), (x + .7, y - .6, z), (x + .7, y + .6, z)], .7, 'ivoire', C['a']); chapiteau(x, y, 1.25, z + 1.6, .8, C['a'], n=8, bord=.2)
    verdure([(l / 2 - .4, p / 2 - .4, 3.2), (-l / 2 + .4, p / 2 - .4, 3)][:n] + [(-l / 2 + .5, F + .7, .7), (l / 2 - .5, F + .7, .7)][:max(0, n - 2)], n)
