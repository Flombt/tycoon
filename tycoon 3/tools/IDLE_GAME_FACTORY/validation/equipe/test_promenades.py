"""Les haltes facultatives ne modifient pas les indices des cartes déjà jouées."""
import copy
from pathlib import Path
import sys
import unittest

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from usine import assemblage, carte, conception, preuves
from usine.commun import lire


class Promenades(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.base = conception.ouverture(lire(USINE / "exemples/fete-foraine.json"))
        cls.choix = dict(frequence=5, supplement_s=80)
        cls.concept = cls.base | {"promenade": cls.choix}
        cls.plan = carte.generer(cls.concept, essais=40)
        cls.site = assemblage.assembler(cls.concept, cls.plan)

    def test_sans_option_le_plan_est_inchange(self):
        plan = copy.deepcopy(self.plan)
        indices = [i for i, n in enumerate(plan["noeuds"]) if n.pop("rejoinPlusOne", None)]
        self.assertTrue(indices)
        direct = carte.generer(self.base, essais=40)
        self.assertEqual(direct, plan)
        site = assemblage.assembler(self.base, direct)
        self.assertNotIn("strollEvery", site)
        self.assertNotIn("strollExtraSeconds", site)
        self.assertEqual((self.site["strollEvery"], self.site["strollExtraSeconds"]), (5, 80))
        self.assertEqual(site["edges"], self.site["edges"])
        for i in indices:
            n = self.site["nodes"][i]
            retour = n["rejoinPlusOne"] - 1
            self.assertTrue(n["pause"] and self.site["nodes"][retour]["pause"])
            self.assertTrue(any({e["a"], e["b"]} == {i, retour} for e in site["edges"]))

    def test_option_precise_et_bornee(self):
        self.assertEqual(conception.controler(self.concept), [])
        for choix in (None, {}, False, self.choix | {"cout": 1}, {"frequence": 4},
                      *(self.choix | {"frequence": k} for k in (1, 200, True, 2.5)),
                      *(self.choix | {"supplement_s": k} for k in (float("nan"), 9, 121, True))):
            with self.subTest(choix=choix):
                self.assertIn("promenade", str(conception.controler(self.base | {"promenade": choix})))

    def test_relecture_distingue_boucles_et_promeneurs(self):
        site = self.site
        n = len(site["edges"])
        i, j = next((i, h["rejoinPlusOne"] - 1) for i, h in enumerate(site["nodes"]) if h.get("rejoinPlusOne"))
        cle = f"promenades_halte_{i}_retour_{j}"
        # Le plan ici est connexe. Témoigner de chaque allée dans les deux sens.
        rang = n - len(site["nodes"]) + 1
        m = dict(chemins_plan=n, chemins_ouverts=n, chemins_engages=n, chemins_termines=n,
                 chemins_deux_sens=n, chemins_termines_deux_sens=n,
                 boucles_plan=rang, boucles_ouverts=rang, boucles_engages=rang, boucles_terminees=rang,
                 promenades_haltes=1, promenades_terminees=4, promenades_en_cours=1,
                 promenades_supplement_s=80, promenades_reprises=3, **{cle: 4})
        m.update({f"chemin_{k}": 31 for k in range(n)})
        self.assertFalse(preuves.verifier_promenades(site, m, concept=self.concept))
        self.assertTrue(preuves.verifier_promenades(site, m, concept=self.base))
        sans = site | dict(strollEvery=0, strollExtraSeconds=0)
        self.assertTrue(preuves.verifier_promenades(sans, m))
        self.assertTrue(preuves.verifier_promenades(sans, {}, fige=True))
        self.assertFalse(preuves.verifier_promenades(dict(edges=[{}]), {}, fige=True))
        self.assertTrue(preuves.verifier_promenades(site, {}, fige=True))
        for k in m:
            with self.subTest(absent=k):
                self.assertTrue(preuves.verifier_promenades(site, {c: v for c, v in m.items() if c != k}, fige=True))
        for k, v in (("chemins_termines", n-1), ("chemins_termines_deux_sens", n-1), ("boucles_terminees", rang+1),
                     ("chemin_0", 8), ("chemin_0", 30), ("chemin_0", 32), (f"chemin_{n}", 31),
                     ("promenades_haltes", 3), ("promenades_terminees", False), ("promenades_en_cours", -1),
                     ("promenades_reprises", 2),
                     ("promenades_supplement_s", 80.001), ("promenades_supplement_s", float("inf")),
                     ("promenades_halte_999_retour_0", 2), (cle, 1)):
            with self.subTest(champ=k):
                self.assertTrue(preuves.verifier_promenades(site, m | {k: v}))
        vide = {k: v for k, v in m.items() if not k.startswith("promenades_halte_")}
        vide.update(promenades_terminees=0, promenades_haltes=0, promenades_supplement_s=0)
        self.assertTrue(preuves.verifier_promenades(site, vide))
        faux = {k: n if k.startswith("boucles_") else v for k, v in m.items()}
        self.assertTrue(preuves.verifier_promenades(site, faux))
        k, e = next((k, e) for k, e in enumerate(site["edges"]) if {i, j} == {e["a"], e["b"]})
        inverse = m | {f"chemin_{k}": 7 | (16 if e["a"] == i else 8), "chemins_termines_deux_sens": n-1}
        self.assertIn("dans ce sens", str(preuves.verifier_promenades(site, inverse)))


    def test_composantes_et_sens_des_allees(self):
        # Un triangle, un segment séparé, un sommet isolé. Le dernier côté
        # du triangle est engagé, mais encore en cours à la fin de la mesure.
        aretes = [dict(a=a, b=b) for a, b in ((0, 1), (1, 2), (2, 0), (3, 4))]
        site = dict(nodes=[{} for _ in range(6)], edges=aretes)
        m = dict(chemins_plan=4, chemins_ouverts=4, chemins_engages=4, chemins_termines=3,
                 chemins_deux_sens=1, chemins_termines_deux_sens=1,
                 boucles_plan=1, boucles_ouverts=1, boucles_engages=1, boucles_terminees=0,
                 chemin_0=11, chemin_1=21, chemin_2=3, chemin_3=31, promenades_haltes=0,
                 promenades_en_cours=0, promenades_terminees=0, promenades_supplement_s=0, promenades_reprises=0)
        self.assertFalse(preuves.verifier_promenades(site, m))
        self.assertTrue(preuves.verifier_promenades(site, m | {"boucles_terminees": 1}))
        for mauvais in (True, 1, None, {}, -1, 6):
            with self.subTest(sommet=mauvais):
                voisin = site | dict(edges=[dict(a=mauvais, b=1), *aretes[1:]])
                self.assertTrue(preuves.verifier_promenades(voisin, m))


if __name__ == "__main__":
    unittest.main()
