"""Depuis la racine du kit, après usine nouveau. Refuse tout écart local."""
from pathlib import Path
import tempfile
import argparse
import shutil

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
GAME = ROOT / 'Futurs_jeux/space-discovery/Fabrique'
FILES = {f.relative_to(HERE / 'source'): f for f in (HERE / 'source').rglob('*')
         if f.is_file() and f.suffix in ('.py', '.cs', '.inc', '.json', '.txt')}
for name in ['prevol.py', 'revue_parallele.py']:
    FILES[Path(name)] = HERE / 'propositions' / name

def contenu(path):
    # Le kit peut être extrait sous Windows avec ou sans conversion des fins de ligne.
    return path.read_text(encoding='utf-8').rstrip('\n')

def installer(base, verifier=False):
    for rel, src in FILES.items():
        dest = base / rel
        if not dest.resolve().is_relative_to(base.resolve()):
            raise ValueError(rel)
        if dest.exists() and contenu(dest) != contenu(src):
            raise ValueError(f'Conserver et examiner le fichier différent {rel}')
        if verifier and not dest.exists():
            raise FileNotFoundError(rel)
    for rel, src in FILES.items():
        dest = base / rel
        if not verifier and not dest.exists():
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(src, dest)
        if contenu(dest) != contenu(src):
            raise ValueError(rel)
    print(len(FILES), 'sources identiques')

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verifier', action='store_true')
    args = parser.parse_args()
    if not (GAME / 'demande.json').is_file() or GAME.resolve()!=GAME:
        raise SystemExit('Lancer usine nouveau dans une copie locale du kit.')
    if args.verifier:
        with tempfile.TemporaryDirectory(dir=GAME) as tmp:
            installer(Path(tmp))
            installer(Path(tmp), True)
    installer(GAME, args.verifier)
