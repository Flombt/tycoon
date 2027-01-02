"""Reconstruit la piste B avec Blender, puis rend le fauteuil sur fond transparent."""
import math
import re
import sys
from pathlib import Path

import bpy
from mathutils import Vector


destination = Path(sys.argv[sys.argv.index("--") + 1])
destination.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def linear(channel):
    channel /= 255
    return channel / 12.92 if channel < 0.04045 else ((channel + 0.055) / 1.055) ** 2.4


def material(name, color, roughness, metallic=0):
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    rgb = tuple(linear(int(color[index:index + 2], 16)) for index in (0, 2, 4))
    shader.inputs["Base Color"].default_value = (*rgb, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    result.diffuse_color = (*rgb, 1)
    return result


lacquer = material("Laque orange", "F87342", 0.32, 0.12)
padding = material("Assise bleu encre", "17354A", 0.49)
metal = material("Armature bleu glacier", "51778F", 0.36, 0.24)
rail = material("Barre neige", "F1F7FA", 0.36, 0.12)


def block(name, position, dimensions, radius, surface, tilt=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler.x = math.radians(tilt)
    bevel = obj.modifiers.new("Rayon du panneau", "BEVEL")
    bevel.width = radius
    bevel.segments = 5
    obj.modifiers.new("Normales pondérées", "WEIGHTED_NORMAL")
    for face in obj.data.polygons:
        face.use_smooth = True
    obj.data.materials.append(surface)
    return obj


def tube(name, points, radius, surface):
    data = bpy.data.curves.new(name, "CURVE")
    data.dimensions = "3D"
    data.bevel_depth = radius
    data.bevel_resolution = 5
    spline = data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for point, coordinates in zip(spline.bezier_points, points):
        point.co = coordinates
        point.handle_left_type = point.handle_right_type = "AUTO"
    data.use_fill_caps = True
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    data.materials.append(surface)


block("Bord d’assise", (0, 0, 0.55), (3.15, 1.05, 0.36), 0.16, lacquer)
for index, x in enumerate((-0.98, 0, 0.98), 1):
    block(f"Assise {index}", (x, -0.07, 0.78), (0.90, 0.81, 0.24), 0.10, padding)
    block(f"Dossier {index}", (x, 0.44, 1.16), (0.90, 0.27, 0.90), 0.12, padding, -8)
tube("Arche porteuse", [
    (-1.42, 0.26, 0.57), (-1.53, 0.41, 1.48), (-1.36, 0.52, 1.98),
    (-0.92, 0.52, 2.03), (0, 0.52, 2.03), (0.92, 0.52, 2.03),
    (1.36, 0.52, 1.98), (1.53, 0.41, 1.48),
    (1.42, 0.26, 0.57),
], 0.105, lacquer)
tube("Garde-corps", [
    (-1.46, 0.31, 1.27), (-1.39, -0.48, 1.21), (-1.04, -0.61, 1.20),
    (0, -0.61, 1.20), (1.04, -0.61, 1.20), (1.39, -0.48, 1.21), (1.46, 0.31, 1.27),
], 0.089, rail)
tube("Suspente", [(0, 0.52, 2.05), (0.02, 0.57, 2.30),
                  (0.19, 0.59, 2.58), (0.19, 0.59, 2.94)], 0.115, metal)
block("Pince", (0.19, 0.59, 2.98), (0.55, 0.28, 0.28), 0.10, lacquer)
tube("Segment de câble", [(-1.32, 0.60, 2.88), (0.19, 0.60, 2.98),
                          (1.52, 0.60, 3.08)], 0.085, metal)


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def area(name, position, power, size, color):
    data = bpy.data.lights.new(name, "AREA")
    data.energy, data.shape, data.size, data.color = power, "DISK", size, color
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = position
    aim(obj, (0, 0, 1.5))


area("Clé diffuse chaude", (-4, -4.5, 6), 520, 4, (1, 0.91, 0.80))
area("Rebond froid", (4, -2, 2.5), 260, 3, (0.76, 0.88, 1))
area("Liseré sur la laque", (1.5, 3, 5), 370, 3, (1, 0.96, 0.90))
world = bpy.data.worlds.new("Ciel diffus")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.34, 0.41, 0.55, 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35
scene.world = world

camera_data = bpy.data.cameras.new("Orthographique")
camera_data.type = "ORTHO"
camera_data.ortho_scale = 4.55
camera = bpy.data.objects.new("Icône • trois quarts", camera_data)
scene.collection.objects.link(camera)
camera.location = (-3.4, -9.0, 4.7)
aim(camera, (0.02, 0.17, 1.70))
scene.camera = camera
scene.render.engine = "CYCLES"
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.render.resolution_x = scene.render.resolution_y = 1024
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "AgX"
scene.render.filepath = "//fauteuil.png"
project = destination / "Fauteuil.blend"
bpy.ops.wm.save_as_mainfile(filepath=str(project), compress=False)
# Blender mémorise le dossier Documents dans les espaces de navigation.
# Ce projet procédural peut garder un dossier relatif sans aucune référence externe.
payload = project.read_bytes()
personal_browser_folder = re.compile(
    rb"[A-Za-z]:[\\/]Users[\\/][^\\/\x00]+[\\/](?:OneDrive[\\/])?Documents[\\/]?(?=\x00)",
    re.IGNORECASE,
)
portable = personal_browser_folder.sub(lambda match: b"//".ljust(len(match[0]), b"\0"), payload)
if portable != payload:
    project.write_bytes(portable)
bpy.ops.render.render(write_still=True)
