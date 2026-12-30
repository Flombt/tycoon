"""Kit restauration : trame, palettes et primitives.
Repère Blender : mètres, façade vers -Y, X à droite, Z en haut, sol à Z = 0.
Cap d'un repère : degrés boussole, 0 = +Y, 90 = +X. C'est la rotation Y du même repère dans Unity."""
import bpy, math, os, struct, zlib
from mathutils import Vector as V, Matrix

# ------------------------------------------------------------------ trame
TRAME = 4.0      # entraxe des poteaux
DEMI = 2.0
POTEAU = 0.24    # section des poteaux et hauteur des poutres
SOL = 0.06       # dessus des dalles et des planchers
CHEMIN = 0.02    # dessus des chemins
SOUS_POUTRE = 2.96
PLAN_TOIT = 3.20 # plan commun à toutes les couvertures
REHAUSSE = 1.20
CLAIR = DEMI - POTEAU / 2   # demi-largeur d'un panneau entre deux poteaux

# ------------------------------------------------------------------ palettes : mêmes cases, deux textures
COULEURS = {
    # case            refuge    aqua
    'structure':     ('7A4A2B', 'F4F6EC'),
    'structure2':    ('5C3620', 'D5E3E4'),
    'metal':         ('3A4652', '18686A'),
    'metal2':        ('8A98A4', '1A9A9F'),
    'mur':           ('B9793F', 'F8F3E4'),
    'mur2':          ('A5682F', 'BFE6E4'),
    'mur3':          ('D9A565', 'FFFDF5'),
    'socle':         ('8D979B', '1A9A9F'),
    'socle2':        ('A7AFB0', '23AEB0'),
    'dalle':         ('CDBFA6', 'EADFC6'),
    'dalle2':        ('C2B398', 'E0D3B6'),
    'plancher':      ('B47C48', 'D9A66B'),
    'plancher2':     ('A46E3D', 'CD995E'),
    'plancher3':     ('BF8852', 'E2B37A'),
    'chemin':        ('D8CDB6', 'F0DDB0'),
    'chemin2':       ('CFC2A8', 'E8D3A2'),
    'toit':          ('4A6076', '1A9A9F'),
    'toit2':         ('425669', '18898E'),
    'toit3':         ('546C83', '27A9AC'),
    'faitage':       ('2F3D4B', 'F4F6EC'),
    'accent':        ('C94E40', 'F26B4A'),
    'accent2':       ('A93C31', 'D95536'),
    'toile':         ('F6EFDD', 'FFFDF5'),
    'table':         ('D59A5A', 'FFFDF5'),
    'table2':        ('8F5B32', '18686A'),
    'assise':        ('C94E40', 'F2BD45'),
    'assise2':       ('5C3620', '18686A'),
    'plan':          ('E6D7BC', 'FFFDF5'),
    'enseigne':      ('203854', '18686A'),
    'motif':         ('F2BD45', 'FFD93B'),
    'motif2':        ('F6EFDD', 'FFFDF5'),
    'motif3':        ('DE9D55', 'F58BA8'),
    'feuille':       ('4F8A4B', '57A84F'),
    'feuille2':      ('6DA652', '7CC25E'),
    'fleur':         ('E8584A', 'F2BD45'),
    'terre':         ('5E4030', '6A4A34'),
    'bac':           ('8F5B32', 'F4F6EC'),
    'denree':        ('E0A34E', 'F58BA8'),
    'denree2':       ('8B4A2B', '7FD1AE'),
    'denree3':       ('F2D98B', 'FFD93B'),
    'cadre':         ('F4E6C8', 'F4F6EC'),
}
CASES = list(COULEURS)
HABILLAGES = ('Refuge', 'Aqua')
TEXTURE = 64     # 8 x 8 cases de 8 pixels, lues en leur centre

def uv_case(nom):
    i = CASES.index(nom)
    return ((i % 8 + .5) / 8, 1 - (i // 8 + .5) / 8)

def ecrire_palettes(dossier):
    os.makedirs(dossier, exist_ok=True)
    for h, nom in enumerate(HABILLAGES):
        lignes = []
        for y in range(TEXTURE):
            ligne = b'\0'
            for x in range(TEXTURE):
                i = (y // 8) * 8 + x // 8
                ligne += bytes.fromhex(COULEURS[CASES[i]][h]) if i < len(CASES) else b'\xff\x00\xff'
            lignes.append(ligne)
        bloc = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
        png = b'\x89PNG\r\n\x1a\n' + bloc(b'IHDR', struct.pack('>IIBBBBB', TEXTURE, TEXTURE, 8, 2, 0, 0, 0)) \
            + bloc(b'sRGB', b'\0') + bloc(b'IDAT', zlib.compress(b''.join(lignes), 9)) + bloc(b'IEND', b'')
        with open(os.path.join(dossier, f'KR_Palette_{nom}.png'), 'wb') as f:
            f.write(png)

_mats = {}
def matiere(nom, textures=None):
    """KR_Palette_Refuge, KR_Palette_Aqua ou KR_Verre. Les noeuds sont cherchés par type."""
    if nom in _mats:
        return _mats[nom]
    m = bpy.data.materials.new(nom)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    if nom == 'KR_Verre':
        p.inputs['Base Color'].default_value = (.55, .80, .88, 1)
        p.inputs['Alpha'].default_value = .34
        p.inputs['Roughness'].default_value = .12
        m.diffuse_color = (.55, .80, .88, .34)
    else:
        img = bpy.data.images.load(os.path.join(textures, nom + '.png'))
        t = m.node_tree.nodes.new('ShaderNodeTexImage')
        t.image, t.interpolation = img, 'Closest'
        t.location = (-320, 300)
        m.node_tree.links.new(t.outputs['Color'], p.inputs['Base Color'])
        p.inputs['Roughness'].default_value = .82
    _mats[nom] = m
    return m

# ------------------------------------------------------------------ tampon de géométrie
class Tampon:
    def __init__(s):
        s.v, s.f, s.c = [], [], []
    def solide(s, vs, fs, cs):
        """Ajoute un volume fermé et oriente ses faces vers l'extérieur par son volume signé."""
        vs = [V(v) for v in vs]
        c = sum(vs, V()) / len(vs)
        t = sum((vs[f[0]] - c).dot((vs[f[i]] - c).cross(vs[f[i + 1]] - c)) for f in fs for i in range(1, len(f) - 1))
        if t < 0:
            fs = [tuple(reversed(f)) for f in fs]
        o = len(s.v)
        s.v += vs
        s.f += [tuple(o + i for i in f) for f in fs]
        s.c += [cs] * len(fs) if isinstance(cs, str) else list(cs)
T = [Tampon()]

def boite(x0, x1, y0, y1, z0, z1, c, b=0., dessus=None):
    """Pavé. b chanfreine les douze arêtes, dessus colore la face haute."""
    if not b:
        vs = [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
        fs = [(1, 5, 7, 3), (0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4)]
        return T[-1].solide(vs, fs, [dessus or c] + [c] * 5)
    cx, cy, cz = (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2
    h = ((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2)
    vs, ix = [], {}
    S = (-1, 1)
    for s in [(a, e, f) for a in S for e in S for f in S]:
        for k in range(3):
            ix[s, k] = len(vs)
            q = [s[i] * (h[i] - (0 if i == k else b)) for i in range(3)]
            vs.append((cx + q[0], cy + q[1], cz + q[2]))
    fs, cs = [], []
    def face(idx, n, col):
        a, e, f = (V(vs[i]) for i in idx[:3])
        fs.append(tuple(idx) if (e - a).cross(f - a).dot(V(n)) > 0 else tuple(reversed(idx)))
        cs.append(col)
    for k in range(3):
        u, w = [i for i in range(3) if i != k]
        for s in S:
            def som(a, e):
                t = [0] * 3; t[k], t[u], t[w] = s, a, e
                return tuple(t)
            n = [0] * 3; n[k] = s
            face([ix[som(a, e), k] for a, e in ((-1, -1), (1, -1), (1, 1), (-1, 1))], n, dessus or c if k == 2 and s == 1 else c)
        for a in S:
            for e in S:
                def som2(s):
                    t = [0] * 3; t[k], t[u], t[w] = s, a, e
                    return tuple(t)
                n = [0] * 3; n[u], n[w] = a, e
                face([ix[som2(-1), u], ix[som2(1), u], ix[som2(1), w], ix[som2(-1), w]], n, c)
    for s in [(a, e, f) for a in S for e in S for f in S]:
        face([ix[s, k] for k in range(3)], s, c)
    o = len(T[-1].v)
    T[-1].v += [V(v) for v in vs]
    T[-1].f += [tuple(o + i for i in f) for f in fs]
    T[-1].c += cs

def extrude(P, axe, a0, a1, c, coupes=1, teinte=None):
    """Section (h, z) étirée le long de 'x' (h = y) ou de 'y' (h = x). teinte(arête, cellule) colore les côtés.
    coupes : nombre de cellules égales, ou liste des abscisses."""
    n = len(P)
    A = list(coupes) if isinstance(coupes, (list, tuple)) else [a0 + (a1 - a0) * i / coupes for i in range(coupes + 1)]
    coupes = len(A) - 1
    pt = (lambda a, h, z: (a, h, z)) if axe == 'x' else (lambda a, h, z: (h, a, z))
    vs = [pt(a, h, z) for a in A for h, z in P]
    fs, cs = [], []
    for k in range(coupes):
        for i in range(n):
            j = (i + 1) % n
            fs.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
            cs.append((teinte and teinte(i, k)) or c)
    from mathutils.geometry import tessellate_polygon
    tri = [tuple(t) for t in tessellate_polygon([[V((h, z, 0)) for h, z in P]])]
    aire = sum(P[i][0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * P[i][1] for i in range(n))
    for t in tri:
        a, b_, d = (P[i] for i in t)
        s = (b_[0] - a[0]) * (d[1] - a[1]) - (b_[1] - a[1]) * (d[0] - a[0])
        t = t if s * aire > 0 else t[::-1]
        fs.append(tuple(reversed(t))); cs.append(c)
        fs.append(tuple(coupes * n + i for i in t)); cs.append(c)
    T[-1].solide(vs, fs, cs)

def barre(a, b, l, h, c):
    """Barre droite de section l x h entre deux points."""
    a, b = V(a), V(b)
    x = (b - a).normalized()
    y = (V((0, 0, 1)) if abs(x.z) < .98 else V((0, 1, 0))).cross(x).normalized()
    z = x.cross(y)
    vs = [p + y * (s * l / 2) + z * (t * h / 2) for p in (a, b) for s in (-1, 1) for t in (-1, 1)]
    T[-1].solide(vs, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], c)

def tournage(x, y, S, c, n=8, teinte=None, phase=0.):
    """Volume de révolution vertical. S : (z, rayon) de bas en haut, un rayon nul ferme en pointe."""
    vs, rangs = [], []
    for z, r in S:
        if r <= 0:
            rangs.append([len(vs)]); vs.append((x, y, z))
        else:
            rangs.append(list(range(len(vs), len(vs) + n)))
            vs += [(x + r * math.cos(math.tau * (j + phase) / n), y + r * math.sin(math.tau * (j + phase) / n), z) for j in range(n)]
    fs, cs = [], []
    for k in range(len(rangs) - 1):
        a, b = rangs[k], rangs[k + 1]
        for j in range(n):
            q = (j + 1) % n
            f = (a[0], b[q], b[j]) if len(a) == 1 else (a[j], a[q], b[0]) if len(b) == 1 else (a[j], a[q], b[q], b[j])
            fs.append(f); cs.append((teinte and teinte(k, j)) or c)
    if len(rangs[0]) > 1:
        fs.append(tuple(reversed(rangs[0]))); cs.append(c)
    if len(rangs[-1]) > 1:
        fs.append(tuple(rangs[-1])); cs.append(c)
    T[-1].solide(vs, fs, cs)

def buisson(x, y, z, r, c, n=6):
    tournage(x, y, [(z, r * .55), (z + r * .55, r), (z + r * 1.15, r * .72), (z + r * 1.5, 0)], c, n)

# ------------------------------------------------------------------ registre des pièces
PIECES = {}
class Piece:
    pass

def piece(famille, habillage='Commun', raccords=None, pivot='', compat='', **attr):
    """Déclare une pièce source. raccords : {nom: (x, y, z, cap)}, tous exprimés depuis le pivot."""
    def deco(f):
        def enregistre(nom, *a, **k):
            p = Piece()
            p.nom, p.famille, p.habillage = nom, famille, k.pop('habillage', habillage)
            p.raccords = dict(k.pop('raccords', raccords) or {})
            p.pivot, p.compat, p.attr = pivot, k.pop('compat', compat), attr
            p.construit = lambda: f(*a, **k)
            assert nom not in PIECES, nom
            PIECES[nom] = p
        return enregistre
    return deco

def maillage(p, textures):
    """Construit une fois le maillage d'une pièce. Toutes les copies pointent vers lui."""
    T.append(Tampon())
    p.construit()
    b = T.pop()
    ordre = sorted(range(len(b.f)), key=lambda i: b.c[i] == 'verre')     # palette puis verre, même ordre dans Unity
    b.f, b.c = [b.f[i] for i in ordre], [b.c[i] for i in ordre]
    me = bpy.data.meshes.new('KR_' + p.nom)
    me.from_pydata([tuple(v) for v in b.v], [], b.f)
    pal = matiere('KR_Palette_' + ('Aqua' if p.habillage == 'Aqua' else 'Refuge'), textures)
    opaque, verre = any(c != 'verre' for c in b.c), 'verre' in b.c
    if opaque:
        me.materials.append(pal)
    if verre:
        me.materials.append(matiere('KR_Verre'))
    uv = me.uv_layers.new(name='UVMap')
    for i, poly in enumerate(me.polygons):
        c = b.c[i]
        poly.use_smooth = False
        poly.material_index = 1 if c == 'verre' and opaque else 0
        q = (.5, .5) if c == 'verre' else uv_case(c)
        for l in poly.loop_indices:
            uv.data[l].uv = q
    me.update()
    assert not me.validate(verbose=True), 'maillage corrigé : ' + p.nom
    return me
