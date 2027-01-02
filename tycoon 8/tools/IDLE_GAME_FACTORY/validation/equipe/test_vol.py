import math
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import assemblage, modeles, unity


class Cabines(unittest.TestCase):
    def test_refuser_le_groupe_avant_et_apres_assemblage(self):
        from usine import preuves
        installation = dict(id="vestiaires", role="change", decor3d="cabines", mode="poste",
                            paliers=[dict(places=1, duree=8)])
        place = dict(mode="cabine", access=[0, 0, -2, 0, 0, .5], ride=[0, 0, .5], leave=[0, 0, .5, 0, 0, -2])
        store = dict(nom="store_0", sorte="store", pivot=[0, 2, 0],
                     volume=[[-.47, 1.88, -.03], [.47, 2, .03]])
        niveau = dict(mobiles=[store], places=[place])
        self.assertEqual(unity.verifier_stores(installation, 1, niveau), [])
        for changement in (dict(mode="groupe"), dict(batch=True), dict(mode="groupe", decor3d="sur-mesure")):
            with self.subTest(changement=changement):
                erreurs = unity.verifier_stores(installation | changement, 1, niveau)
                self.assertIn("groupe", str(erreurs))

        poste = dict(id="vestiaires", role="change", batch=False, levels=[niveau])
        mesures = {f"6-cabines-vestiaires-1 · stores {etat}": 1 for etat in ("ouverts", "fermés")}
        self.assertEqual(preuves.vues_cabines(dict(facilities=[poste]), mesures),
                         (["5-service-vestiaires", "6-cabines-vestiaires-1"], []))
        collectif = dict(places=[dict(mode="manege")])
        mixte = dict(id="mixte", role="activity", batch=True, levels=[collectif, niveau, collectif])
        for installation_assemblee, n in ((poste | dict(batch=True), 1), (mixte, 2)):
            site = dict(facilities=[installation_assemblee])
            with self.subTest(id=installation_assemblee["id"]):
                erreurs = preuves.vues_cabines(site)[1]
                self.assertIn("groupe", str(erreurs))
                self.assertIn(f"{installation_assemblee['id']} N{n}", str(erreurs))
                self.assertEqual(preuves.vues_cabines(site, {}, fige=True), ([], []))
        roue = dict(id="roue", role="activity", mode="groupe", batch=True, levels=[collectif])
        self.assertEqual(unity.verifier_stores(roue, 1, collectif), [])
        self.assertEqual(preuves.vues_cabines(dict(facilities=[roue]), {}), ([], []))

    def test_verifier_les_ouvertures_et_le_poste_associe(self):
        i = dict(id="vestiaires", decor3d="cabines")
        def place(x):
            return dict(mode="cabine", access=[x, 0, -2, x, 0, .5], ride=[x, 0, .5], leave=[x, 0, .5, x, 0, -2])
        def store(x):
            return dict(nom=f"store_{x}", sorte="store", pivot=[x, 2, 0],
                        volume=[[x - .47, 1.88, -.03], [x + .47, 2, .03]])
        def verifier(mobiles, p=None):
            return unity.verifier_stores(i, 2, dict(mobiles=mobiles, places=[place(0), p or place(1)]))
        a, b = store(0), store(1)
        self.assertEqual(verifier([b, a]), [])
        for mauvais in ([b], [a, a], [b, a, b], [a, b | dict(nom="store_3")],
                        [a | dict(nom=b["nom"]), b | dict(nom=a["nom"])],
                        [a, b | dict(volume=[[.4, 1.88, -.03], [1.4, 2, .03]])],
                        [a, b | dict(pivot=[1, 1.86, 0])], [a, b | dict(volume=[])],
                        [a, b | dict(pivot=[1, float("nan"), 0])]):
            self.assertTrue(verifier(mauvais), mauvais)
        for anomalie in (dict(mode=""), dict(ride=[1, .5, .5]), dict(access=[1, 0, .2]),
                         dict(leave=[0, 0, -.2]), dict(ride=[1, 0, .25])):
            self.assertTrue(verifier([a, b], place(1) | anomalie), anomalie)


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
