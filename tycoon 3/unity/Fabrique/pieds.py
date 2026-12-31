"""Les pieds passent-ils sous un sol ? (Blender) -- <mesures> <fabrique> <bâtiment> [...]
Contre-mesure du point PIEDS : un rayon vertical tous les centimètres de chaque trajet, sur chaque objet praticable.
Le calcul du contrôle prolonge parfois un chant presque vertical au-delà de l'objet ; un rayon ne touche que la vraie surface.
`dehors` : plus grand enfoncement à plus de 25 cm du siège pour le sol (là, le visiteur s'assoit), à plus de 80 cm pour le siège lui-même. `siege` : la même mesure là où le visiteur s'assoit ou s'allonge."""
import bpy, json, sys
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index("--") + 1:]; S = Path(a[0]); sys.path.insert(0, a[1])
from usine.qa3d.analyser import charger
for nom in a[2:]:
    bpy.ops.wm.open_mainfile(filepath=str(S / nom / "copie.blend")); cfg = json.loads((S / nom / "entree.json").read_text()); niveaux = charger(cfg); out = {}
    for n, M in niveaux.items():
        noms = {e["object"] for e in cfg["levels"][str(n)]["exceptions"] if e["kind"] == "walkable"}; assis = any(o.split(".")[0] in ("table_ronde", "transat", "Bancs") for o in noms); L = out[str(n)] = {}
        for o in M:
            if o.name not in noms: continue
            P = [o.matrix_world @ v.co for v in o.data.vertices]; T = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(f.vertices) for f in o.data.polygons]); haut = max(p.z for p in P); lo = [min(p[i] for p in P) for i in (0, 1)]; hi = [max(p[i] for p in P) for i in (0, 1)]
            for t, q in cfg["levels"][str(n)]["paths"].items():
                p = [V(c) for c in q]; fin = p[-1] if t.startswith("arr") else p[0]; m = {"dehors": None, "siege": None}
                for u, v in zip(p, p[1:]):
                    k = max(1, int((v - u).length / .01))
                    for i in range(k + 1):
                        c = u.lerp(v, i / k)
                        if not (lo[0] <= c.x <= hi[0] and lo[1] <= c.y <= hi[1]): continue
                        z = "siege" if assis and (c - fin).to_2d().length <= (.25 if o.name.split(".")[0] == "Sol" else .8) else "dehors"; h = T.ray_cast(V((c.x, c.y, c.z + 1.0)), V((0, 0, -1)), 1.6)[0]
                        if h and (m[z] is None or h.z - c.z > m[z][0]): m[z] = [round(h.z - c.z, 4), [round(x, 3) for x in (c.x, c.y, h.z)]]
                L[f"{o.name} / {t}"] = dict(**m, haut=round(haut, 4))
    D = Path(__file__).parent / "Preuves3D"; D.mkdir(exist_ok=True); (D / f"pieds-{nom}.json").write_text(json.dumps(dict(sha256=cfg["sha256"], niveaux=out)))
    W = [(v["dehors"][0], n, k) for n, x in out.items() for k, v in x.items() if v["dehors"]]; print("PIEDS", nom, len(W), "trajets, pire hors siège", max(W, default=None))
