"""Kit restauration : contrôles mesurés sur le .blend enregistré, sans le modifier.
blender -b KR_Bibliotheque_Restauration.blend --python-exit-code 3 --python controles.py -- RAPPORT.json [assemblage ...]

raccords   : sections jointives des couvertures, rives, pignons et façades, travée répétée, échanges
geometrie  : volumes fermés, normales, maillages partagés, pose au sol, volumes qui se croisent
trajets    : gabarit de 0,25 m de rayon et 1,80 m de haut, files pleines, quatre orientations"""
import sys, os, json, math, heapq, itertools
ICI = os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python') + 1]))
sys.path.insert(0, ICI); sys.dont_write_bytecode = True
import bpy, bmesh
import numpy as np
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
import noyau, assemblages as A
from pieces import PIECES

RAYON, HAUTEUR, PAS = .25, 1.80, .08
SOL_MAX = noyau.SOL
FOULEE = .10         # plus haute marche admise sur un trajet
SOLS = ('Dalle_4x4', 'Plancher_4x4', 'Chemin_2x2')
piece_de = lambda o: o.data.name[3:]

def monde(objets, m=Matrix()):
    vs, fs = [], []
    for o in objets:
        k = len(vs); q = m @ o.matrix_world
        vs += [q @ v.co for v in o.data.vertices]; fs += [tuple(k + i for i in p.vertices) for p in o.data.polygons]
    return BVHTree.FromPolygons(vs, fs)

# ------------------------------------------------------------------ géométrie des pièces
def ilots(me):
    pere = list(range(len(me.vertices)))
    def r(i):
        while pere[i] != i:
            pere[i] = pere[pere[i]]; i = pere[i]
        return i
    for e in me.edges:
        pere[r(e.vertices[0])] = r(e.vertices[1])
    g = {}
    for p in me.polygons:
        g.setdefault(r(p.vertices[0]), []).append(p)
    return g.values()

def geometrie():
    defauts = []
    for nom, p in PIECES.items():
        o = bpy.data.objects['KR_' + nom]; me = o.data
        b = bmesh.new(); b.from_mesh(me)
        ouvertes = sum(not e.is_manifold for e in b.edges); plates = sum(f.calc_area() < 1e-7 for f in b.faces); b.free()
        if ouvertes or plates: defauts.append(f'{nom} : {ouvertes} arêtes ouvertes, {plates} faces nulles')
        for il in ilots(me):
            vol = sum(me.vertices[q.vertices[0]].co.dot(me.vertices[q.vertices[i]].co.cross(me.vertices[q.vertices[i + 1]].co)) for q in il for i in range(1, len(q.vertices) - 1)) / 6
            if vol <= 1e-9: defauts.append(f'{nom} : volume retourné ou nul {vol:.2e}')
        if min(v.co.z for v in me.vertices) < -1e-6 and p.pivot != 'objet': defauts.append(f'{nom} : passe sous le sol')
        if tuple(round(s, 6) for s in o.scale) != (1, 1, 1): defauts.append(f'{nom} : échelle {tuple(o.scale)}')
    return defauts

# ------------------------------------------------------------------ raccords
def tranche(nom, axe, valeur):
    """Sommets d'une pièce posés sur un plan de trame, projetés dans ce plan."""
    me = bpy.data.objects['KR_' + nom].data; k = 'xy'.index(axe)
    return {(round(v.co[1 - k], 4), round(v.co.z, 4)) for v in me.vertices if abs(v.co[k] - valeur) < 1e-5}

def raccords():
    """Les pièces d'une même famille ont-elles exactement la même section au plan de contact ?"""
    d, faits = [], []
    def ok(cond, texte):
        (faits if cond else d).append(texte)
    for nom in ('Dalle_4x4', 'Plancher_4x4', 'Toit_2P_4x4', 'Verriere_4x4', 'Couverture_Legere_4x4', 'Rive_Egout_2P_4', 'Rive_Egout_Toile_4', 'Cheneau_2P_4', 'Cheneau_Toile_4', 'Solin_2P_4', 'Solin_Toile_4'):
        g, dr = tranche(nom, 'x', -2), tranche(nom, 'x', 2)
        ok(bool(g) and g == dr, f'{nom} répétée : sections gauche et droite identiques ({len(g)} points)')
    toit = tranche('Toit_2P_4x4', 'x', 2)
    # pignon : local x devient la portée du toit. Le débord doit reprendre le profil extérieur de la travée
    for toitn, pig, fam in (('Toit_2P_4x4', 'Pignon_2P_4', '2P'), ('Couverture_Legere_4x4', 'Pignon_Toile_4', 'Toile')):
        t = {q for q in tranche(toitn, 'x', 2) if abs(q[0]) < 1.87 or q[1] > 3.2901}
        t = {q for q in t if not (abs(abs(q[0]) - 1.88) < 1e-3)}
        p = tranche(pig, 'y', 0)
        ok(t <= p, f'{pig} reprend le profil de {toitn} ({len(t)} points)')
        # égout : même arête de contact en y = -2 (travée) et y = 0 (rive)
        prof = noyau_profil(fam); u = prof.dessous(2)
        bas_t = [v.co for v in bpy.data.objects['KR_' + toitn].data.vertices if abs(v.co.y + 2) < 1e-5 and v.co.z > 3.25]
        bas_r = [v.co for v in bpy.data.objects[f'KR_Rive_Egout_{fam}_4'].data.vertices if abs(v.co.y) < 1e-5 and v.co.z > 3.25]
        zt, zr = min(c.z for c in bas_t), min(c.z for c in bas_r)
        ht, hr = max(c.z for c in bas_t), max(c.z for c in bas_r)
        ok(abs(zt - zr) < 1e-5 and hr <= ht + 1e-5 and ht - hr < .051, f'Rive_Egout_{fam}_4 : dessous aligné, recouvrement de {1000 * (ht - hr):.0f} mm')
        for s, x in (('G', 0), ('D', 0)):
            a, r = tranche(f'Angle_Rive_{fam}_{s}', 'x', 0), tranche(f'Rive_Egout_{fam}_4', 'x', 2)
            sab = {q for q in r if q[0] > -.121 and q[1] < 3.2901 or abs(q[0] + .12) < 1e-3}
            ok(r - sab <= a, f'Angle_Rive_{fam}_{s} prolonge la rive ({len(r - sab)} points)')
    ok({q for q in tranche('Verriere_4x4', 'x', 2) if abs(q[0]) == 2 and q[1] < 3.31} <= toit | {(-2., 3.2), (2., 3.2), (-2., 3.3), (2., 3.3)}, 'Verriere_4x4 : mêmes appuis que Toit_2P_4x4')
    # façades : même encombrement entre poteaux, donc échange libre
    for n, p in PIECES.items():
        if p.famille == 'Facades':
            vs = [v.co for v in bpy.data.objects['KR_' + n].data.vertices]
            x0, x1 = min(v.x for v in vs), max(v.x for v in vs); z0, z1 = min(v.z for v in vs), max(v.z for v in vs)
            ok(abs(x0 + 1.88) < 1e-4 and abs(x1 - 1.88) < 1e-4 and abs(z0 - .06) < 1e-4 and z1 <= 2.9601 and max(v.y for v in vs) < .1201,
               f'{n} : largeur 3,76 m, pied à 0,06 m, tête à {z1:.2f} m')
            f = {k: tuple(round(c, 3) for c in bpy.data.objects[f'KR_{n}/{k}'].location) for k in ('R_Bord_G', 'R_Bord_D')}
            ok(f == {'R_Bord_G': (-2, 0, 0), 'R_Bord_D': (2, 0, 0)}, f'{n} : raccords de bord communs')
    return d, faits
def noyau_profil(f):
    import pieces
    return pieces.P2 if f == '2P' else pieces.PT

def trous(objets, base, x0, x1, y0, y1):
    """Rayons verticaux tous les 5 cm : cherche un jour dans une couverture assemblée."""
    b = monde(objets, base)
    P = [(x, y) for x in np.arange(x0 + .013, x1, .05) for y in np.arange(y0 + .013, y1, .05)]
    return [(round(float(x), 2), round(float(y), 2)) for x, y in P if b.ray_cast(V((x, y, 20)), V((0, 0, -1)))[0] is None]

# ------------------------------------------------------------------ volumes qui se croisent
ADMIS = [   # contacts voulus : pièces embouties l'une dans l'autre par construction
    ({'Poteau'}, set(SOLS)),                                   # le poteau traverse le sol
    ({'Contrefiches_4'}, {'Poteau', 'Poutre_4'}),              # abouts assemblés
    ({'Enseigne_Support'}, {'Facade_Baie_Refuge_4', 'Facade_Baie_Aqua_4', 'Rehausse_4'}),   # bras fixés dans le bardage
    ({'Parasol'}, {'Table_Carree'}), ({'Cheminee_Refuge'}, {'Toit_2P_4x4'}),
    ({'Garde_Corps_2', 'Garde_Corps_Fin'}, {'Plancher_4x4', 'Chemin_2x2', 'Garde_Corps_2'}),
    ({'Garde_Corps_Travee_4', 'Garde_Corps_Passage_4'}, {'Plancher_4x4', 'Dalle_4x4', 'Chemin_2x2'}),
    ({'Solin_2P_4', 'Cheneau_2P_4', 'Solin_Toile_4', 'Cheneau_Toile_4', 'Cheneau_Fin_2P', 'Cheneau_Fin_Toile'}, {'Toit_2P_4x4', 'Verriere_4x4', 'Couverture_Legere_4x4', 'Rehausse_4', 'Rehausse_Poteau', 'Pignon_2P_4', 'Pignon_Toile_4'}),
    ({'Rehausse_4', 'Rehausse_Poteau'}, {'Toit_2P_4x4', 'Couverture_Legere_4x4', 'Pignon_2P_4', 'Pignon_Toile_4'}),
]
def admis(a, b):
    return any((a in p and b in q) or (b in p and a in q) for p, q in ADMIS)
def croisements(objets, r=.004):
    """Rétrécit chaque pièce de 4 mm vers le centre de ses volumes, pour ignorer les simples contacts."""
    arbres = []
    for o in objets:
        me, vs, fs = o.data, [], []
        for il in ilots(me):
            ids = sorted({i for p in il for i in p.vertices}); P = [o.matrix_world @ me.vertices[i].co for i in ids]
            lo, hi = [V([f(p[k] for p in P) for k in range(3)]) for f in (min, max)]; c = (lo + hi) / 2; e = (hi - lo) / 2
            q = [V([c[k] + (p[k] - c[k]) * max(.05, 1 - r / max(e[k], 1e-6)) for k in range(3)]) for p in P]
            n = {i: len(vs) + j for j, i in enumerate(ids)}; vs += q; fs += [tuple(n[i] for i in p.vertices) for p in il]
        lo, hi = [V([f(p[k] for p in vs) for k in range(3)]) for f in (min, max)]
        arbres.append((o, BVHTree.FromPolygons(vs, fs), lo, hi))
    res = {}
    for (a, ta, la, ha), (b, tb, lb, hb) in itertools.combinations(arbres, 2):
        if any(la[k] > hb[k] or lb[k] > ha[k] for k in range(3)): continue
        if ta.overlap(tb):
            k = tuple(sorted((piece_de(a), piece_de(b))))
            if not admis(*k): res.setdefault(k, []).append((a.name.split('/')[-1], b.name.split('/')[-1]))
    return res

# ------------------------------------------------------------------ trajets
class Terrain:
    """Dégagement horizontal du gabarit sur une grille de 8 cm.
    Les points sont donnés dans le repère du bâtiment, les mesures se font sur les maillages placés dans le monde."""
    def __init__(s, objets, pose, base):
        s.m, s.gens = pose, []
        s.bvh = monde([o for o in objets if piece_de(o) not in SOLS], pose @ base)
        s.sol = monde([o for o in objets if piece_de(o) in SOLS], pose @ base)
        s.nx, s.ny = int(14 / PAS) + 1, int(17 / PAS) + 1
        s.H = [SOL_MAX + RAYON + (HAUTEUR - 2 * RAYON) * i / 6 for i in range(7)]
        s.d = np.array([[s.degagement(*s.xy(i, j)) for j in range(s.ny)] for i in range(s.nx)], np.float32)
    def xy(s, i, j): return -7 + i * PAS, -8.5 + j * PAS
    def ij(s, x, y): return round((x + 7) / PAS), round((y + 8.5) / PAS)
    def altitude(s, x, y):
        # décalé de quelques millimètres : un rayon exactement sur le joint de deux dalles passe entre les deux
        h = s.sol.ray_cast(s.m @ V((x + .0041, y + .0027, 2.)), V((0, 0, -1)), 5)
        return None if h[0] is None else h[0].z
    def degagement(s, x, y):
        if s.altitude(x, y) is None: return 0.     # on ne marche que sur les sols du bâtiment
        d = 1.2
        for z in s.H:
            h = s.bvh.find_nearest(s.m @ V((x, y, z)), d)
            if h[0] is not None: d = min(d, h[3])
        for gx, gy in s.gens: d = min(d, math.hypot(x - gx, y - gy) - RAYON)
        return max(0., d)
    def remplir_files(s, gens):
        """Chaque personne en attente devient un obstacle pour ceux qui repartent."""
        s.gens = gens
        X, Y = np.meshgrid(-7 + np.arange(s.nx) * PAS, -8.5 + np.arange(s.ny) * PAS, indexing='ij')
        for gx, gy in gens: s.d = np.minimum(s.d, np.maximum(0, np.hypot(X - gx, Y - gy) - RAYON))
    def arbre(s, a):
        """Dijkstra depuis un point, avec une préférence pour le milieu des passages."""
        A_ = s.ij(*a); dist, pere, tas, D = {A_: 0.}, {}, [(0., A_)], s.d.tolist()
        while tas:
            c, n = heapq.heappop(tas)
            if c > dist[n]: continue
            for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                i, j = n[0] + di, n[1] + dj
                if not (0 <= i < s.nx and 0 <= j < s.ny) or D[i][j] < RAYON: continue
                k = c + PAS * math.hypot(di, dj) * (1 + 1.5 * max(0., .55 - D[i][j]))
                if k < dist.get((i, j), 1e9): dist[i, j] = k; pere[i, j] = n; heapq.heappush(tas, (k, (i, j)))
        return a, dist, pere
    def chemin(s, arbre, b):
        """Du départ de l'arbre jusqu'à b, tendu au plus droit sans perdre de dégagement."""
        a, dist, pere = arbre; n = s.ij(*b)
        if n not in dist: return None
        L = [n]
        while L[-1] in pere: L.append(pere[L[-1]])
        P = [a] + [s.xy(*n) for n in L[::-1][1:-1]] + [b]; e = [float(s.d[s.ij(*p)]) for p in P]
        T, i = [P[0]], 0
        while i < len(P) - 1:
            j = len(P) - 1
            while j > i + 1 and s.libre(P[i], P[j]) < max(RAYON + .03, min(.40, min(e[i:j + 1]))): j -= 1
            T.append(P[j]); i = j
        return T
    def libre(s, a, b, exact=False):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / (.03 if exact else .06)))
        f = s.degagement if exact else (lambda x, y: float(s.d[s.ij(x, y)]))
        return min(f(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n + 1))
    def trace(s, T): return min(s.libre(p, q, True) for p, q in zip(T, T[1:]))
    def marche(s, T):
        z = [s.altitude(a[0] + (b[0] - a[0]) * k / 40, a[1] + (b[1] - a[1]) * k / 40) for a, b in zip(T, T[1:]) for k in range(41)]
        return 9. if None in z else max(abs(p - q) for p, q in zip(z, z[1:]))
    def largeur(s, p):
        """Largeur libre à travers un passage nommé, files pleines."""
        c = math.radians(p[3]); dx, dy, l = math.cos(c), -math.sin(c), 0.
        for k in (-1, 1):
            q = 0.
            while q < 3:
                x, y = p[0] + k * dx * q, p[1] + k * dy * q
                if s.altitude(x, y) is None or any(s.bvh.find_nearest(s.m @ V((x, y, z)), .02)[0] is not None for z in s.H) or any(math.hypot(x - a, y - b) < RAYON for a, b in s.gens): break
                q += .02
            l += q
        return round(l, 2)

def trajets(objets, reperes, pose, base, plan):
    defauts, res = [], {'files': {}, 'assises': {}, 'parcours': [], 'passages': {}}
    t = Terrain(objets, pose, base)
    files = {f['num']: f['places'] for f in plan.files}
    def juger(titre, T, seuil=RAYON):
        l = t.trace(T)
        if l < seuil: defauts.append(f'{titre} : {l:.2f} m de dégagement')
        if t.marche(T) > FOULEE: defauts.append(f'{titre} : marche trop haute')
        return round(l, 3)
    for num, places in files.items():
        T = [A.ENTREES[num], *places[::-1]]
        res['files'][num] = juger(f'file {num}', T)
        res['parcours'].append(dict(nom=f'entree-commande-{num}', sorte='file', points=T))
    t.remplir_files([p for f in files.values() for p in f])
    sortie = t.arbre(A.SORTIE)
    for num, places in files.items():
        s = -1 if places[0][0] > 0 else 1
        c = (places[0][0] + s * .60, places[0][1])       # un pas de côté après la commande
        depart = t.arbre(c)
        for ident in plan.assises:
            r = reperes['R_Assise_' + ident]; i0, j0 = t.ij(*r[:2]); k = int(.9 / PAS)
            # place debout la plus proche du siège, atteinte depuis le comptoir et reliée à la sortie
            C = sorted((math.dist(t.xy(i, j), r[:2]), t.xy(i, j)) for i in range(i0 - k, i0 + k + 1) for j in range(j0 - k, j0 + k + 1) if (i, j) in depart[1] and (i, j) in sortie[1])
            if not C: defauts.append(f'assise {ident} inaccessible depuis le comptoir {num}'); continue
            d, p = C[0]; aller, retour = t.chemin(depart, p), t.chemin(sortie, p)[::-1]
            l = min(juger(f'comptoir {num} vers {ident}', aller, RAYON - .01), juger(f'{ident} vers sortie', retour, RAYON - .01))
            if d > .80: defauts.append(f'assise {ident} : place debout à {d:.2f} m')
            res['assises'].setdefault(ident, dict(approche=[round(v, 2) for v in p], distance=round(d, 2), degagement=l))
            if ident[-1] == ('D' if num == '01' else 'A'):      # un tracé par table et par comptoir sur la vue de dessus
                res['parcours'].append(dict(nom=f'commande-{num}-{ident}', sorte='tables', points=[places[0], *aller]))
                if num == '01': res['parcours'].append(dict(nom=f'{ident}-sortie', sorte='sortie', points=retour))
    for n, p in reperes.items():
        if n.startswith('R_Passage'):
            # le milieu du passage doit être atteint à pied : au coeur d'un volume épais, aucune surface n'est proche
            res['passages'][n] = t.largeur(p) if t.ij(*p[:2]) in sortie[1] else 0.
            if res['passages'][n] < 1.: defauts.append(f"{n} : {res['passages'][n]:.2f} m de large")
    res['degagement_min'] = min((a['degagement'] for a in res['assises'].values()), default=0)
    return defauts, res

# ------------------------------------------------------------------ assemblages
def assemblage(b, h):
    nom = f'KR_{b}_{h}'; racine = bpy.data.objects[nom]; col = bpy.data.collections[nom]
    plan = A.plan(b, h); objets = [o for o in col.objects if o.type == 'MESH']; base = racine.matrix_world.inverted()
    rap, defauts = {}, []
    # repères relevés depuis le modèle, comparés au plan
    rel = {}
    for o in col.objects:
        if o.type == 'EMPTY' and '/R_' in o.name:
            q = base @ o.matrix_world; rel[o.name.split('/')[-1]] = [round(v, 3) + 0. for v in q.translation] + [round(-math.degrees(q.to_euler().z)) % 360]
    for k, p in plan.reperes.items():
        if k not in rel or any(abs(a - c) > 1e-3 for a, c in zip(rel[k], p)): defauts.append(f'repère {k} : {rel.get(k)} au lieu de {p}')
    # une assise par repère, posée sur un vrai siège
    bvh = monde([o for o in objets if piece_de(o) in ('Chaise', 'Banc_2m4')], base)
    for k, p in rel.items():
        if k.startswith('R_Assise'):
            z = bvh.ray_cast(V((p[0], p[1], .95)), V((0, 0, -1)))[0]
            if z is None or abs(z.z - p[2]) > .002: defauts.append(f'{k} ne repose sur aucun siège')
    n = {k: sum(piece_de(o) == k for o in objets) for k in ('Chaise', 'Banc_2m4')}
    if len(plan.assises) != n['Chaise'] + 4 * n['Banc_2m4']: defauts.append('assises et sièges différents')
    P = [base @ (o.matrix_world @ v.co) for o in objets for v in o.data.vertices]
    rap['boite'] = [[round(f(p[i] for p in P), 2) for i in range(3)] for f in (min, max)]
    e, (lo, hi) = A.EMPRISE, rap['boite']
    if not (e[0] <= lo[0] and hi[0] <= e[1] and e[2] <= lo[1] and hi[1] <= e[3]): defauts.append(f'hors emprise {lo} {hi}')
    if lo[2] < -1e-3 or racine.matrix_world.translation.z: defauts.append('pivot ou base hors du sol')
    x = croisements(objets)
    rap['croisements'] = {' x '.join(k): len(v) for k, v in x.items()}
    defauts += [f'{k[0]} croise {k[1]} ({len(v)}) : {v[0]}' for k, v in x.items()]
    toit = [o for o in objets if o.parent.name.endswith('/Toiture') or piece_de(o) in ('Poutre_4', 'Poteau')]
    pergola = any(piece_de(o) == 'Pergola_4x4' for o in objets)
    X = [x for x, y in plan.travees]; Y = [y for x, y in plan.travees]
    zones = [(min(X) - 2, max(X) + 2 - (4 if pergola else 0), min(Y) - 2, max(Y) + 2)] + ([(2.16, 5.84, .16, 3.84)] if pergola else [])
    tr = [q for z in zones for q in trous(toit, base, *z)]
    if tr: defauts.append(f'toiture : {len(tr)} jours, premier en {tr[0]}')
    rap.update(assises=len(plan.assises), files=len(plan.files), objets=len(objets), maillages=len({o.data.name for o in objets}),
               triangles=sum(len(p.vertices) - 2 for o in objets for p in o.data.polygons), reperes=rel, orientations={})
    for a in (0, 90, 180, 270):
        # position quelconque dans le parc : la rotation se fait autour du pivot commun
        pose = Matrix.Translation((37.3, -21.6, 0)) @ Matrix.Rotation(math.radians(a), 4, 'Z')
        d, r = trajets(objets, rel, pose, base, plan)
        defauts += [f'{a} degrés · {q}' for q in d]
        rap['orientations'][a] = {k: r[k] for k in ('files', 'passages', 'degagement_min')}
        if a == 0: rap['acces'], rap['parcours'] = r['assises'], r['parcours']
    return defauts, rap

def essai(n, h):
    """Travée répétée, façades échangées, couvertures remplacées : ni jour ni volume qui se croise."""
    nom = f'KR_Essai_{n}_{h}'; base = bpy.data.objects[nom].matrix_world.inverted()
    objets = [o for o in bpy.data.collections[nom].objects if o.type == 'MESH']; plan = A.essai(n, h)
    X, Y = zip(*plan.travees)
    t = trous([o for o in objets if o.parent.name.endswith('/Toiture')], base, min(X) - 2.1, max(X) + 2.1, min(Y) - 2.1, max(Y) + 2.1)
    x = croisements(objets)
    return ([f'{len(t)} jours, premier en {t[0]}'] if t else []) + [f'{k[0]} croise {k[1]} : {v[0]}' for k, v in x.items()], dict(travees=len(plan.travees), pieces=len(objets), jours=len(t), croisements=len(x))

if __name__ == '__main__':
    ARG = sys.argv[sys.argv.index('--') + 1:]; OPTIONS = [a for a in ARG if a == 'obstacle']; ARG = [a for a in ARG if a not in OPTIONS]
    bpy.context.view_layer.update()
    R, D = {}, []
    if ARG[1:] in ([], ['pieces']):
        g = geometrie(); d, faits = raccords()
        R['pieces'] = dict(nombre=len(PIECES), defauts=g + d, raccords_verifies=faits); D += g + d
        for n, h in A.ESSAIS:
            d, r = essai(n, h); R['pieces'][f'essai_{n}_{h}'] = r; R['pieces']['defauts'] += d; D += [f'essai {n} {h} · {q}' for q in d]
    if 'obstacle' in OPTIONS:      # contre-épreuve : un comptoir en travers de la salle doit faire échouer le contrôle
        o = bpy.data.objects.new('KR_Kiosque_Refuge/Obstacle', bpy.data.objects['KR_Comptoir_Droit_1m5'].data)
        c = bpy.data.collections['KR_Kiosque_Refuge']; c.objects.link(o); o.parent = bpy.data.objects['KR_Kiosque_Refuge/Mobilier']
        o.location = (-1.0, -5.9, .06); bpy.context.view_layer.update()
    for b in A.BATIMENTS:
        for h in noyau.HABILLAGES:
            if len(ARG) < 2 or b + h in ARG[1:]:
                d, r = assemblage(b, h); r['defauts'] = d; R[f'{b}_{h}'] = r; D += [f'{b} {h} · {q}' for q in d]
    os.makedirs(os.path.dirname(os.path.abspath(ARG[0])), exist_ok=True)
    json.dump(R, open(ARG[0], 'w', encoding='utf8'), ensure_ascii=False, indent=1)
    print('CONTROLE', len(D), 'défauts'); [print(' -', q) for q in D[:40]]
