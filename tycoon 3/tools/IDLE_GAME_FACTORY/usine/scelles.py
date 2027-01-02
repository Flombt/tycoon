"""Fichiers produits par une étape. Les chemins relatifs restent valables sur une autre machine."""
from pathlib import Path

from . import plateforme
from .qa3d.dossier import digest as contenu


FICHIERS = {
    "concept": ("Fabrique/concept.json", "Fabrique/parking.json"),
    "carte": ("Fabrique/carte.json", "Fabrique/carte.svg"),
    "modeles": ("Fabrique/modeles.json", "Fabrique/Blender/*.blend", "Fabrique/fiches/*.json",
                "Assets/Jeu/Modeles/*.fbx", "Assets/Jeu/Textures/*.png"),
    "sons": ("Fabrique/sons.json", "Assets/Jeu/Sons/*.wav", "Assets/Jeu/Donnees/Sons.json"),
    "economie": ("Fabrique/Site.json", "Fabrique/prix.json", "Fabrique/equilibre.json"),
    "epreuves": ("Fabrique/epreuves.json", "Fabrique/circulation.json"),
    "compilation": ("Builds/Revue/**/*", "Assets/Jeu/Donnees/Site.json", "Assets/Jeu/Donnees/Vue.json"),
    "paysage": ("Fabrique/paysage/paysage.json", "Fabrique/paysage/*.png"),
    "revue": ("Fabrique/revue/revue.json", "Fabrique/revue/*.png",
              "Fabrique/revue/paysage-accueil.csv", "Fabrique/revue/paysage-parc.csv", "Fabrique/revue/projection.json",
              "Fabrique/revue/direction.html", "Fabrique/revue/direction.json",
              "Fabrique/revue/premiere-image.html", "Fabrique/revue/premiere-image.json"),
    "livraison": (f"{plateforme.sortie().as_posix()}/**/*", plateforme.LANCEUR, "START_HERE.md"),
}


def relever(dossier, etape):
    dossier = Path(dossier)
    fichiers = sorted({p for motif in FICHIERS[etape] for p in dossier.glob(motif)
                       if p.is_file() and p.suffix.lower() not in (".log", ".tmp")})
    return {f.relative_to(dossier).as_posix(): contenu(f) for f in fichiers}
