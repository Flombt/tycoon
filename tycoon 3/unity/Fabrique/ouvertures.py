"""Le dos d'une surface ouverte se voit-il depuis la caméra du jeu ? (Blender) -- <mesures> <fabrique> <bâtiment> [...]
Chaque face d'une pièce ouverte qui tourne le dos à la caméra lance des rayons vers elle ; un rayon libre = un trou visible."""
import bpy, json, math, sys, collections
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index("--") + 1:]; S = Path(a[0]); sys.path.insert(0, a[1])
from usine.qa3d.analyser import charger
for nom in a[2:]:
    bpy.ops.wm.open_mainfile(filepath=str(S / nom / "copie.blend")); cfg = json.loads((S / nom / "entree.json").read_text()); niveaux = charger(cfg); out = {}
    el, az = map(math.radians, cfg["camera"]); d = V((-math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el))); n_ = 0
    for n, M in niveaux.items():
        G = json.loads((S / nom / f"geometrie-{n}.json").read_text())["metrics"]["evaluated"]["objects"]; vs, fs, qui = [], [], []
        for o in M:
            b = len(vs); vs += [o.matrix_world @ v.co for v in o.data.vertices]; fs += [tuple(b + k for k in f.vertices) for f in o.data.polygons]; qui += [(o.name, f.index) for f in o.data.polygons]
        T = BVHTree.FromPolygons([tuple(v) for v in vs], fs); vu = collections.Counter(); ou = {}; mats = collections.defaultdict(set)
        for o in M:
            R = o.matrix_world.to_3x3().inverted().transposed()
            for s in G[o.name]["shells"]:
                if s["closed"]: continue
                mats[o.name] |= set(s["materials"])
                for f in s["faces"]:
                    p = o.data.polygons[f]
                    if (R @ p.normal).normalized().dot(d) > -.06: continue     # à moins de 3 degrés de la tranche, rien ne se voit
                    P = [o.matrix_world @ o.data.vertices[k].co for k in p.vertices]; c = sum(P, V()) / len(P)
                    for q in [c] + [c.lerp(x, .8) for x in P]:
                        n_ += 1; h = T.ray_cast(q + d * .002, d)
                        if h[0] is None: vu[o.name, s["materials"][0]] += 1; ou.setdefault((o.name, s["materials"][0]), [round(x, 2) for x in q])
        out[str(n)] = dict(materiaux={k: sorted(v) for k, v in mats.items()}, visibles=[[*k, c, ou[k]] for k, c in vu.items()])
    print("OUVERTURES", nom, n_, "rayons", {n: v["visibles"] for n, v in out.items() if v["visibles"]}); D = Path(__file__).parent / "Preuves3D"; D.mkdir(exist_ok=True); (D / f"ouvertures-{nom}.json").write_text(json.dumps(dict(sha256=cfg["sha256"], niveaux=out)))
