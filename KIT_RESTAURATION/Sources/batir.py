"""Kit restauration : construit la bibliothèque .blend, les palettes, les FBX et la fiche de données.
blender -b --factory-startup --python-exit-code 3 --python batir.py -- [blend] [fbx] [temoin=DOSSIER]"""
import sys, os, json, math, shutil
ICI = os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python') + 1] if '--python' in sys.argv else __file__))
sys.path.insert(0, ICI)
sys.dont_write_bytecode = True
import bpy
from mathutils import Matrix, Vector as V
from noyau import *
import pieces
from pieces import PIECES
import assemblages as A

RACINE = os.path.dirname(ICI)
TEXTURES = os.path.join(RACINE, 'Textures')
GROUPES = ('Structure', 'Facades', 'Toiture', 'Terrasse', 'Service', 'Mobilier', 'Reperes')
# hors du dossier personnel, dont le nom finirait dans les fichiers exportés
TEMPORAIRE = os.environ.get('KR_TEMP') or os.path.splitdrive(ICI)[0] + os.sep
ECART = 22.0      # distance entre deux assemblages dans le fichier

def collection(nom, parent=None):
    c = bpy.data.collections.new(nom)
    (parent or bpy.context.scene.collection).children.link(c)
    return c

def vide(nom, col, parent=None, taille=.25, forme='PLAIN_AXES'):
    o = bpy.data.objects.new(nom, None)
    o.empty_display_size, o.empty_display_type = taille, forme
    col.objects.link(o)
    o.parent = parent
    return o

def repere(nom, col, parent, p):
    o = vide(nom, col, parent, .22, 'ARROWS')
    o.location, o.rotation_euler = p[:3], (0, 0, -math.radians(p[3]))
    return o

def construire():
    """Remplit la scène. Renvoie les pièces sources et les assemblages."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.name = 'Kit restauration'
    sc.unit_settings.system, sc.unit_settings.length_unit, sc.unit_settings.scale_length = 'METRIC', 'METERS', 1
    ecrire_palettes(TEXTURES)
    [matiere(n, TEXTURES) for n in ('KR_Palette_Refuge', 'KR_Palette_Aqua', 'KR_Verre')]
    sources = {'Commun': collection('KR_SOURCES_COMMUNES'), 'Refuge': collection('KR_HABILLAGE_REFUGE'), 'Aqua': collection('KR_HABILLAGE_AQUA')}
    src, sous, curseur = {}, {}, {}
    y_famille = {'Structure': 0, 'Facades': 0, 'Toitures': -7, 'Terrasse': -14, 'Service': -19, 'Mobilier': -23}
    x_hab = {'Commun': -70, 'Refuge': -70, 'Aqua': -70}
    y_hab = {'Commun': 0, 'Refuge': 34, 'Aqua': 24}
    for nom, p in PIECES.items():
        cle = (p.habillage, p.famille)
        if cle not in sous:
            sous[cle] = collection(f'KR_{p.habillage}_{p.famille}', sources[p.habillage]); curseur[cle] = 0.
        me = maillage(p, TEXTURES)
        o = bpy.data.objects.new('KR_' + nom, me)
        sous[cle].objects.link(o)
        xs = [v.co.x for v in me.vertices]
        l = max(xs) - min(xs)
        dy = 0 if p.habillage != 'Commun' else y_famille[p.famille]
        if p.habillage != 'Commun' and p.famille == 'Service':
            dy = -4
        o.location = (x_hab[p.habillage] + curseur[cle] - min(xs), y_hab[p.habillage] + dy, 0)
        curseur[cle] += l + 1.2
        o['famille'], o['habillage'], o['pivot'], o['compatible'] = p.famille, p.habillage, p.pivot, p.compat
        for r, q in p.raccords.items():
            repere(f'KR_{nom}/{r}', sous[cle], o, q)
        src[nom] = o
    # travée prête à répéter : des liens vers les pièces, aucun maillage de plus
    tr = collection('KR_Travee_4x4', sources['Commun'])
    rt = vide('KR_Travee_4x4', tr, None, .6); rt.location = (-70, 9, 0)
    for i, (n, x, y, yaw) in enumerate((('Dalle_4x4', 0, 0, 0), ('Poteau', -2, -2, 0), ('Poutre_4', 0, -2, 0), ('Poutre_4', -2, 0, 90))):
        copie(src, n, tr, rt, (x, y, 0), yaw, f'KR_Travee_4x4/{n}_{i}', 'Refuge')
    for nom, liste in (('KR_Travee_Fin_Droite', (('Poteau', 2, -2, 0), ('Poutre_4', 2, 0, 90))), ('KR_Travee_Fin_Arriere', (('Poteau', -2, 2, 0), ('Poutre_4', 0, 2, 0))), ('KR_Travee_Fin_Angle', (('Poteau', 2, 2, 0),))):
        c = collection(nom, sources['Commun']); r = vide(nom, c, None, .6)
        r.location = (-70 + 7 * (1 + ('Droite', 'Arriere', 'Angle').index(nom.split('_')[-1])), 9, 0)
        for i, (n, x, y, yaw) in enumerate(liste):
            copie(src, n, c, r, (x, y, 0), yaw, f'{nom}/{n}_{i}', 'Refuge')
    travees = {c.name: c for c in sources['Commun'].children if c.name.startswith('KR_Travee')}
    asm = {}
    parent = collection('KR_ASSEMBLAGES')
    for h, hab in enumerate(HABILLAGES):
        for b, bat in enumerate(A.BATIMENTS):
            asm[bat, hab] = assembler(src, A.plan(bat, hab), parent, (b * ECART, -h * ECART * 1.2, 0))
    essais = collection('KR_ESSAIS_RACCORDS')
    for i, (n, hab) in enumerate(A.ESSAIS):
        assembler(src, A.essai(n, hab), essais, (i * ECART, -2.4 * ECART, 0))
    return src, travees, asm

def copie(src, nom, col, parent, pos, yaw, titre, hab):
    s = src[nom]
    o = bpy.data.objects.new(titre, s.data)
    col.objects.link(o)
    o.parent = parent
    o.location, o.rotation_euler = pos, (0, 0, math.radians(yaw))
    # même maillage, palette portée par l'objet
    for sl in o.material_slots:
        if sl.material.name.startswith('KR_Palette_') and sl.material.name != 'KR_Palette_' + hab:
            sl.link = 'OBJECT'; sl.material = bpy.data.materials['KR_Palette_' + hab]
    return o

def assembler(src, plan, parent, pos):
    nom = f'KR_{plan.nom}_{plan.hab}'
    col = collection(nom, parent)
    r = vide(nom, col, None, 1.)
    r.location = pos
    G = {g: vide(f'{nom}/{g}', col, r, .4) for g in GROUPES}
    n = {}
    for piece_, p, yaw, g in plan.poses:
        n[piece_] = n.get(piece_, 0) + 1
        copie(src, piece_, col, G[g], p, yaw, f'{nom}/{piece_}_{n[piece_]:02d}', plan.hab)
    for t, p in plan.reperes.items():
        repere(f'{nom}/{t}', col, G['Reperes'], p)
    r['assises'], r['files'] = len(plan.assises), len(plan.files)
    return dict(col=col, racine=r, plan=plan)

# ------------------------------------------------------------------ export
# Axes natifs de Blender : Unity fait seul la conversion avec « Bake Axis Conversion ». Réglage retenu après l'import témoin,
# les autres combinaisons tournent les groupes ou l'ensemble d'un demi-tour.
FBX = dict(use_selection=True, object_types={'MESH', 'EMPTY'}, axis_forward='Y', axis_up='Z', use_space_transform=True,
           bake_space_transform=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE',
           use_mesh_modifiers=False, bake_anim=False, add_leaf_bones=False, path_mode='STRIP')

def exporter(objets, racine, fichier, **options):
    """Exporte à l'origine, avec des noms courts, puis remet la scène en état."""
    os.makedirs(os.path.dirname(fichier), exist_ok=True)
    noms, m = [(o, o.name) for o in objets], racine.location.copy()
    racine.location = (0, 0, 0)
    for o, n in noms:
        o.name = n.split('/')[-1]
    assert all(o.name == n.split('/')[-1] for o, n in noms), 'nom déjà pris'
    # l'exportateur duplique un maillage dont la palette est portée par l'objet : elle passe sur le maillage le temps de l'export
    portees = [(o, i, sl.material, o.data.materials[i]) for o in objets for i, sl in enumerate(o.material_slots) if sl.link == 'OBJECT']
    for o, i, porte, _ in portees:
        o.material_slots[i].link = 'DATA'
    for o, i, porte, _ in portees:
        o.data.materials[i] = porte
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    for o in objets:
        o.select_set(True)
    bpy.context.view_layer.objects.active = racine
    bpy.ops.export_scene.fbx(filepath=fichier, **{**FBX, **options})
    for o, i, porte, propre in portees:
        if propre != porte: o.data.materials[i] = propre
    for o, i, porte, _ in portees:
        o.material_slots[i].link = 'OBJECT'; o.material_slots[i].material = porte
    racine.location = m
    for o, n in noms:
        o.name = n

def attendu(objets, racine):
    """Ce que Unity doit retrouver : boîtes, positions, caps, matières. Mêmes noms courts que dans le FBX.
    Conversion : Unity (x, y, z) = Blender (x, z, y)."""
    base, L = racine.matrix_world.inverted(), {}
    for o in objets:
        m = base @ o.matrix_world; n = o.name.split('/')[-1]; t = m.translation
        d = dict(p=[t.x, t.z, t.y], cap=-math.degrees(m.to_euler().z) % 360)
        if o.type == 'MESH':
            P = [m @ v.co for v in o.data.vertices]
            d.update(min=[min(p[i] for p in P) for i in (0, 2, 1)], max=[max(p[i] for p in P) for i in (0, 2, 1)],
                     matieres=[s.material.name for s in o.material_slots], triangles=sum(len(p.vertices) - 2 for p in o.data.polygons), maillage=o.data.name)
        L[n] = {k: [round(q, 4) for q in v] if isinstance(v, list) and isinstance(v[0], float) else round(v, 3) if isinstance(v, float) else v for k, v in d.items()}
    return L

def exporter_tout(src, travees, asm, dossier):
    for nom, o in src.items():
        exporter([o, *o.children], o, os.path.join(dossier, 'Modules', PIECES[nom].habillage, f'KR_{nom}.fbx'))
    for nom, c in travees.items():
        r = next(o for o in c.objects if o.type == 'EMPTY' and not o.parent)
        exporter(list(c.objects), r, os.path.join(dossier, 'Modules', 'Commun', nom + '.fbx'))
    for (b, h), a in asm.items():
        exporter(list(a['col'].objects), a['racine'], os.path.join(dossier, 'Assemblages', f'KR_{b}_{h}.fbx'))

if __name__ == '__main__':
    ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    bpy.ops.preferences.addon_enable(module='io_scene_fbx')
    src, travees, asm = construire()
    tri = lambda me: sum(len(p.vertices) - 2 for p in me.polygons)
    print('PIECES', len(src), 'max', sorted(((tri(o.data), n) for n, o in src.items()), reverse=True)[:8])
    for (b, h), a in asm.items():
        os_ = [o for o in a['col'].objects if o.type == 'MESH']
        print('ASSEMBLAGE', b, h, 'objets', len(os_), 'maillages', len({o.data for o in os_}), 'triangles', sum(tri(o.data) for o in os_), 'assises', len(a['plan'].assises))
    # Blender inscrit les chemins de travail dans le .blend et les FBX : on écrit dans un dossier neutre, puis on copie.
    neutre = os.path.join(TEMPORAIRE, 'kit-restauration')
    if 'blend' in ARG or 'fbx' in ARG:
        os.makedirs(neutre)            # refuse d'écrire dans un dossier existant
    if 'blend' in ARG:
        for o in src.values():
            o.asset_mark()
            o.asset_data.description = f"{o['famille']} · pivot {o['pivot']} · {o['compatible']}"
            o.asset_data.tags.new(o['famille']); o.asset_data.tags.new(o['habillage'])
        # Les palettes sont embarquées, avec un chemin relatif vers Textures.
        for im in bpy.data.images:
            if im.filepath:
                nom = os.path.basename(im.filepath); im.pack(); im.filepath = im.filepath_raw = '//Textures/' + nom
                for q in im.packed_files: q.filepath = '//Textures/' + nom
        for ecran in bpy.data.screens:     # l'explorateur de fichiers de l'interface retient le dossier Documents
            for espace in (e for zone in ecran.areas for e in zone.spaces if e.type == 'FILE_BROWSER' and e.params):
                espace.params.directory = b'/' * 200; espace.params.directory = b'//'
        for essai_ in (False, True):       # version lisible pour la recherche de chemins, puis version livrée
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(neutre, 'KR_Bibliotheque_Restauration.blend'), compress=essai_, relative_remap=False)
            if not essai_:
                brut = open(bpy.data.filepath, 'rb').read().lower()
                for mot in {os.environ.get('USERNAME', '').lower(), 'one' + 'drive'} - {''}:
                    n = brut.count(mot.encode())
                    print('CHEMINS', n)
                    if n: i = brut.index(mot.encode()); print(brut[max(0, i - 60):i + 60])
        shutil.copy2(bpy.data.filepath, os.path.join(RACINE, 'KR_Bibliotheque_Restauration.blend'))
    temoin = next((a.split('=', 1)[1] for a in ARG if a.startswith('temoin=')), None)
    bpy.context.view_layer.update()
    lots = {f'KR_{n}': ([o, *o.children], o) for n, o in src.items()}
    lots.update({n: (list(c.objects), next(o for o in c.objects if o.type == 'EMPTY' and not o.parent)) for n, c in travees.items()})
    lots.update({f'KR_{b}_{h}': (list(a['col'].objects), a['racine']) for (b, h), a in asm.items()})
    if temoin or 'fbx' in ARG:
        cible = temoin or os.path.join(ICI, 'controle')
        os.makedirs(cible, exist_ok=True)
        json.dump({'fbx': [dict(nom=n, noeuds=[dict(nom=k, **v) for k, v in attendu(*l).items()]) for n, l in lots.items()]}, open(os.path.join(cible, 'attendu.json'), 'w', encoding='utf8'), ensure_ascii=False, separators=(',', ':'))
    if temoin:      # un assemblage et trois pièces asymétriques, avant l'export complet
        for n in ('KR_Kiosque_Refuge', 'KR_Facade_Porte_Service_Refuge_4', 'KR_Angle_Rive_2P_D', 'KR_Comptoir_Angle'):
            exporter(*lots[n], os.path.join(temoin, n + '.fbx'))
    if 'fbx' in ARG:
        exporter_tout(src, travees, asm, os.path.join(neutre, 'FBX'))
        shutil.copytree(os.path.join(neutre, 'FBX'), os.path.join(RACINE, 'FBX'), dirs_exist_ok=True)
    if os.path.isdir(neutre):
        shutil.rmtree(neutre)
