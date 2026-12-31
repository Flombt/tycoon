"""La bibliothèque : neuf familles, trois configurations chacune, dix niveaux par configuration.

Une configuration décrit ses voies ; `trace.py` en tire les places. Les places s'ouvrent dans l'ordre des voies : une place
garde son numéro et sa position d'un niveau à l'autre, donc une voiture garée ne bouge pas quand le parking grandit."""
import functools
import math

from .trace import AXE, BORD, BOUT, ETAGE, PAS, PIETONS, QUAI, SOL, Ligne, Voie, arc, dist, retenir, trajets

H1 = SOL + ETAGE
CAVE = SOL - 2.2
TAILLES = {"compact": 30, "moyen": 42, "grand": 56}      # places au dixième niveau, si la configuration les offre
COURBE = (.11, .19, .27, .35, .44, .53, .63, .74, .87, 1)
W, E = -16.9, 17.3


# -------------------------------------------------------------------- trames
def _tronc(y, z=SOL, plats=()):
    """accès à deux files, de la route jusqu'à y ; plats : [(y du palier, z)] pour les terrains en pente"""
    if not plats:
        return Voie("tronc", [(AXE, BORD, SOL), (AXE, y, z)], double=True, places=False)
    P, avant = [(AXE, BORD, SOL)], None
    for yk, zk in plats:
        if avant is None:
            if abs(zk - SOL) > .01:
                P += [(AXE, BORD - 1.2, SOL), (AXE, yk + 3.4, zk)]
            P.append((AXE, yk, zk))
        elif abs(zk - avant[1]) > .01:
            P += [(AXE, avant[0] - 2.4, avant[1]), (AXE, yk + 2.4, zk), (AXE, yk, zk)]
        else:
            P.append((AXE, yk, zk))
        avant = yk, zk
    return Voie("tronc", P, double=True, places=False)


def _sortie_nord(rangs, k):
    """à pied, plein nord par le passage piéton ; un escalier relie deux paliers"""
    y, z = rangs[k]
    l = [(PIETONS, y + QUAI + .3, z)]
    for yk, zk in rangs[:k][::-1]:
        if abs(zk - z) > .01:
            l += [(PIETONS, y + 5.3, z), (PIETONS, y + 5.3 + 2.2 * abs(zk - z), zk)]
        y, z = yk, zk
    return l + [(PIETONS, BORD, SOL)]


def _cabine(y, z):
    """ascenseur à côté de l'allée du rez-de-chaussée : dans son axe, tous les autres passagers traverseraient la cabine"""
    x = PIETONS + 1.3
    return [(PIETONS, y, z), (x, y, z), (x, y, SOL), (PIETONS, y, SOL)]


def peigne(rangs, angle=90, saute=0, ouest=W, est=E, cotes=("gd", "gd"), incline=(0, 0)):
    """une rampe centrale, des allées de part et d'autre. rangs : [(y, z)] ; cotes et incline : (ailes ouest, ailes est)"""
    tr = _tronc(0, plats=rangs)
    V = [tr]
    ko, ke = incline
    traverse = [(y + ke * (PIETONS - AXE), z) for y, z in rangs]
    for k, (y, z) in enumerate(rangs):
        t = Ligne(tr.ligne.p).proche(AXE, y)[1]
        w, e = (ouest[k], est[k]) if isinstance(ouest, tuple) else (ouest, est)
        pw, pe = (w, y + ko * (AXE - w), z), (e, y + ke * (e - AXE), z)
        quai = [pw, (AXE, y, z), pe] if ko or ke else [pw, pe]
        q = dict(parent=tr, entre=t, quai=quai, pied=[(Ligne(quai).proche(PIETONS, traverse[k][0])[1], _sortie_nord(traverse, k))], angle=angle, saute=saute)
        V.append(Voie(f"allée {k + 1} ouest", [(AXE, y, z), pw], rang=k, cotes=cotes[0], **q))
        V.append(Voie(f"allée {k + 1} est", [(AXE, y, z), pe], rang=k, phase=PAS, cotes=cotes[1], **q))
    return V


def rateau(xs, ys=1.9, fond=-23.0, z=SOL, lift=None, tronc=None, saute=0, tete=0, relais=math.inf):
    """une rue le long de la route, des allées perpendiculaires. xs dans l'ordre d'ouverture"""
    tr = tronc or _tronc(ys)
    w, e = min([AXE, *xs]), max([AXE, *xs])
    V, rues = [tr], {}
    for nom, x in (("ouest", w), ("est", e)):
        if abs(x - AXE) > .1:
            rues[nom] = Voie("rue " + nom, [(AXE, ys, z), (x, ys, z)], tr, places=False)
            V.append(rues[nom])
    for k, x in enumerate(xs):
        s = 1 if PIETONS > x else -1
        bord = ys + QUAI + .2
        suite = [(x + s * QUAI, bord, z), (PIETONS, bord, z)]
        suite += [(PIETONS, BORD, SOL)] if lift is None else [(PIETONS, lift, z), (PIETONS, lift, SOL), (PIETONS, BORD, SOL)]
        p = tr if abs(x - AXE) < .1 else rues["ouest" if x < AXE else "est"]
        f = fond[k] if isinstance(fond, tuple) else fond
        V.append(Voie(f"allée {k + 1}", [(x, ys, z), (x, f, z)], p, entre=p.ligne.l if p is tr else abs(x - AXE), rang=k, debut=3.6, saute=saute, pied=[(1.6, suite)], relais=relais))
        if tete:
            V.append(Voie(f"tête {k + 1}", [(x, f, z), (x + tete * (1 if x > PIETONS else -1), f, z)], V[-1], rang=k, pied=V[-1].pied,
                          quai=[(x, ys, z), (x, f, z), (x + tete * (1 if x > PIETONS else -1), f, z)]))
    return V


def _pied_rond(cx, cy, r, a0, z=SOL, angle=42, lift=None):
    """sortie à pied d'un anneau, du côté du passage piéton"""
    dx = PIETONS - cx
    if dx < (r + QUAI) * math.cos(math.radians(24)):
        angle = math.degrees(math.acos(dx / (r + QUAI)))
        y = cy + (r + QUAI) * math.sin(math.radians(angle))
    else:
        y = cy + dx * math.tan(math.radians(angle))
    suite = [(PIETONS, y + .4, z), (PIETONS, BORD, SOL)]
    if lift is not None:
        suite = [(PIETONS, y + .3, z), (PIETONS, lift, z), (PIETONS, lift, SOL), (PIETONS, BORD, SOL)]
    return r * math.radians((angle - a0) % 360), suite


def anneau(r, cy=None, tronc=None, z=SOL, cx=AXE, angle=90, cotes="d", nom="anneau", rang=0, lift=None, ouverture=1.6, sortie=42):
    """boucle à sens unique ; on entre par la droite, on tourne dans le sens d'un rond-point"""
    cy = BORD - .4 - r - RAYON_EXT if cy is None else cy
    tr = tronc or _tronc(cy + r)
    a = math.degrees(ouverture / r)
    pied = _pied_rond(cx, cy, r, 90 + a, z, sortie, lift)
    return [tr, Voie(nom, arc(cx, cy, r, 90 + a, 450 - a, z), tr, unique=True, cotes=cotes, angle=angle, rang=rang, pied=[pied], debut=1.0)]


RAYON_EXT = 4.9


def satellite(mere, r0, c0, r, cap, ecart=6.4, z=SOL, z0=SOL, rang=1, cotes="d", nom="satellite", angle=90):
    """un second anneau, raccordé au premier par une double liaison dans la direction cap (degrés)"""
    d = r0 + r + ecart
    c = c0[0] + d * math.cos(math.radians(cap)), c0[1] + d * math.sin(math.radians(cap))
    a0 = math.degrees(math.atan2(mere.ligne.p[0][1] - c0[1], mere.ligne.p[0][0] - c0[0]))
    t = lambda a: r0 * math.radians((a - a0) % 360)
    de, be = math.degrees(1.7 / r0), math.degrees(1.7 / r)
    p0, p1 = mere.ligne.a(t(cap - de)), mere.ligne.a(t(cap + de))
    boucle = arc(c[0], c[1], r, cap + 180 + be, cap + 540 - be, z)
    # à pied : on longe la liaison jusqu'à l'anneau mère, puis sa sortie habituelle
    u = math.cos(math.radians(cap)), math.sin(math.radians(cap))
    tp, suite = mere.pied[0]
    ts = t(cap)
    s = 1 if ts < tp else -1
    bord = r0 + QUAI
    k = [(c0[0] + bord * math.cos(math.radians(a0) + q / r0), c0[1] + bord * math.sin(math.radians(a0) + q / r0), z0)
         for q in (ts + s * (3.6) + (tp - ts - s * 3.6) * i / 14 for i in range(15))]
    n = -u[1] * s, u[0] * s
    lien = [(c0[0] + u[0] * (r0 + ecart + .2) + n[0] * 3.3, c0[1] + u[1] * (r0 + ecart + .2) + n[1] * 3.3, z), (c0[0] + u[0] * (r0 + 1.6) + n[0] * 3.4, c0[1] + u[1] * (r0 + 1.6) + n[1] * 3.4, z0)]
    pieds = [(r * math.radians(180 + s * (180 - math.degrees(3.4 / r)) - be), lien + k + suite)]
    v = Voie(nom, [p0, *boucle, p1], mere, entre=t(cap - de), sort=t(cap + de), unique=True, cotes=cotes, rang=rang, angle=angle, quai=boucle, pied=pieds, debut=dist(p0, boucle[0]) + 1, )
    v.centre, v.rayon = c, r
    return v


def ruche(r, centres, z=SOL):
    """hexagones voisins : le premier porte l'entrée, chacun des suivants s'accroche au premier"""
    h = r * math.sqrt(3) / 2
    cy = BORD - .4 - h - 4.9
    tr = _tronc(cy + h)

    def sommets(c, premier, dernier):
        return [(c[0] + r * math.cos(math.radians(a)), c[1] + r * math.sin(math.radians(a)), z) for a in range(premier, dernier + 1, 60)]
    pts = [(AXE - 1.6, cy + h, z), *sommets((AXE, cy), 120, 420), (AXE + 1.6, cy + h, z)]
    L = Ligne(pts)
    y = cy + (PIETONS - AXE) * math.tan(math.radians(30))
    t = L.proche(AXE + h * math.cos(math.radians(30)), cy + h * math.sin(math.radians(30)))[1]
    m = Voie("alvéole 1", pts, tr, unique=True, cotes="d", pied=[(t, [(PIETONS, y + .3, z), (PIETONS, BORD, SOL)])], debut=1.0)
    V = [tr, m]
    for k, cap in enumerate(centres):
        d = 2 * h + 6.2
        u = math.cos(math.radians(cap)), math.sin(math.radians(cap))
        c = AXE + d * u[0], cy + d * u[1]
        n = -u[1], u[0]
        q = lambda a, b: (AXE + u[0] * a + n[0] * b, cy + u[1] * a + n[1] * b, z)
        a0 = round(cap + 180 + 30)
        boucle = [q(d - h, -1.7), *sommets(c, a0, a0 + 300), q(d - h, 1.7)]
        ts0, ts1 = L.proche(*q(h, -1.7)[:2])[1], L.proche(*q(h, 1.7)[:2])[1]
        s = 1 if (ts0 + ts1) / 2 < t else -1
        bord = Ligne([p for p in pts])
        k0 = (ts1 if s > 0 else ts0) + s * 1.7
        from .trace import decaler
        lon = bord.bout(k0, t)
        marche = decaler(lon, [-s * -QUAI if s > 0 else -QUAI] * (len(lon) - 1))
        lien = [q(d - h - .2, s * 3.3), q(h + 1.6, s * 3.3)]
        B = Ligne(boucle)
        v = Voie(f"alvéole {k + 2}", [q(h, -1.7), *boucle, q(h, 1.7)], m, entre=ts0, sort=ts1, unique=True, cotes="d", rang=k + 1, quai=boucle,
                 pied=[(B.l - 1.8 if s > 0 else 1.8, lien + marche + m.pied[0][1])], debut=7.4)
        v.centre, v.rayon = c, r
        V.append(v)
    return V


# -------------------------------------------------------------------- configurations
def _grand_mail():
    return peigne([(0, SOL), (-11.2, SOL), (-22.4, SOL)])


def _epis():
    tr = _tronc(0)
    x = AXE - .9
    pts = [(AXE, 1.6), (x, -.4), (x, -12.6), (E - 1, -12.6), (E - 1, 0), (AXE, 0)]
    L = Ligne(pts)
    k = [(PIETONS, QUAI + .3, SOL), (PIETONS, BORD, SOL)]
    boucle = Voie("boucle", pts, tr, entre=BORD - 1.6, sort=BORD, unique=True, angle=60, debut=4,
                  pied=[(L.l - (PIETONS - AXE), k), (L.proche(PIETONS, -12.6)[1], [(PIETONS, -11.0, SOL), (PIETONS, BORD, SOL)])])
    # l'aile ouest est une seconde boucle, en miroir : elle s'ouvre plus tard
    xo = -20.6
    q = [(x, -3.0), (xo, -3.0), (xo, -15.6), (x, -15.6 + 3.0)]
    aile = Voie("aile ouest", [(AXE, 0), (xo, 0)], tr, rang=1, angle=90, quai=[(xo, 0), (E, 0)], pied=[(PIETONS - xo, k)])
    aile2 = Voie("aile sud-ouest", [(x, -12.6), (xo, -12.6)], boucle, entre=L.proche(x, -12.6)[1], rang=2, quai=[(xo, -12.6), (E, -12.6)],
                 pied=[(PIETONS - xo, [(PIETONS, -11.0, SOL), (PIETONS, BORD, SOL)])])
    return [tr, boucle, aile, aile2]


def _quartiers():
    tr = _tronc(-22.4)
    V = [tr]
    for k, (y, x, cote) in enumerate([(0, E, 1), (-5.6, W, -1), (-11.2, E, 1), (-16.8, W, -1), (-22.4, E, 1)]):
        q = [(min(x, AXE), y, SOL), (max(x, PIETONS + 1), y, SOL)]
        V.append(Voie(f"quartier {k + 1}", [(AXE, y), (x, y)], tr, entre=BORD - y, rang=k, phase=PAS, quai=q,
                      pied=[(PIETONS - q[0][0], [(PIETONS, y + QUAI + .3, SOL), (PIETONS, BORD, SOL)])]))
    return V


def _cour():
    tr = Voie("tronc", [(AXE, BORD, SOL), (AXE, 4.3, SOL), (AXE, -8.8, CAVE), (AXE, -12.4, CAVE), (AXE, -23.8, CAVE)], double=True, places=False)
    V = [tr]
    for k, y in enumerate((-12.4, -23.8)):
        suite = [(PIETONS, y + QUAI + .3, CAVE), (PIETONS, -6.4, CAVE), (PIETONS, -6.4, SOL), (PIETONS, BORD, SOL)]
        q = dict(parent=tr, entre=tr.ligne.proche(AXE, y)[1], quai=[(W, y, CAVE), (E, y, CAVE)], pied=[(PIETONS - W, suite)], rang=k)
        V += [Voie(f"cour {k + 1} ouest", [(AXE, y, CAVE), (W, y, CAVE)], **q), Voie(f"cour {k + 1} est", [(AXE, y, CAVE), (E, y, CAVE)], phase=PAS, **q)]
    return V


def _patio():
    """un stade à sens unique autour du patio planté : les places sont dehors, personne ne traverse la voie"""
    r, cy, x1 = 7.4, -17.4, 11.6
    tr = Voie("tronc", [(AXE, BORD, SOL), (AXE, 4.3, SOL), (AXE, -7.0, CAVE), (AXE, cy + r, CAVE)], double=True, places=False)
    pts = [(AXE - 1.6, cy + r, CAVE), (AXE - 4.4, cy + r, CAVE), *arc(AXE - 4.4, cy, r, 90, 270, CAVE)[1:], *arc(x1, cy, r, -90, 90, CAVE), (AXE + 1.6, cy + r, CAVE)]
    L = Ligne(pts)
    t = L.proche(PIETONS, cy + r)[1]
    suite = [(PIETONS, cy + r + QUAI + .3, CAVE), (PIETONS, -5.6, CAVE), (PIETONS, -5.6, SOL), (PIETONS, BORD, SOL)]
    return [tr, Voie("patio", pts, tr, unique=True, cotes="d", debut=1.0, pied=[(t, suite)])]


def _faille():
    tr = Voie("tronc", [(AXE, BORD, SOL), (AXE, 4.3, SOL), (AXE, -8.4, CAVE), (AXE, -10.0, CAVE)], double=True, places=False)
    return rateau([AXE, 9.4, -17.0], ys=-10.0, fond=-30.5, z=CAVE, lift=-6.0, tronc=tr)


def _helice():
    c, r = (-11.0, -.3), 3.5
    tr = _tronc(0, plats=[(0, SOL), (-11.6, SOL)])
    V = [tr]
    sol = _sortie_nord([(0, SOL), (-11.6, SOL)], 0)
    V.append(Voie("rez-de-chaussée", [(AXE, 0), (E, 0)], tr, entre=BORD, phase=PAS, quai=[(AXE, 0), (E, 0)], pied=[(PIETONS - AXE, sol)]))
    q = dict(parent=tr, entre=tr.ligne.l, quai=[(W, -11.6, SOL), (E, -11.6, SOL)], pied=[(PIETONS - W, _sortie_nord([(0, SOL), (-11.6, SOL)], 1))], rang=1)
    V += [Voie("cour sud est", [(AXE, -11.6), (E, -11.6)], phase=PAS, **q), Voie("cour sud ouest", [(AXE, -11.6), (W, -11.6)], **q)]
    y0 = c[1] + r
    demi = arc(*c, r, 90, 270)
    pts = [(AXE, y0), (AXE - 2.4, y0), *demi]
    L = Ligne(pts)
    monte = lambda P, z0, t0: [(x, y, z0 + ETAGE * max(0, (t - t0)) / (Ligne(P).l - t0)) for (x, y, *_), t in zip(P, Ligne(P).c)]
    h1 = Voie("hélice 1", monte(pts, SOL, 2.4), tr, entre=BORD - y0, places=False)
    # la seconde spire reste à plat tant qu'elle longe l'étage, puis monte seule
    h2 = Voie("hélice 2", monte(arc(*c, r, 270, 630), H1, r * math.radians(100)), h1, places=False)
    V += [h1, h2]
    for k, (h, z) in enumerate(((h1, H1), (h2, H1 + ETAGE))):
        y = -.44
        pied = [(PIETONS - AXE, [(PIETONS, y - QUAI, z), *_cabine(-4.8, z), (PIETONS, BORD, SOL)])]
        V.append(Voie(f"étage {k + 1}", [(c[0], c[1] - r, z), (-5.4, c[1] - r, z), (-3.4, y, z), (E, y, z)], h, rang=2 + k, debut=11, phase=.45, quai=[(AXE, y, z), (E, y, z)], pied=pied))
    return V


def _gradins():
    y1, xr = -13.6, -15.4
    tr = _tronc(0, plats=[(0, SOL), (y1, SOL)])
    sol = lambda k: _sortie_nord([(0, SOL), (y1, SOL)], k)
    V = [tr, Voie("rez-de-chaussée est", [(AXE, 0), (E, 0)], tr, entre=BORD, phase=PAS, quai=[(-12, 0), (E, 0)], pied=[(PIETONS + 12, sol(0))]),
         Voie("rez-de-chaussée ouest", [(AXE, 0), (-11.4, 0)], tr, entre=BORD, quai=[(-12, 0), (E, 0)], pied=[(PIETONS + 12, sol(0))])]
    q = dict(parent=tr, entre=tr.ligne.l, quai=[(xr, y1, SOL), (E, y1, SOL)], pied=[(PIETONS - xr, sol(1))], rang=1)
    ouest = Voie("cour ouest", [(AXE, y1), (xr, y1)], **q)
    V += [Voie("cour est", [(AXE, y1), (E, y1)], phase=PAS, **q), ouest]
    rampe = Voie("rampe", [(xr, y1, SOL), (xr, y1 + 1.8, SOL), (xr, -1.9, H1), (xr, -.44, H1)], ouest, places=False)
    y = -.44
    pied = [(PIETONS - xr, [(PIETONS, y - QUAI, H1), *_cabine(-4.8, H1), (PIETONS, BORD, SOL)])]
    V += [rampe, Voie("plateau", [(xr, y, H1), (E, y, H1)], rampe, rang=2, debut=3.4, phase=.3, quai=[(xr, y, H1), (E, y, H1)], pied=pied)]
    return V


def _colisee():
    r, cy, rr = 7.8, -7.3, 14.8
    V = anneau(r, cy)
    m = V[1]
    a0 = 90 + math.degrees(1.6 / r)
    t = r * math.radians(168 - a0)
    c = AXE, cy
    p = lambda a, q, z: (c[0] + q * math.cos(math.radians(a)), c[1] + q * math.sin(math.radians(a)), z)
    ramp = Voie("rampe", [p(168, r, SOL), p(168, 12.6, SOL), *arc(*c, rr, 176, 256, SOL, H1), p(266, 13.4, H1), p(270, 11.5, H1)], m, entre=t, places=False)
    haut = arc(*c, r, 270 + 12, 630 - 12, H1)
    ang = math.degrees(math.acos((PIETONS - AXE) / (r + QUAI)))
    y = cy + (r + QUAI) * math.sin(math.radians(ang))
    pied = [(r * math.radians(360 + ang - 282), [(PIETONS, y + .3, H1), *_cabine(y + 1.6, H1), (PIETONS, BORD, SOL)])]
    V += [ramp, Voie("anneau haut", [p(270, 11.5, H1), *haut, p(270, 11.5, H1)], ramp, unique=True, cotes="d", rang=1, debut=6, quai=haut, pied=pied)]
    return V


def _restanques():
    return peigne([(0, SOL), (-11.8, SOL + 1.1), (-23.6, SOL + 2.2)], incline=(-.16, -.16))


def _amphi():
    c, V = (AXE, 7.4), []
    R = (8.6, 19.8, 30.4)
    z = (SOL, SOL + 1.0, SOL + 2.0)
    tr = _tronc(0, plats=[(c[1] - q, h) for q, h in zip(R, z)])
    V.append(tr)
    rangs = [(c[1] - math.sqrt(q * q - (PIETONS - AXE) ** 2), h) for q, h in zip(R, z)]
    for k, (q, h) in enumerate(zip(R, z)):
        a = (64, 47, 33)[k]
        quai = arc(*c, q, 270 - a, 270 + a, h, pas=6)
        ang = math.degrees(math.asin((PIETONS - AXE) / q))
        pied = [(q * math.radians(a + ang), _sortie_nord([(y if j == k else y, hh) for j, (y, hh) in enumerate(rangs)], k))]
        cotes = ("d", "g") if k == 0 else ("dg", "gd")
        cotes = ("g", "d") if k == 0 else ("gd", "gd")
        t = tr.ligne.proche(AXE, c[1] - q)[1]
        V.append(Voie(f"gradin {k + 1} est", arc(*c, q, 270, 270 + a, h, pas=6), tr, entre=t, rang=k, cotes=cotes[1], phase=PAS, quai=quai, pied=pied))
        V.append(Voie(f"gradin {k + 1} ouest", arc(*c, q, 270, 270 - a, h, pas=6), tr, entre=t, rang=k, cotes=cotes[0], quai=quai, pied=pied))
    return V


def _espalier():
    ys = (-3.0, -14.6, -26.2)
    zo, ze = (SOL, SOL + 1.3, SOL + 2.6), (SOL + .8, SOL + 2.1, SOL + 3.4)
    tr = _tronc(0, plats=list(zip(ys, zo)))
    V = [tr]
    for k, y in enumerate(ys):
        t = tr.ligne.proche(AXE, y)[1]
        l = [(PIETONS, y + QUAI + .3, ze[k])]
        for j in range(k, 0, -1):
            l += [(PIETONS, ys[j] + 5.3, ze[j]), (PIETONS, ys[j] + 8.2, ze[j - 1])]
        l += [(PIETONS, ys[0] + 5.3, ze[0]), (PIETONS, ys[0] + 7.1, SOL), (PIETONS, BORD, SOL)]
        quai = [(W, y, zo[k]), (AXE + 2.3, y, zo[k]), (2.4, y, ze[k]), (E, y, ze[k])]
        q = dict(parent=tr, entre=t, quai=quai, pied=[(PIETONS - W, l)])
        V.append(Voie(f"palier {2 * k + 1}", [(AXE, y, zo[k]), (W, y, zo[k])], rang=2 * k, **q))
        V.append(Voie(f"palier {2 * k + 2}", [(AXE, y, zo[k]), (AXE + 2.3, y, zo[k]), (2.4, y, ze[k]), (E, y, ze[k])], rang=2 * k + 1, phase=PAS * 3, debut=8, **q))
    return V


def _lacets():
    p, h = 11.6, 1.2
    ys, zs = [0, -p, -2 * p], [SOL, SOL + h, SOL + 2 * h]
    tr = _tronc(0)
    x0, x1 = -13.2, 13.4
    virage = lambda x, k, a0, a1: arc(x, ys[k] - p / 2, p / 2, a0, a1, zs[k], zs[k + 1])
    pts = [(AXE, 0, SOL), (x1, 0, SOL), *virage(x1, 0, 90, -90)[1:], (x0, ys[1], zs[1]), *virage(x0, 1, 90, 270)[1:], (x1 + 3, ys[2], zs[2])]
    L = Ligne(pts)
    pied, passage, rangs = [], 0, list(zip(ys, zs))
    t0 = PIETONS - AXE
    t1 = L.proche(PIETONS, ys[1])[1]
    t2 = L.proche(PIETONS, ys[2])[1]
    pied = [(t, _sortie_nord(rangs, k)) for k, t in enumerate((t0, t1, t2))]
    route = Voie("lacets", pts, tr, phase=PAS, pied=pied)
    ouest = Voie("replat ouest", [(AXE, 0), (W, 0)], tr, quai=[(W, 0), (E, 0)], pied=[(PIETONS - W, _sortie_nord(rangs, 0))])
    return [tr, ouest, route]


def _paravalanche():
    """quatre corniches, places d'un seul côté : le nez de la voiture est à l'abri, contre la montagne"""
    return peigne([(1.6 - 8.6 * k, SOL + 1.0 * k) for k in range(4)], cotes=("g", "d"), ouest=(W, W, W + 2.05, W + 4.1), est=(E, E, E - 2.05, E - 4.1))


def _piton():
    r = 10.4
    V = anneau(r)
    c = AXE, BORD - .4 - r - RAYON_EXT
    V.append(satellite(V[1], r, c, 5.4, -30, z=SOL + 1.2, ecart=8.4, nom="replat est"))
    return V


def _quais():
    return peigne([(0, SOL), (-16.6, SOL)])


def _jetee():
    return rateau([AXE, 10.6, -18.8], fond=(-26.0, -26.0, -21.9), relais=15)


def _bassin():
    tr = _tronc(0)
    x = AXE - .9
    pts = [(AXE, 1.6), (x, -.4), (x, -17.6), (E - 1.2, -17.6), (E - 1.2, 0), (AXE, 0)]
    L = Ligne(pts)
    k = [(PIETONS, QUAI + .3, SOL), (PIETONS, BORD, SOL)]
    est = [(E - 1.2 - QUAI, -8.0, SOL), (E - 1.2 - QUAI, -QUAI, SOL), (PIETONS, -QUAI, SOL), (PIETONS, BORD, SOL)]
    boucle = Voie("tour du bassin", pts, tr, entre=BORD - 1.6, sort=BORD, unique=True, cotes="d", debut=2.4, pied=[(L.l - (PIETONS - AXE), k)])
    ouest = Voie("quai ouest", [(AXE, 0), (-20.6, 0)], tr, rang=1, quai=[(-20.6, 0), (E, 0)], pied=[(PIETONS + 20.6, k)])
    return [tr, boucle, ouest]


def _anneau():
    r = 6.4
    V = anneau(r)
    c = AXE, BORD - .4 - r - RAYON_EXT
    V.append(satellite(V[1], r, c, 5.6, -8, nom="anneau est"))
    V.append(satellite(V[1], r, c, 6.8, 266, rang=2, nom="anneau sud"))
    return V


def _alveoles():
    return ruche(7.0, [-30, 210, 270])


def _delta():
    tr = _tronc(1.0)
    V = [tr]
    a = math.radians(33)
    for k, y in enumerate((1.0, -12.6)):
        if k:
            tr = Voie("tronc sud", [(AXE, 1.0), (AXE, y)], V[0], double=True, places=False)
            V.insert(1, tr)
        n = 19.5 if k == 0 else 17.5
        for s, nom in ((1, "est"), (-1, "ouest")):
            pts = [(AXE, y), (AXE + s * n * math.cos(a), y - n * math.sin(a))]
            if s > 0:
                yp = y - (PIETONS - AXE) * math.tan(a)
                pied = [((PIETONS - AXE) / math.cos(a), [(PIETONS, yp + 2.1, SOL), (PIETONS, BORD, SOL)])]
            else:
                pied = [(1.8, [(AXE + 1.5, y + 1.25, SOL), (PIETONS, y - 1.6 + 1.2 if k else y + 1.6, SOL), (PIETONS, BORD, SOL)])]
            V.append(Voie(f"aile {nom} {k + 1}", pts, tr, rang=k, debut=3, phase=.6, pied=pied))
    return V


def _couronne():
    return anneau(12.4, cotes="gd")


def _bras():
    """un sas central, une passerelle, puis des bras qui partent dans les deux sens"""
    hy, xo, xe = -9.6, -17.6, 13.4
    tr = _tronc(hy)
    V = [tr]
    for k, (nom, x, y1) in enumerate((("bras central", AXE, -27.4), ("bras sud-est", xe, -27.4), ("bras nord-est", xe, 2.4), ("bras sud-ouest", xo, -27.4), ("bras nord-ouest", xo, 2.4))):
        if x != AXE and not any(v.nom == f"passerelle {x}" for v in V):
            V.append(Voie(f"passerelle {x}", [(AXE, hy), (x, hy)], tr, places=False))
        p = tr if x == AXE else next(v for v in V if v.nom == f"passerelle {x}")
        s, h = (1 if PIETONS > x else -1), (1 if y1 > hy else -1)
        suite = [(x + s * QUAI, hy + QUAI + .2, SOL), (PIETONS, hy + QUAI + .2, SOL), (PIETONS, BORD, SOL)]
        if h < 0:
            suite.insert(0, (x + s * QUAI, hy - 1.7, SOL))
        V.append(Voie(nom, [(x, hy), (x, y1)], p, rang=k, debut=3.8, pied=[(1.7, suite)]))
    return V


def _etoile():
    hy = -8.4
    tr = _tronc(hy)
    V = [tr]
    for k, (a, l) in enumerate(((270, 21.5), (318, 24.0), (222, 24.0), (0, 21.0), (180, 14.5))):
        u = math.cos(math.radians(a)), math.sin(math.radians(a))
        pts = [(AXE, hy), (AXE + l * u[0], hy + l * u[1])]
        if a == 0:
            pied = [(PIETONS - AXE, [(PIETONS, hy + QUAI + .3, SOL), (PIETONS, BORD, SOL)])]
        elif a == 180:
            pied = [(2.6, [(AXE + 1.5, hy + 1.9, SOL), (PIETONS, hy + 2.6, SOL), (PIETONS, BORD, SOL)])]
        elif a == 318:                               # vers l'est, on rejoint le portillon sans revenir sur ses pas
            pied = [(8.4, [(PIETONS, hy - 1.4, SOL), (PIETONS, BORD, SOL)])]
        else:
            pied = [(4.2, [(AXE + 2.6, hy - 2.0, SOL), (PIETONS, hy - 1.4, SOL), (PIETONS, BORD, SOL)])]
        V.append(Voie(f"branche {k + 1}", pts, tr, rang=k, debut=4.5, phase=.2, pied=pied))
    return V


def _verger():
    """rangs en biais, un arbre toutes les quatre places"""
    return peigne([(-2.6, SOL), (-14.4, SOL), (-26.2, SOL)], saute=4, incline=(.2, -.2))


def _clairieres():
    r = 7.0
    V = anneau(r)
    c = AXE, BORD - .4 - r - RAYON_EXT
    V.append(satellite(V[1], r, c, 5.8, -18, nom="clairière est"))
    V.append(satellite(V[1], r, c, 4.8, 206, rang=2, nom="clairière ouest"))
    return V


def _canopee():
    """deux allées qui serpentent entre les arbres"""
    onde = lambda x0, a, y0, y1: [(x0 + a * (1 - math.cos(max(0, i * .5 - 2.6) / 26 * 2 * math.pi)) / 2, y0 - i * .5, SOL) for i in range(int((y0 - y1) * 2) + 1)]
    tr = _tronc(1.9)
    x2 = 12.6
    rue = Voie("rue", [(AXE, 1.9), (x2, 1.9)], tr, places=False)
    V = [tr, rue]
    for k, (x, a) in enumerate(((AXE, -5.2), (x2, -5.2))):
        s = 1 if PIETONS > x else -1
        suite = [(x + s * QUAI, 3.46, SOL), (PIETONS, 3.46, SOL), (PIETONS, BORD, SOL)]
        V.append(Voie(f"allée {k + 1}", onde(x, a, 1.9, -27.6), rue if k else tr, rang=k, debut=3.6, saute=7, pied=[(1.6, suite)]))
    return V


FAMILLES = {
    "etendu": dict(titre="Parking étendu", terrain="plat", niveaux=("Pré fauché", "Gravier et rondins", "Enrobé clair", "Allées plantées", "Porche d’accueil", "Îlots fleuris", "Bornes de recharge",
                   "Ombrières solaires", "Mail couvert", "Grand mail du parc")),
    "souterrain": dict(titre="Parking souterrain", terrain="ville", niveaux=("Tranchée couverte", "Murs habillés", "Garde-corps vitrés", "Jardin sur le toit", "Pavillon de l’ascenseur", "Puits de lumière",
                       "Bornes de recharge", "Seconde cour", "Pergolas du jardin", "Place haute")),
    "etages": dict(titre="Parking à étages", terrain="ville", niveaux=("Cour de gravier", "Cour pavée", "Enrobé et marquage", "Cour plantée", "Première dalle", "Façade habillée", "Balcons fleuris",
                   "Bornes et ombrage", "Toit-jardin", "Tour belvédère")),
    "terrasses": dict(titre="Parking en terrasses", terrain="pente", niveaux=("Premier replat", "Murets de pierre", "Dallage et marches", "Deuxième terrasse", "Oliviers et lampes", "Treilles", "Murs fleuris",
                      "Terrasse haute", "Fontaine des marches", "Balcon panoramique")),
    "montagnard": dict(titre="Parking de montagne", terrain="pente", niveaux=("Replat du col", "Gabions et rondins", "Route dégagée", "Barrières à neige", "Refuge d’accueil", "Virage supérieur", "Abris de bois",
                       "Galerie pare-neige", "Clocher du col", "Belvédère des cimes")),
    "portuaire": dict(titre="Parking du port", terrain="littoral", niveaux=("Cale de bois", "Quai de planches", "Quai de pierre", "Bittes et cordages", "Capitainerie", "Pontons à voiliers", "Voiles d’ombrage",
                      "Grue de levage", "Halle du port", "Phare du port")),
    "futuriste": dict(titre="Parking futuriste", terrain="plat", niveaux=("Piste claire", "Lignes lumineuses", "Bordures profilées", "Arches d’accès", "Ailes de recharge", "Second module", "Coques solaires",
                      "Passage suspendu", "Dôme central", "Flèche lumineuse")),
    "orbital": dict(titre="Docks orbitaux", terrain="espace", niveaux=("Dock d’urgence", "Amarres magnétiques", "Balises de guidage", "Sas d’accueil", "Panneaux solaires", "Second module", "Bras de service",
                    "Réservoirs d’énergie", "Antenne longue portée", "Grande couronne")),
    "vegetalise": dict(titre="Parking végétalisé", terrain="plat", niveaux=("Clairière", "Dalles d’herbe", "Noues fleuries", "Premiers arbres", "Pergola d’entrée", "Jardins de pluie", "Tonnelles",
                       "Toits plantés", "Serre d’accueil", "Grande canopée")),
}

# largeur et profondeur maximales, forces de chaque configuration ; mesurées par `mesures`, jamais saisies à la main
CONFIGS = {
    "etendu/grand-mail": dict(titre="Grand mail", voies=_grand_mail), "etendu/epis": dict(titre="Boucle en épis", voies=_epis), "etendu/quartiers": dict(titre="Quartiers décalés", voies=_quartiers),
    "souterrain/cour-basse": dict(titre="Cour basse", voies=_cour), "souterrain/patio": dict(titre="Patio rond", voies=_patio), "souterrain/faille": dict(titre="Faille plantée", voies=_faille),
    "etages/helice": dict(titre="Tour hélice", voies=_helice), "etages/gradins": dict(titre="Plateau en gradins", voies=_gradins), "etages/colisee": dict(titre="Double couronne", voies=_colisee),
    "terrasses/restanques": dict(titre="Restanques", voies=_restanques), "terrasses/amphitheatre": dict(titre="Amphithéâtre", voies=_amphi), "terrasses/espalier": dict(titre="Demi-niveaux", voies=_espalier),
    "montagnard/lacets": dict(titre="Lacets", voies=_lacets), "montagnard/paravalanche": dict(titre="Galeries pare-neige", voies=_paravalanche), "montagnard/piton": dict(titre="Tour du piton", voies=_piton),
    "portuaire/quais": dict(titre="Quais parallèles", voies=_quais), "portuaire/jetees": dict(titre="Jetées", voies=_jetee, plafond=48), "portuaire/bassin": dict(titre="Tour du bassin", voies=_bassin),
    "futuriste/anneaux": dict(titre="Anneaux", voies=_anneau), "futuriste/alveoles": dict(titre="Alvéoles", voies=_alveoles), "futuriste/delta": dict(titre="Aile delta", voies=_delta),
    "orbital/couronne": dict(titre="Couronne", voies=_couronne), "orbital/bras": dict(titre="Bras d’amarrage", voies=_bras), "orbital/etoile": dict(titre="Étoile", voies=_etoile),
    "vegetalise/verger": dict(titre="Verger", voies=_verger), "vegetalise/clairieres": dict(titre="Clairières", voies=_clairieres), "vegetalise/canopee": dict(titre="Canopée", voies=_canopee),
}


@functools.lru_cache(maxsize=None)
def complet(ref):
    """(voies, toutes les places) de la configuration, une fois pour toutes"""
    V = CONFIGS[ref]["voies"]()
    return V, retenir(V)


class Niveau:
    """un des dix états d'une configuration"""

    def __init__(self, ref, n, taille="moyen"):
        self.ref, self.n, self.taille = ref, n, taille
        self.famille, self.config = ref.split("/")
        self.voies, P = complet(ref)
        fin = min(len(P), TAILLES[taille], CONFIGS[ref].get("plafond", 99))
        depart = max(4, round(fin * COURBE[0]))
        suite = [depart]
        for k in range(1, 10):
            suite.append(max(suite[-1] + 1, round(fin * COURBE[k])))
        suite = [min(q, fin - 9 + k) for k, q in enumerate(suite)]
        self.places = P[:suite[n - 1]]
        # longueur ouverte de chaque voie
        self.ouvert = {}
        for v in self.voies:
            t = max((p.t for p in self.places if p.voie is v), default=None)
            if t is not None:
                self.ouvert[v] = v.ligne.l if v.unique else min(v.ligne.l, t + BOUT)
                w = v
                while w.parent:
                    m = w.parent
                    self.ouvert[m] = m.ligne.l if m.unique else max(self.ouvert.get(m, 0), min(m.ligne.l, max(w.entre, w.sort) + (0 if m.double else .0)))
                    w = m
        self.trajets = {p.id: trajets(p) for p in self.places}

    @property
    def capacite(self):
        return len(self.places)

    def emprise(self, marge=.7):
        """(ouest, est, sud, nord) de tout ce qui roule, se gare ou marche"""
        X, Y = [], []
        for p in self.places:
            for x, y in p.coins:
                X.append(x)
                Y.append(y)
            X += [q[0] for q in self.trajets[p.id][3]]
            Y += [q[1] for q in self.trajets[p.id][3]]
        for v, t in self.ouvert.items():
            for q in v.ligne.bout(0, t):
                X += [q[0] - v.demi, q[0] + v.demi]
                Y += [q[1] - v.demi, min(BORD, q[1] + v.demi)]
        return round(min(X) - marge, 2), round(max(X) + marge, 2), round(min(Y) - marge, 2), BORD

    def rangees(self):
        """places contiguës d'une même voie et d'un même côté : [[place, place, ...]]"""
        G = {}
        for p in self.places:
            G.setdefault((p.voie.nom, p.cote), []).append(p)
        r = []
        for L in G.values():
            L.sort(key=lambda p: p.k)
            q = [L[0]]
            for p in L[1:]:
                if p.k == q[-1].k + 1 and math.hypot(p.x - q[-1].x, p.y - q[-1].y) < 3.4 and abs(p.ax * q[-1].ax + p.ay * q[-1].ay) > .9:
                    q.append(p)
                else:
                    r.append(q)
                    q = [p]
            r.append(q)
        return sorted(r, key=lambda q: (-len(q), q[0].id))

    def donnees(self):
        """ce que le moteur lit : trajets à plat x, hauteur, z"""
        plat = lambda l: [round(v, 3) for p in l for v in (p[0], p[2], p[1])]
        return [dict(id=p.id, **dict(zip(("arrive", "back", "leave", "walk"), map(plat, self.trajets[p.id])))) for p in self.places]


@functools.lru_cache(maxsize=None)
def niveau(ref, n, taille="moyen"):
    return Niveau(ref, n, taille)


def capacites(ref, taille="moyen"):
    return [niveau(ref, n, taille).capacite for n in range(1, 11)]


def mesures(ref, taille="moyen"):
    """emprise et capacité réelles, lues par le sélecteur"""
    a, b = niveau(ref, 1, taille), niveau(ref, 10, taille)
    w, e, s, n = b.emprise()
    w1, e1, _, _ = a.emprise()
    return dict(largeur=round(e - w, 1), profondeur=round(n - s, 1), depart=round(e1 - w1, 1), places=b.capacite,
                hauteur=round(max(p.z for p in b.places), 2), creux=round(min(p.z for p in b.places), 2))
