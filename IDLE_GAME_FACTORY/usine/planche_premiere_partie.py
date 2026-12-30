"""Planche de comparaison entre archives, objectifs visuels et preuve Windows."""
from base64 import b64encode
from html import escape
from pathlib import Path

from . import chaine, premier_jeu, previsualisation, unity
from .commun import Refus, ecrire, empreinte, lire


def a_jour(production, limite):
    etapes = list(chaine.ETAPES)
    return all(production.faite(e) for e in etapes[:etapes.index(limite) + 1])


def lecteur(production):
    exe = production.d / "Builds/Revue/Tycoon.exe"
    base = exe.parent / "Tycoon_Data"
    cle = production.etat["etapes"].get("compilation", {}).get("cle", "")
    return cle + empreinte(exe, base / "Managed", production.f / "Site.json",
                           production.d / "Assets/Jeu/Donnees/Vue.json") if exe.is_file() else ""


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
    if jouer:
        if not produit:
            raise Refus("La première minute demande un lecteur actuel",
                        [f'Produire "{production.d}" jusqu’à compilation avant de jouer la revue.'])
        rapport = unity.premiere_minute(production.d)
        ecrire(preuve / "lecteur.json", {"cle": lecteur(production)})
    else:
        rapport = {}
        if produit and lire(preuve / "lecteur.json", {}).get("cle") == lecteur(production):
            rapport = lire(preuve / "revue.json", {})
    if not rapport.get("termine") or not rapport.get("premiereMinute"):
        rapport = {}
    revue = fab / "revue" if produit and a_jour(production, "revue") else None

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
<h2>Résultat du scénario Windows</h2>{bilan(rapport)}
<p>Comparer les captures dans leur cadrage d’origine. Les archives montrent les repères visuels. Le prix, le débit et l’effet sont relevés dans l’essai Windows.</p>
</main></html>
"""
    chemin = fab / "comparaison.html"
    temporaire = chemin.with_suffix(".html.tmp")
    temporaire.write_text(page, encoding="utf-8")
    temporaire.replace(chemin)
    return chemin, rapport.get("defauts", [])
