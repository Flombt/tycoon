"""Rejoue dans Unity les voitures et les passagers de ParkSession contre les triangles des parkings importés.

python -B validation/parkings/lancer.py --sortie DOSSIER_NEUF [--jeu PROJET | --refs PLAN … --taille moyen] [--niveaux 1 5 10]"""
import argparse
import math
import os
import shutil
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))

from usine import carte, conception, modeles, unity
from usine.assemblage import assembler
from usine.commun import Refus, ecrire, lire
from usine.parkings import catalogue, circulation
from usine.qa3d.dossier import digest

# un plan par famille, choisi pour sa rampe, sa fosse ou son étage
CRITIQUES = ("etendu/epis", "souterrain/patio", "etages/helice", "terrasses/restanques", "montagnard/lacets", "portuaire/jetees", "futuriste/anneaux", "orbital/couronne", "vegetalise/canopee")
SITE = "Fabrique/Site.json"
VERSION = "ProjectSettings/ProjectVersion.txt"
TEMOINS = ("temoinMur", "temoinSol", "temoinRoues")


def fabriquer(ref, taille, niveaux, sortie, projet):
    c = circulation.concept(ref, taille)
    cle = ref.replace("/", "-")
    d = sortie / "modeles" / cle
    ecrire(d / "Fabrique/concept.json", c)
    modeles.construire(c, d, ["parking"])
    cible = projet / "Assets/Jeu/Modeles" / cle
    cible.mkdir(parents=True)
    for n in niveaux:
        shutil.copyfile(d / f"Assets/Jeu/Modeles/parking_{n}.fbx", cible / f"parking_{n}.fbx")
    ecrire(projet / "Assets/Essai" / f"{cle}.json", assembler(c, carte.generer(c, essais=120)))


def copier_jeu(jeu, niveaux, projet):
    """Conserver les versions du jeu, même si le paquet commun a évolué depuis son import."""
    site = lire(jeu / SITE)
    if not conception.identifiant(site["id"]) or len(site["parking"]["levels"]) != 10:
        raise ValueError("Site de jeu attendu avec ses dix niveaux de parking.")
    cle = site["id"]
    chemins = {f.relative_to(jeu).as_posix(): f.relative_to(jeu) for dossier in ("ProjectSettings", "Packages")
               for f in (jeu / dossier).rglob("*") if f.is_file()}
    requis = ("package.json", "Core/ParkSession.cs", "Core/ParkSession.Traffic.cs", "Editor/ParkImport.cs")
    for nom in (VERSION, "Packages/manifest.json", *(f"{unity.PAQUET.as_posix()}/{f}" for f in requis)):
        if nom not in chemins or not (jeu / nom).stat().st_size:
            raise ValueError(f"Projet Unity incomplet · {nom}")
    chemins[SITE] = Path("Assets/Essai") / f"{cle}.json"
    registre = lire(jeu / "Fabrique/modeles.json", {}).get("parking", {}).get("sorties")
    for n in niveaux:
        nom = f"parking_{n}.fbx"
        cible = Path("Assets/Jeu/Modeles") / cle / nom
        source = f"Assets/Jeu/Modeles/{nom}"
        if not (jeu / source).is_file() or not (jeu / source).stat().st_size:
            raise ValueError(f"Modèle absent ou vide · {nom}")
        chemins[source] = cible
        if (jeu / (source + ".meta")).is_file():
            chemins[source + ".meta"] = cible.with_suffix(".fbx.meta")
    entrees = {nom: digest(jeu / nom) for nom in chemins}
    donnees = jeu / "Assets/Jeu/Donnees/Site.json"
    if donnees.exists() and digest(donnees) != entrees[SITE]:
        raise ValueError("Le site importé et Fabrique/Site.json diffèrent.")
    if registre is not None and any(registre.get(nom) != h for nom, h in entrees.items()
                                    if nom.startswith("Assets/Jeu/Modeles/") and nom.endswith(".fbx")):
        raise ValueError("Les FBX du parking diffèrent du registre des modèles.")
    for nom, relatif in chemins.items():
        cible = projet / relatif
        cible.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(jeu / nom, cible)
        if digest(cible) != entrees[nom]:
            raise ValueError(f"Copie de contrôle différente du jeu · {nom}")
    version = (projet / VERSION).read_text(encoding="utf-8-sig").partition("\n")[0].partition(":")[2].strip()
    if not version or lire(projet / chemins[SITE]) != site:
        raise ValueError("Version de Unity absente ou site modifié pendant la copie.")
    return cle, version, entrees


def essayer(refs, niveaux, taille, sortie, jeu=None):
    if jeu is not None:
        if refs is not None or taille is not None:
            raise ValueError("--jeu ne se combine pas avec --refs ou --taille.")
        if sortie.resolve().is_relative_to(jeu.resolve()):
            raise ValueError("Choisir une sortie hors du jeu.")
    elif refs is None:
        refs = CRITIQUES
    if niveaux is None:
        niveaux = list(range(1, 11)) if jeu is not None else [1, 5, 10]
    inconnus = [r for r in refs or () if r not in catalogue.CONFIGS]
    if (inconnus or (refs is not None and (not refs or len(refs) != len(set(refs))))
            or not niveaux or len(niveaux) != len(set(niveaux)) or not all(1 <= n <= 10 for n in niveaux)):
        raise ValueError(f"Parking ou niveau inconnu · {inconnus} {niveaux}")
    if sortie.exists() and any(sortie.iterdir()):
        raise ValueError("Choisir un dossier de sortie neuf.")
    projet = sortie / "Projet"
    if jeu is not None:
        cle, version, entrees = copier_jeu(jeu, niveaux, projet)
        refs = [cle]
    else:
        projet.mkdir(parents=True)
        unity.preparer(dict(id="essai-parkings", titre="Essai parkings"), projet)
        with ThreadPoolExecutor(3) as x:
            list(x.map(lambda r: fabriquer(r, taille or "moyen", niveaux, sortie, projet), refs))
    outils = projet / "Assets/Editor"
    outils.mkdir(parents=True, exist_ok=True)
    sonde = outils / "EssaiParkings.cs"
    shutil.copyfile(Path(__file__).with_name(sonde.name), sonde)
    if jeu is not None:
        ecrire(sortie / "provenance.json", dict(jeu=cle, versionUnity=version, niveaux=niveaux, entrees=entrees,
               scripts={sonde.name: digest(sonde), "lancer.py": digest(__file__)}))
    resultat, journal = sortie / "resultat.json", sortie / "Unity.log"
    code = subprocess.run([str(unity.editeur()), "-batchmode", "-nographics", "-muteaudio", "-projectPath", str(projet), "-executeMethod",
                           "MobileTycoon.Park.Qualite.EssaiParkings.Executer", "-essai-sortie", str(resultat), "-essai-niveaux", ",".join(map(str, niveaux)),
                           "-logFile", str(journal)], creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0), timeout=1500).returncode
    if not resultat.is_file():
        raise ValueError(f"Unity n'a pas rendu de résultat (code {code}) · {journal} · {unity._erreurs(journal)[0][:6]}")
    r = lire(resultat)
    if jeu is not None:
        if r["versionUnity"] != version or any(digest(jeu / nom) != h for nom, h in entrees.items()):
            raise ValueError("Version de Unity différente ou jeu modifié pendant le contrôle.")
        niveaux_jeu = lire(jeu / SITE)["parking"]["levels"]
        for palier in r["paliers"]:
            if palier["places"] != len(niveaux_jeu[palier["niveau"] - 1]["places"]):
                raise ValueError("Capacité du parking différente du site du jeu.")
    attendus = {(ref.replace("/", "-"), n) for ref in refs for n in niveaux}
    return verifier(r, attendus, code)


def verifier(r, attendus, code):
    vus = {(p["parking"], p["niveau"]) for p in r["paliers"]}
    if not attendus or vus != attendus or len(r["paliers"]) != len(attendus):
        raise ValueError("Niveaux manquants, inattendus ou en double dans le résultat.")
    for p in r["paliers"]:
        erreurs = list(p["defauts"])
        erreurs.extend(f"Témoin manqué · {t}" for t in TEMOINS if p.get(t) is not True)
        compteurs = ("niveau", "places", "voitures", "triangles", "posesVoiture", "appuisVoiture",
                     "posesMarcheur", "appuisMarcheur", "sondesRoues", "appuisRoues", "horsRueRoues")
        if any(type(p.get(k)) is not int or p[k] < (0 if k == "horsRueRoues" else 1) for k in compteurs):
            raise ValueError(f"Compteur absent ou invalide · {p['parking']} N{p['niveau']}")
        for role in ("Voiture", "Marcheur"):
            if p["appuis" + role] != p["poses" + role]:
                erreurs.append(f"Appuis à vérifier · {role}")
        if p["sondesRoues"] + p["horsRueRoues"] != 4 * p["posesVoiture"] or p["appuisRoues"] != p["sondesRoues"]:
            erreurs.append("Appuis manquants ou nombre de sondes de roue incohérent")
        for cle in ("ecartMinimal", "ecartRoueMax", "ecartFicheM"):
            if type(p.get(cle)) not in (int, float) or not math.isfinite(p[cle]):
                erreurs.append(f"Mesure absente ou non finie · {cle}")
        if not erreurs and (p["ecartMinimal"] < 0 or not 0 <= p["ecartRoueMax"] <= .2 or p["ecartFicheM"] > 0):
            erreurs.append("Écart de circulation, d’emprise ou d’appui de roue hors tolérance")
        if erreurs:
            code = code or 1
        print(f"{'✗' if erreurs else '✓'} {p['parking']} N{p['niveau']} · {p['places']} places, {p['voitures']} voitures, "
              f"{p['posesVoiture']} poses de voiture, {p['posesMarcheur']} de marcheur, "
              f"{p['appuisRoues']}/{p['sondesRoues']} appuis de roue, {p['horsRueRoues']} hors du modèle")
        if not erreurs:
            print(f"    écart minimal {p['ecartMinimal']:.3f} m · écart maximal aux roues {p['ecartRoueMax']:.3f} m")
        for q in erreurs[:6]:
            print("   ", q)
    manques = [t for t in TEMOINS if r.get(t) is not True]
    print("Témoins manqués · " + ", ".join(manques) if manques else "Témoins vus · mur, sol retiré, centre seul")
    return code or int(bool(manques))


def main():
    a = argparse.ArgumentParser(description=__doc__)
    a.add_argument("--sortie", required=True, type=Path)
    a.add_argument("--jeu", type=Path, help="Copier les fichiers du jeu sans les reconstruire. Dix niveaux par défaut.")
    a.add_argument("--refs", nargs="+", help="Plans du catalogue à construire, un par famille par défaut.")
    a.add_argument("--niveaux", type=int, nargs="+")
    a.add_argument("--taille", choices=tuple(catalogue.TAILLES))
    o = a.parse_args()
    try:
        return essayer(o.refs, o.niveaux, o.taille, o.sortie.resolve(), o.jeu.resolve() if o.jeu else None)
    except (OSError, ValueError, TypeError, KeyError, IndexError, Refus, subprocess.SubprocessError) as e:
        print(f"Essai incomplet · {e} {getattr(e, 'defauts', '')}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
