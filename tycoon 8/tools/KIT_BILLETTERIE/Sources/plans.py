"""Kit billetterie : les trois bâtiments et les modules composés, décrits par des poses de pièces. Aucune géométrie ici.
Le pivot commun est au centre de l'emprise réservée. Nu de façade des guichets : y = 2. Parvis au sud, parc au nord.
Un agrandissement ajoute des pièces et des places : rien de ce qui sert aux visiteurs ne change de position."""
import math
from noyau import POTEAU, SOL, CHEMIN, PLAN_TOIT, REHAUSSE

EMPRISE = (-10.5, 10.5, -8.0, 8.0)      # réservée dès l'entrée de départ
BATIMENTS = ('Entree_Depart', 'Pavillon_Couvert', 'Grande_Entree')
FACADE = 2.0
CLIENT = FACADE - .74                    # visiteur servi
CADRE = .14                              # épaisseur du cadre des toits
PAS = .72                                # pas des files des jeux et du kit restauration
VOIE = 1.25                              # écart des trois voies du portique
SORTIE_X = 9.0                           # axe de la sortie latérale
GUICHETS = {'01': -3, '02': 3, '03': -7, '04': 7}
# lignes suivies par les files, de la caisse vers l'entrée, et nombre de places. Une file ne fait que s'allonger.
LIGNES = {'01': [(-3, CLIENT), (-3, -5)], '02': [(3, CLIENT), (3, -5)],
          '03': [(-7, CLIENT), (-7, -4.5), (-5, -4.5), (-5, -6)], '04': [(7, CLIENT), (7, -4.5), (5, -4.5), (5, -6)]}
PLACES = {'Entree_Depart': {'01': 5}, 'Pavillon_Couvert': {'01': 8, '02': 8}, 'Grande_Entree': {'01': 9, '02': 9, '03': 13, '04': 13}}
FOND = {'Entree_Depart': -2, 'Pavillon_Couvert': -4, 'Grande_Entree': -5}     # bout des barrières des files droites
COTES = {'S': (0, -1, 0), 'E': (1, 0, 90), 'N': (0, 1, 180), 'O': (-1, 0, 270)}

def le_long(L, d):
    """Point à la distance d le long d'une ligne brisée."""
    for a, b in zip(L, L[1:]):
        l = math.dist(a, b)
        if d <= l + 1e-9: return (a[0] + (b[0] - a[0]) * d / l, a[1] + (b[1] - a[1]) * d / l)
        d -= l
    raise ValueError('file trop longue pour sa ligne')
def cap(a, b): return math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])) % 360

class Plan:
    def __init__(s, nom, hab='Refuge'):
        s.nom, s.hab, s.poses, s.reperes, s.files, s.parcours = nom, hab, [], {}, {}, []
        s.pris = set()
    def pose(s, piece, x, y, z=0., yaw=0., groupe='Structure'):
        s.poses.append((piece, (x, y, z), yaw % 360, groupe))
    def une_fois(s, piece, x, y, z=0., yaw=0., groupe='Structure'):
        """Poteaux, poutres et potelets communs à deux modules : un seul exemplaire."""
        k = (piece, round(x, 3), round(y, 3), round(z, 3))
        if k not in s.pris: s.pris.add(k); s.pose(piece, x, y, z, yaw, groupe)
    def repere(s, nom, x, y, z=0., c=0.):
        assert nom not in s.reperes, nom
        s.reperes[nom] = (x, y, z, c % 360)
    def cote(s, piece, x, y, c, groupe='Guichets', z=0., d=1):
        """Pièce à pivot de bord sur un côté de la case de 2 x 2 centrée en (x, y)."""
        a, b, yaw = COTES[c]; s.pose(piece, x + a * d, y + b * d, z, yaw, groupe)
    def case(s, x, y):
        """Quatre poteaux et quatre poutres au pas de 2 m."""
        for a in (-1, 1):
            for b in (-1, 1): s.une_fois('Poteau', x + a, y + b)
        for a, b, yaw in COTES.values(): s.une_fois('Poutre_2', x + a, y + b, 0, yaw % 180)

    # -------------------------------------------------------------- modules
    def guichet(s, x, y=3., portes='N', vitres='OE', numero=None, ferme=False):
        s.case(x, y); s.pose('Dalle_2x2', x, y, groupe='Parvis')
        s.cote('Guichet_Ferme_2' if ferme else 'Guichet_2', x, y, 'S')
        for c in vitres: s.cote('Paroi_Vitree_2', x, y, c)
        for c in portes: s.cote('Paroi_Porte_2', x, y, c)
        if not ferme: s.pose('Caisse', x + .44, y - .84, 1.04, 0, 'Guichets')
        s.pose('Toit_Chapiteau_2x2', x, y, groupe='Toiture')
        if numero: s.enseigne('Enseigne_Support_Toit', x, y - 1, 3.74, -.05, 'Panneau_Billet_Petit', numero)
    def enseigne(s, support, x, y, h, dy, panneau, motif_, z=0.):
        if support: s.pose(support, x, y, z, 0, 'Enseignes')
        s.pose(panneau, x, y + dy, z + h, 0, 'Enseignes'); s.pose(motif_, x, y + dy - .08, z + h, 0, 'Enseignes')
    def rive(s, genre, x, y, c): s.cote(genre, x, y, c, 'Auvents')
    def barriere(s, L):
        """Ligne de barrières sur la grille de 1 m : angle arrondi à chaque coin, modules de 2 puis de 1 entre eux."""
        n = len(L); u = [((b[0] - a[0]) / math.dist(a, b), (b[1] - a[1]) / math.dist(a, b)) for a, b in zip(L, L[1:])]
        for i, (a, b) in enumerate(zip(L, L[1:])):
            d, f = (1 if i else 0), math.dist(a, b) - (1 if i < n - 2 else 0)
            p = lambda t: (a[0] + u[i][0] * t, a[1] + u[i][1] * t)
            assert abs(f - round(f)) < 1e-9 and f >= d, 'barrière hors de la grille de 1 m'
            yaw = math.degrees(math.atan2(u[i][1], u[i][0])) % 180
            s.une_fois('Barriere_Potelet', *p(d), groupe='Barrieres')
            while f - d > 1e-9:
                l = 2 if f - d > 1.5 else 1
                s.pose(f'Barriere_{l}', *p(d + l / 2), 0, yaw, 'Barrieres'); d += l
                s.une_fois('Barriere_Potelet', *p(d), groupe='Barrieres')
            if i < n - 2:      # bras du coin : vers le point précédent et vers le suivant
                q = {(round(-u[i][0]), round(-u[i][1])), (round(u[i + 1][0]), round(u[i + 1][1]))}
                yaw = next(k * 90 for k, t in enumerate(({(1, 0), (0, 1)}, {(0, 1), (-1, 0)}, {(-1, 0), (0, -1)}, {(0, -1), (1, 0)})) if t == q)
                s.pose('Barriere_Angle', *b, 0, yaw, 'Barrieres')

    # -------------------------------------------------------------- file, caisse et repères
    def file(s, num, n):
        x, L = GUICHETS[num], LIGNES[num]
        P = [le_long(L, PAS * i) for i in range(n)]
        s.files[num] = P
        s.repere(f'R_Commande_{num}', *P[0], CHEMIN, 0)
        for i in range(1, n): s.repere(f'R_File_{num}_Place_{i + 1:02d}', *P[i], CHEMIN, cap(P[i], le_long(L, PAS * i - .2)))
        s.repere(f'R_Caisse_{num}', x + .44, FACADE + .16, 1.04, 0)
        s.repere(f'R_Service_{num}', x, FACADE + .84, SOL, 180)
        s.repere(f'R_Indicateur_{num}', x, CLIENT, 2.20, 180)

def tapis(p, ys):
    for y in ys: p.pose('Allee_Bord_2x2', -1, y, 0, 0, 'Parvis'); p.pose('Allee_Bord_2x2', 1, y, 0, 180, 'Parvis')

def plan(nom, hab='Refuge'):
    p = Plan(nom, hab); n = BATIMENTS.index(nom); e = EMPRISE
    p.repere('R_Pivot', 0, 0); p.repere('R_Emprise_Min', e[0], e[2]); p.repere('R_Emprise_Max', e[1], e[3])
    # raccords fixes à tous les niveaux. Les deux derniers ne servent qu'à la grande entrée
    p.repere('R_Raccord_Chemin_Public', 0, e[2], CHEMIN, 0); p.repere('R_Raccord_Allee_Parc', 0, e[3], CHEMIN, 0)
    p.repere('R_Raccord_Sortie_Parc', SORTIE_X, e[3], CHEMIN, 180); p.repere('R_Raccord_Sortie_Public', SORTIE_X, e[2], CHEMIN, 180)
    p.repere('R_Arrivee_01', -VOIE, e[2], CHEMIN, 0); p.repere('R_Arrivee_02', VOIE, e[2], CHEMIN, 0)

    # ------------------------------------------------ parvis : dalles jointives, agrandies avec le bâtiment
    tapis(p, range(-7, 9, 2))
    sols = {(-3, y) for y in (-3, -1, 1)} | {(3, 1)}
    if n >= 1: sols |= {(x, y) for x in (-3, 3) for y in (-5, -3, -1, 1)}
    if n == 2:
        sols |= {(x, y) for x in (-7, -5, -3, 3, 5, 7) for y in (-7, -5, -3, -1, 1)} | {(-9, y) for y in (-3, -1, 1)}
        sols |= {(x, y) for x in (-5, -3, 3, 5) for y in (5, 7)}
        for x in (-5, 5): p.pose('Allee_Fleche_2x2', x, 3, groupe='Parvis')
        for y in range(-7, 9, 2): p.pose('Allee_Fleche_2x2' if y in (-5, -1, 3, 7) else 'Allee_2x2', SORTIE_X, y, 0, 180, 'Parvis')
    for x, y in sorted(sols): p.pose('Chemin_2x2', x, y, groupe='Parvis')

    # ------------------------------------------------ portique central, mêmes appuis partout
    for x in (-2, 2): p.une_fois('Poteau', x, FACADE)
    p.une_fois('Poutre_4', 0, FACADE)
    for x in (-.625, .625): p.pose('Borne_Controle', x, FACADE + .40, CHEMIN, 0, 'Portiques')
    if n < 2:
        h = CADRE if n else 0      # au-dessus du cadre des verrières quand le portique est couvert
        p.pose('Portique_Soleil_4', 0, FACADE, h, groupe='Portiques'); p.enseigne(None, 0, FACADE, 3.86, 0, 'Panneau_Billet_Grand', 'Motif_Parc', h)
        for x in (-2, 2): p.pose('Mat_Portique', x, FACADE, groupe='Portiques'); p.pose('Fanion', x, FACADE, 4.92, 0, 'Portiques')

    # ------------------------------------------------ guichet 01, identique partout
    p.guichet(-3, numero='Motif_1' if n else 'Motif_Billet'); p.file('01', PLACES[nom]['01'])
    f = FOND[nom]
    p.barriere([(-3.5, 1), (-3.5, f)] if f % 2 else [(-3.5, 0), (-3.5, f)]); p.barriere([(-2.5, 0), (-2.5, f)])
    if n == 0:
        for c in 'SON': p.rive('Lambrequin_2', -3, 3, c)
        p.pose('Lambrequin_Angle', -4, 2, 0, 0, 'Auvents'); p.pose('Lambrequin_Angle', -4, 4, 0, 270, 'Auvents')
        p.pose('Lambrequin_Fin_D', -2, 2, 0, 0, 'Auvents'); p.pose('Lambrequin_Fin_G', -2, 4, 0, 180, 'Auvents')
        p.enseigne('Enseigne_Support_Totem', 3.05, 1.55, 1.62, -.05, 'Panneau_Billet_Petit', 'Motif_Billet', CHEMIN); p.pose('Jardiniere_1', 3.05, .95, CHEMIN, 0, 'Decor')
    else:
        p.guichet(3, numero='Motif_2'); p.file('02', PLACES[nom]['02'])
        p.barriere([(3.5, 1), (3.5, f)] if f % 2 else [(3.5, 0), (3.5, f)]); p.barriere([(2.5, 0), (2.5, f)])
    if n == 1:
        for x in (-1, 1): p.pose('Toit_Passage_2x2', x, 3, groupe='Toiture')
        p.une_fois('Poutre_4', 0, 4)
        for x in (-3, 3): p.rive('Auvent_Toile_2', x, 3, 'S')
        for x in (-1, 1): p.rive('Auvent_Verre_2', x, 3, 'S')
        p.pose('Auvent_Angle', -4, 2, 0, 0, 'Auvents'); p.pose('Auvent_Angle', 4, 2, 0, 90, 'Auvents')
        p.rive('Auvent_Toile_2', -3, 3, 'O'); p.rive('Auvent_Toile_2', 3, 3, 'E')
        p.pose('Auvent_Fin_G', -4, 4, 0, 270, 'Auvents'); p.pose('Auvent_Fin_D', 4, 4, 0, 90, 'Auvents')
        for x in (-4.45, 4.45): p.pose('Jardiniere_1', x, 3, 0, 90, 'Decor')
    if n == 2:
        # nef centrale : une travée de 4 m surélevée
        for x in (-2, 2): p.une_fois('Poteau', x, 6)
        p.une_fois('Poutre_4', 0, 6)
        for x in (-2, 2): p.une_fois('Poutre_2', x, 5, 0, 90)
        for x in (-2, 2):
            for y in (2, 6): p.pose('Rehausse_Poteau', x, y, groupe='Toiture')
        for c in 'SENO': p.cote('Rehausse_4', 0, 4, c, 'Toiture', d=2)
        p.pose('Toit_Chapiteau_4x4', 0, 4, REHAUSSE, 0, 'Toiture'); p.pose('Fanion', 0, 4, 6.5 + REHAUSSE, 0, 'Toiture')
        p.pose('Portique_Soleil_4', 0, FACADE - .24, -.24, 0, 'Portiques'); p.enseigne(None, 0, FACADE - .24, 3.86, 0, 'Panneau_Billet_Grand', 'Motif_Parc', -.24)
        # ailes : un passage libre et un guichet de plus de chaque côté
        for s, num in ((-1, '03'), (1, '04')):
            p.guichet(7 * s, numero='Motif_' + num[1]); p.file(num, PLACES[nom][num]); p.pose('Fanion', 7 * s, 3, 5.08, 0, 'Toiture')
            p.case(5 * s, 3); p.cote('Passage_2', 5 * s, 3, 'S', 'Portiques'); p.pose('Toit_Passage_2x2', 5 * s, 3, groupe='Toiture')
            for x, a in ((3, 'Toile'), (5, 'Verre'), (7, 'Toile')): p.rive(f'Auvent_{a}_2', x * s, 3, 'S')
            p.pose('Portique_Soleil_2', 5 * s, FACADE, CADRE, groupe='Portiques')
            p.barriere([(6.5 * s, 0), (6.5 * s, -4), (4.5 * s, -4), (4.5 * s, -6)]); p.barriere([(7.5 * s, 1), (7.5 * s, -5), (5.5 * s, -5), (5.5 * s, -6)])
        for x in (-8, 2): p.pose('Auvent_Fin_G', x, 2, 0, 0, 'Auvents')
        for x in (-2, 8): p.pose('Auvent_Fin_D', x, 2, 0, 0, 'Auvents')
        # sortie latérale, hors du parcours d'entrée
        p.case(SORTIE_X, 3); p.cote('Passage_2', SORTIE_X, 3, 'N', 'Portiques'); p.pose('Toit_Passage_2x2', SORTIE_X, 3, groupe='Toiture')
        p.enseigne('Enseigne_Support_Toit', SORTIE_X, FACADE, 3.74, -.05, 'Panneau_Fleche', 'Motif_Sortie')
        p.barriere([(10, 1), (10, -6)])      # l'autre côté est déjà tenu par la file 04
        p.enseigne('Enseigne_Support_Totem', -9, .9, 1.62, -.05, 'Panneau_Billet_Petit', 'Motif_Billet', CHEMIN)
        for y in (-.6, -2.2): p.pose('Jardiniere_1', -9.2, y, CHEMIN, 90, 'Decor')
    trajets(p, n)
    return p

def trajets(p, n):
    """Parcours complets, tracés dans les ouvertures réellement posées. Une voie par flux."""
    S = EMPRISE[2]; N = EMPRISE[3]; v = VOIE
    for num, places in p.files.items():
        s = -1 if int(num) % 2 else 1; L = LIGNES[num]; x = GUICHETS[num]
        bout = places[-1]
        # entrée dans la file par son bout ouvert, puis les places jusqu'à la caisse
        if num in ('01', '02'):
            ouvert = FOND[p.nom] - .75; A = [(s * v, S), (s * v, ouvert - .55), (x, ouvert), bout]; debut = (x, ouvert)
        else:
            debut = (5 * s, -6.7); A = [(s * v, S), (s * v, -7.35), (3.4 * s, -7.35), debut, bout]
        coins = [q for q in L[1:-1]]
        F = [bout]
        for q in places[-2::-1]:
            for c in coins:      # passer par le coin et non en diagonale
                if min(F[-1][0], q[0]) - 1e-6 <= c[0] <= max(F[-1][0], q[0]) + 1e-6 and min(F[-1][1], q[1]) - 1e-6 <= c[1] <= max(F[-1][1], q[1]) + 1e-6 and c not in (F[-1], q): F.append(c)
            F.append(q)
        p.repere(f'R_File_{num}_Debut', *debut, CHEMIN, 0)
        p.parcours.append(dict(nom=f'arrivee-caisse-{num}', sorte='file', guichet=num, points=A + F[1:]))
        if num in ('01', '02'):
            fin = s * (.45 if n == 2 else v)
            Q = [places[0], (x - s * .45, 1.34), (s * 1.5, 1.34), (s * v, 2.4), (s * v, 4.4)] + ([(fin, 6.2)] if n == 2 else []) + [(fin, N)]; passe = (s * v, FACADE + .40)
        else:
            Q = [places[0], (x - s * .45, 1.34), (5.35 * s, 1.34), (5 * s, 2.2), (5 * s, 4.8), (3.2 * s, 6.9), (1.45 * s, 7.25), (1.45 * s, N)]; passe = (5 * s, FACADE + .30)
        p.repere(f'R_Passage_Parc_{num}', *passe, CHEMIN, 0); p.repere(f'R_Parc_{num}', *Q[-1], CHEMIN, 0)
        p.parcours.append(dict(nom=f'caisse-parc-{num}', sorte='parc', guichet=num, points=Q))
    X = SORTIE_X if n == 2 else 0
    p.repere('R_Sortie_Debut', X, N, CHEMIN, 180); p.repere('R_Passage_Sortie', X, 3.7 if n == 2 else FACADE + .40, CHEMIN, 180); p.repere('R_Sortie_01', X, S, CHEMIN, 180)
    p.parcours.append(dict(nom='parc-sortie', sorte='sortie', points=[(X, N), (X, S)]))

# ------------------------------------------------------------------ modules composés, exportés prêts à poser
def modules():
    L = {}
    m = L['Module_Guichet'] = Plan('Module_Guichet'); m.guichet(0, 1); m.repere('R_Client', 0, -.74, CHEMIN, 0); m.repere('R_Service', 0, .84, SOL, 180); m.repere('R_Caisse', .44, .16, 1.04, 0); m.repere('R_Indicateur', 0, -.74, 2.20, 180)
    m = L['Module_Passage'] = Plan('Module_Passage'); m.case(0, 1); m.pose('Allee_Fleche_2x2', 0, 1, groupe='Parvis'); m.cote('Passage_2', 0, 1, 'S', 'Portiques'); m.pose('Toit_Passage_2x2', 0, 1, groupe='Toiture'); m.repere('R_Passage', 0, 0, CHEMIN, 0)
    m = L['Module_Portique'] = Plan('Module_Portique')
    for x in (-2, 2): m.pose('Poteau', x, 0); m.pose('Mat_Portique', x, 0, groupe='Portiques'); m.pose('Fanion', x, 0, 4.92, 0, 'Portiques')
    m.pose('Poutre_4', 0, 0); m.pose('Portique_Soleil_4', 0, 0, groupe='Portiques'); m.enseigne(None, 0, 0, 3.86, 0, 'Panneau_Billet_Grand', 'Motif_Parc'); m.repere('R_Passage', 0, 0, CHEMIN, 0)
    # couloir de file de 1 m d'axe en axe, à répéter tous les 2 m. Le bout ouvert se ferme avec Module_File_Fin
    m = L['Module_File_2'] = Plan('Module_File_2')
    for x in (-.5, .5): m.pose('Barriere_Potelet', x, 0, groupe='Barrieres'); m.pose('Barriere_2', x, 1, 0, 90, 'Barrieres')
    m.repere('R_Suite_S', 0, 0); m.repere('R_Suite_N', 0, 2)
    m = L['Module_File_Angle'] = Plan('Module_File_Angle')      # entre par le sud, sort par l'est
    m.pose('Barriere_Angle', -.5, 2, 0, 270, 'Barrieres'); m.pose('Barriere_1', -.5, .5, 0, 90, 'Barrieres'); m.pose('Barriere_1', 1, 2, 0, 0, 'Barrieres')
    m.pose('Barriere_Angle', .5, 1, 0, 270, 'Barrieres')
    for x, y in ((-.5, 0), (-.5, 1), (.5, 0), (.5, 2)): m.pose('Barriere_Potelet', x, y, groupe='Barrieres')
    m.repere('R_Suite_S', 0, 0); m.repere('R_Suite_E', 1.5, 1.5, 0, 90)
    m = L['Module_File_Fin'] = Plan('Module_File_Fin')
    for x in (-.5, .5): m.pose('Barriere_Potelet', x, 0, groupe='Barrieres')
    m.repere('R_Suite_S', 0, 0)
    return L

def essais():
    """Bancs d'essai : répétitions, échanges et une file repliée d'attraction."""
    L = {}
    p = L['Essai_Guichets'] = Plan('Essai_Guichets')
    toits = ('Toit_Chapiteau_2x2', 'Toit_Passage_2x2', 'Toit_Chapiteau_2x2', 'Toit_Passage_2x2', 'Toit_Chapiteau_2x2')
    avant = ('Guichet_2', 'Passage_2', 'Guichet_Ferme_2', 'Passage_Ferme_2', 'Paroi_Vitree_2'); arriere = ('Paroi_Porte_2', 'Passage_2', 'Paroi_Pleine_2', 'Guichet_2', 'Paroi_Porte_2')
    rives = ('Auvent_Toile_2', 'Auvent_Verre_2', 'Auvent_Toile_2', 'Auvent_Toile_2', 'Auvent_Verre_2')
    for i in range(5):
        x = -4 + 2 * i; p.case(x, 0); p.pose('Dalle_2x2', x, 0, groupe='Parvis'); p.pose(toits[i], x, 0, groupe='Toiture'); p.cote(avant[i], x, 0, 'S'); p.cote(arriere[i], x, 0, 'N')
        p.rive(rives[i], x, 0, 'S'); p.rive('Lambrequin_2', x, 0, 'N')
        if i < 4: p.cote(('Paroi_Vitree_2', 'Paroi_Pleine_2')[i % 2], x, 0, 'E')
    p.cote('Paroi_Pleine_2', -4, 0, 'O'); p.cote('Paroi_Vitree_2', 4, 0, 'E')
    for c, x in (('O', -4), ('E', 4)): p.rive('Auvent_Toile_2', x, 0, c)
    p.pose('Auvent_Angle', -5, -1, 0, 0, 'Auvents'); p.pose('Auvent_Angle', 5, -1, 0, 90, 'Auvents'); p.pose('Auvent_Fin_G', -5, 1, 0, 270, 'Auvents'); p.pose('Auvent_Fin_D', 5, 1, 0, 90, 'Auvents')
    p.pose('Lambrequin_Fin_G', 5, 1, 0, 180, 'Auvents'); p.pose('Lambrequin_Fin_D', -5, 1, 0, 180, 'Auvents')
    p = L['Essai_File_Attraction'] = Plan('Essai_File_Attraction')      # trois couloirs, deux demi-tours
    p.barriere([(-1.5, 3), (-1.5, -3), (.5, -3), (.5, 2)]); p.barriere([(-.5, -2), (-.5, 3), (1.5, 3), (1.5, -3)])
    p.ligne = [(-1, 3), (-1, -2.5), (0, -2.5), (0, 2.5), (1, 2.5), (1, -3)]
    return L
