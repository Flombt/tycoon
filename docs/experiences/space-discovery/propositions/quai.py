"""Projection orthographique des deux repères de contrôle du quai d'accueil."""
import json
import math
from pathlib import Path
import sys

def taux(spec, largeur, recul, aspect=486/864):
    # La correction horizontale est parallèle à la droite caméra.
    # Elle n'affecte donc pas la projection verticale.
    p = spec['parking']
    lot = p['levels'][0]
    yaw = math.radians(-11.5)
    profondeur = largeur / aspect / math.sin(math.radians(46))
    dz = -2 + (lot['south'] + 7) * .5 - recul
    return [.5 + (math.cos(yaw) * dz - math.sin(yaw) * (p['x'] + x)) / profondeur
            for x in (lot['west'] + 1.5, lot['east'] - 1.5)]

if __name__ == '__main__':
    site = json.loads(Path(sys.argv[1]).read_text(encoding='utf-8-sig'))
    assert site['parking']['levels'][0]['south'] == -24.7
    avant = taux(site, 31, 20)
    apres = taux(site, 37.5, 15)
    print('avant', avant, 'après', apres)
    assert min(avant) < .11 <= min(apres)
