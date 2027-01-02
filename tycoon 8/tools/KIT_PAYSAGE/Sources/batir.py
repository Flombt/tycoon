"""Construit la bibliothèque : fichier Blender éditable, un FBX par modèle (deux niveaux de détail) et bibliotheque.json.

blender -b --factory-startup --python-exit-code 3 --python batir.py -- [blend] [fbx]
Les retouches faites à la main dans le .blend se réexportent avec exporter.py, sans relancer ce script."""
import json
import math
import os
from pathlib import Path
import shutil
import sys
import tempfile

import bpy
from mathutils import Vector

ICI = Path(__file__).resolve().parent
KIT = ICI.parent
sys.path.insert(0, str(ICI))
sys.dont_write_bytecode = True
from essences import MODELES          # noqa: E402
from formes import ROLES, TONS, Forme  # noqa: E402

TEINTES = dict(feuillage="#4FA06B", feuillage2="#3E8A63", feuillage3="#8FB08A", palme="#4FAE62", plumet="#F0A9B8", tronc="#A9785A", tronc_clair="#EFE6D8",
               marque="#6B4B3E", roche="#D9B9A2", cassure="#EFD6C0", mousse="#93B07A", herbe="#C9BE7E", couvre_sol="#D9798A", fleur="#F2668B", succulente="#6FB7A4", bois_mort="#C7A583")


def tons(hexa):
    r, v, b = (int(hexa[i:i + 2], 16) / 255 for i in (1, 3, 5))
    return [tuple(max(0, min(1, c * k + d)) for c, d in zip((r, v, b), (0, 0, dec))) for k, dec in ((.56, .035), (.80, .015), (1, 0), (1.20, -.02))]


LIGNES = 32          # comme LandscapePalette.Rows dans Unity


def degrade(quatre, v):
    """couleur à la hauteur v (0 à 1) : les quatre tons sont à 1/8, 3/8, 5/8 et 7/8, le reste s'interpole"""
    q = max(-.5, min(3.5, v * 4 - .5))
    k = max(0, min(2, int(math.floor(q))))
    return [max(0, min(1, a + (b - a) * (q - k))) for a, b in zip(quatre[k], quatre[k + 1])]


def palette(teintes=None):
    """image 64 × 32 : une colonne par rôle, un dégradé continu du sombre au clair"""
    im = bpy.data.images.new("KP_Palette", 64, LIGNES)
    px = [0.] * (64 * LIGNES * 4)
    for c, role in enumerate(ROLES):
        quatre = tons((teintes or TEINTES)[role])
        for y in range(LIGNES):
            rvb = degrade(quatre, (y + .5) / LIGNES)
            for x in range(4):
                i = (y * 64 + c * 4 + x) * 4
                px[i:i + 4] = (*rvb, 1)
    im.pixels = px
    im.pack()
    m = bpy.data.materials.new("KP_Palette")
    m.use_nodes = True
    n = m.node_tree.nodes
    bsdf = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    tex = n.new("ShaderNodeTexImage")
    tex.image, tex.interpolation = im, "Closest"
    m.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = .9
    return m, im


def maillage(nom, f, mat):
    me = bpy.data.meshes.new(nom)
    me.from_pydata(f.points, [], f.faces)
    uv = me.uv_layers.new(name="Palette")
    for p, (role, ton) in zip(me.polygons, f.styles):
        p.use_smooth = False
        for j, k in enumerate(p.loop_indices):
            uv.data[k].uv = ((role + .5) / len(ROLES), ((ton[j] if isinstance(ton, list) else ton) + .5) / TONS)
    me.materials.append(mat)
    me.validate()
    me.update()
    return me


def mesures(me, strate):
    P = [v.co for v in me.vertices]
    haut = max(p.z for p in P)
    pied = [math.hypot(p.x, p.y) for p in P if p.z < (.35 if strate == "arbre" else .3)]
    return dict(hauteur=round(haut, 3), rayon=round(max(math.hypot(p.x, p.y) for p in P), 3), pied=round(max(pied, default=.1), 3), ancrage=round(min(p.z for p in P), 3),
                triangles=sum(len(p.vertices) - 2 for p in me.polygons))


def exporter(ident, objets, ou):
    """le FBX passe par un dossier neutre : Blender y inscrit son chemin"""
    bpy.ops.object.select_all(action="DESELECT")
    places = [o.location.copy() for o in objets]
    for o in objets:
        o.location = (0, 0, 0)
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.update()
    neutre = Path(tempfile.gettempdir()).anchor + "KP_Export"
    os.makedirs(neutre, exist_ok=True)
    p = os.path.join(neutre, ident + ".fbx")
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={"MESH"}, axis_forward="Y", axis_up="Z", bake_space_transform=False, apply_scale_options="FBX_SCALE_UNITS",
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, path_mode="STRIP", embed_textures=False)
    shutil.move(p, Path(ou) / (ident + ".fbx"))
    for o, q in zip(objets, places):
        o.location = q


def enregistrer():
    """le .blend retient le dossier ouvert dans l'explorateur de fichiers : le neutraliser avant de partager"""
    for ecran in bpy.data.screens:
        for zone in ecran.areas:
            for espace in zone.spaces:
                if espace.type == "FILE_BROWSER" and espace.params:
                    espace.params.directory = b"/" * 900      # efface aussi la fin de l'ancien chemin
                    espace.params.directory = b"//"
    neutre = os.path.join(Path(tempfile.gettempdir()).anchor + "KP_Export", "KP_Bibliotheque_Paysage.blend")
    os.makedirs(os.path.dirname(neutre), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=neutre, compress=False)      # lisible, pour chercher le nom du poste
    brut = Path(neutre).read_bytes().lower()
    if Path.home().name.lower().encode() in brut or b":\\users\\" in brut:
        raise SystemExit("Le .blend contient un chemin personnel, rien n'a été enregistré")
    bpy.ops.wm.save_as_mainfile(filepath=neutre, compress=True)
    shutil.move(neutre, KIT / "KP_Bibliotheque_Paysage.blend")


def construire():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat, im = palette()
    fiche, objets = {}, {}
    familles = {}
    for ident, (famille, strate, graine, fonction) in MODELES.items():
        col = bpy.data.collections.get(famille)
        if not col:
            col = bpy.data.collections.new(famille)
            bpy.context.scene.collection.children.link(col)
        k = familles.setdefault(famille, [len(familles), 0])
        paire = []
        for loin in (False, True):
            f = Forme(graine, loin)
            fonction(f)
            f.finir()
            nom = f"{ident}_LOD{int(loin)}"
            o = bpy.data.objects.new(nom, maillage(nom, f, mat))
            o.location = (k[1] * 8, -k[0] * 9 - 300 * loin, 0)
            col.objects.link(o)
            paire.append(o)
        k[1] += 1
        objets[ident] = paire
        q, loin = mesures(paire[0].data, strate), mesures(paire[1].data, strate)
        fiche[ident] = dict(famille=famille, strate=strate, **q, triangles_loin=loin["triangles"])
    return fiche, objets


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["blend", "fbx"]
    fiche, objets = construire()
    for i, q in fiche.items():
        print(f"{i:16} {q['strate']:8} h {q['hauteur']:5.2f}  r {q['rayon']:4.2f}  pied {q['pied']:4.2f}  sol {q['ancrage']:5.2f}  {q['triangles']:4} / {q['triangles_loin']:3}")
    (KIT / "bibliotheque.json").write_text(json.dumps(dict(schema=1, roles=list(ROLES), tons=TONS, modeles=[dict(id=i, **q) for i, q in fiche.items()]), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    if "fbx" in args:
        for i, paire in objets.items():
            exporter(i, paire, KIT / "Modeles")
    if "blend" in args:
        enregistrer()
    print("KIT PRET", len(fiche))
