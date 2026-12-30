"""Comparer l'intention et la scène présente sans transformer une préférence en note."""
from html import escape
import json
import re
from statistics import median

from . import comparaison, previsualisation
from .commun import Refus, ecrire, empreinte, lire


def cibles(fabrique):
    """Ne lire que les noms émis par previsualiser pour la carte déclarée."""
    dossier = fabrique / previsualisation.DOSSIER
    fiche = lire(dossier / "vues.json", {})
    if not fiche:
        return {}, "absente"
    cle, pieces = fiche["cle"], fiche["illustrations"]
    if (not isinstance(pieces, dict) or set(pieces) - set(previsualisation.CADRES)
            or not isinstance(cle, str) or not re.fullmatch("[0-9a-f]{16}", cle)):
        raise ValueError("Manifeste des intentions invalide.")
    donnees = {}
    for nom in previsualisation.CADRES:
        illustration = f"illustration-{nom}-{cle}.png"
        if nom in pieces:
            if pieces[nom] != illustration:
                raise ValueError(f"Nom de l’illustration inattendu · {nom}")
            donnees[nom] = illustration
        else:
            donnees[nom] = nom + ".png"
    return donnees, "actuelle" if cle == previsualisation.cle(fabrique) else "antérieure"


def signature(fabrique):
    dossier = fabrique / previsualisation.DOSSIER
    try:
        pieces, etat = cibles(fabrique)
        return etat + empreinte(dossier / "vues.json", *(dossier / p for p in pieces.values()))
    except (ValueError, KeyError, TypeError, OSError):
        # La clé est demandée aussi lors du simple inventaire. Le diagnostic
        # précis arrive à la revue, pas pendant les étapes de conception.
        return "illisible"


def observer(dossier, fichier):
    """12 × 12 échantillons par case du quadrillage de la première image.

    Les deux bandes fixes sont exclues, les commandes latérales restent visibles.
    Les centiles portent sur le signal vidéo Y' entre 0 et 255.
    """
    tuiles = [[] for _ in range(84)]
    teintes = [0] * 13  # douze secteurs de 30° et une classe peu colorée
    taille, lignes, colonnes = [], {}, []

    def relever(w, h, y, ligne):
        if y == 0:
            if w < 240 or h < 400:
                raise ValueError(f"Taille de capture insuffisante · {fichier}")
            taille.extend([w, h])
            # Même grille que premiere_image. Même nombre de points dans toutes
            # les cases, même si les captures ne partagent pas la résolution.
            lignes.update({int(h * (.13 + .75 * (k + .5) / 144)): k // 12 for k in range(144)})
            colonnes.extend((4 * int(w * (k + .5) / 84), k // 12) for k in range(84))
        if y not in lignes:
            return
        for p, col in colonnes:
            r, g, b, a = ligne[p:p + 4]
            if a != 255:
                raise ValueError(f"Image de comparaison transparente · {fichier}")
            tuiles[7 * lignes[y] + col].append((299*r + 587*g + 114*b + 500) // 1000)
            maxi = max(r, g, b)
            amplitude = maxi - min(r, g, b)
            if amplitude < 20:
                teintes[-1] += 1
            else:
                h6 = ((g-b) / amplitude if maxi == r else 2 + (b-r) / amplitude
                      if maxi == g else 4 + (r-g) / amplitude)
                teintes[int((2*h6 + .5) % 12)] += 1

    cle = comparaison.empreinte_vue_portrait(dossier, fichier, observer=relever)
    if not cle or any(len(cellule) != 144 for cellule in tuiles):
        raise ValueError(f"Image de comparaison invalide · {fichier}")
    valeurs = sorted(v for cellule in tuiles for v in cellule)
    sombre = sum(v <= 8 for v in valeurs)
    blanc = sum(v >= 247 for v in valeurs)
    return dict(image=fichier, pixels=cle, taille=taille,
                p05=valeurs[len(valeurs)//20], mediane=median(valeurs), p95=valeurs[-1-len(valeurs)//20],
                sombre_pct=round(100*sombre/len(valeurs), 2), clair_pct=round(100*blanc/len(valeurs), 2),
                teintes=teintes, grille=[round(sum(t)/len(t), 1) for t in tuiles])


def ecarts(vue, cible):
    ecart = [round(a-b, 1) for a, b in zip(vue["grille"], cible["grille"])]
    palette = sum(abs(a-b) for a, b in zip(vue["teintes"], cible["teintes"]))
    return dict(luminosite=round(vue["mediane"] - cible["mediane"], 1),
                couleurs_pct=round(50 * palette / sum(vue["teintes"]), 2),
                luminosite_par_case=ecart,
                a_relire=[f"{'ABCDEFG'[k%7]}{k//7 + 1}" for k in
                           sorted(range(len(ecart)), key=lambda k: -abs(ecart[k]))[:5] if abs(ecart[k]) >= 20])


def relever(production, mesures):
    f = production.f
    dossier = f / "revue"
    projection = lire(dossier / "projection.json")["vues"]
    references, etat = cibles(f)
    resultat = dict(schema=1, titre=production.concept["titre"], intention=etat, vues={},
                    eclairages={}, quartiers=[])
    for vue, nom in (("accueil", "1-accueil.png"), ("parc", "4-panorama.png")):
        capture = observer(dossier, nom)
        maquette = observer(dossier, f"maquette-{vue}.png")
        infos = projection[vue]
        if (capture["pixels"] != infos["pixels_capture"] or maquette["pixels"] != infos["pixels_maquette"]
                or capture["taille"] != maquette["taille"]):
            raise ValueError(f"Vue différente de celle de la projection · {vue}")
        comparaison_vue = dict(lecteur=capture, maquette=maquette,
                              devant_office=len(infos.get("devant_office", [])))
        if vue in references:
            piece = references[vue]
            avant = observer(f / previsualisation.DOSSIER, piece)
            avant["image"] = "../" + previsualisation.DOSSIER + "/" + piece
            if avant["pixels"] == capture["pixels"]:
                raise ValueError(f"La référence reprend les pixels du lecteur · {vue}")
            avant["type"] = "Illustration" if piece.startswith("illustration-") else "Maquette initiale"
            comparaison_vue.update(avant=avant, ecarts=ecarts(capture, avant))
        resultat["vues"][vue] = comparaison_vue

    depart = resultat["vues"]["accueil"]["lecteur"]
    for k in ("douce", "initiale", "forte"):
        image = depart if k == "initiale" else observer(dossier, "1-lumiere-" + k + ".png")
        if image["taille"] != depart["taille"]:
            raise ValueError(f"Format modifié avec l’éclairage · {k}")
        resultat["eclairages"][k] = dict(vue=image, intensite=round(mesures["lumiere_" + k], 4))
    variations = resultat["eclairages"]
    if not variations["douce"]["vue"]["mediane"] <= depart["mediane"] <= variations["forte"]["vue"]["mediane"]:
        raise ValueError("La médiane des deux essais de lumière est inversée.")
    if variations["forte"]["vue"]["mediane"] == variations["douce"]["vue"]["mediane"]:
        resultat["alerte"] = "Aucun effet médian mesurable. Vérifier la lumière directe et les matériaux."
    expose = lambda k: sum(variations[k]["vue"][a] for a in ("sombre_pct", "clair_pct"))
    resultat["moins_extreme"] = min(("initiale", "douce", "forte"), key=expose)

    jardins = {q["zone"]: q for q in projection["parc"].get("quartiers", [])}
    for i, zone in enumerate(production.concept["zones"], 1):
        cle = f"quartier_{i}_"
        valeurs = {k: round(mesures[cle + k], 3) for k in
                   ("batiments", "cadres", "masques", "marge_px", "debord_px", "largeur")}
        resultat["quartiers"].append(dict(titre=zone["titre"], vue=observer(dossier, f"4-quartier-{i}.png"),
                                         paysage=jardins.get(i-1), **valeurs))
    return resultat


_STYLE = """*{box-sizing:border-box}body{margin:0;background:#f6f3eb;color:#113e39;font:16px/1.5 system-ui}
main{width:min(1140px,94%);margin:2rem auto 5rem}header{border-top:6px solid #d48731;padding-top:1.5rem}
h1,h2{font-family:Georgia,serif;letter-spacing:-.03em;line-height:1.12;margin:.3em 0}
h1{font-size:clamp(2rem,4vw,4rem)}h2{font-size:clamp(1.7rem,3vw,2.4rem)}
p{max-width:80ch}small{font-weight:bold;letter-spacing:.13em;text-transform:uppercase}
a{color:inherit;text-underline-offset:.2em}nav{display:flex;flex-wrap:wrap;gap:1em;font-weight:650}
section{margin-top:2.5rem;border-top:1px solid #157b6755;padding-top:1rem}
.rangee{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(260px,100%),1fr));gap:1.3rem;align-items:start}
figure{margin:0;padding:14px;background:white;border-radius:12px}figcaption{margin-top:.7rem;font-size:.92em}
figure a{display:block;position:relative}img{display:block;width:100%;border-radius:5px}
.grille{position:absolute;inset:13% 0 12%;display:none;pointer-events:none;grid-template-columns:repeat(7,1fr);
grid-template-rows:repeat(12,1fr)}i{border:.5px solid #1234}
i.actif{background:#ffdf8080;outline:2px solid #9a321c;font:700 13px/1.3 system-ui;text-shadow:0 0 3px white}
input:checked~.rangee .grille{display:grid}label{cursor:pointer;display:inline-block;margin-bottom:1em}
b{color:#0a6659}.attention{color:#993713}footer{margin-top:1.8rem;border-top:1px solid #157b6755}"""


def page(r):
    def nombre(n):
        return f"{n:g}".replace(".", ",")

    def planche(vue, titre, note="", cases=()):
        source = escape(vue["image"])
        grille = ""
        if cases:
            cellules = [f'<i class="actif">{c}</i>' if c in cases else '<i></i>'
                        for i in range(1, 13) for c in (f"{a}{i}" for a in "ABCDEFG")]
            grille = '<span class="grille">' + "".join(cellules) + "</span>"
        return (f'<figure><a href="{source}"><img src="{source}" alt="{escape(titre)}">{grille}</a>'
                f'<figcaption><b>{escape(titre)}</b><br>{note}</figcaption></figure>')

    titre = escape(r["titre"])
    contenu = [f"""<!doctype html><html lang="fr"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>{titre} · Revue artistique</title><style>{_STYLE}</style></head><body><main>
<header><small>Revue du parc · {titre}</small><h1>De la première idée au jeu</h1>
<p>Ouvrir une vue pour la regarder à taille réelle. Les mesures orientent la relecture.
La silhouette, les matières et l’ambiance restent à juger sur les images.</p>
<nav><a href="#accueil">Accueil</a><a href="#parc">Panorama</a><a href="#quartiers">Quartiers</a>
<a href="#lumieres">Lumière</a><a href="premiere-image.html">Référence Snowlift</a></nav></header>"""]
    if r["intention"] == "antérieure":
        contenu.append('<p class="attention">La référence provient d’une version antérieure du plan ou des outils. '
                       'Elle est conservée pour comparaison. La maquette recalée suit les positions actuelles.</p>')
    elif r["intention"] == "absente":
        contenu.append('<p class="attention">Aucune intention initiale enregistrée. Seule la comparaison entre '
                       'la maquette recalée et le lecteur est disponible.</p>')

    for cadre, titre in (("accueil", "L’arrivée"), ("parc", "Le parc ouvert")):
        v = r["vues"][cadre]
        contenu.append(f'<section id="{cadre}"><h2>{titre}</h2>')
        images, cases = [], []
        if "avant" in v:
            ecart = v["ecarts"]
            cases = ecart["a_relire"]
            images.append(planche(v["avant"], v["avant"]["type"], "Référence conservée", cases))
            contenu.append(f'<p>Variation de clarté médiane de <b>{nombre(ecart["luminosite"])} sur 255</b>. '
                           f'La répartition des couleurs diffère de <b>{nombre(ecart["couleurs_pct"])} %</b>.</p>')
            if cases:
                contenu.append(f'<input type="checkbox" id="g-{cadre}"><label for="g-{cadre}">'
                               f'Situer les écarts de clarté les plus marqués · {", ".join(cases)}</label>')
        images.append(planche(v["maquette"], "Maquette recalée", "Caméra et plantations du lecteur"))
        images.append(planche(v["lecteur"], "Capture du jeu",
                              f'Arbres à examiner devant l’office · {v["devant_office"]}', cases))
        contenu.append('<div class="rangee">' + "".join(images) + '</div></section>')
    contenu.append('<section id="quartiers"><h2>Les quartiers</h2>'
                   '<p>La caméra cherche à tenir les silhouettes entre les barres de commandes, en ménageant '
                   'la place de l’offre. Les cadres mesurés incluent la course des élévations.</p><div class="rangee">')
    for q in r["quartiers"]:
        note = (f'{nombre(q["cadres"])} sur {nombre(q["batiments"])} dans le cadre · '
                f'{nombre(q["masques"])} centre(s) sous les commandes<br>')
        if q["debord_px"] > 0:
            note += f'<span class="attention">Débord de {nombre(q["debord_px"])} px</span>'
        else:
            note += f'Marge de {nombre(q["marge_px"])} px'
        if q["paysage"]:
            note += f' · {nombre(q["paysage"]["arbres_par_100m2"])} arbres / 100 m²'
        contenu.append(planche(q["vue"], q["titre"], note))
    contenu.append('</div></section><section id="lumieres"><h2>Trois intensités</h2>')
    if "alerte" in r:
        contenu.append(f'<p class="attention">{escape(r["alerte"])}</p>')
    libelles = dict(douce="Douce", initiale="Initiale", forte="Forte")
    contenu.append(f'<p>La lumière avec le moins de tons extrêmes est <b>{libelles[r["moins_extreme"]].lower()}</b>. '
                   'À égalité, la valeur initiale est prioritaire. Comparer les ombres et les reliefs avant tout réglage.'
                   '</p><div class="rangee">')
    for cle, nom in libelles.items():
        exemple = r["eclairages"][cle]
        image = exemple["vue"]
        note = (f'Clarté P5 / P50 / P95 · {image["p05"]} / {nombre(image["mediane"])} / {image["p95"]}'
                f'<br>Tons très sombres · {nombre(image["sombre_pct"])} %'
                f'<br>Tons très clairs · {nombre(image["clair_pct"])} %')
        contenu.append(planche(image, nom + " · " + nombre(exemple["intensite"]), note))
    contenu.append("""</div></section><footer><p>Chaque vue est échantillonnée en 84 cases de 144 points entre
13 et 88 % de la hauteur. La clarté est la composante vidéo Y’ sur 255. Les tons extrêmes vont jusqu’à 8
ou à partir de 247. La grille montre jusqu’à cinq écarts moyens d’au moins 20 unités.
Le pourcentage de couleur est la part à redistribuer entre douze familles de teintes et une famille peu colorée.
Ces repères ne mesurent ni la beauté ni les occultations entre bâtiments.</p>
<a href="direction.json">Données de la comparaison</a> · <a href="projection.json">Mesures de projection</a>
</footer></main></body></html>""")
    return "\n".join(contenu)


def mesurer(production, mesures, *, fige=False, relecture=False):
    """La relecture reconstruit données et page sans Pillow et sans modifier les preuves."""
    dossier = production.f / "revue"
    fichier, rapport = dossier / "direction.html", dossier / "direction.json"
    try:
        if not any(k.startswith("lumiere_") for k in mesures):
            # Un paquet ancien n'a pas d'exposition comparative. Ne pas tolérer
            # un rapport récent dont on aurait effacé les mesures d'entrée.
            if (fige or not production.concept.get("zones")) and not (rapport.exists() or fichier.exists()):
                return
            raise ValueError("Éclairages de la revue absents.")
        bilan = relever(production, mesures)
        contenu = page(bilan)
        if relecture:
            if (json.dumps(lire(rapport), sort_keys=True) != json.dumps(bilan, sort_keys=True)
                    or fichier.read_text(encoding="utf-8") != contenu):
                raise ValueError("La comparaison artistique ne correspond plus aux images ou au lecteur.")
            return
        ecrire(rapport, bilan, compact=True)
        fichier.write_text(contenu, encoding="utf-8")
    except (OSError, KeyError, TypeError, ValueError, OverflowError) as exc:
        raise Refus("Comparaison artistique à reprendre", [str(exc)]) from exc
