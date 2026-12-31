"""Agent Vision · produire les preuves sur la copie, sans prétendre les interpréter.

Les vues utilisent les maillages évalués à l'image courante. L’échelle de référence
correspond à la hauteur orthographique complète, soit deux fois orthographicSize.
"""
from math import isfinite, radians
from pathlib import Path

import bpy
from mathutils import Euler, Vector
from mathutils.bvhtree import BVHTree


def _rotation(angle, cap):
    return Euler((radians(90 - angle), 0, radians(-cap))).to_matrix()


def _groupes(alertes):
    """Regrouper des points distants de 65 cm au plus, sans chaînage illimité."""
    zones = []
    for ligne in alertes:
        point = Vector(ligne["position"])
        if len(point) != 3 or not all(isfinite(x) for x in point):
            raise ValueError(f"Position de zoom invalide · {ligne['id']}")
        for zone in zones:
            if all((point - p).length <= .65 for _, p in zone):
                zone.append((ligne["id"], point))
                break
        else:
            zones.append([(ligne["id"], point)])
    return zones


def _viser(zone, arbre, camera):
    # Choisir la direction montrant le plus de points. Des pièces internes
    # peuvent rester occultées. Seule la mesure du script fait alors foi.
    angles = [camera] + [(lat, lon) for lat in (28, 8, 62) for lon in (0, 90, 180, 270)] + [(90, 0)]
    meilleur, libres = camera, -1
    for angle in angles:
        direction = _rotation(*angle).col[2]
        n = sum(arbre.ray_cast(p + direction * .0001, direction)[0] is None for _, p in zone)
        if n > libres:
            meilleur, libres = angle, n
            if n == len(zone):
                break
    return meilleur


def _scene(creer):
    scene = creer(bpy.data.scenes.new("Contrôle 3D"))
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 3
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    # Conservées d'une image à l'autre, les données faisaient sortir au hasard une matière toute noire.
    scene.render.use_persistent_data = False
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 4      # quatre bâtiments peuvent être rendus en même temps
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.view_settings.view_transform = 'Standard'
    monde = creer(bpy.data.worlds.new("Ciel neutre"))
    monde.use_nodes = True
    monde.node_tree.nodes.get('Background').inputs[0].default_value = (.58, .65, .76, 1)
    scene.world = monde

    def ajouter(data):
        obj = creer(bpy.data.objects.new(data.name, creer(data)))
        scene.collection.objects.link(obj)
        return obj

    soleil = ajouter(bpy.data.lights.new("Jour", 'SUN'))
    soleil.data.energy = 2.45
    soleil.data.angle = .11
    soleil.rotation_euler = (radians(31), 0, radians(54))
    sol = ajouter(bpy.data.meshes.new("Sol de repérage"))
    sol.data.from_pydata([(-500,-500,0), (500,-500,0), (500,500,0), (-500,500,0)], [], [(0,1,2,3)])
    neutre = creer(bpy.data.materials.new("Gris"))
    neutre.use_nodes = True
    shader = next(n for n in neutre.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (.42, .53, .59, 1)
    sol.data.materials.append(neutre)
    scene.camera = ajouter(bpy.data.cameras.new("Contrôle"))
    scene.camera.data.type = 'ORTHO'
    return scene, sol, ajouter


def _vue(scene, sol, out, nom, angles, points, taille, hauteur=None, zone=False):
    """Cadrage sur l'étendue projetée en mètres. Taille écran non recadrée."""
    w, h = taille
    rot = _rotation(*angles)
    proj = rot.transposed()
    coords = [proj @ p for p in points]
    bas, haut = (Vector([op(c[k] for c in coords) for k in range(3)]) for op in (min, max))
    ext = haut - bas
    # Blender utilise le plus grand côté du rendu pour ortho_scale.
    largeur = max(ext.x / w, ext.y / h) * max(w, h)
    champ = hauteur if hauteur else max(.1, largeur * 1.14)
    if zone:
        champ = max(1.35, largeur + 1.05)
    cam = scene.camera
    cam.data.ortho_scale = champ
    distance = max(100, ext.z + 20)
    cam.data.clip_end = distance * 3
    cam.rotation_euler = rot.to_euler()
    cam.location = rot @ ((haut + bas) / 2 + Vector((0, 0, distance)))
    sol.hide_render = angles[0] <= 0 or (zone and any(p.z < 0 for p in points))
    scene.render.resolution_x, scene.render.resolution_y = taille
    cible = out / "images" / (nom + ".png")
    scene.render.filepath = str(cible)
    if 'FINISHED' not in bpy.ops.render.render(scene=scene.name, write_still=True) or not cible.is_file():
        raise RuntimeError(f"Rendu absent · {nom}")
    return cible.relative_to(out).as_posix()


def rendre(levels, cfg, issues, out):
    """Sept vues par niveau et un zoom par groupe de positions signalées."""
    out = Path(out)
    (out / "images").mkdir(parents=True, exist_ok=True)
    camera, hauteur = cfg["camera"], float(cfg["camera_height"])
    if not isfinite(hauteur) or hauteur <= 0:
        raise ValueError("Hauteur orthographique positive requise.")
    angles = dict(jeu=camera, avant=(0, 0), arriere=(0, 180), gauche=(0, 90),
                  droite=(0, -90), dessus=(90, 0), echelle=camera)
    if len({a["id"] for a in issues}) != len(issues) or any(a["level"] not in levels for a in issues):
        raise ValueError("Identifiants de zoom dupliqués ou niveau absent.")
    views, zooms = {}, {}
    tmp = []
    def creer(data):
        tmp.append(data)
        return data

    origine = bpy.context.scene
    unite = origine.unit_settings.scale_length
    try:
        # Un décor distinct garantit qu'aucune caméra, lampe ou collection de
        # la copie chargée ne se retrouve cachée, déplacée ni sauvegardée.
        scene, sol, ajouter = _scene(creer)
        for n, objets in sorted(levels.items()):
            graphe = bpy.context.evaluated_depsgraph_get()
            points, faces, actifs = [], [], []
            for source in objets:
                ev = source.evaluated_get(graphe)
                mesh = bpy.data.meshes.new_from_object(ev, depsgraph=graphe)
                matrice = ev.matrix_world.copy()
                for axe in range(3):
                    matrice[axe] *= unite
                mesh.transform(matrice)
                offset = len(points)
                points.extend(v.co.copy() for v in mesh.vertices)
                faces.extend(tuple(offset + i for i in p.vertices) for p in mesh.polygons)
                for j, slot in enumerate(ev.material_slots):
                    if j < len(mesh.materials) and slot.link == 'OBJECT':
                        mesh.materials[j] = slot.material
                actifs.append(ajouter(mesh))
            if not faces:
                raise ValueError(f"Maillage vide au niveau {n}.")
            vues = views[str(n)] = {}
            for cle, cadre in angles.items():
                echelle = cle == 'echelle'
                vues[cle] = _vue(scene, sol, out, f"n{n}-{cle}", cadre, points,
                                 (486, 864) if echelle else (720, 456), hauteur if echelle else None)
            zones = _groupes(a for a in issues if a["level"] == n)
            arbre = BVHTree.FromPolygons(points, faces) if zones else None
            for i, zone in enumerate(zones, 1):
                cadre = _viser(zone, arbre, camera)
                photo = _vue(scene, sol, out, f"n{n}-zone-{i:02}", cadre,
                             [p for _, p in zone], (384, 384), zone=True)
                for identifiant, _ in zone:
                    zooms[identifiant] = photo
            for obj in actifs:
                obj.hide_render = True
    finally:
        if tmp:
            bpy.data.batch_remove(ids=tmp)
    return dict(views=views, zooms=zooms)
