"""Ce PC peut-il fabriquer un jeu ? Chaque outil manquant est nommé avec la façon de l'installer."""
import importlib.util
import os
import shutil
import subprocess
import sys
from pathlib import Path

from . import modeles, unity
from .commun import CACHE, IDLE, JEUX, SOCLE, Refus, dire


def _unity():
    lignes = (SOCLE / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8").splitlines()
    version, revision = lignes[0].split(":")[1].strip(), lignes[1].split("(")[1].strip(" )")
    aide = (f"installer Unity Hub (winget install Unity.UnityHub), s'y connecter, puis ouvrir ce lien : unityhub://{version}/{revision} "
            f"(module facultatif : aucun). Si Unity {version} est ailleurs, indiquer Unity.exe dans la variable UNITY_EDITOR")
    try:
        e = unity.editeur()
    except Refus:
        return False, f"Unity {version} introuvable", aide
    if not (e.parent / "Data/PlaybackEngines/windowsstandalonesupport").is_dir():
        return False, "la compilation Windows manque", f"Unity Hub, Installs, {version}, Add modules, Windows Build Support (Mono)"
    return True, str(e), ""


def _licence():
    lieux = [Path(os.environ.get("LOCALAPPDATA", "")) / "Unity/licenses/UnityEntitlementLicense.xml", Path(os.environ.get("PROGRAMDATA", "")) / "Unity/Unity_lic.ulf"]
    if any(p.is_file() for p in lieux):
        return True, "présente", ""
    return None, "aucune licence vue", "Unity Hub, Preferences, Licenses, Add, licence personnelle gratuite (à faire par la personne, avec son compte)"


def _blender():
    aide = "winget install BlenderFoundation.Blender, ou indiquer blender.exe dans la variable BLENDER"
    try:
        exe = modeles.blender()
        r = subprocess.run([exe, "--version"], capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=60).stdout.split("\n")[0].strip()
    except (Refus, OSError, subprocess.TimeoutExpired):
        return False, "introuvable", aide
    v = r.replace("Blender", "").strip().split(".")
    if len(v) < 2 or not v[0].isdigit():
        return False, f"version illisible ({r})", aide
    if (int(v[0]), int(v[1])) == modeles.BLENDER_ESSAYE:
        return True, f"{r} · {exe}", ""
    return None, f"{r} · {exe}", "l'usine n'a été essayée qu'avec Blender %d.%d ; en cas d'erreur de modèle, installer cette version" % modeles.BLENDER_ESSAYE


def _dotnet():
    aide = "winget install Microsoft.DotNet.SDK.10"
    if not shutil.which("dotnet"):
        return False, "introuvable", aide
    r = subprocess.run(["dotnet", "--list-sdks"], capture_output=True, text=True, timeout=60).stdout
    v = [l.split()[0] for l in r.splitlines() if l[:1].isdigit()]
    return (True, v[-1], "") if any(int(x.split(".")[0]) >= 10 for x in v) else (False, "SDK : " + (", ".join(v) or "aucun"), aide)


def _pillow():
    try:
        from PIL import ImageFont
        ImageFont.load_default(size=17)
    except (ImportError, TypeError):
        return None, "maquettes PNG à préparer", f'"{sys.executable}" -m pip install "Pillow>=10.1"'
    return True, "présent", ""


def _place():
    libre = shutil.disk_usage(IDLE).free / 2**30
    return (True if libre > 10 else None if libre > 4 else False), f"{libre:.0f} Go libres", "compter 1 Go par jeu et 3 Go de marge"


def _chemin():
    n = len(str(JEUX))
    if n > 110:
        return None, f"dossier très profond ({n} caractères)", "Windows limite la longueur des chemins : placer le dossier plus près de la racine, par exemple C:/tycoon"
    return True, str(IDLE), ""


def examiner():
    v = sys.version_info
    return [
        ("Windows", *((True, sys.platform, "") if sys.platform == "win32" else (False, sys.platform, "l'usine compile et contrôle un jeu Windows : il faut un PC Windows 10 ou 11"))),
        ("Python", *((True, sys.version.split()[0], "") if v >= (3, 10) else (False, sys.version.split()[0], "winget install Python.Python.3.13"))),
        ("numpy", *((True, "présent", "") if importlib.util.find_spec("numpy") else (False, "absent", f'"{sys.executable}" -m pip install numpy'))),
        ("Pillow", *_pillow()), ("Blender", *_blender()), (".NET SDK", *_dotnet()), ("Unity", *_unity()),
        ("Licence Unity", *_licence()), ("Disque", *_place()), ("Dossier", *_chemin())]


def tout():
    CACHE.mkdir(parents=True, exist_ok=True)
    manque = []
    for nom, ok, detail, aide in examiner():
        dire(f"  {'✓' if ok else '!' if ok is None else '✗'} {nom:14} {detail}")
        if not ok:
            dire(f"      {aide}")
        if ok is False:
            manque.append(f"{nom} : {aide}")
    if manque:
        raise Refus("Ce PC n'est pas encore prêt", manque)
    dire("Prêt. Un point « ! » n'empêche pas de commencer.")
