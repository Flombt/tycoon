"""Grands reliefs d'horizon : facultatifs, hors du terrain, et la couronne d'arbres les contourne."""
import copy
import json
import math
import sys
import unittest
from pathlib import Path

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))
from usine import carte

FERME = json.loads((USINE / "exemples/ferme.json").read_text(encoding="utf-8-sig"))


class Reperes(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.sans = copy.deepcopy(FERME)
        cls.sans["ambiance"].setdefault("decor", {}).pop("repere", None)
        cls.avec = copy.deepcopy(cls.sans)
        cls.avec["ambiance"]["decor"]["repere"] = ["mesa"]
        cls.carte = carte.generer(cls.sans, 60)
        cls.decor = carte.semer(cls.avec, cls.carte)

    def test_facultatif(self):
        self.assertFalse([d for d in carte.semer(self.sans, self.carte) if d["m"] == "mesa"])

    def test_hors_du_terrain(self):
        reliefs = [d for d in self.decor if d["m"] == "mesa"]
        self.assertGreaterEqual(len(reliefs), 4)
        for d in reliefs:
            r = carte.TAILLES["repere"][0] * d["s"]
            for q in self.carte["zones"]:
                self.assertFalse(d["x"] + r > q["x0"] and d["x"] - r < q["x1"] and d["z"] + r > q["z0"] and d["z"] - r < q["z1"], d)

    def test_rien_ne_pousse_dedans(self):
        reliefs = [d for d in self.decor if d["m"] == "mesa"]
        for a in reliefs:
            r = carte.TAILLES["repere"][0] * a["s"]
            for b in self.decor:
                if b is not a:
                    self.assertGreater(math.hypot(a["x"] - b["x"], a["z"] - b["z"]), r - .05, (a, b))


if __name__ == "__main__":
    unittest.main()
