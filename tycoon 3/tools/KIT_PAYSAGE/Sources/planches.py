"""Planches de contrôle, même angle que la caméra du jeu (46°) : blender -b KP_Bibliotheque_Paysage.blend --python planches.py -- DOSSIER [LOD] [rasant]"""
import math
import sys

import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
ou, lod, rasant = args[0], args[1] if len(args) > 1 else "0", "rasant" in args
S = bpy.context.scene
objets = [o for o in S.objects if o.type == "MESH" and o.name.endswith("_LOD" + lod)]
for o in S.objects:
    o.hide_render = o not in objets
grands = [o for o in objets if o.dimensions.z > 2.1]
petits = [o for o in objets if o not in grands]
S.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [i.identifier for i in S.render.bl_rna.properties["engine"].enum_items] else S.render.engine
S.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("W"); S.world = w; w.use_nodes = True
next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.60, .72, .82, 1)
next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[1].default_value = .75
sol = bpy.data.materials.new("sol"); sol.use_nodes = True
next(n for n in sol.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.25, .50, .27, 1)
bpy.ops.mesh.primitive_plane_add(size=900); bpy.context.object.data.materials.append(sol)
l = bpy.data.lights.new("s", "SUN"); l.energy = 3.4; l.angle = .05; o = bpy.data.objects.new("s", l); S.collection.objects.link(o); o.rotation_euler = (math.radians(41), 0, math.radians(-35))
cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; c = bpy.data.objects.new("c", cam); S.collection.objects.link(c); S.camera = c
pente = math.radians(80 if rasant else 44)
for nom, L, cols, pas, prof in (("arbres", grands, 6, 6.4, 9.0), ("petits", petits, 5, 4.4, 4.2)):
    for x in objets:
        x.hide_render = x not in L
    for i, x in enumerate(L):
        x.location = ((i % cols) * pas, -(i // cols) * prof, 0)
    lignes = math.ceil(len(L) / cols)
    cible = Vector(((cols - 1) * pas / 2, -(lignes - 1) * prof / 2, 1.5))
    c.rotation_euler = (pente, 0, 0)
    c.location = cible + Vector((0, -math.sin(pente), math.cos(pente))) * 200
    cam.clip_end = 600
    large, haut = cols * pas + 1, lignes * prof * math.cos(pente) + 7
    cam.ortho_scale = max(large, haut)
    S.render.resolution_x, S.render.resolution_y = 1500, int(1500 * haut / large)
    S.render.filepath = f"{ou}/{nom}{'-rasant' if rasant else ''}-{lod}.png"
    bpy.ops.render.render(write_still=True)
