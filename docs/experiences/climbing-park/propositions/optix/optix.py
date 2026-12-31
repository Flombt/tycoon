"""Options transitoires pour le rendu de contrôle, sans toucher aux mesures."""
import bpy

def configurer(scene, *args):
    if scene.name != "Contrôle 3D":
        return
    scene.cycles.device = 'GPU'
    scene.cycles.denoiser = 'OPTIX'

p = bpy.context.preferences.addons["cycles"].preferences
p.compute_device_type = 'OPTIX'
p.refresh_devices()
if not any(d.type == 'OPTIX' for d in p.devices):
    raise RuntimeError("Matériel OptiX requis")
for d in p.devices:
    d.use = d.type == 'OPTIX'
bpy.app.handlers.render_init.append(configurer)
