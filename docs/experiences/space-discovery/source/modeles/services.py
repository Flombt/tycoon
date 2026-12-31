"""Portique des cadets et services du pont orbital."""
from gabarits import *
from math import sin, cos, pi

def bandeau(x,y,z,w,d,m):
    box((x,y,z+.10),(w,d,.20),m,b=.065)
    box((x,y,z+.26),(w-.15,d-.09,.12),'onde1',b=.03)
    box((x,y,z+.44),(w+.09,d+.12,.24),'ivoire',b=.08)

def etoile(x,y,z,r):
    pts=[]
    for i in range(10):
        a=pi/2+i*pi/5
        q=r*(.48 if i%2 else 1)
        pts.append((q*cos(a),q*sin(a)))
    extr(pts,.10,'or_',at=(x,y,z))

@gabarit('accueil')
def sas(n):
    k=s.k
    h=2.35+.30*n
    d=2.33+.44*n
    for side in (-1,1):
        x=side*5.61
        box((x,0,h/2),(.85,1.56,h),'ivoire',b=.14)
        box((x,-.83,h/2),(.48,.10,h-.37),'nuit',b=.04)
        box((x,-.92,h/2),(.25,.08,h-.70),'onde2',b=.03)
        for t in (-1,1):
            box((x+t*.57,0,h/2),(.29,1.25,h),'orange',b=.07)
        cyl((x,0,h+.56),.23,.23,'or_',12)
        boule((x,0,h+.79),.20,'lueur',12,5,demi=True)
    bandeau(0,0,h,12.58,d,'nuit')
    for sg in (-1,1):
        for j in range(5):
            box((sg*(1.54+j*.78),0,h+.60),(.69,d-.34,.08),'bleu',b=.01)
            box((sg*(1.54+j*.78),0,h+.658),(.62,.061,.036),'onde1',b=0)
    cyl((0,0,h+.56),1.18,.13,'orange',32)
    cyl((0,0,h+.69),1.06,.08,'nuit',32)
    pts=[((.9 if i%2==0 else .44)*cos(pi/2+i*pi/5),(.9 if i%2==0 else .44)*sin(pi/2+i*pi/5)) for i in range(10)]
    prisme(pts,h+.77,h+.88,'or_')
    for j in range(k):
        x=-.77+1.79*(j-(k-1)/2)
        box((x,-.96,.43),(.79,.62,.86),'bleu',b=.08)
        box((x,-.96,.93),(.88,.71,.14),'orange',b=.03)
        box((x,-1.30,.51),(.50,.06,.15),'onde1')
        box((x-.19,-.96,1.13),(.31,.18,.26),'nuit')
        employe(x,-.29,0)
        place((x,-1.88,0),[(x,-2.62,0)],[(x+.91,-1.79,0),(x+.91,1.8,0)],mode='guichet')
        PLACES[-1]['leave'].pop()

@gabarit('cabines')
def cabines_aster(n):
    k=s.k
    h=1.81+.28*n
    w=3.14+.87*n
    pas=(w-.32)/k
    box((0,2.38,h/2),(w-.15,.37,h),'teal')
    for j in range(k+1):
        x=pas*(j-k/2)
        box((x,1.18,h/2),(.126,1.98,h),'ivoire')
        box((x,.123,h*.75),(.10,.134,.18),'onde1')
        if j==k: break
        u=x+.5*pas
        place((u,1,0),[(u,-.71,0)],[(u,-.76,0)])
        box((u,2.12,h*.52),(pas-.18,.13,h*.81),'turquoise',b=.04)
        box((u,2.01,h*.68),(.44,.09,.16),'lueur')
    bandeau(0,1.24,h,w+.11,2.94,'teal')
    for j in range(k):
        x=(j-(k-1)/2)*pas
        box((x,1.27,h+.63),(.62,1.58,.14),'vitre',b=.05)
        for offset in (-.37,.37):
            box((x,1.27+offset,h+.72),(.52,.095,.04),'onde1',b=0)

@gabarit('repos')
def balcon(n):
    w=4.75+.96*n
    h=1.85+.265*n
    y=1.53
    box((0,2.88,h/2),(w-.34,.36,h),'nuit',b=.09)
    for sg in (-1,1):
        box((sg*(w/2-.23),y,h/2),(.27,2.15,h),'orange',b=.11)
    for j in range(n+2):
        x=(j-(n+1)/2)*(w-.85)/(n+2)
        box((x,2.64,h*.53),((w-.85)/(n+2)-.08,.12,h*.66),'vitre2')
    bandeau(0,y,h,w,3.54,'violet')
    for j in range(2*n+1):
        x=(j-n)*.66
        box((x,y,h+.60),(.52,2.5,.08),'cobalt')
    # Places d'observation au comptoir panoramique
    box((0,.83,.4),(w-1.11,.42,.8),'violet',b=.12)
    box((0,.83,.88),(w-1,.61,.16),'ivoire',b=.05)
    for j in range(s.k):
        x=(j-(s.k-1)/2)*(w-.94)/s.k
        cyl((x,.8,.96),.11,.16,'orange',9)
        place((x,-.11,0),[(x,-1.42,0)],[(x,-1.8,0)])
