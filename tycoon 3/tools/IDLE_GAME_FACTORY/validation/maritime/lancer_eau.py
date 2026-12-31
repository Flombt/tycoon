"""Lance la revue d'eau sur une copie de la scène, dans Blender ou Unity."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))

from usine import modeles, unity
from usine.commun import ecrire, lire, Refus
from usine.qa3d.dossier import digest

ICI = Path(__file__).resolve().parent


def blender(a, sortie):
    source = a.fichier.resolve(strict=True)
    if source.suffix.lower() != ".blend":
        raise ValueError("Un fichier Blender est attendu.")
    avant = digest(source)
    rapport = sortie/"eau-blender.json"
    # La copie voisine garde le point de départ des images et bibliothèques liées.
    fd, nom = tempfile.mkstemp(suffix=".blend", prefix=".audit-eau-", dir=source.parent)
    os.close(fd)
    copie = Path(nom)
    try:
        shutil.copyfile(source, copie)
        if digest(copie) != avant:
            raise ValueError("La scène a évolué pendant la copie.")
        args = [modeles.blender(), "-b", "--factory-startup", "--disable-autoexec", str(copie),
                "--python-exit-code","2","-P",str(ICI/"eau_blender.py"),"--",
                "--collection",a.collection,"--sortie",str(rapport)]
        args += ["--orientation",a.orientation,"--tolerance-sonde",str(a.tolerance_sonde)]
        if a.sondes_degagees:
            args.append("--sondes-degagees")
        for coord in a.sonde or []:
            args += ["--sonde",*map(str,coord)]
        for n in a.frame or []:
            args += ["--frame",str(n)]
        for m in a.materiau or []:
            args += ["--materiau",m]
        with (sortie/"Blender.log").open("wb") as stream:
            r = subprocess.run(args, stdout=stream, stderr=subprocess.STDOUT, timeout=240)
        if digest(source) != avant:
            raise ValueError("La scène source a évolué pendant le contrôle.")
    finally:
        copie.unlink(missing_ok=True)
    if r.returncode or not rapport.is_file():
        raise ValueError("Contrôle Blender interrompu. Voir Blender.log.")
    donnees = lire(rapport)
    ecrire(sortie/"entree-blender.json", dict(source_sha256=avant, script_sha256=digest(ICI/"eau_blender.py")))
    print(rapport)
    return 1 if donnees["issues"] else 0


def rendu(a, sortie):
    projet = a.projet.resolve()
    if not re.fullmatch(r"[a-z0-9][a-z0-9_-]*_[1-9][0-9]*",a.modele):
        raise ValueError("Identifiant de modèle et numéro de niveau attendus.")
    fichiers = ("ProjectSettings/ProjectVersion.txt", "Assets/Jeu/Donnees/Site.json", "Assets/Jeu/Donnees/Vue.json",
                f"Assets/Jeu/Modeles/{a.modele}.fbx",
                "Packages/com.flo.mobile-tycoon/Park/Shaders/ParkWater.shader")
    avant = {f:digest(projet/f) for f in fichiers}
    version = (projet/fichiers[0]).read_text(encoding="utf-8-sig").splitlines()[0].split(":")[1].strip()
    journal = sortie/"Unity.log"
    with tempfile.TemporaryDirectory(prefix="Tycoon-Eau-", ignore_cleanup_errors=True) as temp:
        copie = Path(temp)/"Parc"
        for racine in ("Assets","Packages","ProjectSettings"):
            shutil.copytree(projet/racine, copie/racine)
        if any(digest(copie/f) != sha for f,sha in avant.items()):
            raise ValueError("Les fichiers ont évolué pendant la copie.")
        editor = copie/"Assets/Editor/QualiteTycoonEau"
        editor.mkdir(parents=True)
        shutil.copyfile(ICI/"VuesEau.cs",editor/"VuesEau.cs")
        cmd = [str(unity.editeur()),"-batchmode","-muteaudio"]
        if os.name == "nt":
            cmd.append("-force-d3d11")
        cmd += ["-projectPath",str(copie),"-executeMethod","MobileTycoon.Park.Qualite.VuesEau.Executer",
                "-logFile",str(journal),"-eau-modele",a.modele,"-eau-sortie",str(sortie)]
        with (sortie/"Console.log").open("wb") as stream:
            r = subprocess.run(cmd, stdout=stream, stderr=subprocess.STDOUT, timeout=360)
    if r.returncode not in (0,1) or not (sortie/"rendu-unity.json").is_file():
        raise ValueError("Rendu Unity interrompu. Voir Unity.log.")
    rapport = lire(sortie/"rendu-unity.json")
    if rapport["unity"] != version or rapport["graphique"] == "Null" or len(rapport["vues"])!=3:
        raise ValueError("Version Unity ou système de rendu différent des entrées.")
    for image in rapport["vues"]:
        if not re.fullmatch(r"eau-[a-z-]+[.]png",image) or (sortie/image).read_bytes()[:8]!=b"\x89PNG\r\n\x1a\n":
            raise ValueError("Preuve de rendu manquante ou invalide.")
    if any(digest(projet/f)!=sha for f,sha in avant.items()):
        raise ValueError("Le projet a évolué pendant le contrôle.")
    ecrire(sortie/"entree-unity.json",dict(entrees=avant,script_sha256=digest(ICI/"VuesEau.cs")))
    print(sortie/"rendu-unity.json")
    return r.returncode


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    outils = parser.add_subparsers(dest="outil", required=True)
    b = outils.add_parser("blender")
    b.add_argument("fichier",type=Path)
    b.add_argument("--collection",required=True)
    b.add_argument("--materiau",action="append")
    b.add_argument("--frame",type=int,action="append")
    b.add_argument("--orientation",choices=("surface","mixte"),default="surface")
    b.add_argument("--sonde",type=float,nargs=3,action="append",metavar=("X","Y","Z"))
    b.add_argument("--tolerance-sonde",type=float,default=.01)
    b.add_argument("--sondes-degagees",action="store_true")
    u = outils.add_parser("unity")
    u.add_argument("projet",type=Path)
    u.add_argument("--modele",required=True)
    for q in (b,u):
        q.add_argument("--sortie",type=Path,required=True)
    a = parser.parse_args()
    try:
        sortie = a.sortie.resolve()
        if a.outil == "unity" and sortie.is_relative_to(a.projet.resolve()):
            raise ValueError("Utiliser une sortie hors du projet Unity.")
        sortie.mkdir(parents=True)
        return blender(a,sortie) if a.outil=="blender" else rendu(a,sortie)
    except (OSError,ValueError,TypeError,KeyError,Refus,subprocess.SubprocessError) as e:
        print(f"Contrôle d’eau incomplet · {e}",file=sys.stderr)
        return 2


if __name__=="__main__":
    sys.exit(main())
