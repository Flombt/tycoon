"""Aménagement du parc : place les bâtiments, trace les chemins et les files, sème le décor.

Repère : x vers l'est, z vers le nord, en mètres. La caméra regarde vers le nord : toutes les façades sont au sud
de leur terrain, donc visibles, et les visiteurs font la queue devant. Le parc monte rangée par rangée :
rue droite, parvis avec la file, bâtiment, puis la rue suivante. Les quartiers latéraux se greffent sur l'avenue.
Chaque terrain est réservé à la taille du dernier niveau.
Tout au sud, la route et le grand parking en dix niveaux (`parking.py`)."""
import math
import random

from atelier import themes

from . import parking, parkings
from .commun import CAMERA, PAS_FILE, Refus

RUE, AVENUE, MARGE = 3.0, 3.7, 1.0
AXE, ARRET = 3.5, -11.0                              # l'avenue part du passage piéton ; la navette s'arrête à gauche
ROUTE_Z, DEMI_ROUTE, TROTTOIR_Z = -17.6, 3.3, -11.2
PARKING_Z = round(ROUTE_Z - DEMI_ROUTE - parking.BORD, 2)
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


RANGS_FILE = .92      # entre deux rangées d'une file ; une installation très attendue peut en demander plus (`ecart_rangs`)


def file_attente(x, facade, largeur, places, rangs=RANGS_FILE):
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
        z -= rangs
        pts.append((bout, z))
        longueur += rangs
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


def _rangees(lots, largeur, r, cotes):
    """Les bâtiments ouverts se placent en tête, les vedettes des quartiers au fond."""
    ordre = lots[:]
    r.shuffle(ordre)
    ordre.sort(key=lambda i: (not i.get("ouvert", 0), bool(i.get("vedette")), i["hauteur"] > 7))
    rangs, rang = [], ([], [])
    for i in ordre:
        priorites = sorted(cotes, key=lambda c: (sum(j["emprise"][0] + MARGE for j in rang[c]), r.random()))
        for c in priorites:
            if sum(j["emprise"][0] + MARGE for j in rang[c]) + i["emprise"][0] <= largeur and len(rang[c]) < 3:
                rang[c].append(i)
                break
        else:
            rangs.append(rang)
            rang = ([], [])
            rang[r.choice(cotes)].append(i)
    rangs.append(rang)
    return rangs


def _dessiner(concept, graine, largeur):
    """Une avenue droite relie l'entrée et les quartiers, chacun avec ses propres rues et promenades."""
    r = random.Random(graine)
    plan, terrains, zones = Plan(), {}, []
    par_zone = {}
    for i in concept["installations"]:
        par_zone.setdefault(i["zone"], []).append(i)
    entree = next(i for i in concept["installations"] if i["role"] == "entrance")
    # --- arrivée : passage piéton, trottoir, arrêt de la navette, porte du parc
    hall, navette = plan.noeud(AXE, TROTTOIR_Z), plan.noeud(ARRET, TROTTOIR_Z)
    plan.relier(hall, navette, 0)
    l, p = entree["emprise"]
    facade = -p / 2
    # les guichets occupent la gauche du bâtiment ; le passage de droite reste libre pour ceux qui repartent
    pts, cour, bout = file_attente(-l * 0.12, facade, l * 0.62, entree["paliers"][-1]["file"])
    seuil = round(facade - cour - 0.9, 2)
    porte, parvis = plan.noeud(bout, seuil), plan.noeud(AXE, seuil)
    plan.relier(hall, parvis, 0, AVENUE)
    plan.relier(parvis, porte, 0)
    prise = lambda lots: sum(i["emprise"][0] + MARGE for i in lots)
    borne = AVENUE / 2 + 0.5
    premier_cote = r.randrange(2)
    z_rue = PORTE_NORD + 0.9                      # la sortie des guichets donne directement sur la première rue
    sortie = plan.noeud(-l * 0.12 + l * 0.155, z_rue)
    precedent = parvis
    terrains[entree["id"]] = dict(x=0.0, z=0.0, width=l, depth=p, height=entree["hauteur"], door=porte, leave=sortie,
                                  queue=[round(v, 2) for q in pts for v in q], cour=cour, zone=0, front=facade, west=round(-l / 2 + 0.2, 2), east=round(l / 2 - 0.2, 2))

    def rue(zone, xs, bas, promenades):
        """une rue droite passant par les abscisses xs, reliée à l'avenue et aux promenades du rang du dessous"""
        k = sorted({plan.noeud(x, z_rue) for x in [*xs, *promenades]}, key=lambda k: plan.noeuds[k]["x"])
        for a, b in zip(k, k[1:]):
            plan.relier(a, b, zone)
        for x in promenades:
            plan.noeud(x, z_rue, pause=True)
            if bas is not None:
                plan.relier(plan.noeud(x, bas), plan.noeud(x, z_rue), zone)

    # Les promenades bouclent dans leur quartier. Seule l'avenue franchit le seuil suivant.
    debut = TROTTOIR_Z - 1.6
    for z in range(len(concept["zones"])):
        lots = [i for i in par_zone.get(z, []) if i["role"] != "entrance"]
        cotes = (0, 1) if z == 0 else ((premier_cote + z - 1) % 2,)
        rangs = _rangees(lots, largeur if z == 0 else 1.9 * largeur, r, cotes)
        aile = [max(prise(rang[c]) for rang in rangs) for c in (0, 1)]
        promenades = [round(AXE + signe * (borne + aile[c] + RUE / 2 + 0.4), 2)
                      for c, signe in ((0, -1), (1, 1)) if aile[c] > 0]
        bas = None
        for q, rang in enumerate(rangs):
            xs, fond = [AXE] + ([plan.noeuds[sortie]["x"]] if z == 0 and q == 0 else []), z_rue
            # toutes les façades d'une rangée sont alignées : la rue et les parvis forment une seule bande droite
            cour = max(file_attente(0, 0, i["emprise"][0], i["paliers"][-1]["file"], i.get("ecart_rangs", RANGS_FILE))[1] for c in (0, 1) for i in rang[c]) if lots else 0
            facade = round(z_rue + RUE / 2 + cour, 2)
            for cote, signe in ((0, -1), (1, 1)):
                jeu = min(2.5, (aile[cote] - prise(rang[cote])) / (len(rang[cote]) + 1))      # une rangée courte s'aère au lieu de se tasser
                x = AXE + signe * borne
                for i in rang[cote]:
                    l, p = i["emprise"]
                    cx = round(x + signe * (jeu + l / 2), 2)
                    pts, _, bout = file_attente(cx, facade, l, i["paliers"][-1]["file"], i.get("ecart_rangs", RANGS_FILE))
                    a, b = plan.noeud(bout, z_rue), plan.noeud(cx + l / 4, z_rue)
                    xs += [plan.noeuds[a]["x"], plan.noeuds[b]["x"]]
                    terrains[i["id"]] = dict(x=cx, z=round(facade + p / 2, 2), width=l, depth=p, height=i["hauteur"], door=a, leave=b,
                                             queue=[round(v, 2) for u in pts for v in u], cour=cour, zone=z, front=facade)
                    fond = max(fond, facade + p + max(1.4, min(5.0, i["hauteur"] * OMBRE * 0.45)))
                    x += signe * (jeu + l + MARGE)
                # chaque parvis va jusqu'au milieu de l'intervalle avec son voisin, et couvre l'avenue d'un côté, la promenade de l'autre
                poses = [terrains[i["id"]] for i in rang[cote]]
                coupes = [AXE - signe * AVENUE / 2] + [((a["x"] + signe * a["width"] / 2) + (b["x"] - signe * b["width"] / 2)) / 2 for a, b in zip(poses, poses[1:])]
                coupes.append((min if signe < 0 else max)(promenades) + signe * RUE / 2 if poses else 0)
                for t, a, b in zip(poses, coupes, coupes[1:]):
                    t["west"], t["east"] = round(min(a, b), 2), round(max(a, b), 2)
            croix = plan.noeud(AXE, z_rue, pause=True)
            rue(z, xs, bas, promenades)
            plan.relier(precedent, croix, z, AVENUE)
            precedent, bas, z_rue = croix, z_rue, round(fond + RUE / 2 + 0.4, 2)

        # Le carrefour de fond ferme la boucle. Un parvis entre les rues signale le passage au quartier suivant.
        rue(z, [AXE], bas, promenades)
        croix = plan.noeud(AXE, z_rue, pause=True)
        if "promenade" in concept:
            # Réutiliser les nœuds déjà tracés. Les indices d’une sauvegarde
            # restent stables. Zéro signifie aucune halte dans un site antérieur.
            for x in promenades:
                plan.noeuds[plan.noeud(x, z_rue)]["rejoinPlusOne"] = croix + 1
        plan.relier(precedent, croix, z, AVENUE)
        gauche = min([AXE, *promenades]) - RUE
        droite = max([AXE, *promenades]) + RUE
        fin = z_rue + RUE / 2 + 0.4
        zones.append(dict(x0=round(min(gauche, -14), 1), x1=round(max(droite, 14), 1),
                          z0=round(debut, 1), z1=round(fin, 1)))
        precedent, debut, z_rue = croix, fin, round(z_rue + 2 * RUE, 2)
    # Append after all ordinary nodes so previously saved route indices keep their meaning.
    excursion = plan.noeud(8.35, TROTTOIR_Z)
    plan.relier(hall, excursion, 0)
    P = parkings.pour(concept)
    ouest, est, sud = P.reserve()
    x = round(AXE - parking.PIETONS, 2)
    demi = max(-min(z["x0"] for z in zones), max(z["x1"] for z in zones), est - ouest) + 26
    route = {}
    if P.neuf and not (concept["ambiance"].get("monde") or {}).get("dalle"):
        # la route longe le parking puis s'en va vers le sud des deux côtés : elle ne coupe plus le paysage du parc
        coude = max(parkings.COUDE + 2, -(x + ouest) + 5, x + est + 5)
        demi = max(demi, coude + parkings.COUDE * 1.45 + 58)
        route = dict(coude=round(coude, 1), rayon=parkings.COUDE, angle=parkings.ANGLE)
    if P.neuf:
        route |= dict(ouest=ouest, est=est, sud=sud)
    return dict(graine=graine, noeuds=plan.noeuds, aretes=plan.aretes, terrains=terrains, zones=zones,
                parking=dict(x=x, z=PARKING_Z, noeud=hall, navette=navette, excursion=excursion, route=ROUTE_Z, arret=ARRET,
                             demi=round(demi, 1), **route))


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
    utiles = {t["door"] for t in T.values()} | {t["leave"] for t in T.values()} | {carte["parking"]["navette"], carte["parking"]["noeud"], carte["parking"]["excursion"]}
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


def cadrage_depart(concept, carte, aspect=486 / 864, *, niveaux=None, camera=CAMERA):
    """Cadre de ParkGame.MakeView. Avant export, réserver l'enveloppe annoncée."""
    lacet, T, pk = math.radians(camera[1]), carte["terrains"], carte["parking"]
    c, s = math.cos(lacet), -math.sin(lacet)
    P = parkings.pour(concept)
    (a, b), sud = P.ouest_est(1), P.sud(1)
    ouverts = [T[i["id"]] for i in concept["installations"] if i.get("ouvert")]
    pente = math.radians(camera[0])
    sin, cos = math.sin(pente), math.cos(pente)
    volumes = [(t["x"], t["z"], t["width"], t["depth"], t["height"]) for t in ouverts]
    volumes.append((pk["x"] + (a+b)/2, pk["z"] + (sud+5.7)/2, b-a, 5.7-sud, 2))
    volumes.extend((q["x"], q["z"], *OFFICE) for q in carte.get("decor", []) if q["m"] == "point-information")
    gauche = bas = math.inf
    droite = haut = -math.inf
    for x, z, l, p, h in volumes:
        u, v = x*c + z*s, z*c - x*s
        du, dv = (l*abs(c)+p*abs(s))/2, (l*abs(s)+p*abs(c))/2
        gauche, droite = min(gauche, u-du), max(droite, u+du)
        bas, haut = min(bas, (v-dv)*sin), max(haut, (v+dv)*sin + h*cos)
    # Même sommet de vol que ParkGame.OpeningPeak, en axes Unity.
    for i in concept["installations"]:
        if not i.get("ouvert"):
            continue
        t = T[i["id"]]
        niveau = (niveaux or {}).get(i["id"], {})

        def sommet(volume, course=0):
            loin = (t["z"]*c - t["x"]*s + max(c*q[2] for q in volume)
                    + max(-s*q[0] for q in volume))
            return loin*sin + (volume[1][1]+course)*cos

        if niveau.get("volume"):
            haut = max(haut, sommet(niveau["volume"]))
        for m in niveau.get("mobiles", ()):
            if m["sorte"] == "elevation" and m.get("volume"):
                haut = max(haut, sommet(m["volume"], m["vitesse"]))
    large = max(29, droite-gauche+1.6, (haut-bas)*aspect/.795)
    u, v = (gauche+droite)/2, ((haut+bas)/2 - .012*large/aspect)/sin
    return c*u-s*v, s*u+c*v, large


def marge_laterale(cadrage, x, z, rayon):
    """Marge en mètres avant de couper le disque à gauche ou à droite de la vue."""
    x0, z0, largeur = cadrage
    cap = math.radians(CAMERA[1])
    return largeur / 2 - abs((x - x0) * math.cos(cap) - (z - z0) * math.sin(cap)) - rayon


def premier_ecran(concept, carte, aspect=486 / 864):
    """Débord, en fraction d'écran, des bâtiments ouverts et du parking."""
    T, pk = carte["terrains"], carte["parking"]
    lacet = math.radians(CAMERA[1])
    c, s = math.cos(lacet), -math.sin(lacet)
    a, b = parkings.pour(concept).ouest_est(1)
    ouverts = [T[i["id"]] for i in concept["installations"] if i.get("ouvert")]
    x0, z0, large = cadrage_depart(concept, carte, aspect)
    haut = large / aspect / math.sin(math.radians(CAMERA[0]))
    vue = lambda x, z: (0.5 + ((x - x0) * c + (z - z0) * s) / large, 0.5 + (-(x - x0) * s + (z - z0) * c) / haut)
    trop = 0
    for t in ouverts:
        for sg in (-0.5, 0.5):
            u = vue(t["x"] + sg * t["width"], t["z"])[0]
            trop += max(0, 0.01 - u, u - 0.99)
        v = vue(t["x"], t["z"])[1]
        trop += max(0, 0.13 - v, v - 0.91)
    for x in (a + 1.5, b - 1.5):
        u, v = vue(pk["x"] + x, pk["z"] - 2)
        trop += max(0, 0.01 - u, u - 0.99, 0.12 - v)
    return trop


def _note(concept, carte, m):
    """composition : équilibre gauche/droite, compacité, services près des activités, variété des voisins"""
    T, roles = carte["terrains"], {i["id"]: i["role"] for i in concept["installations"]}
    services = [t for k, t in T.items() if roles[k] in ("toilet", "food", "drink")]
    act = [t for k, t in T.items() if roles[k] == "activity"]
    loin = sum(min((math.hypot(a["x"] - s["x"], a["z"] - s["z"]) for s in services if s["zone"] <= a["zone"]), default=80) for a in act) / max(1, len(act))
    poids = abs(sum(t["x"] * t["width"] * t["depth"] for t in T.values())) / sum(t["width"] * t["depth"] for t in T.values())
    voisins = sum(1 for a in T for b in T if a < b and roles[a] == roles[b] != "activity" and math.hypot(T[a]["x"] - T[b]["x"], T[a]["z"] - T[b]["z"]) < 16)
    return m["longueur"] * 0.35 + m["largeur"] * 0.3 + loin * 0.5 + poids * 1.6 + voisins * 6 + m["chemins_caches"] * 120 + m["detour_max"] * 6 + premier_ecran(concept, carte) * 400


def entrees(concept):
    """Entrées de la carte. Conserver les choix de parking, relief, décor et
    dimensions ; ignorer uniquement les réglages commerciaux et sonores.
    La fabrication concept reste contrôlée avant le calcul."""
    resultat = {k: v for k, v in concept.items()
                if k not in ("installations", "sons", "duree_h", "premier_choix", "arrivees")}
    resultat["installations"] = [
        {k: v for k, v in i.items() if k not in ("prix", "attrait", "accroche")}
        for i in concept.get("installations", [])
    ]
    return resultat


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
    defauts = verifier_decor(carte)
    if defauts:
        raise Refus("Décor à corriger", defauts)
    return carte


# -------------------------------------------------------------------- décor
OFFICE = (5.1, 5.2, 4.5)      # emprise du bâtiment d'accueil (atelier/offices.py) : largeur, profondeur, hauteur
RAYON_OFFICE = 2.75           # disque réservé autour de lui sur la carte
TAILLES = dict(arbre=(1.5, 4.2), arbuste=(0.7, 0.9), rocher=(0.9, 0.9), fleur=(0.6, 0.4), banc=(1.0, 0.9), lampe=(0.4, 2.8),
               poubelle=(0.4, 0.9), objet=(1.3, 2.4), repere=(7.0, 9.5), monument=(1.75, 4.2), parterre=(1.5, 0.7))     # rayon au sol, hauteur


def allees(segs):
    """réunit les tronçons d'une même allée, coupée à chaque porte de bâtiment"""
    reste, sortie = [(tuple(a), tuple(b), w, zone) for a, b, w, zone in segs if math.dist(a, b) > .01], []
    while reste:
        a, b, w, zone = reste.pop(0)
        change = True
        while change:
            change = False
            for q in reste:
                bouts = [(p, o) for p in (a, b) for o, v in ((q[1], q[0]), (q[0], q[1])) if math.dist(p, v) < .01]
                if q[3] != zone or not bouts:
                    continue
                p, o = bouts[0]
                loin = b if p == a else a
                u, v = (p[0] - loin[0], p[1] - loin[1]), (o[0] - p[0], o[1] - p[1])
                if abs(u[0] * v[1] - u[1] * v[0]) < 1e-3 * math.hypot(*u) * math.hypot(*v) and u[0] * v[0] + u[1] * v[1] > 0:
                    a, b, w = loin, o, max(w, q[2])
                    reste.remove(q)
                    change = True
                    break
        sortie.append((a, b, w, zone))
    return sortie


def semer(concept, carte):
    """arbres en lisière, petits éléments près des allées. Rien sur un chemin, une file, une place de parking, ni devant."""
    r = random.Random(carte["graine"] * 7 + 1)
    N, decor, pris = carte["noeuds"], [], []
    segs = [((N[e["a"]]["x"], N[e["a"]]["z"]), (N[e["b"]]["x"], N[e["b"]]["z"]), e["width"] / 2, e["zone"]) for e in carte["aretes"]]
    cours = [(t["x"] - t["width"] / 2, t["x"] + t["width"] / 2, t["front"] - t["cour"], t["z"] + t["depth"] / 2) for t in carte["terrains"].values()]
    cours += [(t["west"], t["east"], t["front"] - t["cour"], t["front"]) for t in carte["terrains"].values()]
    choix = themes.decor(concept["ambiance"])
    quartiers = concept["ambiance"].get("quartiers") or []

    def famille_de(famille, zone):
        """modèles de ce quartier, sinon ceux du parc : deux quartiers n'ont pas les mêmes bancs ni les mêmes massifs"""
        if 0 <= zone < len(quartiers) and quartiers[zone].get(famille):
            return quartiers[zone][famille]
        return choix["lisiere" if zone < 0 and famille == "arbre" else famille]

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
        decor.append(dict(m=r.choice(famille_de(famille, zone)), x=round(x, 2), z=round(z, 2), r=round(r.uniform(0, 360) if cap is None else cap), s=round(s, 2), zone=zone, rayon=round(rayon * s, 2)))
        return True

    # Le pavillon est réservé avant le mobilier et la végétation, à portée de l’entrée.
    entree = next(i for i in concept["installations"] if i["role"] == "entrance")
    porte = carte["terrains"][entree["id"]]
    accueil = carte["zones"][0]
    rayon = RAYON_OFFICE
    cote = porte["width"] / 2 + rayon + .45
    cadre = cadrage_depart(concept, carte)
    emplacements = [(round(porte["x"] + dx, 2), round(porte["z"] + dz, 2))
                    for dx in (cote, -cote, cote + 2, -cote - 2) for dz in (0, -2.5, 2.5, -4, 4)]
    # Préférer un pavillon entièrement visible. Préserver l’ordre initial à visibilité égale.
    emplacements.sort(key=lambda p: marge_laterale(cadre, *p, rayon) < 0)
    for x, z in emplacements:
        if not (accueil["x0"] + rayon <= x <= accueil["x1"] - rayon
                and accueil["z0"] + rayon <= z <= accueil["z1"] - rayon
                and libre(x, z, rayon, OFFICE[2] * .6)):
            continue
        pris.append((x, z, rayon))
        decor.append(dict(m="point-information", x=x, z=z, r=0, s=1, zone=0, rayon=rayon))
        break

    else:
        raise Refus("Accueil sans point d’information", ["Libérer une emprise près du guichet avant de semer le décor."])

    # Gabarits du mobilier permanent de ParkArrival, avant la dispersion des arbres.
    for sens in (-1, 1):
        pris.append((porte["x"] + sens*(porte["width"]/2+1.62), porte["front"]-2.5, 3.15))
    # Repère propre à un quartier : il reste quand le terrain s'ouvre, contrairement au décor des parcelles fermées.
    for zone, q in enumerate(quartiers):
        if zone < len(carte["zones"]) and q.get("monument"):
            b = carte["zones"][zone]
            milieu = ((b["x0"] + b["x1"]) / 2, b["z0"] + .88 * (b["z1"] - b["z0"]))      # au fond du quartier : l'avant porte déjà le pavillon de service
            points = [(b["x0"] + 2 + .5 * i, b["z0"] + 2 + .5 * j) for i in range(int(2 * (b["x1"] - b["x0"] - 4)) + 1) for j in range(int(2 * (b["z1"] - b["z0"] - 4)) + 1)]
            points.sort(key=lambda p: math.dist(p, milieu))
            if not any(poser("monument", x, z, zone, cap=0, echelle=1) for x, z in points):
                raise Refus("Repère de quartier sans place", [f"{q['monument'][0]} · agrandir une pelouse de la zone {zone + 1} ou retirer ce repère"])
    # mobilier : le long des allées, des deux côtés, tourné vers le passage. Un banc a toujours un massif contre lui.
    bouge = random.Random(carte["graine"] * 17 + 3) if any(q.get("parterre") for q in quartiers) else None      # tirage à part
    for a, b, w, zone in allees(segs):
        l = math.dist(a, b)
        ux, uz = (b[0] - a[0]) / l, (b[1] - a[1]) / l
        def border(famille, t, c):
            e = w + TAILLES[famille][0] + 0.2      # le bord de l'objet reste à 20 cm du passage, quelle que soit sa taille
            return poser(famille, a[0] + ux * t - uz * c * e, a[1] + uz * t + ux * c * e, zone, cap=math.degrees(math.atan2(uz * c, -ux * c)), echelle=1)
        for k in range(int(l // 4.5)):
            t, c = 2.25 + k * 4.5, 1 if k % 2 else -1
            famille = ("lampe", "banc", "objet", "lampe", "banc", "poubelle")[(k + zone) % 6]
            if bouge and famille != "lampe":      # les lampes gardent leur pas ; le reste respire, sans intervalle régulier
                t += bouge.uniform(-1.5, 1.5)
                if bouge.random() < .3:
                    continue
            if (border(famille, t, c) or border(famille, t, -c)) and famille == "banc":
                border("fleur", t + 1.8, c) or border("fleur", t - 1.8, c)
    f = random.Random(carte["graine"] * 13 + 5)      # tirage à part : un jeu sans parterre garde son semis

    def jeu(x, z):
        m = min((distance_segment(x, z, *a, *b) - w for a, b, w, _ in segs), default=9)
        for c in cours:
            m = min(m, math.hypot(max(c[0] - x, 0, x - c[1]), max(c[2] - z, 0, z - c[3])))
        return min([m] + [math.hypot(x - a, z - b) - q for a, b, q in pris])
    # grands massifs ronds, facultatifs : ils tiennent le milieu des pelouses, avant que le petit décor ne les morcelle
    for i, q in enumerate(carte["zones"]):
        if i < len(quartiers) and quartiers[i].get("parterre"):
            R, essais = TAILLES["parterre"][0], [(x, z) for x in _pas(q["x0"] + 2, q["x1"] - 2, .8) for z in _pas(q["z0"] + 2, q["z1"] - 2, .8)]
            f.shuffle(essais)
            for x, z in essais:
                e = min(1.3, (jeu(x, z) - .35) / R)
                if e >= .75 and all(math.hypot(x - o["x"], z - o["z"]) > 5 for o in decor if o["zone"] == i and o["m"] in quartiers[i]["parterre"]):
                    poser("parterre", x, z, i, echelle=e)
    # végétation : dense en lisière et derrière les bâtiments, basse près des allées
    for i, q in enumerate(carte["zones"]):
        surface = (q["x1"] - q["x0"]) * (q["z1"] - q["z0"])
        for famille, n in (("arbre", surface / 26), ("objet", surface / 170), ("rocher", surface / 95), ("arbuste", surface / 24), ("fleur", surface / 26)):
            for _ in range(int(n)):
                for _ in range(5):
                    if poser(famille, r.uniform(q["x0"], q["x1"]), r.uniform(q["z0"], q["z1"]), i):
                        break
    x0, x1 = min(q["x0"] for q in carte["zones"]), max(q["x1"] for q in carte["zones"])
    z0, z1 = carte["zones"][0]["z0"] + 4, carte["zones"][-1]["z1"]
    # grands reliefs propres à l'univers, facultatifs : posés avant la couronne, assez loin pour que le terrain ne les atteigne jamais
    if choix.get("repere"):
        rr = TAILLES["repere"][0]
        n = max(2, int((z1 - z0) / 21))
        for k in range(n):
            for cote in (-1, 1):
                e, recul = r.uniform(0.75, 1.15), 5 + r.uniform(0, 3) + 5 * (k % 2)
                z = z0 + rr * e + 5 + (k + (0.25 if cote < 0 else 0.7)) * (z1 - z0) / n
                # le bord du terrain à cette hauteur, zones voisines comprises
                pres = [q for q in carte["zones"] if q["z0"] < z + rr * e + 5 and q["z1"] > z - rr * e - 5] or carte["zones"]
                bord = min(q["x0"] for q in pres) - recul - rr * e if cote < 0 else max(q["x1"] for q in pres) + recul + rr * e
                poser("repere", bord, z, -1, echelle=e)
        for k in range(max(2, int((x1 - x0) / 17))):
            e = r.uniform(0.9, 1.3)
            poser("repere", x0 + 4 + k * 17 + r.uniform(-2, 2), z1 + 9 + rr * e + 6 * (k % 2), -1, echelle=e)
    # couronne d'arbres autour du parc : elle ferme la composition
    for k in range(int((z1 - z0) / 2.3)):
        z = z0 + k * 2.3
        zone = next((i for i, q in enumerate(carte["zones"]) if z < q["z1"]), len(carte["zones"]) - 1)
        for x in (x0, x1):
            for j in range(3):
                poser("arbre", x + (-1 if x == x0 else 1) * (j * 2.9 + r.uniform(0, 1.6)), z + r.uniform(-1, 1), -1 if j else zone)
    for k in range(int((x1 - x0) / 2.6)):
        for j in range(3):
            poser("arbre", x0 + k * 2.6 + r.uniform(-1, 1), z1 + 2 + j * 2.8 + r.uniform(-1, 1), -1)
    # dernier passage : aucune pelouse ne reste nue entre deux allées. Le plus grand vide reçoit un massif, puis le suivant.
    for i, q in enumerate(carte["zones"]):
        vides = {(x, z): j for x in _pas(q["x0"] + .8, q["x1"] - .8, .8) for z in _pas(q["z0"] + .8, q["z1"] - .8, .8) if (j := jeu(x, z)) > .8}
        while vides and max(vides.values()) > .8:
            (x, z), j = max(vides.items(), key=lambda e: (e[1], e[0]))
            famille = "arbuste" if f.random() < .62 else "fleur"
            s = min(1.45, (j - .16) / TAILLES[famille][0])
            if s < .8 or not poser(famille, x, z, i, echelle=s):
                del vides[x, z]
                continue
            vides = {p: v for p, d in vides.items() if (v := min(d, math.dist(p, (x, z)) - TAILLES[famille][0] * s)) > .8}
    return decor


def _pas(a, b, pas):
    return [round(a + pas * k, 2) for k in range(int((b - a) / pas) + 1)]


def verifier_decor(carte):
    """aucun objet dans un chemin, un bâtiment, un parvis, la route ou un autre objet, mesuré sur son rayon réel"""
    d, N, D = [], carte["noeuds"], carte["decor"]
    ecart = lambda x, z, x0, x1, z0, z1: math.hypot(max(x0 - x, 0, x - x1), max(z0 - z, 0, z - z1))
    for k, o in enumerate(D):
        x, z, rayon, ou = o["x"], o["z"], o["rayon"], f"{o['m']} en {o['x']}, {o['z']}"
        if any(distance_segment(x, z, N[e["a"]]["x"], N[e["a"]]["z"], N[e["b"]]["x"], N[e["b"]]["z"]) < e["width"] / 2 + rayon - 0.02 for e in carte["aretes"]):
            d.append(f"{ou} : posé sur un chemin")
        for nom, t in carte["terrains"].items():
            if ecart(x, z, t["x"] - t["width"] / 2, t["x"] + t["width"] / 2, t["front"] - t["cour"], t["z"] + t["depth"] / 2) < rayon - 0.02:
                d.append(f"{ou} : rentre dans {nom}")
            if ecart(x, z, t["west"], t["east"], t["front"] - t["cour"], t["front"]) < rayon - 0.02:
                d.append(f"{ou} : sur le parvis de {nom}")
        if z - rayon < ROUTE_Z + DEMI_ROUTE:
            d.append(f"{ou} : sur la route ou le parking")
        if any(math.hypot(x - q["x"], z - q["z"]) < rayon + q["rayon"] - 0.02 for q in D[k + 1:]):
            d.append(f"{ou} : rentre dans un autre objet")
    return d


def dessin(carte, chemin, concept=None):
    """plan de contrôle en SVG, vu du dessus"""
    Z = carte["zones"]
    x0, x1 = min(z["x0"] for z in Z) - 10, max(z["x1"] for z in Z) + 10
    k = carte["parking"]
    z0, z1 = PARKING_Z + k.get("sud", -7) - 6, Z[-1]["z1"] + 10
    N, s = carte["noeuds"], []
    Y = lambda z: z1 - z
    for i, q in enumerate(Z):
        s.append(f'<rect x="{q["x0"]}" y="{Y(q["z1"])}" width="{q["x1"] - q["x0"]}" height="{q["z1"] - q["z0"]}" fill="{("#cfe8bd", "#c3e2d6", "#e6dfbd", "#d9d3ea")[i % 4]}"/>')
    if "coude" in k:
        c, r = k["coude"], k["rayon"]
        fin = z0 - 5
        s.append(f'<path d="M {-c - r} {Y(fin)} V {Y(ROUTE_Z - r)} A {r} {r} 0 0 1 {-c} {Y(ROUTE_Z)} H {c} A {r} {r} 0 0 1 {c + r} {Y(ROUTE_Z - r)} V {Y(fin)}" fill="none" stroke="#667" stroke-width="{2 * DEMI_ROUTE}"/>')
        x0, x1 = min(x0, -c - r - 5), max(x1, c + r + 5)
    else:
        s.append(f'<rect x="{x0}" y="{Y(ROUTE_Z + DEMI_ROUTE)}" width="{x1 - x0}" height="{2 * DEMI_ROUTE}" fill="#667"/>')
    for e in carte["aretes"]:
        a, b = N[e["a"]], N[e["b"]]
        s.append(f'<line x1="{a["x"]}" y1="{Y(a["z"])}" x2="{b["x"]}" y2="{Y(b["z"])}" stroke="#e8c999" stroke-width="{e["width"]}" stroke-linecap="round"/>')
    P = parkings.pour(concept) if concept else parkings.Classique()
    ouest, est, sud = P.reserve()
    s.append(f'<rect x="{k["x"] + ouest}" y="{Y(k["z"] + 5.2)}" width="{est - ouest}" height="{5.2 - sud}" fill="#8a94a6"/>')
    for q in P.donnees(10):                              # une voiture garée : son point d'arrêt et la direction de son dernier mètre
        (ax, _, az), (x, y, z) = q["arrive"][-6:-3], q["arrive"][-3:]
        cap = math.degrees(math.atan2(x - ax, z - az))
        s.append(f'<rect x="-.74" y="-1.48" width="1.48" height="2.96" transform="translate({k["x"] + x},{Y(k["z"] + z)}) rotate({cap:.1f})" fill="{"#8fb3d9" if y < -1 else ("#dfe5ee", "#f3d28a", "#f2a7a0")[min(2, int(y // 2))]}" opacity=".8"/>')
        w = q["walk"]
        s.append('<polyline points="' + " ".join(f"{k['x'] + w[i]:.2f},{Y(k['z'] + w[i + 2]):.2f}" for i in range(0, len(w), 3)) + '" fill="none" stroke="#e8c999" stroke-width=".25"/>')
    for o in carte["decor"]:
        s.append(f'<circle cx="{o["x"]}" cy="{Y(o["z"])}" r="{o["rayon"] if o.get("rayon", 0) > 2.5 else 0.9 * o["s"]}" fill="#4f8f55" opacity=".55"/>')
    for k, t in carte["terrains"].items():
        s.append(f'<rect x="{t["x"] - t["width"] / 2}" y="{Y(t["z"] + t["depth"] / 2)}" width="{t["width"]}" height="{t["depth"]}" fill="#e2694a" stroke="#7a2f1d" stroke-width=".15"/>')
        q = t["queue"]
        s.append('<polyline points="' + " ".join(f"{q[i]},{Y(q[i + 1])}" for i in range(0, len(q), 2)) + '" fill="none" stroke="#2b5fa8" stroke-width=".3"/>')
        s.append(f'<text x="{t["x"]}" y="{Y(t["z"])}" font-size="1.3" text-anchor="middle" fill="#fff">{k}</text>')
    l, h = x1 - x0, z1 - z0
    chemin.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{x0} 0 {l} {h}" width="{l * 9:.0f}" height="{h * 9:.0f}"><rect x="{x0}" width="{l}" height="{h}" fill="#a9cf95"/>{"".join(s)}</svg>', encoding="utf-8")
