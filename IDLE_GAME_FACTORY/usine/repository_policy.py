"""Politique de pertinence, indépendante de l'IA et de ses déclarations.

Les unités sont des sujets à examiner, non des assets à copier. Les indices
positifs imposent une consultation ; l'absence de mot-clé ne dispense de rien.
"""
import re
import unicodedata
from pathlib import PurePosixPath

from .commun import Refus, lire

REFERENCES = "IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures"

# Chemins explicites : ne pas remplacer un guide pertinent par un fichier
# quelconque de la même famille. Les miroirs d'agents ne comptent qu'une fois.
COMMUN = {
    "validation-premiere-partie": ["IDLE_GAME_FACTORY/validation/premiere-partie/GUIDE-INTERACTIF.md"],
    "references-visuelles": [f"{REFERENCES}/qualite/{n}.png" for n in ("paysage", "parking", "office")],
    "registre-bugs": ["BUGS-ET-CORRECTIONS/README.md",
                      "BUGS-ET-CORRECTIONS/09-prevention/01-plan-de-tests-pour-un-autre-jeu.md",
                      "IDLE_GAME_FACTORY/defauts.json"],
    "catalogue-agents": [f".claude/agents/{n}.md" for n in
                         ("direction-artistique", "regard-exterieur", "qa-vision", "qa-capitalisation")],
    "mecaniques": ["IDLE_GAME_FACTORY/mecaniques/README.md"],
    "kit-paysage": ["KIT_PAYSAGE/README.md", "KIT_PAYSAGE/bibliotheque.json"],
    "kit-billetterie": ["KIT_BILLETTERIE/README.md", "KIT_BILLETTERIE/fiche.json"],
}
THEMES = {
    "restauration": {
        "modes": ["kit-restauration"],
        "fichiers": {"kit-restauration": ["KIT_RESTAURATION/README.md", "KIT_RESTAURATION/fiche.json"]},
    },
    "eau": {
        "modes": ["validation-maritime"],
        "fichiers": {
            "validation-maritime": ["IDLE_GAME_FACTORY/validation/maritime/README.md",
                                    "IDLE_GAME_FACTORY/validation/maritime/navigation.py"],
            "exemples": ["IDLE_GAME_FACTORY/exemples/parc-aquatique.json"],
            "catalogue-agents": [".claude/agents/qa-eau-visuelle.md", ".claude/agents/qa-navigation.md"],
        },
    },
    "reseau": {
        "modes": ["validation-premiere-partie", "validation-mecaniques"],
        "fichiers": {
            "validation-premiere-partie": ["IDLE_GAME_FACTORY/validation/premiere-partie/RESEAUX-DE-TRANSPORT.md"],
            "mecaniques": ["IDLE_GAME_FACTORY/mecaniques/reperes.json"],
        },
    },
    "circuit": {
        "modes": [],
        "fichiers": {"atelier-modeles": ["IDLE_GAME_FACTORY/atelier/traces.py"],
                     "catalogue-agents": [".claude/agents/qa-cycles.md", ".claude/agents/qa-collisions.md"]},
    },
    "mobile": {
        "modes": ["guide-telephone", "validation-notifications"],
        "fichiers": {},
    },
    "montage": {"modes": ["skill-tycoon-montage"], "fichiers": {}},
    "publication": {"modes": ["skill-tycoon-publication"], "fichiers": {}},
}


def _norm(texte):
    return "".join(c for c in unicodedata.normalize("NFKD", str(texte).casefold())
                   if not unicodedata.combining(c))


def _contient(texte, mots):
    return any(re.search(r"(?<!\w)" + re.escape(mot) + r"(?:s|x)?(?!\w)", texte) for mot in mots)


def _textes(valeur):
    if isinstance(valeur, str):
        yield valeur
    elif isinstance(valeur, dict):
        for v in valeur.values():
            yield from _textes(v)
    elif isinstance(valeur, list):
        for v in valeur:
            yield from _textes(v)


def themes(p):
    c = getattr(p, "concept", {}) or {}
    c = c if isinstance(c, dict) else {}
    installations = c.get("installations", [])
    installations = [i for i in installations if isinstance(i, dict)] if isinstance(installations, list) else []
    roles = {_norm(i.get("role")) for i in installations if isinstance(i.get("role"), str)}
    decors = {_norm(i.get("decor3d", "")) for i in installations}
    modes = {_norm(i.get("mode", "")) for i in installations}
    description = [c.get(k, "") for k in ("titre", "theme", "univers")]
    description.extend({k: i.get(k, "") for k in ("id", "titre", "action", "decor3d", "parcours", "monture")}
                       for i in installations)
    parking = c.get("parking")
    if isinstance(parking, dict):
        description.append(parking.get("terrain", {}))
    try:
        demande = lire(p.f / "demande.json", {})
        demande = _norm(demande.get("demande", "")) if isinstance(demande, dict) else ""
    except (OSError, ValueError):
        demande = ""
    texte = _norm(" ".join(_textes(description))) + " " + demande
    resultat = {}
    if roles & {"food", "drink"} or _contient(texte, ("restaurant", "buvette", "restauration", "cafeteria", "bar")):
        resultat["restauration"] = "service de restauration ou de boisson"
    if decors & {"bassin", "bains", "vagues", "riviere", "marina", "ponton"} or _contient(
            texte, ("bateau", "marina", "bassin", "piscine", "aquatique", "portuaire", "navire", "littoral", "riviere")):
        resultat["eau"] = "milieu aquatique, bassin, rive ou navigation"
    if _contient(texte, ("train", "ferroviaire", "tram", "tramway", "aeroport", "marina", "gare", "rail")):
        resultat["reseau"] = "réseau de transport spécialisé"
    if modes & {"circuit"} or _contient(texte, ("kart", "karting", "circuit", "piste", "wagon", "carrousel")):
        resultat["circuit"] = "cycle ou parcours d'attraction"
    cible = _norm(" ".join(_textes([c.get("plateforme"), c.get("cible"), demande])))
    mobile = _contient(cible, ("android", "iphone", "ios", "apk", "aab", "telephone")) or _contient(
        _norm(" ".join(_textes([c.get("plateforme"), c.get("cible")]))), ("mobile",))
    negation = re.search(r"(?:pas de|sans|aucun)\s+(?:version\s+)?(?:apk|aab|android|mobile|telephone)\b|windows\s+uniquement", cible)
    if mobile and not negation:
        resultat["mobile"] = "plateforme mobile explicitement demandée"
    if _contient(demande, ("bande-annonce", "montage", "trailer", "cinematique")) and not re.search(
            r"(?:pas de|sans|aucun)\s+(?:montage|trailer|bande-annonce|cinematique)\b", demande):
        resultat["montage"] = "montage demandé"
    if _contient(demande, ("publier", "publication", "push", "pousser")) and not re.search(
            r"(?:pas de|sans|aucun)\s+(?:publication|push)\b|(?:ne|n')\s*(?:publie|pousse|push)\w*\s+pas", demande):
        resultat["publication"] = "publication explicitement demandée"
    return resultat


# Les modules d'infrastructure ne sont pas des décisions de gameplay distinctes.
# Conserver tous les chemins et leurs empreintes ; les nouveaux modules non classés
# restent des unités autonomes, afin qu'aucune ressource inconnue ne disparaisse.
GROUPES_OUTILS_INTERNES = {
    "infrastructure-cli": {"__init__", "__main__", "commun"},
    "maintenance-publication": {"coherence", "equipe", "garde_git", "lots", "references"},
    "repository-engine": {"repository", "repository_learning", "repository_policy"},
    "preuves-et-scelles": {"preuves", "scelles"},
}


def _unite(nom, chemin):
    p = PurePosixPath(chemin)
    if nom == "catalogue-agents":
        return p.stem
    if nom == "references-visuelles":
        reste = p.relative_to(REFERENCES).parts if chemin.startswith(REFERENCES + "/") else p.parts
        return reste[0] if len(reste) > 1 else "racine"
    if nom == "registre-bugs":
        return p.parts[1] if p.parts[0] == "BUGS-ET-CORRECTIONS" and len(p.parts) > 2 else "index-et-registre"
    if nom in ("atelier-modeles", "outils-usine"):
        reste = p.parts[2:]
        if nom == "outils-usine" and len(reste) == 1:
            for groupe, modules in GROUPES_OUTILS_INTERNES.items():
                if p.stem in modules:
                    return groupe
        return reste[0] if len(reste) > 1 else p.stem
    if nom == "exemples":
        return p.stem if len(p.parts) == 3 else p.parts[2] + "/" + p.stem
    if nom == "mecaniques":
        return p.parts[2] if len(p.parts) > 3 else "catalogue"
    if nom.startswith("kit-"):
        if len(p.parts) <= 2:
            return "catalogue"
        # Garder les collections de modèles assez fines, sans traiter chaque
        # export ou texture comme une décision de conception indépendante.
        return "/".join(p.parts[1:3]) if p.parts[1] == "FBX" and len(p.parts) > 3 else p.parts[1]
    if nom == "validation-equipe" and len(p.parts) == 4 and p.suffix == ".py" and p.stem.startswith("test_"):
        # La suite de régression de la fabrique est un sujet de maintenance,
        # pas une obligation de lire un fichier par test pour chaque jeu.
        return "tests-internes-fabrique"
    if nom.startswith("validation-"):
        reste = p.parts[3:]
        return reste[0] if len(reste) > 1 else p.stem
    if nom.startswith("experience-"):
        return "rapports" if p.suffix == ".md" else "grilles"
    if nom == "integrations":
        return p.parts[1] if len(p.parts) > 2 else "catalogue"
    return p.stem


def est_famille(nom):
    return nom in {"catalogue-agents", "references-visuelles", "atelier-modeles", "mecaniques",
                   "exemples", "outils-usine", "registre-bugs", "integrations"} or nom.startswith(("kit-", "validation-", "experience-"))


def unites(nom, fichiers):
    if not est_famille(nom):
        return {}
    resultat = {}
    for chemin in fichiers:
        cle = _unite(nom, chemin)
        resultat.setdefault(cle, []).append(chemin)
    return dict(sorted(resultat.items()))


def verifier_catalogue(ressources):
    """Un chemin contractuel supprimé doit faire échouer le catalogue, pas disparaître."""
    attendus = {}
    for grille in [COMMUN] + [v["fichiers"] for v in THEMES.values()]:
        for nom, chemins in grille.items():
            attendus.setdefault(nom, set()).update(chemins)
    absents = [f"{nom} · {chemin}" for nom, chemins in attendus.items() for chemin in sorted(chemins)
               if chemin not in ressources.get(nom, {}).get("fichiers", [])]
    if absents:
        raise Refus("Contrat de pertinence incomplet", absents)


def contextualiser(p, ressources):
    actifs = themes(p)
    modes = {n for theme in actifs for n in THEMES[theme]["modes"]}
    requis = {n: {f: "socle commun" for f in chemins} for n, chemins in COMMUN.items()}
    for theme, raison in actifs.items():
        for n, chemins in THEMES[theme]["fichiers"].items():
            requis.setdefault(n, {}).update({f: raison for f in chemins})
    resultat = {}
    for n, r in ressources.items():
        fichiers = r["fichiers"]
        chemins = {f: raison for f, raison in requis.get(n, {}).items() if f in fichiers}
        resultat[n] = dict(r, unites=unites(n, fichiers), requis=chemins)
        if (n in modes or chemins) and r["mode"] == "conditionnel":
            resultat[n]["mode"] = "obligatoire"
    return resultat


def partition(r, retenus, ecartes, note_valide):
    """Valider que chaque sujet est choisi ou examiné puis écarté explicitement."""
    unites_ = r.get("unites", {})
    retenus = set(retenus)
    requis = set(r.get("requis", {}))
    if requis - retenus:
        return "chemins requis non retenus : " + ", ".join(sorted(requis - retenus))
    choisis = {u for u, fichiers in unites_.items() if retenus.intersection(fichiers)}
    ignores = set()
    if ecartes is None:
        ecartes = []
    if not isinstance(ecartes, list):
        return "exclusions d’unités invalides"
    for groupe in ecartes:
        if not isinstance(groupe, dict) or set(groupe) != {"unites", "raison"} or not note_valide(groupe["raison"]):
            return "justification précise attendue pour chaque groupe d’unités écartées"
        noms = groupe["unites"]
        if not isinstance(noms, list) or not noms or not all(isinstance(n, str) for n in noms):
            return "liste d’unités écartées invalide"
        if len(set(noms)) != len(noms) or set(noms) & (choisis | ignores) or not set(noms) <= set(unites_):
            return "unité inconnue, retenue et écartée, ou répétée"
        ignores.update(noms)
    manque = set(unites_) - choisis - ignores
    return ("unités non traitées : " + ", ".join(sorted(manque))) if manque else None
