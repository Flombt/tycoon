"""Les Montgolfières du Miel. Géométries en mètres, façades vers -Y, sol à zéro.

Chaque collection de niveau reste indépendante. L'atelier conserve les pièces nommées
et ne fusionne que les exports destinés au lecteur.
"""
import math
from math import cos, sin, tau, pi

import communs
from vf import PILE
from gabarits import (
    allees_manege, box, boule, cyl, emit, employe, enseigne_guichet, gabarit, loft, mobile, part, place, poutre,
    montant_enseigne, point_a_lire, s, store_cabine, support_degage, texte, totem, tube,
)


def rang(n, pas):
    return [(k - .5 * (n - 1)) * pas for k in range(n)]


def anneau(x, y, z, r, ep, mat, n=24, hauteur=None):
    points = [(x + r * cos(i * tau / n), y + (hauteur or r) * sin(i * tau / n), z)
              for i in range(n)]
    tube(points, ep, mat, 6, ferme=True)


def fleur(x, y, z, taille, couleur='creme', vertical=False):
    for j in range(6):
        a = tau * j / 6
        dx, dy = .58 * taille * cos(a), .58 * taille * sin(a)
        pos = (x + dx, y, z + dy) if vertical else (x + dx, y + dy, z)
        boule(pos, .39 * taille, couleur, 7, 4, (1, .48, 1) if vertical else (1, 1, .48))
    boule((x, y - .12 * taille, z) if vertical else (x, y, z + .08 * taille),
          .42 * taille, 'or_', 8, 4)


def abeille(x, y, z, r):
    # La tête regarde le visiteur. Les ailes se lisent de dessus autant que de côté.
    boule((x, y, z), r, 'or_', 14, 8, (1, 1.22, .89))
    for j in (-1, 1):
        a = j * .34 * r
        tube([(x, y + a - .093 * r, z), (x, y + a + .093 * r, z)], .96 * r, 'sombre', 16)
        boule((x + j * r * .8, y + .14 * r, z + .75 * r), r * .65, 'vitre2',
              10, 5, (1.3, .56, .55), rot=(0, -j * 33, j * 24))
        boule((x + j * r * .35, y - r * 1.015, z + .408 * r), .139 * r, 'nuit', 8, 5)
        boule((x + j * r * .58, y - r * 1.005, z + .132 * r), .113 * r, 'rose', 8, 4)
        t = (x + j * r * .57, y - .64 * r, z + 1.18 * r)
        tube([(x + j * r * .34, y - .58 * r, z + .62 * r), t], r * .045, 'sombre')
        boule(t, r * .12, 'nuit', 7, 4)


def pot(x, y, z, r):
    tube([(x,y,z), (x,y,z+1.48*r), (x,y,z+1.78*r)],
         [.82*r, r, .74*r], ['orange']*14+['or_']*14+['orange','or_'], 14)
    cyl((x, y, z + r * .44), r * .976, r * .77, 'creme', 14)
    cyl((x, y, z + r * 1.78), r * .86, r * .3, 'framboise', 14, r * .9)
    if r > .26:
        boule((x, y - r * .96, z + r * .83), r * .33, 'teal', 8, 5, (1, .21, 1))


def pommier(rose=False):
    cyl((0, 0, 0), .22, 1.95, 'tronc', 8, .14)
    for k in range(5):
        a = k * tau / 5
        x, y = .67 * cos(a), .67 * sin(a)
        z = 2.26 + .22 * (k % 3)
        tube([(0, 0, 1.2), (x, y, z)], [.13, .07], 'tronc', 7)
        boule((x, y, z), .86, ('feuille', 'feuille2', 'feuille3')[k % 3], 8, 5)
        for j, t in enumerate((a - .4, a + .66)):
            ton = ('rose', 'creme')[j] if rose else 'framboise'
            boule((x + .78*cos(t), y + .78*sin(t), z + .31), .18 if rose else .161, ton, 6, 4)
    boule((0, 0, 3.02), 1.03, 'feuille3', 9, 5)
    if rose:
        for i in range(5):
            a = tau * i / 5
            boule((.75*cos(a), .75*sin(a), 3.71), .175, 'rose' if i % 2 else 'creme', 6, 4)


def ruche():
    box((0, 0, .19), (.68, .68, .38), 'sombre')
    for k in range(3):
        box((0, 0, .51 + k * .275), (.86, .82, .26), ('or_', 'panneau', 'or_')[k])
    box((0, 0, 1.29), (.98, .94, .17), 'teal', b=.05)
    box((0, -.43, .5), (.31, .06, .105), 'nuit', b=.008)


def vent(x=0, y=0, h=2.7):
    cyl((x, y, 0), .095, .23, 'teal', 8)
    cyl((x, y, .23), .051, h - .23, 'ivoire', 8)
    boule((x, y, h), .09, 'or_', 8, 4)
    pts = [(x+.2*k, y, h-.12-.048*k) for k in range(6)]
    tube(pts, [.19-.02*k for k in range(6)],
         ['framboise' if not k%2 else 'creme' for k in range(5) for j in range(10)]+['framboise']*2, 10)


def lavande():
    for k in range(9):
        x, y = .29*cos(k*2.4), .25*sin(k*2.4)
        h = .36 + .05*(k%4)
        tube([(0, 0, 0), (x, y, h)], .04, 'feuille2', 5)
        boule((x, y, h), .095, 'violet' if k%2 else 'rose', 6, 4, (1, 1, 1.73))


def convoi():
    communs._plateau('teal')
    for y in (-1.44, -.76, -.08):
        for x in (-.39, .39):
            box((x, y, 1), (.72, .63, .37), 'panneau2', b=.04)
            box((x, y, 1.24), (.76, .66, .11), 'sombre')
            pot(x, y, 1.295, .288)
    for x in (-.698, .698):
        for y in (-1.83, .51):
            cyl((x, y, .8), .056, 1.32, 'bois', 8)
    for k in range(7):
        box((0, -1.72 + .35*k, 2.18), (1.74, .35, .18), 'or_' if not k%2 else 'creme', b=.046)
    abeille(0, -.5, 2.59, .43)


communs.COMMUNS.update({'pommier': pommier, 'pommier-rose': lambda: pommier(True),
                        'ruche': ruche, 'manche-air': vent, 'lavande': lavande})
communs.ESCALES['miellerie'] = convoi


# Les ateliers donnent sur un comptoir en retrait. Les visiteurs ont un passage
# devant les poteaux et des files extérieures communes aux cinq agrandissements.
def auvent(w, y, h, p, a, b, rayon=.17):
    count = 2 * math.ceil(w / 1.18) + 1
    pas = w / count
    vs = [(-w/2+j*pas, dy, dz) for j in range(count+1)
          for dy,dz in ((-p/2,-.06),(p/2,-.06),(p/2,.06),(-p/2,.06))]
    fs = [(4*j+k, 4*j+(k+1)%4, 4*(j+1)+(k+1)%4, 4*(j+1)+k)
          for j in range(count) for k in range(4)]
    fs += [(3,2,1,0), tuple(range(4*count, 4*count+4))]
    cols = [(a,b)[j%2] for j in range(count) for k in range(4)] + [a,a]
    emit(vs, fs, cols, rot=(14,0,0), at=(0,y,h))
    for j, x in enumerate(rang(count, pas)):
        couleur = a if j%2 == 0 else b
        boule((x, y - .474 * p, h - .123*p), rayon, couleur, 9, 6, (pas / (2 * rayon), .47, 1))


def toit(w, d, y, z, col, bord):
    # Toit en croupe à quatre pans avec bandeau et faîtage.
    w, d = .5*w, .5*d
    h = min(.91, d*.48)
    vs = [(u * dx, y + v * dy, z + dz)
          for dx, dy, dz in ((w, d, 0), (w, d, .15), (w-.79, .19, h+.16))
          for u,v in ((-1,-1),(1,-1),(1,1),(-1,1))]
    fs = [(3,2,1,0)] + [(j*4+i,j*4+(i+1)%4,(j+1)*4+(i+1)%4,(j+1)*4+i)
                          for j in range(2) for i in range(4)] + [(8,9,10,11)]
    emit(vs, fs, [bord]*5 + [col]*5)
    box((0, y, z+h+.21), (2*w-1.42, .48, .13), bord)
    for sx in (-1, 1):
        for sy in (-1, 1):
            poutre((sx*w, y+sy*d, z+.15), (sx*(w-.79), y+sy*.19, z+h+.16), .066, .068, bord, bv=0)
    return z + h + .275


PRODUITS = {'gaufres': 'gaufre', 'pomme': 'jus'}


def symbole(nom, h, r):
    if nom == 'accueil':
        abeille(0, .35, h+.74*r, r)
    if nom in PRODUITS:
        totem(PRODUITS[nom], (0, .5, h), r + .21)
    if nom == 'comptoir':
        pot(0, .35, h, .83*r)


def bac(x, y, m, d=.68):
    box((x, y, .225), (d, .73, .45), 'bois', b=.04)
    box((x, y, .442), (d+.07, .78, .092), 'clair', b=.025)
    boule((x, y, .58), .34, 'feuille2', 9, 5, (d*1.35, 1, .84))
    for j in (-1, 0, 1):
        boule((x + j*.24*d, y-.12, .807-.073*abs(j)), .116, m if j else 'creme', 7, 4)


@gabarit('miel-accueil', 'miel-gaufres', 'miel-comptoir', 'miel-pomme')
def pavillon(n):
    k, nom = s.k, s.i['id']
    entree = nom == 'accueil'
    fond, revers, au = {'accueil':('teal', 'turquoise', 'or_'), 'gaufres':('framboise','corail','or_'),
                        'pomme':('feuille2','feuille','framboise'), 'comptoir':('orange','or_','teal')}[nom]
    cx = -1.42 if entree else 0
    largeur = (3.82 + n * .771) if entree else (3.59 + .93*n)
    pas = 1.22 if entree else 1.26
    front = -.37
    profondeur = 3.06 + n*.136
    cy = .57
    h = 2.14 + n*.264
    with part('Halle et comptoirs'):
        # Faces en contact, sans recouvrement des dessus ni des pieds de paroi.
        avant, jonction, arriere = -.515, 1.195, 2.025
        box((0, (jonction+arriere)/2, h/2), (largeur-.87, arriere-jonction, h), 'panneau2', b=0)
        box((0, 1.16, 1.59), (largeur-1.21,.11,1.29), 'nuit', b=.03)
        for cote in (-1, 1):
            x = cote*(largeur/2 - .49)
            # Le mur porte le bandeau du toit et descend jusqu’au seuil.
            box((x, (avant+jonction)/2, h/2), (.30, jonction-avant, h), 'bois', b=0)
            box((x, front-.146, .57), (.314,.155,1.14), revers)
        box((0, front, .41), (largeur-1.26,.62,.82), fond, b=.028)
        box((0, front, .869), (largeur-1.10,.79,.098), 'panneau3', b=.022)
        box((0, front-.326, .18), (largeur-1.24,.076,.114), 'or_')
        for j, x in enumerate(rang(k,pas)):
            box((x-.246, front-.067, 1.048), (.36,.29,.26), 'nuit', b=.025)
            box((x-.246, front-.219, 1.077), (.235,.018,.105), 'menthe', b=0)
            for dx in (-.08, 0, .08):
                point_a_lire(f'caisse {j+1} ({dx:+.2f})', (x+cx-.246+dx, front-.228, 1.077))
            # La vitrine reste devant le store, sur la partie plane de la tablette.
            etal = front - .145
            if nom in PRODUITS:
                totem(PRODUITS[nom], (x+.24, etal, .918), .206)
            elif nom == 'comptoir':
                pot(x+.24,etal,.918,.179)
            else:
                tube([(x+.255,etal,.92),(x+.255,etal,1.143)], .06, 'or_',8)
                boule((x+.255,etal,1.15), .12, 'lueur',8,5)
            employe(x+cx,.46)
            if entree:
                # Passage intérieur décalé à droite. Les guichets restent face au parvis.
                place((x+cx,front-.932,0), [(x+cx-.13,front-1.64,0)],
                      [(x+cx+.19,-1.485,0), (2.65,-1.485,0), (2.65,2.60,0)],
                      vers_parc=True, mode='guichet')
            else:
                place((x,front-.932,0), [(x-.15,front-1.64,0)], [(x+.15,front-1.66,0)])
        box((0, front-.19, h-.225), (largeur-.42, .46,.46), 'panneau3')
        if n == 1:
            auvent(largeur-.15, front-.282, h-.18, .70, au, 'creme', rayon=.14)
        else:
            auvent(largeur-.15, front-.38, h-.18, .831, au, 'creme')
        sommet = toit(largeur, profondeur, cy, h, fond, revers)
        rayon = (.787 + .044*n) if entree else (.56 + .043*n)
        symbole(nom, sommet-.034, rayon)
        if n >= 3:
            for cote in (-1,1):
                x = cote*(largeur/2-1.19)
                cyl((x,cy,sommet), .045, .62+.12*(n-3), 'sombre', 7)
                boule((x,cy,sommet+.64+.12*(n-3)), .14, 'lueur', 8, 4)
                if n >= 4:
                    box((x+.21,cy,sommet+.46), (.445,.056,.29), au, b=.02)
        if entree:
            for v in PILE[-1].v:
                v.x += cx
    if entree:
        # Le nom se lit au-dessus de l'abeille, même quand les cadrans des
        # clients occupent la façade. Les deux appuis suivent le pan arrière.
        fond_toit = cy + profondeur*.5
        milieu, niveau = fond_toit-.16, sommet+1.43
        hauteur, angle = 1.04+.04*n, 32
        pente = (min(.91, .24*profondeur)+.01) / (profondeur*.5-.19)
        with part('Montants du panneau'):
            for cote in (-1, 1):
                x = cx + cote*(largeur*.5-.71)
                pied = h+.15+(fond_toit-milieu)*pente
                montant_enseigne((x, milieu, niveau), hauteur, angle, pied, -math.degrees(math.atan(pente)))
        enseigne_guichet(s.titre.upper(), (cx, milieu, niveau), min(largeur+.72, 7.88),
                         hauteur, angle, fond='nuit')
    for cote in (-1,1):
        with part('Jardinière'):
            bac(cote*(s.l/2-.54), -1.27, 'framboise' if not entree else 'jaune', .81)


@gabarit('miel-cabines')
def pavillon_sanitaire(n):
    w, h = 3.59 + n, 2.16 + .26*n
    with part('Pavillon sanitaire'):
        box((0, 1.95, h/2), (w-.55,.51,h), 'panneau')
        for x in rang(s.k+1, 1.35):
            box((x, .598, h/2), (.13, 2.195, h), 'turquoise')
            box((x, -.55, 1.03), (.14,.124,2.06), 'teal')
        for x in rang(s.k, 1.35):
            box((x, 1.67, .93), (.92,.13,1.86), 'teal')
            box((x, 1.589, .865), (.78,.09,.133), 'ivoire')
            box((x, .48, .025), (1.21, 2.19, .05), 'ivoire', b=0)
            box((x, -.93, .025), (1.345, .61, .05), 'creme', b=.012)
            store_cabine((x, -.55, 2), 1.19, 'turquoise')
            place((x+.087,.43,0), [(x+.087,-1.47,0)], [(x+.087,-1.39,0)], mode='cabine')
        # Fermer le dessus des ouvertures même aux grands niveaux.
        if h > 2.43:
            box((0, -.55, (2.005+h-.415)/2), (1.35*s.k, .076, h-.42-2), 'teal')
        box((0, -.49, h-.21),(w-.39,.33,.41),'creme')
        haut = toit(w, 3.65, .674, h, 'turquoise', 'teal')
        # Le bandeau suit l’angle de la vue du joueur au lieu de présenter sa tranche.
        for cote in (-1, 1):
            box((cote*.66, .64, haut+.11), (.11, .11, .22), 'teal', b=.009)
        box((0,.76,haut+.53), (1.94,.145,.97), 'ivoire', rot=(-28,0,0), b=.042)
        box((0,.683,haut+.571), (1.80,.032,.84), 'bleu', rot=(-28,0,0), b=.013)
        texte('WC', (0,.652,haut+.592), .91, 'ivoire', rot=(62,0,0))
        for x in rang(s.k, 1.35):
            # Plaque centrée sur la rive visible, au droit de la porte.
            box((x,-1.167,h+.051), (.476,.086,.226),'bleu',b=.008)
    for cote in (-1,1):
        with part('Massif'):
            bac(cote*(s.l/2-.58), -.91, 'rose', .9)


# L'enveloppe est une seule surface fermée. Les coutures, les losanges et
# le feston sont portés par ses faces et survivent au changement de zoom.
def enveloppe(n, r, h, z0):
    fuseaux, subdiv = 12 if n < 4 else 16, 6
    m = fuseaux * subdiv
    profils = [(0,.25),(.07,.345),(.2,.565),(.33,.79),(.414,.91),(.486,.968),
               (.547,.994),(.608,1),(.67,.986),(.76,.941),(.86,.814),(.936,.604),
               (.982,.342),(1,.148)]
    vs, fs, mat = [], [], []
    for k, (t, rr) in enumerate(profils):
        for j in range(m):
            a = tau*j/m
            ondulation = sin(pi*(j % subdiv)/subdiv)**2
            # Les coutures s'effacent progressivement aux deux calottes.
            relief = 1+.028*ondulation*sin(pi*t)
            rayon = rr*r*relief
            dz = -.026*ondulation if k in (4,8) else 0
            vs.append((rayon*cos(a), rayon*sin(a), z0+h*(t+dz)))
    for k in range(len(profils)-1):
        for j in range(m):
            q, v = divmod(j,subdiv)
            a, b = k*m+j, k*m+(j+1)%m
            fs.append((a,b,b+m,a+m))
            motif = ('orange','or_','corail2','jaune') if n < 3 else ('or_','corail2','framboise','orange')
            couleur = motif[q%4]
            if q%4 == 1 and k > 8:
                couleur = 'creme'
            if 4 <= k < 8:
                couleur = 'creme'
            if k == 0:
                couleur = 'sombre'
            if k == 12:
                couleur = 'or_'
            mat.append(couleur)
    fs.extend([tuple(range(m-1,-1,-1)), tuple((len(profils)-1)*m+j for j in range(m))])
    emit(vs, fs, mat+['sombre','or_'], smooth=True, detail=0)
    for j in range(fuseaux):
        a = tau*(j+.5)/fuseaux
        milieu = (1.004*r + .018)
        # Écusson taillé en pointe, posé sur la bande ivoire.
        tangente = (-sin(a), cos(a))
        haut = .093*h
        largeur = .138*r
        motif = 'teal' if n < 4 or j%2 else 'framboise'
        p = [(milieu*cos(a)+dx*tangente[0], milieu*sin(a)+dx*tangente[1], z0+.545*h+dh)
             for dx, dh in ((0,-haut),(largeur,0),(0,haut),(-largeur,0))]
        cap = [(x+.066*r*cos(a), y+.066*r*sin(a), z) for x,y,z in p]
        emit(p+cap, [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)], motif)
    tube([(0,0,z0+h), (0,0,z0+h+.132), (0,0,z0+h+.26)],
         [.158*r,.105*r,.085*r], ['orange']*16+['or_']*16+['orange','or_'],16)
    if n == 5:
        for j in range(8):
            a = tau*j/8
            boule((.105*r*cos(a),.105*r*sin(a),z0+h+.159),.1,'lueur',7,4)


def poste_amarre(x, y, h):
    cyl((x,y,0),.132,h,'bois',10)
    cyl((x,y,h),.146,.083,'or_',10)
    cyl((x,y,.089),.142,.092,'teal',10)


def piste(n, largeur, profondeur):
    for sens in (-1,1):
        x = sens*largeur
        with part('Bornes et amarre'):
            P = [(x, y) for y in (-profondeur, -.7, 1.65, profondeur)]
            P += [(sens*(largeur - 2), profondeur)]
            amarre = []
            for j, (xx, yy) in enumerate(P):
                poste_amarre(xx, yy, .72)
                if j:
                    u,v = P[j-1]
                    amarre.append(((xx+u)/2,(yy+v)/2,.39))
                amarre.append((xx,yy,.56))
            tube(amarre,.035,'corde',6)
        with part('Massif du quai'):
            bac(sens*(largeur-.61), profondeur-.73, 'framboise' if sens == 1 else 'jaune')
    with part('Manche à air'):
        avant = largeur > 6
        vent(largeur-(1.26 if avant else 1.42), 1.32-profondeur if avant else profondeur-1.4, 2.45+.19*n)
    employe(-largeur+.72,-profondeur+.28)


def nacelle(xs, course, luxe=False):
    demilargeur = max(abs(x) for x in xs) + .47
    # Les deux extrémités latérales sont libres. Première place attribuée au fond.
    for rang_place, x in enumerate(reversed(xs)):
        a = demilargeur + .49
        # Un voyageur salue pendant que son voisin regarde le paysage.
        # Les deux poses gardent les pieds au même niveau, même à la descente.
        pose = 'joie' if rang_place % 2 == 0 else 'debout'
        place([(x,0,.01),(x,0,course+.01),(x,0,.01)],
              [(-a,-2.16,0),(-a,0,0)], [(a,0,0),(a,-2.16,0)], mode='elevation', cap=180, pose=pose)
    w = demilargeur
    box((0,0,.004),(2*w,1.35,.008),'clair', b=0)
    for side in (-1,1):
        y = .622*side
        box((0,y,.395),(2*w,.116,.774),'teal' if luxe else 'bois',b=.03)
        for k in range(4):
            box((0,y+side*.062,.119+.16*k),(2*w-.071,.024,.098),
                'turquoise' if luxe else ('panneau2','clair')[k%2],b=0)
        box((0,y,.822),(2*w+.035,.15,.082),'or_' if luxe else 'sombre',b=.02)
        for x in (-w+.09,w-.09):
            box((x,y,.468),(.101,.187,.901),'sombre',b=.01)
            cyl((x,y,.9185),.084,.111,'or_',8)
        if luxe:
            for x in xs:
                boule((x,y+.071*side,.452),.179,'or_',10,5,(1,.22,1))
                boule((x,y+.11*side,.452),.127,'nuit',10,5,(1,.19,1))
        else:
            for x in rang(1 if w < 1.8 else 3, w*.59):
                fleur(x,y+.108*side,.453,.313,'jaune',True)
    return w


@gabarit('miel-envol')
def montgolfiere(n):
    r, h = 2.18+.377*n, 4.55+.58*n
    z0, course = 2.67+.1*n, 2.13+.34*n
    piste(n, 5.07, 3.97)
    with mobile('aerostat','elevation',(0,0,0),course):
        w = nacelle(rang(s.k, 1 if n == 1 else .672),course)
        enveloppe(n,r,h,z0)
        cyl((0,0,z0-.24),r*.237,.24,'teal',20,r*.254)
        for sx in (-1,1):
            for sy in (-1,1):
                a = (sx*(w-.09),sy*.622,.96)
                b = (sx*(.65*r),sy*(.32*r),z0+.32*h)
                tube([a,b],.043,'sombre',7)
                if n >= 2:
                    tube([a,(sx*.18*r,sy*.136*r,z0-.1)],.029,'corde',6)
        cyl((0,0,z0-.51),.31,.27,'nuit',12,.38)
        cyl((0,0,z0-.59),.22,.08,'lueur',12,.28)


# La coque est alignée sur X. Nez à gauche, empennage en croix à droite.
@gabarit('miel-zeppelin')
def dirigeable(n):
    r, L = 1.77 + n*.259, 4.86 + .478*n
    centre, course = 4.54+.474*n, 2.42+.39*n
    piste(n, 7.46, 4.28)
    with mobile('aeronef','elevation',(0,0,0),course):
        w = nacelle(rang(s.k, .829), course, True)
        profil = [(-1,.117),(-.98,.31),(-.89,.59),(-.71,.812),(-.633,.883),(-.4,.986),
                  (-.335,1),(.1,.994),(.18,.972),(.43,.861),(.49,.812),(.69,.592),(.845,.38),(.98,.157)]
        m = 24
        bandes = []
        for j in range(len(profil)-1):
            for k in range(m):
                couleur = ('teal','turquoise','creme','creme','or_','jaune')[k//4]
                if j in (0,3,5,7,9,12):
                    couleur = 'or_' if j != 7 else 'framboise'
                elif j in (2,11) and n >= 3:
                    couleur = ('framboise','creme')[k//2 % 2]
                bandes.append(couleur)
        loft([(a*L,b*r,b*r,0) for a,b in profil],bandes+['nuit','nuit'],m,True,at=(0,0,centre),rot=(0,90,0))
        boule((-L,0,centre),.37,'or_',12,6,(.83,1,1))
        # Croix de dérive, avec une bande de couleur visible au loin.
        for j in range(4):
            p = [(u*L, f, v*r) for f in (-.073,.073)
                 for u,v in ((.55,.29),(.67,.87),(.89,1.16),(1,1.1),(.968,.31),(.75,.11))]
            fs = [tuple(reversed(range(6))),tuple(range(6,12))] + [
                (k,(k+1)%6,(k+1)%6+6, k+6) for k in range(6)]
            emit(p,fs,['framboise','framboise','or_','jaune','or_','nuit','nuit','framboise'],
                 at=(0,0,centre),rot=(90*j,0,0))
        for cote in (-1,1):
            for sens in (-1,1):
                tube([(cote*(w-.09),sens*.622,.96),
                      (cote*.48*L,sens*r*.569,centre-.448*r)],.069,'sombre',8)
                tube([(cote*(w-.09),sens*.622,.96),
                      (cote*.18*L,sens*r*.486,centre-.561*r)],.045,'corde',7)
            # Nacelles moteur avec couronne dorée.
            y = cote*r*.892
            z = centre - .58*r
            tube([(-.89,y,z),(-.72,y,z),(.88,y,z)],[.48,.48,.33],['or_']*12+['teal']*12+['or_','teal'],12)
            tube([(-.93,y,z),(-.89,y,z)],.34,'nuit',12)
            boule((-.99,y,z),.178,'lueur',9,4)
        # Diadème haut et fanal pour les deux plus grands dirigeables.
        if n >= 4:
            cyl((-.39*L,0,centre+.85*r),.407,.353*r,'teal',10,.516)
            cyl((-.39*L,0,centre+1.203*r),.545,.19,'or_',10)
            boule((-.39*L,0,centre+1.203*r+.218),.219,'lueur',10,5)


# Carrousel debout. Le tour de piste libre donne accès au rail extérieur,
# les tiges de maintien restent à l'intérieur du cercle décrit par les visiteurs.
@gabarit('miel-ronde')
def ronde(n):
    r, z = 2.45 + n*.402, 2.46 + .335*n
    nb = s.k
    with part('Billets de la ronde'):
        for x in (-5.285, 5.285):
            bac(x,-4.88,'jaune')
            poste_amarre(x,-4.15,1.58)
    with mobile('ruche', 'rotation', (0,0,0), 2):
        cyl((0,0,0),r,.008,'panneau',36,smooth=False)
        cyl((0,0,.008),r-.91,.114,'teal',32)
        cyl((0,0,.122),.91,z-.122,'bois',16,.74)
        for k in range(7):
            cyl((0,0,.162+k*.279),1.01+.098*sin(k*pi/6),.245,
                'or_' if k % 2 else 'orange',16)
        # Grand toit de toile en quartiers avec festons.
        secteurs = 24
        bandes = [('or_', 'creme', 'framboise', 'creme')[j//2 % 4] for j in range(secteurs)]
        bord = r - .49
        loft([(z,bord,bord,0),(z+.21,bord+.014,bord+.014,0),
              (z+.82+.085*n,1.1,1.1,0),(z+1.25+.103*n,.5,.5,0)],
             bandes*3+['creme','teal'], secteurs, False)
        haut = z+1.25+.103*n
        cyl((0,0,haut),.53,.168,'or_',14)
        abeille(0,0,haut+.58+.05*n,.73+.095*n)
        for k in range(nb):
            a = -pi/2 + tau*(k+.5)/nb
            # Le visiteur se tient à l'extérieur de la rampe et regarde dans le sens du tour.
            x, y = (r-1.10)*cos(a), (r-1.10)*sin(a)
            cyl((x,y,.122),.072,z-.122,'teal',9)
            fleur(x,y,1.79,.305, 'creme' if k%2 else 'framboise',True)
            # Une alvéole sous les pieds et une lanterne à son aplomb, même au fond.
            chemin = [((r-.41)*cos(a+tau*j/40), (r-.41)*sin(a+tau*j/40), .01) for j in range(81)]
            px, py, sol = chemin[0]
            cyl((px,py,.008), .312, sol-.008, 'or_' if k%2 else 'orange', 6, smooth=False)
            boule((bord*cos(a),bord*sin(a),z+.04), .166, 'chaud',7,4)
            entree, sortie = allees_manege(a, r+1.185, r+.665)
            place(chemin, entree, sortie, pose='debout', mode='manege')
    employe(-4.84,-3.93)


def ombrelle(x, y, h, r, teinte, petales=False, visees=()):
    axe = support_degage(x, .116, visees, (x-.52, x+.52))
    cyl((axe,y+.77,0), .116, h+.16, 'feuille2' if petales else 'sombre', 10)
    poutre((axe,y+.77,h-.62),(x,y,h+.12),.132,.132,'bois')
    cyl((axe,y+.77,0),.24,.39,'teal',10,.205)
    if petales:
        for j in range(10):
            a = tau*j/10
            boule((x+.48*r*cos(a), y+.48*r*sin(a), h+.09*(j%2)), .56*r, teinte if j%2 else 'creme',
                  10, 5, (1,.43,.205),rot=(0,-12,360*j/10))
        boule((x,y,h+.16), .365*r, 'or_', 14, 7, (1,1,.59))
    else:
        cols = [teinte if j%2 else 'creme' for j in range(12)]
        loft([(0,r,r,0),(.143,r,r,0),(.77,.139,.139,0)],cols*2+['panneau','teal'],
             12,False,at=(x,y,h))
        boule((x,y,h+.83),.124,'or_',8,5)


@gabarit('miel-pollen','miel-terrasse')
def belvedere(n):
    champ = s.i['id']=='pollen'
    m = 'feuille2' if champ else 'teal'
    with part('Les fleurs' if champ else 'Terrasse panoramique'):
        h = 2.45 + .47*n
        # Un comptoir de pots ou des longues-vues, placés derrière la station.
        largeur = 2.46 + 1.38*n
        postes = rang(s.k, .866)
        ecart, rayon = .151, .142
        visees = [] if champ else [(x+c*ecart, rayon) for x in postes for c in (-1, 1)]
        for sign in (-1,1):
            x = sign*(2.14+.069*n)
            teinte = ('rose' if sign == -1 else 'framboise') if champ else ('teal' if sign == -1 else 'or_')
            ombrelle(x, 1.04, h+(sign+1)*.172, 1.39+.20*n, teinte, champ, visees)
        box((0,.909,.499),(largeur,.143,.193),m)
        # Le fond du pot (diamètre 37,2 cm) repose entièrement sur la tablette.
        box((0,.906,.813),(largeur+.054,.48 if champ else .218,.14),'clair')
        for x in rang(n+2, (largeur-.18)/(n+1)):
            box((x,.917,.391),(.097,.109,.782),'bois',b=.017)
        for j,x in enumerate(postes):
            if champ:
                cyl((x,.903,.883),.186,.232,'ocre',10,.231)
                cyl((x,.903,1.115),.254,.064,'panneau',10)
                cyl((x,.903,1.179),.039,.213,'feuille2',7)
                fleur(x,.879,1.332,.188,('rose','creme','jaune')[j%3],True)
            else:
                cyl((x,.919,.883), .081,.291,'teal',8)
                for side in (-1,1):
                    xx = x+side*ecart
                    tube([(xx,.665,1.124),(xx,1.13,1.307),(xx,1.273,1.361)],
                         [.088,.118,rayon], ['nuit']*10+['or_']*10+['nuit','or_'],10)
            place((x,.264,0), [(x-.15,-1.34,0)], [(x+.15,-1.35,0)], pose='travail',cap=0)
        if n >= 3:
            for side in (-1,1):
                bac(side*(s.l/2-.572),.071,'framboise' if not champ else 'creme',.837)
    with part('Massifs de bordure'):
        for side in (-1,1):
            bac(side*(s.l/2-.67),-2.52,'jaune' if champ else 'framboise',.748)
    employe(0,1.57)
