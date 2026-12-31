"""Prépare une pièce rigide ND et une texture de bois pour Unity.

À lancer avec Blender en arrière-plan, dans le profil Tycoon qui contient ND et
Ucupaint. Les deux statuts sont écrits dans outils.json pour ne pas masquer un
échec d'initialisation.
"""
import json
import math
from array import array
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[1]
ATELIER = ROOT / "Atelier"
TEXTURES = ROOT / "Assets" / "Jeu" / "Textures"
TEXTURES.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, .45))
obj = bpy.context.object
obj.name = "Poutre_canopie_ND"
obj.dimensions = (2.4, .7, .5)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

statuts = {"nd": "non exécuté", "ucupaint": "non exécuté"}
try:
    bpy.ops.preferences.addon_enable(module="bl_ext.user_default.nd")
    from bl_ext.user_default.nd.lib.modifiers import new_modifier
    bevel = new_modifier(obj, "Bevel — ND EB", "BEVEL")
    bevel.offset_type = "WIDTH"
    bevel.limit_method = "ANGLE"
    bevel.width = .08
    bevel.segments = 3
    statuts["nd"] = "modificateur ND non destructif créé"
except Exception as exc:
    bevel = obj.modifiers.new("Chanfrein modifiable", "BEVEL")
    bevel.width = .08
    bevel.segments = 3
    statuts["nd"] = f"repli natif : {exc}"

mat = bpy.data.materials.new("Bois_canopie_Unity")
mat.use_nodes = True
obj.data.materials.append(mat)
try:
    bpy.ops.preferences.addon_enable(module="bl_ext.user_default.ucupaint")
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.wm.y_quick_ypaint_node_setup()
    bpy.ops.wm.y_new_layer(name="Bois_canopie", type="IMAGE", width=512, height=512)
    statuts["ucupaint"] = "groupe et couche image initialisés"
except Exception as exc:
    statuts["ucupaint"] = f"repli texture image : {exc}"

# Une carte PNG simple, packagée dans la source et réutilisable dans Unity.
size = 512
pixels = array("f")
for y in range(size):
    for x in range(size):
        grain = .5 + .5 * math.sin(x * .11 + math.sin(y * .027) * 2.2)
        vein = .82 + .18 * math.sin(y * .19 + grain * 3)
        pixels.extend((.42 * vein, .25 * vein, .11 * vein, 1.0))
image = bpy.data.images.new("Canopie_bois_Unity", width=size, height=size)
image.pixels.foreach_set(pixels)
image.filepath_raw = str(TEXTURES / "canopie_bois.png")
image.file_format = "PNG"
image.save()
image.pack()

# Le nœud image reste accessible même si Ucupaint a initialisé son propre graphe.
nodes = mat.node_tree.nodes
tex = nodes.new("ShaderNodeTexImage")
tex.name = "Canopie_bois_Unity"
tex.image = image
bsdf = next((n for n in nodes if n.type == "BSDF_PRINCIPLED"), None)
if bsdf:
    mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])

bpy.ops.wm.save_as_mainfile(filepath=str(ATELIER / "piece-rigide-source.blend"), compress=True)
(ATELIER / "outils.json").write_text(json.dumps(statuts, ensure_ascii=False, indent=2), encoding="utf-8")
print("ATELIER", json.dumps(statuts, ensure_ascii=False))
