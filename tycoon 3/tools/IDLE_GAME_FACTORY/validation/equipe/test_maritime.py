"""Traversée entre deux relevés, marge au quai et sondes de navigation."""
import json
from pathlib import Path
import sys
import unittest

MARITIME = Path(__file__).resolve().parents[1] / "maritime"
sys.path.insert(0, str(MARITIME))
from navigation import audit


def exemple(nom):
    return json.loads((MARITIME / "exemples" / f"{nom}.json").read_text(encoding="utf-8"))


class Navigation(unittest.TestCase):
    def test_accostage_et_sonde_manquante(self):
        trajet = exemple("accostage")
        rapport = audit(trajet)
        self.assertEqual(rapport["statut"], "CONFORME")
        self.assertEqual(rapport["issues"], [])
        self.assertGreater(rapport["metrics"]["intervalles_amortisseurs"], 0)

        trajet["sondes"].pop()
        rapport = audit(trajet)
        self.assertEqual(rapport["statut"], "INCOMPLET")
        self.assertIn("SONDES_MANQUANTES", {i["code"] for i in rapport["issues"]})

    def test_croisement_entre_releves_et_niveau_eau(self):
        rapport = audit(exemple("croisement-defauts"))
        self.assertEqual(rapport["statut"], "À CORRIGER")
        contact = next(
            i for i in rapport["issues"]
            if i["code"] == "COLLISION_NAVIGATION" and i["object"] == "yacht-a / yacht-b"
        )
        self.assertAlmostEqual(contact["temps_s"], 1.)
        self.assertTrue({"ECART_EAU", "TALONNAGE"} <= {i["code"] for i in rapport["issues"]})

    def test_enveloppe_en_rotation(self):
        trajet = {
            "unites": "m-s",
            "objets": [
                {"id": "yacht", "type": "bateau", "demi_xy": [3, .2], "z_local": [-1, 1],
                 "sondes_requises": ["centre"],
                 "poses": [{"t": 0, "xyz": [0, 0, 0], "cap": 0},
                           {"t": 1, "xyz": [0, 0, 0], "cap": 90}]},
                {"id": "pieu", "type": "obstacle", "demi_xy": [.15, .15], "z_local": [-1, 1],
                 "poses": [{"t": 0, "xyz": [2, 2, 0], "cap": 0}]},
            ],
            "sondes": [
                {"bateau": "yacht", "nom": "centre", "t": t, "xy": [0, 0],
                 "eau_physique": 0, "eau_visuelle": 0, "flottaison": 0, "quille": -1, "pont": 1, "fond": -4}
                for t in (0, 1)
            ],
        }
        rapport = audit(trajet)
        self.assertEqual(rapport["statut"], "À CORRIGER")
        self.assertEqual([i["code"] for i in rapport["issues"]], ["COLLISION_NAVIGATION"])
        self.assertAlmostEqual(rapport["issues"][0]["temps_s"], .5)

        trajet["objets"][1]["poses"][0]["xyz"][2] = 4
        self.assertEqual(audit(trajet)["statut"], "CONFORME")
