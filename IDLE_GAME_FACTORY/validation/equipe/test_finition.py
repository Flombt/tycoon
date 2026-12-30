"""Finition automatique et mesure des trajets, vérifiées dans Blender sur une petite scène fabriquée."""
import subprocess
import sys
import unittest
from pathlib import Path

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[1]))
from usine import modeles


class Finition(unittest.TestCase):
    def test_scene(self):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1", "-P", str(ICI / "controle_finition.py")],
                           capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=120)
        self.assertIn("CONTROLE_FINITION_OK", r.stdout, (r.stdout + r.stderr)[-1500:])


if __name__ == "__main__":
    unittest.main()
