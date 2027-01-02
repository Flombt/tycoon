"""La bibliothèque : neuf familles, au moins trois configurations chacune, dix niveaux par configuration.

Une configuration décrit ses voies ; `trace.py` en tire des rangées. Le parking est pensé du niveau 1 vers le niveau 10 : une
rangée droite de huit places près de l'entrée, puis chaque niveau complète une rangée ou en ouvre une nouvelle. Une place garde
son numéro et sa position d'un niveau à l'autre, donc une voiture garée ne bouge pas quand le parking grandit."""
import functools
import hashlib
import json
import math
from pathlib import Path

from .trace import AXE, BORD, BOUT, DEPART, ETAGE, MINI, PAS, PIETONS, QUAI, SOL, Ligne, Voie, arc, decaler, dist, retenir, trajets

H1 = SOL + ETAGE
CAVE = SOL - 2.2
TAILLES = {"compact": 30, "moyen": 42, "grand": 56}      # places au dixième niveau, si la configuration les offre
COURBE = (.18, .25, .32, .40, .48, .57, .66, .76, .88, 1)
W, E = -16.9, 17.6
LONGE = AXE + 2.45                          # à pied, on remonte le long de la rampe : les rangées de l'est ne sont pas coupées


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
    """à pied vers la route : depuis la première allée, tout droit par le passage piéton ; depuis les suivantes, le long de la
    rampe jusqu'à la première allée. Un escalier relie deux paliers. rangs : [(y au droit de la rampe, z)], du nord au sud"""
    y, z = rangs[k]
    y0, z0 = rangs[0]
    l = [] if k else [(PIETONS, y + QUAI + .3, z)]
    if k:
        l.append((LONGE, y + QUAI + .3, z))
        for yk, zk in rangs[:k][::-1]:
            if abs(zk - z) > .01:
                l += [(LONGE, y + 5.3, z), (LONGE, y + 5.3 + 2.2 * abs(zk - z), zk)]
            y, z = yk, zk
        l += [(LONGE, y0 + QUAI + .3, z0), (PIETONS, y0 + QUAI + .3, z0)]
    return l + [(PIETONS, BORD, SOL)]


def _cabine(y, z, x=PIETONS, cote=1):
    """ascenseur à côté de l'allée du rez-de-chaussée : dans son axe, tous les autres passagers traverseraient la cabine"""
    return [(x, y, z), (x + 1.3 * cote, y, z), (x + 1.3 * cote, y, SOL), (x, y, SOL)]


def peigne(rangs, angle=90, saute=0, ouest=W, est=E, cotes=("gd", "gd"), incline=(0, 0)):
    """une rampe centrale, des allées de part et d'autre. rangs : [(y, z)] ; cotes et incline : (ailes ouest, ailes est)"""
    tr = _tronc(0, plats=rangs)
    V = [tr]
    ko, ke = incline
    droit = lambda x: [(y + ke * (x - AXE), z) for y, z in rangs]
    for k, (y, z) in enumerate(rangs):
        t = Ligne(tr.ligne.p).proche(AXE, y)[1]
        w, e = (ouest[k], est[k]) if isinstance(ouest, tuple) else (ouest, est)
        pw, pe = (w, y + ko * (AXE - w), z), (e, y + ke * (e - AXE), z)
        quai = [pw, (AXE, y, z), pe] if ko or ke else [pw, pe]
        x = LONGE if k else PIETONS
        sortie = _sortie_nord(droit(x), k)
        if k and ke:                             # le bord de la première allée monte ou descend jusqu'au passage piéton
            sortie[-2] = (PIETONS, droit(PIETONS)[0][0] + QUAI + .3, rangs[0][1])
        q = dict(parent=tr, entre=t, quai=quai, pied=[(Ligne(quai).proche(x, droit(x)[k][0])[1], sortie)], angle=angle, saute=saute)
        V.append(Voie(f"allée {k + 1} est", [(AXE, y, z), pe], rang=k, cotes=cotes[1], **q))
        V.append(Voie(f"allée {k + 1} ouest", [(AXE, y, z), pw], rang=k, cotes=cotes[0], **q))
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


RAYON_EXT = 4.9


def ovale(r, x0, x1, cy=None, tronc=None, z=SOL, cotes="d", nom="anneau", rang=0, sud=False, entree=None, parent=None, suite=None, **q):
    """boucle à sens unique : deux demi-cercles autour de x0 et x1, reliés par deux lignes droites. On entre par la droite et on
    tourne comme dans un rond-point. Le côté droit du nord, contre le passage piéton, porte la première rangée."""
    cy = BORD - .4 - r - RAYON_EXT if cy is None else cy
    if sud:                                      # l'étage : on y arrive par le milieu du côté sud
        x = entree
        pts = [(x + 1.6, cy - r, z), *arc(x1, cy, r, -90, 90, z), *arc(x0, cy, r, 90, 270, z), (x - 1.6, cy - r, z)]
    else:
        pts = [(AXE - 1.6, cy + r, z), *arc(x0, cy, r, 90, 270, z)[x0 >= AXE - 1.7:], *arc(x1, cy, r, -90, 90, z), (AXE + 1.6, cy + r, z)]
    pts = [p for i, p in enumerate(pts) if not i or dist(p, pts[i - 1]) > .02]
    tr = parent or tronc or _tronc(cy + r)
    t = Ligne(pts).proche(PIETONS, cy + r)[1]
    suite = suite or [(PIETONS, cy + r + QUAI + .3, z), (PIETONS, BORD, SOL)]
    q.setdefault("debut", 1.0)
    v = Voie(nom, pts, tr, unique=True, cotes=cotes, rang=rang, pied=[(t, suite)], **q)
    v.cy, v.r = cy, r
    return [tr, v]


def satellite(mere, x, cap, r, ecart=6.4, z=SOL, rang=1, cotes="d", nom="satellite", angle=90):
    """un second anneau, raccordé au premier par une double liaison dans la direction cap (degrés), depuis le centre (x, mere.cy)"""
    c0, r0, z0 = (x, mere.cy), mere.r, mere.ligne.p[0][2]
    u = math.cos(math.radians(cap)), math.sin(math.radians(cap))
    d = r0 + r + ecart
    c = c0[0] + d * u[0], c0[1] + d * u[1]
    ts = mere.ligne.proche(c0[0] + r0 * u[0], c0[1] + r0 * u[1])[1]
    be = math.degrees(1.7 / r)
    p0, p1 = mere.ligne.a(ts - 1.7), mere.ligne.a(ts + 1.7)
    boucle = arc(c[0], c[1], r, cap + 180 + be, cap + 540 - be, z)
    # à pied : on longe la liaison jusqu'à l'anneau mère, puis son bord extérieur jusqu'à sa sortie
    tp, suite = mere.pied[0]
    s = 1 if ts < tp else -1
    n = -u[1] * s, u[0] * s
    lon = mere.ligne.bout(ts + s * 3.6, tp)
    bord = decaler(lon, [s * QUAI] * (len(lon) - 1))
    lien = [(c0[0] + u[0] * (r0 + e) + n[0] * w, c0[1] + u[1] * (r0 + e) + n[1] * w, h) for e, w, h in ((ecart + .2, 3.3, z), (1.6, 3.4, z0))]
    pieds = [(r * math.radians(180 + s * (180 - math.degrees(3.4 / r)) - be), lien + bord + suite)]
    v = Voie(nom, [p0, *boucle, p1], mere, entre=ts - 1.7, sort=ts + 1.7, unique=True, cotes=cotes, rang=rang, angle=angle, quai=boucle, pied=pieds, debut=dist(p0, boucle[0]) + 1,
             libre=[lien + bord[:1]])               # le long de l'anneau mère, on marche au ras de ses places comme sur n'importe quel quai
    v.cy, v.r = c[1], r
    return v


def ruche(r, long, ancres):
    """hexagones voisins. Le premier, étiré vers l'est de `long`, porte l'entrée et une rangée droite contre le passage piéton ;
    les suivants s'accrochent à son côté sud. ancres : [(abscisse, rayon)]"""
    h = r * math.sqrt(3) / 2
    cy = BORD - .4 - h - 4.9
    tr = _tronc(cy + h)

    def sommets(c, q, premier, dernier, etire=0):
        return [(c[0] + q * math.cos(math.radians(a)) + (etire if math.cos(math.radians(a)) > .1 else 0), c[1] + q * math.sin(math.radians(a)), SOL) for a in range(premier, dernier + 1, 60)]
    pts = [(AXE - 1.6, cy + h, SOL), *sommets((AXE, cy), r, 120, 420, long), (AXE + 1.6, cy + h, SOL)]
    L = Ligne(pts)
    t = L.proche(PIETONS, cy + h)[1]
    m = Voie("alvéole 1", pts, tr, unique=True, cotes="d", pied=[(t, [(PIETONS, cy + h + QUAI + .3, SOL), (PIETONS, BORD, SOL)])], debut=1.0)
    V = [tr, m]
    for k, (x, q) in enumerate(ancres):
        g = q * math.sqrt(3) / 2
        c = x, cy - h - 6.2 - g
        boucle = [(x - 1.7, c[1] + g, SOL), *sommets(c, q, 120, 420), (x + 1.7, c[1] + g, SOL)]
        ts0, ts1 = L.proche(x - 1.7, cy - h)[1], L.proche(x + 1.7, cy - h)[1]
        lon = L.bout(ts1 + 1.7, t)
        marche = decaler(lon, [QUAI] * (len(lon) - 1))
        lien = [(x + 3.3, c[1] + g + .2, SOL), (x + 3.3, cy - h - 1.6, SOL)]
        V.append(Voie(f"alvéole {k + 2}", [(x - 1.7, cy - h, SOL), *boucle, (x + 1.7, cy - h, SOL)], m, entre=ts0, sort=ts1, unique=True, cotes="d", rang=k + 1, quai=boucle,
                      pied=[(Ligne(boucle).l - 1.8, lien + marche + m.pied[0][1])], debut=7.4, libre=[lien + marche[:1]]))
    return V


# -------------------------------------------------------------------- configurations
def _grand_mail():
    return peigne([(0, SOL), (-11.2, SOL), (-22.4, SOL)])


def _mail_droit():
    """trois allées face à face du même côté de la rampe : aucune aile isolée, le contour reste un rectangle à chaque niveau"""
    V = peigne([(0, SOL), (-11.2, SOL), (-22.4, SOL)])
    return [v for v in V if "ouest" not in v.nom]


def _epis():
    """une grande boucle à sens unique, places en épi : on y entre et on en sort sans manœuvre"""
    tr = _tronc(0)
    x, yb, xe = AXE - .9, -12.6, 23.6
    pts = [(AXE, 1.6), (x, -.4), (x, yb), (xe, yb), (xe, 0), (AXE, 0)]
    L = Ligne(pts)
    boucle = Voie("boucle", pts, tr, entre=BORD - 1.6, sort=BORD, unique=True, angle=60, debut=4, cotes="gd",
                  pied=[(L.proche(PIETONS, 0)[1], [(PIETONS, QUAI + .3, SOL), (PIETONS, BORD, SOL)])])
    # l'aile ouest s'ouvre plus tard, en miroir
    k = _sortie_nord([(0, SOL), (yb, SOL)], 0)
    aile = Voie("aile ouest", [(AXE, 0), (-20.6, 0)], tr, rang=1, quai=[(-20.6, 0), (E, 0)], pied=[(PIETONS + 20.6, k)])
    return [tr, boucle, aile]


def _quartiers():
    tr = _tronc(-22.4)
    V = [tr]
    for k, (y, x) in enumerate([(0, E), (-5.6, -21.0), (-11.2, E), (-16.8, -21.0), (-22.4, E)]):
        q = [(min(x, AXE), y, SOL), (max(x, PIETONS + 1), y, SOL)]
        V.append(Voie(f"quartier {k + 1}", [(AXE, y), (x, y)], tr, entre=BORD - y, rang=k, quai=q,
                      pied=[((LONGE if k else PIETONS) - q[0][0], _sortie_nord([(0, SOL), (y, SOL)], 1) if k else _sortie_nord([(0, SOL)], 0))]))
    return V


def _cour():
    tr = Voie("tronc", [(AXE, BORD, SOL), (AXE, 4.3, SOL), (AXE, -8.8, CAVE), (AXE, -12.4, CAVE), (AXE, -23.8, CAVE)], double=True, places=False)
    V = [tr]
    for k, y in enumerate((-12.4, -23.8)):
        monte = [(PIETONS, -12.4 + QUAI + .3, CAVE), (PIETONS, -6.4, CAVE), (PIETONS, -6.4, SOL), (PIETONS, BORD, SOL)]
        suite = [(LONGE, y + QUAI + .3, CAVE), (LONGE, -12.4 + QUAI + .3, CAVE)] * bool(k) + monte
        q = dict(parent=tr, entre=tr.ligne.proche(AXE, y)[1], quai=[(W, y, CAVE), (E, y, CAVE)], pied=[((LONGE if k else PIETONS) - W, suite)], rang=k)
        V += [Voie(f"cour {k + 1} est", [(AXE, y, CAVE), (E, y, CAVE)], **q), Voie(f"cour {k + 1} ouest", [(AXE, y, CAVE), (W, y, CAVE)], **q)]
    return V


def _patio():
    """un stade à sens unique autour du patio planté : les places sont dehors, personne ne traverse la voie"""
    r, cy = 7.4, -17.4
    tr = Voie("tronc", [(AXE, BORD, SOL), (AXE, 4.3, SOL), (AXE, -7.0, CAVE), (AXE, cy + r, CAVE)], double=True, places=False)
    suite = [(PIETONS, cy + r + QUAI + .3, CAVE), (PIETONS, -5.6, CAVE), (PIETONS, -5.6, SOL), (PIETONS, BORD, SOL)]
    return ovale(r, AXE - 4.4, 20.0, cy, tr, CAVE, nom="patio", suite=suite)


def _faille():
    tr = Voie("tronc", [(AXE, BORD, SOL), (AXE, 4.3, SOL), (AXE, -8.4, CAVE), (AXE, -10.0, CAVE)], double=True, places=False)
    return rateau([AXE, 9.4, -17.0], ys=-10.0, fond=-32.2, z=CAVE, lift=-6.0, tronc=tr)


def _helice():
    """la tour monte dès que le rez-de-chaussée est plein ; la cour du sud ne sert qu'aux grands parcs"""
    c, r = (-11.0, -.3), 3.5
    tr = _tronc(0, plats=[(0, SOL), (-11.6, SOL)])
    rangs = [(0, SOL), (-11.6, SOL)]
    V = [tr, Voie("rez-de-chaussée", [(AXE, 0), (E, 0)], tr, entre=BORD, quai=[(AXE, 0), (E, 0)], pied=[(PIETONS - AXE, _sortie_nord(rangs, 0))])]
    q = dict(parent=tr, entre=tr.ligne.l, quai=[(W, -11.6, SOL), (E, -11.6, SOL)], pied=[(LONGE - W, _sortie_nord(rangs, 1))], rang=3)
    V += [Voie("cour sud est", [(AXE, -11.6), (E, -11.6)], **q), Voie("cour sud ouest", [(AXE, -11.6), (W, -11.6)], **q)]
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
        pied = [(LONGE - AXE, [(LONGE, y - QUAI, z), *_cabine(-5.8, z, LONGE), (LONGE, QUAI + .3, SOL), (PIETONS, QUAI + .3, SOL), (PIETONS, BORD, SOL)])]
        V.append(Voie(f"étage {k + 1}", [(c[0], c[1] - r, z), (-5.4, c[1] - r, z), (-3.4, y, z), (E, y, z)], h, rang=1 + k, debut=10, quai=[(AXE, y, z), (E, y, z)], pied=pied))
    return V


def _gradins():
    y1, xr = -13.6, -17.4
    rangs = [(0, SOL), (y1, SOL)]
    tr = _tronc(0, plats=rangs)
    V = [tr, Voie("rez-de-chaussée est", [(AXE, 0), (E, 0)], tr, entre=BORD, quai=[(AXE, 0), (E, 0)], pied=[(PIETONS - AXE, _sortie_nord(rangs, 0))])]
    q = dict(parent=tr, entre=tr.ligne.l, quai=[(xr, y1, SOL), (E, y1, SOL)], pied=[(LONGE - xr, _sortie_nord(rangs, 1))], rang=1)
    ouest = Voie("cour ouest", [(AXE, y1), (xr, y1)], **q)
    V += [Voie("cour est", [(AXE, y1), (E, y1)], **q), ouest]
    rampe = Voie("rampe", [(xr, y1, SOL), (xr, y1 + 1.8, SOL), (xr, -1.9, H1), (xr, -.44, H1)], ouest, places=False)
    y = -.44
    pied = [(LONGE - xr, [(LONGE, y - QUAI, H1), *_cabine(-5.8, H1, LONGE), (LONGE, QUAI + .3, SOL), (PIETONS, QUAI + .3, SOL), (PIETONS, BORD, SOL)])]
    V += [rampe, Voie("plateau", [(xr, y, H1), (E, y, H1)], rampe, rang=2, debut=3.4, quai=[(xr, y, H1), (E, y, H1)], pied=pied)]
    return V


def _colisee():
    r, cy, rr, x1 = 7.8, -7.5, 14.8, 20.2
    V = ovale(r, AXE, x1, cy)
    m = V[1]
    p = lambda a, q, z: (AXE + q * math.cos(math.radians(a)), cy + q * math.sin(math.radians(a)), z)
    ramp = Voie("rampe", [p(168, r, SOL), p(168, 12.6, SOL), *arc(AXE, cy, rr, 176, 256, SOL, H1), p(266, 13.4, H1), p(270, 11.5, H1)], m, entre=m.ligne.proche(*p(168, r, SOL)[:2])[1], places=False)
    y = cy + r
    suite = [(PIETONS, y + QUAI + .3, H1), *_cabine(y + QUAI + 1.2, H1, cote=-1), (PIETONS, BORD, SOL)]
    haut = ovale(r, AXE, x1, cy, z=H1, nom="anneau haut", rang=1, sud=True, entree=AXE, parent=ramp, suite=suite, debut=6)[1]
    seuil = p(270, 11.5, H1)
    quai = haut.ligne.p
    v = Voie("anneau haut", [seuil, *quai, seuil], ramp, unique=True, cotes="d", rang=1, debut=6, quai=quai, pied=haut.pied)
    return V + [ramp, v]


def _restanques():
    return peigne([(0, SOL), (-11.8, SOL + 1.1), (-23.6, SOL + 2.2)], incline=(-.16, -.16), est=18.6)


def _amphi():
    """la scène, une allée droite contre l'entrée, puis deux gradins en arc de cercle autour d'elle"""
    cy, R, z = 14.0, (28.0, 39.4), (SOL + 1.0, SOL + 2.0)
    rangs = [(0, SOL)] + [(cy - q, h) for q, h in zip(R, z)]
    tr = _tronc(0, plats=rangs)
    V = [tr]
    q = dict(parent=tr, entre=BORD, quai=[(W, 0), (E, 0)], pied=[(PIETONS - W, _sortie_nord(rangs, 0))])
    V += [Voie("scène est", [(AXE, 0), (E, 0)], **q), Voie("scène ouest", [(AXE, 0), (W, 0)], **q)]
    marche = [(0, SOL)] + [(cy - math.sqrt(q * q - (LONGE - AXE) ** 2), h) for q, h in zip(R, z)]
    for k, (q, h) in enumerate(zip(R, z)):
        a, b = ((26, 38), (18, 28))[k]
        quai = arc(AXE, cy, q, 270 - a, 270 + b, h, pas=3)
        pied = [(q * math.radians(a + math.degrees(math.asin((LONGE - AXE) / q))), _sortie_nord(marche, k + 1))]
        s = dict(parent=tr, entre=tr.ligne.proche(AXE, cy - q)[1], rang=k + 1, quai=quai, pied=pied)
        V += [Voie(f"gradin {k + 1} est", arc(AXE, cy, q, 270, 270 + b, h, pas=3), **s), Voie(f"gradin {k + 1} ouest", arc(AXE, cy, q, 270, 270 - a, h, pas=3), **s)]
    return V


def _espalier():
    ys, est = (-3.0, -14.6, -26.2), 24.0
    zo, ze = (SOL, SOL + 1.3, SOL + 2.6), (SOL + .8, SOL + 2.1, SOL + 3.4)
    tr = _tronc(0, plats=list(zip(ys, zo)))
    V = [tr]
    for k, y in enumerate(ys):
        t = tr.ligne.proche(AXE, y)[1]
        l = [(PIETONS, y + QUAI + .3, ze[k])]
        for j in range(k, 0, -1):
            l += [(PIETONS, ys[j] + 5.3, ze[j]), (PIETONS, ys[j] + 8.2, ze[j - 1])]
        l += [(PIETONS, ys[0] + 5.3, ze[0]), (PIETONS, ys[0] + 7.1, SOL), (PIETONS, BORD, SOL)]
        quai = [(W, y, zo[k]), (AXE + 2.3, y, zo[k]), (2.4, y, ze[k]), (est, y, ze[k])]
        q = dict(parent=tr, entre=t, quai=quai, pied=[(PIETONS - W, l)])
        V.append(Voie(f"palier {2 * k + 1}", [(AXE, y, zo[k]), (AXE + 2.3, y, zo[k]), (2.4, y, ze[k]), (est, y, ze[k])], rang=2 * k, debut=8, **q))
        V.append(Voie(f"palier {2 * k + 2}", [(AXE, y, zo[k]), (W, y, zo[k])], rang=2 * k + 1, **q))
    return V


def _lacets():
    p, h = 11.6, 1.2
    ys, zs = [0, -p, -2 * p], [SOL, SOL + h, SOL + 2 * h]
    tr = _tronc(0)
    x0, x1 = -13.2, 17.4
    virage = lambda x, k, a0, a1: arc(x, ys[k] - p / 2, p / 2, a0, a1, zs[k], zs[k + 1])
    pts = [(AXE, 0, SOL), (x1, 0, SOL), *virage(x1, 0, 90, -90)[1:], (x0, ys[1], zs[1]), *virage(x0, 1, 90, 270)[1:], (x1 + 3, ys[2], zs[2])]
    L = Ligne(pts)
    rangs = list(zip(ys, zs))
    pied = [(PIETONS - AXE, _sortie_nord(rangs, 0))] + [(L.proche(LONGE, ys[k])[1], _sortie_nord(rangs, k)) for k in (1, 2)]
    # le deuxième et le troisième palier ouvrent après le replat de l'ouest
    route = Voie("lacets", pts, tr, pied=pied, relais=x1 - AXE + 1)
    ouest = Voie("replat ouest", [(AXE, 0), (W, 0)], tr, quai=[(W, 0), (E, 0)], pied=[(PIETONS - W, _sortie_nord(rangs, 0))])
    return [tr, route, ouest]


def _paravalanche():
    """quatre corniches, places d'un seul côté : le nez de la voiture est à l'abri, contre la montagne"""
    return peigne([(1.6 - 8.6 * k, SOL + 1.0 * k) for k in range(4)], cotes=("g", "d"), ouest=(W, W, W + 2.05, W + 4.1), est=(E, E, E - 2.05, E - 4.1))


def _piton():
    V = ovale(8.0, AXE - 1, 20.0)
    V.append(satellite(V[1], 6.0, 270, 5.6, z=SOL + 1.2, ecart=8.4, nom="replat sud"))
    return V


def _quais():
    return peigne([(0, SOL), (-16.6, SOL)])


def _jetee():
    return rateau([AXE, 10.6, -18.8], fond=(-26.0, -26.0, -21.9), relais=19)


def _bassin():
    tr = _tronc(0)
    x, xe = AXE - .9, 21.8
    pts = [(AXE, 1.6), (x, -.4), (x, -17.6), (xe, -17.6), (xe, 0), (AXE, 0)]
    k = [(PIETONS, QUAI + .3, SOL), (PIETONS, BORD, SOL)]
    boucle = Voie("tour du bassin", pts, tr, entre=BORD - 1.6, sort=BORD, unique=True, cotes="d", debut=2.4, pied=[(Ligne(pts).proche(PIETONS, 0)[1], k)])
    ouest = Voie("quai ouest", [(AXE, 0), (-20.6, 0)], tr, rang=1, quai=[(-20.6, 0), (E, 0)], pied=[(PIETONS + 20.6, k)])
    return [tr, boucle, ouest]


def _anneau():
    """un module ovale contre l'entrée, puis deux anneaux jumeaux accrochés au sud"""
    V = ovale(6.4, AXE, 20.0)
    return V + [satellite(V[1], 18.0, 270, 5.6, nom="anneau est"), satellite(V[1], AXE, 262, 6.4, rang=2, nom="anneau ouest")]


def _alveoles():
    return ruche(7.0, 24.0, [(AXE + 24.2, 7.0), (AXE - .8, 7.0)])


def _delta():
    tr = _tronc(1.0)
    V = [tr]
    a = math.radians(33)
    for k, y in enumerate((1.0, -12.6)):
        if k:
            tr = Voie("tronc sud", [(AXE, 1.0), (AXE, y)], V[0], double=True, places=False)
            V.insert(1, tr)
        n = 21.5 if k == 0 else 19.5
        remonte = [(LONGE, 2.3, SOL), (PIETONS, 2.3, SOL), (PIETONS, BORD, SOL)]
        for s, nom in ((1, "est"), (-1, "ouest")):
            pts = [(AXE, y), (AXE + s * n * math.cos(a), y - n * math.sin(a))]
            if s > 0:
                x = LONGE if k else PIETONS
                pied = [((x - AXE) / math.cos(a), [(x, y - (x - AXE) * math.tan(a) + 2.1, SOL)] + (remonte if k else [(PIETONS, BORD, SOL)]))]
            else:
                pied = [(1.8, [(AXE + 1.5, y + 1.25, SOL)] + ([(LONGE, y + 1.5, SOL)] + remonte if k else [(PIETONS, y + 1.6, SOL), (PIETONS, BORD, SOL)]))]
            V.append(Voie(f"aile {nom} {k + 1}", pts, tr, rang=k, debut=3, pied=pied))
    return V


def _couronne():
    return ovale(10.4, AXE - 1.6, 20.0, cotes="gd", nom="couronne")


def _bras():
    """une passerelle au fond du sas ; le premier bras revient vers le parc, les autres partent vers le large"""
    hy, xo, xe, nord = -17.4, -17.6, 13.4, 4.6
    tr = _tronc(hy)
    V = [tr]
    for k, (nom, x, y1) in enumerate((("bras nord-est", xe, nord), ("bras central", AXE, -34.0), ("bras sud-est", xe, -34.0), ("bras sud-ouest", xo, -34.0), ("bras nord-ouest", xo, nord))):
        if x != AXE and not any(v.nom == f"passerelle {x}" for v in V):
            V.append(Voie(f"passerelle {x}", [(AXE, hy), (x, hy)], tr, places=False))
        p = tr if x == AXE else next(v for v in V if v.nom == f"passerelle {x}")
        s, h = (1 if PIETONS > x else -1), (1 if y1 > hy else -1)
        if h > 0:                                # ces bras finissent contre la route : on sort par le bout, sans redescendre au sas
            pied = [(y1 - hy - .3, [(x + s * QUAI, nord - .2, SOL), (PIETONS, nord - .2, SOL), (PIETONS, BORD, SOL)])]
        else:
            pied = [(1.7, [(x + s * QUAI, hy - 1.7, SOL), (x + s * QUAI, hy + QUAI + .2, SOL), (PIETONS, hy + QUAI + .2, SOL), (PIETONS, BORD, SOL)])]
        V.append(Voie(nom, [(x, hy), (x, y1)], p, rang=k, debut=3.8, pied=pied))
    return V


def _etoile():
    hy = -7.4
    tr = _tronc(hy)
    V = [tr]
    for k, (a, l) in enumerate(((0, 27.4), (270, 21.5), (318, 24.0), (222, 24.0), (180, 14.5))):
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
        V.append(Voie(f"branche {k + 1}", pts, tr, rang=k, debut=4.5, pied=pied))
    return V


def _verger():
    """rangs en biais, un arbre toutes les huit places"""
    return peigne([(-2.6, SOL), (-14.4, SOL), (-26.2, SOL)], saute=8, incline=(.2, -.2), est=24.2, ouest=-19.0)


def _clairieres():
    V = ovale(7.0, AXE - 1, 20.6)
    return V + [satellite(V[1], 19.0, 268, 5.6, nom="clairière est"), satellite(V[1], AXE - 1, 236, 4.8, rang=2, nom="clairière ouest")]


def _canopee():
    """deux allées droites sous les arbres, qui ondulent ensuite vers l'ouest"""
    def onde(x0, a, y0, y1, droit=19.5):
        L = y0 - y1
        return [(x0, y0, SOL), *((x0 + a * (1 - math.cos(math.pi * q)) / 2, y0 - droit - (L - droit) * q, SOL) for q in (i / 24 for i in range(25)))]
    tr = _tronc(1.9)
    x2 = 12.6
    rue = Voie("rue", [(AXE, 1.9), (x2, 1.9)], tr, places=False)
    V = [tr, rue]
    for k, (x, a) in enumerate(((AXE, -5.2), (x2, -5.2))):
        s = 1 if PIETONS > x else -1
        suite = [(x + s * QUAI, 3.46, SOL), (PIETONS, 3.46, SOL), (PIETONS, BORD, SOL)]
        V.append(Voie(f"allée {k + 1}", onde(x, a, 1.9, -34.0), rue if k else tr, rang=k, debut=3.4, saute=8, pied=[(1.6, suite)]))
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
    "etendu/grand-mail": dict(titre="Grand mail", voies=_grand_mail), "etendu/mail-droit": dict(titre="Mail droit", voies=_mail_droit, court=2, tailles={**TAILLES, "moyen": 43}), "etendu/epis": dict(titre="Boucle en épis", voies=_epis), "etendu/quartiers": dict(titre="Quartiers décalés", voies=_quartiers),
    "souterrain/cour-basse": dict(titre="Cour basse", voies=_cour), "souterrain/patio": dict(titre="Patio rond", voies=_patio), "souterrain/faille": dict(titre="Faille plantée", voies=_faille),
    "etages/helice": dict(titre="Tour hélice", voies=_helice), "etages/gradins": dict(titre="Plateau en gradins", voies=_gradins), "etages/colisee": dict(titre="Double couronne", voies=_colisee),
    "terrasses/restanques": dict(titre="Restanques", voies=_restanques), "terrasses/amphitheatre": dict(titre="Amphithéâtre", voies=_amphi), "terrasses/espalier": dict(titre="Demi-niveaux", voies=_espalier),
    "montagnard/lacets": dict(titre="Lacets", voies=_lacets, plafond=42), "montagnard/paravalanche": dict(titre="Galeries pare-neige", voies=_paravalanche), "montagnard/piton": dict(titre="Tour du piton", voies=_piton),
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


def paliers(rangees, voulu, court=1):
    """places ouvertes aux dix niveaux. Chaque niveau complète une rangée ou en commence une nouvelle avec trois places au moins :
    on suit la courbe voulue en ne s'arrêtant qu'à ces moments-là, de préférence au bout d'une rangée. Un niveau qui n'ajoute
    que `court` places se voit à peine : il coûte cher."""
    def arret(n):                                # coût d'un arrêt après n places ; None si une rangée reste à peine entamée
        r = rangees[n - 1]
        ouvertes, longue = sum(q == r for q in rangees[:n]), sum(q == r for q in rangees)
        return None if ouvertes < min(MINI, longue) else 0 if ouvertes == longue else 3 if longue - ouvertes > 1 else 6
    bons = {n: c for n in range(DEPART, len(rangees) + 1) if (c := arret(n)) is not None}
    fin = min((n for n in bons if n <= voulu + 2), key=lambda n: (abs(n - voulu) + bons[n] / 3, n))
    vises = [DEPART + (fin - DEPART) * (q - COURBE[0]) / (1 - COURBE[0]) for q in COURBE]
    etats = {DEPART: (0, (DEPART,))}
    for k in range(1, 10):
        suivants = {}
        for n, (cout, suite) in etats.items():
            for m in bons:
                if n < m <= fin:
                    c = cout + (m - vises[k]) ** 2 + bons[m] + 9 * (m == n + 1) + 90 * (court > 1 and m - n <= court)
                    if m not in suivants or c < suivants[m][0]:
                        suivants[m] = c, (*suite, m)
        etats = suivants
    return etats[fin][1]


class Niveau:
    """un des dix états d'une configuration"""

    def __init__(self, ref, n, taille="moyen"):
        self.ref, self.n, self.taille = ref, n, taille
        self.famille, self.config = ref.split("/")
        self.voies, P = complet(ref)
        suite = paliers([p.rangee for p in P], min(len(P), CONFIGS[ref].get("tailles", TAILLES)[taille], CONFIGS[ref].get("plafond", 99)), CONFIGS[ref].get("court", 1))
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


def _sources():
    """empreinte des plans, la même sous Windows et Linux"""
    ici = Path(__file__).parent
    textes = [(p.name, p.read_text(encoding="utf-8")) for p in (ici / "catalogue.py", ici / "trace.py", ici.parent / "parking.py")]
    return hashlib.sha256(repr(textes).encode()).hexdigest()[:16]


@functools.lru_cache(maxsize=1)
def table():
    """mesures déjà faites sur ces plans exacts ; les refaire prend plus d'une minute"""
    try:
        t = json.loads(Path(__file__).with_name("mesures.json").read_text(encoding="utf-8"))
        return t["mesures"] if t.get("empreinte") == _sources() else {}
    except (OSError, ValueError, KeyError):
        return {}


def mesures(ref, taille="moyen"):
    """emprise et capacité réelles, lues par le sélecteur"""
    return dict(table().get(f"{ref} {taille}") or mesurer(ref, taille))


def mesurer(ref, taille="moyen"):
    a, b = niveau(ref, 1, taille), niveau(ref, 10, taille)
    w, e, s, n = b.emprise()
    w1, e1, _, _ = a.emprise()
    return dict(largeur=round(e - w, 1), profondeur=round(n - s, 1), depart=round(e1 - w1, 1), places=b.capacite,
                hauteur=round(max(p.z for p in b.places), 2), creux=round(min(p.z for p in b.places), 2))
