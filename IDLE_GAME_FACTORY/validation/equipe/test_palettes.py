"""Cohérence de la maquette, du décor sélectionné et de l’export, sans Blender."""
import ast
import copy
import importlib.util
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from atelier import themes
from atelier.noyau import palette
from usine import carte, maquettes, previsualisation
from usine.commun import Refus, lire


class Ambiances(unittest.TestCase):
    def test_defauts_exportables_et_listes_independantes(self):
        # COMMUNS contient des fonctions de Blender. Lire ses clés sans importer bpy.
        module = ast.parse((USINE / "atelier/communs.py").read_text(encoding="utf-8"))
        cles = next(n.value.keys for n in module.body if isinstance(n, ast.Assign)
                    and getattr(n.targets[0], "id", None) == "COMMUNS")
        exportables = {cle.value for cle in cles}
        for nom in (*themes.THEMES, "inedit"):
            with self.subTest(palette=nom):
                decor = themes.decor({"palette": nom})
                self.assertEqual(set(decor), (set(carte.TAILLES) - {"repere"}) | {"lisiere"})
                for famille in decor.values():
                    self.assertTrue(famille and set(famille) <= exportables, famille)
                self.assertEqual(decor["arbre"], decor["lisiere"])
                decor["arbre"].append("local")
                self.assertNotIn("local", themes.decor({"palette": nom})["arbre"])

    def test_especes_disponibles_dans_les_batiments(self):
        module = ast.parse((USINE / "atelier/gabarits.py").read_text(encoding="utf-8"))
        cles = next(n.value.keywords for n in module.body if isinstance(n, ast.Assign)
                    and getattr(n.targets[0], "id", None) == "VEGETAUX")
        plantes = {c.arg for c in cles}
        for nom in (*themes.THEMES, "inedit"):
            with self.subTest(palette=nom):
                c = themes.couleurs({"palette": nom})
                self.assertLessEqual(set(c["arbres"]) | set(c["arbustes"]), plantes)
        self.assertIn("cactus-simple", themes.decor({"palette": "desert"})["arbre"])
        self.assertEqual(themes.decor({"palette": "desert", "decor": {"arbre": ["cactus"]}})["arbre"], ["cactus"])

    def test_decor_sur_mesure_et_replis(self):
        ambiance = {"palette": "ferme", "decor": {"arbre": ["tilleul", "pin", "pin"],
                                                 "objet": ["tonneau"], "ete": ["barbecue"]}}
        ambiance["decor"]["repere"] = ["signal"]
        original = copy.deepcopy(ambiance)
        decor = themes.decor(ambiance)
        self.assertEqual(decor["lisiere"], ["tilleul", "pin", "pin"])
        self.assertEqual(decor["objet"], ["tonneau"])
        self.assertEqual(decor["ete"], ["barbecue"])
        self.assertEqual(decor["repere"], ["signal"])
        self.assertEqual(decor["lampe"], ["lampadaire"])
        self.assertEqual(ambiance, original)
        ambiance["decor"]["lisiere"] = ["rocher"]
        self.assertEqual(themes.decor(ambiance)["lisiere"], ["rocher"])

    def test_couleurs_et_retouches_independantes(self):
        ambiance = {"palette": "lagon", "monde": {"sol": "#acBdef", "chemin": [1, .5, 0], "brume": .25,
                                                   "ciel": "234567", "dalle": True},
                    "couleurs": {"a": "or_"}, "palette_retouches": {"or_": "#122a37"}}
        original = copy.deepcopy(ambiance)
        monde = themes.couleurs(ambiance)["monde"]
        self.assertEqual((monde["sol"], monde["chemin"], monde["ciel"]), ("ACBDEF", "FF8000", "234567"))
        self.assertEqual(monde["dalle"], monde["bordure"])
        self.assertEqual(monde["brume"], .25)
        self.assertEqual(themes.retouches(ambiance), {"or_": "122A37"})
        self.assertEqual(maquettes.teintes(ambiance)["accent"], "#122A37")
        self.assertEqual(themes.couleurs({"palette": "lagon"})["monde"]["sol"], "EBD09A")
        self.assertEqual(palette.COUL["or_"], "F4B83A")
        self.assertEqual(ambiance, original)

    def test_six_palettes_et_materiaux(self):
        for nom in themes.THEMES:
            with self.subTest(palette=nom):
                ambiance = {"palette": nom}
                couleurs = themes.couleurs(ambiance)
                maquette = maquettes.teintes(ambiance)
                for cle in ("sol", "chemin", "eau", "lisiere", "route", "ciel"):
                    self.assertEqual(maquette[cle], "#" + couleurs["monde"][cle])
                self.assertEqual(maquette["accent"], "#" + palette.COUL[couleurs["a"]])
                self.assertEqual(maquette["secondaire"], "#" + palette.COUL[couleurs["b"]])

    def test_dependances_des_vues(self):
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier)
            cle = previsualisation.cle(fab)
            for source in (themes, palette):
                with patch.object(source, "__file__", str(fab / "temoin.py")):
                    self.assertNotEqual(cle, previsualisation.cle(fab))


class Plans(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.exemples = []
        for nom in ("ferme", "fete-foraine", "parc-aquatique"):
            c = lire(USINE / "exemples" / f"{nom}.json")
            c["ambiance"].pop("decor")
            ouvert = next(i for i in c["installations"] if i.get("ouvert") and i["role"] == "activity")
            ouvert["hauteur"] = 16
            cls.exemples.append((c, carte.generer(c, essais=40), ouvert["id"]))

    def test_semis_complet_sans_decor_explicite(self):
        for c, plan, _ in self.exemples:
            with self.subTest(jeu=c["id"]):
                decor = themes.decor(c["ambiance"])
                autorises = {m for famille in decor.values() for m in famille} | {"point-information"}
                self.assertEqual({o["m"] for o in plan["decor"]} - autorises, set())
                self.assertEqual(carte.verifier_decor(plan), [])

    def test_controle_automatique_du_decor(self):
        c = self.exemples[0][0]
        obstacle = dict(m="banc", x=0, z=carte.ROUTE_Z, rayon=1)
        with patch.object(carte, "semer", return_value=[obstacle]):
            with self.assertRaisesRegex(Refus, "sur la route"):
                carte.generer(c, essais=40)

    def test_essences_et_cle_du_paysage(self):
        c, plan, _ = self.exemples[0]
        conf = dict(recettes=[dict(id="haie", coeur=[dict(m="palmier-a"), dict(m="buisson-b")])],
                    secteurs=[dict(id="verger", x=8, z=2, recettes=[dict(m="haie")])],
                    palette=[dict(role="feuillage", tons=["#308546"])])
        self.assertIn("verger · (8, 2) · haie", previsualisation.direction(c, plan, conf))
        self.assertEqual(maquettes.essences(conf, "#FFFFFF")[0][1:], (["palmier-a"], ["#308546"]))
        from usine.commun import ecrire
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier) / "Fabrique"
            avant = previsualisation.cle(fab)
            ecrire(fab / "Paysage.json", conf)
            cle = previsualisation.cle(fab)
            self.assertNotEqual(cle, avant)
            actif = fab.parent / "Assets/Jeu/Donnees/Paysage.json"
            ecrire(actif, conf, compact=True)
            self.assertEqual(cle, previsualisation.cle(fab))
            ecrire(actif, dict(conf, graine=17))
            self.assertNotEqual(cle, previsualisation.cle(fab))

    def test_pavillon_visible_et_alerte_si_coupe(self):
        for c, plan, _ in self.exemples:
            with self.subTest(jeu=c["id"]):
                pavillon, = (o for o in plan["decor"] if o["m"] == "point-information")
                camera = maquettes.Cadrage(c, plan, False, maquettes.FORMAT)
                x, _ = camera(pavillon["x"], pavillon["z"])
                self.assertGreaterEqual(min(x, camera.w - x), pavillon["rayon"] * camera.m)
                self.assertNotIn("réserve du point", previsualisation.direction(c, plan))
                hors_cadre = dict(plan, decor=[dict(pavillon, x=1000)])
                self.assertIn("réserve du point", previsualisation.direction(c, hors_cadre))

    def test_avertissement_sur_les_enveloppes_hautes(self):
        for c, plan, identifiant in self.exemples:
            with self.subTest(jeu=c["id"]):
                self.assertEqual(carte.premier_ecran(c, plan), 0)
                texte = previsualisation.direction(c, plan)
                self.assertNotIn(f"`{identifiant}` dépasse", texte)
                self.assertNotIn(f"`{identifiant}` entre dans la bande", texte)
                excessif = copy.deepcopy(plan)
                excessif["terrains"][identifiant]["height"] = 200
                self.assertIn(f"`{identifiant}` dépasse", previsualisation.direction(c, excessif))

    def test_hauteur_de_vol_et_hauteur_de_la_vue_blender(self):
        from usine.qa3d.dossier import vue_initiale
        c, plan, identifiant = self.exemples[0]
        volume = [[-3, 0, -3], [3, 8, 3]]
        mobile = dict(sorte="elevation", volume=volume, vitesse=24)
        niveaux = {identifiant: dict(volume=volume, mobiles=[mobile])}
        vol = carte.cadrage_depart(c, plan, niveaux=niveaux)[2]
        self.assertAlmostEqual(vol, vue_initiale(plan, c, -11.5, niveaux) * 486 / 864)
        mobile["sorte"] = "rotation"
        repos = carte.cadrage_depart(c, plan, niveaux=niveaux)[2]
        self.assertGreater(vol, repos)

    @unittest.skipUnless(importlib.util.find_spec("PIL"), "Pillow requis pour les PNG")
    def test_pixels_sol_route_chemin_et_orbite(self):
        for c, plan, _ in self.exemples:
            with self.subTest(jeu=c["id"]):
                from PIL import ImageColor
                image = maquettes.scene(c, plan, False)
                couleurs = {rgb for _, rgb in image.getcolors(500000)}
                for cle in ("sol", "route", "chemin"):
                    teinte = themes.couleurs(c["ambiance"])["monde"][cle]
                    self.assertTrue(ImageColor.getrgb("#" + teinte) in couleurs, f"{cle} #{teinte}")
        c = dict(c, ambiance={"monde": {"sol": "3A4270", "dalle": True, "chemin": [.4, .5, .6]}})
        self.assertEqual(maquettes.scene(c, plan, False).size, maquettes.FORMAT)


if __name__ == "__main__":
    unittest.main()
