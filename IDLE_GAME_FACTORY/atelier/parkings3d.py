"""Modèles des parkings de la bibliothèque (`usine/parkings`).

Le plan commande tout : le sol est la réunion des voies, des places et des marches à pied, découpée en une seule surface par
palier. Poteaux, arbres et mobilier ne se posent que là où aucune voiture ni aucun piéton ne passe, mesuré sur les trajets
réels ; `verifier` relance ensuite des rayons le long de chaque trajet dans le modèle fini."""
import math, os, random, sys
import numpy as np
from mathutils.geometry import delaunay_2d_cdt
from gabarits import *
import grand_parking as GP
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from usine import parking as BASE
from usine import parkings as BIB
from usine.parkings.trace import AXE, BORD, PIETONS, SOL, DOUBLE

PAS_G = .3                       # maille des champs de distance
FER_, NEIGE = 'argent', 'neige'
HAUTEUR_DALLE = 1.7              # au-delà de cet écart, un palier est une dalle portée, plus un terre-plein

#            sol        bord        voie         place       allée       marquage
MATIERES = {
    'etendu':     (('terre', 'terre2', 'terre2', 'terre', 'sable', None), ('gravier', 'clair', 'gravier2', 'gravier', 'panneau3', 'bois'), ('ardoise', 'beton', 'anthracite', 'ardoise', 'panneau3', 'ivoire')),
    'souterrain': (('beton3', 'beton2', 'beton3', 'beton3', 'beton', 'ivoire'), ('beton2', 'beton3', 'beton3', 'beton2', 'beton', 'jaune'), ('beton2', 'beton', 'ardoise', 'beton', 'panneau3', 'jaune')),
    'etages':     (('gravier', 'gravier2', 'gravier2', 'gravier', 'calcaire3', 'bois'), ('calcaire2', 'calcaire', 'calcaire4', 'calcaire2', 'panneau3', 'ivoire'), ('ardoise', 'beton', 'anthracite', 'ardoise', 'panneau3', 'ivoire')),
    'terrasses':  (('ocre3', 'terre', 'terre', 'ocre3', 'sable', None), ('gravier', 'calcaire2', 'gravier2', 'gravier', 'calcaire3', 'ocre2'), ('calcaire3', 'calcaire2', 'gravier2', 'calcaire3', 'panneau', 'ocre4')),
    'montagnard': (('terre2', 'terre', 'terre', 'terre2', 'gravier2', None), ('gravier2', 'bois', 'calcaire4', 'gravier2', 'clair', 'creme'), ('calcaire4', 'calcaire2', 'ardoise', 'calcaire4', 'clair', 'jaune')),
    'portuaire':  (('bois', 'sombre', 'tronc', 'bois', 'clair', None), ('clair', 'bois', 'panneau2', 'clair', 'creme', 'ivoire'), ('calcaire3', 'calcaire2', 'calcaire2', 'calcaire3', 'clair', 'bleu')),
    'futuriste':  (('calcaire2', 'calcaire', 'calcaire4', 'calcaire2', 'calcaire3', 'ivoire'), ('calcaire3', 'ivoire', 'calcaire4', 'calcaire3', 'vitre2', 'turquoise'), ('calcaire3', 'ivoire', 'ardoise', 'calcaire', 'vitre2', 'turquoise')),
    'orbital':    (('acier', 'argent', 'ardoise', 'acier', 'argent', 'orange'), ('calcaire4', 'ivoire', 'ardoise', 'acier', 'argent', 'turquoise'), ('calcaire4', 'ivoire', 'nuit', 'ardoise', 'argent', 'turquoise')),
    'vegetalise': (('gravier', 'bois', 'beton3', 'gravier2', 'sable', 'creme'), ('gazon2', 'bois', 'gravier2', 'gazon2', 'sable', 'clair'), ('gazon2', 'clair', 'gravier', 'gazon', 'panneau3', 'ivoire')),
}
FLANCS = {'terrasses': 'calcaire2', 'montagnard': 'roche', 'souterrain': 'beton2', 'etages': 'beton2', 'portuaire': 'calcaire4', 'orbital': 'acier'}
BLOCS = {'terrasses': ('calcaire3', 'calcaire2', 'sable'), 'montagnard': ('calcaire4', 'roche', 'calcaire2')}


# ------------------------------------------------------------------ champs de distance et sols d'un seul tenant
class Champ:
    """distances mesurées sur une grille commune à tout le modèle"""

    def __init__(self, w, e, s, n):
        self.x0, self.y0 = w - 1.2, s - 1.2
        self.X = self.x0 + np.arange(int((e + 1.2 - self.x0) / PAS_G) + 2) * PAS_G
        self.Y = self.y0 + np.arange(int((n + 1.2 - self.y0) / PAS_G) + 2) * PAS_G
        self.gx, self.gy = np.meshgrid(self.X, self.Y)

    def vide(self): return np.full(self.gx.shape, 99.)

    def seg(self, a, b, r):
        dx, dy = b[0] - a[0], b[1] - a[1]; n = dx * dx + dy * dy
        t = np.clip(((self.gx - a[0]) * dx + (self.gy - a[1]) * dy) / n, 0, 1) if n > 1e-9 else 0
        return np.hypot(self.gx - a[0] - dx * t, self.gy - a[1] - dy * t) - r

    def carre(self, a, b, r):
        """segment à bouts droits : une voie finit net, sans demi-lune"""
        l = math.dist(a[:2], b[:2])
        return self.boite((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, ((b[0] - a[0]) / l, (b[1] - a[1]) / l), l / 2, r) if l > 1e-6 else self.vide()

    def boite(self, x, y, u, hl, hw):
        a = np.abs((self.gx - x) * u[0] + (self.gy - y) * u[1]) - hl; b = np.abs((self.gx - x) * u[1] - (self.gy - y) * u[0]) - hw
        return np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0)

    def rect(self, w, e, s, n): return np.maximum(np.maximum(w - self.gx, self.gx - e), np.maximum(s - self.gy, self.gy - n))

    def lire(self, D, x, y):
        i = min(max((x - self.x0) / PAS_G, 0), len(self.X) - 1.001); j = min(max((y - self.y0) / PAS_G, 0), len(self.Y) - 1.001); a, b = int(i), int(j); u, v = i - a, j - b
        return (D[b, a] * (1 - u) + D[b, a + 1] * u) * (1 - v) + (D[b + 1, a] * (1 - u) + D[b + 1, a + 1] * u) * v

    def contours(self, D, niveau=0.0, tol=.035):
        """lignes fermées où D = niveau, l'intérieur à gauche"""
        D = D - niveau; D = np.where(np.abs(D) < 1e-6, 1e-6, D); D = np.pad(D, 1, constant_values=9.); I = D < 0; suite = {}
        h, w = D.shape; x0, y0 = self.x0 - PAS_G, self.y0 - PAS_G
        c = I[:-1, :-1] * 1 + I[:-1, 1:] * 2 + I[1:, 1:] * 4 + I[1:, :-1] * 8
        for j, i in zip(*np.nonzero((c > 0) & (c < 15))):
            k = int(c[j, i]); q = [D[j, i], D[j, i + 1], D[j + 1, i + 1], D[j + 1, i]]
            # arêtes : 0 bas, 1 droite, 2 haut, 3 gauche ; clé partagée entre deux cases voisines
            cle = lambda a: (('h', j, i), ('v', j, i + 1), ('h', j + 1, i), ('v', j, i))[a]
            T = {1: [(0, 3)], 2: [(1, 0)], 3: [(1, 3)], 4: [(2, 1)], 5: [(0, 3), (2, 1)], 6: [(2, 0)], 7: [(2, 3)], 8: [(3, 2)], 9: [(0, 2)], 10: [(1, 0), (3, 2)], 11: [(1, 2)], 12: [(3, 1)], 13: [(0, 1)], 14: [(3, 0)]}[k]
            for a, b in T: suite[cle(a)] = cle(b)
        def pt(c):
            s, j, i = c
            if s == 'h': t = D[j, i] / (D[j, i] - D[j, i + 1]); return x0 + (i + t) * PAS_G, y0 + j * PAS_G
            t = D[j, i] / (D[j, i] - D[j + 1, i]); return x0 + i * PAS_G, y0 + (j + t) * PAS_G
        L = []
        while suite:
            a = k = next(iter(suite)); l = []
            while k in suite: l.append(pt(k)); k = suite.pop(k)
            l = simplifier(l, tol)
            if len(l) > 2 and abs(aire(l)) > .12: L.append(l)
        return L


def aire(P): return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(P, P[1:] + P[:1])) / 2


def simplifier(P, tol):
    """ligne fermée réduite aux points utiles"""
    def dp(A):
        if len(A) < 3: return A[:-1]
        a, b = np.array(A[0]), np.array(A[-1]); Q = np.array(A); d = b - a; n = np.hypot(*d)
        e = np.abs((Q[:, 0] - a[0]) * d[1] - (Q[:, 1] - a[1]) * d[0]) / n if n > 1e-6 else np.hypot(*(Q - a).T); k = int(e.argmax())
        return A[:-1][:1] if e[k] < tol else dp(A[:k + 1]) + dp(A[k:])
    if len(P) < 6: return P
    k = max(range(len(P)), key=lambda i: math.dist(P[i], P[0])); return dp(P[:k + 1]) + dp(P[k:] + P[:1])


def surface_une(C, D, z, couches, m, boucles=()):
    """dessus d'un seul tenant : D délimite, couches = [(champ ou fonction, matière)] de la plus forte à la plus faible, m = le reste"""
    vs, es = [], []
    def ligne_(l):
        k = len(vs); vs.extend(l); es.extend((k + i, k + (i + 1) % len(l)) for i in range(len(l)))
    for l in C.contours(D): ligne_(l)
    for q, _ in couches:
        if not callable(q):
            for l in C.contours(np.maximum(q, D + .02)): ligne_(l)
    for l in boucles: ligne_(l)
    if not vs: return
    v, _, f, *_ = delaunay_2d_cdt([V(p) for p in vs], es, [], 0, 1e-4); par = {}
    for t in f:
        x, y = sum(v[i][0] for i in t) / 3, sum(v[i][1] for i in t) / 3
        if C.lire(D, x, y) > 0: continue
        par.setdefault(next((mm for q, mm in couches if (q(x, y) if callable(q) else C.lire(q, x, y)) < 0), m), []).append(tuple(t))
    for mm, F in par.items():
        ids = sorted({i for t in F for i in t}); n = {i: k for k, i in enumerate(ids)}
        emit([(v[i][0], v[i][1], z) for i in ids], [tuple(n[i] for i in t) for t in F], mm, sens=(0, 0, 1), detail=0, uv=[(v[i][0] * .3, v[i][1] * .3) for i in ids] if mm.startswith('eau') else None)


def flancs(L, z0, z1, m, sens=1, blocs=None, graine=0):
    """parois verticales sous un contour ; blocs = pierres apparentes"""
    r = random.Random(graine)
    for l in L:
        l = l if sens > 0 else l[::-1]
        for a, b in zip(l, l[1:] + l[:1]):
            emit([(*a, z0), (*b, z0), (*b, z1), (*a, z1)], [(0, 1, 2, 3)], m, sens=None, detail=0)
            d = math.dist(a, b)
            if blocs and z1 > .5 and d > .5 and b[0] - a[0] > -.1 * d:        # pierres du côté que la caméra voit
                u = ((b[0] - a[0]) / d, (b[1] - a[1]) / d); n = max(1, round(d / .85)); o = (u[1] * .02, -u[0] * .02); k = max(1, round(z1 / .42))
                for j in range(k):
                    for i in range(n):
                        if r.random() < .5: continue
                        t0, t1 = (i + .06 + .5 * (j % 2) * (i < n - 1)) * d / n, (i + .94) * d / n; h0, h1 = z1 * (j + .1) / k, z1 * (j + .9) / k
                        emit([(a[0] + u[0] * t + o[0], a[1] + u[1] * t + o[1], h) for t, h in ((t0, h0), (t1, h0), (t1, h1), (t0, h1))], [(0, 1, 2, 3)], r.choice(blocs), sens=None, detail=0)


# ------------------------------------------------------------------ le plan, vu par l'atelier
class Lieu:
    def __init__(self, P, n):
        self.P, self.n, self.N = P, n, P.niveau(n); self.fam, self.cfg = P.ref.split('/'); self.st = P.style; self.r = random.Random(self.st['graine'] + n)
        q = [s.C[k] for k in self.st['couleurs']]; self.a, self.b, self.c = q; self.w, self.e, self.s, _ = BIB.emprise(P.ref, n, P.taille)
        self.C = Champ(self.w, self.e, self.s, BORD); self.m = MATIERES[self.fam][min(n, 3) - 1]; self.larg = {}; self._pentes = {}
        self.lanes, self.rampes = [], []                      # segments plats ; rubans en pente
        for v, t in self.N.ouvert.items():
            L, run = v.ligne.bout(0, t), []
            for a, b in zip(L, L[1:]):
                if math.dist(a[:2], b[:2]) < 1e-3: continue
                if abs(a[2] - b[2]) < .015: self.lanes.append((a, b, v.demi, v)); run and self.rampes.append((run, v.demi)); run = []
                else: run = run or [a]; run.append(b)
            if run: self.rampes.append((run, v.demi))
        self.pas, self.monte, self.marches = {}, {}, {}         # à pied : à plat, à la verticale, en escalier
        for t in self.N.trajets.values():
            for a, b in zip(t[3], t[3][1:]):
                k = tuple(sorted((tuple(round(c, 1) for c in a), tuple(round(c, 1) for c in b)))); d = math.dist(a[:2], b[:2])
                if abs(a[2] - b[2]) < .03: self.pas[k] = (a, b)
                elif d < .1: self.monte[k[0][:2]] = (a[0], a[1], min(a[2], b[2]), max(a[2], b[2]))
                else: self.marches[k] = (a, b) if a[2] > b[2] else (b, a)
        self.paliers = sorted({round(p.z, 2) for p in self.N.places} | {round(a[2], 2) for a, _, _, _ in self.lanes} | {round(a[2], 2) for a, _ in self.pas.values()})
        self._trafic(); self._repere()

    def _trafic(self):
        """tout ce que balaient voitures et piétons à ce niveau, en disques"""
        D = set()
        for p in self.N.places:
            va, re, dep, pied = self.N.trajets[p.id]
            for l in (va, re, dep):
                for x, y, z, ux, uy in BASE.conduite(l, .45):
                    for k in (-1.05, -.35, .35, 1.05): D.add((round(x + ux * k, 1), round(y + uy * k, 1), round(z, 1), .84))
            for x, y, z, *_ in BASE.pas_a_pas(pied, .4): D.add((round(x, 1), round(y, 1), round(z, 1), .46))
        self.D = np.array(sorted(D))

    def jeu(self, x, y, z0=0., z1=3.):
        """mètres libres autour d'un pied posé entre z0 et z1"""
        d = self.D; k = (d[:, 2] > z0 - 1.75) & (d[:, 2] < z1 - .05)
        return float((np.hypot(d[k, 0] - x, d[k, 1] - y) - d[k, 3]).min()) if k.any() else 9.

    def jeu_auto(self, x, y, z0=0., z1=3.):
        d = self.D; k = (d[:, 2] > z0 - 1.75) & (d[:, 2] < z1 - .05) & (d[:, 3] > .5)
        return float((np.hypot(d[k, 0] - x, d[k, 1] - y) - d[k, 3]).min()) if k.any() else 9.

    def libre(self, x, y, r, z0=0., z1=3.): return self.jeu(x, y, z0, z1) > r and self.w + r < x < self.e - r and self.s + r < y < BORD - .1

    def cache(self, x, y, h, demi=1.0):
        """un objet haut posé ici masquerait-il une place au joueur ?"""
        return any(abs(p.x - x) < demi + .7 and .3 < p.y - y < (h - p.z) * .95 + .6 for p in self.N.places)

    def _repere(self):
        """le plus grand vide du plan final : la pièce maîtresse y grandit, toujours au même endroit"""
        dix = self if self.n == 10 else Lieu(self.P, 10); self.dix = dix
        if self.n != 10: self.rep = dix.rep; return
        C, d = self.C, self.D; best = None
        for y in np.arange(self.s + .8, BORD - 1.0, .6):
            for x in np.arange(self.w + .8, self.e - .8, .6):
                k = (d[:, 2] > -3) if self.fam != 'souterrain' else (d[:, 2] > -1.7); r = min(2.5, float((np.hypot(d[k, 0] - x, d[k, 1] - y) - d[k, 3]).min()) - .12, x - self.w, self.e - x, y - self.s, BORD - .3 - y)
                if r < .7: continue
                note = r - .012 * abs(x) - .018 * abs(y + 6) - .16 * sum(abs(p.x - x) < 1.6 and .3 < p.y - y < 4.6 for p in self.N.places)
                if best is None or note > best[0]: best = note, float(x), float(y), r
        self.rep = best[1:] if best else (self.w + 1.2, 2.5, .9)

    # ---- champs
    def champ(self, z, marge=0., voies=True, places=True, pied=True, d=.03):
        C = self.C; F = C.vide()
        if voies:
            for a, b, w, v in self.lanes:
                if abs(a[2] - z) < d: F = np.minimum(F, C.seg(a, b, w + marge) if marge else np.minimum(C.carre(a, b, w), C.seg(a, b, w * .96) if v.unique else 99))
        if places:
            for p in self.N.places:
                if abs(p.z - z) >= d: continue
                demi = 1.62 + marge * .65
                # En épi, une roue coupe le coin entre place et voie. Prolonger seulement
                # l'arrière de la dalle jusqu'à l'axe de la voie, sans déplacer le nez.
                recul = 0.
                if marge > 0 and p.voie.angle != 90:
                    distance = math.dist((p.x, p.y), p.voie.ligne.a(p.t)[:2])
                    recul = max(0., distance - demi) / 2
                F = np.minimum(F, C.boite(p.x - recul * p.ax, p.y - recul * p.ay, (p.ax, p.ay), demi + recul, 1.03 + marge * .65))
        if pied:
            for a, b in self.pas.values():
                if abs(a[2] - z) < d:
                    G = C.seg(a, b, .62 + marge * .5)
                    for p, q in ((a, b), (b, a)):                 # en haut d'une volée, le palier s'arrête net : arrondi, il recouvrait les deux premières marches
                        if any(math.dist(p, h) < .05 for h, _ in self.marches.values()) and math.dist(p[:2], q[:2]) > .05:
                            G = np.maximum(G, -((C.gx - p[0]) * (q[0] - p[0]) + (C.gy - p[1]) * (q[1] - p[1])) / math.dist(p[:2], q[:2]))
                    F = np.minimum(F, G)
        return F

    def pente(self, marge=0.):
        if marge in self._pentes: return self._pentes[marge]
        F = self.C.vide()
        for L, w in self.rampes:
            for a, b in zip(L, L[1:]): F = np.minimum(F, self.C.carre(a, b, w + marge))
            for p in L[1:-1]:
                d = np.hypot(self.C.gx - p[0], self.C.gy - p[1]) - w - marge
                for a, b in ((L[0], L[1]), (L[-1], L[-2])):           # près d'un bout, le rond ne déborde pas sur le palier
                    k = math.dist(a[:2], b[:2]); d = np.where(np.hypot(self.C.gx - a[0], self.C.gy - a[1]) < w + marge + .1, np.maximum(d, -((self.C.gx - a[0]) * (b[0] - a[0]) + (self.C.gy - a[1]) * (b[1] - a[1])) / k), d)
                F = np.minimum(F, d)
        self._pentes[marge] = F; return F


# ------------------------------------------------------------------ sols, marquage
def quad(P, z, m): emit([(x, y, z) for x, y in P], [tuple(range(len(P)))], m, sens=(0, 0, 1), detail=0)
def trait(a, b, w, z, m):
    d = math.dist(a, b); u = ((b[0] - a[0]) / d * w / 2, (b[1] - a[1]) / d * w / 2); quad([(a[0] + u[1], a[1] - u[0]), (b[0] + u[1], b[1] - u[0]), (b[0] - u[1], b[1] + u[0]), (a[0] - u[1], a[1] + u[0])], z, m)


def dessus(l, z, D, m):
    """voies, places, allées et bordure dans la même surface"""
    sol_, bord, voie, place, allee, _ = m; C = l.C; ici = [p for p in l.N.places if abs(p.z - z) < .03]; rects = [BASE._coins(p.x, p.y, p.ax, p.ay, .06) for p in ici]
    rects = [[(p.x + p.ax * 1.52 * i + p.ay * .98 * j, p.y + p.ay * 1.52 * i - p.ax * .98 * j) for i, j in ((1, 1), (1, -1), (-1, -1), (-1, 1))] for p in ici]
    dans_ = lambda x, y: min((max(abs((x - p.x) * p.ax + (y - p.y) * p.ay) - 1.52, abs((x - p.x) * p.ay - (y - p.y) * p.ax) - .98) for p in ici if abs(p.x - x) + abs(p.y - y) < 3.4), default=9.)
    dedans = D + (.16 if l.n > 1 else .3)
    couches = [(np.maximum(l.champ(z, .02, places=False, pied=False), dedans), voie)]
    couches.append((dans_, place))
    if l.n > 1 or l.fam == 'vegetalise': couches.append((np.maximum(l.champ(z, voies=False, places=False), dedans), allee))
    couches.append((dedans, sol_)); surface_une(C, D, z, couches, bord, rects)


def dalle_du_jeu(l):
    """au niveau 1, ParkArrival.Forecourt pose une dalle sur tout le lot et peint lui-même les places"""
    return l.n == 1 and not l.P.parvis_integre and not l.P.fosses(1) and not l.P.clairieres(1)


def marquage(l):
    dalle = dalle_du_jeu(l); m = 'ivoire' if dalle else l.m[5]; haut = .095 if dalle else .012      # au-dessus de la dalle
    if not m: return
    with part('Sol marquage'):
        for R_ in [] if dalle else l.N.rangees():
            for k, p in enumerate(R_):
                n_ = (p.ay, -p.ax); suite = R_[k + 1] if k + 1 < len(R_) else None; sg = None
                if suite: sg = 1 if (suite.x - p.x) * n_[0] + (suite.y - p.y) * n_[1] > 0 else -1
                for c in (1, -1):
                    if c == sg: continue
                    if l.fam == 'orbital': continue
                    largeur = .13 if l.fam == 'vegetalise' and l.n == 1 else .08
                    trait((p.x + n_[0] * 1.02 * c - p.ax * 1.5, p.y + n_[1] * 1.02 * c - p.ay * 1.5), (p.x + n_[0] * 1.02 * c + p.ax * 1.5, p.y + n_[1] * 1.02 * c + p.ay * 1.5), largeur, p.z + .012, m)
                if l.fam == 'orbital':
                    for c in (1, -1):
                        for d in (1.45, -1.4): trait((p.x + n_[0] * .9 * c + p.ax * d, p.y + n_[1] * .9 * c + p.ay * d), (p.x + n_[0] * .45 * c + p.ax * d, p.y + n_[1] * .45 * c + p.ay * d), .12, p.z + .012, m)
        vu = set()
        for a, b, w, v in l.lanes:                                     # flèches et axe en pointillés
            L_ = math.dist(a[:2], b[:2]); u = ((b[0] - a[0]) / L_, (b[1] - a[1]) / L_)
            if L_ > 4:
                for i in range(int(L_ / 1.7)):
                    t = (i + .5) * 1.7; q = (a[0] + u[0] * t, a[1] + u[1] * t)
                    if not v.unique and l.jeu_pied(q) > .9: trait(q, (q[0] + u[0] * .8, q[1] + u[1] * .8), .07, a[2] + haut, m)
                for t in ([L_ * .5] if L_ < 12 else [L_ * .28, L_ * .72]):
                    e = 1.0 if v.double else .75 if not v.unique else 0; cap = math.degrees(math.atan2(u[0], u[1])); q = (a[0] + u[0] * t, a[1] + u[1] * t)
                    if l.jeu_pied(q) > 1.1:
                        GP.fleche(q[0] + u[1] * e, q[1] - u[0] * e, cap, a[2] + haut - .012, m)
                        if e: GP.fleche(q[0] - u[1] * e + u[0] * 1.4, q[1] + u[0] * e + u[1] * 1.4, cap + 180, a[2] + haut - .012, m)
        for a, b in l.pas.values():                                    # zébras où une marche coupe une voie
            d = math.dist(a[:2], b[:2])
            if d < 1.2: continue
            u = ((b[0] - a[0]) / d, (b[1] - a[1]) / d)
            for i in range(int(d / .5) + 1):
                x, y = a[0] + u[0] * i * .5, a[1] + u[1] * i * .5
                for p, q, w, v in l.lanes:
                    if abs(p[2] - a[2]) > .03: continue
                    L_ = math.dist(p[:2], q[:2]); c = ((q[0] - p[0]) / L_, (q[1] - p[1]) / L_); t = (x - p[0]) * c[0] + (y - p[1]) * c[1]; o = abs((x - p[0]) * c[1] - (y - p[1]) * c[0])
                    if 0 < t < L_ and o < w - .1 and abs(c[0] * u[0] + c[1] * u[1]) < .5 and not any(abs(x - e[0]) + abs(y - e[1]) < .42 for e in vu if e[2] == a[2]):
                        vu.add((x, y, a[2])); trait((x - u[1] * .75, y + u[0] * .75), (x + u[1] * .75, y - u[0] * .75), .25, a[2] + haut + .002, m if l.fam in ('orbital', 'futuriste') else 'ivoire'); break


def jeu_pied(l, q):
    d = l.D; k = d[:, 3] < .5; return float(np.hypot(d[k, 0] - q[0], d[k, 1] - q[1]).min()) if k.any() else 9.
Lieu.jeu_pied = jeu_pied


# ------------------------------------------------------------------ structure : terre-pleins, dalles, fosses, quais, docks
def structure(l):
    C, n, fam = l.C, l.n, l.fam; m = l.m; bord_route = C.gy - BORD; l.base = C.vide(); l.haut = []; bas = None
    if fam in ('souterrain', 'portuaire'): fosse(l)
    for z in l.paliers:
        if fam == 'souterrain' and z < 0: continue
        D = np.maximum(l.champ(z, .34 if n > 1 else .2), bord_route)
        if fam == 'souterrain': D = np.maximum(D, 4.4 - C.gy) if z >= 0 else D
        porte = [q for q in l.paliers if q < z - HAUTEUR_DALLE]
        if fam != 'souterrain':
            for q, B in l.haut:                       # un palier s'arrête où commence le palier voisin plus bas
                if z - q <= HAUTEUR_DALLE: D = np.maximum(D, -(B - .02))
            D = np.maximum(D, -l.pente(.02)) if l.rampes else D
            D = np.maximum(np.minimum(D, l.champ(z)), bord_route)
            D = np.maximum(D, -l.pente(-.02)) if l.rampes else D
        if z > SOL + HAUTEUR_DALLE and fam in ('etages',): dalle_portee(l, z, D); l.haut.append((z, D)); continue
        with part('Sol'): dessus(l, z, D, m)
        L = C.contours(D); haute = z > SOL + .3
        with part('Sol flancs' if not haute else 'Soutènement'):
            z0 = {'portuaire': -1.3, 'orbital': -.4}.get(fam, -.12)
            flancs(L, z0, z, FLANCS.get(fam, m[1]) if haute or fam in ('portuaire', 'orbital') else m[1], blocs=BLOCS.get(fam) if haute and n > 1 else None, graine=n)
        if fam == 'portuaire': pilotis(l, L, z)
        l.haut.append((z, D)); l.base = np.minimum(l.base, D)
        if z > SOL + .7: garde_corps(l, D, z)
    for L, w in l.rampes:
        if fam == 'souterrain': continue
        ruban(l, L, w, m[2] if n > 1 else m[0])
    for a, b in l.marches.values(): marches(l, a, b)
    for x, y, z0, z1 in l.monte.values(): ascenseur(l, x, y, z0, z1)


def lisse_rampe(L):
    """assez de points pour qu'un ruban courbe reste rond"""
    r = [L[0]]
    for a, b in zip(L, L[1:]):
        k = max(1, math.ceil(math.dist(a[:2], b[:2]) / 1.6)); r += [tuple(a[i] + (b[i] - a[i]) * j / k for i in range(3)) for j in range(1, k + 1)]
    return r


def ruban(l, L, w, m):
    """voie en pente : pleine tant qu'elle est basse, en dalle sur poteaux ensuite, murets là où rien ne passe"""
    Q = [V(p) for p in lisse_rampe(L)]; k = len(Q); S = []
    for i in range(k): t = Q[min(i + 1, k - 1)] - Q[max(i - 1, 0)]; S.append(V((t.y, -t.x, 0)).normalized())
    def bord(p, u):
        """le muret déborde de 14 cm, sauf là où une voiture se gare ou quelqu'un marche tout contre"""
        return next((d for d in (.14, .08, .02, -.04, -.10) if l.jeu(*(p + u * (w + d)).xy, .1, p.z + .3) > .05), -.10)
    def rive(c):
        d = [min(bord(Q[i].lerp(Q[j], t), S[i] * c) for j in (max(i - 1, 0), i, min(i + 1, k - 1)) for t in (0, .33, .66, 1)) for i in range(k)]
        return [p + s_ * c * (w + e) for p, s_, e in zip(Q, S, d)]
    A, B = rive(1), rive(-1); mur = FLANCS.get(l.fam, 'ivoire'); bas_ = lambda p: -.1 if l.fam != 'etages' or p.z < 1.0 else p.z - .3
    with part('Rampe'):
        emit(A + B, [(i, i + 1, k + i + 1, k + i) for i in range(k - 1)], m, sens=(0, 0, 1), detail=0)
        for C_, c in ((A, 1), (B, -1)):
            for i in range(k - 1):
                a, b = C_[i], C_[i + 1]; emit([(a.x, a.y, bas_(a)), (b.x, b.y, bas_(b)), b, a], [(0, 1, 2, 3)], mur, sens=(S[i] + S[i + 1]) * c, detail=0)
        for i in range(2, k - 1, max(2, k // 4)):
            p, t, s_ = (Q[i] + Q[i - 1]) / 2, (Q[i] - Q[i - 1]).normalized(), S[i]; w > 1.4 or emit([p + V((0, 0, .012)) + t * b + s_ * a for a, b in ((-.07, -.5), (.07, -.5), (.07, .1), (.24, .1), (0, .5), (-.24, .1), (-.07, .1))], [tuple(range(7))], 'ivoire', sens=(0, 0, 1), detail=0)
    with part('Muret de rampe'):
        for C_ in (A, B):
            for i in range(k - 1):
                a, b = C_[i], C_[i + 1]; c = (a + b) / 2; z = min(a.z, b.z)
                if min(l.jeu(p.x, p.y, z - .1, max(a.z, b.z) + .9) for p in (a, c, b)) < .12: continue
                poutre(a + V((0, 0, .15)), b + V((0, 0, .15)), .13, .34, mur if l.fam != 'etages' else 'ivoire', 0); poutre(a + V((0, 0, .34)), b + V((0, 0, .34)), .18, .06, l.a if l.n > 3 else l.m[1], 0)
    if l.fam == 'etages':
        with part('Poteaux'):
            for C_ in (A, B):
                for i in range(1, k - 1, 2):
                    p = C_[i]
                    if p.z > 1.0 and l.jeu(p.x, p.y, -.1, p.z - .35) > .2: box((p.x, p.y, (p.z - .3) / 2), (.22, .22, p.z - .24), 'ivoire', b=0, detail=0)


def marches(l, a, b):
    """volée de marches pleine, de a (haut) vers b (bas)"""
    d = math.dist(a[:2], b[:2]); h = a[2] - b[2]; k = max(2, round(h / .19)); u = ((b[0] - a[0]) / d, (b[1] - a[1]) / d); cap = math.degrees(math.atan2(u[1], u[0])); m = {'montagnard': 'clair', 'terrasses': 'calcaire3'}.get(l.fam, 'beton'); clef = tuple(round(c, 1) for c in (*a, *b))
    if clef in l.larg: return
    l.larg[clef] = 1; lat = [l.jeu_auto(a[0] + u[0] * d * t + u[1] * o * c, a[1] + u[1] * d * t - u[0] * o * c, b[2], a[2] + 1) - (1.05 - o) for t in np.linspace(0, 1, 7) for c in (-1, 1) for o in (.5, 1.05)]; dw = min(.85, max(.42, .85 + min(lat)))
    with part('Escalier'):
        for i in range(k):
            z = a[2] - h * (i + 1) / k + h / k * .999; c = (i + .5) * d / k; box((a[0] + u[0] * c, a[1] + u[1] * c, (z - .12) / 2), (d / k + .02, 2 * dw, z + .12), m if i % 2 else l.m[4], rot=(0, 0, cap), b=0, detail=0)
        if l.n > 2 and dw > .6:
            for s_ in (-1, 1):
                p = lambda t, e=0: (a[0] + u[0] * t + u[1] * s_ * (dw + .1), a[1] + u[1] * t - u[0] * s_ * (dw + .1), a[2] - h * t / d + e)
                poutre(p(0, -.2), p(d, -.2), .16, .62, FLANCS.get(l.fam, 'beton2'), 0); poutre(p(0, .14), p(d, .14), .2, .07, l.a, 0)


def ascenseur(l, x, y, z0, z1):
    """cage d'ascenseur : le repère du passage piéton, plus belle à chaque étape"""
    n = l.n; q = max(.5, min(.82, min(l.jeu_auto(x + i, y + j, min(z0, 0), max(z1, 0) + 2.2) + max(abs(i), abs(j)) for i in (-.6, 0, .6) for j in (-.6, 0, .6)) - .18)); bas_ = 0. if z0 < 0 else z0 - .05; h = max(z1, 0.) + 2.25; bois = l.st['matiere'] == 'bois'; m = 'beton2' if n < 3 else 'ivoire' if not bois else 'clair'
    with part('Ascenseur'):
        bloc(x - q, x + q, y - q, y + q, bas_, bas_ + .1, 'beton'); bloc(x - q, x + q, y - q + .12, y + q, bas_ + .1, h, m, b=.03); bloc(x - q - .14, x + q + .14, y - q - .1, y + q + .14, h, h + .13, l.a if n > 2 else 'beton3', b=.03)
        if n >= 4: bloc(x - q * .63, x + q * .63, y - q + .04, y - q + .12, bas_ + .16, h - .14, 'vitre2', b=0); [box((x, y - q + .02, z), (1.4 * q, .06, .07), 'ivoire' if bois else 'anthracite', b=0, detail=0) for z in np.linspace(bas_ + .2, h - .16, max(3, round((h - bas_) / 1.1)))]
        else: bloc(x - .4, x + .4, y - q + .05, y - q + .12, bas_ + .1, bas_ + 1.4, 'anthracite', b=0)
        if n >= 6: box((x, y, h + .75), (1.1, .16, 1.0), 'ivoire', b=.04, detail=0); box((x, y - .09, h + .75), (.95, .04, .85), l.b, b=0, detail=0); texte('P', (x, y - .12, h + .76), .85)


def garde_corps(l, D, z, C_=None, saut=.25):
    """garde-corps le long du vide, interrompu où l'on passe"""
    m = {'montagnard': ('bois', 'clair'), 'terrasses': ('calcaire2', 'calcaire3'), 'vegetalise': ('bois', 'clair')}.get(l.fam, ('argent', 'ivoire')); C = l.C
    for L in C.contours(D, -.1, .05):
        run = []
        L = L + L[:1]; pts = []
        for a, b in zip(L, L[1:]):
            k = max(1, math.ceil(math.dist(a, b) / 1.1)); pts += [(a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k) for i in range(k)]
        pts.append(pts[0])
        ok = [l.jeu(x, y, z, z + 1) > .2 and y < BORD - .4 and not any(abs(q - z) < .5 and q != z and C.lire(B, x, y) < .15 for q, B in l.haut) for x, y in pts]
        for p, o in zip(pts, ok):
            if o: run.append(p)
            if not o or p is pts[-1]:
                if len(run) > 1: barriere_(l, run, z, m)
                run = []


def barriere_(l, run, z, m):
    with part('Garde-corps'):
        if l.n < 3 or l.fam in ('montagnard', 'vegetalise', 'souterrain', 'futuriste', 'portuaire'):
            for p in run: box((*p, z + .33), (.09, .09, .66), m[0], b=0, detail=0)
            for h in (.32, .64): [poutre((*a, z + h), (*b, z + h), .05, .09, m[1] if h > .4 else m[0], 0) for a, b in zip(run, run[1:]) if math.dist(a, b) < 1.6]
        else:
            for a, b in zip(run, run[1:]):
                if math.dist(a, b) < 1.6: poutre((*a, z + .16), (*b, z + .16), .16, .42, m[0], 0); poutre((*a, z + .40), (*b, z + .40), .24, .07, m[1], 0)


def dalle_portee(l, z, D):
    C, n = l.C, l.n; m = l.m if n > 2 else MATIERES['etages'][2]
    with part('Sol étage'):
        dessus(l, z, D, ('beton3', 'ivoire', 'ardoise', 'beton2', 'panneau3', 'ivoire')); L = C.contours(D); flancs(L, z - .26, z, 'ivoire' if n > 5 else 'beton')
    # poteaux : sur une trame, seulement où rien ne passe en dessous
    with part('Poteaux'):
        P = []
        for L_ in C.contours(D, -.35, .05):
            for a, b in zip(L_, L_[1:] + L_[:1]):
                k = max(1, round(math.dist(a, b) / .5)); P += [(a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k) for i in range(k)]
        P += [(x, y) for x in np.arange(l.w, l.e, .5) for y in np.arange(l.s, BORD, .5) if C.lire(D, x, y) < -.4]
        faits = []; sol0 = max([q for q in l.paliers if q < z - HAUTEUR_DALLE], default=0)
        for x, y in P:
            if l.jeu(x, y, sol0 - .1, z - .3) > .2 and all(math.dist((x, y), q) > 3.6 for q in faits) and C.lire(l.pente(.0), x, y) > .25: faits.append((x, y))
        for x, y in faits: box((x, y, (sol0 + z - .26) / 2 - .02), (.24, .24, z - .26 - sol0 + .06), 'ivoire' if l.st['matiere'] != 'bois' else 'clair', b=.02, detail=0)
    l.poteaux_ = faits
    for L_ in C.contours(D, -.06, .05):
        run, pts = [], []
        for a, b in zip(L_, L_[1:] + L_[:1]):
            k = max(1, math.ceil(math.dist(a, b) / 1.0)); pts += [(a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k) for i in range(k)]
        pts.append(pts[0])
        for i, p in enumerate(pts):
            ok = l.jeu(*p, z, z + 1) > .1
            if ok: run.append(p)
            if not ok or i == len(pts) - 1:
                if len(run) > 1: facade(l, run, z)
                run = []


def facade(l, run, z):
    n = l.n; bois = l.st['matiere'] == 'bois'; teinte = 'clair' if bois else 'ivoire' if l.st['matiere'] == 'beton' else 'argent'; r = random.Random(int(run[0][0] * 7 + z * 3))
    with part('Parapet'):
        for i, (a, b) in enumerate(zip(run, run[1:])):
            poutre((*a, z + .14), (*b, z + .14), .12, .62, teinte if n < 6 else (teinte, l.a, teinte, l.b)[i % 4], 0); poutre((*a, z + .47), (*b, z + .47), .18, .05, 'ivoire' if bois else l.a, 0)
    if n >= 7:
        with part('Balcon fleuri'):
            for i, (a, b) in enumerate(zip(run, run[1:])):
                if i % (3 if n < 9 else 2): continue
                d = math.dist(a, b); u = ((b[0] - a[0]) / d, (b[1] - a[1]) / d); c = ((a[0] + b[0]) / 2 + u[1] * .2, (a[1] + b[1]) / 2 - u[0] * .2)
                poutre((*[c[k] - u[k] * d * .45 for k in (0, 1)], z + .3), (*[c[k] + u[k] * d * .45 for k in (0, 1)], z + .3), .26, .24, 'clair', 0)
                for t in (-.25, .25): touffe(V((c[0] + u[0] * d * t, c[1] + u[1] * d * t, z + .5)), .25, FEU, r.randrange(99), (1.1, .8, .8)); boule((c[0] + u[0] * d * t, c[1] + u[1] * d * t, z + .68), .07, r.choice(('rose', 'citron', 'ivoire')), 5, 3)


def fosse(l):
    """le sol du parc est ouvert ici : parois, fond ou eau, et ce qui reste au niveau de la route"""
    C, n = l.C, l.n; w, e, s_, nord = BIB.Bibliotheque.fosses(l.P, n)[0]; cadre = C.rect(w - .06, e + .06, s_ - .06, nord + .06)
    if l.fam == 'portuaire':
        zq = -.72
        with part('Eau'): emit([(w, s_, zq), (e, s_, zq), (e, nord, zq), (w, nord, zq)], [(0, 1, 2, 3)], 'eau', sens=(0, 0, 1), uv=[(w * .3, s_ * .3), (e * .3, s_ * .3), (e * .3, nord * .3), (w * .3, nord * .3)], detail=0)
        with part('Sol rive'):
            rive = np.maximum(-C.rect(w + .55, e - .55, s_ + .55, nord - .9), cadre); surface_une(C, rive, .0, [], 'calcaire2' if n > 2 else 'bois'); L = [[(w + .55, s_ + .55), (e - .55, s_ + .55), (e - .55, nord - .9), (w + .55, nord - .9)]]; flancs(L, -1.3, .0, 'calcaire4' if n > 2 else 'sombre', -1)
        with part('Reflets'):
            for _ in range(int((e - w) * (nord - s_) / 26)):
                x, y = l.r.uniform(w + 1.5, e - 1.5), l.r.uniform(s_ + 1.2, nord - 1.6); d = l.r.uniform(.4, 1.1); quad([(x - d, y), (x, y - .06), (x + d, y), (x, y + .06)], zq + .012, 'onde1')
        l.eau = zq; l.fosse_ = (w, e, s_, nord); return
    z = min(l.paliers); fond, trou, dessus_ = _ouverture(l); l.trou, l.toit = trou, dessus_
    with part('Sol fond'): dessus(l, z, np.maximum(fond, l.pente(-.05) * -1 if l.rampes else fond), l.m)
    with part('Murs de la fosse'):
        L = C.contours(fond); flancs(L, z - .02, -.05, 'beton2' if n < 2 else 'calcaire3' if l.st['matiere'] == 'pierre' else 'beton', -1)
        if n >= 2:                                      # bandeau et niches éclairées sur les murs que l'on voit
            for q in L:
                q = q[::-1]
                for a, b in zip(q, q[1:] + q[:1]):
                    d = math.dist(a, b)
                    if d < 1.2: continue
                    u = ((b[0] - a[0]) / d, (b[1] - a[1]) / d); o = (u[1] * .05, -u[0] * .05)
                    if o[1] < 0 or abs(o[0]) > .03:
                        poutre((a[0] + o[0], a[1] + o[1], z + .3), (b[0] + o[0], b[1] + o[1], z + .3), .06, .5, l.b, 0)
                        for i in range(int(d / 2.6)): c = (i + .5) * d / int(d / 2.6); box((a[0] + u[0] * c + o[0] * 1.3, a[1] + u[1] * c + o[1] * 1.3, z + 1.45), (.5, .05, .16), 'lueur', rot=(0, 0, math.degrees(math.atan2(u[1], u[0]))), b=0, detail=0)
    for L, w_ in l.rampes:
        with part('Rampe'):
            Q = [V(p) for p in lisse_rampe(L)]; A, B = [], []
            for i, p in enumerate(Q): t = (Q[min(i + 1, len(Q) - 1)] - Q[max(i - 1, 0)]); k = V((t.y, -t.x, 0)).normalized() * (w_ + .32); A.append(p + k); B.append(p - k)
            emit(A + B, [(i, i + 1, len(Q) + i + 1, len(Q) + i) for i in range(len(Q) - 1)], 'beton3' if n < 3 else 'ardoise', sens=(0, 0, 1), detail=0)
    with part('Sol jardin'):
        herbe = 'gazon2' if n > 3 else 'herbe2' if n > 1 else 'terre'; allee = l.champ(SOL, 0, places=False, voies=False); route = np.maximum(l.champ(SOL, .2, places=False, pied=False), C.gy - 9)
        surface_une(C, np.maximum(dessus_, C.gy - nord), .02, [(np.maximum(route, dessus_ + .02), l.m[2]), (np.maximum(allee, dessus_ + .02), 'panneau3' if n > 2 else 'gravier'), (np.maximum(-.34 - cadre, dessus_), 'calcaire3' if n > 1 else 'gravier')], herbe)
        flancs(C.contours(trou), -.34, .02, 'ivoire' if n > 2 else 'beton2', -1)
    garde_fosse(l)
    # le seuil, entre la fosse et la route
    l.fosse_ = (w, e, s_, nord)


def _ouverture(l):
    """fond de la fosse, ouverture dans le jardin et dalle du jardin, en champs de distance"""
    n, C = l.n, l.C; w, e, s_, nord = BIB.Bibliotheque.fosses(l.P, n)[0]; cadre = C.rect(w - .06, e + .06, s_ - .06, nord + .06); z = min(l.paliers); fond = np.minimum(l.champ(z, .5), l.pente(.3)); fond = np.maximum(fond, C.gy - 4.35); fond = np.maximum(fond, cadre + .5)
    # le dessus : un jardin, ouvert au-dessus des voies ; il avance au-dessus du nez des voitures garées au nord et à l'est
    trou = np.minimum(l.champ(z, .3, places=False, pied=False), l.pente(.25))
    avance = 1.15 if n < 6 else .95
    for p in l.N.places: d = avance * max(0, p.ay); trou = np.minimum(trou, C.boite(p.x - p.ax * d * .5, p.y - p.ay * d * .5, (p.ax, p.ay), 1.7 - d * .5, 1.35))
    trou = np.maximum(trou, fond + .06); trou = np.maximum(trou, C.gy - 4.3); trou = lisser_champ(trou, 3); trou = np.maximum(trou, C.gy - 4.3)
    dessus_ = np.maximum(-trou, cadre)
    return fond, trou, dessus_


def lisser_champ(D, k):
    for _ in range(k): Q = np.pad(D, 1, mode='edge'); D = (Q[1:-1, 1:-1] * 2 + Q[:-2, 1:-1] + Q[2:, 1:-1] + Q[1:-1, :-2] + Q[1:-1, 2:]) / 6
    return D


def garde_fosse(l):
    C = l.C
    for L in C.contours(l.trou, .14, .05):
        run, pts = [], []
        for a, b in zip(L, L[1:] + L[:1]): k = max(1, math.ceil(math.dist(a, b) / 1.2)); pts += [(a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k) for i in range(k)]
        pts.append(pts[0])
        for i, p in enumerate(pts):
            ok = l.jeu(*p, .0, 1.) > .1 and p[1] < 4.1
            if ok: run.append(p)
            if not ok or i == len(pts) - 1:
                if len(run) > 1:
                    with part('Garde-corps'):
                        for q in run: box((*q, .35), (.08, .08, .72), 'anthracite' if l.n < 3 else 'ivoire', b=0, detail=0)
                        for a, b in zip(run, run[1:]):
                            if math.dist(a, b) < 1.7:
                                poutre((*a, .70), (*b, .70), .09, .07, 'argent' if l.n < 3 else l.a, 0)
                                poutre((*a, .36), (*b, .36), .04, .42 if l.n > 2 else .07, 'vitre2' if l.n > 2 else 'argent', 0)
                run = []


def pilotis(l, L, z):
    """pieux et défenses au bord des quais"""
    with part('Pilotis'):
        for q in L:
            pts = []
            for a, b in zip(q, q[1:] + q[:1]): k = max(1, round(math.dist(a, b) / 2.2)); pts += [(a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k, a, b) for i in range(k)]
            for x, y, a, b in pts:
                if y > 4: continue
                d = math.dist(a, b) or 1; o = ((b[1] - a[1]) / d * .12, -(b[0] - a[0]) / d * .12)
                if l.jeu(x + o[0], y + o[1], z, z + 1) > .16: tube([(x + o[0], y + o[1], -1.2), (x + o[0], y + o[1], z + (.32 if l.n > 1 else .12))], .13, 'tronc' if l.n < 3 else 'sombre', 7); l.n > 1 and cyl((x + o[0], y + o[1], z + .32), .14, .05, 'ivoire', 7)


# ------------------------------------------------------------------ couvertures au-dessus des places
def bouts(R_, d):
    """points communs aux places voisines d'une rangée, à la distance d du centre vers le nez"""
    r = []
    for k in range(len(R_) + 1):
        q = []
        for p, c in ((R_[k - 1] if k else None, 1), (R_[k] if k < len(R_) else None, -1)):
            if p is None: continue
            o = R_[1] if p is R_[0] else R_[R_.index(p) - 1] if len(R_) > 1 else None; n_ = (p.ay, -p.ax)
            sg = 1 if o is None else (1 if (o.x - p.x) * n_[0] + (o.y - p.y) * n_[1] > 0 else -1) * (1 if p is R_[0] else -1)
            q.append((p.x + p.ax * d + n_[0] * 1.02 * sg * c, p.y + p.ay * d + n_[1] * 1.02 * sg * c))
        r.append((sum(a[0] for a in q) / len(q), sum(a[1] for a in q) / len(q)))
    return r


def couvrir(l, R_, sorte):
    """une couverture par rangée, portée côté nez : la voie et la portière restent dégagées"""
    O, I = bouts(R_, 1.72), bouts(R_, -.45); M_ = bouts(R_, .6); z = R_[0].z; k = len(R_); r = random.Random(int(O[0][0] * 9 + O[0][1])); H = {'galerie': 2.5, 'coque': 2.35}.get(sorte, 2.2); hi = H + {'galerie': -.12, 'coque': .3, 'voile': .45}.get(sorte, .28); hm = (H + hi) / 2 + {'coque': .3, 'voile': -.12}.get(sorte, 0)
    porte = [i for i in range(k + 1) if i in (0, k) or i % 3 == 0 and k - i > 1]; ok = [i for i in porte if l.jeu(*O[i], z, z + 2) > .1]
    if len(ok) < 2 or any(l.jeu(*q, z + 2.75, z + 3.6) < .3 for q in O + M_ + I): return False     # une voie passe au-dessus
    mp = {'galerie': 'bois', 'pergola': 'clair', 'coque': 'ivoire', 'voile': 'ivoire', 'vert': 'clair'}.get(sorte, 'argent'); nom = {'panneau': 'Ombrière solaire', 'voile': 'Voile', 'pergola': 'Pergola', 'galerie': 'Galerie', 'coque': 'Coque', 'vert': 'Toit planté'}[sorte]
    P = lambda i, j: ((*O[i], z + H), (*M_[i], z + hm), (*I[i], z + hi))[j]
    with part(nom):
        for i in ok:
            box((*O[i], z + H / 2 - .02), (.16, .16, H), mp, b=0, detail=0); poutre(V(P(i, 0)) - V((0, 0, .1)), V(P(i, 1)) - V((0, 0, .1)), .12, .16, mp, 0); poutre(V(P(i, 1)) - V((0, 0, .1)), V(P(i, 2)) - V((0, 0, .1)), .10, .14, mp, 0)
        if sorte == 'pergola':
            for j in (0, 1, 2): [poutre(V(P(i, j)) + V((0, 0, .06)), V(P(i + 1, j)) + V((0, 0, .06)), .1, .12, 'bois', 0) for i in range(k)]
            for i in range(k):
                for t in (.2, .5, .8): poutre(V(P(i, 0)).lerp(V(P(i + 1, 0)), t) + V((0, 0, .16)), V(P(i, 2)).lerp(V(P(i + 1, 2)), t) + V((0, 0, .16)), .06, .08, 'clair', 0)
                for _ in range(2 if l.n < 9 else 3): a = V(P(i, 0)).lerp(V(P(i + 1, 0)), r.random()).lerp(V(P(i, 1)).lerp(V(P(i + 1, 1)), r.random()), r.random()); touffe(a + V((0, 0, .26)), r.uniform(.28, .42), FEU, r.randrange(99), (1.2, 1.1, .5)); r.random() < .6 and boule(a + V((r.uniform(-.2, .2), -.18, .42)), .08, ('rose', 'violet', 'citron', 'ivoire')[r.randrange(4)], 5, 3)
            return True
        ep = {'voile': .03, 'panneau': .07, 'galerie': .2, 'vert': .18, 'coque': .1}[sorte]; tm = {'panneau': 'nuit', 'galerie': NEIGE if l.neige else 'clair', 'coque': 'ivoire', 'vert': 'gazon2'}
        for i in range(k):
            for j in (0, 1):
                q = [V(P(i, j)), V(P(i + 1, j)), V(P(i + 1, j + 1)), V(P(i, j + 1))]; c = tm.get(sorte) or (l.a if i % 2 else 'creme'); haut_ = [p + V((0, 0, ep)) for p in q]; emit(haut_, [(0, 1, 2, 3)], c, sens=(0, 0, 1), detail=0)
                emit(q, [(0, 1, 2, 3)], 'argent' if sorte == 'panneau' else 'bois' if sorte in ('galerie', 'vert') else 'calcaire3' if sorte == 'coque' else c, sens=(0, 0, -1), detail=0)
                for a, b, jb in ((0, 1, 0), (2, 3, 1)):
                    if j == jb: emit([q[a], q[b], haut_[b], haut_[a]], [(0, 1, 2, 3)], {'panneau': 'argent', 'galerie': 'sombre', 'coque': l.b, 'vert': 'clair'}.get(sorte, c), sens=(haut_[a] + haut_[b] - V(P(i, 1 - 0)) * 2), detail=0)
                for i_, (a, b) in ((0, (0, 3)), (k - 1, (1, 2))):
                    if i == i_: emit([q[a], q[b], haut_[b], haut_[a]], [(0, 1, 2, 3)], {'panneau': 'argent', 'galerie': 'sombre', 'coque': l.b, 'vert': 'clair'}.get(sorte, c), sens=(q[a] - q[(a + 1) % 2 if a < 2 else 1]), detail=0)
                if sorte == 'panneau':
                    for t in (.34, .67): a = haut_[0].lerp(haut_[1], t) + V((0, 0, .012)); b = haut_[3].lerp(haut_[2], t) + V((0, 0, .012)); poutre(a, b, .03, .012, 'tapis2', 0)
                    poutre(haut_[0].lerp(haut_[3], .5) + V((0, 0, .012)), haut_[1].lerp(haut_[2], .5) + V((0, 0, .012)), .03, .012, 'tapis2', 0)
        if sorte == 'vert':
            for i in range(k): a = V(P(i, 0)).lerp(V(P(i + 1, 0)), r.random()).lerp(V(P(i, 2)), r.uniform(.2, .6)); touffe(a + V((0, 0, .3)), r.uniform(.22, .34), FEU, r.randrange(99), (1.1, 1.1, .7)); boule(a + V((.2, -.1, .5)), .06, ('rose', 'citron')[i % 2], 5, 3)
        if sorte == 'coque': [poutre(V(P(i, 2)) + V((0, 0, .02)), V(P(i + 1, 2)) + V((0, 0, .02)), .08, .06, 'lueur', 0) for i in range(k)]
    return True


ABRIS = {'etendu': 'panneau', 'souterrain': 'pergola', 'etages': 'panneau', 'terrasses': 'pergola', 'montagnard': 'galerie', 'portuaire': 'voile', 'futuriste': 'coque', 'orbital': 'coque', 'vegetalise': 'vert'}


def couvertures(l):
    n = l.n; part_ = {6: .16, 7: .26, 8: .42, 9: .56, 10: .68}.get(n, .18 if n == 5 and l.fam == 'montagnard' else 0); lot = 6
    if l.fam in ('portuaire', 'futuriste', 'orbital', 'terrasses'):      # peu ou pas de jardin pour montrer le progrès : l'abri s'allonge à chaque niveau, trois places à la fois
        part_ = {4: .12, 5: .22, 6: .32, 7: .40, 8: .45, 9: .64, 10: .78}.get(n, 0); lot = 3
        if l.fam == 'terrasses' and n > 5: part_ = {6: .28, 7: .48, 8: .62, 9: .70, 10: .80}[n]
    total = len(l.N.places) * part_; fait = 0
    if not part_: return
    # une rangée couverte le reste quand le parking grandit : on classe sur le plan final
    ordre = sorted(l.N.rangees(), key=lambda R_: (sum(p.ay for p in R_) / len(R_) < -.25, min(p.ordre for p in R_)))
    for R_ in ordre:
        if fait >= total: break
        z = R_[0].z
        if len(R_) < 2 or any(q > z + HAUTEUR_DALLE and l.C.lire(D, R_[0].x, R_[0].y) < .5 for q, D in l.haut) or z < -1 and l.fam == 'souterrain' and n < 9: continue
        if z < -1: sorte = 'pergola'
        else: sorte = ABRIS[l.fam]; sorte = l.st['abri'] if l.fam in ('etendu', 'etages') else sorte
        if sum(p.ay for p in R_) / len(R_) < -.25 and sorte != 'pergola': sorte = 'pergola' if l.fam in ('terrasses', 'vegetalise', 'etendu', 'etages') else sorte
        for k in range(0, len(R_), lot):
            if lot == 3 and fait >= total: break
            q = R_[k:k + lot] if R_[0].ordre < R_[-1].ordre else R_[max(0, len(R_) - k - lot):len(R_) - k]      # du premier ouvert au dernier : un abri posé ne se déplace plus
            if len(q) > 1 and couvrir(l, q, sorte): fait += len(q)


def bornes(l):
    """places de recharge : sol vert, éclair et borne au nez, à partir du niveau 7"""
    if l.n < 7: return
    R_ = max(l.N.rangees(), key=lambda R_: (min(len(R_), 6), -min(p.ordre for p in R_))); q = R_[:4 if l.n < 9 else 6]; B = bouts(R_, 1.72)
    with part('Sol recharge'):
        for p in q:
            u, v = (p.ax, p.ay), (p.ay, -p.ax); quad([(p.x + u[0] * i * 1.42 + v[0] * j * .9, p.y + u[1] * i * 1.42 + v[1] * j * .9) for i, j in ((1, 1), (1, -1), (-1, -1), (-1, 1))], p.z + .008, 'vert'); GP.eclair(p.x - p.ax * .9, p.y - p.ay * .9, p.z + .016)
    for i in range(1, len(q) + 1, 2):
        x, y = B[i]; x, y = x + R_[i - 1].ax * .25, y + R_[i - 1].ay * .25
        if l.jeu(x, y, q[0].z, q[0].z + 1) > .2:
            with part('Borne de recharge'): box((x, y, q[0].z + .6), (.3, .3, 1.2), 'ivoire', rot=(0, 0, -math.degrees(math.atan2(R_[i - 1].ax, R_[i - 1].ay))), b=.03, detail=0); box((x, y, q[0].z + 1.24), (.34, .34, .08), 'vert', b=0, detail=0); box((x - R_[i - 1].ax * .16, y - R_[i - 1].ay * .16, q[0].z + .9), (.24, .24, .22), l.b, b=0, detail=0)


# ------------------------------------------------------------------ accès : portail, passage piéton, éclairage
def portail(l):
    """un seul portail pour la route, un seul pour les piétons, dans la matière du jeu"""
    n = l.n; h = 2.75 + .05 * n; d10 = l.dix      # placé une fois pour toutes : il ne bouge pas quand le parking grandit
    large = lambda x, yy: min(q.jeu(x, yy + e, 0, 3) for q in (l, d10) for e in (-.2, 0, .2))
    y, ecarts = max(((yy, c) for yy in (4.55, 4.85, 5.15) for c in (2.42, 2.34, 2.26, 2.5, 2.6, 2.7, 2.16)), key=lambda q: (min(.34, large(AXE - q[1], q[0]), large(AXE + q[1], q[0])), -abs(q[1] - 2.42) - (q[0] - 4.55) * .1)); x0, x1 = AXE - 2.42, AXE + 2.42; fam = l.fam; mat = l.st['matiere']
    etage = any(z > SOL + HAUTEUR_DALLE and l.C.lire(D, AXE + c, 4.4) < .7 for z, D in l.haut for c in (-2.4, 0, 2.4))
    if n > 1 and not etage:
        x0, x1 = AXE - ecarts, AXE + ecarts; fin = max(.16, min(.55, 2 * min(large(x0, y), large(x1, y)) - .06))
    if n == 1 or etage:
        rustique = fam not in ('futuriste', 'orbital', 'souterrain'); x = next((x for x in (-7.0, -7.6, -6.8, -8.4, -1.4, -1.0, -.4, 1.0) if min(l.jeu(x + c, 4.9, 0, 2) for c in (-.6, 0, .6)) > .16), None)
        if x is not None:
            with part('Panneau'): [tube([(x + c * .4, 4.9, 0), (x + c * .4, 4.9, 1.7)], .07, 'tronc' if rustique else 'argent', 7) for c in (-1, 1)]; box((x, 4.82, 1.3), (1.2, .1, .85), 'clair' if rustique else 'ivoire', b=.03, detail=0); texte('P', (x, 4.76, 1.3), .8, 'nuit')
        if n == 1: return
    fond = 'nuit' if fam != 'vegetalise' else 'sapin'
    if not etage:
      with part('Portail'):
          if fam in ('futuriste', 'orbital'):
              m1, m2 = 'ivoire', 'turquoise'
              A = [(AXE + 2.55 * math.cos(math.pi * i / 12), y, .1 + (h + .3) * math.sin(math.pi * i / 12) ** .6) for i in range(13)]; tube(A, .17 if n < 6 else .22, m1, 8)
              if n > 3: tube([(x, y - .2, z) for x, _, z in A], .06, m2, 5)
              h += .55
          elif mat == 'pierre' or fam in ('terrasses',):
              for x in (x0, x1): box((x, y, h / 2), (fin, .55, h), 'calcaire2', b=.03, detail=0); box((x, y, h + .05), (.72, .72, .14), 'calcaire3', b=.02, detail=0); [box((x + (.1 if k % 2 else -.1), y - .28, .3 + k * .5), (.3, .03, .2), ('calcaire3', 'sable')[k % 2], b=0, detail=0) for k in range(int(h / .5))]
              poutre((x0 - .3, y, h + .25), (x1 + .3, y, h + .25), .3, .26, 'bois', .02)
          elif mat == 'bois' or fam in ('montagnard', 'vegetalise'):
              for x in (x0, x1): tube([(x, y, -.05), (x, y, h)], [.17, .13], 'tronc', 8); tube([(x, y, .4), (x, y, .62)], .185, 'corde', 8); poutre((x, y, h - .7), (x + (.6 if x < AXE else -.6), y, h), .09, .1, 'bois', 0)
              tube([(x0 - .4, y, h), (x1 + .4, y, h)], .14, 'tronc', 8)
              if n > 4: [poutre((AXE + c * 2.9, y - .45, h + .28), (AXE, y - .45, h + .95), .5, .08, NEIGE if l.neige else l.a, 0) for c in (-1, 1)]; [poutre((AXE + c * 2.9, y + .3, h + .28), (AXE, y + .3, h + .95), .7, .08, NEIGE if l.neige else l.a, 0) for c in (-1, 1)]
          else:
              for x in (x0, x1): box((x, y, h / 2), (min(.3, fin), .3, h), 'ivoire', b=.02, detail=0); box((x, y, .4), (min(.42, fin), .42, .8), l.a, b=.02, detail=0)
              box((AXE, y, h + .1), (5.5, .4, .3), l.a if n > 4 else 'ivoire', b=.03, detail=0)
              if n > 5: box((AXE, y, h + .3), (5.9, .9, .1), 'ivoire', b=.02, detail=0)
    if not etage: t = {'orbital': 'DOCK', 'portuaire': 'PARKING DU PORT' if n > 6 else 'PARKING'}.get(fam, 'PARKING'); enseigne(t, 2.6 if len(t) < 9 else 3.9, .5, fond, lum=n > 4, at=(AXE, y - .26, h - .28 if fam not in ('futuriste', 'orbital') else h - .52))
    if n >= 4:                                       # seuil des piétons, repris à l'identique de l'autre côté de la route
        ys = [(4.95, 1.02)] + ([(BORD + 7.35, 2.2)] if n >= 5 else [])
        for yy, d in ys:
            hh = 2.35 if yy < BORD else 1.5
            with part('Seuil piéton'):
                for c in (-1, 1):
                    x = PIETONS + c * d
                    if yy < BORD and l.jeu(x, yy, 0, 2) < .14: continue
                    if fam in ('futuriste', 'orbital'): box((x, yy, hh / 2), (.18, .3, hh), 'ivoire', b=.04, detail=0); box((x, yy - .16, hh / 2), (.05, .03, hh * .8), 'turquoise', b=0, detail=0)
                    elif mat == 'bois' or fam in ('montagnard', 'vegetalise', 'portuaire'): tube([(x, yy, 0), (x, yy, hh)], .11, 'tronc', 7); boule((x, yy, hh + .1), .13, l.c, 7, 5)
                    else: box((x, yy, hh / 2), (.3, .3, hh), 'calcaire2' if mat in ('pierre', 'brique') else 'ivoire', b=.02, detail=0); box((x, yy, hh + .06), (.42, .42, .12), l.a, b=.02, detail=0)
                if yy < BORD: poutre((PIETONS - d - .15, yy, hh), (PIETONS + d + .15, yy, hh), .16, .2, 'ivoire' if fam in ('futuriste', 'orbital') else 'bois' if mat == 'bois' else l.a, .02)
            if yy < BORD and n >= 6: enseigne('PARC', 1.3, .34, fond, lum=True, at=(PIETONS, yy - .14, hh + .3))


def lampes(l):
    if l.n < 2: return
    k, faits = {2: 3, 3: 5, 4: 6, 5: 7, 6: 8}.get(l.n, 9), []
    for a, b, w, v in l.dix.lanes:
        L_ = math.dist(a[:2], b[:2])
        if L_ < 2: continue
        u = ((b[0] - a[0]) / L_, (b[1] - a[1]) / L_)
        for i in range(int(L_ / 1.5)):
            for c in (1, -1):
                t = (i + .5) * 1.5
                for d in (w + .45, w + 3.45):
                    x, y = a[0] + u[0] * t + u[1] * c * d, a[1] + u[1] * t - u[0] * c * d; z = a[2]
                    sur = l.sol_en(x, y)
                    if sur is None or abs(sur - z) > .1 or l.dix.jeu(x, y, z, z + 2.6) < .22 or l.jeu(x, y, z, z + 2.6) < .22 or any(math.dist((x, y), q) < 6.5 for q in faits) or not l.w + .3 < x < l.e - .3 or y > 4.9 or len(faits) >= k: continue
                    if l.fam in ('souterrain',) and sur < -1: continue
                    if math.dist((x, y), l.rep[:2]) < l.rep[2] + .3 or min(l.C.lire(D, x, y) for _, D in l.haut) > 1.2: continue
                    faits.append((x, y)); cap = math.degrees(math.atan2(-u[1] * c, -u[0] * -c))
                    if l.fam in ('futuriste', 'orbital'):
                        with part('Lampadaire'): tube(crv([(x, y, z), (x, y, z + 1.7), (x - u[1] * c * .5, y + u[0] * c * .5, z + 2.45)], 6), .06, 'ivoire', 6); boule((x - u[1] * c * .55, y + u[0] * c * .55, z + 2.42), .14, 'lueur', 7, 5)
                    else: GP.lampe(x, y, z, l.n > 6)


def sol_en(l, x, y):
    """hauteur du sol sous ce point ; None au-dessus de l'eau, du vide ou d'une fosse"""
    for z, D in reversed(l.haut):
        if l.C.lire(D, x, y) < -.05: return z
    if l.fam == 'souterrain': return .02 if l.C.lire(l.toit, x, y) < -.1 else None
    if l.fam in ('portuaire', 'orbital'): return None
    return 0. if l.C.lire(l.pente(.3), x, y) > .1 else None
Lieu.sol_en = sol_en


# ------------------------------------------------------------------ végétation
def parterres(l):
    """jardin des parkings enterrés : des massifs ronds de plus en plus nombreux, toujours aux mêmes endroits"""
    l.massifs = []
    if l.fam != 'souterrain' or l.n < 3: return
    d = l.dix; r = random.Random(l.st['graine'] + 9); P = [(float(x), float(y)) for x in np.arange(d.w + 2.2, d.e - 2, .7) for y in np.arange(d.s + 2.2, BORD - 2, .7)]; r.shuffle(P)
    for x, y in P:
        if len(l.massifs) >= 2 * (l.n - 2) - (l.n > 8) * 2: break      # assez pour fleurir le jardin, sans dépasser ce qu'un téléphone dessine
        q = 1.5 if len(l.massifs) % 3 == 0 else 1.1
        if d.C.lire(d.toit_(), x, y) > -q - .5 or min(d.jeu(x, y, 0, 1.5), l.jeu(x, y, 0, 1.5)) < q + .15 or math.dist((x, y), l.rep[:2]) < l.rep[2] + q + .1 or any(math.dist((x, y), m[:2]) < m[2] + q + .45 for m in l.massifs) or l.sol_en(x, y) is None or l.C.lire(l.toit, x, y) > -q - .3: continue
        l.massifs.append((x, y, q)); k = len(l.massifs); t = (('rose', 'ivoire'), ('citron', 'orange'), ('violet', 'rose'))[k % 3]
        with part('Massif rond'):
            prisme(cercle(x, y, q, 14), -.05, .24, 'calcaire3', 'gazon', b=.02)
            for i in range(8 if q > 1.3 else 6): a = TAU * i / (8 if q > 1.3 else 6); touffe(V((x + q * .72 * math.cos(a), y + q * .72 * math.sin(a), .34)), .24, FEU, i, (1.1, 1.1, .7)); boule((x + q * .72 * math.cos(a), y + q * .72 * math.sin(a) - .08, .58), .13, t[i % 2], 5, 3)
            touffe(V((x, y, .55)), q * .36, FEU, k, (1, 1, 1.1)); [boule((x + .3 * q * math.cos(a), y + .3 * q * math.sin(a), .55 + .4 * q), .13, t[0], 5, 3) for a in (0, 2.1, 4.2)]


def toit_(l):
    """le jardin du niveau 10, calculé une fois : ce qui y pousse n'aura jamais à bouger"""
    if not hasattr(l, 'toit'): l.toit = _ouverture(l)[2]
    return l.toit
Lieu.toit_ = toit_


def cypres(h=3.6, seed=0):
    cyl((0, 0, 0), .09, .4, 'tronc', 6); loft([(.3, .16, .16, 0), (.8, .42, .42, 0), (h * .45, .46, .46, 0), (h * .8, .26, .26, 0), (h, .02, .02, 0)], 'pin2' if seed % 2 else 'pin', 8, False)
def boule_verte(h=2.2, seed=0): cyl((0, 0, 0), .07, h * .55, 'tronc', 6); touffe(V((0, 0, h * .74)), h * .3, FEU, seed, (1, 1, 1), .04)
def cristal(h=1.6, seed=0):
    for k in range(4): a = TAU * k / 4 + seed; d = .0 if k == 0 else .28; t = h * (1 if k == 0 else .45 + .1 * k); loft([(0, .16, .16, 0), (t * .7, .2, .2, 0), (t, .01, .01, 0)], ('turquoise', 'violet', 'cobalt', 'menthe')[(k + seed) % 4], 5, False, at=(d * math.cos(a), d * math.sin(a), 0))
cypres, boule_verte, cristal = module(cypres), module(boule_verte), module(cristal)


def espece(l, seed):
    e = l.st['essence'].split('/'); return e[seed % len(e)]


def arbre(l, x, y, z, h, seed):
    e = espece(l, seed); q = dict(at=(x, y, z), yaw=seed * 47 % 360)
    (cypres(h * 1.15, seed % 3, **q) if e == 'cypres' else sapin(h, seed % 4, **q) if e == 'sapin' else palmier(h * 1.1, seed % 3, **q) if e == 'palmier' else cactus(h * .8, seed % 3, **q) if e == 'cactus' else boule_verte(h * .85, seed % 3, **q) if e == 'boule' else cristal(h * .6, seed % 3, **q) if e == 'cristal' else feuillu(h, seed % 4, **q))


def bac(l, x, y, h, seed):
    """arbre en bac sur l'enrobé : le rebord et les fleurs dépassent du feuillage, vus de la caméra"""
    r = min(.76, .33 * h - .04)
    cyl((x, y, -.02), r, .44, 'calcaire3', 8, r); cyl((x, y, .30), r + .05, .12, 'creme', 8, r + .05); cyl((x, y, .36), r - .10, .08, 'terre2', 8, r - .10)
    for k in range(6): a = TAU * k / 6 + seed; boule((x + (r - .20) * math.cos(a), y + (r - .20) * math.sin(a), .50), .11, ('rose', 'citron', 'feuille')[k % 3], 6, 4)
    if espece(l, seed) == 'sapin': sapin(h * .78, seed % 4, at=(x, y, .42), yaw=seed * 47 % 360, nu=.30)
    else: arbre(l, x, y, .42, h * .78, seed)


def plantations(l):
    """arbres et massifs dans les vides, jamais devant une voiture garée ni sur un passage"""
    n = l.n; r = random.Random(l.st['graine']); fam = l.fam; riche = {'vegetalise': 1.15, 'terrasses': 1.15, 'etendu': 1.0, 'souterrain': 1.0, 'montagnard': .95, 'etages': .8, 'futuriste': .9, 'portuaire': 0, 'orbital': 0}[fam]; quota = int(riche * (3 + 2.1 * n)) + 5 * (fam == 'futuriste' and n > 7); menus = int(riche * (6 + 3.4 * n)); pris = [(l.rep[0], l.rep[1], l.rep[2])] + [(x, y, q + .3) for x, y, q in l.massifs]
    if not riche: return
    bacs = dalle_du_jeu(l)      # un arbre y pousse dans un bac, jamais à même l'enrobé
    if bacs: quota += 2
    cases = [(x + r.uniform(-.4, .4), y + r.uniform(-.4, .4), r.random(), r.randrange(99)) for x in np.arange(l.dix.w + .5, l.dix.e, 1.0) for y in np.arange(l.dix.s + .5, BORD - .3, 1.0)]; r.shuffle(cases)
    for x, y, t, g in cases:
        x, y = float(x), float(y); z = l.sol_en(x, y)
        h = 2.3 + 1.3 * t + .06 * n; e = espece(l, g); large = .63 * h if e == 'palmier' else 0      # portée des palmes, tronc penché compris
        marge = max(.95, large - .5)
        if z is None or not l.w + .95 < x < l.e - .95 or not l.s + .95 < y < BORD - .4: continue
        dur = min((l.C.lire(D, x, y) for q, D in l.haut), default=9) if fam != 'souterrain' else min(-l.C.lire(l.toit, x, y), 9)
        jeu_ = min(l.jeu(x, y, max(z, 0), 4), l.dix.jeu(x, y, max(z, 0), 4)); ecart = min((math.dist((x, y), q[:2]) - q[2] for q in pris), default=9)
        en_terre = dur > .15 if fam != 'souterrain' else l.C.lire(l.toit, x, y) < -.45
        if z > SOL + .1 or not en_terre: continue
        if quota > 0 and l.w + marge < x < l.e - marge and l.s + marge < y and jeu_ > (max(.62, .33 * h) if e == 'sapin' else max(.7, .36 * h, large)) and ecart > 1.15 and not l.cache(x, y, h * .9, .55) and not l.dix.cache(x, y, h * .8, .4): bac(l, x, y, h, g) if bacs else arbre(l, x, y, z, h, g); pris.append((x, y, .95)); quota -= 1 if e != 'palmier' else 3 if fam == 'souterrain' else 2
        elif bacs: continue
        elif menus > 0 and jeu_ > .32 and ecart > .42 and dur > .2 or menus > 0 and fam == 'souterrain' and jeu_ > .32 and ecart > .42:
            if t < .45: buisson(.34 + .2 * t, g % 3, ('rose', 'citron', 'ivoire', None)[g % 4], at=(x, y, z)); pris.append((x, y, .4))
            elif t < .85 or fam not in ('montagnard', 'terrasses'): herbes(g % 4, ('citron', 'rose', 'ivoire', None)[g % 4], at=(x, y, z), s=1.1); pris.append((x, y, .25))
            else: caillou(.22 + .3 * (t - .8), g % 3, at=(x, y, z)); pris.append((x, y, .35))
            menus -= 1


def lisiere(l):
    """ce qui borde le parking : le même contour, habillé selon la famille"""
    n, fam = l.n, l.fam
    if n < 3 or fam in ('souterrain', 'etages') and n < 4: return
    if fam == 'souterrain': return
    D = l.haut[0][1] if l.haut else l.base; r = random.Random(l.st['graine'] + 5); pas = {'etendu': .82, 'vegetalise': .86, 'terrasses': 1.0, 'montagnard': 1.5, 'portuaire': 2.4, 'futuriste': 1.5, 'orbital': 1.3, 'etages': .86}[fam]; dehors = {'portuaire': -.32, 'orbital': -.16, 'futuriste': .02}.get(fam, .34); part_ = min(1, .25 + .1 * n)
    for L in l.C.contours(D, dehors, .05):
        pts = []; reste = 0
        for a, b in zip(L, L[1:] + L[:1]):
            d = math.dist(a, b); t = reste
            while t < d: pts.append((a[0] + (b[0] - a[0]) * t / d, a[1] + (b[1] - a[1]) * t / d, (b[0] - a[0]) / d, (b[1] - a[1]) / d)); t += pas
            reste = t - d
        for i, (x, y, ux, uy) in enumerate(pts):
            if y > 4.9 or l.jeu(x, y, 0, 1) < .3 or l.C.lire(l.pente(.35), x, y) < 0 or not l.w + .3 < x < l.e - .3 or not l.s + .3 < y: continue
            if math.dist((x, y), l.rep[:2]) < l.rep[2] + .2 or any(z > SOL and l.C.lire(q, x, y) < .15 for z, q in l.haut[1:]): continue
            z = l.haut[0][0] if dehors < 0 else 0.; cap = math.degrees(math.atan2(uy, ux))
            if fam in ('etendu', 'vegetalise', 'etages'):
                if (i // 7) % 10 >= part_ * 10: continue
                touffe(V((x, y, z + .2)), .42, FEU, i % 9, (1, 1, .74), .08); i % 3 == 0 and boule((x + .06, y - .2, z + .42), .06, ('rose', 'citron', 'ivoire')[i // 3 % 3], 5, 3)
            elif fam == 'terrasses': box((x, y, z + .17), (.96, .26, .36), ('calcaire2', 'calcaire3', 'sable')[i % 3], rot=(0, 0, cap), b=.03, detail=0)
            elif fam == 'montagnard':
                if n < 5: tube([(x - ux * .6, y - uy * .6, z + .13), (x + ux * .6, y + uy * .6, z + .13)], .13, 'tronc', 7)
                else: box((x, y, z + .4), (.1, .1, .8), 'bois', b=0, detail=0); box((x, y, z + .5), (1.52, .07, .14), 'clair', rot=(0, 0, cap), b=0, detail=0); i % 2 == 0 and box((x, y, z + .86), (.14, .14, .16), 'jaune', b=0, detail=0)
            elif fam == 'portuaire': cyl((x, y, z), .11, .3, 'anthracite', 7); cyl((x, y, z + .3), .17, .07, 'anthracite', 7)
            elif fam == 'futuriste': box((x, y, z + .1), (.8, .14, .1), 'turquoise' if i % 2 else 'ivoire', rot=(0, 0, cap), b=0, detail=0)
            else: box((x, y, z + .07), (1.06, .14, .16), ('turquoise', 'ivoire', 'orange', 'ivoire')[i % 4], rot=(0, 0, cap), b=0, detail=0)


# ------------------------------------------------------------------ pièces maîtresses, une par configuration
def repere(l):
    x, y, r = l.rep; n = l.n; f = REPERES.get(l.P.ref) or REPERES[l.fam]; z = l.sol_en(x, y)
    if n < 3: return
    if z is None: z = SOL if l.fam in ('portuaire', 'orbital') else 0.
    if l.fam in ('portuaire', 'orbital') and l.sol_en(x, y) is None:
        with part('Sol îlot'):
            q = min(r - .05, 2.0); prisme(cercle(x, y, q, 14), -1.3 if l.fam == 'portuaire' else -.3, SOL, FLANCS[l.fam], l.m[0], b=.03)
            # passerelle de service vers le quai le plus proche
            for d in np.arange(q, 9, .3):
                hit = next(((math.cos(a), math.sin(a)) for a in np.arange(0, TAU, TAU / 12) if (lambda s_: s_ is not None)(l.sol_en(x + math.cos(a) * d, y + math.sin(a) * d))), None)
                if hit: poutre((x + hit[0] * (q - .2), y + hit[1] * (q - .2), SOL - .03), (x + hit[0] * (d + .1), y + hit[1] * (d + .1), SOL - .03), .9, .08, l.m[4], 0); break
        r = min(r, 2.0)
    with part('Pièce maîtresse'): f(l, x, y, z, min(r, 2.3), n)


def socle(x, y, r, z, m='calcaire2', h=.16, d='calcaire3'): prisme(cercle(x, y, r, 16), z - .1, z + h, m, d, b=.03)


def r_kiosque(l, x, y, z, r, n):
    """place du mail : arbre, puis kiosque et mât lumineux"""
    socle(x, y, r * .92, z); z += .16
    if n < 5: feuillu(3.0, 1, at=(x, y, z)); return
    q = r * .74; h = 2.3
    for k in range(6): a = TAU * k / 6 + .5; cyl((x + q * math.cos(a), y + q * math.sin(a), z), .07, h, 'ivoire', 6)
    chapiteau(x, y, q + .3, z + h, .9 + .05 * n, l.a, 'creme', 12)
    if n >= 9: cyl((x, y, z + h + 1.2), .06, 1.5 + .4 * (n - 9), 'argent', 6); boule((x, y, z + h + 2.8 + .4 * (n - 9)), .2, 'lueur', 8, 6)
    if n == 10: [guirlande((x + (q + .2) * math.cos(a), y + (q + .2) * math.sin(a), z + h), (x, y, z + h + 2.6), .1, 7) for a in (.5, 1.55, 2.6, 3.65, 4.7, 5.7)]


def r_pavillon(l, x, y, z, r, n):
    """pavillon d'accueil bas, qui prend un étage puis un belvédère"""
    q = r * .72; m = {'bois': 'bois', 'pierre': 'calcaire2', 'brique': 'ocre4'}.get(l.st['matiere'], 'ivoire'); h = 1.7
    bloc(x - q - .15, x + q + .15, y - q - .15, y + q + .15, z - .05, z + .12, 'beton2'); bloc(x - q, x + q, y - q, y + q, z + .12, z + h, m, b=.03); bloc(x - q * .8, x + q * .8, y - q - .03, y - q + .04, z + .55, z + 1.35, 'chaud', b=0); bloc(x - q - .25, x + q + .25, y - q - .25, y + q + .25, z + h, z + h + .15, l.a, b=.03)
    if n >= 6: box((x, y - q - .1, z + h + .38), (min(1.6, 2 * q), .08, .36), 'nuit', b=.02, detail=0); texte('INFOS', (x, y - q - .15, z + h + .38), .3)
    if n >= 9: bloc(x - q * .7, x + q * .7, y - q * .7, y + q * .7, z + h + .15, z + 2 * h, 'vitre2', b=.02); [box((x + a * q * .7, y + b * q * .7, z + 1.5 * h + .07), (.1, .1, h - .1), 'ivoire', b=0, detail=0) for a in (-1, 1) for b in (-1, 1)]; bloc(x - q * .85, x + q * .85, y - q * .85, y + q * .85, z + 2 * h, z + 2 * h + .14, l.b, b=.03)
    if n == 10: cyl((x, y, z + 2 * h + .1), .06, 1.4, 'argent', 6); fanion(x, y, z + 2 * h + 1.4, l.c)


def r_piton(l, x, y, z, r, n):
    """le rocher que contourne la route ; un refuge puis une croix à son sommet"""
    h = 2.2 + .42 * n; rocher((x, y, z - .1), r * 1.0, r * .95, h, ('roche', 'calcaire4', 'calcaire2', 'calcaire3'), 3, 11); rocher((x - r * .35, y - r * .5, z - .1), r * .6, r * .5, h * .55, ('calcaire4', 'roche', 'calcaire2', 'calcaire3'), 5, 9); rocher((x + r * .5, y - r * .25, z - .1), r * .5, r * .5, h * .42, ('roche', 'calcaire2', 'calcaire4', 'calcaire3'), 8, 8)
    if l.neige or n > 5: rocher((x, y, z + h * .66), r * .46, r * .44, h * .36, (NEIGE, 'ivoire', NEIGE, 'ivoire'), 3, 9)
    if n >= 5: refuge(l, x + r * .1, y - r * .72, z + h * .38, .62, n)
    if n >= 9: cyl((x, y, z + h * .95), .05, 1.2, 'or_', 6); box((x, y, z + h * .95 + .85), (.62, .07, .07), 'or_', b=0, detail=0)


def refuge(l, x, y, z, q, n):
    bloc(x - q, x + q, y - q * .8, y + q * .8, z - .5, z + q * 1.2, 'bois', b=.02); [box((x, y - q * .82, z + .12 + k * .22), (2 * q, .03, .05), 'sombre', b=0, detail=0) for k in range(int(q * 1.2 / .22))]; bloc(x - q * .55, x - q * .1, y - q * .86, y - q * .8, z + q * .35, z + q * .85, 'chaud', b=0); bloc(x + q * .2, x + q * .6, y - q * .86, y - q * .8, z, z + q * .9, l.a, b=0)
    toit_deux(x - q, x + q, y - q * .8, y + q * .8, z + q * 1.2, q * .85, NEIGE if l.neige else l.a, 'clair', deb=.2)


def r_refuge(l, x, y, z, r, n):
    socle(x, y, r * .95, z, 'roche', .14, 'gravier2'); q = r * .62; refuge(l, x, y, z + .14, q, n); h = z + .14 + q * 2.05
    if n >= 9: bloc(x - .34, x + .34, y - .1, y + .58, h - .5, h + 1.3, 'calcaire3', b=.02); bloc(x - .2, x + .2, y - .13, y - .09, h + .5, h + 1.1, 'nuit', b=0); boule((x, y - .1, h + .72), .13, 'or_', 8, 5); loft([(0, .5, .5, 0), (1.3, .02, .02, 0)], 'sombre', 4, False, at=(x, y + .24, h + 1.3), rot=(0, 0, 45))
    if n >= 7: tube([(x + q * .8, y + q * .5, h - .6), (x + q * .8, y + q * .5, h + .5)], .14, 'calcaire4', 6)


def r_fontaine(l, x, y, z, r, n):
    """bassin rond, puis vasques étagées et colonnes"""
    q = r * .8; prisme(cercle(x, y, q, 18), z - .1, z + .42, 'calcaire2', 'calcaire3', b=.04); P = cercle(x, y, q - .2, 18); emit([(a, b, z + .435) for a, b in P], [tuple(range(18))], 'eau', sens=(0, 0, 1), uv=[(a * .3, b * .3) for a, b in P], detail=0)
    if n >= 5: cyl((x, y, z + .3), .16, .8, 'calcaire3', 9); cyl((x, y, z + 1.05), .2, .16, 'calcaire2', 12, q * .52); cyl((x, y, z + 1.2), q * .46, .03, 'eau2', 12)
    if n >= 8: cyl((x, y, z + 1.2), .1, .6, 'calcaire3', 8); cyl((x, y, z + 1.75), .12, .12, 'calcaire2', 10, q * .28); boule((x, y, z + 2.0), .16, 'or_', 8, 6)
    if n >= 9:
        for k in range(6 if n == 10 else 4): a = TAU * k / (6 if n == 10 else 4) + .4; b, c = x + (r * .97) * math.cos(a), y + (r * .97) * math.sin(a); cyl((b, c, z), .13, 2.4, 'calcaire3', 9); box((b, c, z + 2.46), (.38, .38, .12), 'calcaire2', b=0, detail=0); n == 10 and boule((b, c, z + 2.68), .17, l.c, 7, 5)


def r_belvedere(l, x, y, z, r, n):
    """treille ronde, coiffée d'un balcon au dernier niveau"""
    q = r * .8; socle(x, y, r * .95, z); z += .16; h = 2.2
    for k in range(6): a = TAU * k / 6; b, c = x + q * math.cos(a), y + q * math.sin(a); box((b, c, z + h / 2), (.16, .16, h), 'calcaire3', b=0, detail=0); d = TAU * (k + 1) / 6; poutre((b, c, z + h), (x + q * math.cos(d), y + q * math.sin(d), z + h), .14, .14, 'bois', 0)
    if n < 9:
        for k in range(8): a = TAU * k / 8 + .2; touffe(V((x + q * .75 * math.cos(a), y + q * .75 * math.sin(a), z + h + .15)), .36, FEU, k, (1.2, 1.2, .5)); boule((x + q * .8 * math.cos(a), y + q * .8 * math.sin(a), z + h + .36), .08, 'violet', 5, 3)
    else:
        prisme(cercle(x, y, r * .98, 16), z + h, z + h + .2, 'calcaire2', 'panneau', b=.03); L = [(x + r * .9 * math.cos(TAU * k / 10), y + r * .9 * math.sin(TAU * k / 10), z + h + .2) for k in range(11)]; garde(L, h=.6, m='bois', m2='clair', pas=1.2)
        parasol(l.a, r * .55, 2.0, at=(x, y, z + h + .2)); n == 10 and [tube([L[k], (L[k][0], L[k][1], z + h + 2.3)], .04, 'bois', 5) for k in range(0, 10, 2)]; n == 10 and [guirlande((*L[k][:2], z + h + 2.3), (*L[(k + 2) % 10][:2], z + h + 2.3), .2, 5, True) for k in range(0, 10, 2)]


def r_phare(l, x, y, z, r, n):
    """capitainerie, puis phare rayé"""
    q = min(r, 1.7) * .62; bloc(x - q, x + q, y - q * .7, y + q * .7, z, z + 1.5, 'ivoire', b=.03); bloc(x - q * .7, x + q * .7, y - q * .74, y - q * .7, z + .6, z + 1.2, 'chaud', b=0); bloc(x - q - .15, x + q + .15, y - q * .7 - .15, y + q * .7 + .15, z + 1.5, z + 1.64, l.a, b=.02)
    if n < 6: return
    h = 1.3 + .62 * (n - 5); k = 5
    for i in range(k): a, b = i / k, (i + 1) / k; cyl((x, y, z + 1.6 + h * a), q * (.62 - .16 * a), h / k + .005, l.a if i % 2 else 'ivoire', 12, q * (.62 - .16 * b))
    t = z + 1.6 + h; cyl((x, y, t), q * .68, .1, 'anthracite', 12); cyl((x, y, t + .1), q * .34, .5, 'lueur', 10); cyl((x, y, t + .6), q * .48, .38, l.a, 10, .03)
    if n == 10: [guirlande((x, y, t + .7), (x + 1.7 * math.cos(a), y + 1.7 * math.sin(a), z + 1.7), .25, 8, True) for a in (.3, 2.4, 3.9, 5.5)]


def r_grue(l, x, y, z, r, n):
    """grue de quai jaune, plus haute à chaque étape"""
    h = 1.7 + .3 * n; q = .55; [poutre((x + a * q, y + b * q, z), (x + a * .28, y + b * .28, z + h), .12, .12, 'jaune', 0) for a in (-1, 1) for b in (-1, 1)]; [box((x, y, z + h * t), (1.1 - .5 * t, 1.1 - .5 * t, .08), 'jaune', b=0, detail=0) for t in (.35, .7)]
    bloc(x - .42, x + .42, y - .42, y + .42, z + h, z + h + .7, 'ivoire', b=.03); bloc(x - .43, x + .1, y - .45, y - .4, z + h + .25, z + h + .6, 'vitre', b=0); t = (x + 1.2 + .2 * n, y - .3, z + h + 1.3 + .12 * n); poutre((x, y, z + h + .55), t, .2, .22, 'jaune', 0); poutre((x - .9, y + .2, z + h + .5), (x, y, z + h + .55), .3, .34, 'anthracite', 0); tube([(x, y, z + h + 1.3), t], .025, 'anthracite', 4); tube([(x, y, z + h + .6), (x, y, z + h + 1.3)], .06, 'jaune', 5)
    if n >= 8: tube([t, (t[0], t[1], z + 2.5)], .03, 'anthracite', 4); box((t[0], t[1], z + 2.2), (.9, .5, .5), l.a, b=.02, detail=0)
    if n == 10: [guirlande((x, y, z + h + 1.3), t, .15, 9, True)]


def r_dome(l, x, y, z, r, n):
    """verrière en coque, puis flèche lumineuse"""
    q = r * .86; socle(x, y, r * .95, z, 'ivoire', .14, 'calcaire3'); z += .14
    if n < 5: [tube(crv([(x + q * math.cos(a), y + q * math.sin(a), z), (x + q * .8 * math.cos(a), y + q * .8 * math.sin(a), z + .9), (x, y, z + 1.3)], 6), .06, 'ivoire', 5) for a in np.arange(0, TAU, TAU / 5)]; boule((x, y, z + .5), .34, 'turquoise', 10, 7); return
    boule((x, y, z), q, 'vitre2', 16, 9, (1, 1, .8 if n < 9 else 1.0), True); [tube([(x + (q + .03) * math.cos(a) * math.cos(t), y + (q + .03) * math.sin(a) * math.cos(t), z + (q + .03) * (.8 if n < 9 else 1.) * math.sin(t)) for t in np.arange(0, 1.58, .26)], .05, 'ivoire', 5) for a in np.arange(0, TAU, TAU / 8)]
    t = z + q * (.8 if n < 9 else 1.)
    if n >= 8: cyl((x, y, t - .05), .3, .16, 'ivoire', 10)
    if n >= 9: cyl((x, y, t), .15, 1.2 + 1.3 * (n - 9), 'ivoire', 8, .04); [cyl((x, y, t + .4 + .5 * k), .3 - .05 * k, .05, 'turquoise', 10) for k in range(2 + 2 * (n - 9))]; boule((x, y, t + 1.3 + 1.3 * (n - 9)), .14, 'lueur', 8, 6)


def r_fleche(l, x, y, z, r, n):
    """trois lames blanches qui se rejoignent"""
    h = 1.2 + .52 * n; socle(x, y, r * .8, z, 'ivoire', .14, 'vitre2')
    for k in range(3): a = TAU * k / 3 + .5; tube(crv([(x + r * .7 * math.cos(a), y + r * .7 * math.sin(a), z), (x + r * .55 * math.cos(a), y + r * .55 * math.sin(a), z + h * .4), (x + .05 * math.cos(a), y + .05 * math.sin(a), z + h)], 8), [.2, .19, .17, .15, .13, .11, .08, .05, .03][:9], 'ivoire', 6)
    for k in range(1 + n // 3): t = .25 + .16 * k; cyl((x, y, z + h * t), r * (.52 - .3 * t), .07, 'turquoise', 12)
    boule((x, y, z + h * .2), .3, l.a, 10, 7); n >= 9 and boule((x, y, z + h + .1), .2, 'lueur', 8, 6)


def r_antenne(l, x, y, z, r, n):
    """tour de contrôle orbitale : cabine, réservoirs, parabole"""
    cyl((x, y, z), .5, .3, 'argent', 10); cyl((x, y, z), .26, 1.4 + .16 * n, 'ivoire', 10); t = z + 1.4 + .16 * n; cyl((x, y, t), .34, .24, 'ivoire', 12, .8); cyl((x, y, t + .24), .8, .5, 'vitre', 12); cyl((x, y, t + .74), .86, .16, l.a, 12, .5)
    if n >= 8: [boule((x + .95 * math.cos(a), y + .95 * math.sin(a), z + .55), .42, ('orange', 'ivoire')[k % 2], 10, 7) for k, a in enumerate((.6, 2.2, 3.8, 5.4))] if r > 1.3 else [boule((x + c * .6, y + .2, z + .4), .3, 'orange', 9, 6) for c in (-1, 1)]
    if n >= 9: cyl((x, y, t + .9), .06, .6, 'argent', 6); loft([(0, .08, .08, 0), (.12, .5, .5, 0), (.3, .8, .8, 0)], 'ivoire', 14, True, at=(x, y, t + 1.45), rot=(38, 0, 25)); boule((x + .12, y - .35, t + 1.95), .1, 'orange', 7, 5)


def r_grand_arbre(l, x, y, z, r, n):
    """l'arbre de la clairière : il pousse, puis porte une passerelle"""
    h = 2.6 + .42 * n; socle(x, y, r * .92, z, 'clair', .2, 'gazon2'); z += .2; tube(crv([(x, y, z - .1), (x + .1, y, z + h * .4), (x - .05, y + .1, z + h * .8)], 6), [.34, .28, .24, .2, .17, .13, .1], 'tronc', 8)
    for k in range(5 + n // 2): a = TAU * k / 5 + .4 * (k // 5); d = r * (.62 if k < 5 else .3); touffe(V((x + d * math.cos(a), y + d * math.sin(a), z + h * (.72 if k < 5 else .95))), r * .46, FEU, k, (1, 1, .8))
    if n >= 7: P = cercle(x, y, r * .55, 10); prisme(P, z + h * .38, z + h * .38 + .1, 'clair', 'bois', b=0); garde([(a, b, z + h * .38 + .1) for a, b in P + P[:1]], h=.45, m='bois', m2='corde', pas=1.0)
    if n >= 9: [guirlande((x + r * .8 * math.cos(a), y + r * .8 * math.sin(a), z + h * .62), (x + r * .8 * math.cos(a + 1.25), y + r * .8 * math.sin(a + 1.25), z + h * .62), .25, 5) for a in np.arange(0, TAU, 1.25)]


def r_serre(l, x, y, z, r, n):
    """serre d'accueil : une nef de verre qui se remplit de plantes"""
    q = r * .7; h = 1.2; bloc(x - q, x + q, y - q * .85, y + q * .85, z - .05, z + .3, 'calcaire2'); [touffe(V((x + q * a, y + q * b, z + .65)), .36, FEU, k, (1, 1, 1.1)) for k, (a, b) in enumerate(((-.55, .2), (0, -.25), (.5, .25)))]
    if n < 5: return
    A = [(-q * math.cos(math.pi * i / 8), h + q * .8 * math.sin(math.pi * i / 8)) for i in range(9)]; A = [(-q, .3)] + A + [(q, .3)]
    for yy in np.linspace(y - q * .85, y + q * .85, 3 + (n > 7) * 2): tube([(x + a, yy, z + b) for a, b in A], .045, 'ivoire', 5)
    for i in range(0, len(A), 2): poutre((x + A[i][0], y - q * .85, z + A[i][1]), (x + A[i][0], y + q * .85, z + A[i][1]), .06, .06, 'ivoire', 0)
    for (a, b), (c, d) in zip(A, A[1:]): emit([(x + a, y - q * .84, z + b), (x + c, y - q * .84, z + d), (x + c, y + q * .84, z + d), (x + a, y + q * .84, z + b)], [(0, 1, 2, 3)], 'verre', sens=(a + c, 0, b + d - 1), detail=0)
    if n >= 9: cyl((x, y, z + h + q * .8), .22, .5, 'ivoire', 8); cyl((x, y, z + h + q * .8 + .5), .34, .3, l.a, 8, .04); n == 10 and fanion(x, y, z + h + q * .8 + .7, l.c)


def r_jardin(l, x, y, z, r, n):
    """puits de lumière du jardin : une pyramide de verre au-dessus du parking"""
    q = r * .62; bloc(x - q - .15, x + q + .15, y - q - .15, y + q + .15, z - .05, z + .22, 'calcaire3'); h = .5 + .17 * n
    if n < 6: touffe(V((x, y, z + .5)), q * .8, FEU, 3, (1, 1, .7)); return
    P = [(x - q, y - q), (x + q, y - q), (x + q, y + q), (x - q, y + q)]; [emit([(*a, z + .22), (*b, z + .22), (x, y, z + .22 + h)], [(0, 1, 2)], 'vitre2', sens=(a[0] + b[0] - 2 * x, a[1] + b[1] - 2 * y, .5), detail=0) for a, b in zip(P, P[1:] + P[:1])]; [poutre((*a, z + .22), (x, y, z + .24 + h), .08, .08, 'ivoire', 0) for a in P]; [poutre(V((*a, z + .22)).lerp(V((x, y, z + .22 + h)), t), V((*b, z + .22)).lerp(V((x, y, z + .22 + h)), t), .05, .05, 'ivoire', 0) for a, b in zip(P, P[1:] + P[:1]) for t in (.35, .68)]
    if n >= 9: boule((x, y, z + .34 + h), .14, 'or_', 8, 6)


REPERES = {
    'etendu': r_kiosque, 'etendu/epis': r_fontaine, 'etendu/quartiers': r_pavillon, 'souterrain': r_jardin, 'souterrain/patio': r_grand_arbre, 'souterrain/faille': r_pavillon,
    'etages': r_kiosque, 'etages/gradins': r_pavillon, 'etages/colisee': r_fontaine, 'terrasses': r_fontaine, 'terrasses/amphitheatre': r_belvedere, 'terrasses/espalier': r_belvedere,
    'montagnard': r_refuge, 'montagnard/piton': r_piton, 'portuaire': r_phare, 'portuaire/jetees': r_grue, 'futuriste': r_dome, 'futuriste/delta': r_fleche, 'futuriste/alveoles': r_fleche,
    'orbital': r_antenne, 'orbital/etoile': r_fleche, 'vegetalise': r_serre, 'vegetalise/clairieres': r_grand_arbre, 'vegetalise/canopee': r_serre,
}


# ------------------------------------------------------------------ détails propres aux familles de l'eau et de l'espace
def voilier(l, x, y, z, cap, t, k):
    u = V((math.sin(R(cap)), math.cos(R(cap)), 0)); v = V((u.y, -u.x, 0)); o = V((x, y, z)); m = (l.a, 'ivoire', l.b, 'bleu')[k % 4]
    P = [(-.9, .30), (.1, .40), (.75, .22), (1.15, 0), (.75, -.22), (.1, -.40), (-.9, -.30)]; A = [o + u * a * t + v * b * t + V((0, 0, .32)) for a, b in P]; B = [o + u * a * t * .9 + v * b * t * .7 - V((0, 0, .1)) for a, b in P]; c = len(P)
    with part('Voilier'):
        emit(B + A, [(i, (i + 1) % c, c + (i + 1) % c, c + i) for i in range(c)], m, detail=0); emit(A, [tuple(range(c))], 'clair', sens=(0, 0, 1), detail=0); h = 2.4 * t; tube([o + V((0, 0, .3)), o + V((0, 0, .3 + h))], .035, 'ivoire', 5)
        for e, f, mm in ((-.85, -.05, 'creme'), (.95, .05, m if m != 'ivoire' else l.c)): q = [o + u * f * t + V((0, 0, .55)), o + u * e * t + V((0, 0, .6)), o + V((0, 0, .2 + h))]; emit(q + q[::-1], [(0, 1, 2), (3, 4, 5)], mm, sens=None, detail=0)


def sur_l_eau(l):
    if l.n < 4: return
    w, e, s_, nord = l.fosse_; r = random.Random(l.st['graine']); k = 0; faits = []
    for x, y in sorted(((float(x), float(y)) for x in np.arange(w + 2.6, e - 2.5, .8) for y in np.arange(s_ + 2, nord - 2.4, .8)), key=lambda p: (p[0] * 7.3 + p[1] * 3.1) % 5):
        if len(faits) >= max(4, l.n - 1 + 2 * (l.n > 7)): break                      # pontons flottants, amarrés loin des quais du niveau 10
        if any(min((l.C.lire(D, x + i, y + j) for _, D in l.dix_haut), default=9) < .5 for i in (-1.5, 0, 1.5) for j in (-.9, .9)) or math.dist((x, y), l.rep[:2]) < l.rep[2] + 1.9 or any(math.dist((x, y), q) < 4 for q in faits) or l.cache(x, y, .6, 1.4): continue
        faits.append((x, y))
        with part('Ponton'):
            box((x, y, l.eau + .16), (2.9, .8, .2), 'clair', b=.02, detail=0); [box((x + i * .36, y, l.eau + .27), (.05, .78, .02), 'bois', b=0, detail=0) for i in range(-3, 4)]; [cyl((x + c * 1.35, y + .3, l.eau - .1), .08, .75, 'sombre', 6) for c in (-1, 1)]
            for i, c in enumerate((-.75, .75) if l.n > 5 else (-.1,)): boule((x + c, y - .68, l.eau + .08), .3, (l.a, 'jaune', l.b)[(i + len(faits)) % 3], 8, 4, (1.9, .75, .55)); boule((x + c, y - .68, l.eau + .2), .18, 'anthracite', 7, 4, (1.5, .7, .5))
    for _ in range(500):
        if k >= max(6, 2 * l.n - 3): break
        x, y = r.uniform(w + 1.6, e - 1.6), r.uniform(s_ + 1.4, nord - 2)
        if min((l.C.lire(D, x, y) for _, D in l.dix_haut), default=9) < 1.25 or math.dist((x, y), l.rep[:2]) < l.rep[2] + 1.7 or any(math.dist((x, y), q) < 3 for q in faits) or l.cache(x, y, 1.6, .4): continue
        faits.append((x, y)); voilier(l, x, y, l.eau - .02, r.choice((60, 95, 250, 280)), r.uniform(.75, 1.0), k); k += 1
    if l.n >= 5:
        with part('Bouées'):
            for x, y in [(r.uniform(w + 1, e - 1), r.uniform(s_ + 1, nord - 2)) for _ in range(12)]:
                if min((l.C.lire(D, x, y) for _, D in l.haut), default=9) > .7: boule((x, y, l.eau + .08), .16, ('rouge', 'jaune')[int(x) % 2], 7, 5)


def ailes(l):
    """panneaux solaires des docks, déployés hors des voies"""
    if l.n < 4: return
    k = 0; faits = []
    for x in np.arange(l.w + 1.4, l.e - 1.3, .7):
        for y in np.arange(l.s + 1.2, 2.5, .7):
            if k >= 3 * l.n - 10: return
            q = l.dix.jeu(x, y, 0, 3)
            if q < 1.35 or math.dist((x, y), l.rep[:2]) < l.rep[2] + 1.5 or any(math.dist((x, y), f) < 5 for f in faits) or l.sol_en(x, y) is not None: continue
            faits.append((x, y)); k += 1
            with part('Aile solaire'):
                cyl((x, y, 0), .22, .5, 'orange', 8)
                for c in (-1, 1): box((x, y + c * .62, .62), (1.7, 1.1, .08), 'ivoire', b=.02, detail=0); [box((x + d * .55, y + c * .62, .67), (.5, 1.0, .03), 'cobalt' if d else 'bleu', b=0, detail=0) for d in (-1, 0, 1)]


def fronton(l):
    """arches au-dessus de la rampe d'accès : la perspective d'entrée s'enrichit aux derniers niveaux"""
    if l.n < 8 or l.fam in ('souterrain', 'etages'): return
    k = 0
    for a, b, w, v in l.lanes:
        if not v.double or abs(a[0] - AXE) > .1 or abs(b[0] - AXE) > .1: continue
        y0, y1 = max(a[1], b[1]), min(a[1], b[1])
        for y in np.arange(min(y0, 1.6) - 1, y1 + .5, -.35):
            z = a[2]; q = [(AXE + c * 2.4, y) for c in (-1, 1)]
            if any(l.jeu(*p, z, z + 2.6) < .13 or l.sol_en(*p) is None for p in q) or k >= l.n - 7 or any(abs(y - f) < 5 for f in l.larg.get('arches', [])): continue
            l.larg.setdefault('arches', []).append(y); k += 1; h = 2.75; m = 'ivoire' if l.fam in ('futuriste', 'orbital') else 'clair' if l.st['matiere'] == 'bois' else l.a
            with part('Arche'): A = [(AXE + 2.4 * math.cos(math.pi * i / 10), y, z + (h + .5) * math.sin(math.pi * i / 10) ** .45) for i in range(11)]; tube(A, .11, m, 6); l.fam in ('vegetalise', 'terrasses', 'etendu') and [touffe(V(A[i]) + V((0, 0, .1)), .3, FEU, i, (1.2, .8, .7)) for i in range(2, 9)]


# ------------------------------------------------------------------ assemblage et contrôle
def niveau(P, n):
    l = Lieu(P, n); l.neige = s.C.get('herbe') == 'neige'
    structure(l)
    if l.fam == 'portuaire': l.dix_haut = l.haut if n == 10 else [(z, np.maximum(_porter(l, l.dix, z), -99)) for z in l.dix.paliers]
    marquage(l); bornes(l); portail(l); repere(l); couvertures(l); lampes(l); lisiere(l); parterres(l); plantations(l); fronton(l)
    if l.fam == 'portuaire': sur_l_eau(l)
    if l.fam == 'orbital': ailes(l)
    gardien(l); return l


def _porter(l, dix, z):
    """les quais du niveau 10, relus sur la grille du niveau courant"""
    c = l.C; l2 = Lieu.__new__(Lieu); l2.C, l2.lanes, l2.N, l2.pas, l2.marches = c, dix.lanes, dix.N, dix.pas, dix.marches; return l2.champ(z, .34)


def gardien(l):
    """un employé près de l'entrée, jamais sur un passage"""
    for x, y in ((-7.2, 3.6), (-1.2, 3.8), (.6, 3.9), (-7.4, 2.2), (6.0, 4.4), (-1.4, 2.4), (1.6, 4.6)):
        z = l.sol_en(x, y)
        if z is not None and l.jeu(x, y, z, z + 1.7) > .25 and math.dist((x, y), l.rep[:2]) > l.rep[2] + .3: anc('employe', (x, y, max(z, .0)), 180); return


PASSE_PIETON = ('Ascenseur', 'Sol', 'Escalier')


def verifier(P, n, B, qui):
    """rayons le long de chaque trajet, dans le modèle fini : rien n'est traversé, et il y a toujours du sol dessous"""
    N = P.niveau(n); vus = {}; vide = {}
    def rayon(a, b, qp):
        a, b = V(a), V(b); u = b - a
        if u.length < .02: return
        h = B.ray_cast(a, u.normalized(), u.length)
        if h[0]:
            nom = qui[h[2]].split('.')[0]
            if qp == 'piéton' and nom.startswith('Ascenseur') and not any(math.dist(a[:2], c) < 1.3 for c in cages): pass
            elif qp == 'piéton' and any(nom.startswith(c) for c in PASSE_PIETON) or qp != 'piéton' and (nom.startswith('Sol') or nom == 'Rampe') and h[1].z > .7: return
            vus.setdefault((qp, nom), (round(h[0].x, 1), round(h[0].y, 1), round(h[0].z, 1)))
    def appui(x, y, z, qp):
        if y > BORD - .3: return                     # la rue appartient au monde du jeu
        h = B.ray_cast(V((x, y, z + .45)), V((0, 0, -1)), 1.0)
        if not h[0] or abs(h[0].z - z) > (.16 if qp != 'piéton' else .30): vide.setdefault(qp, (round(x, 1), round(y, 1), round(z, 1), round(h[0].z - z, 2) if h[0] else 'rien'))
    fait = set()
    for p in N.places:
        va, recule, dep, pied = N.trajets[p.id]
        for nom, L in (('arrivée', va), ('recul', recule), ('départ', dep)):
            pas = BASE.conduite(L, .4)
            for k, (x, y, z, ux, uy) in enumerate(pas):
                c = (round(x * 4), round(y * 4), round(z * 4), round(ux * 4), round(uy * 4))
                if c in fait: continue
                fait.add(c); a, b = pas[max(0, k - 3)], pas[min(len(pas) - 1, k + 3)]; m = math.hypot(b[0] - a[0], b[1] - a[1]); pente = (b[2] - a[2]) / m if m > .1 else 0; z = (a[2] + b[2]) / 2; appui(x, y, z, nom)
                for d in (-1.42, -.7, 0, .7, 1.42):          # en travers : un poteau fin passe entre deux rayons en long
                    for h in (.40, .62, .84): rayon((x + ux * d + uy * .72, y + uy * d - ux * .72, z + h + pente * d), (x + ux * d - uy * .72, y + uy * d + ux * .72, z + h + pente * d), nom)
                for w in (-.72, 0, .72):
                    for h in (.32, .85, 1.38 if abs(w) < .5 else .85): d = 1.44 if h < 1 else .75; rayon((x - ux * d + uy * w, y - uy * d - ux * w, z + h - pente * d), (x + ux * d + uy * w, y + uy * d - ux * w, z + h + pente * d), nom)
        cages = [p_[:2] for p_, q_ in zip(pied, pied[1:]) if math.dist(p_[:2], q_[:2]) < .05 and abs(p_[2] - q_[2]) > .5]
        pas = BASE.pas_a_pas(pied, .35)
        for a, b in zip(pas, pas[1:]):
            c = (round(a[0] * 6), round(a[1] * 6), round(a[2] * 6), round(a[3] * 3), round(a[4] * 3))
            if c in fait: continue
            fait.add(c)
            if math.dist(a[:2], b[:2]) < .02: continue
            appui(a[0], a[1], a[2], 'piéton')
            if abs(a[2] - b[2]) > .02: continue
            for w in (-.17, 0, .17) if math.dist(a[:2], pied[0][:2]) < 1.8 else (-.36, -.17, 0, .17, .36):
                for h in (.30, .95, 1.32): rayon((a[0] + a[4] * w, a[1] - a[3] * w, a[2] + h), (b[0] + a[4] * w, b[1] - a[3] * w, b[2] + h), 'piéton')
    return [f'{q} traverse « {nom} » en {p}' for (q, nom), p in vus.items()] + [f'{q} sans sol en {p}' for q, p in vide.items()]
