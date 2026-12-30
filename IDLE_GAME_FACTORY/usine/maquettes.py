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
    def __init__(self, concept, plan, complet, format_image):
        self.w, self.h = format_image
        self.s = -math.sin(math.radians(CAMERA[1]))
        self.c = math.cos(math.radians(CAMERA[1]))
        self.inclinaison = math.radians(CAMERA[0])
        if complet:
            zones = plan["zones"]
            x0, x1 = min(q["x0"] for q in zones), max(q["x1"] for q in zones)
            p = plan["parking"]
            z0, z1 = p["z"] - 8, max(q["z1"] for q in zones)
            self.x0, self.z0 = (x0 + x1) / 2, (z0 + z1) / 2
            u, v = zip(*(self.axes(x, z, y) for x in (x0, x1) for z in (z0, z1)
                         for y in (0, max(t["height"] for t in plan["terrains"].values()))))
            largeur = max(max(u) - min(u), (max(v) - min(v)) * self.w / self.h) * 1.15
        else:
            self.x0, self.z0, largeur = carte.cadrage_depart(concept, plan, self.w / self.h)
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


def toit(g, cadre, x, z, l, p, haut, couleur, forme):
    def coins(y):
        return [cadre(x + dx * l / 2, z + dz * p / 2, y)
                for dx, dz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bas, terrasse = coins(0), coins(haut)
    g.polygon(bas, fill=corriger_couleur(couleur, .52))
    for k in (1, 0):
        g.polygon([bas[k], bas[k + 1], terrasse[k + 1], terrasse[k]],
                  fill=corriger_couleur(couleur, .74 if k == 1 else .85))
    if forme == "pignon":
        fa, fb = cadre(x - l / 2, z, haut + l * .12), cadre(x + l / 2, z, haut + l * .12)
        g.polygon([terrasse[0], terrasse[1], fb, fa], fill=couleur)
        g.polygon([terrasse[1], terrasse[2], fb], fill=corriger_couleur(couleur, .82))
        g.line([fa, fb], fill="#e9dcc0", width=1)
    else:
        g.polygon(terrasse, fill=couleur, outline=corriger_couleur(couleur, .82))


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


def essences(composition, teinte):
    """Indications pour la maquette. Les emprises exactes restent calculées par LandscapePlan."""
    if not composition:
        return []
    arbres = {m["id"] for m in lire(BIBLIOTHEQUE, {}).get("modeles", []) if m["strate"] == "arbre"}
    recettes = {r["id"]: r for r in composition.get("recettes", [])}
    tons = [q["tons"][len(q["tons"]) // 2] for q in composition.get("palette", [])
            if q.get("role", "").startswith("feuillage") and q.get("tons")]
    secteurs = []
    for s in composition.get("secteurs", []):
        especes = list(s.get("isoles", []))
        for choix in s.get("recettes", []):
            groupe = recettes.get(choix["m"], {})
            especes.extend(groupe.get("coeur", []))
        liste = [q["m"] for q in especes if q["m"] in arbres]
        secteurs.append((s, liste, tons or [teinte]))
    return secteurs


def scene(concept, plan, complet, composition=None):
    from PIL import Image, ImageDraw, ImageFont

    format_double = tuple(v * 2 for v in FORMAT)
    cadre = Cadrage(concept, plan, complet, format_double)
    ambiance = concept["ambiance"]
    monde = teintes(ambiance)
    sol, arbre, pave, accent, eau = (monde[k] for k in ("sol", "lisiere", "chemin", "accent", "eau"))
    decor = themes.decor(ambiance)
    arbres = set(decor["arbre"] + decor["lisiere"])
    secteurs = essences(composition, arbre)
    orbital = bool(monde.get("dalle"))
    image = Image.new("RGB", format_double, monde["ciel"] if orbital else sol)
    g = ImageDraw.Draw(image)
    r = random.Random(plan["graine"])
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
               if (complet or d["zone"] in (-1, 0)) and (not secteurs or d["zone"] >= 0)]
    if not orbital:
        bois = [(x, z) for x, z, genre, _ in objets if genre == "decor"]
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
                essences_zone, nuances = decor["lisiere"], [arbre]
                if secteurs:
                    _, essences_zone, nuances = min(secteurs, key=lambda a:
                        math.hypot(x - a[0].get("x", 0), z - a[0].get("z", 0)) / max(1, a[0].get("portee", 1)))
                    if not essences_zone:
                        continue
                bois.append((x, z))
                objets.append((x, z, "decor", dict(m=r.choice(essences_zone), s=r.uniform(.55, 1.12),
                                                    teinte=r.choice(nuances) if secteurs else arbre)))

    for x, z, genre, objet in sorted(objets, key=lambda a: cadre(a[0], a[1])[1]):
        u, v = cadre(x, z)
        if u < -w * .25 or u > w * 1.25 or v < -h * .18 or v > h * 1.12:
            continue
        if genre == "voiture":
            j, y = objet
            couleur = monde["voitures"][j % len(monde["voitures"])]
            toit(g, cadre, x, z, 1.27, 2.58, y + .66, couleur, "plat")
        elif genre == "batiment":
            i, t = objet
            l, p, haut = t["width"], t["depth"], t["height"]
            l, p, haut = (l, p, haut * .68) if complet else (l * .83, p * .83, haut * .41)
            type_modele = i["decor3d"]
            if type_modele == traces.GABARIT:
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
            toit(g, cadre, x, z, 3.40, 2.62, 2.33, accent, "plat")
            u, v = cadre(x, z, 2.4)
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
    legende = "Maquette · parc complet" if complet else "Maquette · accueil"
    g.rounded_rectangle((22, 23, 365, 76), 18, fill="#21374a")
    g.text((42, 48), legende, fill="#f5ecd7", anchor="lm", font=ImageFont.load_default(size=25))
    return image.resize(FORMAT, Image.Resampling.LANCZOS)
