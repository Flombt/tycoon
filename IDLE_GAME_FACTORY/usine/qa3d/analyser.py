"""Travail Blender en mémoire sur une copie unique. Aucune sauvegarde de scène."""
import bpy
import hashlib
import json
import sys
from pathlib import Path
from mathutils import Matrix

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import geometrie
import collisions
import compatibilite
import vues


def ecrire(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, allow_nan=False), encoding="utf-8")


def charger(cfg):
    levels = {}
    scene = bpy.context.scene
    if abs(scene.unit_settings.scale_length-1) > 1e-6:
        raise ValueError("La fabrique attend des scènes en mètres")
    for n in sorted(map(int, cfg["levels"])):
        col = bpy.data.collections[f"{cfg['name']} N{n}"]
        objects = sorted((o for o in col.all_objects if o.type=="MESH"), key=lambda o:o.name)
        if not objects or any(set(objects).intersection(v) for v in levels.values()):
            raise ValueError(f"Niveau vide ou maillage partagé entre niveaux · {n}")
        # Inverse du rangement éditorial de batir.py, sans corriger un écart de pivot.
        dx = (n-1)*(cfg["footprint"][0]+2.5)
        for o in col.all_objects:
            if not o.parent:
                o.matrix_world = Matrix.Translation((-dx,0,0)) @ o.matrix_world
        levels[n] = objects
    bpy.context.view_layer.update()
    return levels


def mesurer(levels, cfg, out):
    issues, stats = [], {}
    def inscrire(agent, rows, n=None):
        for r in rows:
            issues.append({**r, "id":f"P{len(issues)+1:03}", "agent":agent,
                           "level":n if n else r["level"]})
    for n, objets in levels.items():
        local = {**cfg, **cfg["levels"][str(n)]}
        local["pivots"] = dict(local["pivots"])
        for obj in objets:
            # Les modules déplacés ont leur propre origine. Les paramètres du
            # modeleur priment, y compris pour les modèles antérieurs au marquage.
            if "usine_origine" in obj:
                local["pivots"].setdefault(obj.name, list(obj["usine_origine"]))
            elif obj.name.split(".")[0] in ("Structure","Portail","Toiture"):
                local["pivots"].setdefault(obj.name, cfg["origin"])
        local["origin"] = None
        print("Mesures N", n, flush=True)
        geo = geometrie.audit(objets,local)
        geo["metrics"]["origins"] = {obj.name:dict(expected=local["pivots"].get(obj.name),
            actual=[round(v,6) for v in obj.matrix_world.translation]) for obj in objets}
        local["origin"] = cfg["origin"]
        col = collisions.audit(objets,local)
        g = geo["metrics"]["evaluated"]
        exp = cfg["niveaux"][str(n)]["triangles"]
        permanents = sum(v for k,v in exp.items() if k not in ("LOD0","LOD1"))
        for lod,limit in (("LOD0",cfg["budget"]),("LOD1",cfg["budget_lod1"])):
            total = exp.get(lod,0)+permanents
            if total>limit:
                geo["issues"].append(dict(code="BUDGET_"+lod,object="Export "+lod,
                    problem="Budget de triangles dépassé",position=[0,0,0],measure=f"{total} / {limit}",
                    severity="BLOQUANT",status="mesuré",correction="Proposer une réduction ciblée sur accord."))
        for probe in col["frames"][0].get("shoulders",[])[:1]:
            for hit in probe["cross_sections"]:
                if hit["margin_m"] < -cfg["tolerance"]:
                    col["issues"].append(dict(code="EPAULE",object=hit["object"],problem="Gabarit des épaules dans un appui",
                        position=hit["hit"],measure=f"{-100*hit['margin_m']:.2f} cm en ligne droite, pose neutre",
                        severity="IMPORTANT",status="à vérifier",correction="Vérifier le passage animé dans Unity avant de proposer un détour."))
        ecrire(out/f"geometrie-{n}.json", geo)
        ecrire(out/f"collisions-{n}.json", col)
        stats[n] = dict(triangles=g["triangles"],export=exp,closed=g["closed"],**col["metrics"])
        inscrire("geometrie", geo["issues"], n)
        inscrire("collisions", col["issues"], n)
    compat = compatibilite.audit(levels,cfg)
    ecrire(out/"compatibilite.json", compat)
    inscrire("compatibilite", compat["issues"])
    return dict(levels=stats, issues=issues, cases=compat["metrics"]["cases"],
                overlaps=compat["metrics"]["overlaps"], version=bpy.app.version_string, stamp=cfg["stamp"])


def main():
    args = sys.argv[sys.argv.index("--")+1:]
    out = Path(args[0]).resolve()
    cfg = json.loads((out/"entree.json").read_text(encoding="utf-8"))
    copie = out/"copie.blend"
    if (copie.resolve() != copie or Path(bpy.data.filepath).resolve()!=copie or
            hashlib.sha256(copie.read_bytes()).hexdigest()!=cfg["sha256"]):
        raise ValueError("Copie du modèle différente de l’entrée")
    levels = charger(cfg)
    bilan = mesurer(levels,cfg,out)
    ecrire(out/"mesures.json", bilan)
    print("Signalements",len(bilan["issues"]),flush=True)
    # Un défaut mesuré refuse déjà le bâtiment : ses images seraient à refaire après la correction.
    graves = [i for i in bilan["issues"] if i["status"]=="mesuré" and i["severity"] in ("BLOQUANT","IMPORTANT")]
    if "--mesures" not in args and (not graves or "--images" in args):
        photos = vues.rendre(levels,cfg,bilan["issues"],out)
        ecrire(out/"vues.json", photos)


if __name__=="__main__":
    main()
