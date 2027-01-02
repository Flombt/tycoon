"""Trajets à pied : la largeur d'une personne entre le visiteur et les meubles, et le pied qui se lève avant la marche.

Propre à cette copie. La finition du dépôt range les pièces ; ce module reprend seulement les trajets."""
from mathutils import Vector as V


def ecarter(L, B, libre=.278, fin=False, tours=60):
    """un trajet à pied garde la largeur d'une personne entre lui et les meubles ; ses extrémités ne bougent pas"""
    Q = [V(L[0])]
    for a, b in zip(L, L[1:]):
        n = max(1, int((b - a).length / .12 + .999)); Q += [a.lerp(b, k / n) for k in range(1, n + 1)]
    sauf = 5 if fin else 1; touche = False
    if len(Q) < 4: return L
    for _ in range(tours):
        pire = 0
        for k in range(1, len(Q) - sauf):
            p = Q[k]; pousse = V((0, 0, 0))
            for z in (.025, .12, .24, .45, .7, .95, 1.2, 1.48):
                h = B.find_nearest(p + V((0, 0, z)), libre)
                if h[0] is None: continue
                d = p + V((0, 0, z)) - h[0]; e = V((d.x, d.y, 0)); haut = abs(d.z)
                if haut > .12: continue
                m = e.length; u = e / m if m > 1e-3 else V((Q[k + 1] - Q[k - 1]).yx.to_3d()).normalized()
                if libre - m > pousse.length: pousse = u * (libre - m)
            if pousse.length > .002: Q[k] = p + pousse * .7; pire = max(pire, pousse.length); touche = True
        if pire < .004: break
        N = [Q[0]] + [q * .7 + (a + b) * .15 for a, q, b in zip(Q, Q[1:], Q[2:])] + [Q[-1]]
        for k in range(1, len(Q) - sauf): N[k].z = Q[k].z
        if _ < tours - 12: Q = N[:len(Q) - sauf] + Q[len(Q) - sauf:]
    if not touche: return L
    out = [Q[0]]
    for i in range(1, len(Q) - 1):
        a, b = out[-1], Q[i + 1]; d = b - a; t = max(0, min(1, (Q[i] - a).dot(d) / max(1e-9, d.length_squared)))
        if (a + d * t - Q[i]).length > .008: out.append(Q[i])
    return out + [Q[-1]]


def monter(L, S, garde=0., voulu=.004):
    """le pied se lève avant la marche : nulle part le trajet ne passe sous le sol. Dans les `garde` derniers mètres, on descend sur le siège"""
    if S is None: return L
    Q = [V(L[0])]
    for a, b in zip(L, L[1:]):
        k = max(1, int((b - a).to_2d().length / .02 + .999)); Q += [a.lerp(b, j / k) for j in range(1, k + 1)]
    d = [0.]
    for a, b in zip(Q, Q[1:]): d.append(d[-1] + (b - a).to_2d().length)
    H = []
    for p in Q:
        h = [q[0].z for u in ((0, 0), (.02, 0), (-.02, 0), (0, .02), (0, -.02)) if (q := S.ray_cast(p + V((*u, .6)), V((0, 0, -1)), 1.2))[0]]; H.append(max(h, default=-1))
    bas = [H[i] - p.z > voulu and H[i] - p.z < .34 and d[-1] - d[i] >= garde for i, p in enumerate(Q)]
    if not any(bas): return L
    z = [max([p.z] + [H[j] for j in range(max(0, i - 2), min(len(Q), i + 3)) if bas[j]]) if d[-1] - d[i] >= garde else p.z for i, p in enumerate(Q)]
    if garde:        # du dernier appui au siège : une descente régulière, sans à-coup
        g = max(i for i in range(len(Q)) if d[-1] - d[i] >= garde or i == 0); z = [h if i <= g else z[g] + (Q[-1].z - z[g]) * (d[i] - d[g]) / max(1e-9, d[-1] - d[g]) for i, h in enumerate(z)]
    for p, h in zip(Q, z): p.z = h

    def tenir(i, j):     # simplification qui ne redescend jamais sous le sol
        a, b = Q[i], Q[j]; pire, m = 0, None
        for k in range(i + 1, j):
            t = (d[k] - d[i]) / max(1e-9, d[j] - d[i]); q = a.lerp(b, t); e = max((q - Q[k]).length - .012, (H[k] - q.z - voulu - .001) * 4 if d[-1] - d[k] >= garde and H[k] - Q[k].z < .01 else 0)
            if e > pire: pire, m = e, k
        return [i] if m is None else tenir(i, m) + tenir(m, j)
    return [Q[k] for k in tenir(0, len(Q) - 1)] + [Q[-1]]


def praticable(col):
    return obstacles(col, True)


def obstacles(col, sol=False):
    from mathutils.bvhtree import BVHTree
    vs, fs = [], []
    for o in col.objects:
        if o.type != 'MESH' or (o.name.split('.')[0] == 'Sol') != sol: continue
        b = len(vs); vs += [o.matrix_world @ v.co for v in o.data.vertices]; fs += [tuple(b + k for k in f.vertices) for f in o.data.polygons]
    return BVHTree.FromPolygons([tuple(v) for v in vs], fs) if fs else None


def separer(col, jeu=.0006, eps=2e-5):
    """deux pièces empilées ne partagent jamais le même coin : chacune garde un jeu d'un demi-millimètre, invisible à l'écran"""
    from mathutils.kdtree import KDTree
    for o in col.objects:
        if o.type != 'MESH' or len(o.data.vertices) < 8: continue
        me = o.data; pere = list(range(len(me.vertices)))

        def racine(i):
            while pere[i] != i: pere[i] = pere[pere[i]]; i = pere[i]
            return i
        for e in me.edges:
            a, b = racine(e.vertices[0]), racine(e.vertices[1])
            if a != b: pere[max(a, b)] = min(a, b)
        ile = [racine(i) for i in range(len(pere))]
        if len(set(ile)) < 2: continue
        arbre = KDTree(len(ile)); P = [v.co.copy() for v in me.vertices]; [arbre.insert(p, i) for i, p in enumerate(P)]; arbre.balance()
        # la pièce posée en second se retire vers son propre centre
        q = {i for i, p in enumerate(P) for _, j, _ in arbre.find_range(p, eps) if ile[j] < ile[i]}
        if not q: continue
        if me.users > 1: o.data = me = me.copy()
        somme = {}
        for i, p in enumerate(P):
            c = somme.setdefault(ile[i], [V((0, 0, 0)), 0]); c[0] += p; c[1] += 1
        for i in q:
            c, n = somme[ile[i]]; d = c / n - P[i]
            if d.length > jeu * 2: me.vertices[i].co = P[i] + d.normalized() * jeu
        me.update()


def poser(col, maxi=.11, prise=.004):
    """un meuble posé touche le sol : les tables et jardinières restées un peu au-dessus descendent de ce qui manque"""
    from mathutils import Matrix
    from mathutils.bvhtree import BVHTree
    O = [o for o in col.objects if o.type == 'MESH' and len(o.data.vertices)]; A = {}
    for o in O: A[o.name] = BVHTree.FromPolygons([tuple(o.matrix_world @ v.co) for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
    for o in O:
        if o.name.startswith('Mobile') or o.name.split('.')[0] == 'Sol': continue
        P = [o.matrix_world @ v.co for v in o.data.vertices]; bas = min(p.z for p in P)
        if not .02 < bas < .6: continue
        if any(n != o.name and A[o.name].overlap(b) for n, b in A.items()): continue      # déjà scellé dans une autre pièce
        trous = [h[3] - .05 for p in P if p.z < bas + .012 for n, b in A.items() if n != o.name and (h := b.ray_cast(p + V((0, 0, .05)), V((0, 0, -1)), .05 + maxi))[0]]
        if not trous and bas < .11: trous = [bas]      # à cheval sur l'herbe
        if trous and min(trous) > .0005:      # la forme descend, son origine ne bouge pas
            if o.data.users > 1: o.data = o.data.copy()
            m = o.matrix_world; o.data.transform(Matrix.Translation(m.to_3x3().inverted() @ V((0, 0, -(min(trous) + prise))))); o.data.update()
