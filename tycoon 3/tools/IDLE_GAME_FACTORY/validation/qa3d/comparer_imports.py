"""Comparer deux reconstructions en réimportant les FBX dans une scène vierge par fichier."""
import hashlib
import json
from pathlib import Path
import sys

import bpy
import numpy as np


def empreinte(tab):
    return hashlib.sha256(tab.tobytes()).hexdigest()


def extraire(bloc, propriete, taille, fmt=np.float32):
    data = np.empty(len(bloc) * taille, dtype=fmt)
    if len(bloc):
        bloc.foreach_get(propriete, data)
    return empreinte(data)


def importer(fichier):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ops = bpy.ops.wm.fbx_import if 'fbx_import' in dir(bpy.ops.wm) else bpy.ops.import_scene.fbx
    resultat = ops(filepath=str(fichier))
    if 'FINISHED' not in resultat:
        raise ValueError(f'Import interrompu · {fichier.name}')
    info = {}
    for obj in bpy.context.scene.objects:
        ligne = dict(type=obj.type, parent=obj.parent.name if obj.parent else '', matrice=[list(x) for x in obj.matrix_world])
        if obj.type == 'MESH':
            m = obj.data
            m.calc_loop_triangles()
            ligne.update(
                nb_sommets=len(m.vertices), nb_triangles=len(m.loop_triangles),
                matieres=[mt.name if mt else None for mt in m.materials],
                sommets=extraire(m.vertices, "co", 3),
                indices=extraire(m.loop_triangles, "vertices", 3, np.int32),
                normales=extraire(m.corner_normals, "vector", 3),
                faces=extraire(m.polygons, "material_index", 1, np.int32),
                uv={u.name: extraire(u.uv, "vector", 2) for u in m.uv_layers},
            )
        info[obj.name] = ligne
    if not any(o.get('nb_triangles', 0) for o in info.values()):
        raise ValueError(f'Aucun triangle · {fichier.name}')
    return info


def chemins(projet):
    return {f.name: f for f in (projet / "Assets/Jeu/Modeles").glob("*.fbx")}


def comparer(avant, apres, sortie):
    if not bpy.app.background or bpy.data.filepath:
        raise ValueError("Utiliser Blender sans projet ouvert et en arrière-plan.")
    if sortie.exists() or sortie.is_symlink():
        raise ValueError("Choisir un fichier de rapport neuf.")
    gauche, droite = chemins(avant), chemins(apres)
    if not gauche or not droite or avant.samefile(apres):
        raise ValueError("Deux projets de la fabrique distincts avec des FBX sont nécessaires.")
    bilan = {}
    for nom in sorted(gauche.keys() | droite.keys()):
        if nom not in gauche or nom not in droite:
            bilan[nom] = {"absent": "avant" if nom not in gauche else "après"}
            continue
        a, b = importer(gauche[nom]), importer(droite[nom])
        ecarts = {}
        for cle in sorted(a.keys() | b.keys()):
            x, y = a.get(cle, {}), b.get(cle, {})
            if x != y:
                ecarts[cle] = [k for k in sorted(x.keys() | y.keys()) if x.get(k) != y.get(k)]
        bilan[nom] = dict(ecarts=ecarts, objets=len(a), triangles=sum(v.get("nb_triangles", 0) for v in a.values()))
    with sortie.open("x", encoding="utf-8") as f:
        json.dump(bilan, f, indent=2, ensure_ascii=False)
    ecarts = [nom for nom, info in bilan.items() if info.get("ecarts") or "absent" in info]
    if ecarts:
        raise ValueError(f"{len(ecarts)} fichier(s) différents · {', '.join(ecarts[:5])} · {sortie}")
    print(f"{len(bilan)} FBX identiques après import · {sortie}")


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(arguments) != 3:
        raise ValueError("Arguments après -- attendus · PROJET_A PROJET_B RAPPORT.json")
    comparer(*(Path(p).absolute() for p in arguments))
