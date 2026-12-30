"""Une retouche d'apparence ne relance pas l'équilibrage ; une place ou un trajet modifié le relance."""
import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine


class Reprise(unittest.TestCase):
    def test_equilibre(self):
        with tempfile.TemporaryDirectory() as d, mock.patch.object(chaine.Production, "_neuf", lambda self: False):
            f = Path(d) / "Fabrique"; (f / "fiches").mkdir(parents=True)
            (f / "concept.json").write_text(json.dumps(dict(installations=[], zones=[])), encoding="utf-8")

            def cle(etage="modele-1", triangles=100, places=2):
                n = dict(triangles=triangles, places=[dict(lane=k, ride=[[k, 0, 0]]) for k in range(places)])
                (f / "fiches/bac.json").write_text(json.dumps(dict(id="bac", niveaux={"1": n})), encoding="utf-8")
                p = chaine.Production.__new__(chaine.Production)
                p.d, p.f, p.concept = Path(d), f, {}
                p.etat = dict(etapes=dict(carte=dict(cle="c"), modeles=dict(cle=etage)))
                return p.cle("economie")
            depart = cle()
            self.assertEqual(cle("modele-2", 250), depart)
            self.assertNotEqual(cle(places=3), depart)
            self.assertNotEqual(cle("?"), depart)


if __name__ == "__main__":
    unittest.main()
