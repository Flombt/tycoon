"""Porte Magnolia, atelier, verger, tilleuls et convoi des apiculteurs."""
from gabarits import *
from math import sin, cos, pi
import communs


def fleur(x,y,z,r):
    for i in range(5):
        a=i*TAU/5+.21
        boule((x+r*.52*cos(a),y+r*.52*sin(a),z+r*.02*i),r*.49,'rose' if i%2 else 'creme',5,3)
    boule((x,y,z+r*.31),r*.41,'or_',6,3)


def arbre(x,y,h,fruit=False):
    r=h*.20
    cyl((x,y,0),h*.061,h*.71,'tronc',9,h*.029)
    for i in range(5):
        a=2.4*i
        px,py=x+cos(a)*r*.9,y+sin(a)*r*.9
        z=h*(.515+i*.065)
        tube([(x,y,z-.29*h),(px,py,z)],[.085,.044],'tronc2',6)
        boule((px,py,z),r,('pin','feuille2','feuille','pin2','feuille3')[i],7,4,(1,.96,.96))
        if fruit:
            for j in range(3):
                b=a+j*1.6
                boule((px+.84*r*cos(b),py+.84*r*sin(b),z+.34*r),r*.247,'corail',6,4)
        else:
            fleur(px+.53*r*cos(a),py+.53*r*sin(a),z+.76*r,r*.46)
    boule((x,y,h*.84),r*.82,'feuille3',7,4)
    if not fruit:
        fleur(x,y,h*.977,r*.56)


def ruches():
    communs._plateau('teal')
    for j in range(3):
        y=.2-j*.86
        for sign in (-1,1):
            x=sign*.39
            for k in range(3):
                box((x,y,.95+k*.293),(.70,.73,.291),('ocre','jaune','chaud')[k],b=.02,detail=0)
                box((x+sign*.351,y,.94+k*.293),(.024,.23,.062),'sombre',b=0)
            box((x,y,1.715),(.761,.8,.091),'creme',b=.031,detail=0)
            box((x,y,1.76),(.781,.123,.036),'framboise',b=0)
    boule((0,1.23,2.38),.36,'jaune',10,6,(1,1.34,.9))
    for y in (1.10,1.34):
        tube([(0,y-.05,2.38),(0,y+.045,2.38)],.36,'sombre',12)
    for sign in (-1,1):
        boule((sign*.363,1.14,2.69),.32,'ivoire',8,4,(1.2,.6,.36),rot=(0,-sign*39,0))
        boule((sign*.134,1.66,2.41),.055,'nuit',7,4)


communs.COMMUNS['magnolia']=lambda: arbre(0,0,3.8)
communs.ESCALES['pollen']=ruches


def toit(x,y,w,d,z,m):
    rise=.66
    for sign in (-1,1):
        angle=math.degrees(math.atan2(2*rise,d))*-sign
        box((x,y+sign*d*.25,z+rise*.5),(w+sign*.012,math.hypot(d*.5,rise)+.055,.16),
            m,rot=(angle,0,0),b=.018,detail=0)
        box((x,y+sign*d*.5,z-.065),(w+.035,.12,.19),'creme',b=.012,detail=0)
        for j in range(1,int(w)+1):
            q=x+w*(j/(int(w)+1)-.5)
            tube([(q,y+sign*d*.49,z+.094),(q,y+sign*.021,z+rise+.09)],.037,'menthe',6)
    box((x,y,z+rise+.04),(w+.1,.22,.21),'teal',b=.016,detail=0)
    for a in (-1,1):
        boule((x+a*w*.49,y,z+rise+.15),.145,'or_',8,4,(1,1,1.6))


def colonne(x,y,h):
    cyl((x,y,0),.161,.33,'teal',8)
    cyl((x,y,.26),.11,h+.02,'creme',9,.086)
    cyl((x,y,h-.125),.17,.23,'or_',8,.214)


@gabarit('accueil')
def magnolia(n):
    k=s.k
    x0=-2.04-(k-1)*.774
    y=-1.02
    h=2.63+.308*(n-1)
    w=max(4.5,k*1.55+.33)
    for j in range(k):
        x=x0+1.548*j
        box((x,y,.52),(.796,.52,1.04),'teal',b=.04,detail=0)
        box((x,y,1.05),(.885,.607,.084),'panneau',b=.022)
        box((x,y-.27,.59),(.51,.037,.58),'creme',b=0)
        boule((x,y-.31,.58),.16,'or_',7,4,(1,.3,1))
        box((x-.22,y,1.21),(.28,.11,.26),'nuit',b=.018)
        employe(x,y+.51)
        place((x,y-.68,0),[(x,y-1.4,0)],[(x+.819,y-.58,0),(x+.819,1.7,0)],mode='guichet')
        PLACES[-1]['leave'].pop()
    for x in (-2.04-w*.47,x0+1.548*(k-1) if n>=3 else -2.04+w*.47):
        for v in (.30,1.46):
            colonne(x,v,h)
    toit(-2.04,.12,w+.31,3.78,h,'teal')
    for j in range(9):
        x=-2.04+(j-4)*w/9
        box((x,-1.82,h-.204),(w/9-.009,.61,.09),'creme' if j%2 else 'corail',
            rot=(22,0,0),b=0,detail=0)
    for x in (2.43,5.75):
        colonne(x,1.96,h+.17)
    arch=[(4.09+1.66*cos(t*pi/16),1.96,h-.25+.856*sin(t*pi/16)) for t in range(17)]
    tube(arch,.15,'teal',8)
    for j in range(1,16,2):
        x,y1,z=arch[j]
        fleur(x,y1,z+.13,.34)
    if n>=2:
        for x in (2.43,5.75):
            colonne(x,-.45,h)
        toit(4.09,.74,3.66,2.98,h+.23,'teal' if n<4 else 'corail')
    for i in range(n+1):
        x=-5.8+i*.33
        boule((x,2.8,.24), .27,'pin2',8,4,(1,1,.89))
        fleur(x,2.76,.46,.184)


def galerie(x,y,w,d,h):
    for sign in (-1,1):
        for q in (-1,1):
            colonne(x+sign*(w*.5-.28),y+q*(d*.5-.26),h)
    toit(x,y,w,d,h,'corail')


@gabarit('spectacle')
def greffe(n):
    h=2.84+.71*n
    w=6.5+1.87*n
    galerie(0,4,w,4.92,h)
    box((0,5.96,h*.49),(w-.76,.15,h*.98),'teal',detail=0)
    box((0,2.5,.51),(w*.48,.81,1.02),'bois',detail=0)
    box((0,2.5,1.038),(w*.5,.84,.12),'panneau',detail=0)
    for j in range(-n,n+1):
        x=j*.681
        cyl((x,2.51,1.082),.183,.38,'corail',8,.248)
        cyl((x,2.51,1.443),.04,.36,'pin',6)
        boule((x,2.51,1.865),.26,'feuille3',7,4,(.93,.89,1.37))
    employe(0,3.56)
    for sign in (-1,1):
        arbre(sign*(w*.5-1.8),4.47,h*.84,True)
        for j in range(n+1):
            arbre(sign*7.52,-4.9+j*1.66,3.22+.24*(j%2))
    for j in range(s.k):
        row,col=divmod(j,8)
        x=(col-(min(8,s.k-8*row)-1)/2)*1.31
        y=.27-row*1.59
        box((x,y+.557,.45),(.997,.387,.9),'teal',b=.038)
        box((x,y+.557,.933),(1.105,.451,.1),'clair',b=.018)
        cyl((x,y+.555,.97),.13,.205,'corail',7,.174)
        boule((x,y+.56,1.234),.14,'feuille',6,4)
        place((x,y,0),[(-5.71,-5.95,0),(-5.71,y,0)],[(5.71,y,0),(5.71,-5.95,0)],mode='jeu')


@gabarit('restaurant','repos')
def verger(n):
    repas=s.i['role']=='food'
    rows=2 if s.k>6 else 1
    cols=(s.k+rows-1)//rows
    gap=min(1.32,(s.l-2.32)/cols)
    for j in range(s.k):
        row,col=divmod(j,cols)
        x=(col-(min(cols,s.k-row*cols)-1)*.5)*gap
        y=(.11 if repas else .23)-2.07*row
        cyl((x,y+.702,0),.104,.87,'bois',8)
        cyl((x,y+.702,.846),gap*.345,.105,'panneau' if repas else 'menthe',12)
        if repas:
            cyl((x,y+.651,.943),.21,.061,'creme',10)
            boule((x,y+.65,1.064),.119,'corail',8,4)
        else:
            fleur(x,y+.7,1.008,.242)
        a=s.l*.5-.58
        place((x,y,0),[(-a,s.F+.74,0),(-a,y,0)],[(a,y,0),(a,s.F+.74,0)],mode='table' if repas else 'repos')
    if repas:
        w=4.2+1.38*n
        galerie(0,2.965,w,2.68,2.54+.47*n)
        box((0,4.065,1.174),(w-.72,.11,2.348),'creme',b=.02)
        box((0,2.3,.57),(w*.63,.78,1.14),'teal',b=.03)
        for j in (-1,1):
            arbre(j*(w/2-1.35),2.77,2.55+.21*n,True)
        employe(0,3.32)
    else:
        for j in range(n+2):
            x=(j-(n+1)*.5)*1.171
            arbre(x,2.15,2.29+.242*n)
    for i in range(n):
        x=(i-(n-1)*.5)*1.74
        y=-.946
        cyl((x,y,0),.067,2.34,'bois',7)
        cyl((x,y,2.255),.853,.404,'teal' if i%2 else 'corail',12,.123)
        boule((x,y,2.71),.097,'or_',7,4)
