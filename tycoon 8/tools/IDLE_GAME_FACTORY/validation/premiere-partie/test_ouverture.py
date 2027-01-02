"""Rejouer les régressions de la première carte sans lancer Unity."""
import copy
import json
import math
import sys
import unittest
from pathlib import Path

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))
from usine import carte, conception


def charger(nom):
    return json.loads((USINE / "exemples" / (nom + ".json")).read_text(encoding="utf-8-sig"))


class Ouverture(unittest.TestCase):
    def test_reprise_apres_perte_du_comparatif(self):
        import tempfile
        from usine.chaine import Production
        with tempfile.TemporaryDirectory() as tmp:
            p = Production(Path(tmp))
            revue = p.f / "revue"
            revue.mkdir(parents=True)
            pieces = ("revue.json", "1-accueil.png", "premiere-image.html", "premiere-image.json")
            for nom in pieces:
                (revue / nom).write_bytes(b"temoin")
            p.noter("revue", "faite", sorties=p.sorties("revue"))
            self.assertTrue(p._present("revue"))
            for nom in pieces:
                with self.subTest(nom=nom):
                    piece = revue / nom
                    piece.unlink()
                    self.assertFalse(p._present("revue"))
                    piece.write_bytes(b"")
                    self.assertFalse(p._present("revue"))
                    piece.write_bytes(b"modif.")
                    self.assertFalse(p._present("revue"))
                    piece.write_bytes(b"temoin")
                    self.assertTrue(p._present("revue"))

    def test_comparaison_sans_changer_la_capture(self):
        import tempfile
        from usine.premiere_image import comparer, REFERENCE
        with tempfile.TemporaryDirectory() as tmp:
            cible = Path(tmp) / "départ avec espaces.png"
            original = REFERENCE.read_bytes()
            cible.write_bytes(original)
            bilan = comparer(cible)
            self.assertEqual(bilan["jeu"], bilan["reference"])
            self.assertEqual(3, len(bilan["jeu"]["zones"]))
            self.assertEqual(original, cible.read_bytes())
            self.assertTrue(cible.with_name("premiere-image.html").exists())
            self.assertTrue(cible.with_name("premiere-image.json").exists())

    def test_carte_vide_meme_si_les_boutons_sont_visibles(self):
        from io import BytesIO
        from PIL import Image
        from usine.premiere_image import examiner, Refus
        for taille in ((360, 640), (640, 360)):
            image = Image.new("RGB", taille, "green")
            image.paste("white", (15, 5, 245, 55))
            image.paste("black", (0, taille[1]-45, taille[0], taille[1]))
            flux = BytesIO()
            image.save(flux, format="PNG")
            self.assertRaises(Refus, examiner, flux)
        self.assertRaises(Refus, examiner, BytesIO(b"PNG"))

    def test_service_compatible_sans_changer_le_concept_ni_les_indices(self):
        jeu = charger("ferme")
        original = copy.deepcopy(jeu)
        next(i for i in jeu["installations"] if i["id"] == "gouter").pop("ouvert")
        avant = copy.deepcopy(jeu)
        self.assertTrue(any("service payant" in m for m in conception.controler(jeu)))
        corrige = conception.ouverture(jeu)
        self.assertEqual(jeu, avant)
        self.assertEqual(corrige, original)
        self.assertEqual(conception.ouverture(corrige), corrige)

    def test_pas_de_service_factice_ou_hors_zone(self):
        for modification in (dict(prix=0), dict(zone=1), dict(requis="jeux"), dict(role="change"),
                             dict(role="toilet"), dict(paliers=[])):
            with self.subTest(modification=modification):
                jeu = charger("ferme")
                gouter = next(i for i in jeu["installations"] if i["id"] == "gouter")
                gouter.pop("ouvert")
                gouter.update(modification)
                self.assertEqual(conception.ouverture(jeu), jeu)
                self.assertTrue(any("service payant" in m for m in conception.controler(jeu)))

    def test_vestiaires_requis_prioritaires_sur_glacier(self):
        jeu = charger("parc-aquatique")
        attendu = copy.deepcopy(jeu)
        next(i for i in jeu["installations"] if i["id"] == "vestiaires").pop("ouvert")
        self.assertTrue(any("prérequis fermé" in m for m in conception.controler(jeu)))
        self.assertEqual(conception.ouverture(jeu), attendu)

    def test_plan_et_camera_sans_geste(self):
        from usine import maquettes, previsualisation

        for nom in ("ferme", "fete-foraine", "parc-aquatique"):
            jeu = charger(nom)
            plan = carte.generer(jeu, essais=120)
            office, = (p for p in plan["decor"] if p["m"] == "point-information")
            pente, angle = map(math.radians, carte.CAMERA[:2])
            for w, h in ((486, 864), (360, 640), (390, 844)):
                with self.subTest(nom=nom, w=w, h=h):
                    for complet in (False, True):
                        cadre = maquettes.Cadrage(jeu, plan, complet, (w, h))
                        x0, y0 = cadre(0, 0)
                        x1, y1 = cadre(0, 10)
                        self.assertGreater(x1, x0)
                        self.assertLess(y1, y0)  # origine de l'image en haut à gauche
                        self.assertAlmostEqual((x1-x0)/(y0-y1), .283, places=2)
                        previsualisation.verifier_orientation(cadre)
                    self.assertLessEqual(carte.premier_ecran(jeu, plan, w/h), .0001)
                    x, z, largeur = carte.cadrage_depart(jeu, plan, w/h)
                    dx, dz = office["x"]-x, office["z"]-z
                    u = .5 + (dx*math.cos(angle)-dz*math.sin(angle))/largeur
                    v = .5 + (dx*math.sin(angle)+dz*math.cos(angle))*math.sin(pente)*w/(h*largeur)
                    self.assertTrue(.05 <= u <= .95 and .12 <= v <= .91, (u, v))

    def test_maquette_inversee_ou_verticale_refusee(self):
        from unittest.mock import patch
        from usine import maquettes, previsualisation
        from usine.commun import Refus

        jeu = charger("ferme")
        plan = carte.generer(jeu, essais=24)
        for angle in (10.5, 0, 168.5):
            with self.subTest(angle=angle), patch.object(maquettes, "CAMERA", (46, angle)):
                for complet in (False, True):
                    cadre = maquettes.Cadrage(jeu, plan, complet, maquettes.FORMAT)
                    self.assertRaises(Refus, previsualisation.verifier_orientation, cadre)


if __name__ == "__main__":
    unittest.main()
