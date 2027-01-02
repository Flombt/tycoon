"""Les visiteurs, le personnel et le public : mêmes articulations que kit.JOINTS, mais chacun a sa coiffure, sa coupe et son accessoire.

Une silhouette se reconnaît de loin par sa tête (coiffure, chapeau), son bas (pantalon, short, jupe) et ce qu'elle porte.
Un personnage n'est jamais posé dans un modèle : il passe par une place, un ancrage « employe » ou « public », et le jeu l'anime."""
from gabarits import *
import kit

# haut, bas, peau, cheveux, coupe, tenue (motif du haut), jambes, accessoire, chaussures
HABITANTS = [
    dict(haut='corail', haut2='ivoire', bas='nuit', peau='peau', cheveux='brun', coupe='courte', motif='rayures', jambes='pantalon', objet='sac', pieds='ivoire'),
    dict(haut='turquoise', haut2='jaune', bas='creme', peau='peau2', cheveux='noir', coupe='queue', motif='uni', jambes='short', objet='bandouliere', pieds='corail'),
    dict(haut='jaune', haut2='corail', bas='bleu', peau='peau3', cheveux='tronc2', coupe='casquette', motif='bande', jambes='pantalon', objet=None, pieds='ivoire'),
    dict(haut='violet', haut2='rose', bas='violet', peau='peau', cheveux='or_', coupe='longue', motif='uni', jambes='robe', objet='bandouliere', pieds='ivoire'),
    dict(haut='vert', haut2='ivoire', bas='bois', peau='peau2', cheveux='noir', coupe='boucles', motif='chemise', jambes='pantalon', objet='sac', pieds='sombre'),
    dict(haut='framboise', haut2='ivoire', bas='anthracite', peau='peau3', cheveux='brun', coupe='chignon', motif='rayures', jambes='jupe', objet=None, pieds='framboise'),
    dict(haut='ivoire', haut2='bleu', bas='ocre4', peau='peau', cheveux='ocre2', coupe='paille', motif='bande', jambes='short', objet='sac', pieds='bois'),
    dict(haut='orange', haut2='nuit', bas='ardoise', peau='peau2', cheveux='noir', coupe='courte', motif='capuche', jambes='pantalon', objet=None, pieds='ivoire'),
    dict(haut='bleu', haut2='ivoire', bas='ivoire', peau='peau3', cheveux='calcaire2', coupe='courte', motif='chemise', jambes='pantalon', objet='bandouliere', pieds='bois'),
    dict(haut='menthe', haut2='corail', bas='teal', peau='peau', cheveux='ocre4', coupe='couettes', motif='capuche', jambes='short', objet='sac', pieds='jaune'),
    dict(haut='rose', haut2='violet', bas='bleu', peau='peau2', cheveux='noir', coupe='longue', motif='chemise', jambes='pantalon', objet=None, pieds='ivoire'),
    dict(haut='teal', haut2='citron', bas='ocre4', peau='peau3', cheveux='noir', coupe='boucles', motif='rayures', jambes='short', objet='bandouliere', pieds='ivoire'),
    dict(haut='citron', haut2='teal', bas='corail', peau='peau', cheveux='brun', coupe='chignon', motif='bande', jambes='jupe', objet='sac', pieds='ivoire'),
    dict(haut='rouge', haut2='ivoire', bas='ivoire', peau='peau2', cheveux='ocre4', coupe='queue', motif='uni', jambes='robe', objet=None, pieds='rouge'),
    dict(haut='cobalt', haut2='orange', bas='sombre', peau='peau', cheveux='or_', coupe='casquette', motif='capuche', jambes='pantalon', objet='sac', pieds='orange'),
    dict(haut='violet', haut2='ivoire', bas='teal', peau='peau3', cheveux='calcaire2', coupe='paille', motif='chemise', jambes='short', objet=None, pieds='bois'),
    # Seize de plus : dans un parc plein, deux voisins ne portent presque jamais la même tenue.
    dict(haut='ivoire', haut2='rouge', bas='cobalt', peau='peau3', cheveux='noir', coupe='courte', motif='rayures', jambes='short', objet='bandouliere', pieds='rouge'),
    dict(haut='ocre4', haut2='ivoire', bas='teal', peau='peau', cheveux='ocre2', coupe='longue', motif='chemise', jambes='jupe', objet=None, pieds='bois'),
    dict(haut='nuit', haut2='citron', bas='ocre4', peau='peau2', cheveux='brun', coupe='bonnet', motif='bande', jambes='pantalon', objet='sac', pieds='ivoire'),
    dict(haut='corail', haut2='jaune', bas='corail', peau='peau3', cheveux='noir', coupe='chignon', motif='uni', jambes='robe', objet='bandouliere', pieds='jaune'),
    dict(haut='menthe', haut2='violet', bas='violet', peau='peau', cheveux='calcaire2', coupe='beret', motif='chemise', jambes='pantalon', objet=None, pieds='sombre'),
    dict(haut='jaune', haut2='teal', bas='nuit', peau='peau2', cheveux='noir', coupe='couettes', motif='rayures', jambes='jupe', objet='sac', pieds='teal'),
    dict(haut='rouge', haut2='nuit', bas='bois', peau='peau3', cheveux='noir', coupe='bonnet', motif='capuche', jambes='short', objet=None, pieds='ivoire'),
    dict(haut='bleu', haut2='rose', bas='rose', peau='peau', cheveux='or_', coupe='queue', motif='bande', jambes='short', objet='sac', pieds='ivoire'),
    dict(haut='vert', haut2='jaune', bas='ivoire', peau='peau3', cheveux='tronc2', coupe='casquette', motif='rayures', jambes='short', objet='bandouliere', pieds='jaune'),
    dict(haut='turquoise', haut2='ivoire', bas='framboise', peau='peau', cheveux='ocre4', coupe='beret', motif='rayures', jambes='jupe', objet=None, pieds='framboise'),
    dict(haut='violet', haut2='citron', bas='anthracite', peau='peau2', cheveux='brun', coupe='courte', motif='capuche', jambes='pantalon', objet='sac', pieds='citron'),
    dict(haut='orange', haut2='ivoire', bas='teal', peau='peau3', cheveux='noir', coupe='longue', motif='bande', jambes='short', objet='bandouliere', pieds='ivoire'),
    dict(haut='ivoire', haut2='vert', bas='vert', peau='peau2', cheveux='noir', coupe='boucles', motif='bande', jambes='jupe', objet=None, pieds='vert'),
    dict(haut='framboise', haut2='jaune', bas='bleu', peau='peau', cheveux='or_', coupe='courte', motif='chemise', jambes='short', objet='sac', pieds='ivoire'),
    dict(haut='citron', haut2='cobalt', bas='cobalt', peau='peau3', cheveux='noir', coupe='paille', motif='uni', jambes='pantalon', objet='bandouliere', pieds='bois'),
    dict(haut='teal', haut2='rose', bas='teal', peau='peau', cheveux='brun', coupe='couettes', motif='uni', jambes='robe', objet=None, pieds='rose')]
VIF = {'corail': 'framboise', 'turquoise': 'corail', 'jaune': 'bleu', 'violet': 'jaune', 'vert': 'orange', 'framboise': 'turquoise', 'ivoire': 'corail', 'orange': 'bleu', 'bleu': 'jaune', 'menthe': 'corail',
       'rose': 'teal', 'teal': 'citron', 'citron': 'teal', 'rouge': 'cobalt', 'cobalt': 'orange', 'ocre4': 'teal', 'nuit': 'citron'}


def tete(t):
    p, c, k = t['peau'], t['cheveux'], t['coupe']; boule((0, 0, .17), .172, p, 10, 7, (1, .98, 1.04))
    for q in (-1, 1): boule((q * .062, -.158, .185), .022, 'noir', 5, 3, (1, .5, 1.35)); boule((q * .170, .012, .165), .034, p, 4, 3, (.55, 1, 1.2)); box((q * .062, -.160, .232), (.05, .016, .012), c, rot=(0, q * -8, 0), b=0, detail=0)
    boule((0, -.172, .150), .021, 'peau3' if p == 'peau' else p, 5, 3); box((0, -.158, .100), (.062, .014, .014), 'corail2', b=0, detail=0)
    if k in ('courte', 'queue', 'chignon', 'couettes', 'casquette', 'paille', 'longue', 'toque', 'calot', 'bonnet', 'beret'): boule((0, .034, .197), .190, c, 10, 6, (1.02, 1, 1), True); boule((0, .088, .13), .146, c, 8, 4, (1.10, .78, .98))
    if k == 'courte': [boule((x, -.110, .300 - abs(x) * .25), .062, c, 5, 3, (1.2, .9, .7)) for x in (-.09, -.01, .08)]
    if k in ('queue', 'chignon', 'couettes', 'longue'): [boule((x, -.112, .285), .07, c, 6, 3, (1.35, .7, .62), rot=(0, x * 260, 0)) for x in (-.085, .085)]
    if k == 'queue': boule((0, .215, .235), .060, t['haut2'], 6, 4); loft([(-.08, .02, .02, .285), (.02, .058, .05, .275), (.14, .070, .058, .245), (.22, .04, .04, .205)], c, 8)
    if k == 'chignon': boule((0, .118, .365), .098, c, 9, 6); tube([(.066 * math.cos(a), .108 + .066 * math.sin(a), .305) for a in (TAU * i / 8 for i in range(8))], .02, t['haut2'], 4, False, True)
    if k == 'couettes': [(boule((q * .200, .055, .235), .040, t['haut2'], 6, 4), loft([(-.02, .018, .02, .06), (.06, .055, .05, .06), (.17, .062, .055, .055), (.24, .03, .03, .05)], c, 7, at=(q * .238, 0, 0))) for q in (-1, 1)]
    if k == 'longue': loft([(-.06, .150, .06, .115), (.04, .182, .088, .095), (.16, .196, .115, .06), (.27, .175, .12, .04)], c, 12); [loft([(-.03, .032, .05, -.03), (.08, .045, .07, -.03), (.24, .03, .06, -.01)], c, 6, at=(q * .172, 0, 0)) for q in (-1, 1)]
    if k == 'boucles':
        r = random.Random(4); boule((0, .04, .215), .200, c, 8, 4, (1.06, 1.0, 1.0), True)
        for i in range(16): a, e = TAU * i / 8 + .3 * (i // 8), (.12, .62)[i // 8]; boule((.205 * math.cos(a) * math.cos(e), .045 + .19 * math.sin(a) * math.cos(e) * (1 if math.sin(a) > -.5 else .55), .245 + .17 * math.sin(e)), r.uniform(.070, .088), c, 5, 3)
    if k == 'casquette': m = t['haut2']; boule((0, .012, .222), .200, m, 12, 7, (1.02, 1.03, .93), True); prisme(arrondi([(-.145, -.13), (.145, -.13), (.115, -.315), (-.115, -.315)], .06, 3), .228, .252, m, b=.0); box((0, -.186, .305), (.10, .03, .075), 'ivoire', b=.01); boule((0, .012, .408), .022, 'ivoire', 5, 3)
    if k == 'toque': cyl((0, .015, .255), .186, .11, 'ivoire', 14); boule((0, .020, .440), .225, 'nuage', 12, 7, (1, 1, .62)); cyl((0, .015, .262), .190, .030, t['haut2'], 14)
    if k == 'calot': loft([(.245, .192, .205, .010), (.335, .175, .195, .012), (.375, .060, .170, .014)], 'ivoire', 12); loft([(.243, .196, .209, .010), (.275, .194, .207, .010)], t['haut2'], 12)
    if k == 'bonnet': boule((0, .014, .225), .202, t['haut2'], 12, 7, (1.02, 1.03, .98), True); loft([(.215, .212, .216, .010), (.268, .210, .214, .010)], 'ivoire', 12); boule((0, .014, .435), .050, 'ivoire', 6, 4)
    if k == 'beret': boule((.030, .010, .310), .225, t['haut2'], 12, 6, (1.05, 1.02, .40)); cyl((.030, .010, .385), .016, .045, t['haut2'], 5)
    if k == 'paille': cyl((0, .012, .262), .305, .026, 'panneau2', 18); loft([(.27, .178, .178, .012), (.36, .165, .165, .012), (.405, .125, .125, .012)], 'panneau', 14); cyl((0, .012, .285), .186, .05, t['haut'] if t['haut'] != 'ivoire' else 'corail', 14)


def corps(j, t, casque=None, gilet=None):
    """une articulation, vue de face vers -Y"""
    h, h2, b, p, m, g = t['haut'], t['haut2'], t['bas'], t['peau'], t['motif'], t['jambes']; e = j[:-1]
    if j == 'Hip':
        if g in ('jupe', 'robe'): loft([(-.235, .225, .205, 0), (-.22, .222, .202, 0), (-.08, .178, .148, 0), (.05, .150, .118, 0), (.09, .148, .114, 0)], b, 14); loft([(-.236, .19, .17, 0), (-.10, .12, .1, 0)], b, 10)
        else: loft([(-.10, .10, .085, 0), (-.04, .165, .125, 0), (.05, .165, .125, 0), (.09, .15, .115, 0)], b, 10)
        if g != 'robe': loft([(.045, .170, .130, 0), (.078, .166, .126, 0)], 'sombre' if b != 'sombre' else 'bois', 10); box((0, -.130, .062), (.046, .018, .034), 'or_', b=0, detail=0)
    elif j == 'Chest':
        loft([(-.035, .158, .120, 0), (.06, .165, .122, 0), (.20, .19, .13, 0), (.29, .175, .118, 0), (.345, .085, .075, 0)], h, 12); cyl((0, 0, .33), .055, .09, p, 7)
        if m == 'rayures': [loft([(z, *r, 0), (z + .036, *[v + .002 for v in r], 0)], h2, 12) for z, r in ((.045, (.170, .127)), (.120, (.181, .132)), (.195, (.196, .136)))]
        if m == 'bande': loft([(.135, .183, .133, 0), (.215, .196, .137, 0)], h2, 12)
        if m == 'chemise': box((0, -.122, .15), (.062, .034, .31), h2, b=0, detail=0); [box((q * .052, -.108, .318), (.085, .05, .028), h, rot=(28, 0, q * 26), b=.006) for q in (-1, 1)]; [boule((0, -.142, z), .010, 'sombre', 4, 3) for z in (.05, .13, .21)]
        if m == 'capuche': loft([(.27, .155, .10, .03), (.335, .150, .105, .05), (.375, .115, .085, .06)], h, 10); box((0, -.128, .075), (.17, .03, .085), h, b=.015); [box((q * .035, -.120, .235), (.012, .02, .11), 'ivoire', b=0, detail=0) for q in (-1, 1)]
        if m == 'uni': cyl((0, 0, .322), .092, .026, h2, 9)
        if gilet: loft([(.0, .176, .134, 0), (.20, .204, .146, 0), (.27, .193, .136, 0)], gilet, 12); box((0, -.143, .13), (.022, .02, .26), 'ivoire', b=0, detail=0); [box((q * .10, -.136, .12), (.075, .02, .05), 'ivoire', b=0, detail=0) for q in (-1, 1)]
        if t['objet'] == 'sac' and not gilet:
            v = VIF[h]; box((0, .195, .155), (.265, .150, .310), v, b=.05); box((0, .275, .105), (.185, .045, .145), h2 if h2 != v else 'ivoire', b=.02); box((0, .20, .325), (.07, .05, .03), 'sombre', b=.01)
            for q in (-1, 1): tube([(q * .115, .11, .30), (q * .125, -.02, .345), (q * .125, -.128, .24), (q * .135, -.115, .08), (q * .15, .08, .02)], .018, v, 4)
        if t['objet'] == 'bandouliere' and not gilet: tube([(-.135, .02, .325), (-.03, -.140, .215), (.13, -.125, .06), (.19, -.02, -.03)], .013, 'sombre', 4); tube([(-.135, .02, .325), (0, .135, .2), (.19, .03, -.03)], .013, 'sombre', 4); box((.215, -.01, -.075), (.075, .185, .145), VIF[h], b=.03); box((.256, -.01, -.045), (.012, .16, .075), 'ivoire', b=0, detail=0)
    elif j == 'Neck':
        if not casque: tete(t)
        else:
            tete(dict(t, coupe='nue')); boule((0, .012, .20), .206, casque, 14, 9, (1, 1.06, .98), True); tube([(.202 * math.cos(a), .012 + .214 * math.sin(a), .205) for a in (TAU * i / 14 for i in range(14))], .016, 'ivoire', 4, False, True); box((0, -.2, .222), (.25, .07, .025), casque, b=.008); [box((x, -.0, .395), (.032, .24, .016), 'ivoire', b=0, detail=0) for x in (-.05, .05)]; [box((q * .172, -.03, .1), (.012, .03, .2), 'noir', rot=(12, 0, 0), b=0, detail=0) for q in (-1, 1)]
    elif e == 'Shoulder':
        boule((0, 0, -.005), .080, h, 7, 4)
        if m in ('capuche', 'chemise'): loft([(-.20, .064, .064, 0), (0, .078, .076, 0)], h, 8)
        else: loft([(-.20, .055, .055, 0), (-.135, .056, .056, 0), (-.13, .076, .076, 0), (0, .078, .076, 0)], [p] * 14 + [h] * 7 + [p, h], 7); cyl((0, 0, -.142), .079, .020, h2, 8)
    elif e == 'Elbow':
        long = m == 'capuche'; loft([(-.185, .050 if long else .042, .050 if long else .042, 0), (-.09, .054 if long else .05, .054 if long else .05, 0), (.01, .062 if long else .056, .062 if long else .056, 0)], h if long else p, 7)
        if m == 'chemise': cyl((0, 0, -.045), .066, .060, h, 8); cyl((0, 0, -.052), .069, .020, h2, 8)
        elif not long and j[-1] == 'L': cyl((0, 0, -.172), .047, .022, 'nuit' if h != 'nuit' else 'or_', 7)
    elif e == 'Hand': boule((0, -.004, -.035), .058, p, 6, 4, (.85, 1, 1.1)); boule((.030 if j[-1] == 'R' else -.030, -.040, -.018), .021, p, 4, 3)
    elif e == 'Leg':
        nu = g in ('jupe', 'robe')
        if nu: boule((0, 0, 0), .085, b, 7, 4); loft([(-.255, .064, .066, 0), (-.1, .076, .080, 0), (0, .080, .082, 0)], p, 8)
        elif g == 'short': boule((0, 0, 0), .098, b, 7, 4); loft([(-.255, .066, .068, 0), (-.165, .076, .079, 0), (-.16, .108, .112, 0), (0, .101, .101, 0)], [p] * 8 + [b] * 16 + [p, b], 8); cyl((0, 0, -.172), .110, .018, h2 if h2 != b else 'ivoire', 8)
        else: boule((0, 0, 0), .098, b, 7, 4); loft([(-.255, .074, .076, 0), (-.1, .09, .094, 0), (0, .1, .1, 0)], b, 8)
    elif e == 'Shin':
        if g == 'pantalon': loft([(-.262, .066, .070, 0), (-.23, .064, .068, 0), (-.06, .072, .076, .006), (.012, .075, .077, 0)], b, 8); cyl((0, 0, -.262), .070, .034, b if b not in ('ivoire', 'creme') else 'panneau3', 8)
        else: loft([(-.262, .046, .048, 0), (-.10, .062, .068, .008), (.012, .064, .066, 0)], p, 8); cyl((0, 0, -.256), .054, .066, 'ivoire', 8)
    elif e == 'Sole':
        c = t['pieds']; P = arrondi(rect(-.068, .068, -.172, .088), .05, 1); prisme(P, -.106, -.076, 'nuage' if c != 'ivoire' else 'corail'); prisme(decale(P, -.008), -.076, -.028, c); loft([(-.04, .056, .075, .015), (.010, .050, .058, .025)], c, 6); [box((0, -.085 - i * .028, -.026 + -.004 * i), (.062, .010, .012), 'nuage' if c != 'nuage' else 'nuit', b=0, detail=0) for i in range(2)]


def employe_(j, vif, casquette=True):
    """le personnel : polo clair, tablier aux couleurs du parc, visière et badge"""
    t = dict(haut='ivoire', haut2=vif, bas='nuit', peau='peau', cheveux='brun', coupe='casquette', motif='uni', jambes='pantalon', objet=None, pieds='sombre'); corps(j, t)
    if j == 'Chest': box((0, -.128, .11), (.235, .035, .27), vif, b=.02); [tube([(q * .10, -.12, .24), (q * .085, -.02, .345), (q * .06, .08, .33)], .014, vif, 4) for q in (-1, 1)]; box((.07, -.150, .20), (.062, .012, .036), 'or_', b=0, detail=0)
    if j == 'Hip': loft([(-.20, .16, .06, -.125), (-.02, .150, .055, -.095), (.08, .14, .05, -.085)], vif, 10); box((0, -.188, -.10), (.15, .012, .07), 'ivoire', b=0, detail=0)


# La tenue d'un métier, donnée à une installation par `metier` dans le concept : haut, tablier, coiffe.
METIERS = dict(boulanger=('ivoire', 'orange', 'toque'), cremier=('bleu', 'cobalt', 'calot'), poissonnier=('cobalt', 'corail', 'bonnet'), barista=('ivoire', 'framboise', 'beret'),
               cuisinier=('ivoire', 'rouge', 'toque'), vendeur=('jaune', 'violet', 'casquette'), primeur=('citron', 'vert', 'paille'), hote=('turquoise', 'jaune', 'calot'))


def metier_(j, nom, i):
    """le personnel d'une boutique : quatre personnes différentes, reconnaissables à leurs deux couleurs"""
    haut, vif, coiffe = METIERS[nom]
    peau, cheveux, tete_, motif = (('peau', 'brun', coiffe, 'uni'), ('peau3', 'noir', 'chignon', 'chemise'), ('peau', 'or_', 'queue', 'bande'), ('peau3', 'tronc2', coiffe if coiffe != 'paille' else 'boucles', 'rayures'))[i]
    corps(j, dict(haut=haut if i != 1 else vif, haut2=vif if i != 1 else haut, bas='nuit', peau=peau, cheveux=cheveux, coupe=tete_, motif=motif, jambes='pantalon', objet=None, pieds='sombre'))
    if i == 1: vif = haut
    if j == 'Chest': box((0, -.128, .11), (.235, .035, .27), vif, b=.02); [tube([(q * .10, -.12, .24), (q * .085, -.02, .345), (q * .06, .08, .33)], .014, vif, 4) for q in (-1, 1)]; box((.07, -.150, .20), (.062, .012, .036), 'or_', b=0, detail=0)
    if j == 'Hip': loft([(-.20, .16, .06, -.125), (-.02, .150, .055, -.095), (.08, .14, .05, -.085)], vif, 10); box((0, -.188, -.10), (.15, .012, .07), 'ivoire', b=0, detail=0)


def public_(j, i, a, b, c):
    """les supporters : drapeau, écharpe et main géante aux couleurs du parc"""
    t = dict(HABITANTS[(2, 5, 7)[i]], haut=(a, c, b)[i], haut2='ivoire', objet=None, coupe=('casquette', 'couettes', 'boucles')[i], motif=('bande', 'rayures', 'uni')[i]); corps(j, t)
    if j == 'Chest' and i != 2: tube([(.10 * math.cos(q), .085 * math.sin(q), .335) for q in (TAU * k / 10 for k in range(10))], .036, b if i == 0 else a, 6, True, True); [box((.055, -.125 + .0 * k, .27 - k * .055), (.085, .035, .055), ('ivoire', b if i == 0 else a)[k % 2], b=.008, detail=0) for k in range(4)]
    if j == 'HandR' and i == 0:      # la hampe prolonge l'avant-bras ; le drapeau est à damier ou rayé selon le parc
        tube([(0, -.02, .10), (0, -.05, -.92)], .015, 'clair', 5); boule((0, -.05, -.94), .03, 'or_', 6, 4); w, h_ = .56, .38; r_ = a, 'ivoire'
        for u in range(4):
            for v in range(3): y0, y1 = -.055 - u * w / 4, -.055 - (u + 1) * w / 4; f = lambda q: .035 * math.sin(q * 9); emit([(f(y0), y0, -.90 + v * h_ / 3), (f(y1), y1, -.90 + v * h_ / 3), (f(y1), y1, -.90 + (v + 1) * h_ / 3), (f(y0), y0, -.90 + (v + 1) * h_ / 3)], [(0, 1, 2, 3), (3, 2, 1, 0)], r_[(u + v) % 2], sens=None, detail=0)
    if j == 'HandR' and i == 1: box((0, -.01, -.19), (.21, .09, .25), a, b=.04); box((-.03, -.01, -.40), (.075, .08, .24), a, b=.035); box((.12, -.01, -.16), (.09, .075, .07), a, b=.03); box((0, -.058, -.19), (.11, .012, .10), 'ivoire', b=0, detail=0)
    if j[:-1] == 'Hand' and i == 2: r = random.Random(2); [boule((r.uniform(-.075, .075), r.uniform(-.075, .075), -.09 + r.uniform(-.075, .075)), r.uniform(.05, .07), (c, 'ivoire', a)[k % 3], 5, 3) for k in range(11)]      # pompons


def garde_robe(C, bain, metiers=()):
    """clé du modèle -> pièce par articulation : ville, tenue du parc, personnel, public"""
    import communs
    L = [(f'ville-{i + 1:02d}', lambda j, t=t: corps(j, t)) for i, t in enumerate(HABITANTS)]
    M = ('corail', 'bleu', 'corail', 'turquoise', 'orange', 'framboise', 'jaune', 'violet', 'vert', 'corail')
    for i, t in enumerate(HABITANTS):
        if bain: f = lambda j, t=t, i=i: tete(dict(t, coupe='courte' if t['coupe'] in ('casquette', 'paille') else t['coupe'])) if j == 'Neck' else communs.membre_leger(j, M[i % len(M)], t['peau'], t['cheveux'], t['jambes'] in ('robe', 'jupe') or t['coupe'] in ('queue', 'couettes'))
        else: f = lambda j, t=t, i=i: corps(j, dict(t, jambes='pantalon' if t['jambes'] in ('robe', 'jupe') else t['jambes'], objet=None), C['a'] if i % 2 else C['b'], C['c'])
        L.append((f'parc-{i + 1:02d}', f))
    L += [('employe', lambda j: employe_(j, C['a']))] + [(f'public-{i + 1}', lambda j, i=i: public_(j, i, C['a'], C['b'], C['c'])) for i in range(3)]
    L += [(f'employe-{ident}-{i + 1}', lambda j, m=m, i=i: metier_(j, m, i)) for ident, m in metiers for i in range(4)]
    return L
