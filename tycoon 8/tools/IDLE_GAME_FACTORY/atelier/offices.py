"""L'office du parc : le seul bâtiment qui ne s'améliore jamais, donc fini et soigné dès l'ouverture.

Un vrai petit bâtiment dans le style du lieu : soubassement, terrasse et marches, murs, porte, fenêtres, toit en volume,
enseigne et insigne « i » tournés vers la caméra. Façade vers -Y, origine au centre de l'emprise EMPRISE.
Le concept peut préciser ambiance.office = {"style": STYLES, "frise": FRISES, "texte": "OFFICE"} ; sinon le style suit le milieu."""
import themes
import vf
from gabarits import *
import gabarits as G
import os, sys
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from usine.carte import OFFICE as EMPRISE      # la carte réserve cette emprise, batir.py la contrôle

STYLES, FRISES = themes.OFFICES, themes.FRISES
PAR_MILIEU = dict(foret='chalet', tempere='chalet', montagne='chalet', neige='chalet', mediterranee='mas', ferme='grange', campagne='grange', lagon='paillote', desert='adobe', fete='pavillon', jardin='pavillon')
FRISE_DE = dict(chalet='dents', mas='unie', grange='losanges', paillote='rayures', adobe='losanges', pavillon='rayures', capsule='unie')


def style(ambiance):
    q = ambiance.get('office') or {}
    if q.get('style'): return q['style']
    if themes.couleurs(ambiance)['monde'].get('dalle'): return 'capsule'
    return PAR_MILIEU.get(ambiance.get('paysage')) or PAR_MILIEU.get(ambiance.get('palette'), 'chalet')


# ---------------------------------------------------------------- pièces
def insigne(c, r=.62, pente=52, cadre='ivoire', fond='bleu'):
    """médaillon « i » incliné vers la caméra : on le lit d'en haut comme de face"""
    a = math.radians(pente); n = V((0, -math.sin(a), math.cos(a))); u = V((0, math.cos(a), math.sin(a))); c = V(c); q = (pente, 0, 0)
    tube([c - n * .10, c + n * .02], [r * 1.16, r * 1.16], 'nuit', 28); tube([c, c + n * .07], [r * 1.06, r * 1.06], cadre, 28); tube([c, c + n * .10], [r * .90, r * .90], fond, 28)
    box(c + n * .11 - u * r * .17, (r * .27, r * .78, .06), cadre, rot=q, b=.015); box(c + n * .11 - u * r * .50, (r * .54, r * .16, .06), cadre, rot=q, b=.01); box(c + n * .125 + u * r * .15 - V((r * .10, 0, 0)), (r * .46, r * .15, .06), cadre, rot=q, b=.01)
    tube([c + n * .08 + u * r * .52, c + n * .14 + u * r * .52], [r * .19, r * .19], cadre, 14)


def frise(x0, x1, y, z, h, sorte, m1, m2, fond):
    """bandeau décoratif sous la rive ou sur l'enseigne"""
    w = x1 - x0; box(((x0 + x1) / 2, y + .02, z), (w, .05, h), fond, b=0)
    if sorte == 'damier':
        k = max(4, round(w / (h / 2)))
        for i in range(k):
            for j in (0, 1): box((x0 + (i + .5) * w / k, y - .015, z + (j - .5) * h / 2), (w / k, .03, h / 2), m1 if (i + j) % 2 else m2, b=0, detail=0)
    elif sorte == 'rayures':
        k = max(3, round(w / .30)); [box((x0 + (i + .5) * w / k, y - .015, z), (w / k, .03, h), m1 if i % 2 else m2, b=0, detail=0) for i in range(k)]
    elif sorte == 'losanges':
        k = max(3, round(w / .42)); [box((x0 + (i + .5) * w / k, y - .015, z), (h * .52, .03, h * .52), m2 if i % 2 else m1, rot=(0, 45, 0), b=0, detail=0) for i in range(k)]
    elif sorte == 'dents':
        k = max(4, round(w / .24)); [box((x0 + (i + .5) * w / k, y - .01, z - h * .5), (w / k * .72, .05, h * .7), m1, b=.01, detail=0) for i in range(k)]


def bardeaux(ang, y0, y1, zf, w, m, pas):
    """plaques d'une nuance voisine, semées sans régularité : la grande pente ne reste pas unie"""
    r = random.Random(8); D = y1 - y0; k = max(1, round(D / pas))
    for sg in (-1, 1):
        d = V((sg * math.cos(ang), 0, -math.sin(ang))); n = V((sg * math.sin(ang), 0, math.cos(ang))); L = w / math.cos(ang)
        for i in range(k):
            for j in range(5):
                if r.random() < .34: box(V((0, y0 + .08 + (i + .5) * (D - .16) / k, zf)) + d * (L * (j + .55) / 5) + n * .03, (L / 5 - .05, (D - .16) / k - .09, .035), m, rot=(0, sg * math.degrees(ang), 0), b=0, detail=0)


def bandeau(mot, y, z, fr, nuit, vif, bois):
    """enseigne au nu de la rive : le toit ne la cache jamais, sa frise souligne le thème"""
    box((0, y + .03, z), (2.62, .12, .74), bois, b=.03); box((0, y - .03, z + .07), (2.46, .06, .46), nuit, b=.01); texte(mot, (0, y - .07, z + .08), .33, 'ivoire')
    frise(-1.23, 1.23, y - .055, z - .25, .14, fr if fr != 'dents' else 'losanges', nuit if fr == 'damier' else vif, 'ivoire', 'ivoire' if fr == 'damier' else bois)


def neige_toit(sg, ang, y0, y1, zf, w):
    """manteau épais d'un seul tenant : dessus bombé, bord ondulé qui déborde de la rive, stalactites"""
    n = V((sg * math.sin(ang), 0, math.cos(ang))); d = V((sg * math.cos(ang), 0, -math.sin(ang))); L = w / math.cos(ang); k = 22; P, F = [], []; m = 7
    for i in range(k + 1):
        u = i / k; y = y0 + u * (y1 - y0); q = L * (.90 + .07 * math.sin(u * 9.4 + sg) + .055 * math.sin(u * 23 + 2 * sg)); bout = .10 + .16 * min(1, min(u, 1 - u) * 9)
        P += [tuple(V((0, y, zf)) + d * a_ + n * b_) for a_, b_ in ((.10, .02), (.12, bout * .9), (q * .35, bout * 1.12), (q * .72, bout * 1.05), (q - .06, bout * .95), (q + .06, bout * .45), (q + .02, -.02))]
    for i in range(k): F += [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for j in range(m - 1)]
    for i in (0, k): F.append(tuple(range(i * m, i * m + m)))
    emit(P, F, 'neige', sens=tuple(n), smooth=True)
    r = random.Random(7 + sg)
    for i in range(9): h = r.uniform(.14, .36); cyl(tuple(V((0, y0 + (i + r.uniform(.3, .8)) * (y1 - y0) / 9, zf)) + d * (L - .02) - V((0, 0, .20 + h))), .010, h, 'vitre2', 5, .035)


def terrasse(x0, x1, y0, y1, H, m='bois', rive='sombre', marches=None):
    """plancher surélevé sur soubassement, lames visibles, marches devant la porte"""
    bloc(x0, x1, y0, y1, 0, H - .05, rive, b=.03); k = max(5, round((x1 - x0) / .26))
    for i in range(k): bloc(x0 + (x1 - x0) * i / k + .01, x0 + (x1 - x0) * (i + 1) / k - .01, y0 - .04, y1, H - .06, H, m if i % 3 else 'ocre', b=0)
    if marches:
        a, b = marches
        for j in range(2): bloc(a, b, y0 - .24 * (2 - j) - .02, y0 - .02 + .02 * j, 0, H * (j + 1) / 3 + .02, 'panneau2' if j else 'ocre', b=.02)


def entree(x, y, z, m, cadre, w=.92, h=1.86):
    """porte vitrée dans un bâti profond, marquise et lanterne"""
    box((x, y - .03, z + h / 2 + .03), (w + .26, .20, h + .16), cadre, b=.03); box((x, y - .11, z + h / 2 - .01), (w, .10, h - .06), m, b=.02)
    box((x, y - .17, z + h * .60), (w * .66, .03, h * .52), 'lueur', b=0); box((x, y - .19, z + h * .60), (.05, .03, h * .52), m, b=0); box((x, y - .19, z + h * .60), (w * .66, .03, .05), m, b=0)
    box((x + w * .37, y - .20, z + h * .42), (.06, .08, .22), 'or_', b=.01); box((x, y - .22, z + .02), (w * .8, .42, .03), 'rouge', b=0)


def vitrine(x, y, z, w, h, cadre, appui, store=None, store2='ivoire'):
    """grande fenêtre à quatre carreaux, tablette en bois, brochures derrière la vitre, store rayé"""
    for cote, nom in ((-1, 'gauche'), (1, 'droit')):
        point_a_lire('carreau '+nom, (x+cote*.25*w, y-.13, z-.08*h))
    box((x, y - .02, z), (w + .22, .20, h + .22), cadre, b=.03); box((x, y - .10, z), (w, .06, h), 'lueur', b=0)
    for i, (dx, t, m) in enumerate(((-.36, .34, 'corail'), (-.12, .26, 'bleu'), (.14, .38, 'jaune'), (.36, .28, 'vert'))): box((x + dx * w, y - .135, z - h / 2 + t * h / 2 + .03), (w * .15, .02, t * h), m, b=0, detail=0)
    box((x, y - .16, z), (.07, .06, h), cadre, b=0); box((x, y - .16, z + h * .14), (w, .06, .06), cadre, b=0); box((x, y - .27, z - h / 2 - .14), (w + .42, .46, .10), appui, b=.02)
    if store:
        k = max(4, round((w + .3) / .22)); W = w + .34
        # Le bord du store rejoint le pan incliné sans couper l'axe des vitrages.
        longueur = .36
        dy = longueur*math.cos(math.radians(24))
        dz = longueur*math.sin(math.radians(24))
        for i in range(k):
            u = x - W/2 + (i+.5)*W/k
            teinte = store if i%2 == 0 else store2
            box((u, y-.08-dy/2, z+h/2+.13), (W/k, longueur, .06), teinte, rot=(24, 0, 0), b=0)
            box((u, y-.08-dy, z+h/2+.06-dz/2), (W/k, .03, .15), teinte, b=0, detail=0)


def fenetre_cote(sx, y, z, cadre, volet=None, w=.92, h=.86):
    """fenêtre sur un mur latéral, tournée vers l'extérieur (sx = position du mur, signe = côté)"""
    c = 1 if sx > 0 else -1; box((sx + c * .02, y, z), (.18, w + .2, h + .2), cadre, b=.02); box((sx + c * .10, y, z), (.05, w, h), 'lueur', b=0); box((sx + c * .13, y, z), (.05, .06, h), cadre, b=0); box((sx + c * .13, y, z), (.05, w, .06), cadre, b=0)
    if volet: [box((sx + c * .08, y + t * (w / 2 + .27), z), (.07, .34, h + .16), volet, b=.01) for t in (-1, 1)]


def fleurs(x, y, z, w, m='rose', bac='bois', seed=0):
    box((x, y, z), (w, .24, .20), bac, b=.02); r = random.Random(seed); k = max(3, round(w / .17))
    for i in range(k): boule((x - w / 2 + (i + .5) * w / k, y + r.uniform(-.03, .03), z + .16 + r.uniform(-.02, .04)), r.uniform(.09, .12), ('feuille', m, 'feuille3', 'ivoire')[i % 4], 6, 4)


def lanterne(x, y, z):
    box((x, y - .14, z + .16), (.05, .30, .05), 'nuit', b=0); box((x, y - .27, z), (.17, .17, .22), 'lueur', b=.02); box((x, y - .27, z + .13), (.24, .24, .06), 'nuit', b=.01); box((x, y - .27, z - .13), (.20, .20, .04), 'nuit', b=0)


def presentoir(x, y, z=0.):
    """dépliants du parc, en éventail dans un bac"""
    box((x, y, z + .30), (.62, .36, .60), 'bois', b=.03); box((x, y - .19, z + .32), (.50, .03, .36), 'panneau', b=0)
    for i, m in enumerate(('corail', 'jaune', 'bleu', 'vert')): box((x - .20 + i * .135, y - .02, z + .74), (.12, .05, .34 + .05 * (i % 2)), m, rot=(-10, 0, 0), b=0)


def cheminee(x, y, z, m='calcaire4', chapeau='nuit'):
    box((x, y, z), (.44, .44, 1.0), m, b=.03); [box((x + (.10 if i % 2 else -.08), y - .225, z - .30 + i * .2), (.2, .02, .13), 'calcaire2', b=0, detail=0) for i in range(4)]; box((x, y, z + .53), (.58, .58, .12), chapeau, b=.03)


def mur_lames(x0, x1, y0, y1, z0, z1, m, m2, poteau, pas=.27):
    """bardage horizontal en relief, poteaux d'angle"""
    bloc(x0 + .04, x1 - .04, y0 + .04, y1 - .04, z0, z1, m2, b=0); k = max(4, round((z1 - z0) / pas)); e = (z1 - z0) / k
    for i in range(k): bloc(x0, x1, y0, y1, z0 + i * e + .015, z0 + (i + 1) * e - .015, m if i % 2 else m2, b=.02)
    for x in (x0, x1):
        for y in (y0, y1): box((x, y, (z0 + z1) / 2 - .09), (.24, .24, z1 - z0 - .16), poteau, b=.03)


def mur_enduit(x0, x1, y0, y1, z0, z1, m, pierre, chaine):
    """enduit lisse, soubassement et chaînes d'angle en pierre"""
    bloc(x0, x1, y0, y1, z0, z1, m, b=.04); bloc(x0 - .05, x1 + .05, y0 - .05, y1 + .05, z0, z0 + .42, pierre, b=.03); r = random.Random(3)
    for x in (x0, x1):
        for y in (y0, y1):
            for i in range(5): box((x, y, z0 + .56 + i * .34), ((.40, .30)[i % 2], (.30, .40)[i % 2], .26), chaine, b=.02)
    for i in range(9): box((r.uniform(x0 + .5, x1 - .5), y0 - .012, z0 + r.uniform(.6, z1 - z0 - .3)), (r.uniform(.16, .3), .03, .11), chaine, b=0, detail=0)


def tuiles(x0, x1, y0, y1, z0, h, m, m2, rive, deb=.42):
    """deux pans de tuiles canal, faîtière bombée : le pignon regarde la caméra"""
    a = toit_deux(x0, x1, y0, y1, z0, h, m, rive, deb, .15, .23, m2); cx = (x0 + x1) / 2; D = y1 - y0 + 2 * deb; k = round(D / .34)
    for i in range(k): tube([(cx, y0 - deb + D * i / k + .01, z0 + h + .24), (cx, y0 - deb + D * (i + 1) / k - .02, z0 + h + .24)], [.17, .145], m if i % 2 else m2, 8)
    return a


# ---------------------------------------------------------------- le bâtiment
def office():
    module(batiment)(at=(0, .30, 0))      # la terrasse et l'enseigne avancent : l'ensemble reste centré sur l'emprise


def batiment():
    C, A = s.C, s.C.get('ambiance_', {}); q = A.get('office') or {}; st = style(A); fr = q.get('frise') or FRISE_DE[st]; mot = q.get('texte', 'OFFICE'); neige = A.get('palette') == 'neige' or A.get('paysage') == 'neige'
    if st not in STYLES or fr not in FRISES: raise ValueError(f'ambiance.office : style {STYLES}, frise {FRISES}')
    if st == 'capsule': return _capsule(mot)
    a, b, c, nuit = C['a'], C['b'], C['c'], C['nuit']; x0, x1, y0, y1, z0, z1 = -1.88, 1.88, -.92, 1.72, .34, 2.30; f = y0
    planche = dict(mas='calcaire3', adobe='calcaire2').get(st, 'panneau2'); terrasse(-2.18, 2.18, -1.78, 1.92, z0, planche, dict(mas='calcaire2', adobe='ocre4', paillote='bois').get(st, 'sombre'), (-1.42, -.18))
    # murs
    with part('Murs'):
        if st == 'chalet': mur_lames(x0, x1, y0, y1, z0, z1, 'bois', 'ocre2', 'sombre')
        elif st == 'grange': mur_lames(x0, x1, y0, y1, z0, z1, a, a, 'ivoire', .30)
        elif st == 'paillote':
            mur_lames(x0, x1, y0, y1, z0, z1, 'panneau', 'panneau2', 'bois', .20)
        elif st == 'pavillon': mur_lames(x0, x1, y0, y1, z0, z1, 'creme', 'ivoire', b, .36)
        else: mur_enduit(x0, x1, y0, y1, z0, z1, 'panneau3' if st == 'mas' else 'ocre3', 'calcaire2' if st == 'mas' else 'ocre2', 'calcaire' if st == 'mas' else 'ocre')
    bati = dict(mas='ivoire', adobe='bois', paillote='clair', chalet='ivoire', grange='ivoire', pavillon='ivoire')[st]; volet = dict(mas=b, chalet=a, grange='ivoire', paillote=b, adobe=b, pavillon=a)[st]
    entree(-.80, f, z0, volet if st != 'grange' else 'sombre', bati)
    # La baie en saillie rejoint l'avant de la galerie. Sa caisse s'appuie
    # sur le plancher et le store protège les carreaux sous la rive.
    baie = f - .70
    bloc(.14, 1.54, baie+.08, f, z0, z0+1.70, planche, b=.025)
    vitrine(.84, baie, z0+1.12, 1.24, .92, bati, 'clair', a, 'ivoire')
    for cote in (x0, x1): fenetre_cote(cote, .52, z0 + 1.16, bati, volet)
    fleurs(.84, baie - .33, z0 + .67, 1.40, C.get('fleur', 'rose') if C.get('fleur') in vf.COUL else 'rose', 'bois', 4); lanterne(-1.56, f, z0 + 1.52)
    # poteaux de la galerie
    pilier = dict(mas='calcaire', adobe='sombre', paillote='clair', chalet='sombre', grange='ivoire', pavillon=b)[st]
    for x in (-2.0, 2.0): box((x, -1.60, (z0 + z1) / 2 - .10), (.20, .20, z1 - z0 - .20), pilier, b=.03); box((x, -1.60, z0 + .08), (.30, .30, .16), 'calcaire2' if st == 'mas' else pilier, b=.02); poutre((x, -1.60, z1 - .62), (x * .82, -1.60, z1 - .24), .09, .09, pilier)
    # toiture
    if st == 'adobe':
        with part('Toit'):
            bloc(x0 - .12, x1 + .12, y0 - .12, y1 + .12, z1 - .02, z1 + .16, 'ocre', b=.03); [bloc(x0 - .14 + i * .0, x1 + .14, yy - .12, yy + .12, z1 + .12, z1 + .52, 'ocre3', b=.05) for i, yy in enumerate((y0, y1))]; [bloc(xx - .12, xx + .12, y0, y1, z1 + .12, z1 + .52, 'ocre3', b=.05) for xx in (x0, x1)]
            for x in (x0, x1): [box((x, y, z1 + .60), (.40, .40, .22), 'ocre3', b=.06) for y in (y0, y1)]
            dome = [(z1 + .14, 1.02, 1.02, 0), (z1 + .52, 1.0, 1.0, 0), (z1 + .95, .84, .84, 0), (z1 + 1.28, .54, .54, 0), (z1 + 1.46, .16, .16, 0)]; loft(dome, b, 20, at=(0, .5, 0)); tube([(0, .5, z1 + 1.42), (0, .5, z1 + 1.78)], [.05, .02], 'or_', 6); boule((0, .5, z1 + 1.62), .10, 'or_', 8, 6)
            toile(-2.16, 2.16, -1.90, y0 - .04, z1 - .04, z1 + .20, a, 'creme', .42)
        bandeau(mot, y0 - .22, z1 + .52, fr, nuit, c, 'sombre'); insigne((0, y0 - .16, z1 + 1.36), .48, 50); poutre((0, y0 - .02, z1 + .4), (0, y0 - .02, z1 + 1.3), .12, .10, 'sombre')
    elif st == 'paillote':
        with part('Toit'):
            Z = z1 - .16
            for j, (e, zz, ep) in enumerate(((1.0, 0, .34), (.76, .46, .36), (.51, .94, .38), (.27, 1.42, .38))):
                w, d = 2.42 * e, 2.12 * e; m = ('ocre3', 'panneau2')[j % 2]
                P = [(-w, -d + .06), (w, -d + .06), (w, d + .06), (-w, d + .06)]; prisme(P, Z + zz - .06, Z + zz + .08, 'ocre', b=.03)
                H = .50; q2 = [(-w, -d + .06, Z + zz + .06), (w, -d + .06, Z + zz + .06), (w, d + .06, Z + zz + .06), (-w, d + .06, Z + zz + .06)] + [(x * .72, (y - .06) * .72 + .06, Z + zz + H + .06) for x, y in P]
                rr = random.Random(j)
                emit(q2, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], m)
                for (p0, p1, p2, p3) in ((0, 1, 5, 4), (1, 2, 6, 5), (3, 0, 4, 7)):      # brins de paille, d'une nuance à l'autre
                    A0, A1, B1, B0 = (V(q2[i_]) for i_ in (p0, p1, p2, p3)); kk = round((A1 - A0).length / .17); no = (A1 - A0).cross(B0 - A0).normalized() * .025
                    for i in range(kk):
                        if rr.random() < .55:
                            g0, g1, t0, t1 = (i + .1) / kk, (i + .85) / kk, rr.uniform(-.06, .2), rr.uniform(.55, 1); R_ = lambda g, t: tuple((A0.lerp(A1, g)).lerp(B0.lerp(B1, g), t) + no); emit([R_(g0, t0), R_(g1, t0), R_(g1, t1), R_(g0, t1)], [(0, 1, 2, 3)], rr.choice(('ocre', 'panneau', 'ocre2', 'panneau2')), sens=tuple(no), detail=0)
                k = round(2 * w / .26)
                for i in range(k): box((-w + (i + .5) * 2 * w / k, -d + .04, Z + zz - .06), (2 * w / k * .62, .06, .20 + .06 * (i % 3)), m, b=0, detail=0)
            tube([(0, .06, Z + 1.88), (0, .06, Z + 2.36)], [.20, .05], 'ocre', 8)
        bandeau(mot, -2.20, z1 + .14, fr, nuit, a, 'bois'); [poutre((x, -1.9, z1 + .1), (x, -2.14, z1 + .1), .08, .10, 'bois') for x in (-1.0, 1.0)]; insigne((0, -1.42, z1 + 1.0), .54, 50)
    else:
        h, deb = dict(chalet=1.46, mas=1.22, grange=1.66, pavillon=1.42)[st], dict(chalet=.52, mas=.40, grange=.34, pavillon=.40)[st]; toit = dict(chalet=C['toit'], mas=C['toit'] if C['toit'] in ('ocre4', 'ocre', 'corail2') else 'ocre4', grange='anthracite', pavillon=C['toit'])[st]
        ya = -1.62
        with part('Toit'):
            if st == 'mas': tuiles(x0 - .12, x1 + .12, ya, y1, z1, h, toit, C['toitj'] if C['toitj'] != toit else 'ocre', 'panneau3', deb)
            else: toit_deux(x0 - .08, x1 + .08, ya, y1, z1, h, toit, 'ivoire' if st != 'chalet' else 'clair', deb, .18, dict(chalet=.52, grange=.62, pavillon=.46)[st], C['toitj'] if C['toitj'] != toit else 'clair')
            ang = math.atan2(h, (x1 - x0 + .16) / 2)
            if not neige and st not in ('mas', 'pavillon'): bardeaux(ang, ya - deb, y1 + deb, z1 + h + .20, (x1 - x0) / 2 + deb, C['toitj'] if C['toitj'] != toit else 'ardoise', dict(chalet=.52, grange=.62, pavillon=.46)[st])
            if st == 'chalet':       # rives ouvragées et pannes qui dépassent
                for sg in (-1, 1): [box((sg * t * 2.24, ya - deb + .02, z1 + h - math.tan(ang) * t * 2.24 - .02), (.16, .10, .30), a, rot=(0, sg * math.degrees(ang), 0), b=.02) for t in (.22, .40, .58, .76, .94)]
            if neige:
                [neige_toit(sg, ang, ya - deb + .04, y1 + deb - .04, z1 + h + .10, (x1 - x0) / 2 + deb + .02) for sg in (-1, 1)]
        # le pignon : enseigne, frise, insigne
        P = 'panneau' if st == 'chalet' else 'panneau3' if st == 'mas' else a if st == 'grange' else 'creme'
        with part('Pignon'):
            for yy in (ya + .06, y1 - .06): pignon(x0, x1, yy, z1 - .02, h, P, P if st in ('mas', 'pavillon') else ('panneau2' if st == 'chalet' else a), .26)
            poutre((-2.18, ya, z1 + .02), (2.18, ya, z1 + .02), .20, .24, pilier if st != 'mas' else 'bois')
            av = ya - deb - .16; bandeau(mot, av, z1 + .16, fr, nuit, c, pilier); [poutre((x, ya, z1 + .02), (x, av + .06, z1 + .02), .10, .12, pilier) for x in (-1.02, 1.02)]
        insigne((0, ya - deb - .34, z1 + max(h, 1.36) + .02), .50, 50); poutre((0, ya - deb + .1, z1 + h - .08), (0, ya - deb - .28, z1 + h + .02), .12, .14, pilier); cheminee(1.02, 1.02, z1 + h * .92, 'calcaire4' if st != 'mas' else 'calcaire') if st in ('chalet', 'mas') else None
        if st == 'grange':
            for sg in (-1, 1): poutre((-1.72 * sg, y0 - .02, z0 + .1), (-1.72 * sg + .01, y0 - .02, z1 - .1), .08, .06, 'ivoire')
            tube([(0, .9, z1 + h + .2), (0, .9, z1 + h + .86)], .035, 'nuit', 6); poutre((-.34, .9, z1 + h + .66), (.34, .9, z1 + h + .66), .05, .05, 'nuit'); extr([(0, 0), (.30, .10), (.10, .30), (-.22, .22)], .04, 'or_', at=(0, .9, z1 + h + .72))
        if st == 'pavillon':
            for x in (-2.1, 2.1): tube([(x, ya - .2, z1 + .1), (x, ya - .2, z1 + .92)], .03, 'or_', 6); extr([(0, 0), (.52, -.16), (0, -.32)], .03, c, at=(x, ya - .2, z1 + .90))
    # autour : dépliants, plan, plantes et deux objets propres au parc
    presentoir(1.86, -1.98); fleurs(-2.02, -2.0, .22, .54, 'citron', 'calcaire2' if st in ('mas', 'adobe') else 'bois', 9)
    for k, nom in enumerate(objets_du_parc()): module(OBJETS[nom])(at=(-2.42, .2, 0) if k == 0 else (2.42, .2, 0), s=.52 if k == 0 else .6)


def _capsule(mot):
    """module pressurisé : coque arrondie, sas, baie éclairée, antenne"""
    C = s.C; a, b, nuit = C['a'], C['b'], C['nuit']; bloc(-2.3, 2.3, -1.85, 1.95, 0, .26, 'beton2', b=.06); bloc(-2.18, 2.18, -1.72, 1.82, .22, .34, nuit, b=.03)
    bloc(-1.95, 1.95, -1.0, 1.72, .34, 2.34, 'ivoire', b=.28); bloc(-2.02, 2.02, -1.06, 1.78, 1.0, 1.20, a, b=.05); bloc(-1.74, 1.74, -.86, 1.52, 2.30, 2.62, 'beton', b=.12); bloc(-1.42, 1.42, -.60, 1.30, 2.58, 2.80, b, b=.08)
    box((-.82, -1.08, 1.32), (1.16, .30, 1.96), 'beton2', b=.10); box((-.82, -1.22, 1.28), (.86, .12, 1.72), b, b=.06); box((-.82, -1.30, 1.62), (.48, .04, .62), 'lueur', b=.03); box((-.82, -1.30, .92), (.60, .04, .08), 'or_', b=0)
    vitrine(.84, -1.02, 1.46, 1.24, .84, 'beton3', 'argent'); [fenetre_cote(x, .5, 1.62, 'beton3') for x in (-1.95, 1.95)]
    enseigne(mot, 2.4, .50, nuit, lum=True, at=(0, -1.12, 2.62)); insigne((0, -.82, 3.32), .56, 50); [box((x, -1.02, 2.62), (.10, .12, .56), 'or_', b=.02) for x in (-1.28, 1.28)]
    tube([(1.18, .9, 2.7), (1.18, .9, 3.7)], .05, 'argent', 6); loft([(3.62, .08, .08, 0), (3.78, .34, .34, 0), (3.82, .38, .38, 0)], 'ivoire', 14, at=(1.18, .9, 0)); boule((1.18, .9, 4.0), .09, 'corail', 8, 6); [box((-1.1, .1 + i * .62, 2.92), (.86, .5, .06), 'cobalt', rot=(18, 0, 0), b=0) for i in range(2)]
    [tube([(x, -1.62, .3), (x, -1.62, 1.12)], .05, 'argent', 6) for x in (-2.0, 0.1, 2.0)]; tube([(.1, -1.62, 1.08), (2.0, -1.62, 1.08)], .045, a, 6); presentoir(1.9, -1.98)


OBJETS = {}


def objets_du_parc():
    """les petits objets de décor choisis par le concept : la terrasse de l'office appartient à ce parc et à aucun autre"""
    A = s.C.get('ambiance_', {}); return [n for n in (A.get('decor', {}).get('objet') or []) if n in OBJETS][:2]
