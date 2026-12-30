"""À lancer dans Blender : finition automatique, trajets élagués et dernier pas vers un siège."""
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector

RACINE = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(RACINE / "atelier"), str(RACINE / "usine/qa3d")]
import finition
import collisions as C


def pave(nom, x0, x1, y0, y1, z0, z1, echelle=1.):
    s = echelle
    P = [(x / s, y / s, z / s) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    F = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    me = bpy.data.meshes.new(nom); me.from_pydata(P, [], F); me.update()
    o = bpy.data.objects.new(nom, me); o.scale = (s, s, s); col.objects.link(o)
    return o


def bornes(o):
    P = finition._points(o)
    return P.min(0), P.max(0)


for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)
col = bpy.data.collections.new("Niveau"); bpy.context.scene.collection.children.link(col)
grand = pave("Mur", -2, 2, 0, .3, 0, 3, 2.)
petit = pave("Plaque", -.5, .5, .1, .3, 1, 1.4)            # même plan arrière que le mur
sol = pave("Structure", -4, 4, -3, 3, -.2, .1)
barre = pave("Barre", -3, -2.5, -2.6, -2.5, .5, 1.5)        # obstacle : ne doit ni bouger ni être renommé
buis = pave("buisson", 1.8, 2.4, -2.2, -1.6, .1, .8)        # dans le passage
arbre = pave("palmier", 4.6, 5.6, 1, 2, .1, 3)              # hors de la parcelle de 10 m
bpy.context.view_layer.update()
trajet = dict(pose="debout", ride=[(2, 1, .1)], access=[(2, -4, 0), (2, -1, .1)], leave=[(2, -4, 0)])
bilan = finition.finir(col, (10, 8), [trajet])
assert bilan["reste"] == 0 and bilan["plans"] >= 1, bilan
assert all(abs(v - 1) < 1e-5 for o in col.objects for v in o.scale), "échelle non appliquée"
planchers = [o for o in col.objects if o.name.startswith("Sol")]
assert len(planchers) == 1 and bornes(planchers[0])[0][2] > -.011, "plancher enterré ou non séparé"
assert barre.name == "Barre" and abs(bornes(barre)[0][1] + 2.6) < .01, "un obstacle a été touché"
assert abs(bornes(grand)[1][2] - 3) < .01
assert bornes(arbre)[1][0] <= 4.99, "plante hors parcelle"
S = finition._segments([trajet])
assert "buisson" not in col.objects or finition._ecart(finition._points(buis)[:, :2], S) > .26, "plante restée dans le passage"

# L'élagage des trajets rend exactement la mesure complète.
alea = random.Random(7)


class Piece:
    pass


for essai in range(40):
    m = Piece(); m.shells = []; m.tri = []; m.boxes = []
    for _ in range(40):
        c = Vector([alea.uniform(-3, 3), alea.uniform(-3, 3), alea.uniform(0, 2)])
        t = [c + Vector([alea.uniform(-.5, .5) for _ in range(3)]) for _ in range(3)]
        m.tri.append(t)
        m.boxes.append((Vector([min(p[k] for p in t) for k in range(3)]), Vector([max(p[k] for p in t) for k in range(3)])))
    chemin = [Vector([alea.uniform(-4, 4), alea.uniform(-4, 4), 0]) for _ in range(4)]
    vite = C._path(m, chemin, 1.55, .02)
    lent = min((d[0] for a, b in zip(chemin, chemin[1:]) for t in m.tri for d in [C._corridor(a, b, t, 1.55, .02)] if d), default=None)
    assert (vite is None) == (lent is None) and (vite is None or abs(vite[0] - lent) < 1e-9), (essai, vite, lent)

# Seul le dernier pas est retiré, et jamais plus de 80 cm.
L = [Vector((0, 0, 0)), Vector((3, 0, 0)), Vector((3, 1, 0))]
R = C._sans_dernier_pas(L, "arrivée 1", 5)
assert abs(sum((b - a).length for a, b in zip(R, R[1:])) - 3.2) < 1e-6 and R[0] == L[0]
R = C._sans_dernier_pas(L, "sortie 1", .5)
assert abs(R[0].x - .5) < 1e-6 and R[-1] == L[-1]
assert C._sans_dernier_pas(L, "voie 1", .8) is L
print("CONTROLE_FINITION_OK")
