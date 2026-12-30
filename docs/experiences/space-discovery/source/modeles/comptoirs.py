"""Comptoirs des trois ponts. Les emblèmes sont des volumes, sans décalcomanies."""
from gabarits import *


def _glace(y, z, t):
    # La coupe repose sur une semelle, avec trois parfums et une cerise.
    cyl((0, y, z), .42*t, .12*t, 'turquoise', 16)
    cyl((0, y, z+.12*t), .20*t, .73*t, 'ocre3', 12, .57*t, False)
    cyl((0, y, z+.85*t), .62*t, .12*t, 'chaud', 16)
    for x, r, c in ((-.36, .34, 'rose'), (.36, .34, 'menthe')):
        boule((x*t, y, z+.97*t), r*t, c, 14, 6, (1, 1.22, .76), True)
    # Troisième boule en retrait sur son propre support.
    cyl((0, y+.48*t, z+.97*t), .16*t, .26*t, 'creme', 10)
    boule((0, y+.48*t, z+1.23*t), .43*t, 'creme', 16, 6, (1, .9, .92), True)
    boule((0, y+.48*t, z+1.7206*t), .095*t, 'corail2', 10, 6)


def _cafe(y, z, t):
    # Profil continu de porcelaine, anse rapportée sur la partie verticale.
    cyl((0, y, z), 1.0*t, .13*t, 'turquoise', 24, 1.13*t)
    loft([(0, .34*t, .34*t, 0), (.24*t, .59*t, .59*t, 0),
          (.44*t, .74*t, .74*t, 0), (1.14*t, .74*t, .74*t, 0)],
         'ivoire', 20, at=(0, y, z+.13*t))
    cyl((0, y, z+1.27*t), .78*t, .11*t, 'orange', 24)
    cyl((0, y, z+1.38*t), .67*t, .025*t, 'sombre', 20)
    contour = [(.74,.60), (1.07,.60), (1.26,.78), (1.26,1.05), (1.1,1.21),
               (.74,1.21), (.74,1.07), (1.04,1.07), (1.11,1.), (1.11,.84),
               (1.02,.75), (.74,.75)]
    extr([(x*t, h*t) for x,h in contour], .16*t, 'ivoire', at=(0,y,z))
    for i in range(3):
        a = i * TAU / 3
        boule((.25*t*math.cos(a), y+.25*t*math.sin(a), z+1.405*t),
              .16*t, 'creme', 10, 4, (1, 1, .24), True)


def _badge(y, z, t):
    # Insigne de promotion sur un chevalet. Deux pieds de l'étoile sur la coiffe.
    cyl((0,y,z), .75*t, .12*t, 'violet', 16)
    box((0,y,z+.23*t), (1.36*t,.44*t,.22*t), 'nuit', b=.04)
    r = .98*t
    contour = []
    for i in range(10):
        a = TAU*(.25 + i/10)
        d = r if not i%2 else .49*r
        contour.append((d*math.cos(a), d*math.sin(a)))
    h = z + .34*t + r*math.cos(TAU/10)
    extr(contour, .29*t, 'orange', at=(0,y,h), face='citron')
    tube([(0,y-.145*t,h), (0,y-.20*t,h)], .30*t, 'violet', 14)
    tube([(0,y-.20*t,h), (0,y-.24*t,h)], .18*t, 'onde1', 12)


@gabarit('kiosque', 'boutique')
def comptoir(n):
    ident = s.i['id']
    couleur, accent, embleme, arr = {
        'comete': ('rose', 'turquoise', _glace, .78),
        'eclipse': ('orange', 'nuit', _cafe, 1.25),
        'ecussons': ('violet', 'cobalt', _badge, .27),
    }[ident]
    k = s.k
    w = s.l*(.44, .54, .68, .80, .94)[n-1]
    y = s.F + 2.45
    h = 1.87 + .25*(n-1)
    pas = min(1.47, (w-1.42)/k)
    axes = [(i - (k-1)/2)*pas for i in range(k)]
    with part('Banque et consoles'):
        box((0,y,.425), (w-.92,.60,.85), accent, b=.08)
        box((0,y,.925), (w-.72,.74,.15), 'ivoire', b=.05)
        for i,x in enumerate(axes):
            box((x,y-.33,.47), (pas*.78,.06,.47), couleur, b=.015)
            box((x,y-.38,.47), (pas*.42,.04,.08), 'lueur')
            box((x+.25,y,1.13), (.26,.11,.26), 'nuit')
            box((x+.25,y-.07,1.14), (.20,.03,.13), 'onde1')
            cyl((x-.24,y,1), .14, .16, ('rose','jaune','menthe')[i%3], 10)
            # Le bord du comptoir reste à 46 cm du centre de la personne.
            place((x,y-.84,0), [(x-.15,y-1.32,0)], [(x+.19,y-1.42,0)], mode='guichet')
            employe(x,y+.78,0)
    with part('Fond rétroéclairé'):
        box((0,y+2.25,h/2), (w-.98,.4,h), 'nuit', b=.1)
        for i in range(2*n+1):
            x = (w-1.36)*(i-n)/(2*n+1)
            box((x,y+2.01,h*.56), ((w-1.36)/(2*n+1)*.84,.08,h*.56),
                ('vitre','onde1','vitre2')[i%3])
        for signe in (-1,1):
            x = signe*(w/2-.31)
            cyl((x,y+.75,0), .13,h,'ivoire',10)
    with part('Casquette orbitale'):
        front = y-(.22,.31,.59,.78,.9)[n-1]
        rear = y+2.72
        if ident == 'ecussons':
            rear += .33
        for j,(r,lo,hi,m) in enumerate(((.09,0,.10,'nuit'),(0,.1,.26,couleur),
                                         (.06,.26,.38,accent))):
            bord = rect(-w/2+r,w/2-r,front+r,rear-r)
            prisme(arrondi(bord,arr-r,6), h+lo,h+hi,m,'ivoire' if j==2 else m,.035)
        z = h+.38
        if n>=3:
            for i in range(2*n+1):
                x = (w-2*arr)*(i-n)/(2*n+1)
                box((x,front-.025,h+.18), (.20,.05,.077), 'lueur')
    yc = (front+rear)/2
    with part('Emblème '+ident):
        embleme(yc,z,.72+.045*n)
    if n>=2:
        with part('Ailes solaires'):
            for signe in (-1,1):
                dx = w/2-1.28
                x = signe*(1.28+dx*.40)
                r = dx*.50
                box((x,yc,z+.06), (r,1.64,.12), accent)
                for i in range(4):
                    box((x,yc+(i-1.5)*.37,z+.14), (r*.89,.33,.04), 'cobalt')
                if n>=4:
                    xx = signe*(w/2-.43)
                    cyl((xx,yc,z), .13,.34,'acier',10)
                    cyl((xx,yc,z+.34), .18,.26 if n==4 else .61,'lueur',10)
    if n==5:
        with part('Balises de rive'):
            for signe in (-1,1):
                x = signe*(w/2-.27)
                for i in range(3):
                    cyl((x, y+1.24+i*.32, 0), .105, 1.3+.21*i, couleur, 10)
                    boule((x, y+1.24+i*.32, 1.3+.21*i), .13, 'lueur', 10, 4, demi=True)
