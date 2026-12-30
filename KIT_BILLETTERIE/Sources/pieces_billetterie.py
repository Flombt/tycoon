"""Kit billetterie : les pièces. Mêmes familles de pivots que le kit restauration, toujours au sol :
  centre : milieu d'une case de 2 x 2 ou 4 x 4   (dalles, toits)
  noeud  : axe d'un poteau ou d'un potelet       (angles, fins, mâts, potelets)
  bord   : milieu d'un côté, dehors = -Y         (guichets, parois, passages, auvents, portiques, lisses)
  objet  : sous l'objet                          (borne, totem, panneaux, motifs)"""
import math
import socle, noyau
from noyau import *
from pieces import lambrequin, rayures, teinte_rayure

DEJA = set(PIECES)
CLAIR2 = 1 - POTEAU / 2          # demi-largeur entre deux poteaux au pas de 2 m
P = PLAN_TOIT
B2 = {'R_Bord_G': (-1, 0, 0, 0), 'R_Bord_D': (1, 0, 0, 0)}
B4 = {'R_Bord_G': (-2, 0, 0, 0), 'R_Bord_D': (2, 0, 0, 0)}
C2 = {'R_Bord_S': (0, -1, 0, 0), 'R_Bord_N': (0, 1, 0, 0), 'R_Bord_O': (-1, 0, 0, 0), 'R_Bord_E': (1, 0, 0, 0)}
RIVE2 = {'R_Rive_G': (-1, 0, P, 0), 'R_Rive_D': (1, 0, P, 0)}

def transforme(f, g, miroir=False):
    """Construit f à part, passe chaque sommet dans g, puis ajoute le résultat."""
    noyau.T.append(Tampon()); f(); b = noyau.T.pop(); t = noyau.T[-1]; o = len(t.v)
    t.v += [V(g(*v)) for v in b.v]
    t.f += [tuple(o + i for i in (reversed(q) if miroir else q)) for q in b.f]
    t.c += b.c
def prisme(pts, bas, haut, dessus, cotes):
    """Volume entre deux surfaces planes bas(x, y) et haut(x, y), au-dessus d'un polygone convexe."""
    n = len(pts)
    vs = [(x, y, bas(x, y)) for x, y in pts] + [(x, y, haut(x, y)) for x, y in pts]
    noyau.T[-1].solide(vs, [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], [cotes, dessus] + [cotes] * n)
def disque(x, z, r, y0, y1, c, n=14):
    extrude([(x + r * math.cos(math.tau * i / n), z + r * math.sin(math.tau * i / n)) for i in range(n)], 'y', y0, y1, c)

# ================================================================== PARVIS
dalle_ = piece('Parvis', pivot='centre', raccords=C2, compat='Toute case de 2 x 2')
@dalle_
def dalle_2():
    """Quart exact de KR_Dalle_4x4, pour le sol des guichets."""
    for i in range(2):
        for j in range(2):
            boite(-1 + i, i, -1 + j, j, 0, SOL, 'dalle' if (i + j) % 2 else 'dalle2')
dalle_2('Dalle_2x2')

def tapis(bords, chevrons=False):
    """Allée du parcours, à la hauteur du chemin. Un liseré à gauche, ou des deux côtés."""
    X = [-1, -.90, -.78] + ([.78, .90, 1] if len(bords) == 2 else [1])
    for i, (a, b) in enumerate(zip(X, X[1:])):
        c = 'chemin2' if i in (0, 4) else 'accent' if i in (1, 3) else 'plan'
        if c == 'plan':
            for j in range(2): boite(a, b, -1 + j, j, 0, CHEMIN, 'chemin2', dessus='plan' if j else 'motif2')
        else:
            boite(a, b, -1, 1, 0, CHEMIN, c)
    if chevrons:     # dans le sens de +Y, en léger relief pour ne pas scintiller avec la dalle
        for y in (-.55, .25):
            for s in (-1, 1):
                prisme([(0, y + .34), (0, y + .10), (s * .42, y - .20), (s * .42, y + .04)], lambda x, y: CHEMIN, lambda x, y: CHEMIN + .012, 'accent', 'accent')
dalle_(lambda: tapis('G'))('Allee_Bord_2x2', compat='Allée de 4 m : deux pièces, la seconde tournée de 180 degrés')
dalle_(lambda: tapis('GD'))('Allee_2x2', compat='Allée de 2 m')
dalle_(lambda: tapis('GD', True))('Allee_Fleche_2x2', compat='Allée de 2 m, chevrons vers +Y', raccords={**C2, 'R_Sens': (0, 0, CHEMIN, 0)})

# ================================================================== STRUCTURE
@piece('Structure', pivot='bord', raccords={**B2, **RIVE2}, compat='Deux poteaux au pas de 2 m, même section que KR_Poutre_4')
def poutre_2():
    boite(-CLAIR2, CLAIR2, -.12, .12, SOUS_POUTRE, P, 'structure', b=.02)
poutre_2('Poutre_2')

@piece('Structure', pivot='noeud', raccords={'R_Noeud': (0, 0, P, 0), 'R_Fanion': (0, 0, 4.92, 0)}, compat='Tête de KR_Poteau, de part et d’autre d’un portique')
def mat_portique():
    a = POTEAU / 2
    boite(-a, a, -a, a, P, 4.38, 'structure'); boite(-a - .04, a + .04, -a - .04, a + .04, 4.38, 4.50, 'metal')
    tournage(0, 0, [(4.50, .07), (4.56, .15), (4.72, .18), (4.86, .10), (4.92, .02)], 'motif', 10)
mat_portique('Mat_Portique')

# ================================================================== PORTIQUES
def soleil(a, b, n, moyeu, larg):
    """Éventail raye posé sur la poutre, contre la moitié intérieure : l'auvent garde la moitié extérieure."""
    pt = lambda k, r: (a * r * math.cos(math.pi * k / n), P + b * r * math.sin(math.pi * k / n))
    for k in range(n):
        extrude([pt(k, moyeu), pt(k, 1), pt(k + 1, 1), pt(k + 1, moyeu)], 'y', .03, .10, 'toile' if k % 2 else 'accent')
        extrude([pt(k, 1), pt(k, 1 + larg), pt(k + 1, 1 + larg), pt(k + 1, 1)], 'y', 0, .12, 'motif')
    extrude([pt(k, moyeu) for k in range(n + 1)], 'y', 0, .12, 'motif')
portique = piece('Portiques', pivot='bord')
portique(lambda: soleil(1.74, 1.52, 11, .34, .07))('Portique_Soleil_4', raccords={**B4, 'R_Panneau': (0, 0, 3.86, 180), 'R_Passage': (0, 0, CHEMIN, 0)}, compat='KR_Poutre_4. À +0,14 m devant Toit_Passage_2x2, à -0,24 m en Y et en Z devant KR_Rehausse_4')
portique(lambda: soleil(.80, .68, 7, .34, .10))('Portique_Soleil_2', raccords={**B2, 'R_Panneau': (0, 0, 3.52, 180), 'R_Passage': (0, 0, CHEMIN, 0)}, compat='Poutre_2, à +0,14 m devant Toit_Passage_2x2')

def passage(ferme):
    """Passage piéton entre deux poteaux : 1,40 m de libre, vantaux rangés le long du trajet."""
    z = CHEMIN
    for s in (-1, 1):
        a, b = sorted((s * .80, s * CLAIR2)); boite(a, b, -.08, .08, z, 2.60, 'cadre')
        a, b = sorted((s * .72, s * .86)); boite(a, b, .08, .50, z, 1.00, 'metal', b=.02, dessus='metal2')
        a, b = sorted((s * .75, s * .83)); boite(a, b, .20, .38, 1.00, 1.03, 'accent' if ferme else 'feuille2')
        if ferme:
            a, b = sorted((s * .02, s * .72)); boite(a, b, .27, .31, .30, .92, 'verre')
        else:
            a, b = sorted((s * .70, s * .72)); boite(a, b, .10, .48, .30, .92, 'verre')
    boite(-CLAIR2, CLAIR2, -.08, .08, 2.60, 2.70, 'cadre'); boite(-CLAIR2, CLAIR2, -.06, .06, 2.70, SOUS_POUTRE, 'accent')
PASSAGE = {**B2, 'R_Passage': (0, 0, CHEMIN, 0)}
portique(lambda: passage(False))('Passage_2', raccords=PASSAGE, compat='Tout côté de 2 m, échange avec Passage_Ferme_2 et les parois')
portique(lambda: passage(True))('Passage_Ferme_2', raccords=B2, compat='Tout côté de 2 m, échange avec Passage_2')

@piece('Portiques', pivot='objet', raccords={'R_Pose': (0, 0, 0, 0)}, compat='Entre deux voies d’au moins 1,20 m d’axe en axe')
def borne():
    boite(-.08, .08, -.25, .25, 0, .92, 'metal', b=.02)
    boite(-.10, .10, -.27, .27, .92, .98, 'plan'); boite(-.05, .05, -.20, -.02, .98, 1.01, 'feuille2')
borne('Borne_Controle')

# ================================================================== GUICHETS : quatre côtés interchangeables, 1,76 m entre poteaux
cote = piece('Guichets', pivot='bord', raccords={**B2, 'R_Haut_G': (-1, 0, SOUS_POUTRE, 0), 'R_Haut_D': (1, 0, SOUS_POUTRE, 0)}, compat='Tout côté de 2 m')
c_ = CLAIR2
def soubassement(raye):
    boite(-c_, c_, -.12, .04, SOL, .16, 'socle')
    boite(-c_, c_, -.03, .06, .16, .96, 'mur3')
    n = 8
    for i in range(n):
        a, b = -c_ + 2 * c_ * i / n, -c_ + 2 * c_ * (i + 1) / n
        boite(a, b, -.09 if i % 2 else -.10, -.03, .16, .96, ('toile' if i % 2 else 'accent') if raye else ('mur2' if i % 2 else 'mur'))
def bandeau(z=2.62):
    boite(-c_, c_, -.08, .06, z, z + .07, 'cadre'); boite(-c_, c_, -.06, .06, z + .07, SOUS_POUTRE, 'mur')
def montants(z0, z1):
    for s in (-1, 1):
        a, b = sorted((s * (c_ - .07), s * c_)); boite(a, b, -.08, .06, z0, z1, 'cadre')
def tablette():
    boite(-c_, c_, -.20, .46, .96, 1.04, 'plan', b=.015)
    boite(-c_, c_, -.22, -.20, .97, 1.03, 'motif')
def guichet(ouvert):
    soubassement(True); tablette(); montants(1.04, 2.62); bandeau()
    if not ouvert:
        n = 9
        for i in range(n):
            a, b = 1.04 + 1.58 * i / n, 1.04 + 1.58 * (i + 1) / n
            boite(-c_ + .07, c_ - .07, -.05 if i % 2 else -.03, .02, a, b, 'metal2' if i % 2 else 'metal')
GUICHET = {**B2, 'R_Client': (0, -.74, CHEMIN, 0), 'R_Service': (0, .84, SOL, 180), 'R_Caisse': (.44, .16, 1.04, 0), 'R_Indicateur': (0, -.74, 2.20, 180)}
cote(lambda: guichet(True))('Guichet_2', raccords=GUICHET, compat='Tout côté de 2 m, échange avec Guichet_Ferme_2')
cote(lambda: guichet(False))('Guichet_Ferme_2', raccords=GUICHET, compat='Tout côté de 2 m, échange avec Guichet_2')
@cote
def paroi_vitree():
    soubassement(False); montants(.96, 2.62); bandeau()
    boite(-c_ + .07, c_ - .07, -.07, .05, .96, 1.03, 'cadre'); boite(-.025, .025, -.05, .03, 1.03, 2.62, 'cadre')
    boite(-c_ + .07, c_ - .07, -.012, .012, 1.03, 2.62, 'verre')
paroi_vitree('Paroi_Vitree_2')
@cote
def paroi_pleine():
    soubassement(False); boite(-c_, c_, -.03, .06, .96, SOUS_POUTRE, 'mur3')
    boite(-c_, c_, -.12, -.03, .96, 1.04, 'cadre')
    for i in range(8):
        a, b = -c_ + 2 * c_ * i / 8, -c_ + 2 * c_ * (i + 1) / 8
        boite(a, b, -.09 if i % 2 else -.07, -.03, 1.04, SOUS_POUTRE, 'mur2' if i % 2 else 'mur')
paroi_pleine('Paroi_Pleine_2')
@cote
def paroi_porte():
    for s in (-1, 1):
        a, b = sorted((s * .48, s * c_)); boite(a, b, -.09, .06, SOL, 2.20, 'mur')
        a, b = sorted((s * .40, s * .48)); boite(a, b, -.11, .07, SOL, 2.20, 'cadre')
    boite(-c_, c_, -.09, .06, 2.20, SOUS_POUTRE, 'mur2'); boite(-.40, .40, -.11, .07, 2.12, 2.20, 'cadre')
    boite(-.40, .40, -.05, .02, SOL, 2.12, 'metal'); boite(.25, .31, -.09, -.05, 1.0, 1.14, 'motif')
    boite(-.22, .22, -.07, -.05, 1.35, 1.90, 'metal2')
paroi_porte('Paroi_Porte_2')

# ================================================================== AUVENTS : une pente, deux profondeurs
PENTE = .23
sous = lambda t: P + PENTE * (.12 - t)        # t = distance vers l'extérieur ; touche la poutre à son nu extérieur
sur = lambda t: sous(t) + .07
LONG, COURT = 1.00, .30                       # auvent, lambrequin
bord_ = piece('Auvents', pivot='bord', raccords={**B2, **RIVE2})
noeud_ = piece('Auvents', pivot='noeud', raccords={'R_Noeud': (0, 0, P, 0)})
def bande(d):
    X = rayures(-1, 1)
    extrude([(0, sous(0)), (-d, sous(d)), (-d, sur(d)), (0, sur(0))], 'x', -1, 1, 'toile', X, lambda i, k: teinte_rayure((X[k] + X[k + 1]) / 2))
    lambrequin(-1, 1, -d - .03, -d, sur(d))
    if d == LONG: consoles()
def consoles():
    for s in (-.80, .80):
        barre((s, -.10, 2.72), (s, -.62, sous(.62) - .02), .045, .045, 'metal')
def bande_verre():
    d = LONG
    extrude([(0, sous(0)), (-d, sous(d)), (-d, sous(d) + .03), (0, sous(0) + .03)], 'x', -1, 1, 'verre')
    for x in (-.96, -.32, .32, .96):
        extrude([(0, sous(0) + .03), (-d, sous(d) + .03), (-d, sur(d)), (0, sur(0))], 'x', x - .04, x + .04, 'cadre')
    boite(-1, 1, -d - .03, -d, sous(d) - .10, sur(d), 'accent'); consoles()
def angle(d):
    """Coin sortant entre une rive vers -Y et une rive vers -X. Les rayures continuent celles des voisines."""
    X = [0] + [-x for x in (.25, .75) if x < d] + [-d]
    def pan():
        for a, b in zip(X, X[1:]):
            pts = [(a, a), (b, b), (b, -d), (a, -d)] if b > -d else [(a, a), (b, b), (a, -d)]
            prisme(pts, lambda x, y: sous(-y), lambda x, y: sur(-y), teinte_rayure((a + b) / 2), 'toile')
    pan(); transforme(pan, lambda x, y, z: (y, x, z), True)
    lambrequin(-d - .03, 0, -d - .03, -d, sur(d))
    transforme(lambda: lambrequin(-d, 0, -d - .03, -d, sur(d)), lambda x, y, z: (y, x, z), True)
def fin(d, s):
    """Joue qui ferme le bout d'une rive et la porte."""
    a, b = sorted((0, s * .05))
    if d == LONG:
        S = [(-.13, 2.62), (-.13, sur(.13) + .04), (-d - .03, sur(d) + .04), (-d - .03, sur(d) - .26), (-d + .10, sur(d) - .24), (-.42, 2.80)]
    else:
        S = [(-.13, 2.90), (-.13, sur(.13) + .04), (-d - .03, sur(d) + .04), (-d - .03, sur(d) - .26)]
    extrude(S, 'x', a, b, 'structure2')
bord_(lambda: bande(LONG))('Auvent_Toile_2', compat='Poutre_2, KR_Poutre_4. Échange avec Auvent_Verre_2 et Lambrequin_2')
bord_(bande_verre)('Auvent_Verre_2', compat='Poutre_2, KR_Poutre_4. Échange avec Auvent_Toile_2 et Lambrequin_2')
noeud_(lambda: angle(LONG))('Auvent_Angle', compat='Deux Auvent_…_2 à angle droit')
bord_(lambda: bande(COURT))('Lambrequin_2', compat='Poutre_2. Échange avec les auvents')
noeud_(lambda: angle(COURT))('Lambrequin_Angle', compat='Deux Lambrequin_2 à angle droit')
for s, n in ((-1, 'G'), (1, 'D')):
    noeud_(lambda s=s: fin(LONG, s))(f'Auvent_Fin_{n}', compat='Bout des Auvent_…_2')
    noeud_(lambda s=s: fin(COURT, s))(f'Lambrequin_Fin_{n}', compat='Bout de Lambrequin_2')

# ================================================================== TOITS
def chapiteau(d, z1, z2, m, n):
    """Toit pointu à pans creusés, une rayure sur deux."""
    boite(-d, d, -d, d, P, P + .14, 'structure2')
    def tour(r, z):
        L = []
        for k in range(4):
            for i in range(n):
                t = -r + 2 * r * i / n
                x, y = ((t, -r), (r, t), (-t, r), (-r, -t))[k]
                L.append((x, y, z))
        return L
    N = 4 * n; vs = tour(d - .03, P + .14) + tour(m, z1) + [(0, 0, z2)]
    fs = [tuple(range(N))] + [(i, (i + 1) % N, N + (i + 1) % N, N + i) for i in range(N)] + [(N + i, N + (i + 1) % N, 2 * N) for i in range(N)]
    t = ['toile' if i % 2 else 'accent' for i in range(N)]
    noyau.T[-1].solide(vs, fs, ['toile'] + t + t)
    k = 1 if d == 1 else 1.5
    tournage(0, 0, [(z2 - .10 * k, .05 * k), (z2 + .02 * k, .11 * k), (z2 + .14 * k, .11 * k), (z2 + .24 * k, .02)], 'motif', 8)
toit = piece('Toits', pivot='centre')
APPUI = lambda d: {f'R_Appui_{n}': (x * d, y * d, P, 0) for n, x, y in (('SO', -1, -1), ('SE', 1, -1), ('NE', 1, 1), ('NO', -1, 1))}
toit(lambda: chapiteau(1, 3.92, 4.86, .46, 4))('Toit_Chapiteau_2x2', raccords={**APPUI(1), 'R_Fanion': (0, 0, 5.08, 0)}, compat='Quatre poutres de 2 m. Échange avec Toit_Passage_2x2')
toit(lambda: chapiteau(2, 4.42, 6.16, .92, 8))('Toit_Chapiteau_4x4', raccords={**APPUI(2), 'R_Fanion': (0, 0, 6.50, 0)}, compat='Travée de 4 m, à +1,20 m sur KR_Rehausse_4')
@toit
def toit_passage():
    """Verrière basse : la lumière et les visiteurs restent visibles du dessus."""
    z = P + .14
    for s in (-1, 1):
        a, b = sorted((s * .84, s)); boite(a, b, -1, 1, P, z, 'structure2'); boite(-.84, .84, a, b, P, z, 'structure2')
    r, h = .84, z + .34
    H = [(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z), (-r * .35, 0, h), (r * .35, 0, h)]
    noyau.T[-1].solide(H, [(0, 3, 2, 1), (0, 1, 5, 4), (1, 2, 5), (2, 3, 4, 5), (3, 0, 4)], 'verre')
    for a, b in ((0, 4), (3, 4), (1, 5), (2, 5), (4, 5)):
        barre([q + (.03 if i == 2 else 0) for i, q in enumerate(H[a])], [q + (.03 if i == 2 else 0) for i, q in enumerate(H[b])], .06, .06, 'cadre')
toit_passage('Toit_Passage_2x2', raccords=APPUI(1), compat='Quatre poutres de 2 m. Échange avec Toit_Chapiteau_2x2')
@piece('Toits', pivot='objet', raccords={'R_Fanion': (0, 0, 0, 0)}, compat='Raccord R_Fanion des toits et des mâts')
def fanion():
    tournage(0, 0, [(-.05, .025), (.92, .025), (.97, .04), (1.02, 0)], 'cadre', 6)
    extrude([(.03, .90), (.03, .48), (.36, .59), (.36, .79)], 'y', -.012, .012, 'accent'); extrude([(.36, .79), (.36, .59), (.66, .69)], 'y', -.012, .012, 'motif')
fanion('Fanion')

# ================================================================== BARRIERES : potelets aux noeuds, lisses entre deux
def lisse(pts):
    """Deux lisses qui suivent une ligne brisée, de potelet à potelet."""
    pts = [V((x, y, 0)) for x, y in pts]; n = len(pts); N = []
    for i in range(n):
        u = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized(); N.append(V((-u.y, u.x, 0)))
    for z0, z1, e, c in ((.86, .93, .032, 'accent'), (.46, .51, .020, 'metal2')):
        vs = [p + q * (s * e) + V((0, 0, z)) for p, q in zip(pts, N) for s, z in ((-1, z0), (1, z0), (1, z1), (-1, z1))]
        fs = [(4 * k + i, 4 * k + (i + 1) % 4, 4 * k + 4 + (i + 1) % 4, 4 * k + 4 + i) for k in range(n - 1) for i in range(4)] + [(3, 2, 1, 0), tuple(4 * n - 4 + i for i in range(4))]
        noyau.T[-1].solide(vs, fs, c)
barr = piece('Barrieres', pivot='bord')
barr(lambda: lisse([(-1, 0), (1, 0)]))('Barriere_2', raccords={'R_Suite_G': (-1, 0, 0, 0), 'R_Suite_D': (1, 0, 0, 0)}, compat='Barriere_Potelet à chaque bout')
barr(lambda: lisse([(-.5, 0), (.5, 0)]))('Barriere_1', raccords={'R_Suite_G': (-.5, 0, 0, 0), 'R_Suite_D': (.5, 0, 0, 0)}, compat='Barriere_Potelet à chaque bout')
arc = [(.5 - .5 * math.cos(math.pi / 2 * i / 6), .5 - .5 * math.sin(math.pi / 2 * i / 6)) for i in range(7)]
piece('Barrieres', pivot='noeud')(lambda: lisse([(0, 1)] + arc + [(1, 0)]))('Barriere_Angle', raccords={'R_Noeud': (0, 0, 0, 0), 'R_Suite_E': (1, 0, 0, 90), 'R_Suite_N': (0, 1, 0, 0)}, compat='Barriere_Potelet à 1 m du coin, des deux côtés')
@piece('Barrieres', pivot='noeud', raccords={'R_Noeud': (0, 0, 0, 0)}, compat='Tout bout ou croisement de barrière')
def potelet():
    tournage(0, 0, [(0, .10), (.03, .10), (.05, .045), (.98, .045)], 'metal', 8)
    tournage(0, 0, [(.98, .05), (1.03, .075), (1.09, .055), (1.12, 0)], 'motif', 8)
potelet('Barriere_Potelet')

# ================================================================== ENSEIGNES : support, panneau et motif séparés, mêmes raccords que le kit restauration
@piece('Enseignes', pivot='bord', raccords={**B2, 'R_Panneau': (0, -.05, 3.74, 180)}, compat='Poutre_2, au-dessus d’un auvent ou d’un lambrequin')
def support_toit():
    for x in (-.34, .34): boite(x - .03, x + .03, -.05, -.01, P, 3.86, 'metal')
support_toit('Enseigne_Support_Toit')
@piece('Enseignes', pivot='objet', raccords={'R_Pose': (0, 0, 0, 0), 'R_Panneau': (0, -.05, 1.62, 180)}, compat='Partout hors des passages')
def support_totem():
    for x in (-.42, .42):
        boite(x - .05, x + .05, -.05, .05, 0, 2.02, 'structure'); boite(x - .07, x + .07, -.07, .07, 2.02, 2.08, 'metal'); boite(x - .10, x + .10, -.10, .10, 0, .10, 'socle')
    boite(-.37, .37, -.03, .03, 1.86, 1.94, 'structure2'); boite(-.37, .37, -.03, .03, 1.06, 1.12, 'structure2')
support_totem('Enseigne_Support_Totem')

panneau = piece('Enseignes', pivot='objet', raccords={'R_Panneau': (0, 0, 0, 180), 'R_Motif': (0, -.08, 0, 180)}, compat='Raccord R_Panneau des supports et des portiques')
def billet(w, h, r):
    """Contour de billet, une encoche ronde à chaque bout."""
    e = [(r * math.cos(a), r * math.sin(a)) for a in [math.pi / 2 - math.pi * i / 6 for i in range(7)]]
    return [(-w, h)] + [(-w + x, z) for x, z in e] + [(-w, -h), (w, -h)] + [(w - x, -z) for x, z in e] + [(w, h)]
def panneau_billet(w, h, r):
    extrude(billet(w, h, r), 'y', -.05, 0, 'motif'); extrude(billet(w - .06, h - .06, r), 'y', -.08, -.05, 'enseigne')
panneau(lambda: panneau_billet(1.12, .42, .14))('Panneau_Billet_Grand')
panneau(lambda: panneau_billet(.56, .28, .09))('Panneau_Billet_Petit')
@panneau
def panneau_fleche():
    F = lambda e: [(-.56 + e, .24 - e), (.22, .24 - e), (.56 - 1.4 * e, 0), (.22, -.24 + e), (-.56 + e, -.24 + e)]
    extrude(F(0), 'y', -.05, 0, 'motif'); extrude(F(.05), 'y', -.08, -.05, 'enseigne')
panneau_fleche('Panneau_Fleche')
motif = piece('Enseignes', pivot='objet', raccords={'R_Motif': (0, 0, 0, 180)}, compat='Raccord R_Motif des panneaux des deux kits')
def etoile(x, z, r, y0=-.03, y1=0, c='motif'):
    extrude([(x + (r if i % 2 == 0 else r * .45) * math.sin(math.pi * i / 5), z + (r if i % 2 == 0 else r * .45) * math.cos(math.pi * i / 5)) for i in range(10)], 'y', y0, y1, c)
@motif
def motif_parc():
    etoile(0, 0, .27)
    for s in (-1, 1): etoile(s * .46, 0, .15, c='motif2'); etoile(s * .76, 0, .10)
motif_parc('Motif_Parc')
@motif
def motif_billet():
    extrude([(x, z) for x, z in billet(.30, .15, .05)], 'y', -.03, 0, 'motif2'); etoile(0, 0, .11, -.05, -.03, 'accent')
motif_billet('Motif_Billet')
@motif
def motif_sortie():
    """Une porte et une flèche qui en part vers la droite."""
    boite(-.34, -.29, -.03, 0, -.18, .18, 'motif2'); boite(-.29, -.06, -.03, 0, .13, .18, 'motif2'); boite(-.29, -.06, -.03, 0, -.18, -.13, 'motif2')
    boite(-.18, .14, -.03, 0, -.035, .035, 'motif'); extrude([(.14, .13), (.34, 0), (.14, -.13)], 'y', -.03, 0, 'motif')
motif_sortie('Motif_Sortie')
SEG = {'1': 'bc', '2': 'abged', '3': 'abgcd', '4': 'fgbc'}
def chiffre(n):
    e = .035; s = {'a': (-.10, .10, .17 - e, .17 + e), 'g': (-.10, .10, -e, e), 'd': (-.10, .10, -.17 - e, -.17 + e), 'f': (-.10 - e, -.10 + e, .035, .135), 'b': (.10 - e, .10 + e, .035, .135), 'c': (.10 - e, .10 + e, -.135, -.035), 'e': (-.10 - e, -.10 + e, -.135, -.035)}
    if n == '1': boite(-e, e, -.03, 0, -.205, .205, 'motif2'); boite(-.09, -e, -.03, 0, .12, .18, 'motif2'); return
    for q in SEG[n]:
        x0, x1, z0, z1 = s[q]
        if q in 'agd': x0, x1 = x0 - e, x1 + e
        boite(x0, x1, -.03, 0, z0, z1, 'motif2')
for n in '1234':
    motif(lambda n=n: chiffre(n))('Motif_' + n)

MIENNES = [n for n in PIECES if n not in DEJA]
