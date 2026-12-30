"""Preuves de cadrage et de lumière sans lecteur, réseau ni Pillow."""
from pathlib import Path
import sys
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine, comparaison, direction, previsualisation
from usine.commun import Refus, ecrire, lire
from validation.equipe.test_comparaison import png


def aplat(couleur, largeur=240, hauteur=400, niveau=6):
    pixel = bytes(couleur) if isinstance(couleur, tuple) else bytes([couleur]) * 3
    return png((b"\x00" + pixel * largeur) * hauteur, taille=(largeur, hauteur),
               niveau=niveau, mode=6 if len(pixel) == 4 else 2)


class Direction(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.f = Path(temp.name) / "Fabrique"
        self.r = r = self.f / "revue"
        self.d = d = self.f / "previsualisation"
        r.mkdir(parents=True)
        d.mkdir()
        self.p = SimpleNamespace(f=self.f, concept=dict(titre="Lac & <soleil>", zones=[dict(titre="<Pin>")]))
        self.m = dict(lumiere_douce=.8, lumiere_initiale=1, lumiere_forte=1.2, quartier_1_batiments=2,
                      quartier_1_cadres=1, quartier_1_masques=1, quartier_1_largeur=31,
                      quartier_1_marge_px=0, quartier_1_debord_px=3.12)
        for nom, ton in (("1-lumiere-douce", 80), ("1-accueil", 100), ("1-lumiere-forte", 120),
                         ("4-panorama", 110), ("4-quartier-1", 130),
                         ("maquette-accueil", 30), ("maquette-parc", 40)):
            (r / (nom + ".png")).write_bytes(aplat(ton))
        vues = {}
        for cle, nom in (("accueil", "1-accueil"), ("parc", "4-panorama")):
            vues[cle] = dict(pixels_capture=comparaison.empreinte_vue_portrait(r, nom + ".png"),
                             pixels_maquette=comparaison.empreinte_vue_portrait(r, "maquette-" + cle + ".png"))
        ecrire(r / "projection.json", dict(vues=vues))
        self.illustration = "illustration-accueil-0123456789abcdef.png"
        (d / self.illustration).write_bytes(aplat((255, 0, 0)))
        (d / "parc.png").write_bytes(aplat(125))
        self.fiche = dict(cle="0123456789abcdef", illustrations=dict(accueil=self.illustration))
        ecrire(d / "vues.json", self.fiche)

    def test_grille_relecture_et_cache(self):
        with patch.object(previsualisation, "cle", return_value=self.fiche["cle"]):
            direction.mesurer(self.p, self.m)
            page = self.r / "direction.html"
            bilan = lire(self.r / "direction.json")
            self.assertEqual(bilan["intention"], "actuelle")
            self.assertEqual(bilan["moins_extreme"], "initiale")
            vue = bilan["vues"]["accueil"]
            self.assertEqual(vue["lecteur"]["grille"], [100.] * 84)
            self.assertEqual(vue["avant"]["mediane"], 76)
            self.assertEqual(vue["ecarts"]["couleurs_pct"], 100)
            self.assertEqual(vue["ecarts"]["a_relire"], ["A1", "B1", "C1", "D1", "E1"])
            self.assertEqual(bilan["vues"]["parc"]["ecarts"]["a_relire"], [])
            self.assertIn("Lac &amp; &lt;soleil&gt;", page.read_text("utf-8"))
            self.assertNotIn("<Pin>", page.read_text("utf-8"))
            self.assertNotIn(str(self.f), page.read_text("utf-8"))
            avant = {f: f.stat().st_mtime_ns for f in self.r.iterdir()}
            direction.mesurer(self.p, self.m, relecture=True)
            self.assertEqual(avant, {f: f.stat().st_mtime_ns for f in self.r.iterdir()})
            (self.d / self.illustration).write_bytes(aplat(90))
            with self.assertRaisesRegex(Refus, "ne correspond plus"):
                direction.mesurer(self.p, self.m, relecture=True)

    def test_dependances_seulement_des_references_retenues(self):
        p = chaine.Production(self.f.parent)
        cle = p.cle("revue")
        (self.d / "ancienne-illustration.png").write_bytes(aplat(45))
        (self.d / "accueil.png").write_bytes(aplat(40))
        self.assertEqual(p.cle("revue"), cle)
        (self.d / self.illustration).write_bytes(aplat(44))
        self.assertNotEqual(p.cle("revue"), cle)
        direction.mesurer(self.p, self.m)
        self.assertEqual(lire(self.r / "direction.json")["intention"], "antérieure")
        (self.d / "vues.json").unlink()
        direction.mesurer(self.p, self.m)
        sans = lire(self.r / "direction.json")
        self.assertEqual(sans["intention"], "absente")
        self.assertNotIn("avant", sans["vues"]["accueil"])
        self.assertNotIn("antérieure", (self.r / "direction.html").read_text("utf-8"))

    def test_rapport_ou_eclairage_substitue(self):
        direction.mesurer(self.p, self.m)
        for nom in ("direction.html", "direction.json", "4-quartier-1.png", "maquette-parc.png"):
            fichier = self.r / nom
            intact = fichier.read_bytes()
            fichier.write_bytes(aplat(21) if fichier.suffix == ".png" else b"{}")
            with self.subTest(nom=nom), self.assertRaises(Refus):
                direction.mesurer(self.p, self.m, relecture=True)
            fichier.write_bytes(intact)
        for image in (aplat(30), aplat((100, 120, 115, 0)), aplat(120, largeur=241)):
            (self.r / "1-lumiere-forte.png").write_bytes(image)
            with self.assertRaises(Refus):
                direction.mesurer(self.p, self.m)
        with self.assertRaises(Refus):
            direction.mesurer(self.p, {}, fige=True, relecture=True)

    def test_manifeste_non_fiable_et_ancienne_archive(self):
        direction.mesurer(self.p, {}, fige=True, relecture=True)
        self.assertFalse((self.r / "direction.json").exists())
        for fichier in ("../revue/1-accueil.png", "reprise.png", None):
            ecrire(self.d / "vues.json", self.fiche | dict(illustrations=dict(accueil=fichier)))
            self.assertEqual(direction.signature(self.f), "illisible")
            with self.assertRaisesRegex(Refus, "illustration inattendu"):
                direction.mesurer(self.p, self.m)
        ecrire(self.d / "vues.json", self.fiche)
        (self.d / self.illustration).write_bytes(aplat(100, niveau=1))
        with self.assertRaisesRegex(Refus, "reprend les pixels"):
            direction.mesurer(self.p, self.m)


if __name__ == "__main__":
    unittest.main()
