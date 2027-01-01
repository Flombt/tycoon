"""Reproduce the Snowlift Android candidate in a fresh project without modifying the source."""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import shutil
import tempfile

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
SHARED = REPO / "MOBILE_TYCOON_FRAMEWORK" / "Packages" / "com.flo.mobile-tycoon" / "Core" / "Notifications"

def digest(path: Path) -> str:
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()

def relative(value: str) -> Path:
    p = PurePosixPath(value)
    if p.is_absolute() or ".." in p.parts or not p.parts or ":" in value or "\\" in value:
        raise ValueError(f"Invalid relative path: {value}")
    return Path(*p.parts)

def apply(source: Path, destination: Path) -> Path:
    source, destination = source.resolve(), destination.resolve()
    if not (source / "Assets/Snowlift/Scenes/ValDesPins.unity").is_file():
        raise ValueError("Select the original Snowlift Valley 1.3.0 Unity project.")
    if destination.exists() or destination.is_relative_to(source) or source.is_relative_to(destination):
        raise ValueError("Destination must be new and separate from the source.")
    manifest = json.loads((HERE / "sources.json").read_text(encoding="utf-8"))
    seen = set()
    for entry in manifest["files"]:
        path = relative(entry["path"])
        if path.parts[0] not in ("Assets", "Packages", "ProjectSettings"):
            raise ValueError(f"Unexpected target: {path}")
        if path in seen:
            raise ValueError(f"Duplicate target: {path}")
        seen.add(path)
        original = source / path
        if entry.get("original_sha256"):
            if not original.is_file() or digest(original) != entry["original_sha256"]:
                raise ValueError(f"Source mismatch: {path}")
        elif original.exists():
            raise ValueError(f"New target already exists: {path}")
        payload = (SHARED / relative(entry["shared"])) if "shared" in entry else (HERE / "Overlay" / path)
        if not payload.is_file() or digest(payload) != entry["sha256"]:
            raise ValueError(f"Integration payload mismatch: {path}")
    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=destination.parent) as tmp:
        stage = Path(tmp) / "Snowlift"
        stage.mkdir()
        for folder in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(source / folder, stage / folder)
        if (source / ".gitignore").is_file():
            shutil.copy2(source / ".gitignore", stage / ".gitignore")
        for entry in manifest["files"]:
            path = relative(entry["path"])
            target = stage / path
            payload = (SHARED / relative(entry["shared"])) if "shared" in entry else (HERE / "Overlay" / path)
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(payload, target)
            if digest(target) != entry["sha256"]:
                raise ValueError(f"Copy mismatch: {path}")
        if destination.exists():
            raise FileExistsError(destination)
        stage.rename(destination)
    return destination

if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("source", type=Path)
    cli.add_argument("destination", type=Path)
    args = cli.parse_args()
    print(apply(args.source, args.destination))

