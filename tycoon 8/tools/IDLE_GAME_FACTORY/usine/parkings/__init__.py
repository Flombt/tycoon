"""Bibliothèque de parkings : neuf familles, vingt-sept configurations, dix niveaux chacune.

Le reste de l'usine ne connaît que `pour(concept)` : un parking répond toujours aux mêmes questions, qu'il soit l'ancien grand
parking (`classique`) ou l'un des nouveaux. Le choix d'un jeu est figé dans `Fabrique/parking.json` à l'étape concept."""
import functools
import json
from pathlib import Path

from .. import parking as base

COUDE = 24.0            # rayon du virage de la route, de chaque côté
ANGLE = 82.0            # la route quitte le parc vers le sud, elle ne le traverse plus


class Classique:
    """l'ancien grand parking, inchangé"""
    ref, taille, neuf, style = "classique", "moyen", False, {}

    def __init__(self, dalle=False):
        self.dalle = dalle

    noms = [q[0] for q in base.NIVEAUX]
    capacite = staticmethod(base.capacite)
    donnees = staticmethod(base.donnees)

    def ouest_est(self, n):
        return base.ailes_orbitales(n) if self.dalle else (base.OUEST[n - 1], base.EST[n - 1])

    def sud(self, n):
        return -7.0

    def reserve(self):
        return min(base.OUEST), max(base.EST), -7.0

    def fosses(self, n):
        return []

    def clairieres(self, n):
        return []


class Bibliotheque:
    neuf = True

    def __init__(self, ref, taille, style):
        from . import catalogue
        self.cat, self.ref, self.taille, self.style = catalogue, ref, taille, style
        self.famille = ref.split("/")[0]
        # L'atelier y dessine dès le premier niveau l'allée, les plantations et les bandes des places.
        self.parvis_integre = self.famille == "vegetalise" or bool(style.get("premier_plante"))
        self.noms = list(catalogue.FAMILLES[self.famille]["niveaux"])

    def niveau(self, n):
        return self.cat.niveau(self.ref, n, self.taille)

    def capacite(self, n):
        return self.niveau(n).capacite

    def donnees(self, n):
        return self.niveau(n).donnees()

    def ouest_est(self, n):
        return emprise(self.ref, n, self.taille)[:2]

    def sud(self, n):
        return emprise(self.ref, n, self.taille)[2]

    def reserve(self):
        q = [emprise(self.ref, n, self.taille) for n in range(1, 11)]
        return min(e[0] for e in q), max(e[1] for e in q), min(e[2] for e in q)

    def fosses(self, n):
        """rectangles où le sol du parc s'ouvre : le modèle y apporte tout, fond compris"""
        w, e, s, _ = emprise(self.ref, n, self.taille)
        if self.famille == "souterrain":
            return [(w, e, s, 4.6)]
        if self.famille == "portuaire":
            return [(w, e, s, 4.6)]
        return []

    def clairieres(self, n):
        """dans l'espace, la dalle du parc s'arrête à la route : le dock flotte de lui-même"""
        return [(-8.6, 6.6, 3.2, base.BORD)] if self.famille == "orbital" else []


GARNITURE = {"souterrain": 2.6, "portuaire": 3.0, "montagnard": 2.6, "terrasses": 2.0, "etages": 1.4, "orbital": 1.6, "futuriste": 1.8, "vegetalise": 2.2, "etendu": 1.8}


@functools.lru_cache(maxsize=None)
def emprise(ref, n, taille):
    """(ouest, est, sud, nord) du modèle complet, plantations et murs compris ; l'atelier n'en sort pas"""
    from . import catalogue
    m = GARNITURE[ref.split("/")[0]]
    w, e, s, nord = catalogue.niveau(ref, n, taille).emprise(.3)
    # le passage piéton et la rampe d'accès ont toujours leurs abords
    return round(min(w, -7.6) - m, 2), round(max(e, 6.2) + m, 2), round(s - m, 2), nord


@functools.lru_cache(maxsize=32)
def _ouvrir(ref, taille, style):
    return Bibliotheque(ref, taille, json.loads(style))


def pour(concept):
    """le parking de ce concept ; le choix y a été versé par `verser`, sinon l'ancien parking répond"""
    p = concept.get("parking", {})
    choix = p.get("choix") or ({"modele": p["modele"], "taille": p.get("taille", "moyen")} if p.get("modele") else {"modele": "classique"})
    if choix["modele"] == "classique":
        return Classique(bool((concept.get("ambiance", {}).get("monde") or {}).get("dalle")))
    if "style" not in choix:
        from .selection import style
        choix = dict(choix, style=style(concept, choix["modele"]))
    st = dict(choix["style"], premier_plante=True) if p.get("premier_plante") else choix["style"]      # haies et allée dès le niveau 1, comme aux suivants
    return _ouvrir(choix["modele"], choix["taille"], json.dumps(st, sort_keys=True))


def _accorder(concept, choix):
    """le plan est figé, pas les arbres : ils suivent la palette du parc. Fait à la lecture, car l'étape concept,
    déjà faite, n'est pas rejouée quand seul l'atelier change."""
    if isinstance(choix, dict) and isinstance(choix.get("style"), dict) and choix["style"]:
        from . import selection
        try:
            choix["style"]["essence"] = selection.style(concept, choix["modele"])["essence"]
        except (AttributeError, IndexError, KeyError, TypeError, ValueError):
            # La lecture précède le contrôle de forme. Laisser celui-ci nommer les champs invalides.
            from .. import conception
            if not conception.controler(concept):
                raise
    return choix


def verser(concept, fabrique):
    """ajoute au concept lu le choix figé du jeu, sans rien écrire"""
    f = Path(fabrique) / "parking.json"
    if isinstance(concept, dict) and isinstance(concept.get("parking"), dict) and "modele" not in concept["parking"] and f.exists():
        concept["parking"]["choix"] = _accorder(concept, json.loads(f.read_text(encoding="utf-8-sig")))
    return concept


def figer(concept, fabrique, refaire=False):
    """à l'étape concept : choisit une fois, garde ensuite. Un jeu déjà modelé avec l'ancien parking le garde."""
    from . import selection
    fabrique, f = Path(fabrique), Path(fabrique) / "parking.json"
    voulu = concept["parking"].get("modele")
    if f.exists() and not refaire:
        choix = json.loads(f.read_text(encoding="utf-8-sig"))
        if not voulu or (choix["modele"], choix["taille"]) == (voulu, concept["parking"].get("taille", choix["taille"])):
            concept["parking"]["choix"] = _accorder(concept, choix)
            return choix
    if not voulu and not refaire and not f.exists() and (fabrique / "fiches/parking.json").exists():
        choix = dict(modele="classique", taille="moyen", raisons=["jeu fabriqué avant la bibliothèque : son parking ne change pas"], ensuite=[])
    else:
        choix = selection.choisir(concept, autres(fabrique))
    f.write_text(json.dumps(choix, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    concept["parking"]["choix"] = choix
    return choix


def autres(fabrique):
    """parkings déjà pris par les jeux voisins, pour varier"""
    r = []
    for f in sorted(Path(fabrique).resolve().parent.parent.glob("*/Fabrique/parking.json")):
        if f.parent != Path(fabrique).resolve():
            try:
                r.append(json.loads(f.read_text(encoding="utf-8-sig"))["modele"])
            except (ValueError, KeyError, OSError):
                continue
    return [q for q in r if q != "classique"]


def coude(parking):
    """abscisse où la route commence à tourner, mesurée depuis le milieu du parc"""
    w, e, _ = parking.reserve()
    return w, e
