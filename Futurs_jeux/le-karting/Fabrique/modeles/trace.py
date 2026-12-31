"""La ligne de course. Une seule courbe fermée donne le bitume, les vibreurs, la grille, les appuis, les protections
et le trajet de chaque pilote : rien ne peut se décaler. L'axe est échantillonné tous les 50 cm, normale vers la droite."""
from gabarits import *

DEMI, BORD = 1.40, 1.65      # demi-largeur du bitume, puis vibreur compris
COULOIR = .72                # écart d'un pilote à l'axe : deux files côte à côte
KARTS = ('kart', 'kart-violet', 'kart-jaune')


class Trace:
    """sommets (x, y, rayon du virage, hauteur) dans l'ordre de la course"""
    def __init__(t, sommets, pas=.5):
        P = [V((x, y, 0)) for x, y, _, _ in sommets]; brut, reperes = [], []
        for i, (p, (_, _, r, z)) in enumerate(zip(P, sommets)):
            a = (P[i - 1] - p).normalized(); b = (P[(i + 1) % len(P)] - p).normalized(); h = a.angle(b) / 2
            c = p + (a + b).normalized() * (r / math.sin(h)); u = p + a * r / math.tan(h) - c; v = p + b * r / math.tan(h) - c
            g = math.atan2(u.cross(v).z, u.dot(v)); n = max(4, math.ceil(abs(g) * r / .25))
            reperes.append((len(brut) + n // 2, z))
            brut += [V((c.x + u.x * math.cos(g * j / n) - u.y * math.sin(g * j / n), c.y + u.x * math.sin(g * j / n) + u.y * math.cos(g * j / n), 0)) for j in range(n + 1)]
        S = [0]
        for a, b in zip(brut, brut[1:] + brut[:1]): S.append(S[-1] + (b - a).length)
        t.T = S[-1]; t.n = round(t.T / pas); t.pas = t.T / t.n; cotes = [(S[i], z) for i, z in reperes]
        cotes = [(cotes[-1][0] - t.T, cotes[-1][1])] + cotes + [(cotes[0][0] + t.T, cotes[0][1])]
        t.L = []; j = 0
        for i in range(t.n):
            s_ = i * t.pas
            while S[j + 1] < s_: j += 1
            q = brut[j].lerp(brut[(j + 1) % len(brut)], (s_ - S[j]) / max(1e-9, S[j + 1] - S[j]))
            a, b = next((a, b) for a, b in zip(cotes, cotes[1:]) if a[0] <= s_ <= b[0]); f = (s_ - a[0]) / max(1e-9, b[0] - a[0])
            t.L.append(V((q.x, q.y, a[1] + (b[1] - a[1]) * f * (.6 + .4 * f * (3 - 2 * f)))))
        t.N = []
        for i in range(t.n):
            u = t.L[(i + 1) % t.n] - t.L[i - 1]; t.N.append(V((u.y, -u.x, 0)).normalized())

    def at(t, s_, d=0, dz=0):
        k = s_ / t.pas; i = math.floor(k); f = k - i; i %= t.n; j = (i + 1) % t.n
        return t.L[i].lerp(t.L[j], f) + t.N[i].lerp(t.N[j], f).normalized() * d + V((0, 0, dz))

    def proche(t, x, y):
        return min(range(t.n), key=lambda i: (t.L[i].x - x) ** 2 + (t.L[i].y - y) ** 2) * t.pas

    def ecart(t, x, y, sauf=None):
        """distance de l'axe le plus proche ; sauf : ignore les points à moins de 4 m le long de la piste"""
        r = 99
        for i, q in enumerate(t.L):
            if sauf is not None and min(abs(i - sauf), t.n - abs(i - sauf)) * t.pas < 4: continue
            r = min(r, math.hypot(q.x - x, q.y - y))
        return r


def bitume(t, ligne, sol_='anthracite', dessous='ivoire', grille=(), pont=None):
    """chaussée fermée ; le damier et les cases de la grille sont peints dans ses propres faces.
    pont : intervalle (début, fin) porté par des appuis, construit comme un second volume bout à bout"""
    X = [-BORD, -BORD, -DEMI, -1.05, -.7, -.35, 0, .35, .7, 1.05, DEMI, BORD, BORD]; Z = [None, .085] + [0] * 9 + [.085, None]; m = len(X)
    depart = round(ligne / t.pas) % t.n; cases = {}
    for g, d in grille:
        a = round((g + .95) / t.pas); cases.setdefault(a % t.n, set()).update(j for j in range(2, 10) if (X[j] + .1) * d > 0)

    def troncon(i0, n, ouvert):
        vs, fs, ms = [], [], []; rangs = n + 1 if ouvert else n
        for r in range(rangs):
            q, w = t.L[(i0 + r) % t.n], t.N[(i0 + r) % t.n]
            for x, z in zip(X, Z): vs.append((q.x + w.x * x, q.y + w.y * x, q.z + z if z is not None else q.z - min(.26, max(.0, q.z))))
        for r in range(n):
            i = (i0 + r) % t.n; k = r + 1 if ouvert else (r + 1) % n; vib = 'ivoire' if i // 2 % 2 else 'rouge'
            for j in range(m):
                b = (j + 1) % m; fs.append((r * m + j, r * m + b, k * m + b, k * m + j))
                if j in (1, 10): c = vib
                elif 2 <= j <= 9: c = ('ivoire' if (i + j) % 2 else 'noir') if (i - depart) % t.n < 2 else 'ivoire' if i in cases and j in cases[i] and j not in (5, 6) else sol_
                else: c = dessous if t.L[i].z > .3 else sol_
                ms.append(c)
        if ouvert: fs += [tuple(range(m - 1, -1, -1)), tuple(n * m + j for j in range(m))]; ms += [dessous] * 2
        emit(vs, fs, ms, detail=0)
    if pont is None:
        with part('Piste'): troncon(0, t.n, False)
        return
    a, b = pont
    with part('Piste'): troncon(b, (a - b) % t.n, True)
    with part('Pont'): troncon(a, (b - a) % t.n, True)

def grille(t, k, centre, pas=1.18):
    """places de départ en quinconce, de la dernière à la première"""
    return [(centre + (i - (k - 1) / 2) * pas, COULOIR if i % 2 else -COULOIR) for i in range(k)]


def pilotes(t, G, vitesse=4.1):
    """chacun s'installe par le trottoir, prend le même départ, garde sa file et revient sur sa case"""
    duree = s.i['paliers'][s.n - 1]['duree']; tours = max(2, round(vitesse * duree / t.T)); xe = -s.l / 4; se = t.proche(xe, s.F); ss = t.proche(-xe, s.F); milieu = G[len(G) // 2][0]
    pres = lambda a: milieu + (a - milieu + t.T / 2) % t.T - t.T / 2      # même tour que la grille
    se, ss = pres(se), pres(ss)
    def trottoir(a, b, d):
        n = max(1, math.ceil(abs(b - a) / .8)); Q = [t.at(a + (b - a) * j / n, d) for j in range(n + 1)]
        return [(q.x, max(q.y, s.F + .3), 0) for q in Q]
    for i, (g, d) in enumerate(G):
        n = round((t.T * tours - .12) / .55); ride = [tuple(t.at(g + (t.T * tours - .12) * j / n, d)) for j in range(n + 1)]
        place(ride, trottoir(se, g, BORD + .48), trottoir(g, ss, BORD + .92), pose='pilote', mode='piste', prop=KARTS[i % 3])


def muret(t, i0, i1, d, h=.42, ep=.14, teintes=('rouge', 'ivoire'), bas=0):
    """protection continue, posée sur le bord de la chaussée"""
    n = (i1 - i0) % t.n; vs, fs, ms = [], [], []
    if n < 2: return
    for k in range(n + 1):
        i = (i0 + k) % t.n; q, w = t.L[i], t.N[i]
        for x, z in ((d - ep / 2, bas), (d + ep / 2, bas), (d + ep / 2, h), (d - ep / 2, h)): vs.append((q.x + w.x * x, q.y + w.y * x, q.z + z))
        if k:
            for j in range(4): a = (k - 1) * 4 + j; b = (k - 1) * 4 + (j + 1) % 4; fs.append((a, b, b + 4, a + 4)); ms.append(teintes[k // 3 % 2])
    fs += [(3, 2, 1, 0), tuple(n * 4 + j for j in range(4))]; ms += [teintes[0]] * 2
    emit(vs, fs, ms, detail=0)


@module
def pile_pneus(m='rouge', h=2):
    for k in range(h): cyl((0, 0, .01 + k * .25), .29, .23, m if k == h - 1 else 'noir', 10)
    cyl((0, 0, .24 + (h - 1) * .25), .13, .012, 'nuit', 8)


def pneus(t, i0, i1, d, pas=.66, h=2, libre=lambda x, y: True):
    """mur de pneus à l'extérieur d'un virage, jamais sur une autre portion ni dans un passage"""
    n = (i1 - i0) % t.n or t.n; k = max(1, round(n * t.pas / pas)); pose_ = []
    for j in range(k):
        s_ = (i0 + (j + .5) * n / k) * t.pas; q = t.at(s_, d); i = int(s_ / t.pas) % t.n
        if t.L[i].z > .12 or not libre(q.x, q.y) or t.ecart(q.x, q.y) < BORD + .3 or abs(q.x) > s.l / 2 - .3 or q.y > s.p / 2 - .3: continue
        pile_pneus(('rouge', 'ivoire')[j % 2], h, at=(q.x, q.y, 0)); pose_.append((q.x, q.y, .82))
    return pose_


def rang(x0, x1, y, seed=0, h=.5, w=.36):
    """un rang de lavande taillé, épis violets sur feuillage"""
    r = random.Random(f'{seed} {y:.2f} {x0:.2f}'); n = max(2, round((x1 - x0) / .42)); vs, fs, ms = [], [], []
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n; f = .55 if i in (0, n) else r.uniform(.86, 1.12); dy = r.uniform(-.03, .03)
        for a, z in ((-1, 0), (-1.12, .42), (-.5, .95), (.5, 1), (1.12, .45), (1, 0)): vs.append((x, y + dy + a * w * f, z * h * f))
        if i:
            for j in range(6): a = (i - 1) * 6 + j; b = (i - 1) * 6 + (j + 1) % 6; fs.append((a, a + 6, b + 6, b)); ms.append(('feuille2', 'violet', 'rose' if (i + int(y * 7)) % 5 == 0 else 'violet', 'violet', 'feuille2', 'feuille2')[j])
    fs += [tuple(range(6)), tuple(n * 6 + j for j in range(5, -1, -1))]; ms += ['violet'] * 2
    emit(vs, fs, ms, detail=0)


def lavandes(t, x0, x1, y0, y1, reserves=(), pas=.98, seed=0, marge=.62):
    """rangs parallèles partout où la piste laisse la place ; reserves : cercles (x, y, rayon)"""
    y = y0
    while y <= y1:
        run = None; x = x0
        while x <= x1 + .21:
            ok = x <= x1 and t.ecart(x, y) > BORD + marge and all(math.hypot(x - a, y - b) > r for a, b, r in reserves)
            if ok and run is None: run = x
            if not ok and run is not None:
                if x - .2 - run > 1.0: rang(run, x - .2, y, seed)
                run = None
            x += .2
        y += pas


def feux(x, y, z, n=5):
    """rampe de départ : cinq feux tournés vers la grille et vers la caméra"""
    box((x, y, z), (n * .34 + .16, .2, .42), 'nuit', b=.04)
    for j in range(n): cyl_y = x + (j - (n - 1) / 2) * .34; tube([(cyl_y, y - .1, z), (cyl_y, y - .15, z)], .12, 'vert' if j < 5 else 'rouge', 10)


def portique(t, s_, h=2.9, m='rouge', damier=True, lum=False):
    """un portique d'arrivée en travers de la piste, orienté comme elle"""
    a, b = t.at(s_, -BORD - .32), t.at(s_, BORD + .32); z = t.at(s_).z; u = (b - a).normalized(); cap = math.degrees(math.atan2(u.y, u.x)); c = (a + b) / 2; w = (b - a).length
    for q in (a, b):
        cyl((q.x, q.y, 0), .24, .3, 'noir', 12); poutre((q.x, q.y, .25), (q.x, q.y, z + h), .2, .2, m, 0)
    n = 10; e = (w + .36) / n
    for j in range(n):
        for k in range(2 if damier else 1):
            d = (j - (n - 1) / 2) * e; box((c.x + u.x * d, c.y + u.y * d, z + h + .16 + k * .3), (e, .2, .3), 'ivoire' if (j + k) % 2 else 'noir', rot=(0, 0, cap), b=0, detail=0)
    if lum:
        for j in range(5): d = (j - 2) * .5; q = V((c.x + u.x * d, c.y + u.y * d, z + h - .1)); boule(q, .09, 'lueur', 7, 4)


def projecteur(x, y, h=6.2, cap=0):
    """mât d'éclairage à quatre lampes"""
    cyl((x, y, 0), .3, .22, 'beton2', 10); cyl((x, y, .2), .11, h - .2, 'argent', 8, .07); r = math.radians(cap); c, d = math.cos(r), math.sin(r)
    box((x, y, h), (1.25, .16, .62), 'nuit', rot=(24, 0, cap), b=.03)
    for i in (-1, 1):
        for k in (-1, 1): box((x + i * .3 * c + .11 * d, y + i * .3 * d - .11 * c, h + k * .15 - .03), (.46, .1, .22), 'lueur', rot=(24, 0, cap), b=0)


def arche_pneu(t, s_, r=1.95, ep=.62):
    """un pneu géant à demi enterré que toute la course traverse"""
    c = t.at(s_); w = t.N[int(s_ / t.pas) % t.n]; n = 18; q = lambda a, R_: (c.x + w.x * R_ * math.cos(a), c.y + w.y * R_ * math.cos(a), max(0, c.z + R_ * math.sin(a) - .0))
    u = V((-w.y, w.x, 0)); A = [math.pi * j / n for j in range(n + 1)]
    with part('Pneu géant'):
        vs, fs, ms = [], [], []
        for a in A:
            for R_, e in ((r, -.5), (r + .28, -.62), (r + .8, -.62), (r + 1.0, -.4), (r + 1.0, .4), (r + .8, .62), (r + .28, .62), (r, .5)):
                p = q(a, R_); vs.append((p[0] + u.x * e * ep * 1.5, p[1] + u.y * e * ep * 1.5, p[2]))
        for i in range(n):
            for j in range(8): a_, b_ = i * 8 + j, i * 8 + (j + 1) % 8; fs.append((a_, b_, b_ + 8, a_ + 8)); ms.append('jaune' if j in (1, 5) and i % 6 in (1, 2, 3) else 'anthracite' if j == 3 and i % 2 else 'noir')
        fs += [tuple(range(7, -1, -1)), tuple(n * 8 + j for j in range(8))]; ms += ['noir'] * 2
        emit(vs, fs, ms, detail=0)


def arcade(A, B, za, zb, ep=.7, m='calcaire', m2='sable'):
    """une arche de pierre sous le tablier, du pied A au pied B ; za, zb : dessous de la chaussée"""
    A, B = V((A[0], A[1], 0)), V((B[0], B[1], 0)); u = (B - A).normalized(); w = V((u.y, -u.x, 0)) * ep / 2; U_ = [0, .13, .135] + [.135 + .73 * j / 8 for j in range(1, 8)] + [.865, .87, 1]; vs, fs, ms = [], [], []
    for f in U_:
        z = za + (zb - za) * f; k = (f - .5) / .366; bas = 0 if abs(k) > 1.005 else max(.05, (z - .3) * (.45 + .55 * math.sqrt(max(0, 1 - k * k)))); p = A.lerp(B, f)
        for q, h in ((p + w, bas), (p - w, bas), (p - w, z), (p + w, z)): vs.append((q.x, q.y, h))
    n = len(U_)
    for i in range(n - 1):
        for j in range(4): a, b = i * 4 + j, i * 4 + (j + 1) % 4; fs.append((a, b, b + 4, a + 4)); ms.append(m2 if j == 0 else m)
    fs += [(3, 2, 1, 0), tuple((n - 1) * 4 + j for j in range(4))]; ms += [m] * 2
    emit(vs, fs, ms, detail=0)


def appuis_piste(t, pierre=False, pas=2.6):
    """piles sous les parties hautes, jamais au travers d'une portion plus basse"""
    d = pas; avant = None
    for i in range(t.n):
        q, w = t.L[i], t.N[i]; d += t.pas
        if q.z < .75: avant = None; continue
        if d < pas: continue
        z = q.z - .29; P = [q + w * x for x in (-1.25, 1.25)]
        if any(t.ecart(p.x, p.y, i) < BORD + .42 for p in (*P, q)): avant = None; continue
        d = 0
        if pierre:
            if avant is not None and (q - avant[0]).length < pas * 1.35: arcade(avant[0], q, avant[1], z, 2.3)
            else: bloc(q.x - .3, q.x + .3, q.y - .3, q.y + .3, 0, z, 'calcaire')
            avant = (q, z)
        else:
            for p in P: poutre((p.x, p.y, 0), (p.x, p.y, z + .05), .2, .2, 'bois', 0)
            poutre((P[0].x, P[0].y, z - .12), (P[1].x, P[1].y, z - .12), .18, .2, 'clair', 0)
            if z > 1.3: poutre((P[0].x, P[0].y, .15), (P[1].x, P[1].y, z - .25), .08, .08, 'bois', 0)


def hauteurs(t, seuil):
    """la partie de piste au-dessus du seuil, même si elle passe par le départ de la courbe"""
    i0 = next(i for i in range(t.n) if t.L[i].z > seuil and t.L[i - 1].z <= seuil); i1 = i0
    while t.L[(i1 + 1) % t.n].z > seuil: i1 += 1
    return i0, i1 % t.n


def virages(t, seuil=.1):
    """intervalles d'indices où la piste tourne franchement vers la gauche (>0) ou la droite (<0)"""
    R_ = []
    for i in range(t.n):
        c = t.N[i - 1].cross(t.N[(i + 1) % t.n]).z / 2; g = 1 if c > seuil else -1 if c < -seuil else 0
        if g and R_ and R_[-1][2] == g and i - R_[-1][1] <= 2: R_[-1][1] = i
        elif g: R_.append([i, i, g])
    return R_
