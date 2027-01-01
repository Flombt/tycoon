"""Surlayer l'édition Interface30 sur une nouvelle copie de projet Unity."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys

HERE = Path(__file__).resolve().parent


def digest(path):
    if not path.is_file():
        return None
    return hashlib.sha256(path.read_bytes().replace(b"\r\n", b"\n")).hexdigest()


def check(root, manifest, installed):
    for rel, item in manifest.items():
        target = root / "Assets/Snowlift" / rel
        if digest(HERE / item["overlay"]) != item["after"]:
            raise SystemExit(f"Source du lot modifiée ou absente · {rel}")
        if digest(target) != item["after" if installed else "before"]:
            raise SystemExit(f"Version incompatible · {target}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path, nargs="?")
    parser.add_argument("--platform", required=True, choices=["Windows", "Android"])
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--verify-only", action="store_true")
    group.add_argument("--verify-installed", action="store_true")
    opts = parser.parse_args()
    source = opts.source.resolve()
    manifest = json.loads((HERE / "sources.json").read_text(encoding="utf-8"))[opts.platform]
    if not opts.verify_installed:
        subprocess.run([sys.executable, "-B", str(HERE.parent / "Interface30/appliquer.py"),
                        str(source), "--platform", opts.platform, "--verify-installed"], check=True)
    check(source, manifest, opts.verify_installed)
    if opts.verify_only or opts.verify_installed:
        print(f"{opts.platform} · {len(manifest)} sources et métadonnées conformes")
        return
    if not opts.destination:
        parser.error("Indiquer un nouveau dossier de destination")
    dest = opts.destination.resolve()
    if dest.exists() or source in dest.parents:
        parser.error("La destination doit être neuve et extérieure au projet initial")
    dest.mkdir(parents=True)
    for folder in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(source / folder, dest / folder)
    if (source / ".gitignore").is_file():
        shutil.copy2(source / ".gitignore", dest / ".gitignore")
    for rel, item in manifest.items():
        target = dest / "Assets/Snowlift" / rel
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(HERE / item["overlay"], target)
    check(dest, manifest, True)
    print(f"{opts.platform} · {len(manifest)} fichiers vérifiés dans {dest}")


if __name__ == "__main__":
    main()
