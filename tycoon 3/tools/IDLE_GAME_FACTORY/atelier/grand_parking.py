"""Le grand parking du parc, commun à tous les jeux : dix niveaux, dix silhouettes, aux couleurs du thème.

Les places, les trajets des voitures et ceux des piétons viennent de `usine/parking.py` ; ici on ne fait que modeler autour,
puis `verifier` lance des rayons le long de chaque trajet : aucune voiture ni aucun piéton ne traverse le décor.
Modelé à la taille du jeu, façade au sud, route au nord. Aucune voiture n'est posée : le jeu gare les siennes."""
import importlib.util, os
from gabarits import *
q = importlib.util.spec_from_file_location('trajets_parking', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'usine', 'parking.py')); T = importlib.util.module_from_spec(q); q.loader.exec_module(T)
TON = s.C; K = .9; AX = -4.1; PX = T.PIETONS; BX = T.COLONNES; YR = T.RANG; H = T.H1; Z = T.SOL; SUD, NORD = -5.15, 5.15

# ---------------------------------------------------------------- sols, marquage
def sol(P,m,bord='beton2',z=Z,r=.35):prisme(arrondi(P,r,4),-.12,z,bord,m,b=.03)
def plan(x0,x1,n=NORD,pied=True):
    """contour du sol : le rectangle, l'accès à la route et le chemin des piétons"""
    P=[(x0,SUD),(x1,SUD),(x1,n)]
    if pied:P+=[(4.85,n),(4.85,5.62),(3.05,5.62),(3.05,n)] if x1>5.6 else [(x1,5.62),(3.05,5.62),(3.05,n)]
    return P[:2]+(P[2:] if x1>5.6 or not pied else P[3:])+[(-2.05,n),(-2.05,5.7),(-6.15,5.7),(-6.15,n),(x0,n)]
def ligne(x,y,l=3.0,z=Z,m='ivoire',w=.07):box((x,y,z+.006),(w,l,.014),m,b=0,detail=0)
def fleche(x,y,cap,z=Z,m='ivoire',s=1):
    q=Matrix.Rotation(-R(cap),3,'Z');emit([V((x,y,z+.014))+q@V((a*s,b*s,0)) for a,b in((-.07,-.6),(.07,-.6),(.07,.1),(.24,.1),(0,.6),(-.24,.1),(-.07,.1))],[tuple(range(7))],m,sens=(0,0,1),detail=0)
def zebre(x,y0,y1,z=Z,w=1.5,m='ivoire'):
    n=round((y1-y0)/.5)
    for i in range(n):box((x,y0+(i+.5)*(y1-y0)/n,z+.006),(w,.26,.014),m,b=0,detail=0)
def baies(n, etage, z=None, m='ivoire', vert=(), lignes=True):
    """marquage des places du plan commun ; vert = colonnes sud équipées d'une borne"""
    z = Z + T.ETAGE * etage if z is None else z; P = [p for p in T.places(n) if p[0] // 100 == etage]
    for cle, x, y, _, nord in P:
        i = cle % 50; voisine = any(q[4] == nord and q[0] % 50 == i + 1 for q in P)
        if lignes:
            for c in ((-1,) if voisine else (-1, 1)): ligne(x + c * 1.025, y, z=z, m=m)
        if i in vert and not nord:
            box((x, y, z + .003), (1.88, 2.9, .008), 'vert', b=0, detail=0); eclair(x, y + 1.0, z + .016)
def eclair(x, y, z): emit([(x + a * 1.3, y + b * .9, z) for a, b in ((-.16, .02), (.08, .46), (.02, .10), (.18, .10), (-.08, -.46), (0, -.04))], [(0, 5, 2, 1), (5, 4, 3, 2)], 'ivoire', sens=(0, 0, 1), detail=0)
def ilot(x0,x1,y0,y1,z=Z,bord='beton',herbe='gazon2'):
    P=arrondi(rect(x0,x1,y0,y1),min(x1-x0,y1-y0)*.3,4);prisme(P,-.1,z+.13,bord,bord,b=.03);prisme(decale(P,-.12),z+.05,z+.17,herbe,herbe)
def ilot_arbre(i,nord=False,h=2.7,seed=0,k='f'):
    x=BX[i];y=YR if nord else -YR;ilot(x-.88,x+.88,y-1.55,y+1.55);z=Z+.16
    if k=='f':feuillu(h,seed,at=(x,y-.15,z))
    else:sapin(h,seed,at=(x,y-.15,z))
    buisson(.36,seed%3,('rose','citron','ivoire')[seed%3],at=(x-.2,y+1.0,z));herbes(seed%4,('citron','rose')[seed%2],at=(x+.3,y-1.15,z));herbes((seed+2)%4,None,at=(x-.45,y-.95,z))
def haie(x0,x1,y,h=.42,seed=0,fleur=True):
    """haie basse taillée, sur sa bordure"""
    n=max(1,round((x1-x0)/.62));w=(x1-x0)/n;box(((x0+x1)/2,y,.04),(x1-x0,.5,.16),'beton',b=.02,detail=0);r=random.Random(seed+int(x0*7))
    for i in range(n):touffe((x0+(i+.5)*w,y,.16+h*.5),w*.60,FEU,seed+i,(1,.50,h/w*.86),.09)
    if fleur:
        for i in range(n):boule((x0+(i+r.random())*w,y-.17+r.uniform(-.03,.06),.18+h*r.uniform(.72,1.0)),.05,('rose','citron','ivoire')[i%3],5,3)
def panneau_p(h=1.9,m='bleu',at=(0,0,0),s=1,pied='anthracite'):
    x,y,z=at
    with part('Panneau P'):
        box((x,y+.06*s,z+h*s*.5),(.09*s,.09*s,h*s),pied,b=0,detail=0);box((x,y,z+h*s),(.94*s,.10,.94*s),'ivoire',b=.03,detail=0);box((x,y-.05,z+h*s),(.82*s,.04,.82*s),m,b=0,detail=0);texte('P',(x,y-.08,z+h*s+.01),.78*s)
def lampe(x,y,z=Z,double=False,yaw=0):lampadaire(2.5,double,at=(x,y,z),yaw=yaw,s=K)
def guerite(x,y,z=Z,m=TON['a']):
    with part('Guérite'):
        bloc(x-.46,x+.46,y-.55,y+.55,z,z+.14,'beton2');bloc(x-.42,x+.42,y-.5,y+.5,z+.14,z+.82,m,b=.03);bloc(x-.38,x+.38,y-.46,y+.46,z+.82,z+1.48,'vitre',b=0)
        for a in(-1,1):
            for b in(-1,1):box((x+a*.39,y+b*.47,z+1.14),(.08,.08,.70),'ivoire',b=0,detail=0)
        bloc(x-.60,x+.60,y-.70,y+.70,z+1.48,z+1.60,'ivoire',b=.03);bloc(x-.5,x+.5,y-.6,y+.6,z+1.60,z+1.67,m,b=.02);bloc(x-.44,x+.44,y-.53,y-.49,z+.40,z+.50,'ivoire',b=0)
    anc('employe',(x+.1,y-1.0,z),270)
def lisse(x,y,l,sens,leve=0,z=Z):
    """barrière levante ; sens = +1 vers l'est"""
    with part('Barrière levante'):
        box((x,y,z+.42),(.30,.30,.84),'jaune',b=.02,detail=0);box((x,y,z+.87),(.34,.34,.06),'anthracite',b=0);a=R(leve);n=5
        for k in range(n):
            p=lambda t:(x+sens*l*t*math.cos(a),y-.20,z+.72+l*t*math.sin(a));poutre(p(k/n),p((k+1)/n),.07,.11,'rouge' if k%2 else 'ivoire',0)
def controle(n):
    """entrée et sortie gardées ; les deux bras sont levés, une voiture ne traverse jamais une barrière"""
    guerite(-1.30,3.55);lisse(-6.75,4.3,1.75,1,80);lisse(-2.05,4.3,1.70,-1,80);ligne(AX,3.9,2.6);box((-5.1,3.7,Z+.006),(1.5,.12,.014),'ivoire',b=0,detail=0)
    fleche(-5.1,2.7,180);fleche(-3.1,2.7,0)
def recharge(x,y,z=Z,face=1):
    """borne double, écran vers la place"""
    with part('Borne de recharge'):
        box((x,y,z+.05),(.52,.30,.10),'beton',b=0);box((x,y,z+.62),(.44,.26,1.10),'ivoire',b=.04,detail=0);box((x,y,z+1.20),(.48,.30,.08),'vert',b=0,detail=0)
        for s in(-1,1):box((x,y+s*.135,z+.86),(.30,.02,.24),'nuit',b=0);box((x,y+s*.145,z+.88),(.22,.02,.10),TON['b'],b=0)
        tube(chainette((x-.19,y+face*.15,z+.62),(x+.19,y+face*.15,z+.62),.30,6),.024,'noir',4)
def velos_abri(x,y,n=4,z=Z,toit=True):
    velos(n,n-1,at=(x,y,z),s=.82)
    if toit:
        w=n*.55*.82+.5
        with part('Abri à vélos'):
            for s in(-1,1):box((x+s*w/2,y+.55,z+.85),(.09,.09,1.7),'bois',b=0,detail=0)
            toit_pente(x-w/2-.15,x+w/2+.15,y-.75,y+.75,z+1.85,z+1.62,TON['a'],'clair',ep=.10,pas=.6,joint=TON['toit'])
def kiosque(x0,x1,z=Z,t='INFOS'):
    """petit pavillon d'accueil bas, pour ne pas cacher la route"""
    with part('Pavillon'):
        bloc(x0-.15,x1+.15,2.0,5.1,z,z+.10,'beton2');murs(x0,x1,3.5,4.95,z+.10,z+1.66,m='panneau2',m2='panneau',pas=.28);w=x1-x0
        [box((x0+.05+(w-.1)*i/2,2.35,z+.88),(.11,.11,1.56),'clair',b=0,detail=0) for i in(0,1,2)]
    toit_vert(x0-.25,x1+.25,2.15,5.12,z+1.66,4,ep=.16);baie(w*.50,1.25,3,chaud=True,at=(x0+w*.32,3.44,z+.10));porte(.62,1.3,TON['a'],at=(x1-.62,3.43,z+.10))
    enseigne(t,1.7,.34,lum=True,at=((x0+x1)/2,2.08,z+1.86))
def ombriere(i0,i1,appuis,y=-YR,z=Z,h=2.05):
    """ombrière solaire sur les places i0 à i1 : charpente bois, panneaux tournés vers le sud. appuis : séparations qui portent un poteau"""
    a=R(12);d=1.62;x0,x1=BX[i0]-1.0,BX[i1]+1.0
    with part('Ombrière solaire'):
        for k in appuis:
            x=BX[i0]-1.025+2.05*k;poutre((x,y+.35,z),(x,y+.45,z+h+.02),.15,.18,'clair');poutre((x,y+.31,z+.62),(x,y-.85,z+h-.30),.11,.13,'bois');poutre((x,y-d*math.cos(a),z+h-d*math.sin(a)-.07),(x,y+d*math.cos(a),z+h+d*math.sin(a)-.07),.12,.15,'clair')
        q=(math.degrees(a),0,0);box((x0/2+x1/2,y,z+h+.03),(x1-x0,2*d,.07),'argent',rot=q,b=0,detail=0);m=max(1,round((x1-x0)/1.02));w=(x1-x0-.08)/m;v=V((0,-math.sin(a),math.cos(a)));u=V((0,math.cos(a),math.sin(a)))
        for i in range(m):
            for j in(-1,1):
                c=V((x0+.04+(i+.5)*w,y,z+h+.03))+v*.045+u*j*d*.5;box(c,(w-.07,d-.09,.03),'nuit',rot=q,b=0,detail=0);[box(c+v*.018+u*e*d*.26,(w-.07,.022,.01),'tapis2',rot=q,b=0) for e in(-1,0,1)];box(c+v*.018,(.022,d-.09,.01),'tapis2',rot=q,b=0)
    return h

def auvent(i0,i1,appuis,y=-YR,z=Z,h=2.0):
    """toile rayée au-dessus des bornes de recharge"""
    x0,x1=BX[i0]-1.0,BX[i1]+1.0;m=round((x1-x0)/.82);w=(x1-x0)/m
    with part('Auvent'):
        for k in appuis:x=BX[i0]-1.025+2.05*k;box((x,y+.35,z+h/2),(.13,.13,h),'ivoire',b=0,detail=0);poutre((x,y+1.15,z+h-.02),(x,y-1.35,z+h-.34),.11,.13,'ivoire')
        for i in range(m):
            a,b=x0+i*w,x0+(i+1)*w;c='vert' if i%2 else 'ivoire';emit([(a,y+1.45,z+h+.04),(b,y+1.45,z+h+.04),(b,y+.1,z+h+.10),(a,y+.1,z+h+.10),(b,y-1.45,z+h-.30),(a,y-1.45,z+h-.30),(b,y-1.45,z+h-.52),(a,y-1.45,z+h-.52)],[(0,1,2,3),(3,2,4,5),(5,4,6,7)],c,sens=(0,-.4,1),detail=0)
        box(((x0+x1)/2,y+1.45,z+h),(x1-x0,.08,.14),'ivoire',b=0,detail=0)
# ---------------------------------------------------------------- étages
def dalle_haute(P,z,m='beton3',bord='ivoire',ep=.24):prisme(P,z-ep,z,bord,m)
def poteaux(L,z0,z1,m='beton',w=.24):
    with part('Poteaux'):[box((x,y,(z0+z1)/2),(w,w,z1-z0),m,b=.02,detail=0) for x,y in L]
def parapet(L,z,sorte='bois',h=.40):
    """garde-corps plein, habillé côté extérieur (à droite du sens de marche)"""
    with part('Parapet'):
        for a,b in zip(L,L[1:]):
            A,B=V((*a,0)),V((*b,0));u=(B-A).normalized();o=V((u.y,-u.x,0));e=.10
            if sorte=='bois':
                poutre(A+V((0,0,z+h*.5-.12)),B+V((0,0,z+h*.5-.12)),.08,h+.26,'sombre',0);bardage((A+o*.04)[:2],(B+o*.04)[:2],z-.26,z+h,'bois','clair',.24,.05,.35,seed=int(A.x*3+z));poutre(A+V((0,0,z+h+.02))+o*.02,B+V((0,0,z+h+.02))+o*.02,.16,.05,'ivoire',0)
            else:poutre(A+V((0,0,z+h*.5-.12)),B+V((0,0,z+h*.5-.12)),.12,h+.24,'ivoire',0);poutre(A+V((0,0,z+h+.02)),B+V((0,0,z+h+.02)),.17,.05,'clair' if sorte=='jardin' else 'or_',0)
def jardin_suspendu(a,b,z,seed=0,chute=.8,dens=.56,fleurs=('rose','citron','ivoire','framboise')):
    """bac filant au bord d'une dalle : buissons, fleurs et lianes qui pendent sur la façade"""
    a,b=V((*a,0)),V((*b,0));d=b-a;L=d.length;u=d/L;o=V((u.y,-u.x,0));r=random.Random(seed);n=max(2,round(L/dens))
    with part('Jardin suspendu'):
        poutre(a+o*.20+V((0,0,z+.05)),b+o*.20+V((0,0,z+.05)),.34,.34,'clair',.02)
        for i in range(n):
            p=a+u*((i+.5)*L/n)+o*.22;touffe(p+V((0,0,z+.30+r.uniform(-.04,.05))),r.uniform(.25,.34),FEU,seed+i,(1.1,.75,.85))
            for _ in range(2):boule(p+u*r.uniform(-.2,.2)+o*r.uniform(.12,.22)+V((0,0,z+r.uniform(.30,.50))),.055,fleurs[(i+_)%len(fleurs)],5,3)
        for i in range(round(L/.17)):
            p=a+u*r.uniform(.05,L-.05)+o*(.385+r.uniform(0,.05));l=chute*r.uniform(.25,1);w=r.uniform(.07,.13);t=z+.24;emit([p+V((0,0,t)),p+u*w+o*.04+V((0,0,t-l*.45)),p+o*.02+V((0,0,t-l)),p-u*w+o*.04+V((0,0,t-l*.45))],[(0,1,2,3)],FEU[i%3],sens=o+V((0,0,.2)),detail=0)
def rampe(L,w,m='beton3',mur='ivoire',main=TON['a'],bas=-.1,flanc=(True,True)):
    """ruban carrossable en pente, plein jusqu'au sol, avec muret des deux côtés"""
    L=[V(p) for p in L];n=len(L);T=[(L[min(i+1,n-1)]-L[max(i-1,0)]) for i in range(n)];S=[V((t.y,-t.x,0)).normalized() for t in T];A=[p+s*w/2 for p,s in zip(L,S)];B=[p-s*w/2 for p,s in zip(L,S)]
    with part('Rampe'):
        emit(A+B,[(i,i+1,n+i+1,n+i) for i in range(n-1)],m,sens=(0,0,1),detail=0)
        for C,k in((A,1),(B,-1)):
            for i in range(n-1):
                a,b=C[i],C[i+1];o=(S[i]+S[i+1])*k;emit([(a.x,a.y,bas),(b.x,b.y,bas),b+V((0,0,.02)),a+V((0,0,.02))],[(0,1,2,3)],mur,sens=o,detail=0);poutre(a+V((0,0,.13)),b+V((0,0,.13)),.13,.30,mur,0);poutre(a+V((0,0,.30)),b+V((0,0,.30)),.17,.06,main,0)
    for i in range(2,n-1,max(2,n//4)):
        p=(L[i]+L[i-1])/2;t=(L[i]-L[i-1]).normalized();s=V((t.y,-t.x,0));emit([p+V((0,0,.02))+t*b+s*a for a,b in((-.07,-.5),(.07,-.5),(.07,.1),(.24,.1),(0,.5),(-.24,.1),(-.07,.1))],[tuple(range(7))],'ivoire',sens=(0,0,1),detail=0)
def tour(z1,style='bois',x0=3.12,x1=5.0,y0=-5.18,y1=-3.1):
    """escalier et ascenseur : le repère visible de loin, dans l'axe du passage piéton"""
    cx=(x0+x1)/2
    with part('Tour d’escalier'):
        bloc(x0-.08,x1+.08,y0-.05,y1+.08,-.1,.12,'beton2');bloc(x0,x1,y0+.10,y1,.12,z1,'ivoire' if style!='bois' else 'beton',b=.03)
        if style=='bois':bardage((x0,y0+.10),(x0+.66,y0+.10),.12,z1,'bois','clair',.22,.05,.3,seed=4);bardage((x1,y0+.10),(x1,y1),.12,z1,'bois','clair',.24,.05,.3,seed=5);bardage((x0,y1),(x0,y0+.10),.12,z1,'bois','clair',.24,.05,.3,seed=6)
        bloc(x0-.16,x1+.16,y0-.10,y1+.14,z1,z1+.13,'clair' if style=='bois' else 'or_',b=.03)
    if style=='bois':
        with part('Cage vitrée'):
            bloc(x0+.72,x1-.08,y0+.04,y0+.12,1.45,z1-.14,'vitre2',b=0)
            for k in range(3):box((x0+.72+(x1-x0-.80)*k/2,y0+.02,(1.45+z1-.14)/2),(.06,.08,z1-1.55),'ivoire',b=0,detail=0)
            for z in(1.45,H,z1-.14):box(((x0+.72+x1-.08)/2,y0+.02,z),(x1-x0-.8,.08,.07),'ivoire',b=0,detail=0)
            bloc(x0+.98,x0+1.50,y0+.02,y0+.05,H+.08,H+1.0,TON['a'],b=0)
        porte(.72,1.18,TON['a'],at=((x0+.72+x1-.08)/2,y0+.09,.12))
    pass

# ---------------------------------------------------------------- les dix niveaux
def amarrage(n):
    """Pont à baies d’amarrage et ailes solaires. Les accès restent aux coordonnées de la simulation."""
    gauche, droite = T.ailes_orbitales(n)
    a, b = T.OUEST[n - 1], T.EST[n - 1]
    if n < 8:
        with part('Sol'):
            sol(plan(a, b), 'calcaire4', 'panneau3', r=.26)
            box(((a + b) / 2, 0, Z + .003), (b - a - .7, 3.34, .008), 'nuit', b=0)
            box((AX, 3.6, Z + .003), (3.8, 3.97, .008), 'nuit', b=0)
        baies(n, 0, m='turquoise')
        zebre(PX, -1.6, 2, m='turquoise')
        for _, x, y, _, nord in T.places(n):
            cap = 1 if nord else -1
            box((x, y + cap * 1.49, .11), (1.72, .12, .12), 'orange')
            box((x, y - cap * 1.33, .064), (1.17, .14, .022), 'turquoise', b=0)
        for x in (-5.1, -3.1):
            fleche(x, 3.7, 180 if x < AX else 0, m='ivoire')
        if n >= 5:
            for x in (-6.62, -1.55):
                box((x, 4.55, 1.56), (.32, .62, 3.12), 'ivoire')
            enseigne('DOCK', 5.45, .74, 'nuit', lum=True, at=(AX, 4.55, 3.2))
        if n >= 6:
            with part('Recharge des capsules'):
                for debut, fin in ([(10, 14)] if n == 6 else [(0, 4), (5, 8), (10, 14)]):
                    milieu = (BX[debut] + BX[fin]) / 2
                    for x in (BX[debut] - 1.025, BX[fin] + 1.025):
                        box((x, -4.92, 1.24), (.14, .22, 2.48), 'ivoire')
                    longueur = BX[fin] - BX[debut] + 2.03
                    box((milieu, -3.72, 2.51), (longueur, 2.8, .21), 'ivoire', b=.07)
                    for i in range(debut, fin + 1):
                        box((BX[i], -3.72, 2.64), (1.91, 2.42, .07), 'cobalt')
                        box((BX[i], -2.32, 2.52), (1.5, .15, .16), 'turquoise')
    else:
        # Conservation des rampes, des ascenseurs et des places aux étages.
        parking_etage(n)
    with part('Proue'):
        box(((a + b) / 2, -5.48, .12), (b - a, .55, .4), 'ivoire', b=.09)
        for x in range(math.ceil(a) + 1, math.floor(b), 2):
            box((x, -5.56, .34), (1.36, .22, .08), 'turquoise')
    for origine, bout in ((a, gauche), (b, droite)):
        cote = 1 if bout > origine else -1
        milieu = (origine + bout) * .5
        largeur = abs(bout - origine)
        with part('Aile solaire'):
            box((milieu - cote * .25, 0, .13), (largeur + .5, .82, .46), 'orange', b=.12)
            for y in (-2.32, 2.32):
                box((milieu, y, .43), (largeur, 4.45, .32), 'ivoire', b=.11)
                for k in range(3):
                    for j in range(4):
                        x = origine + cote * (.16 + (k + .5) * (largeur - .32) / 3)
                        box((x, y + (j - 1.5) * 1.02, .615), ((largeur - .32) / 3 - .06, .95, .06), 'cobalt' if j % 2 else 'bleu', b=.015)
        with part('Balise orbitale'):
            x = bout - cote * .51
            hauteur = 1.08 + .19 * n
            cyl((x, 0, .4), .42, hauteur, 'ivoire', 10)
            cyl((x, 0, hauteur + .4), .45, .2, 'orange', 10)
            boule((x, 0, hauteur + .6), .33, 'turquoise', 10, 5)


def niveau(n):
    if TON['monde'].get('dalle'):
        amarrage(n)
    else:
        parking_etage(n)


def parking_etage(n):
    if n==1:
        with part('Pré'):
            r=random.Random(3);P=[(x+r.uniform(-.14,.14),y+r.uniform(-.12,.12)) for x,y in((-8.0,-4.6),(-6.2,-5.0),(-3.4,-5.1),(-.6,-4.95),(2.6,-4.4),(3.1,-2.2),(2.9,.9),(-.4,1.7),(-1.9,2.3),(-2.35,4.2),(-2.2,5.75),(-6.0,5.75),(-5.9,4.0),(-6.4,2.3),(-8.3,1.7),(-9.4,-.4),(-9.3,-2.9))];prisme(P,-.12,.035,'terre2','terre',b=.05)
            for x in(-5.55,-4.55,-3.6,-2.75):poutre((x,5.4,.04),(x+.12,.6,.04),.24,.012,'terre2',0)
        for x in(-6.15,-4.1,-2.05,0):tube([(x-.72,-5.02,.13),(x+.72,-5.02,.13)],.13,'tronc',8)
        with part('Séparations'):
            for i in range(5):tube([(-7.17+2.05*i,-4.6,.10),(-7.17+2.05*i,-3.4,.10)],.085,'clair',7);tube([(-7.17+2.05*i,-3.41,.10),(-7.17+2.05*i,-3.39,.10)],.09,'creme',7)
        baies(n,0,lignes=False)
        with part('Panneau de bois'):
            for s in(-1,1):tube([(-7.55+s*.42,3.3,-.05),(-7.55+s*.40,3.3,1.75)],.075,'tronc',7)
            box((-7.55,3.22,1.30),(1.25,.10,.88),'clair',b=.03);box((-7.55,3.24,1.80),(1.5,.34,.08),'bois',rot=(10,0,0),b=0,detail=0);texte('P',(-7.55,3.16,1.30),.82,'nuit')
        for x,y in((5.3,-.3),(5.9,-1.0)):
            with part('Botte de foin'):tube([(x-.42,y,.42),(x+.42,y,.42)],.42,'jaune',12,False);[tube([(x+s*.425,y,.42),(x+s*.43,y,.42)],.27,'or_',9,False) for s in(-1,1)]
        rondins(at=(3.4,-3.6,0),yaw=18,s=.85);souche(.28,.34,at=(4.9,-3.1,0));caillou(.4,1,at=(-10.0,-3.9,0));caillou(.3,2,at=(-9.7,1.5,0));caillou(.35,0,at=(-1.3,3.4,0))
        bosquet([(-10.9,-1.6,'f',2.5),(2.7,2.9,'b',.42),(-9.3,2.4,'b',.4),(2.5,2.2,'h',1.1),(-1.2,2.4,'h',1.2),(5.2,1.4,'h',1.2),(-7.0,1.9,'h',1),(-9.3,-4.6,'h',1.2),(2.2,-4.8,'h',1.1),(-1.2,4.6,'h',1),(5.6,-3.8,'b',.38)],1)
        with part('Sentier'):[prisme([(x+a*.30,y+b*.24) for a,b in cercle(0,0,1,7,x)],-.1,.045,'calcaire2','calcaire3',b=.03) for x,y in[(3.95+.10*(-1)**k,-1.45+.72*k) for k in range(10)]+[(1.3+.72*k,-1.62+.08*(-1)**k) for k in range(4)]]
        return
    if n==2:
        with part('Sol'):sol(plan(-13.4,5.35,5.0),'gravier','gravier2')
        r=random.Random(8)
        with part('Gravillons'):
            for _ in range(46):
                x,y=r.uniform(-13,4.6),r.uniform(-4.8,4.6);s=r.uniform(.14,.34);emit([(x+s*math.cos(a),y+s*.7*math.sin(a),Z+.008) for a in(.3,1.5,2.7,3.9,5.2)],[(0,1,2,3,4)],r.choice(('gravier2','sable','calcaire3')),sens=(0,0,1),detail=0)
        baies(n,0,m='bois')
        with part('Butées'):[tube([(BX[i]-.62,s*4.93,.15),(BX[i]+.62,s*4.93,.15)],.10,'tronc',7) for s,L in((-1,range(2,8)),(1,(7,8))) for i in L]
        def cloture(a,b):
            a,b=V((*a,0)),V((*b,0));k=max(1,round((b-a).length/1.7))
            with part('Clôture'):
                for i in range(k+1):q=a.lerp(b,i/k);box(q+V((0,0,.38)),(.13,.13,.96),'bois',b=0,detail=0);box(q+V((0,0,.88)),(.17,.17,.05),'ivoire',b=0,detail=0)
                for z in(.36,.68):poutre(a+V((0,0,z)),b+V((0,0,z)),.055,.12,'clair',0)
        for a,b in(((-13.5,5.0),(-13.5,-5.28)),((-13.5,-5.28),(3.1,-5.28)),((3.1,-5.28),(5.5,-5.28)),((5.5,-5.28),(5.5,4.9)),((-13.5,5.0),(-6.6,5.0))):cloture(a,b)
        with part('Portique de bois'):
            for x in(-6.42,-1.78):tube([(x,4.75,-.05),(x,4.75,2.25)],[.15,.12],'tronc',8);tube([(x,4.75,.55),(x,4.75,.80)],.155,'corde',8);rocher((x,4.62,0),.30,.26,.24,GRIS,int(x*3),6)
            tube([(-6.8,4.75,2.12),(-1.4,4.75,2.12)],.12,'tronc',8)
        enseigne('PARKING',2.3,.46,'nuit',at=(AX,4.58,2.10));velos(3,2,at=(-8.7,3.9,Z),s=.82);banc(1.4,at=(5.05,2.6,Z),yaw=-90,s=K);poteau_fleches((('PARC',TON['a']),),at=(2.55+2.4,4.55,Z),s=K)
        [lampe(x,y) for x,y in((-13.0,2.2),(4.95,-2.6))];bosquet([(-14.7,-3.4,'f',2.7),(-14.5,2.7,'b',.45),(6.6,-4.0,'b',.45),(6.7,.5,'f',2.4),(-8.0,2.4,'h',1.1),(6.4,3.6,'h',1.2),(-9.9,2.6,'h',1.1),(-15.0,-.4,'h',1.2),(7.4,-1.8,'h',1.1)],2);jardiniere(1.1,seed=1,fleur='citron',at=(-7.3,3.2,Z),s=K)
        return
    # ---- à partir du niveau 3 : enrobé
    x0,x1=T.SOLS[n-1]
    with part('Sol'):
        sol(plan(x0,x1),'ardoise','beton');box(((x0+x1)/2,0,Z+.002),(x1-x0-.7,3.5,.006),'anthracite',b=0,detail=0)
        box((AX,3.7,Z+.0025),(3.7,3.9,.006),'anthracite',b=0,detail=0)
        if n>3 or x1>5:box((PX,3.75,Z+.004),(1.62,3.6,.012),'gravier' if n<5 else 'panneau3',b=0,detail=0)
    if n>=3 and n<8:
        for x in[a for a in(-13.5,-8.2,0,6.2,13.5) if x0+1<a<x1-1]:fleche(x,-.75,90);fleche(x+1.4,.75,270)
        k=int((x1-x0-2)/1.6);[box((x0+1+(i+.5)*(x1-x0-2)/k,0,Z+.008),(.7,.06,.012),'ivoire',b=0,detail=0) for i in range(k) if abs(x0+1+(i+.5)*(x1-x0-2)/k-PX)>1.1]
    if n==3:
        baies(n,0);zebre(PX,-1.6,2.0);ligne(AX,4.0,2.6);fleche(-5.1,3.6,180);fleche(-3.1,3.6,0)
        with part('Butées'):[box((BX[i],s*4.92,Z+.06),(1.25,.16,.13),'beton',b=.02,detail=0) for s,L in((-1,range(1,9)),(1,(2,3,7,8))) for i in L]
        with part('Barrières'):garde([(x0-.02,-5.0,0),(x0-.02,5.0,0)],h=.62,m='argent',m2='ivoire',pas=2.0);garde([(x1-.05,-5.0,0),(x1-.05,2.0,0)],h=.62,m='argent',m2='ivoire',pas=2.0)
        haie(-15.1,3.0,-5.36+.10,.34,3);haie(-15.1,-11.4,4.9,.34,5);panneau_p(1.95,at=(-7.0+.15,4.7,0));velos(3,2,at=(-13.4,3.6,Z),s=.82);lampe(-6.75,1.7+.3)
        lampe(-15.1,2.2,yaw=90);lampe(4.95,-2.9,yaw=-90);lampe(-1.45,2.4);banc(1.4,at=(5.05,3.2,Z),yaw=-90,s=K);poubelle(at=(4.98,2.1,Z),s=.65);jardiniere(.9,seed=2,fleur='rose',at=(-1.45,4.6,Z),s=K)
        bosquet([(-16.7,-3.0,'f',2.8),(-16.5,1.6,'b',.45),(6.6,-3.6,'f',2.6),(6.5,.2,'b',.45),(6.8,2.6,'h',1.2),(-16.7,3.6,'h',1.2),(7.4,-1.6,'h',1.1)],3);return
    if n==4:
        baies(n,0);[ilot_arbre(i,h=h,seed=s,k=k) for i,h,s,k in((4,2.9,0,'f'),(9,2.6,1,'f'),(11,2.9,3,'f'))];ilot_arbre(0,True,1.9,2);zebre(PX,-1.6,2.0);ligne(AX,4.0,2.6);fleche(-5.1,3.6,180);fleche(-3.1,3.6,0)
        ilot(BX[10]-.95,BX[10]+.95,-4.95,-1.85,herbe='gazon2');z=Z+.16;banc(1.4,at=(BX[10],-3.1,z),yaw=0,s=K);buisson(.4,1,'rose',at=(BX[10]-.5,-4.4,z));buisson(.34,2,'citron',at=(BX[10]+.45,-4.45,z));poubelle(at=(BX[10]+.75,-2.2,z),s=.65)
        velos_abri(BX[11]+.05,3.6,3);haie(-17.2,9.5,-5.30,.30,7);panneau_p(1.95,at=(-6.72,4.7,0));jardiniere(.9,seed=3,fleur='citron',at=(-1.45,4.6,Z),s=K);jardiniere(.9,seed=5,fleur='rose',at=(-6.52,3.5,Z),s=K)
        lampe(-1.45,2.4);lampe(-11.27,4.95);lampe(9.45,4.6,yaw=-90);lampe(-17.2,2.2,yaw=90)
        bosquet([(11.2,-3.4,'s',2.9),(11.0,2.2,'b',.5),(12.3,-1.0,'b',.4),(11.3,.6,'h',1.2),(12.6,-4.2,'h',1.2),(12.6,3.0,'h',1.1)],4);return
    if n<8:
        baies(n,0,vert=(10,11,12,13,14) if n>=6 else ())
        ilot_arbre(9,h=2.8,seed=1);n<7 and ilot_arbre(4,h=3.0,seed=0);n==5 and ilot_arbre(12,h=2.9,seed=3);n<7 and ilot_arbre(0,True,1.8,2)
        zebre(PX,-1.6,2.0);controle(n);haie(-17.2,17.2,-5.30,.30,7,n<7);kiosque(10.4 if n==5 else 12.4,16.0);panneau_p(2.05,at=(-6.72,5.02,0))
        jardiniere(.9,seed=3,fleur='citron',at=(-6.68,3.2,Z),s=K);lampe(-11.27,4.95);lampe(5.12,2.6) if n<7 else None;lampe(17.1,1.8,yaw=-90);lampe(-17.1,1.8,yaw=90);n==5 and velos_abri(8.3,4.0,2,toit=False)
        if n>=6:
            [recharge(BX[i]+1.02 if i<14 else BX[i]-1.02,-4.97) for i in(10,12,14)]
            with part('Totem de recharge'):x=5.08;box((x,-5.0,.95),(.46,.22,1.9),'ivoire',b=.03,detail=0);box((x,-5.12,1.42),(.38,.03,.70),'vert',b=0,detail=0);emit([(x+a*.75,-5.145,1.42+b*.62) for a,b in((-.16,.02),(.08,.46),(.02,.10),(.18,.10),(-.08,-.46),(0,-.04))],[(0,5,2,1),(5,4,3,2)],'ivoire',sens=(0,-1,0),detail=0)
        if n==6:
            with part('Éolienne'):
                x,y=16.95,3.2;cyl((x,y,0),.20,.14,'beton2',8);tube([(x,y,0),(x,y,3.9)],[.09,.05],'ivoire',8);box((x,y,3.92),(.20,.42,.20),'ivoire',b=.03,detail=0);tube([(x,y-.21,3.92),(x,y-.32,3.92)],.09,TON['a'],8,False)
                for k in range(3):a=TAU*k/3+.4;c=V((math.cos(a),0,math.sin(a)));s=V((-c.z,0,c.x));p=V((x,y-.26,3.92));emit([p+c*.05-s*.05,p+c*.28-s*.14,p+c*1.12,p+c*.05+s*.05]+[p+c*.05-s*.05+V((0,.04,0)),p+c*.28-s*.14+V((0,.04,0)),p+c*1.12+V((0,.02,0)),p+c*.05+s*.05+V((0,.04,0))],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],'ivoire',detail=0)
        n==6 and auvent(10,14,(0,2,5))
        if n==7:
            ombriere(0,4,(0,2,5));ombriere(5,8,(2,4));ombriere(10,14,(0,2,5))
        bosquet([(-18.0,-3.6,'h',1.1),(18.0,-3.0,'h',1.2),(-18.0,2.4,'h',1.1)],n);return
    # ---- à partir du niveau 8 : étages
    if n==8:
        xa,xb,yn=-1.9,13.4,4.05
        baies(n,0,vert=(13,14));baies(n,1)
        rampe([(-11.6+9.7*i/6,-3.55,Z+(H-Z)*i/6) for i in range(7)],2.75,flanc=(True,True))
        with part('Fresque de blocs'):
            r=random.Random(5);yf=-3.55-1.375-.012;f=lambda x:Z+(H-Z)*(x+11.6)/9.7
            for i in range(11):
                a=-10.7+.8*i;b=a+.8;e=lambda P,m:emit([(x,yf,z) for x,z in P],[tuple(range(len(P)))],m,sens=(0,-1,0),detail=0);m=(TON['a'],'jaune',TON['b'],'bleu','orange')[i%5];e([(a,-.05),(b,-.05),(b,max(.0,f(b)-.12))],m);e([(a,-.05),(b,max(.0,f(b)-.12)),(a,max(-.02,f(a)-.12))],('panneau','panneau3')[i%2])
        with part('Plancher'):
            dalle_haute(rect(xa,xb,-5.1,yn),H,'beton3','clair');box(((xa+xb)/2,-.45,H+.002),(xb-xa-.4,2.7,.006),'ardoise',b=0,detail=0)
            for x in[xa+.35+(xb-xa-.7)*i/6 for i in range(7)]:box((x,-.5,H-.32),(.16,9.0,.16),'bois',b=0,detail=0)
        poteaux([(x,y) for x in(-1.7,1.025,7.175,13.3) for y in(-4.93,-3.4)]+[(x,3.85) for x in(1.025,5.125,7.175,13.3)]+[(-1.025,3.4)],0,H-.24,'clair',.20)
        parapet([(-1.85,-5.1),(3.05,-5.1)],H);parapet([(5.05,-5.1),(xb,-5.1),(xb,yn),(xa,yn),(xa,-2.15)],H);tour(H+1.75)
        with part('Enseigne de la tour'):cx=4.06;box((cx,-4.2,H+2.42),(1.16,.16,1.08),'ivoire',b=.04,detail=0);box((cx,-4.29,H+2.42),(1.0,.04,.92),'bleu',b=0,detail=0);texte('P',(cx,-4.32,H+2.43),.90)
        enseigne('PARKING',2.5,.44,at=(8.2,-5.27,H+.06))
        controle(n);kiosque(14.2,17.1);panneau_p(2.05,at=(-6.72,5.02,0));jardiniere(.9,seed=3,fleur='citron',at=(-6.68,3.2,Z),s=K);lampe(-11.27,4.95);lampe(-17.1,1.8,yaw=90);lampe(17.2,1.75,yaw=-90)
        [recharge(BX[13]+1.02,-4.97)];haie(-17.2,-12.0,-5.28,.32,6);haie(13.9,17.2,-5.30,.30,7);ilot(-17.2,-15.7,-4.85,-1.9);buisson(.36,1,'rose',at=(-16.4,-4.1,Z+.16));sapin(1.9,2,at=(-16.5,-2.8,Z+.16));fleche(-9,.75,270);fleche(8.2,-.75,90,H);fleche(6.4,.45,270,H)
        for x in(1.025,9.225):lampadaire(1.7,at=(x,3.95,H),s=K)
        zebre(PX,-2.2,2.0);return
    # ---- niveaux 9 et 10 : rampe en fer à cheval autour d'un jardin
    cx,cy,q,w=-10.6,-.2,3.4,2.75;dix=n==10;xn,xb,yn=-5.6 if dix else -2.35,17.6,4.05
    arc=[(cx-q*math.sin(math.pi*i/14),cy+q*math.cos(math.pi*i/14)) for i in range(15)]+[(cx+1.35,cy-q),(cx+2.7,cy-q),(cx+4.0,cy-q)];l=[0]
    for a,b in zip(arc,arc[1:]):l.append(l[-1]+math.dist(a,b))
    ruban_=[(x,y,Z+(H-Z)*d/l[-1]) for (x,y),d in zip(arc,l)]
    with part('Voie de la rampe'):sol(rect(-11.0,-5.0,cy+q-w/2-.1,cy+q+w/2+.1),'ardoise','beton')
    baies(n,0,vert=(11,12,13,14))
    baies(n,1)
    rampe(ruban_,w,main='or_' if dix else TON['b'])
    with part('Dalle haute'):
        P=[(cx+4.0,-5.1),(xb,-5.1),(xb,yn),(xn,yn),(xn,1.0),(cx+4.0,1.0)];dalle_haute(P,H,'beton3','ivoire');box(((cx+4+xb)/2,-.45,H+.002),(xb-cx-4.4,2.8,.006),'ardoise',b=0,detail=0)
    poteaux([(x,y) for x in(-5.125,-1.025,7.175,11.275,17.35) for y in(-4.93,-3.4)]+[(x,3.85) for x in(1.025,5.125,7.175,11.275,17.35)]+[(-1.025,3.4)],0,H-.24,'ivoire',.24)
    parapet([(cx+4.0,-5.1),(3.05,-5.1)],H,'jardin');parapet([(5.05,-5.1),(xb,-5.1),(xb,yn),(xn,yn),(xn,1.0),(cx+4.0,1.0),(cx+4.0,-1.95)],H,'jardin')
    jardin_suspendu((cx+4.1,-5.16),(2.95,-5.16),H,11,.85);jardin_suspendu((5.15,-5.16),(xb,-5.16),H,29,.85)
    # lianes sur le flanc de la rampe
    with part('Mur végétal de la rampe'):
        r=random.Random(12)
        for i in range(len(ruban_)-1):
            a,b=V(ruban_[i]),V(ruban_[i+1]);t=(b-a).normalized();o=V((t.y,-t.x,0)).normalized();o=o if (a+o-V((cx,cy,0))).length>(a-o-V((cx,cy,0))).length else -o
            if i>14:o=V((0,-1,0))
            k=round((b-a).length/.15)
            for j in range(k):
                p=a.lerp(b,(j+r.random())/k)+o*(w/2+.075+r.uniform(0,.05));u=V((t.x,t.y,0)).normalized();d=min(p.z+.05,r.uniform(.3,1.1));s=r.uniform(.07,.14);h=p.z+.12-r.uniform(0,.25)
                if h-d>-.05:emit([V((p.x,p.y,h)),V((p.x,p.y,h-d*.45))+u*s+o*.05,V((p.x,p.y,h-d))+o*.02,V((p.x,p.y,h-d*.45))-u*s+o*.05],[(0,1,2,3)],FEU[(i+j)%3],sens=o,detail=0)
    guerite(-1.30,3.75);lisse(-6.45,5.05,1.6,1,80);ligne(AX,4.2,2.0);fleche(-3.1,3.4,0);zebre(PX,-2.2,2.0);enseigne('PARKING',2.9,.50,'nuit' if not dix else 'teal',lum=True,at=(-1.0,-5.62,H-.10))
    [recharge(BX[i]+1.02,-4.97) for i in(11,13)]
    bac_arbre(1,at=(-5.95,.38,H),s=.72)
    if not dix:
        with part('Jardin'):prisme(arrondi([(cx-1.8,cy-.6),(cx-.6,cy-1.85),(cx+3.2,cy-1.85),(cx+3.2,cy+1.85),(cx-.6,cy+1.85),(cx-1.8,cy+.6)],.4,3),-.1,.12,'beton','gazon2',b=.03)
        feuillu(5.0,1,at=(cx,cy+.2,.1));feuillu(3.4,3,at=(cx+2.0,cy+.7,.1));buisson(.5,1,'rose',at=(cx+1.2,cy-1.0,.1));buisson(.45,2,'citron',at=(cx-1.0,cy-.8,.1));buisson(.45,0,'ivoire',at=(cx+2.5,cy-1.1,.1))
        tour(H+1.9,'jardin')
        with part('Façade de la tour'):
            bloc(3.42,4.70,-5.14,-5.06,1.55,H+1.62,'vitre2',b=0);[box((3.42+1.28*k/3,-5.16,(1.55+H+1.62)/2),(.06,.06,H+.08),'clair',b=0,detail=0) for k in range(4)];[box((4.06,-5.16,z),(1.32,.06,.07),'clair',b=0,detail=0) for z in(1.55,H,H+.8,H+1.62)]
            box((4.06,-4.2,H+2.58),(1.16,.16,1.08),'ivoire',b=.04,detail=0);box((4.06,-4.29,H+2.58),(1.0,.04,.92),'bleu',b=0,detail=0);texte('P',(4.06,-4.32,H+2.59),.90)
        porte(.74,1.25,TON['a'],at=(4.06,-5.12,.12))
        # belvédère planté au bout de la dalle haute
        with part('Pergola'):
            for x in(-1.95,.75):
                for y in(1.55,3.75):box((x,y,H+.80),(.12,.12,1.6),'clair',b=0,detail=0)
            [poutre((x,1.3,H+1.65),(x,4.0,H+1.65),.09,.14,'clair',0) for x in(-1.95,-1.05,-.15,.75)];[poutre((-2.2,1.4+.44*k,H+1.76),(1.0,1.4+.44*k,H+1.76),.07,.07,'bois',0) for k in range(6)]
            r=random.Random(2);[touffe((r.uniform(-2.0,.8),r.uniform(1.5,3.8),H+1.86),r.uniform(.24,.34),FEU,k,(1.2,1.1,.5)) for k in range(9)]
        table_ronde(TON['a'],ch=3,at=(-1.2,2.6,H),s=.72);banc(1.4,at=(.45,3.3,H),s=.8);jardiniere(1.0,seed=4,fleur='rose',at=(.2,1.35,H),s=.8)
        [lampadaire(1.7,at=(x,3.95,H),s=K) for x in(5.1,13.35)];fleche(8.2,-.75,90,H);fleche(6.4,.45,270,H);fleche(-.6,-.75,90,H)
        bosquet([(-15.9,3.6,'b',.42),(-15.9,-4.3,'b',.42),(-13.6,4.9,'h',1.1),(-14.9,4.4,'h',1.1)],9);return
    # ---- niveau 10 : terrasse haute au nord, bassin, grands arbres et tour vitrée
    H2=T.H2;x2=4.95
    rampe([(-1.5+(x2+1.5)*i/5,2.62,H+.01+(H2-H-.01)*i/5) for i in range(6)],2.55,main='or_',bas=H-.05)
    with part('Terrasse haute'):
        dalle_haute([(x2-.4,-1.95),(xb,-1.95),(xb,yn),(x2,yn),(x2,1.25),(x2-.4,1.25)],H2,'beton3','ivoire');box(((x2+xb)/2,-.45,H2+.002),(xb-x2-.4,2.7,.006),'ardoise',b=0,detail=0)
    poteaux([(x,y) for x in(5.06,9.225,13.325,xb-.22) for y in(2.2,3.85)],H,H2-.24,'ivoire',.24);parapet([(x2-.02,1.22),(x2-.38,1.22),(x2-.38,-1.95)],H2,'or');parapet([(6.12,-1.95),(xb,-1.95),(xb,yn),(x2,yn)],H2,'or');jardin_suspendu((6.3,-2.02),(xb,-2.02),H2,53,.75)
    with part('Passerelle'):
        dalle_haute(rect(4.92,6.05,-3.95,-1.93),H2,'panneau3','ivoire',.16)
    parapet([(6.0,-3.92),(6.0,-1.98)],H2,'or',.62);parapet([(5.02,-3.92),(6.0,-3.92)],H2,'or',.62)
    baies(n,2);[lampadaire(1.6,at=(x,3.95,H2),s=K) for x in(BX[11]-1.02,BX[13]+1.02)];[box((5.35+.42*k,3.62,H2+.006),(.12,.62,.014),'ivoire',rot=(0,0,-35),b=0,detail=0) for k in range(5)]
    with part('Jardin'):prisme(arrondi([(cx-1.85,cy-.6),(cx-.6,cy-1.88),(cx+3.2,cy-1.88),(cx+3.2,cy+1.88),(cx-.6,cy+1.88),(cx-1.85,cy+.6)],.4,3),-.1,.12,'calcaire2','gazon2',b=.03)
    with part('Bassin'):
        P=cercle(cx+.55,cy-.15,1.28,20);prisme(P,.0,.46,'calcaire','calcaire3',b=.05);emit([(x,y,.475) for x,y in decale(P,-.20)],[tuple(range(20))],'eau',sens=(0,0,1),uv=[(x*.3,y*.3) for x,y in decale(P,-.20)],detail=0)
        cyl((cx+.55,cy-.15,.3),.26,.9,'ivoire',10);prisme(cercle(cx+.55,cy-.15,.66,14),1.15,1.30,'ivoire','eau2',b=.03);cyl((cx+.55,cy-.15,1.3),.14,.55,'or_',8);boule((cx+.55,cy-.15,1.98),.20,'or_',8,6)
        for k in range(10):
            a=TAU*k/10;u=V((math.cos(a),math.sin(a),0));p=V((cx+.55,cy-.15,0));tube([p+u*.60+V((0,0,1.28)),p+u*.78+V((0,0,1.12)),p+u*.86+V((0,0,.50))],.035,'eau2',5)
    feuillu(4.4,3,at=(cx+2.5,cy+.7,.1));feuillu(3.0,1,at=(cx-1.15,cy+.75,.1));buisson(.5,1,'rose',at=(cx+2.5,cy-1.2,.1));buisson(.42,2,'citron',at=(cx-1.0,cy-.75,.1))
    # tour vitrée, coiffée du grand P doré
    zt=H2+1.25;tour(zt,'or')
    with part('Façade de la tour'):
        bloc(3.42,4.70,-5.14,-5.06,1.55,zt-.18,'vitre2',b=0);[box((3.42+1.28*k/3,-5.16,(1.55+zt-.18)/2),(.06,.06,zt-1.6),'or_',b=0,detail=0) for k in range(4)];[box((4.06,-5.16,z),(1.32,.06,.07),'or_',b=0,detail=0) for z in(1.55,H,H+1.05,H2,zt-.18)]
    porte(.74,1.25,TON['b'],at=(4.06,-5.12,.12))
    with part('P doré'):box((4.06,-4.2,zt+.98),(1.46,.18,1.40),'or_',b=.05,detail=0);box((4.06,-4.30,zt+.98),(1.26,.05,1.20),'bleu',b=0,detail=0);texte('P',(4.06,-4.34,zt+.99),1.10)
    # guirlandes sur la terrasse et la dalle
    guirlande((6.3,-1.95,H2+1.3),(xb-.2,-1.95,H2+1.3),.35,14);[box((x,-1.95,H2+.75),(.06,.06,1.2),'anthracite',b=0,detail=0) for x in(6.3,xb-.2)]
    fleche(8.2,-.75,90,H);fleche(-.2,-.75,90,H);fleche(10,-.45,90,H2)
    bosquet([(-15.9,3.6,'b',.42),(-15.9,-4.3,'b',.42),(-13.6,4.9,'h',1.1),(-14.9,4.4,'h',1.1)],10)


# ---------------------------------------------------------------- contrôle : chaque trajet est parcouru dans le modèle
CACHES = ('Tour', 'Cage', 'Façade', 'P doré', 'Enseigne de la tour', 'Rampe', 'Sol', 'Voie', 'Pré', 'Sentier', 'Gravillons')     # la tour abrite l'ascenseur


def verifier(n, B, qui):
    """rayons à hauteur de caisse, de pare-brise et de tête : le nom de ce qui serait traversé"""
    vus = {}
    def rayon(a, b, qui_passe):
        a, b = V(a), V(b); u = b - a
        if u.length < .02: return
        h = B.ray_cast(a, u.normalized(), u.length)
        if h[0]:
            nom = qui[h[2]].split('.')[0]
            if qui_passe == 'piéton' and any(nom.startswith(c) for c in CACHES) or qui_passe != 'piéton' and nom in ('Sol', 'Voie de la rampe', 'Pré', 'Plancher', 'Dalle haute', 'Terrasse haute') and h[1].z > .7: return
            vus.setdefault((qui_passe, nom), (round(h[0].x, 1), round(h[0].y, 1), round(h[0].z, 1)))
    for p in T.places(n):
        va, recule, part, pied = T.trajets(n, p)
        for nom, l in (('arrivée', va), ('recul', recule), ('départ', part)):
            pas = T.conduite(l, .35)
            for k, (x, y, z, ux, uy) in enumerate(pas):
                a, b = pas[max(0, k - 3)], pas[min(len(pas) - 1, k + 3)]; m = math.hypot(b[0] - a[0], b[1] - a[1]); pente = (b[2] - a[2]) / m if m > .1 else 0; z = (a[2] + b[2]) / 2     # les quatre roues au sol
                for w in (-.72, 0, .72):
                    for h in (.32, .85, 1.38 if abs(w) < .5 else .85):
                        d = 1.44 if h < 1 else .75
                        rayon((x - ux * d + uy * w, y - uy * d - ux * w, z + h - pente * d), (x + ux * d + uy * w, y + uy * d - ux * w, z + h + pente * d), nom)
        pas = T.pas_a_pas(pied, .35)
        for a, b in zip(pas, pas[1:]):
            if abs(a[2] - b[2]) > .02: continue
            for w in (-.17, 0, .17) if math.dist(a[:2], pied[0][:2]) < 1.8 or a[2] > 1 else (-.39, -.17, 0, .17, .39):     # chacun tient sa droite
                for h in (.30, .95, 1.32): rayon((a[0] + a[4] * w, a[1] - a[3] * w, a[2] + h), (b[0] + a[4] * w, b[1] - a[3] * w, b[2] + h), 'piéton')
    return [f'{q} traverse « {nom} » en {p}' for (q, nom), p in vus.items()]
