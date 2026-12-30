"""Sprint des Pins. Les mêmes sections guident les roues, la chaussée et les protections."""
from gabarits import *


def axe(n):
    # Le nez de chaque kart reste sur la piste, même à son apparition et à sa sortie.
    a = s.l / 4 + .54 * (n - 1)
    haut = s.p / 2 - 1.94 - .54 * (5 - n)
    r = 2.45
    ys = s.F + 2.35
    # (x, y, normale à droite x et y). Première section en pente douce au seuil.
    sections = [(-a, ys + d, 1., 0.) for d in (0, .39, 1., 1.62, 1.92, 2.22, 2.52, 3.13)]
    for j in range(10):
        t = math.pi * j / 18
        c, v = math.cos(t), math.sin(t)
        sections.append((-a + r - r*c, haut - r + r*v, c, -v))
    milieu = [(j * (a - r) / 5, haut, 0., -1.) for j in range(-4, 5)]
    return sections + milieu + [(-x, y, -u, v) for x, y, u, v in sections[::-1]]


def chaussee(axe):
    # Profil fermé commun, y compris les damiers. Aucune seconde surface de peinture.
    profil = [(-1.64,.34), (-1.47,.34), (-1.44,.115), (-1.23,.09)]
    profil += [(i*.30, .055) for i in range(-4, 5)]
    profil += [(-x,h) for x,h in reversed(profil[:4])]
    m = len(profil)
    vertices, faces, mats = [], [], []
    def face(f, mat):
        faces.append(f)
        mats.append(mat)
    for i, (x, y, u, v) in enumerate(axe):
        e = min(i, len(axe)-1-i)
        for t, h in profil:
            vertices.extend([(x+t*u, y+t*v, 0), (x+t*u, y+t*v, .008 if e <= 3 and abs(t)<1.22 else h)])
        j = i*2*m
        if e == 0:
            for a in range(j, j+2*m-2, 2):
                f = (a, a+2, a+3, a+1)
                face(f if i == 0 else f[::-1], 'anthracite')
        if not i:
            continue
        damier = min(i, len(axe)-i) in (4, 5, 6)
        for k in range(m-1):
            a = j + 2*k
            b = a - 2*m
            face((b,a,a+2,b+2), 'anthracite')
            if k in (0, 14):
                mat = 'turquoise' if i%4 < 2 else 'nuit'
            elif k < 4 or k >= 12:
                mat = 'corail' if i%2 else 'ivoire'
            else:
                mat = ('ivoire' if (i+k)%2 else 'caoutchouc') if damier else 'anthracite'
            face((b+1,b+3,a+3,a+1), mat)
        a = j + 2*m - 2
        face((j-2*m,j-2*m+1,j+1,j), 'nuit')
        face((a-2*m,a,a+1,a-2*m+1), 'nuit')
    emit(vertices,faces,mats,detail=0)


def portique(x, y, niveau):
    # Le bas du bandeau est à plus de deux mètres au-dessus de la piste.
    h = 2.52 + .16 * niveau
    with part('Portique de chronométrage'):
        for cote in (-1, 1):
            pied = x + cote*1.88
            box((pied,y,h/2),(.26,.45,h), 'nuit')
            box((pied,y-.25,h*.52),(.18,.05,h*.82), 'citron')
        box((x,y,h+.21),(4.13,.91,.42),'corail', b=.07)
        box((x,y-.50,h+.21),(2.72,.09,.34),'nuit')
        for k in range(-2,3):
            tube([(x+k*.51,y-.545,h+.21),(x+k*.51,y-.61,h+.21)],
                 .135,'menthe' if k >= 0 else 'lueur', 12, False)


def chrono(n):
    # Tour de contrôle compacte et grande montre à aiguille, tournée vers le public.
    x, y = (-1.95, -3.48) if n >= 4 else (0, -2.13)
    h = (1.10,1.35,2.44,2.64,3.10)[n-1]
    with part('Cabine du commissaire'):
        box((x,y,h*.33),(1.6,1.25,h*.66),'turquoise',b=.12)
        box((x,y,h*.83),(1.54,1.18,h*.34),'vitre',b=.10)
        box((x,y,h+.10),(2.12,1.65,.20),'corail',b=.07)
        for j in (-1,1):
            box((x+j*.58,y-.63,h*.83),(.07,.08,h*.34),'ivoire')
        if n >= 3:
            z = h + .94
            tube([(x,y-.22,z),(x,y+.22,z)],.74,'nuit',24)
            tube([(x,y-.28,z),(x,y-.22,z)],.61,'citron',24)
            for k in range(12):
                t = k*math.pi/6
                box((x+.51*math.sin(t),y-.31,z+.51*math.cos(t)),(.058,.06,.058),'nuit',b=0)
            poutre((x,y-.33,z),(x+.31,y-.33,z+.3),.10,.07,'nuit',0)
            box((x,y,z+.84),(.36,.28,.20),'corail')
    employe(x+1.24,y-.68,0)


def tribune(n):
    with part('Gradins'):
        for i in range(4):
            y = -1.60 + .79*i
            h = .32 + .38*i
            box((0,y,h/2),(7.22,.78,h),'ardoise',b=.04)
            for j in range(-4,5):
                mat = 'citron' if j == 0 else 'corail' if (j+i)%2 else 'ivoire'
                box((j*.77,y,h+.10),(.65,.59,.20), mat,b=.06)
                box((j*.77,y+.25,h+.36),(.65,.09,.32), mat)
        if n == 5:
            for x in (-3.38, 0, 3.38):
                box((x,1.44,1.89),(.19,.21,3.78),'nuit')
            box((0,1.44,3.89),(7.82,.33,.22),'ivoire')
            for j in range(-3,4):
                box((j*1.16,.19,4.14),(1.15,3.27,.28),
                    'turquoise' if j%2 else 'ivoire',b=.075)
            box((0,-1.50,4.10),(8.2,.11,.21),'corail')


@gabarit('pins')
def sprint(n):
    ligne = axe(n)
    with part('Autodrome'):
        chaussee(ligne)
    course = [(x,y,.008 if min(i,len(ligne)-5-i)<=1 else .055) for i,(x,y,u,v) in enumerate(ligne[2:-2])]
    for _ in range(s.k):
        place(course, [(x,y,z) for (x,y,_,_),z in zip(ligne[:2],(.008,.008))],
              [(x,y,z) for (x,y,_,_),z in zip(ligne[-2:],(.008,.008))],
              lane=0,pose='pilote',mode='piste',prop='kart')
    x, y, _ = course[0]
    chrono(n)
    with part('Feu de départ'):
        xx = x+1.94
        box((xx,y-.27,.71),(.19,.21,1.42),'argent')
        box((xx,y-.27,1.97),(.53,.43,1.10),'nuit', b=.10)
        for k,m in enumerate(('menthe','citron','corail')):
            z = 1.64 + k*.33
            tube([(xx,y-.485,z),(xx,y-.56,z)],.135,m,12,False)
    if n >= 2:
        portique(x,y+1.36,n)
    if n >= 4:
        tribune(n)
    if n == 5:
        portique(-x,y+1.36,n)
