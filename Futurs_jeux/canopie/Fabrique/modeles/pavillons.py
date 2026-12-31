"""Pavillons et manège de Canopée des Aigles.

Les visiteurs circulent sur le parvis, devant les comptoirs et les cabines.
Le manège a un socle fixe praticable et une toiture mobile au-dessus des têtes :
les passagers tournent autour du mât sans traverser une pièce mobile au sol.
"""
import math

import gabarits as G
from gabarits import gabarit, part, place, mobile, employe, s


TAU = math.tau


def _rang(k, largeur):
    if k <= 1:
        return [0.0]
    pas = min(1.35, (largeur - 1.2) / (k - 1))
    return [(i - (k - 1) / 2) * pas for i in range(k)]


def _parvis(n, role):
    """Un comptoir ou des cabines au fond, jamais sur les allées de visite."""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    # La largeur reste inférieure à l'emprise : le couloir de sortie à droite
    # conserve au moins 65 cm entre le mur et l'axe du visiteur.
    w = max(2.8, min(l - 2.4, 2.5 + 1.02 * k + .28 * n))
    if role == 'entrance':
        # L'allée 3–11 du plan passe à x=3,5 m dans cette parcelle.
        w = min(w, 5.6)
    H = (1.95, 2.20, 2.45, 2.70, 2.95)[n - 1]
    H = min(H, s.h - 1.0)
    fond = p / 2 - .55
    comptoir = F + 2.55
    hauteur_cabine = H - .15
    xs = _rang(k, w)
    ride_y = comptoir - 1.25
    front = F + .15
    droite = l / 2 - .55

    with part('Pavillon en bois'):
        # Mur de fond et deux pignons, tous derrière les places.
        G.box((0, fond - .22, H / 2), (w, .44, H), C['bo'], b=.025)
        for sg in (-1, 1):
            G.box((sg * (w / 2 - .12), (comptoir + fond) / 2, H / 2),
                  (.24, fond - comptoir, H), C['bm'], b=.018)
        # Toit large mais au-dessus du gabarit de circulation.
        G.box((0, (comptoir + fond) / 2, H + .14),
              (w + .42, fond - comptoir + .55, .28), C['toit'], b=.035)
        G.box((0, comptoir - .10, H - .10), (w + .18, .40, .34), C['bs'], b=.018)

    if role == 'toilet':
        # Des cabines ouvertes vers le parvis ; les cloisons sont derrière le point de visite.
        for i, x in enumerate(xs):
            with part('Cabine %d' % (i + 1)):
                for sg in (-1, 1):
                    G.box((x + sg * .43, (comptoir + fond) / 2, hauteur_cabine / 2),
                          (.09, fond - comptoir, hauteur_cabine), C['bo'], b=.012)
                G.box((x, fond - .48, hauteur_cabine / 2), (.86, .10, hauteur_cabine), C['bm'], b=.012)
                G.box((x, comptoir + .12, .32), (.52, .48, .64), 'ivoire', b=.045)
                G.box((x, comptoir + .02, hauteur_cabine - .22), (.86, .08, .30), C['a'], b=.012)
    else:
        with part('Comptoir'):
            G.box((0, comptoir, .55), (w, .72, 1.10), C['bo'], b=.035)
            G.box((0, comptoir, 1.10), (w + .08, .76, .12), 'ivoire', b=.018)
            for i, x in enumerate(xs):
                G.box((x, comptoir - .36, .82), (.42, .06, .34), C['nuit'], b=.012)
                G.box((x, comptoir - .40, .84), (.30, .025, .20), C['a'] if i % 2 else C['b'], b=.008)

    # Enseigne posée sur le toit : les festons de l'auvent ne la masquent plus.
    with part('Enseigne du parc'):
        G.enseigne(s.i['titre'].upper()[:22], min(w - .35, 5.4), .46, C['nuit'], lum=n >= 4,
                   at=(0, comptoir - .20, H + .50))

    # Le toit change franchement à chaque palier : auvent, tour, puis couronne.
    with part('Toiture des niveaux'):
        if n >= 2:
            G.toile(-w / 2 - .12, w / 2 + .12, comptoir - .82, comptoir - .18,
                    H - .18, H + .02, C['a'], pas=.48)
            # Équerres reliant l'auvent aux pignons, sans empiéter sur le parvis.
            for sg in (-1, 1):
                G.tube([(sg * (w / 2 - .12), comptoir + .08, H - .10),
                        (sg * (w / 2 + .12), comptoir - .80, H - .18)],
                       .035, C['bs'], 6)
        if n >= 3:
            for sg in (-1, 1):
                G.cyl((sg * (w / 2 - .18), fond - .18, H + .28), .10, .62 + .12 * n, C['bs'], 8)
                G.boule((sg * (w / 2 - .18), fond - .18, H + .94 + .12 * n), .14, C['a'], 8, 5)
        if n >= 4 and s.h >= 5.5:
            G.chapiteau(0, (comptoir + fond) / 2, min(1.05, w * .18), H + .28,
                        .72 + .12 * n, C['a'], C['b'], n=12, bord=.25)
        if n == 5 and s.h >= 5.5:
            G.cyl((0, fond - .12, H + .28), .035, .97, C['bs'], 8)
            G.fanion(0, fond - .12, H + 1.25, C['c'])

    # Jardinières rétro, hors des trajets et des murs. À l’entrée, la droite
    # est réservée au couloir de sortie vers le parc.
    for sg in (-1, 1):
        if role == 'entrance' and sg > 0:
            continue
        with part('Jardinière'):
            G.jardiniere(.58, .36, .30, seed=sg > 0, fleur=('rose', 'citron')[sg > 0],
                         m=C['bo'], at=(sg * (l / 2 - .38), fond - .10, 0))

    employe(0, fond - .55, 0, cap=180)

    for i, x in enumerate(xs):
        acces = [(x, front, 0)]
        if role == 'entrance':
            # Après le guichet, le visiteur file par le couloir droit vers le parc.
            sortie = [(droite, front, 0), (droite, fond - .20, 0)]
            place((x, ride_y, 0), acces, sortie, cap=0, mode='guichet', vers_parc=True)
        else:
            mode = 'cabine' if role == 'toilet' else 'poste' if role in ('rest', 'food') else 'guichet'
            place((x, ride_y, 0), acces, [(x, front, 0)], cap=180 if role == 'toilet' else 0,
                  mode=mode, pose='debout')


@gabarit('pavillon-canopie')
def pavillon_canopie(n):
    _parvis(n, s.i['role'])


@gabarit('manege-canopie')
def manege_canopie(n):
    """Carrousel des Aigles : socle fixe, mât fixe, toit mobile au-dessus."""
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k
    f = (.66, .76, .86, .94, 1)[n - 1]
    r = (min(l, p) / 2 - 1.05) * f
    cy = p / 2 - 1.05 - r
    H = (3.40, 3.80, 4.20, 4.60, 5.00)[n - 1]
    H = min(H, s.h - 1.0)
    rayon_visite = r - .55

    # Socle au ras du sol : les pieds restent à zéro, sans marche fictive.
    with part('Sol'):
        G.cyl((0, cy, -.05), r + .45, .06, C['bo'], 32)
    with part('Mât fixe'):
        G.cyl((0, cy, .01), .25, H - .01, C['bo'], 12)
        G.enseigne('TOUPIE DES AIGLES', 2.8, .42, C['nuit'], lum=n >= 4,
                   at=(0, cy - .30, H - .55))

    # Toiture et sièges tournent ensemble. La toiture repose sur le mât par un
    # contact en H, au-dessus du gabarit de 1,55 m des visiteurs.
    tours = 3
    with mobile('plateau', 'rotation', (0, cy, 0), tours):
        toit = (C['a'], C['b'], C['c'], C['a'], C['b'])[n - 1]
        finial = (C['b'], C['c'], C['a'], C['c'], C['a'])[n - 1]
        # La toiture couvre les passagers une fois assis sur les tabourets.
        rayon_toit = max(1.15, rayon_visite - .40)
        G.cyl((0, cy, H), rayon_toit, .34, toit, 32, r2=.42)
        G.cyl((0, cy, H + .34), .42, .24, finial, 16, r2=.18)
        for j in range(12):
            a = TAU * j / 12
            G.boule(((rayon_toit - .08) * math.cos(a), cy + (rayon_toit - .08) * math.sin(a), H + .05),
                    .075, C['c'] if j % 2 else 'lueur', 7, 4)
        # Les tabourets sont décalés vers l'intérieur : le trajet de marche reste
        # sur le bord, puis le runtime replace les passagers assis sur ces sièges.
        for i in range(k):
            a = -math.pi / 2 + TAU * (i + .5) / k
            sr = rayon_visite - .65
            G.cyl((sr * math.cos(a), cy + sr * math.sin(a), .01), .24, .42,
                  C['bo'] if i % 2 else C['bm'], 10)
            G.cyl((sr * math.cos(a), cy + sr * math.sin(a), .43), .28, .07,
                  toit, 10)

    # Les arcs restent sur le socle ou à son bord ; aucun poteau ne coupe l'accès.
    for i in range(k):
        a = -math.pi / 2 + TAU * (i + .5) / k
        T = [(rayon_visite * math.cos(a + TAU * tours * j / (32 * tours)),
              cy + rayon_visite * math.sin(a + TAU * tours * j / (32 * tours)), 0)
             for j in range(32 * tours + 1)]
        acces, sortie = G.allees_manege(a, r + .75, r + .25, cy)
        place(T, acces, sortie, pose='debout', mode='manege')
        # Décalage radial du siège une fois embarqué : .65 m vers le mât.
        G.PLACES[-1]['seatOffset'] = .65

    employe(-r * .20, cy - r - .55, 0, cap=180)
