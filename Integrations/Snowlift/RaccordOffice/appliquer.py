"""Corriger les jonctions de terrain sur une copie de travail Snowlift."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil

HERE = Path(__file__).resolve().parent

def digest(text):
    return hashlib.sha256(text.encode("utf-8")).hexdigest()

def apply_in_copy(project, platform, verify_installed=False):
    project = Path(project).resolve()
    entries = json.loads((HERE / "correction.json").read_text(encoding="utf-8"))[platform]
    staged = {}
    for rel, entry in entries.items():
        path = project / rel
        text = path.read_text(encoding="utf-8-sig")
        current = digest(text)
        if current == entry["after"]:
            continue
        offset = 0 if current == entry["before"] else entry.get("checkpoints", {}).get(current)
        if verify_installed or offset is None:
            raise ValueError(f"Source différente : {rel}")
        for old, new in entry["edits"][offset:] :
            if text.count(old) != 1:
                raise ValueError(f"Correction ambiguë : {rel}")
            text = text.replace(old, new, 1)
        if digest(text) != entry["after"]:
            raise ValueError(f"Résultat différent : {rel}")
        staged[path] = text
    tests = project / "Assets/Snowlift/Tests/EditMode"
    names = ("OfficeWalkwayTests.cs", "OfficeWalkwayTests.cs.meta", "SchoolJunctionTests.cs", "SchoolJunctionTests.cs.meta")
    if verify_installed:
        for name in names:
            if not (tests / name).is_file() or digest((tests / name).read_text(encoding="utf-8-sig")) != digest((HERE / name).read_text(encoding="utf-8-sig")):
                raise ValueError(f"Témoin absent ou différent : {name}")
    else:
        for path, text in staged.items():
            path.write_text(text, encoding="utf-8", newline="\n")
        tests.mkdir(parents=True, exist_ok=True)
        for name in names:
            shutil.copy2(HERE / name, tests / name)
    print("Raccords Office et piste vérifiés" if verify_installed else "Raccords Office et piste appliqués")

if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("project", type=Path)
    cli.add_argument("--platform", required=True, choices=["Windows", "Android"])
    cli.add_argument("--verify-installed", action="store_true")
    args = cli.parse_args()
    apply_in_copy(args.project, args.platform, args.verify_installed)

