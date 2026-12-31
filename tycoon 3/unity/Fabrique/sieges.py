"""Un siège est-il touché par quelqu'un d'autre que son occupant ? (Blender) -- <mesures> <fabrique> <bâtiment> [...]
Chaque trajet est mesuré contre chaque table, transat ou banc, sauf à moins de 80 cm du siège où ce visiteur s'installe."""
import bpy, json, sys
from pathlib import Path
from mathutils import Vector as V
a = sys.argv[sys.argv.index("--") + 1:]; S = Path(a[0]); sys.path.insert(0, a[1])
from usine.qa3d.analyser import charger
from usine.qa3d.collisions import _World, _path
PRES = .80


def dehors(u, v, c):
    """morceaux du segment à plus de PRES du siège c, en plan"""
    d = (v - u).to_2d(); f = (u - c).to_2d(); A = d.dot(d); B = 2 * f.dot(d); C = f.dot(f) - PRES ** 2
    if A < 1e-9: return [(u, v)] if C > 0 else []
    D = B * B - 4 * A * C
    if D <= 0: return [(u, v)]
    t0, t1 = (-B - D ** .5) / (2 * A), (-B + D ** .5) / (2 * A)
    return [(u.lerp(v, p), u.lerp(v, q)) for p, q in ((0, min(1, t0)), (max(0, t1), 1)) if q - p > 1e-6]


for nom in a[2:]:
    bpy.ops.wm.open_mainfile(filepath=str(S / nom / "copie.blend")); cfg = json.loads((S / nom / "entree.json").read_text()); niveaux = charger(cfg); g = bpy.context.evaluated_depsgraph_get(); out = {}; vus = 0
    for n, M in niveaux.items():
        W = [_World(o, g) for o in M if o.name.split(".")[0] in ("table_ronde", "transat", "Bancs")]; bad = []
        for t, q in cfg["levels"][str(n)]["paths"].items():
            p = [V(c) for c in q]; siege = p[-1] if t.startswith("arr") else p[0]; R = [s for u, v in zip(p, p[1:]) for s in dehors(u, v, siege)]
            for w in W:
                lo, hi = w.box
                for u, v in R:
                    if any(max(u[i], v[i]) < lo[i] - .3 or min(u[i], v[i]) > hi[i] + .3 for i in (0, 1)): continue
                    vus += 1; r = _path(w, [u, v], cfg["height"], cfg["tolerance"])
                    if r and r[0] < cfg["radius"] - 1e-4: bad.append([w.name, t, round(r[0] - cfg["radius"], 3), [round(c, 2) for c in r[1]]])
        out[str(n)] = bad
    print("SIEGES", nom, {n: len(b) for n, b in out.items()}, vus, "segments proches mesurés", [b for x in out.values() for b in x][:8])
    D = Path(__file__).parent / "Preuves3D"; D.mkdir(exist_ok=True); (D / f"sieges-{nom}.json").write_text(json.dumps(dict(sha256=cfg["sha256"], niveaux=out)))
