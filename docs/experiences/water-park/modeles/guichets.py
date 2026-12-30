"""Les Salines | pavillons de toile, comptoirs et cabines ouvertes.
Les dimensions des allées et les points de service dérivent des mêmes axes.
"""
from gabarits import gabarit, s, emit, employe, place, PLACES
from math import cos, sin, tau

ROSE, MER, NUIT, OR, BLANC = 'framboise', 'turquoise', 'nuit', 'jaune', 'creme'


def coque(rangs, tissus, fond=NUIT, dessus=BLANC):
    m = len(rangs[0])
    faces, mats = [tuple(reversed(range(m)))], [fond]
    for j, couleur in enumerate(tissus):
        for i in range(m):
            a, b = j*m+i, j*m+(i+1) % m
            faces.append((a, b, b+m, a+m))
            mats.append(couleur[i % len(couleur)] if isinstance(couleur, tuple) else couleur)
    faces.append(tuple(range((len(rangs)-1)*m, len(rangs)*m)))
    emit([p for rang in rangs for p in rang], faces, mats+[dessus], detail=0)


def balise(x, y, profil, teintes, toit=OR, m=12):
    coque([[(x+r*cos(tau*i/m), y+r*sin(tau*i/m), z) for i in range(m)]
           for z, r in profil], teintes, dessus=toit)


def panneau(x, y, w, d, z, h, teinte, axe=0):
    # Le repère d'une cabine latérale pivote avec l'entrée.
    u, v = (0, axe) if axe else (1, 0)
    coque([[(x+a*w*u-b*d*v, y+b*d*u+a*w*v, k)
            for a,b in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5))]
           for k in (z,h)], [teinte], dessus=teinte)


def auvent(x, y, w, d, h, pente, rayures):
    """Toile sur une corniche marine, avec des bandes de largeur décroissante."""
    k = max(5, int(w/.56) | 1)
    def rang(z, largeur, epaisseur):
        return [(x+largeur*(i/k-.5), y+sg*epaisseur/2, z)
                for sg, indices in [(-1,range(k+1)), (1,range(k,-1,-1))]
                for i in indices]
    coque([rang(h,w-.08,d-.08),rang(h+.1,w,d),rang(h+.21,w-.03,d-.03),
           rang(h+pente,w*.78,d*.22)],
          [NUIT, OR, rayures], dessus=rayures[0])
    for sg in (-1,1):
        balise(x+sg*w*.35,y,[(h+pente,.09),(h+pente+.09,.12),
               (h+pente+.18,.05)], ['lueur',OR])


def comptoir(x, y, couleur, entree):
    balise(x,y,[(0,.39),(.13,.41),(.2,.37),(.82,.37),(.87,.435),
           (.98,.435)], [NUIT, OR, couleur, BLANC, 'clair'], 'panneau3', 10)
    if entree:
        panneau(x-.16,y,.3,.16,.98,1.14,NUIT)
        panneau(x-.16,y-.09,.21,.02,1.02,1.11,'onde1')
    else:
        for i, t in enumerate(('menthe','citron','rose')):
            balise(x+(i-1)*.21,y,[(.98,.067),(1.15,.095),(1.22,.047)],
                   [BLANC,t],t,8)
    employe(x,y+.76)


@gabarit('portique')
def portique(n):
    # Le passage de retour de la carte est à x=3,50. Pas de montant dans l'allée.
    h = 2.22+.33*(n-1)
    y = -.85
    centre, pas = -2.91, 1.57
    for i in range(s.k):
        x = centre + pas*(i-(s.k-1)*.5)
        comptoir(x,y,(ROSE,MER)[i%2],True)
        place((x,y-.88,0), [(x,y-1.21,0)],
              [(x+pas*.5,y-.83,0),(x+pas*.5,y+1.48,0)],
              mode='guichet')
        PLACES[-1]['leave'].pop()  # le guichet donne sur la place nord
    for x in (-6.35,1.65,2.13,5.76):
        haut = h if x<2 else h-.22
        balise(x,.22,[(0,.21),(.26,.22),(.46,.15),(haut-.34,.14),(haut,.20)],
               [NUIT,OR,MER,BLANC])
    auvent(-2.44,.17,8.53,2.38+.25*n,h,.72,(ROSE,BLANC))
    auvent(3.97,.1,4.19,2.1+.2*n,h-.22,.68,(MER,BLANC))
    # Feu de passage sur l'aile orientale, deux rappels à partir du troisième niveau.
    for x in [3.92]+([-4.8,.12] if n>=3 else []):
        base=h+(.46 if x>2 else .72)
        balise(x,.13,[(base,.22),(base+.21,.25),(base+.29,.37),
                      (base+.53,.31),(base+.65,.12)],
               [NUIT,OR,'lueur',ROSE], OR)
    if n>=4:
        for x in (-6.35,5.76):
            for i in range(2):
                panneau(x,.72+i*.29,.39,.2,0,1.33,'menthe' if i else 'teal')


@gabarit('buvette')
def buvette(n):
    h = 2.04+.27*(n-1)
    w = 3.35+.79*n
    y = -.36
    for i in range(s.k):
        x = (i-(s.k-1)*.5)*1.44
        comptoir(x,y,(MER,ROSE,OR)[i%3],False)
        place((x,y-.85,0),[(x,y-1.23,0)],[(x+.16,y-1.4,0)],mode='guichet')
    panneau(0,1.64,w-.63,.2,0,h,'teal')
    for sg in (-1,1):
        balise(sg*(w/2-.32),-.03,[(0,.14),(.29,.17),(.4,.1),(h,.105)],
               [MER,OR,BLANC])
    auvent(0,.37,w,3.28,h,.63,('citron',BLANC))
    # Cornet rayé, puis trois parfums.
    z=h+.63
    for x,col in [(0,'rose')]+([(-.9,'menthe'),(.9,'citron')] if n>=4 else []):
        balise(x,.37,[(z,.12),(z+.38,.31),(z+.43,.29),
                      (z+.56,.335),(z+.73,.24),(z+.8,.11)],
               ['clair',BLANC,col,col,col],col)


@gabarit('cabanes')
def cabanes(n):
    douche = s.i['role']=='toilet'
    h = 1.99+.275*(n-1)
    pas = 1.14
    fond = min(s.k, 6 if douche else 8)
    yb = s.p/2-.96
    def alcove(x,y,axe,c):
        # Fond et cloisons encadrent une ouverture de 84 cm, sans seuil.
        u,v=(0,axe) if axe else (1,0)
        def pan(a,b,w,d,z,haut,t):
            panneau(x+u*a-v*b,y+v*a+u*b,w,d,z,haut,t,axe)
        pan(0,.56,1.105,.10,0,h,'teal')
        for sg in (-1,1):
            pan(.488*sg,-.025,.084,1.07,0,h,'panneau3')
        pan(-.376,-.48,.14,.07,.17,h-.12,c)
        pan(0,-.52,.892,.095,h-.12,h,c)
        if douche:
            pan(0,.47,.12,.08,.56,h-.25,'argent')
            pan(0,.32,.19,.28,h-.25,h-.18,'onde2')
        else:
            pan(.16,.47,.3,.08,1.14,1.45,'vitre2')
        if not axe:
            entree = (x,y-1.14,0)
            place((x,y,0),[(x*.58,y-1.87,0),entree],
                  [entree,(x*.52+.18,y-1.87,0)],cap=180,mode='cabine')
        else:
            entree = (x+axe*1.35,y,0)
            place((x,y,0),[entree],[entree],cap=90*axe,mode='cabine')
    couleurs=('onde2',MER,BLANC) if douche else ('menthe',MER,ROSE)
    for i in range(fond):
        alcove((i-(fond-1)/2)*pas, yb, 0, couleurs[i%3])
    largeur = min(s.l-.22, max(4.6,fond*pas+.32))
    auvent(0,yb-.4,largeur,2.34,h,.59,couleurs)
    for i in range(s.k-fond):
        sg = -1 if i%2==0 else 1
        x,y = sg*(s.l/2-.88),yb-2.37-(i//2)*1.31
        alcove(x,y,-sg,couleurs[(i+1)%3])
        auvent(x,y,1.55,1.26,h,.49,(MER,BLANC))
