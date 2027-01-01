"""Appliquer la correction Interface30 à une nouvelle copie du projet OffresPremium."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

HERE = Path(__file__).resolve().parent

def digest(path):
    return hashlib.sha256(path.read_text(encoding="utf-8-sig").encode("utf-8")).hexdigest()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path, nargs="?")
    parser.add_argument("--platform", required=True, choices=["Windows", "Android"])
    parser.add_argument("--verify-only", action="store_true")
    parser.add_argument("--verify-installed", action="store_true")
    args = parser.parse_args()
    source = args.source.resolve()
    revisions = json.loads((HERE / "source.json").read_text(encoding="utf-8"))[args.platform]
    for folder in ("Assets", "Packages", "ProjectSettings"):
        if not (source / folder).is_dir():
            parser.error(f"Dossier de projet absent : {folder}")
    for path, hashes in revisions.items():
        overlay = HERE / "Overlay" / args.platform / path
        expected = hashes["after"] if args.verify_installed else hashes["before"]
        if not (source / path).is_file() or digest(source / path) != expected:
            parser.error(f"Source différente : {path}")
        if not overlay.is_file() or digest(overlay) != hashes["after"]:
            parser.error(f"Correction incomplète : {path}")
    if args.verify_only or args.verify_installed:
        print("Sources exactes vérifiées ; aucun fichier modifié.")
        return
    if args.destination is None:
        parser.error("Une nouvelle destination est requise.")
    destination = args.destination.resolve()
    if destination.exists() or destination == source or source in destination.parents:
        parser.error("La destination doit être nouvelle et extérieure à la source.")
    destination.mkdir(parents=True)
    for folder in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(source / folder, destination / folder)
    if (source / ".gitignore").is_file():
        shutil.copy2(source / ".gitignore", destination / ".gitignore")
    for path in revisions:
        shutil.copy2(HERE / "Overlay" / args.platform / path, destination / path)
        if digest(destination / path) != revisions[path]["after"]:
            raise RuntimeError(f"Vérification après copie échouée : {path}")
    print(f"Interface30 appliquée : {destination}")

if __name__ == "__main__":
    main()
