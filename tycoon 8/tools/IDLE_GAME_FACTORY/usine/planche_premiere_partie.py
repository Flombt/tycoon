"""Planche de comparaison entre archives, objectifs visuels et preuve Windows."""
from base64 import b64encode
from html import escape
import json
from pathlib import Path

from . import chaine, comparaison, premier_jeu, previsualisation, preuves, scelles, unity
from .commun import Refus, ecrire, lire


CAPTURES = ("1-accueil.png", "2-premier-achat.png", "3-premier-effet.png")


def a_jour(production, limite):
    etapes = list(chaine.ETAPES)
    return all(production.faite(e) for e in etapes[:etapes.index(limite) + 1])


def lecteur(production):
    """a_jour a déjà comparé les fichiers au relevé de compilation sur disque."""
    etape = production.etat["etapes"]["compilation"]
    return comparaison.empreinte(json.dumps([etape["cle"], etape["sorties"]], sort_keys=True).encode())


def offres_initiales(site):
    """Libellés de ParkReview et prix de la partie neuve, avant toute saison."""
    ouverts = 0
    for lieu in site["facilities"]:
        if lieu["zone"] != 0:
            continue
        n = lieu["openLevel"]
        if n < len(lieu["levels"]):
            yield lieu["label"], "Améliorer" if n else "Ouvrir", n, lieu["levels"][n]["cost"]
        if n:
            ouverts += 1
            for action, cle in (("Personnel", "speedCosts"), ("Tarif", "fareCosts")):
                if lieu[cle]:
                    yield lieu["label"], action, 1, lieu[cle][0]
    parking = site["parking"]["levels"]
    if len(parking) > 1:
        yield "Parking", "Agrandir le parking", 1, parking[1]["cost"]
    zones = site["zones"]
    if len(zones) > 1 and ouverts >= zones[1]["needOpen"]:
        yield zones[1]["label"], "Acheter le terrain", 1, zones[1]["cost"]


def verifier_achat(rapport, fab):
    if (not isinstance(rapport, dict) or rapport.get("termine") is not True
            or rapport.get("premiereMinute") is not True or not isinstance(rapport.get("defauts"), list)):
        return ["Revue de première minute inachevée ou illisible."]
    if rapport["defauts"]:
        return list(map(str, rapport["defauts"]))
    controles = rapport.get("verifie")
    if not isinstance(controles, list) or not controles or not all(map(comparaison.texte, controles)):
        return ["Aucun contrôle lisible dans le rapport de première minute."]
    a = rapport.get("achat")
    if not isinstance(a, dict) or a.get("verifie") is not True:
        return ["Premier achat non vérifié par le lecteur."]
    montants = ("prix", "avant", "apres", "apresEffet", "niveauAvant", "niveauApres")
    if (not all(type(a.get(k)) is int and a[k] >= 0 for k in montants)
            or not all(comparaison.texte(a.get(k)) for k in ("lieu", "action"))
            or type(a.get("secondes")) not in (int, float) or not 0 <= a["secondes"] <= 60):
        return ["Premier achat incomplet ou hors de la première minute."]
    if a["prix"] <= 0 or a["avant"] - a["apres"] != a["prix"] or a["apresEffet"] < a["apres"]:
        return ["Le débit du premier achat ne correspond pas au prix affiché."]
    if a["niveauApres"] != a["niveauAvant"] + 1:
        return ["Le premier achat doit faire gagner exactement un niveau."]
    offre = (a["lieu"], a["action"], a["niveauAvant"], a["prix"])
    if offre not in offres_initiales(lire(fab / "Site.json")):
        return ["Le lieu, l’action, le niveau ou le prix ne correspondent pas aux offres de Site.json."]
    return []


def premiere_partie(production, preuve, jouer):
    """Publier le résultat uniquement après le contrôle du lecteur, du rapport et des trois vues."""
    marqueur = preuve / "lecteur.json"
    fichier = preuve / "revue.json"
    if not jouer and not marqueur.exists() and not fichier.exists():
        return {}, []
    try:
        if jouer:
            marqueur.unlink(missing_ok=True)
            resultat = unity.premiere_minute(production.d)
            if not a_jour(production, "compilation"):
                return {}, ["Le jeu a changé pendant la revue de première minute."]
        rapport = lire(fichier)
        if jouer and resultat != rapport:
            return {}, ["Le rapport enregistré diffère des résultats du lecteur."]
        erreurs = verifier_achat(rapport, production.f)
        if erreurs:
            return {}, erreurs
        images = set()
        for nom in CAPTURES:
            image = comparaison.empreinte_vue_portrait(preuve, nom)
            if not image or image in images:
                return {}, [f"Capture portrait absente, invalide ou dupliquée · {nom}"]
            images.add(image)
        cache = dict(cle=lecteur(production), sorties={
            nom: scelles.contenu(preuve / nom) for nom in ("revue.json", *CAPTURES)})
        if jouer:
            ecrire(marqueur, cache)
        elif lire(marqueur, {}) != cache:
            return {}, ["Le lecteur ou les preuves de première minute ont changé. Rejouer avec --jouer."]
        return rapport, []
    except Refus as exc:
        return {}, [exc.titre, *exc.defauts]
    except (OSError, ValueError, TypeError, KeyError, IndexError) as exc:
        return {}, [f"Preuve de première minute illisible · {exc}"]


def revue_integrale(production):
    if production.faite("revue"):
        dossier = production.f / "revue"
        try:
            if (preuves.revue_complete(lire(dossier / "revue.json"))
                    and all(comparaison.empreinte_vue_portrait(dossier, n)
                            for n in ("1-accueil.png", "4-parc-complet.png"))):
                return dossier
        except (OSError, ValueError):
            return None


def figure(label, image=None):
    texte = escape(label)
    if image is None or not image.is_file():
        return f'<figure><div class="attente">{texte}</div></figure>'
    mime = "jpeg" if image.suffix.lower() in (".jpg", ".jpeg") else "png"
    donnees = b64encode(image.read_bytes()).decode("ascii")
    return f'<figure><img alt="{texte}" src="data:image/{mime};base64,{donnees}"><figcaption>{texte}</figcaption></figure>'


def section(titre, colonnes):
    return f'<section><h2>{escape(titre)}</h2><div class="captures">{"".join(colonnes)}</div></section>'


def bilan(rapport):
    if not rapport:
        return "<p>Premier achat à jouer dans le lecteur de revue avec <code>usine comparer --jouer</code>.</p>"
    lignes = [f"<li>{escape(defaut)}</li>" for defaut in rapport.get("defauts", [])]
    lignes.extend(f"<li>{escape(test)}</li>" for test in rapport.get("verifie", []))
    achat = rapport.get("achat") or {}
    if achat.get("verifie"):
        lignes.insert(0, "<li>" + escape(
            f"{achat['lieu']} · {achat['action']} · {achat['prix']} pièces · "
            f"solde au clic {achat['avant']} → {achat['apres']} · niveau {achat['niveauAvant']} → {achat['niveauApres']} · "
            f"offre abordable à {achat['secondes']:.1f} s de simulation."
        ) + "</li>")
        if achat.get("apresEffet", achat["apres"]) != achat["apres"]:
            lignes.insert(1, f"<li>Solde après réalisation de l’effet · {int(achat['apresEffet'])} pièces.</li>")
    return "<ul>" + "".join(lignes) + "</ul>"


def generer(production, reference=None, jouer=False):
    fab = production.f
    demande = lire(fab / "demande.json", {}).get("demande", "")
    nom, archives = premier_jeu.MODELES[reference or premier_jeu.choisir_reference(
        demande + " " + production.concept.get("theme", ""))]
    maquettes = fab / previsualisation.DOSSIER
    vues = lire(maquettes / "vues.json", {})
    cibles_actuelles = (a_jour(production, "carte") and vues.get("cle") == previsualisation.cle(fab)
                        and all((maquettes / n).is_file() for n in ("plan.svg", "accueil.png", "parc.png")))
    preuve = fab / "revue-premiere-minute"
    produit = a_jour(production, "compilation")
    if jouer and not produit:
        raise Refus("La première minute demande un lecteur actuel",
                    [f'Produire "{production.d}" jusqu’à compilation avant de jouer la revue.'])
    rapport, erreurs = premiere_partie(production, preuve, jouer) if produit else ({}, [])
    revue = revue_integrale(production) if produit else None

    def reference_image(cadre):
        image = archives.get(cadre)
        if image is None:
            return figure(f"{nom} · archive de cette vue indisponible")
        return figure(f"{nom} · archive", premier_jeu.CAPTURES / image)

    def cible(cadre):
        return figure("Maquette cible" if cibles_actuelles else "Maquette à générer pour ce plan",
                      maquettes / f"{cadre}.png" if cibles_actuelles else None)

    def capture(label, dossier, fichier):
        return figure(label if dossier and (dossier / fichier).is_file() else "Capture Windows à produire",
                      dossier / fichier if dossier else None)

    def illustration(cadre):
        image = vues.get("illustrations", {}).get(cadre)
        if cibles_actuelles and image and Path(image).name == image:
            return [figure("Illustration de direction artistique", maquettes / image)]
        return []

    fenetre = "Jeu Windows · partie neuve" if rapport else "Jeu Windows · revue intégrale"
    sections = [
        section("Premier écran", [reference_image("accueil"), cible("accueil"),
                                   capture(fenetre, preuve if rapport else revue, "1-accueil.png"),
                                   *illustration("accueil")]),
        section("Fiche et premier achat", [reference_image("fiche"),
                 capture("Avant l’achat · fiche accessible avec le solde de départ ou les recettes du parc",
                         preuve if rapport else None, "2-premier-achat.png"),
                 capture("Après l’achat · effet vérifié en jeu", preuve if rapport else None, "3-premier-effet.png")]),
        section("Parc développé", [reference_image("parc"), cible("parc"),
                                    capture("Jeu Windows · parc complet", revue, "4-parc-complet.png"),
                                    *illustration("parc")]),
    ]
    titre = escape(production.concept.get("titre", production.d.name))
    plan = '<p><a href="previsualisation/plan.svg">Plan d’implantation</a></p>' if cibles_actuelles else ""
    page = f"""<!doctype html>
<html lang="fr"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>{titre} · Première partie</title>
<style>
body{{font:16px/1.5 system-ui,sans-serif;background:#f4f2eb;color:#213744;margin:32px auto;padding:0 20px;max-width:1220px}}
h1,h2{{line-height:1.13}} section{{margin:30px 0}} .captures{{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(150px,100%),1fr));gap:16px}}
figure{{margin:0;display:flex;flex-direction:column;justify-content:flex-end;align-items:center;text-align:center;background:#fff;border-radius:12px;padding:12px}}
img,.attente{{display:block;width:100%;max-width:270px;aspect-ratio:9/16;object-fit:contain}}
.attente{{display:grid;place-items:center;background:#e8edeb;border-radius:7px}} figcaption{{margin-top:8px}} a{{color:#165e66}}
</style>
<main><h1>{titre} · Première partie</h1>{plan}
{"".join(sections)}
<h2>Résultat du scénario Windows</h2>{bilan({"defauts": erreurs} if erreurs else rapport)}
<p>Comparer les captures dans leur cadrage d’origine. Les archives montrent les repères visuels. Le prix, le débit et l’effet sont relevés dans l’essai Windows.</p>
</main></html>
"""
    chemin = fab / "comparaison.html"
    temporaire = chemin.with_suffix(".html.tmp")
    temporaire.write_text(page, encoding="utf-8")
    temporaire.replace(chemin)
    return chemin, erreurs
