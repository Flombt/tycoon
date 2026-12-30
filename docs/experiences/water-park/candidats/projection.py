"""Témoins portables à lancer dans Blender 5.3, sans fichier .blend."""
from pathlib import Path
from types import SimpleNamespace
import sys
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(ROOT / 'IDLE_GAME_FACTORY/usine/qa3d'))
from collisions import _foot_depth, _cross


def coupe(tri, start, end):
    """Référence locale pour un seul triangle. Hauteur interpolée aux bornes."""
    a, b, c = tri
    det = _cross(a, b, c)
    if abs(det) < 1e-10:
        return None

    def coords(p):
        u, v = _cross(a, p, c)/det, _cross(a, b, p)/det
        return u, v, 1-u-v

    pairs = list(zip(coords(start), coords(end)))
    lo, hi = 0., 1.
    for x, y in pairs:
        if max(x, y) < 0:
            return None
        if x < 0:
            lo = max(lo, x/(x-y))
        if y < 0:
            hi = min(hi, x/(x-y))
    if lo > hi:
        return None
    values = []
    for t in (lo, hi):
        u, v, w = [x*(1-t)+y*t for x, y in pairs]
        values.append(w*a.z+u*b.z+v*c.z - (start.z*(1-t)+end.z*t))
    return max(values)


def essai():
    tri = [Vector(q) for q in [(0,0,0),(.000001,0,0),(0,1,1)]]
    for y, expected in [(2,None),(.5,.5),(1,1),(0,0)]:
        path = [Vector((x,y,0)) for x in (-1,1)]
        original = _foot_depth(SimpleNamespace(tri=[tri]), path)
        result = coupe(tri, *path)
        print('Y', y, 'kit', original[0] if original else None, 'proposition', result)
        if expected is None:
            assert result is None
        else:
            assert abs(result-expected) < 1e-6


if __name__ == '__main__':
    essai()
