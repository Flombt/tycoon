"""Slalom des Esses. Une chaussée à section fermée porte les deux vibreurs et le trajet."""
from gabarits import *


def _ligne(n):
    pi = math.pi
    depart = s.F + 2.25
    large = (4.0, 4.85, 5.65, 6.45, 7.25)[n - 1]
    fond = (2.0, 2.85, 3.70, 4.55, 5.50)[n - 1]
    rayon = 2.0
    bras = []
    for j in range(25):
        t = j / 24
        x = s.l / 4 + (large - s.l / 4) * t * t * (3 - 2*t)
        x += (-1)**n * .77 * math.sin(pi*t)**2
        bras.append((-x, depart + (fond - rayon - depart)*t))
    for j in range(1, 13):
        a = j*pi/24
        bras.append((-large + rayon*(1-math.cos(a)), fond - rayon + rayon*math.sin(a)))
    # La dernière portion plonge vers l'intérieur au dernier palier.
    dos = []
    for j in range(1, 32):
        u = j/32
        creux = (.1, .2, .28, .4, 2.55)[n-1]
        dos.append(((2*u-1)*(large-rayon), fond - creux*math.sin(pi*u)**2))
    return [V((x,y,.04)) for x,y in bras + dos + [(-x,y) for x,y in reversed(bras)]]


def _piste(voie):
    # Le bitume dépasse du départ et de l'arrivée pour y poser le kart en entier.
    points = [voie[0]-V((0,1.1,0)), *voie, voie[-1]-V((0,1.1,0))]
    profil = [(-1.25,0), (1.25,0), (1.25,.15), (1.04,.15), (.95,.04),
              (.06,.04), (-.06,.04), (-.95,.04), (-1.04,.15), (-1.25,.15)]
    m = len(profil)
    faces, verts, teintes = [], [], []
    for j,q in enumerate(points):
        tangent = points[min(len(points)-1,j+1)] - points[max(j-1,0)]
        normal = V((tangent.y,-tangent.x,0)).normalized()
        if j in (0,1):
            normal = V((1,0,0))
        elif j >= len(points)-2:
            normal = V((-1,0,0))
        for d,z in profil:
            verts.append((q.x+d*normal.x,q.y+d*normal.y,.008 if z==.04 and min(j,len(points)-1-j)<4 else z))
        if j:
            vibreur = 'ivoire' if (j//3)%2 else 'turquoise'
            asphalte = 'ivoire' if j in (4,len(points)-4) else 'anthracite'
            centre = 'citron' if j%5 == 0 else asphalte
            teintes += ['anthracite'] + [vibreur]*3 + [asphalte,centre,asphalte] + [vibreur]*3
            for k in range(m):
                a = j*m+k
                b = j*m+(k+1)%m
                faces.append((a-m,a,b,b-m))
    faces += [tuple(range(m)),tuple(range(len(verts)-1,len(verts)-m-1,-1))]
    emit(verts,faces,teintes+['anthracite']*2,detail=0)


def _porte(x,y,h):
    for signe in (-1,1):
        a = x+signe*2.00
        box((a,y,(h+.54)/2),(.20,.20,h-.54),'turquoise')
        box((a,y,.27),(.40,.41,.54),'nuit',b=.06)
        for z in (.8,1.25,1.7):
            box((a,y,z),(.23,.24,.14),'ivoire')
    box((x,y,h+.12),(4.48,.56,.35),'citron',b=.07)
    box((x,y-.25,h+.11),(1.72,.17,.36),'nuit')
    for j in range(5):
        box((x+(j-2)*.31,y-.35,h+.10),(.19,.07,.17),'lueur')


def _tour(x,y,h):
    cyl((x,y,0),.57,h,'citron',12,r2=.40)
    for z in (.15,h-.25):
        cyl((x,y,z),.64,.18,'nuit',12)
    cyl((x,y,h-.05),.81,.16,'turquoise',12)
    cyl((x,y,h+.11),.64,.55,'vitre',12,r2=.77)
    cyl((x,y,h+.66),.89,.16,'citron',12)
    cyl((x,y,h+.82),.19,.23,'corail',8)


@gabarit('esses')
def esses(n):
    voie = _ligne(n)
    with part('Slalom'):
        _piste(voie)
    with part('Poste des commissaires'):
        box((0,-4.75,.41),(2.3,.83,.82),'turquoise',b=.10)
        box((0,-4.75,.87),(2.42,.94,.13),'ivoire')
        for x in (-.86,.86):
            box((x,-5.17,.43),(.23,.06,.56),'citron')
        for x in (-1.48,1.48):
            cyl((x,-4.75,0),.26,.55,'caoutchouc',12)
            cyl((x,-4.75,.55),.255,.16,'corail',12)
    employe(0,-3.95)
    if n >= 2:
        with part('Portes de qualification'):
            for q in (voie[12],voie[-13]):
                _porte(q.x,q.y,2.50)
    if n >= 3:
        with part('Tours de chronometrage'):
            for signe in (-1,1):
                _tour(signe*1.39,.40,2.7+.35*(n-3))
    if n >= 4:
        with part('Belvedere'):
            for j in range(3):
                y = -2.72+j*.58
                box((0,y,.27+j*.20),(4.36,.56,.54+j*.40),'nuit')
                for i in range(6):
                    x = (i-2.5)*.695
                    box((x,y,.65+j*.4),(.62,.44,.22),'citron' if i in (0,5) else 'turquoise')
            for x in (-2.03,2.03):
                box((x,-1.05,1.54),(.16,.18,3.08),'nuit')
            box((0,-1.38,3.10),(4.70,1.14,.20),'corail',b=.09)
    if n == 5:
        with part('Balisage epingle'):
            for q in (voie[36],voie[-37]):
                for i in (-1,0,1):
                    x,y = q.x+i*.66,q.y+1.66
                    cyl((x,y,0),.17,2.1,'turquoise',8)
                    cyl((x,y,2.1),.26,.65,'citron',8)
                    cyl((x,y,2.75),.18,.19,'lueur',8)
    ride = [tuple(q) for q in voie]
    for i in [0,1,2,-3,-2,-1]: ride[i] = (*ride[i][:2],.008)
    for _ in range(s.k):
        place(ride, [(-s.l/4,s.F+1.46,.008)], [(s.l/4,s.F+1.46,.008)],
              lane=0,pose='pilote',mode='piste',prop='kart')
