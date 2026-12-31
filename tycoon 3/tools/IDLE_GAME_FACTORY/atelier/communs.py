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
    cavalier=dict(LegL=(-48, 0, -26), LegR=(-48, 0, 26), ShinL=(52, 0, 0), ShinR=(52, 0, 0), ShoulderL=(-50, 0, 4), ShoulderR=(-50, 0, -4), ElbowL=(-40, 0, 0), ElbowR=(-40, 0, 0)))


@module
def voiture(m='corail', sorte=0):
    """2,96 m, capot vers +Y. sorte : 0 berline, 1 break à galerie, 2 van (modèle du grand parking Via Ferrata)"""
    van = sorte == 2; box((0, 0, .44), (1.48, 2.96, .40), m, b=.09, detail=0); box((0, 0, .27), (1.40, 2.86, .14), 'anthracite', b=0, detail=0)
    y0, y1, t0, t1, h = (-1.42, 1.02, -1.36, .72, 1.42) if van else (-1.36, .62, -1.22, .22, 1.10) if sorte else (-1.12, .62, -.78, .22, 1.08)
    if van: box((0, -.22, .72), (1.44, 2.44, .24), m, b=.05, detail=0)
    z0 = .82 if van else .62
    emit([(q * .66, y0, z0) for q in (-1, 1)] + [(q * .66, y1, z0) for q in (1, -1)] + [(q * .57, t0, h) for q in (-1, 1)] + [(q * .57, t1, h) for q in (1, -1)], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], 'vitre', detail=0)
    box((0, (t0 + t1) / 2, h + .03), (1.2, t1 - t0 + .06, .08), m if sorte != 2 else 'ivoire', b=.02, detail=0)
    for q in (-1, 1):
        box((q * .635, (t0 + t1) / 2 - .05, (z0 + h) / 2), (.06, .10, h - z0 + .02), m, rot=(0, -q * 11, 0), b=0, detail=0); box((q * .5, 1.485, .50), (.30, .03, .14), 'lueur', b=0, detail=0); box((q * .53, -1.485, .50), (.26, .03, .15), 'rouge', b=0, detail=0); box((q * .80, .52, .72), (.14, .10, .11), m, b=0)
        for d in (-.92, .94): tube([(q * .56, d, .28), (q * .76, d, .28)], .28, 'noir', 10, False); tube([(q * .755, d, .28), (q * .775, d, .28)], .14, 'argent', 7, False)
    box((0, 1.485, .40), (.66, .03, .10), 'noir', b=0)
    if sorte == 1:
        for q in (-1, 1): box((q * .48, -.5, h + .11), (.05, 1.3, .05), 'anthracite', b=0)
        box((-.18, -.5, h + .19), (.5, 1.15, .14), 'corail2' if m != 'corail' else 'jaune', b=.03)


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
    """minibus du parc, 6,2 m, capot vers +Y"""
    a, b = s.C['b'], s.C['a']; prisme(arrondi(rect(-1.0, 1.0, -3.1, 3.1), .35, 4), .35, 1.25, a, b=.04); prisme(arrondi(rect(-.95, .95, -3.0, 2.95), .3, 4), 1.25, 2.0, 'vitre'); prisme(arrondi(rect(-1.0, 1.0, -3.1, 3.05), .35, 4), 2.0, 2.22, 'ivoire', b=.08)
    [box((q * .97, y, 1.62), (.07, .12, .78), 'ivoire', b=0, detail=0) for q in (-1, 1) for y in (-2.4, -1.2, 0, 1.2, 2.3)]; box((0, 0, .95), (2.03, 5.6, .16), b, b=0, detail=0); box((0, 3.06, 2.1), (1.2, .1, .2), 'lueur', b=0)
    for q in (-1, 1):
        box((q * .65, 3.09, .72), (.32, .05, .18), 'lueur', b=0, detail=0); box((q * .7, -3.09, .72), (.28, .05, .18), 'rouge', b=0, detail=0)
        for y in (-1.95, 1.95): tube([(q * .82, y, .38), (q * 1.03, y, .38)], .38, 'noir', 12, False); tube([(q * 1.02, y, .38), (q * 1.045, y, .38)], .2, 'argent', 8, False)
    box((0, 3.1, .5), (1.5, .06, .16), 'anthracite', b=0)


def chantier():
    """petite grue et matériel, posés pendant les travaux"""
    treillis((0, 0, .0), (0, 0.01, 4.4), .5, 'jaune', .07, 7) if False else [poutre((x, y, 0), (x, y, 4.2), .08, .08, 'jaune') for x in (-.28, .28) for y in (-.28, .28)]
    for i in range(6): [poutre((x0, y0, .1 + i * .7), (x1, y1, .8 + i * .7), .05, .05, 'or_') for x0, y0, x1, y1 in ((-.28, -.28, .28, -.28), (.28, -.28, .28, .28))]
    box((0, 0, .12), (1.3, 1.3, .24), 'beton2'); box((0, -.1, 4.45), (.7, .8, .55), 'corail', b=.04); box((0, -.52, 4.5), (.5, .04, .34), 'vitre', b=0)
    poutre((-1.3, 0, 4.8), (3.4, 0, 4.8), .16, .2, 'jaune'); box((-1.2, 0, 4.6), (.6, .5, .5), 'beton3'); tube([(2.7, 0, 4.7), (2.7, 0, 2.6)], .02, 'noir', 4); [box((2.7, 0, 2.45 - i * .12), (.9, .3, .1), 'clair', b=0, detail=0) for i in range(3)]
    for i in range(3): box((1.6, -1.2 + .02 * i, .12 + i * .16), (1.6, .35, .13), 'clair', b=0, detail=0)
    [cyl((-1.5, -1.0 + i * .6, 0), .26, .7, ('corail', 'bleu')[i % 2], 10) for i in range(2)]


def point_information():
    """Pavillon compact d’accueil, dans la palette du lieu et face à l’arrivée."""
    accent = s.C['a']
    box((0, 0, .06), (3.24, 2.48, .12), 'beton', b=.04)
    box((0, .98, 1.10), (2.92, .18, 1.96), 'ivoire', b=.03)
    poteaux([(x, y) for x in (-1.38, 1.38) for y in (-.96, .96)], .12, 2.13, s.C['bs'], .14)
    box((0, -.99, .61), (2.68, .42, .98), 'ivoire', b=.04)
    box((0, -1.02, 1.11), (2.74, .52, .12), accent, b=.025)
    box((0, 0, 2.23), (3.40, 2.62, .20), accent, b=.055)
    enseigne('INFO', 1.48, .34, 'nuit', 'ivoire', at=(0, -1.28, 2.00))
    cyl((0, 0, 2.327), .65, .046, 'bleu', 16)
    box((0, -.10, 2.385), (.17, .50, .030), 'ivoire', b=.012)
    box((0, .246, 2.385), (.17, .14, .030), 'ivoire', b=.012)


def massif_fleuri():
    prisme(galet(0, 0, .62, .42, 1, 14), -.02, .12, 'sable', 'terre2', b=.03); r = random.Random(4)
    for i in range(14):
        a, q = r.uniform(0, TAU), math.sqrt(r.random()) * .45; x, y = q * math.cos(a) * 1.15, q * math.sin(a) * .8; cyl((x, y, .1), .02, .2, 'feuille2', 4); boule((x, y, .34), .085, ('rose', 'citron', 'framboise', 'ivoire')[i % 4], 6, 4)
        boule((x + .06, y, .16), .09, 'feuille', 5, 3)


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
