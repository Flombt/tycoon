"""Finition automatique et mesure des trajets, vérifiées dans Blender sur une petite scène fabriquée."""
import subprocess
import sys
import unittest
from pathlib import Path

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[1]))
from usine import modeles


class Finition(unittest.TestCase):
    def lancer(self, script, preuve):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1", "-P", str(ICI / script)],
                           capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=300)
        self.assertIn(preuve, r.stdout, (r.stdout + r.stderr)[-1500:])

    def test_scene(self):
        self.lancer("controle_finition.py", "CONTROLE_FINITION_OK")

    def test_exemples(self):
        """une brique de l'atelier retouchée ne casse aucun modèle d'exemple"""
        self.lancer("controle_exemples.py", "CONTROLE_EXEMPLES_OK")


if __name__ == "__main__":
    unittest.main()
