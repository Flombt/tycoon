"""Fait un aller-retour sur disque indépendant et exporte uniquement les enfants de SV_Rider."""
import bpy
import sys
import hashlib
from pathlib import Path
base=Path(__file__).resolve().parent
ver=sys.argv[sys.argv.index('--')+1]
if not ver.isdigit():
    raise ValueError('Numéro de version attendu')
source=base / ('Skieurs-ValDesPins-'+ver+'.blend')
fbx=base / ('SV_Rider-'+ver+'.fbx')
if fbx.exists():
    raise FileExistsError(fbx)
bpy.ops.wm.open_mainfile(filepath=str(source),load_ui=False)
scene=bpy.data.scenes['Atelier des skieurs']
bpy.context.window.scene=scene
root=scene.objects['SV_Rider']
selection=[root]+list(root.children_recursive)
for ob in scene.objects:
    ob.select_set(ob in selection)
bpy.context.view_layer.objects.active=root
assert len([o for o in selection if o.type=='MESH'])==19
assert 'SV_Skier' in bpy.data.objects and 'SV_Skier' not in scene.objects
for ob in selection:
    if ob.type=='MESH':
        assert ob.data.uv_layers.active and len(ob.data.uv_layers.active.data)
        assert not ob.data.validate()
assert 'SoleR' in scene.objects and scene.objects['SoleR'].parent==scene.objects['ShinR']
assert 'HandL' in scene.objects and scene.objects['HandL'].parent==scene.objects['ElbowL']
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={'EMPTY','MESH'},
    axis_forward='-Z',axis_up='Y',use_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',
    mesh_smooth_type='OFF',bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
print('EXPORT RÉOUVERT',len(selection),'objets',fbx.stat().st_size,'octets',hashlib.sha256(fbx.read_bytes()).hexdigest())
