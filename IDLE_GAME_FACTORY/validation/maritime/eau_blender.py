"""Contrôle d'eau sur la copie Blender d'une scène de jeu."""
import argparse
from collections import defaultdict
import json
from math import isfinite
from pathlib import Path
import sys
from typing import NamedTuple

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine.qa3d.geometrie import _overlap

MATERIAUX_EAU = ("VF eau", "VF eau2")
AIRE_MIN = 1e-10
TOL_PLAN = 0.0001  # 0,1 mm en mètres


class Triangle(NamedTuple):
    objet: str
    face: int
    mat: str
    eau: bool
    coords: tuple
    normale: Vector


def position(p):
    return [round(float(c), 6) for c in p]


def centre(pts):
    return sum(pts, Vector((0, 0, 0))) / len(pts)


def images_connectees(materiau):
    """Textures sur une branche connectée à une sortie du matériau."""
    vus = set()
    a_visiter = [n for n in materiau.node_tree.nodes
                 if n.type == "OUTPUT_MATERIAL" and n.is_active_output] if materiau.node_tree else []
    while a_visiter:
        n = a_visiter.pop()
        cle = n.as_pointer()
        if cle in vus or n.mute:
            continue
        vus.add(cle)
        if n.type == "TEX_IMAGE":
            yield n
        if n.type == "GROUP" and n.node_tree:
            a_visiter.extend(o for o in n.node_tree.nodes if o.type == "GROUP_OUTPUT" and o.is_active_output)
        a_visiter.extend(l.from_node for e in n.inputs for l in e.links if l.is_valid)


def texture_absente(image):
    if image is None:
        return "Image non affectée."
    if image.source not in {"FILE", "MOVIE", "TILED"}:
        return None
    if image.source == "TILED":
        if len(image.packed_files) >= len(image.tiles):
            return None
        chemin = bpy.path.abspath(image.filepath, library=image.library)
        if "<UDIM>" in chemin:
            for tile in image.tiles:
                if not Path(chemin.replace("<UDIM>", str(tile.number))).is_file():
                    return f"Tuile {tile.number} non trouvée sur disque. Vérifier aussi les tuiles empaquetées."
        return None
    if image.packed_file:
        return None
    chemin = bpy.path.abspath(image.filepath, library=image.library)
    if not chemin or not Path(chemin).is_file():
        return f"Image {image.name} introuvable."


def couches_demandees(noeud):
    """Reconnaître les branches UV usuelles et accepter les textures procédurales."""
    v = noeud.inputs.get("Vector")
    if v is None or not v.is_linked:
        return {""}
    liens = list(v.links)
    vus = set()
    couches = set()
    while liens:
        l = liens.pop()
        n = l.from_node
        cle = l.as_pointer()
        if not l.is_valid or cle in vus:
            continue
        vus.add(cle)
        if n.type == "TEX_COORD" and l.from_socket.name == "UV":
            couches.add("")
        elif n.type == "UVMAP":
            couches.add(n.uv_map)
        elif n.type in {"MAPPING", "VECTOR_MATH", "SEPARATE_XYZ", "COMBINE_XYZ", "REROUTE"}:
            liens.extend(q for e in n.inputs for q in e.links)
    return couches


def inspecter_uv(mesh, objet, pts, uv_par_mat, noms, rapporter):
    sans_uv = defaultdict(set)
    repliees = defaultdict(set)
    for t in mesh.loop_triangles:
        mat = noms[t.material_index] if t.material_index < len(noms) else None
        for nom in uv_par_mat.get(mat, ()):
            couche = mesh.uv_layers.get(nom) if nom else next(
                (l for l in mesh.uv_layers if l.active_render), mesh.uv_layers.active)
            if couche is None:
                sans_uv[mat, nom].add(t.polygon_index)
                continue
            a, b, c = (couche.uv[i].vector for i in t.loops)
            ab, ac = b - a, c - a
            if abs(ab.x * ac.y - ab.y * ac.x) <= 1e-10:
                repliees[mat, couche.name].add(t.polygon_index)
    def relever(code, probleme, mat, nom, faces):
        f = sorted(faces)
        p = centre([pts[i] for i in mesh.polygons[f[0]].vertices])
        rapporter(code, objet, probleme, p, f"{len(f)} face(s) · {nom}", materiau=mat,
                  faces=[[objet, i] for i in f])
    for (mat, nom), faces in sorted(sans_uv.items()):
        relever("EAU_UV_ABSENT", "Image UV sans couche correspondante", mat,
                nom or "Couche UV de rendu", faces)
    for (mat, nom), faces in sorted(repliees.items()):
        relever("EAU_UV_ECRASE", "Aire UV nulle sur l'eau", mat, nom, faces)


def recouvrements(triangles, aires, rapporter):
    """Les triangles partagent vraiment une aire, même dans un objet composite."""
    if not triangles:
        return
    bornes = [(tuple(map(min, zip(*t.coords))), tuple(map(max, zip(*t.coords)))) for t in triangles]
    axe = max(range(3), key=lambda k: max(b[1][k] for b in bornes) - min(b[0][k] for b in bornes))
    actifs, actifs_eau, paires = [], [], {}
    for j in sorted(range(len(triangles)), key=lambda idx: bornes[idx][0][axe]):
        b = triangles[j]
        lo, hi = bornes[j]
        def expire(i):
            return bornes[i][1][axe] >= lo[axe] - TOL_PLAN
        actifs = [i for i in actifs if expire(i)]
        actifs_eau = [i for i in actifs_eau if expire(i)]
        for i in actifs if b.eau else actifs_eau:
            a = triangles[i]
            alo, ahi = bornes[i]
            ak, bk = (a.objet, a.face), (b.objet, b.face)
            if ak == bk or any(ahi[k] < lo[k] - TOL_PLAN or hi[k] < alo[k] - TOL_PLAN for k in range(3)):
                continue
            if abs(a.normale.dot(b.normale)) < 0.999999:
                continue
            if any(abs(a.normale.dot(p - a.coords[0])) > TOL_PLAN for p in b.coords):
                continue
            if any(abs(b.normale.dot(p - b.coords[0])) > TOL_PLAN for p in a.coords):
                continue
            aire, point = _overlap(a.coords, b.coords, a.normale)
            if aire <= max(AIRE_MIN, min(aires[ak], aires[bk]) * 1e-6):
                continue
            cle = tuple(sorted((ak, bk)))
            precedent = paires.setdefault(cle, [0., point, a.eau and b.eau, [a.mat, b.mat]])
            precedent[0] += aire
        actifs.append(j)
        if b.eau:
            actifs_eau.append(j)
    for (a, b), (aire, p, eau, mats) in sorted(paires.items()):
        rapporter("EAU_COPLANAIRE", " / ".join(sorted({a[0], b[0]})),
                  "Recouvrement coplanaire eau-eau" if eau else "Recouvrement coplanaire eau-décor",
                  p, f"{aire:.6g} m²", "IMPORTANT",
                  faces=[list(a), list(b)], materiaux=mats, aire_m2=round(aire, 9))


def sondes_surface(triangles, sondes, tolerance, rapporter, degagees=False):
    if not sondes:
        return []
    def arbre_pour(tris):
        points = [p for t in tris for p in t.coords]
        return BVHTree.FromPolygons(points, [(i, i+1, i+2) for i in range(0,len(points),3)],
                                     all_triangles=True) if points else None
    eau = [t for t in triangles if t.eau]
    vertices = [p for t in eau for p in t.coords]
    arbre = arbre_pour(eau)
    decor = [t for t in triangles if not t.eau] if degagees else []
    masque = arbre_pour(decor)
    sommet = max((p.z for t in decor for p in t.coords),default=0.)
    hauteur_max = max((p.z for p in vertices), default=0.)
    mesures = []
    for i, (x, y, z) in enumerate(sondes, 1):
        attendu = (x, y, z)
        depart = max(z, hauteur_max) + 1
        trouve, _, _, _ = arbre.ray_cast(Vector((x, y, depart)), Vector((0, 0, -1))) if arbre else (None,) * 4
        ecart = None if trouve is None else float(trouve.z) - z
        mesures.append(dict(index=i, attendu_m=position(attendu), trouve_m=None if trouve is None else position(trouve),
                            ecart_m=None if ecart is None else round(ecart, 6)))
        if masque and trouve is not None:
            origine = Vector((x,y,max(depart,sommet+1)))
            obstacle, _, k, _ = masque.ray_cast(origine, Vector((0,0,-1)))
            if obstacle is not None and obstacle.z - trouve.z > TOL_PLAN:
                t = decor[k]
                delta = obstacle.z-trouve.z
                mesures[-1]["masque"] = dict(objet=t.objet,materiau=t.mat,surplomb_m=round(delta,6))
                rapporter("EAU_MASQUE_SONDE", t.objet,
                          "Couche au-dessus de l’eau dans une zone annoncée dégagée",
                          obstacle, f"{t.mat} à {1000*delta:.3g} mm au-dessus de la surface",
                          faces=[[t.objet,t.face]])
        if ecart is None or abs(ecart) > tolerance:
            code = "EAU_TROU_SONDE" if ecart is None else "EAU_NIVEAU_SONDE"
            probleme = "Surface absente à la sonde" if ecart is None else "Cote d'eau inattendue à la sonde"
            rapporter(code, f"Sonde {i}", probleme, attendu,
                      "Aucun rayon en contact" if ecart is None else f"{ecart:+.6g} m")
    return mesures


def audit(collection, materiaux, frames, orientation="surface", sondes=(), tolerance_sonde=.01, degagees=False):
    if not materiaux or not frames:
        raise ValueError("Le contrôle exige au moins un matériau d'eau et une image.")
    scene = bpy.context.scene
    unite = scene.unit_settings.scale_length
    objets = sorted((o for o in collection.all_objects if o.type == "MESH"), key=lambda o: o.name)
    issues, releves = [], []
    propose = {
        "EAU_MASQUE_SONDE": "Vérifier la couche qui masque l’eau dans Unity et intégrer sa teinte dans la surface si elle est décorative.",
        "EAU_COPLANAIRE": "Vérifier la zone en jeu. Retirer la couche redondante ou corriger la jonction.",
        "EAU_NORMALE": "Corriger le sens sur la surface destinée à être visible du dessus.",
        "EAU_FACE_NULLE": "Remplacer les faces d'aire nulle avant l'export.",
        "EAU_IMAGE_ABSENTE": "Restaurer la texture ou corriger le lien dans le matériau.",
        "EAU_UV_ABSENT": "Ajouter la couche UV du matériau ou raccorder une projection procédurale.",
        "EAU_UV_ECRASE": "Déployer les faces UV concernées et vérifier leur raccord.",
        "EAU_TROU_SONDE": "Vérifier la limite d'eau au point et relier la surface à la rive.",
        "EAU_NIVEAU_SONDE": "Comparer la cote visuelle avec le niveau attendu.",
    }
    ancien, sous = scene.frame_current, scene.frame_subframe
    try:
        for image in frames:
            scene.frame_set(image)
            graph = bpy.context.evaluated_depsgraph_get()
            triangles, aires = [], defaultdict(float)
            faces_eau, textes_vus = set(), set()
            debut = len(issues)
            def raconter(code, objet, probleme, point=None, mesure="", gravite="IMPORTANT", **extra):
                issues.append(dict(code=code, object=objet, problem=probleme,
                                   position=None if point is None else position(point),
                                   measure=mesure, frame=image, severity=gravite,
                                   status="mesuré", image=None, correction=propose[code], **extra))
            for o in objets:
                ev = o.evaluated_get(graph)
                mesh = ev.to_mesh()
                try:
                    mesh.calc_loop_triangles()
                    noms = [m.name if m else None for m in mesh.materials]
                    eau_indices = {i for i, nom in enumerate(noms) if nom in materiaux}
                    pts = [(ev.matrix_world @ v.co) * unite for v in mesh.vertices]
                    uv_par_mat = {}
                    utilises = {p.material_index for p in mesh.polygons} & eau_indices
                    for i in sorted(utilises):
                        m = mesh.materials[i]
                        p = next(p for p in mesh.polygons if p.material_index == i)
                        ref = (ev.matrix_world @ p.center) * unite
                        couches = set()
                        for n in images_connectees(m):
                            erreur = texture_absente(n.image)
                            cle = m.name, n.as_pointer()
                            if erreur and cle not in textes_vus:
                                raconter("EAU_IMAGE_ABSENTE", o.name, "Texture d'eau non résolue", ref, erreur,
                                          materiau=m.name, noeud=n.name)
                                textes_vus.add(cle)
                            if n.image is not None:
                                couches.update(couches_demandees(n))
                        uv_par_mat[m.name] = couches
                    for p in mesh.polygons:
                        if p.material_index in eau_indices:
                            faces_eau.add((o.name, p.index))
                    for t in mesh.loop_triangles:
                        co = tuple(pts[v] for v in t.vertices)
                        n = (co[1] - co[0]).cross(co[2] - co[0])
                        aire = n.length / 2
                        cle = o.name, t.polygon_index
                        aires[cle] += aire
                        if aire > AIRE_MIN:
                            nom = noms[t.material_index] if t.material_index < len(noms) else None
                            triangles.append(Triangle(o.name, t.polygon_index, nom, t.material_index in eau_indices,
                                                      co, n.normalized()))
                    for p in mesh.polygons:
                        if p.material_index in eau_indices and aires[o.name, p.index] <= AIRE_MIN:
                            raconter("EAU_FACE_NULLE", o.name, "Face d'eau d'aire négligeable",
                                      (ev.matrix_world @ p.center) * unite, f"≤ {AIRE_MIN:g} m²",
                                      faces=[[o.name, p.index]])
                    if any(uv_par_mat.values()):
                        inspecter_uv(mesh, o.name, pts, uv_par_mat, noms, raconter)
                finally:
                    ev.to_mesh_clear()
            if not faces_eau:
                raise ValueError(f"Aucune face d'eau à l'image {image}. Vérifier la collection et les matériaux exacts.")
            if orientation == "surface":
                vues = set()
                for t in triangles:
                    cle = t.objet, t.face
                    if t.eau and t.normale.z < -.5 and cle not in vues:
                        raconter("EAU_NORMALE", t.objet, "Normale d'eau tournée vers le bas", centre(t.coords),
                                  f"Composante verticale {t.normale.z:.4g}", faces=[list(cle)])
                        vues.add(cle)
            recouvrements(triangles, aires, raconter)
            releves.append(dict(frame=image, faces_eau=len(faces_eau), triangles_eau=sum(t.eau for t in triangles),
                                triangles_total=len(triangles), sondes=sondes_surface(triangles, sondes, tolerance_sonde, raconter, degagees),
                                issues=len(issues)-debut))
    finally:
        if (scene.frame_current, scene.frame_subframe) != (ancien, sous):
            scene.frame_set(ancien, subframe=sous)
    return dict(schema=1, collection=collection.name, blender=bpy.app.version_string, unit="m", tolerance_plan_m=TOL_PLAN,
                materiaux=sorted(materiaux), orientation=orientation, frames=releves, issues=issues,
                limites=["Maillages évalués dans Blender. Les recouvrements indiquent un risque visuel.",
                         "Les sondes couvrent uniquement les coordonnées demandées.",
                         "Les reflets, la profondeur des transparences, l'écume et le scintillement demandent des images du moteur."])


def main(args=None):
    if args is None:
        args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--collection", required=True, help="Collection contenant les maillages à évaluer")
    parser.add_argument("--sortie", type=Path, required=True, help="Fichier JSON de résultats")
    parser.add_argument("--frame", action="append", type=int, help="Image à évaluer. Option répétable.")
    parser.add_argument("--materiau", action="append", help="Nom exact du matériau d'eau. Option répétable.")
    parser.add_argument("--orientation", choices=("surface", "mixte"), default="surface",
                        help="Mode mixte pour une cascade ou un volume avec dessous intentionnel")
    parser.add_argument("--sonde", action="append", nargs=3, type=float, metavar=("X", "Y", "Z"),
                        help="Point XY à couvrir et cote d'eau attendue Z en mètres. Option répétable.")
    parser.add_argument("--tolerance-sonde", type=float, default=.01)
    parser.add_argument("--sondes-degagees", action="store_true", help="Vérifier aussi les couches situées au-dessus des sondes")
    a = parser.parse_args(args)
    if a.sortie.suffix.lower() != ".json":
        raise ValueError("Le rapport doit porter l'extension .json.")
    if not isfinite(a.tolerance_sonde) or a.tolerance_sonde <= 0 or any(
            not isfinite(c) for p in (a.sonde or ()) for c in p):
        raise ValueError("Les coordonnées de sonde doivent être finies et la tolérance positive.")
    collection = bpy.data.collections.get(a.collection)
    if collection is None:
        raise ValueError(f"Collection introuvable · {a.collection}")
    frames = sorted(set(a.frame or (bpy.context.scene.frame_current,)))
    resultat = audit(collection, set(a.materiau or MATERIAUX_EAU), frames, a.orientation,
                    a.sonde or (), a.tolerance_sonde, a.sondes_degagees)
    a.sortie.parent.mkdir(parents=True, exist_ok=True)
    a.sortie.write_text(json.dumps(resultat, ensure_ascii=False, indent=2, allow_nan=False) + "\n", encoding="utf-8")
    print(f"Eau Blender · {len(frames)} image(s) · {len(resultat['issues'])} signalement(s)")


if __name__ == "__main__":
    main()
