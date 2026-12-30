"""Reconstituer les seules entrées de Belle-Rive dans une copie du kit."""
import argparse
import json
import os
from pathlib import Path
import sys
import tempfile

here = Path(__file__).resolve().parent
repo = next(p for p in here.parents if (p/'MEMOIRE.md').is_file())
game = repo/'Futurs_jeux/botanical-garden'
sys.path[:0] = [str(here/'propositions'), str(repo/'IDLE_GAME_FACTORY')]
os.environ.setdefault('USINE_CACHE', str(Path(os.environ['LOCALAPPDATA'])/'IdleGameFactory/BotanicalGarden'))
from controle import concept, test
from usine import chaine

files = [
    "Fabrique/concept.json",
    "Fabrique/parking.json",
    "Fabrique/modeles/canopee.py",
    "Fabrique/modeles/magnolia.py",
    "Fabrique/modeles/pavillons.py",
    "Fabrique/modeles/roseraie.py",
    "jardin.py",
    "sentier.py",
    "Source/Floraison.cs",
    "TestCycle/TestCycle.csproj",
    "TestCycle/TestCycle.cs",
    "Minute/run.py",
    "Minute/Roseraie.cs",
    "controle_lecteur.py",
    "fond.py"
]
source = here/'sources'


def prepare(target):
    for rel in files:
        dest = target/rel
        dest.parent.mkdir(parents=True,exist_ok=True)
        with dest.open('xb') as f:
            f.write((source/rel).read_bytes())


def check(target):
    def canonical(p):
        return p.read_text('utf-8-sig').rstrip()
    for rel in files:
        if canonical(source/rel) != canonical(target/rel):
            raise SystemExit('Écart avec la source de référence : '+rel)
    print(len(files),'fichiers conformes, hors fins de ligne et espaces terminaux')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('action',choices=['installer','verifier'])
    args = parser.parse_args()
    test()
    errors = concept(json.loads((source/'Fabrique/concept.json').read_text('utf-8-sig')))
    if errors:
        sys.exit(', '.join(errors))
    if args.action == 'installer':
        if game.exists():
            sys.exit('Dossier déjà présent, rien à installer.')
        chaine.nouveau('botanical-garden','Crée Botanical Garden Tycoon, un tycoon sur un jardin botanique.')
        prepare(game)
    else:
        with tempfile.TemporaryDirectory(dir=game) as folder:
            prepare(Path(folder))
            check(Path(folder))
    check(game)
