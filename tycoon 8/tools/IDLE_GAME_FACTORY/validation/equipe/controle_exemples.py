"""À lancer dans Blender : chaque modèle d'exemple se construit encore aux cinq niveaux avec l'atelier courant."""
import importlib.util
import json
import sys
from pathlib import Path

import bpy

RACINE = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(RACINE / "atelier/noyau"), str(RACINE / "atelier")]
import finition
import gabarits as G
import themes
import vf

s = G.s
bilan = {}
for f in sorted((RACINE / "exemples/modeles").glob("*.py")):
    avant = set(G.GABARITS)
    spec = importlib.util.spec_from_file_location(f.stem, f)
    spec.loader.exec_module(importlib.util.module_from_spec(spec))
    jeux = [json.loads(p.read_text(encoding="utf-8-sig")) for p in (RACINE / "exemples").glob("*.json")]
    for nom in sorted(set(G.GABARITS) - avant):
        i = next((q for c in jeux for q in c.get("installations", []) if q.get("decor3d") == nom), None)
        i = i or dict(id=nom, titre="Essai", role="activity", mode="circuit", emprise=[21, 16], hauteur=11, paliers=[dict(places=4 + n) for n in range(5)])
        for n in range(1, 6):
            col = bpy.data.collections.new(f"{nom} N{n}"); bpy.context.scene.collection.children.link(col)
            vf.COLL[0] = col; vf.ANCS[:] = [[]]; G.PLACES.clear(); G.MOBILES.clear()
            s.C = themes.couleurs(dict(palette="desert")); s.titre = "ESSAI"; s.i = i; s.l, s.p = i["emprise"]
            s.F, s.h, s.k, s.v, s.n = -s.p / 2, i["hauteur"], i["paliers"][n - 1]["places"], i["paliers"][n - 1].get("voies", 1), n
            with vf.part("Structure"):
                G.GABARITS[nom](n)
            assert col.objects and len(G.PLACES) == s.k, f"{f.name} · {nom} N{n} : {len(G.PLACES)} places pour {s.k}"
            finition.finir(col, i["emprise"], G.PLACES)
        bilan[nom] = "ok"
print("CONTROLE_EXEMPLES_OK", len(bilan), ", ".join(bilan))
