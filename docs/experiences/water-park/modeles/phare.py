"""Le Feu tournant, montagne russe aquatique des Salines.

Repère Blender en mètres. L'eau propulse le baigneur dans la montée ouest.
Le même tracé donne la coque moulée, les appuis et la position du bassin.
"""
from gabarits import *


def _optique(n):
    # Fût et galerie d'un seul tenant, rayures colorées par face.
    z = (4.6, 6.1, 7.8, 9.5, 11.1)[n-1]
    r = 1.38 + .15*n
    grenadine = s.C['a']
    pans = 16
    sections = [(0, r, 'nuit'), (.22, r, 'teal'), (.57, r*.86, 'or_')]
    count = 3 if n < 3 else 5
    for j in range(count+1):
        t = j/count
        sections.append((.7+(z-1.23)*t, r*(.85-.31*t),
                         'ivoire' if j % 2 == 0 else grenadine))
    sections.extend([(z-.42, r*.62, 'nuit'), (z-.19, r*.95, 'or_'),
                     (z-.08, r*.95, 'nuit'), (z, r*.85, None)])

    def corps(profil):
        bands = []
        for _, _, mat in profil[:-1]:
            bands.extend([mat]*pans if isinstance(mat, str) else mat)
        loft([(h, rayon, rayon, 0) for h, rayon, _ in profil],
             bands + ['nuit', 'or_'], pans, smooth=False)

    with part('Vigie des Salines'):
        corps(sections)
        # Balcon ajouré, les montants portent les deux lisses.
        if n >= 2:
            for i in range(12):
                a = TAU*i/12
                cyl((r*.78*math.cos(a), r*.78*math.sin(a), z),
                    .037, .54, 'nuit', 6)
            for h in (.28, .54):
                tube([(r*.78*math.cos(TAU*i/12), r*.78*math.sin(TAU*i/12), z+h)
                      for i in range(12)], .04, 'ivoire', 6, ferme=True)
    # La nacelle repose sur le disque de galerie, tourne autour de son axe.
    glass = ['nuit' if j % 4 == 0 else ('lueur' if j < 5 or j >= 13 else 'or_')
             for j in range(pans)]
    with mobile('lanterne', 'toupie', (0, 0, z), vitesse=.68):
        corps([(z, .54*r, 'teal'), (z+.32, .54*r, 'or_'),
               (z+.43, .48*r, glass), (z+1.50, .48*r, 'nuit'),
               (z+1.61, .68*r, grenadine), (z+2.18, .32*r, grenadine),
               (z+2.35, .115, 'or_'), (z+2.63, .065, None)])


def _courbe(n, j):
    # Trois U emboîtés, avec passage de la rampe ascendante à la chute
    # au sommet arrondi. Le retour débouche sur la même rive à chaque palier.
    x = (5.6, 6.5, 6.72, 7.04, 7.12)[n-1] - 1.70*j
    y = (4.1, 5., 5.2, 5.76, 5.79)[n-1] - 1.70*j
    h = (2.65, 4.1, 5.3, 6.95, 8.3)[n-1] - 1.38*j
    start, stop, radius = -5.05, -2.94, 1.75
    a = y - radius
    # Arc gauche, ligne de crête et arc de descente.
    plan = [(-x, start+(a-start)*i/12) for i in range(12)]
    for i in range(7):
        t = math.pi*.5*i/6
        plan.append((-x+radius*(1-math.cos(t)), a+radius*math.sin(t)))
    plan.extend([((x-radius)*(i/6-1), y) for i in range(1,12)])
    for i in range(7):
        t = math.pi*.5*i/6
        plan.append((x-radius+radius*math.sin(t), a+radius*math.cos(t)))
    plan.extend([(x, a+(stop-a)*i/11) for i in range(1,12)])
    points = []
    top = 21
    for i, (u, v) in enumerate(plan):
        if i <= top:
            z = .47 + (h-.47)*(.5-.5*math.cos(math.pi*i/top))
        else:
            t = (i-top)/(len(plan)-1-top)
            z = .20+(h-.20)*(.5+.5*math.cos(math.pi*t))
        points.append(V((u, v, z)))
    return points


def _canal(n, j, points):
    # Section moulée étanche, avec une lucarne sur les parties couvertes.
    mat = [s.C['a'], s.C['b'], 'or_'][j]
    roof = n >= 2 and j == 0 or n >= 4 and j == 1
    vertices, faces, colors = [], [], []
    m = 12
    size = 2*(m+1)
    for i, q in enumerate(points):
        tangent = points[min(i+1, len(points)-1)] - points[max(0, i-1)]
        side = tangent.cross(HAUT).normalized()
        arc = min(1., max(0., (i-15)/3), max(0., (37-i)/3)) if roof else 0
        angle = math.radians(104 + arc*63)
        for radius, direction in ((.64, range(m+1)), (.75, range(m, -1, -1))):
            for k in direction:
                t = angle*(2*k/m-1)
                vertices.append(q+HAUT*(.64-radius*math.cos(t))+side*(radius*math.sin(t)))
        if not i:
            continue
        for k in range(size):
            a = size*(i-1)+k
            b = size*(i-1)+(k+1)%size
            faces.append((a, b, b+size, a+size))
            if k in (m, size-1):
                color = 'ivoire'
            elif k in (5, 6):
                color = 'ecume' if i < 13 and i%3 == 0 else 'onde2'
            elif roof and 17 <= i <= 36 and i%5 == 0:
                color = 'ivoire'
            else:
                color = mat
            colors.append(color)
    # Fermer les tranches par petites faces, sans n-gone concave.
    for offset in (0, len(vertices)-size):
        for k in range(m):
            quad = (k, size-1-k, size-2-k, k+1)
            faces.append(tuple(offset+a for a in (quad[::-1] if offset else quad)))
            colors.append('ivoire')
    emit(vertices, faces, colors, smooth=False, detail=0)
    for i in (0, 4, 8, 12, 16, 20, 24, 28, 32, 36, 40, 43, 46):
        x, y, z = points[i]
        cyl((x, y, 0), .21, .075, 'teal', 8)
        cyl((x, y, .075), .125, z-.15, 'ivoire', 8)


@gabarit('phare')
def phare(n):
    _optique(n)
    lines = [_courbe(n, j) for j in range(s.v)]
    for j, points in enumerate(lines):
        with part('Propulseur ' + str(j+1)):
            _canal(n, j, points)
    # Le dernier point de chaque piste détermine l'ouverture du bassin.
    right, left = lines[0][-1].x+.80, lines[-1][-1].x-.80
    with part('Bassin de freinage'):
        bloc(left, right, -5.03, lines[0][-1].y, 0, .185, 'eau', b=.04)
        for x in (left-.075, right+.075):
            bloc(x-.075, x+.075, -5.03, lines[0][-1].y, 0, .23, 'ivoire', b=.03)
        for line in lines:
            x = line[-1].x
            for dx, dy, r in ((-.45, -3.37, .16), (.42, -3.52, .18), (.32, -3.84, .09)):
                boule((x+dx, dy, .17), r, 'ecume', 8, 4, (1, 1.25, .6))
    for k in range(s.k):
        j = k % s.v
        p = lines[j]
        ride = [(p[0].x, -5.62, 0)] + [(q.x, q.y, q.z-.47) for q in p]
        out = p[-1].x
        ride.extend([(out, -3.45, -.34), (out, -4.5, -.31),
                     (out, -4.95, -.12), (out, -5.55, 0)])
        place(ride, [(p[0].x, -6.05, 0)],
              [(out, -6.05, 0)], lane=j, pose='glisse', mode='glisse')
