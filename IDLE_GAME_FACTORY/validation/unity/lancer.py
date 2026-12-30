"""Joue le passage au guichet dans l'éditeur Unity sur une copie de la fabrique."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))

from usine import unity
from usine.commun import ecrire, lire, Refus
from usine.qa3d.dossier import digest

SCRIPTS = ("ControleImport.cs", "RejeuParc.cs", "ContactMaillage.cs")
SITE = "Assets/Jeu/Donnees/Site.json"
VUE = "Assets/Jeu/Donnees/Vue.json"
VERSION = "ProjectSettings/ProjectVersion.txt"
MOTEUR = "Packages/com.flo.mobile-tycoon"


def references(installation, niveaux):
    return [SITE, VUE, VERSION, f"{MOTEUR}/Editor/ParkAuthoring.cs",
            f"{MOTEUR}/Core/ParkSession.cs", f"{MOTEUR}/Core/ParkSession.Visitors.cs",
            f"{MOTEUR}/Park/ParkWorld.cs", f"{MOTEUR}/Park/ParkCrowd.cs",
            f"{MOTEUR}/Park/Shaders/ParkCrowd.shader",
            *(f"Assets/Jeu/Modeles/{installation}_{n}.fbx" for n in niveaux)]


def audit(projet, sortie, installation, niveaux, graine):
    f = next((f for f in lire(projet/SITE)["facilities"] if f["id"] == installation
              and f["role"] == "entrance"), None)
    if f is None:
        raise ValueError(f"Billetterie d’entrée absente · {installation}")
    if not niveaux:
        niveaux = sorted({1, len(f["levels"])})
    if not (len(niveaux) == len(set(niveaux)) and all(1 <= n <= len(f["levels"]) for n in niveaux)):
        raise ValueError("Choisir des niveaux existants et distincts.")
    if not 1 <= graine <= 4294967295 or sortie.is_relative_to(projet):
        raise ValueError("Graine non nulle sur 32 bits et dossier neuf hors projet requis.")
    chemins = references(installation, niveaux)
    base = {n: digest(projet/n) for n in chemins}
    version = (projet/VERSION).read_text(encoding="utf-8-sig").splitlines()[0].split(":")[1].strip()
    editeur = unity.editeur()
    sortie.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix="Tycoon-QA-", ignore_cleanup_errors=True) as temp:
        copie = Path(temp)/"Parc"
        for dossier in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(projet/dossier, copie/dossier)
        if any(digest(copie/n) != valeur for n,valeur in base.items()):
            raise ValueError("Le projet a changé pendant la copie.")
        outils = copie/"Assets/Editor/QualiteTycoon"
        outils.mkdir(parents=True)
        for script in SCRIPTS:
            shutil.copyfile(Path(__file__).with_name(script), outils/script)
        journal = sortie/"Unity.log"
        cmd = [str(editeur), "-batchmode", "-muteaudio"]
        if os.name == "nt":
            cmd += ["-force-d3d11"]
        cmd += ["-projectPath", str(copie), "-executeMethod", "MobileTycoon.Park.Qualite.ControleImport.Executer",
                "-logFile", str(journal), "-audit-sortie", str(sortie), "-audit-installation", installation,
                "-audit-niveaux", ",".join(map(str,niveaux)), "-audit-graine", str(graine)]
        with (sortie/"Console.log").open("wb") as stream:
            sonde = subprocess.run(cmd, stdout=stream, stderr=subprocess.STDOUT, timeout=360)
    if not (sortie/"resultat.json").is_file():
        raise ValueError("Unity n’a pas rendu de résultat. Consulter Unity.log et Console.log.")
    rapport = lire(sortie/"resultat.json")
    if rapport["versionUnity"] != version or rapport["graphique"] == "Null":
        raise ValueError("Version Unity différente du projet ou rendu indisponible.")
    if any(digest(projet/n) != valeur for n,valeur in base.items()):
        raise ValueError("Le contenu source a évolué pendant le diagnostic.")
    with journal.open(encoding="utf-8", errors="replace") as log:
        rotations = sum("Quaternion To Matrix conversion failed" in ligne for ligne in log)
    preuves = [out for palier in rapport["niveaux"] for out in
               [palier["image"], *(p["image"] for p in palier["passages"] if p["intersections"] > 0)]]
    if [q["niveau"] for q in rapport["niveaux"]] != niveaux or not all(
            re.fullmatch(r"n[0-9]+-[a-z0-9-]+[.]png", img) and
            (sortie/img).read_bytes()[:8] == b"\x89PNG\r\n\x1a\n" for img in preuves):
        raise ValueError("Niveaux ou images manquants.")
    ecrire(sortie/"provenance.json", dict(entrees=base, scripts={s:digest(Path(__file__).with_name(s)) for s in SCRIPTS},
           avertissementsRotation=rotations, codeUnity=sonde.returncode))
    for n in rapport["niveaux"]:
        r = n["rejeu"]
        contacts = sum(x["intersections"]>0 for x in n["passages"])
        print(f"N{n['niveau']} · import {'conforme' if n['importValide'] else 'en écart'} · "
              f"{r['sortiesTerminees']}/{r['visitesAttendues']} sorties · {contacts} trajets avec intersection")
    print(sortie/"resultat.json")
    if rotations:
        print(f"Contrôle refusé · {rotations} conversions de quaternion invalides dans Unity.log.", file=sys.stderr)
        return 1 if sonde.returncode in (0, 1) else 2
    return sonde.returncode if sonde.returncode in (0,1,2) else 2


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("projet", type=Path)
    parser.add_argument("--sortie", required=True, type=Path)
    parser.add_argument("--installation", default="billetterie")
    parser.add_argument("--niveaux", type=int, nargs="+")
    parser.add_argument("--graine", type=int, default=137)
    a = parser.parse_args()
    try:
        return audit(a.projet.resolve(), a.sortie.resolve(), a.installation, a.niveaux, a.graine)
    except (OSError, ValueError, KeyError, Refus, subprocess.SubprocessError) as e:
        print(f"Contrôle Unity incomplet · {e}",file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
