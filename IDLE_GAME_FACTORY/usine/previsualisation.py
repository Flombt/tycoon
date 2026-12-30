"""Dossier de conception produit après le plan, avant tout modèle Blender."""
import hashlib
import json
import tempfile
from pathlib import Path

from atelier import themes, traces
from atelier.noyau import palette

from . import carte, commun, maquettes
from .commun import Refus, ecrire, empreinte, lire

DOSSIER = "previsualisation"
CADRES = ("accueil", "parc")


def paysage(fabrique):
    """Le projet retouché prend le relais de la recette initiale."""
    jeu = fabrique.parent / "Assets/Jeu/Donnees/Paysage.json"
    return lire(jeu if jeu.is_file() else fabrique / "Paysage.json", {})


def cle(fabrique):
    base = empreinte(fabrique / "concept.json", fabrique / "carte.json",
                     __file__, maquettes.__file__, carte.__file__, commun.__file__, traces.__file__,
                     themes.__file__, palette.__file__)
    conf = paysage(fabrique)
    if not conf:
        return base
    # Une réécriture du même JSON à l'installation ne change pas la composition.
    source = base + empreinte(maquettes.BIBLIOTHEQUE) + json.dumps(conf, sort_keys=True)
    return hashlib.sha256(source.encode()).hexdigest()[:16]


def risques_cadrage(concept, plan):
    """Alerte de composition sur les volumes maximaux. Seul le lecteur montre le niveau ouvert."""
    cadre = maquettes.Cadrage(concept, plan, False, maquettes.FORMAT)
    # Le recadrage couvre tous les volumes, même un pavillon situé par erreur
    # à un kilomètre. Alerter aussi sur la perte d'échelle dans le portrait.
    # À 9 pixels par mètre, un visiteur de 1,55 m mesure encore environ 10 px.
    trop_loin = cadre.m < 9
    for i in concept["installations"]:
        if not i.get("ouvert"):
            continue
        t = plan["terrains"][i["id"]]
        # En projection orthographique, le bord le plus haut vient de la face supérieure.
        sommet = min(cadre(t["x"] + dx * t["width"], t["z"] + dz * t["depth"], t["height"])[1]
                     for dx in (-.5, .5) for dz in (-.5, .5))
        if sommet < 0:
            yield f"- `{i['id']}` dépasse le haut du cadre de {-sommet:.1f} px à {t['height']} m."
        elif sommet < cadre.h * .09:
            yield f"- `{i['id']}` entre dans la bande des compteurs à {t['height']} m."
        elif trop_loin:
            pied = cadre(t["x"], t["z"])[1]
            if (pied - sommet) * 9 / cadre.m > cadre.h * .795:
                yield f"- `{i['id']}` dépasse la hauteur utile à l’échelle de lecture des visiteurs."
    info = next((o for o in plan["decor"] if o["m"] == "point-information" and o["zone"] == 0), None)
    if info is None:
        yield "- Aucun emplacement pour le point d’information à l’accueil."
    else:
        marge = carte.marge_laterale(carte.cadrage_depart(concept, plan), info["x"], info["z"], info["rayon"]) * cadre.m
        if marge < 0:
            yield f"- La réserve du point d’information dépasse du cadre de {-marge:.1f} px sur le côté."
        elif trop_loin:
            sans_office = dict(plan, decor=[o for o in plan["decor"] if o is not info])
            naturel = carte.cadrage_depart(concept, sans_office)
            if carte.marge_laterale(naturel, info["x"], info["z"], info["rayon"]) < 0:
                yield "- La réserve du point d’information impose un recul qui réduit trop les visiteurs."


def verifier_orientation(cadre):
    """Comparer deux repères de même altitude sur l’axe du parc, même si le manège est décalé."""
    x0, y0 = cadre(0, 0)
    x1, y1 = cadre(0, 10)
    # Sur les PNG, Y diminue quand on monte. Dans le viewport Unity, Y augmente.
    if not (x1 > x0 and y1 < y0):
        raise Refus("Sens de la caméra incorrect", [
            "Depuis l’entrée, la profondeur du parc (+Z) doit monter vers le haut à droite comme dans Snowlift.",
            f"Déplacement dans la maquette · Δx {x1-x0:.1f} px, Δy {y1-y0:.1f} px. Vérifier la rotation de −11,5°.",
        ])


def direction(concept, plan, composition=None):
    lignes = [
        f"# Vues cibles · {concept['titre']}", "",
        concept["univers"], "",
        "Le [plan d’implantation](plan.svg) fixe les emprises avant modélisation. "
        "X va vers l’est, Z vers le nord. Les façades et les files sont côté sud.",
        "Les contours du plan correspondent aux emprises maximales. La carte de départ ne montre que les lieux ouverts.",
        "Le plan est technique. Les PNG donnent le cadrage et les volumes à retrouver en jeu.", "",
        "| Installation | Quartier | x, z en m | Emprise en m | Hauteur max. | Au départ |",
        "| --- | --- | --- | --- | --- | --- |",
    ]
    for i in concept["installations"]:
        t = plan["terrains"][i["id"]]
        titre = i["titre"].replace("|", "¦")
        lignes.append(f"| {titre} (`{i['id']}`) | {t['zone'] + 1} | {t['x']}, {t['z']} | "
                      f"{t['width']} × {t['depth']} | {t['height']} m | {'Ouvert' if i.get('ouvert') else 'Fermé'} |")
    pk = plan["parking"]
    teintes = maquettes.teintes(concept["ambiance"])
    lignes.extend(["", "Teintes de référence · " + " · ".join(
        f"{cle} `{teintes[cle]}`" for cle in ("sol", "chemin", "route", "lisiere", "accent", "secondaire"))])
    if composition:
        lignes.extend(["", "## Paysage du projet", "",
                       "Les silhouettes de la maquette indiquent les essences et les teintes par secteur. "
                       "Contrôler le placement et les dégagements dans le lecteur avec le scénario du kit.", ""])
        for s in composition.get("secteurs", []):
            recettes = ", ".join(q["m"] for q in s.get("recettes", []))
            lignes.append(f"- {s.get('nom') or s['id']} · ({s.get('x', 0)}, {s.get('z', 0)}) · {recettes}")
    risques = list(risques_cadrage(concept, plan))
    if risques:
        lignes.extend(["", "## Cadrage à vérifier", "",
                       "Projection de l’enveloppe maximale en 486 × 864. Vérifier la silhouette du niveau "
                       "réellement ouvert dans le lecteur avant de recadrer.", "", *risques])
    lignes.extend([
        "",
        f"L’arrivée est en bas de l’image. Le parking est centré en ({pk['x']}, {pk['z']}) et la route en Z = {pk['route']}.",
        "Comme dans Snowlift, le parc monte vers le haut à droite. En portrait, garder la projection orthographique "
        "à 46° d’inclinaison et −11,5° de rotation. À X et altitude constants, un point plus loin en +Z "
        "doit apparaître plus haut et plus à droite, du départ au parc développé. Les attractions peuvent rester latérales.",
        "", "## Images provisoires à produire", "",
        "Utilise de préférence les deux maquettes existantes comme images de composition. Garde le cadrage "
        "portrait 486 × 864, la caméra 2,5D, la palette du lieu, les emprises et le sens des circulations. "
        "Affirme les silhouettes, les matières, le décor et l’échelle des visiteurs. La carte centrale doit rester lisible.",
        "",
        "- [Accueil](accueil.png). Montrer le parking habité, ses marquages, le passage, les guichets, l’office, "
        "l’activité en volume et son service payant distinct. Installer bancs, luminaires et plantations hors des trajets. "
        "Laisser les extensions dans le paysage et les commandes dégagées.",
        "- [Parc développé](parc.png). Reprendre le même univers, montrer les quartiers ouverts et la vedette visible à distance. "
        "Rendre les protections, accès et appuis compatibles avec les tracés du plan.",
        "",
        "Si un générateur d’images est disponible, fournis-lui ce brief, le plan et la maquette de la vue. "
        "Garde les illustrations qui respectent l’implantation et dont les volumes sont réalisables. "
        "Joins-les avec `usine previsualiser --illustration-accueil` et/ou `--illustration-parc`."
    ])
    vedettes = [i for i in concept["installations"] if i.get("vedette")]
    for i in vedettes:
        titre = i["titre"]
        evolution = " → ".join(p["apport"] for p in i["paliers"])
        lignes.extend(["", f"**{titre}** · {evolution}"])
    return "\n".join(lignes) + "\n"


def sauvegarder_illustration(source, destination):
    from PIL import Image, ImageOps

    try:
        with Image.open(source, formats=("PNG", "JPEG", "WEBP")) as img:
            img = ImageOps.exif_transpose(img)
            if not .48 <= img.width / img.height <= .65:
                raise Refus("Illustration à recadrer en portrait", [str(source)])
            ImageOps.pad(img.convert("RGB"), maquettes.FORMAT, Image.Resampling.LANCZOS,
                         color="#21374a").save(destination)
    except (OSError, Image.DecompressionBombError) as e:
        raise Refus("Illustration illisible", [f"{source} · {e}"]) from e


def generer(production, illustrations):
    try:
        from PIL import ImageFont
        ImageFont.load_default(size=17)
    except (ImportError, TypeError) as e:
        raise Refus("Pillow est nécessaire pour les maquettes PNG",
                    ["Installer avec python -m pip install 'Pillow>=10.1'."]) from e
    plan = lire(production.f / "carte.json")
    composition = paysage(production.f)
    empreinte_carte = cle(production.f)
    sortie = production.f / DOSSIER
    sortie.mkdir(exist_ok=True)
    ancien = lire(sortie / "vues.json", {})
    pieces = dict(ancien.get("illustrations", {})) if ancien.get("cle") == empreinte_carte else {}
    with tempfile.TemporaryDirectory(dir=sortie, prefix="vues-") as temporaire:
        tmp = Path(temporaire)
        carte.dessin(plan, tmp / "plan.svg", production.concept)
        (tmp / "direction.md").write_text(direction(production.concept, plan, composition), encoding="utf-8")
        for cadre in CADRES:
            verifier_orientation(maquettes.Cadrage(production.concept, plan, cadre == "parc", maquettes.FORMAT))
            if illustrations.get(cadre):
                nom = f"illustration-{cadre}-{empreinte_carte}.png"
                sauvegarder_illustration(illustrations[cadre], tmp / nom)
                pieces[cadre] = nom
            maquettes.scene(production.concept, plan, cadre == "parc", composition).save(tmp / f"{cadre}.png")
        for fichier in tmp.iterdir():
            fichier.replace(sortie / fichier.name)
    ecrire(sortie / "vues.json", {"cle": empreinte_carte, "format": list(maquettes.FORMAT),
                                 "illustrations": pieces})
    return sortie
