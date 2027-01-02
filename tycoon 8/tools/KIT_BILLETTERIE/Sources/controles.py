"""Kit billetterie : contrôles mesurés sur le .blend enregistré, sans le modifier.
blender -b KB_Bibliotheque_Billetterie.blend --python-exit-code 3 --python controles.py -- RAPPORT.json pieces|NOM_DU_BATIMENT [obstacle]

pieces    : volumes fermés, pièces reprises identiques au kit restauration, sections jointives, échanges, bancs d'essai
bâtiment  : repères, emprise, croisements, trajets files vides et pleines, roulement à la caisse, passages, visibilité,
            dans les quatre orientations. Gabarit de 0,25 m de rayon et 1,80 m de haut.
obstacle  : contre-épreuve, une jardinière dans le passage et un guichet avancé doivent faire échouer le contrôle"""
import sys, os, json, math, itertools
sys.path.insert(0, os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python') + 1])))
sys.dont_write_bytecode = True
import bpy, bmesh
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
from socle import kr, KR, REPRISES, PIECES, complet
import pieces_billetterie as PB, plans as A
C = kr('controles')      # ilots, monde, croisements

RAYON, HAUTEUR, VITESSE = .25, 1.80, 1.2
SOLS = ('Dalle_4x4', 'Chemin_2x2', 'Dalle_2x2', 'Allee_Bord_2x2', 'Allee_2x2', 'Allee_Fleche_2x2')
piece_de = C.piece_de
RIVES = {'Auvent_Toile_2', 'Auvent_Verre_2', 'Auvent_Angle', 'Auvent_Fin_G', 'Auvent_Fin_D', 'Lambrequin_2', 'Lambrequin_Angle', 'Lambrequin_Fin_G', 'Lambrequin_Fin_D'}
TOITS = {'Toit_Chapiteau_2x2', 'Toit_Chapiteau_4x4', 'Toit_Passage_2x2'}
BARRES = {'Barriere_2', 'Barriere_1', 'Barriere_Angle', 'Barriere_Potelet'}
C.ADMIS = [     # contacts voulus : pièces embouties l'une dans l'autre par construction
    ({'Poteau'}, set(SOLS)), ({'Mat_Portique', 'Rehausse_Poteau'}, RIVES | TOITS), ({'Rehausse_4'}, TOITS),     # le mât traverse le coin du toit et de la rive
    ({'Enseigne_Support_Toit'}, RIVES | TOITS), (BARRES, BARRES | set(SOLS)), ({'Fanion'}, TOITS | {'Mat_Portique'}),
    ({'Guichet_2', 'Guichet_Ferme_2', 'Paroi_Vitree_2', 'Paroi_Pleine_2', 'Paroi_Porte_2', 'Passage_2', 'Passage_Ferme_2'}, set(SOLS))]     # pied scellé dans la dalle

# ------------------------------------------------------------------ pièces et raccords
def sections(nom, axe, valeur, zmin=-9.):
    k = 'xy'.index(axe)
    return {(round(v.co[1 - k], 4), round(v.co.z, 4)) for v in bpy.data.objects[complet(nom)].data.vertices if abs(v.co[k] - valeur) < 1e-5 and v.co.z > zmin}
def bornes(nom):
    vs = [v.co for v in bpy.data.objects[complet(nom)].data.vertices]
    return [[round(f(v[i] for v in vs), 4) for i in range(3)] for f in (min, max)]

def pieces():
    d, faits = [], []
    def ok(c, t): (faits if c else d).append(t)
    noms = PB.MIENNES + list(REPRISES)
    for nom in noms:
        me = bpy.data.objects[complet(nom)].data; b = bmesh.new(); b.from_mesh(me)
        ouv = sum(not e.is_manifold for e in b.edges); nul = sum(f.calc_area() < 1e-7 for f in b.faces); b.free()
        if ouv or nul: d.append(f'{nom} : {ouv} arêtes ouvertes, {nul} faces nulles')
        for il in C.ilots(me):
            vol = sum(me.vertices[q.vertices[0]].co.dot(me.vertices[q.vertices[i]].co.cross(me.vertices[q.vertices[i + 1]].co)) for q in il for i in range(1, len(q.vertices) - 1)) / 6
            if vol <= 1e-9: d.append(f'{nom} : volume retourné ou nul')
        if bornes(nom)[0][2] < -1e-6 and PIECES[nom].pivot != 'objet': d.append(f'{nom} : passe sous le sol')
    faits.append(f'{len(noms)} pièces : volumes fermés, normales vers l’extérieur, rien sous le sol')
    # pièces reprises : mêmes sommets que dans la bibliothèque publiée du kit restauration
    with bpy.data.libraries.load(os.path.join(KR, 'KR_Bibliotheque_Restauration.blend'), link=True) as (src, dst): dst.meshes = [n for n in src.meshes if n[3:] in REPRISES]
    lies = {m.name: m for m in bpy.data.meshes if m.library}
    for n in REPRISES:
        a, b = bpy.data.objects['KR_' + n].data, lies.get('KR_' + n); s = lambda m: sorted(tuple(round(c, 5) for c in v.co) for v in m.vertices)
        ok(b is not None and s(a) == s(b) and len(a.polygons) == len(b.polygons), f'KR_{n} : identique au kit restauration, {bornes(n)}')
    # répétition : même section aux deux bouts
    for n in ('Auvent_Toile_2', 'Auvent_Verre_2', 'Lambrequin_2', 'Allee_Bord_2x2', 'Allee_2x2', 'Dalle_2x2'):
        ax = 'y' if n.startswith('Allee') else 'x'; g, h = sections(n, ax, -1), sections(n, ax, 1); ok(bool(g) and g == h, f'{n} répétée : sections identiques aux deux bouts ({len(g)} points)')
    for fam in ('Auvent_Toile_2', 'Lambrequin_2'):
        coin = fam.split('_')[0] + '_Angle'; g = {q for q in sections(fam, 'x', 1) if q[0] in (0., -1., -.3)}; h = sections(coin, 'x', 0); ok(g <= h, f'{coin} prolonge {fam} ({len(g)} points)')
    t, v = bornes('Auvent_Toile_2'), bornes('Auvent_Verre_2'); ok(t[0][:2] == v[0][:2] and t[1] == v[1], f'Auvent_Toile_2 et Auvent_Verre_2 : même emprise et même hauteur, {t}')
    s2 = lambda n, ax, val: {(round(abs(a), 4), z) for a, z in sections(n, ax, val)}
    e = s2('Barriere_2', 'x', 1); ok(all(q == e for q in (s2('Barriere_2', 'x', -1), s2('Barriere_1', 'x', .5), s2('Barriere_1', 'x', -.5))), f'Barrières de 2 m et de 1 m : même section ({len(e)} points)')
    ok(s2('Barriere_Angle', 'x', 1) == e == s2('Barriere_Angle', 'y', 1), 'Barriere_Angle : mêmes sections que les barrières droites aux deux bras')
    for n in ('Guichet_2', 'Guichet_Ferme_2', 'Paroi_Vitree_2', 'Paroi_Pleine_2', 'Paroi_Porte_2', 'Passage_2', 'Passage_Ferme_2'):
        a, b = bornes(n); ok(a[0] == -.88 and b[0] == .88 and b[2] == 2.96 and a[2] in (.06, .02), f'{n} : 1,76 m entre poteaux, pied à {a[2]:.2f} m, tête à 2,96 m')
    a, b = bornes('Toit_Chapiteau_2x2'), bornes('Toit_Passage_2x2'); ok(a[0] == b[0] and a[1][:2] == b[1][:2], 'Toit_Chapiteau_2x2 et Toit_Passage_2x2 : même emprise et même appui')
    a, b = bornes('Poutre_2'), bornes('Poutre_4'); ok(a[0][1:] == b[0][1:] and a[1][1:] == b[1][1:], 'Poutre_2 : même section et même hauteur que KR_Poutre_4')
    # bancs d'essai
    for n, p in A.essais().items():
        objets = [o for o in bpy.data.collections['KB_' + n].objects if o.type == 'MESH']; x = C.croisements(objets)
        ok(not x, f'{n} : {len(objets)} pièces, aucun volume qui se croise' if not x else f'{n} : ' + ', '.join(f'{k} {v[0]}' for k, v in x.items()))
        if n == 'Essai_Guichets':
            base = bpy.data.objects['KB_' + n].matrix_world.inverted(); T = [o for o in objets if piece_de(o) in RIVES | TOITS]; j = C.trous(T, base, -5.98, 5.98, -1.98, .98) + C.trous(T, base, -4.98, 4.98, -1.98, 1.28); ok(not j, f'{n} : couverture continue, auvents, angles et toits' if not j else f'{n} : {len(j)} jours, premier en {j[0]}')
        else:
            t = Lieu(objets, Matrix(), bpy.data.objects['KB_' + n].matrix_world.inverted(), sol=False); m = min(t.long(p.ligne)); ok(m >= RAYON, f'{n} : file repliée d’attraction, {m:.2f} m de l’axe à la barrière dans les deux demi-tours')
    return d, dict(nombre=len(noms), controles=faits)

# ------------------------------------------------------------------ mesures sur un assemblage placé dans le monde
class Lieu:
    H = [A.SOL + RAYON + (HAUTEUR - 2 * RAYON) * i / 6 for i in range(7)]
    def __init__(s, objets, pose, base, sol=True):
        s.m, m = pose, pose @ base
        s.bvh = C.monde([o for o in objets if piece_de(o) not in SOLS], m); s.sol = C.monde([o for o in objets if piece_de(o) in SOLS], m) if sol else None
    def altitude(s, x, y):
        h = s.sol.ray_cast(s.m @ V((x + .0041, y + .0027, .9)), V((0, 0, -1)), 2); return None if h[0] is None else h[0].z
    def libre(s, x, y):
        """Distance horizontale entre l'axe du visiteur et l'obstacle le plus proche, sur toute sa hauteur."""
        if s.sol and s.altitude(max(-10.45, min(10.45, x)), max(-7.98, min(7.98, y))) is None: return 0.
        return min([1.5] + [h[3] for z in s.H for h in [s.bvh.find_nearest(s.m @ V((x, y, z)), 1.5)] if h[0] is not None])
    def points(s, L, pas=.03):
        for a, b in zip(L, L[1:]):
            n = max(1, math.ceil(math.dist(a, b) / pas))
            for k in range(n): yield a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n
        yield L[-1]
    def long(s, L): return [s.libre(*p) for p in s.points(L)]
    def plafond(s, L):
        z = [h[0].z for x, y in s.points(L, .1) for h in [s.bvh.ray_cast(s.m @ V((x, y, HAUTEUR)), V((0, 0, 1)), 9)] if h[0] is not None]; return min(z, default=None)
    def largeur(s, p):
        c = math.radians(p[3]); l = 0.
        for k in (-1, 1):
            q = 0.
            while q < 3 and all(s.bvh.find_nearest(s.m @ V((p[0] + k * math.cos(c) * q, p[1] - k * math.sin(c) * q, z)), .015)[0] is None for z in s.H): q += .02
            l += q
        return round(l, 2)

def ecart(p, gens): return min((math.dist(p, g) for g in gens), default=9.)

# ------------------------------------------------------------------ roulement à la caisse
def roulement(plan, delai, extra34):
    """Files pleines. À chaque cycle, le visiteur servi part vers le parc, tous les suivants avancent d'une place et un nouveau
    arrive au bout. Tous les guichets encaissent en même temps et la sortie reste utilisée. Renvoie l'écart minimal entre deux personnes."""
    T, CYCLES = 4., 5; par = {p['nom']: p['points'] for p in plan.parcours}; lg = lambda L: sum(math.dist(a, b) for a, b in zip(L, L[1:]))
    gens = []       # (nom, position à l'instant t ou None)
    def long_file(num):
        E = par[f'arrivee-caisse-{num}'][::-1]; return E, lg(E)
    for num, P in plan.files.items():
        E, tot = long_file(num); Q = par[f'caisse-parc-{num}']; lq = lg(Q); n = len(P); extra = extra34 if int(num) > 2 else 0.      # deux files partagent chaque voie d'arrivée
        for k in range(n + CYCLES):          # k-ième personne : elle est servie au cycle k
            def pos(t, k=k, E=E, tot=tot, Q=Q, lq=lq, n=n, extra=extra):
                # distance à la caisse le long de la file : une place de moins à chaque départ
                d = 0.
                for c in range(max(0, k - n), CYCLES + 1):
                    t0 = c * T + delai
                    if c < k: d += A.PAS * (1 - min(1., max(0., (t - t0) * VITESSE / A.PAS)))
                if k > CYCLES: d += (k - CYCLES - 1) * A.PAS
                if k >= n:                   # nouveau : il rejoint la dernière place juste derrière celui qui avance
                    ta = (k - n) * T + delai + A.PAS / VITESSE + extra
                    if t < ta: d = max(d, (n - 1) * A.PAS) + (ta - t) * VITESSE
                    if d > tot: return None
                    return A.le_long(E, d) if t < (k * T) else None
                s_ = (t - k * T) * VITESSE
                if s_ > 0: return A.le_long(Q, s_) if s_ <= lq else None
                return A.le_long(E, d)
            gens.append((f'{num}/{k + 1}', pos))
    S = par['parc-sortie']; ls = lg(S)
    for k in range(-12, 14): gens.append((f'sortie/{k}', lambda t, k=k: A.le_long(S, (t - 1.7 * k) * VITESSE) if 0 <= (t - 1.7 * k) * VITESSE <= ls else None))
    pire, ou, t = 9., '', 0.; vus = 0
    while t <= CYCLES * T:
        L = [(n, p) for n, f in gens for p in [f(t)] if p]; vus = max(vus, len(L))
        for (a, p), (b, q) in itertools.combinations(L, 2):
            if abs(p[0] - q[0]) < pire and abs(p[1] - q[1]) < pire and math.dist(p, q) < pire: pire, ou = math.dist(p, q), f'{a} et {b} à {t:.2f} s en ({p[0]:.2f}, {p[1]:.2f})'
        t += .04
    return round(pire, 3), ou, vus

# ------------------------------------------------------------------ bâtiment
def visibilite(objets, base, plan):
    """Rayons vers la caméra du jeu (46 degrés, cap -11,5). Le verre laisse voir."""
    vs, fs = [], []
    for o in objets:
        k = len(vs); vs += [base @ o.matrix_world @ v.co for v in o.data.vertices]; mats = [m.name for m in o.data.materials]
        fs += [tuple(k + i for i in p.vertices) for p in o.data.polygons if mats[p.material_index] != 'KR_Verre']
    b = BVHTree.FromPolygons(vs, fs); a, k = math.radians(46), math.radians(-11.5); u = -V((math.sin(k) * math.cos(a), math.cos(k) * math.cos(a), -math.sin(a)))
    vu = lambda x, y, z: b.ray_cast(V((x, y, z)) + u * .02, u)[0] is None
    r = {}
    for num, P in plan.files.items():
        x, y = P[0]; c = plan.reperes[f'R_Caisse_{num}']; e = plan.reperes[f'R_Service_{num}']; i = plan.reperes[f'R_Indicateur_{num}']
        r[num] = dict(visiteur_servi=round(sum(vu(x + dx, y - .15, z) for dx in (-.15, 0, .15) for z in (.4, .8, 1.2, 1.6)) / 12, 2),
                      caisse=round(sum(vu(c[0] + dx, c[1] - .11, 1.04 + z) for dx in (-.12, 0, .12) for z in (.12, .22, .34)) / 9, 2),
                      employe=round(sum(vu(x + dx, e[1] - .15, z) for dx in (-.12, 0, .12) for z in (1.15, 1.35, 1.55)) / 9, 2), indicateur=vu(*i[:3]))
    L = [(0., A.EMPRISE[2] + .25 + .5 * i) for i in range(32)]; r['allee_parvis_parc'] = round(sum(vu(x, y, .05) for x, y in L) / len(L), 2); return r

def batiment(nom, obstacle=False):
    col = bpy.data.collections['KB_' + nom]; racine = bpy.data.objects['KB_' + nom]; plan = A.plan(nom); base = racine.matrix_world.inverted()
    if obstacle:
        for piece, x, y in (('KR_Jardiniere_1', -1.25, 3.4), ('KB_Guichet_2', -3, 1.5)):
            o = bpy.data.objects.new(f'KB_{nom}/Obstacle', bpy.data.objects[piece].data); col.objects.link(o); o.parent = racine; o.location = (x, y, 0)
        bpy.context.view_layer.update()
    objets = [o for o in col.objects if o.type == 'MESH']; d, r = [], {}
    # repères relevés dans le modèle
    rel = {}
    for o in col.objects:
        if o.type == 'EMPTY' and '/R_' in o.name: q = base @ o.matrix_world; rel[o.name.split('/')[-1]] = [round(v, 3) + 0. for v in q.translation] + [round(-math.degrees(q.to_euler().z), 1) % 360]
    for k, p in plan.reperes.items():
        if k not in rel or any(abs(a - c) > 2e-3 for a, c in zip(rel[k][:3], p)) or abs((rel[k][3] - p[3] + 180) % 360 - 180) > .11: d.append(f'repère {k} : {rel.get(k)} au lieu de {p}')
    r['reperes'] = rel
    # emprise, dans les quatre orientations : chaque sommet reste dans la parcelle tournée avec le bâtiment
    e = A.EMPRISE; P = [base @ (o.matrix_world @ v.co) for o in objets for v in o.data.vertices]
    r['boite'] = [[round(f(p[i] for p in P), 3) for i in range(3)] for f in (min, max)]; lo, hi = r['boite']
    if lo[2] < -1e-3: d.append('base sous le sol')
    r['marge_emprise'] = {}
    for famille, choix in (('toits_auvents', lambda o: piece_de(o) in RIVES | TOITS | {'Fanion', 'Portique_Soleil_4', 'Portique_Soleil_2'}), ('barrieres', lambda o: piece_de(o) in BARRES), ('decor_enseignes', lambda o: piece_de(o).startswith(('Jardiniere', 'Panneau', 'Motif', 'Enseigne'))), ('ensemble', lambda o: True)):
        for a in (0, 90, 180, 270):
            m = Matrix.Rotation(math.radians(a), 4, 'Z'); Q = [m @ (base @ (o.matrix_world @ v.co)) for o in objets if choix(o) for v in o.data.vertices]
            c = [m @ V((x, y, 0)) for x in e[:2] for y in e[2:]]; g = min(min(q.x for q in Q) - min(q.x for q in c), max(q.x for q in c) - max(q.x for q in Q), min(q.y for q in Q) - min(q.y for q in c), max(q.y for q in c) - max(q.y for q in Q))
            r['marge_emprise'].setdefault(famille, []).append(round(g, 3) + 0.)
            if g < -1e-3: d.append(f'{a} degrés · {famille} : dépasse l’emprise de {-g:.2f} m')
    x = C.croisements(objets); r['croisements'] = len(x); d += [f'{k[0]} croise {k[1]} ({len(v)}) : {v[0]}' for k, v in x.items()]
    # capacité : une place par repère, sur le dallage, à au moins 0,50 m de ses voisines
    places = {n: len(P_) for n, P_ in plan.files.items()}; r['capacite'] = dict(files=places, total=sum(places.values()), guichets=len(places))
    for n, c in places.items():
        t = 1 + sum(k.startswith(f'R_File_{n}_Place_') for k in rel)
        if t != c: d.append(f'file {n} : {t} repères pour {c} places')
    tous = [p for P_ in plan.files.values() for p in P_]; r['ecart_places'] = round(min((math.dist(a, b) for a, b in itertools.combinations(tous, 2))), 3)
    if r['ecart_places'] < 2 * RAYON: d.append(f"places trop proches : {r['ecart_places']} m")
    n_g = sum(piece_de(o) == 'Guichet_2' for o in objets) - (1 if obstacle else 0)
    if n_g != len(places): d.append(f'{n_g} guichets ouverts pour {len(places)} files')
    r['orientations'] = {}
    for a in (0, 90, 180, 270):
        t = Lieu(objets, Matrix.Translation((37.3, -21.6, 0)) @ Matrix.Rotation(math.radians(a), 4, 'Z'), base); q = dict(trajets={}, passages={})
        for p in plan.parcours:
            L = p['points']; M = t.long(L); vide = min(M)
            # files pleines : on compte tout le monde, sauf la file que le visiteur est en train de remonter ou la place qu'il quitte
            gens = [g for n, P_ in plan.files.items() for k, g in enumerate(P_) if not (p.get('guichet') == n and (p['sorte'] == 'file' or k == 0))]
            pleine = min(min(m, ecart(z, gens) - RAYON) for m, z in zip(M, t.points(L)))
            coins = [round(t.libre(*c), 3) for c in L[1:-1]]; z = [t.altitude(min(10.4, x), max(-7.98, min(7.98, y))) for x, y in t.points(L)]
            marche = 9. if None in z else max(abs(i - j) for i, j in zip(z, z[1:]))
            q['trajets'][p['nom']] = dict(file_vide=round(vide, 3), file_pleine=round(pleine, 3), virages=round(min(coins), 3) if coins else None, hauteur_libre=round(h, 2) if (h := t.plafond(L)) else None)
            for v, titre in ((vide, 'file vide'), (pleine, 'files pleines')):
                if v < RAYON: d.append(f"{a} degrés · {p['nom']}, {titre} : {v:.2f} m de l’axe à l’obstacle")
            if marche > .05: d.append(f"{a} degrés · {p['nom']} : marche de {marche:.2f} m ou sortie du dallage")
            if h and h < 2.2: d.append(f"{a} degrés · {p['nom']} : hauteur libre de {h:.2f} m")
        for k, p in rel.items():
            if k.startswith('R_Passage'):
                q['passages'][k] = t.largeur(p)
                if q['passages'][k] < 1.: d.append(f"{a} degrés · {k} : {q['passages'][k]:.2f} m de large")
        r['orientations'][a] = q
    r['roulement'] = {}
    for delai in (0., .3):
        for decale in ((0., .6, 1.2, 1.8, 2.4) if len(plan.files) > 2 else (0.,)):      # décalage entre les arrivants des files 01 et 03, 02 et 04
            v, ou, nb = roulement(plan, delai, decale)
            if v >= 2 * RAYON: break
        r['roulement'][f'reaction_{delai:.1f}s'] = dict(ecart_min=v, lieu=ou, personnes=nb, decalage_arrivees=decale)
        if v < 2 * RAYON: d.append(f'roulement, réaction {delai} s : {v:.2f} m entre {ou}')
    r['visibilite'] = visibilite(objets, base, plan)
    for n, v in r['visibilite'].items():
        if isinstance(v, dict) and (v['visiteur_servi'] < .9 or v['caisse'] < .6 or not v['indicateur']): d.append(f'guichet {n} mal visible : {v}')
    r.update(objets=len(objets), maillages=len({o.data.name for o in objets}), triangles=sum(len(p.vertices) - 2 for o in objets for p in o.data.polygons), parcours=plan.parcours)
    # agrandissement : ce qui existe déjà garde sa place
    i = A.BATIMENTS.index(nom)
    if i:
        av = A.plan(A.BATIMENTS[i - 1]).reperes; r['reperes_deplaces'] = sorted(k for k, p in av.items() if k in plan.reperes and any(abs(a - b) > 1e-6 for a, b in zip(p[:3], plan.reperes[k][:3])))
        fixes = [k for k in av if k.startswith(('R_Commande', 'R_Service', 'R_Caisse', 'R_Indicateur', 'R_File_01_Place', 'R_File_02_Place', 'R_Raccord', 'R_Arrivee', 'R_Emprise', 'R_Pivot', 'R_Passage_Parc'))]
        d += [f'{k} a bougé depuis le niveau précédent' for k in fixes if k not in plan.reperes or k in r['reperes_deplaces']]
    return d, r

if __name__ == '__main__':
    ARG = sys.argv[sys.argv.index('--') + 1:]; bpy.context.view_layer.update()
    d, r = pieces() if ARG[1] == 'pieces' else batiment(ARG[1], 'obstacle' in ARG); r['defauts'] = d
    os.makedirs(os.path.dirname(os.path.abspath(ARG[0])), exist_ok=True); json.dump({ARG[1]: r}, open(ARG[0], 'w', encoding='utf8'), ensure_ascii=False, indent=1)
    print('CONTROLE', ARG[1], len(d), 'défauts'); [print(' -', q) for q in d[:30]]
