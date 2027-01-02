"""Modèles propres au Val des Fossiles : les os, le bac de fouilles, le tamis, l'atelier des moulages, le Géant,
le décor du canyon et le convoi du musée. Tout est tiré des primitives de l'atelier."""
import communs
from gabarits import *

OS, OS2 = 'creme', 'sable'
ROUGE = ('ocre4', 'ocre2', 'ocre', 'terre2')


# ---------------------------------------------------------------- les os
def os_long(a, b, r=.16, m=OS):
    a, b = V(a), V(b); P = [a.lerp(b, t) for t in (0, .14, .5, .86, 1)]
    tube(P, [r * 1.15, r * .85, r * .62, r * .85, r * 1.1], m, 8)
    for q in (a, b): boule(q, r * 1.3, m, 8, 5)


def vertebres(L, r0, r1, pas=.42, epine=.55, m=OS):
    """une vertèbre tous les « pas » mètres le long d'une ligne, épine vers le haut"""
    d = pas; T = sum((b - a).length for a, b in zip(L, L[1:])); fait = 0
    tube([q for q in L], .09, OS2, 6)
    for a, b in zip(L, L[1:]):
        d += (b - a).length; fait += (b - a).length
        if d < pas: continue
        d = 0; r = r0 + (r1 - r0) * fait / T; u = (b - a).normalized(); h = V((0, 0, 1)) - u * u.z; h = h.normalized() if h.length > .2 else V((-1, 0, 0))
        boule(b, r, m, 8, 5, (1, 1, .92)); poutre(b + h * r * .6, b + h * r * (1 + 2.2 * epine), r * .42, r * .6, m, 0)
        w = V((-u.y, u.x, 0)).normalized() * r
        poutre(b - w * 1.75, b + w * 1.75, r * .5, r * .34, OS2, 0)


def cote_paire(q, large, bas, r=.075, m=OS, sens=0):
    """deux côtes qui partent de la vertèbre q et se referment sous le ventre"""
    for sg in (-1, 1):
        tube(crv([(q[0], q[1], q[2]), (q[0] + sens * .1, q[1] + sg * large * .72, q[2] - .1), (q[0] + sens * .22, q[1] + sg * large, q[2] - (q[2] - bas) * .45), (q[0] + sens * .3, q[1] + sg * large * .62, bas + .12), (q[0] + sens * .3, q[1] + sg * large * .28, bas)], 12), [r * 1.25] * 5 + [r] * 5 + [r * .6] * 3, m, 6)


@module
def crane(m=OS, cornes=True):
    """crâne de 2 m, museau vers -Y, nuque à l'origine"""
    boule((0, -.22, .36), .5, m, 12, 8, (.86, 1.05, .8)); tube([(0, -.45, .34), (0, -.95, .28), (0, -1.45, .22), (0, -1.8, .16), (0, -1.93, .13)], [.40, .36, .32, .22, .08], m, 12)
    tube([(0, -.05, .02), (0, -.6, -.2), (0, -1.25, -.24), (0, -1.62, -.2), (0, -1.74, -.17)], [.2, .22, .22, .16, .06], OS2, 10)
    for sg in (-1, 1):
        boule((sg * .33, -.45, .52), .17, 'sombre', 9, 6); boule((sg * .3, -.42, .68), .15, m, 8, 5, (1.2, 1.3, .5)); boule((sg * .13, -1.72, .32), .06, 'sombre', 6, 4)
        for i in range(6):
            y = -.85 - i * .165; x = sg * (.30 - .025 * i); tube([(x, y, .1), (x, y - .02, -.09)], [.05, .008], 'neige', 5); tube([(x * .82, y - .07, -.13), (x * .84, y - .07, .02)], [.042, .008], 'neige', 5)
        if cornes: tube(crv([(sg * .28, -.1, .62), (sg * .5, .1, .95), (sg * .58, .06, 1.3)], 6), [.13, .125, .11, .09, .07, .045, .012], m, 8)


def caisse(x, y, z=0, w=.95, d=.7, h=.6, m=None):
    box((x, y, z + h / 2), (w, d, h), m or s.C['bo'], b=.02)
    for sx in (-1, 1): box((x + sx * w * .36, y, z + h / 2), (.09, d + .05, h + .04), s.C['bs'], b=0)


def lampe_chantier(x, y, h=3.0, vers=0):
    for a in (0, 120, 240): poutre((x + .42 * math.cos(R(a)), y + .42 * math.sin(R(a)), 0), (x, y, h * .55), .06, .06, 'anthracite', 0)
    poutre((x, y, h * .5), (x, y, h), .08, .08, 'anthracite', 0); box((x + .16 * vers, y - .06, h + .1), (.62, .2, .34), s.C['c'], b=.02); box((x + .16 * vers, y - .17, h + .1), (.5, .04, .24), 'lueur', b=0)


def rang(X, y, cap, cx, recul=.78, z=0):
    """des postes debout sur une ligne : on arrive par le couloir de gauche, on repart par celui de droite"""
    al = y - recul if cap == 0 else y + recul; q0 = s.F + .75
    for x in X:
        place((x, y, z), [(-cx, q0, 0), (-cx, al, 0), (x, al, 0), (x, y, z)], [(x, al, 0), (cx, al, 0), (cx, q0, 0)], pose='travail', cap=cap, mode='poste')


def etaler(k, w):
    return [(-w / 2 + w * (i + .5) / k) for i in range(k)]


# ---------------------------------------------------------------- entrée
@gabarit('porte-fossile')
def porte_fossile(n):
    accueil(n); F, l, p = s.F, s.l, s.p; X = l / 2 - .62; y = F + .5
    if n == 1:
        with part('Os d’accueil'): crane(at=(-X + .55, p / 2 - .6, .55), yaw=0, s=.62); caisse(-X + .55, p / 2 - .75, 0, 1.0, 1.1, .55)
        return
    H = (0, 4.3, 4.9, 5.4, 5.75)[n - 1]
    for o in [o for o in bpy.data.objects if o.name.startswith('jardiniere') and abs(o.location.x) > X - 1 and o.location.y < y + 1]: bpy.data.objects.remove(o)      # le pied des défenses prend leur place
    with part('Défenses'):
        for j in range((0, 1, 1, 2, 2)[n - 1]):
            yy = y + j * 1.55; h = H - .28 * j
            for sg in (-1, 1):
                tube(crv([(sg * X, yy, 0), (sg * (X + .12), yy, h * .42), (sg * X * .82, yy, h * .8), (sg * X * .38, yy, h * .98), (sg * .5, yy, h)], 16), [.27 - .012 * i for i in range(17)], OS, 10); rocher((sg * X, yy, 0), .5, .45, .42, ROUGE, seed=j + (sg > 0) * 5 + n)
    if n >= 3:
        with part('Crâne du porche'): crane(at=(0, y + 1.15, H - .7), s=.62 + .1 * (n - 3), cornes=n > 3); tube(crv([(-X * .4, y, H * .98), (0, y + .75, H - .25), (X * .4, y, H * .98)], 8), .07, s.C['bs'], 6)


# ---------------------------------------------------------------- bac de fouilles
@gabarit('bac-fouilles')
def bac_fouilles(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    blocs = [(.2, (3.9, 6.6, 8.6)[n - 1])] if n < 4 else [(-2.1, (7.0, 9.6)[n - 4]), (2.7, (7.0, 9.6)[n - 4])]
    prof, h = 2.3, .74; w = max(b[1] for b in blocs); cx = w / 2 + .85
    aplat(arrondi(rect(-min(cx + 1.2, l / 2), min(cx + 1.2, l / 2), F + .35, blocs[-1][0] + 2.75), 1.1, 5), .03, 'sable')
    rangs = [k // 2 + k % 2, k // 2] if n < 4 else [k // 4] * 4
    for b, (y, large) in enumerate(blocs):
        with part('Bloc de fouille'):
            bloc(-large / 2, large / 2, y - prof / 2, y + prof / 2, 0, h - .14, C['bs']); bloc(-large / 2 + .1, large / 2 - .1, y - prof / 2 + .1, y + prof / 2 - .1, h - .2, h, 'ocre3', b=0)
            for yy in (y - prof / 2 + .04, y + prof / 2 - .04): poutre((-large / 2 - .03, yy, h - .04), (large / 2 + .03, yy, h - .04), .14, .2, C['bo'], 0)
            for sg in (-1, 1): poutre((sg * (large / 2 - .03), y - prof / 2, h - .04), (sg * (large / 2 - .03), y + prof / 2, h - .04), .14, .2, C['bo'], 0)
        with part('Carroyage'):
            m = max(3, round(large / 1.4))
            for i in range(m + 1):
                x = -large / 2 + .12 + (large - .24) * i / m
                for yy in (y - prof / 2 + .04, y + prof / 2 - .04): cyl((x, yy, h), .035, .24, C['a'], 6)
                poutre((x, y - prof / 2 + .04, h + .2), (x, y + prof / 2 - .04, h + .2), .02, .02, 'ivoire', 0)
            poutre((-large / 2 + .12, y, h + .2), (large / 2 - .12, y, h + .2), .02, .02, 'ivoire', 0)
        with part('Fossile'):
            q = (.34, .5, .72, .8, 1)[n - 1]; x0, x1 = -large * .36, -large * .36 + large * .78 * q; L = [V((x0 + (x1 - x0) * t / 12, y + .22 * math.sin(t * .55 + b), h + .04 + .05 * math.sin(t * .4))) for t in range(13)]
            vertebres(L, .16, .07, .3, .3)
            for t in range(2, 9 if n > 1 else 6):
                c = L[t]; e = .72 * math.sin(math.pi * (t - 1) / 9)
                for sg in (-1, 1): tube(crv([c, (c.x + .06, c.y + sg * e * .55, h + .2), (c.x + .16, c.y + sg * e, h - .02)], 6), .045, OS, 5)
            if n > 1 or b: crane(at=(x0 + .1, y + .1, h - .02), yaw=-90, s=.44 if n < 5 else .52, cornes=False)
            if n == 5: extr([(0, 0), (.5, .1), (.72, .62), (.2, .34)], .07, OS2, at=(x1 - .1, y + .1, h - .02))
        wx = large * .92
        rang(etaler(rangs[2 * b], wx), y - prof / 2 - .5, 0, cx); rang(etaler(rangs[2 * b + 1], wx), y + prof / 2 + .5, 180, cx)
    employe(-cx + .1, blocs[-1][0] + prof / 2 + 1.95 if n < 4 else p / 2 - .55, 0)
    y1 = blocs[-1][0]
    if n >= 3:
        with part('Dais'):
            for b, (y, large) in enumerate(blocs if n > 3 else blocs[:1]):
                X = large / 2 + .3; H = 3.3 + .5 * b; yy = y + prof / 2 - .2
                poteaux([(-X, yy - .85), (X, yy - .85), (-X, yy + .28), (X, yy + .28)], 0, H, C['bs'], .13); toile(-X - .15, X + .15, yy - .95, yy + .45, H - .1, H + .42, (C['a'], C['b'])[b], pas=.6)
    bas = p / 2 - .6
    with part('Chantier'):
        caisse(-l / 2 + .8, bas - .2); caisse(-l / 2 + .95, bas - .2, .6, .7, .6, .45)
        rocher((l / 2 - 1.0, bas - .3, 0), .8, .6, .55, ROUGE, seed=n)
        if n > 1: lampe_chantier(l / 2 - .75, -1.6 if n > 3 else .4)
        if n > 2: lampe_chantier(-l / 2 + .75, -1.0); caisse(l / 2 - .75, 2.6, 0, .8, .8, .7)
        if n > 3: rocher((-l / 2 + .8, 2.6, 0), .6, .7, .9, ROUGE, seed=8)
    if n >= 2:
        z = (2.6, 2.6, 3.25, 3.35, 3.5)[n - 1]; X = min(l / 2 - .4, 2.6 if n < 4 else 3.4); yy = F + .3
        with part('Portique'):
            poteaux([(-X * .55, yy), (X * .55, yy)], 0, z + .1, C['bs'], .14); enseigne('GRANDES FOUILLES', X * 1.1, .52, C['nuit'], lum=n == 5, at=(0, yy - .08, z)); n > 3 and crane(at=(0, yy + .75, z + .3), s=.42, cornes=n == 5)
    if n == 5:
        with part('Fossile dressé'):
            massif(rect(-2.6, 2.6, p / 2 - .5, p / 2 - .1), 3.5, 3, .12, .1, ROUGE, 'ocre3', seed=4, bosse=.1); L = crv([(2.0, p / 2 - .56, .9), (.9, p / 2 - .55, 1.7), (-.4, p / 2 - .55, 1.9), (-1.4, p / 2 - .55, 2.3)], 12); vertebres(L, .09, .15, .3, .3); crane(at=(-1.35, p / 2 - .6, 2.2), yaw=-90, s=.42, cornes=False)


# ---------------------------------------------------------------- tamis à trésors
@gabarit('tamis')
def tamis(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    w = (3.2, 5.0, 6.2, 7.6, 9.2)[n - 1]; av = -(-k // 2) if n > 1 else k; ar = k - av; yg = F + 3.05; h = .82; cx = w / 2 + .72
    sol(-min(cx + .6, l / 2), min(cx + .6, l / 2), F + .35, min(p / 2, yg + 2.2), min(n, 3), .06)
    with part('Goulotte'):
        for sg in (-1, 1): bloc(-w / 2, w / 2, yg + sg * .36 - .05, yg + sg * .36 + .05, h - .22, h + .06, C['bo'])
        bloc(-w / 2, w / 2, yg - .34, yg + .34, h - .26, h - .16, C['bs'], b=0)
        for sg in (-1, 1): bloc(sg * w / 2 - .05, sg * w / 2 + .05, yg - .41, yg + .41, h - .26, h + .06, C['bs'])
        aplat(rect(-w / 2 + .05, w / 2 - .05, yg - .31, yg + .31), h - .03, 'eau2')
        m = max(2, round(w / 1.6))
        for i in range(m + 1):
            x = -w / 2 + .2 + (w - .4) * i / m
            for sg in (-1, 1): poutre((x, yg + sg * .33, 0), (x, yg + sg * .28, h - .24), .1, .1, C['bs'], 0)
    X0 = etaler(av, w - .1); X1 = [x * (1 if n > 3 else .96) for x in etaler(ar, w - .1)] if ar else []
    with part('Tamis'):
        for X, sg in ((X0, -1), (X1, 1)):
            for i, x in enumerate(X):
                box((x, yg + sg * .2, h + .09), (.5, .34, .05), C['bs'], b=0, detail=0); box((x, yg + sg * .2, h + .12), (.42, .27, .03), 'argent', b=0, detail=0); boule((x + .08, yg + sg * .18, h + .16), .055, (OS, C['b'], C['c'])[i % 3], 6, 4)
    rang(X0, yg - .92, 0, cx, .72, .0); X1 and rang(X1, yg + .92, 180, cx, .72, .0)
    employe(l / 2 - .5 if n < 5 else l / 2 - .45, yg + .1, 0)
    yr = p / 2 - .75
    with part('Château d’eau'):
        H = (1.2, 2.0, 2.6, 3.0, 3.4)[n - 1]; x = -w / 2 + .1 if n > 1 else -w / 2 - .5
        for a in (-.42, .42):
            for b in (-.38, .38): poutre((x + a, yr + b, 0), (x + a * .8, yr + b * .8, H), .1, .1, C['bs'], 0)
        cyl((x, yr, H), .58, .85, C['bo'], 14); [cyl((x, yr, H + z), .6, .07, 'anthracite', 14) for z in (.14, .6)]; cyl((x, yr, H + .85), .66, .5, C['a'], 14, .08)
    if n >= 3:
        r = (0, 0, 1.0, 1.2, 1.35)[n - 1]; x = w / 2 - .3; z = r + .15
        with mobile('roue', 'toupie', (x, yr, z), .4):
            for y in (yr - .2, yr + .2): tube([(x + r * math.cos(TAU * i / 16), y, z + r * math.sin(TAU * i / 16)) for i in range(16)], .06, C['bs'], 6, ferme=True)
            for i in range(8): a = TAU * i / 8; poutre((x, yr, z), (x + r * math.cos(a), yr, z + r * math.sin(a)), .07, .07, C['bo'], 0); box((x + r * math.cos(a), yr, z + r * math.sin(a)), (.3, .42, .06), C['a'], rot=(0, -math.degrees(a), 0), b=0)
        with part('Support de roue'):
            for y in (yr - .34, yr + .34): [poutre((x + q, y, 0), (x, y, z + .06), .1, .1, C['bs'], 0) for q in (-.55, .55)]
    if n >= 4:
        H = (2.85, 3.1)[n - 4]; yy = yg + .1
        with part('Auvent'): poteaux([(sg * (w / 2 + .12), yy) for sg in (-1, 1)], 0, H + .1, C['bs'], .13); toile(-w / 2 - .1, w / 2 + .1, yy - .1, yy + 1.0, H, H + .35, C['b'], pas=.55)
    if n >= 2: enseigne('TAMIS', 1.5, .42, C['nuit'], lum=n == 5, at=(0, yg + .3 if n < 4 else yg - .1, (1.75, 1.75, 2.0, 2.62, 2.85)[n - 1])); n < 4 and poteaux([(-.7, yg + .36), (.7, yg + .36)], h, (1.75, 1.75, 2.0)[n - 1], C['bs'], .08)
    if n == 5: guirlande((-2.2, F + .5, 2.7), (2.2, F + .5, 2.7), .35, 11); poteaux([(-2.2, F + .5), (2.2, F + .5)], 0, 2.75, C['bs'], .1)


# ---------------------------------------------------------------- atelier des moulages
@gabarit('atelier-moulage')
def atelier_moulage(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    rangs = (1, 2, 2, 3, 3)[n - 1]; par = -(-k // rangs); w = min(l - 2.8, par * (1.75 if n < 3 else 1.62)); cx = w / 2 + .75; y0 = F + 2.45; pas = 2.45
    fond = min(p / 2 - .15, y0 + (rangs - 1) * pas + 2.35); sol(-min(cx + .6, l / 2), min(cx + .6, l / 2), F + .35, fond, n, .06)
    reste = k
    for r in range(rangs):
        ici = min(par, reste); reste -= ici; y = y0 + r * pas; X = etaler(ici, w * ici / par)
        with part('Établi'):
            for i, x in enumerate(X):
                box((x, y, .78), (1.2, .7, .08), C['bo'], b=.02, detail=0); [box((x + a, y, .37), (.1, .58, .74), C['bs'], b=0, detail=0) for a in (-.48, .48)]
                cyl((x - .22, y - .02, .82), .24, .07, 'ivoire', 12)
                if (i + r) % 3 == 0: crane(at=(x - .22, y + .16, .92), s=.2, cornes=False)
                elif (i + r) % 3 == 1: [tube([(x - .22 + .17 * math.cos(a) * q, y - .02 + .17 * math.sin(a) * q, .92) for a, q in ((TAU * j / 10 * 1.6, 1 - j / 12) for j in range(11))], .035, C['c'], 5)]
                else: os_long((x - .4, y - .05, .95), (x - .02, y + .06, .95), .05)
                cyl((x + .36, y + .14, .82), .1, .2, (C['a'], C['b'])[i % 2], 9); box((x + .3, y - .18, .84), (.22, .16, .03), 'argent', b=0)
        rang(X, y - .68, 0, cx, .66)
    yb = fond - .2
    with part('Séchoir'):
        W = w * .92
        for x in [-W / 2 + W * i / max(1, par - 1) for i in range(par)]: poutre((x, yb, 0), (x, yb, 2.0), .09, .36, C['bs'], 0)
        for z in (.55, 1.15, 1.75):
            box((0, yb, z), (W + .1, .42, .06), C['bo'], b=0, detail=0)
            for i in range(int(W / .62)):
                x = -W / 2 + .36 + i * .62
                if (i + int(z * 3)) % 3 == 0: boule((x, yb, z + .17), .15, 'ivoire', 8, 5)
                elif (i + int(z * 3)) % 3 == 1: box((x, yb, z + .13), (.3, .26, .2), 'creme', b=.02)
                else: cyl((x, yb, z + .03), .12, .24, C['b'], 9)
    employe(0, yb - .72, .06)
    X = w / 2 + .25; H = (2.6, 2.8, 3.1, 3.4, 3.4)[n - 1]; ya, yz = yb - (1.15 if n < 3 else 1.5), yb + .25
    with part('Abri'):
        poteaux([(-X, ya), (X, ya), (-X, yz - .1), (X, yz - .1)], 0, H, C['bs'], .16)
        if n < 3: toile(-X - .2, X + .2, ya - .15, yz, H - .1, H + .35, (C['a'], C['b'])[n - 1], pas=.6)
        else: toit_pente(-X - .25, X + .25, ya - .3, yz, H + .7, H, C['toit'], joint=C['toitj'])
    if n >= 2: poutre((-X, ya, H - .05), (X, ya, H - .05), .14, .22, C['bs'], 0); enseigne('ATELIER DES MOULAGES', min(w - .3, 4.6), .5, C['nuit'], lum=n == 5, at=(0, ya - .12 if n > 2 else ya - .2, H - (.3 if n < 3 else .12)))
    if n >= 4:
        with part('Verrière'):
            for sg in (-1, 1):
                x = sg * X * .62; murs(x - .7, x + .7, ya + .3, yz - .25, H + .3, H + 1.25, C['bs'], C['bo'], C['bm']); box((x, ya + .27, H + .95), (1.0, .05, .5), 'vitre2', b=0); toit_pente(x - .85, x + .85, ya + .1, yz - .1, H + 1.5, H + 1.2, C['a'], joint=C['toitj'])
    if n == 5:
        with part('Crâne du toit'): cyl((0, ya + .75, H + .3), .75, .45, C['bs'], 12); crane(at=(0, ya + 1.2, H + .85), s=.95)
        for sg in (-1, 1): lampe_chantier(sg * (l / 2 - .55), F + 1.6, 2.7, -sg)
    if n >= 3: verdure([(-l / 2 + .45, F + 1.0 if n < 5 else F + 3.2, .6), (l / 2 - .45, F + 1.0 if n < 5 else F + 3.2, .6)], n)
    caisse(-l / 2 + .6, fond - .5, 0, .8, .7, .55)
    if n > 1: caisse(l / 2 - .6, fond - .5, 0, .8, .7, .55); caisse(l / 2 - .6, fond - .5, .55, .6, .5, .4)


# ---------------------------------------------------------------- le Géant
@gabarit('squelette-geant')
def squelette_geant(n):
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    a = (6.6, 8.2, 8.9, 9.5, 10.0)[n - 1]; yf = F + 1.9; yb = yf + (p / 2 - 1.0 - yf) * (.70, .78, .86, .93, 1)[n - 1]; haut = (.8, 1.1, 1.4, 1.7, 1.95)[n - 1]; ym = (yf + yb) / 2; e = l / 4
    pts = [(-e, F + 1.0, .1), (-e - .25, yf, .12), (-a + 1.0, yf + .75, .16), (-a, yf + 2.4, .25 * haut + .12), (-a, ym + .6, .7 * haut), (-a + .35, yb - 1.4, .95 * haut), (-a + 1.9, yb, haut), (-a * .35, yb, haut), (a * .35, yb, haut), (a - 1.9, yb, haut), (a - .35, yb - 1.4, .95 * haut), (a, ym + .6, .7 * haut), (a, yf + 2.4, .25 * haut + .12), (a - 1.0, yf + .75, .16), (e + .25, yf, .12), (e, F + 1.0, .1)]
    L = crv(pts, 110)
    coursive(L, .70, ouvert=5)
    for _ in range(k): place(L, [(-e, F + .6, 0)], [(e, F + .6, 0)], lane=0, pose='marche', mode='visite')
    y0 = ym + .35
    with part('Lit de fouille'):
        prisme(arrondi(rect(-a + 1.25, a - 1.25, yf + 1.9, yb - 1.25), 1.6, 5), -.05, .16, 'ocre2', 'ocre3', b=.05)
        for i, (x, y) in enumerate(((-a + 1.9, yf + 2.4), (a - 1.9, yf + 2.4), (-a + 2.0, yb - 1.9), (a - 2.1, yb - 1.9))): rocher((x, y, .1), .62 + .08 * n, .5, .45 + .12 * n, ROUGE, seed=i + 3)
    with part('Carroyage du lit'):      # le tapis de fouille s'étend avec le squelette
        g = (3.0, 4.6, 5.6, 6.3, 6.9)[n - 1]; prisme(arrondi(rect(-g, g, y0 - 2.1, y0 + 1.9), .9, 4), .1, .3, 'ocre2', 'sable', b=.06); ya, yz = y0 - 3.0, y0 - 2.35
        for i in range(int(g / .8) + 1):
            x = -g + .5 + i * (2 * g - 1) / int(g / .8); [cyl((x, y, .14), .04, .36, C['a'], 6) for y in (ya, yz)]; poutre((x, ya, .46), (x, yz, .46), .025, .025, 'ivoire', 0)
        [poutre((-g + .5, y, .46), (g - .5, y, .46), .025, .025, 'ivoire', 0) for y in (ya, yz)]
        for i in range(n + 1):
            x = -g + 1.1 + i * (2 * g - 2.2) / max(1, n); tube([(x + .3 * (1 - j / 14) * math.cos(j * .75), (ya + yz) / 2 + .24 * (1 - j / 14) * math.sin(j * .75), .2) for j in range(13)], .06, (C['c'], OS2, C['a'])[i % 3], 6)
    S = [V(q) for q in crv([(7.1, y0 + .7, 1.55), (5.9, y0 + .35, 1.95), (4.6, y0, 2.9), (3.1, y0, 4.1), (1.9, y0, 4.75), (.2, y0, 5.1), (-1.6, y0, 5.1), (-3.0, y0, 4.95), (-4.1, y0, 5.75), (-4.85, y0 - .1, 7.1), (-5.25, y0 - .25, 8.5), (-5.8, y0 - .4, 9.55)], 88)]
    ix = lambda i: i * 8
    with part('Bassin'):
        vertebres(S[ix(3):ix(5) + 1], .27, .30, .46, .8)
        boule((1.9, y0, 4.45), .62, OS2, 10, 7, (1.15, 1.05, .7))
        for sg in (-1, 1): boule((1.75, y0 + sg * .62, 4.4), .5, OS, 9, 6, (1.15, .45, 1.0))

    def patte(x, z, sg, av):
        y = y0 + sg * (1.0 if av else 1.1); g = (x + (-.35 if av else .45), y + sg * .06, z * .5); h = (x + (.1 if av else -.12), y + sg * .02, .55)
        os_long((x, y - sg * .28, z), g, .24 if not av else .19); os_long(g, h, .17 if not av else .14); os_long((g[0] + .12, g[1] + sg * .16, g[2] - .1), (h[0] + .1, h[1] + sg * .14, h[2] + .1), .08)
        boule((h[0], h[1], .42), .24, OS2, 8, 5, (1.1, 1, .8))
        for d in (-.26, 0, .26): os_long((h[0] - .12, h[1] + d * .7, .36), (h[0] - .72, h[1] + d * 1.5, .26), .075); tube([(h[0] - .72, h[1] + d * 1.5, .27), (h[0] - .95, h[1] + d * 1.65, .17)], [.075, .01], 'sombre', 6)
    with part('Pattes arrière'): [patte(1.8, 4.35, sg, False) for sg in (-1, 1)]
    if n >= 2:
        with part('Queue'): vertebres(S[:ix(3) + 1], .07, .27, .38, .7)
    if n >= 3:
        with part('Cage'):
            vertebres(S[ix(5):ix(7) + 1], .30, .28, .46, .85)
            for i in range(9):
                q = S[ix(5) - 3 + int(i * 2.35)]; e_ = math.sin(math.pi * (i + 1.6) / 11.2); cote_paire(q, 1.0 + .75 * e_, 4.0 - 1.75 * e_, .085)
        with part('Pattes avant'):
            [patte(-3.0, 4.35, sg, True) for sg in (-1, 1)]
            for sg in (-1, 1): boule((-2.85, y0 + sg * .95, 4.55), .5, OS, 9, 6, (.65, .3, 1.35), rot=(0, 18, 0))
    if n >= 4:
        with part('Cou'): vertebres(S[ix(7):], .28, .17, .40, .6)
    if n == 5:
        with part('Crâne du Géant'): crane(at=(S[-1].x + .12, S[-1].y + .1, S[-1].z - .12), yaw=-62, s=1.18)
    with part('Mâts'):
        for i, x in (((4, 0),) if n < 2 else ((4, 0), (2, 0))) + (((7, 0),) if n > 2 else ()) + (((9, .0),) if n > 3 else ()):
            q = S[ix(i)]; cyl((q.x, q.y, .1), .34, .1, 'anthracite', 12); cyl((q.x, q.y, .15), .075, q.z - .3, 'anthracite', 8)
    with part('Pièces en attente'):
        yy, z0 = (yf + 2.75, .14) if n > 2 else (min(yf + 2.75, y0 - 4.05), 0)
        if n < 5: caisse(-2.9, yy, z0, 1.9, 1.3, .55); crane(at=(-2.9, yy + .75, z0 + .66), s=.8)
        if n < 3:
            caisse(-.2, yy + .1, z0, 1.7, 1.1, .4)
            for i in range(4): tube(crv([(-.85 + i * .42, yy - .35, z0 + .42), (-.75 + i * .42, yy + .1, z0 + .91), (-.85 + i * .42, yy + .5, z0 + .42)], 6), .06, OS, 6)
        if n < 4:
            for i in range(5): boule((2.6 + i * .5, yy - .1 + .1 * (i % 2), z0 + .22), .22, OS, 8, 5)
    if n < 5:        # la chèvre de levage recule à mesure que le squelette avance
        x = (-1.0, -1.0, -4.5, -7.2)[n - 1]; H = (6.0, 6.3, 7.4, 10.6)[n - 1]; yy = y0
        with part('Chèvre'):
            for dx, dy in ((-1.0, -1.35), (1.0, -1.35), (0, 1.5)): poutre((x + dx, yy + dy, .12), (x + dx * .14, yy + dy * .14, H), .14, .14, C['a'] if n < 4 else C['b'], 0)
            cyl((x, yy, H - .12), .2, .26, 'anthracite', 10)
        zc = (3.9, 4.2, 5.4, 9.0)[n - 1]
        with mobile('palan', 'balance', (x, yy, H - .1), .6):
            poutre((x, yy, H - .12), (x, yy, zc + .3), .035, .035, 'noir', 0); os_long((x - .5, yy, zc), (x + .5, yy, zc + .08), .17)
            poutre((x, yy, zc + .32), (x - .4, yy, zc + .06), .03, .03, 'noir', 0); poutre((x, yy, zc + .32), (x + .4, yy, zc + .12), .03, .03, 'noir', 0)
    employe(e + 1.35 if n > 1 else 2.6, F + .75, 0)
    if n >= 2:
        X = 2.1 if n < 4 else 2.6; z = (2.4, 2.4, 2.7, 3.0, 3.3)[n - 1]; yy = F + .5
        with part('Portique'):
            if n < 4: poteaux([(-X, yy), (X, yy)], 0, z + .1, C['bs'], .16)
            else: [tube(crv([(sg * (X + .25), yy, 0), (sg * (X + .45), yy, z * .6), (sg * X * .8, yy, z + .5), (sg * .25, yy, z + 1.0)], 12), [.2 - .011 * i for i in range(13)], OS, 9) for sg in (-1, 1)]
            enseigne('LE GÉANT DU VAL', X * 1.75, .6, C['nuit'], lum=n > 3, at=(0, yy - .12, z)); poutre((-X, yy, z), (X, yy, z), .12, .12, C['bs'], 0)
    if n >= 3:
        for sg in (-1, 1): lampe_chantier(sg * (a - 2.2), yf + 2.7, 2.2, -sg)
    if n >= 4: [drapeau((C['a'], C['b'])[i], 4.2, at=(sg * (l / 2 - .5), F + .7, 0)) for i, sg in enumerate((-1, 1))]


# ---------------------------------------------------------------- les wagonnets de la mine
def ballast(L, W, e=.66, z=.0):
    """lit de cailloux d'un seul tenant sous la voie, tant qu'elle reste au ras du sol"""
    bas = [q.z < .62 for q in L]; boucle = all(bas); d = 0 if boucle else bas.index(False); L, W, bas = [x[d:] + x[:d] for x in (L, W, bas)]; i = 0
    while i < len(L):
        j = i
        while j < len(L) and bas[j]: j += 1
        if j - i > 2:
            vs = []
            for q, w in zip(L[i:j], W[i:j]):
                h = max(q.z - .1, .07)
                for k, zz in ((-1.3, z), (1.3, z), (1, h), (-1, h)): p = q + w * e * k; vs.append((p.x, p.y, zz))
            n = j - i; fs = [(4 * r + a, 4 * r + (a + 1) % 4, 4 * r + 4 + (a + 1) % 4, 4 * r + 4 + a) for r in range(n - 1) for a in range(4)]
            fs += [(4 * n - 4 + a, 4 * n - 4 + (a + 1) % 4, (a + 1) % 4, a) for a in range(4)] if boucle else [(3, 2, 1, 0), tuple(4 * n - 4 + a for a in range(4))]
            emit(vs, fs, 'terre2', detail=0)
        i = j + 1


def boisage(x, y, w=1.7, h=2.3, prof=.0, m=None):
    """cadre de mine : deux étais, un chapeau, deux jambes de force"""
    m = m or s.C['bs']
    for sg in (-1, 1): poutre((x + sg * w / 2, y, 0), (x + sg * w / 2, y, h), .2, .2, m, 0); poutre((x + sg * (w / 2 - .02), y, h - .55), (x + sg * (w / 2 - .5), y, h), .1, .1, m, 0)
    poutre((x - w / 2 - .28, y, h + .1), (x + w / 2 + .28, y, h + .1), .26, .22, m, 0)


def chevalement(x, y, H):
    """tour de mine : quatre jambes, un plancher de guet et deux molettes qui tournent"""
    C = s.C; b, t = .95, .5
    with part('Chevalement'):
        J = [(sx, sy) for sx in (-1, 1) for sy in (-1, 1)]; pt = lambda sx, sy, u: (x + sx * (b + (t - b) * u), y + sy * (b + (t - b) * u), .08 + (H - .08) * u)
        for sx, sy in J: poutre(pt(sx, sy, 0), pt(sx, sy, 1), .18, .18, C['bs'], 0); cyl((x + sx * b, y + sy * b, 0), .22, .12, 'beton2', 8)
        for u, v in ((.06, .38), (.38, .7)):
            for a, c in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): poutre(pt(*a, u), pt(*c, v), .08, .08, C['bo'], 0); poutre(pt(*a, v), pt(*c, v), .11, .11, C['bs'], 0)
        bloc(x - .85, x + .85, y - .85, y + .85, H, H + .12, C['bo'], b=0)
        for sg in (-1, 1): poutre((x + sg * .5, y, H + .1), (x + sg * .5, y, H + 1.0), .14, .14, C['bs'], 0)
    with mobile('molette', 'toupie', (x, y, H + .78), .5):
        r = .56; poutre((x - .42, y, H + .78), (x + .42, y, H + .78), .1, .1, 'anthracite', 0)
        for dx in (-.2, .2):
            tube([(x + dx, y + r * math.cos(TAU * i / 16), H + .78 + r * math.sin(TAU * i / 16)) for i in range(16)], .07, C['a'], 6, ferme=True)
            for i in range(3): a = TAU * i / 6; d = V((0, math.cos(a), math.sin(a))) * r; c = V((x + dx, y, H + .78)); poutre(c - d, c + d, .06, .06, C['a'], 0)


@gabarit('mine-wagonnets')
def mine_wagonnets(n):
    """la voie part du quai, contourne la butte et la galerie ; la même ligne porte les rails, le ballast, les appuis et les wagons"""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.76, .83, .90, .96, 1)[n - 1]; H = (0, .5, 1.35, 1.75, 2.1)[n - 1]; z0 = .11
    a, ys = (l / 2 - 1.25) * f, F + 2.9; yb = ys + (p / 2 - 2.0 - ys) * f; ym = (ys + yb) / 2; r = 2.0      # en gare les rails affleurent le quai : on les enjambe sans marche
    P = [(-1.8, ys, z0), (-a + r, ys, z0), (-a + .45, ys + .55, z0), (-a, ys + r, z0 + .12 * H), (-a, yb - r, z0 + .8 * H), (-a + .45, yb - .55, z0 + H), (-a + r, yb, z0 + H), (-a * .32, yb, z0 + .42 * H),
         (0, yb, z0 + .2 * H), (a * .32, yb, z0 + .34 * H), (a - r, yb, z0 + .7 * H), (a - .45, yb - .55, z0 + .7 * H), (a, yb - r, z0 + .55 * H), (a, ys + r, z0 + .08 * H), (a - .45, ys + .55, z0), (a - r, ys, z0), (1.8, ys, z0)]
    L = [V(q) for q in crv(P, len(P) * 6)]; gare = [V((x, ys, z0)) for x in (1.8, 1.2, .6, 0, -.6, -1.2, -1.8)]
    prisme(decale(arrondi(rect(-a - .95, a + .95, ys - .9, yb + .95), 2.0, 6), 0), -.05, .05, 'ocre2', 'ocre3', b=.02)
    with part('Voie'): W = rails(L, m='acier', traverses=C['bs']); w0 = rails(gare, m='acier', traverses=C['bs']); ballast(L + gare[1:-1], W + w0[1:-1], z=.052)
    with part('Appuis'): chevalets(L, W, C['bo'], lambda x, y, z: y > ys + .9)
    # le quai : on monte à gauche, on descend à droite
    q0, q1 = ys - .66, F + .55
    with part('Quai'): terrasse(-4.2, 4.2, q1, q0, .17, m=C['bo'], m2=C['bm'], bord=C['bs']); garde([(-1.0, q0 - .35, .17), (1.0, q0 - .35, .17)], .8, C['bs'], 'clair', corde=True)
    with part('Passage planchéié'):
        for x in (-1.8, 1.8): bloc(x - .6, x + .6, q0 + .02, ys - .43, .075, .17, C['bo'], b=0); bloc(x - .6, x + .6, ys - .29, ys + .29, .09, .17, C['bo'], b=0)
    for i in range(k): place([(q.x, q.y, q.z + .06) for q in L], [(-l / 4, q0 - .75, .17), (-1.8, q0 - .5, .17)], [(1.8, q0 - .5, .17), (l / 4, q0 - .75, .17)], lane=0, pose='pilote', mode='piste', prop='wagon')
    employe(0, q0 - .8, .17)
    # la butte et l'entrée de la galerie
    bx, by = (0, 1.4)[n == 5] * 1.0, ym + .45; rx, ry = (a - 2.3) * (.84 if n < 5 else .66), max(.95, (yb - ys) / 2 - 1.75); h = (1.9, 2.5, 3.1, 3.7, 4.2)[n - 1]
    with part('Butte'):
        massif([(bx + rx * math.cos(TAU * i / 12), by + ry * math.sin(TAU * i / 12)) for i in range(12)], h, 4, min(rx, ry) * .36, .1, ROUGE, 'ocre3', seed=6, pas=1.5, bosse=.15, ressaut=.15)
        g0 = by - ry - .35; hh = min(h - .15, 2.05)
        bloc(bx - .8, bx + .8, g0 + .12, by - .1, 0, hh, 'sombre', b=0); boisage(bx, g0, 1.75, hh)
        for sg in (-1, 1): poutre((bx + sg * .3, g0 - .75, .088), (bx + sg * .3, g0 + .1, .088), .06, .08, 'acier', 0)
        if n > 1: boule((bx + 1.02, g0 - .16, hh - .3), .13, 'lueur', 8, 5)
    # le tas de déblais, les caisses et les lampes du chantier
    if n < 5: caisse(-a + 2.1, ys + 1.75); caisse(-a + 2.2, ys + 1.75, .62, .6, .5, .42)
    if n >= 2:      # portique de la gare
        with part('Gare'):
            poteaux([(-3.4, q1 + .2), (3.4, q1 + .2)], 0, 2.75, C['bs'], .16); poutre((-3.75, q1 + .2, 2.8), (3.75, q1 + .2, 2.8), .2, .22, C['bs'], 0)
            enseigne(s.i['titre'].upper()[:20], 4.2, .58, C['nuit'], lum=n == 5, at=(0, q1 + .06, 2.4))
    if n >= 3:      # auvent du quai
        with part('Auvent'): poteaux([(-3.4, q0 - .15), (3.4, q0 - .15)], 0, 3.0, C['bs'], .14); toile(-3.8, 3.8, q1 + .1, q0 - .02, 2.92, 3.15, C['a'])
    if n >= 4:      # l'arche rouge que traverse le train
        with part('Arche'):
            z = z0 + .2 * H
            for y, e, sd in ((yb - 1.45, .62, 3), (yb + 1.38, .55, 5)): rocher((0, y, 0), 1.65, e, z + 2.6, ROUGE, seed=sd)
            rocher((0, yb - .03, z + 2.0), 1.9, 1.95, .75, ROUGE, seed=8, n=10)
    if n == 5: chevalement(-a * .56, ym + .35, 4.3)
    if n >= 3: [lampe_chantier(sg * (a - 1.7), ys + 1.7, 2.6, -sg) for sg in (-1, 1)]
    verdure([(sg * 4.9, F + .8, t) for sg, t in ((1, .7), (-1, .7))][:n], n)


# ---------------------------------------------------------------- décor du canyon
def cactus_pierre():
    cactus(2.9, 1); [rocher((x, y, 0), .24, .2, .18, ROUGE, seed=i) for i, (x, y) in enumerate(((.4, -.3), (-.42, -.2)))]


def acacia():
    tube(crv([(0, 0, 0), (.12, 0, .9), (-.05, .05, 1.7), (.15, 0, 2.5)], 8), [.2, .17, .15, .14, .13, .12, .11, .1, .09], 'tronc', 8)
    for x, y, z in ((-.95, .1, 2.55), (.95, -.1, 2.75), (.05, .55, 2.9)): tube(crv([(0, .02, 1.7), (x * .5, y * .5, 2.15), (x, y, z)], 5), [.1, .085, .07, .06, .05, .04], 'tronc', 6)
    for i, (x, y, z, r) in enumerate(((-.95, .1, 2.75, .82), (.95, -.1, 2.95, .85), (.05, .5, 3.2, .95), (.1, -.5, 2.95, .75))): boule((x, y, z), r, ('vert', 'pin3', 'vert', 'pin3')[i], 9, 6, (1.15, 1.05, .42))


def aiguille(H, r, seed):
    P = cercle(0, 0, r, 9); massif(P, H, 5, r * .62, .16, ROUGE, 'ocre3', seed=seed, bosse=.2, ressaut=.35); rocher((r * .7, -r * .55, 0), .45, .4, .4, ROUGE, seed=seed)


def cotes_enfouies():
    prisme(cercle(0, 0, 1.0, 14), -.05, .1, 'ocre2', 'ocre3', b=.05)
    for i in range(4):
        x = -.66 + i * .42; h = (.8, 1.25, 1.3, .9)[i]
        for sg in (-1, 1): tube(crv([(x, sg * .5, .05), (x + .06, sg * .56, h * .55), (x + .1, sg * .16, h)], 7), [.085, .08, .075, .07, .06, .05, .035, .015], OS, 6)
    crane(at=(.72, .1, .1), yaw=35, s=.4)


def caisse_fossile():
    s.C.setdefault('bo', 'bois'); caisse(0, 0, 0, 1.3, .95, .62); box((0, 0, .6), (1.08, .74, .08), 'ocre3', b=0); os_long((-.36, -.1, .72), (.38, .12, .72), .1); caisse(.95, .3, 0, .6, .55, .45)
    tube([(-.85, -.3, 0), (-.72, -.1, .95)], .03, 'bois', 6); box((-.71, -.08, 1.0), (.3, .06, .22), 'acier', b=0)


def convoi():
    """plateau du musée : un crâne sanglé entre deux caisses, nez vers +Y"""
    communs._plateau(s.C['b'], True)
    box((0, -.6, .87), (1.3, 2.3, .13), 'bois', b=.02); box((0, -.6, .97), (1.1, 1.9, .1), 'ocre3', b=.02); crane(at=(0, .28, 1.12), s=.88)
    for y in (-.3, -1.05): tube(crv([(-.74, y, .82), (-.55, y, 1.62 if y > -.5 else 1.42), (0, y, 1.86 if y > -.5 else 1.52), (.55, y, 1.62 if y > -.5 else 1.42), (.74, y, .82)], 10), .03, s.C['a'], 5)
    for sg in (-1, 1): box((sg * .72, -.6, 1.0), (.07, 2.4, .3), s.C['bo'], b=0)


communs.COMMUNS.update({
    'cactus': cactus_pierre, 'acacia': acacia, 'aiguille-rouge': lambda: aiguille(4.6, 1.15, 3), 'aiguille-basse': lambda: aiguille(2.4, 1.2, 7), 'roche-rouge': lambda: rocher((0, 0, 0), .8, .62, .72, ROUGE, seed=5),
    'touffe-seche': lambda: herbes(3, 'orange', s=1.3), 'cotes-enfouies': cotes_enfouies, 'caisse-fossile': caisse_fossile})
communs.ESCALES['convoi-crane'] = convoi
