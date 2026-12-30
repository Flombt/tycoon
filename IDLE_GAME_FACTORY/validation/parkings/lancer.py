"""Rejoue dans Unity les voitures et les passagers de ParkSession contre les triangles des parkings importés.

python -B validation/parkings/lancer.py --sortie DOSSIER_NEUF [--refs souterrain/patio …] [--niveaux 1 5 10] [--taille moyen]"""
import argparse
import json
import os
import shutil
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))

from usine import carte, modeles, unity
from usine.assemblage import assembler
from usine.commun import Refus, ecrire, lire
from usine.parkings import catalogue, circulation

# un plan par famille, choisi pour sa rampe, sa fosse ou son étage
CRITIQUES = ("etendu/epis", "souterrain/patio", "etages/helice", "terrasses/restanques", "montagnard/lacets", "portuaire/jetees", "futuriste/anneaux", "orbital/couronne", "vegetalise/canopee")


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


def essayer(refs, niveaux, taille, sortie):
    inconnus = [r for r in refs if r not in catalogue.CONFIGS]
    if inconnus or not all(1 <= n <= 10 for n in niveaux):
        raise ValueError(f"Parking ou niveau inconnu · {inconnus} {niveaux}")
    if sortie.exists() and any(sortie.iterdir()):
        raise ValueError("Choisir un dossier de sortie neuf.")
    projet = sortie / "Projet"
    projet.mkdir(parents=True)
    unity.preparer(dict(id="essai-parkings", titre="Essai parkings"), projet)
    with ThreadPoolExecutor(3) as x:
        list(x.map(lambda r: fabriquer(r, taille, niveaux, sortie, projet), refs))
    outils = projet / "Assets/Editor"
    outils.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(Path(__file__).with_name("EssaiParkings.cs"), outils / "EssaiParkings.cs")
    resultat, journal = sortie / "resultat.json", sortie / "Unity.log"
    code = subprocess.run([str(unity.editeur()), "-batchmode", "-nographics", "-muteaudio", "-projectPath", str(projet), "-executeMethod",
                           "MobileTycoon.Park.Qualite.EssaiParkings.Executer", "-essai-sortie", str(resultat), "-essai-niveaux", ",".join(map(str, niveaux)),
                           "-logFile", str(journal)], creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0), timeout=1500).returncode
    if not resultat.is_file():
        raise ValueError(f"Unity n'a pas rendu de résultat (code {code}) · {journal} · {unity._erreurs(journal)[0][:6]}")
    r = lire(resultat)
    if len(r["paliers"]) != len(refs) * len(niveaux):
        raise ValueError("Des niveaux manquent au résultat.")
    for p in r["paliers"]:
        print(f"{'✗' if p['defauts'] else '✓'} {p['parking']} N{p['niveau']} · {p['places']} places, {p['voitures']} voitures, "
              f"{p['posesVoiture']} poses de voiture, {p['posesMarcheur']} de marcheur, écart minimal {p['ecartMinimal']:.2f} m")
        for q in p["defauts"][:6]:
            print("   ", q)
    print(f"témoins · mur {'vu' if r['temoinMur'] else 'MANQUÉ'}, sol retiré {'vu' if r['temoinSol'] else 'MANQUÉ'}")
    return code


def main():
    a = argparse.ArgumentParser(description=__doc__)
    a.add_argument("--sortie", required=True, type=Path)
    a.add_argument("--refs", nargs="+", default=list(CRITIQUES))
    a.add_argument("--niveaux", type=int, nargs="+", default=[1, 5, 10])
    a.add_argument("--taille", default="moyen", choices=tuple(catalogue.TAILLES))
    o = a.parse_args()
    try:
        return essayer(o.refs, o.niveaux, o.taille, o.sortie.resolve())
    except (OSError, ValueError, KeyError, Refus, subprocess.SubprocessError) as e:
        print(f"Essai incomplet · {e} {getattr(e, 'defauts', '')}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
