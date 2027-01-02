"""Contrôle de concept.json : le jeu doit être cohérent, varié et physiquement possible avant de coûter quoi que ce soit."""
import re

from .commun import Refus
from .parkings import selection
from atelier.escales import defauts as defauts_escale
from atelier import themes, traces
from atelier.noyau.palette import COUL

ICONES_BIENS = ("vapeur", "nuage", "couleur")      # dessinés dans Park/ParkHud.Production.cs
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


def chaine_de_production(c):
    """biens fabriqués par un atelier et utilisés par un autre : la chaîne doit pouvoir démarrer et avancer dans l'ordre des zones"""
    d, biens, inst = [], c.get("biens", []), c["installations"]
    if len(biens) > 6:
        d.append("biens : six au plus, le joueur doit pouvoir les suivre d'un coup d'œil")
    noms = [b.get("id") for b in biens]
    for b in biens:
        n = b.get("id", "?")
        if not identifiant(b.get("id")) or noms.count(n) > 1:
            d.append(f"bien {n} : identifiant invalide ou en double")
        if not 2 <= len(b.get("titre", "")) <= 14:
            d.append(f"bien {n} : titre de 2 à 14 caractères")
        if b.get("icone") not in ICONES_BIENS:
            d.append(f"bien {n} : icone parmi {', '.join(ICONES_BIENS)}")
        if not re.fullmatch(r"[0-9A-Fa-f]{6}", str(b.get("couleur", ""))):
            d.append(f"bien {n} : couleur en six chiffres hexadécimaux")
        if not 0 < b.get("place", 0) <= 99 or not 0 <= b.get("depart", -1) <= b.get("place", 0):
            d.append(f"bien {n} : place entre 1 et 99, depart entre 0 et place")
        sources = [i for i in inst if i.get("donne", {}).get("bien") == n]
        usages = [i for i in inst if i.get("prend", {}).get("bien") == n]
        if not sources or not usages:
            d.append(f"bien {n} : il faut un atelier qui le fabrique et un autre qui l'utilise")
        elif min(i["zone"] for i in sources) > min(i["zone"] for i in usages):
            d.append(f"bien {n} : fabriqué dans une zone ouverte après celle qui en a besoin")
    for i in inst:
        for sens in ("prend", "donne"):
            q = i.get(sens)
            if q and (q.get("bien") not in noms or not isinstance(q.get("nombre"), int) or not 1 <= q["nombre"] <= 6):
                d.append(f"{i.get('id')} : {sens}, bien connu et nombre de 1 à 6")
        if i.get("prend") and i.get("role") in ("food", "toilet", "entrance", "change"):
            d.append(f"{i.get('id')} : un service indispensable ne dépend jamais d'un stock")
        if i.get("prend", {}).get("bien") == i.get("donne", {}).get("bien", "") and i.get("prend"):
            d.append(f"{i.get('id')} : prend et donne le même bien")
    if biens and not any(i.get("ouvert") and i.get("role") == "activity" and not i.get("prend") for i in inst):
        d.append("chaîne : une activité ouverte au départ doit fonctionner sans matière")
    return d


def _texte(v):
    return isinstance(v, str) and bool(v.strip())


def _nombre(v):
    # Le lecteur reçoit des flottants simples. Un booléen JSON n'est pas un nombre.
    return type(v) in (int, float) and -3.4e38 <= v <= 3.4e38


def _liste(v, valide):
    return isinstance(v, list) and bool(v) and all(valide(x) for x in v)


def _ambiance(a, dire):
    if "palette" in a and not _texte(a["palette"]):
        dire("ambiance.palette · nom de palette attendu")
    if "visiteurs" in a and (type(a["visiteurs"]) is not int or a["visiteurs"] <= 0):
        dire("ambiance.visiteurs · entier positif attendu")
    if "paysage" in a:
        from .unity import kit_paysage
        milieux = kit_paysage().milieux()
        if a["paysage"] not in milieux:
            dire("ambiance.paysage · choisir parmi " + ", ".join(milieux))
    if "office" in a:
        q = a["office"]
        if not isinstance(q, dict) or set(q) - {"style", "frise", "texte"}:
            dire('ambiance.office · objet {"style", "frise", "texte"} attendu')
        else:
            for cle, permis in (("style", themes.OFFICES), ("frise", themes.FRISES)):
                if cle in q and q[cle] not in permis:
                    dire(f"ambiance.office.{cle} · choisir parmi " + ", ".join(permis))
            if "texte" in q and (not _texte(q["texte"]) or len(q["texte"]) > 12):
                dire("ambiance.office.texte · douze caractères au plus")
    for cle in ("decor", "couleurs", "monde", "palette_retouches"):
        valeurs = a.get(cle, {})
        if not isinstance(valeurs, dict):
            dire(f"ambiance.{cle} · objet attendu")
            continue
        for nom, v in valeurs.items():
            champ = f"ambiance.{cle}.{nom}"
            if cle == "decor" or cle == "couleurs" and nom in ("arbres", "arbustes"):
                if not _liste(v, _texte):
                    dire(f"{champ} · liste non vide de noms de modèles attendue")
            elif cle == "couleurs":
                if nom == "monde":
                    dire("Déplacer couleurs.monde dans ambiance.monde pour conserver les valeurs de la palette")
                elif nom in themes.BASE and not _texte(v):
                    dire(f"{champ} · nom attendu")
            elif cle == "palette_retouches" or nom in themes.BASE["monde"] or nom == "dalle":
                if isinstance(v, str) and re.fullmatch(r"#?[a-fA-F0-9]{6}", v):
                    continue
                if cle == "monde":
                    if nom == "dalle" and isinstance(v, bool):
                        continue
                    if isinstance(v, list) and len(v) in (3, 4) and all(_nombre(x) and 0 <= x <= 1 for x in v):
                        continue
                dire(f"{champ} · couleur RRGGBB attendue, avec ou sans #")


def _acces(inst, dire):
    """Le guichet réserve la prochaine visite avant d'encaisser le billet."""
    par_id = {i["id"]: i for i in inst}
    traites = set()
    for i in inst:
        n, requis = i["id"], i.get("requis", "")
        if not requis:
            continue
        if requis not in par_id:
            dire(f"{n} : prérequis inconnu ({requis})")
        elif par_id[requis]["role"] == "entrance":
            dire(f"{n} : l'entrée ne peut pas être un prérequis avant la réservation")
        elif i.get("ouvert") and not par_id[requis].get("ouvert"):
            dire(f"{n} : prérequis fermé au départ ({requis} doit être ouvert)")
        chaine = []
        while n in par_id and n not in traites:
            if n in chaine:
                dire("Cycle de prérequis · " + " → ".join(chaine[chaine.index(n):] + [n]))
                break
            chaine.append(n)
            n = par_id[n].get("requis", "")
        traites.update(chaine)


def _parking(p, dire):
    if "paliers" in p:
        dire("parking : retirer « paliers ». Les dix niveaux sont fournis, il suffit d'un titre et, si l'on veut, de dix « noms »")
    for chemin, parametres in (("parking", p), ("parking.choix", p.get("choix", {}))):
        if not isinstance(parametres, dict):
            dire(f"{chemin} · objet attendu")
            continue
        if any(not _texte(parametres[cle]) for cle in ("modele", "taille") if cle in parametres):
            dire(f"{chemin} · le modèle (modele) et la taille doivent être des noms")
            continue
        for erreur in selection.defauts(parametres):
            dire(erreur.replace("parking.", chemin + ".", 1))
    choix = p.get("choix")
    if isinstance(choix, dict) and ("modele" not in choix or choix["modele"] != "classique" and "taille" not in choix):
        dire("parking.choix · modèle et taille du parking sélectionné attendus")
    if "noms" in p and (not _liste(p["noms"], _texte) or len(p["noms"]) != 10
                        or len(set(p["noms"])) != 10 or any(len(n) > 40 for n in p["noms"])):
        dire("parking : dix noms différents, 40 caractères au plus")
    if "titre" in p and not _texte(p["titre"]):
        dire("parking.titre · texte non vide attendu")


def _installation(i, index, zones, dire):
    n = i.get("id")
    if not identifiant(n):
        n = f"installations[{index}]"
        dire(f"{n} : id invalide")
    if not isinstance(i.get("role"), str) or i["role"] not in ROLES:
        dire(f"{n} : role inconnu ({i.get('role')}), choisir parmi {', '.join(sorted(ROLES))}")
    mode = i.get("mode")
    if not isinstance(mode, str) or mode not in MODES:
        dire(f"{n} : mode inconnu ({mode}), choisir parmi {', '.join(MODES)}")
        return
    if type(i.get("zone")) is not int or not 0 <= i["zone"] < len(zones):
        dire(f"{n} : zone inconnue")
    if "mouvement" in i and (i["mouvement"] != "elevation" or mode != "groupe"):
        dire(f"{n} · mouvement attendu · elevation avec le mode groupe")
    if i.get("requis", "") != "" and not identifiant(i["requis"]):
        dire(f"{n} : identifiant du prérequis invalide")
    for cle, taille in (("titre", 26), ("action", 48), ("unite", 16)):
        if not _texte(i.get(cle)) or len(i[cle]) > taille:
            dire(f"{n} : {cle} obligatoire, {taille} caractères au plus")
    for cle in ("personnel", "qualite"):
        if cle in i and (not _texte(i[cle]) or len(i[cle]) > 12):
            dire(f"{n} : {cle}, 12 caractères au plus, le libellé partage sa ligne avec deux valeurs")
    for cle in ("decor3d", "monture", "icone", "son", "totem"):
        if (cle == "decor3d" or cle in i) and not _texte(i.get(cle)):
            dire(f"{n} : nom attendu pour {cle}")
    if i.get("decor3d") in ("kiosque", "boutique") and _texte(i.get("totem")) and i["totem"] not in themes.TOTEMS:
        dire(f"{n} · totem inconnu, choisir parmi {', '.join(themes.TOTEMS)} ou dessiner un motif")
    if "teinte" in i:
        try:
            if type(i["teinte"]) not in (int, str):
                raise ValueError
            int(i["teinte"])
        except ValueError:
            dire(f"{n} : rang de teinte entier attendu")
    if not _nombre(i.get("prix")) or not 0 <= i["prix"] <= 2**31 - 1:
        dire(f"{n} : prix positif ou nul attendu dans les limites du lecteur")
    if not _nombre(i.get("attrait")) or i["attrait"] <= 0:
        dire(f"{n} : attrait strictement positif attendu")
    emprise = i.get("emprise")
    dimensions = _liste(emprise, _nombre) and len(emprise) == 2
    if not dimensions or not (6 <= emprise[0] <= 22 and 5 <= emprise[1] <= 18):
        dire(f"{n} : emprise du plus grand niveau hors limites (largeur 6 à 22, profondeur 5 à 18)")
    if not _nombre(i.get("hauteur")) or not 2 <= i["hauteur"] <= 16:
        dire(f"{n} : hauteur maximale entre 2 et 16 m")
    elif (i.get("decor3d") in ("kiosque", "boutique") and i.get("totem") in ("gaufre", "jus", "bocal")
          and i["hauteur"] < 4.15):
        # Au dernier niveau, pied à 3,89 m et un mètre au minimum pour le produit.
        dire(f"{n} · prévoir au moins 4,15 m pour dégager le produit au-dessus du toit")
    paliers = i.get("paliers")
    niveaux = i.get("niveaux", 5)
    if (not _liste(paliers, lambda q: isinstance(q, dict)) or type(niveaux) is not int
            or not 3 <= len(paliers) <= 10 or len(paliers) != niveaux):
        dire(f"{n} : cinq paliers attendus (ou niveaux = nombre voulu)")
        return
    ouvert = i.get("ouvert", 0)
    if type(ouvert) is not int or not 0 <= ouvert <= len(paliers):
        dire(f"{n} : ouvert doit être un entier de 0 à {len(paliers)}")
    elif i.get("role") == "entrance" and not ouvert:
        dire(f"{n} : entrée obligatoire au départ (ouvert: 1)")
    if i.get("decor3d") == traces.GABARIT and dimensions and _nombre(i.get("hauteur")):
        for erreur in traces.verifier(i):
            dire(f"{n} : {erreur}")
    if "motif" in i:
        if (i.get("decor3d") not in ("kiosque", "boutique") or i.get("role") not in ("food", "drink", "shop")
                or mode != "guichet" or len(paliers) != 5):
            dire(f"{n} · motif réservé au kiosque ou à la boutique à cinq niveaux de guichet")
        if "totem" in i:
            dire(f"{n} · choisir motif ou totem")
        try:
            traces.insigne(i["motif"])
        except ValueError as exc:
            dire(f"{n} · {exc}")
    places_max, court, long_, ecart = MODES[mode]
    durees = [q["duree"] for q in paliers if _nombre(q.get("duree"))]
    if "duree_max" in i and (not _nombre(i["duree_max"]) or not max([court, *durees]) <= i["duree_max"] <= long_):
        dire(f"{n} : duree_max entre la plus longue durée des paliers et {long_} s")
    noms, avant = set(), None
    for k, q in enumerate(paliers, 1):
        if not _texte(q.get("nom")) or q["nom"] in noms or len(q["nom"]) > 40:
            dire(f"{n} N{k} : nom de palier absent, répété ou trop long")
        else:
            noms.add(q["nom"])
        if not _texte(q.get("apport")) or len(q["apport"]) > 60:
            dire(f"{n} N{k} : apport (ce que le joueur gagne) absent ou trop long")
        if not _nombre(q.get("duree")) or not court <= q["duree"] <= long_:
            dire(f"{n} N{k} : duree entre {court} et {long_} secondes")
        places, file, intervalle = q.get("places"), q.get("file"), q.get("intervalle", ecart)
        if type(places) is not int or not 1 <= places <= places_max:
            dire(f"{n} N{k} : places entières entre 1 et {places_max} en mode {mode}")
        if type(file) is not int or not 3 <= file <= 24:
            dire(f"{n} N{k} : file entre 3 et 24 personnes")
        if not _nombre(intervalle) or intervalle < ecart:
            dire(f"{n} N{k} : intervalle minimal de {ecart} s")
        if type(places) is not int or type(file) is not int or not _nombre(intervalle):
            avant = None
            continue
        voies = q.get("voies", 1)
        if mode == "circuit" and (type(voies) is not int or not 1 <= voies <= places):
            dire(f"{n} N{k} : voies entières entre 1 et le nombre de places")
        if dimensions and 0 < places <= places_max and places * SECONDES_PAR_PLACE[mode] > emprise[0] * emprise[1]:
            dire(f"{n} N{k} : trop de monde pour {emprise[0]} × {emprise[1]} m")
        if avant:
            a, b, t = avant
            if places < a or file < b:
                dire(f"{n} N{k} : un palier ne peut pas réduire la capacité")
            elif places == a and file == b and (mode != "circuit" or intervalle >= t):
                dire(f"{n} N{k} : le palier n'améliore ni les places, ni la file, ni la cadence")
        avant = places, file, intervalle


SERVICES = ("change", "food", "drink", "shop", "rest")


def _payant(i):
    return (_nombre(i.get("prix")) and i["prix"] > 0
            and isinstance(i.get("paliers"), list) and len(i["paliers"]) >= 2)


def _service(i, requis):
    return (i.get("role") in SERVICES and _payant(i)
            and (i.get("role") != "change" or i.get("id") in requis))


def ouverture(concept):
    """Compléter le départ avant le plan, les objectifs et les prix. Garder les indices publiés."""
    lieux = concept.get("installations") if isinstance(concept, dict) else None
    if not _liste(lieux, lambda i: (isinstance(i, dict) and _texte(i.get("id"))
                                    and isinstance(i.get("requis", ""), str))):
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


def _vitrine(c, i, dire):
    """Comparer le symbole et les couleurs visibles, même quand les rôles ou les rangs diffèrent."""
    forme = themes.FAMILLES.get(i["decor3d"], i["decor3d"])
    if forme != "kiosque":
        # Le vocabulaire et les symboles par défaut d'un modèle original appartiennent au jeu.
        if i["role"] in ("food", "shop"):
            return forme, themes.teinte(c, i), i.get("totem") or i["role"]
        return None
    if i["role"] not in ("food", "drink", "shop"):
        return None
    couleurs = themes.nuancer(themes.couleurs(c["ambiance"]), themes.teinte(c, i))
    palette = COUL | themes.retouches(c["ambiance"])
    accents = tuple(palette.get(couleurs[k], couleurs[k]) for k in ("a", "b", "c"))
    if "motif" not in i:
        return forme, accents, themes.totem(i)
    contour, fond, face = traces.insigne(i["motif"])
    teintes = couleurs[fond], couleurs[face]
    if any(m not in COUL or m in ("verre", "eau", "eau2") for m in teintes):
        dire(f"{i['id']} · motif sans matériau opaque dans la palette")
        return None
    tons = tuple(palette[m] for m in teintes)
    if tons[0] == tons[1]:
        dire(f"{i['id']} · motif invisible, le fond et la face ont la même couleur après retouche")
    return forme, accents, contour, tons


def controler(c):
    """Renvoie la liste des défauts. Vide = concept accepté."""
    if not isinstance(c, dict):
        return ["concept · objet JSON attendu"]
    d = []
    dire = d.append
    for cle in ("id", "titre", "theme", "univers", "ambiance", "zones", "installations", "parking"):
        if cle not in c:
            dire(f"clé manquante : {cle}")
    if d:
        return d
    if not identifiant(c["id"]):
        dire("id : minuscules, chiffres et tirets")
    if not _texte(c["titre"]) or len(c["titre"]) > 24:
        dire("titre : 24 caractères au plus, il doit tenir dans l'en-tête")
    for cle in ("theme", "univers", "enseigne", "monnaie"):
        if cle in c and not _texte(c[cle]):
            dire(f"{cle} · texte non vide attendu")
    if "duree_h" in c and (not _nombre(c["duree_h"]) or c["duree_h"] <= 0):
        dire("duree_h · nombre positif attendu")
    if "promenade" in c:
        p = c["promenade"]
        if not isinstance(p, dict) or set(p) != {"frequence", "supplement_s"}:
            dire("promenade · préciser frequence et supplement_s")
        else:
            for cle, bas, haut in (("frequence", 2, 100), ("supplement_s", 10, 120)):
                if type(p[cle]) is not int or not bas <= p[cle] <= haut:
                    dire(f"promenade.{cle} · entier de {bas} à {haut}")
    for cle in ("parking", "ambiance", "sons", "arrivees"):
        if cle in c and not isinstance(c[cle], dict):
            dire(f"{cle} · objet attendu")
    for cle in ("zones", "installations"):
        if not _liste(c[cle], lambda v: isinstance(v, dict)):
            dire(f"{cle} · liste d'objets attendue")
    if d:
        return d
    a = c.get("arrivees", {})
    if set(a) & {"avance", "cadence"}:
        dire("arrivees · avance et cadence n'existent plus : un parc ouvre vide, sa première voiture arrive en cinq secondes. Régler « intervalle » : [mini, maxi] en secondes")
    elif set(a) - {"intervalle"}:
        dire("arrivees · seul « intervalle » est réglable : [secondes entre deux voitures quand le parking est vide, quand il est presque plein]")
    q = a.get("intervalle", [8, 34])
    if not isinstance(q, (list, tuple)) or len(q) != 2 or not all(_nombre(v) for v in q) or not 2 <= q[0] < q[1] <= 38:
        dire("arrivees.intervalle · deux nombres croissants, de 2 à 38 secondes : au-delà, l'accès paraît arrêté")
    d.extend(defauts_escale(c))
    _ambiance(c["ambiance"], dire)
    zones, inst = c["zones"], c["installations"]
    if not 2 <= len(zones) <= 7:
        dire("zones : entre 2 et 7")
    if not 6 <= len(inst) <= 40:
        dire("installations : entre 6 et 40")
    for z, zone in enumerate(zones):
        for cle in ("titre", "accroche", "nouveaute"):
            if not _texte(zone.get(cle)):
                dire(f"zones[{z}].{cle} · texte non vide attendu")
    for index, i in enumerate(inst):
        _installation(i, index, zones, dire)
    _parking(c["parking"], dire)
    champs_invalides = bool(d)
    # Signaler aussi le second métier manquant si sa liste de niveaux est vide.
    # Les identifiants erronés ne peuvent pas encore servir de clés de dictionnaire.
    actifs = [i for i in inst if i.get("ouvert") and i.get("zone") == 0]
    requis = tuple(i.get("requis") for i in actifs if i.get("role") == "activity")
    if not any(_service(i, requis) for i in actifs):
        dire("prévoir un service payant et améliorable en première zone, distinct du guichet et de l’activité")
    if champs_invalides:
        return d

    # Les relations entre objets ne sont évaluées qu'une fois les champs utilisables.
    ids = [i["id"] for i in inst]
    for k in sorted({k for k in ids if ids.count(k) > 1}):
        dire(f"{k} : identifiant en double")
    if any(n in ("parking", "communs", "personnages") for n in ids):
        dire("identifiant réservé : parking, communs ou personnages")
    if sum(i["role"] == "entrance" for i in inst) != 1:
        dire("il faut exactement une entrée (role entrance)")
    _acces(inst, dire)

    # La liste des symboles du lecteur ne concerne que les installations.
    # Les pictogrammes de visite sont vérifiés séparément avec l'escale.
    from .unity import ICONES, pictogrammes
    symboles = pictogrammes()
    vitrines = {}
    for i in inst:
        n = i["id"]
        if "icone" in i and i["icone"] not in symboles:
            dire(f"{n} : pictogramme inconnu ({i['icone']}). Choix : {', '.join(sorted(symboles))}")
        elif "icone" not in i and i["role"] == "activity" and i["decor3d"] not in ICONES:
            dire(f"{n} : modèle original sans « icone », il porterait une balançoire. Choix : {', '.join(sorted(symboles))}")
        vitrine = _vitrine(c, i, dire)
        if vitrine is not None:
            vitrines.setdefault(vitrine, []).append(n)
    for jumeaux in vitrines.values():
        if len(jumeaux) > 1:
            dire(f"{' et '.join(jumeaux)} : même forme, mêmes couleurs et même enseigne. Changer « motif », « totem », « teinte » ou « decor3d »")
    debut = [i for i in inst if i.get("ouvert")]
    if "premier_choix" in c:
        if any(i["role"] == "entrance" and i.get("prix") == 0 for i in debut):
            dire("premier_choix · un coût en billets demande une entrée payante")
        choix = c["premier_choix"]
        if not isinstance(choix, dict) or type(choix.get("billets", 2)) is not int or not 1 <= choix.get("billets", 2) <= 10:
            dire("premier_choix · indiquer une activité et 1 à 10 billets")
        else:
            if choix.get("guichet", "vitesse") not in ("vitesse", "places"):
                dire("premier_choix.guichet · choisir vitesse ou places")
            elif choix.get("guichet") == "places":
                entree = next((i for i in debut if i["role"] == "entrance"), None)
                k = entree["ouvert"] if entree else 0
                if (not entree or k == len(entree["paliers"])
                        or entree["paliers"][k]["places"] <= entree["paliers"][k-1]["places"]):
                    dire("premier_choix.guichet · le prochain niveau doit ouvrir un comptoir")
            cible = next((i for i in debut if i["id"] == choix.get("capacite") and i["role"] == "activity"), None)
            if not cible or cible["ouvert"] == len(cible["paliers"]):
                dire("premier_choix.capacite · activité ouverte et améliorable attendue")
            elif cible["paliers"][cible["ouvert"]]["places"] <= cible["paliers"][cible["ouvert"]-1]["places"]:
                dire("premier_choix.capacite · le prochain niveau doit ajouter des places")
    if not any(i["role"] == "entrance" for i in debut):
        dire("le guichet doit être ouvert au départ")
    if not any(i["role"] == "activity" and _payant(i) for i in debut):
        dire("une activité payante et améliorable doit être ouverte dès le départ")
    if any(i["zone"] != 0 for i in debut):
        dire("seules des installations de la première zone peuvent être ouvertes au départ")
    vus_modes, vus_roles = set(), set()
    for z, zone in enumerate(zones):
        ici = [i for i in inst if i["zone"] == z]
        if len(ici) < 2:
            dire(f"zone {zone['titre']} : au moins deux installations")
        modes, roles = {i["mode"] for i in ici}, {i["role"] for i in ici}
        if z and not (modes - vus_modes or roles - vus_roles) and not any(i.get("vedette") for i in ici):
            dire(f"zone {zone['titre']} : aucun nouveau type d'activité ou de service, ni attraction vedette")
        if "activity" not in roles:
            dire(f"zone {zone['titre']} : aucune activité")
        vus_modes |= modes
        vus_roles |= roles
    annonces = {(c["parking"].get("terrain") or {}).get("visiteurs"), c.get("ambiance", {}).get("visiteurs")} - {None}
    if len(annonces) > 1:
        dire("visiteurs · parking.terrain et ambiance annoncent deux nombres différents : n'en garder qu'un")
    for role, nom in (("toilet", "des toilettes"), ("food", "de quoi manger")):
        if not any(i["role"] == role and i["zone"] <= 1 for i in inst):
            dire(f"prévoir {nom} dans les deux premières zones : les visiteurs repartent mécontents sinon")
    return d


def exiger(c):
    d = controler(c)
    if d:
        raise Refus("Concept à corriger", d)
    return c
