"""Catalogue d'archétypes : un bâtiment complet en cinq niveaux, aux dimensions et aux couleurs du concept.

Contrat commun (contrôlé par batir.py) : façade vers -Y, origine au centre de l'emprise, entrée à (-l/4, façade), sortie à (+l/4, façade),
aux mêmes endroits à tous les niveaux. Chaque place déclare comment on y vient, ce qu'on y fait et comment on repart.
Un modèle propre à un jeu s'écrit pareil, dans fabrique/modeles/*.py, avec @gabarit('nom')."""
from kit import *
import themes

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
    """Rotation (tours par cycle), élévation (course en m), houle, balance, toupie ou store."""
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
    # tringle avant, coffre d'enroulement et joues : l'auvent a une armature, pas seulement une toile
    tube([(x0 - .03, y0 - .02, za + .02), (x1 + .03, y0 - .02, za + .02)], .032, 'ivoire', 5); box(((x0 + x1) / 2, y1, zb + .03), (x1 - x0 + .10, .15, .13), fonce(m1), b=.03)
    for x, q in ((x0, -1), (x1, 1)): tube([(x + q * .02, y0, za), (x + q * .02, y1, zb)], .026, 'ivoire', 4)


def frange(x0, x1, y0, z, pente, m1, m2='creme', pas=.42, deb=.32):
    """petits festons rayés sous la rive d'un long toit (y0, z et pente de toit_long) : la couleur de l'auvent sans cacher les visages"""
    y, z = y0 - deb - .03, z - pente * deb - .03; n = max(3, round((x1 - x0 + 2 * deb) / pas)); n += 1 - n % 2; w = (x1 - x0 + 2 * deb) / n
    for i in range(n):
        a, b = x0 - deb + i * w + .001, x0 - deb + (i + 1) * w - .001; extr([(a, z), (b, z), (b, z - .08), ((a + b) / 2, z - .13), (a, z - .08)], .04, m2 if i % 2 else m1, at=(0, y, 0))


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
    """grande toile à pans alternés : galbe en cloche, nervures, lambrequin festonné et bordé, épi doré"""
    m1 = m1 or s.C['a']; A = [(math.cos(TAU * i / n), math.sin(TAU * i / n)) for i in range(n)]; profil = ((1, 0), (.72, .20), (.42, .45), (.16, .76), (0, 1)); P = lambda i, k: V((x + r * profil[k][0] * A[i % n][0], y + r * profil[k][0] * A[i % n][1], z + h * profil[k][1]))
    for i in range(n):
        j, m = (i + 1) % n, m2 if i % 2 else m1; t_ = (m, m, clair(m), clair(m))
        for k in range(4): emit([P(i, k), P(j, k), P(j, k + 1), P(i, k + 1)] if k < 3 else [P(i, k), P(j, k), P(i, 4)], [(0, 1, 2, 3)] if k < 3 else [(0, 1, 2)], t_[k], sens=(0, 0, 1), detail=0)
        tube([P(i, k) + HAUT * .02 for k in range(5)], [.035, .03, .026, .022, .02], 'ivoire' if m1 != 'ivoire' else 'or_', 4)
        a, b = P(i, 0), P(j, 0); c = (a + b) / 2; d = HAUT; F_ = [a, b, b - d * bord * .55, a.lerp(b, .75) - d * bord * .85, c - d * bord, a.lerp(b, .25) - d * bord * .85, a - d * bord * .55]; emit(F_, [tuple(range(7)), tuple(range(6, -1, -1))], m, sens=None, detail=0); tube([F_[2], F_[3], F_[4], F_[5], F_[6]], .022, m1 if i % 2 else 'or_', 4)
    tube([P(i, 0) for i in range(n)], .05, m1, 6, True, True); boule((x, y, z + h + .08), .15, 'or_', 9, 6); tube([(x, y, z + h + .1), (x, y, z + h + .5)], [.04, .015], 'or_', 6)


def fanion(x, y, z, m=None):
    tube([(x, y, z), (x, y, z + 1.1)], .025, 'ivoire', 5)
    for dy, sg in ((-.012, -1), (.012, 1)): emit([(x, y + dy, z + 1.08), (x + .62, y + dy, z + .88), (x, y + dy, z + .68)], [(0, 1, 2)], m or s.C['b'], sens=(0, sg, 0), detail=0)


def _gaufre(p, t):
    """Un seul biscuit fermé. Neuf creux, sans barres superposées ni faces coplanaires."""
    grille = (-1, -.80, -.42, -.19, .19, .42, .80, 1)
    points, faces, matieres = [], [], []

    def face(indices, couleur):
        faces.append(indices)
        matieres.append(couleur)

    for y in (-.14, .14):
        for z in grille:
            for x in grille:
                # Arrondir les coins en conservant la largeur des sillons.
                r = .91 if abs(x) == abs(z) == 1 else 1
                points.append((r * x, y, 1 + r * z))
    for i in range(7):
        for j in range(7):
            a = 8 * i + j
            carre = (a, a + 1, a + 9, a + 8)
            face(tuple(k + 64 for k in reversed(carre)), 'ocre')
            if i % 2 == 0 or j % 2 == 0:
                face(carre, 'jaune')
                continue
            fond = len(points)
            for k, (dx, dz) in zip(carre, ((1, 1), (-1, 1), (-1, -1), (1, -1))):
                x, _, z = points[k]
                points.append((x + dx * .028, -.036, z + dz * .028))
            for k in range(4):
                suivant = (k + 1) % 4
                face((carre[k], carre[suivant], fond + suivant, fond + k), 'ocre4')
            face(tuple(range(fond, fond + 4)), 'sombre')
    for j in range(7):
        for a, b in ((j, j + 1), (7 + 8*j, 15 + 8*j), (57 + j, 56 + j), (8*j + 8, 8*j)):
            face((a, a + 64, b + 64, b), 'orange')
    emit([(t*x, t*y, t*z) for x, y, z in points], faces, matieres, at=p, rot=(-32, 0, 0), detail=0)


def _jus(p, t):
    """Gobelet évasé à paille coudée et fruit au bord, vu en plongée."""
    x, y, z = p

    def point(a, b, c):
        return x + a*t, y + b*t, z + c*t

    cyl(p, .38*t, 1.16*t, 'orange', 14, r2=.56*t)
    cyl(point(0, 0, 1.14), .62*t, .15*t, 'ivoire', 14)
    cyl(point(0, 0, 1.28), .49*t, .04*t, 'jaune', 14)
    tube([point(.11, .04, 1.29), point(.23, .24, 1.77), point(.62, .29, 1.90)], .108*t, 'framboise', 8)
    boule(point(-.38, -.20, 1.4), .285*t, 'rouge', 10, 6, (1, 1, .95))
    boule(point(-.26, -.20, 1.68), .18*t, 'feuille2', 8, 5, (1.15, .55, .4), rot=(0, -22, 18))


def totem(sorte, p, t=1.0):
    """grande enseigne en volume, lisible de loin"""
    x, y, z = p; C = s.C
    if sorte == 'gaufre':
        with part('Gaufre en relief'):
            _gaufre(p, t)
    elif sorte == 'jus':
        with part('Jus et paille'):
            _jus(p, t)
    elif sorte == 'bocal':      # un nuage sous verre : panse claire, couvercle cuivré, étiquette
        with part('Bocal à nuage'):
            loft([(0, .46 * t, .46 * t, 0), (.10 * t, .58 * t, .58 * t, 0), (.86 * t, .58 * t, .58 * t, 0), (1.06 * t, .42 * t, .42 * t, 0)], 'turquoise', 16, at=(x, y, z))
            cyl((x, y, z + 1.04 * t), .50 * t, .20 * t, 'ocre2', 16); cyl((x, y, z + 1.22 * t), .40 * t, .05 * t, 'ocre', 16)
            for dx, dz, r in ((-.24, .42, .19), (.03, .54, .25), (.27, .41, .17), (.0, .35, .19)):
                boule((x + dx * t, y - .44 * t, z + dz * t), r * t, 'nuage', 12, 8, (1, .9, 1))
    elif sorte == 'cloche':     # le plat du jour sous sa cloche : plateau, dôme, bouton
        with part('Cloche de service'):
            cyl((x, y, z), .92 * t, .09 * t, 'or_', 20); cyl((x, y, z + .09 * t), .80 * t, .05 * t, 'ivoire', 20)
            boule((x, y, z + .13 * t), .64 * t, 'argent', 18, 10, (1, 1, 1), True); boule((x, y, z + .84 * t), .12 * t, 'or_', 10, 6)
    elif sorte == 'cornet':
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
        FACADES.parvis(x0, x1, y0, y1, z, seed=n)


def goulotte(L, r, m, ferme=False, bord='ivoire', n=8, ep=.05):
    """toboggan : gouttière (ou tube) balayée le long d'une ligne, d'un seul tenant : intérieur, bords, dessous et bouts.
    Deux peaux ouvertes seraient bouchées par la finition, en travers du virage."""
    L = [V(q) for q in L]; k = len(L); a0, a1 = (0, TAU) if ferme else (math.pi * .97, TAU + math.pi * .03); M_ = n if ferme else n + 1; dedans_, dehors_ = [], []; clair_, fonce_ = clair(m), fonce(m)
    for i, q in enumerate(L):
        t = (L[min(i + 1, k - 1)] - L[max(i - 1, 0)]).normalized(); w = t.cross(HAUT).normalized(); u = w.cross(t)
        for R_, S_ in ((r, dedans_), (r + ep, dehors_)): S_ += [q + u * r + (w * math.cos(a) + u * math.sin(a)) * R_ for a in (a0 + (a1 - a0) * j / n for j in range(M_))]
    o = len(dedans_); fs, ms, ls = [], [], []; I = lambda i, j: i * M_ + j % M_
    for i in range(k - 1):
        for j in range(n):
            anneau = ferme and i % 6 > 3
            fs += [(I(i, j), I(i, j + 1), I(i + 1, j + 1), I(i + 1, j)), (o + I(i, j + 1), o + I(i, j), o + I(i + 1, j), o + I(i + 1, j + 1))]; ms += ['ivoire' if anneau else clair_ if j in (n // 2 - 1, n // 2) else m, 'ivoire' if anneau else fonce_ if 1 < j < n - 2 else m]; ls += [True, True]
        if not ferme: fs += [(o + I(i, 0), I(i, 0), I(i + 1, 0), o + I(i + 1, 0)), (I(i, n), o + I(i, n), o + I(i + 1, n), I(i + 1, n))]; ms += [bord or m] * 2; ls += [False] * 2
    for i, sg in ((0, 1), (k - 1, -1)):
        for j in range(n): f = (I(i, j + 1), I(i, j), o + I(i, j), o + I(i, j + 1)); fs.append(f if sg > 0 else f[::-1]); ms.append(bord or m); ls.append(False)
    emit(dedans_ + dehors_, fs, ms, ls, detail=0)
    if bord and not ferme:
        for j in (0, n): tube([(dedans_[I(i, j)] + dehors_[I(i, j)]) / 2 for i in range(k)], .055, bord, 6)
    if ferme:
        for i in (0, k - 1): q = [(dedans_[I(i, j)] + dehors_[I(i, j)]) / 2 for j in range(n)]; tube(q, .06, bord or 'ivoire', 6, True, True)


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
def style_fete(): return FACADES.style() == 'pavillon'      # toiles rayées et colonnes de fête ; les autres mondes ont de vrais toits


def O_lanterne(x, y, z): FACADES.O.lanterne(x, y, z)


@gabarit('accueil')
def accueil(n):
    """guichets à gauche, passage libre à droite pour ceux qui repartent (x de 1,9 à 5,1)"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    g0, g1 = -l / 2 + .5, 1.55; pas = min(1.9, (g1 - g0) / k); x0 = -s.l * .12 - pas * (k - 1) / 2; x0 = max(g0 + pas / 2, min(x0, g1 - pas * (k - .5)))
    y = F + 1.75 + (.35 if n > 2 else 0); H = (2.5, 2.7, 3.0, 3.2, 3.3)[n - 1] if C['monde'].get('dalle') else (3.1, 3.3, 3.35, 3.4, 3.45)[n - 1]      # rive assez haute pour voir les caissiers de dessus
    a, b = max(x0 - pas / 2 - .25, -l / 2 + .15), x0 + pas * (k - .5) + .25      # rien ne sort de la parcelle
    fond = min(p / 2, y + 2.4 + .3 * n); large = n > 1 and C['monde'].get('dalle')
    if C['monde'].get('dalle'): sol(max(a - .5 - .5 * (n == 2), -l / 2), 5.2 if large else b + .4, F + .3, fond, n, .06)
    else: FACADES.parvis(max(a - .5, -l / 2), 5.45, F + .3, fond, .06, seed=n)      # un seul parvis, guichets et sortie du parc compris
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
    mu, m2, cadre, volet = FACADES.teintes(); yh = y + 1.45; Ht = min(s.h * 1.1 - .2, 9)
    with part('Structure'):      # un vrai pavillon : un pan de mur derrière chaque caissier, les couloirs de passage restent ouverts
        FACADES.mur(a - .05, a + .16, y - .28, yh, .06, H); box(((a + b) / 2, y - .34, H - .14), (b - a + .2, .16, .28), FACADES.rive(), b=.02); box(((a + b) / 2, yh, H - .14), (b - a + .2, .16, .28), FACADES.rive(), b=.02)
        for i in range(k):
            x = x0 + i * pas - .2; g_, d_ = (.52, .42) if pas > 1.7 else (.36, .30); FACADES.mur(x - g_, x + d_, yh - .10, yh, .06, H - .2); FACADES.etageres(x - g_ + .06, x + d_ - .06, yh - .10, 1.35, 2); box((x, y - .30, H - .46), (.95, .06, .30), C['nuit'], b=.02); FACADES.cyl_y((x - .28, y - .35, H - .46), .09, .04, C['c'], 10); [box((x + .10, y - .345, H - .41 - .11 * q), (.44 - .14 * q, .02, .05), 'ivoire', b=0) for q in (0, 1)]
            if x + pas / 2 + .36 < b: poteaux([(x + pas / 2 + .36, y - .34), (x + pas / 2 + .36, yh)], .06, H - .2, cadre if cadre != 'ivoire' else C['bs'], .13)
        poteaux([(b, y - .34), (b, yh)], .06, H - .2, C['bs'], .18); [box((b, q, .20), (.30, .30, .30), 'calcaire2', b=.02) for q in (y - .34, yh)]
        FACADES.lanternes([(a + .05, y - .30, 1.75)])
    with part('Toiture'):
        L_ = b - a
        if n < 4 or style_fete():
            if n < 4:
                hp = min(1.05 + .1 * n, .34 * L_ + .3)
                if L_ < 3.0: FACADES.fronton((a + b) / 2, y - .62, H + .02, L_ + .5, hp, yh - y + 1.0, C['toit'])
                else: FACADES.toit_long(max(a - .05, -l / 2 + .56), b + .05, y - .34, yh, H, hp); FACADES.fronton((a + b) / 2, y - .72, H + .16, min(2.6, L_ * .5), min(1.0, hp * .85), (yh - y) / 2 + .7, C['a'])
                if n == 3: FACADES.clocheton((a + b) / 2, (y - .34 + yh) / 2, H + hp + .05, max(.45, min(.7, (Ht - H - hp) / 2.1)))
            else:
                r = min((b - a) / 4 + .55, a + (b - a) * .25 + l / 2 - .08)      # la toile s'arrête à la parcelle
                yc = max(y + .35, min(y - .75 + r, p / 2 - r - .05))      # toile reculée : les caissiers restent visibles
                for q in (0, 1): chapiteau(a + (b - a) * (.25 + .5 * q), yc, r, H, 1.5 + .3 * (n - 4), C['a'] if q == 0 else C['b']); fanion(a + (b - a) * (.25 + .5 * q), yc, H + 1.5 + .3 * (n - 4), C['c'])
        else:
            hp = 1.15; FACADES.toit_long(max(a - .05, -l / 2 + .56), b + .05, y - .34, yh, H, hp); [FACADES.fronton(a + L_ * q, y - .74, H + .16, min(2.0, L_ * .36), .95, (yh - y) / 2 + .7, C['a']) for q in ((.25, .75) if n == 5 else (.5,))]
            FACADES.clocheton((a + b) / 2, (y - .34 + yh) / 2, H + hp + .05, max(.45, min(.62 + .1 * (n - 4), (Ht - H - hp) / 2.1)))
        if L_ >= 3.0 and (n < 4 or not style_fete()): frange(max(a - .05, -l / 2 + .56), b + .05, y - .34, H, 2 * hp / (yh - y + .34), C['a'])
        elif n > 3 and style_fete(): toile(a - .1, b + .1, y - .74, y - .42, H - .22, H - .14, C['a'], pas=.42)      # sous le bord des chapiteaux
        else: toile(a - .1, b + .1, y - .62, y - .38, H - .06, H + .04, C['a'], pas=.42)
    if n == 5 and not style_fete():
        with part('Tourelle'): FACADES.tourelle(max(-l / 2 + .8, a - .1), min(p / 2 - .8, yh + .55), 0, min(H + .5, s.h * .62), .62, C['a'], 1.25)
    # le portail au-dessus du passage libre
    X0, X1, py = 1.75, 5.25, F + .75
    Z = min(s.h - 1.55, (3.0, 3.15, 3.4, 3.8, 4.1)[n - 1]); mid = (X0 + X1) / 2
    with part('Portail'):
        if n < 4 or not style_fete():
            e = .30 + .05 * n
            for x in (X0, X1):      # piliers de la matière des murs, chapeau de toit, lanterne
                box((x, py, .24), (e + .30, e + .30, .48), 'calcaire2', b=.04); box((x, py, Z / 2), (e, e, Z), clair(mu) if clair(mu) != mu else mu, b=.03); [box((x, py, q), (e + .10, e + .10, .09), FACADES.rive(), b=.02) for q in (.95, Z - .72)]
                box((x, py, Z), (e + .22, e + .22, .12), FACADES.rive(), b=.03); w_ = e * .5 + .18; emit([(x - w_, py - w_, Z + .06), (x + w_, py - w_, Z + .06), (x + w_, py + w_, Z + .06), (x - w_, py + w_, Z + .06), (x, py, Z + .10 + w_ * 1.3)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], [C['toit'], fonce(C['toit']), C['toit'], clair(C['toit'])], sens=None, detail=0); boule((x, py, Z + .14 + w_ * 1.3), .09, 'or_', 8, 5); O_lanterne(x, py - e / 2, 1.95)
            A_ = [(X0 + (X1 - X0) * q / 10, py, Z - .42 + .62 * math.sin(math.pi * q / 10) * (.55 + .12 * n)) for q in range(11)]; tube(A_, .12, C['bo'], 8); tube([(x, y_ - .02, z - .26) for x, y_, z in A_], .055, C['bs'], 6)
            for q in range(1, 10): poutre(A_[q], (A_[q][0], py, A_[q][2] - .26), .05, .05, C['bs'], 0)
            enseigne_parc(s.titre, (mid, py - .34, Z - .06), 3.30, 1.42); totem(s.i.get('totem', C['totem']), (mid, py + .10, Z + .46), .42 + .06 * n); poutre((mid, py + .05, A_[5][2] - .06), (mid, py + .08, Z + .50), .16, .16, C['bs'], 0)
            guirlande((X0 + .2, py - .16, Z - .86), (X1 - .2, py - .16, Z - .86), .22, 11, True)
        else:
            for x in (X0 - .05, X1 + .1):
                soubassement(x - .35, x + .35, py - .35, py + .35, .7); loft([(.6, .34, .34, 0), (Z * .75, .27, .27, 0), (Z, .32, .32, 0)], 'ivoire', 12, at=(x, py, 0))
                for t in range(3):
                    cyl((x, py, 1.0 + t * .85), .345 - .02 * t, .3, C['a'], 12)
                chapiteau(x, py, .62, Z, .8, C['b'], n=8, bord=.2)
            tube([(X0, py, Z - .5), ((X0 * 3 + X1) / 4, py, Z + .15), ((X0 + X1) / 2, py, Z + .35), ((X0 + X1 * 3) / 4, py, Z + .15), (X1, py, Z - .5)], .17, C['a'], 8)
            enseigne_parc(s.titre, ((X0 + X1) / 2, py - .44, Z - .16), 2.90, 1.42)
            if n == 5:
                totem(s.i.get('totem', C['totem']), ((X0 + X1) / 2, py + .06, Z + .46), .62)
    [jardiniere(1.0, .5, .42, q, ('rose', 'citron')[q], C['bo'], at=(x, y_, 0)) for q, (x, y_) in enumerate(((a - .1 + .3, F + .55), (X1 + .1 if l / 2 > X1 + .75 else X1 - .1, F + 1.75)))]; FACADES.ardoise(b + .35 if b + .8 < X0 else a + .95, F + .62, .0, pied=True)
    if n > 1:
        verdure(([(l / 2 - .7, p / 2 - .8, 2.9)] if n > 2 else []) + ([(-l / 2 + .6, p / 2 - .7, 3.2)] if n > 3 and style_fete() else []), n)
    if n > 2:
        [drapeau(C[c], (5.4, 6.2, 6.5)[n - 3], at=(x, F + .5, 0)) for x, c in ((X1 + .9, 'c'),)]


# ---------------------------------------------------------------- cabines : vestiaires, sanitaires, essayage
def store_cabine(sommet, largeur, matiere, rot=None):
    """Rideau replié à 12 cm sous le linteau, à poser juste avant la place correspondante."""
    if not .6 <= largeur <= 3:
        raise ValueError("Le store de cabine doit couvrir une seule ouverture.")
    pivot = tuple(round(v, 2) for v in sommet)
    # Un seul volume fermé par ouverture. Les bandes suivent la toile.
    with mobile(f'store_{len(PLACES)}', 'store', pivot):
        demi = largeur / 2
        contour = [(-demi, -.03), (demi, -.03), (demi, .03), (-demi, .03)]
        sommets = [(x, y, z) for z in (-.12, -.10, -.09, -.01, 0) for x, y in contour]
        faces, teintes = [(3, 2, 1, 0), (16, 17, 18, 19)], ['teal', 'ivoire']
        for k, teinte in enumerate(('teal', 'ivoire', matiere, 'ivoire')):
            for j in range(4):
                a, b = 4 * k + j, 4 * k + (j + 1) % 4
                faces.append((a, b, b + 4, a + 4))
                teintes.append(teinte)
        emit(sommets, faces, teintes, at=pivot, rot=rot if rot is not None else (0, 0, 0))


@gabarit('cabines')
def cabines(n):
    """un petit pavillon à portes, jamais une rangée de guérites sur un grand plancher vide"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; mu, m2, cadre, volet = FACADES.teintes()
    e = 1.3; fond = min(k, int((l - .5) / e)); cote = k - fond; g, d = (cote + 1) // 2, cote // 2
    yb = p / 2 - .75; H = (2.35, 2.4, 2.5, 2.6, 2.7)[n - 1]; larg = max(fond * e, 2.6); bx = larg / 2
    lave = s.i['role'] == 'toilet' and n > 2 and not d; eau = s.i['role'] == 'toilet'; m = [C['a'], C['b'], C['c']]
    y0 = F + .5 if cote else max(F + .5, yb - (2.5, 2.7, 2.9, 3.1, 3.2)[n - 1]); sx = l / 2 - .15 if cote else min(l / 2 - .15, bx + (.3, .5, .7, .8, .9)[n - 1])
    if eau or n > 3: FACADES.parvis(-sx, max(sx, l / 2 - .15 if lave else 0), y0, p / 2 - .05, .10, seed=n); FACADES.damier(-bx, bx, yb - 1.35, p / 2 - .1, .125, 'menthe' if eau else C['pave'])
    else: terrasse(-sx, sx, y0, p / 2 - .05, .13, m=C['bo'], m2=C['bm'], bord=C['bs'])
    massif = False; w = 0
    if y0 - F > .9:      # devant : allée dallée et massifs, jamais une plage de gazon ou de planches vide
        w = max(.6, l / 4 - .75); massif = w > .9 and y0 - F > 1.5; massif and FACADES.massif_fleuri(-w, w, F + .35, y0 - .50, n)

    # l'entrée passe entre le massif et les jardinières ; avec des ailes, elle contourne le massif du parvis
    def porte(sg):
        if cote: return [(sg * 1.35, F + 1.15, 0), (sg * 1.35, F + 1.95, 0)]
        return [(sg * (w + .40), y0 - .16, 0), (sg * .42, y0 - .16, 0)] if massif else []

    # Empêcher la finition de rogner la dernière ouverture au bord de la parcelle.
    debut_aile = yb - 2.2 + e / 2
    pas = min(e, (debut_aile - F - .12) / max(g, 1))
    if cote and pas < .95:
        raise ValueError("Aile trop courte pour les cabines. Agrandir la parcelle ou réduire le nombre de places.")

    def cabine(x, y, yaw, c):
        """Cloisons, rideau replié sous le linteau et pastille de service."""
        r = Matrix.Rotation(R(yaw), 3, 'Z')
        if yaw:
            r = r @ Matrix.Diagonal((pas / e, 1, 1))
        T = lambda a, b_, z: V((x, y, 0)) + r @ V((a, b_, z)); r3 = r
        hf = H - .10 if n > 3 else H      # sous la grande pente, le fond affleurerait le toit
        for c0, d0, w in (((-.62, .0, H / 2), (.10, 1.2, H), mu), ((.62, .0, H / 2), (.10, 1.2, H), mu), ((0, .56, hf / 2), (1.24, .10, hf), m2)): box(T(*c0), d0, w, rot=r3, b=0, detail=0)
        for a in (-.62, .62): box(T(a, -.60, H / 2), (.15, .12, H), cadre, rot=r3, b=.02, detail=0)
        box(T(0, -.60, H - .20), (1.38, .14, .40), c, rot=r3, b=.02, detail=0); box(T(0, -.68, H - .20), (1.14, .03, .20), clair(c), rot=r3, b=0, detail=1)
        store_cabine(T(0, -.60, H - .41), 1.078, c, r3)
        box(T(0, .50, H * .60), (.82, .03, .50), 'chaud', rot=r3, b=0)
        if eau:
            box(T(0, .30, .22), (.40, .50, .34), 'ivoire', rot=r3, b=.06); box(T(0, .46, .62), (.44, .18, .46), 'ivoire', rot=r3, b=.04); box(T(0, .24, .41), (.36, .38, .05), 'nuage', rot=r3, b=.02)
        else: box(T(0, .36, .42), (.98, .30, .08), 'clair', rot=r3, b=.01); [box(T(-.3 + .3 * j, .49, 1.62), (.05, .10, .05), 'or_', rot=r3, b=0) for j in range(3)]

    with part('Cabines'):
        for i in range(fond):
            x = (i - (fond - 1) / 2) * e; cabine(x, yb, 0, m[i % 3])
            ya = yb - (.20 if eau else 0)      # debout devant la cuvette, pas dedans
            if n < 3: place((x, ya, 0), [*porte(-1), (x * .55, yb - 1.87, 0), (x, yb - 1.29, 0), (x, ya, 0)], [(x, yb - 1.29, 0), (x * .55 + .4, yb - 1.87, 0), *porte(1)[::-1]], cap=180, mode='cabine')
            else:          # au ras des portes : ni les cabines de côté ni le lavabo ne coupent le passage
                q = max(-l / 2 + 2.0, min(l / 2 - 2.0, x)); u_ = max(-l / 2 + 2.0, min(l / 2 - 2.0, x * .55)); place((x, ya, 0), [*porte(-1), (u_, yb - 1.87, 0), (q, yb - 1.29, 0), (x, yb - 1.29, 0), (x, ya, 0)], [(x, yb - 1.29, 0), (q, yb - 1.29, 0), (min(l / 2 - 2.0, u_ + .4), yb - 1.87, 0), *porte(1)[::-1]], cap=180, mode='cabine')
        for q, sg in ((g, -1), (d, 1)):
            for i in range(q):
                x, y = sg * (l / 2 - .85), debut_aile - (i + .5) * pas
                cabine(x, y, -90 * sg, m[(i + 1) % 3])
                xa = x - sg * (.20 if eau else 0)
                place((xa, y, 0), [(-1.35, F + 2.35, 0), (sg * (l / 2 - 2.5), y, 0), (xa, y, 0)], [(sg * (l / 2 - 2.5), y, 0), (1.35, F + 2.35, 0)], cap=-90 * sg, mode='cabine')      # on contourne la jardinière du parvis
    haut = min(s.h * 1.1, 9); hp = min(.85 + .08 * n, haut - H - .2)
    with part('Murs'):
        for sg in (-1, 1): FACADES.mur(sg * bx - .10 if sg < 0 else bx - .06, sg * bx + .06 if sg < 0 else bx + .10, yb - .42, p / 2 - .12, .06, H); n > 1 and FACADES.O.fenetre_cote(sg * (bx + .06), yb + .05, 1.55, cadre, None, .5, .5)
    with part('Toiture'):
        titre = s.i['titre'].upper()[:20]
        if n == 1: FACADES.fronton(0, yb - .98, H + .02, larg + .5, hp, 1.75, C['toit'], titre)
        else:
            FACADES.toit_long(-bx - .05, bx + .05, yb - .62, p / 2 - .1, H, hp)
            wf = min(larg * .62, max(2.2, .19 * len(titre) + .8)); FACADES.fronton(0, yb - 1.10, H + .20, wf, min(hp, .42 * wf), 1.2, C['a'] if n > 2 else C['toit'], titre, lum=n > 3)
            if n > 3 and not eau and haut - H - hp > .9: FACADES.clocheton(0, yb + .02, H + hp + .02, min(.72, (haut - H - hp) / 2.1))
        if eau:      # une goutte blanche sur disque bleu : l'usage se lit sans l'enseigne
            faite = H + .02 + hp if n == 1 else H + .20 + min(hp, .42 * wf); r = min(.46, (haut - faite - .10) / 2); axe = yb - (.80 if n == 1 else .92)
            if r > .25:
                cyl((0, axe, faite - .06), .10, .20, C['bs'], 10); zc = faite + .10 + r
                FACADES.cyl_y((0, axe + .07, zc), r, .14, 'ivoire', 24); FACADES.cyl_y((0, axe - .04, zc), r * .86, .06, 'bleu', 24)
                boule((0, axe - .12, zc - .16 * r), .40 * r, 'ivoire', 14, 8, (1, .45, 1)); cyl((0, axe - .12, zc - .02 * r), .36 * r, .62 * r, 'ivoire', 14, r2=.02)
        for q, sg in ((g, -1), (d, 1)):
            if q:
                x = sg * (l / 2 - .82); y1 = debut_aile; y2 = y1 - q * pas
                # À l'agrandissement final, deux pignons hauts distinguent les ailes.
                pente = min(1.18, haut - H - .15) if n == 5 else .62
                toit_deux(x - .62, x + .62, y2 + .1, y1 - .1, H, pente, C['toit'], FACADES.rive(), .22, .13, .5, C['toitj'])
                emit([(x - .62, y2 + .06, H), (x + .62, y2 + .06, H), (x, y2 + .06, H + pente)], [(0, 1, 2)], mu, sens=(0, -1, 0), detail=0)
    with part('Équipement'):
        FACADES.lanternes([(sg * (bx + .0), yb - .66, 1.72) for sg in (-1, 1)])
        if n > 2 and not eau: casier(3 if l < 10 else 4, 2, n, C['a'], C['c'], C['b'], at=(-bx + 1.2, y0 + .42, .13)) if not cote else None
        if cote: FACADES.massif_fleuri(-.95, .95, F + .75, F + 1.55, n)
        if lave:
            x = l / 2 - .9; box((x, yb - 1.7, .5), (1.4, .5, .8), fonce('menthe') if 0 else 'beton', b=.03); [box((x + t, yb - 1.96, .5), (.40, .03, .6), 'menthe', b=0) for t in (-.44, 0, .44)]; box((x, yb - 1.7, .92), (1.5, .56, .07), 'ivoire', b=.02)
            for t in (-.36, .36): cyl((x + t, yb - 1.72, .95), .17, .012, 'eau2', 12); tube([(x + t, yb - 1.50, .95), (x + t, yb - 1.50, 1.16), (x + t, yb - 1.62, 1.18)], .025, 'argent', 6)
            box((x, yb - 1.40, 1.5), (1.4, .06, .75), cadre, b=.02); box((x, yb - 1.44, 1.5), (1.26, .02, .62), 'vitre2', b=0); [box((x + t, yb - 1.40, .9), (.07, .07, 1.5), C['bs'], b=0) for t in (-.62, .62)]
    for q, sg in ((g, -1), (d, 1)):
        devant = debut_aile - q * pas if q else yb - .68
        if (sg > 0 or n < 3 or eau or cote) and devant > y0 + .75:
            jardiniere(1.1, .5, .45, 1 if sg < 0 else 2, 'rose' if sg < 0 else 'citron',
                       C['bo'], at=(sg * (bx + (.05 if n == 1 else 0)), y0 + .42, .1))
        if n > 2 and devant > F + .68:
            lampadaire(at=(sg * (l / 2 - .5), F + .45, 0))
    if not cote and l / 2 - bx > 1.0: verdure([(-l / 2 + .55, yb - .5, 1.25), (l / 2 - .55, yb + .2, 1.2)][:2 if not lave else 1], n)


# ---------------------------------------------------------------- comptoirs : restauration rapide, boissons, boutique
def support_degage(x, rayon, visees, limites, jeu=.02):
    """Placer un montant au plus près de x sans masquer les axes (centre, demi-largeur) vus de face."""
    if rayon <= 0 or jeu < 0:
        raise ValueError("Épaisseur de montant ou marge invalide")
    a, b = limites[0] + rayon, limites[1] - rayon
    intervalles = []
    for centre, demi in visees:
        if demi < 0:
            raise ValueError("Demi-largeur de visée négative")
        d = demi + rayon + jeu
        intervalles.append((centre - d, centre + d))
    candidats = [x, a, b] + [v for intervalle in intervalles for v in intervalle]
    libres = [v for v in candidats if a <= v <= b and all(not bas < v < haut for bas, haut in intervalles)]
    if not libres:
        raise ValueError("Aucune position de montant ne dégage les lignes de visée")
    return min(libres, key=lambda v: (abs(v - x), abs(v)))


ENSEIGNE_CAISSE = 'Enseigne de guichet'


def point_a_lire(nom, point):
    """Sur la face visible d'un détail fixe, dans le repère du bâtiment ou du module."""
    if not nom.strip() or len(point) != 3 or not all(math.isfinite(v) for v in point):
        raise ValueError("Indiquer le nom du détail et un point fini sur sa face")
    anc('lecture', point, detail=nom)


def verifier_lecture(surface, objets, reperes, camera):
    """Suivre le rayon de chaque détail vers la caméra sur le maillage final."""
    a, h = map(R, camera)
    direction = V((-math.sin(h)*math.cos(a), -math.cos(h)*math.cos(a), math.sin(a)))
    defauts = []
    for r in reperes:
        if r.get('t') != 'lecture':
            continue
        point, detail = V(r['p']), r['detail']
        # Refuser une cible déplacée dans le vide, même en l'absence de masque.
        if surface.find_nearest(point, .002)[0] is None:
            defauts.append(f"{detail} · repère à plus de 2 mm d'une surface")
            continue
        # Ne pas toucher la face sur laquelle se trouve la cible.
        lieu, _, index, distance = surface.ray_cast(point + direction*.003, direction)
        if lieu is not None:
            defauts.append(f"{detail} · masqué par {objets[index]} à {distance+.003:.3f} m")
    return defauts


def cadrans_masquants(sommets, places, camera):
    """Coordonnées Blender (X, profondeur, hauteur), avant mise en rang des bâtiments."""
    # ParkHud actualise le cadran au-dessus du client (1,66 m). À la limite
    # de visibilité de 58 m, retenir tout le diamètre de 20 unités du panneau
    # de 360, même si le lecteur réduit déjà le cadran. Marge pour son ombre.
    pente, cap = map(R, camera)
    c, s = math.cos(cap), math.sin(cap)
    haut, fond = math.cos(pente), math.sin(pente)
    def projeter(x, y, z):
        return x*c - y*s, (y*c + x*s)*fond + z*haut
    xs, ys = zip(*(projeter(*v) for v in sommets))
    gauche, droite, bas, sommet = min(xs), max(xs), min(ys), max(ys)
    rayon = 10*58/360
    marge = 58/360
    postes = []
    for j, p in enumerate(places, 1):
        if p['mode'] != 'guichet':
            continue
        x, y, z = p['ride'][0]
        u, v = projeter(x, y, z+1.66)
        if (gauche - rayon - marge <= u <= droite + rayon + marge
                and sommet >= v - marge and bas <= v + 2*rayon + marge):
            postes.append(j)
    return postes


def montant_enseigne(ancrage, hauteur, pente, pied, pente_toit, bois='bois', renfort='or_'):
    """Un montant vertical et son renfort avant, taillés sur les deux pans.

    Ancrage au dos du panneau, à mi-hauteur, à l'abscisse du montant.
    Pied = cote de toiture au même aplomb. Pentes signées en degrés vers +Y.
    """
    x, y, z = ancrage
    if not 0 <= pente < 90 or not -90 < pente_toit < 90:
        raise ValueError("Pente incompatible avec un montant vertical")
    t, toit = math.tan(R(pente)), math.tan(R(pente_toit))
    a = .075
    bras = .38 * hauteur * math.cos(R(pente))
    # Les coupes du renfort reposent sur le dos et sur la face du montant.
    # Leur position découle du même profil que les extrémités du montant.
    bas = z - bras*t - 1.65*(bras-a)
    haut = bas + .09*(1.65+t)
    if bras-.09 <= a or bas <= pied+a*abs(toit) or haut >= z-a*t:
        raise ValueError("Place insuffisante pour ancrer le renfort de l'enseigne")
    def prisme(profil, largeur, couleur):
        sommets = [(x+dx, y+dy, h) for dx in (-largeur/2, largeur/2) for dy, h in profil]
        faces = [(3, 2, 1, 0), (4, 5, 6, 7)] + [(j, (j+1)%4, 4+(j+1)%4, 4+j) for j in range(4)]
        emit(sommets, faces, couleur)
    prisme([(-a, pied-a*toit), (a, pied+a*toit), (a, z+a*t), (-a, z-a*t)], .16, bois)
    prisme([(-a, bas), (-a, haut), (.09-bras, z+(.09-bras)*t), (-bras, z-bras*t)], .10, renfort)


def enseigne_guichet(titre, centre, largeur, hauteur, pente, **couleurs):
    """Créer le panneau seul dans le repère du bâtiment. Ses appuis restent dans une autre pièce."""
    if MOD[0]:
        raise ValueError("Déclarer le panneau dans le bâtiment, hors des modules instanciés")
    with part(ENSEIGNE_CAISSE):
        enseigne_inclinee(titre, centre, largeur, hauteur, pente, **couleurs)


def enseigne_inclinee(titre, centre, largeur, hauteur, pente, fond='teal', cadre='or_', encre='ivoire'):
    """Panneau parallèle au pan de toiture. Centre de la face arrière, pente en degrés depuis le sol."""
    if not titre.strip() or largeur < .6 or hauteur < .35 or not 0 <= pente <= 90:
        raise ValueError("Enseigne sans titre ou support trop petit")
    q = Matrix.Rotation(R(pente), 3, 'X')
    def at(z):
        return V(centre) + q @ V((0, 0, z))
    box(at(.051), (largeur, hauteur, .102), cadre, rot=q, b=.025)
    box(at(.121), (largeur - .10, hauteur - .10, .046), fond, rot=q, b=.016)
    # Mesurer les vrais glyphes, accents compris. Une chaîne courte n'a pas
    # la même chasse suivant la police choisie et la largeur des lettres.
    tampon = PILE[-1]
    debut = len(tampon.v)
    texte(titre, (0, 0, 0), 1, encre, rot=(0, 0, 0))
    lettres = tampon.v[debut:]
    if not lettres:
        raise ValueError("Lettrage vide")
    bas, haut = (V((fn(v.x for v in lettres), fn(v.y for v in lettres), 0)) for fn in (min, max))
    milieu = (bas + haut) * .5
    k = min((largeur - .32) / (haut.x - bas.x), (hauteur - .24) / (haut.y - bas.y))
    for j in range(debut, len(tampon.v)):
        tampon.v[j] = at(.151) + q @ ((tampon.v[j] - milieu) * k)


def enseigne_parc(titre, centre, largeur, hauteur, pente=58, fond='nuit', cadre='or_', encre='ivoire'):
    """Le nom du parc sur deux lignes, penché vers la caméra : il se lit dès la vue de départ. Centre de la face arrière, pente depuis le sol."""
    mots = titre.split()
    if len(titre) > 8 and len(mots) > 1:
        coupe = min(range(1, len(mots)), key=lambda i: max(len(' '.join(mots[:i])), len(' '.join(mots[i:]))))
        lignes = [' '.join(mots[:coupe]), ' '.join(mots[coupe:])]
    else: lignes = [titre]
    q = Matrix.Rotation(R(pente), 3, 'X'); at = lambda x, y, z: V(centre) + q @ V((x, y, z))
    box(at(0, 0, .05), (largeur, hauteur, .10), cadre, rot=q, b=.03); box(at(0, 0, .12), (largeur - .14, hauteur - .14, .05), fond, rot=q, b=.015)
    tampon = PILE[-1]; blocs = []
    for t in lignes:
        d = len(tampon.v); texte(t, (0, 0, 0), 1, encre, rot=(0, 0, 0)); L = tampon.v[d:]; blocs.append((d, len(tampon.v), *[f(v[i] for v in L) for i in (0, 1) for f in (min, max)]))
    hl = (hauteur - .14) / len(lignes); k = min([(largeur - .42) / (x1 - x0) for _, _, x0, x1, _, _ in blocs] + [(hl - .16) / (y1 - y0) for _, _, _, _, y0, y1 in blocs])
    for j, (d, e, x0, x1, y0, y1) in enumerate(blocs):
        my = hl * ((len(lignes) - 1) / 2 - j) * .94
        for i in range(d, e): v = tampon.v[i]; tampon.v[i] = at((v[0] - (x0 + x1) / 2) * k, my + (v[1] - (y0 + y1) / 2) * k, .15 + v[2] * k)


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
    """maisonnette, pavillon, puis halle à clocheton et tourelle : un vrai commerce à chaque niveau"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; mu, m2, cadre, volet = FACADES.teintes()
    magasin = s.i['role'] == 'shop'; pas = min(1.45, (l - 1.6) / k); w = max((2.3, 3.0, 3.8, 4.6, 5.4)[n - 1], k * pas + .7); w = min(w, l - .5)
    y = F + 2.35; D = min(p / 2 - .15 - y, (1.7, 1.8, 2.1, 2.4, 2.7)[n - 1]); haut = s.h * 1.12 + .25
    leve = max(0, min(1, (haut - 5.1) / .3)); H = (2.55, 2.6, 2.7, 2.8, 2.9)[n - 1] + (.45, .62, .53, .45, .39)[n - 1] * leve; Hm = H + (.40 * leve if n == 1 else 0)      # rive haute et auvent court : la caméra plongeante voit l'équipe derrière le comptoir
    sol(-w / 2 - (.3 if n < 4 else .5), w / 2 + (.3 if n < 4 else .5), F + .4, y + D + .1, n)
    X = [(i - (k - 1) / 2) * pas for i in range(k)]; produits = (C['a'], C['c'], C['b'], 'menthe') if magasin else ('rose', 'citron', 'menthe', 'orange')
    for x in X:
        place((x, y - .72, 0), [(x - .1, y - 1.0, 0), (x, y - .72, 0)], [(x + .35, F + .75, 0)], cap=0, mode='guichet'); employe(x, y + .62 - .12 * leve, .1)
    with part('Comptoir'): FACADES.comptoir(-w / 2 + .06, w / 2 - .06, y, .1, k, produits, m=C['a'])
    with part('Structure'):
        FACADES.mur(-w / 2, w / 2, y + D - .18, y + D, .1, Hm)
        for sg in (-1, 1):
            q = sg * (w / 2 - .02); FACADES.mur(q - .09, q + .09, y + .3, y + D - .1, .1, Hm)
            if D > 1.6: FACADES.O.fenetre_cote(q + sg * .08, y + D * .58, 1.55, cadre, volet if D > 2.0 else None, .62, .66)
            box((q, y - .40, Hm / 2), (.17, .17, Hm), C['bs'], b=.02, detail=0); box((q, y - .40, .30), (.28, .28, .40), 'calcaire2', b=.03); poutre((q, y - .40, H - .72), (q - sg * .42, y - .40, H - .30), .08, .08, C['bs'], 0)
        box((0, y - .40, H - .16), (w + .1, .16, .26), FACADES.rive(), b=.02); box((0, y + D - .22, 1.9), (w - .5, .02, 1.3), 'chaud', b=0); FACADES.etageres(-w / 2 + .22, w / 2 - .22, y + D - .22, 1.30, 3 if n > 2 else 2, produits + ('ivoire',))
        FACADES.lanternes([(sg * (w / 2 - .02), y - .46, 1.80) for sg in (-1, 1)])
    hp = min((.95, .95, 1.05, 1.15, 1.25)[n - 1], haut - H - .4); titre = s.i['titre'].upper()[:20]; motif = 'motif' in s.i; t = themes.totem(s.i)
    produit = not motif and t in ('gaufre', 'jus', 'bocal')
    if produit:
        # Garder le relief au-dessus du faîtage, y compris sur les kiosques bas.
        hp = min(hp, max(.52, haut - H - 1.93))
    with part('Toiture'):
        if n == 1: hf, zf, wf = hp, H + .04 + .40 * leve, w + .34; FACADES.fronton(0, y - .62 + .12 * leve, zf, wf, hf, D + .85, C['toit'], titre)
        else:
            FACADES.toit_long(-w / 2, w / 2, y - .34, y + D, H, hp); wf = min(w * .74, max(2.1, .19 * len(titre) + .8)); hf, zf = min(hp - .1, .40 * wf), H + .22 + .36 * leve      # l'enseigne reste devant la rive, au-dessus de l'auvent court
            FACADES.fronton(0, y - .82 + .32 * leve, zf, wf, hf, D / 2 + .75 - .32 * leve, C['a'] if n > 2 else C['toit'], titre, lum=n > 3)
        if produit and n == 5:
            # Deux lanternons de part et d'autre du signe. Le dernier niveau
            # reste distinct même sans place pour une tourelle au sol.
            rayon = min(.98, (haut - H - hp - .04) / 1.62)
            for cote in (-1, 1):
                FACADES.clocheton(cote * w * .34, y - .17 + D / 2, H + hp + .02,
                                  rayon, m=C['a'], epi=False)
        else:
            if n > 3 and not motif: FACADES.clocheton(-w * .27, y - .17 + D / 2, H + hp + .02, max(.42, min(.62, (haut - H - hp) / 2.1)))
            if n > 2: FACADES.O.cheminee(w * .33, y + D * .72, H + hp * .9, 'calcaire4')
    with part('Auvent'):
        if n > 1 and leve >= 1: frange(-w / 2, w / 2, y - .34, H, 2 * hp / (D + .34), C['a'])
        else: toile(-w / 2 - .12, w / 2 + .12, y - 1.30 + .74 * leve, y - .44 + .08 * leve, H - .56 + .52 * leve, H - .24 + .32 * leve, C['a'], pas=.42)      # bandeau festonné court : à 46° de plongée, les visages restent dégagés
    if n == 5 and l / 2 - w / 2 > .55:
        with part('Tourelle'): FACADES.tourelle(-min(l / 2 - .72, w / 2 + .42), y + D - .55, 0, H + .1, .56, C['a'], 1.2)
    if motif:
        r = (.52, .60, .67, .75, .83)[n - 1]; pied = min(zf + hf + .10, haut - 2 * r); axe = y - .55 if n > 1 else y - .35
        with part('Support de l’insigne'): bloc(-.20, .20, axe - .10, axe + .12, zf + hf * .5, pied + .04, C['bs'], b=.02); [poutre((sg * .5 * r, axe + .08, zf + hf * .45), (sg * .3 * r, axe + .04, pied + .22), .07, .07, C['bs'], 0) for sg in (-1, 1)]
        medaillon(n, axe, pied)
    elif produit:
        axe = y - (.35 if n == 1 else .55)
        pied = zf + hf + .35
        taille = min(1.02 + .03*n, (haut - pied) / 2)
        if taille < .50:
            raise ValueError(f"{s.i['id']} N{n} · hauteur insuffisante pour lire le produit au-dessus du toit")
        with part('Support du produit'):
            cyl((0, axe, zf + hf + .07), .24, .26, C['bs'], 12)
            cyl((0, axe, pied - .08), .42*taille, .10, FACADES.rive(), 14)
        totem(t, (0, axe, pied), taille)
    else:
        with part('Totem'):
            if n < 4: ech = (.50, .55, .60)[n - 1]; z = zf + hf + .10; q = (0, y - .45, z); cyl((0, y - .45, z - .10), .24, .14, FACADES.rive(), 12)
            else: ech = .74 if n == 4 else .86; q = (w * .30, y + .12, H + (.80 if n == 4 else .42)); cyl((q[0], q[1], H + .05), .30, q[2] - H - .02, FACADES.rive(), 12)
            totem(t, q, min(ech, max(.4, (haut - q[2]) / 2.0)))
    # le perron raconte le commerce : tableau du jour, jardinières, tonneau ou présentoir
    FACADES.ardoise(w / 2 + .02, y - 1.35, .1, pied=True); jardiniere(.95, .46, .42, n, 'rose', C['bo'], at=(-w / 2 - .02, y - 1.20, .1))
    if n > 1: jardiniere(.95, .46, .42, n + 1, 'citron', C['bo'], at=(w / 2 + .05, y - .52, .1))
    if n > 2 and magasin: FACADES.O.presentoir(-w / 2 + .2, F + .80, .1)
    if n >= 4:
        guirlande((-w / 2 - .3, F + .55, 2.6), (w / 2 + .3, F + .55, 2.6), .35, 11); poteaux([(-w / 2 - .3, F + .55), (w / 2 + .3, F + .55)], 0, 2.65, C['bs'], .1)
    if l - w > 1.6: verdure([(l / 2 - .45, p / 2 - .6, 1.25)] + ([(-l / 2 + .5, p / 2 - .7, 2.8)] if n in (3, 4) else []), n)



# ---------------------------------------------------------------- repas assis
@gabarit('restaurant')
def restaurant(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; mu, m2, cadre, volet = FACADES.teintes()
    D = (2.0, 2.3, 2.5, 2.6, 2.8)[n - 1]; H = (3.05, 3.1, 3.15, 3.2, 3.25)[n - 1]; w = min(l - .6, (3.6, 5.8, 7.4, 8.8, 10.8)[n - 1]); yk = p / 2 - .15 - D; haut = s.h * 1.12 + .25
    tables = -(-k // 4); par = min(tables, max(1, int((l - .6) / 2.55))); rangs = -(-tables // par); T = max(par * 2.55, 3.2)
    y1 = yk - .15; y0 = max(F + .55, y1 - rangs * 2.35 - .5); bx = max(T, w) / 2 + .15
    sol(-bx, bx, y0, p / 2 - .05, n)
    reste = k
    for t in range(tables):
        r, c = divmod(t, par); ici = min(par, tables - r * par); x = (c - (ici - 1) / 2) * 2.55; y = y1 - 1.35 - r * 2.35
        nb = min(4, reste); reste -= nb
        table_ronde(C['a'] if (r + c) % 2 else C['b'], ch=4, at=(x, y, .13), par=(C['c'] if (r + c) % 2 else C['a']) if r == rangs - 1 and rangs > 1 and c % 2 == 0 else None)      # un parasol au dernier rang seulement : la façade et l'enseigne restent visibles
        for i in range(nb):
            a = TAU * i / 4 + .5; sx, sy = x + .72 * math.cos(a), y + .72 * math.sin(a); ax, ay = x + 1.2 * math.cos(a), y + 1.2 * math.sin(a); ya = y - 1.18
            seat = (sx, sy, .06)
            place(seat, [(x - 1.27 if math.cos(a) < 0 else x + 1.27, ya, 0), (ax, ay, 0), seat], [(ax, ay, 0), (x + 1.27 if math.cos(a) > 0 else x - 1.27, ya, 0)], pose='assis', cap=(270 - math.degrees(a)) % 360, mode='table')
    yw = yk + 1.0      # le mur de la salle recule derrière le comptoir : le serveur se voit au travail
    with part('Cuisine'):
        FACADES.mur(-w / 2, w / 2, yw, p / 2 - .15, .1, H); wc = w * (.62 if n > 1 else .92); xc = -(w - wc) / 2 + .1 if n > 1 else 0
        FACADES.comptoir(xc - wc / 2, xc + wc / 2, yk + .22, .1, 2 if n > 1 else 1, ('orange', 'citron', 'vert', 'creme'), m=C['a'])
        pan = (w - .1) / max(2, round(w / 2.6)); [employe(x, yk + .66, .1) for x in ((-pan / 2,) if n < 3 else (-w / 2 + .05 + pan * .30, -w / 2 + .05 + pan * .74))]      # dans la travée de gauche, hors du poteau et de l'enseigne : toute l'équipe se voit
        if n > 1: FACADES.O.entree(w / 2 - .95, yw, .1, volet if volet != 'ivoire' else C['b'], cadre)
        q = max(1, int((wc - .3) / 1.55))
        for i in range(q): x = xc - wc / 2 + wc * (i + .5) / q; FACADES.etageres(x - .55, x + .55, yw, 1.45, 2, ('ivoire', C['c'], 'vert', C['a']))      # des étagères partout : la rive du toit cachait les vitrines du fond à la caméra du jeu
        for sg in (-1, 1): FACADES.O.fenetre_cote(sg * w / 2, (yw + p / 2) / 2, 1.6, cadre, None, .5, .7)
        for i in range(max(2, round(w / 2.6)) + 1):
            x = -w / 2 + .05 + (w - .1) * i / max(2, round(w / 2.6)); box((x, yk - .05, H / 2), (.16, .16, H), C['bs'], b=.02, detail=0); box((x, yk - .05, .28), (.26, .26, .36), 'calcaire2', b=.03)
        box((0, yk - .05, H - .15), (w + .1, .16, .26), FACADES.rive(), b=.02); FACADES.lanternes([(x, yk - .10, 1.85) for x in (-w / 2 + .05, w / 2 - .05)])
    titre = s.i['titre'].upper()[:20]; hp = min((1.05, 1.1, 1.25, 1.4, 1.5)[n - 1], haut - H - .5)
    with part('Toiture'):
        if n == 1: FACADES.fronton(0, yk - .42, H + .02, w + .36, min(1.15, haut - H - .6), D + .6, C['toit'], titre)
        else:
            FACADES.toit_long(-w / 2, w / 2, yk - .02, p / 2 - .15, H, hp); wf = min(w * .5, max(2.4, .19 * len(titre) + .9)); FACADES.fronton(0, yk - .56, H + .20, wf, min(hp - .1, .40 * wf), D / 2 + .7, C['a'] if n > 2 else C['toit'], titre, lum=n > 3)
            if n > 3:      # lucarnes habitées de part et d'autre du fronton
                for x in ((-w * .35, w * .35) if n == 4 else (-w * .38, w * .26)): bloc(x - .5, x + .5, yk + .38, yk + 1.3, H + .25, H + .95, mu, b=.02); fenetre(.56, .46, cadre, at=(x, yk + .36, H + .66)); FACADES.fronton(x, yk + .28, H + .95, 1.15, .5, 1.1, C['toit'], oeil=False)
        x = -w * .33 if n < 5 else w * .40; z = H + hp * .78; bloc(x - .28, x + .28, p / 2 - .95, p / 2 - .42, H + .1, z + .75, 'calcaire4', b=.03); [box((x + dx, p / 2 - .955, z + dz), (.22, .03, .12), 'calcaire2', b=0, detail=1) for dx, dz in ((-.1, .1), (.08, .3), (-.06, .52))]; bloc(x - .36, x + .36, p / 2 - 1.03, p / 2 - .34, z + .72, z + .86, 'sombre', b=.02); cyl((x, p / 2 - .68, z + .86), .13, .26, 'terre2', 9)
    if n == 5:
        with part('Tourelle'): FACADES.tourelle(-w / 2 + .35, p / 2 - .85, .1, H + .9, .72, C['a'], min(1.45, haut - H - 1.7))
        if s.i.get('totem') != 'cloche': totem(s.i.get('totem', 'burger'), (w * .30, yk + 1.75, H + hp + .10), min(.7, max(.3, (haut - H - hp) / 1.4)))
    elif n > 2: (s.i.get('totem') != 'cloche' and totem(s.i.get('totem', 'burger'), (w * .30, yk + .45, H + .45), .55)) if n == 3 else FACADES.clocheton(0, (yk + p / 2) / 2 - .08, H + hp + .02, max(.42, min(.62, (haut - H - hp) / 2.1)))
    if s.i.get('totem') == 'cloche':      # le plat signe la façade, au sommet du pignon, à tous les niveaux
        faite = H + .02 + min(1.15, haut - H - .6) if n == 1 else H + .20 + min(hp - .1, .40 * wf); axe = yk - .05
        with part('Support du plat'): cyl((0, axe, faite + .07), .22, .23, C['bs'], 12)
        totem('cloche', (0, axe, faite + .28), min(.92 + .03 * n, (haut - faite - .28) / .98))
    if n >= 4:      # guirlandes au-dessus de la terrasse : la vue reste dégagée
        with part('Pergola'):
            q = min(l / 2 - .12, T / 2 + .38); poteaux([(-q, y0 + .2), (q, y0 + .2), (-q, y1 - .3), (q, y1 - .3)], 0, 2.7, C['bs'], .13)
            for t in range(4): guirlande((-q, y0 + .2 + (y1 - y0 - .5) * t / 3, 2.65), (q, y0 + .2 + (y1 - y0 - .5) * t / 3, 2.65), .3, 11)
            [poutre((x, y0 + .2, 2.7), (x, y1 - .3, 2.7), .1, .14, C['bo']) for x in (-q, q)]
    FACADES.ardoise(-bx - .10, y0 + .28, .0, pied=True); [jardiniere(1.2, .46, .5, i, ('rose', 'citron')[i], C['bo'], at=(sg * (bx - .16), y1 - .6, .1), yaw=90) for i, sg in enumerate((-1, 1))]
    if n > 2: [cyl((bx - .35 - .5 * i, yk + .40 - .05 * i, .1), .26, .62, 'bois', 12, .24) or [cyl((bx - .35 - .5 * i, yk + .40 - .05 * i, .1 + z), .272, .05, 'anthracite', 12) for z in (.12, .44)] for i in range(2)] if bx - w / 2 > 1.1 else None
    if l / 2 - bx > .7: verdure([(-l / 2 + .5, p / 2 - .9, 3 if n > 1 else 1.3), (l / 2 - .5, p / 2 - .8, 1.3)], n)


# ---------------------------------------------------------------- repos
@gabarit('transats', 'repos')
def transats(n):
    """un salon de plein air : lits de repos à l'ombre, tablettes, fleurs ; le plancher n'est jamais nu"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; plage = 'palmier' in C['arbres']
    par = min(k, max(3, min(int((l - 1.6) / 1.15), (4, 3, 4, 5, 6)[n - 1]))); rangs = -(-k // par); w = par * 1.15 + 1.4
    X = lambda c, m: (c - (m - 1) / 2) * 1.15 + (.45 if c >= m / 2 else -.45) + (.0 if m % 2 == 0 else -.575)
    prof = 2.25; y1 = p / 2 - .9; bas = y1 - rangs * prof; z = .06 if n == 1 else .13; x0, x1, yf = -w / 2 - .25, w / 2 + .25, y1 + .55
    if n == 1:
        P = arrondi(rect(x0 - .15, x1 + .15, y1 - 2.4, yf), .8, 5); prisme(P, -.05, .06, 'calcaire2', 'sable' if plage else C['pave'], b=.03)
        if not plage: FACADES.parvis(x0 + .1, x1 - .1, y1 - 2.2, yf - .2, .06, seed=3)
        else:
            r = random.Random(5); [boule((r.uniform(x0, x1), r.uniform(y1 - 2.2, yf - .2), .06), r.uniform(.03, .06), r.choice(('ivoire', 'corail', 'ocre3')), 5, 3) for _ in range(14)]
    else: terrasse(x0, x1, bas - .05, yf, .13, m=C['bo'], m2=C['bm'], bord=C['bs'])
    for i in range(k):
        r, c = divmod(i, par); ici = min(par, k - r * par); x = X(c, ici); y = y1 - .75 - r * prof
        transat((C['a'], C['b'], C['c'])[(c + r) % 3], at=(x, y, z)); q = (x, y - .28, z - .22); dev = y - 1.12
        al = 0; place(q, [(al, bas - .3, 0), (al, dev, 0), (x, dev, 0), (x, y - .78, 0), q], [(x, y - .78, 0), (x, dev, 0), (al, dev, 0), (al, bas - .3, 0)], pose='allonge', cap=180, mode='repos')
    libre = [x for x in ((X(c, par) + X(c + 1, par)) / 2 for c in range(par - 1)) if abs(x) > .4]      # entre deux lits, jamais dans l'allée
    for r in range(rangs):
        y = y1 - .55 - r * prof
        for j, x in enumerate(libre if len(libre) < 3 else libre[::2]):
            if n > 3 and r == 0: continue      # rang couvert par la treille
            parasol((C['a'], C['b'], C['c'])[(j + r) % 3], .98, 2.2, at=(x, y + .12, z))
        for j, x in enumerate(libre):      # tablette, verre et magazine
            cyl((x, y - .32, z), .035, .36, 'anthracite', 6); cyl((x, y - .32, z + .36), .17, .035, 'clair', 10); cyl((x + .05, y - .30, z + .395), .035, .12, ('citron', 'orange', 'rose')[(j + r) % 3], 7)
    if n >= 2:      # écran végétal à l'arrière, garde-corps bas sur les côtés
        q = max(2, round((x1 - x0) / 1.5)); [jardiniere(1.35, .4, .5, i, ('rose', 'citron', 'framboise')[i % 3], C['bo'], at=(x0 + (x1 - x0) * (i + .5) / q, yf - .16, z)) for i in range(q)]
    if n >= 3: [garde([(x, bas + .3, z), (x, yf - .5, z)], .8, C['bs'], 'clair', corde=True) for x in (x0 + .05, x1 - .05)]
    if n >= 4:
        with part('Treille'): FACADES.treille(x0 + .17, x1 - .17, y1 - 1.55, y1 + .30, 2.75 if n == 4 else 2.95, seed=n)
    if n == 5:
        with part('Lanternes'): [guirlande((x0 + .25, y1 - 1.55 - q, 2.9), (x1 - .25, y1 - 1.55 - q, 2.9), .35, 13) for q in (0,)]; [lampadaire(at=(sg * (x1 + .15), bas + .4, 0)) for sg in (-1, 1)]
    if n >= 4 and l / 2 - x1 > 1.1:
        with part('Bar du solarium'): x = -x1 - .62; bloc(x - .5, x + .5, y1 - .9, y1 + .1, 0, .1, C['bs']); FACADES.comptoir(x - .45, x + .45, y1 - .5, .1, 1, ('citron', 'orange', 'rose'), False, C['b']); parasol(C['b'], min(.95, l / 2 - .03 + x), 2.3, at=(x, y1 - .1, 0))      # la toile reste sur le terrain
    if n > 1:      # le nom est au fond, au-dessus des fleurs ou sur la treille : il ne cache personne
        yy, zz = (yf - .10, 2.85) if n < 4 else (y1 - 1.865, 2.75 if n == 4 else 2.95); enseigne(s.i['titre'].upper()[:20], min(3.0, w * .6), .42, C['nuit'], at=(0, yy - .06, zz)); n < 4 and poteaux([(-1.2, yy + .06), (1.2, yy + .06)], .1, 3.10, C['bs'], .11)
    # un arbre seulement s'il pousse à côté du plancher : jamais au travers des parasols ni de la treille
    arbre = lambda t: t if l / 2 - .5 > w / 2 + .9 else 1.25
    verdure([(-l / 2 + .5, y1 - .2, arbre(3.0)), (l / 2 - .5, y1 - .4, arbre(3.3) if n > 1 else 1.3)] + ([(l / 2 - .5, bas + .5, 1.2)] if l - w > 1.6 else []), n)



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
    if n < 3:      # plage de lames autour du petit bassin, au ras de l'eau
        G_ = decale(P, .95); prisme([(max(-l / 2 + .15, min(l / 2 - .15, x)), max(F + .35, min(p / 2 - .1, y))) for x, y in G_], -.05, .07, C['bs'], C['bo'], b=.02)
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
                chapiteau(cx, cy - .12, 1.75, H + 2.05, 1.05, C['a'], n=10); fanion(cx, cy - .12, H + 3.0, C['c'])      # le toit rond reste au-dessus de la parcelle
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
                a, b = max(i0 + 1, int(fr * .25)), int(fr * .8); goulotte(L[i0:a + 1], ray, m[j]); goulotte(L[a:b + 1], ray + .04, m[j], True, n=10); goulotte(L[b:], ray, m[j])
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
        kart = s.i.get('monture', 'kart') == 'kart'; prisme(decale(P, .34), -.05, .035, 'beton2' if kart else 'terre', 'beton2' if kart else 'terre'); aplat(P, .06, C.get('piste') if C.get('piste') not in (None, 'gravier') else 'ardoise' if kart else 'gravier')
        for Q, dedans_ in ((decale(P, .02), 0), (decale(P, -larg + .02), 1)):      # vibreurs bicolores continus, des deux côtés de la piste
            for i in range(44):
                u, v = V((*Q[i], 0)), V((*Q[(i + 1) % 44], 0)); L_ = (v - u).length; q_ = max(1, round(L_ / .55)); g_ = math.degrees(math.atan2(v.y - u.y, v.x - u.x))
                for e_ in range(q_): h_ = u.lerp(v, (e_ + .5) / q_); box((h_.x, h_.y, .07), (L_ / q_ + .02, .26, .07), (C['a'], 'ivoire')[(i + e_) % 2] if kart else ('bois', 'clair')[(i + e_) % 2], rot=(0, 0, g_), b=0, detail=0)
        Q = decale(P, -larg / 2)
        for i in range(0, 44, 2 if not kart else 1):      # axe pointillé et gomme sur la trajectoire
            u, v = V((*Q[i], 0)), V((*Q[(i + 1) % 44], 0)); g_ = math.degrees(math.atan2(v.y - u.y, v.x - u.x)); h_ = (u + v) / 2
            if i % 2 == 0: box((h_.x, h_.y, .062), ((v - u).length * .8, .07, .012), 'ivoire' if kart else 'gravier2', rot=(0, 0, g_), b=0, detail=1)
        O_ = decale(P, .62 if kart else .5)
        for i in range(44):      # protections en pile dans les virages : pneus peints ou bottes de paille
            q_ = O_[i]; q_ = (max(-l / 2 + .2, min(l / 2 - .2, q_[0])), min(p / 2 - .2, q_[1]))
            if abs(q_[0]) > a * .62 and q_[1] > cy - b * .55 and i % 2 == 0:
                if kart: [cyl((q_[0], q_[1], .02 + .17 * z_), .24, .16, ((C['a'], 'ivoire'), ('noir', 'noir'))[z_ % 2][(i // 2) % 2], 10) for z_ in range(2)]; cyl((q_[0], q_[1], .36), .11, .02, 'nuit', 8)
                else: tube([(q_[0] - .3, q_[1], .26), (q_[0] + .3, q_[1], .26)], .25, 'panneau2', 10)
    prisme(decale(I, -.12), -.05, .2, 'sable' if eau else 'calcaire2', 'sable' if eau else 'calcaire2', b=.04); T_ = decale(I, -.30); prisme(T_, .1, .34, C['herbe'], C['herbe'], b=.10); T_ = decale(T_, -.16); tx0, tx1 = min(q[0] for q in T_), max(q[0] for q in T_); bandes = max(3, round((tx1 - tx0) / .85))
    for i in range(0, bandes, 2):      # tonte en bandes : la pelouse centrale n'est pas une tache unie
        u0, u1 = tx0 + (tx1 - tx0) * i / bandes, tx0 + (tx1 - tx0) * (i + 1) / bandes; vs = []
        for q in range(4): x = u0 + (u1 - u0) * q / 3; b0, b1 = coupe(T_, max(tx0 + .02, min(tx1 - .02, x))); vs += [(x, b0, .347), (x, b1, .347)]
        emit(vs, [(2 * q, 2 * q + 2, 2 * q + 3, 2 * q + 1) for q in range(3)], 'herbe3' if C['herbe'] == 'herbe' else 'herbe2', sens=(0, 0, 1), detail=0)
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
    ym = (y0 + y1) / 2; hz = y1 - y0
    with part('Jardin central'):      # bosquets d'arbres d'âges différents, rochers groupés, massifs en fleurs : composé dès le niveau 1
        for i, (x, y, t_) in enumerate(((A + 1.15, ym + hz * .16, 3.0 + .15 * n), (A + 1.95, ym + hz * .28, 2.3), (A + 1.0, ym - hz * .18, 1.3), (B - 1.15, ym + hz * .18, 2.8 + .2 * n), (B - 2.0, ym + hz * .30, 2.2), (B - 1.05, ym - hz * .16, 1.25))): VEGETAUX[(C['arbres'] if t_ > 2 else C['arbustes'])[i % len(C['arbres'] if t_ > 2 else C['arbustes'])]](t_ if t_ > 2 else t_ - .6, (i + n) % 3, (x, y, .32), i * 67)
        for x, y, q in ((A + 1.75, ym - hz * .22, 1), (B - 1.85, ym - hz * .22, 2)): rocher((x, y, .26), .42, .36, .46, seed=q); rocher((x + .42, y - .14, .26), .24, .22, .26, seed=q + 3); rocher((x - .34, y - .20, .26), .18, .17, .18, seed=q + 5)
        mf = min((B - A) * .20, 1.9); FACADES.massif_fleuri((A + B) / 2 - mf, (A + B) / 2 + mf, y0 + .42, y0 + .42 + min(1.0, hz * .20), n, z=.32)
        if n < 5:      # poste des commissaires : une cabane sur pilotis, puis son drapeau et son tableau
            x, y = (A + B) / 2, ym + hz * .18; w_ = .72 + .08 * n; z_ = .34 + .30 * n; poteaux([(x + u * w_ * .8, y + v * w_ * .7) for u in (-1, 1) for v in (-1, 1)], .3, z_, C['bs'], .13); bloc(x - w_ - .1, x + w_ + .1, y - w_ - .25, y + w_, z_, z_ + .12, C['bo'], b=.02)
            FACADES.mur(x - w_ + .05, x + w_ - .05, y - w_ + .45, y + w_ - .1, z_ + .12, z_ + 1.35); fenetre(.8, .55, 'ivoire', at=(x, y - w_ + .42, z_ + .86)); FACADES.fronton(x, y - w_ + .12, z_ + 1.35, 2 * w_ + .1, .62, 2 * w_ - .1, C['toit'], oeil=False); garde([(x - w_, y - w_ - .15, z_ + .12), (x + w_, y - w_ - .15, z_ + .12)], .5, C['bs'], 'clair', pas=.7); fanion(x + w_ * .7, y + .1, z_ + 1.75, C['b'])
            escalier((x + w_ + .75, y - w_ * .5, .34), (x + w_ + .05, y - w_ * .5, z_ + .1), .6, C['bo'], C['bs']) if n > 1 else None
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
            r = min(1.75, (B - A) * .19, (y1 - y0) * .28)
            cyl((x, y, .30), r * .95, .24, 'calcaire2', 16); cyl((x, y, .50), r * .88, .06, C['pave'], 16); P8 = [(x + .80 * r * math.cos(TAU * (i + .5) / 8), y + .80 * r * math.sin(TAU * (i + .5) / 8)) for i in range(8)]
            poteaux(P8, .5, 2.15, 'ivoire', .13); garde([(*q, .54) for q in P8[6:] + P8[:4]], .6, 'ivoire', C['a'], pas=.8); cyl((x, y, 2.1), r, .16, FACADES.rive(), 16)
            for j_, (r1, r2, z1, z2) in enumerate(((1.12, .80, 0, .42), (.82, .50, .40, .80), (.52, .10, .78, 1.22))): cyl((x, y, 2.24 + z1), r * r1, z2 - z1, (C['toit'], clair(C['toit']), C['toit'])[j_], 16, r2=r * r2); cyl((x, y, 2.22 + z1), r * r1 + .03, .06, clair(C['toit']), 16)
            totem(C.get('totem'), (x, y, 3.42), .62); cyl((x, y, .56), r * .34, .45, C['bo'], 12); cyl((x, y, 1.0), r * .40, .06, 'ivoire', 14)
    elif n == 5:
        with part('Phare de l’île'):
            x, y = (A + B) / 2 - .3, (y0 + y1) / 2; loft([(.3, .75, .75, 0), (1.6, .6, .6, 0), (2.7, .5, .5, 0)], 'ivoire', 14, at=(x, y, 0)); [cyl((x, y, t), .66 - .05 * i, .4, C['a'], 14) for i, t in enumerate((.9, 1.9))]; cyl((x, y, 2.7), .62, .1, C['bs'], 14); cyl((x, y, 2.8), .34, .5, 'lueur', 10); chapiteau(x, y, .55, 3.3, .6, C['a'], C['a'], 8, .12)
    with part('Portique de départ'):      # arche au-dessus de la piste : damier, nom du circuit, feux
        zp = 2.55 + .08 * n; xx = (min(qx1 - .4, xm + 1.75), max(qx0 + .4, xm - 1.75))
        for x in xx: box((x, yq - .30, .22), (.42, .42, .44), 'calcaire2', b=.04); box((x, yq - .30, zp / 2), (.20, .20, zp), C['bs'], b=.03); poutre((x, yq - .30, zp - .55), (x + (.45 if x < xm else -.45), yq - .30, zp - .08), .08, .08, C['bs'], 0)
        poutre((xx[1] - .25, yq - .30, zp), (xx[0] + .25, yq - .30, zp), .20, .24, C['bo'], 0); q_ = 14; W_ = xx[0] - xx[1] + .3
        for i in range(q_):
            for h_ in (0, 1): box((xx[1] - .15 + W_ * (i + .5) / q_, yq - .41, zp + .22 + .15 * h_), (W_ / q_, .05, .15), ('nuit' if not eau else C['a']) if (i + h_ * (not eau)) % 2 else 'ivoire', b=0, detail=0)
        enseigne(s.i['titre'].upper()[:20], min(3.1, W_ - .3), .46, C['nuit'], lum=n > 3, at=(xm, yq - .44, zp - .22)); [boule((xm + (i - 1) * .30, yq - .36, zp + .48), .10, ('rouge', 'citron', 'vert')[i], 8, 6) for i in range(3)]; [fanion(x, yq - .30, zp + .1, C['c']) for x in xx]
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
    prisme(cercle(0, cy, r + .45, 28), -.05, .08, 'beton2', C['pave']); FACADES.parvis(-min(l / 2 - .3, 1.6), min(l / 2 - .3, 1.6), F + .30, cy - r - .20, .06, seed=n)
    ext = -(-k * 3 // 5) if k > 6 else k; S = [(r - .55, i, ext) for i in range(ext)] + [(r - 1.75, i, k - ext) for i in range(k - ext)]
    with mobile('plateau', 'rotation', (0, cy, 0), tours):
        prisme(cercle(0, cy, r, 28), .1, .24, C['bs'], C['bo'], b=.02); aplat(cercle(0, cy, r - .16, 28), .245, C['bm']); aplat(cercle(0, cy, r - 1.12, 28), .25, C['bo']); [boule((r * math.cos(TAU * i / 28), cy + r * math.sin(TAU * i / 28), .19), .06, 'lueur', 6, 4) for i in range(28)]
        cyl((0, cy, .24), .86, .34, C['a'], 16); cyl((0, cy, .56), .70, H - .7, 'ivoire', 16); cyl((0, cy, H - .55), .95, .34, C['a'], 16, .80); cyl((0, cy, H * .56), .74, .12, 'or_', 16)      # tambour à miroirs
        for i in range(8): a = TAU * i / 8; box((.71 * math.cos(a), cy + .71 * math.sin(a), H * .40), (.36, .05, .72), 'or_', rot=(0, 0, math.degrees(a) + 90), b=.02); box((.735 * math.cos(a), cy + .735 * math.sin(a), H * .40), (.27, .04, .62), 'vitre2', rot=(0, 0, math.degrees(a) + 90), b=0)
        for j, (q, i, m) in enumerate(S):
            a = -math.pi / 2 + TAU * (i + .5) / m; x, y = q * math.cos(a), cy + q * math.sin(a); g = (-math.degrees(a)) % 360
            cyl((x, y, .24), .035, H - .5, 'or_', 6); monture(s.i.get('monture', 'cheval'), (C['a'], C['b'], C['c'])[j % 3], at=(x, y, .42), yaw=-g + 90 + 90)
    with mobile('chapeau', 'rotation', (0, cy, 0), tours):
        chapiteau(0, cy, r + .3, H, .9 + .25 * n, C['a'], n=16, bord=.42); [boule((  (r + .25) * math.cos(TAU * i / 16), cy + (r + .25) * math.sin(TAU * i / 16), H - .02), .08, 'lueur', 6, 4) for i in range(16)]
    P_ = lambda rayon, angle, z=0: (rayon * math.cos(angle), cy + rayon * math.sin(angle), z)
    for q, i, m in S:
        a = -math.pi / 2 + TAU * (i + .5) / m; T = [P_(q, a + TAU * j / 24, .22) for j in range(24 * tours + 1)]
        # La rangée intérieure se rejoint entre deux montures de la rangée extérieure.
        e = a if m == ext and q > r - 1 else -math.pi / 2 + TAU * round((a + math.pi / 2) / TAU * ext) / ext
        acces, sortie = allees_manege(e, R0, r+.25, cy)
        couloir = [] if e == a else [P_(r - 1.15, e, .22), P_(r - 1.15, a, .22)]
        place(T, [*acces, *couloir, T[0]], [*couloir[::-1], *sortie], pose='cavalier', mode='manege')
    employe(-r * .2, cy - r - .55, .05)
    with part('Portique'):      # portique devant l'entrée, hors du tour des cavaliers, dès le niveau 1
        X, z = min(l / 4 + .9, l / 2 - .3), min(H - .1, 2.9)
        for x in (-X, X): box((x, F + .35, .20), (.46, .46, .40), 'calcaire2', b=.04); tube([(x, F + .35, .38), (x, F + .35, z + .1)], .10, 'ivoire', 10); [cyl((x, F + .35, .55 + .5 * q), .115, .20, C['a'], 10) for q in range(int((z - .5) / .5))]; boule((x, F + .35, z + .24), .15, 'or_', 9, 6)
        L_ = [(-X + 2 * X * q / 12, F + .35, z - .15 + .50 * math.sin(math.pi * q / 12)) for q in range(13)]; tube(L_, .10, C['a'], 8); tube([(x, y - .02, z_ - .22) for x, y, z_ in L_], .045, 'or_', 6); [boule((x, y - .10, z_ - .11), .05, 'lueur', 6, 4) for x, y, z_ in L_[1:-1]]
        enseigne(s.i['titre'].upper()[:20], 3.0, .5, C['nuit'], lum=n > 3, at=(0, F + .20, z + .02)); guirlande((-X, F + .30, z - .25), (X, F + .30, z - .25), .22, 13, True)
    for sg in (-1, 1): [FACADES.massif_fleuri(*sorted((sg * (X + .1), sg * (l / 2 - .3))), F + .5, F + 1.3, n) for _ in (0,) if l / 2 - .3 - X > 1.0]; jardiniere(1.0, .46, .42, n, 'rose', C['bo'], at=(sg * (X - .75), F + .55, 0))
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


def cyl_y_(c, r, m): FACADES.cyl_y(c, r, .05, m, 12)


@gabarit('spectacle')
def spectacle(n):
    """une scène de plus en plus vaste, des bancs en gradins, un toit qui tient dans l'emprise"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    D = (1.8, 2.6, 3.1, 3.5, 3.9)[n - 1]; dispo = p - D - 3.6      # les bancs occupent toute la profondeur, avec une allée au milieu
    rangs = max(-(-k // max(4, int((l - 2.2) / .8))), min(int(dispo / 1.3) + 1, max(1, round(k / 7)))); par = -(-k // rangs); ecart = min(1.15, (l - 2.4) / par); pas = max(.95, min(1.7, dispo / max(1, rangs - 1)))
    e = (rangs - 1) * pas + 3.80; D = min(D, p - e); w = (l - .7) * (.32, .56, .7, .82, .93)[n - 1]
    if n == 5: w = min(w, l - 3.4)      # les tours de coulisses se posent à côté de la scène, pas dedans
    ys = p / 2 - .15 - D; toit = s.h * (.10, .11, .14, .17, .2)[n - 1]; H = max(2.5, s.h * (.30, .41, .50, .58, .64)[n - 1])
    haut = s.h * 1.12 + .25; y0 = ys - 1.35; bas = y0 - (rangs - 1) * pas - .8; demi = min(l / 2 - .2, max(.86 + (par / 2) * ecart + .75, l / 4 + .5)); mu, m2, cadre, volet = FACADES.teintes()
    FACADES.parvis(-demi, demi, max(F + .35, bas - .75), ys, .10, seed=n)      # le parterre s'arrête derrière le dernier banc ; devant, une allée et des massifs
    if bas - .75 - F > 1.1:
        FACADES.parvis(-1.0, 1.0, F + .35, bas - .70, .08, seed=n + 7); x_ = min(demi, l / 2 - .3)
        for sg in (-1, 1): a_, b_ = sorted((sg * (l / 4 + 1.0), sg * x_)); b_ - a_ > 1.0 and FACADES.massif_fleuri(a_, b_, F + .55, min(bas - .95, F + 1.75), n + sg)
    with part('Scène'):
        bloc(-w / 2, w / 2, ys + .02, p / 2 - .1, 0, .50, fonce(C['bs'])); k_ = max(6, round(w / .42))
        for i in range(k_): box((-w / 2 + w * (i + .5) / k_, ys, .28), (w / k_ - .04, .06, .42), C['a'] if i % 2 else 'creme', b=.01, detail=0)
        terrasse(-w / 2 - .05, w / 2 + .05, ys - .06, p / 2 - .1, .62, m=C['bo'], m2=C['bm'], z0=.5); [boule((-w / 2 + w * (i + .5) / 7, ys + .02, .66), .10, 'lueur', 8, 5) for i in range(7)]
        for sg in (-1, 1): [box((sg * (w * .30), ys - .18 - .26 * q, .44 - .19 * q), (.95, .30, .10), C['bo'], b=.01) for q in range(2)]
        FACADES.mur(-w / 2 + .05, w / 2 - .05, p / 2 - .34, p / 2 - .14, .6, H); box((0, p / 2 - .38, (H + .7) / 2), (w - .9, .06, H - .75), C['nuit'], b=0)
        c_ = V((0, p / 2 - .42, .95)); R_ = min(w * .40, H * .9)      # rayons de fond de scène
        for i in range(9):
            a0, a1 = math.pi * (i + .22) / 9, math.pi * (i + .78) / 9; Z_ = lambda a_: min(R_, (H - 1.05) / max(.01, math.sin(a_)), (w / 2 - .6) / max(.01, abs(math.cos(a_)))); emit([c_, c_ + V((math.cos(a0) * Z_(a0), 0, math.sin(a0) * Z_(a0))), c_ + V((math.cos(a1) * Z_(a1), 0, math.sin(a1) * Z_(a1)))], [(0, 1, 2)], (C['a'], C['c'], C['b'])[i % 3], sens=(0, -1, 0), detail=0)
        totem('etoile', (0, p / 2 - .52, .85), .85 + .10 * n)
        for sg in (-1, 1):      # rideaux : plis serrés, embrasse dorée, cantonnière en festons
            for i in range(max(3, round(w * .24 / .24))): x = sg * (w / 2 - .30 - i * .24); cyl((x, p / 2 - .58 - .05 * (i % 2), .62), .15, H - .80, C['a'] if i % 2 else fonce(C['a']), 8)
            box((sg * (w / 2 - .30 - w * .11), p / 2 - .74, 1.35), (w * .24, .06, .10), 'or_', b=.02)
        q_ = max(5, round(w / .6))
        for i in range(q_): x0_, x1_ = -w / 2 + .15 + (w - .3) * i / q_, -w / 2 + .15 + (w - .3) * (i + 1) / q_; extr([(x0_, H - .12), (x1_, H - .12), (x1_, H - .48), (x1_ * .75 + x0_ * .25, H - .62), ((x0_ + x1_) / 2, H - .67), (x0_ * .75 + x1_ * .25, H - .62), (x0_, H - .48)], .07, C['a'] if i % 2 else clair(C['a']), at=(0, ys + .42, 0))
        for sg in (-1, 1):      # enceintes, sur pied puis en colonnes
            x = sg * (w / 2 - .42)
            for q in range(1 if n < 3 else 2): box((x, ys + .45, .90 + .58 * q), (.52, .42, .54), C['nuit'], b=.03); [cyl_y_((x, ys + .235, .82 + .58 * q + dz), r_, 'argent') for dz, r_ in ((0, .15), (.24, .07))]
    with part('Toiture'):
        for x in (-w / 2 + .05, w / 2 - .05):
            for y in (ys + .12, p / 2 - .2): box((x, y, H / 2), (.20, .20, H), C['bs'], b=.02, detail=0)
            box((x, ys + .12, .75), (.34, .34, .34), 'calcaire2', b=.03)
        hp = min(toit + .55, haut - H - .5); titre = s.i['titre'].upper()[:20]; FACADES.toit_long(-w / 2 - .05, w / 2 + .05, ys + .10, p / 2 - .15, H, hp); wf = min(w * .72, max(2.6, .20 * len(titre) + 1.2)); FACADES.fronton(0, ys - .42, H + .22, wf, min(hp - .05, .40 * wf), D / 2 + .7, C['b'], titre, lum=n > 3)
        poutre((-w / 2, ys - .02, H - .12), (w / 2, ys - .02, H - .12), .12, .16, 'argent'); [box((-w / 2 + (w * (i + .5)) / 6, ys - .10, H - .34), (.20, .26, .20), 'nuit', rot=(28, 0, 0), b=.03) or cyl((-w / 2 + (w * (i + .5)) / 6, ys - .16, H - .52), .10, .06, ('citron', 'rose', 'lueur')[i % 3], 8) for i in range(6)]
        if n > 3: FACADES.clocheton(0, (ys + p / 2) / 2, H + hp + .02, min(.8, max(.45, (haut - H - hp) / 2.1)))
        if n == 5:                              # deux tours de coulisses, à l'intérieur de l'emprise
            for sg in (-1, 1): FACADES.tourelle(sg * (l / 2 - .85), ys + 1.1, 0, min(H + .6, haut - 2.2), .78, C['a'], 1.4)
    # l'allée reste au milieu, même quand un rang a un nombre impair de places
    cotes = lambda ici: [-(.86 + j * ecart) for j in reversed(range(ici // 2))] + [.86 + j * ecart for j in range(ici - ici // 2)]
    for g in range(rangs):                      # un banc par moitié de rang, l'allée reste libre au milieu
        ici = min(par, k - g * par); y = y0 - g * pas
        for sg in (-1, 1):
            X = [x for x in cotes(ici) if x * sg > 0]
            if not X: continue
            x0, x1 = min(X) - .3, max(X) + .3; box(((x0 + x1) / 2, y, .49), (x1 - x0, .36, .1), C['bo'], b=.02); [box((x, y, .24), (.12, .3, .44), C['bs'], b=0) for x in (x0 + .15, x1 - .15)]
            if n >= 3: box(((x0 + x1) / 2, y - .2, .78), (x1 - x0, .06, .3), (C['a'], C['b'], C['c'])[g % 3], b=.02); [box((x, y - .17, .61), (.07, .05, .36), C['bs'], b=0) for x in (x0 + .15, x1 - .15)]      # le dossier tient sur deux montants
    for i in range(k):
        r, c = divmod(i, par); ici = min(par, k - r * par); x = cotes(ici)[c]; y = y0 - r * pas; q = (x, y, .11); al = y + .45
        place(q, [(0, bas, 0), (0, al, 0), (x, al, 0), q], [(x, al, 0), (0, al, 0), (0, bas, 0)], pose='assis', cap=0, mode='siege')
    employe(0, ys + D * .45, .62)
    yb_ = max(F + .55, bas - .35)
    poteaux([(-demi + .2, yb_), (demi - .2, yb_)], 0, 2.9, C['bs'], .12); [guirlande((sg * (demi - .2), yb_, 2.8), (sg * w * .46, ys + .02, H - .1), .4, 13) for sg in (-1, 1)]
    if n > 1: guirlande((-demi + .2, yb_, 2.8), (demi - .2, yb_, 2.8), .45, 17, True)
    [jardiniere(1.1, .46, .45, i, ('rose', 'citron')[i], C['bo'], at=(sg * (demi - .7), yb_ + .1, .1)) for i, sg in enumerate((-1, 1))]; FACADES.ardoise(1.55, F + .75, .0, pied=True)
    if n > 2: [lampadaire(at=(sg * (l / 4 + .75), F + .5, 0)) for sg in (-1, 1)]
    verdure([(-l / 2 + .6, p / 2 - .8, 3), (l / 2 - .6, p / 2 - .8, 3)][:2 if w < l - 3 else 0] + ([(-l / 2 + .6, p / 2 - 2.0, 1.25), (l / 2 - .6, p / 2 - 1.9, 1.3)] if w < l - 3 else []), n)


# ---------------------------------------------------------------- sans eau : aire de jeux, enclos, montures
MONTURES = {}


@module
def monture(sorte='cheval', m='corail'):
    """véhicule ou animal qui porte un visiteur assis (assise à z=0,55, regard vers -Y)"""
    if sorte in MONTURES:      # véhicule propre à un jeu, enregistré par Fabrique/modeles
        return MONTURES[sorte](m)
    if sorte == 'kart':      # châssis, pontons, nez à aileron, baquet, moteur, roues à jantes : reconnaissable de dos comme de face
        prisme(arrondi(rect(-.40, .40, -.62, .74), .14, 3), .10, .20, 'nuit'); prisme([(-.52, -.58), (-.34, -.96), (.34, -.96), (.52, -.58)], .10, .32, m, b=.05); box((0, -.72, .39), (.32, .34, .05), 'ivoire', rot=(16, 0, 0), b=0); box((0, -.98, .17), (.98, .10, .10), clair(m), b=.03)
        for sg in (-1, 1):
            bloc(sg * .50 - .10, sg * .50 + .10, -.30, .34, .11, .36, m, b=.05); box((sg * .605, .02, .24), (.02, .40, .10), 'ivoire', b=0, detail=1)
            for y in (-.56, .54): tube([(sg * .40, y, .19), (sg * .60, y, .19)], .19, 'noir', 12, False); tube([(sg * .595, y, .19), (sg * .615, y, .19)], .10, 'argent', 8, False)
        box((0, .40, .60), (.50, .11, .48), 'anthracite', rot=(-12, 0, 0), b=.04); box((0, .335, .60), (.28, .03, .34), m, rot=(-12, 0, 0), b=.02); box((0, .12, .36), (.50, .52, .16), 'anthracite', b=.04)
        box((.28, .60, .36), (.26, .26, .26), 'argent', b=.03); [box((.28, .60, .33 + .07 * q), (.30, .30, .025), 'acier', b=0, detail=1) for q in range(3)]; tube([(-.14, .62, .30), (-.30, .74, .32), (-.30, .94, .34)], .05, 'acier', 7); box((0, .84, .26), (1.0, .08, .16), m, b=.03)
        tube([(0, -.44, .30), (0, -.30, .58)], .03, 'argent', 6); tube([(-.17, -.30, .60), (0, -.36, .64), (.17, -.30, .60)], .035, 'noir', 7)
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
        laine = sorte == 'mouton'; loft([(-.50, .16, .18, 0), (-.40, .24, .26, 0), (-.10, .25, .27, 0), (.22, .23, .25, 0), (.46, .25, .28, 0), (.58, .15, .18, 0)], corps, 12, at=(0, 0, patte + .18), rot=(-90, 0, 0))
        if laine: [touffe((.20 * math.cos(a_) * (1 if q % 2 else .6), -.38 + .18 * (q % 5), patte + .20 + .16 * math.sin(a_)), .17, 'creme', q) for q, a_ in enumerate(TAU * v_ / 15 for v_ in range(15))]
        for x in (-.15, .15):
            for y in (-.30, .40): tube([(x, y, patte + .10), (x * 1.05, y + (.03 if y > 0 else -.02), patte * .52), (x, y, .07)], [.095, .055, .045], corps, 7); cyl((x, y, 0), .062, .08, 'sombre', 8)
        a = V((0, -.38, patte + .26)); b = a + V((0, -.18 - cou * .22, cou)); tube([a - V((0, -.10, .10)), a.lerp(b, .5) + V((0, -.02, 0)), b], [.19, .125, .10], corps, 9); u_ = V((0, -.86, -.50)).normalized(); T_ = tete * .62
        tube([b + V((0, .04, .02)), b + u_ * T_ * 1.1, b + u_ * T_ * 2.1], [T_ * .72, T_ * .60, T_ * .42], corps, 9); boule(b + u_ * T_ * 2.15, T_ * .44, 'ocre3' if corps in ('ivoire', 'creme') else 'creme', 8, 5); [boule(b + u_ * T_ * .75 + V((x * T_, -.02, T_ * .45)), .030, 'noir', 6, 4) for x in (-.55, .55)]
        for x in (-1, 1): tube([b + V((x * T_ * .45, .03, T_ * .55)), b + V((x * T_ * (.95 if laine or sorte == 'vache' else .55), .05, T_ * (.55 if laine or sorte == 'vache' else 1.45)))], [.045, .012], corps, 5)
        if sorte == 'vache': [boule(q_, r_, 'sombre', 8, 5, (1, 1.2, 1)) for q_, r_ in (((.19, -.05, patte + .28), .13), ((-.20, .26, patte + .22), .14), ((.12, .42, patte + .34), .11))]; [tube([b + V((x * T_ * .3, .02, T_ * .7)), b + V((x * T_ * .75, .0, T_ * 1.25))], [.035, .012], 'creme', 5) for x in (-1, 1)]
        if sorte == 'girafe': [boule((x_, y_, z_), .075, 'sombre', 6, 4) for x_, y_, z_ in ((.2, -.1, patte + .3), (-.2, .1, patte + .28), (.17, .28, patte + .34), (-.16, -.25, patte + .32), (.1, -.45, patte + .55), (-.1, -.5, patte + .8))]
        if sorte in ('cheval', 'poney'): [boule(a.lerp(b, v_ / 5) + V((0, .11, .05)), .075, crin, 6, 4, (.6, 1.1, 1)) for v_ in range(6)]; boule(b + V((0, -.02, T_ * .75)), .06, crin, 6, 4)
        tube([(0, .56, patte + .30), (0, .68, patte + .12), (0, .66, patte - .10 if not laine else patte + .05)], [.05, .06, .02], crin, 6)
        if sorte in ('cheval', 'poney', 'lama'):
            box((0, .03, patte + .44), (.50, .46, .05), m, b=.02); box((0, .03, patte + .48), (.30, .36, .08), 'bois', b=.03); [box((x, .02, patte + .26), (.03, .34, .30), m, b=.01) for x in (-.255, .255)]; tube([b + u_ * T_ * 1.3 + V((-.10, 0, .02)), b + u_ * T_ * 1.3 + V((0, -.02, .10)), b + u_ * T_ * 1.3 + V((.10, 0, .02))], .018, m, 5)


C_BOIS = 'clair'


@gabarit('aire')
def aire(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.68, .78, .87, .95, 1)[n - 1]; a, b = (l / 2 - .4) * f, (p / 2 - .7) * f; cy = p / 2 - .35 - b; P = galet(0, cy, a, b, .4, creux=.02, e=3.2)
    prisme(decale(P, .16), -.05, .11, C['bo'], C['bo'], b=.03); prisme(P, .05, .115, 'panneau3', 'panneau3')      # sol souple : un paysage dessiné, pas une bâche unie
    for i, (x, y, u, w, m_) in enumerate(((-.38, .30, .52, .50, 'menthe'), (.42, .26, .46, .48, C['c']), (.02, -.42, .62, .34, C['tapis2']), (-.62, -.34, .24, .30, C['c']), (.64, -.38, .24, .30, 'menthe'))): aplat(galet(x * a, cy + y * b, a * u, b * w, i, 26), .118 + .002 * i, clair(m_)); i < 3 and aplat(galet(x * a, cy + y * b, a * u * .55, b * w * .5, i + 1, 22), .130 + .001 * i, m_)
    T = [(-a * .5, cy + b * .45, 1.3 + .25 * n), (a * .45, cy + b * .5, 1.5 + .3 * n), (0, cy + b * .55, 2.2 + .3 * n)][:(1, 2, 2, 3, 3)[n - 1]]; vides = []; bas_ = []
    for i, (x, y, h) in enumerate(T):
        with part('Tour de jeu'):
            co = (C['a'], C['b'], C['c']); poteaux([(x + u, y + w) for u in (-.65, .65) for w in (-.65, .65)], .1, h + 1.5, C['bs'], .15); bloc(x - .74, x + .74, y - .74, y + .74, h - .12, h, C['bo'], b=.02)
            for q in range(4): [box((x + sg * .66, y, h + .12 + .17 * q), (.06, 1.2, .14), co[(i + 1) % 3] if q % 2 else 'ivoire', b=.01, detail=0) for sg in (-1, 1)]; box((x, y + .66, h + .12 + .17 * q), (1.2, .06, .14), co[(i + 1) % 3] if q % 2 else 'ivoire', b=.01, detail=0)
            vs = [(x + sx_ * .95, y + sy_ * .95, h + 1.45) for sx_, sy_ in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(x, y, h + 2.45)]; emit(vs, [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (3, 2, 1, 0)], [co[i], fonce(co[i]), co[i], clair(co[i]), 'ivoire'], sens=None, detail=0); [tube([V(vs[q]), V(vs[4])], .045, 'ivoire', 5) for q in range(4)]; tube([V(vs[q]) for q in range(4)], .06, 'ivoire', 5, True, True); h + 3.5 < s.h * 1.12 + .25 and fanion(x, y, h + 2.35, co[(i + 2) % 3])
            for q in range(max(3, int(h / .34))): z_ = .30 + q * .34; z_ < h and box((x + .98 - .24 * z_ / h, y + .18, z_), (.10, .70, .06), 'clair', b=.01, detail=0)      # échelle à barreaux
            [poutre((x + 1.02, y + .18 + d_, .1), (x + .72, y + .18 + d_, h + .1), .07, .07, C['bs'], 0) for d_ in (-.36, .36)]
            L = [V((x, y - .7, h)), V((x, y - 1.3, h - .25)), V((x + .1, y - 2.3, h * .35)), V((x + .1, y - 3.0, .18))]; goulotte(crv(L, 4), .34, (C['b'], C['c'], C['a'])[i])
        vides += [(x, y, 1.0), (x + .1, y - 1.7, .55), (x + .1, y - 2.6, .55), (x + 1.0, y + .2, .5)]
    if len(T) > 1 and n > 2: pont((T[0][0] + .75, T[0][1], T[0][2]), (T[1][0] - .75, T[1][1], T[1][2]), .25, .8, 'planches', nom=None, m=C['bo'])
    with part('Jeux à ressort'):
        for i, (u, w) in enumerate(((.12, .10), (-.20, -.30), (.62, -.05))[:1 + (n > 1) + (n > 3)]):
            x, y = a * u, cy + b * w; [cyl((x, y, .13 + .07 * q), .13, .035, 'anthracite', 10) for q in range(4)]; cyl((x, y, .08), .05, .24, 'anthracite', 8); cyl((x, y, .285), .30, .03, 'anthracite', 14); monture(('poney', 'mouton', 'lama')[i], co[i], at=(x, y, .30), yaw=(35, -40, 10)[i], s=.62); vides.append((x, y, .55)); bas_.append((x, y, .78))
    if n >= 2:
        for i, (u, w) in enumerate(((.78, -.45), (-.8, -.35))[:n - 1]):
            x, y = a * u * .9, cy + b * w; cyl((x, y, .1), .72, .14, C['a'], 16); cyl((x, y, .24), .56, .02, 'nuit', 16); vides.append((x, y, .66)); bas_.append((x, y, 1.06)); mobile_ = 0
    for sg in (-1, 1): banc(1.6, C['bo'], at=(sg * (a * .55), min(p / 2 - .3, cy + b + .30), 0)) if cy + b + .55 < p / 2 else None
    if n >= 3:
        [boule((-a * .1 + i * .8, cy - b * .72, .1), .3, (C['a'], C['b'], C['c'])[i % 3], 10, 6, demi=True) for i in range(3)]; bas_ += [(-a * .1 + i * .8, cy - b * .72, .66) for i in range(3)]; vides += [(-a * .1 + i * .8, cy - b * .72, .35) for i in range(3)]
    L, d = repartir(P, k, .55, vides); rho = max(.2, min(.8, d / 2 - .3)); xe, xs = -l / 4, l / 4
    A = [(xe, coupe(P, max(-a * .8, xe))[0] - .15, 0), (max(-a * .8, xe), coupe(P, max(-a * .8, xe))[0] + .5, 0)]; B = [(min(a * .8, xs), coupe(P, min(a * .8, xs))[0] + .5, 0), (xs, coupe(P, min(a * .8, xs))[0] - .15, 0)]
    O = [q for x, y, h in T for q in ((x, y, 1.2), (x + .1, y - 1.8, .75), (x + .1, y - 2.8, .7))] + bas_
    for i, (x, y) in enumerate(L):
        if i % 4 < 2:
            # la ronde garde sa distance aux jeux et commence du côté le plus dégagé
            marge = lambda u, v: min(math.dist((u, v), o[:2]) - o[2] for o in O); rd = max(.2, min(rho, marge(x, y)))
            d0 = max(range(20), key=lambda j: marge(x + rd * math.cos(TAU * j / 20), y + rd * math.sin(TAU * j / 20))) * TAU / 20
            R_ = [(x + rd * math.cos(d0 + TAU * j / 10), y + rd * math.sin(d0 + TAU * j / 10), .13) for j in range(41)]; place(R_, [A[0], *contourner([A[1], R_[0]], O)], [*contourner([R_[-1], B[0]], O)[1:], B[1]], pose='marche', mode='jeu')
        else:
            place((x, y, .13), [A[0], *contourner([A[1], (x, y, .13)], O)], [*contourner([(x, y, .13), B[0]], O)[1:], B[1]], pose='joie', cap=(i * 77) % 360, mode='jeu')
    if n > 1:
        devant = len(T) > 2; ye, ze = (coupe(P, 0)[0] - .34, .62) if devant else (p / 2 - .30, 2.3)      # la troisième tour cacherait une enseigne placée au fond
        enseigne(s.i['titre'].upper()[:20], 3.0, .5, C['nuit'], at=(0, ye, ze)); poteaux([(-1.45, ye + .08), (1.45, ye + .08)], 0, ze + .25, C['bs'], .1)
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
    r_ = random.Random(4)
    for i in range(10 + 4 * n): herbes(i % 4, (None, 'citron', 'ivoire')[i % 3], at=(r_.uniform(-a + .4, a - .4), r_.uniform(y0 + .5, y1 - .4), .06), yaw=i * 50, s=r_.uniform(.7, 1.2))
    [bloc(a * .55 + dx, a * .55 + dx + .72, y1 - .75 + dy, y1 - .27 + dy, .06 + dz, .46 + dz, 'panneau2', b=.05) for dx, dy, dz in ((0, 0, 0), (.8, .02, 0), (.38, .02, .40))]; box((a * .1, y0 + .75, .26), (1.3, .42, .36), 'bois', b=.03); box((a * .1, y0 + .75, .43), (1.16, .30, .04), 'eau2', b=0)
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


import facades as FACADES      # en dernier : la bibliothèque de façades s'appuie sur les pièces définies plus haut
