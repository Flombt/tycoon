"""Les Salines. Rivière, thermes et belvédères de brume, en mètres."""
from gabarits import *


def spindle(x,y,profile,colors,m=16,water=False,twist=0):
    # Sections continues, sans disques superposés aux changements de matière.
    verts,faces,mats,uv=[],[],[],[]
    for j,(z,a,b) in enumerate(profile):
        for i in range(m):
            t=i*TAU/m+j*twist
            verts.append((x+a*math.cos(t),y+b*math.sin(t),z))
            uv.append((-1.,min(.95,max(0.,(j-1)*.43))))
            if j:
                k,l=(j-1)*m+i,(j-1)*m+(i+1)%m
                faces.append((k,l,l+m,k+m))
                color=colors[j-1]
                mats.append(color[i%len(color)] if isinstance(color,list) else color)
    faces.extend([tuple(reversed(range(m))),tuple(range(len(verts)-m,len(verts)))])
    mats.extend(['eau','eau'] if water else ['teal','jaune'])
    emit(verts,faces,mats,uv=uv if water else None,detail=0)


def sail(x,y,h,a,b,color):
    spindle(x,y,[(0,.18,.18),(.21,.22,.22),(.26,.11,.11),(h-.27,.11,.11),
                 (h-.15,.42,.42),(h-.08,a,b),(h,a,b),(h+.5,.25,.25),
                 (h+.59,.15,.15),(h+.78,.04,.04)],
            ['teal','jaune','ivoire','or_','creme','teal',[color,color,'creme','creme'],'teal','jaune'],20)


@gabarit('brume')
def brume(n):
    w=2.38+.45*n
    for side in (-1,1):
        x=side*2.39
        sail(x,1.56,1.97+.19*n+(.13 if side==-1 else 0),w*.48,1+.16*n,
             'framboise' if side<0 else 'turquoise')
        for i in range(n):
            angle=TAU*(.56+.38*(i+.5)/n)
            px=x+math.cos(angle)*w*.36
            py=1.56+math.sin(angle)*(.8+.13*n)
            # Diffuseurs suspendus à la toile
            spindle(px,py,[(1.80+.19*n,.055,.055),(1.86+.19*n,.11,.11),
                           (2+.19*n+(.13 if side==-1 else 0),.052,.052)],['onde1','or_'],8)
        spindle(x,2.52,[(0,.34,.31),(.28,.39,.33),(.76,.27,.25),(.82,.22,.20)],
                ['nuit','menthe','jaune'],10)
    for i in range(s.k):
        x=(i%6-2.5)*1.31 if s.k>=6 else (i-1.5)*1.65
        y=.67-(i//6)*1.23
        place((x,y,0),[(x,s.F+.77,0)],[(x,s.F+.77,0)],pose='joie',cap=180)


@gabarit('nacre')
def nacre(n):
    a,b=3.35+.385*n,1.69+.266*n
    with part('Bain salin'):
        spindle(0,-.34,[(0,a,b),(.11,a,b),(.11,a-.17,b-.17),(.11,a-.46,b-.46)],
                ['eau','ecume','onde1'],40,True)
    h=1.82+n*.31
    for side in (-1,1):
        sail(side*2.56,3.04,h,1.61+.15*n,1.22,'turquoise')
        for i in range(n):
            x=side*(5.73-.065*i)
            y=2.2-i*.96
            z=.77+(i*3+n)%4*.36
            spindle(x,y,[(0,.19,.33),(z*.65,.22,.32),(z,.046,.09)],
                    ['framboise' if i%2 else 'menthe','creme'],6,twist=.14)
    for i in range(s.k):
        t=TAU*(i+.5)/s.k
        x,y=(a-.78)*math.cos(t),-.34+(b-.58)*math.sin(t)
        mid=(x*.72,-.34+(y+.34)*.6,-.46)
        place((x,y,-.46),[(-1,s.F+.51,0),(0,-.34-b+.55,-.42),mid],
              [mid,(0,-.34-b+.55,-.42),(1,s.F+.51,0)],pose='assis',mode='bain',cap=270-math.degrees(t))


@gabarit('courant')
def courant(n):
    # Canal annulaire, contour et trajectoire partagent le même paramétrage.
    a,b=5.5+.55*n,3.26+.36*n
    cy=.56
    def point(t,d,z):
        return ((a-d)*math.cos(t),cy+(b-d)*math.sin(t),z)
    with part('Canal'):
        m=64
        rings=[(0,0),(0,.1),(.12,.1),(.33,.1),(1.68,.1),(1.94,.1),(2.08,.1),(2.08,0)]
        vs,faces,colors,uv=[],[],[],[]
        for j,(d,z) in enumerate(rings):
            for i in range(m):
                vs.append(point(TAU*i/m,d,z))
                uv.append((-1.,min(d,2.08-d)))
                k,l=j*m+i,j*m+(i+1)%m
                faces.append((k,l,(l+m)%(8*m),(k+m)%(8*m)))
                colors.append(['eau','ecume','onde1','eau','onde2','ecume','eau','eau'][j])
        emit(vs,faces,colors,uv=uv,detail=0)
    # Îlot en forme de géode. S'étage à chaque ouverture de voie.
    w,r,h=a-2.19,b-2.19,.25+.29*n
    spindle(0,cy,[(0,w,r),(h-.14,w,r),(h,w-.16,r-.12),(h+.04,w-.27,r-.2)],
            ['teal','jaune','menthe'],32)
    for i in range(-n,n+1):
        x=i*.89
        z=h+2.42-abs(i)*.27
        # Pied inséré dans le sommet de l'îlot.
        spindle(x,cy+.25*math.sin(3*i),[(h,.36,.33),(z-.71,.42,.41),(z,.06,.05)],
                [['rose','framboise','creme'] if i%2 else ['turquoise','menthe','onde1'],'creme'],7,twist=.15)
    line=[point(math.radians(236-i*292/55),1.04,-.32) for i in range(56)]
    for i in range(s.k):
        place(line,[(-s.l/4,s.F+.65,0),line[0]],[(s.l/4,s.F+.65,0)],lane=0,
              pose='bouee',mode='bouee',prop='bouee')
