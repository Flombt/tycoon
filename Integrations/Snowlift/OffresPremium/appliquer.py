"""Appliquer les offres visuelles premium après la correction HorsLigne, dans une nouvelle copie."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
ART = REPO / "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/Commerce/Resources/TycoonCommerce/Offers"
REL = Path("Assets/Snowlift/Commerce")

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path, nargs="?")
    parser.add_argument("--platform", required=True, choices=["Windows", "Android"])
    parser.add_argument("--verify-only", action="store_true")
    args = parser.parse_args()
    source = args.source.resolve()
    revisions = json.loads((HERE / "source.json").read_text(encoding="utf-8"))[args.platform]
    for folder in ("Assets", "Packages", "ProjectSettings"):
        if not (source / folder).is_dir():
            parser.error(f"Dossier de projet absent : {folder}")
    for path, digest in revisions.items():
        data = (source / path).read_text(encoding="utf-8-sig")
        if hashlib.sha256(data.encode("utf-8")).hexdigest() != digest:
            parser.error(f"Source différente de la correction HorsLigne : {path}")
    if args.verify_only:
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
    shared = HERE / "Overlay/Windows" / REL
    for name in ("TradeArt.cs", "TradePanel.cs", "TradePages.cs", "Resources/TycoonCommerce/Market.uss"):
        path = Path(name)
        origin = HERE / "Overlay" / args.platform / REL / path
        shutil.copy2(origin if origin.is_file() else shared / path, destination / REL / path)
    artwork = destination / REL / "Resources/TycoonCommerce/Offers"
    artwork.mkdir(parents=True, exist_ok=True)
    for file in ("flight.png", "flight.png.meta", "bus.png", "bus.png.meta"):
        shutil.copy2(ART / file, artwork / file)
    print("Offres premium appliquées à la nouvelle copie : " + str(destination))

if __name__ == "__main__":
    main()
