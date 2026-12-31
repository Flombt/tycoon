"""Ce qui fait un karting : les karts de location, la tenue des pilotes, le camion de l'écurie et la campagne autour."""
import communs
import gabarits as G
import kit
from gabarits import *


def sprint(m):
    """kart de location, regard vers -Y, assise à 55 cm comme toutes les montures de l'atelier"""
    prisme(arrondi(rect(-.40, .40, -.60, .72), .14, 3), .10, .20, 'nuit')
    prisme([(-.50, -.58), (-.33, -.93), (.33, -.93), (.50, -.58)], .10, .33, m, b=.05); box((0, -.70, .40), (.30, .34, .05), 'ivoire', rot=(16, 0, 0), b=0)
    for sg in (-1, 1):
        bloc(sg * .50 - .10, sg * .50 + .10, -.30, .34, .11, .36, m, b=.05)
        for y in (-.56, .54):
            tube([(sg * .40, y, .19), (sg * .59, y, .19)], .19, 'noir', 12, False); tube([(sg * .585, y, .19), (sg * .605, y, .19)], .10, 'jaune', 8, False)
    box((0, .40, .60), (.48, .11, .46), 'anthracite', rot=(-12, 0, 0), b=.04); box((0, .12, .36), (.50, .52, .16), 'anthracite', b=.04)
    box((.30, .60, .36), (.26, .26, .26), 'argent', b=.03); box((0, .82, .26), (.96, .08, .16), m, b=.03)
    tube([(0, -.42, .30), (0, -.30, .58)], .03, 'argent', 6); tube([(-.17, -.30, .60), (.17, -.30, .60)], .04, 'noir', 7)


COULEURS = {'kart': 'rouge', 'kart-violet': 'violet', 'kart-jaune': 'jaune'}
_monture = G.monture


@module
def _sprint(m): sprint(m)


def monture(sorte='cheval', m='corail', **k):
    return _sprint(COULEURS[sorte], **k) if sorte in COULEURS else _monture(sorte, m, **k)


G.monture = monture


def table_ronde(m='corail', nap='creme', ch=4, par=None, at=(0, 0, 0), **k):
    """le parasol est une pièce à part : on contourne la table, on passe sous la toile"""
    _table(m, nap, ch, None, at=at, **k)
    if par: kit.parasol(par, at=at)


_table = kit.table_ronde
G.table_ronde = table_ronde
for nom, m in COULEURS.items(): communs.TOUJOURS[nom] = lambda m=m: _sprint(m)


# ---------------------------------------------------------------- la tenue remise au guichet
_membre = kit.membre


def membre(j, haut, bas, peau, casque, cheveux, baudrier, gilet):
    """casque intégral à visière et combinaison à bande ; les autres personnages gardent leur tenue"""
    if not casque: return _membre(j, haut, bas, peau, casque, cheveux, baudrier, gilet)
    if j == 'Neck':
        boule((0, .005, .19), .215, casque, 14, 9, (1, 1.08, 1.02)); boule((0, -.055, .205), .185, 'nuit', 12, 7, (1.02, 1, .5)); box((0, -.175, .085), (.21, .11, .09), casque, b=.03); box((0, .01, .40), (.05, .30, .03), 'ivoire', b=0)
    elif j == 'Chest':
        loft([(-.03, .152, .114, 0), (.06, .168, .125, 0), (.20, .195, .135, 0), (.29, .178, .12, 0), (.345, .085, .075, 0)], casque, 10); loft([(.10, .186, .139, 0), (.17, .2, .143, 0)], 'ivoire', 10); cyl((0, 0, .33), .06, .07, casque, 7)
    elif j == 'Hip': loft([(-.10, .10, .085, 0), (-.04, .165, .125, 0), (.05, .165, .125, 0), (.09, .15, .115, 0)], 'nuit', 9)
    elif j[:-1] == 'Shoulder': boule((0, 0, -.005), .08, casque, 7, 5); loft([(-.20, .055, .055, 0), (0, .076, .074, 0)], casque, 7)
    elif j[:-1] == 'Elbow': loft([(-.185, .046, .046, 0), (.01, .057, .057, 0)], casque, 7)
    elif j[:-1] == 'Hand': boule((0, -.004, -.035), .06, 'noir', 7, 5, (.85, 1, 1.1))
    elif j[:-1] == 'Leg': boule((0, 0, 0), .098, 'nuit', 7, 5); loft([(-.255, .072, .074, 0), (0, .1, .1, 0)], 'nuit', 8)
    elif j[:-1] == 'Shin': loft([(-.262, .054, .056, 0), (.012, .073, .075, 0)], 'nuit', 8)
    else: _membre(j, haut, bas, peau, casque, cheveux, baudrier, gilet)


kit.membre = membre


# ---------------------------------------------------------------- la visite : le camion d'une écurie et son kart
def camion():
    communs._plateau('rouge'); _sprint('jaune', at=(0, -.72, .812), yaw=180)
    for sg in (-1, 1):
        for y in (-1.80, .52): cyl((sg * .70, y, .80), .045, 1.30, 'argent', 7)
        poutre((sg * .70, -1.80, 2.10), (sg * .70, .52, 2.10), .09, .09, 'argent', 0)
    for i in range(6):
        for j in range(7): box(((i - 2.5) * .262, -1.80 + (j + .5) * .335, 2.18), (.262, .335, .07), 'ivoire' if (i + j) % 2 else 'noir', b=0, detail=0)
    for x in (-.45, .45): cyl((x, .33, .81), .27, .5, 'noir', 12)
    box((0, 1.23, 2.12), (1.1, .5, .16), 'jaune', b=.05)


communs.ESCALES['camion-ecurie'] = camion


# ---------------------------------------------------------------- la campagne
def cypres(h=4.6, seed=0):
    cyl((0, 0, 0), .11, .5, 'tronc', 7); r = random.Random(seed); S = [(.28, .22), (.12 * h, .46), (.35 * h, .56), (.62 * h, .44), (.85 * h, .22), (h, .03)]
    loft([(z, q * r.uniform(.93, 1.07), q * r.uniform(.93, 1.07), 0) for z, q in S], ['sapin' if (i // 9 + i) % 3 else 'pin' for i in range(45)] + ['sapin'] * 2, 9, False)


def olivier(seed=0):
    tube(crv([(0, 0, 0), (.12, .03, .55), (-.03, 0, 1.1), (.1, 0, 1.5)], 6), [.2, .16, .14, .13, .11, .1, .08], 'tronc2', 7)
    for x, y, z, q in ((.45, .1, 1.75, .62), (-.5, -.1, 1.7, .6), (0, .35, 2.05, .62), (.05, -.4, 1.85, .55)): boule((x, y, z), q, 'mousse' if x > 0 else 'feuille3', 8, 5, (1, 1, .78))


def lavande():
    for k in range(7): x, y = .27 * math.cos(k * 2.4), .24 * math.sin(k * 2.4); h = .34 + .05 * (k % 4); boule((x, y, h), .12, 'violet' if k % 3 else 'rose', 6, 4, (1, 1, 1.6))
    boule((0, 0, .14), .32, 'feuille2', 8, 4, (1, 1, .8))


def rang_lavande():
    from trace import rang
    rang(-1.1, 1.1, -.45, 1); rang(-1.0, 1.15, .45, 2)


def damier():
    cyl((0, 0, 0), .05, 3.3, 'argent', 7)
    for i in range(5):
        for j in range(3): box((.16 + i * .24, 0, 2.45 + j * .24), (.24, .03, .24), 'ivoire' if (i + j) % 2 else 'noir', b=0, detail=0)


def pile():
    from trace import pile_pneus
    pile_pneus('noir', 3, at=(-.3, 0, 0)); pile_pneus('rouge', 2, at=(.32, .1, 0)); pile_pneus('ivoire', 1, at=(.05, -.5, 0))


def bidon():
    for x, y, m in ((-.27, 0, 'jaune'), (.3, .08, 'rouge')):
        cyl((x, y, 0), .26, .78, m, 12); cyl((x, y, .24), .275, .05, 'nuit', 12); cyl((x, y, .52), .275, .05, 'nuit', 12)


def borie():
    """cabane de pierre sèche sur sa butte, le repère des plateaux"""
    communs.relief(6.2, .5, ('calcaire', 'sable', 'calcaire2', 'terre'), 'mousse', 5)


@module
def sapin(h, k):      # le conifère du thème est un cyprès ; le nom reste celui d'une plante pour les contrôles
    cypres(h, k)


@module
def fougere(k):
    lavande()


G.VEGETAUX['sapin'] = lambda t, k, at, yaw: sapin(min(4.2, t * 1.15), k, at=at)
G.VEGETAUX['fougere'] = lambda t, k, at, yaw: fougere(k, at=at, yaw=yaw)
communs.COMMUNS.update({'cypres': cypres, 'cypres-haut': lambda: cypres(5.8, 2), 'olivier': olivier, 'lavande': lavande, 'rang-lavande': rang_lavande,
                        'drapeau-damier': damier, 'pile-pneus': pile, 'bidon': bidon, 'borie': borie})
