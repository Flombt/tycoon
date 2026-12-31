"""Rougeline. Accueil en grès et comptoirs du parc, en mètres Blender."""
from gabarits import *


def _axes(x0):
    # Le guichet en service garde sa position quand une aile s'ouvre.
    return [x0 + d * 1.6 for d in (0, -1, 1, -2, 2)[:s.k]]


def _comptoir(x, y, teinte):
    with part('Caisse'):
        box((x, y, .43), (.73, .55, .86), teinte, b=.055)
        box((x, y, .92), (.84, .64, .12), 'ivoire')
        box((x, y - .295, .48), (.46, .04, .32), 'creme')
        box((x, y - .331, .48), (.28, .032, .10), 'nuit')
        box((x + .14, y, 1.10), (.34, .18, .24), 'nuit')
        box((x + .14, y - .106, 1.10), (.25, .032, .12), 'menthe')
        cyl((x - .21, y, .98), .092, .093, 'or_', 10)
    employe(x, y + .69)


def _feu(x, y, z):
    cyl((x, y, z), .27, .16, 'nuit', 8)
    cyl((x, y, z + .16), .22, .45, 'lueur', 8)
    cyl((x, y, z + .61), .33, .24, 'corail', 8, .09)


@gabarit('portique')
def portique(n):
    """Les caisses sont à gauche. Le retour par x = 3,50 reste libre."""
    h = 2.8 + .26 * (n - 1)
    y = s.F + 2.35
    for j, x in enumerate(_axes(-2.3)):
        _comptoir(x, y, 'corail' if not j % 2 else 'turquoise')
        # Le virage s'effectue avant la tablette. La sortie rejoint le parc
        # derrière la caisse, sans retraverser le seuil de la file.
        place((x, y - .80, 0), [(x, y - 1.15, 0)],
              [(x + .80, y - .80, 0), (x + .80, y + 1.83, 0)], mode='guichet')
        PLACES[-1]['leave'].pop()

    depth = 1.85 + .25 * (n - 1)
    with part('Col de Rougeline'):
        for side in (-1, 1):
            x = side * 6.35
            box((x, .72, .29), (1.14, 2.16, .58), 'ocre4', b=.105)
            box((x, .72, (h+.58)/2), (.98, 1.88, h-.58), 'ocre', b=.095)
            for i in range(5 + n):
                p = (x + (-1)**i * .17, -.295, .85 + .345 * i)
                box(p, (.29, .15, .16), ('teal','citron','corail','ivoire')[i % 4],
                    rot=(0, side * (26 if i % 2 else -18), 0))
        box((0, .88, h + .13), (13.58, depth, .26), 'teal', b=.07)
        box((0, .88, h + .32), (13.72, depth + .18, .12), 'ivoire')
        box((0, .88, h + .47), (13.42, depth, .18), 'turquoise')
        top = h + .56
        # Deux arêtes en chevrons, la plus petite sur un plan en retrait.
        for x, cy, span, dz, color in ((-.62,.52,1.58,1.20,'corail'),
                                        (1.20,1.18,1.26,.91,'citron')):
            for sign in (-1, 1):
                poutre((x + sign * span, cy, top),
                       (x + sign * .08, cy, top + dz), .40, .26, color)
            box((x, cy, top + dz), (.34,.50,.31), 'creme', b=.07)
        if n >= 2:
            for side in (-1, 1):
                for i in range(3):
                    box((side * (2.98 + .41*i), .88, top+.055),
                        (.23, 1.64, .11), 'citron')
        if n >= 3:
            for side in (-1, 1):
                _feu(side * 6.24, .71, top)
        if n >= 4:
            for side in (-1, 1):
                box((side*4.86,.88,top+.19), (1.22,2.25,.38), 'teal', b=.08)
                box((side*4.86,.88,top+.45), (1.38,2.40,.14), 'corail')
        if n == 5:
            for i in range(25):
                box(((i-12)*.50, .835-depth/2, h+.13), (.23,.09,.13), 'lueur')


def _enseigne(role, x, y, z):
    """Un sandwich, un verre, un sac à corde ou deux pictogrammes de cabine."""
    if role == 'food':
        for dz, r, h, color in ((0,.70,.24,'clair'),(.24,.79,.11,'feuille'),
                                 (.35,.73,.23,'ocre4'),(.58,.78,.13,'corail')):
            cyl((x,y,z+dz),r,h,color,12)
        cyl((x,y,z+.71),.77,.33,'panneau2',12,.56)
        for dx, dy in ((-.24,-.08),(.20,.15),(.18,-.22)):
            box((x+dx,y+dy,z+1.06),(.17,.08,.04),'creme')
    elif role == 'drink':
        cyl((x,y,z), .41, 1.02, 'citron', 12, .59)
        cyl((x,y,z+1.02), .64,.13,'creme',12)
        poutre((x-.12,y,z+1.11),(x+.19,y,z+1.73),.15,.15,'corail')
    elif role == 'shop':
        box((x,y,z+.45),(1.37,.99,.90),'corail', b=.15)
        box((x,y-.55,z+.39),(.89,.11,.44),'citron')
        for side in (-1,1):
            box((x+side*.36,y,z+1.13),(.15,.26,.46),'nuit')
        box((x,y,z+1.45),(.87,.26,.18),'nuit')
    else:
        for side, color in ((-1,'bleu'),(1,'corail')):
            a = x + side*.41
            for sign in (-1,1):
                box((a+.105*sign,y,z+.18),(.14,.29,.36),color)
            box((a,y,z+.65),(.47,.35,.58),color,b=.06)
            cyl((a,y,z+.94),.19,.33,'creme',10)


@gabarit('refuge')
def refuge(n):
    role = s.i['role']
    color = dict(food='corail', drink='turquoise', shop='framboise', toilet='bleu')[role]
    xs = _axes(0)
    mid = (min(xs)+max(xs))/2
    half = (max(xs)-min(xs))/2 + 1.08
    h = 2.35 + .26*(n-1)
    y = s.F + 3.03
    back = 1.91 + .21*(n-1)
    with part('Refuge'):
        box((mid,back,h/2), (2*half,.24,h),'ocre3',b=.06)
        for sign in (-1,1):
            a = mid + sign*(half-.13)
            box((a,(back-.12+y)/2,h/2),(.26,back-.12-y,h),'ocre4')
        for j,x in enumerate(xs):
            if role == 'toilet':
                for sign in (-1,1):
                    box((x+.73*sign,.80,1.10),(.09,1.98,2.20),'panneau')
                    box((x+.59*sign,-.23,1.04),(.24,.08,2.08),color)
                box((x,.03,2.25),(1.55,.59,.10),'teal')
                place((x,.75,0), [(x,y-.61,0)], [(x,y-.67,0)], cap=180, mode='cabine')
            else:
                _comptoir(x,y,color)
                place((x,y-.79,0), [(x,y-1.11,0)], [(x+.29,y-1.19,0)], mode='guichet')
                for i in range(3):
                    box((x + .38 * (i-1),back-.17,1.38),(.29,.10,.53),
                        ('turquoise','creme','corail')[i])
        # Une couverture à bord clair gagne de la profondeur à chaque étape.
        front = y - (.24 if n < 3 else .60)
        depth = back+.35-front
        roof = (front+back+.35)/2
        box((mid,roof,h+.10), (2*half+.53,depth,.20),'creme')
        box((mid,roof,h+.30), (2*half+.36,depth-.08,.20),'teal')
        top = h+.40
        _enseigne(role,mid,roof,top)
        if n >= 2:
            for sign in (-1,1):
                box((mid+sign*(half-.39),roof,top+.075),(.51,depth-.32,.15),color)
        if n >= 3:
            pitch = (2*half+.32) / (2*n+3)
            for i in range(2*n+3):
                box((mid+(i-n-1)*pitch,front-.19,h+.10),(pitch-.025,.38,.18),
                    color if i%2 else 'ivoire')
        if n >= 4:
            for sign in (-1,1):
                _feu(mid+sign*(half-.39),roof,top+.15)
        if n == 5:
            for sign in (-1,1):
                a = mid+sign*2.15
                box((a,roof,top+.32),(1.39,1.85,.64),'panneau')
                box((a,roof-.97,top+.32),(1.19,.09,.38),'vitre')
                box((a,roof,top+.76),(1.66,2.10,.24),color,b=.065)
