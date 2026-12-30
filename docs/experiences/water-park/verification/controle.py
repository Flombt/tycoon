"""Contrôles supplémentaires des preuves de la copie des Salines déjà produite."""
from pathlib import Path
import hashlib
import json
import re

ROOT = Path(__file__).resolve().parents[4]
game = ROOT / 'Futurs_jeux/water-park'
fab = game / 'Fabrique'
shots = fab / 'revue'


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def require(ok, label):
    if not ok:
        raise ValueError(label)


def main():
    report = read(shots / 'revue.json')
    first = read(fab / 'revue-premiere-minute/revue.json')
    for test in (report, first):
        require(test['termine'] and not test['defauts'], test['defauts'])
    purchase = first['achat']
    require(purchase['verifie'] and purchase['prix'] == purchase['avant']-purchase['apres'] == 3
            and purchase['niveauApres'] == purchase['niveauAvant']+1, purchase)
    site = (fab / 'Site.json').read_bytes()
    require(site == (game / 'Assets/Jeu/Donnees/Site.json').read_bytes(), 'Site embarqué')
    require(len(read(fab / 'equilibre.json')['profils']) == 7, 'Sept profils')
    frames = {s['nom']:s['valeur'] for s in report['mesures']}
    require(frames['fiches contrôlées'] >= 54, 'Échantillon incomplet')
    for width in (360,390,486):
        for large in (True,False):
            shot = shots / f'fiche-vagues-{width}-{large}.png'
            require(shot.stat().st_size>0, shot)
    log = (shots / 'joueur.log').read_text(encoding='utf8', errors='replace')
    for key in ('bains','riviere','tour'):
        rows = re.findall(rf'SALINES {key} (\d) client (\d+) pas (\d+) (\w+)', log)
        require([a[0] for a in rows]==['1','2','3'] and len({a[1] for a in rows})==1, rows)
        require([a[3] for a in rows]==(['Ride','Leave','Leave'] if key=='tour'
                else ['Access','Access','Ride']), rows)
        require(int(rows[2][2])-int(rows[1][2]) >= (12 if key=='tour' else 15), rows)
        require(frames['vues de transition '+key] == 3, key)
        for i in range(1,4):
            require((shots / f'9-{key}-{i}.png').stat().st_size > 0, (key,i))
    print("Première amélioration, six vues de la fiche et neuf transitions confirmées.")
    print("Site", hashlib.sha256(site).hexdigest())


if __name__ == '__main__':
    main()
