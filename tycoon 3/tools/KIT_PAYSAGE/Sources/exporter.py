"""Réexporte les modèles retouchés à la main dans KP_Bibliotheque_Paysage.blend, sans reconstruire la bibliothèque.

blender -b --factory-startup KP_Bibliotheque_Paysage.blend --python-exit-code 3 --python Sources/exporter.py -- [modele ...]
Sans nom, tous les modèles du fichier. Chaque modèle est une paire NOM_LOD0 / NOM_LOD1 ; un nouveau modèle demande sa
strate dans une propriété « strate » de l'objet NOM_LOD0 (arbre, rocher, buisson ou sol)."""
import json
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from batir import KIT, enregistrer, exporter, mesures  # noqa: E402

voulus = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
fiche = json.loads((KIT / "bibliotheque.json").read_text(encoding="utf-8"))
lignes = {m["id"]: m for m in fiche["modeles"]}
presents = [o.name[:-5] for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("_LOD0")]
absents = set(voulus) - set(presents)
if absents:
    raise SystemExit("Modèles absents du fichier · " + ", ".join(sorted(absents)))
for ident in voulus or presents:
    paire = [bpy.data.objects[ident + f"_LOD{k}"] for k in (0, 1) if ident + f"_LOD{k}" in bpy.data.objects]
    strate = paire[0].get("strate") or lignes.get(ident, {}).get("strate")
    if strate not in ("arbre", "rocher", "buisson", "sol"):
        raise SystemExit(f"{ident} · indiquer la propriété « strate » sur {ident}_LOD0")
    for o in paire:
        if any(abs(s - 1) > 1e-4 for s in o.scale) or any(abs(r) > 1e-4 for r in o.rotation_euler):
            raise SystemExit(f"{o.name} · appliquer la rotation et l'échelle avant l'export (Ctrl+A)")
        if len(o.data.materials) != 1 or not o.data.uv_layers:
            raise SystemExit(f"{o.name} · garder le matériau KP_Palette et ses coordonnées de couleur")
    q = mesures(paire[0].data, strate)
    ligne = lignes.setdefault(ident, dict(id=ident, famille=paire[0].users_collection[0].name))
    ligne.update(strate=strate, **q, triangles_loin=mesures(paire[-1].data, strate)["triangles"])
    exporter(ident, paire, KIT / "Modeles")
    print(f"{ident} · {q['hauteur']} m · {q['triangles']} triangles")
fiche["modeles"] = list(lignes.values())
(KIT / "bibliotheque.json").write_text(json.dumps(fiche, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
enregistrer()
print("EXPORT PRET", len(voulus or presents))
