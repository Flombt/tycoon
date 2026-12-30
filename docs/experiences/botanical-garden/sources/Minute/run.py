"""Scène d'étude indépendante. Appel depuis une copie du kit, sous Windows."""
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

here = Path(__file__).resolve().parent
repo = next(p for p in here.parents if (p / "IDLE_GAME_FACTORY/usine/unity.py").is_file())
socle = repo / "MOBILE_TYCOON_FRAMEWORK"
sys.path[:0] = [str(repo / "IDLE_GAME_FACTORY"), str(socle / "Tools")]
from usine import unity
from NewTycoon import write_identity


def run():
    base = repo / "Futurs_jeux/botanical-garden/Minute"
    base.mkdir(exist_ok=True, parents=True)
    out = Path(tempfile.mkdtemp(prefix="essai-", dir=base))
    project = out / "Projet"
    print(out, flush=True)
    shutil.copytree(socle / "ProjectSettings", project / "ProjectSettings")
    write_identity(project, "Roseraie Minute", "botanical-garden-minute")
    (project / "Assets").mkdir()
    shutil.copyfile(here / "Roseraie.cs", project / "Assets/Roseraie.cs")
    (project / "Packages").mkdir()
    manifest = json.loads((socle / "Packages/manifest.json").read_text("utf-8"))
    deps = {k: v for k, v in manifest["dependencies"].items() if k != "com.unity.test-framework"}
    (project / "Packages/manifest.json").write_text(json.dumps({"dependencies": deps}), "utf-8")
    log = out / "unity.log"
    exe = out / "Lecteur/Roseraie.exe"
    exe.parent.mkdir()
    code = subprocess.run([unity.editeur(), "-batchmode", "-nographics", "-quit",
                           "-buildTarget", "Win64", "-projectPath", project,
                           "-executeMethod", "Roseraie.Build", "-logFile", log],
                          creationflags=subprocess.CREATE_NO_WINDOW, timeout=900).returncode
    if code or not exe.is_file():
        print(unity._erreurs(log)[0][:8])
        raise SystemExit(f"Échec du témoin. Voir {log}")
    args = "-noaudio -screen-fullscreen 0 -screen-width 486 -screen-height 864"
    (exe.parent / "Jouer.cmd").write_text('@start "" "%~dp0Roseraie.exe" ' + args + '\n', "ascii")
    with unity._tour_de_revue():
        subprocess.run([exe, *args.split(), "-rejeu", out, "-logFile", out / "joueur.log"],
                       cwd=exe.parent, check=True, timeout=100)
    proof = json.loads((out / "proof.json").read_text("utf-8-sig"))
    print(proof)
    if not proof["ok"]:
        raise SystemExit("Vérifier le cycle et l'effet des deux achats")
    from PIL import Image, ImageStat
    for name in ["accueil", "service", "achat", "visite"]:
        with Image.open(out / (name + ".png")) as im:
            if sum(r>230 and g<32 and b>230 for r,g,b in im.convert("RGB").resize((64,96)).getdata()) > 60:
                raise SystemExit("Vérifier le matériau Unity de " + name)
            if im.size != (486, 864) or ImageStat.Stat(im.convert("L")).stddev[0] < 8:
                raise SystemExit("Capture à vérifier : " + name)
    print(exe)


if __name__ == "__main__":
    run()
