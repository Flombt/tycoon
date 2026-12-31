"""Les assemblages normaux sont déclarés avec leur mesure ; un vrai défaut reste refusé."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine.qa3d.declarer import coutures, niveau, ouvertures

BORNES = {"Structure.001": [[-5, -3, -.06], [5, 2, .1]], "Table": [[-1, 0, .06], [0, .7, .9]], "Poteau": [[2, 1, 0], [2.2, 1.2, 3]],
          "Toiture": [[1, 0, 2.8], [4, 2, 3.2]], "Mobile roue": [[-3, 1, 0], [-2, 1.4, 2]], "Barre": [[-3, -2, .9], [3, -1.9, 1.1]], "Bloc": [[2, .5, 0], [4, 2.5, 2]]}
TRAJET = {"arrivée 1": [[-4, -3, 0], [-4, -1.5, 0], [-.5, -1.5, .1]]}


def faits(*problemes, contacts=()):
    return dict(issues=[dict(code=c, object=o, measure="mesure") for c, o in problemes],
                frames=[dict(bounds=BORNES, contacts=[dict(objects=o.split(" / "), kind=k, box=b) for o, k, b in contacts])])


class Declarer(unittest.TestCase):
    def test_obstacle_bas_et_plante(self):
        """une caisse de 35 cm frôlée par le trajet barre le passage ; une plante ne s'assemble jamais avec un mur"""
        bornes = dict(BORNES, Caisse=[[-3.85, -2.8, 0], [-3.3, -2.3, .35]], Estrade=[[-4.5, -2.8, 0], [-3.3, -2.3, .35]], **{"palmier.001": [[2, 1, 0], [2.4, 1.4, 3]]})
        def cas(code, objet, contacts=()):
            f = faits((code, objet), contacts=contacts); f["frames"][0]["bounds"] = bornes
            return niveau(f, TRAJET)
        e, refus = cas("PASSAGE", "Caisse / arrivée 1"); self.assertFalse(e); self.assertEqual(len(refus), 1)
        e, refus = cas("PASSAGE", "Estrade / arrivée 1"); self.assertEqual(e[0]["kind"], "walkable"); self.assertFalse(refus)
        coin = [[2.1, 1.1, 1], [2.2, 1.2, 1.4]]
        e, refus = cas("TRAVERSEE", "Toiture / palmier.001", [("Toiture / palmier.001", "traversée", coin)]); self.assertFalse(e); self.assertIn("plante", refus[0])

    def test_assemblages_normaux(self):
        e, refus = niveau(faits(("PASSAGE", "Structure.001 / arrivée 1"), ("SOL", "Structure.001"), ("TRAVERSEE", "Structure.001 / Table"), ("TRAVERSEE", "Poteau / Toiture"),
                                contacts=(("Structure.001 / Table", "traversée", [[-1, 0, .06], [0, .7, .1]]), ("Poteau / Toiture", "traversée", [[2, 1, 2.8], [2.2, 1.2, 3]]))), TRAJET)
        self.assertEqual(refus, [])
        self.assertEqual([x["kind"] for x in e], ["walkable", "ground", "joint", "joint"])
        self.assertTrue(all(x["reason"] for x in e))
        self.assertLess(e[0]["max_top"], .11)

    def test_barre_dans_le_passage(self):
        e, refus = niveau(faits(("PASSAGE", "Barre / arrivée 1")), TRAJET)
        self.assertEqual((e, len(refus)), ([], 1))

    def test_jonction_dans_le_passage(self):
        boite = [[-3, -1.6, .9], [-2.9, -1.4, 1.1]]
        e, refus = niveau(faits(("PASSAGE", "Barre / arrivée 1"), ("TRAVERSEE", "Barre / Bloc"), contacts=(("Barre / Bloc", "traversée", boite),)), TRAJET)
        self.assertEqual((e, len(refus)), ([], 2))

    def test_piece_mobile_et_contact_incertain(self):
        boite = [[-3, 1, 0], [-2.9, 1.1, .1]]
        for objets, sorte in (("Mobile roue / Table", "traversée"), ("Poteau / Table", "ambigu")):
            e, refus = niveau(faits(("TRAVERSEE", objets), contacts=((objets, sorte, boite),)), TRAJET)
            self.assertEqual((e, len(refus)), ([], 1), objets)

    def test_deux_volumes_melanges(self):
        boite = [[2, .5, 0], [4, 2, 1.6]]
        e, refus = niveau(faits(("TRAVERSEE", "Bloc / Toiture"), contacts=(("Bloc / Toiture", "traversée", boite),)), TRAJET)
        self.assertEqual((e, len(refus)), ([], 1))

    def test_defauts_jamais_declares(self):
        for code in ("EMPRISE_X", "CACHE", "APPUI", "MARGE", "PIEDS"):
            self.assertEqual(niveau(faits((code, "Bloc")), TRAJET)[0], [], code)

    def test_enfoui(self):
        with self.subTest("40 cm sous terre"):
            BORNES["Cave"] = [[0, 0, -.4], [1, 1, 1]]
            e, refus = niveau(faits(("SOL", "Cave")), TRAJET)
            self.assertEqual((e, len(refus)), ([], 1))

    def test_nappe_ou_volume_perce(self):
        nappe, trou, plein = dict(boundary=[[0, 1]], sheet=True, materials=["toile"]), dict(boundary=[[0, 1]], sheet=False, materials=["toile"]), dict(boundary=[], materials=["bois"])
        geo = dict(metrics=dict(evaluated=dict(objects={"Toiture": dict(shells=[nappe, plein]), "Coffre": dict(shells=[trou]), "Melange": dict(shells=[nappe, trou])})))
        self.assertEqual(ouvertures(geo), {"Toiture": ["toile"]})

    def test_couture_prouvee_ou_refusee(self):
        r = dict(id="P001", code="G_SEAM", object="Abri", level=1, status="à vérifier", measure="8 sommets")
        geo = lambda *codes, plans=(): {"1": dict(issues=[dict(code=c, object="Abri") for c in codes], metrics=dict(evaluated=dict(coplanar=list(plans))))}
        vues = {"1": ["images/n1-jeu.png"]}
        self.assertEqual(list(coutures([r], geo(), vues)), ["P001"])
        self.assertEqual(coutures([r], geo("G_OVERLAP"), vues), {})
        self.assertEqual(coutures([r], geo(plans=[dict(faces=[["Abri", 0], ["Abri", 3]], interface=False)]), vues), {})
        self.assertEqual(coutures([dict(r, code="APPUI")], geo(), vues), {})
        feuille = dict(faces=[["Abri", 0], ["Abri", 1]], interface=False, two_sided=True, same_direction=False)      # endroit et envers voulus
        self.assertEqual(list(coutures([r], geo(plans=[feuille]), vues)), ["P001"])
        self.assertEqual(coutures([r], geo(plans=[dict(feuille, same_direction=True)]), vues), {})


if __name__ == "__main__":
    unittest.main()
