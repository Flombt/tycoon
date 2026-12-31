"""Crée le projet Unity d'un tycoon : réglages et paquet du framework, comme dans tycoon 3. Ne touche jamais un projet existant.

  python3 preparer.py <dossier du tycoon> <identifiant> <titre>"""
import shutil, sys
from pathlib import Path

ICI = Path(__file__).resolve().parent
SOCLE = ICI.parent / "MOBILE_TYCOON_FRAMEWORK"
MODELE = ICI.parents[1] / "unity"
sys.path.insert(0, str(SOCLE / "Tools"))
sys.dont_write_bytecode = True
from NewTycoon import write_identity

racine, ident, titre = Path(sys.argv[1]).resolve(), sys.argv[2], sys.argv[3]
projet = racine / "unity"
if not (racine / "index.html").is_file():
    sys.exit(f"{racine} : pas un tycoon web")
if projet.exists():
    sys.exit(f"{projet} existe déjà")
projet.mkdir()
sans = shutil.ignore_patterns(".DS_Store")
shutil.copytree(SOCLE / "ProjectSettings", projet / "ProjectSettings", ignore=sans)
write_identity(projet, titre, ident)
shutil.copytree(SOCLE / "Assets/UI Toolkit", projet / "Assets/UI Toolkit", ignore=sans)
shutil.copytree(MODELE / "Packages", projet / "Packages", ignore=sans)
shutil.copy2(MODELE / ".gitignore", projet / ".gitignore")
for d in ("Config", "Core", "View", "UI", "Audio", "Scene", "Editor"):
    (projet / "Assets/Jeu" / d).mkdir(parents=True)
shutil.copy2(MODELE / "Jouer.command", projet / "Jouer.command")
print(projet)
