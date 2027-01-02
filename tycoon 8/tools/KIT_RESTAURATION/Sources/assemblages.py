"""Kit restauration : les trois bâtiments, décrits par des poses de pièces et des repères.
Aucune géométrie ici. Le pivot commun est au centre de l'emprise réservée, sur la ligne des comptoirs.

Colonnes de travées : x = -4, 0, 4. Rangs : y = 2 et 6. Cour de terrasse : (0, -4). Parvis : y de -8 à 0."""
import math
from noyau import TRAME, DEMI, SOL, CHEMIN, PLAN_TOIT, REHAUSSE

EMPRISE = (-7.0, 7.0, -8.5, 8.5)             # réservée dès le kiosque, débords de toit compris
ENTREES = {'01': (-4.75, -8.0), '02': (4.75, -8.0)}   # la seconde ne sert qu'à la halle
SORTIE = (-1.0, -8.0)
PAS_FILE = .72                               # même pas que les files des jeux
FILE = 8                                     # commande comprise
BATIMENTS = ('Kiosque', 'Restaurant', 'Halle')
COTES = {'S': (0, -1, 0), 'E': (1, 0, 90), 'N': (0, 1, 180), 'O': (-1, 0, 270)}

class Plan:
    def __init__(s, nom, hab):
        s.nom, s.hab = nom, hab
        s.poses, s.reperes, s.assises, s.files = [], {}, [], []
        s.poteaux, s.aretes, s.travees = set(), set(), []

    # -------------------------------------------------------------- pose
    def pose(s, piece, x, y, z=0., yaw=0., groupe='Structure'):
        s.poses.append((piece, (x, y, z), yaw % 360, groupe))
    def repere(s, nom, x, y, z=0., cap=0.):
        assert nom not in s.reperes, nom
        s.reperes[nom] = (x, y, z, cap % 360)
    def local(s, x, y, yaw, dx, dy):
        c, n = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        return x + dx * c - dy * n, y + dx * n + dy * c
    def bord(s, piece, x, y, cote, z=0., groupe='Facades'):
        """Pièce à pivot de bord sur un côté de la travée centrée en (x, y)."""
        a, b, yaw = COTES[cote]
        s.pose(piece, x + a * DEMI, y + b * DEMI, z, yaw, groupe)

    # -------------------------------------------------------------- structure
    def travee(s, x, y, sol='Dalle_4x4'):
        """Module répétable. Les poteaux et les poutres communs à deux travées ne sont posés qu'une fois."""
        s.travees.append((x, y))
        s.pose(sol, x, y)
        for a in (-1, 1):
            for b in (-1, 1):
                n = (x + a * DEMI, y + b * DEMI)
                if n not in s.poteaux:
                    s.poteaux.add(n); s.pose('Poteau', *n)
        for c, (a, b, yaw) in COTES.items():
            m = (x + a * DEMI, y + b * DEMI)
            if m not in s.aretes:
                s.aretes.add(m); s.pose('Poutre_4', *m, 0, yaw % 180)

    def toiture(s, couverture, x0, y0, long, large=1, axe='X', z=0., murs=()):
        """Couvre long x large travées, faîtage selon l'axe, et ferme seule tous les bords.
        (x0, y0) : centre du bloc. murs : côtés locaux 'S' ou 'N' adossés à une rehausse."""
        suite = [couverture] * long if isinstance(couverture, str) else couverture     # une couverture par travée au besoin
        fam = 'Toile' if suite[0].startswith('Couverture') else '2P'
        yaw = 0 if axe == 'X' else 90
        def pl(piece, dx, dy, rot):
            s.pose(piece, *s.local(x0, y0, yaw, dx, dy), z, yaw + rot, 'Toiture')
        L, l = long * DEMI, large * DEMI
        for i in range(long):
            dx = -L + DEMI + i * TRAME
            for j in range(large):
                pl(suite[i], dx, -l + DEMI + j * TRAME, 0)
                if j:
                    pl(f'Cheneau_{fam}_4', dx, -l + j * TRAME, 0)
            for cote, dy, rot in (('S', -l, 0), ('N', l, 180)):
                pl(f'Solin_{fam}_4' if cote in murs else f'Rive_Egout_{fam}_4', dx, dy, rot)
        for j in range(large):
            dy = -l + DEMI + j * TRAME
            pl(f'Pignon_{fam}_4', L, dy, 90); pl(f'Pignon_{fam}_4', -L, dy, 270)
        for j in range(1, large):
            pl(f'Cheneau_Fin_{fam}', L, -l + j * TRAME, 0); pl(f'Cheneau_Fin_{fam}', -L, -l + j * TRAME, 180)
        # angles : à droite puis à gauche de chaque rive d'égout, vue de l'extérieur
        if 'S' not in murs:
            pl(f'Angle_Rive_{fam}_D', L, -l, 0); pl(f'Angle_Rive_{fam}_G', -L, -l, 0)
        if 'N' not in murs:
            pl(f'Angle_Rive_{fam}_D', -L, l, 180); pl(f'Angle_Rive_{fam}_G', L, l, 180)

    def rehausse(s, x, y0, rangs):
        """Surélève une nef d'une travée de large et de plusieurs rangs de profondeur."""
        for r in range(rangs + 1):
            for a in (-1, 1):
                s.pose('Rehausse_Poteau', x + a * DEMI, y0 - DEMI + r * TRAME, groupe='Toiture')
        for r in range(rangs):
            for c in 'EO':
                s.bord('Rehausse_4', x, y0 + r * TRAME, c, groupe='Toiture')
        s.bord('Rehausse_4', x, y0, 'S', groupe='Toiture'); s.bord('Rehausse_4', x, y0 + (rangs - 1) * TRAME, 'N', groupe='Toiture')

    # -------------------------------------------------------------- service
    def comptoir(s, num, x, sens, motif):
        """Baie de service au sud de la travée x. sens = -1 : commande à gauche du présentoir."""
        st = s.hab
        s.bord(f'Facade_Baie_{st}_4', x, DEMI, 'S')
        xc, xp = x + sens * .75, x - sens * .75
        s.pose('Comptoir_Droit_1m5', xc, 0, SOL, groupe='Service'); s.pose('Presentoir_1m5', xp, 0, SOL, groupe='Service')
        s.pose('Caisse', xc + sens * .35, .02, SOL + 1.02, groupe='Service')
        s.pose('Auvent_Toile_4', x, 0, groupe='Toiture')
        s.enseigne(x, 0, motif)
        s.repere(f'R_Commande_{num}', xc, -.90, CHEMIN, 0)
        s.repere(f'R_Service_{num}', xc, .78, SOL, 180)
        places = [(xc, -.90 - PAS_FILE * i) for i in range(FILE)]
        for i, (a, b) in enumerate(places[1:-1], 2):
            s.repere(f'R_File_{num}_Place_{i:02d}', a, b, CHEMIN, 0)
        s.repere(f'R_File_{num}_Debut', *places[-1], CHEMIN, 0)
        s.files.append({'num': num, 'places': places})
    def enseigne(s, x, y, motif, z=0.):
        s.pose('Enseigne_Support', x, y, z, 0, 'Service')
        s.pose(f'Enseigne_Panneau_{s.hab}', x, y - .60, z + 3.08, 0, 'Service')
        s.pose(motif, x, y - .68, z + 3.08, 0, 'Service')
    def cheminee(s, x, y, yaw=0):
        s.pose('Cheminee_Refuge', x, y, PLAN_TOIT + .10 + .8 + .18, yaw, 'Toiture')
    def cuisine(s, x):
        """Plan de travail en L au fond à gauche. Le module d'angle est retourné, façades contre les murs."""
        s.pose('Comptoir_Angle', x - 1.48, 3.48, SOL, 180, 'Service')
        s.pose('Comptoir_Droit_1m5', x - .33, 3.48, SOL, 0, 'Service')
        s.pose('Comptoir_Droit_1m5', x - 1.48, 2.33, SOL, 90, 'Service')

    # -------------------------------------------------------------- places assises
    def table(s, ident, x, y, parasol=False):
        s.pose('Table_Carree', x, y, SOL, groupe='Mobilier')
        for lettre, dx, dy, cap in (('A', 0, -.5, 0), ('B', .5, 0, 270), ('C', 0, .5, 180), ('D', -.5, 0, 90)):
            s.pose('Chaise', x + dx, y + dy, SOL, -cap, 'Mobilier')
            s.assise(f'{ident}_{lettre}', x + dx, y + dy, cap, 'chaise')
        if parasol:
            s.pose('Parasol', x, y, SOL, groupe='Terrasse')
    def table_longue(s, ident, x, y):
        s.pose('Table_Longue_2m4', x, y, SOL, groupe='Mobilier')
        for k, cap, lettres in ((-1, 90, 'ABCD'), (1, 270, 'EFGH')):
            s.pose('Banc_2m4', x + k * .60, y, SOL, -cap, 'Mobilier')
            for i, l in enumerate(lettres):
                dx, dy = s.local(0, 0, -cap, -.9 + .6 * i, 0)
                s.assise(f'{ident}_{l}', x + k * .60 + dx, y + dy, cap, 'banc')
    def assise(s, ident, x, y, cap, sorte):
        s.assises.append(ident)
        s.repere(f'R_Assise_{ident}', x, y, SOL + .45, cap)

def plan(nom, hab):
    p = Plan(nom, hab)
    st, refuge = hab, hab == 'Refuge'
    n = BATIMENTS.index(nom)
    p.repere('R_Pivot', 0, 0)
    for k, (x, y) in ENTREES.items():
        p.repere(f'R_Entree_{k}', x, y, CHEMIN, 0)
    p.repere('R_Sortie_01', *SORTIE, CHEMIN, 180)
    p.repere('R_Emprise_Min', EMPRISE[0], EMPRISE[2]); p.repere('R_Emprise_Max', EMPRISE[1], EMPRISE[3])

    # parvis : une seule nappe de dalles jointives, agrandie avec le bâtiment
    cases = {(x, y) for x in (-5, -3) for y in (-7, -5, -3, -1)} | {(x, y) for x in (-1, 1) for y in (-7, -1)}
    if n >= 1:
        cases |= {(x, -1) for x in (3, 5)}
    if n == 2:
        cases |= {(x, y) for x in (3, 5) for y in (-7, -5, -3, -1)}
    for x, y in sorted(cases):
        p.pose('Chemin_2x2', x, y, groupe='Terrasse')

    # terrasse du kiosque, conservée partout : tables T01 et T02
    p.pose('Plancher_4x4', 0, -4, groupe='Terrasse')
    p.table('T01', 1.1, -5.02, True); p.table('T02', 1.1, -2.98, True)
    for y in (-5, -3):
        p.pose('Garde_Corps_2', 2, y, 0, 90, 'Terrasse')
    p.pose('Garde_Corps_Fin', 2, -2, 0, 0, 'Terrasse')
    p.pose('Garde_Corps_2', 1, -6, 0, 0, 'Terrasse')
    p.pose('Jardiniere_1', 1.05, -6.30, CHEMIN, 0, 'Terrasse')
    p.repere('R_Passage_Terrasse', -1, -2, SOL, 180)
    p.repere('R_Passage_Sortie', -1, -6, SOL, 180)

    # comptoir 1, au même endroit partout
    motif1 = 'Motif_Couverts' if refuge else 'Motif_Glace'
    p.comptoir('01', -4, -1, motif1)
    p.cuisine(-4)
    p.repere('R_Passage_Tables_01', -2, -.95, CHEMIN, 90)

    if n == 0:
        p.travee(-4, 2)
        p.bord(f'Facade_Porte_Service_{st}_4', -4, 2, 'N')
        p.bord('Facade_Pleine_Refuge_4' if refuge else 'Facade_Vitree_Aqua_4', -4, 2, 'O')
        p.bord('Facade_Vitree_Refuge_4' if refuge else 'Facade_Muret_Aqua_4', -4, 2, 'E')
        if refuge:
            p.toiture('Toit_2P_4x4', -4, 2, 1); p.cheminee(-5, 3)
        else:
            p.toiture('Couverture_Legere_4x4', -4, 2, 1, axe='Y')
        return p

    # salle, conservée du restaurant à la halle : tables T03 et T04
    p.table('T03', 1.1, .98); p.table('T04', 1.1, 3.02)
    p.repere('R_Passage_Salle', -1 if n == 1 else 0, 0, SOL, 0)
    if n == 1:
        for x in (-4, 0):
            p.travee(x, 2)
        p.travee(4, 2, 'Plancher_4x4')
        p.bord(f'Facade_Pleine_{st}_4', -4, 2, 'O'); p.bord(f'Facade_Pleine_{st}_4', -4, 2, 'E')
        p.bord(f'Facade_Porte_Service_{st}_4', -4, 2, 'N')
        p.bord(f'Facade_Vitree_{st}_4' if refuge else 'Facade_Muret_Aqua_4', 0, 2, 'N')
        p.bord('Contrefiches_4', 0, 2, 'S', groupe='Structure')
        p.pose('Jardiniere_1', 1.25, -.30, CHEMIN, 0, 'Terrasse')
        # terrasse couverte
        p.table('T05', 5.1, .98); p.table('T06', 5.1, 3.02)
        p.bord('Garde_Corps_Travee_4', 4, 2, 'E', groupe='Terrasse'); p.bord('Garde_Corps_Travee_4', 4, 2, 'N', groupe='Terrasse')
        p.bord('Garde_Corps_Passage_4', 4, 2, 'S', groupe='Terrasse')
        p.pose('Jardiniere_1', 5.1, -.30, CHEMIN, 0, 'Terrasse')
        p.repere('R_Passage_Couvert', 3, 0, SOL, 0)
        p.pose('Pergola_4x4', 4, 2, 0, 0, 'Toiture'); p.pose('Velum_4x4', 4, 2, 0, 0, 'Toiture')
        if refuge:
            p.toiture('Toit_2P_4x4', -2, 2, 2); p.cheminee(-5, 3)
        else:
            p.toiture('Couverture_Legere_4x4', -2, 2, 2)
        return p

    # halle : trois colonnes sur deux rangs, nef centrale surélevée
    for y in (2, 6):
        for x in (-4, 0, 4):
            p.travee(x, y)
    p.comptoir('02', 4, 1, 'Motif_Tasse')
    p.cuisine(4)
    p.repere('R_Passage_Tables_02', 2, -.95, CHEMIN, 270)
    for x, dehors, dedans in ((-4, 'O', 'E'), (4, 'E', 'O')):
        p.bord(f'Facade_Pleine_{st}_4', x, 2, dehors); p.bord(f'Facade_Pleine_{st}_4', x, 2, dedans)
        p.bord(f'Facade_Porte_Service_{st}_4', x, 2, 'N')
        p.bord('Facade_Vitree_Refuge_4' if refuge else 'Facade_Muret_Aqua_4', x, 6, dehors)
        p.bord('Facade_Vitree_Refuge_4' if refuge else 'Facade_Muret_Aqua_4', x, 6, 'N')
    p.bord(f'Facade_Vitree_{st}_4', 0, 6, 'N')
    p.bord(f'Facade_Entree_{st}_4', 0, 2, 'S')
    if refuge:
        p.pose('Auvent_Bois_4', 0, 0, groupe='Toiture')
    p.enseigne(0, 0, motif1, REHAUSSE)
    p.pose('Jardiniere_1', 1.40, -.42, CHEMIN, 0, 'Terrasse')
    p.table_longue('T07', -4, 6.6); p.table_longue('T08', 0, 6.6); p.table_longue('T09', 4, 6.6)
    p.repere('R_Passage_Halle', -1, 4.7, SOL, 0)
    p.rehausse(0, 2, 2)
    bas = 'Toit_2P_4x4' if refuge else 'Couverture_Legere_4x4'
    # faîtages vers le parvis. Le côté local S d'un bloc tourné de 90 degrés regarde l'est, N l'ouest
    p.toiture(bas, -4, 4, 2, axe='Y', murs=('S',))
    p.toiture(bas, 4, 4, 2, axe='Y', murs=('N',))
    if refuge:
        p.cheminee(-5, 3, 90); p.cheminee(5, 3, 270)
    p.toiture('Verriere_4x4', 0, 4, 2, axe='Y', z=REHAUSSE)
    return p

ESSAIS = (('Repetition', 'Refuge'), ('Repetition', 'Aqua'), ('Noue', 'Refuge'), ('Noue', 'Aqua'))
def essai(nom, hab):
    """Bancs d'essai des raccords : travées répétées, façades échangées, couvertures remplacées, noues."""
    p = Plan('Essai_' + nom, hab); F = lambda t: f'Facade_{t}_{hab}_4'
    if nom == 'Repetition':
        X = (-6, -2, 2, 6)
        for x in X: p.travee(x, 2)
        for x, avant, arriere in zip(X, ('Pleine', 'Vitree', 'Entree', 'Baie'), ('Porte_Service', 'Baie', 'Pleine', 'Vitree')):
            p.bord(F(avant), x, 2, 'S'); p.bord(F(arriere) if hab == 'Refuge' or x != -2 else 'Facade_Muret_Aqua_4', x, 2, 'N')
        p.bord(F('Entree'), -6, 2, 'O'); p.bord(F('Vitree') if hab == 'Refuge' else 'Facade_Muret_Aqua_4', 6, 2, 'E')
        for x in X[:-1]: p.bord(F('Pleine') if x else 'Contrefiches_4', x, 2, 'E')
        p.toiture(['Toit_2P_4x4', 'Verriere_4x4', 'Toit_2P_4x4', 'Toit_2P_4x4'] if hab == 'Refuge' else ['Couverture_Legere_4x4'] * 4, 0, 2, 4)
    else:
        for x in (-2, 2):
            for y in (-2, 2): p.travee(x, y)
        for x in (-2, 2):
            p.bord(F('Pleine'), x, -2, 'S'); p.bord(F('Vitree'), x, 2, 'N')
        for y in (-2, 2):
            p.bord(F('Vitree'), 2, y, 'E'); p.bord(F('Pleine'), -2, y, 'O')
        p.toiture('Toit_2P_4x4' if hab == 'Refuge' else 'Couverture_Legere_4x4', 0, 0, 2, 2)
    return p
