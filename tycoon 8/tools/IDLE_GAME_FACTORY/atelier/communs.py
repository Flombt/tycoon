"""Éléments partagés par tout le parc : végétation, mobilier, véhicules, chantier, visiteurs."""
import gabarits as G
from gabarits import *

POSES.update(
    barbote=dict(ShoulderL=(-20, 62, 0), ShoulderR=(-20, -62, 0), ElbowL=(-25, 0, 0), ElbowR=(-25, 0, 0)),
    joie=dict(ShoulderL=(-165, 0, 16), ShoulderR=(-165, 0, -16), ElbowL=(-12, 0, 0), ElbowR=(-12, 0, 0), Neck=(-10, 0, 0)),
    glisse=dict(LegL=(-84, 0, -5), LegR=(-84, 0, 5), ShinL=(16, 0, 0), ShinR=(16, 0, 0), Chest=(-24, 0, 0), ShoulderL=(-150, 0, 20), ShoulderR=(-150, 0, -20), ElbowL=(-15, 0, 0), ElbowR=(-15, 0, 0)),
    bouee=dict(LegL=(-78, 0, -8), LegR=(-78, 0, 8), ShinL=(30, 0, 0), ShinR=(30, 0, 0), Chest=(-30, 0, 0), ShoulderL=(-20, 48, 0), ShoulderR=(-20, -48, 0), ElbowL=(-30, 0, 0), ElbowR=(-30, 0, 0)),
    allonge=dict(LegL=(-86, 0, -4), LegR=(-86, 0, 4), ShinL=(4, 0, 0), ShinR=(4, 0, 0), Chest=(-40, 0, 0), ShoulderL=(-150, 0, 38), ShoulderR=(-20, 0, 6), ElbowL=(-95, 0, 0), ElbowR=(-30, 0, 0)),
    pilote=dict(LegL=(-80, 0, -6), LegR=(-80, 0, 6), ShinL=(38, 0, 0), ShinR=(38, 0, 0), ShoulderL=(-62, 0, 4), ShoulderR=(-62, 0, -4), ElbowL=(-24, 0, 0), ElbowR=(-24, 0, 0)),
    tribune=dict(LegL=(-86, 0, -7), LegR=(-86, 0, 7), ShinL=(80, 0, 0), ShinR=(80, 0, 0), ShoulderL=(-34, 0, 3), ShoulderR=(-34, 0, -3), ElbowL=(-34, 0, 0), ElbowR=(-34, 0, 0), Chest=(5, 0, 0)),
    applaudit=dict(ShoulderL=(-62, 0, 12), ShoulderR=(-62, 0, -12), ElbowL=(-58, 0, 24), ElbowR=(-58, 0, -24)),
    acclame=dict(ShoulderL=(-158, 0, 40), ShoulderR=(-158, 0, -40), ElbowL=(-16, 0, 0), ElbowR=(-16, 0, 0), Neck=(-12, 0, 0)),
    agite=dict(LegL=(-86, 0, -7), LegR=(-86, 0, 7), ShinL=(80, 0, 0), ShinR=(80, 0, 0), ShoulderL=(-34, 0, 3), ElbowL=(-34, 0, 0), ShoulderR=(-172, 0, -8), ElbowR=(-8, 0, 0)),
    cavalier=dict(LegL=(-48, 0, -26), LegR=(-48, 0, 26), ShinL=(52, 0, 0), ShinR=(52, 0, 0), ShoulderL=(-50, 0, 4), ShoulderR=(-50, 0, -4), ElbowL=(-40, 0, 0), ElbowR=(-40, 0, 0)))


def _carrosserie(profil, demi, m, biseau=.07, flanc=None):
    """caisse d'un seul tenant : profil (y, z) extrudé en largeur, arêtes hautes et basses adoucies, bas de caisse resserré"""
    n = len(profil); cy = sum(q[0] for q in profil) / n; cz = sum(q[1] for q in profil) / n
    R_ = [[(x, cy + (y - cy) * k, cz + (z - cz) * k) for y, z in profil] for x, k in ((-demi, 1 - biseau * 1.3), (-demi + biseau, 1), (demi - biseau, 1), (demi, 1 - biseau * 1.3))]
    fs, ms = [tuple(range(n)), tuple(range(4 * n - 1, 3 * n - 1, -1))], [flanc or m] * 2
    for s_ in range(3): fs += [(s_ * n + i, (s_ + 1) * n + i, (s_ + 1) * n + (i + 1) % n, s_ * n + (i + 1) % n) for i in range(n)]; ms += [m if s_ == 1 else clair(m)] * n
    emit([q for r_ in R_ for q in r_], fs, ms, detail=0)


def _roue(x, y, r, q, jante='argent', ep=.20):
    """pneu à flanc, jante à cinq trous, passage de roue sombre"""
    tube([(x - q * .02, y, r + .02), (x + q * .012, y, r + .02)], r * 1.20, 'anthracite', 14, False); tube([(x - q * (ep - .04), y, r), (x + q * .04, y, r)], r, 'noir', 14, False); tube([(x + q * .038, y, r), (x + q * .056, y, r)], r * .62, jante, 12, False); tube([(x + q * .054, y, r), (x + q * .068, y, r)], r * .20, 'anthracite', 8, False)
    [box((x + q * .058, y + r * .40 * math.cos(a), r + r * .40 * math.sin(a)), (.012, r * .16, r * .16), 'anthracite', b=0, detail=1) for a in (TAU * i / 5 + .3 for i in range(5))]


@module
def voiture(m='corail', sorte=0):
    """2,96 m, capot vers +Y. sorte : 0 citadine, 1 break à galerie, 2 van. Silhouette ronde, vitrages encadrés, phares et pare-chocs lisibles à la taille du jeu"""
    van = sorte == 2; m2 = 'ivoire' if m != 'ivoire' else 'turquoise'; bas = 'anthracite'
    if van: P = [(-1.46, .24), (-1.48, .62), (-1.45, .92), (1.06, .92), (1.32, .78), (1.46, .56), (1.47, .24)]
    elif sorte: P = [(-1.46, .24), (-1.48, .56), (-1.42, .80), (.66, .80), (1.18, .73), (1.43, .60), (1.47, .24)]
    else: P = [(-1.44, .24), (-1.48, .52), (-1.40, .72), (-1.10, .80), (.60, .80), (1.12, .74), (1.40, .62), (1.47, .24)]
    _carrosserie(P, .74, m); box((0, 0, .25), (1.44, 2.78, .13), bas, b=.03, detail=0)
    y0, y1, t0, t1, h = (-1.42, 1.04, -1.36, .70, 1.46) if van else (-1.38, .62, -1.24, .20, 1.16) if sorte else (-1.10, .62, -.80, .20, 1.16)
    z0 = P[2][1] - .02; g = [(q * .665, y0, z0) for q in (-1, 1)] + [(q * .665, y1, z0) for q in (1, -1)] + [(q * .56, t0, h) for q in (-1, 1)] + [(q * .56, t1, h) for q in (1, -1)]
    emit(g, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], ['vitre', 'vitre', 'vitre2', 'vitre', 'vitre'], detail=0); G_ = [V(q) for q in g]
    for a, b_ in ((0, 4), (1, 5), (2, 6), (3, 7)): poutre(G_[a], G_[b_], .09, .09, m, 0)      # montants
    prisme(arrondi(rect(-.60, .60, t0 - .05, t1 + .06), .16, 3), h - .02, h + .075, m2 if sorte != 1 else m, m2 if sorte != 1 else m, b=.03)
    for q in (-1, 1):
        ym = (t0 + t1) / 2 - .04; poutre((q * .665, ym, z0), (q * .565, ym, h), .07, .10, m, 0); van and poutre((q * .665, ym - .62, z0), (q * .565, ym - .62, h), .07, .08, m, 0)
        tube([(q * .50, 1.42, .56), (q * .50, 1.485, .56)], .135, 'argent', 12, False); tube([(q * .50, 1.47, .56), (q * .50, 1.50, .56)], .105, 'lueur', 12, False); box((q * .56, -1.47, .58), (.22, .05, .20), 'rouge', b=.02, detail=0); box((q * .56, -1.49, .50), (.20, .03, .05), 'orange', b=0, detail=1)
        tube([(q * .72, .56, z0 + .02), (q * .84, .60, z0 + .10)], .022, bas, 4); box((q * .85, .60, z0 + .13), (.10, .07, .14), m, b=.02); box((q * .746, -.42, z0 - .10), (.02, .16, .035), 'argent', b=0, detail=1); box((q * .742, -.02, .36), (.02, 2.0 if van else 1.5, .06), m2 if sorte != 1 else 'bois', b=0, detail=0)
        for y in (-.92, .94): _roue(q * .70, y, .28, q)
    box((0, 1.48, .34), (1.36, .10, .15), 'argent' if sorte != 2 else 'ivoire', b=.04, detail=0); box((0, -1.49, .34), (1.36, .10, .15), 'argent' if sorte != 2 else 'ivoire', b=.04, detail=0); box((0, 1.485, .56), (.62, .03, .13), 'noir', b=.01, detail=0); [box((0, 1.50, .53 + .055 * i), (.58, .015, .018), 'argent', b=0, detail=1) for i in range(2)]; [box((0, y, .36), (.36, .02, .10), 'ivoire', b=0, detail=1) for y in (1.54, -1.55)]
    if sorte == 0: box((0, -1.18, .83), (.92, .05, .05), clair(m), b=.01, detail=1)
    if sorte == 1:
        for q in (-1, 1): tube([(q * .47, t0 + .08, h + .12), (q * .47, t1 - .08, h + .12)], .025, 'argent', 5); [box((q * .47, y, h + .09), (.05, .05, .07), 'argent', b=0) for y in (t0 + .15, t1 - .15)]
        [box((0, y, h + .13), (.98, .05, .03), 'argent', b=0) for y in (t0 + .28, t1 - .28)]; k2 = 'corail2' if m != 'corail' else 'jaune'; box((-.20, -.62, h + .24), (.44, .72, .20), k2, b=.05); box((-.20, -.62, h + .25), (.46, .06, .21), 'nuit', b=0); box((.22, -.45, h + .22), (.30, .50, .16), 'menthe', b=.05); tube([(.22, -.98, h + .22), (.22, -.80, h + .22)], .12, 'citron', 9)
    if van: tube([(-.30, -1.0, h + .18), (-.30, .45, h + .18)], .025, 'argent', 5); extr([(x * .20, .0 + z * 1.55) for x, z in ((0, 0), (.8, .12), (1, .45), (.75, .8), (0, 1), (-.75, .8), (-1, .45), (-.8, .12))], .05, 'corail', at=(-.26, .58, h + .17), rot=(90, 0, 0)); extr([(x * .20, .0 + z * 1.45) for x, z in ((0, 0), (.8, .12), (1, .45), (.75, .8), (0, 1), (-.75, .8), (-1, .45), (-.8, .12))], .05, 'citron', at=(.24, .52, h + .17), rot=(90, 0, 0)); [box((0, y, h + .11), (1.0, .06, .05), 'argent', b=0) for y in (-.6, .2)]


def mecontent():
    """visage affiché au-dessus d'un visiteur qui repart sans avoir trouvé de place, face vers la caméra"""
    tube([(0, .05, .26), (0, -.05, .26)], .25, 'jaune', 14, False); tube([(0, .055, .26), (0, -.03, .26)], .275, 'nuit', 14, False)
    for q in (-1, 1): box((q * .085, -.062, .315), (.05, .03, .075), 'nuit', b=0, detail=0); box((q * .095, -.062, .39), (.10, .03, .03), 'nuit', rot=(0, q * -20, 0), b=0, detail=0)
    for a, b in (((-.10, .13), (-.055, .175)), ((-.055, .175), (.055, .175)), ((.055, .175), (.10, .13))): tube([(a[0], -.062, a[1]), (b[0], -.062, b[1])], .017, 'nuit', 5, False)


def voiture_du_parc(m, sorte):
    voiture(m, sorte)
    # portière avant droite : pièce à part, charnière à l'avant, ouverte par le jeu quand quelqu'un monte ou descend
    with mobile('portiere', 'portiere', (.735, .46, 0)):
        box((.752, .02, .50), (.045, .88, .36), m, b=.015, detail=0); box((.782, -.30, .58), (.03, .16, .04), 'argent', b=0)


def navette():
    """minibus du parc, 6,2 m, capot vers +Y : calandre ronde, vitrages encadrés, porte vitrée, bandeau au nom du parc et bagages"""
    a, b = s.C['b'], s.C['a']; P = [(-3.05, .34), (-3.10, .80), (-3.05, 1.24), (2.86, 1.24), (3.06, 1.02), (3.12, .74), (3.10, .34)]; _carrosserie(P, 1.02, a, .05); box((0, 0, .36), (1.98, 5.9, .16), 'anthracite', b=.03, detail=0)
    g = [(q * .97, -3.02, 1.22) for q in (-1, 1)] + [(q * .97, 2.86, 1.22) for q in (1, -1)] + [(q * .88, -2.95, 2.08) for q in (-1, 1)] + [(q * .88, 2.46, 2.08) for q in (1, -1)]; G_ = [V(q) for q in g]
    emit(g, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], ['vitre', 'vitre', 'vitre2', 'vitre', 'vitre'], detail=0); [poutre(G_[u], G_[v], .13, .13, 'ivoire', 0) for u, v in ((0, 4), (1, 5), (2, 6), (3, 7))]; poutre((0, 2.88, 1.22), (0, 2.48, 2.08), .06, .06, 'ivoire', 0)
    prisme(arrondi(rect(-.96, .96, -3.06, 2.62), .32, 4), 2.04, 2.22, 'ivoire', 'ivoire', b=.07); prisme(arrondi(rect(-.70, .70, -2.1, .9), .2, 3), 2.20, 2.30, b, b, b=.03)
    for q in (-1, 1):
        [poutre((q * .975, y, 1.22), (q * .885, y, 2.08), .07, .10, 'ivoire', 0) for y in (-2.05, -1.10, -.15, .80, 1.75)]; box((q * 1.005, -.1, 1.02), (.05, 5.5, .15), b, b=.01, detail=0); box((q * 1.012, -.1, .90), (.04, 5.5, .04), 'ivoire', b=0, detail=0)
        tube([(q * .66, 3.06, .78), (q * .66, 3.14, .78)], .20, 'argent', 14, False); tube([(q * .66, 3.12, .78), (q * .66, 3.155, .78)], .155, 'lueur', 14, False); box((q * .78, -3.09, .80), (.24, .05, .30), 'rouge', b=.02, detail=0); box((q * .78, -3.10, .60), (.22, .04, .08), 'orange', b=0, detail=0)
        tube([(q * .98, 2.62, 1.45), (q * 1.20, 2.86, 1.62)], .028, 'anthracite', 5); box((q * 1.22, 2.88, 1.50), (.10, .08, .30), 'anthracite', b=.02)
        for y in (-1.95, 1.95): _roue(q * .97, y, .40, q, 'ivoire', .24)
    box((1.02, 2.28 - .02, 1.16), (.04, .74, 1.52), 'ivoire', b=.02, detail=0); [box((1.045, 2.26 + d_, 1.24), (.02, .29, 1.20), 'vitre2', b=0, detail=0) for d_ in (-.17, .17)]; box((1.06, 2.26, 1.05), (.03, .03, .5), 'or_', b=0)
    box((0, 3.12, .46), (1.92, .12, .20), 'ivoire', b=.05, detail=0); box((0, -3.12, .46), (1.92, .12, .20), 'ivoire', b=.05, detail=0); box((0, 3.10, .80), (.86, .05, .26), 'nuit', b=.02, detail=0); [box((0, 3.13, .73 + .07 * i), (.80, .02, .025), 'argent', b=0) for i in range(3)]
    box((0, 2.62, 2.28), (1.36, .16, .30), C_NUIT(), b=.03); texte('NAVETTE', (0, 2.71, 2.28), .17, 'lueur', (90, 0, 180)); box((0, -3.09, 1.02), (.7, .03, .12), 'ivoire', b=0)
    for q in (-1, 1): tube([(q * .62, -2.05, 2.42), (q * .62, .85, 2.42)], .03, 'argent', 5); [box((q * .62, y, 2.36), (.05, .05, .14), 'argent', b=0) for y in (-1.95, -.6, .75)]
    for x, y, w, d_, h, m_ in ((-.26, -1.55, .55, .80, .26, 'bois'), (.30, -1.45, .50, .62, .32, 'corail'), (-.22, -.60, .62, .66, .30, 'menthe'), (.32, -.55, .42, .86, .22, 'jaune')): box((x, y, 2.31 + h / 2), (w, d_, h), m_, b=.05); box((x, y, 2.31 + h / 2), (w + .02, .06, h + .02), 'nuit', b=0, detail=1)


def C_NUIT(): return s.C['nuit']


def chantier():
    """petite grue et matériel, posés pendant les travaux"""
    treillis((0, 0, .0), (0, 0.01, 4.4), .5, 'jaune', .07, 7) if False else [poutre((x, y, 0), (x, y, 4.2), .08, .08, 'jaune') for x in (-.28, .28) for y in (-.28, .28)]
    for i in range(6): [poutre((x0, y0, .1 + i * .7), (x1, y1, .8 + i * .7), .05, .05, 'or_') for x0, y0, x1, y1 in ((-.28, -.28, .28, -.28), (.28, -.28, .28, .28))]
    box((0, 0, .12), (1.3, 1.3, .24), 'beton2'); box((0, -.1, 4.45), (.7, .8, .55), 'corail', b=.04); box((0, -.52, 4.5), (.5, .04, .34), 'vitre', b=0)
    poutre((-1.3, 0, 4.8), (3.4, 0, 4.8), .16, .2, 'jaune'); box((-1.2, 0, 4.6), (.6, .5, .5), 'beton3'); tube([(2.7, 0, 4.7), (2.7, 0, 2.6)], .02, 'noir', 4); [box((2.7, 0, 2.45 - i * .12), (.9, .3, .1), 'clair', b=0, detail=0) for i in range(3)]
    for i in range(3): box((1.6, -1.2 + .02 * i, .12 + i * .16), (1.6, .35, .13), 'clair', b=0, detail=0)
    [cyl((-1.5, -1.0 + i * .6, 0), .26, .7, ('corail', 'bleu')[i % 2], 10) for i in range(2)]


def point_information():
    """L'office du parc : un vrai bâtiment, fini dès l'ouverture puisqu'il ne s'améliore jamais (offices.py)."""
    import offices
    offices.OBJETS.update(COMMUNS)
    offices.office()


def massif_fleuri():
    """massif rond bordé de pierres : feuillage serré, fleurs de deux hauteurs, une touffe haute au centre"""
    for i in range(13): a = TAU * i / 13; boule((.66 * math.cos(a), .47 * math.sin(a), .03), .12 + .02 * (i % 3), ('calcaire2', 'calcaire', 'calcaire4')[i % 3], 6, 4)
    prisme(galet(0, 0, .60, .42, 1, 14), -.02, .10, 'terre2', 'feuille2'); r = random.Random(4); touffe((0, .06, .26), .26, FEU, 3); [touffe((.36 * math.cos(a), .24 * math.sin(a), .16), .19, FEU, i) for i, a in enumerate(TAU * v / 6 for v in range(6))]
    for i in range(20):
        a, q = r.uniform(0, TAU), math.sqrt(r.random()); x, y = q * math.cos(a) * .52, q * math.sin(a) * .36; boule((x, y, .30 + .22 * (1 - q) + r.uniform(0, .05)), r.uniform(.055, .08), ('rose', 'citron', 'framboise', 'ivoire')[i % 4], 6, 4)


def bouees_():
    poteaux([(-.6, 0), (.6, 0)], 0, 1.5, s.C['bs'], .1); poutre((-.7, 0, 1.45), (.7, 0, 1.45), .09, .12, s.C['bo'])
    for i, (x, z) in enumerate(((-.38, .95), (.38, .95), (0, .5))): tube([(x + .3 * math.cos(TAU * j / 12), -.12, z + .3 * math.sin(TAU * j / 12)) for j in range(12)], .1, ('corail', 'jaune', 'turquoise')[i], 7, True, True)


def planches_():
    poteaux([(-.7, .1), (.7, .1)], 0, 1.1, s.C['bs'], .09); poutre((-.8, .1, 1.05), (.8, .1, 1.05), .08, .1, s.C['bo'])
    for i, m in enumerate(('corail', 'ivoire', 'turquoise')): extr([(x * .24, .05 + z * 2.0) for x, z in ((0, 0), (.8, .12), (1, .45), (.75, .8), (0, 1), (-.75, .8), (-1, .45), (-.8, .12))], .06, m, at=(-.5 + i * .5, -.08, 0), rot=(-8, 0, 0)); box((-.5 + i * .5, -.0, 1.0), (.05, .03, 1.6), 'jaune' if m != 'ivoire' else 'corail', rot=(-8, 0, 0), b=0)


def relief(h, retrait, mats, dessus, seed):
    """grande forme d'horizon : un massif principal, un épaulement et des éboulis, dans un rayon de 7 m"""
    massif([(6.0 * math.cos(TAU * i / 11), 4.9 * math.sin(TAU * i / 11)) for i in range(11)], h, 5, 5 * retrait, .5, mats, dessus, seed=seed, pas=2.6, bosse=.35, ressaut=.3)
    massif([(3.6 + 2.4 * math.cos(TAU * i / 8), -2.6 + 2.2 * math.sin(TAU * i / 8)) for i in range(8)], h * .5, 3, 2.2 * retrait, .35, mats, dessus, seed=seed + 1, pas=2.4, ressaut=.35)
    for i, (x, y, k) in enumerate(((-4.6, -3.6, 1.1), (-2.2, -5.4, .8), (1.0, -5.6, .6))): rocher((x, y, 0), k, k * .85, k * .8, mats, seed=seed + i)


def botte():
    box((0, 0, .32), (1.2, .7, .62), 'panneau2', b=.05); [box((x, 0, .32), (.05, .72, .64), 'ocre', b=0) for x in (-.3, .3)]; box((.1, .05, .85), (1.1, .65, .42), 'panneau3', b=.05)


def tonneau():
    loft([(0, .3, .3, 0), (.42, .38, .38, 0), (.84, .3, .3, 0)], 'bois', 12); [cyl((0, 0, z), .365, .06, 'anthracite', 12) for z in (.16, .6)]


COMMUNS = {
    'cactus-simple': lambda: cactus(2.9, 1),
    'palmier': lambda: palmier(4.2, 0), 'palmier-haut': lambda: palmier(5.4, 2), 'pin': lambda: sapin(3.8, 1), 'sapin': lambda: sapin(4.4, 0), 'feuillu': lambda: feuillu(3.9, 0), 'feuillu-rond': lambda: feuillu(3.2, 2),
    'fougere': lambda: fougere(0), 'hibiscus': lambda: buisson(.48, 0, 'framboise'), 'buisson': lambda: buisson(.5, 1), 'buisson-fleuri': lambda: buisson(.45, 2, 'citron'), 'herbes': lambda: herbes(0, 'citron', s=1.5),
    'rocher': lambda: rocher((0, 0, 0), .75, .6, .7, seed=3), 'massif': massif_fleuri, 'banc': lambda: banc(1.6, s.C['bo']), 'lampadaire': lambda: lampadaire(2.8), 'poubelle': poubelle, 'parasol': lambda: parasol(s.C['a'], 1.2, 2.3),
    'bouees': bouees_, 'planches': planches_, 'jardiniere': lambda: jardiniere(1.4, seed=2), 'drapeau': lambda: drapeau(s.C['a'], 4.0), 'fontaine': fontaine, 'souche': souche, 'rondins': rondins, 'tri': tri, 'velos': velos,
    # grands reliefs du lointain (ambiance.decor.repere) : rayon 7 m au sol, posés hors du terrain
    'mesa': lambda: relief(7.6, .34, ('ocre4', 'ocre2', 'ocre', 'terre2'), 'ocre3', 11), 'butte': lambda: relief(4.2, .8, ('vert', 'pin3', 'vert', 'pin2'), s.C['herbe'], 5), 'falaise': lambda: relief(8.6, .42, ('calcaire', 'calcaire2', 'calcaire3', 'calcaire4'), s.C['herbe'], 8),
    'pique-nique': pique_nique, 'botte': botte, 'tonneau': tonneau, 'totem': lambda: totem(s.C['totem'], (0, 0, 0), 1.2)}
TOUJOURS = {f'voiture-{i + 1}': (lambda m=m, k=k: voiture_du_parc(m, k)) for i, (m, k) in enumerate((('corail', 0), ('bleu', 1), ('ivoire', 2), ('jaune', 0), ('turquoise', 1), ('violet', 0)))}
TOUJOURS.update({'navette': navette, 'chantier': chantier, 'point-information': point_information, 'mecontent': mecontent, 'bouee': lambda: monture('bouee', s.C['a']), 'bouee-2': lambda: monture('bouee', s.C['c'])})


# ---------------------------------------------------------------- visiteurs articulés
HABITANTS = [('corail', 'nuit', 'peau', 'brun'), ('turquoise', 'anthracite', 'peau2', 'noir'), ('jaune', 'bleu', 'peau3', 'brun'), ('violet', 'nuit', 'peau', 'or_'), ('vert', 'bois', 'peau2', 'noir'), ('framboise', 'anthracite', 'peau3', 'brun')]


def membre_leger(j, m, peau, cheveux, une_piece):
    """tenue de bain : mêmes articulations que la tenue de ville"""
    if j == 'Chest':
        loft([(-.03, .15, .112, 0), (.06, .165, .122, 0), (.20, .19, .13, 0), (.29, .175, .118, 0), (.345, .085, .075, 0)], ([m] * 30 + [peau] * 10 + [m, peau]) if une_piece else peau, 10); cyl((0, 0, .33), .055, .09, peau, 7)
    elif j[:-1] in ('Shoulder', 'Elbow', 'Hand', ):
        membre(j, peau, m, peau, None, cheveux, False, None)
    elif j[:-1] == 'Leg':
        boule((0, 0, 0), .098, m, 7, 5); loft([(-.255, .070, .072, 0), (-.15, .082, .086, 0), (-.145, .098, .102, 0), (0, .1, .1, 0)], [peau] * 8 + [m] * 16 + [peau, m], 8)
    elif j[:-1] == 'Shin':
        loft([(-.262, .05, .052, 0), (-.06, .067, .071, .006), (.012, .07, .072, 0)], peau, 8)
    elif j[:-1] == 'Sole':
        P = arrondi(rect(-.055, .055, -.15, .07), .045, 2); prisme(P, -.106, -.045, peau, b=.02); cyl((0, .02, -.05), .05, .06, peau, 7)
    else:
        membre(j, m, m, peau, None, cheveux, False, None)


# Chaque jeu exporte uniquement la silhouette de son propre événement.
def _plateau(couleur, cabine=True):
    box((0,0,.39),(1.54,3.8,.26),'anthracite',b=.06,detail=0)
    box((0,0,.61),(1.62,3.94,.26),couleur,b=.07,detail=0)
    box((0,-.52,.766),(1.56,2.77,.09),'bois',b=.025,detail=0)
    if cabine:
        box((0,1.30,.98),(1.52,1.30,.70),couleur,b=.11,detail=0)
        box((0,1.22,1.56),(1.43,1.14,.72),'vitre',b=.09,detail=0)
        box((0,1.23,1.97),(1.60,1.34,.16),'ivoire',b=.06,detail=0)
        box((0,1.96,.89),(.67,.05,.22),'anthracite',b=.02)
    for q in (-1,1):
        for y in (-1.20,1.22):
            tube([(.58*q,y,.32),(.855*q,y,.32)],.32,'noir',12,False)
            tube([(.851*q,y,.32),(.88*q,y,.32)],.19,'argent',10,False)
            tube([(.88*q,y,.32),(.90*q,y,.32)],.095,couleur,8,False)
        if cabine:
            for y in (.70,1.74): box((.7*q,y,1.58),(.09,.09,.75),couleur,b=.018)
            box((.54*q,1.965,.95),(.29,.06,.17),'lueur',b=.03)
        box((.55*q,-1.975,.63),(.24,.04,.13),'rouge',b=.02)


def _anneau(x,y,z,r,ep,mat,debout=False):
    from math import tau, cos, sin
    points = []
    for i in range(18):
        dx,dy=r*cos(i*tau/18),r*sin(i*tau/18)
        points.append((x,y+dx,z+dy) if debout else (x+dx,y+dy,z))
    tube(points,ep,mat,8,True,True)


def bouees():
    _plateau('turquoise')
    for y in (-1.22,.034):
        cyl((0,y,.80),.058,1.52,'argent',8)
        for i,m in enumerate(('jaune','ivoire','corail','turquoise','jaune') if y<0 else ('corail','jaune','ivoire')):
            _anneau(0,y,.956+i*.315,.461,.159,m)
        boule((0,y,2.34),.091,'ivoire',8,4)
    for q in (-1,1):
        _anneau(.764*q,-.48,1.21,.346,.113,'corail',True)
        for dy,dz in ((.35,0),(-.35,0),(0,.35),(0,-.35)):
            box((.766*q,-.48+dy,1.21+dz),(.241,.185 if dy else .223,.185 if dz else .223),'ivoire',b=.05)


def parade():
    _plateau('corail',False)
    box((0,0,.91),(1.66,3.9,.38),'rouge',b=.06)
    for q in (-1,1):
        for i in range(11):
            boule((q*.823,-1.7+.34*i,.94),.077,'lueur',7,4)
        for y in (-1.64,1.64):
            cyl((q*.68,y,1),.065,1.08,'jaune',8)
            boule((q*.68,y,2.17),.132,'lueur',8,4)
        for i in range(9):
            y=(i-4)*.437
            m='corail' if i%2==0 else 'ivoire'
            box((q*.43,y,2.33),(1.015,.438,.16),m,rot=(0,q*28,0),b=.035,detail=0)
            boule((q*.849,y,2.08),.18,m,8,4,sq=(.54,1.23,1.03))
    for k in (-1,0,1):
        cyl((0,k*1.14,1.07),.05,1.51,'jaune',8)
        boule((0,k*1.14,1.48),.363,('turquoise','jaune','turquoise')[k+1],9,5,sq=(1,1,1.14))
    cyl((0,0,2.51),.038,.68,'argent',8)
    box((0,-.355,2.98),(.064,.72,.32),'jaune',b=.025)
    boule((0,0,3.19),.056,'lueur',8,4)


def cordee():
    _plateau('jaune')
    for q in (-1,1):
        box((q*.693,-.61,1.1),(.1,2.6,.64),'anthracite',b=.035)
        for y in (-1.74,.47): cyl((q*.66,y,1.15),.049,.91,'argent',8)
        tube([(q*.66,-1.75,2.06),(q*.66,.5,2.06)],.046,'argent',8)
        for i,m in enumerate(('turquoise','corail','jaune')):
            for j in range(3): _anneau(q*(.707+.061*j),-1.42+.81*i,1.696,.337,.045,m,True)
            box((q*.776,-1.42+.81*i,2.022),(.205,.143,.126),'anthracite',b=.02)
        for y in (-1.43,-.3):
            box((q*.289,y,1.29),(.535,.82,.96),'corail' if y< -1 else 'turquoise',b=.12)
            box((q*.29,y,1.46),(.558,.86,.12),'ivoire',b=.035)
    for y in (-1.74,.47): tube([(-.66,y,2.06),(.66,y,2.06)],.046,'argent',8)
    for q in (-1,1): tube([(q*.31,-1.93,2.18),(q*.31,1.62,2.18)],.073,'corail',8)
    for i in range(9): box((0,-1.77+i*.404,2.18),(.594,.082,.08),'argent',b=.015)


def recolte():
    _plateau('corail')
    for y in (-1.26,.012):
        for q in (-1,1):
            box((q*.38,y,.964),(.718,1.18,.34),'bois',b=.045)
            for k in (-1,1): box((q*.38,y,1+k*.11),(.753,1.22,.078),'jaune',b=.01)
            for j in (-1,0,1):
                boule((.38*q,y+.35*j,1.28),.211,'rouge' if q==1 else 'orange',8,5,sq=(1.34,1,1))
                cyl((.38*q,y+.35*j,1.45),.035,.13,'bois',6)
    for q in (-1,1):
        for y in (-1.81,.53): cyl((q*.718,y,.81),.047,1.32,'bois',7)
    for j in range(7):
        box(((j-3)*.258,-.67,2.16),(.259,2.74,.15),'ivoire' if j%2 else 'turquoise',b=.025,detail=0)


# Une extension de jeu peut enregistrer sa propre fabrique dans ce dictionnaire.
ESCALES = dict(bouees=bouees, parade=parade, cordee=cordee, recolte=recolte)


# Chaîne de production : ce qu'un visiteur emporte après l'atelier, tenu comme un ballon à droite de la tête.
def flocon(x, y, z, r, m, m2=None):
    """petit nuage rond et lisible de loin"""
    for dx, dy, dz, k in ((0, 0, .12, 1), (-.95, 0, -.12, .72), (.95, .05, -.1, .76), (-.35, -.3, -.22, .7), (.42, -.28, -.25, .66), (.1, .42, -.1, .7)):
        boule((x + dx * r, y + dy * r, z + dz * r), r * .74 * k, m if dz > -.2 or not m2 else m2, 10, 6)


def bien(b):
    m = b.get('matiere', {'vapeur': 'vitre2', 'nuage': 'nuage', 'couleur': 'rose'}[b['icone']])
    x, y, z = .36, .02, 1.98
    tube([(.27, -.08, 1.02), (.33, -.03, 1.4), (x, y, z - .2)], .012, 'corde', 5)
    if b['icone'] == 'vapeur':
        for k, r in enumerate((.13, .17, .12)): boule((x + (-.07, .03, -.02)[k], y, z - .14 + .17 * k), r, m, 9, 6)
    else:
        flocon(x, y, z, .27, m, b.get('ombre'))
