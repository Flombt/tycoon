"""Contrôle statique de la bibliothèque : rien ici n'a besoin de Blender ni d'Unity.

Il relit chaque niveau comme le moteur le jouera : trajets continus, pentes roulables, aucune voiture ni aucun piéton sur une
place occupée, places qui ne bougent pas d'un niveau à l'autre, et deux configurations jamais superposables. Il regarde aussi le
rangement : une première rangée droite et d'un seul tenant près de l'entrée, puis jamais de place isolée à aucun niveau."""
import math

from .. import parking as base
from . import catalogue as C
from .trace import BORD, DEPART, Ligne, dist, heurts, marcheurs

PENTE_VOITURE, PENTE_PIETON = .30, 1.05


def _suite(ref, id_, nom, l, d, pente):
    for a, b in zip(l, l[1:]):
        h = abs(a[2] - b[2])
        if h > .06 and dist(a, b) < .05:
            if nom != "à pied" or not (h > 1.5):       # seul l'ascenseur monte à la verticale
                d.append(f"{ref} place {id_} : saut de {h:.2f} m ({nom})")
        elif h > .06 and h / dist(a, b) > pente:
            d.append(f"{ref} place {id_} : pente de {100 * h / dist(a, b):.0f} % ({nom})")


def niveau(ref, n, taille="moyen", manoeuvres=True):
    N, d = C.niveau(ref, n, taille), []
    qui = f"{ref} niveau {n}"
    for p in N.places:
        va, recule, part, pied = N.trajets[p.id]
        for nom, l, pente in (("arrivée", va, PENTE_VOITURE), ("recul", recule, PENTE_VOITURE), ("départ", part, PENTE_VOITURE), ("à pied", pied, PENTE_PIETON)):
            _suite(qui, p.id, nom, l, d, pente)
        for nom, a in (("arrivée", va[0]), ("départ", part[-1]), ("sortie à pied", pied[-1])):
            if abs(a[1] - BORD) > .02 or abs(a[2] - base.SOL) > .02:
                d.append(f"{qui} place {p.id} : {nom} hors du bord de route")
        if dist(va[-1], (p.x, p.y)) > .02 or dist(recule[0], (p.x, p.y)) > .02 or dist(recule[-1], part[0]) > .02:
            d.append(f"{qui} place {p.id} : trajets qui ne se suivent pas")
        # une voiture qui pivote sur place se voit : l'angle entre deux pas de conduite reste petit
        for l, nom in ((va, "arrivée"), (part, "départ")):
            q = base.conduite(l, .3)
            for a, b in zip(q, q[1:]):
                if a[3] * b[3] + a[4] * b[4] < math.cos(math.radians(50)):
                    d.append(f"{qui} place {p.id} : virage trop sec en ({b[0]:.1f}, {b[1]:.1f}) ({nom})")
                    break
        M = marcheurs(pied)
        if any(dist(a[:2], b[:2]) > .22 for a, b in zip(M, M[1:]) if max(a[1], b[1]) < BORD - .3 and abs(M.index(b) - len(M) // 2) > 1):
            d.append(f"{qui} place {p.id} : le piéton revient sur ses pas")
    d += etages_trop_proches(qui, N) + cabines_sur_une_allee(qui, N.trajets)
    if manoeuvres:
        for p in N.places:
            if heurts(p, N.places):
                d.append(f"{qui} place {p.id} : la manœuvre touche {sorted(heurts(p, N.places))[:4]}")
    return d


def etages_trop_proches(qui, N, passage=1.9):
    """deux voies ne peuvent partager le sol qu'au même niveau, ou avec la hauteur d'une voiture entre elles"""
    V, d = [(v, v.ligne.bout(0, t)) for v, t in N.ouvert.items()], []
    for v, L in V:
        points = [tuple(a[i] + (b[i] - a[i]) * k / 4 for i in range(3)) for a, b in zip(L, L[1:]) for k in range(4)]
        for u, M in V:
            if u is v:
                continue
            for p in points:
                for j, (a, b) in enumerate(zip(M, M[1:])):
                    n = dist(a[:2], b[:2]) ** 2
                    t = ((p[0] - a[0]) * (b[0] - a[0]) + (p[1] - a[1]) * (b[1] - a[1])) / n if n > 1e-9 else 0
                    if t < 0 or t > 1 or j == 0 and t < .02 or j == len(M) - 2 and t > .98:
                        continue        # au raccord, une voie prolonge l'autre
                    q = [a[i] + (b[i] - a[i]) * t for i in range(3)]
                    if dist(p[:2], q[:2]) < 1.8 and .2 < abs(p[2] - q[2]) < passage:
                        return d + [f"{qui} : « {v.nom} » et « {u.nom} » se chevauchent en ({p[0]:.1f}, {p[1]:.1f}), {abs(p[2] - q[2]):.1f} m d'écart"]
    return d


def cabines_sur_une_allee(qui, trajets, libre=1.2):
    """un ascenseur ne se pose pas sur le chemin de ceux qui ne le prennent pas"""
    cages, marches = {}, {i: [tuple(p) for p in t[3]] for i, t in trajets.items()}
    for i, m in marches.items():
        for a, b in zip(m, m[1:]):
            if dist(a[:2], b[:2]) < .05 and abs(a[2] - b[2]) > .5:
                bas, haut, usagers = cages.get((round(a[0], 1), round(a[1], 1)), (9, -9, set()))
                cages[round(a[0], 1), round(a[1], 1)] = min(bas, a[2], b[2]), max(haut, a[2], b[2]), usagers | {i}
    for (x, y), (bas, haut, usagers) in cages.items():
        for i, m in marches.items():
            if i in usagers:
                continue
            for a, b in zip(m, m[1:]):
                n = dist(a[:2], b[:2]) ** 2
                t = max(0, min(1, ((x - a[0]) * (b[0] - a[0]) + (y - a[1]) * (b[1] - a[1])) / n)) if n > 1e-9 else 0
                q = [a[k] + (b[k] - a[k]) * t for k in range(3)]
                if dist(q[:2], (x, y)) < libre and bas - 1.4 < q[2] < haut + 1.4:
                    return [f"{qui} : l'ascenseur en ({x}, {y}) barre l'allée de la place {i}, à {dist(q[:2], (x, y)):.1f} m"]
    return []


def configuration(ref):
    d = []
    for taille in C.TAILLES:
        c = C.capacites(ref, taille)
        if any(b <= a for a, b in zip(c, c[1:])) or c[0] < 4:
            d.append(f"{ref} {taille} : capacités qui ne montent pas {c}")
        d += rangement(ref, taille)
        if c[-1] < 24:
            d.append(f"{ref} {taille} : {c[-1]} places au niveau 10")
        a = {p.id: (p.x, p.y, p.z) for p in C.niveau(ref, 1, taille).places}
        b = {p.id: (p.x, p.y, p.z) for p in C.niveau(ref, 10, taille).places}
        if any(b.get(i) != q for i, q in a.items()):
            d.append(f"{ref} {taille} : une place se déplace en grandissant")
    # au niveau 10 de la plus grande taille, toutes les places sont là : les niveaux précédents en sont des parties
    return d + niveau(ref, 10, "grand")


def alignees(places):
    """groupes de places côte à côte, lus sur le terrain sans rien savoir de l'ordre d'ouverture : [[place, ...]]"""
    def voisines(p, q):
        dx, dy = q.x - p.x, q.y - p.y
        e = math.hypot(dx, dy)
        return (e < 3.3 and abs(p.z - q.z) < .3 and p.ax * q.ax + p.ay * q.ay > math.cos(math.radians(32))
                and max(abs(dx * p.ax + dy * p.ay), abs(dx * q.ax + dy * q.ay)) < .62 * e)
    reste, G = list(places), []
    while reste:
        g, bord = [reste.pop(0)], 0
        while bord < len(g):
            proches = [q for q in reste if voisines(g[bord], q)]
            g += proches
            reste = [q for q in reste if q not in proches]
            bord += 1
        G.append(g)
    return G


def rangement(ref, taille="moyen", entree=28.0):
    """chaque niveau paraît terminé : rangées continues, aucune place seule, première rangée droite et proche du passage piéton"""
    d, avant = [], {}
    for n in range(1, 11):
        N = C.niveau(ref, n, taille)
        qui, G = f"{ref} {taille} niveau {n}", alignees(N.places)
        if n == 1:
            p = N.places[0]
            if len(G) != 1:
                d.append(f"{qui} : {len(G)} groupes de places, il en faut un seul, d'un seul tenant")
            ecart = max(math.degrees(math.acos(max(-1, min(1, p.ax * q.ax + p.ay * q.ay)))) for q in N.places)
            if ecart > 8:
                d.append(f"{qui} : places tournées de {ecart:.0f}° les unes par rapport aux autres")
            if len(N.places) < DEPART:
                d.append(f"{qui} : {len(N.places)} places, il en faut au moins {DEPART} pour que des voitures arrivent sans cesse")
            loin = min(Ligne(N.trajets[q.id][3]).l for q in N.places)
            if loin > entree:
                d.append(f"{qui} : la première place est à {loin:.0f} m à pied du passage piéton, {entree:.0f} m au plus")
        for g in G:
            if len(g) < 3:
                d.append(f"{qui} : {len(g)} place(s) isolée(s) en ({g[0].x:.1f}, {g[0].y:.1f})")
        ici = {p.id: (p.x, p.y, p.z, p.ax, p.ay) for p in N.places}
        if any(ici.get(i) != q for i, q in avant.items()):
            d.append(f"{qui} : une place existante a bougé ou disparu")
        avant = ici
    return d


def _nuage(ref):
    return [(p.x, p.y, 2 * p.z) for p in C.niveau(ref, 10).places]


def ecart(a, b):
    """distance moyenne d'une place à la plus proche de l'autre configuration, la meilleure des deux orientations est-ouest"""
    A, B = _nuage(a), _nuage(b)
    r = 1e9
    for s in (1, -1):
        B2 = [(C.AXE + s * (x - C.AXE), y, z) for x, y, z in B]
        q = lambda P, Q: sum(min(math.dist(p, k) for k in Q) for p in P) / len(P)
        r = min(r, max(q(A, B2), q(B2, A)))
    return r


def ressemblances(mini=1.0):
    L = list(C.CONFIGS)
    return [f"{a} et {b} : même plan à {e:.2f} m près" for i, a in enumerate(L) for b in L[i + 1:] if (e := ecart(a, b)) < mini]


def _mesure(q):
    return " ".join(q), C.mesurer(*q)


def mesurer_plans():
    """réécrire la table lue par le sélecteur, après un changement de plan"""
    import concurrent.futures as cf
    import json
    from pathlib import Path
    with cf.ProcessPoolExecutor(6) as ex:
        t = dict(ex.map(_mesure, [(r, taille) for r in C.CONFIGS for taille in C.TAILLES], chunksize=3))
    lignes = ",\n".join(f"  {json.dumps(k, ensure_ascii=False)}: {json.dumps(v)}" for k, v in t.items())
    Path(__file__).with_name("mesures.json").write_text(f'{{"empreinte": "{C._sources()}", "mesures": {{\n{lignes}\n}}}}\n', encoding="utf-8", newline="\n")
    return len(t)


def table_a_jour():
    """la table suit les plans, et une mesure refaite donne la même valeur"""
    if len(C.table()) != len(C.CONFIGS) * len(C.TAILLES):
        return ["usine/parkings/mesures.json ne correspond plus aux plans : python -B -m usine parkings mesurer"]
    ref = sorted(C.CONFIGS)[len(C._sources()) % len(C.CONFIGS)]
    return [] if C.mesurer(ref, "compact") == C.mesures(ref, "compact") else [f"mesure périmée · {ref}"]


def controler(refs=None):
    """toutes les configurations, réparties sur quelques processus"""
    import concurrent.futures as cf
    refs = list(refs or C.CONFIGS)
    if len(refs) < 4:
        return [x for r in refs for x in configuration(r)]
    with cf.ProcessPoolExecutor(6) as ex:
        ressemble = ex.submit(ressemblances)
        d = [x for q in ex.map(configuration, refs) for x in q]
        return d + (ressemble.result() + table_a_jour() if len(refs) == len(C.CONFIGS) else [])
