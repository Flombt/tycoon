"""Vérifie une production complète sur disque, sans exécuter le jeu ni lire de sauvegarde.

Depuis IDLE_GAME_FACTORY, utiliser python -B -m usine.preuves <dossier_du_jeu>.
Les empreintes sont celles de la chaîne. La présence d'un fichier ne prouve
ni son rendu visuel ni la jouabilité de la version finale.
"""
import argparse
import math
from pathlib import Path
import struct
import sys

from . import chaine, comparaison, conception, demarche, modeles, parking, paysage, plateforme, regard
from .commun import Refus, lire
from .qa3d import dossier as qa3d


def confronter_ouverture(minute, mesures, fige=False, site=None):
    """Confronter le premier paiement de chaque métier sur deux exécutions indépendantes."""
    prefixe = "premiere_vente_pas_"
    if not isinstance(mesures, dict):
        return ["Relevé des premières ventes du lecteur illisible"]
    observees = {k[len(prefixe):] for k in mesures if isinstance(k, str) and k.startswith(prefixe)}
    if fige and "amorce_pas" not in mesures and not observees:
        # Seule une copie explicitement figée sans instrumentation peut précéder ce protocole.
        return []
    if not isinstance(minute, dict) or not minute:
        return ["Première minute absente du banc"]
    hz = minute.get("pas_par_seconde")
    if (type(hz) is not int or hz <= 0 or not comparaison.nombre(minute.get("amorce_s"))
            or minute["amorce_s"] < 0):
        return ["Fréquence ou préparation de la simulation absente du banc"]
    erreurs = []
    def meme_pas(nom, secondes):
        valeur = mesures.get(nom)
        return comparaison.nombre(valeur) and valeur == round(secondes * hz)
    if not meme_pas("amorce_pas", minute["amorce_s"]):
        erreurs.append("Ouverture différente entre le banc et le lecteur")
    ventes = minute
    for cle in ("suite", "sansAchat", "installations"):
        ventes = ventes.get(cle)
        if not isinstance(ventes, dict) or not ventes:
            return erreurs + ["Installations du parcours sans achat absentes du banc"]
    attendues = set()
    for identifiant, bilan in ventes.items():
        if (not comparaison.texte(identifiant) or not isinstance(bilan, dict)
                or not comparaison.nombre(bilan.get("tarif")) or bilan["tarif"] < 0):
            erreurs.append(f"Métier ou tarif illisible · {identifiant}")
            continue
        if bilan["tarif"] == 0:
            continue
        attendues.add(identifiant)
        vente = bilan.get("premiereVente_s")
        if (not comparaison.nombre(vente) or not 0 < vente <= 180
                or not meme_pas(prefixe + identifiant, vente)):
            erreurs.append(f"Première vente absente ou décalée dans le lecteur · {identifiant}")
    if site is not None:
        metiers = site.get("facilities") if isinstance(site, dict) else None
        if not isinstance(metiers, list) or not metiers or any(
                not isinstance(f, dict) or not comparaison.texte(f.get("id"))
                or not comparaison.nombre(f.get("openLevel")) or not comparaison.nombre(f.get("fare"))
                for f in metiers):
            erreurs.append("Installations du site absentes ou incomplètes")
        else:
            requis = {f["id"] for f in metiers if f["openLevel"] > 0 and f["fare"] > 0}
            if len({f["id"] for f in metiers}) != len(metiers):
                erreurs.append("Identifiant de métier répété dans le site")
            for nom in sorted(requis ^ attendues):
                erreurs.append(f"Métiers payants différents entre le site et le banc · {nom}")
    for nom in sorted(observees - attendues):
        erreurs.append(f"Métier payant du lecteur absent du banc · {nom}")
    return erreurs


def _mesure_lecteur(nom, valeur):
    # L’origine est le centre de la carte. Seules les coordonnées du plan
    # peuvent changer de signe. Les compteurs, durées et largeurs restent positifs ou nuls.
    if nom in ("paysage_accueil_x", "paysage_accueil_z", "paysage_parc_x", "paysage_parc_z",
               "portrait_390_844_x", "portrait_390_844_z", "portrait_360_640_x", "portrait_360_640_z"):
        return type(valeur) in (int, float) and comparaison.nombre(abs(valeur))
    return comparaison.nombre(valeur)


def revue_complete(rapport):
    """Un scénario abrégé ne tient pas lieu de revue de livraison."""
    if (not isinstance(rapport, dict) or rapport.get("termine") is not True
            or rapport.get("integrale") is not True or rapport.get("premiereMinute", False) is not False
            or rapport.get("defauts") != [] or not isinstance(rapport.get("mesures"), list)
            or not isinstance(rapport.get("verifie"), list) or not rapport["verifie"]
            or not all(map(comparaison.texte, rapport["verifie"]))):
        return False
    mesures = {}
    for m in rapport["mesures"]:
        if (not isinstance(m, dict) or not comparaison.texte(m.get("nom"))
                or not _mesure_lecteur(m["nom"], m.get("valeur")) or m["nom"] in mesures):
            return False
        mesures[m["nom"]] = m["valeur"]

    # ParkReview.Load émet les deux vues avant la fin. Le 16.6f du lecteur
    # devient 16.600000381469727 en double précision dans certains journaux.
    for vue in ("proche", "large"):
        if (mesures.get("image moyenne ms · vue " + vue, 0) <= 0
                or not 0 < mesures.get("image 95e centile ms · vue " + vue, 0) <= 16.600001):
            return False
    # Les petits parcs et les lecteurs silencieux peuvent avoir des compteurs nuls.
    # Les paquets antérieurs ne renseignaient pas le mode de présentation.
    return (mesures.get("mémoire Mo", 0) > 0
            and all(k in mesures and mesures[k] % 1 == 0 for k in ("lots de foule", "sons joués"))
            and mesures.get("rendu hors écran", 0) in (0, 1))


def _compteur(valeur, minimum=0):
    return comparaison.nombre(valeur) and valeur >= minimum and valeur % 1 == 0


def _reseau(noeuds, aretes, mesures):
    """Recompter les composantes par parcours, indépendamment de l'union faite dans le moteur."""
    if {k for k in mesures if k.startswith("chemin_")} != {f"chemin_{i}" for i in range(len(aretes))}:
        return ["Relevé des allées incomplet ou étranger à cette carte"]
    routes = []
    for i, e in enumerate(aretes):
        if not isinstance(e, dict) or any(type(e.get(k)) is not int or not 0 <= e[k] < len(noeuds)
                                          for k in ("a", "b")) or e["a"] == e["b"]:
            return [f"Allée {i} sans deux extrémités valides"]
        valeur = mesures[f"chemin_{i}"]
        if not _compteur(valeur) or valeur > 31:
            return [f"Trace de circulation illisible sur l’allée {i}"]
        bits = int(valeur)
        ouvert, engage, fini = bits & 1, (bits >> 1) & 3, bits >> 3
        if (engage and not ouvert) or fini & ~engage:
            return [f"Allée {i} fermée ou terminée sans départ dans ce sens"]
        routes.append((1, ouvert, engage, fini))
    for rang, etat in enumerate(("plan", "ouverts", "engages", "termines")):
        voisins = [[] for _ in noeuds]
        chemins = deux_sens = 0
        for e, route in zip(aretes, routes):
            if route[rang]:
                chemins += 1
                deux_sens += route[rang] == 3
                voisins[e["a"]].append(e["b"])
                voisins[e["b"]].append(e["a"])
        restants = set(range(len(noeuds)))
        composantes = 0
        while restants:
            composantes += 1
            pile = [restants.pop()]
            while pile:
                for j in voisins[pile.pop()]:
                    if j in restants:
                        restants.remove(j)
                        pile.append(j)
        boucles = chemins - len(noeuds) + composantes
        cycles = "boucles_terminees" if etat == "termines" else "boucles_" + etat
        if chemins != mesures["chemins_" + etat] or boucles != mesures[cycles]:
            return [f"Allées ou boucles incompatibles avec les traces du réseau · {etat}"]
        if rang >= 2 and deux_sens != mesures["chemins_deux_sens" if rang == 2 else "chemins_termines_deux_sens"]:
            return [f"Nombre d’allées parcourues dans les deux sens incohérent · {etat}"]
    return []


def verifier_promenades(site, mesures, fige=False, concept=None):
    """Les boucles de l'union des trajets et les détours individuels ont deux unités distinctes."""
    if not isinstance(site, dict) or not isinstance(mesures, dict):
        return ["Site ou mesures de circulation absents"]
    frequence = site.get("strollEvery", 0)
    budget = site.get("strollExtraSeconds", 0)
    if concept is not None:
        p = concept.get("promenade", {})
        if not isinstance(p, dict) or (frequence, budget) != (p.get("frequence", 0), p.get("supplement_s", 0)):
            return ["Promenade du site différente du concept"]
    if (type(frequence) is not int or type(budget) is not int
            or not ((frequence, budget) == (0, 0) or 2 <= frequence <= 100 and 10 <= budget <= 120)):
        return ["Cadence ou durée de promenade invalide"]
    if "nodes" in site and not isinstance(site["nodes"], list):
        return ["Nœuds de circulation illisibles"]
    if not frequence and any(isinstance(n, dict) and n.get("rejoinPlusOne") for n in site.get("nodes", ())):
        return ["Repère de retour présent sans option de promenade"]
    if not frequence and not any(k.startswith(("promenades_", "chemins_termines", "boucles_terminees", "chemin_")) for k in mesures):
        if fige or not site.get("edges"):
            return []  # Avant la mesure des traversées, ou témoin hors réseau.
    compteurs = ("chemins_plan", "chemins_ouverts", "chemins_engages", "chemins_termines",
                 "boucles_plan", "boucles_ouverts", "boucles_engages", "boucles_terminees",
                 "chemins_deux_sens", "chemins_termines_deux_sens", "promenades_terminees", "promenades_haltes")
    if any(not _compteur(mesures.get(k)) for k in compteurs):
        return ["Mesures de circulation incomplètes ou non entières"]
    detours, haltes = mesures["promenades_terminees"], mesures["promenades_haltes"]
    noeuds, aretes = site.get("nodes"), site.get("edges")
    if not isinstance(noeuds, list) or not isinstance(aretes, list) or any(not isinstance(n, dict) for n in noeuds):
        return ["Graphe de circulation illisible"]
    erreurs = _reseau(noeuds, aretes, mesures)
    if erreurs or not mesures["chemins_termines"]:
        return erreurs or ["Aucune allée parcourue jusqu’au bout"]
    retours = []
    for i, n in enumerate(noeuds):
        cible = n.get("rejoinPlusOne", 0)
        if type(cible) is not int or not 0 <= cible <= len(noeuds):
            return ["Repère de retour de promenade invalide"]
        if cible:
            j = cible - 1
            if (not n.get("pause") or not noeuds[j].get("pause") or noeuds[j].get("rejoinPlusOne")
                    or not any(isinstance(e, dict) and (e.get("a"), e.get("b")) in ((i, j), (j, i)) for e in aretes)):
                return ["Halte ou carrefour de retour inaccessible"]
            retours.append(i)
    parcours = {f"promenades_halte_{i}_retour_{noeuds[i]['rejoinPlusOne'] - 1}" for i in retours}
    observes = {k: v for k, v in mesures.items() if k.startswith("promenades_halte_")}
    en_cours = mesures.get("promenades_en_cours")
    reprises = mesures.get("promenades_reprises")
    if not _compteur(reprises) or reprises != (3 if frequence else 0):
        return ["Relecture de l’aller, de la halte et du retour de promenade incomplète"]
    if (not _compteur(en_cours) or not observes.keys() <= parcours or len(observes) != haltes
            or any(not _compteur(v, 1) for v in observes.values()) or sum(observes.values()) != detours):
        return ["Haltes, carrefours ou totaux des détours incohérents"]
    for i in retours:
        j = noeuds[i]["rejoinPlusOne"] - 1
        if f"promenades_halte_{i}_retour_{j}" in observes and not any(
                (e["a"], e["b"]) == (i, j) and int(mesures[f"chemin_{k}"]) & 8 or
                (e["a"], e["b"]) == (j, i) and int(mesures[f"chemin_{k}"]) & 16
                for k, e in enumerate(aretes)):
            return ["Retour de promenade sans traversée terminée dans ce sens"]
    duree = mesures.get("promenades_supplement_s")
    if not comparaison.nombre(duree) or duree < 0 or duree > budget:
        return ["Supplément de promenade absent ou supérieur au budget"]
    if frequence:
        if not 0 < haltes <= min(detours, len(retours)) or not duree:
            return [f"Aucune promenade complète ou haltes incohérentes. Vérifier la desserte et le budget de {budget} s."]
    elif detours or haltes or duree or retours or en_cours:
        return ["Détours ou haltes imprévus sans option de promenade"]
    return []


def verifier_sorties(site, mesures, fige=False):
    """Reprendre les paliers de Cycles et les mesures de Sorties, avant et après scellement."""
    if not isinstance(mesures, dict):
        return ["Mesures de sortie absentes"]
    if "charge_partielle" in mesures:
        return ["Une charge partielle ne valide pas les épreuves du parc."]
    if fige and not any(k.startswith("sorties_") or k.endswith(("_continu_s", "_segments",
                        "_sortie_pas", "_marge_continue_s")) for k in mesures):
        return []  # Les anciens bancs n'enregistraient que les poses au pas.
    erreurs = []
    if not _compteur(mesures.get("sorties_interruptions")) or mesures["sorties_interruptions"] != 0:
        erreurs.append("Suivi de sortie absent ou interrompu · sorties_interruptions")

    # Le moteur calcule la durée d'une rangée en simple précision avant le plafond.
    def simple(x):
        return struct.unpack("f", struct.pack("f", x))[0]

    vitesse = site.get("walkSpeed", 1.48)
    if not comparaison.nombre(vitesse) or not .5 < vitesse < 3:
        return erreurs + ["Vitesse de marche absente ou invalide"]
    hz = 30
    limite = math.ceil(simple(simple(simple(.72) / simple(vitesse)) * hz)) / hz
    if not comparaison.nombre(mesures.get("sorties_limite_s")) or mesures["sorties_limite_s"] != limite:
        erreurs.append("Seuil de rapprochement différent de la vitesse de marche · sorties_limite_s")

    attendus = set()
    for f in site.get("facilities", []):
        if not f.get("batch") or f.get("role") != "activity":
            continue
        if not f.get("levels") or not conception.identifiant(f.get("id")):
            erreurs.append("Installation de groupe sans identifiant valide ou sans niveau")
            continue
        for n, niveau in enumerate(f["levels"], 1):
            modes = {p.get("mode") for p in niveau.get("places") or [] if p}
            mode = "elevation" if "elevation" in modes else "manege" if "manege" in modes else "cycle"
            nom = f"{f['id']}_N{n}"
            cycle, sortie = f"{mode}_{nom}_", f"sortie_{nom}_"
            attendus.add(sortie + "segments")
            places, file, groupe, pas = (mesures.get(cycle + k) for k in ("places", "file", "passagers", "sortie_pas"))
            if (not all(_compteur(x, 1) for x in (places, file, groupe)) or places != niveau.get("slots", 1)
                    or file > niveau.get("queue", 4) or groupe != min(places, file)):
                erreurs.append(f"Groupe de sortie absent ou incohérent · {nom}")
                continue
            reprise = cycle + "reprise_sortie_pas"
            if (not _compteur(pas) or pas > 120 * hz or (pas > hz // 2 and mesures.get(reprise) != hz // 2 + 1)
                    or (pas <= hz // 2 and reprise in mesures)):
                erreurs.append(f"Durée ou reprise de la sortie incohérente · {nom}")
            segments = mesures.get(sortie + "segments")
            croisements = mesures.get(sortie + "croisements_entre_pas")
            paires = mesures.get(sortie + "paires_pas")
            if (not _compteur(segments, groupe * (groupe - 1) // 2) or not _compteur(croisements)
                    or not _compteur(paires) or max(croisements, paires) > segments):
                erreurs.append(f"Segments de sortie absents ou incohérents · {nom}")
            discret, continu, marge = (mesures.get(sortie + k) for k in ("superposition_s", "continu_s", "marge_continue_s"))
            if (not all(comparaison.nombre(x) for x in (discret, continu, marge))
                    or max(discret, continu) >= limite or abs(continu + marge - limite) > 1.01e-6):
                erreurs.append(f"Durée ou marge de rapprochement incohérente · {nom}")
    for nom in sorted(k for k in mesures if k.startswith("sortie_") and k.endswith("_segments") and k not in attendus):
        erreurs.append(f"Sortie étrangère au site · {nom}")
    return erreurs


def vues_cabines(site, mesures=None, fige=False):
    """Les extrêmes en charge et le service naturel sont des vues distinctes."""
    if fige:
        return [], []
    vues, essais, erreurs = [], {}, []
    for f in site.get("facilities", []):
        niveaux = f.get("levels") or []
        if f.get("batch"):
            # La revue des manèges n'exerce aucun store, même si une cabine
            # n'apparaît qu'à un niveau intermédiaire.
            for n, niveau in enumerate(niveaux if isinstance(niveaux, list) else (), 1):
                places = niveau.get("places") if isinstance(niveau, dict) else None
                if isinstance(places, list) and any(isinstance(p, dict) and p.get("mode") == "cabine" for p in places):
                    erreurs.append(f"{f.get('id')} N{n} · cabine incompatible avec le mode groupe, utiliser le mode poste")
                    break
            continue
        prive = f.get("role") in ("toilet", "change")
        for n in sorted({1, len(niveaux)}) if niveaux else ():
            places = niveaux[n - 1].get("places") or []
            nombre = sum(isinstance(p, dict) and p.get("mode") == "cabine" for p in places)
            if not nombre:
                continue
            prive = True
            if conception.identifiant(f.get("id")):
                essais[f"6-cabines-{f['id']}-{n}"] = nombre
        if prive:
            if not conception.identifiant(f.get("id")):
                erreurs.append("Service privé sans identifiant valide")
                continue
            vues.append("5-service-" + f["id"])
    if mesures is not None:
        attendues = {f"{vue} · stores {etat}": nombre for vue, nombre in essais.items()
                     for etat in ("fermés", "ouverts")}
        for cle, nombre in attendues.items():
            if not _compteur(mesures.get(cle), 1) or mesures[cle] != nombre:
                erreurs.append(f"{cle} · contrôle de cabine absent ou incomplet")
        if any(cle.startswith("6-cabines-") and cle not in attendues for cle in mesures):
            erreurs.append("Mesure de cabine étrangère au site")
    return [*vues, *essais], erreurs


def groupes_pleins(site):
    """Les mêmes installations et niveaux pour les mesures et la relecture visuelle."""
    erreurs, pleins = [], {}
    for f in site.get("facilities", []):
        if not f.get("batch") or f.get("role") != "activity":
            continue
        niveaux = f.get("levels")
        if not isinstance(niveaux, list) or not niveaux or not conception.identifiant(f.get("id")):
            erreurs.append("Installation de groupe sans identifiant valide ou sans niveau")
            continue
        for n in sorted({1, len(niveaux)}):
            niveau = niveaux[n - 1]
            places = niveau.get("places") if isinstance(niveau, dict) else None
            nom = f"6-plein-{f['id']}-{n}"
            if places is not None and (not isinstance(places, list) or any(
                    not isinstance(p, dict) or (p.get("pose") is not None and not isinstance(p["pose"], str))
                    for p in places)):
                erreurs.append(f"Places ou poses du groupe illisibles · {nom}")
                continue
            if not places or places[0].get("mode") not in ("elevation", "manege"):
                continue
            pleins[nom] = niveau
    return pleins, erreurs


def vues_groupes(site, mesures, fige=False):
    """Retrouver les essais de ParkReview.LoadedRides à partir des niveaux réellement importés."""
    declares = {k.partition(" · ")[0] for k in mesures if k.startswith(("6-plein-", "6-file-courte-"))}
    if fige and not declares:
        # Un paquet ancien peut précéder les essais de charge instrumentés.
        return [], []
    pleins, erreurs = groupes_pleins(site)
    essais, courte = {}, False
    for plein, niveau in pleins.items():
        essais[plein] = niveau
        # La file utilisable dépend aussi de la longueur réelle du chemin.
        # Le premier essai à quatre personnes ou plus permet de la raccourcir à trois.
        if not courte and plein.endswith("-1") and _compteur(mesures.get(plein + " · attendus"), 4):
            essais[plein.replace("6-plein-", "6-file-courte-", 1)] = niveau
            courte = True
    for nom in sorted(declares - essais.keys()):
        erreurs.append(f"Essai de groupe étranger au site · {nom}")
    for nom, niveau in essais.items():
        def valeur(cle):
            return mesures.get(nom + " · " + cle, -1)
        attendu = valeur("attendus")
        if not (all(_compteur(niveau.get(champ), 1) for champ in ("slots", "queue"))
                and all(_compteur(valeur(champ), 1) for champ in ("capacité", "attendus", "embarqués", "positions rendues"))
                and valeur("capacité") == niveau["slots"] and attendu <= min(niveau["slots"], niveau["queue"])
                and valeur("embarqués") == attendu and valeur("positions rendues") == 4 * attendu
                and comparaison.nombre(valeur("dérive mm")) and 0 <= valeur("dérive mm") <= 15.000001
                and (not nom.startswith("6-file-courte-") or attendu == 3)):
            erreurs.append(f"Mesures de groupe incomplètes ou incohérentes · {nom}")
            continue
        if not fige or any(nom + " · " + c in mesures for c in ("gestes animés", "poses distinctes")):
            # Une nacelle peut exiger la même pose pour tous. Vérifier le choix
            # du modèle sans imposer des gestes différents à un équipage assis.
            poses = {p.get("pose") or "debout" for p in niveau["places"]}
            if "marche" in poses:
                poses = (poses - {"marche"}) | {"debout"}
            distinctes = valeur("poses distinctes")
            if not (_compteur(valeur("gestes animés"), 1) and valeur("gestes animés") == attendu
                    and _compteur(distinctes, 1) and distinctes <= min(attendu, len(poses))
                    and (attendu < niveau["slots"] or distinctes == len(poses))):
                erreurs.append(f"Poses en charge absentes ou incohérentes · {nom}")
    return list(essais), erreurs


def vues_interface(site, mesures, fige=False):
    """Recouper les preuves de l'écran avec les niveaux et les quartiers du site."""
    vues, erreurs = [], []
    prefixes = ("commandes_", "travaux_", "visite_", "lumiere_", "quartier_")
    presente = any(k.startswith(prefixes) for k in mesures)
    if not presente and (fige or not any(k in site for k in ("schema", "zones", "parking", "eventName"))):
        return vues, erreurs

    def valeurs(prefixe, noms):
        return tuple(mesures.get(prefixe + nom) for nom in noms.split())

    formats, cibles, points, defiles, textes, grands = valeurs(
        "commandes_", "formats cibles points defilement libelles agrandis")
    if (not all(_compteur(n, 1) for n in (formats, cibles, points, defiles, textes, grands))
            or formats != 6 or points != 5 * cibles or defiles > cibles or grands >= textes):
        erreurs.append("Cibles, défilement ou textes incomplets sur les six formats d’interface.")
    for largeur in (486, 390, 360):
        petit, grand = valeurs(f"commandes_texte_{largeur}_", "normal agrandi")
        if not (comparaison.nombre(petit) and comparaison.nombre(grand) and 0 < petit < grand):
            erreurs.append(f"Le libellé de réglage n’a pas été agrandi en largeur {largeur}.")
    vues.extend(("3-reglages", "3-reglages-agrandis", "1-accueil-390x844", "1-accueil-360x640"))

    lumiere, douce, forte = valeurs("lumiere_", "initiale douce forte")
    if (not all(comparaison.nombre(v) and v > 0 for v in (lumiere, douce, forte))
            or not math.isclose(douce, .8 * lumiere, rel_tol=1e-5)
            or not math.isclose(forte, 1.2 * lumiere, rel_tol=1e-5)):
        erreurs.append("Éclairages de comparaison absents ou incohérents.")
    vues.extend(("1-lumiere-douce", "1-lumiere-forte"))

    niveaux = site.get("parking", {}).get("levels", [])
    if site.get("eventName") or any(k.startswith("visite_") for k in mesures):
        arrivee, depart, commun, cadres, ecart = valeurs(
            "visite_", "arrivee_images depart_images recouvrements cadrages ecart_px")
        if (not all(_compteur(n, 1) for n in (arrivee, depart, cadres)) or cadres != 7
                or not _compteur(commun) or commun > arrivee + depart
                or not comparaison.nombre(ecart) or ecart <= 0):
            erreurs.append("Visite et car · trajet, séparation à quai ou cadrages incomplets.")
        vues.extend(("1-visite-et-car", "1-visite-proche", "1-visite-large"))
        service = next((i for i, p in enumerate(niveaux, 1) if p.get("shuttleSeats", 0) > 0), None)
        if service or any(k.startswith("visite_navette_") for k in mesures):
            etage, pas, visibles, partiels, ecart = valeurs(
                "visite_navette_", "niveau pas positions recouvrements ecart_px")
            periode = niveaux[service - 1].get("shuttleSeconds") if service else None
            if (not _compteur(etage, 1) or etage != service or not comparaison.nombre(periode)
                    or not _compteur(pas, 1) or pas != math.ceil(periode * 30)
                    or not _compteur(visibles, 2) or not _compteur(partiels) or not partiels <= visibles <= pas
                    or not comparaison.nombre(ecart) or ecart <= 0):
                erreurs.append("Navette régulière · niveau, horaire, positions ou écart incohérents.")
            vues.append("1-visite-navette")

    lieux = site.get("facilities", [])
    for i, _ in enumerate(site.get("zones", []), 1):
        attendu = sum(f.get("zone") == i - 1 for f in lieux)
        n, inclus, masques, largeur, marge, debord = valeurs(
            f"quartier_{i}_", "batiments cadres masques largeur marge_px debord_px")
        if (not _compteur(n, 1) or n != attendu or not _compteur(inclus) or not _compteur(masques)
                or not masques <= inclus <= n or not all(map(comparaison.nombre, (largeur, marge, debord)))
                or largeur <= 0 or marge * debord != 0 or (inclus < n) != (debord > 0)):
            erreurs.append(f"Quartier {i} · cadrage incomplet ou mesures contradictoires.")
        vues.append(f"4-quartier-{i}")

    def chantiers(famille, niveaux, initial, temoin, valeur):
        cle = "travaux_" + famille + "_"
        n, limite, attente, fin, pas, mode = valeurs(
            cle, "niveau limite attente_pct fin_pct pas " + temoin)
        if (not _compteur(n, 1) or not _compteur(limite, 2) or n >= limite
                or limite != len(niveaux) or initial is not None and n != initial
                or not _compteur(mode) or mode != int(valeur) or not _compteur(pas, 1)
                or attente != 99 or not comparaison.nombre(fin)
                or abs(fin - 100 * (n + 1) / limite) > .05):
            erreurs.append(f"Travaux · {famille} · niveau, échéance ou réouverture incohérents.")
        vues.extend(("3-travaux-" + famille, "3-travaux-" + famille + "-fin"))

    disponibles = [f for f in lieux if f.get("role") != "entrance" and len(f.get("levels", [])) > 1]
    if disponibles:
        choix = next((f for f in disponibles if f.get("batch") and f.get("role") == "activity"
                      and f["levels"][0].get("slots", 1) > 1), disponibles[0])
        chantiers("installation", choix["levels"], 1, "cycle", bool(choix.get("batch")))
        if mesures.get("travaux_installation_sortie_pct") != 99:
            erreurs.append("Travaux · la jauge doit encore attendre la sortie du dernier client à 99 %.")
        vues.append("3-travaux-sortie")
    navette = next((i for i, p in enumerate(niveaux[:-1], 1) if p.get("shuttleSeats", 0) > 0), None)
    if navette or any(k.startswith("travaux_parking_") for k in mesures):
        chantiers("parking", niveaux, navette, "navette", bool(navette))
    return vues, erreurs


def _passages_parking(mesures, fige):
    """Les dix captures ont leur propre mesure, distincte du minimum du banc en accéléré."""
    cles = {k for k in mesures if k.startswith("parking_vue_")}
    if fige and not cles:
        return []
    erreurs, attendues = [], set()
    for niveau in range(1, len(parking.NIVEAUX) + 1):
        prefixe = f"parking_vue_N{niveau}_"
        champs = [prefixe + k for k in ("pas", "pas_proches", "minimum_mm", "capture_mm")]
        attendues.update(champs)
        pas, proches, minimum, photo = (mesures.get(k) for k in champs)
        # Le dernier niveau peut être vu une seconde fois après la fin des achats.
        if not (_compteur(pas, 1800) and (pas == 1800 or (niveau == len(parking.NIVEAUX) and pas == 3600))
                and _compteur(proches, 1) and proches <= pas and comparaison.nombre(minimum)
                and comparaison.nombre(photo) and 0 <= minimum < 9000 and minimum <= photo <= 9000):
            erreurs.append(f"Parking N{niveau} · mesure de passage manquante ou incohérente à la capture")
    if cles - attendues:
        erreurs.append("Mesures de passage étrangères aux dix niveaux du parking")
    return erreurs


def lire_masques(mesures):
    """À afficher au pilote après vérification, sans orienter la lecture indépendante."""
    zones = ("tête", "torse", "main gauche", "main droite")
    prefixe = "masques du guichet · poste "
    return [f"{k[len(prefixe):]} ({', '.join(z for i, z in enumerate(zones) if int(valeur) & (1 << i))})"
            for k, valeur in mesures.items() if k.startswith(prefixe) and valeur]


def _masques_guichet(mesures, postes, agents):
    """Un masque sert à orienter le regard. Un échantillon incomplet ne prouve rien."""
    prefixe = "masques du guichet · "
    lus = {k[len(prefixe):]: v for k, v in mesures.items() if k.startswith(prefixe)}
    if not postes:
        return ["Masques sans guichet à examiner"] if lus else []
    dials = lus.pop("cadrans", None)
    points = lus.pop("repères", None)
    signales = lus.pop("postes signalés", None)
    if not _compteur(dials, 1) or dials > postes:
        return ["Guichet · attendre un paiement avec cadran visible"]
    if not _compteur(points) or points != 4 * agents or set(lus) != {f"poste {i + 1}" for i in range(agents)}:
        return ["Guichet · relever la tête, le torse et les deux mains de chaque employé"]
    if (any(not _compteur(v) or v > 15 for v in lus.values())
            or not _compteur(signales) or signales != sum(v != 0 for v in lus.values())):
        return ["Guichet · masques des employés incohérents"]
    return []


def verifier_equipes(racine, site, mesures, fige=False):
    """Les employés proviennent des niveaux Blender, pas des places réservées aux clients."""
    if fige:
        return [], []
    erreurs, attendues, vues = [], {}, []
    postes = agents = 0
    for lieu in site.get("facilities", []):
        niveaux = lieu.get("levels")
        if not niveaux:
            continue
        nom = lieu.get("id")
        if not conception.identifiant(nom):
            erreurs.append("Équipe sans identifiant valide")
            continue
        try:
            fiche = lire(Path(racine) / "Fabrique/fiches" / (nom + ".json"))
            equipe = fiche["niveaux"][str(len(niveaux))].get("employes", [])
            if not isinstance(equipe, list) or not all(isinstance(e, dict) and e.get("pose") for e in equipe):
                raise ValueError
        except (OSError, KeyError, ValueError, TypeError, AttributeError):
            erreurs.append(f"{nom} · fiche du dernier niveau absente ou équipe illisible")
            continue
        if not equipe:
            continue
        if not lieu.get("batch"):
            vues.append("5-guichet" if lieu.get("role") == "entrance" else "5-service-" + nom)
            if lieu.get("role") == "entrance":
                places = niveaux[-1].get("places", []) if isinstance(niveaux[-1], dict) else None
                if not isinstance(places, list) or not all(isinstance(p, dict) for p in places):
                    erreurs.append(f"{nom} · postes du guichet illisibles")
                    continue
                postes = sum(p.get("mode") == "guichet" for p in places)
                agents = len(equipe)
        travail = sum(e["pose"] == "travail" for e in equipe)
        cle = "équipe " + nom + " · "
        attendues[cle + "en place"] = len(equipe)
        attendues[cle + "mode réduit"] = len(equipe)
        attendues[cle + "travail animé"] = travail
        attendues[cle + "gestes distincts"] = min(travail, 5)
    for cle, nombre in attendues.items():
        if not _compteur(mesures.get(cle)) or mesures[cle] != nombre:
            erreurs.append(f"{cle} · effectif ou geste rendu incohérent")
    if any(cle.startswith("équipe ") and cle not in attendues for cle in mesures):
        erreurs.append("Équipe étrangère aux fiches du parc")
    erreurs.extend(_masques_guichet(mesures, postes, agents))
    return vues, erreurs


def verifier_captures(racine, site, mesures, fige=False):
    """Contrôler les mêmes vues avant les empreintes de l'étape et à la relecture du dossier."""
    groupes, erreurs = vues_groupes(site, mesures, fige)
    cabines, anomalies = vues_cabines(site, mesures, fige)
    groupes.extend(cabines)
    erreurs.extend(anomalies)
    equipes, anomalies = verifier_equipes(racine, site, mesures, fige)
    groupes.extend(v for v in equipes if v not in groupes)
    erreurs.extend(anomalies)
    erreurs.extend(_passages_parking(mesures, fige))
    passages = {"cas géométriques de passage": 20 if fige else 24, "allées contrôlées sous le relief": 1,
                "couples pièce fixe hors relief et allée": 0, "couples rotation et allée": 0}
    # Le compteur des allées existe aussi dans les anciens lecteurs.
    if not fige or any(k in mesures for k in passages if k != "allées contrôlées sous le relief"):
        for cle, minimum in passages.items():
            if not _compteur(mesures.get(cle), minimum):
                erreurs.append(f"Contrôle de passage absent ou incomplet · {cle}")
    vues = ["1-accueil", "2-fiche", "4-parc-complet", "4-panorama", "4-ouest", "4-est", "7-vedette"]
    interface, anomalies = vues_interface(site, mesures, fige)
    erreurs.extend(anomalies)
    vues.extend(interface)
    if not fige:
        # L'ouverture vide, l'office et le paysage aux trois zooms : ce que les anciennes revues ne montraient jamais.
        vues.extend(v for L in regard.POINTS for v in L[2] if v not in vues and not v.startswith("8-parking-"))
        voiture = mesures.get("premiere_voiture_s")
        if not comparaison.nombre(voiture) or not 0 < voiture <= 5:
            erreurs.append("Première voiture absente dans les cinq secondes du lecteur")
        # La création du véhicule ne prouve pas sa présence dans le champ.
        ecran, vue, passagers, marge, taille = (mesures.get(k) for k in (
            "premiere_voiture_ecran_s", "premiere_voiture_vue_s", "premiers_visiteurs_s", "premiere_voiture_marge_pct",
            "premiere_voiture_taille_px"))
        if (not all(comparaison.nombre(v) for v in (voiture, ecran, vue, passagers, marge, taille))
                or not voiture <= ecran <= 5 or not ecran <= vue < passagers <= 30
                or not 10 <= marge < 50 or taille < 8):
            erreurs.append("Première voiture absente de l’écran à cinq secondes ou non cadrée avant ses passagers")
    vues.extend(f"8-parking-{n:02}" for n in range(1, len(parking.NIVEAUX) + 1))
    images = {}
    for vue in vues + groupes:
        chemin = f"Fabrique/revue/{vue}.png"
        image = comparaison.empreinte_vue_portrait(racine, chemin)
        if not image:
            erreurs.append(f"Capture PNG portrait absente ou invalide · {chemin}")
        elif image in images:
            erreurs.append(f"Capture PNG dupliquée · {chemin} et {images[image]}")
        else:
            images[image] = chemin
    return erreurs


def verifier(dossier):
    """Liste les preuves absentes, périmées, illisibles ou en échec."""
    try:
        racine = Path(dossier).resolve()
        if not (racine / "Fabrique").is_dir():
            return [f"Dossier de production introuvable · {racine / 'Fabrique'}"]
    except (OSError, ValueError, TypeError, RuntimeError) as exc:
        return [f"Chemin de production invalide · {exc}"]
    erreurs = []

    def fichier(nom):
        p = racine / nom
        if not p.is_file() or p.stat().st_size == 0:
            erreurs.append(f"Fichier manquant ou vide · {nom}")

    def rapport(nom):
        try:
            valeur = lire(racine / nom)
            if isinstance(valeur, dict) and valeur:
                return valeur
            erreurs.append(f"Objet JSON vide ou invalide · {nom}")
        except (OSError, ValueError) as exc:
            erreurs.append(f"Lecture impossible · {nom} · {exc}")
        return {}

    try:
        p = chaine.Production(racine)
        if not p.concept:
            return ["Fabrique/concept.json absent ou vide"]
        etapes = p.etat.get("etapes")
        if not isinstance(etapes, dict) or not etapes:
            return ["Fabrique/etat.json absent ou sans étapes"]
        for nom in chaine.ETAPES:
            if nom == "paysage" and p.etat.get("paquet_fige"):
                continue
            etape = etapes.get(nom, {})
            if not isinstance(etape, dict) or etape.get("statut") != "faite" or etape.get("defauts"):
                erreurs.append(f"{nom} · étape absente, incomplète ou en échec")
            elif etape.get("cle") != p.cle(nom):
                erreurs.append(f"{nom} · empreinte périmée")
            elif not p._present(nom):
                erreurs.append(f"{nom} · sorties absentes ou modifiées depuis la validation")

        site = rapport("Fabrique/Site.json")
        for nom in ("carte", "prix"):
            rapport(f"Fabrique/{nom}.json")
        sons = rapport("Assets/Jeu/Donnees/Sons.json").get("sons", [])
        cles = [s.get("cle") for s in sons]
        mesures = rapport("Fabrique/sons.json").get("mesures", {})
        if not cles or len(set(cles)) != len(cles) or set(cles) != set(mesures):
            erreurs.append("Registres des sons absents ou divergents")
        registre = rapport("Fabrique/modeles.json")
        personnages = registre.get("personnages", {}).get("triangles", {})
        if not personnages:
            erreurs.append("Registre des personnages absent")
        for noms, sous_dossier, extension in ((cles, "Sons", "wav"), (personnages, "Modeles", "fbx")):
            for cle in noms:
                if conception.identifiant(cle):
                    fichier(f"Assets/Jeu/{sous_dossier}/{cle}.{extension}")
                else:
                    erreurs.append(f"Identifiant de ressource invalide · {sous_dossier}")
        niveaux = {i["id"]: len(i["paliers"]) for i in p.concept["installations"]}
        niveaux["parking"] = len(parking.NIVEAUX)
        for nom, cle in modeles.attendus(p.concept, p.d).items():
            if not conception.identifiant(nom):
                erreurs.append("Identifiant de modèle invalide")
                continue
            if registre and registre.get(nom, {}).get("cle") != cle:
                erreurs.append(f"Fabrique/modeles.json · modèle absent ou périmé · {nom}")
            fichier(f"Fabrique/Blender/{nom}.blend")
            if nom == "communs":
                for modele in ("navette", "escale"):
                    fichier(f"Assets/Jeu/Modeles/{modele}.fbx")
                continue
            fiche = rapport(f"Fabrique/fiches/{nom}.json")
            for n in range(1, niveaux.get(nom, 0) + 1):
                if fiche and not fiche.get("niveaux", {}).get(str(n)):
                    erreurs.append(f"Fiche incomplète · {nom} · niveau {n}")
                fichier(f"Assets/Jeu/Modeles/{nom}_{n}.fbx")

        minute = None
        fige = p.etat.get("paquet_fige")
        for etape, nom, champ in (("economie", "equilibre", "profils"),
                                  ("epreuves", "epreuves", "mesures"),
                                  ("revue", "revue/revue", "verifie")):
            chemin = f"Fabrique/{nom}.json"
            r = rapport(chemin)
            if not r:
                continue
            if r.get("defauts") != []:
                erreurs.append(f"{chemin} · échec ou liste de défauts absente · {str(r.get('defauts'))[:180]}")
            mesures = etapes.get(etape, {}).get("mesures", {})
            if etape == "economie":
                minute = r.get("premiere_minute")
            if etape == "epreuves":
                if "charge_partielle" in r:
                    erreurs.append(f"{chemin} · relevé de charge partiel")
                erreurs.extend(verifier_sorties(site, r.get("mesures"), fige))
                erreurs.extend(verifier_promenades(site, r.get("mesures"), fige, p.concept))
            if etape == "revue":
                if not revue_complete(r):
                    erreurs.append(f"{chemin} · revue inachevée, partielle ou sans mesures")
                elif {m["nom"]: round(m["valeur"], 1) for m in r["mesures"]} != mesures.get("mesures"):
                    erreurs.append(f"{chemin} · mesures différentes de l’état enregistré")
                else:
                    erreurs.extend(confronter_ouverture(minute, mesures["mesures"], fige, site))
                    brutes = {m["nom"]: m["valeur"] for m in r["mesures"]}
                    erreurs.extend(verifier_captures(racine, site, brutes, fige))
                    from . import direction, previsualisation
                    try:
                        previsualisation.mesurer(p, fige=fige, relecture=True)
                        direction.mesurer(p, brutes, fige=fige, relecture=True)
                    except Refus as exc:
                        erreurs.extend(exc.defauts)
            attendu = mesures if etape == "epreuves" else mesures.get(champ)
            releve = r.get(champ)
            if etape == "epreuves" and not fige:
                from . import economie
                tours = rapport("Fabrique/circulation.json")
                if economie.reprise_circulation(p.f):
                    erreurs.append("Fabrique/circulation-complete.json · trente cas à reprendre avant livraison")
                if tours.get("defauts") != []:
                    erreurs.append("Fabrique/circulation.json · trente minutes de circulation à reprendre")
                try:
                    releve = dict(releve or {}, **economie.bilan_circulation(tours, site))
                except Refus as exc:
                    erreurs.extend([f"Fabrique/circulation.json · {exc}", *exc.defauts])
                    releve = None
            if not releve or releve != attendu:
                erreurs.append(f"{chemin} · {champ} absent ou différent de l’état enregistré")

        fichier("Fabrique/revue/premiere-image.html")
        bilan = rapport("Fabrique/revue/premiere-image.json")
        if (bilan.get("schema") != 1 or bilan.get("capture") != "1-accueil.png"
                or bilan.get("mini") is not False
                or not all(isinstance(bilan.get(k), dict) for k in ("jeu", "reference"))):
            erreurs.append("Comparaison de la première image incomplète ou étrangère à la revue")
        for essais in (True, False):
            jeu = plateforme.lecteur(essais)
            fichier(plateforme.programme(racine / jeu).relative_to(racine))
        for nom in (plateforme.LANCEUR, "START_HERE.md", *plateforme.pieces()):
            fichier(nom)
        if not fige:
            erreurs.extend(paysage.verifier(p.d, p.concept))
            erreurs.extend(f"{nom} · {d[0]}" for _, nom, d in demarche.manques(p))
            erreurs.extend(regard.defauts(p.d))
        qa3d.exiger_validation(p.d, p.concept)
    except Refus as exc:
        erreurs.append(str(exc))
    except (OSError, ValueError, TypeError, KeyError, AttributeError, IndexError, OverflowError) as exc:
        erreurs.append(f"Preuves de production illisibles · {exc}")
    return erreurs


def main():
    for flux in (sys.stdout, sys.stderr):
        if hasattr(flux, "reconfigure"):
            flux.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dossier", type=Path)
    erreurs = verifier(parser.parse_args().dossier)
    if erreurs:
        print("\n".join(erreurs), file=sys.stderr)
        return 1
    print("Preuves de production cohérentes. Aucun jeu lancé.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
