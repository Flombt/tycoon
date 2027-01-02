"""Assembler Snowlift Guide V7 sur une copie de la V6 vérifiée."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
SEAL = Path("SnowliftGuideV7.sha256")
HEADER = "Snowlift Guide V7\n"
AUTOS = ("../ArriveesAutos/Autos.patch", ())
NEIGE = "../Neige/Station.patch"
RENOMMAGE = ("Renommage.patch", ())
PATCHES = {
    "Windows": (AUTOS, (NEIGE, ()), RENOMMAGE),
    "Mobile": (AUTOS, (NEIGE, ("--exclude=Assets/Snowlift/UI/ValleyHud.Settings.cs",)),
               ("../Neige/ReglagesMobile.patch", ()), RENOMMAGE),
}


def digest(path):
    if not path.is_file():
        return None
    content = path.read_bytes().removeprefix(b"\xef\xbb\xbf").replace(b"\r\n", b"\n")
    return hashlib.sha256(content).hexdigest()


def verify(root, files, stage):
    differences = [name for name, file in files.items() if digest(root / name) != file.get(stage, file["after"])]
    if differences:
        raise SystemExit("Projet Guide V7 incompatible · " + ", ".join(differences))


def seal_text(files):
    return HEADER + "".join(f"{file['after']}\t{name}\n" for name, file in sorted(files.items()))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path, nargs="?")
    parser.add_argument("--platform", required=True, choices=("Windows", "Mobile"))
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--verify-only", action="store_true")
    modes.add_argument("--verify-installed", action="store_true")
    args = parser.parse_args()
    root = args.source.resolve()
    files = json.loads((HERE / "sources.json").read_text(encoding="utf-8"))[args.platform]
    for name, file in files.items():
        overlay = file.get("overlay")
        if overlay and digest(HERE / overlay) != file.get("before_patches", file["after"]):
            raise SystemExit("Source de l’intégration modifiée ou absente · " + name)
    if args.verify_installed:
        verify(root, files, "after")
        if not (root / SEAL).is_file() or (root / SEAL).read_text(encoding="utf-8") != seal_text(files):
            raise SystemExit("Manifeste de la copie V7 absent ou modifié")
        print(f"Guide V7 · {args.platform} · {len(files)} entrées vérifiées")
        return
    verify(root, files, "before")
    if args.verify_only:
        print(f"Base Guide V6 · {args.platform} · {len(files)} entrées vérifiées")
        return
    if args.destination is None:
        parser.error("Indiquer une nouvelle destination")
    dest = args.destination.resolve()
    if dest.exists() or root in dest.parents:
        parser.error("La destination doit être neuve et extérieure au projet initial")
    dest.mkdir(parents=True)
    for directory in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(root / directory, dest / directory)
    for name, file in files.items():
        if "overlay" not in file:
            continue
        target = dest / name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(HERE / file["overlay"], target)
    verify(dest, files, "before_patches")
    for patch, options in PATCHES[args.platform]:
        command = ["git", "apply", "--ignore-space-change", *options, str(HERE / patch)]
        subprocess.run(command, cwd=dest, check=True)
    verify(dest, files, "after")
    (dest / SEAL).write_text(seal_text(files), encoding="utf-8", newline="\n")
    print(f"Guide V7 · {args.platform} · {len(files)} entrées assemblées dans {dest}")


if __name__ == "__main__":
    main()
