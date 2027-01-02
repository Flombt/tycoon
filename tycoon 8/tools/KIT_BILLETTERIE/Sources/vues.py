"""Kit billetterie : images de contrôle, rendues depuis le .blend sans le modifier.
blender -b KB_Bibliotheque_Billetterie.blend --python-exit-code 3 --python vues.py -- SORTIE [jeu] [zoom] [dessus] [pieces] [essais] [aqua] [s=24] [seul=NOM,NOM]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python') + 1])))
sys.dont_write_bytecode = True
import bpy
from mathutils import Vector as V
from socle import kr, noyau
import plans as A
R = kr('vues')           # caméra, lumière et silhouettes du kit restauration : images comparables
ARG, OPT, M = R.ARG, R.OPT, R.M
_rendre, _k = R.rendre, float(OPT.get('k', 1))      # k < 1 : brouillon rapide
R.rendre = lambda n, c, l, w, h, *a: _rendre(n, c, l, int(w * _k), int(h * _k), *a)
LARGEUR = 23.0           # mètres sur la largeur du téléphone, pour les trois bâtiments

def peupler(plan, d, sortants=True):
    os_, i = [], 0
    for num, P in plan.files.items():
        for k, p in enumerate(P):
            c = 0 if k == 0 else plan.reperes[f'R_File_{num}_Place_{k + 1:02d}'][3]; os_.append(R.visiteur(*(d + V((*p, .02))), c, i)); i += 1
        q = plan.reperes[f'R_Service_{num}']; os_.append(R.visiteur(*(d + V(q[:3])), 180, 6))
    if sortants:
        for t in plan.parcours:
            L = t['points']; l = sum(math.dist(a, b) for a, b in zip(L, L[1:]))
            for f in {'parc': (.35, .8), 'sortie': (.12, .55, .8), 'file': (.12,)}[t['sorte']]:
                p = A.le_long(L, l * f); q = A.le_long(L, l * f + .2); os_.append(R.visiteur(*(d + V((*p, .02))), A.cap(p, q), i)); i += 1
    return os_

if __name__ == '__main__':
    os.makedirs(R.SORTIE, exist_ok=True); R.scene_neutre(); bpy.context.view_layer.update()
    if 'aqua' in ARG:        # changer d'habillage = remplacer une matière
        for me in bpy.data.meshes:
            for i, m in enumerate(me.materials):
                if m and m.name == 'KR_Palette_Refuge': me.materials[i] = bpy.data.materials['KR_Palette_Aqua']
    suffixe = '_aqua' if 'aqua' in ARG else ''
    for b in [b for b in A.BATIMENTS if b in OPT.get('seul', b).split(',')]:
        col, d, plan = bpy.data.collections['KB_' + b], bpy.data.objects['KB_' + b].matrix_world.translation.copy(), A.plan(b)
        n = b.lower()
        if 'jeu' in ARG or 'zoom' in ARG:
            os_ = R.montrer(col) + peupler(plan, d)
            if 'jeu' in ARG: R.rendre(f'jeu_{n}{suffixe}', d + V((0, .3, .5)), LARGEUR, 486 * 2, 864 * 2)
            if 'zoom' in ARG:
                R.rendre(f'zoom_{n}{suffixe}', d + V((-2.2 if b != 'Grande_Entree' else 3.6, 1.4, 1.6)), 13 if b != 'Grande_Entree' else 16, 1200, 900)
            R.cacher(os_)
        if 'orientations' in ARG:
            os_ = R.montrer(col) + peupler(plan, d)
            for a in (0, 90, 180, 270): R.rendre(f'tour_{n}_{a:03d}', d + V((0, 0, .5)), 25, 700, 700, 46, -11.5 + a)
            R.cacher(os_)
        if 'dessus' in ARG:
            os_ = R.montrer(col, ('Toiture', 'Auvents', 'Portique_Soleil', 'Mat_Portique', 'Poutre', 'Fanion', 'Panneau', 'Motif', 'Support_Toit')) + peupler(plan, d, False)
            T = {'file': M('1F6FD6', 1.), 'parc': M('F07A1A', 1.), 'sortie': M('1E9E4A', 1.)}
            for k, t in enumerate(plan.parcours):
                P = [V((*q, 0)) for q in t['points']]; z = 3 + k * .002; l = .07
                for i, (a, c) in enumerate(zip(P, P[1:])):
                    if (c - a).length < 1e-6: continue
                    u = (c - a).normalized(); v = V((u.y, -u.x, 0))
                    os_.append(R.objet('trajet', [d + q + V((0, 0, z)) for q in (a - v * l - u * l, a + v * l - u * l, c + v * l + u * l, c - v * l + u * l)], [(0, 1, 2, 3)], T[t['sorte']]))
                    if i == len(P) - 2 or (c - a).length > 1.9:
                        m = (a + c) / 2 if i < len(P) - 2 or t['sorte'] == 'sortie' else c - u * .25
                        os_.append(R.objet('fleche', [d + q + V((0, 0, z + .3)) for q in (m + u * .28, m - u * .16 - v * .23, m - u * .16 + v * .23)], [(0, 2, 1)], T[t['sorte']]))
            e, m = A.EMPRISE, M('FFFFFF', .8)
            for x0, x1, y0, y1 in ((e[0], e[1], e[2], e[2] + .07), (e[0], e[1], e[3] - .07, e[3]), (e[0], e[0] + .07, e[2], e[3]), (e[1] - .07, e[1], e[2], e[3])):
                os_.append(R.objet('emprise', [d + V(q) for q in ((x0, y0, .025), (x1, y0, .025), (x1, y1, .025), (x0, y1, .025))], [(0, 1, 2, 3)], m))
            R.rendre(f'dessus_{n}', d, 22.2, 1332, 1056, 90., 0.); R.cacher(os_)
    if 'essais' in ARG:
        for n, w, h, l, y in (('Essai_Guichets', 1200, 760, 15, 0), ('Essai_File_Attraction', 800, 760, 9.5, 0)):
            os_ = R.montrer(bpy.data.collections['KB_' + n]); d = bpy.data.objects['KB_' + n].matrix_world.translation
            if 'File' in n:
                L = A.essais()[n].ligne; k = 0
                while k * A.PAS < sum(math.dist(a, b) for a, b in zip(L, L[1:])):
                    p = A.le_long(L, k * A.PAS); os_.append(R.visiteur(*(d + V((*p, 0))), 0, k)); k += 1
            R.rendre(n.lower(), d + V((0, y, 1.2)), l, w, h, 46, -20); R.cacher(os_)
        X = [bpy.data.collections[c.name] for c in bpy.data.collections['KB_MODULES_COMPOSES'].children]; os_ = [o for c in X for o in R.montrer(c)]
        R.rendre('modules_composes', V((20, -21, 1.6)), 47, 1900, 560, 46, -11.5); R.cacher(os_)
    if 'pieces' in ARG:      # planche des pièces sources, rangées pour l'image seulement
        L = [o for f in ('Portiques', 'Toits', 'Auvents', 'Guichets', 'Parvis', 'Structure', 'Reprises', 'Barrieres', 'Enseignes') for o in bpy.data.collections['KB_' + f].objects if o.type == 'MESH']
        large, x, y, rang, pl, fam = 27., 0., 0., 0., [], None
        for o in L:
            vs = [v.co for v in o.data.vertices]; x0, x1, y0, y1, z0, z1 = [f(v[i] for v in vs) for i in range(3) for f in (min, max)]
            if x + x1 - x0 > large or (o['famille'] in ('Barrieres',) and fam != 'Barrieres'): x, y, rang = 0., y - rang - .9, 0.
            fam = o['famille']; bas = z0 if z0 > 2 or z0 < 0 else 0; h = (z1 - bas) * .97
            c = R.objet('p', [], [], M('FFFFFF')); c.data = o.data; c.location = (x - x0, y - y1 - h, -bas); pl.append(c); x += x1 - x0 + .6; rang = max(rang, y1 - y0 + h)
        H = int(1900 * ((abs(y) + rang) * math.sin(math.radians(46)) + 1) / (large + 1))
        R.rendre('pieces', V((large / 2, (y - rang) / 2, 0)), (large + 1) * max(1, H / 1900), 1900, H, 46, 0) if H <= 1900 else R.rendre('pieces', V((large / 2, (y - rang) / 2, 0)), large + 1, 1900, H, 46, 0)
