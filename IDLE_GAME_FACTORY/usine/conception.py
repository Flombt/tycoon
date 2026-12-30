"""Contrôle de concept.json : le jeu doit être cohérent, varié et physiquement possible avant de coûter quoi que ce soit."""
import re

from .commun import Refus
from .parkings import selection
from atelier.escales import defauts as defauts_escale
from atelier import themes, traces

ROLES = {"entrance", "activity", "change", "food", "drink", "toilet", "rest", "shop"}

# Bornes physiques par façon d'utiliser le lieu : (places max, durée min, durée max, intervalle min entre deux départs).
# Une amélioration ne peut pas sortir de ces limites, même si l'économie le demande.
MODES = {
    "guichet": (6, 2, 25, 0.8),      # un client par comptoir
    "poste": (16, 4, 90, 0.8),       # tables, cabines, transats : chacun sa place
    "libre": (30, 12, 180, 0.8),     # bassin, aire de jeux : on entre et on sort quand on veut
    "circuit": (12, 5, 60, 2.0),     # toboggan, parcours : départs espacés sur la même voie
    "groupe": (32, 8, 90, 0.5),      # manège, vagues, spectacle : tout le monde part ensemble
}
SECONDES_PAR_PLACE = {"libre": 1.6, "groupe": 1.1, "poste": 1.6, "circuit": 1.2, "guichet": 1.2}   # m² minimum par personne


def identifiant(valeur):
    return isinstance(valeur, str) and re.fullmatch(r"[a-z][a-z0-9-]{0,47}", valeur) is not None


SERVICES = ("change", "food", "drink", "shop", "rest")


def _payant(i):
    return isinstance(i.get("prix"), (int, float)) and i["prix"] > 0 and len(i.get("paliers", [])) >= 2


def _service(i, requis):
    return (i.get("role") in SERVICES and _payant(i)
            and (i.get("role") != "change" or i.get("id") in requis))


def ouverture(concept):
    """Compléter le départ avant le plan, les objectifs et les prix. Garder les indices publiés."""
    lieux = concept.get("installations", [])
    if not lieux or not all(isinstance(i, dict) for i in lieux):
        return concept
    ouverts = {i.get("id") for i in lieux if i.get("ouvert")}
    requis = {i.get("requis") for i in lieux if i.get("ouvert") and i.get("role") == "activity"}
    if any(i.get("ouvert") and _service(i, requis) for i in lieux):
        return concept
    candidats = [i for i in lieux if i.get("zone") == 0 and _service(i, requis)
                 and (not i.get("requis") or i["requis"] in ouverts)]
    if not candidats:
        return concept
    choix = min(candidats, key=lambda i: (i.get("id") not in requis, SERVICES.index(i["role"])))
    return {**concept, "installations": [{**i, "ouvert": 1} if i is choix else i for i in lieux]}


def controler(c):
    """Renvoie la liste des défauts. Vide = concept accepté."""
    d = []
    dire = d.append
    for cle in ("id", "titre", "theme", "univers", "ambiance", "zones", "installations", "parking"):
        if cle not in c:
            dire(f"clé manquante : {cle}")
    if d:
        return d
    d.extend(defauts_escale(c))
    if not identifiant(c["id"]):
        dire("id : minuscules, chiffres et tirets")
    if not 1 <= len(c["titre"]) <= 24:
        dire("titre : 24 caractères au plus, il doit tenir dans l'en-tête")
    zones, inst = c["zones"], c["installations"]
    if not 2 <= len(zones) <= 7:
        dire("zones : entre 2 et 7")
    if not 6 <= len(inst) <= 40:
        dire("installations : entre 6 et 40")
    ids = [i.get("id") for i in inst]
    for k in {k for k in ids if ids.count(k) > 1}:
        dire(f"{k} : identifiant en double")
    roles = [i.get("role") for i in inst]
    if roles.count("entrance") != 1:
        dire("il faut exactement une entrée (role entrance)")
    vus_modes, vus_roles = set(), set()
    for z, zone in enumerate(zones):
        ici = [i for i in inst if i.get("zone") == z]
        if len(ici) < 2:
            dire(f"zone {zone.get('titre', z)} : au moins deux installations")
        if not zone.get("nouveaute"):
            dire(f"zone {zone.get('titre', z)} : écrire ce qu'elle apporte de nouveau (nouveaute)")
        neuf = ({i.get("mode") for i in ici} - vus_modes) | ({i.get("role") for i in ici} - vus_roles)
        if z and not neuf and not any(i.get("vedette") for i in ici):
            dire(f"zone {zone.get('titre', z)} : aucun nouveau type d'activité ou de service, ni attraction vedette")
        if not any(i.get("role") == "activity" for i in ici):
            dire(f"zone {zone.get('titre', z)} : aucune activité")
        vus_modes |= {i.get("mode") for i in ici}
        vus_roles |= {i.get("role") for i in ici}
    tot = [i for i in inst if i.get("zone", 9) <= 1]
    for role, nom in (("toilet", "des toilettes"), ("food", "de quoi manger")):
        if not any(i.get("role") == role for i in tot):
            dire(f"prévoir {nom} dans les deux premières zones : les visiteurs repartent mécontents sinon")
    for i in inst:
        n = i.get("id", "?")
        if not identifiant(i.get("id")):
            dire(f"{n} : identifiant invalide")
            continue
        if i.get("role") not in ROLES:
            dire(f"{n} : role inconnu ({i.get('role')}), choisir parmi {', '.join(sorted(ROLES))}")
        if i.get("mode") not in MODES:
            dire(f"{n} : mode inconnu ({i.get('mode')}), choisir parmi {', '.join(MODES)}")
            continue
        if not isinstance(i.get("zone"), int) or not 0 <= i["zone"] < len(zones):
            dire(f"{n} : zone inconnue")
        if i.get("requis") and i["requis"] not in ids:
            dire(f"{n} : prérequis inconnu ({i['requis']})")
        for cle, taille in (("titre", 26), ("action", 48), ("unite", 16)):
            if not i.get(cle) or len(i[cle]) > taille:
                dire(f"{n} : {cle} obligatoire, {taille} caractères au plus")
        for cle in ("personnel", "qualite"):
            if len(i.get(cle, "")) > 12:
                dire(f"{n} : {cle}, 12 caractères au plus, le libellé partage sa ligne avec deux valeurs")
        l, p = i.get("emprise", (0, 0))
        if not (6 <= l <= 22 and 5 <= p <= 18):
            dire(f"{n} : emprise du plus grand niveau hors limites (largeur 6 à 22, profondeur 5 à 18)")
        if not 2 <= i.get("hauteur", 0) <= 16:
            dire(f"{n} : hauteur maximale entre 2 et 16 m")
        from .unity import ICONES, pictogrammes
        if i.get("icone") and i["icone"] not in pictogrammes():
            dire(f"{n} : pictogramme inconnu ({i['icone']}). Choix : {', '.join(sorted(pictogrammes()))}")
        elif not i.get("icone") and i.get("role") == "activity" and i.get("decor3d") not in ICONES:
            dire(f"{n} : modèle original sans « icone », il porterait une balançoire. Choix : {', '.join(sorted(pictogrammes()))}")
        paliers = i.get("paliers", [])
        if i.get("decor3d") == traces.GABARIT:
            d.extend(f"{n} : {erreur}" for erreur in traces.verifier(i))
        if len(paliers) != i.get("niveaux", 5) or not 3 <= len(paliers) <= 10:
            dire(f"{n} : cinq paliers attendus (ou niveaux = nombre voulu)")
            continue
        places_max, court, long_, ecart = MODES[i["mode"]]
        noms = set()
        avant = None
        for k, q in enumerate(paliers, 1):
            if not q.get("nom") or q["nom"] in noms or len(q["nom"]) > 40:
                dire(f"{n} N{k} : nom de palier absent, répété ou trop long")
            noms.add(q.get("nom"))
            if not q.get("apport") or len(q["apport"]) > 60:
                dire(f"{n} N{k} : apport (ce que le joueur gagne) absent ou trop long")
            if not 1 <= q.get("places", 0) <= places_max:
                dire(f"{n} N{k} : {q.get('places')} places, maximum réaliste {places_max} en mode {i['mode']}")
            if not court <= q.get("duree", 0) <= long_:
                dire(f"{n} N{k} : durée {q.get('duree')} s hors de {court} à {long_} s")
            if q.get("intervalle", ecart) < ecart:
                dire(f"{n} N{k} : départs trop rapprochés (minimum {ecart} s)")
            if not 3 <= q.get("file", 0) <= 24:
                dire(f"{n} N{k} : file entre 3 et 24 personnes")
            if q.get("places", 1) * SECONDES_PAR_PLACE[i["mode"]] > l * p:
                dire(f"{n} N{k} : trop de monde pour {l} × {p} m")
            if avant:
                mieux = (q["places"] > avant["places"], q["file"] > avant["file"], q.get("intervalle", 1) < avant.get("intervalle", 1))
                if not any(mieux):
                    dire(f"{n} N{k} : le palier n'améliore ni les places, ni la file, ni la cadence")
                if q["places"] < avant["places"] or q["file"] < avant["file"]:
                    dire(f"{n} N{k} : un palier ne peut pas réduire la capacité")
            avant = q
    p = c["parking"]
    if "paliers" in p:
        dire("parking : retirer « paliers ». Les dix niveaux sont fournis, il suffit d'un titre et, si l'on veut, de dix « noms »")
    d.extend(selection.defauts(p))
    if "noms" in p and (len(p["noms"]) != 10 or len(set(p["noms"])) != 10 or any(len(n) > 40 for n in p["noms"])):
        dire("parking : dix noms différents, 40 caractères au plus")
    if any(i["id"] in ("parking", "communs", "personnages") for i in inst):
        dire("identifiant réservé : parking, communs ou personnages")
    vitrines = {}
    for i in inst:
        if i.get("role") in ("food", "shop") and i.get("decor3d") and i.get("id"):
            forme = themes.FAMILLES.get(i["decor3d"], i["decor3d"])
            vitrines.setdefault((forme, themes.teinte(c, i), i.get("totem") or i["role"]), []).append(i["id"])
    for jumeaux in vitrines.values():
        if len(jumeaux) > 1:
            dire(f"{' et '.join(jumeaux)} : même forme, mêmes couleurs et même enseigne. Changer « totem », « teinte » ou « decor3d »")
    debut = [i for i in inst if i.get("ouvert")]
    if not any(i["role"] == "entrance" for i in debut):
        dire("le guichet doit être ouvert au départ")
    if not any(i["role"] == "activity" and _payant(i) for i in debut):
        dire("une activité payante et améliorable doit être ouverte dès le départ")
    requis = {i.get("requis") for i in debut if i.get("role") == "activity"}
    if not any(_service(i, requis) for i in debut):
        dire("prévoir un service payant et améliorable en première zone, distinct du guichet et de l’activité")
    for i in debut:
        if i.get("requis") and not any(j["id"] == i["requis"] for j in debut):
            dire(f"{i['id']} : prérequis fermé au départ ({i['requis']})")
    if any(i["zone"] != 0 for i in debut):
        dire("seules des installations de la première zone peuvent être ouvertes au départ")
    return d


def exiger(c):
    d = controler(c)
    if d:
        raise Refus("Concept à corriger", d)
    return c
