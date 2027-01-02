"""Le grand parking, commun à tous les jeux : dix niveaux, dix modèles, et chaque trajet tracé d'avance.

Repère du modèle : x vers l'est, y vers le nord (la route), z vers le haut ; origine au centre du parking.
Deux points ne bougent jamais d'un niveau à l'autre : l'accès des voitures et le passage des piétons.
Ce fichier ne contient que de la géométrie : `atelier/parking.py` modèle les mêmes places, le moteur suit les mêmes
trajets. Une voiture ne passe donc jamais dans un poteau, et un piéton jamais dans une voiture."""
import bisect
import math

ENTREE, SORTIE, PIETONS = -5.1, -3.1, 3.95          # abscisses de l'accès, de la sortie et du passage piéton
COLONNES = [round(-14.35 + 2.05 * i, 2) for i in range(15)]
RANG, HAUT_SUD, HAUT_NORD, ETAGE, SOL = 3.3, 3.4, 2.52, 2.15, 0.05
BORD = 5.7                                           # le modèle touche la route
LONG, LARGE = 2.96, 1.48                             # une voiture
RECUL = 1.5                                          # rayon d'une manœuvre
VOIE = 0.12                                          # on roule un peu à droite de l'axe
TOUR = (4.06, -3.6)                                  # ascenseur
FER = (-10.6, -0.2, 3.4)                             # rampe en fer à cheval : centre et rayon
H1, H2 = SOL + ETAGE, SOL + 2 * ETAGE

NIVEAUX = [      # (nom, rez-de-chaussée sud, nord, étage sud, nord, terrasse nord)
    ("Pré aux rondins", (4, 5, 6, 7)),
    ("Gravier et clôture en bois", (2, 3, 4, 5, 6, 7), (7, 8)),
    ("Enrobé et marquage", (1, 2, 3, 4, 5, 6, 7, 8), (2, 3, 7, 8)),
    ("Allée arborée", (0, 1, 2, 3, 5, 6, 7, 8), (1, 2, 3, 7, 8, 10)),
    ("Entrée gardée", (0, 1, 2, 3, 5, 6, 7, 8, 10, 11, 13, 14), (1, 2, 3, 7, 8, 10)),
    ("Bornes de recharge", (0, 1, 2, 3, 5, 6, 7, 8, 10, 11, 12, 13, 14), (1, 2, 3, 7, 8, 10, 11)),
    ("Ombrières solaires", (0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13, 14), (0, 1, 2, 3, 7, 8, 10, 11)),
    ("Premier étage en bois", (7, 8, 10, 11, 12, 13, 14), (0, 1, 2, 3, 7, 8, 10, 11, 12), (10, 11, 12), (7, 8, 9, 10, 11, 12)),
    ("Jardins suspendus", (5, 6, 7, 8, 10, 11, 12, 13, 14), (7, 8, 10, 11, 12, 13, 14), (7, 8, 10, 11, 12, 13, 14), (8, 9, 10, 11, 12, 13, 14)),
    ("Grandes terrasses", (5, 6, 7, 8, 10, 11, 12, 13, 14), (7, 8, 10, 11, 12, 13, 14), (7, 8, 11, 12, 13, 14), (10, 11, 12, 13, 14), (11, 12, 13, 14)),
]
SOLS = [(-9.8, 5.0), (-13.4, 5.35), (-15.45, 5.35), (-17.5, 9.75), (-17.5, 17.5), (-17.5, 17.5), (-17.5, 17.5), (-17.5, 17.5), (-10.9, 17.6), (-10.9, 17.6)]
OUEST = [-9.8, -13.6, -15.5, -17.6, -17.6, -17.6, -17.6, -17.6, -16.4, -16.4]      # tout ce que le modèle occupe, plantations comprises
EST = [5.6, 7.6, 7.6, 12.8, 17.6, 17.6, 17.6, 17.6, 17.8, 17.8]
# poteaux (x, côté nord, sol) : les piétons descendent de l'autre côté de leur voiture
POTEAUX = {6: [(x, False, SOL) for x in (5.125, 9.225, 15.375)], 7: [(x, False, SOL) for x in (-15.375, -11.275, -5.125, -1.025, 3.075, 5.125, 9.225, 15.375)],
           8: [(x, False, SOL) for x in (-1.7, 1.025, 7.175, 13.3)], 9: [(x, False, SOL) for x in (-5.125, -1.025, 7.175, 11.275, 17.35)]}
POTEAUX[10] = POTEAUX[9]


def ailes_orbitales(n):
    """Limites des docks, y compris les deux ailes techniques."""
    largeur = (2.6, 3.2, 4.0, 4.6, 5.2, 6.2, 7.3, 8.0, 9.5, 11.0)[n - 1]
    return OUEST[n - 1] - largeur, EST[n - 1] + largeur


def places(n):
    """[(identifiant, x, y, z, vers le nord)] ; l'identifiant d'une place reste le même d'un niveau à l'autre"""
    r = []
    for rang, colonnes in enumerate(NIVEAUX[n - 1][1:]):
        etage, nord = (0, 0, 1, 1, 2)[rang], rang in (1, 3, 4)
        z = SOL + ETAGE * etage
        for i in colonnes:
            r.append((etage * 100 + 50 * nord + i, COLONNES[i], (HAUT_NORD if nord else -HAUT_SUD) if etage else RANG if nord else -RANG, round(z, 2), nord))
    return r


def capacite(n):
    return len(places(n))


def ruban():
    """rampe des niveaux 9 et 10 : trois quarts de tour autour du jardin, puis le palier"""
    cx, cy, q = FER
    arc = [(cx - q * math.sin(math.pi * i / 14), cy + q * math.cos(math.pi * i / 14)) for i in range(15)] + [(cx + 1.35, cy - q), (cx + 2.7, cy - q), (cx + 4.0, cy - q)]
    l = [0]
    for a, b in zip(arc, arc[1:]):
        l.append(l[-1] + math.dist(a, b))
    return [(x, y, SOL + ETAGE * d / l[-1]) for (x, y), d in zip(arc, l)]


def _montee(n, z):
    """de l'entrée jusqu'à l'allée de l'étage, dans le sens de la montée"""
    if n == 8:
        return [(ENTREE, 1.2, SOL), (-7.2, 0.5, SOL), (-12.0, 0.5, SOL), (-14.9, 0.2, SOL), (-15.4, -2.0, SOL), (-13.8, -3.55, SOL), (-11.6, -3.55, SOL), (-1.9, -3.55, H1)]
    haut = [(ENTREE, 4.6, SOL), (-6.9, 3.2, SOL)] + ruban()[::2] + [ruban()[-1]]
    if z < H2 - 1:
        return haut
    return haut + [(-5.0, -3.4, H1), (-4.2, -1.8, H1), (-4.2, 2.62, H1), (-1.5, 2.62, H1), (4.95, 2.62, H2), (5.85, 2.3, H2)]


def _descente(n, z):
    """la même rampe dans l'autre sens, jusqu'à la sortie"""
    if n == 8:
        return [(-1.9, -3.55, H1), (-11.6, -3.55, SOL), (-13.8, -3.55, SOL), (-15.4, -2.0, SOL), (-14.9, 0.2, SOL), (-12.0, 0.5, SOL), (-4.4, 0.3, SOL), (SORTIE - 0.1, 1.4, SOL)]
    bas = [ruban()[-1]] + ruban()[::2][::-1] + [(-6.9, 3.2, SOL), (-4.9, 3.0, SOL), (-3.5, 3.6, SOL), (SORTIE - 0.1, 4.8, SOL)]
    if z < H2 - 1:
        return bas
    return [(6.1, 1.6, H2), (4.95, 2.5, H2), (-1.5, 2.62, H1), (-4.2, 2.62, H1), (-4.2, -1.8, H1), (-5.0, -3.4, H1)] + bas


def trajets(n, place):
    """(arrivée depuis l'entrée, marche arrière, départ jusqu'à la sortie, piéton jusqu'à la route)"""
    cle, x, y, z, nord = place
    d = 1 if nord else -1
    if z == SOL:
        if abs(x - ENTREE) < 2.2:
            va = [(ENTREE, BORD, z), (ENTREE, 1.5, z), (x, -1.0, z), (x, y, z)]
        else:
            s = 1 if x > ENTREE else -1
            va = [(ENTREE, BORD, z), (ENTREE, -VOIE * s, z), (x - s, -VOIE * s, z), (x, -VOIE * s + d, z), (x, y, z)]      # virage serré : la caisse évite les poteaux
        s = 1 if x > SORTIE + 0.8 else -1            # l'arrière part à l'opposé de la sortie
        recule = [(x, y, z), (x, VOIE * s, z), (x + s * RECUL, VOIE * s, z)]
        part = [recule[-1], (SORTIE, VOIE * s, z), (SORTIE, BORD, z)]
    else:
        axe = -0.44
        haut = _montee(n, z)
        a = haut[-1]
        if z > H1 + 1:                               # terrasse : la rampe arrive au nord de l'allée
            va = [(ENTREE, BORD, SOL)] + haut + [(6.35, axe, z), (x, axe, z), (x, y, z)]
        elif n == 8:
            pied = [(-0.6, -2.6, z), (0.3, axe, z)]
            if x < 0.5:
                pied = [(-0.4, -3.2, z), (x, -1.6, z)]
            va = [(ENTREE, BORD, SOL)] + haut + pied + [(x, axe, z)] * (x > 0.5) + [(x, y, z)]
        else:
            va = [(ENTREE, BORD, SOL)] + haut + [(-5.0, -3.4, z), (-3.4, axe, z), (x, axe, z), (x, y, z)]
        recule = [(x, y, z), (x, axe, z), (x + RECUL, axe, z)]
        bas = _descente(n, z)
        if z > H1 + 1:
            part = [recule[-1], (6.45, axe, z)] + bas
        elif n == 8:
            part = [recule[-1], (0.6, axe, z), (-0.7, -2.6, z)] + bas
        else:
            part = [recule[-1], (-3.0, axe, z), (-5.0, -3.4, z)] + bas
        part += [(SORTIE, BORD, SOL)]
    return va, recule, part, pieton(n, place)


def pieton(n, place):
    cle, x, y, z, nord = place
    d = 1 if nord else -1
    gene = [px for px, cote_nord, pz in POTEAUX.get(n, ()) if cote_nord == nord and abs(pz - z) < 1]
    cote = d if all(abs(x + d * 1.025 - g) > 0.4 for g in gene) else -d      # portière du conducteur, sauf si un poteau est là
    if n == 1 and cle == 4:
        cote = 1
    px = round(x + cote * 1.025, 3)
    if z == SOL:
        bord = 1.36 * d
        l = [(px, y - 0.55 * d, z), (px, bord, z), (PIETONS, bord, z)]
    else:
        bord = 0.62 if nord else -1.52
        l = [(px, y - 0.55 * d, z), (px, bord, z)]
        if z > H1 + 1:                               # passerelle entre la terrasse et la tour
            l += [(5.5, bord, z), (5.5, -3.45, z), (TOUR[0], -3.45, z)]
        else:
            l += [(TOUR[0], bord, z), (TOUR[0], TOUR[1], z)]
        l += [(l[-1][0], l[-1][1], SOL), (PIETONS, -2.4, SOL)]
    l += [(PIETONS, BORD, SOL)]
    return [p for k, p in enumerate(l) if k == 0 or math.dist(p, l[k - 1]) > 0.05]


# -------------------------------------------------------------------- contrôle, sans Blender
def arrondir(l, rayon):
    """même arrondi que le moteur (Core/Geometry.cs)"""
    r = [l[0]]
    for a, c, b in zip(l, l[1:], l[2:]):
        u, v = math.dist(a, c), math.dist(b, c)
        q = min(rayon, 0.45 * min(u, v))
        if q < 0.02:
            r.append(c)
            continue
        p0 = tuple(c[k] + (a[k] - c[k]) * q / u for k in range(3))
        p1 = tuple(c[k] + (b[k] - c[k]) * q / v for k in range(3))
        for i in range(6):
            t = i / 5
            r.append(tuple((p0[k] * (1 - t) + c[k] * t) * (1 - t) + (c[k] * (1 - t) + p1[k] * t) * t for k in range(3)))
    return r + [l[-1]]


def pas_a_pas(l, pas=0.2):
    """[(x, y, z, direction x, direction y)] tous les 20 cm"""
    r = []
    for a, b in zip(l, l[1:]):
        d = math.dist(a, b)
        h = math.hypot(b[0] - a[0], b[1] - a[1])
        if d < 1e-6:
            continue
        for k in range(max(1, math.ceil(d / pas))):
            t = k / max(1, math.ceil(d / pas))
            r.append((*(a[i] + (b[i] - a[i]) * t for i in range(3)), (b[0] - a[0]) / h if h > 1e-6 else 0, (b[1] - a[1]) / h if h > 1e-6 else 1))
    u = r[-1]
    return r + [(*l[-1], u[3], u[4])]


def conduite(l, pas=0.2):
    """la voiture telle que le moteur la montre : trajet arrondi, cap lu 60 cm devant et derrière (Core/ParkSession.Traffic.cs)"""
    l = arrondir(l, 1.7)
    c = [0.0]
    for a, b in zip(l, l[1:]):
        c.append(c[-1] + math.dist(a, b))

    def ou(d):
        d = min(max(d, 0), c[-1])
        k = min(max(bisect.bisect_right(c, d), 1), len(c) - 1)
        t = (d - c[k - 1]) / max(1e-9, c[k] - c[k - 1])
        return [l[k - 1][i] + (l[k][i] - l[k - 1][i]) * t for i in range(3)]

    r = []
    for k in range(math.ceil(c[-1] / pas) + 1):
        d = min(k * pas, c[-1])
        p, a, b = ou(d), ou(d + 0.6), ou(d - 0.6)
        h = math.hypot(a[0] - b[0], a[1] - b[1]) or 1
        r.append((*p, (a[0] - b[0]) / h, (a[1] - b[1]) / h))
    return r


def _coins(x, y, ux, uy, m=0.0):
    a, b = LONG / 2 + m, LARGE / 2 + m
    return [(x + ux * a * i + uy * b * j, y + uy * a * i - ux * b * j) for i, j in ((1, 1), (1, -1), (-1, -1), (-1, 1))]


def se_touchent(p, q):
    """deux rectangles tournés"""
    for r in (p, q):
        for k in (0, 1):
            ax, ay = r[k + 1][0] - r[k][0], r[k + 1][1] - r[k][1]
            u, v = [ax * x + ay * y for x, y in p], [ax * x + ay * y for x, y in q]
            if max(u) <= min(v) or max(v) <= min(u):
                return False
    return True


def distance_voiture(px, py, x, y, ux, uy):
    a, b = abs((px - x) * ux + (py - y) * uy) - LONG / 2, abs((px - x) * uy - (py - y) * ux) - LARGE / 2
    return math.hypot(max(a, 0), max(b, 0)) if a > 0 or b > 0 else max(a, b)


def controler():
    """toutes les places des dix niveaux : aucune voiture n'en touche une autre, aucun piéton ne frôle une voiture garée"""
    d, avant = [], 0
    for n in range(1, len(NIVEAUX) + 1):
        P = places(n)
        if len(P) <= avant:
            d.append(f"parking N{n} : pas plus de places qu'au niveau précédent")
        avant = len(P)
        if len({p[0] for p in P}) != len(P):
            d.append(f"parking N{n} : deux places au même endroit")
        garees = {p[0]: (_coins(p[1], p[2], 0, 1), p[3]) for p in P}
        x0, x1 = SOLS[n - 1]
        for p in P:
            va, recule, part, pied = trajets(n, p)
            for nom, l, sens in (("arrivée", va, 1), ("recul", recule, -1), ("départ", part, 1)):
                for x, y, z, ux, uy in conduite(l):
                    c = _coins(x, y, ux, uy, 0.03)
                    touche = [k for k, (g, gz) in garees.items() if k != p[0] and abs(gz - z) < 1.3 and se_touchent(c, g)]
                    if touche:
                        d.append(f"parking N{n} place {p[0]} : {nom} touche la voiture {touche[0]} en {x:.1f}, {y:.1f}")
                        break
                    if y < BORD - 2 and min(a for a, _ in c) < min(x0, -11.0 if n > 8 and y > -4.9 else x0) - (4 if n > 8 else 0.05) or y < BORD - 2 and max(a for a, _ in c) > x1 + 0.05:
                        d.append(f"parking N{n} place {p[0]} : {nom} sort du sol en {x:.1f}, {y:.1f}")
                        break
            for x, y, z, _, _ in pas_a_pas(pied):
                proche = min((distance_voiture(x, y, q[1], q[2], 0, 1) for q in P if abs(q[3] - z) < 1.3), default=9)
                if proche < 0.2:
                    d.append(f"parking N{n} place {p[0]} : le piéton passe à {proche:.2f} m d'une voiture en {x:.1f}, {y:.1f}")
                    break
    return d


def donnees(n):
    """ce que le moteur lit : trajets à plat x, hauteur, z"""
    plat = lambda l: [round(v, 3) for p in l for v in (p[0], p[2], p[1])]
    r = []
    for p in places(n):
        va, recule, part, pied = trajets(n, p)
        r.append(dict(id=p[0], arrive=plat(va), back=plat(recule), leave=plat(part), walk=plat(pied)))
    return r


if __name__ == "__main__":
    print([capacite(n) for n in range(1, 11)])
    print("\n".join(controler()) or "aucun contact")
