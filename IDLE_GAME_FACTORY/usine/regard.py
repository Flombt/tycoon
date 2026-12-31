"""Regard extérieur : un défaut visuel bloque la livraison, même si tous les contrôles automatiques passent.

Un premier jeu a été livré avec un office en toile, des spectateurs en cubes et un parking éparpillé : chaque mesure
était bonne et personne n'avait regardé. `regard <jeu>` prépare la grille et les captures à comparer. Un agent qui n'a
pas construit le jeu remplit le verdict. La livraison refuse un verdict absent, incomplet, périmé ou défavorable.
"""
from html import escape
from pathlib import Path
import shutil

from .commun import Refus, USINE, ecrire, empreinte, lire

REFERENCES = USINE / ".agents/skills/idle-game-factory/references/captures/qualite"
# identifiant, question posée au juge, captures obligatoires, référence, captures prises en compte si elles existent
POINTS = (
    ("paysage", "Aux trois zooms, au départ et parc complet : vraies masses (forêts, lisières, clairières, rochers groupés, repères), "
                "modèles soignés, aucune grande surface vide sans raison, aucun élément répété comme un tampon ?",
     [f"5-paysage-{p}-{z}" for p in ("depart", "complet") for z in ("proche", "normal", "large")], "paysage", ("5-vue-large", "4-panorama")),
    ("ouverture", "Une partie neuve ouvre-t-elle avec des bâtiments prêts, aucun visiteur et un parking vide, puis une voiture qui arrive "
                  "par la route et dépose ses passagers ?",
     ["1-ouverture", "1-premiere-voiture", "1-premiers-visiteurs"], None, ()),
    ("parking", "Du niveau 1 au niveau 5, les places forment-elles des rangées continues, de même orientation, près de l’entrée, "
                "avec un espace libre d’un seul tenant ? Chaque niveau paraît-il terminé ?",
     [f"8-parking-{n:02}" for n in range(1, 6)], "parking", ("8-parking-10",)),
    ("modeles", "Chaque bâtiment, attraction, véhicule et personnage a-t-il une silhouette reconnaissable, une toiture et une façade "
                "travaillées, des matières distinctes et un aspect fini dès le niveau 1 ?",
     ["1-accueil", "2-fiche", "4-parc-complet", "6-pres", "7-vedette"], "office", ()),
    ("office", "L’office est-il un vrai bâtiment (murs, porte, fenêtres, toit en volume, enseigne, accessoires) accordé au thème ?",
     ["1-office"], "office", ()),
    ("public", "Les spectateurs et personnages de décor ont-ils des corps, des tenues variées et des poses différentes, sans figurant raide ?",
     [], None, ("1-tribune", "6-tribune", "7-vedette")),
    ("boutons", "Aucun texte de bouton ne touche-t-il une icône, un bord ou une décoration, bonus actif et inactif, texte normal et agrandi ?",
     [f"8-ticket-{t}-{b}" for t in ("normal", "grand") for b in ("inactif", "actif")], None, ()),
)
CLES = [p[0] for p in POINTS]


def captures(fabrique):
    """vues à examiner pour chaque point, dans l'ordre de la grille"""
    r = Path(fabrique) / "revue"
    return {cle: list(requis) + [v for v in plus if (r / f"{v}.png").is_file()] for cle, _, requis, _, plus in POINTS}


def signature(fabrique):
    """empreinte du verdict pour l'étape de livraison"""
    return empreinte(Path(fabrique) / "regard/verdict.json")


def vues(fabrique):
    r = Path(fabrique) / "revue"
    return {v: empreinte(r / f"{v}.png") for L in captures(fabrique).values() for v in L if (r / f"{v}.png").is_file()}


def preparer(dossier):
    """écrire la page à montrer au juge et le verdict vierge à remplir"""
    f = Path(dossier) / "Fabrique"
    vus, manque = captures(f), []
    manque = [v for L in vus.values() for v in L if not (f / "revue" / f"{v}.png").is_file()]
    if manque:
        raise Refus("Captures à produire avant le regard extérieur", manque)
    ou = f / "regard"
    ou.mkdir(parents=True, exist_ok=True)
    blocs = []
    for cle, question, _, reference, _ in POINTS:
        images = "".join(f'<figure><img src="../revue/{v}.png"><figcaption>{v}</figcaption></figure>' for v in vus[cle])
        if reference:      # copiée ici : le jeu peut vivre sur un autre disque que la fabrique
            shutil.copyfile(REFERENCES / (reference + ".png"), ou / f"attendu-{reference}.png")
            images += f'<figure class="r"><img src="attendu-{reference}.png"><figcaption>niveau attendu</figcaption></figure>'
        blocs.append(f"<section><h2>{cle}</h2><p>{escape(question)}</p><div>{images}</div></section>")
    (ou / "regard.html").write_text(
        '<!doctype html><meta charset="utf-8"><title>Regard extérieur</title><style>body{font:16px system-ui;margin:24px;background:#f5f2ec}'
        'div{display:flex;flex-wrap:wrap;gap:12px}figure{margin:0}img{height:520px;border-radius:8px}.r img{outline:4px solid #2a8a5f}</style>'
        + "".join(blocs), encoding="utf-8")
    modele = dict(juge="regard-exterieur", a_construit=None, vues=vues(f),
                  points=[dict(id=cle, verdict="", constat="") for cle in CLES])
    ecrire(ou / "a-remplir.json", modele)
    return ou


def defauts(dossier):
    """ce qui empêche de livrer, du point de vue de celui qui regarde"""
    f = Path(dossier) / "Fabrique"
    try:
        v = lire(f / "regard/verdict.json", {})
    except (ValueError, OSError):
        return ["Fabrique/regard/verdict.json est illisible : enregistrer de nouveau la réponse du juge, sans la modifier."]
    if not isinstance(v, dict) or not v:
        return ["Aucun regard extérieur. Lancer « python -B -m usine regard <jeu> », confier Fabrique/regard à l’agent regard-exterieur, "
                "puis enregistrer sa réponse dans Fabrique/regard/verdict.json."]
    erreurs = []
    if v.get("a_construit") is not False:
        erreurs.append("Le juge doit déclarer qu’il n’a pas construit le jeu (a_construit : false).")
    if v.get("vues") != vues(f):
        erreurs.append("Les captures ont changé depuis ce verdict : refaire regarder les vues actuelles.")
    liste = v.get("points")
    points = {}
    for p in liste if isinstance(liste, list) else []:
        if not isinstance(p, dict):
            continue
        cle = str(p.get("id"))
        if cle in points:      # un second avis plus doux n'efface pas le premier
            erreurs.append(f"{cle} · deux verdicts pour le même point : garder la réponse d'origine du juge")
        points.setdefault(cle, p)
    for cle, question, requis, _, _ in POINTS:
        p = points.get(cle, {})
        absentes = [c for c in requis if not (f / "revue" / f"{c}.png").is_file()]
        if absentes:
            erreurs.append(f"{cle} · captures absentes · " + ", ".join(absentes))
        constat = p.get("constat")
        if p.get("verdict") not in ("conforme", "defaut") or not isinstance(constat, str) or len(constat.strip()) < 12:
            erreurs.append(f"{cle} · verdict « conforme » ou « defaut » et constat attendus")
        elif p["verdict"] == "defaut":
            erreurs.append(f"{cle} · {constat.strip()[:300]}")
    return erreurs


def exiger(dossier):
    erreurs = defauts(dossier)
    if erreurs:
        raise Refus("Regard extérieur · livraison bloquée", erreurs)
