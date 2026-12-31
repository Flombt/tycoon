"""Rougeline. Repères en mètres Blender, façade vers -Y."""
from gabarits import *
import communs
import math


def pin_parasol():
    tube([(0,0,0),(.07,0,1.8),(-.15,0,3.2)],[.18,.13,.06],'tronc2',7)
    for j,(x,y,z) in enumerate([(-.72,0,2.95),(.6,.2,3.1),(-.12,-.33,3.48)]):
        poutre((.07,0,1.82),(x,y,z),.12,.11,'tronc2')
        touffe((x,y,z),1.2,PIN,7+j,(1,1,.48))


communs.COMMUNS['pin']=pin_parasol
communs.COMMUNS['rocher']=lambda: rocher((0,0,0),.83,.64,.76,('ocre','ocre2','ocre3','ocre4'),3)


def relais(x,y,h,teinte,voie,rapide):
    """Le même tracé donne la traversée, les prises et le rappel."""
    haut=h-1.6
    def axe(t):
        return x-.36+.115*math.sin(2*math.pi*t)*(not rapide)
    points=[(axe(i/10),y-.35,haut*i/10) for i in range(11)]
    points += [(x+.38,y-.35,haut),(x+.38,y-.35,0)]
    place(points,[(axe(0),y-1.6,0)],[(x+.38,y-1.12,0)],lane=voie,mode='grimpe',pose='grimpe_a',cap=0)
    # Prises vissées, capots pentagonaux fermés. Cordes et renvoi à droite.
    for j in range(int((h-.58)/.42)+1):
        z=.23+j*.42
        a=axe(min(1,z/haut))+.205*(-1)**j
        tube([(a,y+.018,z),(a,y-.105,z+.025)],[.16 if j%3 else .194,.105],
             teinte if j%4 else 'ivoire',5,False)
    box((x+.38,y-.065,h-.62),(.52,.28,.58),'nuit',b=.08)
    tube([(x+.38,y-.068,h-.58),(x+.38,y-.068,.18)],.039,'citron')
    tube([(x+.38,y-.15,h-.58),(x+.38,y-.255,h-.58)],.146,'or_',8)


@gabarit('grimper')
def grimper(n):
    k=s.v
    arche=s.i['id']=='arche'
    fente=s.i['id']=='fissure'
    rapide=s.i['id']=='sprint'
    pas=2.1 if not arche else 2.4
    ecart=3.1 if arche else (1.25 if fente else 0)
    largeur=pas*k+ecart
    y=-.37
    profondeur=s.p*.45
    base=(6.1+1.07*(n-1))+(2.1 if arche else 1.15 if rapide else 0)
    sommets=[]
    # Une travée de grès et un secteur de difficulté par assureur.
    for i in range(k):
        x=-largeur/2+pas*(i+.5)+(ecart if i>=k//2 else 0)
        h=base+(.58*math.cos(3*i) if fente else .65*math.sin(math.pi*i/(k-1)))
        if arche: h=base+.5*abs(x)/(largeur/2)
        sommets.append(h)
        fond=('teal','teal','turquoise','teal')[i%4] if not fente else 'ocre4'
        teinte=('citron','corail','turquoise','framboise','or_','corail')[i]
        with part('Pilier %02d'%(i+1)):
            for j in range(4):
                z0=h*j/4
                z1=h*(j+1)/4
                recul=.27+.14*((i+j)%3)
                bloc(x-pas/2+.012,x+pas/2-.012,y+.16+j*.009,y+profondeur-recul,z0,z1,
                     ('ocre2','ocre3','ocre','ocre2')[(i+j)%4],.09)
            bloc(x-pas/2+.056,x+pas/2-.056,y,y+.23,0,h-.065,fond,.045)
            bloc(x-pas/2+.025,x+pas/2-.025,y-.18,y+profondeur-.17,h-.085,h+.14,
                 'corail' if not rapide else 'citron',.06)
            box((x,y+1.83,h+.154),(pas-.32,2.69,.062),teinte,b=.025)
            for sg in (-1,1):
                poutre((x+sg*.55,y+1.25,h+.186),(x+sg*.092,y+2.04,h+.186),.19,.056,'ivoire')
            relais(x,y,h,teinte,i,rapide)
            if rapide:
                tube([(x,y+1.65,h+.13),(x,y+1.65,h+.98)],.061,'nuit')
                box((x+.34,y+1.65,h+.81),(.71,.09,.38),'corail',b=.04)
            if arche and i==k//2:
                # Linteau encastré à droite, joint de dilatation à gauche.
                a=x-pas/2-ecart+.014
                bloc(a,a+ecart+.19,y+.61,y+3.1,h-1.42,h-.21,'ocre2',.09)
                box((a+1.55,y+1.83,h-.22),(3.04,2.7,.24),'teal')
                for t in range(7):
                    box((a+.18+.46*t,y+.59,h-.72),(.29,.16,.51),'citron' if t==3 else 'corail')
    # Contreforts en retrait et rangement du matériel hors des circulations.
    for sign in (-1,1):
        a=sign*(largeur/2+.5)
        with part('Eperon'):
            cyl((a,y+1.42,0),.49,base*.69,'ocre3',7,.39,False)
            cyl((a,y+1.42,base*.69),.418,.24,'ocre',7,.42,False)
    anc('employe',(largeur/2+.57,y-.83,0),0,pose='assure')
