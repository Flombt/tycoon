"""Le cadran d'Aster. Même phase angulaire pour le plancher et les cadets."""
from gabarits import *
from math import sin, cos, pi, degrees, ceil

def profil(x, y, rings, sides=32):
    # Le dernier champ d'une section est la teinte de la bande qui la rejoint.
    vs, faces, mats = [], [], []
    for z, r, m in rings:
        start = len(vs)
        vs.extend((x+r*cos(TAU*i/sides), y+r*sin(TAU*i/sides), z) for i in range(sides))
        if start:
            for i in range(sides):
                j=(i+1)%sides
                faces.append((start-sides+i, start-sides+j, start+j, start+i))
                mats.append(m)
    faces += [tuple(reversed(range(sides))),tuple(range(start,start+sides))]
    emit(vs,faces,mats+[rings[0][2],rings[-1][2]],detail=0)

def orbite_saturne(cy,z,r,alpha,largeur,mat):
    vs,fs=[],[]
    for i in range(48):
        t=i*TAU/48
        for a,b in ((r,-.04),(r+largeur,-.04),(r+largeur,.04),(r,.04)):
            vs.append((a*cos(t),cy+a*sin(t)*cos(alpha)-b*sin(alpha),z+a*sin(t)*sin(alpha)+b*cos(alpha)))
        for j in range(4):
            k=(j+1)%4
            fs.append((4*i+j,4*i+k,4*((i+1)%48)+k,4*((i+1)%48)+j))
    emit(vs,fs,mat,detail=0)

@gabarit('orbite')
def centrifugeuse(n):
    k=s.k
    r=3.63+.34*n
    cy=.32
    # Le dôme fixe des moteurs prend de la hauteur à chaque extension.
    h=2.93+.49*n
    rayon=1.44+.18*n
    top=.45+.32*n
    profil(0,cy,[(0,r-.83,'acier'),(top-.28,r-.83,'nuit'),(top-.2,r-.91,'onde2'),
                 (top,r-1,'ivoire'),(top,.82,'bleu'),(top+.16,.75,'orange'),
                 (top+.31,.52,'nuit'),(h-rayon,.32,'or_')],40)
    couleurs=['teal','turquoise','onde3','onde2','onde1','ivoire','or_','turquoise','teal','onde3','turquoise','onde2']
    profil(0,cy,[(h-rayon*cos(j*pi/12),max(.11,rayon*sin(j*pi/12)),c) for j,c in enumerate(['nuit']+couleurs)])
    orbite_saturne(cy,h,rayon+.19,.28,.24,'or_')
    if n>=2: orbite_saturne(cy,h,rayon+.53,.28,.10,'onde1')
    if n>=4: orbite_saturne(cy,h,rayon+.86,-.36,.18,'ivoire')
    for i in range(2*k):
        t=TAU*i/(2*k)
        cyl(((r-1.28)*cos(t),cy+(r-1.28)*sin(t),top),.12,.08,'lueur',8)
    with mobile('rotor','rotation',(0,cy,0),2):
        for i in range(k):
            a=TAU*(i+.5)/k-pi/2
            def point(q,u=0,z=0):
                return (q*cos(a)-u*sin(a),cy+q*sin(a)+u*cos(a),z)
            # Nacelle ouverte sur le quai extérieur. Deux consoles, dossier et voyant.
            for d in (-1,1):
                box(point(r,d*.49,.37),(.77,.15,.74),'orange',rot=(0,0,degrees(a)),b=.06)
                box(point(r,d*.49,.781),(.60,.11,.082),'ivoire',rot=(0,0,degrees(a)))
            box(point(r-.49,0,.55),(.18,1.06,1.1),'corail',rot=(0,0,degrees(a)),b=.08)
            box(point(r-.49,0,1.16),(.15,.83,.12),'lueur',rot=(0,0,degrees(a)))
            # Le plateau s'arrête sur le même rayon, deux tours entiers.
            ride=[(r*cos(t),cy+r*sin(t),0) for t in (a+j*TAU/48 for j in range(97))]
            d=a+pi/2
            if d>pi: d-=TAU
            m=max(1,ceil(abs(d)/.29))
            arc=[((r+.80)*sin(d*j/m),cy-(r+.80)*cos(d*j/m),0) for j in range(m+1)]
            place(ride,arc,arc[::-1],pose='debout',mode='manege')
    for sg in (-1,1):
        for j in range(n+1):
            x=sg*(6.69-.04*(j%2))
            y=-4+j*1.95
            profil(x,y,[(0,.25,'nuit'),(.19,.26,'orange'),(.35,.15,'ivoire'),
                        (1+j*.16,.10,'teal'),(1.28+j*.16,.16,'lueur')],8)
    employe(-4.65,-5.95,0)
