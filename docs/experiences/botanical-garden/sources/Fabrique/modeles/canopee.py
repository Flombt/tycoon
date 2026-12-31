"""Belle-Rive · figuier étrangleur, promenade et ferronnerie du jardin des géants."""
from math import cos, sin, tau, pi
from gabarits import V, HAUT, boule, crv, cyl, emit, gabarit, loft, place, s, tube


def radial(a):
    return V((cos(a), sin(a), 0))


def bouquet(base, taille, phase, nombre, verts):
    # Limbe plié, nervure haute et pointe retombante. Six flancs fermés.
    for k in range(nombre):
        a = phase + tau*k/nombre
        d, w = radial(a), radial(a+pi/2)
        r = taille * (.88 + .13*cos(3*a+phase))
        p = base + d*.018 + HAUT*(.013*k)
        axe = d*r
        sommet = p + .46*axe + HAUT*(.33*r)
        bout = p + axe + HAUT*((.02 + .19*sin(4*a))*r)
        contour = [p, sommet+w*.227*r-HAUT*.12*r,
                   p+.78*axe+w*.173*r+HAUT*.13*r, bout,
                   p+.78*axe-w*.173*r+HAUT*.13*r, sommet-w*.227*r-HAUT*.12*r]
        faces = [(6,i,(i+1)%6) for i in range(6)] + [(7,(i+1)%6,i) for i in range(6)]
        emit(contour+[sommet,sommet-HAUT*.264*r],faces,
             [verts[k%len(verts)]]*6+['pin']*6, detail=0)


def figuier(n):
    haut = 4.9 + .94*n
    centre = V((0,-.8,0))
    feuillage = ('feuille', 'pin3', 'feuille3', 'feuille2')
    loft([(0,1.43,1.37,0),(.9,1,1.06,0),(.39*haut,.72,.74,.24),
          (.65*haut,.85,.77,-.12),(haut,.35,.36,.15)],'tronc',11,False,at=centre)
    for k in range(8+n):
        a = k*tau/(8+n)+.22
        d = radial(a)
        # Contrefort à la naissance du tronc et racine aérienne jusqu'au tapis végétal.
        b = centre+d*(1.9+.45*sin(a*3))
        tube([b,b+HAUT*.39,centre+d*1.1+HAUT*1.27,centre+d*.4+HAUT*3.1],
             [.34,.32,.44,.28],'tronc2' if k%2 else 'tronc',7,False)
        h = haut*(.69+.14*sin(2.4*k))
        c = centre+d*(2.08+.21*cos(a*5)+n*.116)+HAUT*h
        branche = [centre+HAUT*(h*.54),centre+.88*d+HAUT*(h*.72),
                   c-.51*d-HAUT*.87,c]
        tube(branche,[.46,.39,.29,.12],'tronc',8,False)
        if k%2 == 0:
            sol = V((c.x,c.y,0))-d*.4
            tube([sol, sol+HAUT*.75, sol+HAUT*h*.5+d*.13, branche[2]],
                 [.19,.105,.08,.17], 'tronc2',6)
        bouquet(c,1.54+n*.083,a,10,feuillage)
        boule(c,.65,'pin2',8,4,(1.6,1.4,.74))
        bord = centre+d*(2.85+.22*cos(a*4))+HAUT*.563
        boule(bord,.67,'pin',7,4,(1.25,1.25,.84))
        bouquet(bord,.87,a,7,('pin3','feuille2','feuille'))
        fleur = bord + HAUT*.59
        for j in range(5):
            boule(fleur+.18*radial(a+j*tau/5),.17,('corail','rose','framboise')[k%3],6,3)
        boule(fleur+.083*HAUT,.143,'or_',6,3)
    sommet = centre + HAUT*haut
    for k in range(6):
        a = k*tau/6
        bout = sommet+radial(a)*1.61 - HAUT*(1+.18*sin(2*a))
        tube([sommet-HAUT*2.85,bout],[.35,.17],'tronc',7)
        boule(bout,.92,'pin2',7,4,(1.3,1.25,.74))
        bouquet(bout+HAUT*.28,1.88,a,9,feuillage)
    bouquet(sommet,2.1,1,12,('feuille3','vert','feuille'))


def promenade(n):
    # Une seule ligne guide le pas du visiteur, les deux garde-corps et les piles.
    x, y = s.l*.25, s.F+.86
    a, f, h = 5.32+.41*n, 4.25+.34*n, .95+.69*n
    courbe = crv([(-x,y,0),(-x,-5.7,0),(-a,-2,0),(-a,.8,0),
                  (-a*.74,f*.81,0),(0,f,0),(a*.74,f*.81,0),
                  (a,.8,0),(a,-2,0),(x,-5.7,0),(x,y,0)],80)
    for i, p in enumerate(courbe):
        p.z = .006 + h*sin(max(0,min(1,(i-5)/70))*pi)**1.43
    gauche, droite, verts, faces, teintes = [], [], [], [], []
    for i, p in enumerate(courbe):
        axe = courbe[min(80,i+1)]-courbe[max(0,i-1)]
        cote = V((axe.y,-axe.x,0)).normalized()
        balcon = .64 if n>=3 else .22 if n==2 else 0
        largeur = .79 + balcon*max(0,1-abs(i-40)/7)
        g,d = p-cote*largeur,p+cote*largeur
        gauche.append(g)
        droite.append(d)
        e = HAUT*min(.24,p.z*.87)
        verts.extend([g,d,d-e,g-e])
        if i:
            for j in range(4):
                k, l = (i-1)*4+j,(i-1)*4+(j+1)%4
                faces.append((k,l,l+4,k+4))
                teintes.append(('panneau' if i%3 else 'panneau3') if not j else 'teal')
    faces.extend([(3,2,1,0),(320,321,322,323)])
    emit(verts,faces,teintes+['bois','bois'],detail=0)
    for bord in (gauche,droite):
        tube([p+HAUT*.96 for p in bord],.062,'teal',7)
        tube([p+HAUT*.52 for p in bord],.037,'creme',5)
        for i in range(0,81,2):
            p = bord[i]
            cyl((p.x,p.y,p.z*.999),.052,.998,'creme',6)
            if i%4==0:
                boule(p+HAUT*1.01,.108,'or_',6,4)
        for i in range(12,69,4):
            p = bord[i].lerp(courbe[i],.14)
            cyl((p.x,p.y,0),.146,p.z-.026,'teal',7,.104)
            cyl((p.x,p.y,.009),.214,min(.23,p.z*.6),'panneau',8)
    for _ in range(s.k):
        place(courbe,lane=0,pose='marche',mode='jeu')


def dome(n):
    # Arcs espacés en façade pour laisser l'entrée et la sortie dégagées.
    axes = [0,pi/2,pi,3*pi/2] if n==4 else [q*pi/2+signe*.255 for q in range(4) for signe in (-1,1)]
    h = 7.3 if n==4 else 8.2
    for a in axes:
        pied = V((9.7*cos(a),8.04*sin(a),0))
        cyl(pied,.32,.56,'creme',9,.255)
        cyl(pied+HAUT*.45,.286,.19,'or_',8)
        arc = [pied+HAUT*.47]
        for j in range(13):
            t = j*pi/24
            arc.append(pied*(.947*cos(t)+.053)+HAUT*(h+4.8*sin(t)))
        tube(arc,.145,'teal',8)
    for z, rayon, ep, m in [(h,1,.138,'teal'),(h+.28,.993,.062,'or_'),
                             (h+4.76,.116,.095,'creme')]:
        tube([(9.7*rayon*cos(tau*j/56),8.04*rayon*sin(tau*j/56),z)
              for j in range(56)],ep,m,6,ferme=True)
    loft([(h+4.64,.75,.75,0),(h+4.91,.89,.89,0),(h+5.23,.42,.42,0)],
         'teal',16)
    if n==5:
        cyl((0,0,h+5.12),.34,.66,'or_',10,.12)
        boule((0,0,h+5.89),.28,'or_',8,5,(1,1,1.4))
        for k in range(8):
            d = radial(k*pi/4+.14)
            tube([HAUT*(h+5.01)+d*.37, HAUT*(h+5.28)+d*.88, HAUT*(h+5.64)+d*1.03],
                 [.12,.24,.025],'or_',6,False)


@gabarit('canopee')
def canopee(n):
    promenade(n)
    figuier(n)
    if n>=4:
        dome(n)
