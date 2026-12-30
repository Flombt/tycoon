"""Finition automatique et mesure des trajets, vérifiées dans Blender sur une petite scène fabriquée."""
import json
import shutil
import subprocess
import tempfile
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

    def test_pente_immergee_et_bord_sec(self):
        """Une rampe sous l'eau garde sa pente. La rive émergée garde sa marche à la sortie."""
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        usine = ICI.parents[1]
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier) / "Fabrique"
            fab.mkdir()
            shutil.copyfile(usine / "exemples/parc-aquatique.json", fab / "concept.json")
            r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1",
                                "--python", str(usine / "atelier" / "batir.py"), "--", dossier, "vagues", "n=1"],
                               capture_output=True, encoding="utf-8", errors="replace", timeout=180)
            self.assertEqual(r.returncode, 0, (r.stdout + r.stderr)[-1500:])
            niveau = json.loads((fab / "fiches/vagues.json").read_bytes())["niveaux"]["1"]
            self.assertGreater(len(niveau["places"]), 1)
            for place in niveau["places"]:
                for nom in ("access", "leave"):
                    trajet = place[nom]
                    marches = []
                    for i in range(3, len(trajet), 3):
                        x, y, z, a, b, c = trajet[i-3:i+3]
                        if abs(y-b) > .035 and (a-x)**2 + (c-z)**2 < .05**2:
                            marches.append((y, b))
                    self.assertTrue(marches, f"{nom} · la marche du bord sec a disparu")
                    self.assertGreaterEqual(min(min(m) for m in marches), -.06,
                                            f"{nom} · marche ajoutée sous l'eau {marches}")

    def test_derniers_paliers_circuits(self):
        """Le contrôle rapide des exemples isolait chaque palier et perdait la comparaison N4 → N5."""
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        usine = ICI.parents[1]
        for exemple, cle in (("ferme", "tracteurs"), ("parc-aquatique", "riviere")):
            with self.subTest(circuit=cle), tempfile.TemporaryDirectory() as dossier:
                fab = Path(dossier) / "Fabrique"
                fab.mkdir()
                shutil.copyfile(usine / "exemples" / f"{exemple}.json", fab / "concept.json")
                r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1",
                                    "--python", str(usine / "atelier" / "batir.py"), "--", dossier,
                                    cle, "n=4,5", "sans-export"],
                                   capture_output=True, encoding="utf-8", errors="replace", timeout=180)
                trace = (r.stdout + r.stderr)[-1500:]
                self.assertEqual(r.returncode, 0, trace)
                resultats = [json.loads(l[9:]) for l in r.stdout.splitlines() if l.startswith("RESULTAT ")]
                self.assertEqual([x["id"] for x in resultats], [cle], trace)
                self.assertEqual(resultats[0]["defauts"], [])
                self.assertEqual(set(resultats[0]["triangles"]), {"4", "5"})

    def test_exemples(self):
        """une brique de l'atelier retouchée ne casse aucun modèle d'exemple"""
        self.lancer("controle_exemples.py", "CONTROLE_EXEMPLES_OK")


if __name__ == "__main__":
    unittest.main()
