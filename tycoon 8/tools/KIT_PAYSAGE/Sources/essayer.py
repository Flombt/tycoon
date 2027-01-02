"""Compile un jeu en version d'essai et joue un scénario de paysage, sans fenêtre et sans toucher aux sauvegardes.

python essayer.py PROJET synchroniser | compiler | livrer | retoucher | jouer SCENARIO.json DOSSIER [--ancien | --donnee=PAYSAGE.json]
« --donnee » essaie une configuration sans recompiler, tant qu'elle ne cite aucun nouveau modèle.
« synchroniser » reporte dans le jeu les fichiers du paquet touchés par le paysage, et eux seuls."""
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

PAQUET = Path(__file__).resolve().parents[2] / "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon"
FICHIERS = ["Park/ParkCatalog.cs", "Park/ParkGround.cs", "Park/ParkWorld.cs", "Park/ParkGame.cs", "Park/Shaders/ParkGround.shader", "Park/Shaders/ParkLandscape.shader",
            "Editor/ParkAuthoring.cs", "Editor/ParkImport.cs", "Editor/LandscapeAuthoring.cs", "Editor/LandscapeHandwork.cs", "Editor/LandscapeHandworkCheck.cs"]


def editeur():
    sys.path.insert(0, str(PAQUET.parents[2] / "IDLE_GAME_FACTORY"))
    from usine.unity import editeur as trouver
    return str(trouver())


def synchroniser(jeu):
    ou = Path(jeu) / "Packages/com.flo.mobile-tycoon"
    noms = FICHIERS + [str(p.relative_to(PAQUET)) for p in (PAQUET / "Park/Landscape").glob("*")] + ["Park/Landscape.meta"]
    for n in noms:
        for q in (n, n + ".meta"):
            if (PAQUET / q).is_file():
                (ou / q).parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(PAQUET / q, ou / q)


def unity(jeu, methode, journal, *plus):
    jeu = Path(jeu).resolve()
    journal = Path(journal).resolve()
    journal.unlink(missing_ok=True)
    code = subprocess.run([editeur(), "-batchmode", "-nographics", "-quit", "-buildTarget", "OSXUniversal" if sys.platform == "darwin" else "Win64", "-projectPath", str(jeu), "-executeMethod", methode, "-logFile", str(journal), *plus],
                          creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0)).returncode
    texte = journal.read_text(encoding="utf-8", errors="replace") if journal.exists() else ""
    vus = []
    for l in texte.splitlines():
        if re.search(r"error CS\d+|Shader error|BuildFailedException|Error building|Exception:|PAYSAGE", l) and l not in vus:
            vus.append(l)
    print("\n".join(l[:300] for l in vus[:25]))
    return code


def jouer(jeu, scenario, dossier, ancien=False, donnee=None):
    dossier = Path(dossier).resolve()
    shutil.rmtree(dossier / "sauvegarde", ignore_errors=True)
    dossier.mkdir(parents=True, exist_ok=True)
    if Path(scenario).resolve() != dossier / "scenario.json":
        shutil.copyfile(scenario, dossier / "scenario.json")
    (dossier / "paysage.json").unlink(missing_ok=True)
    exe = Path(jeu).resolve() / "Builds/Revue/Tycoon.exe"
    hors_ecran = ["-batchmode"]
    if sys.platform == "darwin":      # sur Mac, un lecteur hors écran reste en 640 × 480 : vraie fenêtre, comme la revue
        exe = next((exe.parent / "Tycoon.app/Contents/MacOS").iterdir())
        hors_ecran = ["-screen-fullscreen", "0", "-screen-width", "486", "-screen-height", "864"]
    args = [str(exe), *hors_ecran, "-park-save", str(dossier / "sauvegarde"), "-park-landscape", str(dossier), "-logFile", str(dossier / "joueur.log")]
    args += ["-park-former-forest"] * ancien + (["-park-landscape-data", str(Path(donnee).resolve())] if donnee else [])
    subprocess.run(args, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0), timeout=300)
    r = json.loads((dossier / "paysage.json").read_text(encoding="utf-8-sig"))
    print("\n".join(r["controles"] + [f"{m['nom']} : {m['valeur']:.2f}" for m in r["mesures"]] + ["DEFAUT " + d[:400] for d in r["defauts"][:20]] + [f"{len(r['defauts'])} défaut(s)"]))
    return len(r["defauts"])


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    jeu, quoi, *reste = sys.argv[1:]
    if quoi == "synchroniser":
        synchroniser(jeu)
    elif quoi == "compiler":
        sys.exit(unity(jeu, "MobileTycoon.Park.ParkAuthoring.Produce", Path(jeu) / "revue.log", "-park-output", str(Path(jeu).resolve() / "Builds/Revue"), "-park-tests"))
    elif quoi == "livrer":
        sys.exit(unity(jeu, "MobileTycoon.Park.ParkAuthoring.Produce", Path(jeu) / "livraison.log", "-park-output", str(Path(jeu).resolve() / "Builds/Windows"), "-park-keep"))
    elif quoi == "retoucher":
        sys.exit(unity(jeu, "MobileTycoon.Park.LandscapeHandworkCheck.Run", Path(jeu) / "retouche.log"))
    elif quoi == "jouer":
        donnee = next((a[9:] for a in reste if a.startswith("--donnee=")), None)
        sys.exit(1 if jouer(jeu, *[a for a in reste if not a.startswith("--")], ancien="--ancien" in reste, donnee=donnee) else 0)
