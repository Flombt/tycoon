"""Cadrer une production à partir de la phrase d'origine et du kit local."""
import re
import subprocess
import sys
import unicodedata

from .commun import IDLE, USINE, Refus

REFERENCES = USINE / ".agents/skills/idle-game-factory/references"
CAPTURES = REFERENCES / "captures"
MODELES = {
    "ski": ("Ski Tycoon", {"accueil": "snowlift-130/accueil.png", "fiche": "snowlift-130/fiche.png",
                           "parc": "ski/domaine.jpg"}),
    "via-ferrata": ("Via Ferrata", {"accueil": "via-ferrata/depart.jpg", "fiche": "via-ferrata/fiche.jpg",
                                   "parc": "via-ferrata/canyoning-niveau-5.jpg"}),
    "espace": ("La Belle Étoile", {"accueil": "espace/accueil.png", "parc": "espace/panorama.png"}),
}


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

Lis aussi IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/premier-jeu.md.
Applique IDLE_GAME_FACTORY/.agents/skills/tycoon-notifications/SKILL.md dès le concept. Choisis le jalon qui justifie un rappel Android et la fiche à ouvrir.
Les commandes suivantes se lancent depuis IDLE_GAME_FACTORY.

1. Fixe un lieu précis. Décris la première action, le premier achat accessible et son effet,
   une attraction reconnaissable au départ et la vedette que le joueur découvrira plus tard.
   Prépare les deux contrôles les plus pertinents avec les fiches de régression.
   Teste la première visite sans consigne. Note ce qu’une personne comprend du lieu, du
   premier bénéfice et du projet suivant. Distingue ses réponses des essais automatiques.
2. Crée le dossier avec `python -B -m usine nouveau <jeu> "<demande d’origine>"` et écris
   Fabrique/concept.json selon son contrat existant. `python -B -m usine previsualiser <jeu>`
   valide ce concept et la carte, puis construit le plan et les vues cibles avant la modélisation.
   Ouvre ces images et affine la composition. Si ton outil peut générer des images, utilise
   le brief dans Fabrique/previsualisation pour illustrer les cadrages retenus à partir du plan.
3. Crée les modèles originaux. Pour un parcours sur mesure compatible, utilise
   `python -B -m usine attraction <jeu> <installation> <passerelle|descente>`.
   Recrée les maquettes si le concept ou la carte ont changé et contrôle les cinq niveaux dans Blender.
4. Fabrique et vérifie le jeu. `python -B -m usine comparer <jeu> --jouer` rapproche la revue Windows,
   les vues cibles et les références. Examine le trajet, le premier achat et son résultat avant
   de remettre Jouer.cmd. La planche ne remplace pas l'essai dans le vrai lecteur.
"""
