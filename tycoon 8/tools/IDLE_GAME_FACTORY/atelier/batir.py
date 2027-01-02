"""Construit, contrôle et exporte les modèles d'un jeu.
blender -b --factory-startup --python-exit-code 1 --python batir.py -- <dossier du jeu> <id|communs|personnages> [...] [vue=<dossier>] [n=1,5] [sans-export]
Sort une ligne RESULTAT <json> par modèle : triangles, défauts. Aucune image n'est produite sans vue=."""
import hashlib, json, math, os, random, sys
ICI = os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python') + 1])); sys.path[:0] = [ICI, ICI + '/noyau']
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np
from mathutils import Matrix, Euler, Vector as V
from mathutils.bvhtree import BVHTree
import vf, kit, gabarits as G, communs, themes, finition, ecarts
import attractions  # enregistre le gabarit des parcours pilotés par le concept
from allege import leger

ARG = sys.argv[sys.argv.index('--') + 1:]; OPT = dict(a.split('=', 1) for a in ARG if '=' in a); JEU = ARG[0].replace('\\', '/'); FAB = JEU + '/Fabrique'
sys.path.append(ICI + '/..')
from usine import parkings as BIB
from usine.carte import OFFICE, TAILLES
from usine.commun import CAMERA
CONCEPT = BIB.verser(json.load(open(FAB + '/concept.json', encoding='utf-8-sig')), FAB); SORTIE = JEU + '/Assets/Jeu/Modeles'; BLEND = FAB + '/Blender'; FICHES = FAB + '/fiches'
if 'modele' in OPT: CONCEPT['parking'] = dict(CONCEPT['parking'], modele=OPT['modele'], taille=OPT.get('taille', 'moyen')); CONCEPT['parking'].pop('choix', None)
sc = bpy.context.scene; s = G.s; TEINTES = themes.couleurs(CONCEPT['ambiance']); s.C = TEINTES; s.C['ambiance_'] = CONCEPT['ambiance']; s.titre = CONCEPT.get('enseigne', CONCEPT['titre'].upper())[:24]
vf.COUL.update(themes.retouches(CONCEPT['ambiance'])); vf.NUANCES.update({TEINTES[r]: r for r in reversed(vf.ROLES_NUANCES)}); COUL, NOMS, LUM, lin = vf.COUL, vf.NOMS, vf.LUM, vf.lin
if os.path.isdir(FAB + '/modeles'):     # modèles propres au jeu, même contrat que le catalogue
    import importlib; sys.dont_write_bytecode = True
    sys.path.insert(1, FAB + '/modeles')      # un modèle du jeu peut en importer un autre
    for f in sorted(os.listdir(FAB + '/modeles')):
        if f.endswith('.py'):
            importlib.import_module(f[:-3])      # chargé une seule fois, même s'il est importé par son voisin
U = lambda p: [round(float(p[i]), 2) + 0. for i in (0, 2, 1)]     # Blender (x,y,z) -> Unity (x,z,y)
CEL = {n: ((k % 16 + .5) / 16, 1 - (k // 16 + .5) / 8) for k, n in enumerate(NOMS)}


def palette():
    d = JEU + '/Assets/Jeu/Textures/'; os.makedirs(d, exist_ok=True)
    for nom, f in (('Palette', lambda n: [int(COUL[n][i:i + 2], 16) / 255 for i in (0, 2, 4)]), ('Palette_Emission', lambda n: [int(COUL[n][i:i + 2], 16) / 255 * LUM.get(n, 0) for i in (0, 2, 4)])):
        a = np.zeros((32, 64, 4), np.float32); a[..., 3] = 1
        for k, n in enumerate(NOMS):
            x, y = k % 16 * 4, 28 - k // 16 * 4; a[y:y + 4, x:x + 4, :3] = f(n)
        im = bpy.data.images.new(nom, 64, 32); im.pixels.foreach_set(a.ravel()); im.filepath_raw = d + nom + '.part.png'; im.file_format = 'PNG'; im.save()
        os.replace(d + nom + '.part.png', d + nom + '.png')


def matiere(nom):
    if nom in bpy.data.materials: return bpy.data.materials[nom]
    m = bpy.data.materials.new(nom); m.use_nodes = True; N = m.node_tree.nodes; b = next(x for x in N if x.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .8
    if nom == 'Palette':
        t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(JEU + '/Assets/Jeu/Textures/Palette.png'); t.interpolation = 'Closest'; m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    return m


def fusion(objets, nom, pivots=()):
    """un maillage par matière de rendu : _LOD0, _LOD1, _Eau, _Verre, et une pièce par mobile"""
    P, T, C, S, W, E, P1, T1, C1, S1, o, o1, vu = [], [], [], [], [], [], [], [], [], [], 0, 0, {}
    noms = [m['nom'] for m in pivots]
    for ob in objets:
        me = ob.data; me.calc_loop_triangles(); nv, nt, np_ = len(me.vertices), len(me.loop_triangles), len(me.polygons)
        if not nt: continue
        v = np.empty(nv * 3, np.float32); me.vertices.foreach_get('co', v); mx = np.array(ob.matrix_world); v = v.reshape(-1, 3) @ mx[:3, :3].T + mx[:3, 3]; P.append(v)
        t = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get('vertices', t); T.append(t.reshape(-1, 3) + o); o += nv; pi = np.empty(nt, np.int32); me.loop_triangles.foreach_get('polygon_index', pi)
        mi = np.empty(np_, np.int32); me.polygons.foreach_get('material_index', mi); C.append(np.array([m.name[3:].split('.')[0] for m in me.materials])[mi[pi]]); sm = np.empty(np_, bool); me.polygons.foreach_get('use_smooth', sm); S.append(sm[pi]); w = np.zeros((nt, 3, 2), np.float32)
        if me.uv_layers:
            u = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].uv.foreach_get('vector', u); li = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get('loops', li); w = u.reshape(-1, 2)[li].reshape(-1, 3, 2)
        g = next((i + 1 for i, q in enumerate(noms) if ob.name.split('.')[0] == 'Mobile ' + q), 0); W.append(w); E.append(np.full(nt, g))
        if not g:
            if me.name not in vu: vu[me.name] = leger(me)
            v, t, c, q = vu[me.name]; P1.append(v @ mx[:3, :3].T + mx[:3, 3]); T1.append(t + o1); C1.append(c); S1.append(q); o1 += len(v)
    P, T, C, S, W, E = np.concatenate(P), np.concatenate(T), np.concatenate(C).astype('U20'), np.concatenate(S), np.concatenate(W), np.concatenate(E)
    inconnues = sorted(set(C) - set(CEL) - {'eau', 'eau2', 'verre'}); eau, ver = np.char.startswith(C, 'eau'), C == 'verre'; R_ = {}

    def maille(suf, P, T, C, S, W, mat, dec=None):
        a = P[T[:, 1]] - P[T[:, 0]]; b = P[T[:, 2]] - P[T[:, 0]]; x = np.cross(a, b); l = np.linalg.norm(x, axis=1); nz = x[:, 2] / np.maximum(l, 1e-9); ok = (l > 1e-7) & ~((P[T][:, :, 2].max(1) < .012) & (nz < 0))
        if suf == '_LOD1': ok &= nz > -.75     # vues depuis 46° au-dessus, les faces tournées vers le sol ne paraissent jamais
        T, C, S, W = T[ok], C[ok], S[ok], W[ok] if W is not None else None
        if not len(T): return
        if dec is not None: P = P - np.array(dec, np.float32)
        u, inv = np.unique(T, return_inverse=True); me = bpy.data.meshes.new(nom + suf); me.from_pydata(P[u].tolist(), [], inv.reshape(-1, 3).tolist()); me.polygons.foreach_set('use_smooth', S)
        w = W.reshape(-1) if mat == 'Eau' else np.zeros(len(T) * 6, np.float32) if mat == 'Verre' else np.array([CEL.get(c, (0, 0)) for c in C], np.float32).repeat(3, 0).reshape(-1)
        me.uv_layers.new(name='UVMap').uv.foreach_set('vector', w); me.materials.append(matiere(mat)); me.update(); R_[suf] = bpy.data.objects.new(nom + suf, me)

    q = ~eau & ~ver & (E == 0)
    if q.any(): maille('_LOD0', P, T[q], C[q], S[q], W[q], 'Palette')
    if T1:
        P1, T1, C1, S1 = np.concatenate(P1), np.concatenate(T1), np.concatenate(C1), np.concatenate(S1); q = ~np.char.startswith(C1, 'eau') & (C1 != 'verre'); maille('_LOD1', P1, T1[q], C1[q], S1[q], None, 'Palette')
    for suf, q in (('_Verre', ver), ('_Eau', eau)):
        if q.any(): maille(suf, P, T[q], C[q], S[q], W[q], suf[1:])
    for i, m in enumerate(pivots):
        q = E == i + 1
        if q.any(): maille('_Mobile_' + m['nom'], P, T[q], C[q], S[q], W[q], 'Palette', m['pivot'])
    return R_, inconnues


def enregistrer(nom):
    os.makedirs(BLEND, exist_ok=True)
    if 'FINISHED' not in bpy.ops.wm.save_as_mainfile(filepath=f'{BLEND}/{nom}.blend', compress=True, copy=True):
        raise RuntimeError(f'Échec de l’enregistrement de {nom}.blend')


def exporter(nom, objs, bake=True):
    os.makedirs(SORTIE, exist_ok=True); q = bpy.data.scenes.new('x'); [q.collection.objects.link(o) for o in objs]; bpy.context.window.scene = q; tmp = f'{SORTIE}/{nom}.fbx.part'
    try:
        with bpy.context.temp_override(scene=q, view_layer=q.view_layers[0]):
            for o in objs: o.select_set(True)
            statut = bpy.ops.export_scene.fbx(filepath=tmp, check_existing=False, use_selection=True, object_types={'MESH', 'EMPTY'}, axis_forward='Z', axis_up='Y', use_space_transform=True, bake_space_transform=bake, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE', bake_anim=False, add_leaf_bones=False, path_mode='STRIP')
            if 'FINISHED' not in statut:
                raise RuntimeError(f'Échec de l’export de {nom}.fbx')
        os.replace(tmp, f'{SORTIE}/{nom}.fbx')
    finally:
        bpy.context.window.scene = sc; bpy.data.scenes.remove(q)


# ---------------------------------------------------------------- contrôles
def surface(col, eau=False, mobiles=False):
    vs, fs, qui = [], [], []
    for o in col.objects:
        if o.type != 'MESH' or (o.name.startswith('Mobile') and not mobiles): continue
        me, b, mw = o.data, len(vs), o.matrix_world; vs += [mw @ v.co for v in me.vertices]; ok = [eau or m.name[3:6] not in ('eau', 'ond', 'ecu', 'ver') for m in me.materials]
        for p in me.polygons:
            if ok[p.material_index]: fs.append(tuple(b + k for k in p.vertices)); qui.append(o.name)
    return BVHTree.FromPolygons([tuple(v) for v in vs], fs), qui


def _pas(B, x, y, haut, portee):
    """hauteur du sol sous un pied de 8 cm : la fente entre deux planches n'est pas une marche"""
    return max((h.z for dx, dy in ((0, 0), (.04, 0), (-.04, 0), (0, .04), (0, -.04)) for h in [B.ray_cast(V((x + dx, y + dy, haut)), V((0, 0, -1)), portee)[0]] if h), default=None)


def caler(L, B, assis, leve=False):
    """trajet à pied ramené sur le sol réellement modelé, puis simplifié. assis : le dernier pas rejoint un siège ; leve : le premier en part"""
    L = [V(p) for p in L]; Q = []; total = sum((b - a).length for a, b in zip(L, L[1:])); fait = 0
    for i, (a, b) in enumerate(zip(L, L[1:])):
        n = max(1, math.ceil((b - a).length / .3))
        for k in range(n + (i == len(L) - 2)):
            p = a.lerp(b, k / n); reste = total - fait - (b - a).length * k / n; pres = assis and reste < .6 or leve and total - reste < .6
            if p.z > -.06:
                h = _pas(B, p.x, p.y, p.z + .42, .85)
                if h is not None and abs(h - p.z) < .34 and (not Q or abs(h - Q[-1].z) < .30) and (not pres or p.z < h < .3): p = V((p.x, p.y, max(h, 0)))
            # bord d'un plancher : on monte la marche là où elle est, sans enfoncer les pieds sur les derniers centimètres
            # Sous la berge, garder la pente dessinée pour les nageurs. Ramener
            # chaque segment immergé au niveau zéro produirait un escalier fictif.
            if (Q and not pres and min(p.z, Q[-1].z) > -.06
                    and .009 < abs(p.z - Q[-1].z) < .30 and (p.xy - Q[-1].xy).length > .03):
                u, v = Q[-1].copy(), p.copy(); bas, haut = u.z, v.z
                for _ in range(6):
                    m = (u + v) / 2; z = max(_pas(B, m.x, m.y, max(bas, haut) + .3, .8) or 0, 0)
                    if abs(z - bas) < abs(z - haut): u = V((m.x, m.y, bas))
                    else: v = V((m.x, m.y, haut))
                # le pied se lève (ou finit de descendre) juste devant le bord, jamais dans l'épaisseur du plancher
                bord = v if haut > bas else u; z = _pas(B, bord.x, bord.y, max(bas, haut) + .3, .8)
                if z and 0 < z - max(bas, haut) < .05: bord.z = z; bas, haut = u.z, v.z      # la planche de rive dépasse un peu
                w = (v.xy - u.xy); w = w / w.length * .03 if w.length > 1e-6 else (p.xy - Q[-1].xy).normalized() * .03
                Q += [V((u.x - w.x, u.y - w.y, bas)), V((u.x, u.y, haut)), v] if haut > bas else [u, V((v.x, v.y, bas)), V((v.x + w.x, v.y + w.y, haut))]
            Q.append(p)
        fait += (b - a).length
    out = [Q[0]]
    for i in range(1, len(Q) - 1):     # on garde un point quand la ligne s'écarte de plus de 2,5 cm
        a, b = out[-1], Q[i + 1]; d = b - a; marche = max(abs(Q[i].z - a.z), abs(b.z - Q[i].z)) > .03; t = (Q[i] - a).dot(d) / max(1e-9, d.length_squared)
        if marche or (a + d * t - Q[i]).length > .02: out.append(Q[i])
    return out + [Q[-1]]


def controler(i, n, q, col, R_, inconnues):
    d = []; l, p = i['emprise']; k = q['places']; P = G.PLACES; B, qui = surface(col); voies = q.get('voies', 1)
    if len(P) != k: d.append(f'{len(P)} places modelées pour {k} prévues')
    for o in col.objects:
        if o.type == 'MESH' and o.name.split('.')[0] == G.ENSEIGNE_CAISSE:
            masques = G.cadrans_masquants((o.matrix_world @ v.co for v in o.data.vertices), P, CAMERA)
            if masques:
                d.append(f'enseigne dans la zone des cadrans de caisse aux postes {masques}')
    if i['mode'] == 'circuit' and len({x['lane'] for x in P}) != voies: d.append(f"{len({x['lane'] for x in P})} voies pour {voies} prévues")
    if inconnues: d.append('couleurs absentes de la palette : ' + ', '.join(inconnues))
    veg = (*themes.PLANTES, 'drapeau'); bati = [o for o in col.objects if o.type == 'MESH' and o.name.split('.')[0] not in veg]
    pts = np.concatenate([np.array([o.matrix_world @ v.co for v in o.data.vertices]) for o in bati if len(o.data.vertices)]); b0, b1 = pts.min(0), pts.max(0)
    dep = max(-l / 2 - b0[0], b1[0] - l / 2, -p / 2 - b0[1], b1[1] - p / 2)
    if dep > .5: d.append(f'dépasse de son emprise de {dep:.1f} m')
    if b1[2] > i['hauteur'] * 1.12 + .3: d.append(f"monte à {b1[2]:.1f} m pour {i['hauteur']} prévus")
    tri = {a[1:]: len(o.data.polygons) for a, o in R_.items()}
    fixes = sum(v for a, v in tri.items() if a not in ('LOD0', 'LOD1'))
    if tri.get('LOD0', 0) + fixes > 70000 or tri.get('LOD1', 0) + fixes > 32000:
        d.append(f'trop de triangles en comptant les parties visibles aux deux distances {tri}')
    murs = set(); sol_ = 0; obst = ecarts.obstacles(col); marche = ecarts.praticable(col)
    for x in P:
        en_eau = x['mode'] in ('nage', 'barbote', 'vague', 'bain'); fixe = en_eau or x['pose'] in ('assis', 'allonge')
        if len(x['ride']) == 1 and not fixe and x['mode'] not in ('manege', 'siege'): x['ride'] = [caler([x['ride'][0], x['ride'][0]], B, False)[0]]     # debout : les pieds sur le sol modelé
        x['access'] = caler([*x['access'], x['ride'][0]] if (V(x['access'][-1]) - V(x['ride'][0])).length > .01 else x['access'], B, fixe or x['mode'] in ('glisse', 'bouee', 'piste', 'manege')); x['leave'] = caler([x['ride'][-1], *x['leave']] if (V(x['leave'][0]) - V(x['ride'][-1])).length > .01 else x['leave'], B, False, (x['pose'] in ('assis', 'allonge', 'cavalier') or x['mode'] in ('glisse', 'bouee', 'piste', 'manege')) and not en_eau)
        if obst and not en_eau:      # l'arrivée et le départ contournent les poteaux, les tables et les cloisons
            siege = x['pose'] in ('assis', 'allonge', 'cavalier'); porte = x['mode'] in ('glisse', 'bouee', 'piste', 'manege'); fin = siege or porte
            tient = lambda L: sum(a.z > .3 and B.ray_cast(a + V((0, 0, .3)), V((0, 0, -1)), .75)[0] is None for a in L)
            for cle, sens in (('access', 1), ('leave', -1)):      # un détour qui quitte le plancher est abandonné
                L = ecarts.monter(caler(ecarts.ecarter(x[cle][::sens], obst, fin=fin), B, fixe or porte), marche, .22 if siege else 0)[::sens]
                if tient(L) <= tient(x[cle]): x[cle] = L
        for L in (x['access'], x['leave']):
            long_ = sum((b - a).length for a, b in zip(L, L[1:])); fait = 0
            for a, b in zip(L, L[1:]):
                u = b - a; m = u.length
                bout = min(fait + m, long_ - fait)
                if m > .05 and not (L is x['access'] and long_ - fait - m < .5) and not (L is x['leave'] and fait < .6):
                    for z in (.95, 1.3):
                        h = B.ray_cast(a + V((0, 0, z)), u.normalized(), m)
                        if h[0]: murs.add(qui[h[2]].split('.')[0])
                fait += m
            for a in (L[:-1] if L is x['access'] else L[1:]):
                if a.z > .3 and not en_eau:
                    h = B.ray_cast(a + V((0, 0, .3)), V((0, 0, -1)), .75)[0]; sol_ += h is None
    if murs: d.append('un trajet traverse : ' + ', '.join(sorted(murs)))
    if sol_ > 2: d.append(f'{sol_} points de trajet sans rien sous les pieds')
    fixes = [V(x['ride'][0]) for x in P if len(x['ride']) == 1]
    serre = min(((a - b).length for j, a in enumerate(fixes) for b in fixes[j + 1:]), default=9)
    if serre < .42: d.append(f'deux personnes à {serre:.2f} m l’une de l’autre')
    dormeurs = [x for x in P if x['pose'] == 'allonge']
    for x in dormeurs:
        a = V(x['ride'][0]); h = B.ray_cast(a + V((0, 0, .75)), V((0, 0, -1)), 1.2)[0]
        if not h or abs(h.z - a.z - .51) > .14: d.append(f'visiteur allongé à {((h.z if h else 0) - a.z - .51) * 100:.0f} cm de son siège'); break
    # silhouette vue du dessus, pour comparer un niveau au suivant
    # La silhouette comporte la nacelle et le toit du manège. Le sol de marche
    # calculé plus haut continue d'ignorer ces volumes mobiles.
    Bt, qui = surface(col, eau=True, mobiles=True)
    d.extend(G.verifier_lecture(Bt, qui, vf.ANCS[0], CAMERA))
    eau = {o.name for o in col.objects if o.type == 'MESH' and any(m.name[3:6] == 'eau' for m in o.data.materials)}
    H = np.zeros((int(p * 2), int(l * 2), 2))
    for y in range(H.shape[0]):
        for x in range(H.shape[1]):
            h = Bt.ray_cast(V((-l / 2 + x / 2 + .25, -p / 2 + y / 2 + .25, 40)), V((0, 0, -1))); H[y, x] = (h[0].z, 1 + (qui[h[2]] in eau)) if h[0] else (0, 0)
    return d, tri, [U(b0), U(b1)], H


def construire(i, n):
    col = bpy.data.collections.new(f"{i['id']} N{n}"); sc.collection.children.link(col); vf.COLL[0] = col; vf.ANCS[:] = [[]]; random.seed(n); G.PLACES.clear(); G.MOBILES.clear(); q = i['paliers'][n - 1]; nb = len(i['paliers'])
    s.C = themes.nuancer(TEINTES, themes.teinte(CONCEPT, i)); s.i = i; s.l, s.p = i['emprise']; s.F, s.h, s.k, s.v = -s.p / 2, i['hauteur'], q['places'], q.get('voies', 1); s.n = n; f = G.GABARITS[i['decor3d']]
    g = n if nb == 5 else max(1, min(5, round(1 + (n - 1) * 4 / max(1, nb - 1))))
    vf.FIGES = 0; finition.BOUCHES.clear()
    with vf.part('Structure'): f(g)
    bpy.context.view_layer.update()
    # La finition peut déplacer un module entier pour libérer un passage. Reporter
    # seulement sa translation, en conservant tout écart d'origine déjà présent.
    avant = {o.name: o.matrix_world.translation.copy() for o in col.objects if 'usine_origine' in o}
    bilan = finition.finir(col, i['emprise'], G.PLACES)
    bpy.context.view_layer.update()
    for o in col.objects:
        if o.name in avant and 'usine_origine' in o:
            delta = o.matrix_world.translation - avant[o.name]
            if delta.length > 1e-6:
                o['usine_origine'] = list(V(o['usine_origine']) + delta)
    if bilan.get('reste'):
        print(f"FINITION {i['id']} N{n} {bilan}", flush=True)
    return col, q


def signature(objets):
    """empreinte de ce qu'on voit : formes, places, couleurs. Deux constructions identiques ont la même, même si l'atelier a changé entre-temps"""
    # Une scène visuellement proche peut modifier la projection des normales,
    # le pivot d'une pièce ou les réglages de l'export.
    import inspect
    h = hashlib.sha256((bpy.app.version_string + inspect.getsource(exporter)).encode())
    for o in sorted(objets, key=lambda o: o.name.replace('_', ' ')):
        me = o.data; P = np.empty(len(me.vertices) * 3, 'f'); me.vertices.foreach_get('co', P); M = np.array(o.matrix_world); P = P.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
        F = np.empty(len(me.loops), 'i'); me.loops.foreach_get('vertex_index', F); K = np.empty(len(me.polygons), 'i'); me.polygons.foreach_get('material_index', K); T = np.empty(len(me.polygons), 'i'); me.polygons.foreach_get('loop_total', T)
        h.update(repr((o.name.split('.')[0], [m.name if m else '' for m in me.materials])).encode())
        h.update(repr([tuple(m.diffuse_color) if m else None for m in me.materials]).encode())
        S = np.empty(len(me.polygons), bool); me.polygons.foreach_get('use_smooth', S)
        for A in (M, np.round(P, 4) + 0., F, K, T, S): h.update(A.tobytes())
        for u in me.uv_layers: A = np.empty(len(me.loops) * 2, 'f'); u.data.foreach_get('uv', A); h.update((np.round(A, 4) + 0.).tobytes())
    return h.hexdigest()[:24]


def batiment(i):
    from pathlib import Path
    from usine.modeles import formes_valides
    ancienne = formes_valides(CONCEPT, Path(JEU), i['id'])
    formes = {}
    niveaux = [int(x) for x in OPT['n'].split(',')] if 'n' in OPT else range(1, len(i['paliers']) + 1); fiche = dict(id=i['id'], niveaux={}); defauts = []; avant = None; tout = {}; cols = []; larg = i['emprise'][0]
    for n in niveaux:
        try: col, q = construire(i, n)
        except Exception as e:
            import traceback; defauts.append(f'N{n} : {type(e).__name__} {e} ({traceback.extract_tb(e.__traceback__)[-1].lineno})'); continue
        nom = f"{i['id']}_{n}"; objs = [o for o in col.objects if o.type == 'MESH']; pieces = signature(objs); R_, inconnues = fusion(objs, nom, G.MOBILES); d, tri, boite, H = controler(i, n, q, col, R_, inconnues); defauts += [f'N{n} : {x}' for x in d]; tout[n] = tri
        if i['mode'] == 'groupe':     # les places les plus lointaines d'abord : tout le groupe s'installe en même temps et part au complet
            marche = lambda x: sum((V(b) - V(a)).length for a, b in zip(x['access'], x['access'][1:]))
            G.PLACES.sort(key=lambda x: -round(marche(x), 2))
            for j, x in enumerate(G.PLACES): x['lane'] = j
        if avant is not None:
            change = float(((np.abs(H - avant)[..., 0] > .22) | (H[..., 1] != avant[..., 1])).mean())
            if change < .12: defauts.append(f'N{n} : silhouette presque identique au niveau précédent ({change:.0%} changé)')
        avant = H; plat = lambda L: [c for a in L for c in U(a)]
        emp, pub = [], []
        for a in vf.ANCS[0]:
            e = dict(at=U(a['p']), cap=round(a['cap']) % 360, pose=a.get('pose', 'travail'))
            if a.get('t') == 'employe' and all(math.dist(e['at'], b['at']) > .3 for b in emp): emp.append(e)
            if a.get('t') == 'public' and all(math.dist(e['at'], b['at']) > .3 for b in pub): pub.append(dict(at=e['at'], cap=e['cap']))
        voiles = [round(a, 1) for a in finition.BOUCHES if a > .5]
        if voiles: defauts.append(f"N{n} : une peau ouverte a été bouchée par une voile de {max(voiles)} m². Modeler le dessus, le dessous et les bords d'un seul tenant (voir goulotte)")
        if vf.FIGES: defauts.append(f"N{n} : {vf.FIGES} personnage(s) figé(s) dans le modèle. Poser anc('public', (x, y, sol), cap) ou anc('employe', …) : le jeu les anime")
        tour = np.concatenate([np.array([v.co for v in o.data.vertices]) + (np.array(next(m['pivot'] for m in G.MOBILES if a == '_Mobile_' + m['nom'])) if a.startswith('_Mobile_') else 0) for a, o in R_.items() if a != '_LOD1'])
        volume = [[round(float(v), 3) for v in U(tour.min(0))], [round(float(v), 3) for v in U(tour.max(0))]]     # tout ce qui est exporté, végétation comprise : comparé à l'import
        mobiles = []
        for m in G.MOBILES:
            piece = R_.get('_Mobile_' + m['nom'])
            if piece is None:
                defauts.append(f"N{n} · pièce mobile sans géométrie exportée · {m['nom']}")
                continue
            coords = np.array([v.co for v in piece.data.vertices]) + np.array(m['pivot'])
            mobiles.append(dict(nom=m['nom'], sorte=m['sorte'], pivot=U(m['pivot']), vitesse=m['vitesse'],
                                volume=[U(coords.min(0)), U(coords.max(0))]))
        fiche['niveaux'][n] = dict(triangles=tri, boite=boite, volume=volume, employes=emp, publics=pub, mobiles=mobiles,
                                   places=[dict(lane=x['lane'], mode=x['mode'], pose=x['pose'], prop=x['prop'], cap=round(x['cap']) % 360, access=plat(x['access']), ride=plat(x['ride']), leave=plat(x['leave'])) for x in G.PLACES])
        if any(o.type == 'MESH' and o.name.split('.')[0] == G.ENSEIGNE_CAISSE for o in col.objects):
            fiche['niveaux'][n]['enseigneGuichet'] = True
        formes[str(n)] = pieces + signature(R_.values()) + hashlib.sha256(repr(G.MOBILES).encode()).hexdigest()[:16]
        # une forme identique garde son fichier : la revue 3D déjà faite reste valable
        if 'sans-export' not in ARG and (formes[str(n)] != ancienne.get(str(n)) or not os.path.exists(f'{SORTIE}/{nom}.fbx')): exporter(nom, list(R_.values()))
        for o in R_.values(): bpy.data.objects.remove(o)
        dx = list(niveaux).index(n) * (larg + 2.5); cols.append((col, dx, list(G.PLACES) if 'vue' in OPT else []))
        for o in col.objects: o.matrix_world = Matrix.Translation((dx, 0, 0)) @ o.matrix_world
    if 'sans-export' not in ARG and 'n' in OPT and os.path.exists(f"{FICHES}/{i['id']}.json"):     # construction partielle : les autres niveaux restent en place
        fiche['niveaux'] = {**json.load(open(f"{FICHES}/{i['id']}.json", encoding='utf-8'))['niveaux'], **{str(k): v for k, v in fiche['niveaux'].items()}}
    fiche['formes'] = {**(ancienne if 'n' in OPT else {}), **formes}; inchange = fiche['formes'] == ancienne and os.path.exists(f"{BLEND}/{i['id']}.blend")
    if 'sans-export' not in ARG:
        os.makedirs(FICHES, exist_ok=True); json.dump(fiche, open(f"{FICHES}/{i['id']}.json.part", 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':')); os.replace(f"{FICHES}/{i['id']}.json.part", f"{FICHES}/{i['id']}.json")
        if 'n' not in OPT and not inchange: enregistrer(i['id'])
    if 'vue' in OPT and cols:
        # Le .blend éditable est déjà enregistré. Les figurants ne servent qu'à l'image.
        for col, dx, places in cols:
            vf.COLL[0] = col
            for j, x in enumerate(places):
                L = x['ride']; t = (j * 7) % len(L); r = V(L[t]) + V((dx, 0, 0))
                u = V(L[min(t + 1, len(L) - 1)]) - V(L[max(t - 1, 0)]); cap = math.degrees(math.atan2(u.x, u.y)) if len(L) > 1 else x['cap']
                h = communs.HABITANTS[j % 6]; kit.perso(x['pose'], h[0], h[1], h[2], None, h[3], at=r, yaw=180 - cap)
                if x['prop']: G.monture(x['prop'], s.C['a'], at=r, yaw=180 - cap)
        vue(OPT['vue'] + f"/{i['id']}.png", sum(dx for _, dx, _ in cols) / len(cols), (larg + 2.5) * len(cols), i['emprise'][1], i['hauteur'])
    print('RESULTAT ' + json.dumps(dict(id=i['id'], defauts=defauts, triangles=tout), ensure_ascii=False), flush=True)


def parking():
    """le parking du jeu, en dix niveaux : modelé, puis chaque trajet de voiture et de piéton y est parcouru"""
    from usine import parkings
    choix = parkings.pour(CONCEPT); neuf = choix.neuf
    if neuf:
        import parkings3d as P
        faire, relire = (lambda n: P.niveau(choix, n)), (lambda n, B, qui: P.verifier(choix, n, B, qui)); w, e, sud = choix.reserve(); L_, P_ = e - w + 4, 12 - sud
    else:
        import grand_parking as P
        faire, relire, w, e, sud, L_, P_ = P.niveau, P.verifier, -17, 17.5, -5, 40, 22
    niveaux = [int(x) for x in OPT['n'].split(',')] if 'n' in OPT else range(1, 11); fiche = dict(id='parking', modele=choix.ref, taille=choix.taille, niveaux={}); defauts = P.T.controler() if not neuf and 'n' not in OPT else []; tout = {}; nouveau = {}; cols = []; avant = None; s.i = {}
    for n in niveaux:
        col = bpy.data.collections.new(f'parking N{n}'); sc.collection.children.link(col); vf.COLL[0] = col; vf.ANCS[:] = [[]]; random.seed(n); G.MOBILES.clear(); s.n = n
        try:
            with vf.part('Structure'): faire(n)
        except Exception as x:
            import traceback; t = traceback.extract_tb(x.__traceback__); defauts.append(f'N{n} : {type(x).__name__} {x} ({", ".join(str(q.lineno) for q in t[-3:])})'); continue
        bpy.context.view_layer.update(); objs = [o for o in col.objects if o.type == 'MESH']; R_, inconnues = fusion(objs, f'parking_{n}', G.MOBILES); tri = {a[1:]: len(o.data.polygons) for a, o in R_.items()}; tout[n] = tri
        if inconnues: defauts.append(f'N{n} : couleurs absentes de la palette : ' + ', '.join(inconnues))
        if tri.get('LOD0', 0) > 70000 or tri.get('LOD1', 0) > 32000:
            lourds = {}
            for o in objs: k_ = o.name.split('.')[0]; lourds[k_] = lourds.get(k_, 0) + sum(len(p.vertices) - 2 for p in o.data.polygons)
            defauts.append(f'N{n} : trop de triangles {tri}. Les plus lourds : ' + ', '.join(f'{a} {b}' for a, b in sorted(lourds.items(), key=lambda q: -q[1])[:5]))
        B, qui = surface(col); defauts += [f'N{n} : {x}' for x in relire(n, B, qui)]
        H = [(h[0].z, qui[h[2]].split('.')[0]) if h[0] else (0, '') for x in np.arange(w, e, .5) for y in np.arange(sud, 5.1, .5) for h in (B.ray_cast(V((x, y, 40)), V((0, 0, -1))),)]
        change = 1. if avant is None else sum(abs(a[0] - b[0]) > .12 or a[1] != b[1] for a, b in zip(H, avant)) / max(1, sum(not {a[1], b[1]} <= {'', 'Sol jardin', 'Eau', 'Reflets'} for a, b in zip(H, avant)))     # part de la surface bâtie, pelouse et bassin à part
        nouveau[n] = round(change * 100, 1)
        if change < .06: defauts.append(f'N{n} : silhouette presque identique au niveau précédent ({change:.1%})')
        avant = H; pts = np.concatenate([np.array([v.co for v in o.data.vertices]) for a, o in R_.items() if a != '_LOD1']); emp = []
        if neuf and (pts[:, 0].min() < w - .6 or pts[:, 0].max() > e + .6 or pts[:, 1].min() < sud - .6): defauts.append(f'N{n} : dépasse du terrain réservé {pts.min(0).round(1).tolist()} {pts.max(0).round(1).tolist()}')
        for a in vf.ANCS[0]:
            q = dict(at=U(a['p']), cap=round(a['cap']) % 360, pose='travail')
            if a.get('t') == 'employe' and all(math.dist(q['at'], b['at']) > .3 for b in emp): emp.append(q)
        fiche['niveaux'][n] = dict(triangles=tri, volume=[[round(float(v), 3) for v in U(pts.min(0))], [round(float(v), 3) for v in U(pts.max(0))]], employes=emp, mobiles=[])
        if 'sans-export' not in ARG: exporter(f'parking_{n}', list(R_.values()))
        for o in R_.values(): bpy.data.objects.remove(o)
        k = len(cols); dx, dy = (k % 2) * L_, -(k // 2) * P_
        for o in col.objects: o.matrix_world = Matrix.Translation((dx, dy, 0)) @ o.matrix_world
        cols.append((n, col, dx, dy))
    if 'n' not in OPT and 'sans-export' not in ARG:
        os.makedirs(FICHES, exist_ok=True); json.dump(fiche, open(FICHES + '/parking.json.part', 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':')); os.replace(FICHES + '/parking.json.part', FICHES + '/parking.json')
        enregistrer('parking')
    if 'vue' in OPT:
        for n, col, dx, dy in cols:
            for _, c, _, _ in cols: c.hide_render = c != col
            vf.COLL[0] = col
            garees = [(p.x, p.y, p.z, -p.cap) for p in choix.niveau(n).places] if neuf else [(x, y, z, 0 if nord else 180) for _, x, y, z, nord in P.T.places(n)]
            for k, (x, y, z, cap) in enumerate(garees):
                if k % 4 != 3:
                    communs.voiture(('corail', 'bleu', 'ivoire', 'jaune', 'turquoise', 'violet')[k % 6], k % 3, at=(x + dx, y + dy, z), yaw=cap)
            trous = [(a + dx, b + dx, c + dy, d + dy) for a, b, c, d in choix.fosses(n)]; q, r = choix.ouest_est(n) if neuf else (-19, 19); fond = choix.sud(n) if neuf else -5
            vue(OPT['vue'] + f'/{OPT.get("nom", "parking")}_{n:02}.png', dx + (q + r) / 2, max(38 if not neuf else 26, r - q + 3), 13 - fond - 5 if neuf else 13, 5, dy + (fond + 7) / 2 + (2 if neuf else 0), trous, 1.31 if neuf else 0)
    print('RESULTAT ' + json.dumps(dict(id='parking', defauts=defauts, triangles=tout, nouveau=nouveau), ensure_ascii=False), flush=True)


def vue(chemin, cx, large, prof, haut, cy=0, trous=(), rapport=0):
    if rapport: large = max(large, (prof * .72 + haut * .7 + 1.5) / (1 / rapport - .15))      # même format pour toutes les vues, sans rien couper
    F = [(-300, 300, -300, 300)]     # le sol, percé là où le modèle descend
    for a, b, c, d in trous: F = [q for w, e, s_, n in F for q in ([(w, e, s_, n)] if a >= e or b <= w or c >= n or d <= s_ else [(w, a, s_, n), (b, e, s_, n), (max(w, a), min(e, b), s_, c), (max(w, a), min(e, b), d, n)])]
    g = bpy.data.meshes.new('sol'); g.from_pydata([p for w, e, s_, n in F for p in ((w, s_, -.02), (e, s_, -.02), (e, n, -.02), (w, n, -.02))], [], [tuple(range(4 * k, 4 * k + 4)) for k in range(len(F))]); m = bpy.data.materials.new('sol'); m.use_nodes = True; next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (*lin(s.C['monde']['sol']), 1); g.materials.append(m); so = bpy.data.objects.new('sol', g); sc.collection.objects.link(so)
    l = bpy.data.lights.new('s', 'SUN'); l.energy = 2.6; l.angle = .05; o = bpy.data.objects.new('s', l); sc.collection.objects.link(o); o.rotation_euler = (math.radians(41), 0, math.radians(55)); w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; n = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); n.inputs[0].default_value = (.55, .60, .70, 1)
    A, h = map(math.radians, CAMERA); c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = large * 1.02; c.clip_end = 700; o2 = bpy.data.objects.new('c', c); sc.collection.objects.link(o2); o2.rotation_euler = (math.pi / 2 - A, 0, -h); W_ = int(OPT.get('px', 1500)); H_ = int(W_ / rapport) if rapport else int(W_ * (prof * .72 + haut * .7 + 1.5) / large + large * .15 * W_ / large)
    o2.location = V((cx, cy, haut * .35)) - V((math.sin(h) * math.cos(A), math.cos(h) * math.cos(A), -math.sin(A))) * 300; sc.camera = o2; r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; r.resolution_x, r.resolution_y = W_, min(H_, 1100); sc.view_settings.view_transform = 'Standard'; r.image_settings.file_format = 'PNG'; r.filepath = chemin
    for m in bpy.data.materials:
        if m.name.startswith('VF eau'):
            b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .3
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; carte = 'METAL' if sys.platform == 'darwin' else 'OPTIX'; p.compute_device_type = carte; p.get_devices(); [setattr(d, 'use', d.type == carte) for d in p.devices]; sc.cycles.device = 'GPU'
    except Exception: sc.cycles.samples = 8
    bpy.ops.render.render(write_still=True); [bpy.data.objects.remove(x) for x in (so, o, o2)]


def communs_():
    voulu = {m for L in themes.decor(CONCEPT['ambiance']).values() for m in L}; absents = sorted(voulu - set(communs.COMMUNS)); L = {k: communs.COMMUNS[k] for k in sorted(voulu & set(communs.COMMUNS))}; L.update(communs.TOUJOURS); tri = {}; s.i = {}
    from escales import choix
    evenement = choix(CONCEPT)["modele"]
    if evenement not in communs.ESCALES:
        raise ValueError(f"Modèle d'événement à créer dans Fabrique/modeles · {evenement}")
    L["escale"] = communs.ESCALES[evenement]
    props = {i.get('monture') for i in CONCEPT['installations'] if i.get('decor3d') == 'boucle'} | {'kart' for i in CONCEPT['installations'] if i.get('decor3d') == 'boucle' and not i.get('monture')}
    props |= {i.get('monture') for i in CONCEPT['installations'] if i.get('mode') == 'circuit'}      # modèles sur mesure compris
    for a in sorted(props - {None}): L[a] = lambda a=a: G.monture(a, s.C['a'])
    L.update({f"bien-{b['id']}": (lambda b=b: communs.bien(b)) for b in CONCEPT.get('biens', [])})      # ce que les visiteurs emportent
    x = 0
    for k, f in L.items():
        col = bpy.data.collections.new(k); sc.collection.children.link(col); vf.COLL[0] = col; vf.ANCS[:] = [[]]; G.MOBILES.clear(); vf.FIGES = 0
        with vf.part(k): f()
        if vf.FIGES: absents.append(f'{k} : {vf.FIGES} personnage(s) figé(s) dans le décor')
        bpy.context.view_layer.update(); R_, inc = fusion([o for o in col.objects if o.type == 'MESH'], k, G.MOBILES); tri[k] = {a[1:]: len(o.data.polygons) for a, o in R_.items()}
        if k == 'escale':
            points = np.array([o.matrix_world @ v.co for o in col.objects if o.type == 'MESH' for v in o.data.vertices])
            low,high = points.min(0),points.max(0)
            if np.any(np.abs(points[:,:2]) > [1.01,2.84]) or low[2] < -.025 or low[2] > .06 or high[2] > 3.4:
                raise ValueError(f"Véhicule hors du quai {low} à {high}")
            if tri[k].get("LOD0", 0) > 16000:
                raise ValueError(f"Alléger le véhicule {tri[k]}")
        if inc: absents.append(f'{k} : couleurs {inc}')
        if any(a.get('t') == 'lecture' for a in vf.ANCS[0]):
            defauts = G.verifier_lecture(*surface(col, eau=True, mobiles=True), vf.ANCS[0], CAMERA)
            absents.extend(f"{k} · {d}" for d in defauts)
        if k == 'point-information':      # jamais améliorable : il doit être fini dès l'ouverture, et tenir dans l'emprise réservée
            P = np.array([o.matrix_world @ v.co for o in col.objects if o.type == 'MESH' for v in o.data.vertices]); bas, haut = P.min(0), P.max(0); mats = {m.name for o in col.objects if o.type == 'MESH' for m in o.data.materials if m}
            if np.any(np.maximum(-bas[:2], haut[:2]) > np.array(OFFICE[:2]) / 2 + .75) or haut[2] > OFFICE[2] + .6: absents.append(f"l'office sort de son emprise : {bas.round(2)} à {haut.round(2)}")
            if haut[2] < 3.2 or min(haut[:2] - bas[:2]) < 4 or tri[k].get('LOD0', 0) < 1200: absents.append(f"l'office n'est pas un vrai bâtiment : {(haut - bas).round(1)} m, {tri[k].get('LOD0', 0)} triangles. Écrire murs, porte, fenêtres et toit en volume (atelier/offices.py)")
        if k in CONCEPT['ambiance'].get('decor', {}).get('repere', []):      # la carte et la forêt réservent ce rayon
            large = max((math.hypot(*(o.matrix_world @ v.co)[:2]) for o in col.objects if o.type == 'MESH' for v in o.data.vertices), default=0)
            if large > TAILLES['repere'][0] + .3: absents.append(f"{k} : rayon de {large:.1f} m, {TAILLES['repere'][0]:.0f} m au plus")
        if 'sans-export' not in ARG: exporter(k, list(R_.values()))
        for o in R_.values(): bpy.data.objects.remove(o)
        for o in col.objects: o.matrix_world = Matrix.Translation((x, 0, 0)) @ o.matrix_world
        x += 3 if k not in ('navette', 'chantier', 'escale') else 6
    if 'sans-export' not in ARG: enregistrer('communs')
    if 'vue' in OPT: vue(OPT['vue'] + '/communs.png', x / 2, x, 6, 5)
    print('RESULTAT ' + json.dumps(dict(id='communs', defauts=[f'élément de décor inconnu : {a}' for a in absents], triangles=tri), ensure_ascii=False), flush=True)


def personnages():
    """une pièce par articulation ; le jeu applique les poses. Tenue de ville et tenue du parc pour les mêmes visages."""
    from kit import JOINTS, POSES, membre
    from bpy_extras.io_utils import axis_conversion
    C_ = Matrix.Rotation(-math.pi / 2, 4, 'X'); G_ = axis_conversion(to_forward='Z', to_up='Y').to_4x4(); tri = {}; os.makedirs(SORTIE, exist_ok=True); bain = any(i.get('tenue') == 'maillot' for i in CONCEPT['installations']); x = 0
    import habitants
    L = habitants.garde_robe(s.C, bain, [(i['id'], i['metier']) for i in CONCEPT['installations'] if i.get('metier')])
    for nom, f in L:
        E_ = {}; n_ = 0
        for j, (par, o) in JOINTS.items():
            vf.PILE.append(vf.Buf()); f(j); bf = vf.PILE.pop(); me = bpy.data.meshes.new(f'{nom}_{j}')
            if bf.v:
                me.from_pydata([tuple(v) for v in bf.v], [], bf.f); me.materials.append(matiere('Palette')); me.polygons.foreach_set('use_smooth', bf.s); uv = me.uv_layers.new(name='UVMap')
                for g, c in zip(me.polygons, bf.m):
                    for l in g.loop_indices: uv.data[l].uv = CEL[c]
                me.transform(C_); me.update(); n_ += sum(len(g.vertices) - 2 for g in me.polygons)
            ob = bpy.data.objects.new(j, me); sc.collection.objects.link(ob); E_[j] = ob; ob.location = C_ @ V(o)
            if par: ob.parent = E_[par]
        rac = bpy.data.objects.new('Corps', None); rac.matrix_world = G_.inverted(); sc.collection.objects.link(rac); E_['Hip'].parent = rac; E_['Corps'] = rac; bpy.context.view_layer.update()
        if 'sans-export' not in ARG: exporter(nom, list(E_.values()), bake=False)
        tri[nom] = n_
        for o in E_.values(): o.name = f'{nom}.{o.name.split(".")[0]}'
        rac.matrix_world = Matrix.Translation((x, 0, 0)) @ C_.inverted(); x += 1.2

    def quat(e):
        q = Euler([math.radians(a) for a in e]).to_quaternion(); return [round(v, 4) for v in (q.x, -q.z, q.y, q.w)]     # Blender -> Unity, regard +Z
    noms = list(JOINTS); d = dict(articulations=[dict(nom=j, parent=noms.index(p) if p else -1, x=round(-o[0], 4), y=round(o[2], 4), z=round(-o[1], 4)) for j, (p, o) in JOINTS.items()], poses=[dict(nom=k, rotations=[c for j in noms for c in quat(P.get(j, (0, 0, 0)))]) for k, P in POSES.items()])
    if 'sans-export' not in ARG:
        os.makedirs(FICHES, exist_ok=True); json.dump(d, open(FICHES + '/personnages.json.part', 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':')); os.replace(FICHES + '/personnages.json.part', FICHES + '/personnages.json')
        enregistrer('personnages')
    print('RESULTAT ' + json.dumps(dict(id='personnages', defauts=[], triangles=tri)), flush=True)


def isoler():
    """Un nouveau fichier par modèle du lot, sans références au précédent dans le noyau."""
    global sc
    vf.CACHE.clear(); vf._m.clear(); vf.FT[0] = None; vf.COLL[0] = None
    vf.PILE[:] = [vf.Buf()]; vf.MOD[0] = 0; vf.ANCS[:] = [[]]; vf.APPUIS.clear()
    G.PLACES.clear(); G.MOBILES.clear()
    s.i = {}; s.l = s.p = s.F = s.E = s.X = s.n = s.k = s.v = s.h = 0
    if 'FINISHED' not in bpy.ops.wm.read_factory_settings(use_empty=True) or len(bpy.data.objects):
        raise RuntimeError('La scène Blender du modèle précédent n’a pas été vidée')
    sc = bpy.context.scene


PAR_ID = {i['id']: i for i in CONCEPT['installations']}
if OPT.get('palette') or ('palette' in ARG and 'palette' not in PAR_ID) or not os.path.exists(JEU + '/Assets/Jeu/Textures/Palette.png'):
    palette()
lot = [a for a in ARG[1:] if a in PAR_ID or a in ('communs', 'personnages', 'parking')]
for index, a in enumerate(lot):
    if index: isoler()
    bpy.ops.preferences.addon_enable(module='io_scene_fbx')
    if 'vue' in OPT: bpy.ops.preferences.addon_enable(module='cycles')
    random.seed(0)
    s.C = TEINTES
    if a == 'communs': communs_()
    elif a == 'personnages': personnages()
    elif a == 'parking': parking()
    elif a in PAR_ID:
        i = PAR_ID[a]
        if i.get('decor3d') not in G.GABARITS: print('RESULTAT ' + json.dumps(dict(id=a, defauts=[f"gabarit inconnu : {i.get('decor3d')} ; choisir parmi {', '.join(sorted(G.GABARITS))} ou écrire Fabrique/modeles/{a}.py"], triangles={}), ensure_ascii=False), flush=True)
        else: batiment(i)
