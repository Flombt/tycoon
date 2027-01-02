"""Kit restauration : toutes les pièces.
Quatre familles de pivots, toujours au sol :
  centre  : milieu d'une travée 4 x 4            (dalles, planchers, couvertures)
  noeud   : axe d'un poteau                      (poteaux, angles de rive)
  bord    : milieu d'un côté de travée, dehors = -Y (façades, poutres, rives, auvents, enseignes)
  objet   : sous l'objet, à poser sur un sol fini   (mobilier, jardinières)"""
from noyau import *

BORD = {'R_Bord_G': (-DEMI, 0, 0, 0), 'R_Bord_D': (DEMI, 0, 0, 0)}
CENTRE = {'R_Noeud_SO': (-2, -2, 0, 0), 'R_Noeud_SE': (2, -2, 0, 0), 'R_Noeud_NE': (2, 2, 0, 0), 'R_Noeud_NO': (-2, 2, 0, 0)}
TOIT = {k.replace('Noeud', 'Appui'): (x, y, PLAN_TOIT, 0) for k, (x, y, z, c) in CENTRE.items()}
RIVE = {'R_Rive_G': (-DEMI, 0, PLAN_TOIT, 0), 'R_Rive_D': (DEMI, 0, PLAN_TOIT, 0)}

# ================================================================== STRUCTURE
sol = piece('Structure', pivot='centre', raccords=CENTRE, compat='Travée')
@sol
def dalle():
    for i in range(4):
        for j in range(4):
            boite(-2 + i, -1 + i, -2 + j, -1 + j, 0, SOL, 'dalle' if (i + j) % 2 else 'dalle2')
dalle('Dalle_4x4')

@piece('Structure', pivot='noeud', raccords={'R_Noeud': (0, 0, 0, 0), 'R_Tete': (0, 0, PLAN_TOIT, 0)}, compat='Poutre, façades, couvertures')
def poteau():
    a = POTEAU / 2
    boite(-a, a, -a, a, 0, .34, 'metal')
    boite(-a, a, -a, a, .34, 2.82, 'structure')
    boite(-a, a, -a, a, 2.82, PLAN_TOIT, 'metal')
poteau('Poteau')

@piece('Structure', pivot='bord', raccords={**BORD, **RIVE}, compat='Deux poteaux')
def poutre():
    boite(-CLAIR, CLAIR, -.12, .12, SOUS_POUTRE, PLAN_TOIT, 'structure', b=.02)
poutre('Poutre_4')

@piece('Structure', pivot='bord', raccords=BORD, compat='Travée ouverte, sous une poutre')
def contrefiches():
    for s in (-1, 1):
        barre((s * CLAIR, 0, 2.36), (s * 1.30, 0, SOUS_POUTRE), .11, .11, 'structure2')
contrefiches('Contrefiches_4')

@piece('Structure', pivot='noeud', raccords={'R_Noeud': (0, 0, PLAN_TOIT, 0), 'R_Tete': (0, 0, PLAN_TOIT + REHAUSSE, 0)}, compat='Rehausse_4')
def rehausse_poteau():
    a = POTEAU / 2
    boite(-a, a, -a, a, PLAN_TOIT, PLAN_TOIT + .9, 'structure')
    boite(-a, a, -a, a, PLAN_TOIT + .9, PLAN_TOIT + REHAUSSE, 'metal')
rehausse_poteau('Rehausse_Poteau')

@piece('Structure', pivot='bord', raccords={**RIVE, 'R_Haut_G': (-2, 0, 4.4, 0), 'R_Haut_D': (2, 0, 4.4, 0)}, compat='Poutre, puis toute couverture à +1,20 m')
def rehausse():
    z = PLAN_TOIT
    boite(-CLAIR, CLAIR, -.06, .06, z, z + .42, 'mur')
    boite(-CLAIR, CLAIR, -.12, .12, z + .96, z + REHAUSSE, 'structure')
    for i in range(4):
        x0, x1 = -CLAIR + i * CLAIR / 2, -CLAIR + (i + 1) * CLAIR / 2
        boite(x0, x0 + .06, -.06, .06, z + .42, z + .96, 'cadre')
        boite(x1 - .06, x1, -.06, .06, z + .42, z + .96, 'cadre')
        boite(x0 + .06, x1 - .06, -.015, .015, z + .42, z + .96, 'verre')
rehausse('Rehausse_4')

# ================================================================== FACADES
def planches_h(x0, x1, z0, z1, n, c=('mur', 'mur2'), y=-.09):
    h = (z1 - z0) / n
    for i in range(n):
        boite(x0, x1, y if i % 2 else y + .02, -.03, z0 + i * h, z0 + (i + 1) * h, c[i % 2])
def planches_v(x0, x1, z0, z1, n, c=('mur', 'mur2'), y=-.09):
    l = (x1 - x0) / n
    for i in range(n):
        boite(x0 + i * l, x0 + (i + 1) * l, y if i % 2 else y + .02, -.03, z0, z1, c[i % 2])
def fenetre(x0, x1, z0, z1, nx, nz, c='cadre', e=.07):
    """Cadre et petits bois à fleur, verre au milieu."""
    boite(x0, x1, -.08, .06, z0, z0 + e, c); boite(x0, x1, -.08, .06, z1 - e, z1, c)
    boite(x0, x0 + e, -.08, .06, z0 + e, z1 - e, c); boite(x1 - e, x1, -.08, .06, z0 + e, z1 - e, c)
    X = [x0 + e + (x1 - x0 - 2 * e) * i / nx for i in range(nx + 1)]
    Z = [z0 + e + (z1 - z0 - 2 * e) * i / nz for i in range(nz + 1)]
    for x in X[1:-1]:
        boite(x - .025, x + .025, -.06, .04, z0 + e, z1 - e, c)
    boite(X[0], X[-1], -.012, .012, Z[0], Z[-1], 'verre')
    for z in Z[1:-1]:
        for a, b in zip(X, X[1:]):
            boite(a + (.025 if a != X[0] else 0), b - (.025 if b != X[-1] else 0), -.05, .03, z - .02, z + .02, c)

def mur(style, x0, x1, z0=SOL, z1=SOUS_POUTRE, socle=True):
    """Portion de paroi pleine. Le dos reste lisse pour l'intérieur."""
    boite(x0, x1, -.03, .06, z0, z1, 'mur3')
    zs = z0
    if socle and z0 <= SOL:
        zs = z0 + (.42 if style == 'Refuge' else .22)
        boite(x0, x1, -.12, -.03, z0, zs, 'socle')
    if style == 'Refuge':
        planches_h(x0, x1, zs, z1, max(1, round((z1 - zs) / .27)))
    else:
        planches_v(x0, x1, zs, z1, max(1, round((x1 - x0) / .235)))

facade = piece('Facades', pivot='bord', raccords={**BORD, 'R_Haut_G': (-2, 0, SOUS_POUTRE, 0), 'R_Haut_D': (2, 0, SOUS_POUTRE, 0)}, compat='Tout côté de travée')
@facade
def pleine(st):
    mur(st, -CLAIR, CLAIR)
    if st == 'Refuge':
        for s in (-1, 1):
            barre((s * 1.80, -.105, .55), (s * .10, -.105, 2.88), .03, .12, 'structure2')
    else:
        boite(-CLAIR, CLAIR, -.10, -.09, 2.10, 2.40, 'metal2')
@facade
def porte_service(st):
    """Porte décalée d'un côté : l'autre moitié du mur reste libre pour un plan de travail."""
    c = -1.10
    mur(st, -CLAIR, c - .48); mur(st, c + .48, CLAIR); mur(st, c - .48, c + .48, 2.16)
    boite(c - .48, c - .40, -.10, .06, SOL, 2.16, 'cadre'); boite(c + .40, c + .48, -.10, .06, SOL, 2.16, 'cadre'); boite(c - .40, c + .40, -.10, .06, 2.08, 2.16, 'cadre')
    boite(c - .40, c + .40, -.05, .02, SOL, 2.08, 'metal')
    boite(c + .27, c + .32, -.09, -.05, 1.0, 1.14, 'motif')
@facade
def vitree(st):
    if st == 'Refuge':
        mur(st, -CLAIR, CLAIR, SOL, .84); mur(st, -CLAIR, CLAIR, 2.62, SOUS_POUTRE)
        for i in range(2):
            fenetre(-CLAIR + i * CLAIR, -CLAIR + (i + 1) * CLAIR, .84, 2.62, 3, 2)
        boite(-CLAIR, CLAIR, -.16, -.08, .80, .88, 'structure2')
    else:
        boite(-CLAIR, CLAIR, -.08, .06, SOL, .14, 'metal'); boite(-CLAIR, CLAIR, -.08, .06, 2.66, SOUS_POUTRE, 'metal2')
        for i in range(4):
            fenetre(-CLAIR + i * CLAIR / 2, -CLAIR + (i + 1) * CLAIR / 2, .14, 2.66, 1, 1, e=.055)
@facade
def entree(st):
    if st == 'Refuge':     # passage libre de 1,60 m, vantaux ouverts contre la façade
        for s in (-1, 1):
            a, b = sorted((s * .92, s * CLAIR))
            mur(st, a, b, SOL, 1.0); fenetre(a, b, 1.0, 2.3, 2, 2); mur(st, a, b, 2.3)
            a, b = sorted((s * .80, s * .92))
            boite(a, b, -.14, .06, SOL, 2.48, 'structure2')
            a, b = sorted((s * .95, s * 1.70))
            boite(a, b, -.19, -.14, SOL + .04, 2.22, 'accent')
            boite(a + .1, b - .1, -.20, -.19, 1.25, 2.05, 'cadre'); boite(a + .1, b - .1, -.20, -.19, .28, 1.05, 'accent2')
        mur(st, -.92, .92, 2.48); boite(-.80, .80, -.14, .06, 2.32, 2.48, 'structure2')
    else:                  # grande arche ouverte de 2,40 m
        for s in (-1, 1):
            a, b = sorted((s * 1.32, s * CLAIR))
            mur(st, a, b)
            a, b = sorted((s * 1.20, s * 1.32))
            boite(a, b, -.14, .06, SOL, 2.10, 'accent')
        arc = [(1.20 * math.cos(math.pi * i / 10), 2.10 + .56 * math.sin(math.pi * i / 10)) for i in range(11)]
        ext = [(1.32 * math.cos(math.pi * i / 10), 2.10 + .70 * math.sin(math.pi * i / 10)) for i in range(11)]
        for i in range(10):
            extrude([arc[i], ext[i], ext[i + 1], arc[i + 1]], 'y', -.14, .06, 'accent')
            (xa, za), (xb, zb) = ext[i], ext[i + 1]
            extrude([(xa, za), (xa, SOUS_POUTRE), (xb, SOUS_POUTRE), (xb, zb)], 'y', -.07, .06, 'mur2' if i % 2 else 'mur')
@facade
def baie(st):
    """Ouverture de 3 m qui reçoit deux modules de comptoir de 1,50 m."""
    h = 2.30 if st == 'Refuge' else 2.46
    for s in (-1, 1):
        a, b = sorted((s * 1.58, s * CLAIR)); mur(st, a, b)
        a, b = sorted((s * 1.50, s * 1.58)); boite(a, b, -.12, .08, SOL, h, 'cadre' if st == 'Refuge' else 'accent')
    mur(st, -1.58, 1.58, h + .09); boite(-1.58, 1.58, -.12, .08, h, h + .09, 'cadre' if st == 'Refuge' else 'accent')
@facade
def muret():
    """Façade ouverte : allège de 0,90 m et tablette."""
    boite(-CLAIR, CLAIR, -.03, .06, SOL, .86, 'mur3')
    boite(-CLAIR, CLAIR, -.12, -.03, SOL, .20, 'socle')
    planches_v(-CLAIR, CLAIR, .20, .86, 16)
    boite(-CLAIR, CLAIR, -.14, .11, .86, .93, 'accent')
BAIE = {'R_Comptoir_G': (-.75, 0, SOL, 180), 'R_Comptoir_D': (.75, 0, SOL, 180), 'R_Auvent': (0, 0, 2.62, 180), 'R_Enseigne': (0, 0, 2.80, 180)}
for st in HABILLAGES:
    R = {**BORD, 'R_Haut_G': (-2, 0, SOUS_POUTRE, 0), 'R_Haut_D': (2, 0, SOUS_POUTRE, 0)}
    pleine(f'Facade_Pleine_{st}_4', st, habillage=st)
    vitree(f'Facade_Vitree_{st}_4', st, habillage=st)
    entree(f'Facade_Entree_{st}_4', st, habillage=st, raccords={**R, 'R_Passage': (0, 0, SOL, 0), 'R_Auvent': (0, 0, 2.62, 180)})
    baie(f'Facade_Baie_{st}_4', st, habillage=st, raccords={**R, **BAIE}, compat='Tout côté de travée, deux modules de comptoir')
    porte_service(f'Facade_Porte_Service_{st}_4', st, habillage=st)
muret('Facade_Muret_Aqua_4', habillage='Aqua')

# ================================================================== TOITURES
# Une famille = un profil unique. Couverture, rive d'égout, pignon et angle sont découpés dans ce profil,
# donc ils se raccordent au millimètre quel que soit le nombre de travées.
class Profil:
    pass
P2 = Profil()       # deux pans, ardoise
P2.nom, P2.pente, P2.egout, P2.rive = '2P', .80, .40, .30
P2.dessous = lambda t: PLAN_TOIT + .10 + P2.pente * (DEMI - abs(t))
PT = Profil()       # toile cintrée
PT.nom, PT.egout, PT.rive, PT.fleche = 'Toile', .30, .16, .75
PT.dessous = lambda t: PLAN_TOIT + .10 + (PT.fleche * (1 - (t / 2) ** 2) if abs(t) <= 2 else -PT.fleche * (abs(t) - 2))

def section(p, t0, t1):
    """Section (t, z) de la couverture entre deux abscisses du profil, t croissant. Renvoie (points, arêtes du dessus)."""
    u = p.dessous
    if p is P2:
        rangs = round((t1 - t0) / .40)
        bas = [(t0, u(t0)), (t1, u(t1))]
        haut = []
        for i in range(rangs, 0, -1):
            a, b = t0 + (i - 1) * .40, t0 + i * .40
            ea, eb = (.20, .15) if t1 <= 0 else (.15, .20)    # le bas de chaque rang d'ardoises déborde
            haut += [(b, u(b) + eb), (a, u(a) + ea)]
        P = bas + haut
        return P, {2 + 2 * i: i for i in range(rangs)}
    n = max(1, round((t1 - t0) / .5))
    X = [t0 + (t1 - t0) * i / n for i in range(n + 1)]
    P = [(x, u(x)) for x in X] + [(x, u(x) + .06) for x in reversed(X)]
    return P, {n + 1 + i: i for i in range(n)}

def nappe(p, axe, a0, a1, t0, t1, graine=0, decale=0, flip=1):
    """Morceau de couverture. axe : direction du faîtage dans le repère de la pièce. decale recentre le profil."""
    P, dessus = section(p, t0, t1)
    P = [((t + decale) * flip, z) for t, z in P]
    if p is P2:
        cellules = max(1, round(abs(a1 - a0) / .5))
        def teinte(i, k):
            if i in dessus:
                return ('toit', 'toit2', 'toit', 'toit3', 'toit2', 'toit')[(k * 5 + dessus[i] * 3 + graine + (k * dessus[i]) % 4) % 6]
        extrude(P, axe, a0, a1, 'toit2', cellules, teinte)
    else:
        X = rayures(a0, a1)
        extrude(P, axe, a0, a1, 'toile', X, lambda i, k: teinte_rayure((X[k] + X[k + 1]) / 2))

def rayures(a0, a1):
    """Rayures de 0,50 m centrées sur le milieu de la pièce : le motif reste le même après un demi-tour,
    et chaque bout de travée porte une demi-rayure qui se complète avec la voisine."""
    return [a0] + [-9.75 + .5 * i for i in range(40) if a0 + 1e-6 < -9.75 + .5 * i < a1 - 1e-6] + [a1]
def teinte_rayure(x):
    return 'accent' if round(x / .5) % 2 else 'toile'

def sabliere(p, dehors):
    """Cale entre poutre et couverture, partagée à parts égales entre la travée et la rive."""
    a, b = (-.12, 0) if dehors else (0, .12)
    u = p.dessous
    extrude([(a, PLAN_TOIT), (b, PLAN_TOIT), (b, u(-2 + b)), (a, u(-2 + a))], 'x', -2, 2, 'structure2')

def faitage(axe, a0, a1):
    z = P2.dessous(0)
    extrude([(-.22, z - .02), (-.22, z + .06), (0, z + .30), (.22, z + .06), (.22, z - .02), (0, z + .14)], axe, a0, a1, 'faitage')

couverture = piece('Toitures', pivot='centre', raccords=TOIT, compat='Plan de toiture de toute travée')
@couverture
def toit_2p():
    nappe(P2, 'x', -2, 2, -2, 0); nappe(P2, 'x', -2, 2, 0, 2, 2)
    faitage('x', -2, 2)
    sablieres(P2)
def sablieres(p):
    u = p.dessous
    for s in (-1, 1):
        extrude([(s * 2, PLAN_TOIT), (s * 1.88, PLAN_TOIT), (s * 1.88, u(1.88)), (s * 2, u(2))], 'x', -2, 2, 'structure2')
toit_2p('Toit_2P_4x4', raccords={**TOIT, 'R_Cheminee': (-1, 1, P2.dessous(1) + .18, 0)}, compat='Rives, pignon, angles, chéneau et solin 2P, cheminée')

@couverture
def verriere():
    u = P2.dessous
    for s in (-1, 1):
        extrude([(s * 2, u(2)), (0, u(0)), (0, u(0) + .05), (s * 2, u(2) + .05)], 'x', -2, 2, 'verre')
        for i in range(4):
            x = -1.5 + i
            extrude([(s * 2, u(2) + .05), (0, u(0) + .05), (0, u(0) + .13), (s * 2, u(2) + .13)], 'x', x - .04, x + .04, 'cadre')
        for t in (.70, 1.35, 1.96):
            extrude([(s * (t - .04), u(t - .04) + .045), (s * (t + .04), u(t + .04) + .045), (s * (t + .04), u(t + .04) + .115), (s * (t - .04), u(t - .04) + .115)], 'x', -2, 2, 'cadre')
    faitage('x', -2, 2)
    sablieres(P2)
verriere('Verriere_4x4', compat='Rives, pignon, angles, chéneau et solin 2P')

@couverture
def couverture_legere():
    nappe(PT, 'x', -2, 2, -2, 2)
    X = [-2 + .5 * i for i in range(9)]
    for x in (-1, 1):
        for a, b in zip(X, X[1:]):
            extrude([(a, PT.dessous(a) - .07), (b, PT.dessous(b) - .07), (b, PT.dessous(b)), (a, PT.dessous(a))], 'x', x - .03, x + .03, 'metal')
    sablieres(PT)
couverture_legere('Couverture_Legere_4x4', compat='Rives, pignon, angles, chéneau et solin Toile')

@couverture
def pergola():
    """Tout tient dans le plan de toiture : aucune rive à ajouter, aucune gêne pour le pignon voisin."""
    for x in (-1.5, -.5, .5, 1.5):
        boite(x - .05, x + .05, -CLAIR, CLAIR, 3.04, PLAN_TOIT, 'structure2')
    for j in range(8):
        y = -1.75 + .5 * j
        boite(-1.86, 1.86, y - .06, y + .06, PLAN_TOIT, PLAN_TOIT + .045, 'plancher3')
pergola('Pergola_4x4', compat='Autonome, reçoit Velum_4x4')

@couverture
def velum():
    for i in range(8):
        boite(-1.84 + i * .46, -1.84 + (i + 1) * .46, -1.84, 1.84, 3.00, 3.02, 'accent' if i % 2 else 'toile')
velum('Velum_4x4', compat='Sous Pergola_4x4')

@piece('Toitures', habillage='Refuge', pivot='objet', raccords={'R_Cheminee': (0, 0, 0, 0)}, compat='Raccord R_Cheminee de Toit_2P_4x4')
def cheminee():
    """Conduit métal, à poser à 1 m du faîtage. Le pied traverse le pan, la bavette cache le percement."""
    u = P2.pente
    extrude([(-.26, -.26 * -u - .03), (.26, .26 * -u - .03), (.26, .26 * -u + .07), (-.26, -.26 * -u + .07)], 'x', -.26, .26, 'metal2')
    tournage(0, 0, [(-.12, .13), (1.05, .13)], 'metal2', 8)
    tournage(0, 0, [(1.05, .16), (1.12, .16)], 'metal', 8)
    tournage(0, 0, [(1.12, .05), (1.24, .05)], 'metal', 6)
    tournage(0, 0, [(1.24, .24), (1.28, .24), (1.40, 0)], 'metal', 8)
cheminee('Cheminee_Refuge')

rive = piece('Toitures', pivot='bord', raccords=RIVE)
@rive
def rive_egout(p):
    """Prolonge le pan au-delà de la façade. Local : t = y - 2."""
    nappe(p, 'x', -2, 2, -2 - p.egout, -2, 4, decale=2)
    sabliere(p, True)
    u = p.dessous(2 + p.egout)
    if p is P2:
        boite(-2, 2, -.44, -.40, u - .10, u + .19, 'structure2')
        boite(-2, 2, -.54, -.44, u - .02, u + .08, 'metal')
    else:
        lambrequin(-2, 2, -p.egout - .03, -p.egout, u + .06)
def lambrequin(x0, x1, y0, y1, z):
    X = rayures(x0, x1)
    for a, b in zip(X, X[1:]):
        c = round((a + b) / 2 / .5) * .5        # centre du feston, parfois sur le bout de la pièce
        if abs(b - c) <= .24 and abs(a - c) <= .2:        # bout droit d'une pièce d'angle
            extrude([(b, z), (a, z), (a, z - .25), (b, z - .25)], 'y', y0, y1, teinte_rayure(c)); continue
        bas = [(a, -.16 if abs(a - c) > .2 else -.25)] + [(q, -.25) for q in (c - .125, c + .125) if a < q < b] + [(b, -.16 if abs(b - c) > .24 else -.25)]
        extrude([(b, z), (a, z)] + [(q, z + h) for q, h in bas], 'y', y0, y1, teinte_rayure(c))
rive_egout('Rive_Egout_2P_4', P2, compat='Toit_2P, Verriere')
rive_egout('Rive_Egout_Toile_4', PT, compat='Couverture_Legere')

def planche_rive(p, x0, x1, y0, y1, c, h=.22):
    """Planche de rive qui suit le profil, entre deux abscisses."""
    if p is P2:
        S = [x0, 0, x1] if x0 < 0 < x1 else [x0, x1]
    else:
        n = max(1, round((x1 - x0) / .5)); S = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
    hz = .22 if p is P2 else .09
    for a, b in zip(S, S[1:]):
        extrude([(a, p.dessous(a) + hz - h), (b, p.dessous(b) + hz - h), (b, p.dessous(b) + hz), (a, p.dessous(a) + hz)], 'y', y0, y1, c)

@rive
def pignon(p):
    """Ferme le bout du toit : remplissage, débord de rive et planche. Local : t = x."""
    v = p.rive
    if p is P2:
        nappe(p, 'y', -v, 0, -2, 0, 1); nappe(p, 'y', -v, 0, 0, 2, 3)
        faitage('y', -v - .06, 0)
        S = [-2, -1.5, -1, -.5, 0, .5, 1, 1.5, 2]
        for i, (a, b) in enumerate(zip(S, S[1:])):
            extrude([(a, PLAN_TOIT), (b, PLAN_TOIT), (b, p.dessous(b)), (a, p.dessous(a))], 'y', -.06 if i % 2 else -.04, 0, 'mur' if i % 2 else 'mur2')
        boite(-.07, .07, -.13, -.06, PLAN_TOIT, p.dessous(.07), 'structure2')
        boite(-2, 2, -.13, -.06, PLAN_TOIT, PLAN_TOIT + .10, 'structure2')
        planche_rive(p, -2, 2, -v - .04, -v, 'accent')
    else:
        nappe(p, 'y', -v, 0, -2, 2)
        S = [-2 + .5 * i for i in range(9)]
        for i, (a, b) in enumerate(zip(S, S[1:])):
            extrude([(a, PLAN_TOIT), (b, PLAN_TOIT), (b, p.dessous(b)), (a, p.dessous(a))], 'y', -.05, 0, 'mur2' if i % 2 else 'mur3')
        planche_rive(p, -2, 2, -v - .04, -v, 'accent', .10)
pignon('Pignon_2P_4', P2, compat='Toit_2P, Verriere, bout de faîtage')
pignon('Pignon_Toile_4', PT, compat='Couverture_Legere, bout de cintre')

angle = piece('Toitures', pivot='noeud', raccords={'R_Noeud': (0, 0, PLAN_TOIT, 0)})
@angle
def angle_rive(p, s):
    """Comble le coin entre rive d'égout (vers -Y) et pignon (vers X, côté s)."""
    v, e = p.rive, p.egout
    x0, x1 = sorted((0, s * v))
    nappe(p, 'x', x0, x1, -2 - e, -2, 1, decale=2)
    u = p.dessous(2 + e)
    # planche de rive dans le plan du pignon
    hz, h = (.22, .22) if p is P2 else (.09, .10)
    a, b = sorted((s * v, s * (v + .04)))
    extrude([(-e, u + hz - h), (0, p.dessous(2) + hz - h), (0, p.dessous(2) + hz), (-e, u + hz)], 'x', a, b, 'accent')
    a, b = sorted((0, s * (v + .04)))
    if p is P2:
        boite(a, b, -.44, -.40, u - .10, u + .19, 'structure2')
        boite(a, b, -.54, -.44, u - .02, u + .08, 'metal')
    else:
        lambrequin(a, b, -e - .03, -e, u + .06)
for s, n in ((-1, 'G'), (1, 'D')):
    angle_rive(f'Angle_Rive_2P_{n}', P2, s, compat='Rive_Egout_2P + Pignon_2P')
    angle_rive(f'Angle_Rive_Toile_{n}', PT, s, compat='Rive_Egout_Toile + Pignon_Toile')

@rive
def cheneau(p, mur_):
    """Fond de noue entre deux toits parallèles, ou entre un toit et une rehausse."""
    z0, z1, l = (3.44, 3.66, .30) if p is P2 else (3.32, 3.50, .27)
    if mur_:
        boite(-2, 2, -l, -.05, z0, z1, 'metal'); boite(-2, 2, -.15, -.05, z1, z1 + .16, 'metal')
    else:
        boite(-2, 2, -l, l, z0, z1, 'metal')
        for s in (-1, 1):     # joints debout, repère visuel de l'écoulement
            boite(-2, 2, s * .07 - .015, s * .07 + .015, z1, z1 + .025, 'metal2')
cheneau('Cheneau_2P_4', P2, False, compat='Deux toits 2P côte à côte')
cheneau('Cheneau_Toile_4', PT, False, compat='Deux couvertures légères côte à côte')
@angle
def cheneau_fin(p):
    """Prolonge le chéneau sous le débord du pignon (vers +X) et le ferme. Demi-tour pour l'autre bout."""
    z0, z1, l = (3.44, 3.66, .30) if p is P2 else (3.32, 3.50, .27)
    b = p.rive + .06
    boite(0, b, -l, l, z0, z1, 'metal')
    for s in (-1, 1):
        boite(0, b, s * .07 - .015, s * .07 + .015, z1, z1 + .025, 'metal2')
    boite(b, b + .03, -l + .04, l - .04, z0 - .02, z1 + .05, 'metal')
cheneau_fin('Cheneau_Fin_2P', P2, compat='Bout de Cheneau_2P_4')
cheneau_fin('Cheneau_Fin_Toile', PT, compat='Bout de Cheneau_Toile_4')
cheneau('Solin_2P_4', P2, True, compat='Toit 2P contre Rehausse_4')
cheneau('Solin_Toile_4', PT, True, compat='Couverture légère contre Rehausse_4')

auvent_ = piece('Toitures', pivot='bord', raccords={'R_Auvent': (0, 0, 2.62, 180)}, compat='Raccord R_Auvent des façades')
@auvent_
def auvent_toile():
    y0, y1, za, zb = -.12, -1.12, 2.62, 2.30
    for i in range(8):
        a = -1.80 + i * .45
        extrude([(y0, za), (y1, zb), (y1, zb + .04), (y0, za + .04)], 'x', a, a + .45, 'accent' if i % 2 else 'toile')
        extrude([(a, zb + .04), (a, zb - .10), (a + .11, zb - .17), (a + .34, zb - .17), (a + .45, zb - .10), (a + .45, zb + .04)], 'y', y1 - .03, y1, 'accent' if i % 2 else 'toile')
    for x in (-1.70, 1.70):
        barre((x, y0, 2.40), (x, y1 + .06, zb - .03), .035, .035, 'metal')
    boite(-1.80, 1.80, -.15, -.09, za + .02, za + .10, 'metal')
auvent_toile('Auvent_Toile_4')
@auvent_
def auvent_bois():
    y0, y1, za, zb = -.12, -1.02, 2.64, 2.30
    for i in range(6):
        a = -1.20 + i * .40
        extrude([(y0, za), (y1, zb), (y1, zb + .10), (y0, za + .10)], 'x', a, a + .40, ('toit', 'toit2', 'toit3')[i % 3])
    boite(-1.24, 1.24, y1 - .04, y1, zb - .05, zb + .12, 'accent')
    for x in (-.86, .86):
        barre((x, y0 - .06, 2.02), (x, y1 + .22, zb + .02), .08, .08, 'structure2')
        boite(x - .04, x + .04, y0 - .10, y0 - .02, 1.95, za - .04, 'structure2')
auvent_bois('Auvent_Bois_4', compat='Raccord R_Auvent de Facade_Entree_Refuge')

# ================================================================== TERRASSE
@piece('Terrasse', pivot='centre', raccords=CENTRE, compat='Travée ou cour de 4 m')
def plancher():
    for i in range(16):
        boite(-2, 2, -2 + i * .25, -2 + (i + 1) * .25, 0, SOL, 'plancher2', dessus=('plancher', 'plancher3', 'plancher', 'plancher2')[(i * 3) % 4])
plancher('Plancher_4x4')

@piece('Terrasse', pivot='centre', raccords={'R_Bord_S': (0, -1, 0, 0), 'R_Bord_N': (0, 1, 0, 0), 'R_Bord_O': (-1, 0, 0, 0), 'R_Bord_E': (1, 0, 0, 0)}, compat='Demi-trame de 2 m')
def chemin():
    for i in range(2):
        for j in range(2):
            boite(-1 + i, i, -1 + j, j, 0, CHEMIN, 'chemin' if (i + j) % 2 else 'chemin2')
chemin('Chemin_2x2')

def lisses(x0, x1):
    boite(x0, x1, -.045, .045, .92, .98, 'structure2')
    boite(x0, x1, -.02, .02, .22, .28, 'structure')
    n = max(2, round((x1 - x0) / .24))
    for i in range(n):
        x = x0 + (x1 - x0) * (i + .5) / n
        boite(x - .025, x + .025, -.018, .018, .28, .92, 'cadre')
def montant(x):
    boite(x - .045, x + .045, -.045, .045, 0, 1.02, 'structure'); boite(x - .06, x + .06, -.06, .06, 1.02, 1.07, 'metal')
@piece('Terrasse', pivot='bord', raccords={'R_Bord_G': (-1, 0, 0, 0), 'R_Bord_D': (1, 0, 0, 0)}, compat='Bord de plancher, finir par Garde_Corps_Fin')
def garde_corps():
    montant(-1); lisses(-.955, .955)
garde_corps('Garde_Corps_2')
@piece('Terrasse', pivot='noeud', raccords={'R_Noeud': (0, 0, 0, 0)}, compat='Fin de Garde_Corps_2')
def garde_corps_fin():
    montant(0)
garde_corps_fin('Garde_Corps_Fin')
@piece('Terrasse', pivot='bord', raccords=BORD, compat='Tout côté de travée')
def garde_corps_travee(demi):
    if demi:
        montant(.05); lisses(.095, CLAIR)
    else:
        montant(0); lisses(-CLAIR, -.045); lisses(.045, CLAIR)
garde_corps_travee('Garde_Corps_Travee_4', False)
garde_corps_travee('Garde_Corps_Passage_4', True, raccords={**BORD, 'R_Passage': (-1, 0, SOL, 0)})

@piece('Terrasse', pivot='objet', raccords={'R_Pose': (0, 0, 0, 0)}, compat='Partout hors des passages')
def jardiniere():
    boite(-.5, .5, -.17, .17, 0, .40, 'bac', b=.02)
    boite(-.45, .45, -.12, .12, .40, .42, 'terre')
    for x, r, c in ((-.30, .19, 'feuille'), (.02, .22, 'feuille2'), (.32, .18, 'feuille')):
        buisson(x, 0, .38, r, c)
    for x, y, z in ((-.36, -.11, .62), (-.12, -.13, .58), (.10, -.12, .70), (.26, -.12, .60), (.40, -.06, .62), (-.02, .10, .72)):
        tournage(x, y, [(z, .045), (z + .06, .06), (z + .10, 0)], 'fleur', 5)
jardiniere('Jardiniere_1')

@piece('Terrasse', pivot='objet', raccords={'R_Pose': (0, 0, 0, 0)}, compat='Au centre de Table_Carree')
def parasol():
    tournage(0, 0, [(0, .20), (.05, .20), (.09, .06)], 'metal', 8)
    tournage(0, 0, [(.08, .025), (2.56, .025)], 'cadre', 6)
    dessus = lambda k, j: 'accent' if j % 2 else 'toile'
    tournage(0, 0, [(2.10, .93), (2.18, .95), (2.40, .52), (2.58, .05), (2.66, 0)], 'toile', 8, dessus, .5)
parasol('Parasol')

# ================================================================== SERVICE ET MOBILIER
def corps_comptoir(x0, x1, y0, y1, faces):
    """faces : côtés habillés de planches, parmi 'S' et 'E'."""
    boite(x0, x1, y0 + .04, y1 - .02, 0, .08, 'socle')
    boite(x0, x1 - (.03 if 'E' in faces else 0), y0 + .03, y1, .08, .96, 'mur3')
@piece('Service', pivot='objet', raccords={'R_Suite_G': (-.75, 0, 0, 0), 'R_Suite_D': (.75, 0, 0, 0), 'R_Client': (0, -.95, 0, 0), 'R_Service': (0, .75, 0, 180), 'R_Plan': (0, 0, 1.02, 180)}, compat='Facade_Baie, autres modules de comptoir')
def comptoir():
    corps_comptoir(-.75, .75, -.35, .35, 'S')
    for i in range(6):
        boite(-.75 + i * .25, -.50 + i * .25, -.35 if i % 2 else -.34, -.32, .08, .96, 'accent' if i % 2 else 'mur')
    boite(-.75, .75, -.40, .40, .96, 1.02, 'plan')
comptoir('Comptoir_Droit_1m5')
@piece('Service', pivot='objet', raccords={'R_Suite_G': (-.40, 0, 0, 0), 'R_Suite_N': (0, .40, 0, 0), 'R_Plan': (0, 0, 1.02, 180)}, compat='Bout de Comptoir_Droit ou de Presentoir')
def comptoir_angle():
    boite(-.40, .31, -.31, .40, 0, .08, 'socle')
    boite(-.40, .32, -.32, .40, .08, .96, 'mur3')
    for i in range(3):
        a, b = -.40 + i * .25, min(.35, -.40 + (i + 1) * .25)
        boite(a, b, -.35 if i % 2 else -.34, -.32, .08, .96, 'mur' if i % 2 else 'accent')
        a, b = max(-.32, -.35 + i * .25), min(.40, -.35 + (i + 1) * .25)
        boite(.32, .35 if i % 2 else .34, a, b, .08, .96, 'mur' if i % 2 else 'accent')
    boite(-.40, .40, -.40, .40, .96, 1.02, 'plan')
comptoir_angle('Comptoir_Angle')
@piece('Service', pivot='objet', raccords={'R_Suite_G': (-.75, 0, 0, 0), 'R_Suite_D': (.75, 0, 0, 0)}, compat='Même encombrement que Comptoir_Droit_1m5')
def presentoir():
    boite(-.75, .75, -.31, .33, 0, .08, 'socle'); boite(-.75, .75, -.35, .35, .08, .52, 'mur')
    boite(-.75, .75, -.36, -.35, .20, .40, 'accent')
    boite(-.75, .75, .31, .35, .52, 1.22, 'metal2')
    for x in (-.75, .71):
        boite(x, x + .04, -.35, .31, .52, 1.22, 'cadre')
    boite(-.75, .75, -.38, .38, 1.22, 1.28, 'plan')
    boite(-.71, .71, -.10, .31, .84, .87, 'cadre')
    boite(-.71, .71, -.335, -.315, .52, 1.22, 'verre')
    for i in range(5):
        x = -.56 + i * .28
        c = ('denree', 'denree2', 'denree3', 'denree', 'denree2')[i]
        boite(x - .10, x + .10, -.24, .02, .52, .64, c, dessus='denree3' if i % 2 else 'toile')
        tournage(x, .12, [(.87, .08), (.97, .09), (1.05, 0)], ('denree3', 'denree', 'denree2')[i % 3], 6)
presentoir('Presentoir_1m5')
@piece('Service', pivot='objet', raccords={'R_Pose': (0, 0, 0, 0)}, compat='Raccord R_Plan des comptoirs')
def caisse():
    boite(-.17, .17, -.10, .18, 0, .10, 'metal')
    extrude([(-.04, .10), (.16, .10), (.16, .36), (.08, .36)], 'x', -.15, .15, 'metal')
    extrude([(.03, .15), (.12, .34), (.135, .33), (.045, .14)], 'x', -.12, .12, 'motif2')
caisse('Caisse')

@piece('Service', pivot='bord', raccords={'R_Enseigne': (0, 0, 2.80, 180), 'R_Panneau': (0, -.60, 3.08, 180)}, compat='Raccord R_Enseigne, à +1,20 m sur une rehausse')
def enseigne_support():
    for x in (-.80, .80):
        boite(x - .03, x + .03, -.60, -.06, 2.77, 2.83, 'metal')
        boite(x - .03, x + .03, -.60, -.56, 2.83, 3.34, 'metal')
enseigne_support('Enseigne_Support')
@piece('Service', pivot='objet', raccords={'R_Panneau': (0, 0, 0, 180), 'R_Motif': (0, -.08, 0, 180)}, compat='Raccord R_Panneau')
def enseigne_panneau(forme):
    if forme == 'Refuge':
        P = [(-1.1, -.27), (1.1, -.27), (1.1, .22), (.45, .22), (0, .44), (-.45, .22), (-1.1, .22)]
    else:
        P = [(-1.05, -.22), (-.92, -.32), (.92, -.32), (1.05, -.22), (1.05, .22), (.92, .32), (-.92, .32), (-1.05, .22)]
    cx = sum(p[0] for p in P) / len(P)
    Q = [(x * .945, (z - .03) * .86 + .03) for x, z in P]
    extrude(P, 'y', -.05, 0, 'motif'); extrude(Q, 'y', -.08, -.05, 'enseigne')
enseigne_panneau('Enseigne_Panneau_Refuge', 'Refuge', habillage='Refuge')
enseigne_panneau('Enseigne_Panneau_Aqua', 'Aqua', habillage='Aqua')
motif = piece('Service', pivot='objet', raccords={'R_Motif': (0, 0, 0, 180)}, compat='Raccord R_Motif des panneaux')
@motif
def motif_couverts():
    boite(-.20, -.15, -.03, 0, -.20, .03, 'motif2')
    boite(-.24, -.11, -.03, 0, .03, .08, 'motif2')
    for i in range(3):
        boite(-.24 + i * .05, -.21 + i * .05, -.03, 0, .08, .21, 'motif2')
    boite(.14, .19, -.03, 0, -.20, .0, 'motif2')
    extrude([(.14, .0), (.22, .0), (.24, .12), (.19, .22), (.14, .22)], 'y', -.03, 0, 'motif2')
    for s in (-1, 1):
        extrude([(s * .45 + x, z) for x, z in ((-.09, 0), (0, -.09), (.09, 0), (0, .09))], 'y', -.03, 0, 'motif')
motif_couverts('Motif_Couverts')
@motif
def motif_glace():
    extrude([(-.12, 0), (0, -.24), (.12, 0)], 'y', -.03, 0, 'motif')
    def disque(x, z, r, c, y=0.):
        extrude([(x + r * math.cos(math.tau * i / 10), z + r * math.sin(math.tau * i / 10)) for i in range(10)], 'y', y - .03, y, c)
    disque(-.075, .06, .085, 'motif3', -.03); disque(.075, .06, .085, 'motif2', -.03); disque(0, .16, .085, 'accent', -.06)
    for s in (-1, 1):
        disque(s * .48, 0, .09, 'motif2'); disque(s * .72, 0, .05, 'motif')
motif_glace('Motif_Glace')
@motif
def motif_tasse():
    extrude([(-.15, .10), (-.12, -.14), (.10, -.14), (.13, .10)], 'y', -.03, 0, 'motif2')
    extrude([(.13, .07), (.22, .07), (.22, -.08), (.11, -.08), (.115, -.04), (.18, -.04), (.18, .03), (.125, .03)], 'y', -.03, 0, 'motif2')
    boite(-.20, .20, -.03, 0, -.19, -.15, 'motif')
    for x in (-.08, .0, .08):
        extrude([(x - .012, .13), (x + .012, .13), (x + .03, .21), (x + .006, .21)], 'y', -.03, 0, 'motif2')
motif_tasse('Motif_Tasse')

ASSISE = .45
@piece('Mobilier', pivot='objet', raccords={'R_Centre': (0, 0, 0, 0), 'R_Parasol': (0, 0, 0, 0), **{f'R_Chaise_{n}': (.5 * x, .5 * y, 0, c) for n, x, y, c in (('S', 0, -1, 0), ('E', 1, 0, 270), ('N', 0, 1, 180), ('O', -1, 0, 90))}}, compat='Quatre Chaise, Parasol')
def table():
    boite(-.325, .325, -.325, .325, .70, .75, 'table')
    for x in (-.28, .28):
        for y in (-.28, .28):
            boite(x - .025, x + .025, y - .025, y + .025, 0, .70, 'table2')
table('Table_Carree')
@piece('Mobilier', pivot='objet', raccords={'R_Assise': (0, 0, ASSISE, 0)}, compat='Raccords R_Chaise des tables')
def chaise():
    """La personne assise regarde vers +Y, dossier vers -Y."""
    boite(-.20, .20, -.20, .20, .40, ASSISE, 'assise')
    for x in (-.17, .17):
        boite(x - .02, x + .02, .13, .17, 0, .40, 'assise2'); boite(x - .02, x + .02, -.20, -.16, 0, .40, 'assise2')
        boite(x - .02, x + .02, -.20, -.16, ASSISE, .86, 'assise2')
    boite(-.15, .15, -.19, -.165, .62, .82, 'assise')
chaise('Chaise')
@piece('Mobilier', pivot='objet', raccords={'R_Banc_O': (-.60, 0, 0, 90), 'R_Banc_E': (.60, 0, 0, 270)}, compat='Deux Banc_2m4')
def table_longue():
    for i in range(3):
        boite(-.36 + i * .24, -.12 + i * .24, -1.2, 1.2, .70, .75, 'plancher3' if i % 2 else 'table')
    for y in (-.95, .95):
        for s in (-1, 1):
            barre((s * .30, y, .01), (s * .12, y, .692), .06, .07, 'table2')
        boite(-.20, .20, y - .03, y + .03, .36, .42, 'table2')
    boite(-.03, .03, -.92, .92, .37, .41, 'table2')
table_longue('Table_Longue_2m4')
@piece('Mobilier', pivot='objet', raccords={f'R_Assise_{i + 1}': (-.9 + .6 * i, 0, ASSISE, 0) for i in range(4)}, compat='Table_Longue_2m4')
def banc():
    """Quatre places. Les personnes assises regardent vers +Y."""
    boite(-1.2, 1.2, -.15, .15, .39, ASSISE, 'assise')
    for x in (-.95, .95):
        boite(x - .04, x + .04, -.12, .12, 0, .39, 'assise2')
banc('Banc_2m4')
