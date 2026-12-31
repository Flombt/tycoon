"""Grande Marée · Les Salines du Phare. Axes Blender, façade au sud."""
from gabarits import *


def _volume(rings, colors, base, top, uv=None, fan=False):
    """Anneaux ordonnés, sans coupes superposées entre bandes de couleur."""
    m = len(rings[0])
    faces = [tuple(reversed(range(m)))]
    mats = [base]
    for j, tint in enumerate(colors):
        for i in range(m):
            a, b = j*m+i, j*m+(i+1)%m
            faces.append((a, b, b+m, a+m))
            mats.append(tint[i] if isinstance(tint, list) else tint)
    faces.append(tuple(range((len(rings)-1)*m, len(rings)*m)))
    mats.append(top)
    # Le bord festonné n'est pas plan. Le refermer côte par côte.
    if fan:
        faces, mats = faces[1:-1], mats[1:-1]
        for j, tint in ((0, base), (len(rings)-1, top)):
            for k in range(m//2-1):
                q = tuple(j*m+i for i in (k,k+1,m-2-k,m-1-k))
                faces.append(q if j else q[::-1])
                mats.append(tint)
    emit([v for ring in rings for v in ring], faces, mats, uv=uv, detail=0)


def _water(a, low, high, n):
    """UV négatifs de nappe_eau. La profondeur reste inscrite dans le maillage."""
    water = .10
    outline = arrondi(rect(-a, a, low, high), 1.18, 5)
    with part('Eau Salines'):
        rings, uv = [], []
        for offset, z, depth in ((0, 0, 0), (0, water, 0), (-.12, water, .12),
                                 (-.33, water, .33), (-.94, water, 1)):
            rings.append([(x, y, z) for x, y in decale(outline, offset)])
            uv += [(-1., depth)] * len(outline)
        _volume(rings, ['eau', 'ecume', 'onde1', 'eau'], 'eau', 'eau', uv)
    # Trois rouleaux à crête cintrée. Excursion physique ±0,55 m dans Unity.
    with mobile('houle', 'houle', vitesse=1):
        for j in range(3):
            y = low+1.50+(high-low-2.76)*j/2
            rings = []
            for i in range(19):
                t = i/9-1
                x, yy = (a-.91)*t, y-.30*(1-t*t)
                h = (.17+.035*j+.012*n)*(1-.83*t*t)
                rings.append([(x, yy+dy, water+h*dz) for dy, dz in
                              ((-.39, 0), (-.09, .90), (.05, 1), (.46, .05))])
            # Le maillage mobile utilise uniquement la palette. Les matériaux
            # eau et eau2 seraient aussi exportés dans la nappe statique.
            _volume(rings, [['onde2', 'ecume', 'onde1', 'onde3']]*18, 'onde2', 'onde2')

    # Le même contour fixe les accès, la garde aux rives et toutes les places.
    cols = (5, 7, 6, 8, 10)[n-1]
    rows = s.k // cols
    assert rows*cols == s.k
    for row in range(rows):
        for col in range(cols):
            x = (2*col/(cols-1)-1)*(a-1.08)
            y = low+1.55+(high-low-2.75)*row/(rows-1)
            spot = (x, y, -.50)
            def ramp(side):
                return [(side*s.l/4, low+dy, z) for dy, z in
                        ((-.4, 0), (.04, 0), (.76, -.50))]
            place(spot, [*ramp(-1), spot], list(reversed(ramp(1))),
                  pose='joie' if (row+col)%3 == 0 else 'barbote', mode='vague')


def _shell(n, y, z):
    """Coquille Saint-Jacques en céramique, neuf côtes et liséré solaire."""
    # Chaque côte naît du même talon, se déploie puis se festonne au bord.
    ribs = 9
    m = 2*ribs+1
    height = 3.02+.32*n
    with part('Conque des Salines'):
        rings = []
        for scale in (0, .28, .81, .935, 1):
            front, back = [], []
            for i in range(m):
                t = i/ribs-1
                theta = 1.18*t
                edge = (1 if i%2 else .912)*(1-.09*t*t)
                x = .68*t*(1-scale)+scale*height*math.sin(theta)*edge
                h = scale*height*math.cos(theta)*edge
                # Le flanc arrière demeure dans l'aplomb de la digue.
                cy = y+.27*h
                d = .19 + (.27 if i%2 else .02)*math.sin(scale*2.7)
                front.append((x, cy-d, z+h+.045*abs(t)*(1-scale)))
                back.append((x, cy+.19, z+h+.045*abs(t)*(1-scale)))
            rings.append(front+back[::-1])
        pink = ['framboise' if i%2 else 'rose' for i in range(m-1)]
        _volume(rings, ['or_', pink+['framboise']*(m+1),
                        'rose', 'jaune'], 'or_', 'creme', fan=True)


def _beacon(x, y, z):
    with part('Feu de marée'):
        rings, mats = [], []
        for h, r, color in [(0,.53,None),(.14,.68,'teal'),(.32,.68,'nuit'),
                             (1,.56,'creme'),(1.7,.49,'framboise'),(2.42,.42,'creme'),
                             (2.54,.73,'teal'),(2.70,.73,'nuit'),(2.78,.41,'jaune'),
                             (3.40,.41,'lueur'),(3.47,.73,'nuit'),(3.94,.11,'framboise'),
                             (4.12,.06,'or_')]:
            rings.append([(x+r*math.cos(i*TAU/14), y+r*math.sin(i*TAU/14),
                           z+h+(.03 if h == 0 and i else 0)) for i in range(14)])
            if color:
                mats.append(color)
        _volume(rings, mats, 'teal', 'jaune')


@gabarit('atoll')
def atoll(n):
    a = (5.76, 6.37, 7.04, 7.65, 8.27)[n-1]
    low, high = s.F+3.65-.55*(n-1), 3.55+.18*(n-1)
    wall = 1.28+.32*n
    _water(a, low, high, n)
    # La digue constitue la Structure qui fixe le pivot d'import.
    line = arrondi(rect(-a, a, high+.06, s.p/2-.16), .40, 4)
    rings = [[(x,y,h) for x,y in decale(line, offset)] for h,offset in
             ((0,0), (.19,0), (wall-.46,0), (wall-.27,.045), (wall-.12,.06), (wall,0))]
    _volume(rings, ['teal', 'turquoise', 'creme', 'framboise', 'rose'], 'teal', 'creme')
    _shell(n, high+.49, wall)
    if n >= 2:
        with part('Épis de sel'):
            for sign in (-1, 1):
                for i in range(n-1):
                    h = 1.1 + ((3*i+n)%4)*.36
                    y = high-.83-1.37*i
                    x = sign*(a+.36)
                    loft([(0,.29,.41,0),(h*.58,.27,.39,.11),
                          (h*.83,.22,.28,.18),(h,.045,.06,.12)],
                         ('rose','menthe','creme','framboise')[i], 6,
                         smooth=False, at=(x,y,0))
    if n >= 3:
        with part('Écailles de nacre'):
            for sign in (-1, 1):
                for i in range(3):
                    boule((sign*(2.15+i*1.16),high+.69,wall+.33),.33,
                          'jaune' if i == 1 else 'rose',12,6)
    if n >= 4:
        _beacon(-a+1.06, high+1.06, wall)
    if n == 5:
        _beacon(a-1.06, high+1.06, wall)
