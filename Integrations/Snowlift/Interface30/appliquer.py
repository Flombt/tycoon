"""Appliquer la correction Interface30 à une nouvelle copie du projet OffresPremium."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import runpy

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
    flight = Path("Assets/Snowlift/Commerce/FlightDeck.cs")
    corrected_flight = HERE.parent / "Heliport/FlightDeck.cs"
    old_flight = "ae6dbdca69fc8f5736e6bd71004127ae57bde1430927ecb56b2b74ceed05a3e5"
    new_flight = "3c76e45a29bc139c9793ff615eef513036797931a95cda9879899fff7d2fb875"
    if digest(corrected_flight) != new_flight:
        parser.error("Correctif hélicoptère divergent.")
    if not (source / flight).is_file() or digest(source / flight) not in (
        (new_flight,) if args.verify_installed else (old_flight, new_flight)
    ):
        parser.error("FlightDeck.cs différent de la version connue.")
    flight_tests = HERE.parent / "FlightDeckTests"
    test_rel = Path("Assets/Snowlift/Tests/PlayMode")
    if args.verify_installed:
        for name in ("FlightDeckPlay.cs", "FlightDeckPlay.cs.meta"):
            if not (source / test_rel / name).is_file() or digest(source / test_rel / name) != digest(flight_tests / name):
                parser.error(f"Témoin hélicoptère absent ou différent : {name}")
    raccord = runpy.run_path(str(HERE.parent / "RaccordOffice/appliquer.py"))["apply_in_copy"]
    if args.verify_installed:
        raccord(source, args.platform, verify_installed=True)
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
    shutil.copy2(corrected_flight, destination / flight)
    (destination / test_rel).mkdir(parents=True, exist_ok=True)
    for name in ("FlightDeckPlay.cs", "FlightDeckPlay.cs.meta"):
        shutil.copy2(flight_tests / name, destination / test_rel / name)
    raccord(destination, args.platform)
    print(f"Interface30 appliquée : {destination}")

if __name__ == "__main__":
    main()
