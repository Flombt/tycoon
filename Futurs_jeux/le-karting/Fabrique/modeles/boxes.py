"""Le défi du pit-stop et le hangar des simulateurs."""
import gabarits as G
from equipement import _sprint
from gabarits import *
from trace import pile_pneus


def servante(x, y, m):
    """desserte d'atelier à tiroirs"""
    box((x, y, .48), (.62, .42, .72), m, b=.04); [box((x, y - .22, .30 + j * .2), (.5, .02, .03), 'argent', b=0) for j in range(3)]; box((x, y, .87), (.68, .48, .06), 'nuit', b=.02)
    for a in (-.22, .22): cyl((x + a, y, 0), .07, .12, 'noir', 8)


@gabarit('pit-stop')
def pit_stop(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; nb = (1, 2, 2, 3, 4)[n - 1]; pas = 3.3; w = nb * pas; yk = F + 3.35; H = (2.2, 2.6, 3.1, 3.5, 4.0)[n - 1]; yb = p / 2 - .35
    X = [(j - (nb - 1) / 2) * pas for j in range(nb)]; a, b = -w / 2 - .25, w / 2 + .25
    aplat(rect(a, b, F + .5, yb), .02, 'beton2')
    with part('Atelier'):
        y0 = yb - (1.3 + .15 * n); bloc(a, b, yb - .2, yb, 0, H, 'calcaire3', b=.02)
        for j in range(nb):      # une baie par équipe, son numéro en façade
            x = X[j]; bloc(x - pas / 2 + .2, x + pas / 2 - .2, yb - .27, yb - .2, .02, H - .75, 'ardoise', b=0)
            for z in (.5, .95, 1.4): box((x, yb - .34, z), (pas - .9, .14, .05), 'argent', b=0)
            for q in (-.8, 0, .8): tube([(x + q, yb - .54, 1.24), (x + q, yb - .33, 1.24)], .25, 'noir', 10, False); tube([(x + q, yb - .55, 1.24), (x + q, yb - .54, 1.24)], .12, 'jaune', 8, False)
        for x in [a + .12] + [x + pas / 2 for x in X[:-1]] + [b - .12]: bloc(x - .1, x + .1, y0, yb - .2, 0, H, C['b'], b=.02)
        if n >= 2:
            bloc(a - .15, b + .15, y0 - .3, yb + .1, H, H + .18, C['a'], b=.04); m = round((b - a) / .4)
            for j in range(m): e = (b - a + .3) / m; box((a - .15 + (j + .5) * e, y0 - .34, H + .02), (e, .08, .34), 'ivoire' if j % 2 else 'noir', b=0, detail=0)
        if n >= 3: enseigne('PIT-STOP', 3.0, .62, C['nuit'], lum=n > 3, at=(0, y0 - .32, H + .52))
    M_ = [k // nb + (j < k % nb) for j in range(nb)]
    for j, x in enumerate(X):
        with part('Kart sur chandelles'):
            for y in (yk - .42, yk + .42): box((x, y, .20), (.5, .16, .40), 'jaune', b=.03)      # le châssis pose dessus, roues dans le vide
            _sprint((C['a'], C['b'], C['c'])[j % 3], at=(x, yk, .30))
        Q = [(-.98, -.56), (.98, .54), (.98, -.56), (-.98, .54)][:M_[j]]
        for q, (dx, dy) in enumerate(Q):
            P_ = (x + dx, yk + dy, .02); allee = x + math.copysign(pas / 2, dx)
            # l'allée longe le box ; on arrive et on repart sans passer derrière un collègue accroupi
            place(P_, [(allee - .16, F + .95, 0), (allee - .16, yk + dy, .02)], [(allee + .16, yk + dy, .02), (allee + .16, F + .55, 0)], pose='travail', cap=90 if dx < 0 else 270)
        servante(x, y0 - .05 if n > 1 else yb - .9, (C['c'], C['a'], C['b'])[j % 3])
    for j in range(nb): employe(X[j] + .75, y0 - .1, .02)
    if n >= 4:
        with part('Chronomètre'):
            x = a - .0 + .9; poteaux([(x - .5, y0 + .2), (x + .5, y0 + .2)], H, H + 1.5, 'nuit', .1); bloc(x - .85, x + .85, y0 + .1, y0 + .3, H + .55, H + 1.5, 'nuit', b=.03); [box((x + d, y0 + .06, H + 1.02), (.26, .05, .5), 'lueur', b=0) for d in (-.5, -.12, .28)]
    if n == 5:
        with part('Mur de pneus'):
            for sg in (-1, 1):
                for j in range(4): pile_pneus(('rouge', 'noir', 'ivoire', 'noir')[j], 5 - j % 2, at=(sg * (l / 2 - .32 - .0), F + 1.6 + j * .66 + (sg > 0) * .0, 0)) if l / 2 - .62 > b else None
    if n < 5: [pile_pneus(('noir', 'rouge', 'ivoire')[j % 3], 1 + (j + n) % 4, at=(sg * (w / 2 + 1.0 + .62 * (j // 2)), yb - .4 - (j % 2) * .62, 0)) for sg in (-1, 1) for j in range(2 + n) if w / 2 + 1.32 + .62 * (j // 2) < l / 2]


def simulateur(x, y, m):
    """le baquet du pilote"""
    box((x, y + .10, .46), (.52, .52, .18), m, b=.05); box((x, y - .22, .82), (.52, .14, .60), m, rot=(12, 0, 0), b=.05); box((x, y - .30, .88), (.18, .05, .36), 'ivoire', rot=(12, 0, 0), b=0)
    for sg in (-1, 1): bloc(x + sg * .22 - .03, x + sg * .22 + .03, y - .24, y - .18, .20, .40, 'argent', b=0)


def poste(x, y, grand=False):
    """châssis, volant et écran, distincts du baquet où l'on s'assoit"""
    for sg in (-1, 1): bloc(x + sg * .32 - .04, x + sg * .32 + .04, y - .32, y + 1.02, .02, .14, 'nuit', b=.01)
    for q in (-.26, .98): bloc(x - .36, x + .36, y + q - .04, y + q + .04, .14, .20, 'nuit', b=0)
    tube([(x, y + .88, .20), (x, y + .56, .66)], .04, 'argent', 6); tube([(x - .18, y + .54, .68), (x + .18, y + .54, .68)], .04, 'noir', 7)
    w = .62 if not grand else .70
    bloc(x - .05, x + .05, y + .98, y + 1.06, .14, .95, 'nuit', b=0); box((x, y + 1.06, 1.22), (2 * w, .08, .74), 'nuit', b=.03); box((x, y + 1.01, 1.36), (2 * w - .1, .03, .34), 'onde2', b=0); box((x, y + 1.01, 1.04), (2 * w - .1, .03, .28), 'anthracite', b=0)
    box((x, y + .99, 1.03), (.16, .02, .22), 'ivoire', b=0)


@gabarit('simulateurs')
def simulateurs(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k; T = {1: [4], 2: [4, 2], 3: [5, 4], 4: [5, 4, 3], 5: [6, 5, 5]}[n]; pas = 2.2; col = max(T); w = col * pas + .7; yb = p / 2 - .4; H = (3.2, 3.6, 4.2, 4.9, 5.6)[n - 1]; Y = [F + 1.9 + r * 2.35 for r in range(len(T))]
    aplat(rect(-w / 2, w / 2, F + .55, yb), .02, 'planches') if 'planches' in COUL else aplat(rect(-w / 2, w / 2, F + .55, yb), .02, 'panneau2')
    for r, m in enumerate(T):
        for j in range(m):
            x = (j - (col - 1) / 2) * pas; y = Y[r]      # même trame à chaque rang : les allées restent droites
            with part('Baquet'): simulateur(x, y, (C['a'], C['b'], C['c'])[(j + r) % 3])
            with part('Écran'): poste(x, y, n > 3)
            al = x - pas / 2; q = (x, y + .08, .02)      # on se glisse entre deux baquets
            place(q, [(al - .13, F + .9, 0), (al - .13, y - .02, .02)], [(al + .17, y + .02, .02), (al + .17, F + .5, 0)], pose='pilote', cap=0, mode='siege')
    with part('Lavandes en pot'):      # les cases encore libres de la trame
        for r, m in enumerate(T):
            for j in range(m, col):
                x, y = (j - (col - 1) / 2) * pas, Y[r] + .3; cyl((x, y, .02), .34, .5, C['c'], 12, .42)
                for q in range(6): boule((x + .22 * math.cos(q * 1.05), y + .22 * math.sin(q * 1.05), .78 + .08 * (q % 2)), .17, 'violet', 7, 5, (1, 1, 1.5))
    with part('Séchoir'):      # le mur du fond, ses claies et sa charpente
        bloc(-w / 2, w / 2, yb - .22, yb, 0, H, 'calcaire', b=.02); m = round(w / 1.1)
        for j in range(m): x = -w / 2 + (j + .5) * w / m; bloc(x - .4, x + .4, yb - .29, yb - .22, H - 1.0, H - .25, 'bois', b=0); [box((x, yb - .32, H - .88 + q * .2), (.74, .05, .07), 'clair', b=0) for q in range(3)]
        for sg in (-1, 1): poutre((sg * (w / 2 - .1), yb - .4, 0), (sg * (w / 2 - .1), yb - .4, H), .2, .2, 'sombre', 0)
        d = 1.5 + .2 * n; bloc(-w / 2 - .25, w / 2 + .25, yb - .3 - d * .5, yb + .1, H, H + .2, C['toit'], b=.04)
        for j in range(round(w / .8)): x = -w / 2 + (j + .5) * w / round(w / .8); poutre((x, yb - .35 - d * .5, H + .23), (x, yb + .05, H + .23), .12, .07, C['toitj'], 0)
    if n >= 2:
        with part('Bouquets'):
            for j in range(col + 1): x = (j - col / 2) * pas * .98; tube([(x, yb - .75, H - .02), (x, yb - .75, H - .35)], .02, 'corde', 5); boule((x, yb - .75, H - .58), .2, 'violet', 7, 5, (1, 1, 1.5))
    if n == 2:      # une première treille d'ombrage devant le séchoir
        with part('Treille'):
            y0 = Y[-1] + 1.7; poteaux([(-w / 2 + .1, y0), (w / 2 - .1, y0)], 0, H - .7, 'sombre', .16); poutre((-w / 2, y0, H - .7), (w / 2, y0, H - .7), .16, .18, 'sombre', 0)
            for j in range(11): x = -w / 2 + .15 + j * (w - .3) / 10; poutre((x, y0 - .3, H - .58), (x, yb - .9, H - .05), .34, .08, 'clair', 0)
    if n >= 3:      # une verrière sur portiques, transparente au-dessus des pilotes
        with part('Verrière'):
            x0, x1, za, zb = -w / 2 - .38, w / 2 + .38, H - .75, H + .02; y0 = F + 1.1; q = 4 + n
            for j in range(q + 1): x = x0 + (x1 - x0) * j / q; poutre((x, y0, za), (x, yb - .5 - (1.5 + .2 * n) * .5, zb), .09, .12, 'ivoire', 0)
            poutre((x0, y0, za), (x1, y0, za), .14, .16, C['a'], 0); poteaux([(x0 + .05, y0), (x1 - .05, y0)], 0, za, C['a'], .16)
    if n >= 4:
        with part('Mur d’écrans'):
            for j in range(3): x = (j - 1) * (w / 3.3); bloc(x - w / 7.4, x + w / 7.4, yb - .42, yb - .21, .95, H - 1.15, 'nuit', b=.03); bloc(x - w / 7.4 + .1, x + w / 7.4 - .1, yb - .45, yb - .42, H * .5 - .1, H - 1.25, 'onde2', b=0); bloc(x - w / 7.4 + .1, x + w / 7.4 - .1, yb - .45, yb - .42, 1.05, H * .5 - .1, 'anthracite', b=0); box((x + .3 * (j - 1), yb - .46, 1.4), (.3, .02, .5), 'ivoire', b=0)
    if n == 5:
        with part('Enseigne'):
            enseigne('SIMULATEURS', 5.2, .85, C['nuit'], lum=True, at=(0, yb - 1.55, H + .35)); [boule((x, yb - 1.4, H + .5), .22, 'lueur', 8, 5) for x in (-3.2, 3.2)]
    employe(w / 2 - .35, F + 1.0, .02, 200)
