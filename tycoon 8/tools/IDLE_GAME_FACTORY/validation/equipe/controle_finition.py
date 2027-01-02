"""À lancer dans Blender : finition automatique, trajets élagués et dernier pas vers un siège."""
import random
import sys
from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Vector

RACINE = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(RACINE / "atelier"), str(RACINE / "atelier/noyau"), str(RACINE / "usine/qa3d")]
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
caisse = pave("Etage", 2.35, 3, -3, -2.4, 0, .35)              # basse mais frôlée : reste un obstacle, jamais un sol
haie = pave("sapin", -2.3, -1.6, .1, .8, .1, 2)               # dans le mur : doit en sortir
bac = pave("jardiniere", -3.4, -2.8, 1.5, 2.1, .1, .5); pousse = pave("herbes", -3.3, -2.9, 1.6, 2.0, .45, .8)
enseigne = pave("Panneau", -1, 1, -.4, -.3, 2.4, 2.8)         # flotte à 30 cm du mur : reçoit des pattes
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
assert caisse.name == "Etage", "une caisse frôlée est devenue un sol"
if "sapin" in col.objects:
    a, b = bornes(haie); m, n = bornes(grand)
    assert (a > n - .001).any() or (b < m + .001).any(), "plante restée dans le mur"
a, b = bornes(bac); c, d = bornes(pousse)
assert (c[:2] > a[:2]).all() and (d[:2] < b[:2]).all(), "plante séparée de sa jardinière"
assert bilan["fixes"] == 1 and "Fixations" in col.objects, "enseigne restée en l'air"
perce = pave("Perce", 0, 1, 0, 1, 0, 1)      # un volume auquel il manque une face est refermé
import bmesh
b = bmesh.new(); b.from_mesh(perce.data); b.faces.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.faces[1]], context="FACES_ONLY"); b.to_mesh(perce.data); b.free()
n = finition.fermer(perce.data)
assert n == 1 and len(perce.data.polygons) == 6, f"volume percé : {n} face ajoutée, {len(perce.data.polygons)} en tout"
bpy.data.objects.remove(perce)
rond = [(cos(i * pi / 8), sin(i * pi / 8)) for i in range(16)]      # un chapeau festonné se ferme sans plier une face sur ses festons
me = bpy.data.meshes.new("Chapeau"); me.from_pydata([(0, 0, 3)] + [(x, y, 2) for x, y in rond] + [(x, y, 1.8 - .1 * (i % 2)) for i, (x, y) in enumerate(rond)], [], [(0, 1 + i, 1 + (i + 1) % 16) for i in range(16)] + [(1 + i, 17 + i, 17 + (i + 1) % 16, 1 + (i + 1) % 16) for i in range(16)]); me.update()
assert finition.fermer(me) == 1 and len(me.polygons) == 48, f"chapeau festonné : {len(me.polygons)} faces"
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

# Une toile d'auvent est un volume fermé : elle se voit de profil et de dessous. Les rails suivent la ligne donnée.
sys.path.append(str(RACINE / "atelier/noyau"))
import themes
import vf
import gabarits as G
G.s.C = themes.couleurs(dict(palette="desert"))
toiles = bpy.data.collections.new("Toiles"); bpy.context.scene.collection.children.link(toiles); vf.COLL[0] = toiles; vf.ANCS[:] = [[]]
with vf.part("Auvent"):
    G.toile(-2, 2, 0, 1.5, 2.2, 2.6)
ligne = [Vector((x * .5, 4, .2)) for x in range(9)]
with vf.part("Voie"):
    cotes = G.rails(ligne)
assert all(abs(w.y + 1) < 1e-6 for w in cotes), "la droite d'une voie vers +X regarde vers -Y"
for o in toiles.objects:
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5)
    assert b.faces and all(len(e.link_faces) == 2 for e in b.edges), o.name + " : volume ouvert"
    assert b.calc_volume(signed=True) > 0, o.name + " : faces retournées"
    b.free()
print("CONTROLE_FINITION_OK")
