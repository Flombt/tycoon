"""Portique de chronométrage. La sortie libre est à l'est."""
from gabarits import box, bloc, gabarit, place, employe, PLACES, tube


@gabarit('portique')
def depart(n):
    h = 2.64 + .37*n
    largeur = 1.44*n + .74
    for side in (-1, 1):
        x = side*5.96
        bloc(x-.28, x+.28, -.9, .92, 0, h, 'nuit', b=.12)
        for z, m in ((.33, 'corail'), (.84, 'ivoire'), (h-.33, 'turquoise')):
            box((x, .01, z), (.68, 1.90, .28), m)
        box((x, -.93, h*.56), (.22, .06, .8*h-1.42), 'citron')
    box((0, 0, h+.18), (12.74, 1.98, .36), 'turquoise', b=.10)
    box((0, -.01, h+.46), (12.60, 1.86, .20), 'nuit')
    for j in range(24):
        for r in range(3):
            box(((j-11.5)*.51, (r-1)*.52, h+.582), (.507,.517,.044),
                'ivoire' if (j+r)%2 else 'noir', b=0,detail=0)
    box((3.45,-1.05,h-.03),(3.10,.25,.94),'anthracite',b=.08)
    for j,m in enumerate(('corail','citron','turquoise')):
        x=2.57+.88*j
        tube([(x,-1.175,h-.03),(x,-1.32,h-.03)],.33,'noir',16)
        tube([(x,-1.32,h-.03),(x,-1.36,h-.03)],.245,m,16)
    # Caisses et marquise avancée. Les clients ressortent par l'arrière.
    x0=-1.70-.78*(n-1)
    y=-1.56
    box((-1.58,-1.29,h-.21), (largeur,2.38,.42),'corail',b=.09)
    box((-1.58,-2.46,h-.52), (largeur-.08,.12,.20),'ivoire')
    for j in range(n):
        x=x0+j*1.56
        box((x,y,.46),(.88,.52,.92),'turquoise',b=.06)
        box((x,y,.985),(.96,.61,.13),'nuit')
        box((x,y-.27,.51),(.46,.045,.30),'ivoire')
        box((x-.22,y,1.19),(.30,.20,.28),'citron')
        employe(x,y+.61)
        q=(x,y-.72,0)
        place(q,[q],[(x+.82,y-.57,0),(x+.82,y+1.85,0)],mode='guichet')
        PLACES[-1]['leave'].pop()
