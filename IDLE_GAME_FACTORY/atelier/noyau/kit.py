"""Kit commun : personnages, mobilier, végétation, menuiseries, toitures, équipements d'escalade."""
from vf import *

# ---------------------------------------------------------------- personnage (mêmes articulations et mesures que SV_Rider)
JOINTS=dict(Hip=(None,(0,0,.61)),Chest=('Hip',(0,0,.066)),Neck=('Chest',(0,0,.388)),ShoulderL=('Chest',(-.227,0,.269)),ElbowL=('ShoulderL',(0,0,-.196)),HandL=('ElbowL',(0,0,-.176)),
 ShoulderR=('Chest',(.227,0,.269)),ElbowR=('ShoulderR',(0,0,-.196)),HandR=('ElbowR',(0,0,-.176)),LegL=('Hip',(-.106,0,0)),ShinL=('LegL',(0,0,-.25)),SoleL=('ShinL',(0,0,-.254)),LegR=('Hip',(.106,0,0)),ShinR=('LegR',(0,0,-.25)),SoleR=('ShinR',(0,0,-.254)))
def _sym(**k):
    o={}
    for n,a in k.items():
        if n[-1]=='X':o[n[:-1]+'L']=a;o[n[:-1]+'R']=(a[0],-a[1],-a[2])
        else:o[n]=a
    return o
POSES=dict(
 debout=_sym(ShoulderX=(0,0,-6),ElbowX=(-10,0,0)),
 marche=dict(LegL=(-26,0,0),LegR=(24,0,0),ShinL=(8,0,0),ShinR=(26,0,0),ShoulderL=(22,0,-6),ShoulderR=(-24,0,6),ElbowL=(-14,0,0),ElbowR=(-22,0,0)),
 grimpe_a=dict(ShoulderL=(-168,0,10),ElbowL=(-6,0,0),ShoulderR=(-118,0,-16),ElbowR=(-62,0,0),LegL=(-34,0,-24),ShinL=(46,0,0),LegR=(-82,0,34),ShinR=(96,0,0),SoleR=(-14,0,0),Neck=(-22,0,0)),
 grimpe_b=dict(ShoulderR=(-168,0,-10),ElbowR=(-6,0,0),ShoulderL=(-118,0,16),ElbowL=(-62,0,0),LegR=(-34,0,24),ShinR=(46,0,0),LegL=(-82,0,-34),ShinL=(96,0,0),SoleL=(-14,0,0),Neck=(-22,0,0)),
 assure=dict(Neck=(-34,0,0),ShoulderL=(-58,0,8),ElbowL=(-62,0,0),ShoulderR=(-24,0,-4),ElbowR=(-78,0,0),LegL=(-10,0,-4),LegR=(8,0,4)),
 assis=_sym(LegX=(-88,0,-5),ShinX=(84,0,0),ShoulderX=(-28,0,-6),ElbowX=(-42,0,0)),
 suspendu=_sym(LegX=(-72,0,-6),ShinX=(58,0,0),ShoulderX=(-160,0,14),ElbowX=(-20,0,0),Chest=(8,0,0),Neck=(-14,0,0)),
 equilibre=dict(ShoulderL=(-10,78,0),ShoulderR=(-10,-78,0),LegL=(-18,0,0),LegR=(14,0,0),ShinL=(12,0,0),ShinR=(18,0,0)),
 traverse=_sym(ShoulderX=(-86,0,-12),ElbowX=(-26,0,0),LegX=(-12,0,-6),ShinX=(20,0,0)),
 travail=_sym(ShoulderX=(-38,0,-4),ElbowX=(-52,0,0)),
 nage=_sym(Hip=(78,0,0),ShoulderX=(-150,0,-30),ElbowX=(-20,0,0),Neck=(-60,0,0)))
def membre(j,haut,bas,peau,casque,cheveux,baudrier,gilet):
    if j=='Hip':
        loft([(-.10,.10,.085,0),(-.04,.165,.125,0),(.05,.165,.125,0),(.09,.15,.115,0)],bas,9)
        if baudrier:
            tube([(.172*math.cos(TAU*i/9),.132*math.sin(TAU*i/9),.055) for i in range(9)],.026,'noir',4,False,True);box((0,-.155,.02),(.05,.03,.09),'corail',b=0)
            for s in(-1,1):box((s*.16,-.05,-.01),(.03,.04,.1),'argent',b=0)
    if j=='Chest':
        loft([(-.03,.15,.112,0),(.06,.165,.122,0),(.20,.19,.13,0),(.29,.175,.118,0),(.345,.085,.075,0)],haut,10)
        if gilet:loft([(.0,.172,.13,0),(.20,.2,.142,0),(.27,.19,.132,0)],gilet,10)
        cyl((0,0,.33),.055,.09,peau,7)
    if j=='Neck':
        boule((0,0,.17),.172,peau,12,8,(1,.98,1.04))
        for s in(-1,1):boule((s*.062,-.158,.185),.021,'noir',5,3,(1,.5,1.35))
        if casque:
            boule((0,.012,.20),.202,casque,12,8,(1,1.06,.98),True);box((0,-.2,.215),(.25,.07,.025),casque,b=0)
            for s in(-.07,.07):box((s,-.03,.392),(.03,.2,.014),'noir',b=0)
            for s in(-1,1):box((s*.168,-.03,.1),(.012,.03,.2),'noir',rot=(12,0,0),b=0)
        else:
            boule((0,.03,.195),.19,cheveux,11,7,(1.02,1,1),True);boule((0,.09,.13),.145,cheveux,9,5,(1.1,.75,.95))
    if j[:-1]=='Shoulder':boule((0,0,-.005),.078,haut,7,5);loft([(-.20,.055,.055,0),(-.135,.056,.056,0),(-.13,.074,.074,0),(0,.076,.074,0)],[peau]*14+[haut]*7+[peau,haut],7)
    if j[:-1]=='Elbow':loft([(-.185,.042,.042,0),(-.09,.05,.05,0),(.01,.056,.056,0)],peau,7)
    if j[:-1]=='Hand':boule((0,-.004,-.035),.056,peau,7,5,(.85,1,1.1))
    if j[:-1]=='Leg':boule((0,0,0),.098,bas,7,5);loft([(-.255,.072,.074,0),(-.1,.09,.094,0),(0,.1,.1,0)],bas,8)
    if j[:-1]=='Shin':loft([(-.262,.052,.054,0),(-.06,.07,.074,.006),(.012,.073,.075,0)],bas,8)
    if j[:-1]=='Sole':
        P=arrondi(rect(-.066,.066,-.165,.085),.045,2);prisme(P,-.106,-.078,'noir');prisme(decale(P,-.008),-.078,-.012,casque or haut if haut!='noir' else 'corail',b=.03);cyl((0,.02,-.03),.058,.05,'noir',7)
HAUTS=('corail','bleu','jaune','framboise','turquoise','vert','violet','orange');BASPT=('nuit','anthracite','ardoise','sombre','teal');CHEV=('brun','noir','tronc2','ocre2','or_')
@module
def perso(pose='debout',haut='corail',bas='nuit',peau='peau',casque=None,cheveux='brun',baudrier=False,gilet=None):
    import vf;vf.FIGES+=1      # batir.py refuse un personnage soudé au décor : anc('public', …) ou anc('employe', …) l'anime dans le jeu
    P=POSES[pose];W={}
    for j,(p,o) in JOINTS.items():
        W[j]=(W[p] if p else Matrix())@Matrix.Translation(o)@Euler([R(a) for a in P.get(j,(0,0,0))]).to_matrix().to_4x4()
        PILE.append(Buf());membre(j,haut,bas,peau,casque,cheveux,baudrier,gilet);b=PILE.pop();PILE[-1].merge(b,W[j])
def quidam(i,pose,at,cap,sport=False,employe=False):
    """habitant de contrôle, tenue tirée du numéro"""
    r=random.Random(i*31+7);h=r.choice(HAUTS)
    perso(pose,'anthracite' if employe else h,'nuit' if employe else r.choice(BASPT),r.choice(('peau','peau2','peau3')),('jaune' if employe else r.choice(HAUTS)) if sport else None,r.choice(CHEV),sport,'corail' if employe else None,at=at,yaw=180-cap)

# ---------------------------------------------------------------- végétation
_I=None
def touffe(p,r,m,seed=0,sq=(1,1,.85),bruit=.13):
    global _I
    if not _I:b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=2,radius=1);_I=([v.co.copy() for v in b.verts],[tuple(v.index for v in f.verts) for f in b.faces]);b.free()
    q=random.Random(seed);vs=[V((v.x*sq[0],v.y*sq[1],v.z*sq[2]))*r*(1+q.uniform(-bruit,bruit)) for v in _I[0]]
    # lumière d'en haut : dessous sombre, flancs moyens, dessus clair, frontière irrégulière
    def ton(f):
        if isinstance(m,str):return m
        h=sum(_I[0][i].z for i in f)/len(f)+q.uniform(-.28,.28);return m[1] if h<-.12 else m[2] if h>.42 else m[0]
    ms=[ton(f) for f in _I[1]]
    emit(vs,_I[1],ms,at=p,sens=None,forme=3)
FEU=('feuille','feuille2','feuille3');PIN=('pin','pin2','pin3')
@module
def feuillu(h=3.4,seed=0,mats=FEU):
    r=random.Random(seed);e=h/3.4;tube([(0,0,-.05),(.05*e,0,h*.2),(-.03*e,.03*e,h*.55)],[.19*e,.12*e,.07*e],'tronc',7)
    for a in range(3):b=TAU*a/3+seed;tube([(0,0,h*.30),(h*.13*math.cos(b),h*.13*math.sin(b),h*.47)],[.06*e,.035*e],'tronc2',5)
    touffe((0,0,h*.75),h*.225,mats,seed,(1,1,.92));n=5
    for i in range(n):
        b=TAU*i/n+r.uniform(-.25,.25)+seed;d=h*r.uniform(.15,.19);touffe((d*math.cos(b),d*math.sin(b),h*r.uniform(.50,.62)),h*r.uniform(.15,.19),mats,seed+i+1,(1,1,.86))
def _houppe(z,q,H,n,t,m1,m2,creux):
    """étage de conifère : jupe à pointes régulières, deux tons alternés"""
    low=[(q*(1.06 if j%2 else .90)*math.cos(t+TAU*j/n),q*(1.06 if j%2 else .90)*math.sin(t+TAU*j/n),z+(-creux if j%2 else creux*.6)) for j in range(n)];emit(low+[(0,0,z+H),(0,0,z+creux*2.2)],[(j,(j+1)%n,n) for j in range(n)]+[((j+1)%n,j,n+1) for j in range(n)],[m2 if (j//2)%2 else m1 for j in range(n)]+['pin' if m1!='pin3' else 'pin2']*n,sens=None)
@module
def sapin(h=3.6,seed=0,mats=PIN,etages=4,nu=.12):
    r=random.Random(seed);tube([(0,0,-.05),(0,0,h*.55),(0,0,h*.93)],[.05*h*.8,.03*h,.012*h],'tronc2',7)
    for i in range(etages):
        k=i/etages;z=h*(nu+(1-nu)*k*.84);q=h*(.265-.185*k)*(1+r.uniform(-.04,.04));H=min(h-z,h*(1-nu)*(.46-.08*k)) if i<etages-1 else h-z;_houppe(z,q,H,12,r.random()*6,mats[min(2,(i+1)//2)],mats[min(2,(i+2)//2)],.022*h)
@module
def buisson(r=.45,seed=0,fleur=None):
    touffe((0,0,r*.55),r*.86,FEU,seed,(1,1,.86));touffe((r*.72,r*.05,r*.34),r*.60,FEU,seed+1,(1,1,.8));touffe((-r*.62,-r*.25,r*.32),r*.56,FEU,seed+2,(1,1,.8));touffe((r*.05,-r*.66,r*.26),r*.46,FEU,seed+3,(1,1,.78))
    if fleur:
        q=random.Random(seed)
        for i in range(8):a=q.uniform(-2.8,.2);z=q.uniform(.3,.9);boule((r*.95*math.cos(a)*math.sqrt(1-z*z*.6),r*.95*math.sin(a)*math.sqrt(1-z*z*.6),r*(.5+z*.72)),.055,fleur,5,3)
@module
def herbes(seed=0,fleur=None,n=6):
    r=random.Random(seed)
    for i in range(n):
        a=r.random()*6;q=r.uniform(0,.2);x,y=q*math.cos(a),q*math.sin(a);h=r.uniform(.16,.32);dx,dy=.11*math.cos(a),.11*math.sin(a);w=.03
        emit([(x-w,y,0),(x+w,y,0),(x,y+w,0),(x+dx,y+dy,h)],[(0,1,3),(1,2,3),(2,0,3)],r.choice(('herbe2','mousse','feuille3')))
        if fleur and i<3:boule((x+dx,y+dy,h),.05,fleur,5,3)
@module
def caillou(s=.3,seed=0,mats=GRIS):rocher((0,0,0),s,s*.8,s*.7,mats,seed,6)
@module
def souche(r=.3,h=.36):cyl((0,0,-.02),r,h,'tronc',9,r*.88);cyl((0,0,h-.02),r*.76,.015,'clair',9)
@module
def rondins():
    for x,z in((-.28,.14),(0,.14),(.28,.14),(-.14,.38),(.14,.38)):tube([(x,-.45,z),(x,.45,z)],.14,'tronc',8);[tube([(x,s*.45,z),(x,s*.455,z)],.11,'clair',8) for s in(-1,1)]
def bosquet(P,seed=0):
    """P : liste (x, y, sorte, taille)"""
    for i,(x,y,k,t) in enumerate(P):
        if k=='f':feuillu(t,(seed+i)%4,at=(x,y,0),yaw=i*67)
        if k=='s':sapin(t,(seed+i)%4,at=(x,y,0),yaw=i*67)
        if k=='b':buisson(t,(seed+i)%3,(None,'rose','citron','ivoire')[(seed+i)%4],at=(x,y,0),yaw=i*50)
        if k=='h':herbes((seed+i)%4,(None,'citron','rose')[(seed+i)%3],at=(x,y,0),yaw=i*50,s=t)
        if k=='c':caillou(.4,(seed+i)%3,at=(x,y,0),yaw=i*67,s=t)

# ---------------------------------------------------------------- mobilier
@module
def banc(l=1.5,m='clair',dos=True):
    for y in(-.15,0,.15):box((0,y,.42),(l,.12,.06),m,b=0,detail=0)
    for s in(-1,1):box((s*(l/2-.2),0,.2),(.08,.38,.4),'anthracite',b=0)
    if dos:
        for z in(.6,.76):box((0,.24,z),(l,.05,.12),m,rot=(-10,0,0),b=0,detail=0)
        for s in(-1,1):box((s*(l/2-.2),.24,.6),(.06,.05,.46),'anthracite',rot=(-10,0,0),b=0)
    for x in((-.45,.45) if l<1.9 else (-.65,0,.65)):anc('assis',(x,-.02,.45),180)
@module
def table_ronde(m='corail',nap='creme',ch=4,par=None):
    cyl((0,0,.70),.44,.05,nap,14);cyl((0,0,.665),.46,.035,m,14);cyl((0,0,0),.05,.7,'anthracite',6);cyl((0,0,0),.24,.03,'anthracite',8);[cyl((.27*math.cos(a),.27*math.sin(a),.752),.085,.012,'nuage',8) for a in(.5,2.07,3.64,5.21)]
    for i in range(ch):
        a=TAU*i/ch+.5;x,y=.72*math.cos(a),.72*math.sin(a);chaise(m,at=(x,y,0),yaw=math.degrees(a)-90);anc('assis',(x*.98,y*.98,.44),(270-math.degrees(a))%360)
    cyl((.12,.05,.75),.05,.1,'ivoire',6);cyl((-.14,-.08,.75),.045,.12,'orange',6)
    if par:parasol(par)
@module
def chaise(m='corail'):
    box((0,0,.42),(.40,.40,.06),m,b=.012,detail=0);box((0,-.02,.455),(.30,.30,.03),clair(m),b=0,detail=0);box((0,.18,.69),(.40,.05,.30),m,b=.012,detail=0);[box((x,.18,.5),(.04,.04,.18),'anthracite',b=0) for x in(-.14,.14)]
    for x in(-.15,.15):
        for y in(-.15,.15):box((x,y,.2),(.04,.04,.4),'anthracite',b=0)
@module
def parasol(m='corail',r=1.15,h=2.25):
    cyl((0,0,0),.23,.07,'beton2',10);cyl((0,0,.07),.09,.10,fonce(m),8);cyl((0,0,0),.038,h,'ivoire',6);n=10;top=(0,0,h+.34);vs=[(r*math.cos(TAU*i/n),r*math.sin(TAU*i/n),h) for i in range(n)]+[top,(0,0,h+.05)]
    emit(vs,[(i,(i+1)%n,n) for i in range(n)]+[((i+1)%n,i,n+1) for i in range(n)],[m if i%2 else 'creme' for i in range(n)]+['creme']*n,sens=None,detail=0);boule((0,0,h+.37),.065,'or_',6,4)
    for i in range(n):      # volant festonné
        a,b=V(vs[i]),V(vs[(i+1)%n]);c=(a+b)/2;emit([a,b,b-HAUT*.09,c-HAUT*.17,a-HAUT*.09],[(0,1,2,3,4),(4,3,2,1,0)],m if i%2 else 'creme',sens=None,detail=0)
@module
def pique_nique(m='clair'):
    for y in(-.28,0,.28):box((0,y,.74),(1.7,.25,.06),m,b=0,detail=0)
    for s in(-1,1):
        box((0,s*.68,.44),(1.7,.26,.06),m,b=0,detail=0);box((s*.6,0,.37),(.08,1.3,.08),'bois',b=0);box((s*.6,.3,.37),(.08,.08,.8),'bois',rot=(28,0,0),b=0);box((s*.6,-.3,.37),(.08,.08,.8),'bois',rot=(-28,0,0),b=0)
        for x in(-.45,.45):anc('assis',(x,s*.68,.47),180 if s>0 else 0)
@module
def lampadaire(h=2.7,double=False):
    cyl((0,0,0),.16,.10,'beton2',8);cyl((0,0,0),.11,.30,'anthracite',8,.07);cyl((0,0,0),.045,h,'anthracite',6);cyl((0,0,h*.62),.07,.06,'or_',7)
    for s in((-1,1) if double else (1,)):tube([(0,0,h-.05),(0,-s*.2,h+.08),(0,-s*.45,h+.05)],.03,'anthracite',5);cyl((0,-s*.45,h-.05),.15,.09,'anthracite',8,.06);cyl((0,-s*.45,h-.08),.12,.035,'lueur',8)
@module
def borne(h=.75):box((0,0,h/2),(.16,.16,h),'anthracite',b=0,detail=0);box((0,-.005,h-.12),(.13,.17,.12),'lueur',b=0);box((0,0,h+.02),(.2,.2,.04),'corail',b=0)
@module
def poubelle():
    box((0,0,.42),(.42,.42,.72),'bois');box((0,0,.81),(.48,.48,.07),'anthracite',b=0);box((0,-.215,.62),(.24,.02,.1),'noir',b=0)
@module
def tri():
    for i,m in enumerate(('jaune','vert','bleu')):box((i*.46-.46,0,.45),(.42,.42,.8),'anthracite');box((i*.46-.46,-.215,.62),(.26,.02,.16),m,b=0);box((i*.46-.46,0,.88),(.44,.44,.07),m,b=0)
@module
def jardiniere(l=1.2,p=.42,h=.42,seed=0,fleur='rose',m='bois'):
    box((0,0,h/2),(l-.05,p-.05,h),fonce(m),b=0);box((0,0,h),(l-.1,p-.1,.03),'terre2',b=0);r=random.Random(seed);n=max(2,round(l/.32));k=3
    for i in range(k):box((0,-p/2+.005,h*(i+.5)/k),(l-.02,.05,h/k-.035),(m,clair(m))[i%2],b=.01,detail=0)
    for q in(-1,1):box((q*(l/2-.03),0,h/2+.01),(.075,p+.03,h+.03),clair(m),b=.012);box((q*(l/2-.10),-p/2-.03,.03),(.12,.06,.06),fonce(m),b=0,detail=0)
    for i in range(n):
        x=(i+.5)/n*l*.9-l*.45;touffe((x,r.uniform(-.03,.03),h+.12),r.uniform(.17,.23),FEU,seed+i,(1,.9,.95));[boule((x+r.uniform(-.14,.14),r.uniform(-.17,.04),h+r.uniform(.22,.36)),r.uniform(.045,.065),(fleur,fleur,'ivoire')[j],5,3) for j in range(3)]
@module
def bac_arbre(seed=0):box((0,0,.28),(.95,.95,.56),'beton');box((0,0,.56),(.8,.8,.03),'terre2',b=0);feuillu(2.5,seed,at=(0,0,.5))
@module
def drapeau(m='corail',h=4.2,m2='ivoire'):
    cyl((0,0,0),.10,.14,'beton2',8);cyl((0,0,0),.04,h,'argent',6);boule((0,0,h+.04),.07,'or_',6,4);n=4;w=1.15;H=.7;vs=[(.04+w*i/n,.10*math.sin(i*1.7),h-.1-H*k-.05*i) for k in(0,1) for i in range(n+1)]
    emit(vs+[(x,y+.012,z) for x,y,z in vs],[(i,i+n+1,i+n+2,i+1) for i in range(n)]+[(i+2*n+2,i+2*n+3,i+3*n+4,i+3*n+3) for i in range(n)],([m,m,m2,m])*2,sens=None,detail=0)
@module
def oriflamme(m='corail',t='',h=3.1):
    cyl((-.24,0,0),.2,.07,'anthracite',8);tube([(-.24,0,.05),(-.24,0,h-.5),(-.12,0,h-.12),(.18,0,h)],.025,'argent',5);extr([(-.22,.5),(.3,.62),(.34,h-.35),(.2,h-.03),(-.05,h-.12),(-.22,h-.5)],.03,m)
    if t:texte(t,(.05,-.02,h*.55),.34,'ivoire',(90,-90,0))
def guirlande(a,b,f=.35,n=9,fanions=False):
    L=chainette(a,b,f,n);tube(L,.014,'noir',3)
    for i,p in enumerate(L[1:-1]):
        if fanions:emit([p+V((-.13,0,0)),p+V((.13,0,0)),p+V((0,0,-.3)),p+V((0,.02,-.05))],[(0,2,1),(0,1,3),(1,2,3),(2,0,3)],VOIES[i%5],detail=0)
        else:boule(p-V((0,0,.07)),.06,'lueur',6,4)
@module
def velos(n=3,plein=2):
    box((0,0,.03),(n*.55+.2,.5,.05),'anthracite',b=0)
    for i in range(n+1):x=i*.55-n*.275;tube([(x,-.2,.05),(x,-.2,.7),(x,.2,.7),(x,.2,.05)],.025,'argent',5)
    for i in range(plein):velo(VOIES[i*2%7],at=(i*.55-n*.275+.27,-.05,0),yaw=90)
@module
def velo(m='corail'):
    for x in(-.5,.5):tube([(x+.31*math.cos(TAU*i/12),0,.33+.31*math.sin(TAU*i/12)) for i in range(12)],.028,'noir',4,True,True);cyl((x,-.02,.33),.05,.01,'argent',5)
    for a,b in(((-.5,0,.33),(-.05,0,.32)),((-.05,0,.32),(.36,0,.72)),((-.18,0,.72),(.36,0,.72)),((-.05,0,.32),(-.2,0,.85)),((-.5,0,.33),(-.18,0,.72)),((.5,0,.33),(.33,0,.95))):tube([a,b],.028,m,5)
    box((-.21,0,.89),(.26,.13,.06),'noir',b=0);tube([(.3,-.25,.98),(.33,0,.95),(.3,.25,.98)],.022,'noir',4)
@module
def distributeur(m='corail'):
    box((0,0,1),(.95,.7,2),m);box((-.1,-.36,1.15),(.58,.03,1.3),'nuit',b=0)
    for z in range(4):
        for x in range(4):box((-.3+x*.135,-.385,.68+z*.31),(.08,.02,.18),VOIES[(x*3+z)%8],b=0)
    box((.34,-.36,1.2),(.14,.03,.4),'argent',b=0);box((-.1,-.36,.3),(.5,.03,.16),'noir',b=0);anc('interaction',(0,-.8,0),0)
@module
def fontaine():box((0,0,.42),(.5,.42,.84),'beton');box((0,-.02,.87),(.56,.5,.08),'argent',b=0);cyl((0,-.04,.905),.17,.01,'eau2',9);tube([(.15,.12,.9),(.15,.1,1.12),(.1,-.02,1.14),(.08,-.05,1.08)],.022,'argent',5);anc('interaction',(0,-.65,0),0)
@module
def barriere(l=1.6,m='bois',m2='clair'):
    for x in(-l/2,l/2):box((x,0,.48),(.11,.11,.96),m,b=0)
    for z in(.42,.8):box((0,0,z),(l,.05,.11),m2,b=0,detail=0)
def garde(L,h=.95,m='argent',m2='ivoire',corde=False,pas=1.2,mail=False):
    """garde-corps le long d'une ligne de points posés au sol"""
    L=[V(p) for p in L]
    for a,b in zip(L,L[1:]):
        n=max(1,round((b-a).length/pas))
        for i in range(n+1):
            p=a.lerp(b,i/n)
            if i<n or b is L[-1]:box(p+V((0,0,h/2)),(.07,.07,h),m,b=0,detail=0)
        for z in((h,h*.62,h*.3) if not mail else (h,)):
            if corde:
                for i in range(n):tube(chainette(a.lerp(b,i/n)+V((0,0,z)),a.lerp(b,(i+1)/n)+V((0,0,z)),.05,2),.025,m2,4)
            else:poutre(a+V((0,0,z)),b+V((0,0,z)),.07 if z==h else .035,.06 if z==h else .035,m2,0)
        if mail:
            y=(b-a).normalized();emit([a+V((0,0,.08)),b+V((0,0,.08)),b+V((0,0,h-.03)),a+V((0,0,h-.03))],[(0,1,2,3)],'verre',sens=None,detail=0);emit([a+V((0,0,.08)),b+V((0,0,.08)),b+V((0,0,h-.03)),a+V((0,0,h-.03))],[(3,2,1,0)],'verre',sens=None,detail=0)
def escalier(a,b,w,m='clair',cote='anthracite',plein=False):
    """marches de a (bas) vers b (haut), points au milieu de la largeur"""
    a,b=V(a),V(b);d=b-a;n=max(2,round(d.z/.19));h=V((d.x,d.y,0));u=h.normalized();s=V((u.y,-u.x,0));q=Matrix((u,-s,HAUT)).transposed();g=h.length/n;P_=max(2,round(d.length/1.15))
    for i in range(n):
        p=a+h*((i+.5)/n)+V((0,0,d.z*(i+1)/n));H=p.z-a.z if plein else .07;box(p-V((0,0,H/2)),(g+.03,w,H),m,rot=q,b=0,detail=0)
    for k in(-1,1):poutre(a+s*k*w/2+V((0,0,.02)),b+s*k*w/2-V((0,0,.06)),.07,.2,cote,0);poutre(a+s*k*w/2+V((0,0,.9)),b+s*k*w/2+V((0,0,.9)),.05,.05,cote,0);[box(a+s*k*w/2+d*(.02+.96*t/P_)+V((0,0,.45)),(.05,.05,.9),cote,b=0,detail=0) for t in range(P_+1)]
@module
def casier(n=3,h=3,seed=0,m='corail',m2='jaune',m3='turquoise'):
    """bloc de n colonnes et h rangées de casiers"""
    anc('_casiers',(0,0,0),nb=n*h)
    w=.42;H=h*.58+.12;box((0,0,H/2),(n*w+.08,.5,H),'anthracite');r=random.Random(seed)
    for i in range(n):
        for k in range(h):
            c=r.choice((m,m,m2,m3));x=(i+.5-n/2)*w;z=.12+k*.58+.27;box((x,-.255,z),(w-.05,.03,.52),c,b=0,detail=0);box((x+.12,-.275,z),(.03,.02,.1),'ivoire',b=0);box((x-.03,-.273,z+.16),(.16,.012,.03),'noir',b=0)
@module
def corde_lovee(m='orange',r=.2):
    for k,z in enumerate((.05,.12,.19)):tube([(r*(1-.08*k)*math.cos(TAU*i/10),r*(1-.08*k)*math.sin(TAU*i/10),z) for i in range(10)],.042,m,5,True,True)
@module
def corde_murale(m='orange'):
    for k in(0,1,2):tube([((.12+.015*k)*math.cos(TAU*i/10),-.05-.035*k,-.28+(.26+.02*k)*math.sin(TAU*i/10)) for i in range(10)],.026,m,4,True,True)
    box((0,-.08,0),(.09,.14,.1),'argent',b=0)
@module
def casque(m='corail'):boule((0,0,0),.15,m,9,6,(1,1.15,.9),True);box((0,-.17,.01),(.19,.07,.02),m,b=0);box((0,0,.135),(.03,.2,.012),'noir',b=0)
@module
def chaussons(m='corail'):
    for x in(-.06,.06):prisme(arrondi(rect(x-.045,x+.045,-.13,.11),.03,1),0,.09,m,b=.02);box((x,.05,.1),(.06,.08,.05),'noir',b=0)
@module
def baudrier(m='corail'):
    tube([(.13*math.cos(TAU*i/8),.09*math.sin(TAU*i/8),-.12) for i in range(8)],.024,m,4,True,True)
    for s in(-1,1):tube([(s*.075+.065*math.cos(TAU*i/7),.06*math.sin(TAU*i/7),-.3) for i in range(7)],.02,'noir',4,True,True);tube([(s*.07,-.06,-.29),(0,-.09,-.13)],.015,m,3)
    tube([(0,0,0),(0,-.05,-.12)],.012,'argent',3)
@module
def ratelier(sorte='casques',l=1.8,h=1.7,seed=0):
    """présentoir mural ou libre : casques, cordes, chaussons, baudriers"""
    box((0,.12,h/2),(l,.06,h),'panneau2');[box((s*(l/2-.03),.05,h/2),(.07,.32,h),'bois',b=0,detail=0) for s in(-1,1)];n=int(l/.4)
    for i in range(n):
        x=(i+.5)/n*(l-.2)-(l-.2)/2
        if sorte in('casques','chaussons'):
            for k in range(3):(casque if sorte=='casques' else chaussons)(VOIES[(i*3+k+seed)%8],at=(x,-.04,.32+k*.5))
        elif sorte=='cordes':
            for k in(0,1):corde_murale(VOIES[(i*3+k*2+seed)%8],at=(x,.08,.86+k*.75))
        else:
            for k in(0,1):baudrier(VOIES[(i*3+k*2+seed)%8],at=(x,-.02,.74+k*.74))
    if sorte in('casques','chaussons'):
        for k in range(3):box((0,-.02,.29+k*.5),(l,.32,.04),'clair',b=0,detail=0)
    else:
        for k in(0,1):box((0,.06,.8+k*.75),(l,.06,.06),'argent',b=0)
@module
def mousqueton(s=1,m='corail',ep=.085):
    """grand mousqueton, dans le plan XZ, posé sur sa base"""
    P=crv([(-.30,0,.35),(-.30,0,1.15),(-.18,0,1.46),(.10,0,1.52),(.34,0,1.32),(.36,0,1.05)],14);Q=crv([(.27,0,.42),(.20,0,.14),(-.02,0,.05),(-.22,0,.13),(-.30,0,.35)],9)
    tube([p*s for p in P],ep*s,m,8);tube([p*s for p in Q],ep*s,m,8);tube([V((.36,0,1.05))*s,V((.27,0,.42))*s],ep*.72*s,'argent',7);tube([V((.345,0,.95))*s,V((.30,0,.64))*s],ep*1.15*s,'anthracite',8)
@module
def embleme(r=.55,fond='corail',bord='ivoire'):
    """médaillon du parc : deux sommets et un câble"""
    n=24;extr([(r*math.cos(TAU*i/n),r*math.sin(TAU*i/n)) for i in range(n)],.10,bord,face=bord);f=r*.88;extr([(f*math.cos(TAU*i/n),f*math.sin(TAU*i/n)) for i in range(n)],.04,fond,at=(0,-.05,0))
    e=lambda P,m,y:emit([(x*r,-y,z*r) for x,z in P],[tuple(range(len(P)))],m,sens=(0,-1,0),detail=0)
    e([(-.72,-.42),(.10,-.42),(-.28,.34)],'ivoire',.09);e([(-.1,-.42),(.74,-.42),(.32,.52)],'creme',.105);e([(.10,.02),(.32,.52),(.54,.02),(.42,.12),(.32,-.02),(.22,.12)],'nuit',.12)
    tube([(x*r,-.13,z*r) for x,z in((-.28,.34),(-.1,.22),(.1,.27),(.32,.52))],.022*r/.55,'jaune',4)
@module
def enseigne(t,w=2.2,h=.5,m='nuit',mt='ivoire',lum=False):
    """bandeau lettré, centré, face avant en y=0"""
    box((0,.075,0),(w+.13,.09,h+.13),'clair',b=.02);box((0,.05,0),(w,.1,h),m);box((0,-.004,-h/2+.035),(w-.06,.02,.04),'corail',b=0)
    for s in((-1,1) if w>1.5 else ()):tube([(s*w*.33,.08,h/2+.05),(s*w*.33,-.05,h/2+.20),(s*w*.33,-.20,h/2+.17)],.02,'anthracite',4);cyl((s*w*.33,-.20,h/2+.09),.085,.09,'anthracite',7,.045);cyl((s*w*.33,-.20,h/2+.075),.065,.02,'lueur',7)
    texte(t,(0,-.012,.01),min(h*.62,w*1.45/max(3,len(t))),'lueur' if lum else mt)
@module
def poteau_fleches(L=(('BLOC','corail'),('CORDES','bleu'))):
    cyl((0,0,0),.055,.75+.36*len(L),'sombre',6)
    for i,(t,m) in enumerate(L):
        z=.95+.34*i;s=1 if i%2 else -1;extr([(-.55,-.13),(.42,-.13),(.6,0),(.42,.13),(-.55,.13)] if s>0 else [(.55,-.13),(.55,.13),(-.42,.13),(-.6,0),(-.42,-.13)],.05,m,at=(s*.12,-.07,z));texte(t,(s*.10,-.105,z),.19)
@module
def plan_parc():
    for x in(-.72,.72):box((x,0,.95),(.1,.1,1.9),'sombre',b=0)
    box((0,-.04,1.2),(1.5,.08,1.05),'clair');box((0,-.09,1.2),(1.36,.02,.91),'herbe3',b=0);box((0,-.02,1.86),(1.8,.4,.07),'anthracite',rot=(12,0,0),b=0,detail=0)
    e=lambda P,m,y:emit([(x,-y,z) for x,z in P],[tuple(range(len(P)))],m,sens=(0,-1,0),detail=0)
    e([(-.6,1.2),(-.2,1.2),(-.42,1.55)],'calcaire4',.105);e([(-.35,1.2),(.15,1.2),(-.1,1.6)],'calcaire2',.107);e([(.2,.78),(.34,.78),(.55,1.62),(.42,1.62)],'eau2',.105);tube([(-.55,-.11,.9),(-.2,-.11,1.05),(.1,-.11,.92),(.5,-.11,1.1)],.02,'corail',3)
    for x,z,m in((-.5,.95,'corail'),(-.1,1.1,'jaune'),(.3,1.0,'bleu')):boule((x,-.11,z),.045,m,6,4)
    anc('interaction',(0,-.9,0),0)
@module
def tourniquet(m='corail'):
    box((0,0,.52),(.26,.75,1.04),'argent');box((0,0,1.06),(.3,.8,.06),'anthracite',b=0);box((0,-.2,1.1),(.14,.2,.03),'vert',b=0)
    for a in(0,120,240):poutre((.13,0,.8),(.13+.42*math.cos(R(a))*.9+.05,.0,.8+.42*math.sin(R(a))),.045,.045,m,0)
@module
def guichet(l=1.4,m='corail',ecran=True):
    """comptoir : l'employé se tient derrière (+Y), le client devant"""
    box((0,0,.48),(l,.5,.96),'panneau2');box((0,-.02,.99),(l+.12,.62,.07),'ivoire',b=.02);n=max(2,round(l/.35))
    for i in range(n):box(((i+.5)/n*l-l/2,-.262,.48),(l/n-.05,.03,.8),m if i%2 else 'clair',b=0,detail=0)
    if ecran:box((l*.22,.05,1.2),(.36,.05,.26),'noir',rot=(-12,0,0),b=0);box((l*.22,.0,1.2),(.31,.02,.21),'vitre2',rot=(-12,0,0),b=0);box((l*.22,.07,1.06),(.08,.08,.12),'acier',b=0)
    box((-l*.26,-.05,1.05),(.2,.14,.04),'corail',b=0);anc('employe',(0,.55,0),180);anc('client',(0,-.62,0),0)
@module
def brasero():
    cyl((0,0,0),.34,.28,'beton3',10,.44);cyl((0,0,.24),.36,.06,'noir',10)
    for i in range(3):a=i*2.1;poutre((.26*math.cos(a),.26*math.sin(a),.32),(-.1*math.cos(a),-.1*math.sin(a),.46),.08,.08,'tronc2',0)
    for i,(h,m) in enumerate(((.62,'orange'),(.45,'jaune'),(.5,'corail'))):a=i*2.1+1;emit([(.12*math.cos(a)+.1*math.cos(TAU*k/4),.12*math.sin(a)+.1*math.sin(TAU*k/4),.3) for k in range(4)]+[(.05*math.cos(a),.05*math.sin(a),.3+h)],[(k,(k+1)%4,4) for k in range(4)]+[(3,2,1,0)],m)
@module
def hamac(m='corail',l=2.6):
    for s in(-1,1):poutre((s*l/2,0,0),(s*l/2*1.06,0,1.5),.12,.12,'bois')
    vs=[];n=8
    for i in range(n+1):
        t=i/n;w=.38*math.sin(math.pi*t)**.5+.02
        for k in(-1,0,1):vs.append(((t-.5)*l*1.02,k*w,1.35-.85*math.sin(math.pi*t)**.8+abs(k)*.16*math.sin(math.pi*t)))
    fs=[(i*3+k,i*3+3+k,i*3+4+k,i*3+1+k) for i in range(n) for k in(0,1)];ms=[(m,'ivoire')[(i//2)%2 if i<8 else 0] for i in range(n) for k in(0,1)]
    emit(vs+[v[:2]+(v[2]-.03,) for v in vs],fs+[tuple(j+len(vs) for j in f[::-1]) for f in fs],ms*2,sens=None,detail=0);anc('repos',(0,0,.55),90)
@module
def transat(m='corail'):
    for s in(-.26,.26):box((s,.05,.2),(.06,1.3,.06),'bois',b=0,detail=0);box((s,-.45,.1),(.06,.06,.2),'bois',b=0);box((s,.45,.1),(.06,.06,.2),'bois',b=0)
    box((0,-.18,.27),(.56,.95,.07),m,b=.02);box((0,.48,.48),(.56,.62,.07),m,rot=(48,0,0),b=.02);box((0,.55,.62),(.4,.2,.07),'ivoire',rot=(48,0,0),b=0);anc('repos',(0,-.05,.32),180)
@module
def secours():box((0,0,.32),(.46,.16,.5),'rouge');box((0,-.085,.34),(.28,.012,.09),'ivoire',b=0);box((0,-.085,.34),(.09,.012,.28),'ivoire',b=0)
@module
def tapis(w=2,d=2,m='tapis',m2='tapis2',e=.24):
    """tapis de réception avec couture claire"""
    box((0,0,e/2),(w-.03,d-.03,e),m,b=.05,detail=0);box((0,0,e+.004),(w-.34,d-.34,.012),m2,b=0,detail=0)
def tapis_zone(x0,x1,y0,y1,m='tapis',m2='tapis2',pas=2.0,e=.24):
    nx=max(1,round((x1-x0)/pas));ny=max(1,round((y1-y0)/pas));w=(x1-x0)/nx;d=(y1-y0)/ny
    for i in range(nx):
        for j in range(ny):a,b=(m,m2) if (i+j)%2==0 else (m2,m);tapis(round(w,3),round(d,3),a,b,e,at=(x0+(i+.5)*w,y0+(j+.5)*d,0))
@module
def etagere_livres(l=1.2,h=1.7,seed=0):
    box((0,.14,h/2),(l,.05,h),'bois',b=0);r=random.Random(seed)
    for k in range(4):
        z=.1+k*h/4;box((0,0,z),(l,.32,.05),'clair',b=0,detail=0);x=-l/2+.12
        while x<l/2-.1:w=r.uniform(.1,.2);q=r.uniform(.16,.3);box((x+w/2,-.02,z+.03+q/2),(w-.02,.2,q),r.choice(VOIES),b=0);x+=w+r.uniform(0,.08)
    for s in(-1,1):box((s*l/2,0,h/2),(.06,.34,h),'bois',b=0,detail=0)
@module
def plante(h=1.0):cyl((0,0,0),.17,.3,'corail',9,.22);[tube(crv([(0,0,.3),(.16*math.cos(a),.16*math.sin(a),.3+h*.5),(.38*math.cos(a),.38*math.sin(a),.3+h*(.5+.2*(i%2)))],4),[.02,.05,.07,.05,.008],'feuille' if i%2 else 'feuille2',4,False) for i,a in enumerate([TAU*k/7 for k in range(7)])]
@module
def panneaux_solaires(n=3):
    for i in range(n):box(((i-(n-1)/2)*1.05,0,.3),(1,1.5,.06),'argent',rot=(24,0,0),b=0,detail=0);box(((i-(n-1)/2)*1.05,-.015,.335),(.92,1.4,.02),'nuit',rot=(24,0,0),b=0,detail=0)

# ---------------------------------------------------------------- menuiseries (face avant en y = 0)
@module
def porte(w=1.0,h=2.1,m='corail',cadre='ivoire',vitree=True):
    box((0,.02,h/2),(w+.2,.12,h+.1),cadre,b=.02);box((0,-.03,h/2-.02),(w,.08,h-.06),m,b=.02)
    if vitree:box((0,-.075,h*.62),(w*.66,.02,h*.46),'lueur',b=0);box((0,-.085,h*.62),(.04,.02,h*.46),m,b=0)
    box((w*.36,-.1,h*.45),(.05,.06,.2),'or_',b=0)
@module
def fenetre(w=1,h=1,cadre='ivoire',m='chaud',volet=None):
    box((0,.02,0),(w+.16,.12,h+.16),cadre,b=.02);box((0,-.045,0),(w,.02,h),m,b=0);box((0,-.06,0),(.05,.03,h),cadre,b=0);box((0,-.06,h*.08),(w,.03,.05),cadre,b=0);box((0,-.07,-h/2-.1),(w+.3,.2,.06),cadre,b=0)
    if volet:
        for s in(-1,1):box((s*(w/2+.26),-.03,0),(.34,.06,h+.1),volet,b=0,detail=0)
@module
def baie(w=3,h=2.2,n=3,cadre='anthracite',m='vitre',chaud=False):
    """vitrage de façade, posé sur le sol"""
    box((0,.045,h/2),(w-.02,.08,h-.02),m,b=0,detail=0);p=w/n
    for i in range(n):
        x=-w/2+p*i;f=.18*h;emit([(x+p*.18,-.01,h*.12),(x+p*.40,-.01,h*.12),(x+p*.72,-.01,h*.72),(x+p*.50,-.01,h*.72)],[(0,1,2,3)],'vitre2',sens=(0,-1,0),detail=0)
        if chaud:box((x+p*.5,-.012,h*.875),(p-.12,.03,h*.12),'lueur',b=0)
    for i in range(n+1):box((-w/2+p*i,-.02,h/2),(.08,.12,h),cadre,b=0,detail=0)
    for z in(.05,h*.78,h-.04):box((0,-.02,z),(w,.12,.08),cadre,b=0,detail=0)
def bardage(a,b,z0,z1,m='bois',m2='clair',pas=.3,ep=.05,p2=.25,horiz=False,seed=0):
    """lames en relief sur un mur allant de a à b, extérieur à droite"""
    a,b=V((*a,0)),V((*b,0));d=(b-a).normalized();o=V((d.y,-d.x,0));L=(b-a).length;r=random.Random(seed);E=(z1-z0) if horiz else L;n=max(1,round(E/pas));w=E/n
    for i in range(n):
        g=.02;c=m2 if r.random()<p2 else m
        if horiz:P=[a+V((0,0,z0+i*w+g)),b+V((0,0,z0+i*w+g)),b+V((0,0,z0+(i+1)*w)),a+V((0,0,z0+(i+1)*w))]
        else:P=[a+d*(i*w+g)+V((0,0,z0)),a+d*((i+1)*w-g)+V((0,0,z0)),a+d*((i+1)*w-g)+V((0,0,z1)),a+d*(i*w+g)+V((0,0,z1))]
        emit(P+[p+o*ep for p in P],[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c,sens=None,detail=0)
def murs(x0,x1,y0,y1,z0,z1,fond='sombre',m='bois',m2='clair',style='v',pas=.3,p2=.25,seed=0):
    """volume bâti : façade et côtés habillés, arrière simple"""
    bloc(x0,x1,y0,y1,z0,z1,fond if style!='beton' else 'beton',b=0)
    if style in 'vh' and z1-z0>1.2:      # soubassement, lisse haute et poteaux d'angle : la façade a une base et un couronnement
        bloc(x0-.045,x1+.045,y0-.045,y1+.02,z0,z0+.20,fonce(m) if fonce(m)!=m else fond,b=.015)
        bloc(x0-.035,x1+.035,y0-.035,y1+.02,z1-.13,z1,clair(m) if clair(m)!=m else m2,b=.012)
        if x1-x0>.5:[box((x,y0,(z0+z1)/2),(.15,.15,z1-z0),clair(m) if clair(m)!=m else fond,b=.02,detail=0) for x in(x0,x1)]
    F=((x0,y0),(x1,y0)),((x1,y0),(x1,y1)),((x0,y1),(x0,y0))
    for i,(a,b) in enumerate(F):
        if style in'vh':bardage(a,b,z0+.003,z1-.003,m,m2,pas,p2=p2,horiz=style=='h',seed=seed+i)
        else:
            L=math.dist(a,b);n=max(1,round(L/1.5));k=max(1,round((z1-z0)/1.3))
            for i in range(n):
                for j in range(k):
                    t0,t1=i/n,(i+1)/n;A,B_=V(a).lerp(V(b),t0+.012),V(a).lerp(V(b),t1-.012);h0=z0+(z1-z0)*j/k+.02;h1=z0+(z1-z0)*(j+1)/k-.02;d=(B_-A).normalized();o=V((d.y,-d.x))*.03
                    emit([(*(p+q),h) for q in(V((0,0)),o) for p,h in((A,h0),(B_,h0),(B_,h1),(A,h1))],[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],('beton','beton','beton2')[(i*2+j+seed)%3],sens=None,detail=0)
def soubassement(x0,x1,y0,y1,h=.45,m=('roche','roche','acier','argent'),ep=.14,seed=0,arriere=False):
    r=random.Random(seed);bloc(x0,x1,y0,y1,0,h-.02,'acier',b=0)
    for a,b in(((x0,y0),(x1,y0)),((x1,y0),(x1,y1)),((x0,y1),(x0,y0)))+((((x1,y1),(x0,y1)),) if arriere else ()):
        L=math.dist(a,b);t=0;yaw=math.degrees(math.atan2(b[1]-a[1],b[0]-a[0]));k=max(1,round(h/.26))
        for q in range(k):
            t=0
            while t<L-.05:
                l=min(r.uniform(.4,.72),L-t);u=(t+l/2)/L;box((a[0]+(b[0]-a[0])*u,a[1]+(b[1]-a[1])*u,h*(q+.5)/k),(l-.03,ep,h/k-.02),r.choice(m),rot=(0,0,yaw),b=0,detail=0);t+=l
def terrasse(x0,x1,y0,y1,z=.16,pas=.34,m='clair',m2='bois',bord='sombre',z0=0):
    n=max(1,round((x1-x0)/pas));w=(x1-x0)/n;r=random.Random(int(x0*7+y1*3));bloc(x0+.04,x1-.04,y0+.04,y1-.04,z0,z-.05,bord,b=0)
    # lames coupées à des longueurs différentes, quatre tons, nez clair en façade
    for i in range(n):
        x=x0+(i+.5)*w;c=(y0+y1)/2+r.uniform(-.24,.24)*(y1-y0);t=(m,m2)[i%2] if r.random()<.72 else clair(m)
        for u,v,g in((y0+.20,c-.012,t),(c+.012,y1,r.choice((t,fonce(m2),clair(m),m)))):box((x,(u+v)/2,z-.03),(w-.025,v-u,.06),g,b=0,detail=0)
    box(((x0+x1)/2,y0+.09,z-.028),(x1-x0,.18,.07),clair(m),b=0,detail=0)
    for a,b in(((x0,y0),(x1,y0)),((x1,y0),(x1,y1)),((x0,y0),(x0,y1))):poutre((*a,z-.07),(*b,z-.07),.08,.16,bord,0)
def dalle(P,z=.10,m='gravier',bord='beton2',lignes=None):
    """sol minéral à bordure ; lignes = pas du calepinage"""
    prisme(P,-.05,z,bord,m,b=.03)
    if lignes:
        xs=[p[0] for p in P];ys=[p[1] for p in P];x0,x1,y0,y1=min(xs),max(xs),min(ys),max(ys);r=random.Random(int(x0*10+y0));nx=max(1,round((x1-x0-.3)/lignes));ny=max(1,round((y1-y0-.3)/lignes));w=(x1-x0-.3)/nx;d=(y1-y0-.3)/ny
        C=[V((*p,0)) for p in decale(P,-.12)]
        def dedans(x,y):
            ok=False;j=len(C)-1
            for i in range(len(C)):
                a,b=C[i],C[j]
                if (a.y>y)!=(b.y>y) and x<(b.x-a.x)*(y-a.y)/(b.y-a.y)+a.x:ok=not ok
                j=i
            return ok
        for i in range(nx):
            for j in range(ny):
                g=.025;a,b,c,e=x0+.15+i*w+g,x0+.15+(i+1)*w-g,y0+.15+j*d+g,y0+.15+(j+1)*d-g
                if all(dedans(*p) for p in((a,c),(b,c),(b,e),(a,e))):emit([(a,c,z+.012),(b,c,z+.012),(b,e,z+.012),(a,e,z+.012)],[(0,1,2,3)],r.choice(('gravier2','gravier2','sable','beton')),sens=(0,0,1),detail=0)

# ---------------------------------------------------------------- toitures
def toit_pente(x0,x1,y0,y1,zf,zb,m='anthracite',rive='clair',ep=.16,pas=.75,joint='ardoise'):
    """toit à un pan, de l'avant (zf) vers l'arrière (zb), à joints debout"""
    a=math.atan2(zb-zf,y1-y0);L=math.hypot(zb-zf,y1-y0);c=V(((x0+x1)/2,(y0+y1)/2,(zf+zb)/2));q=(math.degrees(a),0,0);n=V((0,-math.sin(a),math.cos(a)));box(c,(x1-x0,L,ep),rive,rot=q,b=.02);box(c+n*(ep/2+.02),(x1-x0-.08,L-.08,.05),m,rot=q,b=0,detail=0)
    k=max(1,round((x1-x0)/pas));d=V((0,math.cos(a),math.sin(a)));_plaques(V((x0+.04,y0,zf))+n*(ep/2+.045),V((1,0,0)),d,n,x1-x0-.08,L,k,m,q,int(x0*10))
    for i in range(k+1):box(V((x0+.06+(x1-x0-.12)*i/k,c.y,c.z))+n*(ep/2+.07),(.05,L-.06,.07),joint,rot=q,b=0,detail=0)
    e=V(((x0+x1)/2,y0,zf));box(e+V((0,-.03,-.01)),(x1-x0+.06,.09,.20),rive,b=.02);tube([(x0-.04,y0-.10,zf-.10),(x1+.04,y0-.10,zf-.10)],.055,joint,6)
    if x1-x0>2:
        for i in range(max(2,round((x1-x0)/.8))+1):u=x0+.18+(x1-x0-.36)*i/max(2,round((x1-x0)/.8));box((u,y0+.10,zf-.13),(.07,.30,.09),fonce('sombre'),b=0,detail=0)
def _plaques(o,ux,uy,n,w,L,k,m,q,seed):
    """bardeaux clairs et sombres, semés sans régularité entre les joints : une grande pente n'est jamais unie"""
    if clair(m)==m:return
    r=random.Random(seed+k);e=w/k;R_=max(3,round(L/.62));f=L/R_
    for i in range(k):
        for j in range(R_):
            t=r.random()
            if t<.42:box(o+ux*((i+.5)*e)+uy*((j+.5)*f)+n*.012,(e-.09,f-.05,.03) if abs(ux.x)>.5 else (f-.05,e-.09,.03),clair(m) if t<.25 else fonce(m),rot=q,b=0,detail=0)
def toit_vert(x0,x1,y0,y1,z,seed=0,rive='clair',plantes=True,ep=.28):
    """toiture plate végétalisée"""
    e=.16;bloc(x0,x1,y0,y1,z,z+ep-.04,rive,b=.03);h=z+ep+.13;r=random.Random(seed);S=(x1-x0)*(y1-y0)
    for a,b,c,d in((x0,x1,y0,y0+e),(x0,x1,y1-e,y1),(x0,x0+e,y0+e,y1-e),(x1-e,x1,y0+e,y1-e)):bloc(a,b,c,d,z+ep-.06,h,rive,b=.02)
    g=.22 if min(x1-x0,y1-y0)>2.2 else .1;bloc(x0+e,x1-e,y0+e,y1-e,z+ep-.06,z+ep+.01,'gravier2',b=0);k=max(1,round((x1-x0)/1.15));X=[x0+e+g+(x1-x0-2*e-2*g)*i/k for i in range(k+1)]
    for i in range(k):bloc(X[i],X[i+1],y0+e+g,y1-e-g,z+ep-.05,z+ep+.055,'gazon' if i%2 else 'gazon2',b=0)
    if plantes:
        for i in range(int(S/2.6)):herbes(i%4,(None,'citron','rose','ivoire')[i%4],at=(r.uniform(x0+.35,x1-.35),r.uniform(y0+.35,y1-.35),z+ep+.04),s=1.1)
        for i in range(int(S/9)):buisson(.34,i%3,(None,'rose')[i%2],at=(r.uniform(x0+.6,x1-.6),r.uniform(y0+.6,y1-.6),z+ep),s=r.uniform(.7,1.1))
def toit_deux(x0,x1,y0,y1,z0,h,m='anthracite',rive='clair',deb=.45,ep=.16,pas=.75,joint='ardoise'):
    """deux pans, faîtage suivant Y, pignon vers la caméra"""
    cx=(x0+x1)/2;w=(x1-x0)/2+deb;a=math.atan2(h,(x1-x0)/2);L=w/math.cos(a);cy=(y0+y1)/2;D=y1-y0+2*deb
    for s in(-1,1):
        n=V((s*math.sin(a),0,math.cos(a)));c=V((cx+s*w/2,cy,z0+h-math.tan(a)*w/2+ep/2));q=(0,s*math.degrees(a),0);box(c,(L,D,ep),rive,rot=q,b=.02);box(c+n*(ep/2+.02),(L-.06,D-.1,.05),m,rot=q,b=0,detail=0);k=max(1,round(D/pas))
        _plaques(V((cx,cy-D/2+.05,z0+h+ep/2))+n*(ep/2+.045),V((0,1,0)),V((s*math.cos(a),0,-math.sin(a))),n,D-.1,L,k,m,q,int(x0*10)+s)
        for i in range(k+1):box(V((c.x,cy-D/2+.08+(D-.16)*i/k,c.z))+n*(ep/2+.07),(L-.06,.05,.07),joint,rot=q,b=0,detail=0)
        u=V((cx+s*(w+.05),0,z0+h-math.tan(a)*w+ep*.2));tube([(u.x,cy-D/2-.03,u.z),(u.x,cy+D/2+.03,u.z)],.06,rive,6)
        box((cx+s*w/2,cy-D/2-.02,z0+h-math.tan(a)*w/2+ep*.35),(L+.02,.09,ep+.14),rive,rot=q,b=.02)
    box((cx,cy,z0+h+ep*1.35),(.34,D,.12),joint,b=.02);g=max(3,round(D/.55));[box((cx,cy-D/2+D*(i+.5)/g,z0+h+ep*1.35+.03),(.38,D/g*.55,.12),clair(joint),b=.02,detail=0) for i in range(g)];box((cx,cy-D/2-.05,z0+h+ep*1.2),(.30,.12,.30),rive,b=.03);return a
def pignon(x0,x1,y,z0,h,m='bois',m2='clair',pas=.3,ep=.06):
    n=round((x1-x0)/pas);w=(x1-x0)/n;cx=(x0+x1)/2;H=lambda x:h*(1-abs(x-cx)/((x1-x0)/2));r=random.Random(int(x0*9))
    emit([(x0,y+.05,z0),(x1,y+.05,z0),(cx,y+.05,z0+h)],[(0,1,2)],'sombre',sens=(0,-1,0),detail=0)
    for i in range(n):
        a,b=x0+i*w+.012,x0+(i+1)*w-.012;P=[(a,z0),(b,z0),(b,z0+max(0,H(b))),(a,z0+max(0,H(a)))]
        if a<cx<b:P.insert(3,(cx,z0+h))
        emit([(x,y,z) for x,z in P],[tuple(range(len(P)))],m2 if r.random()<.25 else m,sens=(0,-1,0),detail=0)
def verriere(x0,x1,y0,y1,zf,zb,n=4,m='clair',ep=.14):
    """couverture vitrée sur arbalétriers : on voit les grimpeurs dessous"""
    for i in range(n+1):x=x0+(x1-x0)*i/n;poutre((x,y0,zf),(x,y1,zb),ep,ep*1.8,m)
    for t in(0,.5,1):poutre((x0,y0+(y1-y0)*t,zf+(zb-zf)*t),(x1,y0+(y1-y0)*t,zf+(zb-zf)*t),ep*.8,ep,m)
    P=[(x0,y0,zf+.16),(x1,y0,zf+.16),(x1,y1,zb+.16),(x0,y1,zb+.16)];emit(P,[(0,1,2,3)],'verre',sens=(0,0,1),detail=0)
def treillis(a,b,h=.5,m='anthracite',e=.07,n=None):
    a,b=V(a),V(b);n=n or max(2,round((b-a).length/h/1.2));u=V((0,0,h));poutre(a,b,e,e,m,0);poutre(a+u,b+u,e,e,m,0)
    for i in range(n):p=a.lerp(b,i/n);q=a.lerp(b,(i+1)/n);poutre(p+(u if i%2 else V()),q+(V() if i%2 else u),e*.7,e*.7,m,0)
    for t in(0,1):p=a.lerp(b,t);poutre(p,p+u,e,e,m,0)

# ---------------------------------------------------------------- ponts, câbles, équipement de paroi
def pont(a,b,f=.35,w=.9,sorte='planches',main=True,m='clair',cable='anthracite',pas=.34,nom=None,h=.95):
    """passerelle suspendue ; sorte : planches, rondins, singe, metal, filet, verre"""
    a,b=V(a),V(b);d=(b-a);L=d.length;n=max(3,round(L/pas));C=chainette(a,b,f,n);s=V((d.y,-d.x,0)).normalized()
    if sorte=='singe':
        tube(C,.045,cable,5)
    else:
        for k in(-1,1):tube([p+s*k*w*.42 for p in C[::2]+([C[-1]] if n%2 else [])],.03,cable,4)
        r=random.Random(int(L*10))
        for i in range(n):
            p=(C[i]+C[i+1])/2;t=(C[i+1]-C[i]).normalized();y=HAUT.cross(t).normalized();q=Matrix((t,y,t.cross(y))).transposed()
            if sorte=='rondins':
                if i%2==0:tube([p-y*w/2,p+y*w/2],.10,m,6)
            elif sorte=='metal':box(p,(L/n*.94,w,.06),'argent' if i%2 else 'acier',rot=q,b=0,detail=0)
            elif sorte=='verre':box(p,(L/n*.98,w,.05),'vitre2' if i%2 else 'vitre',rot=q,b=0,detail=0)     # du verre dans la palette : la matière de l'eau s'animerait
            else:box(p,(L/n*.80,w,.06),m if r.random()<.7 else 'bois',rot=q,b=0,detail=0)
    if main:
        for k in(-1,1):
            H=[p+s*k*w*.5+V((0,0,h)) for p in chainette(a,b,f*.8,max(4,n//2))];tube(H,.032,'corail' if sorte in('metal','verre') else 'corde',4);j=2 if sorte!='singe' else 3
            for i in range(0,n+1,j):
                p=C[i]+s*k*(w*.42 if sorte!='singe' else 0);e=C[i]+s*k*w*.5;t=i/n;top=a.lerp(b,t)-V((0,0,4*f*.8*t*(1-t)))+s*k*w*.5+V((0,0,h));tube([p,top],.018,cable if sorte in('metal','verre') else 'corde',3,False)
    if nom:chemin(nom,'equilibre' if sorte in('singe','rondins') else 'pont',_centres(C,a,b,n,sorte))
    return C
def _centres(C,a,b,n,sorte):
    """tracé d'un pont : un pas au centre des lames, les pieds sur leur dessus, et les deux seuils"""
    if sorte=='singe':return [p+V((0,0,.045)) for p in C[::max(1,n//8)]]+[C[-1]+V((0,0,.045))]
    e={'rondins':.10,'verre':.025}.get(sorte,.03);m=max(2,min(n-1,round(n/max(1,n//8))));I=[]
    for j in range(1,m):
        i=round(j*n/m-.5);i+=sorte=='rondins' and i%2
        if i<n and i not in I:I.append(i)
    return [a+V((0,0,.03))]+[(C[i]+C[i+1])/2+V((0,0,e)) for i in I]+[b+V((0,0,.03))]
SANGLE=1.75     # du câble aux pieds du visiteur suspendu : même valeur dans le jeu
def sur(C,d):
    """point à la distance d le long d'une ligne ; d négatif : depuis la fin"""
    if d<0:C=C[::-1];d=-d
    for a,b in zip(C,C[1:]):
        l=(b-a).length
        if d<=l:return a.lerp(b,d/l)
        d-=l
    return C[-1].copy()
def tyro(a,b,f=.4,nom=None,double=False,m='acier',fin=.6):
    """câble de tyrolienne de a (haut) vers b (bas). Une seule courbe pour le câble, les butées et le visiteur ; il s'arrête à fin mètres de l'ancrage"""
    a,b=V(a),V(b);s=V((b.y-a.y,a.x-b.x,0)).normalized();C=chainette(a,b,f,12)
    for k in((-.35,.35) if double else (0,)):tube([p+s*k for p in C],.03,m,4)
    if nom:e=sur(C,-fin);chemin(nom,'tyrolienne',[p-V((0,0,SANGLE)) for p in [q for q in C if (q-b).length>fin+.05]+[e]])
    return C
def barreaux(S,L,m='corail',w=.42,pas=.34,d=(0,1,0),nom=None):
    """échelons de via ferrata scellés dans la paroi, le long d'une ligne (x,z)"""
    T=[];n=0
    for (x0,z0),(x1,z1) in zip(L,L[1:]):
        k=max(1,round(math.hypot(x1-x0,z1-z0)/pas))
        for i in range(k+(1 if (x1,z1)==tuple(L[-1]) else 0)):
            t=i/k;h=S.face(x0+(x1-x0)*t,z0+(z1-z0)*t,d)
            if not h:continue
            p,nn=h;o=(V(d)*-1+V((0,0,.12))).normalized();s=HAUT.cross(o).normalized();tube([p+s*w/2-o*.05,p+s*w/2+o*.16,p-s*w/2+o*.16,p-s*w/2-o*.05],.032,m,4,False);[tube([p+s*e*w/2-o*.22,p+s*e*w/2-o*.04],.032,m,4,False) for e in(1,-1)]     # échelon lu par le jeu : garder 4 points et 21 cm de patte
            if n%2==0:q=p+o*.36;T.append(V((q.x,q.y,q.z-.1)))
            n+=1
    if nom:chemin(nom,'via',T,cap=round(math.degrees(math.atan2(d[0],d[1]))))
    return T
def ligne_vie(S,L,d=(0,1,0),m='argent',dz=1.15):
    """câble d'assurage et ses broches, au-dessus du parcours"""
    P=[]
    for x,z in L:
        h=S.face(x,z+dz,d)
        if h:p=h[0]-V(d)*.13;P.append(p);tube([h[0]+V(d)*.05,p],.04,'or_',4,False)
    for a,b in zip(P,P[1:]):tube(chainette(a,b,.06,3),.022,m,3)
    return P
def vire(S,L,w=.5,m='clair',d=(0,1,0),nom=None):
    """marches ancrées dans la paroi, le long d'une ligne (x,z)"""
    T=[]
    for (x0,z0),(x1,z1) in zip(L,L[1:]):
        k=max(1,round(math.hypot(x1-x0,z1-z0)/.4))
        for i in range(k):
            t=(i+.5)/k;h=S.face(x0+(x1-x0)*t,z0+(z1-z0)*t,d)
            if h:p=h[0]-V(d)*(w/2-.08);yaw=math.degrees(math.atan2(d[0],d[1]));box(p,(.34,w,.07),m if i%3 else 'bois',rot=(0,0,-yaw),b=0,detail=0);T.append(p-V(d)*max(0,min(.12,w/2-.2))+V((0,0,.05)))
    if nom:chemin(nom,'vire',T)
    return T
def caillebotis(S,L,w=.9,nom=None,m='clair',rail=True,mode='marche'):
    """cheminement de planches qui épouse le dessus d'un relief, avec main courante des deux côtés"""
    T=[];K=[]
    for a,b in zip(L,L[1:]):
        a,b=V((a[0],a[1],0)),V((b[0],b[1],0));d=b-a;n=max(2,round(d.length/.36));u=d.normalized();s=V((u.y,-u.x,0))
        for i in range(n+(1 if (b.x,b.y)==tuple(V((L[-1][0],L[-1][1],0)))[:2] else 0)):
            p=a+d*(i/n);Z=[S.sol(p.x+s.x*k*w*.45+u.x*e,p.y+s.y*k*w*.45+u.y*e) for k in(-1,0,1) for e in(-.15,.15)];Z=[z for z in Z if z is not None]
            if Z:T.append(V((p.x,p.y,max(Z)+.07)));K.append((u,s))
    for k in range(2):
        for i in range(1,len(T)-1):T[i].z=max(T[i].z,(T[i-1].z+T[i+1].z)/2)
    for i,(p,(u,s)) in enumerate(zip(T,K)):box(p-V((0,0,.09)),(.31,w,.18),m if i%3 else 'bois',rot=Matrix((u,-s,HAUT)).transposed(),b=0,detail=0)
    if rail:
        J=list(range(0,len(T),3));J=J+([len(T)-1] if J[-1]!=len(T)-1 else [])
        for k in(-1,1):
            Q=[T[i]+K[i][1]*k*w*.5 for i in J];[box(q+V((0,0,.42)),(.07,.07,1.0),'bois',b=0,detail=0) for q in Q]
            for z in(.5,.9):tube([q+V((0,0,z)) for q in Q],.028,'corde',4,False)
    if nom:chemin(nom,mode,T[::2]+([T[-1]] if len(T)%2==0 else []))
    return T
def couronne(cx,cy,R1,R2,z,ep=.16,m=('clair','bois'),bord='clair',sous='anthracite',k=24):
    """plancher en anneau, vide au centre"""
    C1=cercle(cx,cy,R1,k);C2=cercle(cx,cy,R2,k);vs=[(*p,zz) for zz in(z,z-ep) for C in(C1,C2) for p in C];F=[];M=[]
    for i in range(k):
        j=(i+1)%k;F+=[(i,j,k+j,k+i),(2*k+i,2*k+j,j,i),(2*k+i,3*k+i,3*k+j,2*k+j),(k+i,k+j,3*k+j,3*k+i)];M+=[m[i%2],bord,sous,bord]
    emit(vs,F,M,sens=None,detail=0)
def filet(a,b,c,d,nu=8,nv=5,creux=.3,m='corde',r=.018,bord='corail'):
    """filet tendu entre quatre points"""
    a,b,c,d=map(V,(a,b,c,d));f=lambda u,v:a.lerp(b,u).lerp(d.lerp(c,u),v)-V((0,0,creux*16*u*(1-u)*v*(1-v)))
    for i in range(1,nu):tube([f(i/nu,j/4) for j in range(5)],r,m,3,False)
    for j in range(1,nv):tube([f(i/5,j/nv) for i in range(6)],r,m,3,False)
    tube([a,b,c,d],r*2.4,bord,4,True,True);return f
def plateforme(x,y,z,r=.95,n=8,m='clair',rail=True,trous=(),tronc=.3,nom=None,garde_m='corde'):
    """plancher autour d'un tronc ; trous = caps laissés ouverts pour les ponts"""
    P=cercle(x,y,r,n,TAU/n/2);prisme(P,z-.10,z,'bois',m)
    for i in range(n):a,b=V((*P[i],z)),V((*P[(i+1)%n],z));emit([a+V((0,0,.008)),V((x,y,z+.008)),V((x,y,z+.008)),a.lerp(b,.06)+V((0,0,.008))],[(0,1,3)],'sombre',sens=(0,0,1),detail=0)
    for i in range(4):a=TAU*i/4+.4;poutre((x+tronc*.8*math.cos(a),y+tronc*.8*math.sin(a),z-.85),(x+r*.82*math.cos(a),y+r*.82*math.sin(a),z-.1),.09,.09,'bois',0)
    tube([(x+(tronc-.02)*math.cos(TAU*i/9),y+(tronc-.02)*math.sin(TAU*i/9),z+1.25) for i in range(9)],.06,'corail',4,True,True)
    if rail:
        for i in range(n):
            a,b=V((*P[i],z)),V((*P[(i+1)%n],z));m_=(a+b)/2;cap=math.degrees(math.atan2(m_.x-x,m_.y-y))
            if any(abs((cap-t+180)%360-180)<360/n*.75 for t in trous):continue
            for q in(a,b):box(q+V((0,0,.45)),(.07,.07,.9),'bois',b=0,detail=0)
            for h in(.45,.88):tube([a+V((0,0,h)),b+V((0,0,h))],.028,garde_m,4)
    if nom:anc('plateforme',(x,y-r*.6,z),180,nom=nom)
@module
def grand_tronc(h=8,r=.32,seed=0,mats=PIN,feuillage=True,cime=1.0):
    """grand pin d'accrobranche : fût dégagé, houppier haut et étroit pour laisser voir les plateformes"""
    q=random.Random(seed);tube(crv([(0,0,-.05),(.05,.02,h*.35),(-.04,.0,h*.7),(0,0,h)],6),[r*1.18,r,r*.9,r*.8,r*.7,r*.55,r*.35],'tronc',9)
    for i in range(5):a=TAU*i/5+q.random();poutre((r*.7*math.cos(a),r*.7*math.sin(a),.32),(r*2.1*math.cos(a),r*2.1*math.sin(a),-.04),.2,.22,'tronc2')
    for i in range(3):a=q.random()*6;z=h*(.45+.13*i);tube([(0,0,z),(r*2.2*math.cos(a),r*2.2*math.sin(a),z+.2)],[.06,.03],'tronc2',5)
    if feuillage:
        for i in range(4):
            z=h*(.76+.105*i);k=(1.50-.33*i)*cime;_houppe(z,k,h*.17,12,q.random()*6,mats[min(len(mats)-1,(i+1)//2)],mats[min(len(mats)-1,(i+2)//2)],.10)

def pont_special(a,b,sorte,nom=None,w=.95,ext=0):
    """obstacles d'accrobranche : demi-tonneaux, tunnel de filet, anneaux, étriers ; ext = longueur d'amarrage au-delà des bouts"""
    a,b=V(a),V(b);d=b-a;L=d.length;u=d.normalized();s=V((u.y,-u.x,0)).normalized();n=max(3,round(L/.62));A=a-V((u.x,u.y,0))*ext;B=b+V((u.x,u.y,0))*ext
    if sorte=='tonneau':
        # demi-tonneaux ouverts : on voit le visiteur, rien ne traverse sa tête
        for i in range(n):
            p=a.lerp(b,(i+.5)/n)+V((0,0,.80));m='clair' if i%2 else 'bois';k=9;e=u*(L/n*.44);Q=[]
            for z,r in((-1,.84),(1,.84),(1,.75),(-1,.75)):Q+=[p+e*z+(s*math.cos(R(-192+204*j/k))+HAUT*math.sin(R(-192+204*j/k)))*r for j in range(k+1)]
            q=k+1;emit(Q,[(r*q+j,r*q+j+1,((r+1)%4)*q+j+1,((r+1)%4)*q+j) for r in range(4) for j in range(k)]+[(0,q,2*q,3*q),(3*q+k,2*q+k,q+k,k)],m,sens=None,detail=0)
            for z in(-.62,.62):tube([p+e*z+(s*math.cos(R(-192+204*j/7))+HAUT*math.sin(R(-192+204*j/7)))*.85 for j in range(8)],.022,'anthracite',3,False)
            for t in(-1,1):tube([p+s*t*.80+V((0,0,.08)),p+s*t*.80+V((0,0,.62))],.02,'corde',3,False)
        for t in(-1,1):tube([A+s*t*.30+V((0,0,1.40)) if ext else a+s*t*.8+V((0,0,1.40)),a+s*t*.8+V((0,0,1.40)),b+s*t*.8+V((0,0,1.40)),B+s*t*.30+V((0,0,1.40)) if ext else b+s*t*.8+V((0,0,1.40))],.03,'anthracite',4,False)
    elif sorte=='filet':
        k=11;f=lambda t:a.lerp(b,t)+V((0,0,.84-.5*t*(1-t)))
        for i in range(n+1):p=f(i/n);tube([p+(s*math.cos(TAU*j/k)+HAUT*math.sin(TAU*j/k))*.90 for j in range(k)],.03,'corail' if i%3==0 else 'corde',4,False,True)
        for j in range(k):
            if j not in(2,3,4):tube([f(t)+(s*math.cos(TAU*j/k)+HAUT*math.sin(TAU*j/k))*.90 for t in(0,.25,.5,.75,1)],.022,'corde',3)
        for i in range(n):t=(i+.5)/n;p=f(t)-V((0,0,.84));y=Matrix((u,-s,HAUT)).transposed();box(p,(L/n*.9,.62,.05),'clair',rot=y,b=0,detail=0)
        for t in(-1,1):tube([A+s*t*.2+V((0,0,1.75)) if ext else a+s*t*.4+V((0,0,1.66)),a+s*t*.4+V((0,0,1.66))]+[f(q)+s*t*.40+V((0,0,.81)) for q in(.25,.5,.75)]+[b+s*t*.4+V((0,0,1.66)),B+s*t*.2+V((0,0,1.75)) if ext else b+s*t*.4+V((0,0,1.66))],.03,'anthracite',4,False)
    else:
        c=([A+V((0,0,2.0))] if ext else [])+chainette(a+V((0,0,2.0)),b+V((0,0,2.0)),.15,10)+([B+V((0,0,2.0))] if ext else []);tube(c,.04,'anthracite',4)
        for i in range(n):
            t=(i+.5)/n;q=a.lerp(b,t);h=q+V((0,0,2.0-.6*t*(1-t)))
            if sorte=='anneaux':tube([h,q+V((0,0,1.55))],.016,'corde',3);tube([q+V((0,0,1.4))+(u*math.cos(TAU*j/8)+HAUT*math.sin(TAU*j/8))*.16 for j in range(8)],.034,VOIES[i%6],4,True,True)
            else:
                for g in(-.16,.16):tube([h+u*g*.4,q+u*g+V((0,0,.02))],.016,'corde',3)
                box(q,(.42,.34,.07),VOIES[i%6],rot=Matrix((u,-s,HAUT)).transposed(),b=0,detail=0)
    if nom:chemin(nom,{'tonneau':'pont','filet':'pont','anneaux':'suspendu','etriers':'equilibre'}[sorte],[a.lerp(b,t)+V((0,0,.05-(.5*t*(1-t) if sorte=='filet' else 0))) for t in ([0]+[(i+.5)/n for i in range(n)]+[1] if sorte=='etriers' else [i/6 for i in range(7)])])
def tunnel_toile(a,b,r=.95,C=('jaune','ivoire'),nom=None,mode='marche',sol='clair'):
    """tunnel à arceaux : plancher, cerceaux et toile une travée sur deux"""
    a,b=V(a),V(b);d=b-a;L=d.length;u=d.normalized();s=V((u.y,-u.x,0)).normalized();n=max(3,round(L/.5));k=10;ar=lambda p,q:[p+s*q*math.cos(math.pi*j/k)*(1.0)+V((0,0,.12+(q*1.95-.12)*math.sin(math.pi*j/k)**.72)) for j in range(k+1)]
    for i in range(n+1):tube(ar(a.lerp(b,i/n),r),.045,'anthracite' if i%2 else C[0],5,False)
    for i in range(0,n,2):
        P,Q=ar(a.lerp(b,i/n),r),ar(a.lerp(b,(i+1)/n),r);P2,Q2=ar(a.lerp(b,i/n),r-.03),ar(a.lerp(b,(i+1)/n),r-.03);q=k+1;emit(P+Q+P2+Q2,[(j,j+1,q+j+1,q+j) for j in range(k)]+[(3*q+j,3*q+j+1,2*q+j+1,2*q+j) for j in range(k)],[C[(i//2)%2]]*(2*k),sens=None,detail=0)
    y=Matrix((u,-s,HAUT)).transposed();m=max(3,round(L/.3))
    for i in range(m):box(a.lerp(b,(i+.5)/m)-V((0,0,.03)),(L/m*.9,r*1.7,.06),sol if i%3 else 'bois',rot=y,b=0,detail=0)
    for t in(-1,1):poutre(a+s*t*r*.92+V((0,0,.02)),b+s*t*r*.92+V((0,0,.02)),.08,.1,'bois',0)
    if nom:chemin(nom,mode,[a.lerp(b,i/4)+V((0,0,.02)) for i in range(5)])
def echelle_corde(p,h,yaw=0,m='clair'):
    q=Matrix.Rotation(R(yaw),3,'Z');p=V(p)
    for s in(-1,1):tube([p+q@V((s*.24,0,0)),p+q@V((s*.24,0,h))],.024,'corde',4)
    for i in range(int(h/.34)):a=p+V((0,0,.25+i*.34));tube([a+q@V((-.27,0,0)),a+q@V((.27,0,0))],.032,m,5)
def poste(x,y,t,n=1,m='corail',yaw=0,rat='baudriers',w=3.4,mt='nuit'):
    """petit poste d'accueil d'une activité, du simple auvent au pavillon vitré"""
    d=2.6;T={'corail':('corail2','corail'),'turquoise':('turquoise','teal'),'jaune':('jaune','or_'),'vert':('mousse','feuille2'),'anthracite':('anthracite','ardoise')}[m]
    _poste(t,min(n,5),m,rat,w,mt,T,at=(x,y,0),yaw=yaw)
@module
def _poste(t,n,m,rat,w,mt,T):
    d=2.6;z=.16
    if n<=2:
        terrasse(-w/2,w/2,-.9,d-.6,z);[box((s*(w/2-.2),yy,1.25),(.13,.13,2.3),'bois',b=0,detail=0) for s in(-1,1) for yy in(-.6,d-.9)];toit_pente(-w/2-.25,w/2+.25,-1.15,d-.4,2.75,2.35,T[0],'clair',joint=T[1]);murs(-w/2+.15,w/2-.15,d-.95,d-.75,z,2.3) if n==2 else barriere(w-.4,at=(0,d-.85,z))
    elif n<=4:
        bloc(-w/2-.2,w/2+.2,-1.0,d,0,z,'beton2');murs(-w/2,w/2,.75,d,z,2.75,m='bois' if n==3 else 'panneau2',m2='clair');toit_pente(-w/2-.35,w/2+.35,-1.1,d+.25,3.35,2.75,T[0],'clair',joint=T[1]);[box((s*w/2,-.85,1.65),(.13,.13,3.0),'clair',b=0,detail=0) for s in(-1,1)];baie(w*.5,2,2,chaud=True,at=(-w*.2,.68,z));porte(.9,2,m,at=(w*.3,.68,z))
    else:
        bloc(-w/2-.3,w/2+.3,-1.1,d,0,z,'beton2');murs(-w/2,w/2,.75,d,z,3.0,m='panneau2',m2='panneau');toit_vert(-w/2-.3,w/2+.3,.3,d+.2,3.0,7);verriere(-w/2-.3,w/2+.3,-1.15,.5,2.85,3.1,4,ep=.1);[box((s*(w/2+.15),-1.0,1.5),(.13,.13,2.8),'clair',b=0,detail=0) for s in(-1,1)];baie(w*.55,2.1,3,chaud=True,at=(-w*.18,.68,z));porte(.9,2.1,m,at=(w*.33,.68,z));embleme(.4,bord='or_',at=(0,.25,3.75))
    guichet(1.4,m,n>1,at=(-w*.16,-.1,z));enseigne(t,min(w,.34*len(t)+.7),.44,mt,lum=n>3,at=(0,-1.2,2.72 if n<=2 else 3.2 if n<5 else 2.72))
    if n>1:ratelier(rat,1.5,at=(w/2+.95,.1,0),s=.9)
    if n>3:casier(3,3,n,at=(-w/2-1.0,.3,0))
