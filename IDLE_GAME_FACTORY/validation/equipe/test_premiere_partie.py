"""Le repère d’accueil doit vivre sur le premier terrain sans gêner les chemins."""
from pathlib import Path
import sys
import unittest

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))
from usine import carte
from usine.commun import lire


class PremierePartie(unittest.TestCase):
    def test_point_information(self):
        for nom in ("ferme", "parc-aquatique"):
            with self.subTest(nom=nom):
                concept = lire(USINE / "exemples" / f"{nom}.json")
                concept["ambiance"]["decor"]["lisiere"] = ["rocher"]
                plan = carte.generer(concept, essais=32)
                lisiere = {objet["m"] for objet in plan["decor"] if objet["zone"] < 0}
                self.assertEqual(lisiere, {"rocher"})
                points = [objet for objet in plan["decor"] if objet["m"] == "point-information"]
                self.assertEqual(len(points), 1)
                point, = points
                self.assertEqual(point["zone"], 0)
                terrain = plan["zones"][0]
                rayon = point["rayon"]
                self.assertLessEqual(terrain["x0"], point["x"] - rayon)
                self.assertLessEqual(point["x"] + rayon, terrain["x1"])
                self.assertLessEqual(terrain["z0"], point["z"] - rayon)
                self.assertLessEqual(point["z"] + rayon, terrain["z1"])
                self.assertEqual(carte.verifier_decor(plan), [])
