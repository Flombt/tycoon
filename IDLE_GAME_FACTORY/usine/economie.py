"""Équilibrage : le banc fait jouer le vrai moteur, ce module lit les résultats, ajuste et recommence."""
import json
import os
from pathlib import Path
import re
import subprocess

from .assemblage import assembler, cout_choix, duree
from .commun import CACHE, COPIE, SOCLE, USINE, Refus, dire, ecrire, empreinte, lire
from .unity import PAQUET, paquet_jeu

MOTEUR = SOCLE / PAQUET / "Core"

# Bornes tirées des deux premiers jeux : prix dérisoires, revenus incontrôlés, longues attentes et bâtiments vides ont tous existé.
REGLES = dict(premier_achat_s=20, achats_3min=8, sec_10min_s=90, sec_max_s=210, zone2_min=(3, 25), duree_h=(1.5, 6), ecart_profils=1.5,
              croissance=20, absence_min=60, occupation=(0.22, 0.95), occupation_service=(0.05, 0.97),
              note=(3.56, 5.0))  # 64 % de satisfaction, comme avant, sur l’échelle de 1 à 5 de l’interface

# Tous doivent finir. Le premier achat du distrait est cadencé à 40 s et le
# profil absent vérifie aussi le retour après sauvegarde. Ces deux cas ne
# sont pas soumis au seuil de 20 s du premier achat.
CHRONOMETRES = ("actif", "rentable", "batisseur", "obstine", "maladroit")
SURETE = ("distrait", "absent")


# Deux propriétés utilisées uniquement par les épreuves des paquets récents.
# Une erreur dans le moteur, le tarif ou tout autre membre bloque le banc entier.
_ANCIEN = re.compile(r"\bEpreuves\.cs\(\d+,\d+\).*\bCS(?:0117|1061)\b.*\bParkSession\b.*\b(?:ArrivalsClosed|ParkingBuildProgress)\b")
_CACHE_REDUIT = "economie"
_PORTEE_REDUITE = dict(mode_banc="economie_seule", ouverture_approximative=True, epreuves_disponibles=False)


def _construire(moteur, lieu, cle, *, economie_seule=False):
    args = ["dotnet", "build", str(USINE / "banc/banc.csproj"), "-c", "Release", "-v", "q", "--nologo",
            f"-p:Core={moteur}{os.sep}", f"-p:Sorties={lieu}{os.sep}"]
    if economie_seule:
        args.append("-p:EconomieSeule=true")
    r = subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        lignes = (r.stdout + "\n" + r.stderr).splitlines()
        erreurs = list(dict.fromkeys(l.strip() for l in lignes if re.search(r"\b(?:error|erreur)\b(?!\()", l, re.I)))
        return erreurs or ["Le SDK .NET 10 manque peut-être : python -m usine poste"]
    (lieu / "empreinte.txt").write_text(cle)
    return []


def compiler(moteur=MOTEUR, *, commande=None):
    """Le banc complet reste prioritaire, y compris pour un paquet figé."""
    if not moteur.is_dir():
        raise Refus("Moteur de simulation introuvable", ["Restaurer le dossier Core du paquet du jeu."])
    cle = empreinte(moteur, USINE / "banc")
    lieu = CACHE / f"banc-{COPIE}" / cle
    reduit = lieu / _CACHE_REDUIT
    repli = moteur != MOTEUR and commande in ("tarifer", "occuper", "jouer", "minute")
    for dossier in ((lieu, reduit) if repli else (lieu,)):
        sortie = dossier / "bin/banc.exe"
        marque = dossier / "empreinte.txt"
        if sortie.is_file() and marque.is_file() and marque.read_text() == cle:
            return sortie
    erreurs = _construire(moteur, lieu, cle)
    if erreurs and moteur != MOTEUR and all(_ANCIEN.search(e) for e in erreurs):
        if not repli:
            raise Refus("Paquet figé incompatible avec les épreuves actuelles", [
                "Conserver le jeu original et paquet_fige dans Fabrique/etat.json.",
                "Sur une copie du jeu, rapprocher les modifications du paquet du socle actuel puis rejouer les épreuves.",
                *erreurs[:8]])
        dire("Paquet figé ancien. Seule la simulation économique est disponible avec ce moteur.")
        lieu = reduit
        erreurs = _construire(moteur, lieu, cle, economie_seule=True)
    if erreurs:
        raise Refus("Le moteur ne compile pas", erreurs[:8])
    return lieu / "bin/banc.exe"


def banc(commande, site, *args):
    fabrique = Path(site).resolve().parent
    fige = lire(fabrique / "etat.json", {}).get("paquet_fige", False)
    moteur = paquet_jeu(fabrique.parent, fige) / "Core"
    exe = compiler(moteur, commande=commande)
    r = subprocess.run([str(exe), commande, str(site), *map(str, args)], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        raise Refus(f"Banc « {commande} » arrêté", [l.strip() for l in r.stderr.splitlines() if "Exception" in l or "bloqu" in l][:3] or r.stderr.splitlines()[:3])
    resultat = json.loads(r.stdout)
    # Seuls les profils et la première minute appellent OpenForVisitors.
    # Le binaire réduit peut être réutilisé sans repasser par la compilation.
    if fige and commande in ("jouer", "minute") and Path(exe).parent.parent.name == _CACHE_REDUIT:
        for mesure in (resultat if commande == "jouer" else [resultat]):
            mesure.update(_PORTEE_REDUITE)
    return resultat


def juger(concept, bilans):
    """Défauts d'après les parties jouées."""
    R, d = REGLES, []
    P = {b["profil"]: b for b in bilans}
    if len(P) != len(bilans) or set(P) != set(CHRONOMETRES + SURETE):
        raise Refus("Profils de progression incomplets", ["Profils reçus · " + ", ".join(b["profil"] for b in bilans)])
    for b in bilans:
        n = b["profil"]
        d += [f"{n} : {e}" for e in sorted(set(b["erreurs"]))]
        if b["fin"] < 0:
            d.append(f"{n} : la partie ne se termine pas (blocage ou prix hors d'atteinte)")
        if b["premier"] < 0:
            d.append(f"{n} : aucun achat effectué")
        elif n in CHRONOMETRES and b["premier"] > R["premier_achat_s"]:
            d.append(f"{n} : premier achat à {b['premier']:.0f} s")
        # tout mettre dans un seul bâtiment, ou dépenser d'un coup les gains d'une absence, fait attendre un peu plus : c'est un choix
        if b["secheresse10"] > R["sec_10min_s"] * (1.6 if n in ("obstine", "maladroit", "absent") else 1):
            d.append(f"{n} : {b['secheresse10']:.0f} s sans rien pouvoir acheter dans les dix premières minutes")
        if b["secheresse"] > R["sec_max_s"]:
            d.append(f"{n} : {b['secheresse']:.0f} s sans rien pouvoir acheter vers {b['secheresseA']} min")
        if b["gainAbsence"] > R["absence_min"]:
            d.append(f"{n} : une absence rapporte {b['gainAbsence']:.0f} min de revenus")
    a = P["actif"]
    if a["achats3"] < R["achats_3min"]:
        d.append(f"seulement {a['achats3']} achats en trois minutes")
    if not R["zone2_min"][0] <= a["zones"][1] <= R["zone2_min"][1]:
        d.append(f"deuxième zone à {a['zones'][1]} min")
    if not R["duree_h"][0] <= a["fin"] / 60 <= R["duree_h"][1]:
        d.append(f"progression complète en {a['fin'] / 60:.1f} h")
    if a["revenuFin"] > max(1, a["revenu10"]) * R["croissance"] * len(concept["zones"]):
        d.append(f"revenus multipliés par {a['revenuFin'] / max(1, a['revenu10']):.0f} après la dixième minute")
    fins = [b["fin"] for b in bilans if b["profil"] != "absent" and b["fin"] > 0]
    if fins and max(fins) / min(fins) > R["ecart_profils"]:
        d.append(f"un style de jeu va {max(fins) / min(fins):.1f} fois plus vite qu'un autre")
    if not R["note"][0] <= a["note"] <= R["note"][1]:
        d.append(f"satisfaction finale de {a['note']} étoiles")
    for k, u in _usages(concept, a["usage"]).items():
        d.append(f"{k} : " + (f"occupé à {u:.0%} seulement en fin de partie" if u < 0.5 else f"saturé ({u:.0%})"))
    return d


def _usages(concept, usage, marge=1.0):
    """installations trop vides ou saturées"""
    hors = {}
    for i in concept["installations"]:
        bas, haut = REGLES["occupation"] if i["role"] == "activity" else REGLES["occupation_service"]
        u = usage.get(i["id"], 0)
        bas *= 0.7 if i["mode"] == "groupe" else 1      # un départ groupé laisse des sièges vides entre deux séances
        if u < bas * marge or u > haut:
            hors[i["id"]] = u
    return hors


def premier_choix(concept, prix):
    """Conserver le choix du témoin dans les tarifs réels, si le concept le demande.

    On laisse les projets antérieurs, les niveaux acquis et les autres zones intacts.
    L'offre suivante doit coûter davantage, même après un arrondi du banc.
    """
    choix = concept.get("premier_choix")
    if choix is None:
        return
    double = choix.get("guichet") == "places"
    cout = cout_choix(concept)
    prix["depart"] = 0

    def reserver(liste, debut, prioritaire=False):
        if prioritaire:
            liste[debut] = cout
            debut += 1
        plancher = cout + 1
        for n in range(debut, len(liste)):
            if liste[n] >= plancher:
                break
            liste[n] = plancher
            plancher += 1

    for i in concept["installations"]:
        if i["zone"] != 0:
            continue
        offre = prix["installations"][i["id"]]
        guichet = i["role"] == "entrance"
        reserver(offre["niveaux"], i.get("ouvert", 0), i["id"] == choix["capacite"] or (guichet and double))
        reserver(offre["vitesse"], 0, guichet and not double)
        if i.get("prix") != 0:
            reserver(offre["tarif"], 0)
    reserver(prix["parking"], 1)
    reserver(prix["zones"], 1)


def verifier_choix(concept, minute):
    """Les deux achats voulus sont-ils vraiment disponibles et appliqués dans le lecteur ?"""
    choix = concept.get("premier_choix")
    if not choix:
        return []
    cible = choix["capacite"]
    caisse = next(i["id"] for i in concept["installations"] if i["role"] == "entrance")
    attendu = {(caisse, "Level" if choix.get("guichet") == "places" else "Speed"), (cible, "Level")}
    cout = cout_choix(concept)
    erreurs = []
    for r in (minute, minute["suite"]):
        offres = r["choix"]
        if (len(offres) != 2 or {(p["cible"], p["type"]) for p in offres} != attendu
                or any(p["prix"] != cout or p["debit"] != cout for p in offres)):
            erreurs.append(f"premier choix à {r['duree_s']} s · les deux options de {cout} pièces ne sont pas disponibles")
            continue
        if r["duree_s"] == 180:
            for p in offres:
                cle = p["cible"]
                attribut = "places" if p["type"] == "Level" else "debitTheoriqueParMin"
                if p["installations"][cle][attribut] <= r["sansAchat"]["installations"][cle][attribut]:
                    erreurs.append(f"premier choix sans effet sur {attribut} · {cle}")
    return erreurs


def equilibrer(concept, carte, dossier, fiches=None, heures=None, tours=None):
    """cherche des durées puis des prix qui passent toutes les règles ; écrit prix.json et Site.json"""
    heures = heures or concept.get("duree_h", 3)
    objectif_h = heures
    tours = tours or max(5, 4 + len(concept["zones"]))     # plus de zones, plus de réglages à accorder
    site = dossier / "Site.json"
    durees, attraits, courbe, pente, elan, meilleur = {}, {}, 1.1, 1.0, 1.0, None
    modes = {i["id"]: i["role"] for i in concept["installations"]}

    PAR_ID = {i["id"]: i for i in concept["installations"]}

    def ajuster(k, u, cible):
        """séjour plus long ou plus court ; si la durée est déjà à sa limite crédible, c'est l'envie d'y aller qui change"""
        i, n = PAR_ID[k], len(PAR_ID[k]["paliers"])
        place = (fiches or {}).get(k, {}).get(str(n), ())
        f = durees.get(k, 1)
        g = round(max(0.5, min(7, f * (0.8 if u > 0.5 else min(1.9, max(1.12, cible / max(u, 0.02)))))), 2)
        if duree(i, n, g, place) != duree(i, n, f, place):
            durees[k] = g
        else:
            attraits[k] = round(max(0.6, min(2.2, attraits.get(k, 1) * (0.88 if u > 0.5 else 1.14))), 2)

    def tarifer():
        ecrire(site, assembler(concept, carte, fiches, dict(durees=durees, attraits=attraits, pente=pente)), compact=True)
        prix = banc("tarifer", site, heures, courbe, elan)
        premier_choix(concept, prix)
        prix["durees"], prix["attraits"], prix["pente"] = dict(durees), dict(attraits), pente
        return prix

    # 1. les durées : un bâtiment agrandi ne doit pas rester vide
    for tour in range(14):
        ecrire(site, assembler(concept, carte, fiches, dict(durees=durees, attraits=attraits, pente=pente)), compact=True)
        usage = banc("occuper", site)
        hors = _usages(concept, usage, 1.25)
        avant = dict(durees), dict(attraits)
        for k, u in hors.items():
            ajuster(k, u, 0.36 if modes[k] == "activity" else 0.14)
        if (durees, attraits) == avant:
            break
    dire(f"  durées réglées en {tour + 1} passage(s), {usage['_marche']:.0%} du temps à marcher, {usage['_file']:.0%} en file")
    # 2. les prix, jugés par sept façons de jouer
    tentatives = []
    for tour in range(1, tours + 1):
        prix = tarifer()
        journal = prix.pop("journal")
        ecrire(site, assembler(concept, carte, fiches, prix), compact=True)
        bilans = banc("jouer", site, max(9, heures * 3))
        d = juger(concept, bilans)
        actif = next(b for b in bilans if b["profil"] == "actif")
        tentatives.append(dict(tour=tour, cible_h=round(heures, 3), courbe=round(courbe, 3), pente=pente, elan=elan,
                               duree_actif_min=round(actif["fin"], 2), defauts=d,
                               attentes_10min={b["profil"]: dict(duree_s=b["secheresse10"],
                                                               origine=b.get("attenteMax10")) for b in bilans}))
        dire(f"  équilibrage {tour} : {len(d)} défaut(s)" + (f", {d[0]}" if d else ""))
        if meilleur is None or len(d) < len(meilleur[0]):
            meilleur = (d, prix, bilans, journal, tour)
        if not d:
            break
        reglages = dict(durees), dict(attraits), courbe, heures, pente, elan
        if any("revenus multipliés" in x for x in d):
            pente = round(max(0.4, pente * 0.8), 3)
        for k, u in _usages(concept, actif["usage"]).items():
            ajuster(k, u, u * 1.3)
        debut = any("dix premières minutes" in x for x in d)
        if debut and elan > 0.5:
            elan = round(elan - 0.1, 2)      # les tout premiers prix ne dépendent ni de la courbe ni de la durée
        if any("sans rien pouvoir acheter vers" in x for x in d) or debut and reglages[-1] <= 0.5:
            courbe = max(0.6, courbe - 0.15)
            heures *= 0.93
        elif any("progression complète" in x for x in d):
            heures *= 1.15 if actif["fin"] / 60 < REGLES["duree_h"][0] else 0.85
        if (durees, attraits, courbe, heures, pente, elan) == reglages:
            break          # plus aucun réglage disponible : inutile de rejouer la même partie
    d, prix, bilans, journal, retenu = meilleur
    ecrire(dossier / "prix.json", prix)
    ecrire(site, assembler(concept, carte, fiches, prix), compact=True)
    a = next(b for b in bilans if b["profil"] == "actif")
    minute = banc("minute", site)
    d = d + minute["defauts"] + verifier_choix(concept, minute)
    lent = max((b for b in bilans if b["fin"] >= 0), key=lambda b: b["fin"], default=None)
    attente = max((b for b in bilans if b["profil"] != "absent"), key=lambda b: b["secheresse"])
    ouverture = "même ouverture que le joueur"
    if minute.get("ouverture_approximative"):
        ouverture = "ouverture approximative sans les ajustements de préparation et d’arrivée du lecteur figé"
        dire(f"  Banc économique · {ouverture}. Épreuves de charge indisponibles.")
    bilan = dict(tours=tour, defauts=d, duree_h=round(a["fin"] / 60, 2), premier_achat_s=a["premier"], achats_3min=a["achats3"], zones_min=a["zones"],
                 revenus=[a["revenu10"], a["revenuFin"]], attente_max_s=attente["secheresse"],
                 occupation=a["usage"], note=a["note"], profils={b["profil"]: round(b["fin"], 1) for b in bilans},
                 objectif_h=objectif_h, tour_retenu=retenu, tentatives=tentatives, journal_tarification=journal,
                 premiere_minute=minute, profils_chronometres=CHRONOMETRES, profils_surete=SURETE,
                 profil_le_plus_lent=lent["profil"] if lent else None, profil_attente_max=attente["profil"],
                 mesures_par_profil={b["profil"]: b for b in bilans},
                 unites=dict(fin="minutes actives jusqu’à tous les achats, -1 si inachevé", zones="minutes actives",
                             journal_tarification="simulation de calibration avant réglage du premier choix, prix définitifs dans prix.json",
                             premiere_minute=f"{ouverture} à 60 et 180 s, première vente par métier, un achat au plus, attente cumulée en secondes-personnes depuis le choix",
                             premier="secondes actives", secheresse="secondes sans offre accessible",
                             secheresseA="fin de l’attente en minutes actives", gainAbsence="minutes de recettes",
                             usage="fractions mesurées pendant 8 min après 10 min de stabilisation",
                             courbe=["minute active", "pièces/min", "solde", "visiteurs dans le parc"]))
    if minute.get("ouverture_approximative"):
        bilan.update(_PORTEE_REDUITE)
    ecrire(dossier / "equilibre.json", bilan)
    if d:
        raise Refus(f"Économie non validée après {tour} essai(s)", d)
    dire(f"  {len(bilans)} profils terminés · actif {bilan['duree_h']:.2f} h · plus lent {lent['profil']} {lent['fin']:.1f} min"
         f" · attente maximale hors absences {attente['secheresse']} s ({attente['profil']})"
         f" · {len(minute['choix'])} choix comparés à la partie sans achat")
    return bilan


def eprouver(dossier):
    """blocages, réservations, sauvegarde, fichiers coupés, améliorations sans effet"""
    r = banc("eprouver", dossier / "Site.json")
    ecrire(dossier / "epreuves.json", r)
    if r["defauts"]:
        raise Refus("Simulation à corriger", r["defauts"])
    return r["mesures"]
