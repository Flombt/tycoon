"""Installe le lot visiteurs sur une nouvelle copie de Snowlift Valley 1.3.0."""

import argparse
from hashlib import sha256
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile


HERE = Path(__file__).resolve().parent
PROJECT_FOLDERS = ('Assets', 'Packages', 'ProjectSettings')


def verifier_fichiers(projet, attendus):
    for chemin, attendu in attendus.items():
        fichier = projet / chemin
        empreinte = sha256(fichier.read_bytes()).hexdigest() if fichier.is_file() else None
        if empreinte != attendu:
            raise ValueError(f'Fichier absent, inattendu ou divergent dans {projet}: {chemin}')


def appliquer(source, destination):
    source, destination = source.resolve(), destination.resolve()
    if not (source / 'Assets/Snowlift/Commerce/TradePanel.cs').is_file():
        raise ValueError('Indiquer la racine du projet Unity Snowlift Valley 1.3.0 assemblé.')
    if destination.exists() or destination.is_relative_to(source):
        raise ValueError('Choisir un nouveau dossier en dehors du projet source.')

    manifeste = json.loads((HERE / 'sources.json').read_text(encoding='utf-8'))
    verifier_fichiers(source, manifeste['source'])
    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=destination.parent) as temporaire:
        projet = Path(temporaire) / 'Snowlift'
        for dossier in PROJECT_FOLDERS:
            shutil.copytree(source / dossier, projet / dossier)
        if (source / '.gitignore').is_file():
            shutil.copy2(source / '.gitignore', projet / '.gitignore')
        verifier_fichiers(projet, manifeste['source'])

        env = dict(os.environ, GIT_CEILING_DIRECTORIES=str(projet.parent))
        subprocess.run(
            ['git', 'apply', '--no-index', '--whitespace=nowarn', str(HERE / 'Visiteurs.patch')],
            cwd=projet, env=env, check=True,
        )
        for chemin, fichier in manifeste['ressources'].items():
            shutil.copy2(HERE / fichier, projet / chemin)
        verifier_fichiers(projet, manifeste['resultat'])

        reglages = projet / 'ProjectSettings/ProjectSettings.asset'
        contenu, nombre = re.subn(
            rb'^  productName:[^\r\n]*', b'  productName: Snowlift Valley Visiteurs',
            reglages.read_bytes(), flags=re.MULTILINE,
        )
        if nombre != 1:
            raise ValueError('Le projet ne définit pas un nom de produit Unity unique.')
        reglages.write_bytes(contenu)
        if destination.exists():
            raise FileExistsError(destination)
        projet.rename(destination)
    return destination


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('source', type=Path)
    cli.add_argument('destination', type=Path)
    arguments = cli.parse_args()
    print(appliquer(arguments.source, arguments.destination))
