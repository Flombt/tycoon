"""Regard extérieur : un défaut visuel bloque la livraison, même si tous les contrôles automatiques passent.

Un premier jeu a été livré avec un office en toile, des spectateurs en cubes et un parking éparpillé : chaque mesure
était bonne et personne n'avait regardé. `regard <jeu>` prépare la grille et les captures à comparer. Un agent qui n'a
pas construit le jeu remplit le verdict. La livraison refuse un verdict absent, incomplet, périmé ou défavorable. Le juge écrit aussi une phrase par capture : une vue jamais ouverte se voit.
"""
from html import escape
from pathlib import Path
import shutil
import struct

from . import comparaison, conception
from .commun import Refus, USINE, ecrire, empreinte, lire
from .qa3d import dossier as qa3d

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
                "travaillées, des matières distinctes et un aspect fini dès le niveau 1 ? Quel nom lis-tu à l’entrée, "
                "sur la vue initiale puis au guichet ? "
                "Rien ne s’enfonce ni ne flotte au bord des bassins, des pistes et des marches ? "
                "Si plusieurs comptoirs partagent un quartier, que vend chacun dès le niveau 1 et au dernier niveau ? "
                "Note le produit reconnu à taille réelle avant de consulter les gros plans ou de lire les noms.",
     ["1-accueil", "2-fiche", "4-parc-complet", "6-pres", "7-vedette"], "office", ("5-guichet",)),
    ("office", "L’office est-il un vrai bâtiment (murs, porte, fenêtres, toit en volume, enseigne, accessoires) accordé au thème ?",
     ["1-office"], "office", ()),
    ("public", "Compare la vedette et les groupes embarqués, puis les figurants s’il y en a. Les corps, tenues et gestes "
               "sont-ils crédibles et variés, sans personne raide, superposée ou détachée de son support ? "
               "Une position commune imposée par le siège ou le manège est admise. Observe aussi le personnel "
               "aux guichets et sur les gros plans des comptoirs. Au guichet, quels visages et quelles mains restent "
               "visibles derrière les cadrans des clients servis ? Précise les postes concernés. "
               "Si le parc a des cabines, peut-on identifier leur usage et l’occupant est-il masqué pendant le service ?",
     [], None, ("1-tribune", "6-tribune", "7-vedette", "7-passagers")),
    ("boutons", "Aucun texte de bouton ne touche-t-il une icône, un bord ou une décoration, bonus actif et inactif, texte normal et agrandi ?",
     [f"8-ticket-{t}-{b}" for t in ("normal", "grand") for b in ("inactif", "actif")], None, ()),
)
CLES = [p[0] for p in POINTS]
CONSIGNE = """Tu juges un jeu que tu n'as pas construit. Lecture seule, uniquement les captures ci-dessous.
Les chemins partent du dossier regard communiqué par le pilote. Commence par ../revue/1-ouverture.png seul.
Indique ce qui attire le regard et le premier geste naturel. Observe ensuite les images à leur taille réelle.
Pour les vitrines, identifie chaque produit sur les petites silhouettes avant d'ouvrir le quartier et les gros plans.
Compare aussi aux trois références attendu-*.png. Ne leur attribue pas de commentaire dans le JSON.

Renvoie un seul objet JSON avec les champs suivants, sans modifier de fichier.
"juge" vaut "regard-exterieur". "a_construit" vaut false si tu es indépendant.
"serie" vaut "{serie}".
"captures" associe chaque clé située avant la flèche à une phrase précise, une fois par clé.
"points" est une liste de sept objets avec les champs "id", "verdict" ("conforme" ou "defaut") et "constat".
Donne les faits observables par point. En cas de doute, réponds "defaut".
"""


def image(fabrique, vue):
    """Les scénarios et les vues 3D ont leur propre dossier, les autres images viennent de la revue."""
    return Path(fabrique) / ("" if "/" in vue else "revue") / f"{vue}.png"


def _vitrines(f):
    """Sources du parc courant et noms neutres pour le juge, petites silhouettes avant les gros plans."""
    try:
        if lire(f / "etat.json", {}).get("paquet_fige"):
            return {}
        site = lire(f / "Site.json")
        if not isinstance(site.get("facilities"), list):
            raise ValueError("Liste des installations absente ou invalide dans Site.json.")
        quartiers, ids = {}, set()
        for lieu in site["facilities"]:
            if lieu.get("role") not in ("food", "drink", "shop") or lieu.get("batch") is True:
                continue
            nom, z = lieu["id"], lieu["zone"]
            if (not conception.identifiant(nom) or nom in ids or type(lieu.get("batch", False)) is not bool
                    or not isinstance(site.get("zones"), list) or type(z) is not int or not 0 <= z < len(site["zones"])):
                raise ValueError("Identifiant, mode ou quartier de comptoir invalide dans Site.json.")
            quartiers.setdefault(z, []).append(lieu)
            ids.add(nom)
        silhouettes, ensemble, details = {}, {}, {}
        for z, lieux in quartiers.items():
            if len(lieux) < 2:
                continue
            vue = f"4-quartier-{z + 1}"
            ensemble[vue] = vue
            for i, lieu in enumerate(lieux, 1):
                nom = lieu["id"]
                cfg = qa3d.parametrer(f.parent, nom)
                n = len(lieu["levels"]) if isinstance(lieu.get("levels"), list) else 0
                if not n or set(cfg["levels"]) != {str(k + 1) for k in range(n)}:
                    raise ValueError(f"{nom} · niveaux différents entre Site.json et les modèles.")
                images = (qa3d.chemin(f.parent, cfg) / "images").relative_to(f).as_posix()
                code = f"vitrine-{z + 1}-{i}"
                for k in dict.fromkeys((1, n)):
                    silhouettes[f"{images}/n{k}-echelle"] = f"{code}-n{k}"
                details[f"5-service-{nom}"] = f"{code}-comptoir"
        return silhouettes | ensemble | details
    except (OSError, ValueError, TypeError, KeyError, AttributeError, IndexError, OverflowError) as exc:
        raise Refus("Comptoirs à vérifier", [f"Vérifier Site.json et les modèles du parc · {exc}"]) from exc


def captures(fabrique, vitrines=None):
    """vues à examiner pour chaque point, dans l'ordre de la grille"""
    from .preuves import groupes_pleins, vues_cabines
    f = Path(fabrique)
    if vitrines is None:
        vitrines = _vitrines(f)
    vus = {cle: list(requis) + [v for v in plus if image(fabrique, v).is_file()] for cle, _, requis, _, plus in POINTS}
    vus["modeles"] = [*vitrines, *vus["modeles"]]
    if not lire(f / "etat.json", {}).get("paquet_fige"):
        site = lire(f / "Site.json", {})
        groupes, erreurs = groupes_pleins(site)
        cabines, anomalies = vues_cabines(site)
        erreurs.extend(anomalies)
        if erreurs:
            raise Refus("Groupes à examiner", erreurs)
        vus["public"].extend(groupes)
        vus["public"].extend(cabines)
        if any(fac.get("role") == "entrance" for fac in site.get("facilities", [])):
            if "5-guichet" not in vus["modeles"]:
                vus["modeles"].append("5-guichet")
            if "5-guichet" not in vus["public"]:
                vus["public"].append("5-guichet")
        for fac in site.get("facilities", []):
            if fac.get("batch") or fac.get("role") not in ("food", "drink", "shop"):
                continue
            vue = "5-service-" + fac["id"]
            if vue not in vitrines and image(f, vue).is_file():
                vus["public"].append(vue)
    return vus


def signature(fabrique):
    """empreinte du verdict pour l'étape de livraison"""
    return empreinte(Path(fabrique) / "regard/verdict.json")


def _empreintes(f, vus, vitrines):
    # Un autre dossier 3D invalide le verdict même quand le rendu paraît identique.
    return {vitrines.get(v, v): qa3d.signature([v, empreinte(p)]) if v in vitrines else empreinte(p)
            for liste in vus.values() for v in liste if (p := image(f, v)).is_file()}


def vues(fabrique):
    vitrines = _vitrines(Path(fabrique))
    return _empreintes(fabrique, captures(fabrique, vitrines), vitrines)


def _serie(empreintes):
    """Un lecteur limité aux captures peut renvoyer une seule référence pour tout le dossier."""
    references = {r: empreinte(REFERENCES / f"{r}.png") for _, _, _, r, _ in POINTS if r}
    return qa3d.signature([empreintes, POINTS, references])


def _verifier_vitrines(f, vitrines, copies=False):
    erreurs, connus = [], {}
    for v, code in vitrines.items():
        p = image(f, v)
        pixels = comparaison.empreinte_vue_portrait(f, p.relative_to(f).as_posix())
        if not pixels:
            erreurs.append(f"{v} · capture portrait absente ou invalide.")
            continue
        if v.startswith("Qualite3D/"):
            # La vue « échelle » du contrôle 3D est rendue au format natif, sans recadrage.
            with p.open("rb") as flux:
                if flux.read(24)[16:] != struct.pack(">II", 486, 864):
                    erreurs.append(f"{v} · vue à l’échelle attendue en 486 × 864.")
        if pixels in connus:
            erreurs.append(f"{v} · même image que {connus[pixels]}.")
        else:
            connus[pixels] = v
        if copies:
            copie = f / "regard" / f"{code}.png"
            if not copie.is_file() or qa3d.digest(copie) != qa3d.digest(p):
                erreurs.append(f"{code} · vue remise au juge absente ou modifiée.")
    return erreurs


def preparer(dossier):
    """écrire la page à montrer au juge et le verdict vierge à remplir"""
    f = Path(dossier) / "Fabrique"
    vitrines = _vitrines(f)
    vus = captures(f, vitrines)
    manque = [v for L in vus.values() for v in L if v not in vitrines and not image(f, v).is_file()]
    manque.extend(_verifier_vitrines(f, vitrines))
    if manque:
        raise Refus("Captures à produire avant le regard extérieur", manque)
    ou = f / "regard"
    ou.mkdir(parents=True, exist_ok=True)
    for v, code in vitrines.items():
        shutil.copyfile(image(f, v), ou / f"{code}.png")

    def chemin(v):
        return f"{vitrines[v]}.png" if v in vitrines else "../" + image(f, v).relative_to(f).as_posix()

    def figure(v):
        titre = vitrines.get(v, v)
        src = chemin(v)
        return f'<figure><img src="{escape(src)}" alt="{escape(titre)}"><figcaption>{escape(titre)}</figcaption></figure>'

    blocs, consignes = [], []
    for cle, question, _, reference, _ in POINTS:
        consignes.append(f"\n{cle} · {question}\n" +
                         "\n".join(f"{vitrines.get(v, v)} → {chemin(v)}" for v in vus[cle]))
        images = "".join(figure(v) for v in vus[cle] if v not in vitrines)
        if reference:      # copiée ici : le jeu peut vivre sur un autre disque que la fabrique
            consignes.append(f"attendu-{reference}.png")
            shutil.copyfile(REFERENCES / (reference + ".png"), ou / f"attendu-{reference}.png")
            images += f'<figure class="r"><img src="attendu-{reference}.png"><figcaption>niveau attendu</figcaption></figure>'
        avant = ""
        if cle == "modeles" and vitrines:
            petites = "".join(figure(v) for v in vitrines if v.startswith("Qualite3D/"))
            parc = "".join(figure(v) for v in vitrines if not v.startswith("Qualite3D/"))
            avant = (f"<h3>Silhouettes à 100 %</h3><div>{petites}</div>"
                     f"<details><summary>Après identification, comparer le quartier et les comptoirs</summary><div>{parc}</div></details>")
        blocs.append(f"<section><h2>{cle}</h2><p>{escape(question)}</p>{avant}<div>{images}</div></section>")
    (ou / "regard.html").write_text(
        '<!doctype html><meta charset="utf-8"><title>Regard extérieur</title><style>body{font:16px system-ui;margin:24px;background:#f5f2ec}'
        'div{display:flex;flex-wrap:wrap;gap:12px}figure{margin:0}img{display:block}.r img{outline:4px solid #2a8a5f}'
        'summary{cursor:pointer;padding:16px 0;font-weight:bold}</style>'
        + "".join(blocs), encoding="utf-8")
    empreintes = _empreintes(f, vus, vitrines)
    serie = _serie(empreintes)
    modele = dict(juge="regard-exterieur", a_construit=None, serie=serie, vues=empreintes, captures=dict.fromkeys(empreintes, ""),
                  points=[dict(id=cle, verdict="", constat="") for cle in CLES])
    ecrire(ou / "a-remplir.json", modele)
    (ou / "consigne.txt").write_text(CONSIGNE.format(serie=serie) + "\n".join(consignes) + "\n",
                                    encoding="utf-8")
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
    try:
        vitrines = _vitrines(f)
        vus = captures(f, vitrines)
        erreurs = _verifier_vitrines(f, vitrines, copies=True)
        empreintes = _empreintes(f, vus, vitrines)
        # Une ancienne archive pouvait décrire chaque vue sans l'empreinte des questions.
        # Les nouveaux formulaires détaillés et la consigne courte engagent la même série.
        archive = False
        if "serie" not in v and "vues" in v and lire(f / "etat.json", {}).get("paquet_fige") is True:
            ancien = lire(f / "regard/a-remplir.json", {})
            archive = (isinstance(ancien, dict) and "serie" not in ancien and ancien.get("vues") == empreintes
                       and ancien.get("juge") == "regard-exterieur" and isinstance(ancien.get("captures"), dict)
                       and set(ancien["captures"]) == set(empreintes))
        if v.get("juge") != "regard-exterieur" or (not archive and v.get("serie") != _serie(empreintes)):
            erreurs.append("Série ou lecteur différent du dossier remis au juge.")
        for ref in sorted({r for _, _, _, r, _ in POINTS if r}):
            copie = f / "regard" / f"attendu-{ref}.png"
            if not copie.is_file() or qa3d.digest(copie) != qa3d.digest(REFERENCES / f"{ref}.png"):
                erreurs.append(f"{ref} · référence remise au juge absente ou modifiée.")
    except Refus as exc:
        return exc.defauts
    except (ValueError, TypeError, AttributeError):
        return ["État ou formulaire du regard extérieur illisible. Refaire contrôler les captures."]
    except OSError as exc:
        return [f"Captures illisibles · {exc}"]
    if v.get("a_construit") is not False:
        erreurs.append("Le juge doit déclarer qu’il n’a pas construit le jeu (a_construit : false).")
    if ("vues" in v or "serie" not in v) and v.get("vues") != empreintes:
        erreurs.append("Les captures ont changé depuis ce verdict : refaire regarder les vues actuelles.")
    dits = v.get("captures") if isinstance(v.get("captures"), dict) else {}
    muettes = [n for n in empreintes if not isinstance(dits.get(n), str) or len(dits[n].strip()) < 12]
    if muettes:
        erreurs.append(f"{len(muettes)} capture(s) sans phrase du juge · " + ", ".join(muettes[:8]))
    if set(dits) - set(empreintes):
        erreurs.append("Commentaires étrangers à la série de captures.")
    phrases = [" ".join(t.casefold().split()) for t in dits.values() if isinstance(t, str) and t.strip()]
    if len(set(phrases)) != len(phrases):
        erreurs.append("La même phrase sert à plusieurs captures. Décrire ce que chacune montre.")
    liste = v.get("points")
    points = {}
    for p in liste if isinstance(liste, list) else []:
        if not isinstance(p, dict):
            continue
        cle = str(p.get("id"))
        if cle not in CLES:
            erreurs.append("Point étranger à la grille de lecture.")
        if cle in points:      # un second avis plus doux n'efface pas le premier
            erreurs.append(f"{cle} · deux verdicts pour le même point : garder la réponse d'origine du juge")
        points.setdefault(cle, p)
    for cle, question, requis, _, _ in POINTS:
        p = points.get(cle, {})
        absentes = [c for c in vus[cle] if c not in vitrines and not image(f, c).is_file()]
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
