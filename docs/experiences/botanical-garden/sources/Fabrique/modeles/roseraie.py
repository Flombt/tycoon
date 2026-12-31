"""Roseraie de Belle-Rive. Un parcours fixe entre deux ailes de fer forgé."""
from math import cos, sin, pi
from random import Random

from gabarits import V, TAU, boule, crv, cyl, emit, extr, gabarit, loft, place, s, tube


def rose(x, y, z, r, color, angle):
    # Corolle festonnée à cinq lobes, tournée vers l'allée et la caméra.
    vs = [(0, 0, -.62*r), (0, 0, .28*r)]
    faces = []
    for i in range(15):
        a = angle + TAU*i/15
        d = r*(.65 if i % 3 == 0 else 1)
        vs.append((cos(a)*d, sin(a)*d, r*(.28 if i % 3 == 0 else .48)))
        k = (i+1) % 15 + 2
        faces.extend(((0, k, i+2), (1, i+2, k)))
    emit(vs, faces, color, at=(x, y, z), rot=(40, 0, 0))
    boule((x, y-.26*r, z+.32*r), r*.38, 'or_', 5, 3)


def massif(x, y, n, seed, r):
    # La culture gagne en hauteur, sans modifier le chemin des clients engagés.
    g = Random(seed)
    h = .60 + .32*(n-1) + g.random()*.32
    if y < -3:
        h *= .72
    bottom = r*.78
    loft([(0,bottom,bottom,0), (.22,r,r,0), (h*.68,r*.93,r*.93,0),
          (h*.96,r*.71,r*.68,-.05), (h,r*.35,r*.35,0)],
         ('pin','feuille2','pin2')[seed%3], 8, False, at=(x,y,0))
    for j in range(3):
        a = j*TAU/3 + g.random()*.5
        u, v = x+r*.6*cos(a), y+r*.59*sin(a)
        w = h*.92 + g.uniform(-.05,.08)
        boule((u,v,w), .42*r, ('feuille','pin3')[j%2], 6, 3, (1.13,1,.85))
        rose(u,v-.12,w+r*.26,r*g.uniform(.32,.44),
             ('framboise','rose','corail','creme','corail')[(seed+j)%5], a)


def arceau(x, y, h, color):
    def bord(r):
        return [(r, .12)] + [(r*cos(i*pi/12), h+r*sin(i*pi/12))
                             for i in range(13)] + [(-r, .12)]
    extr(bord(1.33)+bord(1.11)[::-1], .23, color, at=(x,y,0))
    for sign in (-1,1):
        col = x+sign*1.22
        cyl((col,y,0),.24,.4,'teal',8,.20)
        cyl((col,y,h-.12),.20,.20,'or_',8)
        for i in range(5):
            a = (.09 + .24*i)
            u, w = x+sign*1.24*cos(a), h+1.24*sin(a)
            boule((u,y-.08,w),.31,'pin2' if i%2 else 'feuille2',7,4)
            rose(u,y-.29,w+.16,.23,('creme','corail','rose')[i%3],a)
    rose(x,y-.15,h+1.25,.44,'framboise',.3)


def rotonde():
    """Corbeille ouverte, huit nervures et un bouton de rose au sommet."""
    y0 = -.77
    for i in range(8):
        a = TAU*(i+.5)/8
        u, v = cos(a), sin(a)
        x, y = 2.46*u, y0+2.46*v
        cyl((x,y,0),.13,3.98,'creme',8,.092)
        cyl((x,y,3.67),.24,.36,'teal',8,.17)
        rib = [(r*u,y0+r*v,z) for r,z in
               [(2.46,3.88),(2.47,4.4),(2.2,5.1),(1.6,5.6),(.87,5.86),(.26,6.37)]]
        tube(rib, .112, 'teal', 7)
        for j in range(4):
            t = a+j*TAU/32
            p, q = 2.49*cos(t), y0+2.49*sin(t)
            boule((p,q,4.16),.32,'pin2',6,3)
            rose(p,q-.16,4.36,.25,('creme','rose','corail')[j%3],a)
    for z, r, m in ((3.91,2.46,'or_'),(4.28,2.48,'teal'),(5.58,1.63,'creme')):
        tube([(r*cos(i*TAU/32),y0+r*sin(i*TAU/32),z) for i in range(32)],
             .085, m, 6, True, True)
    cyl((0,y0,6.22),.48,.33,'or_',12,.36)
    rose(0,y0,6.86,.82,'corail',.32)


@gabarit('roseraie')
def roseraie(n):
    x = s.l/4
    first = s.F+.7
    line = crv([(-x, first, 0),(-x,-2,0),(-x,1.15,0),(-3.28,2.96,0),
                (-1.9,3.53,0),(0,3.56,0),(1.9,3.53,0),(3.28,2.96,0),
                (x,1.15,0),(x,-2,0),(x,first,0)], 80)
    for _ in range(s.k):
        place(line, lane=0, pose='marche', mode='jeu')
    # Les pierres miel marquent le bord du ruban de gravier existant.
    for i in range(1,len(line)-1,2):
        t = (line[i+1]-line[i-1]).normalized()
        for sign in (-1,1):
            p = line[i]+V((t.y,-t.x,0))*.89*sign
            cyl((p.x,p.y,0), .087, .073, 'panneau3', 6, .096)
    for sign in (-1,1):
        for j in range(6):
            massif(sign*6.43,-4.65+j*1.69,n,25+j+7*sign,.88)
        for j in range(4):
            massif(sign*1.68,-3.96+j*1.63,n,j+9+4*sign,.85)
        arceau(sign*x, first+1.24,2.24,'creme')
        if n >= 2:
            arceau(sign*x,1.09,2.62,'teal')
        if n >= 3:
            arceau(sign*x,-1.7,2.43,'creme')
            for d in (-1,1):
                tube([(sign*x+d*1.22,first+1.09,2.23),
                      (sign*x+d*1.22,1.28,2.63)],.105,'teal',7)
            for j in range(4):
                t = (j+.5)/4
                y = first+1.24 + t*(1.09-first-1.24)
                z = 2.24 + .38*t
                tube([(sign*x+1.27*cos(k*pi/10),y,z+1.27*sin(k*pi/10))
                      for k in range(11)],.065,'teal',6)
        if n >= 4:
            for d in (-1,1):
                for j in range(11):
                    y = -4.43 + j*.54
                    h = 2.47 + j*.037 + .23*sin(j)
                    u = sign*x+d*1.21
                    boule((u,y,h),.41,'pin2' if j%2 else 'feuille',6,3)
                    rose(u,y-.13,h+.26,.25,'rose' if j%3 else 'creme',j)
    for j in range(7):
        massif((j-3)*1.69,5.48,n,50+j,.85)
    for j in range(5):
        massif(0,-4.14+j*1.40,n,70+j,.8)
    if n == 5:
        rotonde()
