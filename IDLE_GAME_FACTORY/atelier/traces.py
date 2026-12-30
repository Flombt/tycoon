"""Tracés partagés par le concept, la prévisualisation et Blender."""
from math import hypot


GABARIT = "parcours-personnalise"
FAMILLES = ("passerelle", "descente")
LIMITES = {"largeur": (.56, .88), "profondeur": (.48, .88), "relief": (.14, .72)}


def insigne(motif):
    """Contour simple (x, z) ramené dans le disque unité, rôles du fond et de la face."""
    if not isinstance(motif, dict) or set(motif) - {"contour", "fond", "face"}:
        raise ValueError("motif · indiquer contour et éventuellement fond et face")
    fond, face = motif.get("fond", "nuit"), motif.get("face", "c")
    roles = ("a", "b", "c", "nuit", "bo", "bm", "bs", "toit", "toitj", "pave")
    if fond not in roles or face not in roles or fond == face:
        raise ValueError("motif · deux rôles de couleur distincts parmi " + ", ".join(roles))
    points = motif.get("contour")
    if not isinstance(points, list) or not 3 <= len(points) <= 49 or any(
            not isinstance(p, list) or len(p) != 2 or
            any(type(v) not in (int, float) or not -1e6 <= v <= 1e6 for v in p) for p in points):
        raise ValueError("motif.contour · donner 3 à 48 points [x, z] entre −1 000 000 et 1 000 000")
    if points[0] == points[-1]:
        points = points[:-1]
    if not 3 <= len(points) <= 48:
        raise ValueError("motif.contour · 3 à 48 sommets hors fermeture")
    x0, z0 = ((min(axe) + max(axe)) / 2 for axe in zip(*points))
    rayon = max(hypot(x - x0, z - z0) for x, z in points)
    if rayon == 0:
        raise ValueError("motif.contour · sommets confondus")
    # L'ordre de dessin, l'origine et l'unité d'un même logo ne créent pas une vitrine distincte.
    # Un arrondi avant l'épreuve d'intersection peut décoller un sommet posé sur une arête.
    contour = [((x - x0) / rayon, (z - z0) / rayon) for x, z in points]
    def orientation(a, b, p):
        determinant = (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
        return 0 if abs(determinant) <= 1e-6 else determinant

    def croise(a, b, c, d):
        for axe in (0, 1):
            if max(a[axe], b[axe]) < min(c[axe], d[axe]) or max(c[axe], d[axe]) < min(a[axe], b[axe]):
                return False
        return orientation(a, b, c) * orientation(a, b, d) <= 0 and orientation(c, d, a) * orientation(c, d, b) <= 0

    # L’arrondi peut aussi aplatir un triangle ou refermer un passage.
    # Contrôler le tracé fourni, puis les sommets qui seront extrudés.
    arrondi = [(round(x, 6), round(z, 6)) for x, z in contour]
    for version in (contour, arrondi):
        if len(set(version)) != len(version):
            raise ValueError("motif.contour · sommet répété")
        bords = list(zip(version, version[1:] + version[:1]))
        for k, (a, b) in enumerate(bords):
            if orientation(version[k - 1], a, b) == 0:
                raise ValueError("motif.contour · retirer les sommets alignés ou le retour sur une arête")
            for c, d in bords[k + 2:]:
                if a != d and croise(a, b, c, d):
                    raise ValueError("motif.contour · deux arêtes se touchent ou se croisent")
    if sum(x * v - z * u for (x, z), (u, v) in bords) < 0:
        arrondi.reverse()
    debut = arrondi.index(min(arrondi))
    return tuple(arrondi[debut:] + arrondi[:debut]), fond, face


def reglages(famille):
    hauteurs = (.19, .27, .35, .43, .52) if famille == "passerelle" else (.26, .36, .46, .57, .70)
    return {"famille": famille, "niveaux": [
        {"largeur": largeur, "profondeur": profondeur, "relief": hauteur}
        for largeur, profondeur, hauteur in zip(
            (.57, .62, .68, .75, .84), (.49, .57, .66, .75, .86), hauteurs)
    ]}


def verifier(i):
    erreurs = []
    parcours = i.get("parcours")
    if not isinstance(parcours, dict) or parcours.get("famille") not in FAMILLES:
        return ["parcours.famille doit être passerelle ou descente"]
    niveaux = parcours.get("niveaux")
    if not isinstance(niveaux, list) or len(niveaux) != 5 or len(i.get("paliers", [])) != 5:
        return ["le tracé doit comporter cinq niveaux et cinq paliers"]
    if i.get("role") != "activity" or i.get("mode") != "circuit":
        erreurs.append("le parcours s’applique à une activité de mode circuit")
    largeur, profondeur = i.get("emprise", (0, 0))
    if largeur < 11 or profondeur < 9 or i.get("hauteur", 0) < 3:
        erreurs.append("prévoir une emprise d’au moins 11 × 9 m et 3 m de hauteur")
    if any(p.get("voies", 1) != 1 for p in i["paliers"]):
        erreurs.append("le parcours partage un tracé unique entre tous ses visiteurs (voies = 1)")
    for n, niveau in enumerate(niveaux, 1):
        for cle, (mini, maxi) in LIMITES.items():
            valeur = niveau.get(cle) if isinstance(niveau, dict) else None
            if type(valeur) not in (int, float) or not mini <= valeur <= maxi:
                erreurs.append(f"tracé N{n} · {cle} doit être compris entre {mini} et {maxi}")
    return erreurs


def points(i, n):
    """Points directeurs (x, y, hauteur), façade sur −Y."""
    largeur, profondeur = i["emprise"]
    parcours = i["parcours"]
    q = parcours["niveaux"][n - 1]
    a = min(largeur * q["largeur"] / 2, largeur / 2 - 1.2)
    avant = -profondeur / 2 + .75
    fond = min(avant + (profondeur - 1.5) * q["profondeur"], profondeur / 2 - 1.05)
    longueur = fond - avant
    descente = parcours["famille"] == "descente"
    haut = min(i["hauteur"] * q["relief"], longueur * (.63 if descente else .38))
    z = .16
    return [
        (-largeur / 4, avant, z),
        (-a, avant + longueur * .27, haut * .30),
        (-a, avant + longueur * .78, haut * .87),
        (-a * .62, fond, haut),
        (a * .16, fond, haut * (.90 if descente else .95)),
        (a, avant + longueur * .74, haut * (.46 if descente else .83)),
        (a, avant + longueur * .29, haut * .19),
        (largeur / 4, avant, z),
    ]
