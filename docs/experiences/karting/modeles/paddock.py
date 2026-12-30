"""Pavillons de piste. Les tribunes ouvrent sur une place sans obstacles."""
from gabarits import s, gabarit, place, employe, box, bloc, cyl, tube


def auvent(w, y, d, h, m, n):
    # Toit sandwich à nervures, sur deux porteurs en fond de stand
    for side in (-1, 1):
        x=side*(w/2-.23)
        box((x,y+.39*d,h/2),(.26,.26,h),'nuit',b=.05)
    box((0,y,h+.12),(w,d,.24),m,b=.08)
    box((0,y,h+.31),(w-.12,d-.14,.14),'ivoire')
    for j in range(2*n+1):
        x=(j-n)*(w-.38)/(2*n)
        box((x,y,h+.41),(.10,d-.32,.06),'argent')
    for j in range(2*n+1):
        step=(w-.08)/(2*n+1)
        box(((j-n)*step,y-d/2-.045,h-.03),(step,.09,.28),
            'ivoire' if j%2 else m,b=0,detail=0)


@gabarit('kiosque','boutique','cabines')
def boxes(n):
    k=s.k
    w=s.l*(.55+.085*n)
    wc=s.i['role']=='toilet'
    h=(1.97 if wc else 2.03)+.30*(n-1)
    m={'snack':'corail','soda':'turquoise','sanitaires':'teal','boutique':'citron'}[s.i['id']]
    auvent(w,.85,3.55,h,m,n)
    bloc(-w/2+.38,w/2-.38,1.80,2.27,0,h,m,b=.09)
    step=(w-.64)/k
    for j in range(k):
        x=(j-(k-1)/2)*step
        if wc:
            box((x,1.76,.94),(step-.15,.08,1.88),'ivoire')
            box((x,1.71,1.52),(.20,.025,.21),'turquoise')
            box((x-.5*step,.94,.9),(.075,1.68,1.8),'nuit')
            q=(x,1.04,0)
            place(q,[(x,-.64,0),q],[(x,-.64,0)],mode='cabine',cap=180)
        else:
            box((x,.25,.47),(step-.05,.60,.94),m)
            box((x,.25,1.00),(step-.02,.71,.12),'nuit')
            box((x,.25,1.19),(.30,.22,.26),'citron')
            box((x,1.77,1.22),(step-.26,.10,1.12),'vitre')
            q=(x,-.64,0)
            place(q,[q],[(x+.18,-1.23,0)],mode='guichet')
            employe(x,1.05)
    z=h+.44
    if wc:
        box((w/2-step*.5,.94,.9),(.075,1.68,1.8),'nuit')
        box((0,.85,z+.05),(2.54,2.17,.10),'teal',b=.08)
        for side in (-1,1):
            x=.54*side
            cyl((x,1.47,z+.10),.19,.08,'ivoire',12)
            box((x,.91,z+.14),(.48,.60,.08),'ivoire')
            for offset in (-.15,.15):
                box((x+offset,.35,z+.14),(.15,.26,.08),'ivoire')
            box((x,.545,z+.14),(.75 if side>0 else .48,.13,.08),'ivoire')
        box((0,.85,z+.14),(.10,1.8,.08),'ivoire')
    elif s.i['id']=='snack':
        for r,t,c in ((.82,.15,'ocre'),(.85,.12,'bois'),(.87,.08,'menthe'),(.78,.20,'ocre')):
            cyl((0,.85,z),r,t,c,18)
            z+=t
    elif s.i['id']=='soda':
        cyl((0,.85,z),.46,.57,'turquoise',12,r2=.60)
        cyl((0,.85,z+.57),.63,.085,'citron',16)
        tube([(0,.85,z+.655),(.15,.80,z+.85)],.05,'corail')
    else:
        for j in range(8):
            for r in range(3):
                box(((j-3.5)*.44,.85+(r-1)*.44,z+.045),(.44,.44,.09),
                    'ivoire' if (j+r)%2 else 'noir',b=0)


@gabarit('repos')
def buvette(n):
    # Comptoir debout face à la piste, allées libres des deux côtés
    h=1.84+.31*(n-1)
    w=4.8+.95*n
    # Les fanions latéraux laissent voir les places et les verres.
    for side in (-1,1):
        x=side*(w/2-.23)
        cyl((x,2.52,0),.092,h+.32,'nuit',10)
        box((x-side*.65,2.52,h-.06),(1.13,.14,.64),'citron',b=.06)
        box((x-side*.65,2.52,h-.47),(1.13,.14,.18),'turquoise',b=.04)
        cyl((x,2.52,h+.32),.125,.10,'corail',10)
    # Toile du fond, découpe courte au-dessus des places.
    box((0,2.52,h-.75),(w-.53,.28,.16),'nuit',b=.06)
    span=(w-.60)/(n*2+1)
    for j in range(-n,n+1):
        box((j*span,2.71,h-.605),(span,1.09,.13),
            'turquoise' if (j+n)%2 else 'citron',b=.04)
    box((0,1.69,.94),(w-.92,.60,.08),'citron')
    for side in (-1,1):
        x=side*(w/2-.8)
        box((x,1.69,.45),(.51,.43,.90),'bois')
    box((0,1.69,1.06),(w-.88,.65,.16),'clair')
    for j in range(s.k):
        x=(j-(s.k-1)/2)*.667
        cyl((x,1.54,1.14),.09,.24,'corail' if j%2 else 'turquoise',8)
        place((x,1,0),[(x,.18,0)],[(x,.18,0)],mode='repos')


@gabarit('spectacle')
def podium(n):
    h=2.40+n*.66
    w=7+n*2.08
    auvent(w,3.8,5.92,h,'corail',n)
    bloc(-w/2+.44,w/2-.44,5.17,6.12,0,h,'nuit')
    for j in range(3):
        x=(j-1)*1.84
        z=(.80,1.16,.60)[j]
        box((x,3.85,z/2),(1.82,1.45,z),'turquoise')
        box((x,3.85,z+.07),(1.84,1.48,.14),'ivoire')
        employe(x,3.85,z+.14)
        cyl((x,3.85,h+.44),.15,.42,'argent')
        cyl((x,3.85,h+.86),.24,.66,('argent','or_','ocre')[j],16,r2=.60)
    for side in (-1,1):
        for j in range(n):
            x=side*(3.52+1.01*j)
            box((x,4.87,h*.5),(.74,.52,h),'turquoise' if j%2 else 'citron')
            for z in (.85,1.80):
                tube([(x,4.6,z),(x,4.48,z)],.28,'noir',12)
    for j in range(s.k):
        row,col=divmod(j,10)
        x=(col-4.5)*1.21
        y=1-row*2.0
        q=(x,y,0)
        aisle=[(-6.48,-5.7,0),(-6.48,y-.85,0),(x,y-.85,0)]
        out=[(x,y-.85,0),(6.48,y-.85,0),(6.48,-5.7,0)]
        place(q,aisle+[q],out,pose='joie',mode='regard')
