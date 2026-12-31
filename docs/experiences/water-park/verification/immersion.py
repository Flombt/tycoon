"""Proposer des contre-mesures numériques pour les seuls liquides des Salines.

Relire les vues puis vérifier les résultats avant de transférer une proposition
dans le dossier du chef. Ce programme ne signe aucun avis.
"""
from pathlib import Path
import json
import sys

ROOT = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(ROOT / 'IDLE_GAME_FACTORY'))
from usine.qa3d.dossier import chemin, examiner, parametrer
from usine.commun import lire

WATER = {
    'Bain salin': ('bains', 'bain', -.46, .11),
    'Eau Salines': ('vagues', 'vague', -.50, .10),
    'Mobile houle': ('vagues', 'vague', -.50, .40),
    'Canal': ('riviere', 'bouee', -.32, .10),
}


def require(ok, label):
    if not ok:
        raise ValueError(label)


def mesurer(folder, cfg, issue):
    n = str(issue['level'])
    obj, path = issue['object'].split(' / ')
    family = obj.split('.')[0]
    name, mode, depth, top = WATER[family]
    require(cfg['name'] == name and issue['status'] == 'à vérifier', obj)
    route = cfg['levels'][n]['paths'][path]
    direction, num = path.split()
    require(direction in ('arrivée', 'sortie'), path)
    place = cfg['niveaux'][n]['places'][int(num)-1]
    require(place['mode'] == mode and min(p[2] for p in route) == depth, path)
    geo = lire(folder / f'geometrie-{n}.json')['metrics']['evaluated']['objects'][obj]
    allowed = {'VF ecume','VF onde1','VF onde2','VF onde3','VF eau'}
    require(geo['face_materials'] and set(geo['face_materials']) <= allowed, obj)
    frame = lire(folder / f'collisions-{n}.json')['frames'][0]
    box = frame['bounds'][obj]
    z = box[1][2]
    require(z <= top + .00001 and box[0][2] >= 0, 'Altitude de surface')
    require(all(hit['margin_m'] > .01 for hit in frame['paths'][path]), 'Obstacle solide')
    moving = family == 'Mobile houle'
    bound = z - depth + (.05 if moving else 0)
    require(bound <= .95001, 'Immersion excessive')
    if moving:
        pool = frame['bounds'][obj.replace(family,'Eau Salines')]
        require(box[0][1]-.55 >= pool[0][1] and box[1][1]+.55 <= pool[1][1], 'Course hors cuve')
    return dict(methode='Mesure des sommets évalués et des points du trajet, contrôle des matières et marges aux solides.',
                resultat=f'{path} N{n}, pieds min {depth:.2f} m, surface max {z:.3f} m, immersion bornée à {bound:.3f} m.',
                justification=f'Immersion voulue en mode {mode}. ' + (
                    'La borne inclut +0,05 m et vérifie ±0,55 m dans la cuve. Elle prévaut sur une projection de triangle hors de sa boîte.'
                    if moving else 'Nappe liquide dédiée sans obstacle solide.'),
                image=lire(folder / 'vues.json')['zooms'][issue['id']])


def proposer(game, name):
    cfg = parametrer(game, name)
    folder = chemin(game, cfg)
    _, _, stamp = examiner(folder, cfg)
    points = {}
    for issue in lire(folder / 'mesures.json')['issues']:
        if issue['code'] == 'PIEDS':
            points[issue['id']] = mesurer(folder, cfg, issue)
    return dict(stamp=stamp, points=points)


if __name__ == '__main__':
    game = ROOT / 'Futurs_jeux/water-park'
    for name in sys.argv[1:] or ('bains','riviere','vagues'):
        proof = proposer(game, name)
        (game / f'proposition-{name}.json').write_text(json.dumps(proof, ensure_ascii=False, indent=2), encoding='utf8')
        print(name, len(proof['points']))
