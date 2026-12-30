"""Dossier de conception produit après le plan, avant tout modèle Blender."""
import tempfile
from pathlib import Path

from atelier import traces

from . import carte, commun, maquettes
from .commun import Refus, ecrire, empreinte, lire

DOSSIER = "previsualisation"
CADRES = ("accueil", "parc")


def cle(fabrique):
    return empreinte(fabrique / "concept.json", fabrique / "carte.json",
                     __file__, maquettes.__file__, carte.__file__, commun.__file__, traces.__file__)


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


def direction(concept, plan):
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
    empreinte_carte = cle(production.f)
    sortie = production.f / DOSSIER
    sortie.mkdir(exist_ok=True)
    ancien = lire(sortie / "vues.json", {})
    pieces = dict(ancien.get("illustrations", {})) if ancien.get("cle") == empreinte_carte else {}
    with tempfile.TemporaryDirectory(dir=sortie, prefix="vues-") as temporaire:
        tmp = Path(temporaire)
        carte.dessin(plan, tmp / "plan.svg", production.concept)
        (tmp / "direction.md").write_text(direction(production.concept, plan), encoding="utf-8")
        for cadre in CADRES:
            verifier_orientation(maquettes.Cadrage(production.concept, plan, cadre == "parc", maquettes.FORMAT))
            if illustrations.get(cadre):
                nom = f"illustration-{cadre}-{empreinte_carte}.png"
                sauvegarder_illustration(illustrations[cadre], tmp / nom)
                pieces[cadre] = nom
            maquettes.scene(production.concept, plan, cadre == "parc").save(tmp / f"{cadre}.png")
        for fichier in tmp.iterdir():
            fichier.replace(sortie / fichier.name)
    ecrire(sortie / "vues.json", {"cle": empreinte_carte, "format": list(maquettes.FORMAT),
                                 "illustrations": pieces})
    return sortie
