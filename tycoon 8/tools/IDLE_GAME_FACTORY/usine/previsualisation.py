"""Vues cibles avant Blender et confrontation avec les relevés du lecteur."""
import csv
from contextlib import nullcontext
import hashlib
import json
import math
import tempfile
from pathlib import Path

from atelier import themes, traces
from atelier.noyau import palette

from . import carte, commun, comparaison, maquettes, unity
from .commun import Refus, ecrire, empreinte, lire

DOSSIER = "previsualisation"
CADRES = ("accueil", "parc")
PORTRAITS = (maquettes.FORMAT, (390, 844), (360, 640))


def paysage(fabrique, *, avant=True):
    """Le projet retouché prend le relais de la recette initiale."""
    jeu = fabrique.parent / "Assets/Jeu/Donnees/Paysage.json"
    recette = jeu if jeu.is_file() else fabrique / "Paysage.json"
    if recette.exists():
        return lire(recette)
    # Sur un projet neuf, demander au kit la même composition de départ que la
    # première compilation, sans créer Assets ni figer ce choix dans le projet.
    if avant and not (fabrique.parent / "ProjectSettings").exists() and (unity.KIT_PAYSAGE / "installer.py").is_file():
        ambiance = lire(fabrique / "concept.json", {}).get("ambiance", {})
        monde = themes.couleurs(ambiance)["monde"]
        return unity.kit_paysage().depart(ambiance.get("palette"), bool(monde.get("dalle")), monde["lisiere"], ambiance.get("paysage")) or {}
    return {}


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
    for i in sommets(concept, plan, cadre):
        t = plan["terrains"][i["id"]]
        sommet = i["sommet_px"]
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


def sommets(concept, plan, cadre, niveaux=None):
    """Plus haut point à l’écran, en projetant chaque volume avec sa propre course."""
    for i in concept["installations"]:
        if not i.get("ouvert"):
            continue
        ident = i["id"]
        t = plan["terrains"][ident]
        if niveaux is None:
            w, d = t["width"] / 2, t["depth"] / 2
            volumes = [([[-w, 0, -d], [w, t["height"], d]], 0)]
        else:
            niveau = niveaux[ident]
            volumes = [(niveau["volume"], 0)]
            for m in niveau.get("mobiles", []):
                if m["sorte"] == "elevation":
                    if not m.get("volume") or not math.isfinite(m.get("vitesse", 0)) or m["vitesse"] <= 0:
                        raise Refus("Course verticale à vérifier", [ident])
                    volumes.append((m["volume"], m["vitesse"]))
            if i.get("mouvement") == "elevation" and len(volumes) < 2:
                raise Refus("Course verticale absente", [ident])
        hauts = []
        for volume, course in volumes:
            (x0, y0, z0), (x1, y1, z1) = volume
            if (not all(math.isfinite(q) for bord in volume for q in bord)
                    or x0 > x1 or y0 > y1 or z0 > z1):
                raise Refus("Volume de cadrage invalide", [ident])
            # À lacet négatif et inclinaison constante, le coin haut, gauche
            # et lointain est le plus haut du volume. Même axe que OpeningPeak.
            hauts.append(cadre(t["x"] + x0, t["z"] + z1, y1 + course)[1])
        sommet = min(hauts)
        yield dict(id=ident, niveau=i["ouvert"], sommet_px=round(sommet, 3),
                   marge_compteurs_px=round(sommet - .09 * cadre.h, 3),
                   gain_vertical_px=round(hauts[0] - sommet, 3))


def cadres_depart(concept, plan, niveaux=None):
    for format_image in PORTRAITS:
        cadre = maquettes.Cadrage(concept, plan, False, format_image, niveaux=niveaux)
        yield dict(format=list(format_image), x=round(cadre.x0, 4), z=round(cadre.z0, 4),
                   largeur=round(cadre.w / cadre.m, 4),
                   sommets=list(sommets(concept, plan, cadre, niveaux)))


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
                       "La maquette place les végétaux individuels et leurs retouches, puis estime les groupes "
                       "avec les poids et tailles des recettes de chaque secteur. "
                       "La revue réutilise ensuite les positions du lecteur dans maquette-accueil.png et maquette-parc.png. "
                       "La visibilité des détails reste à juger sur les captures du jeu.", ""])
        for s in composition.get("secteurs", []):
            recettes = ", ".join(q["m"] for q in s.get("recettes", []))
            lignes.append(f"- {s.get('nom') or s['id']} · ({s.get('x', 0)}, {s.get('z', 0)}) · {recettes}")
    lignes.extend(["", "## Marge sous les compteurs", "",
                   "Distance en pixels entre le haut de l’emprise annoncée et la bande des compteurs. "
                   "Une marge négative annonce un recouvrement. Les volumes suspendus indiquent la position haute "
                   "des pièces en élévation. Après export, la revue compare la course "
                   "de chaque pièce mobile au sommet lu dans le jeu dans projection.json.", ""])
    for vue in cadres_depart(concept, plan):
        mesures = " · ".join(f"{p['id']} {p['marge_compteurs_px']:.1f} px" for p in vue["sommets"])
        lignes.append(f"- {vue['format'][0]} × {vue['format'][1]} · {mesures}")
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
        "- [Accueil](accueil.png). Montrer le parking vide et déjà rangé, une première voiture qui arrive, les marquages, le passage, les guichets, l’office, "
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


def _releve(chemin, modeles, mesures, cadre):
    """Un plan unique, deux états du sol. Shown signifie debout, y compris hors champ."""
    identites, plantes, groupes, dimensions = set(), [], {}, {}
    with chemin.open("r", encoding="utf-8-sig", newline="") as flux:
        for numero, ligne in enumerate(csv.reader(flux, delimiter=";", strict=True), 1):
            try:
                groupe, modele, x, z, angle, taille, visible, y, rayon, hauteur, strate = ligne
                x, z, angle, taille, y, rayon, hauteur = map(float, (x, z, angle, taille, y, rayon, hauteur))
            except ValueError as exc:
                raise ValueError(f"{chemin.name} · ligne {numero} illisible") from exc
            cle = groupe, modele, x, z, angle, taille, rayon, hauteur, strate
            if (not groupe.strip() or strate != modeles.get(modele) or strate not in ("arbre", "buisson", "rocher", "sol")
                    or dimensions.setdefault(modele, (rayon, hauteur)) != (rayon, hauteur)
                    or visible not in ("0", "1") or cle in identites or min(rayon, hauteur, taille) <= 0
                    or not all(math.isfinite(v) for v in (x, z, y, angle, taille, rayon, hauteur))):
                raise ValueError(f"{chemin.name} · ligne {numero} invalide ou dupliquée")
            identites.add(cle)
            bilan = groupes.setdefault(groupe, {}).setdefault(modele, dict(total=0, visibles=0, pieds_dans_cadre=0))
            bilan["total"] += 1
            if visible == "0":
                continue
            bilan["visibles"] += 1
            u, v = cadre(x, z, y)
            if 0 <= u < cadre.w and 0 <= v < cadre.h:
                bilan["pieds_dans_cadre"] += 1
            plantes.append(dict(groupe=groupe, m=modele, strate=strate, x=x, z=z, altitude=y, angle=angle,
                                s=taille, rayon=rayon, hauteur=hauteur))
    if len(identites) != mesures["elements"] or len(plantes) != mesures["visibles"]:
        raise ValueError(f"{chemin.name} · {len(identites)} éléments dont {len(plantes)} visibles, "
                         f"{mesures['elements']} et {mesures['visibles']} annoncés")
    return identites, plantes, groupes


def _densite(plan, plantes):
    """Les quartiers se touchent. Un pied sur la limite appartient au quartier suivant."""
    for zone, q in enumerate(plan["zones"]):
        aire = (q["x1"] - q["x0"]) * (q["z1"] - q["z0"])
        if aire <= 0 or not math.isfinite(aire):
            raise ValueError(f"Surface du quartier invalide · {zone}")
        voisins = [p for p in plantes if q["x0"] <= p["x"] < q["x1"] and q["z0"] <= p["z"] < q["z1"]]
        arbres = sum(p["strate"] == "arbre" for p in voisins)
        yield dict(zone=zone, surface_m2=round(aire, 2), actifs=len(voisins), arbres=arbres,
                   arbres_par_100m2=round(100 * arbres / aire, 3))


def _ouverture(production, plan, cadre, mesures, prefixe=""):
    niveaux = {}
    for i in production.concept["installations"]:
        if i.get("ouvert"):
            fiche = lire(production.f / "fiches" / (i["id"] + ".json"))
            niveaux[i["id"]] = fiche["niveaux"][str(int(i["ouvert"]))]
    resultats = list(sommets(production.concept, plan, cadre, niveaux))
    cible = maquettes.Cadrage(production.concept, plan, False, (cadre.w, cadre.h))
    prevus = {s["id"]: s["sommet_px"] for s in sommets(production.concept, plan, cible)}
    for ligne in resultats:
        # Le moteur rapporte une ordonnée relative depuis le bas, les PNG depuis le haut.
        ident = ligne["id"]
        moteur = _valeur(mesures, prefixe + "haut_" + ident)
        ecart = abs((1 - moteur) * cadre.h - ligne["sommet_px"])
        if not 0 <= moteur <= .91 or ecart > .5:
            raise Refus("Projection initiale incohérente", [
                f"{ident} · sommet du lecteur à {moteur:.4f} de la hauteur, écart aux volumes exportés {ecart:.3f} px."])
        ligne["ecart_lecteur_px"] = round(ecart, 3)
        ligne["ecart_cible_px"] = round(ligne["sommet_px"] - prevus[ident], 3)
    return resultats, niveaux


def _valeur(mesures, nom):
    v = mesures.get(nom)
    if type(v) not in (int, float) or not math.isfinite(v):
        raise ValueError(f"Mesure absente ou invalide · {nom}")
    return v


def _image(dossier, nom):
    cle = comparaison.empreinte_vue_portrait(dossier, nom)
    if not cle:
        raise ValueError(f"Image de projection absente ou invalide · {nom}")
    # L'en-tête IHDR a déjà été validé par le décodeur des preuves.
    with (dossier / nom).open("rb") as flux:
        flux.seek(16)
        taille = tuple(int.from_bytes(flux.read(4), "big") for _ in range(2))
    return cle, taille


def mesurer(production, *, fige=False, relecture=False):
    """Rapprocher captures, volumes Blender et positions Unity sans réécrire les vues cibles."""
    dossier = production.f / "revue"
    try:
        mesures = {}
        for mesure in lire(dossier / "revue.json")["mesures"]:
            nom = mesure["nom"]
            if not isinstance(nom, str) or (nom.startswith(("paysage_", "haut_", "portrait_")) and nom in mesures):
                raise ValueError(f"Nom de mesure invalide ou dupliqué · {nom}")
            mesures[nom] = mesure["valeur"]
        composition = paysage(production.f, avant=False)
        releves = {nom: dossier / f"paysage-{nom}.csv" for nom in CADRES}
        if not any(n.startswith("paysage_") for n in mesures) and not any(p.exists() for p in releves.values()):
            # Un paquet ancien ne fournit pas de positions. Une fiche de banc
            # sans paysage ni aucune installation initiale n'a rien à projeter.
            if fige or not composition and not any(i.get("ouvert") for i in production.concept["installations"]):
                return
        plan = lire(production.f / "carte.json")
        modeles = {}
        if composition:
            catalogue = maquettes.catalogue(composition)
            modeles = {k: catalogue[k]["strate"] for k in unity.kit_paysage().cites(composition)}
        rapport = dict(schema=1, paysage_compose=bool(composition),
                       cibles=list(cadres_depart(production.concept, plan)), vues={},
                       lecture="Les visibles sont les éléments actifs, même hors champ. Les pieds dans le cadre "
                               "comptent leurs points d’implantation projetés, sans tester les occultations. "
                               "Les sommets sont mesurés en pixels depuis le haut de l’image. Un écart à la cible "
                               "positif place le sommet plus bas que prévu. La densité par quartier rapporte les "
                               "arbres actifs à la surface totale du quartier, même hors champ. Les arbres devant "
                               "l’office sont à relire sur la capture. Leur enveloppe peut recouvrir l’office.")
        attendus = None
        # La lecture d'archive recalcule les positions et les empreintes des deux
        # couples de vues sans réécriture, même en Python isolé sans Pillow.
        with (nullcontext(dossier) if relecture else tempfile.TemporaryDirectory(dir=dossier, prefix="projection-")) as temporaire:
            for nom, image in zip(CADRES, ("1-accueil.png", "4-panorama.png")):
                vue = {k: _valeur(mesures, f"paysage_{nom}_{k}") for k in ("x", "z", "largeur", "elements", "visibles")}
                if vue["largeur"] <= 0:
                    raise ValueError(f"Largeur de caméra invalide · {nom}")
                vue["capture"] = image
                vue["pixels_capture"], format_image = _image(dossier, image)
                cadre = maquettes.Cadrage(production.concept, plan, nom == "parc", format_image, vue=vue)
                vue["format"] = list(format_image)
                niveaux = None
                if nom == "accueil":
                    vue["sommets"], niveaux = _ouverture(production, plan, cadre, mesures)
                    rapport["apres_export"] = list(cadres_depart(production.concept, plan, niveaux))
                    if not fige or any(k.startswith("portrait_") for k in mesures):
                        rapport["portraits_lecteur"] = []
                        for w, h in PORTRAITS[1:]:
                            prefixe = f"portrait_{w}_{h}_"
                            autre = {k: _valeur(mesures, prefixe + k) for k in ("x", "z", "largeur")}
                            if autre["largeur"] <= 0:
                                raise ValueError(f"Largeur de caméra invalide · {prefixe}")
                            objectif = maquettes.Cadrage(production.concept, plan, False, (w, h), vue=autre)
                            autre["sommets"], _ = _ouverture(production, plan, objectif, mesures, prefixe)
                            autre["format"] = [w, h]
                            autre["capture"] = f"1-accueil-{w}x{h}.png"
                            autre["pixels_capture"], taille = _image(dossier, autre["capture"])
                            if taille != (w, h):
                                raise ValueError(f"Taille du portrait inattendue · {autre['capture']}")
                            rapport["portraits_lecteur"].append(autre)
                plantes = []
                if composition:
                    poses, plantes, vue["groupes"] = _releve(releves[nom], modeles, vue, cadre)
                    vue["quartiers"] = list(_densite(plan, plantes))
                    vue["devant_office"] = [p for o in plan["decor"] if o["m"] == "point-information"
                                            for p in plantes if maquettes.devant_office(cadre, p, o)]
                    if attendus is not None and poses != attendus:
                        raise ValueError("La position ou l’essence d’un élément du paysage change entre les deux vues.")
                    attendus = poses
                elif vue["elements"] or vue["visibles"] or releves[nom].exists():
                    raise ValueError(f"Relevé de paysage sans composition · {nom}")
                rapport["vues"][nom] = vue
                fichier = f"maquette-{nom}.png"
                if not relecture:
                    maquettes.scene(production.concept, plan, nom == "parc", composition, vue=vue, niveaux=niveaux,
                                    plantes=plantes, format_image=format_image).save(Path(temporaire) / fichier)
                vue["pixels_maquette"], taille = _image(Path(temporaire), fichier)
                if taille != format_image or vue["pixels_maquette"] == vue["pixels_capture"]:
                    raise ValueError(f"Format incorrect ou maquette identique à la capture · {nom}")
            if relecture:
                if lire(dossier / "projection.json") != rapport:
                    raise ValueError("Le rapport de projection ne correspond plus aux données, captures ou maquettes.")
                return
            for fichier in Path(temporaire).iterdir():
                fichier.replace(dossier / fichier.name)
        ecrire(dossier / "projection.json", rapport, compact=True)
    except (csv.Error, OSError, TypeError, KeyError, ValueError, OverflowError, ImportError) as exc:
        raise Refus("Relevé de la maquette à reprendre", [str(exc)]) from exc
