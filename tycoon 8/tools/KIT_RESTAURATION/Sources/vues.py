"""Kit restauration : images de contrôle, rendues depuis le .blend livré sans le modifier.
blender -b KR_Bibliotheque_Restauration.blend --python vues.py -- SORTIE [jeu] [dessus] [pieces] [essais] [quatre] [s=32] [rapport=RAPPORT.json, requis pour dessus]"""
import sys, os, math, json
ICI = os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python') + 1]))
sys.path.insert(0, ICI); sys.dont_write_bytecode = True
import bpy
from mathutils import Vector as V
import noyau, assemblages as A

ARG = sys.argv[sys.argv.index('--') + 1:]
OPT = dict(a.split('=') for a in ARG if '=' in a)
SORTIE = os.path.abspath(ARG[0])
sc = bpy.context.scene
VUE = bpy.data.collections.new('VUE'); sc.collection.children.link(VUE)

def mat(nom, hexa, emission=0.):
    m = bpy.data.materials.new(nom); m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    f = lambda x: x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4
    c = (*[f(int(hexa[i:i + 2], 16) / 255) for i in (0, 2, 4)], 1)
    p.inputs['Base Color'].default_value, p.inputs['Roughness'].default_value = c, .9
    if emission:
        p.inputs['Emission Color'].default_value, p.inputs['Emission Strength'].default_value = c, emission
    return m
COUL = {}
def M(h, e=0.):
    return COUL.setdefault((h, e), None) or COUL.__setitem__((h, e), mat('V' + h, h, e)) or COUL[h, e]

def objet(nom, vs, fs, m, col=VUE):
    me = bpy.data.meshes.new(nom); me.from_pydata([tuple(v) for v in vs], [], fs); me.materials.append(m); me.update()
    o = bpy.data.objects.new(nom, me); col.objects.link(o); return o

def scene_neutre():
    for o in bpy.data.objects:
        o.hide_render = True
    objet('sol', [(-300, -300, -.01), (300, -300, -.01), (300, 300, -.01), (-300, 300, -.01)], [(0, 1, 2, 3)], M('8CC152'))
    l = bpy.data.lights.new('soleil', 'SUN'); l.energy, l.angle, l.color = 2.6, .05, (1, .93, .84)
    o = bpy.data.objects.new('soleil', l); VUE.objects.link(o); o.rotation_euler = (math.radians(41), 0, math.radians(50))
    w = bpy.data.worlds.new('ciel'); sc.world = w; w.use_nodes = True
    n = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); n.inputs[0].default_value, n.inputs[1].default_value = (.55, .61, .70, 1), 1
    r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = int(OPT.get('s', 32)); sc.cycles.use_denoising = True
    sc.view_settings.view_transform = 'Standard'; r.image_settings.file_format = 'PNG'
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
        for d in p.devices: d.use = d.type == 'OPTIX'
        sc.cycles.device = 'GPU'
    except Exception as e:
        print('rendu sur processeur', e)

def montrer(col, sauf=()):
    os_ = [o for o in col.objects if o.type == 'MESH' and not any(k in o.name for k in sauf)
           and not (o.parent and o.parent.name.split('/')[-1] in sauf)]
    for o in os_: o.hide_render = False
    return os_
def cacher(os_):
    for o in os_: o.hide_render = True

CAM = bpy.data.objects.new('camera', bpy.data.cameras.new('camera')); VUE.objects.link(CAM)
def rendre(nom, cible, large, w, h, pitch=46., cap=-11.5):
    """Caméra du jeu : orthographique, inclinée de 46 degrés, tournée de -11,5 degrés. large : mètres sur la largeur."""
    c = CAM.data; c.type = 'ORTHO'; c.clip_end = 900; c.ortho_scale = large if w >= h else large * h / w
    a, k = math.radians(pitch), math.radians(cap)
    CAM.rotation_euler = (math.pi / 2 - a, 0, -k)
    CAM.location = V(cible) - V((math.sin(k) * math.cos(a), math.cos(k) * math.cos(a), -math.sin(a))) * 300
    sc.camera = CAM; r = sc.render; r.resolution_x, r.resolution_y, r.resolution_percentage = w, h, 100
    r.filepath = os.path.join(SORTIE, nom + '.png'); bpy.context.view_layer.update()
    bpy.ops.render.render(write_still=True); print('VUE', nom)

TENUES = ('E8584A', '287AC0', 'F2BD45', '77B74B', '8D55C9', 'FF9233', '1A9A9F', 'F58BA8')
def visiteur(x, y, z, cap, i, assis=False, col=VUE):
    """Silhouette d'échelle, 1,70 m. Elle n'appartient pas au kit."""
    noyau.T.append(noyau.Tampon())
    if assis:       # z = hauteur de l'assise
        noyau.tournage(0, 0, [(0, .15), (.42, .17), (.52, .08)], 'mur', 8); noyau.boite(-.13, .13, 0, .36, .0, .12, 'terre'); noyau.boite(-.13, .13, .26, .36, -.42, .0, 'terre'); h = .52
    else:
        noyau.boite(-.12, .12, -.08, .08, 0, .72, 'terre'); noyau.tournage(0, 0, [(.68, .15), (1.22, .18), (1.36, .08)], 'mur', 8); h = 1.36
    noyau.tournage(0, 0, [(h, .06), (h + .06, .13), (h + .24, .14), (h + .34, 0)], 'plan', 8)
    b = noyau.T.pop(); me = bpy.data.meshes.new('visiteur'); me.from_pydata([tuple(v) for v in b.v], [], b.f)
    for c in (M('3A4652'), M(TENUES[i % 8]), M(('F3C39B', 'B9794F', '8A5A3C')[i % 3])): me.materials.append(c)
    for p, c in zip(me.polygons, b.c): p.material_index = {'terre': 0, 'mur': 1, 'plan': 2}[c]
    o = bpy.data.objects.new('visiteur', me); col.objects.link(o)
    o.location, o.rotation_euler = (x, y, z), (0, 0, -math.radians(cap)); return o

def peupler(col, d):
    os_ = []
    for i, o in enumerate(sorted((o for o in col.objects if o.type == 'EMPTY' and '/R_' in o.name), key=lambda o: o.name)):
        n = o.name.split('/')[-1]; p = o.matrix_world.translation; cap = -math.degrees(o.matrix_world.to_euler().z)
        if n.startswith(('R_Commande', 'R_File')): os_.append(visiteur(*p, cap, i))
        elif n.startswith('R_Service'): os_.append(visiteur(*p, cap, 6))
        elif n.startswith('R_Assise') and (i * 7) % 5 < 3: os_.append(visiteur(*p, cap, i, True))
    return os_

def assemblages():
    for b in A.BATIMENTS:
        for h in noyau.HABILLAGES:
            yield b, h, bpy.data.collections[f'KR_{b}_{h}'], bpy.data.objects[f'KR_{b}_{h}'].matrix_world.translation.copy()

if __name__ == '__main__':
    os.makedirs(SORTIE, exist_ok=True); scene_neutre()
    for l in sc.view_layers: l.update()
    if 'jeu' in ARG:
        for b, h, col, d in assemblages():
            if (b + h) not in OPT.get('seul', b + h).split(','): continue
            os_ = montrer(col) + peupler(col, d)
            rendre(OPT.get('nom', 'jeu') + f'_{b.lower()}_{h.lower()}', d + V((float(OPT.get('x', 0)), float(OPT.get('y', 0)), float(OPT.get('z', 2)))), float(OPT.get('large', 21)), int(OPT.get('w', 1000)), int(OPT.get('h', 900)), float(OPT.get('pitch', 46)), float(OPT.get('cap', -11.5)))
            cacher(os_)
    if 'dessus' in ARG:
        R = json.load(open(OPT['rapport'], encoding='utf8'))
        teintes = {'file': M('1F6FD6', 1.), 'tables': M('F07A1A', 1.), 'sortie': M('1E9E4A', 1.)}
        for b, h, col, d in assemblages():
            if (b + h) not in OPT.get('seul', b + h).split(','): continue
            os_ = montrer(col, ('Toiture', 'Poutre_4', 'Contrefiches', 'Parasol', 'Enseigne', 'Motif'))
            gens = [visiteur(*o.matrix_world.translation, 0, i) for i, o in enumerate(col.objects) if o.name.split('/')[-1].startswith(('R_Commande', 'R_File'))]
            # la fiche contient tous les trajets. Dans la halle, l'image en garde un par table pour rester lisible
            choix = ('commande-01-T01', 'commande-01-T03', 'commande-01-T07', 'commande-01-T08', 'commande-02-T02', 'commande-02-T04', 'commande-02-T09', 'T02_D', 'T07', 'T09')
            for n, p in enumerate(R[f'{b}_{h}']['parcours']):
                if b == 'Halle' and p['sorte'] != 'file' and not p['nom'].startswith(choix): continue
                e = {'file': 0, 'tables': .07, 'sortie': -.07}[p['sorte']]; l = .055 if p['sorte'] != 'file' else .08
                P = [V((*q, 0)) for q in p['points']]; z = 3 + n * .002
                for i, (a, c) in enumerate(zip(P, P[1:])):
                    u = (c - a).normalized(); v = V((u.y, -u.x, 0)); a, c = a + v * e, c + v * e
                    os_.append(objet('trajet', [d + q + V((0, 0, z)) for q in (a - v * l - u * l, a + v * l - u * l, c + v * l + u * l, c - v * l + u * l)], [(0, 1, 2, 3)], teintes[p['sorte']]))
                    if i == len(P) - 2 or (c - a).length > 1.6:     # flèches de sens
                        m = (a + c) / 2 if i < len(P) - 2 else c - u * .05
                        os_.append(objet('fleche', [d + q + V((0, 0, z + .3)) for q in (m + u * .22, m - u * .14 - v * .19, m - u * .14 + v * .19)], [(0, 2, 1)], teintes[p['sorte']]))
            e = A.EMPRISE; m = M('FFFFFF', .8)
            for x0, x1, y0, y1 in ((e[0], e[1], e[2], e[2] + .06), (e[0], e[1], e[3] - .06, e[3]), (e[0], e[0] + .06, e[2], e[3]), (e[1] - .06, e[1], e[2], e[3])):
                os_.append(objet('emprise', [d + V(q) for q in ((x0, y0, .02), (x1, y0, .02), (x1, y1, .02), (x0, y1, .02))], [(0, 1, 2, 3)], m))
            rendre(f'dessus_{b.lower()}_{h.lower()}', d, 15.4, 900, 1080, 90., 0.)
            cacher(os_ + gens)
    if 'pieces' in ARG:
        # planche des pièces sources, rangées pour l'image seulement
        noms = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith('KR_') and '/' not in o.name]
        for titre, ordre, large in (('pieces_batiment', ['Structure', 'Facades', 'Toitures'], 34), ('pieces_terrasse_service', ['Terrasse', 'Service', 'Mobilier'], 17)):
            L = sorted((o for o in noms if o['famille'] in ordre), key=lambda o: (ordre.index(o['famille']), ('Commun', 'Refuge', 'Aqua').index(o['habillage']), -max(o.dimensions[:2]), o.name))
            x = y = rang = 0.; pl = []; famille = None; k = large / 34
            for o in L:
                vs = [v.co for v in o.data.vertices]; x0, x1 = min(v.x for v in vs), max(v.x for v in vs); y0, y1, z0, z1 = min(v.y for v in vs), max(v.y for v in vs), min(v.z for v in vs), max(v.z for v in vs)
                if famille not in (None, o['famille']) or x + x1 - x0 > large: x, y, rang = 0., y - rang - 1.3 * k, 0.
                famille = o['famille']; c = objet('p', [], [], M('FFFFFF')); c.data = o.data
                bas = z0 if z0 > 2 or z0 < 0 else 0      # les pièces de toit et les panneaux sont ramenés au sol pour la photo
                h = (z1 - bas) * .97; c.location = (x - x0, y - y1 - h, -bas); pl.append(c); x += x1 - x0 + .9 * k; rang = max(rang, (y1 - y0) + h)
            f = (abs(y) + rang) * math.sin(math.radians(46)); H = int(1900 * (f + 1.4 * k) / (large + 1.5 * k))
            rendre(titre, V((large / 2, (y - rang) / 2, 0)), (large + 1.5 * k) * max(1, H / 1900) if H <= 1900 else large + 1.5 * k, 1900, H, 46, 0); cacher(pl)
    if 'essais' in ARG:
        for n, h in A.ESSAIS:
            os_ = montrer(bpy.data.collections[f'KR_Essai_{n}_{h}'])
            rendre(f'essai_{n.lower()}_{h.lower()}', bpy.data.objects[f'KR_Essai_{n}_{h}'].matrix_world.translation + V((0, 1 if n == 'Repetition' else 0, 1.5)), 20 if n == 'Repetition' else 18, 1000, 620, 46, -20)
            cacher(os_)
