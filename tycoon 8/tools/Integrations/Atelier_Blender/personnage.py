"""Crée une base de personnage éditable avec le rig jeu de MPFB2."""

from pathlib import Path
import sys

import bpy
from bl_ext.user_default.mpfb.services.humanservice import HumanService


destination = Path(sys.argv[sys.argv.index("--") + 1])
if destination.exists():
    raise FileExistsError(destination)

# Le processus est réservé à la création d'une source neuve, sans scène d'entrée.
for objet in list(bpy.data.objects):
    bpy.data.objects.remove(objet, do_unlink=True)

bpy.context.scene.unit_settings.system = "METRIC"
corps = HumanService.create_human(feet_on_ground=True)
rig = HumanService.add_builtin_rig(corps, "game_engine")
if not rig or not any(mod.type == "ARMATURE" and mod.object == rig for mod in corps.modifiers):
    raise RuntimeError("Le corps n’est pas lié à l’armature de jeu.")

corps.name = "Visiteur · Corps"
rig.name = "Visiteur · Armature"
bpy.ops.wm.save_as_mainfile(filepath=str(destination), compress=True)
print(f"Personnage MPFB2 · {len(rig.data.bones)} os · {destination}")
