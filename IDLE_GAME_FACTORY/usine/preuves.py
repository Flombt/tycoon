"""Vérifie une production complète sur disque, sans exécuter le jeu ni lire de sauvegarde.

Depuis IDLE_GAME_FACTORY, utiliser python -B -m usine.preuves <dossier_du_jeu>.
Les empreintes sont celles de la chaîne. La présence d'un fichier ne prouve
ni son rendu visuel ni la jouabilité de la version finale.
"""
import argparse
from pathlib import Path
import sys

from . import chaine, comparaison, conception, modeles, parking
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
                or not comparaison.nombre(m.get("valeur")) or m["nom"] in mesures):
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


def vues_groupes(site, mesures, fige=False):
    """Retrouver les essais de ParkReview.LoadedRides à partir des niveaux réellement importés."""
    declares = {k.partition(" · ")[0] for k in mesures if k.startswith(("6-plein-", "6-file-courte-"))}
    if fige and not declares:
        # Un paquet ancien peut précéder les essais de charge instrumentés.
        return [], []
    erreurs, essais = [], {}
    courte = False
    for f in site.get("facilities", []):
        if not f.get("batch") or f.get("role") != "activity":
            continue
        niveaux = f.get("levels")
        if not niveaux or not conception.identifiant(f.get("id")):
            erreurs.append("Installation de groupe sans identifiant valide ou sans niveau")
            continue
        for n in sorted({1, len(niveaux)}):
            niveau = niveaux[n - 1]
            places = niveau.get("places")
            if not places or places[0].get("mode") not in ("elevation", "manege"):
                continue
            nom = f"{f['id']}-{n}"
            plein = "6-plein-" + nom
            essais[plein] = niveau
            # La file utilisable dépend aussi de la longueur réelle du chemin.
            # Le premier essai à quatre personnes ou plus permet de la raccourcir à trois.
            if not courte and n == 1 and mesures.get(plein + " · attendus", 0) >= 4:
                essais["6-file-courte-" + nom] = niveau
                courte = True
    for nom in sorted(declares - essais.keys()):
        erreurs.append(f"Essai de groupe étranger au site · {nom}")
    for nom, niveau in essais.items():
        def valeur(cle):
            return mesures.get(nom + " · " + cle, -1)
        attendu = valeur("attendus")
        if not (valeur("capacité") == niveau["slots"] and 0 < attendu <= min(niveau["slots"], niveau["queue"])
                and attendu % 1 == 0 and valeur("embarqués") == attendu
                and valeur("positions rendues") == 4 * attendu and 0 <= valeur("dérive mm") <= 15.000001
                and (not nom.startswith("6-file-courte-") or attendu == 3)):
            erreurs.append(f"Mesures de groupe incomplètes ou incohérentes · {nom}")
    return list(essais), erreurs


def verifier_captures(racine, site, mesures, fige=False):
    """Contrôler les mêmes vues avant les empreintes de l'étape et à la relecture du dossier."""
    groupes, erreurs = vues_groupes(site, mesures, fige)
    vues = ["1-accueil", "2-fiche", "4-parc-complet", "4-panorama", "4-ouest", "4-est", "7-vedette"]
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
            if etape == "revue":
                if not revue_complete(r):
                    erreurs.append(f"{chemin} · revue inachevée, partielle ou sans mesures")
                elif {m["nom"]: round(m["valeur"], 1) for m in r["mesures"]} != mesures.get("mesures"):
                    erreurs.append(f"{chemin} · mesures différentes de l’état enregistré")
                else:
                    fige = p.etat.get("paquet_fige")
                    erreurs.extend(confronter_ouverture(minute, mesures["mesures"], fige, site))
                    brutes = {m["nom"]: m["valeur"] for m in r["mesures"]}
                    erreurs.extend(verifier_captures(racine, site, brutes, fige))
            attendu = mesures if etape == "epreuves" else mesures.get(champ)
            if not r.get(champ) or r[champ] != attendu:
                erreurs.append(f"{chemin} · {champ} absent ou différent de l’état enregistré")

        fichier("Fabrique/revue/premiere-image.html")
        bilan = rapport("Fabrique/revue/premiere-image.json")
        if (bilan.get("schema") != 1 or bilan.get("capture") != "1-accueil.png"
                or bilan.get("mini") is not False
                or not all(isinstance(bilan.get(k), dict) for k in ("jeu", "reference"))):
            erreurs.append("Comparaison de la première image incomplète ou étrangère à la revue")
        for nom in ("Builds/Revue/Tycoon.exe", "Builds/Windows/Tycoon.exe", "Jouer.cmd", "START_HERE.md",
                    "Builds/Windows/UnityPlayer.dll", "Builds/Windows/Tycoon_Data/globalgamemanagers"):
            fichier(nom)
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
