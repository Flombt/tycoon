"""Aménagement du parc : place les bâtiments, trace les chemins et les files, sème le décor.

Repère : x vers l'est, z vers le nord, en mètres. La caméra regarde vers le nord : toutes les façades sont au sud
de leur terrain, donc visibles, et les visiteurs font la queue devant. Le parc monte rangée par rangée :
rue, cour avec la file, bâtiment, puis la rue suivante. Chaque terrain est réservé à la taille du dernier niveau."""
import math
import random

from .commun import CAMERA, PAS_FILE, Refus

RUE, COULOIR, MARGE = 3.0, 4.6, 1.0
ROUTE_Z, PLACES_Z, TROTTOIR_Z = -20.0, -15.2, -11.2
PORTE_SUD, PORTE_NORD = -4.6, 5.6
OMBRE = 1 / math.tan(math.radians(CAMERA[0]))     # recul au sol caché derrière 1 m de hauteur


def rect(x, z, l, p, m=0.0):
    return (x - l / 2 - m, x + l / 2 + m, z - p / 2 - m, z + p / 2 + m)


def touche(a, b):
    return a[0] < b[1] and b[0] < a[1] and a[2] < b[3] and b[2] < a[3]


def distance_segment(px, pz, ax, az, bx, bz):
    dx, dz = bx - ax, bz - az
    n = dx * dx + dz * dz
    t = 0 if n == 0 else max(0, min(1, ((px - ax) * dx + (pz - az) * dz) / n))
    return math.hypot(px - ax - dx * t, pz - az - dz * t)


def segment_rect(a, b, r):
    """vrai si le segment entre dans le rectangle"""
    t0, t1 = 0.0, 1.0
    for p, d, lo, hi in ((a[0], b[0] - a[0], r[0], r[1]), (a[1], b[1] - a[1], r[2], r[3])):
        if abs(d) < 1e-9:
            if p <= lo or p >= hi:
                return False
            continue
        u, v = (lo - p) / d, (hi - p) / d
        t0, t1 = max(t0, min(u, v)), min(t1, max(u, v))
        if t0 >= t1:
            return False
    return True


def file_attente(x, facade, largeur, places):
    """serpentin devant la façade, à gauche du couloir de sortie : (points, profondeur de cour, x du bout)"""
    g, d = x - largeur / 2 + 0.6, x + largeur / 4 - 1.3
    tete = (x - largeur / 4, facade - 0.55)
    besoin = (places - 1) * PAS_FILE + 0.3
    pts, sens, z = [tete], -1, tete[1]
    longueur = 0.0
    while True:
        bout = g if sens < 0 else d
        reste = besoin - longueur
        pas = abs(bout - pts[-1][0])
        if pas >= reste:
            pts.append((pts[-1][0] + sens * reste, z))
            break
        pts.append((bout, z))
        longueur += pas
        z -= 0.92
        pts.append((bout, z))
        longueur += 0.92
        sens = -sens
    return pts, facade - z + 1.1, pts[-1][0]


class Plan:
    """assemble un réseau de nœuds et d'arêtes sans doublon"""

    def __init__(self):
        self.noeuds, self.aretes, self._cle = [], [], {}

    def noeud(self, x, z, pause=False):
        cle = (round(x, 2), round(z, 2))
        if cle not in self._cle:
            self._cle[cle] = len(self.noeuds)
            self.noeuds.append({"x": cle[0], "z": cle[1], "pause": False})
        if pause:
            self.noeuds[self._cle[cle]]["pause"] = True
        return self._cle[cle]

    def relier(self, a, b, zone, largeur=RUE):
        if a != b and not any({e["a"], e["b"]} == {a, b} for e in self.aretes):
            self.aretes.append({"a": a, "b": b, "zone": zone, "width": largeur})


def _rangees(lots, largeur, r):
    """répartit les terrains d'une zone en rangées gauche/droite, vedette au fond"""
    ordre = lots[:]
    r.shuffle(ordre)
    ordre.sort(key=lambda i: (bool(i.get("vedette")), i["hauteur"] > 7))
    rangs, rang = [], ([], [])
    for i in ordre:
        cotes = sorted((0, 1), key=lambda c: (sum(j["emprise"][0] + MARGE for j in rang[c]), r.random()))
        for c in cotes:
            if sum(j["emprise"][0] + MARGE for j in rang[c]) + i["emprise"][0] <= largeur and len(rang[c]) < 3:
                rang[c].append(i)
                break
        else:
            rangs.append(rang)
            rang = ([], [])
            rang[r.randrange(2)].append(i)
    rangs.append(rang)
    return rangs


def _dessiner(concept, graine, largeur):
    r = random.Random(graine)
    plan, terrains, zones, rues = Plan(), {}, [], []
    par_zone = {}
    for i in concept["installations"]:
        par_zone.setdefault(i["zone"], []).append(i)
    entree = next(i for i in concept["installations"] if i["role"] == "entrance")
    # --- arrivée : parking au sud, trottoir, porte du parc
    n = concept["parking"]["paliers"][-1]["places"]
    places = [(round((k - (n - 1) / 2) * 2.7, 2), PLACES_Z) for k in range(n)]
    places.sort(key=lambda p: (abs(p[0] - 2), p[0]))
    hall, nord = plan.noeud(3.5, TROTTOIR_Z), plan.noeud(3.5, PORTE_NORD)
    bord = n * 1.35 + 6
    navette = plan.noeud(-bord, TROTTOIR_Z)
    plan.relier(hall, navette, 0, 3.0)
    l, p = entree["emprise"]
    facade = -p / 2
    # les guichets occupent la gauche du bâtiment ; le passage de droite reste libre pour ceux qui repartent
    pts, cour, bout = file_attente(-l * 0.12, facade, l * 0.62, entree["paliers"][-1]["file"])
    seuil = round(facade - cour - 0.9, 2)
    porte, parvis = plan.noeud(bout, seuil), plan.noeud(3.5, seuil)
    plan.relier(hall, parvis, 0, 4.2)
    plan.relier(parvis, porte, 0, 3.0)
    plan.relier(parvis, nord, 0, 3.0)
    sortie = plan.noeud(-l * 0.12 + l * 0.155, PORTE_NORD)
    plan.relier(sortie, nord, 0, 3.0)
    terrains[entree["id"]] = dict(x=0.0, z=0.0, width=l, depth=p, height=entree["hauteur"], door=porte, leave=sortie,
                                  queue=[round(v, 2) for q in pts for v in q], cour=cour, zone=0, front=facade)
    # --- le parc, rangée par rangée. La première rue d'une zone appartient à la précédente : le terrain à
    # acheter reste visible au bout du parc ouvert, et aucune rue ne finit en impasse avant l'achat.
    z_rue, epine, precedent, bords = PORTE_NORD + 2.4, 3.5, nord, None
    phase = r.uniform(0, 6)
    onde = lambda x, z0: round(z0 + 0.55 * math.sin(x * 0.17 + phase + z0), 2)

    def rue(z0, zone, xs, bas):
        """rue sinueuse passant par les abscisses xs ; relie l'allée centrale et les promenades extérieures du rang du dessous"""
        cotes = [x for x, _ in bas] if bas else []
        k = sorted({plan.noeud(x, onde(x, z0)) for x in [*xs, *cotes]}, key=lambda k: plan.noeuds[k]["x"])
        for a, b in zip(k, k[1:]):
            plan.relier(a, b, zone)
        for x, dessous in bas or ():
            plan.relier(dessous, plan.noeud(x, onde(x, z0)), zone, 2.4)

    dernier = len(concept["zones"]) - 1
    for z in range(dernier + 1):
        debut = z_rue + RUE / 2 + 0.4 if z else TROTTOIR_Z - 1.6
        for q, rang in enumerate(_rangees([i for i in par_zone.get(z, []) if i["role"] != "entrance"], largeur, r)):
            proprio = z if q or not z else z - 1
            suivante = round(max(-4.0, min(4.0, epine + r.uniform(-4.5, 4.5))), 2)
            xs, fond, limites = [epine, suivante], z_rue, []
            for cote, signe in ((0, -1), (1, 1)):
                x = suivante + signe * COULOIR / 2
                for i in rang[cote]:
                    l, p = i["emprise"]
                    cx = round(x + signe * l / 2, 2)
                    base = max(onde(cx + t * l / 2, z_rue) for t in (-1, -0.5, 0, 0.5, 1)) + RUE / 2
                    _, cour, _ = file_attente(cx, 0, l, i["paliers"][-1]["file"])
                    facade = round(base + cour, 2)
                    pts, cour, bout = file_attente(cx, facade, l, i["paliers"][-1]["file"])
                    a, b = plan.noeud(bout, onde(bout, z_rue)), plan.noeud(cx + l / 4, onde(cx + l / 4, z_rue))
                    xs += [plan.noeuds[a]["x"], plan.noeuds[b]["x"]]
                    terrains[i["id"]] = dict(x=cx, z=round(facade + p / 2, 2), width=l, depth=p, height=i["hauteur"], door=a, leave=b,
                                             queue=[round(v, 2) for u in pts for v in u], cour=cour, zone=z, front=facade)
                    fond = max(fond, facade + p + max(1.4, min(5.0, i["hauteur"] * OMBRE * 0.45)))
                    x += signe * (l + MARGE)
                if rang[cote]:
                    limites.append(round(x - signe * MARGE + signe * 2.2, 2))
            croix = plan.noeud(epine, onde(epine, z_rue), pause=True)
            for x in limites:
                plan.noeud(x, onde(x, z_rue), pause=True)
            rue(z_rue, proprio, xs + limites, bords)
            plan.relier(precedent, croix, proprio, COULOIR - 0.9)
            bords = [(x, plan.noeud(x, onde(x, z_rue))) for x in limites]
            precedent, epine = plan.noeud(suivante, onde(suivante, z_rue)), suivante
            z_rue = round(fond + RUE / 2 + 0.4, 2)
        if z == dernier:
            bout = plan.noeud(epine, onde(epine, z_rue), pause=True)
            rue(z_rue, z, [epine], bords)
            plan.relier(precedent, bout, z, COULOIR - 0.9)
        ici = [t for t in terrains.values() if t["zone"] == z]
        x0 = min(t["x"] - t["width"] / 2 for t in ici) - 5
        x1 = max(t["x"] + t["width"] / 2 for t in ici) + 5
        zones.append(dict(x0=round(min(x0, -14), 1), x1=round(max(x1, 14), 1), z0=round(debut, 1), z1=round(z_rue + RUE / 2 + 0.4, 1)))
    return dict(graine=graine, noeuds=plan.noeuds, aretes=plan.aretes, terrains=terrains, zones=zones,
                parking=dict(places=places, noeud=hall, navette=navette, route=ROUTE_Z, demi=round(bord + 26, 1), arret=-bord))


# -------------------------------------------------------------------- contrôles
def cachee(carte, x, z):
    """un point au sol est caché si le rayon vers la caméra traverse un bâtiment au dernier niveau"""
    yaw = math.radians(CAMERA[1])
    ux, uz = -math.sin(yaw), -math.cos(yaw)
    for t in carte["terrains"].values():
        portee = t["height"] * 0.8 * OMBRE
        if t["z"] - t["depth"] / 2 > z or z - t["z"] - t["depth"] / 2 > portee:
            continue
        if segment_rect((x, z), (x + ux * portee, z + uz * portee), rect(t["x"], t["z"], t["width"] * 0.9, t["depth"] * 0.9)):
            return True
    return False


def _chemins(carte, zones):
    N = carte["noeuds"]
    voisins = {k: [] for k in range(len(N))}
    for e in carte["aretes"]:
        if e["zone"] < zones:
            d = math.hypot(N[e["a"]]["x"] - N[e["b"]]["x"], N[e["a"]]["z"] - N[e["b"]]["z"])
            voisins[e["a"]].append((e["b"], d))
            voisins[e["b"]].append((e["a"], d))
    cout, reste = {carte["parking"]["noeud"]: 0.0}, set(voisins)
    while True:
        k = min((k for k in reste if k in cout), key=cout.get, default=None)
        if k is None:
            return cout, voisins
        reste.discard(k)
        for b, d in voisins[k]:
            if cout[k] + d < cout.get(b, 1e9):
                cout[b] = cout[k] + d


def controler(carte):
    """(défauts bloquants, mesures). Ces règles viennent des défauts réels des deux premiers jeux."""
    d, N, T = [], carte["noeuds"], carte["terrains"]
    P = lambda k: (N[k]["x"], N[k]["z"])
    noms = list(T)
    corps = {k: rect(t["x"], t["z"], t["width"], t["depth"]) for k, t in T.items()}
    cours = {k: (t["x"] - t["width"] / 2, t["x"] + t["width"] / 2, t["front"] - t["cour"], t["z"] + t["depth"] / 2) for k, t in T.items()}
    for i, a in enumerate(noms):
        for b in noms[i + 1:]:
            if touche(cours[a], cours[b]):
                d.append(f"{a} et {b} se chevauchent au dernier niveau")
    entree = next(k for k in noms if T[k]["leave"] and N[T[k]["leave"]]["z"] > T[k]["z"])
    for e in carte["aretes"]:
        a, b, m = P(e["a"]), P(e["b"]), e["width"] / 2 - 0.35
        for k, c in corps.items():
            if k != entree and segment_rect(a, b, (c[0] - m, c[1] + m, c[2] - m, c[3] + m)):
                d.append(f"un chemin traverse {k} ({a} vers {b})")
        for k, t in T.items():
            q = t["queue"]
            debout = [(q[j], q[j + 1]) for j in range(0, len(q), 2)]
            if any(distance_segment(x, z, *a, *b) < e["width"] / 2 - 0.1 for x, z in debout):
                d.append(f"la file de {k} déborde sur un chemin")
    A = carte["aretes"]
    for i, e in enumerate(A):
        for f in A[i + 1:]:
            if {e["a"], e["b"]} & {f["a"], f["b"]}:
                continue
            a, b, c, g = P(e["a"]), P(e["b"]), P(f["a"]), P(f["b"])
            o = lambda p, q, s: (q[0] - p[0]) * (s[1] - p[1]) - (q[1] - p[1]) * (s[0] - p[0])
            if o(a, b, c) * o(a, b, g) < -1e-6 and o(c, g, a) * o(c, g, b) < -1e-6:
                d.append(f"deux chemins se croisent sans carrefour près de {a}")
    for z in range(1, len(carte["zones"]) + 1):
        cout, voisins = _chemins(carte, z)
        for k, t in T.items():
            if t["zone"] < z and (t["door"] not in cout or t["leave"] not in cout):
                d.append(f"{k} est inaccessible avec {z} zone(s) ouverte(s)")
        for k, n in enumerate(N):
            zones_du = [e["zone"] for e in A if k in (e["a"], e["b"])]
            if n["pause"] and zones_du and min(zones_du) < z and k not in cout:
                d.append(f"point de promenade isolé en {P(k)}")
    degre = [sum(k in (e["a"], e["b"]) for e in A) for k in range(len(N))]
    utiles = {t["door"] for t in T.values()} | {t["leave"] for t in T.values()} | {carte["parking"]["navette"], carte["parking"]["noeud"]}
    for k, n in enumerate(degre):
        if n == 0 or n == 1 and k not in utiles:
            d.append(f"chemin en cul-de-sac en {P(k)}")
    cout, _ = _chemins(carte, 99)
    hall = P(carte["parking"]["noeud"])
    detours = [cout[t["door"]] / max(6, math.dist(hall, P(t["door"]))) for t in T.values() if t["door"] in cout]
    vus = caches = 0
    for e in A:
        a, b = P(e["a"]), P(e["b"])
        n = max(1, int(math.dist(a, b)))
        for j in range(n):
            x, z = a[0] + (b[0] - a[0]) * (j + .5) / n, a[1] + (b[1] - a[1]) * (j + .5) / n
            vus += 1
            caches += cachee(carte, x, z)
    surface = sum((z["x1"] - z["x0"]) * (z["z1"] - z["z0"]) for z in carte["zones"])
    bati = sum((c[1] - c[0]) * (c[3] - c[2]) for c in cours.values())
    besoin = [k for k, t in T.items() if _longueur(t["queue"]) + 0.05 < (t.get("places_file", 1) - 1) * PAS_FILE]
    d += [f"la file de {k} est trop courte" for k in besoin]
    m = dict(detour_max=round(max(detours, default=1), 2), chemins_caches=round(caches / max(1, vus), 3), densite=round(bati / surface, 2),
             largeur=round(max(z["x1"] for z in carte["zones"]) - min(z["x0"] for z in carte["zones"]), 1),
             longueur=round(carte["zones"][-1]["z1"] - ROUTE_Z, 1), rejoint_m=round(max(cout.get(t["door"], 0) for t in T.values()), 1))
    if m["chemins_caches"] > 0.16:
        d.append(f"{m['chemins_caches']:.0%} des chemins cachés par des bâtiments (16 % au plus)")
    if m["detour_max"] > 2.4:
        d.append(f"un trajet fait {m['detour_max']} fois la ligne droite")
    if not 0.2 <= m["densite"] <= 0.75:
        d.append(f"densité {m['densite']} hors de 0,20 à 0,75")
    return list(dict.fromkeys(d)), m


def _longueur(q):
    return sum(math.hypot(q[i + 2] - q[i], q[i + 3] - q[i + 1]) for i in range(0, len(q) - 2, 2))


def _note(concept, carte, m):
    """composition : équilibre gauche/droite, compacité, services près des activités, variété des voisins"""
    T, roles = carte["terrains"], {i["id"]: i["role"] for i in concept["installations"]}
    services = [t for k, t in T.items() if roles[k] in ("toilet", "food", "drink")]
    act = [t for k, t in T.items() if roles[k] == "activity"]
    loin = sum(min((math.hypot(a["x"] - s["x"], a["z"] - s["z"]) for s in services if s["zone"] <= a["zone"]), default=80) for a in act) / max(1, len(act))
    poids = abs(sum(t["x"] * t["width"] * t["depth"] for t in T.values())) / sum(t["width"] * t["depth"] for t in T.values())
    voisins = sum(1 for a in T for b in T if a < b and roles[a] == roles[b] != "activity" and math.hypot(T[a]["x"] - T[b]["x"], T[a]["z"] - T[b]["z"]) < 16)
    return m["longueur"] * 0.35 + m["largeur"] * 0.3 + loin * 0.5 + poids * 1.6 + voisins * 6 + m["chemins_caches"] * 120 + m["detour_max"] * 6


def generer(concept, essais=500):
    """cherche la meilleure composition ; même concept, même carte"""
    import zlib
    base = zlib.crc32(concept["id"].encode())
    grand = max(i["emprise"][0] for i in concept["installations"])
    meilleur, refus = None, {}
    for k in range(essais):
        largeur = max(grand, (17, 20, 23, 14)[k % 4])
        carte = _dessiner(concept, base + k, largeur)
        for i in concept["installations"]:
            carte["terrains"][i["id"]]["places_file"] = i["paliers"][-1]["file"]
        defauts, m = controler(carte)
        if defauts:
            for x in defauts:
                refus[x] = refus.get(x, 0) + 1
            continue
        note = _note(concept, carte, m)
        if meilleur is None or note < meilleur[0]:
            meilleur = (note, carte, m)
    if meilleur is None:
        pires = sorted(refus.items(), key=lambda x: -x[1])[:6]
        raise Refus("Aucune carte valable sur " + str(essais), [f"{t} ({n} essais)" for t, n in pires])
    note, carte, m = meilleur
    carte["mesures"] = m | dict(note=round(note, 1), essais=essais)
    carte["decor"] = semer(concept, carte)
    return carte


# -------------------------------------------------------------------- décor
TAILLES = dict(arbre=(1.5, 4.2), arbuste=(0.7, 0.9), rocher=(0.9, 0.9), fleur=(0.6, 0.4), banc=(1.0, 0.9), lampe=(0.4, 2.8),
               poubelle=(0.4, 0.9), objet=(1.3, 2.4))     # rayon au sol, hauteur


def semer(concept, carte):
    """arbres en lisière, petits éléments près des allées. Rien sur un chemin, une file, une place de parking, ni devant."""
    r = random.Random(carte["graine"] * 7 + 1)
    N, decor, pris = carte["noeuds"], [], []
    segs = [((N[e["a"]]["x"], N[e["a"]]["z"]), (N[e["b"]]["x"], N[e["b"]]["z"]), e["width"] / 2, e["zone"]) for e in carte["aretes"]]
    cours = [(t["x"] - t["width"] / 2, t["x"] + t["width"] / 2, t["front"] - t["cour"], t["z"] + t["depth"] / 2) for t in carte["terrains"].values()]
    palette = concept["ambiance"].get("decor", {})
    choix = {f: palette.get(f) or [f] for f in TAILLES}

    def libre(x, z, rayon, haut):
        for a, b, w, _ in segs:
            if distance_segment(x, z, *a, *b) < w + rayon + 0.15:
                return False
            # un arbre au sud d'une allée la cacherait à la caméra
            if haut > 1.5:
                k = haut * OMBRE * 0.75
                if distance_segment(x, z + k * 0.6, *a, *b) < w * 0.7 + rayon * 0.5:
                    return False
        if any(x + rayon > c[0] - 0.3 and x - rayon < c[1] + 0.3 and z + rayon > c[2] and z - rayon < c[3] + 0.3 for c in cours):
            return False
        if haut > 1.5 and any(c[0] - 1 < x < c[1] + 1 and 0 < c[2] - z < haut * OMBRE * 0.8 for c in cours):
            return False
        if z < TROTTOIR_Z + 2 and abs(x) < carte["parking"]["demi"]:
            return False
        return all(math.hypot(x - a, z - b) > rayon + q + 0.1 for a, b, q in pris)

    def poser(famille, x, z, zone, cap=None, echelle=None, force=False):
        rayon, haut = TAILLES[famille]
        s = echelle or r.uniform(0.85, 1.2)
        if not force and not libre(x, z, rayon * s, haut * s):
            return False
        pris.append((x, z, rayon * s))
        decor.append(dict(m=r.choice(choix[famille]), x=round(x, 2), z=round(z, 2), r=round(r.uniform(0, 360) if cap is None else cap), s=round(s, 2), zone=zone))
        return True

    # mobilier : le long des allées, alterné, tourné vers le passage
    for a, b, w, zone in segs:
        l = math.dist(a, b)
        if l < 5:
            continue
        ux, uz = (b[0] - a[0]) / l, (b[1] - a[1]) / l
        for k in range(int(l // 6)):
            t, c = 3 + k * 6, 1 if k % 2 else -1
            famille = ("lampe", "banc", "lampe", "poubelle")[(k + zone) % 4]
            x, z = a[0] + ux * t - uz * c * (w + 0.75), a[1] + uz * t + ux * c * (w + 0.75)
            poser(famille, x, z, zone, cap=math.degrees(math.atan2(uz * c, -ux * c)), echelle=1)
    # végétation : dense en lisière et derrière les bâtiments, basse près des allées
    for i, q in enumerate(carte["zones"]):
        surface = (q["x1"] - q["x0"]) * (q["z1"] - q["z0"])
        for famille, n in (("arbre", surface / 26), ("objet", surface / 170), ("rocher", surface / 95), ("arbuste", surface / 24), ("fleur", surface / 26)):
            for _ in range(int(n)):
                for _ in range(5):
                    if poser(famille, r.uniform(q["x0"], q["x1"]), r.uniform(q["z0"], q["z1"]), i):
                        break
    # couronne d'arbres autour du parc : elle ferme la composition
    x0, x1 = min(q["x0"] for q in carte["zones"]), max(q["x1"] for q in carte["zones"])
    z0, z1 = carte["zones"][0]["z0"] + 4, carte["zones"][-1]["z1"]
    for k in range(int((z1 - z0) / 2.3)):
        z = z0 + k * 2.3
        zone = next((i for i, q in enumerate(carte["zones"]) if z < q["z1"]), len(carte["zones"]) - 1)
        for x in (x0, x1):
            for j in range(3):
                poser("arbre", x + (-1 if x == x0 else 1) * (j * 2.9 + r.uniform(0, 1.6)), z + r.uniform(-1, 1), -1 if j else zone)
    for k in range(int((x1 - x0) / 2.6)):
        for j in range(3):
            poser("arbre", x0 + k * 2.6 + r.uniform(-1, 1), z1 + 2 + j * 2.8 + r.uniform(-1, 1), -1)
    return decor


def verifier_decor(carte):
    d, N = [], carte["noeuds"]
    for o in carte["decor"]:
        for e in carte["aretes"]:
            if distance_segment(o["x"], o["z"], N[e["a"]]["x"], N[e["a"]]["z"], N[e["b"]]["x"], N[e["b"]]["z"]) < e["width"] / 2:
                d.append(f"{o['m']} posé sur un chemin en {o['x']}, {o['z']}")
        for k, t in carte["terrains"].items():
            if abs(o["x"] - t["x"]) < t["width"] / 2 and t["front"] - t["cour"] < o["z"] < t["z"] + t["depth"] / 2:
                d.append(f"{o['m']} posé dans {k}")
    return d


def dessin(carte, chemin):
    """plan de contrôle en SVG, vu du dessus"""
    Z = carte["zones"]
    x0, x1 = min(z["x0"] for z in Z) - 10, max(z["x1"] for z in Z) + 10
    z0, z1 = ROUTE_Z - 4, Z[-1]["z1"] + 10
    N, s = carte["noeuds"], []
    Y = lambda z: z1 - z
    for i, q in enumerate(Z):
        s.append(f'<rect x="{q["x0"]}" y="{Y(q["z1"])}" width="{q["x1"] - q["x0"]}" height="{q["z1"] - q["z0"]}" fill="{("#cfe8bd", "#c3e2d6", "#e6dfbd", "#d9d3ea")[i % 4]}"/>')
    s.append(f'<rect x="{x0}" y="{Y(ROUTE_Z + 2)}" width="{x1 - x0}" height="4" fill="#667"/>')
    for e in carte["aretes"]:
        a, b = N[e["a"]], N[e["b"]]
        s.append(f'<line x1="{a["x"]}" y1="{Y(a["z"])}" x2="{b["x"]}" y2="{Y(b["z"])}" stroke="#e8c999" stroke-width="{e["width"]}" stroke-linecap="round"/>')
    for x, z in carte["parking"]["places"]:
        s.append(f'<rect x="{x - 1.2}" y="{Y(z + 2.3)}" width="2.4" height="4.6" fill="#8a94a6" stroke="#fff" stroke-width=".1"/>')
    for o in carte["decor"]:
        s.append(f'<circle cx="{o["x"]}" cy="{Y(o["z"])}" r="{0.9 * o["s"]}" fill="#4f8f55" opacity=".55"/>')
    for k, t in carte["terrains"].items():
        s.append(f'<rect x="{t["x"] - t["width"] / 2}" y="{Y(t["z"] + t["depth"] / 2)}" width="{t["width"]}" height="{t["depth"]}" fill="#e2694a" stroke="#7a2f1d" stroke-width=".15"/>')
        q = t["queue"]
        s.append('<polyline points="' + " ".join(f"{q[i]},{Y(q[i + 1])}" for i in range(0, len(q), 2)) + '" fill="none" stroke="#2b5fa8" stroke-width=".3"/>')
        s.append(f'<text x="{t["x"]}" y="{Y(t["z"])}" font-size="1.3" text-anchor="middle" fill="#fff">{k}</text>')
    l, h = x1 - x0, z1 - z0
    chemin.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{x0} 0 {l} {h}" width="{l * 9:.0f}" height="{h * 9:.0f}"><rect x="{x0}" width="{l}" height="{h}" fill="#a9cf95"/>{"".join(s)}</svg>', encoding="utf-8")
