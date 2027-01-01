"""Cadrer une production à partir de la phrase d'origine et du kit local."""
import ast
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import unicodedata

from .commun import IDLE, JEUX, USINE, Refus, ecrire, lire

REFERENCES = USINE / ".agents/skills/idle-game-factory/references"
CAPTURES = REFERENCES / "captures"
MODELES = {
    "ski": ("Ski Tycoon", {"accueil": "snowlift-130/accueil.png", "fiche": "snowlift-130/fiche.png",
                           "parc": "ski/domaine.jpg"}),
    "via-ferrata": ("Via Ferrata", {"accueil": "via-ferrata/depart.jpg", "fiche": "via-ferrata/fiche.jpg",
                                   "parc": "via-ferrata/canyoning-niveau-5.jpg"}),
    "espace": ("La Belle Étoile", {"accueil": "espace/accueil.png", "parc": "espace/panorama.png"}),
}


def exemples():
    return {f.stem: f for f in sorted((USINE / "exemples").glob("*.json"))}


def _arbre(source):
    try:
        return ast.parse(source.read_text(encoding="utf-8-sig"), filename=str(source))
    except (OSError, UnicodeError, SyntaxError) as e:
        raise Refus("Module d’exemple illisible", [f"{source.name} · {e}"]) from e


def _declarations(source, arbre, socle):
    """Inscriptions littérales de premier niveau, sans évaluer les fonctions Blender."""
    registres = {"COMMUNS": "décor", "ESCALES": "événement"}
    modules = {"communs"}
    imports = {}

    def registre(cible):
        if isinstance(cible, ast.Name):
            return imports.get(cible.id)
        if isinstance(cible, ast.Attribute) and isinstance(cible.value, ast.Name) and cible.value.id in modules:
            return registres.get(cible.attr)

    def litteral(noeud):
        if isinstance(noeud, ast.Constant) and isinstance(noeud.value, str):
            return noeud.value
        raise Refus("Nom de modèle non résolu", [f"{source.name} · indiquer une clé littérale"])

    def cles(dictionnaire):
        if isinstance(dictionnaire, ast.Dict):
            for cle, valeur in zip(dictionnaire.keys, dictionnaire.values):
                if cle is None:
                    yield from cles(valeur)
                else:
                    yield litteral(cle)
        elif isinstance(dictionnaire, ast.Call) and getattr(dictionnaire.func, "id", None) == "dict":
            yield from arguments(dictionnaire)
        else:
            raise Refus("Registre non résolu", [f"{source.name} · indiquer un dictionnaire à clés littérales"])

    def arguments(appel):
        for valeur in appel.args:
            yield from cles(valeur)
        for mot in appel.keywords:
            if mot.arg is None:
                yield from cles(mot.value)
            else:
                yield mot.arg

    for instruction in arbre.body:
        if isinstance(instruction, ast.Import):
            modules.update(a.asname or a.name for a in instruction.names if a.name == "communs")
        elif isinstance(instruction, ast.ImportFrom) and instruction.module == "communs":
            for a in instruction.names:
                if a.name == "*":
                    imports.update(registres)
                elif a.name in registres:
                    imports[a.asname or a.name] = registres[a.name]
        elif isinstance(instruction, ast.FunctionDef):
            for dec in instruction.decorator_list:
                if isinstance(dec, ast.Call) and isinstance(dec.func, ast.Name) and dec.func.id == "gabarit":
                    for nom in dec.args:
                        yield "gabarit", litteral(nom)
        elif isinstance(instruction, ast.Assign):
            for cible in instruction.targets:
                if socle and isinstance(cible, ast.Name) and cible.id in registres:
                    imports[cible.id] = registres[cible.id]
                    for nom in cles(instruction.value):
                        yield registres[cible.id], nom
                elif isinstance(cible, ast.Subscript) and (type_modele := registre(cible.value)):
                    yield type_modele, litteral(cible.slice)
        elif isinstance(instruction, ast.Expr) and isinstance(instruction.value, ast.Call):
            methode = instruction.value.func
            if (isinstance(methode, ast.Attribute) and methode.attr == "update"
                    and (type_modele := registre(methode.value))):
                for nom in arguments(instruction.value):
                    yield type_modele, nom


def _imports_freres(source, arbre, voisins):
    """batir.py ajoute modeles au chemin Python et importe les .py sans paquet."""
    for instruction in ast.walk(arbre):
        if isinstance(instruction, ast.Import):
            noms = (a.name for a in instruction.names)
        elif isinstance(instruction, ast.ImportFrom):
            if instruction.level:
                raise Refus("Import relatif incompatible avec l’export Blender",
                            [f"{source.name} · ligne {instruction.lineno} · importer le module par son nom"])
            noms = (instruction.module,)
        else:
            continue
        for nom in noms:
            if nom in voisins:
                yield voisins[nom]


def sources_exemple(concept, dossier):
    """Résoudre les mêmes bâtiments, décors et événements que l’export dans atelier/batir.py."""
    from atelier import escales, themes
    from atelier.traces import GABARIT
    communs = [USINE / "atelier/gabarits.py", USINE / "atelier/communs.py"]
    voisins = {f.stem: f for f in sorted((dossier / "modeles").glob("*.py"))}
    arbres = {}
    catalogue = {"gabarit": {GABARIT: None}, "décor": {}, "événement": {}}
    for source in [*communs, *voisins.values()]:
        arbre = _arbre(source)
        if source not in communs:
            arbres[source] = arbre
        for famille, nom in _declarations(source, arbre, source in communs):
            if nom in catalogue[famille]:
                raise Refus(f"Deux définitions du même {famille}", [nom, source.name])
            catalogue[famille][nom] = None if source in communs else source

    familles = themes.decor(concept.get("ambiance", {}))
    evenement = escales.choix(concept)
    requis = {"gabarit": {i["decor3d"] for i in concept["installations"]},
              "décor": {nom for groupe in familles.values() for nom in groupe},
              "événement": {evenement["modele"]} if evenement else set()}
    modules = set()
    for famille, noms in requis.items():
        absents = noms - catalogue[famille].keys()
        if absents:
            raise Refus(f"{famille.capitalize()} absent du catalogue", sorted(absents))
        modules.update(catalogue[famille][n] for n in noms if catalogue[famille][n] is not None)
    a_lire = sorted(modules)
    while a_lire:
        source = a_lire.pop()
        for voisin in _imports_freres(source, arbres[source], voisins):
            if voisin not in modules:
                modules.add(voisin)
                a_lire.append(voisin)
    return sorted(modules)


def paysage_exemple(source):
    """Refuser une recette cassée dès le contrôle du catalogue."""
    from . import unity
    paysage = source.parent / "paysages" / source.name
    if not paysage.is_file():
        return None
    try:
        unity.kit_paysage().verifier_recette(lire(paysage))
    except (OSError, ValueError, TypeError, KeyError, AttributeError) as exc:
        raise Refus("Recette de paysage inutilisable", [f"{paysage.name} · {exc}"]) from exc
    return paysage


def instancier(nom, ou=None, identifiant=None):
    """Rejouer les sources du catalogue dans un nouveau dossier, sans état partagé."""
    from . import chaine, conception
    catalogue = exemples()
    if nom not in catalogue:
        raise Refus("Exemple inconnu", sorted(catalogue))
    source = catalogue[nom]
    c = conception.exiger(lire(source))
    if identifiant is not None:
        c["id"] = identifiant
        conception.exiger(c)
    modules = sources_exemple(c, source.parent)
    racine = Path(ou or JEUX)
    cible = racine / c["id"]
    if cible.exists() or cible.is_symlink():
        raise Refus("Destination déjà utilisée", [f"Conserver {cible} et choisir --ou ou --id"])
    racine.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=racine) as tmp:
        nouveau = chaine.nouveau(c["id"], f"Exemple du catalogue · {c['titre']}", tmp)
        fabrique = nouveau / "Fabrique"
        ecrire(fabrique / "concept.json", c)
        paysage = paysage_exemple(source)
        if paysage is not None:
            shutil.copyfile(paysage, fabrique / "Paysage.json")
        if modules:
            (fabrique / "modeles").mkdir()
            for module in modules:
                shutil.copyfile(module, fabrique / "modeles" / module.name)
        nouveau.rename(cible)
    return cible


def choisir_reference(idee):
    mots = "".join(c for c in unicodedata.normalize("NFD", idee.casefold())
                   if not unicodedata.combining(c)).replace("-", " ")
    if "via ferrata" in mots or ("snowlift" not in mots and
                               any(m in mots for m in ("canyoning", "accrobranche", "escalade"))):
        return "via-ferrata"
    if re.search(r"\b(?:spatia(?:l|le|les|ux)|orbita(?:l|le|les|ux)|galaxie|lune|planetes?)\b|\bl['’]espace\b", mots):
        return "espace"
    return "ski"


def brief(idee, reference=None):
    idee = idee.strip()
    if not idee:
        raise Refus("Préciser l'idée du jeu", ["Passer la phrase d'origine en argument ou avec --stdin."])
    racine = IDLE if (IDLE / "docs/prompt.py").is_file() else USINE / "depot"
    prompt = subprocess.run([sys.executable, "-B", str(racine / "docs/prompt.py"), "--stdin"],
                            input=idee, capture_output=True, encoding="utf-8", check=True).stdout.strip()
    nom, vues = MODELES[reference or choisir_reference(idee)]
    images = "\n".join(f"- {cle} · {(CAPTURES / chemin).relative_to(IDLE).as_posix()}"
                       for cle, chemin in vues.items())
    return f"""Brief de travail issu de `usine demarrer`. Utilise-le pour poursuivre dans ce chat.

{prompt}

## Préparation de la fabrication

Ouvre les images suivantes de {nom}, puis choisis le cadre, la densité et les gestes à reprendre.
{images}

Suis dans l’ordre les onze étapes obligatoires en tête de IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md.
La chaîne refuse d’avancer sans la preuve de chaque étape. `python -B -m usine etat <jeu>` dit laquelle manque.
Dès la création, ouvre Fabrique/REPOSITORY.md et applique le Repository Engine avec `python -B -m usine ressources <jeu>`. Prépare les lots avec `--gabarit <phase>` : sélectionne les chemins requis et justifie chaque unité écartée. Chaque phase refuse les ressources sans décision et preuve. Lis aussi Fabrique/REPOSITORY-priorites.md. Capitalise dès la découverte ; avant livraison, `usine capitaliser <jeu> --gabarit` puis revue indépendante et `--valider`. Après livraison réussie, `--integrer` et publication des progrès du kit.
Applique aussi IDLE_GAME_FACTORY/.agents/skills/tycoon-notifications/SKILL.md pour choisir le rappel de l’étape 2.
Les commandes se lancent depuis IDLE_GAME_FACTORY. Points à ne pas oublier pendant ces étapes :

- Étape 2. Fixe un lieu précis, la première action, le premier achat accessible et son effet, une attraction
  reconnaissable au départ et la vedette que le joueur découvrira plus tard.
- Étape 3. `python -B -m usine nouveau <jeu> "<demande d’origine>"` crée le dossier, `python -B -m usine previsualiser <jeu>`
  dessine le plan et les vues cibles. Ouvre-les et affine la composition avant de modeler.
- Étape 4. Pour un parcours sur mesure, `python -B -m usine attraction <jeu> <installation> <passerelle|descente>`.
- Étape 8. `python -B -m usine comparer <jeu> --jouer` rapproche la revue, les vues cibles et les références.
"""
