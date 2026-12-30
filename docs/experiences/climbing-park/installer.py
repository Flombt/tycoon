"""Copie les trois sources du parc dans une production neuve ou contrôle la copie."""
from adapter import src, fab
from pathlib import Path
import shutil
import tempfile


def installer(destination):
    sources = [Path('concept.json'),Path('modeles/voies.py'),Path('modeles/pavillons.py')]
    if not destination.is_dir() or destination.is_symlink():
        raise ValueError("Créer le dossier avec usine nouveau")
    for rel in sources:
        chemin = destination / rel
        if not chemin.resolve().is_relative_to(destination.resolve()) or chemin.is_symlink():
            raise ValueError(f"Lien inattendu {rel}")
        if chemin.exists() and chemin.read_text(encoding='utf-8-sig').rstrip() != (src/rel).read_text(encoding='utf-8-sig').rstrip():
            raise ValueError(f"Conserver les modifications existantes de {rel}")
    for rel in sources:
        cible = destination / rel
        cible.parent.mkdir(parents=True,exist_ok=True)
        if not cible.exists():
            shutil.copyfile(src/rel,cible)
        assert cible.read_text(encoding='utf-8-sig').rstrip() == (src/rel).read_text(encoding='utf-8-sig').rstrip()


if __name__=="__main__":
    with tempfile.TemporaryDirectory() as test:
        installer(Path(test))
        installer(Path(test))
    installer(fab)
    print("Concept et modèles identiques à la source.")
