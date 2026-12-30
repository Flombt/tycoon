"""Pavillons de Belle-Rive. Cotes en mètres, accès au sud et services de plain-pied."""
from gabarits import box, boule, cyl, employe, gabarit, place, s, tube


def bouquet(x, y, z, t, couleur):
    """Feuilles et inflorescences dans un bac d'argile."""
    cyl((x, y, z), .23*t, .46*t, 'ocre2', 9, .34*t)
    cyl((x, y, z+.39*t), .36*t, .10*t, 'panneau2', 9)
    for i, a in enumerate((-58, -22, 18, 54)):
        u = x + (i-1.5)*.136*t
        boule((u, y, z+(.59+.09*(i%2))*t), .16*t,
              ('pin2','feuille3')[i%2], 7, 4, (1,1.3,1.98), rot=(0,a,0))
        boule((u, y-.10*t, z+(.76+.135*(i%2))*t), .105*t, couleur, 7, 4)


def lanterne(x, y, h):
    cyl((x,y,h-.32), .037, .33, 'teal', 6)
    boule((x,y,h-.37), .146, 'chaud', 8, 5, (1,1,1.23))
    cyl((x,y,h-.26), .168, .083, 'or_', 8, .066)


def vitrine(x, y, graines):
    """Le présentoir fait face au client. Laisser le milieu libre pour la vente."""
    for j in range(3):
        a = x + (j-1)*.3
        if graines:
            box((a,y-.08,1.19),(.23,.115,.39),'panneau3',rot=(-12,0,0))
            boule((a,y-.153,1.19),.084,('pin2','corail','feuille')[j],
                  7,4,(1,.28,1.18),rot=(-12,0,0))
        else:
            cyl((a,y-.10,1.013), .12, .12, 'argent', 9, .14)
            boule((a,y-.10,1.14),.138,('rose','menthe','citron')[j],8,5)


@gabarit('kiosque', 'boutique')
def commerce(n):
    graines = s.i['role'] == 'shop'
    tonalite, toit = ('teal','pin2') if graines else ('framboise','corail')
    y = s.F + 2.45
    w = (2.78, 3.66, 4.65, 5.94, 7.24)[n-1] + .48*graines
    d = (1.8, 2.29, 2.65, 3.04, 3.4)[n-1] + .46*graines
    h = 2.12 + .265*(n-1)
    avant, fond = y-.62, y+d-.62
    # Une travée par caisse. L'accès oblique reste devant le débord de tablette.
    for i in range(s.k):
        x = (i-(s.k-1)*.5)*1.51
        place((x,y-.85,0), [(x-.15,y-1.38,0)], [(x+.23,y-1.36,0)],
              cap=0,mode='guichet')
        employe(x,y+.64)
        vitrine(x, y, graines)
    bas = .26 if n == 1 else 0
    box((0,y,(.98+bas)/2),(w-.7,.58,.98-bas),tonalite)
    box((0,y-.025,.989),(w-.56,.72,.105),'creme')
    box((0,y-.292,.66),(w-.83,.036,.13),'jaune')
    # La desserte sur roues devient une échoppe puis une galerie.
    for side in (-1,1):
        a = side*(w/2-.25)
        if n == 1:
            xa = a*.78
            tube([(xa,y-.372,.31),(xa,y+.34,.31)],.31,'sombre',12)
            tube([(xa,y-.408,.31),(xa,y-.368,.31)],.185,'jaune',10)
        cyl((a,y,0),.086,h+.026,'panneau2',8)
        if n > 1:
            cyl((a,fond-.19,0),.088,h+.04,'bois',8)
            box((a,(fond+y)/2,.422),(.14,fond-y-.1,.84),'clair')
            bouquet(a+side*.151,y+.38,0,.85,'rose' if graines else 'citron')
        if n >= 3:
            lanterne(a*.83,avant+.12,h)
    if n > 1:
        box((0,fond-.2,h*.492),(w-.57,.16,h*.984),tonalite)
        for k in range(n):
            x = (k-(n-1)*.5)*(w-.68)/n
            box((x,fond-.286,h*.63),((w-.94)/n-.08,.09,h*.42),'vitre2')
            box((x,fond-.34,h*.63),(.06,.046,h*.45),'creme')
    box((0,avant+d/2,h),(w,d,.196),toit)
    # La toile et ses festons sont composés de pièces fermées.
    nb = 2*n+5
    pas = w/nb
    for j in range(nb):
        a = (j-(nb-1)/2)*pas
        m = 'creme' if j%2 else tonalite
        box((a,avant+.122,h+.002),(pas-.008,.75,.115),m,rot=(20,0,0),b=.012)
        boule((a,avant-.21,h-.117),.497*pas,m,8,4,(1,.28,.7))
    if n >= 3:
        box((0,avant+d*.62,h+.178),(w-.53,d*.58,.257),'teal' if graines else 'corail2')
        if n >= 4:
            for side in (-1,1):
                bouquet(side*w*.327,avant+d*.59,h+.288,1.02,'corail' if graines else 'rose')
    # Épi de faîtage en forme de pousse ou de cornet.
    yc = y+.45
    z = h + (.27 if n >= 3 else .07)
    if graines:
        cyl((0,yc,z),.33,.46,'ocre',10,.47)
        cyl((0,yc,z+.38),.49,.104,'panneau3',10)
        cyl((0,yc,z+.46),.055,.83,'pin',7)
        for sign in (-1,1):
            boule((sign*.306,yc,z+.95+sign*.136),.25,'feuille3' if sign==1 else 'feuille',
                  9,5,(2,.64,1),rot=(0,-sign*32,0))
    else:
        cyl((0,yc,z),.127,.70,'panneau2',12,.415)
        cyl((0,yc,z+.59),.414,.082,'panneau3',12)
        boule((0,yc,z+.85),.445,'rose',12,7)
        boule((.09,yc,z+1.196),.137,'framboise',8,5)
    if n == 5:
        for sign in (-1,1):
            tube([(sign*(w/2-.12),fond-.12,h+.04),
                  (sign*(w/2-.12),fond-.12,h+.85)],.047,'bois',7)
            boule((sign*(w/2-.12),fond-.12,h+.84),.15,'or_',8,4)


def loge(x,y,h,sign,indice):
    """Une loge à baie libre. En aile, son ouverture regarde vers la cour."""
    def piece(a,b,z,u,v,t,m):
        pos = (x+a,y+b,z) if not sign else (x+sign*b,y-sign*a,z)
        box(pos,(u,v,t) if not sign else (v,u,t),m,b=.015)
    for cote in (-1,1):
        piece(.521*cote,-.034,h/2,.083,1.145,h,'panneau2')
    piece(0,.561,h/2,.951,.12,h,'teal')
    piece(-.418,-.613,h*.46,.181,.074,h*.897,'menthe')
    piece(0,-.606,h-.115,1.118,.127,.225,'teal')
    piece(0,-.681,h-.114,.31,.033,.128,'creme')
    piece(0,0,h+.033,1.166,1.413,.134,'pin2' if indice%2 else 'teal')
    piece(0,.207,h+.14,.782,.588,.116,'feuille')
    boule((x,y,h+.206),.274,'feuille3',7,4,(1,.82,.59))


@gabarit('cabines')
def pavillon(n):
    fond = min(6,s.k)
    h = 2.15+.28*(n-1)
    y = 2.08
    for i in range(fond):
        x = (i-(fond-1)/2)*1.193
        loge(x,y,h,0,i)
        place((x,y,0),[(x*.41,-.36,0),(x,.82,0)],
              [(x,.82,0),(x*.41,-.36,0)],cap=180,mode='cabine')
    for sign in (-1,1):
        for j in range((s.k-fond)//2):
            x, yy = 3.21*sign,-.56-1.23*j
            loge(x,yy,h-.28,sign,j)
            place((x,yy,0),[(1.36*sign,yy,0)],[(1.36*sign,yy,0)],
                  cap=-90*sign,mode='cabine')
        if n<3:
            bouquet(sign*(.60*fond+.35),1.87,0,1.12,'rose')
    if n >= 3:
        box((0,1.282,h-.067),(7.22,.325,.167),'panneau3')
        for side in (-1,1):
            lanterne(side*1.14,1.15,h-.077)
    if n == 5:
        box((0,1.71,h+.353),(2.36,1.53,.237),'teal')
        boule((0,1.68,h+.53),.255,'jaune',9,5)
