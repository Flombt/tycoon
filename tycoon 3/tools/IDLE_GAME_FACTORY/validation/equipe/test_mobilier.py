"""Le mobilier annoncé le long des allées est réellement posé, et jamais dans un passage."""
import sys
import unittest
from collections import Counter
from pathlib import Path

RACINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RACINE))
from usine import carte
from usine.commun import lire


class Mobilier(unittest.TestCase):
    def test_allee_coupee_aux_portes(self):
        L = carte.allees([((0, 0), (3, 0), 1.5, 0), ((3, 0), (4, 0), 1.5, 0), ((9, 0), (4, 0), 1.5, 0), ((4, 0), (4, 6), 1.5, 0), ((9, 0), (12, 0), 1.5, 1)])
        self.assertEqual(sorted(round(((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** .5) for a, b, *_ in L), [3, 6, 9])

    def test_bancs_lampes_et_massifs(self):
        for f in sorted((RACINE / "exemples").glob("*.json")):
            c = lire(f)
            r = carte.generer(c, 40)
            compte = Counter(d["m"] for d in r["decor"])
            with self.subTest(jeu=f.stem):
                self.assertGreater(sum(compte[m] for m in c["ambiance"].get("decor", {}).get("banc", ["banc"])), 3, "aucun banc : le placement les refuse")
                self.assertEqual(carte.verifier_decor(r), [])

    def test_arbres_du_parking(self):
        """un parking dans un canyon n'a pas de sapins, même quand son plan a été figé avant"""
        import tempfile
        from usine.parkings import figer, pour, verser
        c = lire(RACINE / "exemples/val-des-fossiles.json")
        with tempfile.TemporaryDirectory() as t:
            jeu = Path(t) / "jeux/essai/Fabrique"; jeu.mkdir(parents=True)
            choix = figer(c, jeu)
            self.assertNotIn("sapin", choix["style"]["essence"])
            choix["style"]["essence"] = "sapin"
            (jeu / "parking.json").write_text(__import__("json").dumps(choix), encoding="utf-8")
            repris = figer(c, jeu)
            self.assertEqual(repris["modele"], choix["modele"])
            self.assertNotIn("sapin", repris["style"]["essence"])
            # une étape déjà faite ne rappelle pas `figer` : la simple lecture doit suffire, et changer l'empreinte du modèle
            lu = verser(lire(RACINE / "exemples/val-des-fossiles.json"), jeu)
            self.assertNotIn("sapin", pour(lu).style["essence"])

    def test_pictogramme_obligatoire(self):
        from usine import conception
        c = lire(RACINE / "exemples/val-des-fossiles.json")
        self.assertEqual(conception.controler(c), [])
        i = next(q for q in c["installations"] if q["id"] == "geant")
        for valeur in (None, "Inconnu"):
            i["icone"] = valeur
            self.assertTrue(any("geant" in e for e in conception.controler(c)))


if __name__ == "__main__":
    unittest.main()
