"""Rejoue le changement sur une copie de Snowlift Valley 1.2.0. Ne touche jamais aux sauvegardes."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

HERE=Path(__file__).resolve().parent
REPO=next((x for x in HERE.parents if (x/"MOBILE_TYCOON_FRAMEWORK").is_dir()),None)


def digest(text):
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


def apply(source,destination):
    source=source.resolve()
    destination=destination.resolve()
    if REPO is None or not (source/"Assets/Snowlift/StationEntrance.cs").is_file():
        raise ValueError("Utiliser le dépôt complet et la racine du projet Unity 1.2.0")
    if destination.exists() or destination.is_relative_to(source):
        raise ValueError("La destination doit être neuve et extérieure au projet d'origine")
    framework=REPO/"MOBILE_TYCOON_FRAMEWORK"
    package=framework/"Packages/com.flo.mobile-tycoon"
    hashes=json.loads((HERE/"sources.json").read_text(encoding="utf-8-sig"))
    destination.parent.mkdir(exist_ok=True,parents=True)
    with tempfile.TemporaryDirectory(dir=destination.parent) as stage:
        game=Path(stage)/"Station"
        for folder in ("Assets","Packages","ProjectSettings"):
            shutil.copytree(source/folder,game/folder)
        if (source/".gitignore").exists():
            shutil.copy2(source/".gitignore",game/".gitignore")
        for path,entry in hashes.items():
            f=game/path
            if not entry["source"]:
                if f.exists():
                    raise ValueError("Fichier local inattendu · "+path)
                continue
            text=f.read_text(encoding="utf-8-sig").rstrip("\n")+"\n"
            if digest(text)!=entry["source"]:
                raise ValueError("Source différente de la 1.2.0 · "+path)
            f.write_text(text,encoding="utf-8",newline="\n")
        env=dict(os.environ,GIT_CEILING_DIRECTORIES=str(game.parent))
        for mode in (["--check"],[]):
            subprocess.run(["git","apply","--no-index","--whitespace=nowarn",*mode,str(HERE/"Station.patch")],
                           cwd=game,env=env,check=True)
        for path,entry in hashes.items():
            if digest((game/path).read_text(encoding="utf-8-sig"))!=entry["result"]:
                raise ValueError("Résultat différent · "+path)
        out=game/"Assets/Snowlift/Commerce"
        shutil.copytree(package/"Park/Commerce",out,ignore=shutil.ignore_patterns("ReadPanel.shader*"))
        shutil.copy2(package/"Core/GuestWallet.cs",out/"GuestWallet.cs")
        shutil.copytree(HERE/"Heliport",out,dirs_exist_ok=True,ignore=shutil.ignore_patterns("*.blend"))
        sys.path.insert(0,str(framework/"Tools"))
        from Commerce.installer import equip
        equip(game)
        game.rename(destination)
    return destination


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("source",type=Path)
    cli.add_argument("destination",type=Path)
    cli.add_argument("--unity",type=Path,help="Chemin de Unity.exe pour regénérer le terrain en mode Windows")
    args=cli.parse_args()
    project=apply(args.source,args.destination)
    if args.unity:
        subprocess.run([str(args.unity.resolve()),"-batchmode","-noaudio","-quit","-buildTarget","Win64",
                        "-projectPath",str(project),"-executeMethod","Snowlift.EntranceSceneBuilder.AssembleScene",
                        "-logFile",str(project/"Reconstruction.log")],check=True)
    else:
        print("Régénérer la scène avant le premier essai. Voir le guide.")
    print(project)
