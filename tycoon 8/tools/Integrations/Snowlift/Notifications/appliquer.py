"""Applique les rappels Android à une copie neuve de Snowlift Valley 1.3.0."""

import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile


HERE = Path(__file__).resolve().parent
PLUGIN = (
    HERE.parents[2] / "MOBILE_TYCOON_FRAMEWORK" / "Packages" / "com.flo.mobile-tycoon"
    / "Core" / "Notifications"
)


def appliquer(source, destination):
    source, destination = source.resolve(), destination.resolve()
    if not (source / "Assets/Snowlift/Scenes/ValDesPins.unity").is_file():
        raise ValueError("Indiquer la racine du projet Unity Snowlift Valley 1.3.0.")
    if destination.exists() or destination.is_relative_to(source):
        raise ValueError("Choisir un nouveau dossier en dehors du projet source.")

    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=destination.parent) as temporaire:
        projet = Path(temporaire) / "Snowlift"
        for dossier in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(source / dossier, projet / dossier)
        if (source / ".gitignore").is_file():
            shutil.copy2(source / ".gitignore", projet / ".gitignore")

        env = dict(os.environ, GIT_CEILING_DIRECTORIES=str(projet.parent))
        subprocess.run(
            ["git", "apply", "--no-index", "--whitespace=nowarn", str(HERE / "Rappels.patch")],
            cwd=projet, env=env, check=True,
        )
        shutil.copytree(PLUGIN, projet / "Assets/TycoonNotifications")
        shutil.copy2(PLUGIN.with_suffix(".meta"), projet / "Assets/TycoonNotifications.meta")
        shutil.copy2(HERE / "EssaiAndroid.cs", projet / "Assets/Snowlift/Editor/EssaiAndroid.cs")
        if destination.exists():
            raise FileExistsError(destination)
        projet.rename(destination)
    return destination


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("source", type=Path)
    cli.add_argument("destination", type=Path)
    args = cli.parse_args()
    print(appliquer(args.source, args.destination))
