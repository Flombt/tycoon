"""Finition automatique d'un niveau, juste après sa construction et avant ses contrôles.

Elle corrige à la source quatre défauts que le contrôle 3D retrouvait sur tous les bâtiments de l'usine :
une échelle non appliquée, une pièce enfoncée dans le sol, une plante qui sort de sa parcelle, et deux faces
posées exactement dans le même plan, qui scintillent dans le jeu. Rien ne bouge de plus de quelques millimètres,
sauf une plante ramenée dans sa parcelle, et le trajet des visiteurs reste celui du modèle.

Elle range aussi à part les planchers (« Sol ») et les sièges occupés (« Assise ») : le contrôle des trajets peut alors
distinguer ce qu'on foule, ce sur quoi on s'assied et ce qui barre vraiment le passage. Le rendu est inchangé."""
from collections import defaultdict

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

from themes import PLANTES

VEGETAUX = (*PLANTES, 'jardiniere')
SOUS_SOL = -.008      # en dessous, une pièce passe réellement sous le terrain
PLANCHER = .4         # plus haut, ce n'est plus un sol
MARCHE = .25           # une pièce basse plus haute qu'une marche n'est un sol que si un trajet passe dessus
SIEGE, PORTEE = 1.15, .5
ASSISES = ('assis', 'allonge', 'pilote', 'cavalier', 'bouee')
DECALAGE = .003       # invisible à l'œil, suffisant pour départager deux faces


def _points(o):
    v = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', v)
    m = np.array(o.matrix_world); return v.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]


def _poser(o, P):
    """écrit des points du monde ; un maillage partagé devient propre à cet objet"""
    if o.data.users > 1: o.data = o.data.copy()
    m = np.linalg.inv(np.array(o.matrix_world)); Q = P @ m[:3, :3].T + m[:3, 3]
    o.data.vertices.foreach_set('co', Q.astype(np.float32).ravel()); o.data.update()


def _coques(me):
    """numéro de coque (morceau d'un seul tenant) de chaque sommet, et si la coque est fermée"""
    p = np.arange(len(me.vertices)); compte = defaultdict(int)
    def racine(i):
        while p[i] != i: p[i] = p[p[i]]; i = p[i]
        return i
    for f in me.polygons:
        L = f.vertices
        for a, b in zip(L, L[1:]): p[racine(a)] = racine(b)
        for e in f.edge_keys: compte[e] += 1
    R = np.array([racine(i) for i in range(len(p))]) if len(p) else p; ouvertes = {R[a] for (a, _), k in compte.items() if k != 2}
    return R, ouvertes


def _aire(A, B, n):
    """aire commune de deux triangles d'un même plan"""
    poly = list(B)
    for a, b in zip(A, (A[1], A[2], A[0])):
        if not poly: return 0.
        avant, poly = poly, []; c = np.cross(n, b - a); prev = avant[-1]; d = c @ (prev - a)
        for q in avant:
            k = c @ (q - a)
            if (k >= 0) != (d >= 0): poly.append(prev + (q - prev) * (d / (d - k)))
            if k >= 0: poly.append(q)
            prev, d = q, k
    return 0. if len(poly) < 3 else abs(sum(np.cross(p - poly[0], q - poly[0]) @ n for p, q in zip(poly[1:], poly[2:]))) / 2


def coplanaires(objets, eps=1.5e-5):
    """[(coque à déplacer, normale)] : la plus petite des deux pièces dont les faces partagent un plan.
    Deux solides posés l'un sur l'autre (faces opposées, cachées) ne sont pas un défaut."""
    T, N, Q, M, taille, ouverte = [], [], [], [], {}, {}
    for io, o in enumerate(objets):
        me = o.data; me.calc_loop_triangles(); P = _points(o); R, ouv = _coques(me); noms = [m.name if m else '' for m in me.materials]
        for r in np.unique(R): q = P[R == r]; taille[io, r] = float(np.linalg.norm(q.max(0) - q.min(0))); ouverte[io, r] = r in ouv
        for t in me.loop_triangles:
            A = P[list(t.vertices)]; n = np.cross(A[1] - A[0], A[2] - A[0]); l = np.linalg.norm(n)
            if l > 1e-9: T.append(A); N.append(n / l); Q.append((io, R[t.vertices[0]], t.polygon_index)); M.append(noms[t.material_index] if noms else '')
    if not T: return []
    T, N = np.array(T), np.array(N); lo, hi = T.min(1) - eps, T.max(1) + eps; axe = np.abs(N).argmax(1); S = N * np.sign(N[np.arange(len(N)), axe])[:, None]; C = T[:, 0]; sortie = {}
    paquets = defaultdict(list)      # même orientation : chaque triangle entre dans les cases voisines de sa normale
    for i in range(len(T)):
        u = np.delete(S[i], axe[i]) / .02; f = np.floor(u - .1).astype(int), np.floor(u + .1).astype(int)
        for a in {f[0][0], f[1][0]}:
            for b in {f[0][1], f[1][1]}: paquets[axe[i], a, b].append(i)
    vus = set()
    for L in paquets.values():
        L = np.array(L); L = L[np.argsort(lo[L, 0])]
        for k, i in enumerate(L[:-1]):
            J = L[k + 1:]; J = J[:np.searchsorted(lo[J, 0], hi[i, 0], 'right')]
            if not len(J): continue
            J = J[(lo[J, 1] <= hi[i, 1]) & (hi[J, 1] >= lo[i, 1]) & (lo[J, 2] <= hi[i, 2]) & (hi[J, 2] >= lo[i, 2])]
            if not len(J): continue
            J = J[(np.abs(S[J] @ S[i]) > .999999) & (np.abs((T[J] - C[i]) @ N[i]).max(1) <= eps)]
            for j in J:
                a, b = Q[i], Q[j]
                if a[:2] == b[:2] or (i, j) in vus or (j, i) in vus: continue
                vus.add((i, j)); oppose = N[i] @ N[j] < 0
                if oppose and not ouverte[a[:2]] and not ouverte[b[:2]]: continue
                if _aire(T[i], T[j], N[i]) <= 1e-9: continue
                petit, sens = (a, N[i]) if (taille[a[:2]], a[:2]) < (taille[b[:2]], b[:2]) else (b, N[j])
                sortie.setdefault(petit[:2], sens)
    return sorted(sortie.items(), key=lambda x: x[0])


def _detacher(o, coques, R, nom, col):
    """déplace des morceaux entiers dans leur propre objet, matières et détails conservés"""
    garder = np.isin(R, list(coques)); neuf = o.copy(); neuf.data = o.data.copy(); neuf.name = nom; o.data = o.data.copy() if o.data.users > 1 else o.data; col.objects.link(neuf)
    for x, jeter in ((neuf, ~garder), (o, garder)):
        b = bmesh.new(); b.from_mesh(x.data); b.verts.ensure_lookup_table(); bmesh.ops.delete(b, geom=[v for v in b.verts if jeter[v.index]], context='VERTS'); b.to_mesh(x.data); b.free(); x.data.update()


def ranger(col, places):
    """sépare planchers et sièges des pièces bâties ; un objet réutilisable (nom en minuscules) ou mobile reste entier"""
    sieges = [p['ride'][0] for p in places if p['pose'] in ASSISES]; S = _segments(places)
    pas = np.concatenate([a + (b - a) * np.linspace(0, 1, 2 + int(np.linalg.norm(b - a) / .1))[:, None] for a, b in zip(S[:, :2], S[:, 2:])]) if len(S) else np.zeros((0, 2))
    foule = lambda a, b: bool(((pas > a[:2]) & (pas < b[:2])).all(1).any())
    for o in [o for o in col.objects if o.type == 'MESH' and o.name[0].isupper() and not o.name.startswith('Mobile')]:
        P = _points(o); R, _ = _coques(o.data); sols, assises = set(), set()
        for r in np.unique(R):
            q = P[R == r]; a, b = q.min(0), q.max(0)
            if b[2] <= PLANCHER and a[2] <= .15 and (b[2] <= MARCHE or foule(a, b)): sols.add(r)
            elif b[2] <= SIEGE and any(max(a[0] - x, x - b[0], 0) ** 2 + max(a[1] - y, y - b[1], 0) ** 2 < PORTEE ** 2 for x, y, *_ in sieges): assises.add(r)
        for nom, L in (('Sol', sols), ('Assise', assises)):
            if not L: continue
            if len(L) == len(np.unique(R)): o.name = nom; break
            _detacher(o, L, R, nom, col); P = _points(o); R, _ = _coques(o.data)
            # les numéros de coque changent après la découpe : on refait le tri des sièges
            if nom == 'Sol': assises.clear(); assises.update(r for r in np.unique(R) for a, b in [(P[R == r].min(0), P[R == r].max(0))] if b[2] <= SIEGE and any(max(a[0] - x, x - b[0], 0) ** 2 + max(a[1] - y, y - b[1], 0) ** 2 < PORTEE ** 2 for x, y, *_ in sieges))
    bpy.context.view_layer.update()


def nappe(N):
    """une toile, une feuille ou une lettre : toutes ses faces regardent du même côté. Un tube ou un coffre ouvert n'en est pas une."""
    m = N.sum(0); l = np.linalg.norm(m); aires = np.linalg.norm(N, axis=1); vraies = aires > aires.sum() * 1e-3      # une lame de surface nulle n'a pas de sens
    return bool(l > 1e-12 and ((N[vraies] @ (m / l)) / aires[vraies]).min() > .03)      # un flanc d'équerre : c'est une boîte sans couvercle


BOUCHES = []      # surfaces (m²) des ouvertures gauches fermées d'office : batir.py les refuse au-delà d'un demi-mètre carré


def fermer(me):
    """soude les lés d'une même toile, puis ferme les volumes laissés ouverts. Les nappes minces restent ouvertes."""
    R, ouvertes = _coques(me)
    if not ouvertes: return 0
    b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table()
    # l'endroit et l'envers posés au même endroit ne se soudent jamais ensemble : le dos disparaîtrait
    lieux = defaultdict(list)
    for f in b.faces: lieux[tuple(round(v, 4) for v in f.calc_center_median())].append(R[f.verts[0].index])
    doubles = {r for q in lieux.values() if len(q) > 1 for r in q}
    bmesh.ops.remove_doubles(b, verts=[v for v in b.verts if R[v.index] in ouvertes and R[v.index] not in doubles], dist=1.2e-5)
    b.normal_update(); vus, n = set(), 0
    for f0 in list(b.faces):
        if f0 in vus: continue
        coque, pile = [], [f0]; vus.add(f0)
        while pile:
            f = pile.pop(); coque.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in vus: vus.add(g); pile.append(g)
        bord = {e for f in coque for e in f.edges if len(e.link_faces) == 1}
        matiere = me.materials[coque[0].material_index].name.split('.')[0] if len(me.materials) else ''
        if bord and not matiere.endswith((' ecume', ' onde1', ' eau2')) and not nappe(np.array([(f.normal * f.calc_area())[:] for f in coque])):
            neuves = bmesh.ops.holes_fill(b, edges=list(bord), sides=0)['faces']; n += len(neuves)
            for f in neuves: f.material_index = coque[0].material_index; f.smooth = False; vus.add(f)
            # un bord festonné n'est pas plan : une face unique se plierait sur les festons, on ferme en éventail
            for f in neuves: f.normal_update()
            gauches = [f for f in neuves if len(f.verts) > 3 and max(abs(f.normal.dot(v.co - f.calc_center_median())) for v in f.verts) > .001]
            BOUCHES.extend(f.calc_area() for f in gauches if max(abs(f.normal.dot(v.co - f.calc_center_median())) for v in f.verts) > .12)      # une gouttière en virage, pas un feston
            if gauches: vus.update(bmesh.ops.poke(b, faces=gauches)['faces'])
    b.to_mesh(me); b.free(); me.update()
    return n


def _segments(places):
    S = [(a[:2], b[:2]) for p in places for L in ([*p['access'], p['ride'][0]], [p['ride'][-1], *p['leave']]) for a, b in zip(L, L[1:])]
    return np.array([[*a, *b] for a, b in S], float) if S else np.zeros((0, 4))


def _ecart(Q, S):
    """distance au sol entre un nuage de points et les trajets"""
    a, u = S[:, :2], S[:, 2:] - S[:, :2]; w = Q[:, None] - a; t = np.clip((w * u).sum(-1) / np.maximum(1e-9, (u * u).sum(-1)), 0, 1)
    return float(np.linalg.norm(w - t[..., None] * u, axis=-1).min())


def degager(O, places, demi):
    """une plante posée dans un passage ou qui traverse le bâti glisse vers la place libre la plus proche, sinon elle s'en va"""
    S = _segments(places); n = 0; faces = lambda o: [tuple(f.vertices) for f in o.data.polygons]
    bati = [(P.min(0), P.max(0), BVHTree.FromPolygons(P.tolist(), faces(o))) for o in O if o.name.split('.')[0] not in (*VEGETAUX, 'Sol') for P in [_points(o)] if len(P)]

    def touche(P, F):
        a, b = P.min(0), P.max(0); arbre = None
        for lo, hi, t in bati:
            if (a < hi).all() and (lo < b).all():
                arbre = arbre or BVHTree.FromPolygons(P.tolist(), F)
                if arbre.overlap(t): return True
        return False
    libre = lambda Q: not len(S) or _ecart(Q, S) > .26
    pots = {q.name: o.name for q in O if q.name.split('.')[0] in VEGETAUX for P in [_points(q)] if len(P) and P[:, 2].min() > .15      # une plante suit sa jardinière
            for o in O if o.name.startswith('jardiniere') and o is not q for J in [_points(o)] if (J[:, :2].min(0) < P[:, :2].mean(0)).all() and (P[:, :2].mean(0) < J[:, :2].max(0)).all()}
    boites = {o.name: (P.min(0), P.max(0)) for o in O for P in [_points(o)] if len(P) and P[:, 2].max() > PLANCHER}
    for o in [o for o in O if o.name.split('.')[0] in VEGETAUX and o.name not in pots]:
        P = _points(o); Q = P[P[:, 2] < 1.6][:, :2]; T0, T1 = P[:, :2].min(0), P[:, :2].max(0); suite = [q for q in O if pots.get(q.name) == o.name]
        if not len(Q): continue
        F = faces(o); heurte = touche(P, F)
        if libre(Q) and not heurte: continue
        a, b = Q.min(0), Q.max(0); autres = [v for k, v in boites.items() if k != o.name and pots.get(k) != o.name and v[0][2] < 1.6]; choix = None
        for r in np.arange(.1, 2.5 if heurte else 1.7, .1):
            for i in range(16):
                d = r * np.array([np.cos(i * np.pi / 8), np.sin(i * np.pi / 8)])
                if (T0 + d < np.minimum(T0, -demi)).any() or (T1 + d > np.maximum(T1, demi)).any() or not libre(Q + d): continue
                if any((a + d < v[1][:2]).all() and (b + d > v[0][:2]).all() for v in autres): continue
                if touche(P + (*d, 0), F): continue
                choix = d; break
            if choix is not None: break
        n += 1
        if choix is None:
            for q in (*suite, o): boites.pop(q.name, None); O.remove(q); bpy.data.objects.remove(q)
            continue
        for q in (*suite, o): q.matrix_world = Matrix.Translation((*choix, 0)) @ q.matrix_world
        bpy.context.view_layer.update(); P = _points(o); boites[o.name] = P.min(0), P.max(0)
    return n


def accrocher(col, O):
    """une enseigne, une lucarne ou un totem qui flotte à moins de 60 cm d'une pièce tenue reçoit deux pattes de fixation"""
    M = [(o, _points(o)) for o in O if len(o.data.vertices)]; arbres = [BVHTree.FromPolygons(P.tolist(), [tuple(f.vertices) for f in o.data.polygons]) for o, P in M]
    B = [(P.min(0), P.max(0)) for _, P in M]; liens = defaultdict(set)
    for i in range(len(M)):
        for j in range(i + 1, len(M)):
            if (B[i][0] <= B[j][1] + .01).all() and (B[j][0] <= B[i][1] + .01).all():
                if arbres[i].overlap(arbres[j]) or any(arbres[y].find_nearest(q, .0095)[0] is not None for x, y in ((i, j), (j, i)) for q in M[x][1][((M[x][1] >= B[y][0] - .01) & (M[x][1] <= B[y][1] + .01)).all(1)]): liens[i].add(j); liens[j].add(i)
    tenus = {i for i in range(len(M)) if B[i][0][2] <= .01}; pile = list(tenus)
    while pile:
        for j in liens[pile.pop()] - tenus: tenus.add(j); pile.append(j)
    V_, F_, n = [], [], 0
    for i in [i for i in range(len(M)) if i not in tenus and not M[i][0].name.startswith('Mobile')]:
        P = M[i][1]; C = sorted(((np.linalg.norm(np.array(h[0]) - q), tuple(q), tuple(h[0])) for q in P[:: max(1, len(P) // 400)] for j in tenus if not M[j][0].name.startswith('Mobile') for h in [arbres[j].find_nearest(Vector(q), .6)] if h[0] is not None), key=lambda c: c[0])
        if not C or C[0][2][2] < 1.7 and C[0][1][2] < 1.7: continue
        prises = [C[0]] + [c for c in C if abs(c[1][0] - C[0][1][0]) + abs(c[1][1] - C[0][1][1]) > .5 and c[0] < C[0][0] + .25][:1]
        for _, a, b in prises:
            a, b = Vector(a), Vector(b); u = (b - a).normalized() if (b - a).length > 1e-4 else Vector((0, 0, 1)); a, b = a - u * .03, b + u * .03; w = u.orthogonal().normalized(); z = u.cross(w); k = len(V_)
            V_ += [p + (w * x + z * y) * .022 for p in (a, b) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; F_ += [tuple(k + q for q in f) for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))]
        tenus.add(i); n += 1
    if V_:
        import vf
        me = bpy.data.meshes.new('Fixations'); me.from_pydata([tuple(v) for v in V_], [], F_); me.materials.append(vf.M('anthracite')); a = me.attributes.new('detail', 'INT', 'FACE'); a.data.foreach_set('value', [1] * len(F_)); me.update()
        o = bpy.data.objects.new('Fixations', me); col.objects.link(o); O.append(o)
    return n


def finir(col, emprise, places=()):
    """renvoie ce qui a été corrigé : {echelle, sol, parcelle, plans}"""
    bilan = dict(echelle=0, sol=0, parcelle=0, plans=0, passage=0, fixes=0, fermes=0); O = [o for o in col.objects if o.type == 'MESH']; faits = {}
    for me in {o.data.name: o.data for o in O}.values(): bilan['fermes'] += fermer(me)
    ranger(col, places); O = [o for o in col.objects if o.type == 'MESH']
    for o in O:
        s = o.matrix_world.to_scale()
        if any(abs(v - 1) > 1e-5 for v in s):
            cle = o.data.name, tuple(round(v, 5) for v in s)
            if cle not in faits: me = o.data.copy(); me.transform(Matrix.Diagonal((*s, 1))); faits[cle] = me
            l, r, _ = o.matrix_world.decompose(); o.data = faits[cle]; o.matrix_world = Matrix.LocRotScale(l, r, Vector((1, 1, 1))); bilan['echelle'] += 1
    bpy.context.view_layer.update(); demi = np.array(emprise) / 2 - .02
    for o in O:
        P = _points(o)
        if not len(P): continue
        if o.name.startswith('drapeau') and (np.abs(P[:, :2]) > demi + .02).any():     # il flotte vers l'intérieur de la parcelle
            o.matrix_world = o.matrix_world @ Matrix.Rotation(np.pi, 4, 'Z'); bpy.context.view_layer.update(); P = _points(o); bilan['parcelle'] += 1
        if o.name.split('.')[0] in VEGETAUX:
            a, b = P[:, :2].min(0), P[:, :2].max(0); d = np.where(b - a < 2 * demi, np.maximum(-demi - a, 0) - np.maximum(b - demi, 0), 0)
            if np.abs(d).max() > 1e-4: o.matrix_world = Matrix.Translation((*d, 0)) @ o.matrix_world; bpy.context.view_layer.update(); P = _points(o); bilan['parcelle'] += 1
        elif np.abs(P[:, :2]).max(0).max() and (np.abs(P[:, :2]) > demi + .02).any():
            # un débord de quelques centimètres se resserre dans les derniers 60 cm, sans pli ni face écrasée
            for k in (0, 1):
                e = np.abs(P[:, k]).max()
                if demi[k] + .02 < e < demi[k] + .36:
                    d = demi[k] - .6; loin = np.abs(P[:, k]) > d; P[loin, k] = np.sign(P[loin, k]) * (d + (np.abs(P[loin, k]) - d) * .6 / (e - d)); bilan['parcelle'] += 1
            _poser(o, P)
        bas = P[:, 2] < SOUS_SOL
        if bas.any() and P[:, 2].max() > 0:
            # chaque pièce garde un dessous propre : les sommets enterrés remontent juste sous le terrain, sans se confondre
            z = P[bas, 2]; P[bas, 2] = SOUS_SOL + .002 * (z - z.min()) / max(1e-6, SOUS_SOL - z.min()); _poser(o, P); bilan['sol'] += 1
    bilan['passage'] = degager(O, places, demi); bilan['fixes'] = accrocher(col, O)
    for tour in range(6):
        L = coplanaires(O)
        if not L: break
        par = defaultdict(list); [par[io].append((r, n)) for (io, r), n in L]
        for io, X in par.items():
            o = O[io]; P = _points(o); R, _ = _coques(o.data)
            for r, n in X: P[R == r] += n * DECALAGE * (1 + .37 * tour + .11 * (len(X) and int(r) % 5)); bilan['plans'] += 1
            _poser(o, P)
    bilan['reste'] = len(coplanaires(O)) if bilan['plans'] else 0
    return bilan
