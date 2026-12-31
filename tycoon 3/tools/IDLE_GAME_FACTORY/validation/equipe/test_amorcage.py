"""Le lien du dépôt et une phrase doivent suffire pour préparer un brief."""
from pathlib import Path
import re
import subprocess
import sys
import unittest


USINE = Path(__file__).resolve().parents[2]
RACINE = USINE.parent
if not (RACINE / "docs" / "prompt.py").is_file():
    RACINE = USINE / "depot"
GENERATEUR = RACINE / "docs" / "prompt.py"


def generer(*args, texte=None):
    return subprocess.run(
        [sys.executable, "-B", str(GENERATEUR), *args],
        cwd=RACINE, input=texte, encoding="utf-8", capture_output=True, check=True,
    ).stdout.rstrip()


class Amorcage(unittest.TestCase):
    def test_premiere_vue_et_prochaine_etape(self):
        for idee in ("Un parc botanique", "Un mini-test ferroviaire"):
            with self.subTest(idee=idee):
                prompt = generer("--", idee)
                for exigence in ("haut à droite", "après recentrage", "bénéfice du premier achat",
                                 "prochain projet réel", "donne envie de rester"):
                    self.assertIn(exigence, prompt)

    def test_le_readme_et_la_commande_utilisent_le_meme_modele(self):
        accueil = (RACINE / "README.md").read_text(encoding="utf-8")
        modele = re.search(r"### Prompt type à copier\n.*?```text\n(.*?)\n```", accueil, re.S)
        self.assertIsNotNone(modele)
        self.assertEqual(generer(), modele[1])

    def test_la_phrase_initiale_produit_un_brief_lie_au_depot(self):
        idee = "Crée-moi un tycoon sur les bases spatiales avec une progression courte."
        prompt = generer("--stdin", texte=idee)
        self.assertEqual(prompt, generer("--", idee))
        self.assertIn(idee, prompt)
        self.assertIn("modules orbitaux", prompt)
        self.assertIn("https://github.com/Flombt/tycoon/blob/main/AGENTS.md", prompt)
        self.assertIn("Jouer.cmd", prompt)

    def test_le_guide_ferroviaire_s_applique_au_transport(self):
        guide = "validation/premiere-partie/RESEAUX-DE-TRANSPORT.md"
        self.assertIn(guide, generer("--stdin", texte="Crée-moi un tycoon de trains."))
        self.assertIn(guide, generer("--stdin", texte="Crée-moi un tycoon de tram."))
        self.assertNotIn(guide, generer("--stdin", texte="Je suis en train de créer un tycoon spatial."))
        self.assertNotIn(guide, generer("--stdin", texte="Crée-moi un tycoon de fête foraine avec un train fantôme."))

    def test_le_premier_prompt_selectionne_une_mecanique_adaptee(self):
        for idee, mode in (
            ("Crée un tycoon de location de yachts.", "marina"),
            ("Fais un tycoon ferroviaire.", "ferroviaire"),
            ("Je veux gérer un aéroport.", "aeroport"),
        ):
            with self.subTest(mode=mode):
                prompt = generer("--stdin", texte=idee)
                self.assertIn(f"premiere-minute --mecanique {mode}", prompt)
                self.assertEqual(prompt.count("premiere-minute --mecanique"), 1)
        for idee in ("Gérer une station spatiale.", "Un parc aquatique.", "Une marina et un aéroport."):
            self.assertNotIn("premiere-minute --mecanique", generer("--stdin", texte=idee))
