"""Compare un ZIP de livraison au lecteur Windows et au lanceur sur disque."""

import argparse
from collections import Counter
from hashlib import sha256
from pathlib import Path, PurePosixPath
import sys
from zipfile import BadZipFile, ZipFile


LECTEUR = "Builds/Windows"
REQUIS = {
    "Jouer.cmd",
    f"{LECTEUR}/Tycoon.exe",
    f"{LECTEUR}/Tycoon_Data/globalgamemanagers",
    f"{LECTEUR}/UnityPlayer.dll",
}
GUIDES = {"Lisez-moi.txt", "START_HERE.md"}


def empreinte(flux):
    digest = sha256()
    for bloc in iter(lambda: flux.read(256 * 1024), b""):
        digest.update(bloc)
    return digest.hexdigest()


def verifier(dossier, archive, racine_zip=""):
    """Renvoie le nombre de fichiers et le SHA-256 du ZIP si la copie concorde."""
    if racine_zip and (
        len(PurePosixPath(racine_zip).parts) != 1
        or PurePosixPath(racine_zip).name != racine_zip
        or racine_zip in {".", ".."}
        or "\\" in racine_zip
    ):
        raise ValueError("La racine du ZIP doit être un seul nom de dossier.")
    prefixe = racine_zip + "/" if racine_zip else ""
    fichiers = {
        p.relative_to(dossier).as_posix(): p
        for p in (dossier / LECTEUR).rglob("*")
        if p.is_file()
    }
    if (dossier / "Jouer.cmd").is_file():
        fichiers["Jouer.cmd"] = dossier / "Jouer.cmd"
    manquants = {nom for nom in REQUIS if nom not in fichiers or fichiers[nom].stat().st_size == 0}
    if manquants:
        raise ValueError("Livraison absente ou incomplète · " + ", ".join(sorted(manquants)))

    with archive.open("rb") as flux_zip, ZipFile(flux_zip) as zip_livraison:
        entrees = [info.filename for info in zip_livraison.infolist() if not info.is_dir()]
        doublons = [nom for nom, n in Counter(nom.casefold() for nom in entrees).items() if n > 1]
        if doublons:
            raise ValueError("Entrées en double · " + ", ".join(sorted(doublons)))
        noms = set(entrees)
        attendus = {prefixe + nom for nom in fichiers}
        guides = noms & {prefixe + guide for guide in GUIDES}
        if not guides:
            raise ValueError("Guide de lancement absent du ZIP.")
        if noms - attendus - guides or attendus - noms:
            raise ValueError(
                f"Inventaire différent · absents : {sorted(attendus - noms)}"
                f" · inattendus : {sorted(noms - attendus - guides)}"
            )
        for nom, fichier in fichiers.items():
            with fichier.open("rb") as source, zip_livraison.open(prefixe + nom) as copie:
                if empreinte(source) != empreinte(copie):
                    raise ValueError(f"Fichier différent du lecteur livré · {nom}")
        for guide in sorted(guides):
            with zip_livraison.open(guide) as copie:
                if not copie.read(1):
                    raise ValueError(f"Guide vide · {guide}")
                empreinte(copie)
        flux_zip.seek(0)
        return len(entrees), empreinte(flux_zip)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dossier", type=Path, help="Dossier contenant Jouer.cmd et Builds/Windows")
    parser.add_argument("archive", type=Path)
    parser.add_argument("--racine-zip", default="", help="Nom du dossier qui enveloppe le ZIP")
    args = parser.parse_args()
    try:
        fichiers, digest = verifier(args.dossier, args.archive, args.racine_zip)
    except (OSError, ValueError, BadZipFile, RuntimeError) as exc:
        print(exc, file=sys.stderr)
        return 1
    print(f"{fichiers} fichiers vérifiés · SHA-256 du ZIP {digest}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
