'''Grand Prix du Viaduc. Un seul profil fermé, deux voies piétonnes distinctes.'''
from gabarits import *


def _axe(n):
    # La ligne droite haute reste horizontale entre les deux raccords circulaires.
    a = s.l / 4
    largeur = a + .2 + .76 * n
    fond = s.p / 2 - 7 + n
    haut = .49 + .39 * n
    rayon = 2.85
    depart = s.F + 2.65
    cote = [V((-a, depart, .008))]
    for j in range(17):
        t = j / 16
        u = (1 - math.cos(math.pi * t)) / 2
        y = depart + 1 + (fond - rayon - depart - 1) * t
        cote.append(V((-a - (largeur - a) * u, y, .008 + (haut - .008) * u)))
    portee = largeur - rayon
    for j in range(1, 11):
        t = j * math.pi / 20
        cote.append(V((-portee - rayon * math.cos(t), fond - rayon + rayon * math.sin(t), haut)))
    taille = math.ceil(portee / .57)
    cote += [V((-portee * (1 - j / taille), fond, haut)) for j in range(1, taille)]
    ligne = cote + [V((0, fond, haut))] + [V((-v.x, v.y, v.z)) for v in cote[::-1]]
    return ligne, portee


def _ouvrage(ligne):
    # Un seul volume pour l'asphalte, les vibreurs et la barrière.
    # Les faces se partagent les arêtes, y compris au pied de la rampe.
    ext = HAUT.cross(V((1, 0, 0)))
    chemin = [ligne[0] - ext, *ligne, ligne[-1] - ext]
    profil = [(-1.39, None), (-1.39, .31), (-1.33, .39), (-1.18, .39),
              (-1.13, .046), (-.94, 0), (.94, 0), (1.13, .046), (1.18, .39),
              (1.33, .39), (1.39, .31), (1.39, None)]
    m = len(profil)
    vertices, faces, mats = [], [], []
    for i, q in enumerate(chemin):
        tangente = chemin[min(i+1, len(chemin)-1)] - chemin[max(i-1, 0)]
        droite = tangente.cross(HAUT).normalized()
        for x, dz in profil:
            vertices.append(q + droite * x + HAUT * (dz if dz is not None else -min(.26, q.z)))
        if i == 0:
            continue
        vibreur = 'ivoire' if i % 2 else 'corail'
        teinte = 'nuit' if (i // 3) % 2 else 'turquoise'
        couleurs = [teinte, teinte, vibreur, 'caoutchouc', vibreur, 'anthracite',
                    vibreur, 'caoutchouc', vibreur, teinte, teinte, 'beton2']
        for k, mat in enumerate(couleurs):
            p, r = (i-1)*m + k, (i-1)*m + (k+1)%m
            faces.append((p, r, r+m, p+m))
            mats.append(mat)
    faces += [tuple(reversed(range(m))), tuple(range(len(vertices)-m, len(vertices)))]
    emit(vertices, faces, mats + ['nuit', 'nuit'], detail=0)
    # Piles à chapiteau dans la sous-face de chaque travée.
    last = -3.
    d = 0.
    for i, q in enumerate(ligne):
        if i:
            d += (q - ligne[i-1]).length
        if q.z <= .47 or d - last < 2.4:
            continue
        last = d
        # En pente, la rive basse doit rester au-dessus de tout le chapiteau.
        cyl((q.x, q.y, 0), .41, q.z - .31, 'beton2', 10, r2=.31, smooth=False)
        cyl((q.x, q.y, q.z - .39), .36, .18, 'turquoise', 10, r2=.47, smooth=False)
    for x in (-s.l / 4, s.l / 4):
        for i in range(8):
            for j in range(2):
                box((x + (i-3.5)*.23, ligne[0].y + .48 + j*.23, .017),
                    (.227, .226, .018), 'ivoire' if (i+j)%2 else 'noir', b=0)


def _haubans(sommet, portee, n):
    z = sommet.z + (2.65 if n == 3 else 3.65)
    for sens in (-1, 1):
        x = sens * portee * .55
        for cote in (-1, 1):
            y = sommet.y + cote * 1.59
            bloc(x-.16, x+.16, y-.16, y+.16, 0, z, 'corail', b=.045)
            box((x, y, z + .08), (.39, .39, .16), 'citron')
            for direction in (-1, 1):
                for i in range(1, 4):
                    ancre = x + direction * portee * .145 * i
                    tube([(x, y, z-.12-(3-i)*.37), (ancre, sommet.y + cote*1.27, sommet.z+.32)],
                         .039, 'ivoire', 6)
        poutre((x, sommet.y-1.6, z-.24), (x, sommet.y+1.6, z-.24), .21, .26, 'corail2')
        for j in range(-2, 3):
            box((x, sommet.y+j*.46, z-.41), (.19, .3, .08), 'lueur')


def _tribunes(n):
    # Deux tribunes en éventail avec des auvents en porte-à-faux au dernier niveau.
    for sens in (-1, 1):
        x = sens * 3.15
        for rang in range(4):
            y = -.9 + .66 * rang
            h = .46 + .4 * rang
            box((x, y, h/2), (4.38, .66, h), 'calcaire3', b=.055)
            for place_num in range(7):
                xx = x + (place_num-3)*.59
                m = ('turquoise', 'citron', 'corail')[(place_num//2+rang+sens) % 3]
                box((xx, y, h+.075), (.49, .43, .15), m)
                box((xx, y+.19, h+.34), (.47, .12, .39), m)
        if n == 5:
            for dx in (-1.93, 1.93):
                pied = x+dx
                cyl((pied, 1.74, 0), .105, 3.64, 'nuit', 8)
                poutre((pied, 1.74, 2.5), (pied, -.15, 3.98), .13, .12, 'argent')
            box((x, .26, 3.93), (4.88, 3.56, .19), 'turquoise', rot=(-10, 0, 0))
            box((x, -1.49, 4.24), (4.91, .15, .29), 'ivoire')
            for j in range(-2, 3):
                box((x + j*.84, .26, 4.03), (.14, 3.39, .05), 'menthe', rot=(-10, 0, 0))


@gabarit('viaduc')
def viaduc(n):
    ligne, portee = _axe(n)
    with part('Tablier du Grand Prix'):
        _ouvrage(ligne)
        if n >= 3:
            _haubans(ligne[len(ligne)//2], portee, n)
    with part('Chronométrage'):
        y = s.F + 3.2
        box((0, y, .48), (3.4, 1.54, .96), 'turquoise', b=.12)
        box((0, y, 1.05), (3.61, 1.7, .18), 'ivoire', b=.065)
        for j in range(-2, 3):
            box((j*.53, y-.65, 1.27), (.36, .3, .26), 'nuit')
            box((j*.53, y-.812, 1.27), (.23, .04, .16), 'citron' if j < 1 else 'menthe')
        if n >= 2:
            for x in (-2.15, 2.15):
                cyl((x, y, 0), .13, 2.53, 'nuit')
            box((0, y, 2.58), (5.16, 2.74, .29), 'corail', b=.1)
            box((0, y, 2.8), (4.22, 2., .15), 'citron')
            if n == 5:
                box((0, y, 3.56), (3.63, 1.8, 1.37), 'vitre', b=.19)
                for x in (-1.36, -.45, .45, 1.36):
                    box((x, y-.91, 3.56), (.086, .09, 1.33), 'nuit')
                box((0, y, 4.38), (4.38, 2.31, .27), 'corail')
                cyl((0, y, 4.515), .89, .22, 'ivoire', 24)
                cyl((0, y, 4.735), .68, .14, 'nuit', 24)
                cyl((0, y, 4.875), .45, .35, 'or_', 14, r2=.23)
                cyl((0, y, 5.225), .23, .98, 'citron', 14, r2=.73)
                for sens in (-1, 1):
                    tube([(sens*.38, y, 5.59), (sens*.83, y, 5.51), (sens*.99, y, 6.03),
                          (sens*.58, y, 6.03)], .085, 'or_', 8)
    if n >= 4:
        with part('Gradins de la Corniche'):
            _tribunes(n)
    employe(0, y+.96+ .4, 0)
    for _ in range(s.k):
        place([tuple(q) for q in ligne], [(-s.l/4, s.F+1.42, 0)], [(s.l/4, s.F+1.42, 0)],
              lane=0, pose='pilote', mode='piste', prop='kart')
