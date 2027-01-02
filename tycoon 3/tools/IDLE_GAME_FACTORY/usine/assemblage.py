"""Rassemble concept, carte, fiches des modèles et prix en un seul Site.json (schéma 2), lu tel quel par le jeu."""
import math

from . import parking, parkings
from atelier.escales import choix
from .conception import MODES

VITESSE = {"entrance": "Caissiers", "activity": "Animateurs", "change": "Entretien", "food": "Cuisine", "drink": "Service", "toilet": "Entretien",
           "rest": "Entretien", "shop": "Vendeurs"}
TARIF = {"entrance": "Tarif", "activity": "Qualité", "change": "Casiers", "food": "Recettes", "drink": "Recettes", "toilet": "Confort",
         "rest": "Confort", "shop": "Collection"}
SONS = {"entrance": "caisse", "activity": "activite", "change": "tissu", "food": "repas", "drink": "boisson", "toilet": "eau", "rest": "calme", "shop": "caisse"}
NAVETTE = ((0, 0), (4, 44), (5, 43), (6, 42), (8, 41), (9, 40), (10, 40), (12, 39), (14, 38), (16, 38))     # (sièges, secondes) par niveau du parking : horaires de retour, admissions espacées dans le moteur
INTERVALLE = (8, 34)      # secondes entre deux voitures : parking vide, parking presque plein
CRANS = 4      # améliorations de personnel et de qualité par installation


def places_provisoires(i, q):
    """tant que le modèle n'existe pas, un circuit garde ses vraies voies pour que la cadence simulée soit juste"""
    if i["mode"] != "circuit":
        return []
    l, p = i["emprise"]
    voies = q.get("voies", 1)
    sortie = []
    for k in range(q["places"]):
        x = round(((k % voies + 0.5) / voies - 0.5) * l * 0.6, 2)
        sortie.append(dict(lane=k % voies, mode="circuit", pose="assis", cap=0, ride=[x, 0, round(p * 0.4, 2), x, 0, round(-p * 0.4, 2)]))
    return sortie


def objectifs(c):
    """une suite courte qui apprend le jeu puis accompagne les ouvertures"""
    inst = [i for i in c["installations"] if not i.get("ouvert")]
    entree = next(i for i in c["installations"] if i["role"] == "entrance")
    premiere = next(i for i in c["installations"] if i.get("ouvert") and i["role"] == "activity")
    liste = [dict(label=f"Construire · {i['titre']}", kind="level", target=i["id"], count=1) for i in inst if i["zone"] == 0][:2]
    liste += [dict(label=f"{premiere['titre']} · niveau 2", kind="level", target=premiere["id"], count=2),
              dict(label="Accueillir 100 passages", kind="served", count=100),
              dict(label=f"{entree['titre']} · niveau 2", kind="level", target=entree["id"], count=2),
              dict(label="Agrandir le parking", kind="parking", count=2)]
    for z, zone in enumerate(c["zones"]):
        if z:
            liste.append(dict(label=f"Ouvrir · {zone['titre']}", kind="zone", count=z + 1))
            liste += [dict(label=f"Construire · {i['titre']}", kind="level", target=i["id"], count=1) for i in inst if i["zone"] == z and i.get("vedette")]
            liste.append(dict(label=f"Accueillir {(400, 1500, 4000, 9000, 16000, 25000)[z - 1]} passages", kind="served", count=(400, 1500, 4000, 9000, 16000, 25000)[z - 1]))
    liste.append(dict(label="Tout ouvrir", kind="open", count=len(c["installations"])))
    for i in inst:
        if i.get("vedette"):
            liste.append(dict(label=f"{i['titre']} · niveau {len(i['paliers'])}", kind="level", target=i["id"], count=len(i["paliers"])))
    for g in liste:
        g.setdefault("target", "")
        g["reward"] = 10
        g["label"] = g["label"][:44]
    return liste


ALLURE = {"glisse": (1.3, 6.5), "bouee": (0.3, 1.4), "piste": (0.8, 7), "nage": (0.1, 0.8), "jeu": (0.1, 1.7)}     # m/s crédibles sur le trajet du modèle
CROISIERE = {"nage": 0.26, "jeu": 0.7, "bouee": 0.7, "piste": 3}     # m/s, quand le trajet est une boucle que l'on peut refaire


def longueur(place):
    r = [place["ride"][j:j + 3] for j in range(0, len(place["ride"]), 3)]
    return sum(math.dist(a, b) for a, b in zip(r, r[1:]))


def boucle(place):
    return longueur(place) > 1 and math.dist(place["ride"][:3], place["ride"][-3:]) < 0.06


def tours(place, secondes):
    """un long séjour refait la boucle au lieu de la parcourir au ralenti"""
    if place.get("mode") in ("elevation", "manege"):
        # Le tracé d'un mobile décrit déjà le cycle complet, tours compris.
        return 1
    return max(1, round(secondes * CROISIERE.get(place.get("mode"), 1) / longueur(place))) if boucle(place) else 1


def duree(i, k, facteur, places=()):
    """l'ajustement grandit avec le niveau (un grand bassin retient plus longtemps) et reste crédible : durées du mode, vitesse réelle sur le trajet"""
    q, (_, court, long_, _) = i["paliers"][k - 1], MODES[i["mode"]]
    f = 1 + (facteur - 1) * (k - 1) / max(1, len(i["paliers"]) - 1)
    s = max(court, min(long_, i.get("duree_max", long_), q["duree"] * f))     # duree_max : un geste d'atelier reste un geste, même au dernier niveau
    rapide = 1 - 0.07 * CRANS                 # les améliorations de personnel raccourcissent encore
    for p in places:
        if p.get("mode") in ALLURE and len(p["ride"]) > 3 and not boucle(p):
            lent, vite = ALLURE[p["mode"]]
            if str(p.get("prop") or "").startswith("kart"):
                lent = max(lent, 3.0)         # un kart court : remplir la piste ne doit jamais le mettre au pas
            s = max(longueur(p) / (vite * rapide), min(longueur(p) / lent, s))
    return round(s, 1)


def tarif_unitaire(prix, coefficient=1):
    """Le plancher d’une pièce concerne seulement les tarifs strictement positifs."""
    return 0 if prix == 0 else max(1, round(prix * coefficient))


def cout_choix(concept):
    """Nombre de billets au prix du guichet au niveau déjà ouvert (ParkSession.Fare)."""
    entree = next(i for i in concept["installations"] if i["role"] == "entrance")
    base = tarif_unitaire(entree["prix"])
    billet = round(base * (10 + 3 * (entree["ouvert"] - 1)) / 10)
    return concept.get("premier_choix", {}).get("billets", 2) * billet


def affluence(c):
    """assez de visiteurs pour que les attractions finies vivent et que le dernier parking tourne, sans dépasser ce qu'un téléphone
    peut animer. Un plafond trop bas laisse les voitures dehors et les navettes vides : il suit aussi les places de parking."""
    activites = sum(i["paliers"][-1]["places"] for i in c.get("installations", []) if i.get("role") == "activity" and i.get("paliers"))
    annonce = ((c.get("parking") or {}).get("terrain") or {}).get("visiteurs") or 0      # le parking est dimensionné dessus : le jeu aussi
    return max(150, min(240, max(annonce, round(1.35 * activites))))


def assembler(c, carte, fiches=None, prix=None):
    """fiches : {id: {niveau: [places]}} lues sur les modèles exportés ; prix : résultat du banc d'équilibrage"""
    fiches, prix = fiches or {}, prix or {}
    tarifs = prix.get("installations", {})
    pente = prix.get("pente", 1)          # moins de 1 : les dernières zones rapportent un peu moins, pour des recettes qui ne s'emballent pas
    T = carte["terrains"]
    inst = []
    for i in c["installations"]:
        t, cout = T[i["id"]], tarifs.get(i["id"], {})
        montant = tarif_unitaire(i["prix"], pente ** (i["zone"] / max(1, len(c["zones"]) - 1)))
        # Conserver les indices de qualité des anciennes sauvegardes. Une halte
        # gratuite ne vend aucun cran de tarif, y compris avec un vieux prix.json.
        qualite = cout.get("tarif", [0] * CRANS) if montant else [0] * CRANS
        niveaux = []
        for k, q in enumerate(i["paliers"], 1):
            place = fiches.get(i["id"], {}).get(str(k)) or places_provisoires(i, q)
            s = duree(i, k, prix.get("durees", {}).get(i["id"], 1), place)
            if niveaux:                       # agrandir sert toujours plus de monde, surtout au premier achat
                avant = niveaux[-1]
                s = max(MODES[i["mode"]][1], min(s, round(avant["seconds"] * q["places"] / avant["slots"] * (0.88 if k == 2 else 0.97), 1)))
            place = [dict(p, laps=tours(p, s)) for p in place]
            niveaux.append(dict(stage=q["nom"], benefit=q["apport"], cost=(cout.get("niveaux") or [0] * 10)[k - 1], slots=q["places"], queue=q["file"],
                                seconds=s, headway=q.get("intervalle", MODES["circuit"][3]) if i["mode"] == "circuit" else MODES[i["mode"]][3],
                                workSeconds=1.5 + 1.5 * k, store=i.get("donne", {}).get("reserve", 0) * (k - 1), places=place))
        inst.append(dict(id=i["id"], label=i["titre"], activity=i["action"], unit=i["unite"], role=i["role"], requires=i.get("requis", ""),
                         sound=i.get("son", SONS[i["role"]]), zone=i["zone"], door=t["door"], leave=t["leave"], openLevel=i.get("ouvert", 0), fare=montant,
                         x=t["x"], z=t["z"], width=t["width"], depth=t["depth"], west=t["west"], east=t["east"], height=t["height"], appeal=round(i["attrait"] * prix.get("attraits", {}).get(i["id"], 1), 3),
                         batch=i["mode"] == "groupe", wear=bool(i.get("tenue")), boardSeconds=max(4, i["paliers"][0].get("intervalle", 8)),
                         takes=i.get("prend", {}).get("bien", ""), takesCount=i.get("prend", {}).get("nombre", 0), gives=i.get("donne", {}).get("bien", ""), givesCount=i.get("donne", {}).get("nombre", 0),
                         queue=t["queue"], levels=niveaux, speedCosts=cout.get("vitesse", [0] * CRANS), fareCosts=qualite,
                         speedLabel=i.get("personnel", VITESSE[i["role"]]), fareLabel=i.get("qualite", TARIF[i["role"]])))
    p, pk = c["parking"], carte["parking"]
    P = parkings.pour(c)
    noms = p.get("noms") or P.noms
    paliers = [dict(stage=noms[k], stalls=P.capacite(k + 1), cost=(prix.get("parking") or [0] * 10)[k], shuttleSeats=NAVETTE[k][0], shuttleSeconds=NAVETTE[k][1],
                    workSeconds=3 + 1.5 * k, west=P.ouest_est(k + 1)[0], east=P.ouest_est(k + 1)[1], places=P.donnees(k + 1)) for k in range(len(parking.NIVEAUX))]
    if P.neuf:
        for n, niveau in enumerate(paliers, 1):
            niveau.update(south=P.sud(n), pits=[v for f in P.fosses(n) for v in f], clearings=[v for f in P.clairieres(n) for v in f])
        if P.parvis_integre:
            paliers[0]["modelForecourt"] = True
    route = dict(bendFrom=pk["coude"], bendRadius=pk["rayon"], bendAngle=pk["angle"]) if "coude" in pk else {}
    zones = []
    for z, (q, r) in enumerate(zip(c["zones"], carte["zones"])):
        avant = sum(1 for i in c["installations"] if i["zone"] < z)
        zones.append(dict(id=f"zone-{z + 1}", label=q["titre"], tagline=q["accroche"], cost=(prix.get("zones") or [0] * 10)[z],
                          needOpen=max(0, avant - 1), x0=r["x0"], x1=r["x1"], z0=r["z0"], z1=r["z1"]))
    but = prix.get("objectifs") or objectifs(c)
    a = {**c.get("arrivees", {}), **prix.get("arrivees", {})}
    event = choix(c)
    marche = c.get("promenade")
    promenade = (dict(strollEvery=marche["frequence"], strollExtraSeconds=marche["supplement_s"])
                 if marche else {})
    return dict(eventName=event["titre"], eventIcon=event["icone"], eventReason=event["raison"], schema=2, id=c["id"], title=c["titre"], theme=c["theme"], currency=c.get("monnaie", "pièces"), startingCoins=prix.get("depart", 100),
                offlineLimitSeconds=7200, offlineRate=0.2, walkSpeed=1.48, maxVisitors=a.get("visiteurs", affluence(c)),
                arrival=dict(gapMin=a.get("intervalle", INTERVALLE)[0], gapMax=a.get("intervalle", INTERVALLE)[1], busShare=min(0.15, a.get("navette", 0.15)),
                             appealGain=a.get("attrait", 0.11), groupMin=1, groupMax=4),
                parking=dict(label=p.get("titre", "Parking"), x=pk["x"], z=pk["z"], roadZ=pk["route"], roadWidth=6.6, roadHalf=pk["demi"], carSpeed=7, lotSpeed=3.6,
                             coachNode=pk["excursion"], node=pk["noeud"], shuttleNode=pk["navette"], shuttleX=pk["arret"], **route, levels=paliers),
                goods=[dict(id=b["id"], label=b["titre"], icon=b["icone"], color=b["couleur"], start=b["depart"], room=b["place"]) for b in c.get("biens", [])],
                zones=zones, facilities=inst, nodes=carte["noeuds"], edges=carte["aretes"], goals=but,
                season=dict(incomePercent=50, pricePercent=7), **promenade)
