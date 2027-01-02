"""Vues de composition à partir de la vraie carte, sans charger les modèles ni Unity."""
import math
import random

from atelier import themes, traces
from atelier.noyau import palette

from . import carte, parking, parkings
from .commun import CAMERA, IDLE, lire

FORMAT = (486, 864)
BIBLIOTHEQUE = IDLE / "KIT_PAYSAGE/bibliotheque.json"
BASSINS = {"bains", "bassin", "vagues", "riviere"}
BATIMENTS_BAS = BASSINS | {"aire", "enclos", "transats", "repos", "boucle"}


class Cadrage:
    def __init__(self, concept, plan, complet, format_image, *, vue=None, niveaux=None):
        self.w, self.h = format_image
        self.s = -math.sin(math.radians(CAMERA[1]))
        self.c = math.cos(math.radians(CAMERA[1]))
        self.inclinaison = math.radians(CAMERA[0])
        if vue is not None:
            self.x0, self.z0, largeur = vue["x"], vue["z"], vue["largeur"]
        elif complet:
            zones = plan["zones"]
            x0, x1 = min(q["x0"] for q in zones), max(q["x1"] for q in zones)
            p = plan["parking"]
            z0, z1 = p["z"] - 8, max(q["z1"] for q in zones)
            self.x0, self.z0 = (x0 + x1) / 2, (z0 + z1) / 2
            u, v = zip(*(self.axes(x, z, y) for x in (x0, x1) for z in (z0, z1)
                         for y in (0, max(t["height"] for t in plan["terrains"].values()))))
            largeur = max(max(u) - min(u), (max(v) - min(v)) * self.w / self.h) * 1.15
        else:
            self.x0, self.z0, largeur = carte.cadrage_depart(concept, plan, self.w / self.h, niveaux=niveaux)
        self.m = self.w / largeur

    def axes(self, x, z, y=0):
        x, z = x - self.x0, z - self.z0
        return (x * self.c + z * self.s,
                (x * -self.s + z * self.c) * math.sin(self.inclinaison) + y * math.cos(self.inclinaison))

    def __call__(self, x, z, y=0):
        u, v = self.axes(x, z, y)
        return self.w / 2 + u * self.m, self.h / 2 - v * self.m


def teintes(ambiance):
    """Les surfaces reprennent Vue.json et l’accent suit le matériau principal Blender."""
    c = themes.couleurs(ambiance)
    nuances = {k: "#" + v for k, v in c["monde"].items() if k in themes.BASE["monde"] or k == "dalle"}
    materiaux = palette.COUL | themes.retouches(ambiance)
    nuances["accent"] = "#" + materiaux.get(c["a"], materiaux["corail"])
    nuances["secondaire"] = "#" + materiaux.get(c["b"], materiaux["turquoise"])
    nuances["voitures"] = ["#" + materiaux[k] for k in ("corail", "bleu", "ivoire", "jaune", "turquoise", "violet")]
    return nuances


def corriger_couleur(couleur, facteur):
    return tuple(round(int(couleur[k:k + 2], 16) * facteur) for k in (1, 3, 5))


def silhouette(g, modele, x, y, r, sol, feuille):
    """Masses de la lisière à l’échelle de la maquette."""
    ombre = corriger_couleur(feuille, .74)
    g.ellipse((x - r, y - .4*r, x + r, y + .4*r), fill=corriger_couleur(sol, .84))
    if modele == "rocher":
        g.ellipse((x - r, y - r, x + r, y), fill="#83919b")
    elif modele in ("sapin", "pin") or modele.startswith(("epicea-", "cypres-")):
        g.polygon([(x - r, y), (x, y - 2.85*r), (x + r, y)], fill=feuille)
        g.polygon([(x - r, y), (x, y - 2.85*r), (x - .12*r, y)], fill=ombre)
    elif modele.startswith("palmier"):
        haut = y - r * (3 if modele == "palmier-haut" else 2.4)
        g.line([(x, y), (x, haut)], fill="#805737", width=max(1, round(.18*r)))
        for k in range(7):
            angle = math.tau * k / 7
            dx, dy = math.cos(angle) * r, math.sin(angle) * r
            g.polygon([(x, haut), (x + .7*dx - .28*dy, haut + .5*dy + .22*dx),
                       (x + 1.4*dx, haut + dy + .26*r), (x + .7*dx + .28*dy, haut + .5*dy - .22*dx)],
                      fill=feuille if k % 2 else ombre)
    else:
        g.ellipse((x - r, y - 2.2*r, x + r, y), fill=ombre)
        g.ellipse((x - .78*r, y - 2.35*r, x + .93*r, y - .67*r), fill=feuille)


def toit(g, cadre, x, z, l, p, haut, couleur, forme, *, pied=0):
    def coins(y):
        return [cadre(x + dx * l / 2, z + dz * p / 2, y)
                for dx, dz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bas, terrasse = coins(pied), coins(haut)
    g.polygon(bas, fill=corriger_couleur(couleur, .52))
    for k in (1, 0):
        g.polygon([bas[k], bas[k + 1], terrasse[k + 1], terrasse[k]],
                  fill=corriger_couleur(couleur, .74 if k == 1 else .85))
    if forme == "pignon":
        fa, fb = cadre(x - l / 2, z, haut + l * .12), cadre(x + l / 2, z, haut + l * .12)
        g.polygon([fa, fb, terrasse[2], terrasse[3]], fill=corriger_couleur(couleur, .92))
        g.polygon([terrasse[0], terrasse[1], fb, fa], fill=couleur)
        g.polygon([terrasse[1], terrasse[2], fb], fill=corriger_couleur(couleur, .82))
        g.line([fa, fb], fill="#e9dcc0", width=1)
    else:
        g.polygon(terrasse, fill=couleur, outline=corriger_couleur(couleur, .82))


def elevation(g, cadre, t, niveau, accent, clair):
    """Montrer la course des pièces verticales. Avant export, seule l’enveloppe est connue."""
    x, z, l, p = t["x"], t["z"], t["width"], t["depth"]
    toit(g, cadre, x, z, l * .83, p * .83, .6, clair, "plat")
    if niveau:
        pieces = [(m["volume"], m["vitesse"]) for m in niveau["mobiles"] if m["sorte"] == "elevation"]
    else:
        h = t["height"]
        pieces = [([[-l/4, 0, -p/4], [l/4, h*.24, p/4]], h*.76)]
    for ((x0, y0, z0), (x1, y1, z1)), course in pieces:
        a, b = x + (x0 + x1) / 2, z + (z0 + z1) / 2
        for dx in (x0, x1):
            g.line([cadre(x + dx, b, y0), cadre(x + dx, b, y0 + course)], fill="#816249", width=2)
        toit(g, cadre, a, b, x1-x0, z1-z0, y1 + course, accent, "plat", pied=y0 + course)


def manege(g, cadre, x, z, rayon, haut, accent, clair):
    contour = [(x + rayon * math.cos(j * math.tau / 12), z + rayon * math.sin(j * math.tau / 12))
               for j in range(12)]
    g.polygon([cadre(a, b) for a, b in contour], fill=clair)
    for a, b in contour[6:]:
        g.line([cadre(a, b), cadre(a, b, haut * .72)], fill=clair, width=3)
    pointe = cadre(x, z, haut)
    for j, (a, b) in enumerate(contour):
        c, d = contour[(j + 1) % len(contour)]
        g.polygon([cadre(a, b, haut * .72), cadre(c, d, haut * .72), pointe],
                  fill=clair if j % 2 else accent)


def chemins_visibles(plan, ouverts, complet):
    if complet:
        return plan["aretes"]
    cout, proches = carte._chemins(plan, 1)
    pk = plan["parking"]
    bouts = {pk["navette"], pk["excursion"], *(t[cle] for t in ouverts for cle in ("door", "leave"))}
    utilises = set()
    for i in bouts.intersection(cout):
        while i != pk["noeud"]:
            avant = min(((cout[j] + d, j) for j, d in proches[i] if cout.get(j, math.inf) < cout[i]))[1]
            utilises.add(frozenset((i, avant)))
            i = avant
    return [e for e in plan["aretes"] if e["zone"] == 0 and frozenset((e["a"], e["b"])) in utilises]


def parc_en_plan(g, cadre, parcelle, lieu, niveau, pk, enrobe, eau, pave):
    """le plan choisi dans la bibliothèque : fosse ou bassin, voies, allées, puis la position des voitures"""
    for w, e, s, n in lieu.fosses(niveau):
        parcelle(pk["x"] + w, pk["x"] + e, pk["z"] + s, pk["z"] + n, eau if lieu.famille == "portuaire" else "#8d8f94")
    places = lieu.donnees(niveau)
    trait = lambda q, large, teinte: g.line([cadre(pk["x"] + q[k], pk["z"] + q[k + 2], q[k + 1]) for k in range(0, len(q), 3)],
                                            fill=teinte, width=max(2, round(cadre.m * large)), joint="curve")
    for p in places:
        trait(p["walk"], 1.2, pave)
    for p in places:
        trait(p["arrive"], 2.6, enrobe)
        trait(p["leave"], 2.6, enrobe)
    return [(p["id"], p["arrive"][-3], p["arrive"][-1], p["arrive"][-2]) for p in places]


def catalogue(composition):
    modeles = lire(BIBLIOTHEQUE, {}).get("modeles", []) + composition.get("locaux", [])
    return {m["id"]: m for m in modeles}


def essences(composition, teinte, *, modeles=None):
    """Mélange indicatif avant import. LandscapePlan reste seul chargé des emplacements."""
    if not composition:
        return []
    arbres = {k for k, m in (modeles or catalogue(composition)).items() if m["strate"] == "arbre"}
    recettes = {r["id"]: r for r in composition.get("recettes", [])}
    tons = [q["tons"][len(q["tons"]) // 2] for q in composition.get("palette", [])
            if q.get("role", "").startswith("feuillage") and q.get("tons")]
    secteurs = []
    for s in composition.get("secteurs", []):
        especes = []

        def ajouter(liste, part):
            total = sum(q.get("poids", 1) for q in liste)
            if total > 0 and part > 0:
                for q in liste:
                    poids = q.get("poids", 1)
                    if q["m"] in arbres and poids > 0:
                        especes.append((q["m"], part * poids / total, q.get("taille", 1)))

        ajouter(s.get("isoles", []), s.get("isole", .15))
        total = sum(q.get("poids", 1) for q in s.get("recettes", []))
        for choix in s.get("recettes", []):
            groupe = recettes.get(choix["m"], {})
            part = s.get("couverture", .6) * choix.get("poids", 1) / (total or 1)
            # LandscapePlan.Trees affecte la lisière au-delà de 58 % du rayon.
            centre = .58 ** 2 if groupe.get("lisiere") else 1
            ajouter(groupe.get("coeur", []), part * centre)
            ajouter(groupe.get("lisiere", []), part * (1 - centre))
        secteurs.append((dict(s, semis=especes), [q[0] for q in especes], tons or [teinte]))
    return secteurs


def plante(modele, x, z, taille, angle):
    # Les dimensions des modèles locaux seront connues dans la revue du lecteur.
    return dict(m=modele["id"], strate=modele["strate"], x=x, z=z, altitude=0, angle=angle,
                s=taille, rayon=modele.get("rayon", 1), hauteur=modele.get("hauteur", 3 if modele["strate"] == "arbre" else 1))


def poses_individuelles(composition, modeles):
    """Les poses d’une recette entière sont résolues dans LandscapePlan, après import."""
    retouches = {e["id"]: e for e in composition.get("retouches", [])}
    for p in composition.get("poses", []):
        if p.get("m") not in modeles:
            continue
        editions = [retouches[k] for k in (p["id"], p["id"] + "#0") if k in retouches]
        if any(e.get("retirer") for e in editions):
            continue
        x = p["x"] + sum(e.get("dx", 0) for e in editions)
        z = p["z"] + sum(e.get("dz", 0) for e in editions)
        angle = p.get("r", 0) + sum(e.get("r", 0) for e in editions)
        yield plante(modeles[p["m"]], x, z, p.get("s", 1), angle)


def devant_office(cadre, objet, office):
    """Intersection possible en projection, sans déduire une occultation du feuillage réel."""
    if objet["strate"] != "arbre":
        return False
    x, y = cadre(objet["x"], objet["z"], objet["altitude"])
    u, v = cadre(office["x"], office["z"])
    r = objet["s"] * objet["rayon"] * cadre.m
    h = objet["s"] * objet["hauteur"] * cadre.m * math.cos(cadre.inclinaison)
    emprise = office["rayon"] * cadre.m
    return y >= v and abs(x - u) < r + emprise and y - h - r < v + emprise


def vegetation(g, cadre, objet, tons, sol, arbre):
    """Silhouette au pied, à l’échelle et à l’altitude relevés. Les matériaux restent indicatifs."""
    m, strate = objet["m"], objet["strate"]
    x, y = cadre(objet["x"], objet["z"], objet["altitude"])
    r = max(1, objet["rayon"] * objet["s"] * cadre.m)
    h = max(1, objet["hauteur"] * objet["s"] * cadre.m * math.cos(cadre.inclinaison))
    angle = math.radians(objet["angle"])
    ombre = corriger_couleur(sol, .84)
    g.ellipse((x - r, y - .42*r, x + r, y + .42*r), fill=ombre)
    if strate == "rocher":
        forme = [(x + r * math.cos(a), y - h/2 + (.4*r + h/2) * math.sin(a))
                 for a in (angle + math.tau*j/6 for j in range(6))]
        roche = tons.get("roche", "#A9A6A0")
        g.polygon(forme, fill=roche)
        g.polygon([forme[0], forme[1], (x, y - h/2)], fill=corriger_couleur(roche, .74))
        return
    if strate != "arbre":
        ton = tons.get("herbe" if strate == "sol" else "feuillage2", arbre)
        g.ellipse((x - r, y - h - r*.4, x + r, y + r*.4), fill=ton)
        return
    role = ("palme" if m.startswith("palmier") else "feuillage3" if m.startswith(("olivier", "tamaris", "bouleau"))
            else "feuillage2" if m.startswith(("epicea", "cypres")) else "feuillage")
    ton = tons.get(role, tons.get("feuillage", arbre))
    fonce = corriger_couleur(ton, .76)
    g.line([(x, y), (x, y - h*.82)], fill=tons.get("tronc", "#875C37"), width=max(1, round(.12*r)))
    if m.startswith(("epicea", "cypres")):
        g.polygon([(x - r, y - .13*h), (x, y - h), (x + r, y - .13*h)], fill=ton)
        g.polygon([(x - r, y - .13*h), (x, y - h), (x - .1*r, y - .13*h)], fill=fonce)
    elif m.startswith("palmier"):
        for j in range(7):
            a = angle + math.tau*j/7
            dx, dy = math.cos(a)*r, math.sin(a)*r
            g.polygon([(x, y - .8*h), (x + .55*dx - .18*dy, y - h + .4*dy + .18*dx),
                       (x + dx, y - .78*h + .72*dy), (x + .55*dx + .18*dy, y - h + .4*dy - .18*dx)],
                      fill=ton if j % 2 else fonce)
    else:
        bas = y - (.61 if m.startswith("pin-parasol") else .28)*h + .42*r
        g.ellipse((x - r, y - h - .35*r, x + r, bas), fill=fonce)
        g.ellipse((x - .78*r, y - h - .42*r, x + r, bas - .4*r), fill=ton)


def scene(concept, plan, complet, composition=None, *, vue=None, plantes=None, niveaux=None, format_image=FORMAT):
    from PIL import Image, ImageDraw, ImageFont

    format_double = tuple(v * 2 for v in format_image)
    cadre = Cadrage(concept, plan, complet, format_double, vue=vue)
    ambiance = concept["ambiance"]
    monde = teintes(ambiance)
    sol, arbre, pave, accent, eau = (monde[k] for k in ("sol", "lisiere", "chemin", "accent", "eau"))
    decor = themes.decor(ambiance)
    arbres = set(decor["arbre"] + decor["lisiere"])
    tons = {p["role"]: "#" + p["tons"][2 if len(p["tons"]) == 4 else 0].lstrip("#")
            for p in (composition or {}).get("palette", []) if p.get("tons")}
    orbital = bool(monde.get("dalle"))
    image = Image.new("RGB", format_double, monde["ciel"] if orbital else sol)
    g = ImageDraw.Draw(image)
    r = random.Random((composition or {}).get("graine", plan["graine"]))
    w, h = format_double
    px = cadre.m
    pk = plan["parking"]
    niveau = 10 if complet else 1
    lieu = parkings.pour(concept)
    ouest, est = lieu.ouest_est(niveau)

    def parcelle(x0, x1, z0, z1, couleur):
        g.polygon([cadre(x0, z0), cadre(x1, z0), cadre(x1, z1), cadre(x0, z1)], fill=couleur)

    if orbital:
        for _ in range(160):
            g.point((r.randrange(w), r.randrange(h)), fill="#b9cada")
        for q in plan["zones"] if complet else plan["zones"][:1]:
            parcelle(q["x0"], q["x1"], q["z0"], q["z1"], sol)

    ouverture = [i for i in concept["installations"] if complet or i.get("ouvert")]
    front = monde["route"]
    if lieu.neuf:
        voitures = parc_en_plan(g, cadre, parcelle, lieu, niveau, pk, front, eau, pave)
    else:
        parcelle(pk["x"] + ouest, pk["x"] + est, pk["z"] - 5.3, pk["z"] + 5.3, front)
        voitures = [(j, x, z, y) for j, x, z, y, _ in parking.places(niveau)]
    parcelle(-pk["demi"], pk["demi"], pk["route"] - carte.DEMI_ROUTE, pk["route"] + carte.DEMI_ROUTE, front)
    for x in range(-int(pk["demi"]), int(pk["demi"]), 4):
        g.line([cadre(x, pk["route"]), cadre(x + 1.5, pk["route"])], fill="#eaddae", width=2)
    pas = pk["x"] + parking.PIETONS
    for k in range(-5, 6):
        z = pk["route"] + k * .52
        parcelle(pas - .76, pas + .76, z - .12, z + .12, "#efe8d5")

    terrains = [plan["terrains"][i["id"]] for i in ouverture]
    segments = []
    for e in chemins_visibles(plan, terrains, complet):
        a, b = ((plan["noeuds"][e[cle]]["x"], plan["noeuds"][e[cle]]["z"]) for cle in ("a", "b"))
        segments.append((a, b, e["width"]))
        g.line([cadre(*a), cadre(*b)], fill=pave, width=max(1, round(px * e["width"] * .76)))
    for i in ouverture:
        t = plan["terrains"][i["id"]]
        parcelle(t["x"] - t["width"] / 2, t["x"] + t["width"] / 2, t["front"] - t["cour"], t["front"], pave)

    objets = [(t["x"], t["z"], "batiment", (i, t)) for i in ouverture for t in (plan["terrains"][i["id"]],)]
    objets += [(pk["x"] + x, pk["z"] + z, "voiture", (j, y))
               for j, x, z, y in voitures if y < 1 and j % 4 != 0]
    objets += [(d["x"], d["z"], "decor", d) for d in plan["decor"]
               if (complet or d["zone"] in (-1, 0)) and (not composition or d["zone"] >= 0)]
    if plantes is not None:
        objets += [(p["x"], p["z"], "plante", p) for p in plantes]
    elif not orbital:
        modeles = catalogue(composition) if composition else {}
        secteurs = essences(composition, arbre, modeles=modeles)
        if composition:
            objets += [(p["x"], p["z"], "plante", p) for p in poses_individuelles(composition, modeles)]
        bois = [(x, z) for x, z, genre, _ in objets if genre in ("decor", "plante")]
        offices = [o for _, _, genre, o in objets if genre == "decor" and o["m"] == "point-information"]
        zone = plan["zones"][-1]
        for _ in range(220):
            x = r.uniform(cadre.x0 - w / px * .72, cadre.x0 + w / px * .72)
            z = r.uniform(pk["route"] + carte.DEMI_ROUTE + 2, zone["z1"] + 8)
            if any(t["x"] - t["width"] / 2 - 1 < x < t["x"] + t["width"] / 2 + 1
                   and t["front"] - t["cour"] - 1 < z < t["z"] + t["depth"] / 2 + 1 for t in terrains):
                continue
            if any(carte.distance_segment(x, z, *a, *b) < larg / 2 + 1.1 for a, b, larg in segments):
                continue
            if all(math.hypot(x - a, z - b) >= 1.85 for a, b in bois):
                if secteurs:
                    s, _, _ = min(secteurs, key=lambda a:
                        math.hypot(x - a[0].get("x", 0), z - a[0].get("z", 0)) / max(1, a[0].get("portee", 30)))
                    choix = s["semis"]
                    if not choix or r.random() >= sum(q[1] for q in choix):
                        continue
                    if any(math.hypot(x - p["x"], z - p["z"]) < p.get("rayon", 4)
                           for p in composition.get("reserves", [])):
                        continue
                    modele, _, facteur = r.choices(choix, weights=[q[1] for q in choix])[0]
                    taille = facteur * r.uniform(s.get("tailleMin", .85), s.get("tailleMax", 1.15))
                    objet = plante(modeles[modele], x, z, taille, r.uniform(0, 360))
                    if any(math.hypot(x - o["x"], z - o["z"]) < o["rayon"] + taille * objet["rayon"]
                           or devant_office(cadre, objet, o)
                           for o in offices):
                        continue
                    objets.append((x, z, "plante", objet))
                elif not composition:
                    objet = dict(m=r.choice(decor["lisiere"]), s=r.uniform(.55, 1.12), teinte=arbre)
                    objets.append((x, z, "decor", objet))
                bois.append((x, z))

    for x, z, genre, objet in sorted(objets, key=lambda a: cadre(a[0], a[1])[1]):
        u, v = cadre(x, z)
        if u < -w * .25 or u > w * 1.25 or v < -h * .18 or v > h * 1.12:
            continue
        if genre == "plante":
            vegetation(g, cadre, objet, tons, sol, arbre)
        elif genre == "voiture":
            j, y = objet
            couleur = monde["voitures"][j % len(monde["voitures"])]
            toit(g, cadre, x, z, 1.27, 2.58, y + .66, couleur, "plat")
        elif genre == "batiment":
            i, t = objet
            l, p, haut = t["width"], t["depth"], t["height"]
            l, p, haut = (l, p, haut * .68) if complet else (l * .83, p * .83, haut * .41)
            type_modele = i["decor3d"]
            if i.get("mouvement") == "elevation":
                elevation(g, cadre, t, (niveaux or {}).get(i["id"]), accent, "#eddbb6")
            elif type_modele == traces.GABARIT:
                n = 5 if complet else 1
                ligne = [cadre(x + a, z + b, y) for a, b, y in traces.points(i, n)]
                g.line(ligne, fill=accent, width=max(2, round(px * 1.05)), joint="curve")
                for a, b, y in traces.points(i, n)[2:-2]:
                    g.line([cadre(x + a, z + b), cadre(x + a, z + b, y)], fill="#816249", width=2)
            elif type_modele in BATIMENTS_BAS:
                toit(g, cadre, x, z, l, p, .6, eau if type_modele in BASSINS else monde["secondaire"], "plat")
            elif type_modele == "manege":
                manege(g, cadre, x, z, min(l, p) * .46, haut, accent, "#eddbb6")
            else:
                toit(g, cadre, x, z, l, p, haut, accent if i["role"] in ("activity", "entrance") else monde["secondaire"], "pignon")
        elif objet["m"] == "point-information":
            l, p, h = carte.OFFICE
            toit(g, cadre, x, z, l * .92, p * .84, h * .6, accent, "pignon")
            u, v = cadre(x, z - p * .42, h * .8)
            g.ellipse((u - 12, v - 12, u + 12, v + 12), fill="#f3ead4")
            g.text((u, v), "i", fill="#213a45", font=ImageFont.load_default(size=17), anchor="mm")
        elif "teinte" in objet or objet["m"] in arbres:
            silhouette(g, objet["m"], u, v, max(3, px * objet["s"]), sol, objet.get("teinte", arbre))

    g.rounded_rectangle((w - 253, 22, w - 24, 93), 28, fill="#fbf4df")
    for cx, couleur in ((w - 213, "#3ab6bc"), (w - 109, "#e0a544")):
        g.ellipse((cx - 15, 42, cx + 15, 72), fill=couleur)
        g.line((cx + 33, 57, cx + 55, 57), fill="#253b47", width=4)
    for x, largeur, etiquette, fond in ((w - 415, 143, "Carnet", "#fbf4df"), (w - 261, 143, "Parc", "#d4ebe6"),
                                        (w - 107, 81, "=", "#fbf4df")):
        g.rounded_rectangle((x, h - 112, x + largeur, h - 33), 22, fill=fond)
        g.text((x + largeur / 2, h - 73), etiquette, fill="#243845", font=ImageFont.load_default(size=25), anchor="mm")
    legende = ("Vue" if vue else "Maquette") + (" · parc complet" if complet else " · accueil")
    g.rounded_rectangle((22, 23, 365, 76), 18, fill="#21374a")
    g.text((42, 48), legende, fill="#f5ecd7", anchor="lm", font=ImageFont.load_default(size=25))
    return image.resize(format_image, Image.Resampling.LANCZOS)
