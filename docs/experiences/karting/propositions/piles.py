"""Témoin de pente pour le profil du Viaduc. Entrée = fiche reconstruite."""
import json
from math import dist, hypot
from pathlib import Path
import sys


def garde(points, rayon, retrait):
    # Le test approche le dessus de la route par son axe linéaire par morceaux.
    # Sur la rampe sans dévers, mesurer à la rive aval du disque horizontal.
    libre = []
    for i, p in enumerate(points):
        if p[1] <= .47:
            continue
        for direction in (-1, 1):
            reste = rayon
            a = p
            j = i + direction
            while 0 <= j < len(points):
                b = points[j]
                length = hypot(b[0]-a[0], b[2]-a[2])
                if length >= reste:
                    libre.append(retrait + a[1] + (b[1]-a[1])*reste/length - p[1])
                    break
                reste -= length
                a = b
                j += direction
    return min(libre)


def verifier(path):
    niveaux = json.loads(path.read_text('utf8'))['niveaux']
    for n, niveau in niveaux.items():
        xyz = niveau['places'][0]['ride']
        points = list(zip(xyz[::3], xyz[1::3], xyz[2::3]))
        assert all(dist(a, b) > 0 for a,b in zip(points, points[1:]))
        avant = garde(points, .61, .14)
        apres = garde(points, .47, .21)
        print(f'N{n}  {avant*100:+.1f} cm  ->  {apres*100:+.1f} cm')
        assert avant < 0 and apres > .01


if __name__ == '__main__':
    verifier(Path(sys.argv[1]))
