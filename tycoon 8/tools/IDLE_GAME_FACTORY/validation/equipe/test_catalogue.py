"""Vérifier le lien entre un jeu neuf, le brief et les repères des scènes témoins."""
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import premiere_minute
from usine.commun import ecrire, lire


class Catalogue(unittest.TestCase):
    def test_demande_du_jeu(self):
        with tempfile.TemporaryDirectory() as dossier:
            jeu = Path(dossier)
            demande = jeu / "Fabrique/demande.json"
            ecrire(demande, {"demande": "Crée un petit port de plaisance."})
            self.assertEqual(premiere_minute.depuis_demande(jeu), "marina")
            ecrire(demande, {"demande": "Un atelier de céramique."})
            with self.assertRaisesRegex(ValueError, "correspondance unique"):
                premiere_minute.depuis_demande(jeu)

    def test_reperes_sources_et_copie_invalide(self):
        donnees = lire(premiere_minute.REPERES)
        premiere_minute.verifier_reperes(donnees)
        donnees["layouts"][0]["anchors"].pop()
        with self.assertRaisesRegex(ValueError, "Repères manquants"):
            premiere_minute.verifier_reperes(donnees)
