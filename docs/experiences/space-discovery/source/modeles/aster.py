"""Le pas de tir et l'observatoire sur la station Aster."""
from gabarits import *


def coque(at, sections, count=20, rot=None):
    """Profil ferme. Chaque anneau porte la couleur de la bande qui le precede."""
    vertices, faces, mats = [], [], []
    for i, (z, r, mat) in enumerate(sections):
        for j in range(count):
            angle = TAU * j / count
            vertices.append((r * math.cos(angle), r * math.sin(angle), z))
            if i:
                a = (i - 1) * count + j
                b = (i - 1) * count + (j + 1) % count
                faces.append((a, b, b + count, a + count))
                mats.append(mat[j % len(mat)] if isinstance(mat, tuple) else mat)
    faces += [tuple(reversed(range(count))), tuple(range(len(vertices)-count, len(vertices)))]
    mats += [sections[0][2], sections[-1][2]]
    emit(vertices, faces, mats, at=at, rot=rot, smooth=False, detail=0)


def poste(x, y, lunette):
    # Le rang incurve pilote les deux passages, les pieds et le terminal.
    place((x, y, 0), [(x, s.F + .65, 0)], [(x, s.F + 1.12, 0)])
    if lunette:
        # Focuser, corps et bague de visee. Le berceau est tangent au tube incline.
        q = y + .95
        coque((x, q, 0), [(0, .35, 'nuit'), (.12, .37, 'acier'), (.22, .17, 'turquoise'),
                          (.96, .13, 'ivoire'), (1.11, .13, 'orange')], 10)
        # Bas de l'optique a 1.11. Le pied porte le bout du corps.
        tilt = 50
        lens = .16
        base = 1.11 + lens * math.sin(R(tilt))
        coque((x, q - lens * math.cos(R(tilt)), base),
              [(0, lens, 'nuit'), (.12, .16, 'nuit'), (.22, .26, 'orange'),
               (.83, .26, 'ivoire'), (.9, .31, 'turquoise'), (.98, .305, 'onde1')], 12, (-tilt,0,0))
    else:
        q = y + .78
        cyl((x,q,0), .26, .73, 'ardoise', 10, .18)
        box((x,q,.82), (.83,.56,.18), 'turquoise', b=.05)
        box((x,q,.93), (.63,.36,.04), 'nuit', b=0)
        box((x-.10,q,.965), (.29,.21,.03), 'onde1', b=0)
        cyl((x+.19,q,.95), .069, .045, 'orange',8)


def pylone(x, y, haut, couleur):
    box((x,y,haut*.5), (.92,1.30,haut), couleur, b=.09)
    box((x,y-.68,.54*haut), (.50,.06,.65*haut), 'nuit', b=.015)
    for i in range(1, int(haut)):
        if haut*.23 < i < haut*.84:
            box((x,y-.735,i), (.33,.05,.22), 'lueur', b=.012)
    box((x,y,haut+.16), (1.23,1.65,.32), 'ivoire', b=.065)
    cyl((x,y,haut+.32), .09, .64, 'acier', 8)
    boule((x,y,haut+1.10), .14, 'orange', 8, 6)


@gabarit('aster')
def lancement(n):
    z = .15 + .32*n
    r = 2.95 + .27*n
    y = 1.30
    # Le tablier rotatif porte l'ensemble des elements de la maquette.
    coque((0,y,0), [(0,r-.09,'nuit'),(.13,r,'acier'),(z-.24,r,'nuit'),
                    (z-.16,r-.01,'onde1'),(z-.08,r-.09,'turquoise'),(z,r-.09,'ivoire')],32)
    with mobile('lanceur','rotation',(0,y,0),1):
        rad = .95 + n*.088
        h = 6.35 + n*1.14
        coque((0,y,z), [(0,r-.21,'nuit'),(.12,r-.27,'orange'),(.19,r-.34,'ardoise')],32)
        z0 = z+.19
        profile = [(0,.78,'anthracite'),(.61,.51,'acier'),(.77,rad*.86,'orange'),
                   (.97,rad,'nuit'),(.29*h,rad,'ivoire'),(.33*h,rad,'turquoise'),
                   (.54*h,rad,'ivoire'),(.58*h,rad,('corail','orange','orange')),
                   (.62*h,rad*.82,'orange'),(.71*h,rad*.82,'ivoire'),
                   (.76*h,rad*.82,('nuit','nuit','onde2','nuit')),
                   (.81*h,rad*.82,'ivoire'),(.85*h,rad*.73,'orange'),
                   (.95*h,rad*.33,'corail'),(h,.055,'ivoire')]
        coque((0,y,z0),profile,24)
        if n >= 2:
            for sg in (-1,1):
                x = sg*(rad+.61)
                coque((x,y,z0),[(0,.39,'nuit'),(.33,.31,'acier'),(.52,.46,'orange'),
                                (.42*h,.46,'ivoire'),(.48*h,.46,'turquoise'),
                                (.51*h,.44,'ivoire'),(.62*h,.035,'orange')],12)
                for hh in (1.2,.39*h):
                    box((sg*(rad+.075),y,z0+hh),(.15,.16,.19),'acier',b=.015)
        if n >= 3:
            for sg in (-1,1):
                coque((0,y+sg*(rad+.56),z0),[(0,.43,'nuit'),(.40,.27,'acier'),(.63,.39,'orange'),
                      (.31*h,.39,'corail'),(.36*h,.33,'ivoire'),(.46*h,.04,'turquoise')],12)
        for i in range(16):
            a = i*TAU/16
            cyl(((r-.56)*math.cos(a),y+(r-.56)*math.sin(a),z0),.115,.063,
                'lueur' if i%2 else 'orange',8)
    for sg in (-1,1):
        if sg == -1 or n >= 4:
            pylone(sg*5.58,y+1.1, 2.7+.66*n if sg == -1 else 2.9+1.63*n, 'turquoise' if sg<0 else 'orange')
        if n == 5:
            for j in range(2):
                coque((sg*6.10,y-2.8+j*1.46,0), [(0,.46,'acier'),(.18,.58,'nuit'),
                       (3.4,.58,'ivoire'),(3.6,.55,'orange'),(3.9,.26,'turquoise')],12)
    for i in range(s.k):
        x = (i-(s.k-1)/2)*1.12
        poste(x, -4.85+.023*x*x, False)
    employe(-6.87, -2.7)


@gabarit('telescopes')
def observatoire(n):
    z = .35 + n*.34
    y = 1.77
    r = 2.43 + .14*n
    # Pied rotatif de l'observatoire et bande de hublots.
    coque((0,y,0), [(0,r-.11,'nuit'),(.13,r,'acier'),(z-.41,r,'turquoise'),
                    (z-.18,r,('nuit','onde2','vitre2','nuit')),
                    (z-.07,r,'orange'),(z,r-.09,'ivoire')],32)
    with mobile('visee','toupie',(0,y,0),.14):
        h = 1.4 + n*.31
        coque((0,y,z), [(0,r-.26,'nuit'),(.12,r-.26,'acier'),(.24,r-.40,'ivoire'),
                         (.36,r-.55,'turquoise'),(h*.73,1.53,'ivoire'),
                         (h*.90,1.18,'cobalt'),(h,.88,'nuit')],24)
        # Le point bas du barillet repose sur le dessus du fut. Axe de visee a 45 degres.
        a = 45
        rr = .67
        coque((-rr*math.cos(R(a)),y,z+h+rr*math.sin(R(a))),
              [(0,rr,'orange'),(.31,rr,'nuit'),(.52,.89,'orange'),
               (1.42,.89,'ivoire'),(1.59,.98,'turquoise'),
               (2.14+.26*n,.98,'ivoire'),(2.36+.26*n,1.05,'orange'),
               (2.62+.26*n,1.05,'nuit'),(2.63+.26*n,.88,'onde2'),
               (2.69+.26*n,.75,'vitre2')],20,(0,a,0))
    if n >= 2:
        pylone(-4.37,2.1,1.3+.55*n,'orange')
    if n >= 3:
        pylone(4.37,2.1,1.4+.55*n,'turquoise')
    if n >= 4:
        for sg in (-1,1):
            box((sg*5.73,2.1,1.19),(.17,.24,2.38),'acier')
            box((sg*5.73,2.1,2.45),(1.54,4.24,.14),'orange',b=.03)
            for i in range(5):
                box((sg*5.73,.54+i*.78,2.58),(1.41,.7,.12),'cobalt' if i%2 else 'nuit')
    for i in range(s.k):
        x = (i-(s.k-1)/2)*1.46
        poste(x,-3.18+.03*x*x,True)
    employe(6.21,-.57)
