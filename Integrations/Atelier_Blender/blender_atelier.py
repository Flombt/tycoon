"""Prépare un atelier Blender isolé pour les modèles du kit Tycoon."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
from urllib.request import Request, urlopen


DOSSIER = Path(__file__).resolve().parent
EXTENSIONS = json.loads((DOSSIER / "extensions.json").read_text(encoding="utf-8"))
PROFIL = Path(os.environ.get("LOCALAPPDATA") or Path.home() / ".local/share") / "Tycoon/Blender"
DEPOT = "user_default"


def executer(blender, *arguments):
    dossier_profil = PROFIL.resolve()
    environnement = {
        **os.environ,
        "BLENDER_USER_RESOURCES": str(dossier_profil),
        "BLENDER_USER_CONFIG": str(dossier_profil / "config"),
        "BLENDER_USER_DATAFILES": str(dossier_profil / "datafiles"),
        "BLENDER_USER_EXTENSIONS": str(dossier_profil / "extensions"),
        "BLENDER_USER_SCRIPTS": str(dossier_profil / "scripts"),
    }
    subprocess.run(
        [blender, "--offline-mode", "--disable-autoexec", *arguments],
        env=environnement,
        check=True,
    )


def version_installee(identifiant):
    manifeste = PROFIL / "extensions" / DEPOT / identifiant / "blender_manifest.toml"
    if manifeste.is_file():
        valeur = re.search(r'^version\s*=\s*"([^"]+)"', manifeste.read_text(encoding="utf-8"), re.MULTILINE)
        if valeur:
            return valeur.group(1)
    return None


def installer(blender, identifiants):
    PROFIL.mkdir(parents=True, exist_ok=True)
    for identifiant in identifiants:
        extension = EXTENSIONS[identifiant]
        version = extension["version"]
        if version_installee(identifiant) == version:
            print(f"{extension['nom']} {version} disponible.", flush=True)
            continue

        print(f"Installation de {extension['nom']} {version} dans le profil Tycoon.", flush=True)
        with tempfile.TemporaryDirectory(dir=PROFIL, prefix="extension-") as temporaire:
            archive = Path(temporaire) / f"{identifiant}.zip"
            requete = Request(extension["archive"], headers={"User-Agent": "Tycoon/1.0"})
            with urlopen(requete, timeout=60) as source, archive.open("wb") as sortie:
                shutil.copyfileobj(source, sortie)
            empreinte = hashlib.sha256()
            with archive.open("rb") as fichier:
                for bloc in iter(lambda: fichier.read(1024 * 1024), b""):
                    empreinte.update(bloc)
            if empreinte.hexdigest() != extension["sha256"]:
                raise ValueError(f"Empreinte inattendue pour {extension['nom']} {version}.")
            executer(blender, "--command", "extension", "install-file",
                     "--repo", DEPOT, "--enable", str(archive))
            if version_installee(identifiant) != version:
                raise ValueError(f"Installation incomplète pour {extension['nom']} {version}.")


def verifier(blender):
    attentes = {
        f"bl_ext.{DEPOT}.{identifiant}": extension["version"]
        for identifiant, extension in EXTENSIONS.items()
        if version_installee(identifiant) == extension["version"]
    }
    if not attentes:
        raise ValueError("Aucune extension Tycoon installée dans ce profil.")
    commande = (
        "import addon_utils; "
        f"attentes = {attentes!r}; "
        "absentes = [nom for nom in attentes if not addon_utils.check(nom)[1]]; "
        "assert not absentes, f'Extensions inactives : {absentes}'; "
        "print('Extensions chargees :', attentes)"
    )
    executer(blender, "--background", "--python-exit-code", "1", "--python-expr", commande)


def personnage(blender, destination):
    if destination.suffix.lower() != ".blend":
        raise ValueError("Indique un nouveau fichier .blend.")
    if destination.exists():
        raise FileExistsError(f"Destination déjà présente : {destination}")
    installer(blender, ("mpfb",))
    destination.parent.mkdir(parents=True, exist_ok=True)
    executer(blender, "--background", "--python-exit-code", "1",
             "--python", str(DOSSIER / "personnage.py"), "--", str(destination))


def trouver_blender():
    sys.path.insert(0, str(DOSSIER.parents[1] / "IDLE_GAME_FACTORY"))
    from usine.commun import Refus
    from usine.modeles import blender
    try:
        return blender()
    except Refus as erreur:
        raise OSError(str(erreur)) from erreur


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--blender", help="Chemin de l’exécutable Blender")
    actions = parser.add_subparsers(dest="action", required=True)
    actions.add_parser("installer").add_argument("outils", nargs="+", choices=EXTENSIONS)
    actions.add_parser("verifier")
    actions.add_parser("personnage").add_argument("sortie", type=Path)
    ouvrir = actions.add_parser("ouvrir")
    ouvrir.add_argument("scene", nargs="?", type=Path, help="Fichier .blend de travail")
    ouvrir.add_argument("--outils", nargs="+", choices=EXTENSIONS, default=[])

    args = parser.parse_args()
    try:
        blender = args.blender or trouver_blender()
        if args.action == "installer":
            installer(blender, args.outils)
        elif args.action == "verifier":
            verifier(blender)
        elif args.action == "personnage":
            personnage(blender, args.sortie.absolute())
        elif args.action == "ouvrir":
            scene = [str(args.scene.resolve(strict=True))] if args.scene else []
            installer(blender, args.outils)
            executer(blender, *scene)
    except (OSError, ValueError, RuntimeError, subprocess.CalledProcessError) as erreur:
        parser.exit(1, f"Atelier Blender · {erreur}\n")


if __name__ == "__main__":
    main()
