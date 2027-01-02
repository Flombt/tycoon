"""Choix et personnalisation du parking d'un jeu : thème, relief, place disponible, visiteurs attendus.

Le choix est calculé, expliqué et figé : même concept, même parking. Rien n'est tiré au hasard d'une production à l'autre."""
import re
import unicodedata
import zlib

from atelier import themes

from . import catalogue

RELIEFS = ("plat", "pente", "ville", "littoral", "espace")

# mots du concept -> relief et familles. Un mot compte une fois, le titre et le thème comptent double.
RELIEF = {
    "pente": "montagne montagnes ski alpin alpage sommet col cimes falaise escalade refuge glacier volcan colline vignoble canyon ravin neige piste pistes chamois",
    "littoral": "port plage mer ocean marin marine bateau bateaux voilier phare ile lagon aquatique croisiere pirate pirates crique quai digue surf aquarium peche",
    "ville": "ville urbain metropole gare musee centre galerie theatre cinema stade casino quartier rue boulevard aeroport hotel historique",
    "espace": "espace spatial orbital orbite station astronaute lunaire lune galaxie cosmos cosmique etoile planete martien",
}
FAMILLE = {
    "etendu": "foire fete foraine cirque festival kermesse outlet stade zoo safari drive marche chapiteau attractions ferme",
    "souterrain": "musee historique ville centre galerie jardin chateau opera grotte mine catacombe souterrain crypte",
    "etages": "ville urbain metropole gare aeroport stade cinema centre commercial tour casino gratte",
    "terrasses": "vignoble colline provence toscane temple antique romain grec olivier restanque jardin thermes bains japonais zen",
    "montagnard": "montagne ski alpin alpage sommet col cimes escalade refuge glacier neige via ferrata chamois canyon volcan",
    "portuaire": "port plage mer ocean marin bateau voilier phare ile lagon aquatique croisiere pirate digue peche surf",
    "futuriste": "futur futuriste robot robots cyber neon hologramme laser science laboratoire technologie arcade virtuel",
    "orbital": "espace spatial orbital orbite station astronaute lunaire galaxie cosmos planete martien",
    "vegetalise": "foret jardin nature zoo safari serre botanique papillon ferme verger potager jungle bois clairiere animaux ecologique",
}
# ce qu'un relief accepte : 1 = chez lui, 0 = possible, absent = refusé
ACCORD = {
    "plat": dict(etendu=1, vegetalise=1, futuriste=1, etages=.5, souterrain=.4, portuaire=-.6, terrasses=-.3),
    "pente": dict(montagnard=1, terrasses=1, vegetalise=.1, souterrain=0, etages=-.2),
    "ville": dict(souterrain=1, etages=1, futuriste=.4, etendu=0, vegetalise=.2, terrasses=-.2),
    "littoral": dict(portuaire=1, etendu=.2, terrasses=.2, vegetalise=.1, etages=0, futuriste=0),
    "espace": dict(orbital=1),
}
CONNUES = ("cypres", "sapin", "palmier", "cactus", "feuillu", "boule")
MILIEUX = {"mediterranee": ["cypres", "feuillu"], "neige": ["sapin"], "montagne": ["sapin"], "lagon": ["palmier"], "desert": ["palmier", "cactus"]}
ESSENCES = {"pente": "sapin", "littoral": "palmier", "ville": "boule", "plat": "feuillu", "espace": "cristal"}
MATIERES = {"etendu": ("bois", "pierre", "metal"), "souterrain": ("beton", "pierre"), "etages": ("beton", "metal", "bois"), "terrasses": ("pierre", "brique"),
            "montagnard": ("bois", "pierre"), "portuaire": ("bois", "metal"), "futuriste": ("coque", "metal"), "orbital": ("coque", "metal"), "vegetalise": ("bois", "pierre")}


def mots(texte):
    t = unicodedata.normalize("NFD", str(texte).lower())
    return re.findall(r"[a-z]+", "".join(q for q in t if not unicodedata.combining(q)))


def _score(poids, lexique):
    voulus = set(lexique.split())
    return sum(p for m, p in poids.items() if m in voulus or m.endswith("s") and m[:-1] in voulus)


def lire(concept):
    """ce que le concept dit du terrain ; `parking.terrain` l'emporte sur les mots"""
    poids = {}
    for texte, p in ((concept.get("titre", ""), 2), (concept.get("theme", ""), 2), (concept.get("univers", ""), 1),
                     (" ".join(z.get("titre", "") for z in concept.get("zones", [])), .5), (" ".join(i.get("titre", "") for i in concept.get("installations", [])), .25)):
        for m in set(mots(texte)):
            poids[m] = max(poids.get(m, 0), p)
    t = dict(concept.get("parking", {}).get("terrain") or {})
    if "relief" not in t:
        if (concept.get("ambiance", {}).get("monde") or {}).get("dalle"):
            t["relief"] = "espace"
        else:
            r = {k: _score(poids, v) for k, v in RELIEF.items()}
            haut = max(r, key=r.get)
            t["relief"] = haut if r[haut] >= 1 and (haut != "espace" or r[haut] >= 2) else "plat"
    t.setdefault("largeur", 62)
    t.setdefault("profondeur", 46)
    from ..assemblage import affluence
    visiteurs = t.pop("visiteurs", None) or concept.get("ambiance", {}).get("visiteurs") or affluence(concept)
    return poids, t, visiteurs


def besoin(visiteurs):
    """places utiles au dixième niveau : environ trois visiteurs par voiture, la navette amène les autres"""
    return max(30, min(48, round(12 + visiteurs / 7)))


def defauts_terrain(t):
    d = []
    if not isinstance(t, dict):
        return ["parking.terrain : un objet { relief, largeur, profondeur, visiteurs }"]
    for k in t:
        if k not in ("relief", "largeur", "profondeur", "visiteurs"):
            d.append(f"parking.terrain : clé inconnue « {k} »")
    if t.get("relief", "plat") not in RELIEFS:
        d.append(f"parking.terrain.relief : choisir parmi {', '.join(RELIEFS)}")
    for k, a, b in (("largeur", 32, 90), ("profondeur", 23, 60), ("visiteurs", 40, 400)):
        if k in t and not (isinstance(t[k], (int, float)) and a <= t[k] <= b):
            d.append(f"parking.terrain.{k} : entre {a} et {b}")
    return d


def classer(concept, deja=()):
    """toutes les configurations, de la meilleure à la moins bonne : [(note, ref, taille, raisons)], puis les refus motivés"""
    poids, t, visiteurs = lire(concept)
    relief, faut = t["relief"], besoin(visiteurs)
    dit = 9 if concept.get("parking", {}).get("terrain", {}).get("relief") else 4        # un relief annoncé pèse plus que les mots du thème
    graine = zlib.crc32(concept["id"].encode())
    bons, refus = [], []
    for ref in catalogue.CONFIGS:
        fam = ref.split("/")[0]
        if fam not in ACCORD[relief]:
            refus.append((ref, f"une famille « {fam} » ne va pas sur un terrain « {relief} »"))
            continue
        # la plus petite taille qui suffit ; si elle déborde du terrain, on refuse plutôt que d'empiéter
        choix = None
        for taille in catalogue.TAILLES:
            m = catalogue.mesures(ref, taille)
            tient = m["largeur"] <= t["largeur"] and m["profondeur"] <= t["profondeur"]
            if tient:
                choix = taille, m
            if not tient or m["places"] >= faut:
                break
        if choix is None:
            refus.append((ref, f"il lui faut {m['largeur']:.0f} × {m['profondeur']:.0f} m, le terrain fait {t['largeur']:.0f} × {t['profondeur']:.0f} m"))
            continue
        taille, m = choix
        if m["places"] < .7 * faut:
            refus.append((ref, f"{m['places']} places au mieux, il en faut environ {faut}"))
            continue
        theme = min(3, _score(poids, FAMILLE[fam]))
        etroit = max(0, 46 - t["largeur"]) / 14
        note = 3 * theme + dit * ACCORD[relief][fam] + 3 * min(1, m["places"] / faut)
        note -= m["largeur"] * m["profondeur"] / 900                                  # à service égal, le moins de sol possible
        note += etroit * 2 * (m["hauteur"] > 2 or m["creux"] < -1) * (fam in ("etages", "souterrain"))      # terrain serré : on empile
        note += ((graine >> 3) ^ zlib.crc32(ref.encode())) % 1000 / 1000 * 1.2           # départage stable, propre à chaque jeu
        vus = list(deja).count(ref)
        note -= 1.6 * vus + .5 * sum(x.split("/")[0] == fam for x in deja)
        raisons = [f"terrain {relief}", f"{m['places']} places pour environ {visiteurs} visiteurs", f"{m['largeur']:.0f} × {m['profondeur']:.0f} m sur {t['largeur']:.0f} × {t['profondeur']:.0f} m"]
        if theme:
            raisons.insert(0, "accordé au thème")
        if vus:
            raisons.append(f"déjà pris par {vus} jeu(x), donc moins bien noté")
        bons.append((round(note, 2), ref, taille, raisons))
    bons.sort(key=lambda q: (-q[0], q[1]))
    return bons, refus


def style(concept, ref):
    """ce qui rend deux jeux différents avec le même plan : arbres, matière, couverture, rythme des plantations"""
    _, t, _ = lire(concept)
    g = zlib.crc32((concept["id"] + ref).encode())
    fam = ref.split("/")[0]
    M = MATIERES[fam]
    essence = {"montagnard": "sapin", "orbital": "cristal", "futuriste": "boule", "terrasses": "cypres"}.get(fam) or ESSENCES[t["relief"]]
    if fam not in ("orbital", "futuriste"):      # les arbres du parking sont ceux du parc : pas de sapins dans un canyon
        a = concept.get("ambiance", {})
        # Le décor écrit pour ce jeu, puis son milieu, puis sa palette : des sapins ont poussé autour d'un parking provençal.
        semes = [e for e in (a.get("decor") or {}).get("arbre") or [] if isinstance(e, str)]
        # Une essence inventée pour le jeu n'a pas d'équivalent ici : garder celles que le parc plante vraiment, sinon un feuillu.
        semes = [e for e in semes if e in CONNUES] or ["feuillu"] * bool(semes)
        arbres = list(dict.fromkeys(semes)) or MILIEUX.get(a.get("paysage")) or themes.couleurs(a)["arbres"]
        if (a.get("palette") or semes or a.get("paysage")) and essence not in arbres:
            essence = "/".join(arbres)      # plusieurs espèces : elles se mélangent
    return dict(graine=g % 100000, essence=essence, matiere=M[g // 7 % len(M)], couleurs="".join(("abc", "bca", "cab")[g // 31 % 3]),
                abri=("voile", "pergola", "panneau")[g // 101 % 3])


def choisir(concept, deja=()):
    """le parking d'un jeu, avec la raison du choix et les deux suivants"""
    p = concept.get("parking", {})
    if p.get("modele"):
        ref, taille = p["modele"], p.get("taille", "moyen")
        r = dict(modele=ref, taille=taille, raisons=["demandé dans le concept"], ensuite=[])
    else:
        bons, refus = classer(concept, deja)
        if not bons:
            from ..commun import Refus
            raise Refus("Aucun parking ne tient sur ce terrain", [f"{a} : {b}" for a, b in refus[:8]])
        note, ref, taille, raisons = bons[0]
        r = dict(modele=ref, taille=taille, note=note, raisons=raisons, ensuite=[dict(modele=b, taille=c, note=a) for a, b, c, _ in bons[1:4]])
    if ref != "classique":
        r["style"] = style(concept, ref)
    return r


def defauts(p):
    """contrôle des champs facultatifs de `parking` dans le concept"""
    d = []
    if "modele" in p and p["modele"] != "classique" and p["modele"] not in catalogue.CONFIGS:
        d.append(f"parking.modele inconnu ({p['modele']}) : « classique » ou un nom de « python -m usine parkings »")
    if "taille" in p and p["taille"] not in catalogue.TAILLES:
        d.append(f"parking.taille : {', '.join(catalogue.TAILLES)}")
    return d + (defauts_terrain(p["terrain"]) if "terrain" in p else [])
