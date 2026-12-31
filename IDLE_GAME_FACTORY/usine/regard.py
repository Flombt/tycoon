"""Regard extérieur : un défaut visuel bloque la livraison, même si tous les contrôles automatiques passent.

Un premier jeu a été livré avec un office en toile, des spectateurs en cubes et un parking éparpillé : chaque mesure
était bonne et personne n'avait regardé. `regard <jeu>` prépare la grille et les captures à comparer. Un agent qui n'a
pas construit le jeu remplit le verdict. La livraison refuse un verdict absent, incomplet, périmé ou défavorable. Le juge écrit aussi une phrase par capture : une vue jamais ouverte se voit.
"""
from html import escape
from pathlib import Path
import shutil

from .commun import IDLE, Refus, USINE, ecrire, empreinte, lire

REFERENCES = USINE / ".agents/skills/idle-game-factory/references/captures/qualite"
COINS = ("centre", "nord-ouest", "nord-est", "sud-ouest", "sud-est")
# identifiant, question posée au juge, captures obligatoires, référence, captures prises en compte si elles existent
POINTS = (
    ("paysage", "Aux trois zooms, au départ et parc complet : vraies masses (forêts, lisières, clairières, rochers groupés, repères), "
                "modèles soignés, aucune grande surface vide sans raison, aucun élément répété comme un tampon, bords et coins de carte compris ? "
                "Chaque quartier a-t-il son repère et ses arbres accordés au lieu ? L’entrée ouvre-t-elle vers plusieurs directions ?",
     [f"5-paysage-{p}-{z}" for p in ("depart", "complet") for z in ("proche", "normal", "large")], "paysage",
     ("5-vue-large", "4-panorama", *(f"paysage/complet-{c}" for c in COINS), "paysage/parcelle-apres", "2-terrain-avant", "2-terrain-pendant", "2-terrain-apres")),
    ("ouverture", "Une partie neuve ouvre-t-elle avec des bâtiments prêts, aucun visiteur et un parking vide, puis une voiture qui arrive "
                  "par la route et dépose ses passagers ?",
     ["1-ouverture", "1-premiere-voiture", "1-premiers-visiteurs"], None, ()),
    ("parking", "Du niveau 1 au niveau 5, les places forment-elles des rangées continues, de même orientation, près de l’entrée, "
                "avec un espace libre d’un seul tenant ? Chaque niveau paraît-il terminé ? Du niveau 1 au niveau 10, le parking garde-t-il "
                "le même style, avec les mêmes arbres que le parc ?",
     [f"8-parking-{n:02}" for n in range(1, 11)], "parking", ()),
    ("modeles", "Chaque bâtiment, attraction, véhicule et personnage a-t-il une silhouette reconnaissable, une toiture et une façade "
                "travaillées, des matières distinctes et un aspect fini dès le niveau 1 ? L’enseigne d’entrée se lit-elle ? "
                "Rien ne s’enfonce ni ne flotte au bord des bassins, des pistes et des marches ?",
     ["1-accueil", "2-fiche", "4-parc-complet", "6-pres", "7-vedette"], "office", ()),
    ("office", "L’office est-il un vrai bâtiment (murs, porte, fenêtres, toit en volume, enseigne, accessoires) accordé au thème ?",
     ["1-office"], "office", ()),
    ("public", "Les spectateurs et personnages de décor ont-ils des corps, des tenues variées et des poses différentes, sans figurant raide ?",
     [], None, ("1-tribune", "6-tribune", "7-vedette")),
    ("boutons", "Aucun texte de bouton ne touche-t-il une icône, un bord ou une décoration, bonus actif et inactif, texte normal et agrandi ?",
     [f"8-ticket-{t}-{b}" for t in ("normal", "grand") for b in ("inactif", "actif")], None, ()),
)
CLES = [p[0] for p in POINTS]
CONSIGNE = """Tu juges un jeu que tu n'as pas construit. Lis d'abord {profil}.
Ouvre chaque image citée par {ou}/regard.html, à côté du niveau attendu.
Rends le contenu complet de {ou}/a-remplir.json, rempli : une phrase par image, un verdict et un constat par point.
Dans le doute, réponds « defaut ». Ne modifie aucun fichier du jeu.
"""


def image(fabrique, vue):
    """« paysage/… » vient du scénario commun, le reste de la revue"""
    return Path(fabrique) / ("" if "/" in vue else "revue") / f"{vue}.png"


def captures(fabrique):
    """vues à examiner pour chaque point, dans l'ordre de la grille"""
    return {cle: list(requis) + [v for v in plus if image(fabrique, v).is_file()] for cle, _, requis, _, plus in POINTS}


def signature(fabrique):
    """empreinte du verdict pour l'étape de livraison"""
    return empreinte(Path(fabrique) / "regard/verdict.json")


def vues(fabrique):
    return {v: empreinte(image(fabrique, v)) for L in captures(fabrique).values() for v in L if image(fabrique, v).is_file()}


def preparer(dossier):
    """écrire la page à montrer au juge et le verdict vierge à remplir"""
    f = Path(dossier) / "Fabrique"
    vus, manque = captures(f), []
    manque = [v for L in vus.values() for v in L if not image(f, v).is_file()]
    if manque:
        raise Refus("Captures à produire avant le regard extérieur", manque)
    ou = f / "regard"
    ou.mkdir(parents=True, exist_ok=True)
    blocs = []
    for cle, question, _, reference, _ in POINTS:
        images = "".join(f'<figure><img src="../{"" if "/" in v else "revue/"}{v}.png"><figcaption>{v}</figcaption></figure>' for v in vus[cle])
        if reference:      # copiée ici : le jeu peut vivre sur un autre disque que la fabrique
            shutil.copyfile(REFERENCES / (reference + ".png"), ou / f"attendu-{reference}.png")
            images += f'<figure class="r"><img src="attendu-{reference}.png"><figcaption>niveau attendu</figcaption></figure>'
        blocs.append(f"<section><h2>{cle}</h2><p>{escape(question)}</p><div>{images}</div></section>")
    (ou / "regard.html").write_text(
        '<!doctype html><meta charset="utf-8"><title>Regard extérieur</title><style>body{font:16px system-ui;margin:24px;background:#f5f2ec}'
        'div{display:flex;flex-wrap:wrap;gap:12px}figure{margin:0}img{height:520px;border-radius:8px}.r img{outline:4px solid #2a8a5f}</style>'
        + "".join(blocs), encoding="utf-8")
    modele = dict(juge="regard-exterieur", a_construit=None, vues=vues(f), captures={v: "" for v in vues(f)},
                  points=[dict(id=cle, verdict="", constat="") for cle in CLES])
    ecrire(ou / "a-remplir.json", modele)
    (ou / "consigne.txt").write_text(CONSIGNE.format(profil=IDLE / ".claude/agents/regard-exterieur.md", ou=ou), encoding="utf-8")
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
    dits = v.get("captures") if isinstance(v.get("captures"), dict) else {}
    muettes = [n for n in vues(f) if not isinstance(dits.get(n), str) or len(dits[n].strip()) < 12]
    if muettes:
        erreurs.append(f"{len(muettes)} capture(s) sans phrase du juge · " + ", ".join(muettes[:8]))
    phrases = [t.strip().casefold() for t in dits.values() if isinstance(t, str) and t.strip()]
    if phrases and max(map(phrases.count, phrases)) > 2:
        erreurs.append("La même phrase sert à plus de deux captures : écrire ce que chacune montre.")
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
        absentes = [c for c in requis if not image(f, c).is_file()]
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
