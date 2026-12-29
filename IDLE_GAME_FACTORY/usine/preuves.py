"""Vérifie une production complète sur disque, sans exécuter le jeu ni lire de sauvegarde.

Depuis IDLE_GAME_FACTORY, utiliser python -B -m usine.preuves <dossier_du_jeu>.
Les empreintes sont celles de la chaîne. La présence d'un fichier ne prouve
ni son rendu visuel ni la jouabilité de la version finale.
"""
import argparse
from pathlib import Path
import sys

from . import chaine, conception, modeles, parking
from .commun import lire


def verifier(dossier):
    """Liste les preuves absentes, périmées, illisibles ou en échec."""
    racine = Path(dossier)
    if not (racine / "Fabrique").is_dir():
        return [f"Dossier de production introuvable · {racine / 'Fabrique'}"]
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
            if etape.get("statut") != "faite" or etape.get("defauts"):
                erreurs.append(f"{nom} · étape absente, incomplète ou en échec")
            elif etape.get("cle") != p.cle(nom):
                erreurs.append(f"{nom} · empreinte périmée")

        for nom in ("carte", "Site", "prix"):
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

        for etape, nom, champ in (("economie", "equilibre", "profils"),
                                  ("epreuves", "epreuves", "mesures"),
                                  ("revue", "revue/revue", "verifie")):
            chemin = f"Fabrique/{nom}.json"
            r = rapport(chemin)
            if not r:
                continue
            if r.get("defauts") != []:
                erreurs.append(f"{chemin} · échec ou liste de défauts absente · {str(r.get('defauts'))[:180]}")
            if etape == "revue" and (r.get("termine") is not True or not r.get("mesures")):
                erreurs.append(f"{chemin} · revue inachevée ou sans mesures")
            mesures = etapes.get(etape, {}).get("mesures", {})
            attendu = mesures if etape == "epreuves" else mesures.get(champ)
            if not r.get(champ) or r[champ] != attendu:
                erreurs.append(f"{chemin} · {champ} absent ou différent de l’état enregistré")

        for vue in ("1-accueil", "2-fiche", "4-parc-complet", "7-vedette"):
            fichier(f"Fabrique/revue/{vue}.png")
        for n in range(1, len(parking.NIVEAUX) + 1):
            fichier(f"Fabrique/revue/8-parking-{n:02}.png")
        for nom in ("Builds/Revue/Tycoon.exe", "Builds/Windows/Tycoon.exe", "Jouer.cmd", "START_HERE.md",
                    "Builds/Windows/UnityPlayer.dll", "Builds/Windows/Tycoon_Data/globalgamemanagers"):
            fichier(nom)
    except (OSError, ValueError, TypeError, KeyError, AttributeError) as exc:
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
