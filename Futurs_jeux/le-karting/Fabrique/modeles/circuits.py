"""Les trois circuits du Karting : la Piste des Lavandes, l'Anneau de glisse et le Grand Huit."""
from gabarits import *
from trace import *


def _abords(t, G, ligne, h=2, libre=lambda x, y: True, evite=()):
    """murs de pneus à l'extérieur des virages, sans fermer le trottoir des pilotes"""
    bas = s.F + 3.05 - BORD
    ok = lambda x, y: (y > bas + 1.2 or abs(x) > s.l / 4 + 2.6) and y > s.F + .3 and libre(x, y) and all(math.hypot(x - u, y - v) > e for u, v, e in evite)
    return [q for a, b, g in virages(t) for q in pneus(t, a - 2, b + 3, (BORD + .36) * g, h=h, libre=ok)]


@gabarit('piste-lavandes')
def piste_lavandes(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; ys, z = F + 3.05, .05; yb = p / 2 - .75 - BORD - (.3 if n > 3 else 0); a = l / 2 - .7 - BORD
    if n == 1: S = [(-5.6, ys, 2.3, z), (5.6, ys, 2.3, z), (5.6, ys + 5.0, 2.3, z), (-5.6, ys + 5.0, 2.3, z)]
    elif n == 2: S = [(-6.7, ys, 2.4, z), (6.7, ys, 2.4, z), (6.7, yb - .7, 2.4, z), (2.9, yb - .7, 1.9, z), (0, ys + 4.6, 2.2, z), (-2.9, yb - .7, 1.9, z), (-6.7, yb - .7, 2.4, z)]
    elif n == 3: S = [(-7.6, ys, 2.4, z), (7.6, ys, 2.4, z), (7.6, yb, 2.6, z), (-1.2, yb, 1.9, z), (-1.2, ys + 4.4, 1.9, z), (-7.6, ys + 4.4, 1.9, z)]
    elif n == 4: S = [(-a, ys, 2.4, z), (a, ys, 2.4, z), (a, yb, 2.6, z), (-a, yb, 2.6, z)]
    else: S = [(-a, ys, 2.4, z), (a, ys, 2.4, z), (a, yb, 2.1, z), (3.9, yb, 2.1, z), (3.9, ys + 4.2, 1.9, z), (-1.2, ys + 4.2, 1.9, z), (-1.2, yb, 1.9, z), (-a, yb, 2.6, z)]
    t = Trace(S); G = grille(t, k, t.proche(-.6, ys)); ligne = G[-1][0] + 1.35
    bitume(t, ligne, grille=G)
    with part('Pneus'): murs = _abords(t, G, ligne, libre=lambda x, y: n < 5 or ((abs(x - 1.35) > 1.2 or y < yb - .9) and abs(x + 4.4) > 1.0 and not (-4 < x < 1 and y < yb - 1.2 and y > ys + 2.4)))
    with part('Portique de départ'): portique(t, ligne + .4, 2.75, C['a'], lum=n > 2)
    employe(min(l / 2 - .6, t.at(ligne + .4).x + .3), F + .75, 0)
    pilotes(t, G); R_ = []
    tour = {1: None, 2: None, 3: (3.6, 1.0), 4: (-4.4, .9), 5: (1.35, yb + .3)}[n]
    if tour:
        x, y = tour; h = (0, 0, 2.6, 3.4, 4.2, 5.0)[n]; R_.append((x, y, 1.75))
        with part('Tour de chrono'):
            bloc(x - .8, x + .8, y - .7, y + .7, 0, h, 'calcaire3', b=.05); bloc(x - 1.0, x + 1.0, y - .9, y + .9, h, h + 1.05, 'vitre', b=.04); bloc(x - 1.2, x + 1.2, y - 1.1, y + 1.1, h + 1.05, h + 1.27, C['a'], b=.05)
            box((x, y - .75, h - .75), (1.3, .1, .8), 'nuit', b=.03); [box((x + dx, y - .82, h - .75), (.24, .05, .5), 'lueur', b=0) for dx in (-.38, 0, .38)]
            fanion(x, y, h + 1.27, C['c'])
    if n >= 4:
        s_ = t.proche(1.6 if n == 4 else -4.4, yb)
        herbe = type('Herbe', (), dict(at=lambda _, q: V((t.at(q).x, t.at(q).y, 0)), N=t.N, pas=t.pas, n=t.n))      # ses deux flancs posent dans l'herbe, pas à hauteur du bitume
        arche_pneu(herbe(), s_)
    if n == 5:
        with part('Projecteurs'):
            for x, y, c in ((-l / 2 + .5, p / 2 - .5, 40), (l / 2 - .5, p / 2 - .5, -40)): projecteur(x, y, 5.6, c); R_.append((x, y, .9))
    with part('Lavandes'): lavandes(t, -l / 2 + .6, l / 2 - .6, ys + 2.6, p / 2 - .5, R_ + murs + ([(1.6, yb, 3.5)] if n == 4 else [(-4.4, yb, 3.5)] if n == 5 else []), seed=n)
    with part('Drapeaux'):
        for sg in (-1, 1): drapeau(C['a'] if sg < 0 else C['b'], 3.4, at=(sg * (l / 2 - .5), F + 1.0, 0))


@gabarit('anneau-glisse')
def anneau_glisse(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; r = (3.9, 4.25, 4.6, 4.9, 5.2)[n - 1]; cy = F + 3.05 + r; z = .05
    S = [(r * math.cos(b), cy + r * math.sin(b)) for b in [-math.pi / 2 + TAU * j / 8 for j in range(8)]]; e = r / math.cos(TAU / 16)
    S = [(e * math.cos(b), cy + e * math.sin(b), r * .995, z) for b in [-math.pi / 2 - TAU / 16 + TAU * j / 8 for j in range(8)]]
    t = Trace(S); G = grille(t, k, t.proche(0, F), 1.42); ligne = G[-1][0] + 1.35
    bitume(t, ligne, sol_='ardoise', grille=G)
    ok = lambda x, y: y > cy - r * .35 and abs(x) < l / 2 - .3
    with part('Pneus'): pneus(t, 0, 0, BORD + .36, h=2, libre=ok)
    pilotes(t, G, 3.9); employe(l / 2 - 1.2, F + .7, 0); ri = r - BORD
    with part('Coeur'):
        if n == 1:
            for j in range(4): y = cy - ri + .8 + j * (2 * ri - 1.6) / 3; dx = math.sqrt(max(0, (ri - .55) ** 2 - (y - cy) ** 2)); dx > .5 and rang(-dx, dx, y, 1)
        else:
            R0 = min(ri - .55, 1.35 + .22 * n)
            prisme(cercle(0, cy, R0 + .24, 24), 0, .34, 'calcaire3', 'calcaire2', b=.04); prisme(cercle(0, cy, R0, 24), .30, .37, 'eau', 'eau')
            for j in range(8):
                b = TAU * j / 8; q = (R0 * .72 * math.cos(b), cy + R0 * .72 * math.sin(b)); tube(crv([(*q, .36), (q[0] * .72, cy + (q[1] - cy) * .72, .95 + .12 * n), (q[0] * .28, cy + (q[1] - cy) * .28, .42)], 7), .05, 'ecume', 5)
            m = max(0, round((ri - R0 - .5) / .8))
            for j in range(12):
                b = TAU * (j + .5) / 12; d = R0 + .24 + (ri - R0 - .24) / 2
                if ri - R0 > .95: boule((d * math.cos(b), cy + d * math.sin(b), .2), .3, 'violet', 8, 5, (1, 1, .9))
    if n >= 2:
        with part('Gradins de pneus'):
            for sg in (-1, 1):
                for j in range(3 if n < 4 else 5): pile_pneus(('jaune', 'noir')[j % 2], 2 + (j + n) % 3, at=(sg * (l / 2 - .5), cy - 1.6 + j * .75, 0))
    if n >= 3:
        with part('Portiques'):
            for b in (0, math.pi): portique(t, t.proche(9 * math.cos(b), cy + 1.2), 2.9 + .15 * n, C['b'], lum=n > 3)
    if n >= 4:      # un kart géant sur son mât, au centre de la fontaine
        h = 3.4 if n == 4 else 4.4
        with part('Enseigne géante'):
            cyl((0, cy, .3), .34, h - .3, 'argent', 12, .24); cyl((0, cy, h - .12), .8, .2, C['a'], 16); kart_geant(C['a'] if n == 4 else 'or_', at=(0, cy, h + .08), yaw=28)
    if n == 5:
        with part('Lumières'):
            for j in range(6): b = math.pi / 2 + (j - 2.5) * .5; projecteur((r + BORD + .62) * math.cos(b) * .99, min(p / 2 - .4, cy + (r + BORD + .62) * math.sin(b)), 4.6, math.degrees(b) - 90) if abs((r + BORD + .62) * math.cos(b)) < l / 2 - .7 and cy + (r + BORD + .62) * math.sin(b) < p / 2 - .35 else None


@module
def kart_geant(m):
    from equipement import sprint
    e = 1.9
    prisme([(x * e, y * e) for x, y in arrondi(rect(-.44, .44, -.62, .72), .16, 3)], .1 * e, .24 * e, 'nuit'); prisme([(x * e, y * e) for x, y in [(-.5, -.62), (-.34, -.98), (.34, -.98), (.5, -.62)]], .1 * e, .36 * e, m, b=.05)
    for sg in (-1, 1):
        bloc(sg * .52 * e - .11 * e, sg * .52 * e + .11 * e, -.3 * e, .38 * e, .12 * e, .4 * e, m, b=.05)
        for y in (-.6, .56): tube([(sg * .42 * e, y * e, .2 * e), (sg * .62 * e, y * e, .2 * e)], .2 * e, 'noir', 14, False); tube([(sg * .615 * e, y * e, .2 * e), (sg * .635 * e, y * e, .2 * e)], .1 * e, 'jaune', 10, False)
    box((0, .42 * e, .56 * e), (.5 * e, .14 * e, .62 * e), 'anthracite', rot=(-12, 0, 0), b=.04); box((0, .1 * e, .32 * e), (.5 * e, .56 * e, .14 * e), 'anthracite', b=.03); tube([(-.17 * e, -.3 * e, .62 * e), (.17 * e, -.3 * e, .62 * e)], .04 * e, 'argent', 6)


@gabarit('grand-huit')
def grand_huit(n):
    """deux boucles superposées : la course passe sous le pont, monte derrière, puis franchit sa propre trace"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; z = .05; H = (2.55, 2.8, 3.05, 3.3, 3.55)[n - 1]; a = (7.5, 8.0, 8.4, 8.75, 9.05)[n - 1]
    ys = F + 3.05; y1 = ys + 4.15; yb = p / 2 - .3 - BORD; y2 = yb - 4.15; r = 2.07; c = 3.3
    S = [(-a, ys, r, z), (a, ys, r, z), (a, y1, r, z), (c, y1, 2.6, z), (-c, y2, 2.6, z), (-a, y2, r, z), (-a, yb, r, z + .12 * H), (a, yb, r, .93 * H), (a, y2, r, H), (c, y2, 2.6, H), (-c, y1, 2.6, H * .74), (-a, y1, r, .26 * H)]
    t = Trace(S); G = grille(t, k, t.proche(-.4, ys), 1.18); ligne = G[-1][0] + 1.3
    leve, haut = hauteurs(t, .1), hauteurs(t, .62)
    bitume(t, ligne, dessous='creme', grille=G, pont=leve)
    with part('Parapets'):
        i0, i1 = haut
        for d in (-1, 1): muret(t, i0, i1, d * (BORD - .07), .5)
    with part('Appuis'): appuis_piste(t, pierre=n >= 4, pas=2.6 if n < 4 else 2.9)
    with part('Pneus'):
        ym = (y1 + y2) / 2      # rien contre la restanque du tunnel, les rangs de lavande ni la tribune
        ok = lambda x, y: (y > ys + .2 or abs(x) > l / 4 + 2.6) and y > F + .3 and (n < 2 or x > -c + .5 or y < ym + .3) and not (n > 2 and x > c + 1.1 and abs(y - ym) < .95) and all(abs(y - v) > .72 or abs(x) > a - 2.1 for v in (ys + 2.07, yb - 2.07))
        for b, e, g in virages(t): pneus(t, b - 1, e + 2, (BORD + .36) * g, h=2, libre=ok)
    with part('Portique de départ'): portique(t, ligne + .35, 2.8, C['a'], lum=n > 2)
    pilotes(t, G, 4.4); employe(l / 2 - .7, F + .8, 0)
    ym = (y1 + y2) / 2; R_ = []
    if n >= 2:      # la boucle ouest s'engouffre sous une restanque plantée
        with part('Tunnel'):
            i0, i1 = t.proche(-c - 1.6, y2) / t.pas, t.proche(-a + .1, y2 + .9) / t.pas; i0, i1 = round(i0), round(i1); e = 2.55 + .0 * n; vs, fs, ms = [], [], []; L = list(range(i0, i1 + 1, 1))
            for i in L:
                q, w = t.L[i % t.n], t.N[i % t.n]
                for x, h in ((-BORD - .06, 0), (-BORD - .38, 0), (-BORD - .34, e), (BORD + .34, e), (BORD + .38, 0), (BORD + .06, 0), (BORD + .06, e - .55), (BORD * .6, e - .22), (-BORD * .6, e - .22), (-BORD - .06, e - .55)): vs.append((q.x + w.x * x, q.y + w.y * x, h))
            for j in range(len(L) - 1):
                for m in range(10): u, v = j * 10 + m, j * 10 + (m + 1) % 10; fs.append((u, v, v + 10, u + 10)); ms.append('feuille3' if m == 2 else ('calcaire', 'sable')[(j // 2 + m) % 2])
            # deux couronnes convexes ferment les bouts sans boucher la chaussée
            N_ = (len(L) - 1) * 10
            for quad in ((0, 9, 2, 1), (9, 8, 2), (8, 7, 3, 2), (7, 6, 3), (6, 5, 4, 3)): fs.append(quad); ms.append('calcaire3'); fs.append(tuple(N_ + v for v in quad[::-1])); ms.append('calcaire3')
            emit(vs, fs, ms, detail=0)
            for j in range(2, len(L) - 2, 3): q = t.L[L[j] % t.n]; w = t.N[L[j] % t.n]; [boule((q.x + w.x * x, q.y + w.y * x, e + .12), .3, 'violet', 8, 5, (1, 1, .8)) for x in (-1.1, 0, 1.1)]
    if n >= 3:      # la tribune du croisement, dans le creux est
        with part('Tribune'):
            x0, x1 = c + 1.5, min(l / 2 - .4, a + .9)
            bloc(x0, x1, ym - .52, ym + .52, 0, .55, 'calcaire3', b=.03); bloc(x0, x1, ym, ym + .52, .55, 1.0, 'calcaire3', b=.03); m = max(3, int((x1 - x0) / .62))
            for r_, zz in ((ym - .22, .55), (ym + .3, 1.0)):
                for j in range(m): box((x0 + (j + .5) * (x1 - x0) / m, r_, zz + .1), (.46, .34, .2), (C['a'], C['b'], C['c'])[(j + (r_ > ym)) % 3], b=.03)
    if n >= 4:
        with part('Tour des commissaires'):
            x = -l / 2 + 1.0; bloc(x - .6, x + .6, ym - .55, ym + .55, 0, 4.6, 'calcaire', b=.05); bloc(x - .85, x + .85, ym - .6, ym + .6, 4.6, 5.5, 'vitre', b=.04); bloc(x - .95, x + .95, ym - .7, ym + .7, 5.5, 5.72, C['a'], b=.05); fanion(x, ym, 5.72, C['c'])
    if n == 5:      # un casque intégral géant veille sur le croisement, visière tournée vers le public
        with part('Casque géant'):
            x, y, h = -c - 1.15, ym - .05, 5.2
            cyl((x, y, 0), .42, h, 'calcaire3', 12, .32); cyl((x, y, h), 1.0, .22, 'ivoire', 18)
            # pôles aux oreilles : la bande de course file d'avant en arrière, la visière fait le tour du visage
            R_, na, ne = 1.25, 24, 11; vs, fs, ms = [(R_, 0, 0)], [], []; pas_ = TAU / na
            for u in range(1, ne):
                o = math.pi * u / ne
                for q in range(na):
                    f_ = -math.pi + q * pas_; m_ = 1.16 if -1.1 < f_ < -.2 and 2 < u < ne - 2 else 1      # la mentonnière avance
                    vs.append((R_ * math.cos(o), -R_ * math.sin(o) * math.cos(f_) * m_, max(-.86 * R_, R_ * math.sin(o) * math.sin(f_))))
            vs.append((-R_, 0, 0))
            def teinte_(u, q):      # u : tranche de gauche à droite, q : rang de l'avant vers le dessus
                f_ = -math.pi + (q + .5) * pas_
                if 1 <= u <= ne - 2 and -.27 < f_ < .53: return 'vitre2' if f_ > .27 and 5 < u < 9 else 'nuit'
                if u in (4, 6) and -.80 < f_ < -.52: return 'nuit'
                return 'ivoire' if u == ne // 2 else C['a']
            for q in range(na):
                w = (q + 1) % na; fs.append((0, 1 + q, 1 + w)); ms.append(teinte_(0, q)); b = 1 + (ne - 2) * na; fs.append((b + q, len(vs) - 1, b + w)); ms.append(teinte_(ne - 1, q))
                for u in range(ne - 2): b = 1 + u * na; fs.append((b + q, b + na + q, b + na + w, b + w)); ms.append(teinte_(u + 1, q))
            emit(vs, fs, ms, at=(x, y, h + 1.2), rot=(-20, 0, 0), detail=0)
            for sg in (-1, 1): tube([(x + sg * 1.12, y, h + 1.2), (x + sg * 1.32, y, h + 1.2)], .24, 'ivoire', 10, False)      # les pivots de visière
        with part('Projecteurs'):
            for x, y, q in ((l / 2 - .32, ym, -90), (-l / 2 + .35, F + 1.1, 20), (l / 2 - .35, F + 1.1, -20)): projecteur(x, y, 6.8, q)
    with part('Lavandes'):
        for y in (ys + 2.07, yb - 2.07):
            x0 = a - 2.6
            for u, v in ((-x0, -.6), (.6, x0)): rang(u, v, y, n, .42, .3)


# ---------------------------------------------------------------- le repère des plateaux, à côté des circuits
communs = __import__('communs')      # une simple affectation : changer ce décor ne reconstruit pas les bâtiments


def borie():
    """cabane de pierre sèche en encorbellement, le repère des plateaux ; rang de lavande et cyprès à ses pieds"""
    r = random.Random(7); prisme([(3.7 * math.cos(TAU * k / 12) * r.uniform(.94, 1.06), 3.4 * math.sin(TAU * k / 12) * r.uniform(.94, 1.06)) for k in range(12)], -.1, .28, 'mousse', 'mousse', b=.08)
    R_ = [2.5, 2.52, 2.46, 2.36, 2.2, 1.98, 1.7, 1.36, .96, .5]
    for k, q in enumerate(R_):      # une assise par rang, légèrement irrégulière
        P_ = [(q * math.cos(TAU * (j + k % 2 / 2) / 14) * r.uniform(.97, 1.03), .5 + q * math.sin(TAU * (j + k % 2 / 2) / 14) * r.uniform(.97, 1.03)) for j in range(14)]
        prisme(P_, .2 + k * .44, .2 + (k + 1) * .44 + .02, ('sable', 'creme', 'calcaire3')[k % 3], b=.03)
    prisme([(.36 * math.cos(TAU * j / 8), .5 + .36 * math.sin(TAU * j / 8)) for j in range(8)], 4.55, 4.8, 'calcaire3', b=.04)
    bloc(-.55, .55, -2.12, -1.4, .2, 1.75, 'nuit', b=0); bloc(-.8, -.55, -2.2, -1.4, .2, 1.8, 'calcaire3', b=.03); bloc(.55, .8, -2.2, -1.4, .2, 1.8, 'calcaire3', b=.03); bloc(-.95, .95, -2.24, -1.4, 1.75, 2.05, 'sable', b=.04)
    for x in (-1, 1): rang(x * 2.0 - .8, x * 2.0 + .8, -2.75, 3 + x, .5, .3)


communs.COMMUNS['borie'] = borie
