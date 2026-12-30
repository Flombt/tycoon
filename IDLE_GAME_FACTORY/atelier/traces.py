"""Tracés en mètres partagés par le concept, la prévisualisation et Blender."""
GABARIT = "parcours-personnalise"
FAMILLES = ("passerelle", "descente")
LIMITES = {"largeur": (.56, .88), "profondeur": (.48, .88), "relief": (.14, .72)}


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
