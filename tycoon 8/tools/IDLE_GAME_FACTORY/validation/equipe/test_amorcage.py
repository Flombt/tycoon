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

    def test_le_mode_qualite_est_actif_par_defaut(self):
        for idee in ("Un parc botanique", "Un tycoon de karting", "Un train touristique"):
            with self.subTest(idee=idee):
                prompt = generer("--", idee)
                for exigence in ("mode Qualité (120 à 150 minutes", "69 à 90 minutes",
                                 "12\nminutes indicatives", "Sauf mode ou durée explicitement demandés",
                                 "identité visuelle à chaque quartier", "leurs cinq niveaux"):
                    self.assertIn(exigence, prompt)
                self.assertNotIn("90 minutes visées", prompt)
        for chemin in ("AGENTS.md", "CLAUDE.md", "MEMOIRE.md", "README.md",
                       "IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md"):
            contenu = (RACINE / chemin).read_text(encoding="utf-8")
            self.assertRegex(contenu, r"(?i)qualité.{0,180}(?:120 à 150|2 h à 2 h 30)")
            self.assertRegex(contenu, r"(?i)rapide.{0,80}90")
            self.assertIn("12 min", contenu)
        for idee in ("Un parc en mode Rapide", "Un parc en mode Premium", "Un parc en 75 minutes"):
            self.assertIn(idee, generer("--", idee))

    def test_budget_des_modes_reserve_le_surplus_aux_arts(self):
        chemin = USINE / ".agents/skills/idle-game-factory/references/production-rapide.md"
        contenu = chemin.read_text(encoding="utf-8")
        lignes = {}
        for ligne in contenu.splitlines():
            cellules = [c.strip() for c in ligne.strip("|").split("|")]
            if len(cellules) == 6 and all(c.isdigit() for c in cellules[1:5]):
                lignes[cellules[0]] = tuple(map(int, cellules[1:5]))
        self.assertEqual(len(lignes), 7)
        self.assertEqual(tuple(map(sum, zip(*lignes.values()))), (90, 120, 150, 180))
        self.assertEqual(lignes["Contrôles ciblés"], (12, 12, 12, 12))
        self.assertEqual(lignes["Livraison"], (5, 5, 5, 5))
        arts = tuple(map(sum, zip(lignes["Modèles 3D"], lignes["Paysage, décors et vie"])))
        self.assertEqual(arts[1:3], (69, 90))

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
