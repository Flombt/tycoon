import math
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import assemblage, modeles, unity


class Vol(unittest.TestCase):
    def test_rotation_a_axe_decentre(self):
        i = dict(id="plateau", mode="groupe")
        # Le chemin de deux tours ne doit pas être rejoué pendant un long séjour.
        r = [v for j in range(49) for v in (1 + math.cos(j*math.pi/12), .25, -2 + math.sin(j*math.pi/12))]
        p = dict(mode="manege", ride=r)
        m = dict(sorte="rotation", vitesse=2, pivot=[1, 0, -2])
        niveau = dict(mobiles=[m], places=[p])
        self.assertEqual(1, assemblage.tours(p, 90))
        self.assertFalse(unity.verifier_rotation(i, 1, niveau))
        self.assertEqual([dict(p, axisX=1, axisZ=-2, turns=2)], modeles.places_mobiles(niveau))
        for mauvais in (dict(m, vitesse=1), dict(m, vitesse=-2), dict(m, pivot=[1, 0, -2.25])):
            self.assertTrue(unity.verifier_rotation(i, 1, dict(niveau, mobiles=[mauvais])))
        self.assertTrue(unity.verifier_rotation(i, 1, dict(niveau, places=[dict(p, laps=2)])))
        self.assertNotIn("turns", p)
        self.assertGreater(assemblage.tours(dict(p, mode="nage"), 180), 1)

    def setUp(self):
        self.i = dict(id="cabine", mode="groupe", hauteur=8, mouvement="elevation")
        self.place = dict(mode="elevation", ride=[1, .1, 0, 1, 3.1, 0, 1, .1, 0])
        self.niveau = dict(places=[self.place], mobiles=[dict(sorte="elevation", vitesse=3)],
                           volume=[[-1, 0, -1], [1, 5, 1]])

    def test_aller_retour(self):
        self.assertEqual(1, assemblage.tours(self.place, 60))
        self.assertFalse(unity.verifier_elevation(self.i, 1, self.niveau))

    def test_derive_passager(self):
        for index in range(9):
            with self.subTest(index=index):
                r = self.place["ride"].copy()
                r[index] += .2
                niveau = dict(self.niveau, places=[self.place, dict(self.place, ride=r)])
                self.assertIn("place 2", unity.verifier_elevation(self.i, 1, niveau)[0])

    def test_hauteur_en_vol_pas_seulement_au_sol(self):
        for i in (dict(self.i, hauteur=7), dict(self.i, mode="poste")):
            self.assertTrue(unity.verifier_elevation(i, 1, self.niveau))
        for kw in (dict(mobiles=[]), dict(places=[]), dict(mobiles=[dict(sorte="elevation", vitesse=1)])):
            self.assertTrue(unity.verifier_elevation(self.i, 1, dict(self.niveau, **kw)))
        self.assertFalse(unity.verifier_elevation(dict(id="libre"), 1, dict(places=[], mobiles=[])))
