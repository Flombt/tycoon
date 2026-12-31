"""Kit billetterie : construit la bibliothèque .blend, les palettes, les FBX et les valeurs attendues dans Unity.
blender -b --factory-startup --python-exit-code 3 --python batir.py -- [blend] [fbx] [brouillon=FICHIER.blend]
Les pièces reprises et les réglages d'export viennent de KIT_RESTAURATION, à garder à côté de ce dossier."""
import sys, os, json, math, shutil
sys.path.insert(0, os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python') + 1])))
sys.dont_write_bytecode = True
import bpy
from socle import RACINE, KR, REPRISES, PIECES, complet, kr, noyau
import pieces_billetterie as PB, plans as A
K = kr('batir')          # exporter, attendu, collection, vide, repere : mêmes réglages FBX que le kit restauration

TEXTURES = os.path.join(RACINE, 'Textures')
FICHIER = 'KB_Bibliotheque_Billetterie.blend'
GROUPES = ('Parvis', 'Structure', 'Portiques', 'Guichets', 'Auvents', 'Toiture', 'Barrieres', 'Enseignes', 'Decor', 'Reperes')
FAMILLES = ('Parvis', 'Structure', 'Portiques', 'Guichets', 'Auvents', 'Toits', 'Barrieres', 'Enseignes', 'Reprises')
ECART = 26.0

def copie(src, nom, col, parent, pos, yaw, titre):
    o = bpy.data.objects.new(titre, src[nom].data); col.objects.link(o); o.parent = parent
    o.location, o.rotation_euler = pos, (0, 0, math.radians(yaw)); return o

def assembler(src, plan, parent, pos):
    nom = 'KB_' + plan.nom; col = K.collection(nom, parent); r = K.vide(nom, col, None, 1.); r.location = pos
    G = {g: K.vide(f'{nom}/{g}', col, r, .4) for g in GROUPES if g == 'Reperes' or any(q[3] == g for q in plan.poses)}; n = {}
    for piece, p, yaw, g in plan.poses:
        n[piece] = n.get(piece, 0) + 1; copie(src, piece, col, G[g], p, yaw, f'{nom}/{complet(piece)}_{n[piece]:02d}')
    for t, p in plan.reperes.items(): K.repere(f'{nom}/{t}', col, G['Reperes'], p)
    if plan.files: r['guichets'], r['places_de_file'] = len(plan.files), sum(map(len, plan.files.values()))
    return dict(col=col, racine=r, plan=plan)

def construire():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.name = 'Kit billetterie'
    sc.unit_settings.system, sc.unit_settings.length_unit, sc.unit_settings.scale_length = 'METRIC', 'METERS', 1
    noyau.ecrire_palettes(TEXTURES); [noyau.matiere(n, TEXTURES) for n in ('KR_Palette_Refuge', 'KR_Palette_Aqua', 'KR_Verre')]
    bpy.data.materials['KR_Palette_Aqua'].use_fake_user = True      # aucune pièce ne la porte : sans cela, Blender ne l'enregistre pas
    sources, src = K.collection('KB_PIECES_SOURCES'), {}
    for i, f in enumerate(FAMILLES):
        col, x = K.collection('KB_' + f, sources), 0.
        for nom in (REPRISES if f == 'Reprises' else [n for n in PB.MIENNES if PIECES[n].famille == f]):
            p = PIECES[nom]; me = noyau.maillage(p, TEXTURES); me.name = complet(nom)
            o = bpy.data.objects.new(complet(nom), me); col.objects.link(o); xs = [v.co.x for v in me.vertices]
            o.location = (-60 + x - min(xs), 12 - 7 * i, 0); x += max(xs) - min(xs) + 1.2
            o['famille'], o['pivot'], o['compatible'] = f, p.pivot, p.compat
            for r, q in p.raccords.items(): K.repere(f'{complet(nom)}/{r}', col, o, q)
            src[nom] = o
    asm, mod = {}, {}
    c = K.collection('KB_BATIMENTS'); [asm.__setitem__(b, assembler(src, A.plan(b), c, (i * ECART, 0, 0))) for i, b in enumerate(A.BATIMENTS)]
    c = K.collection('KB_MODULES_COMPOSES'); [mod.__setitem__(n, assembler(src, p, c, (i * 8, -22, 0))) for i, (n, p) in enumerate(A.modules().items())]
    c = K.collection('KB_ESSAIS'); [assembler(src, p, c, (i * 18, -34, 0)) for i, p in enumerate(A.essais().values())]
    return src, asm, mod

if __name__ == '__main__':
    ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    bpy.ops.preferences.addon_enable(module='io_scene_fbx')
    src, asm, mod = construire(); bpy.context.view_layer.update()
    tri = lambda me: sum(len(p.vertices) - 2 for p in me.polygons)
    print('PIECES', len(src), 'dont reprises', len(REPRISES), 'max', sorted(((tri(o.data), n) for n, o in src.items()), reverse=True)[:6])
    for b, a in asm.items():
        L = [o for o in a['col'].objects if o.type == 'MESH']; print('BATIMENT', b, 'objets', len(L), 'maillages', len({o.data for o in L}), 'triangles', sum(tri(o.data) for o in L), 'places', a['racine']['places_de_file'])
    b = next((a.split('=', 1)[1] for a in ARG if a.startswith('brouillon=')), None)
    if b: bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(b))
    # Blender inscrit les chemins de travail dans le .blend et les FBX : on écrit dans un dossier neutre, puis on copie.
    neutre = os.path.join(os.environ.get('KB_TEMP') or os.path.splitdrive(RACINE)[0] + os.sep, 'kit-billetterie')
    if 'blend' in ARG or 'fbx' in ARG: os.makedirs(neutre)      # refuse un dossier existant
    if 'blend' in ARG:
        for n, o in src.items():
            o.asset_mark(); o.asset_data.description = f"{o['famille']} · pivot {o['pivot']} · {o['compatible']}"; o.asset_data.tags.new(o['famille'])
        for im in bpy.data.images:
            if im.filepath:
                n = os.path.basename(im.filepath); im.pack(); im.filepath = im.filepath_raw = '//Textures/' + n
                for q in im.packed_files: q.filepath = '//Textures/' + n
        for z in (z for e in bpy.data.screens for a in e.areas for z in a.spaces if z.type == 'FILE_BROWSER' and z.params):
            z.params.directory = b'/' * 200; z.params.directory = b'//'
        for serre in (False, True):        # version lisible pour la recherche de chemins, puis version livrée
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(neutre, FICHIER), compress=serre, relative_remap=False)
            if not serre:
                brut = open(bpy.data.filepath, 'rb').read().lower()
                for mot in {os.environ.get('USERNAME', '').lower(), 'one' + 'drive'} - {''}: print('CHEMINS PERSONNELS', brut.count(mot.encode()))
        shutil.copy2(bpy.data.filepath, os.path.join(RACINE, FICHIER))
    if 'fbx' in ARG:
        lots = {o.name: ([o, *o.children], o, 'Modules/' + o['famille']) for o in src.values()}
        lots.update({a['racine'].name: (list(a['col'].objects), a['racine'], d) for t, d in ((mod, 'Modules/Composes'), (asm, 'Batiments')) for a in t.values()})
        os.makedirs(os.path.join(RACINE, 'Sources', 'controle'), exist_ok=True)
        json.dump({'fbx': [dict(nom=n, noeuds=[dict(nom=k, **v) for k, v in K.attendu(l[0], l[1]).items()]) for n, l in lots.items()]},
                  open(os.path.join(RACINE, 'Sources', 'controle', 'attendu.json'), 'w', encoding='utf8'), ensure_ascii=False, separators=(',', ':'))
        for n, (objets, racine, d) in lots.items(): K.exporter(objets, racine, os.path.join(neutre, 'FBX', d, n + '.fbx'))
        shutil.copytree(os.path.join(neutre, 'FBX'), os.path.join(RACINE, 'FBX'), dirs_exist_ok=True); print('FBX', len(lots))
    if os.path.isdir(neutre): shutil.rmtree(neutre)
