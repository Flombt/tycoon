"""Bibliothèque de parkings : le choix, la stabilité d'un niveau à l'autre et les défauts déjà rencontrés."""
import json
import math
from pathlib import Path
import sys
import tempfile
import unittest

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))
from usine import carte, parkings
from usine.assemblage import assembler
from usine.parkings import catalogue, controle, selection, trace

FERME = json.loads((USINE / "exemples/ferme.json").read_text(encoding="utf-8-sig"))


def jeu(ident="essai", theme="", **parking):
    return dict(FERME, id=ident, titre=ident, theme=theme or FERME.get("theme", ""), parking=dict(titre="Parking", **parking))


class Parkings(unittest.TestCase):
    def test_choix_suit_le_terrain(self):
        for relief, familles in {"pente": {"terrasses", "montagnard"}, "littoral": {"portuaire"}, "ville": {"souterrain", "etages"}, "espace": {"orbital"}}.items():
            c = selection.choisir(jeu(theme="parc", terrain=dict(relief=relief, largeur=60, profondeur=50, visiteurs=150)))
            self.assertIn(c["modele"].split("/")[0], familles, relief)
            self.assertTrue(c["raisons"])

    def test_emprise_et_variete(self):
        c = jeu(terrain=dict(relief="ville", largeur=40, profondeur=30, visiteurs=120))
        un = selection.choisir(c)
        w, e, s = parkings.Bibliotheque(un["modele"], un["taille"], {}).reserve()
        self.assertLessEqual(e - w, 40)
        self.assertNotEqual(un["modele"], selection.choisir(c, [un["modele"]])["modele"])

    def test_choix_fige_et_ancien_jeu_intact(self):
        with tempfile.TemporaryDirectory() as t:
            f = Path(t) / "Jeu/Fabrique"
            (f / "fiches").mkdir(parents=True)
            a = parkings.figer(jeu("un"), f)
            self.assertEqual(a, parkings.figer(jeu("un", theme="port de mer"), f))
            g = Path(t) / "Ancien/Fabrique"
            (g / "fiches").mkdir(parents=True)
            (g / "fiches/parking.json").write_text("{}", encoding="utf-8")
            self.assertEqual("classique", parkings.figer(jeu("deux"), g)["modele"])

    def test_places_et_trajets_stables(self):
        """condition pour ouvrir une extension sans arrêter la circulation"""
        for ref in ("souterrain/patio", "etages/helice", "montagnard/lacets"):
            avant = {}
            for n in (1, 5, 10):
                P = parkings.Bibliotheque(ref, "moyen", {}).donnees(n)
                ici = {p["id"]: p for p in P}
                for i, p in avant.items():
                    self.assertEqual(p, ici[i], f"{ref} place {i}")
                avant = ici

    def test_deux_voies_superposees_refusees(self):
        def voie(nom, pts):
            v = trace.Voie(nom, [(0, 0, 0), (1, 0, 0)])
            v.ligne = trace.Ligne(pts)
            return v

        class Ouvert:
            def __init__(self, *voies):
                self.ouvert = {v: v.ligne.l for v in voies}
        a, b, c = voie("étage", [(0, 0, 2.2), (12, 0, 2.2)]), voie("rampe", [(0, .8, 2.2), (12, .8, 3.4)]), voie("dessus", [(0, .8, 4.4), (12, .8, 4.4)])
        self.assertTrue(controle.etages_trop_proches("essai", Ouvert(a, b)))
        self.assertFalse(controle.etages_trop_proches("essai", Ouvert(a, c)))

    def test_cabine_hors_des_allees(self):
        """l'ascenseur de la tour hélice était posé sur l'allée du rez-de-chaussée : 21 trajets le traversaient"""
        haut = [(4, -8, 2.2), (4, -4, 2.2), (4, -4, .05), (4, 5, .05)]
        allee = [(4, -9, .05), (4, 5, .05)]
        trajets = {1: (0, 0, 0, haut), 2: (0, 0, 0, allee)}
        self.assertTrue(controle.cabines_sur_une_allee("essai", trajets))
        a_cote = [(4, -8, 2.2), (4, -4, 2.2), (5.3, -4, 2.2), (5.3, -4, .05), (4, -4, .05), (4, 5, .05)]
        self.assertFalse(controle.cabines_sur_une_allee("essai", {1: (0, 0, 0, a_cote), 2: (0, 0, 0, allee)}))

    def test_marcheur_reel(self):
        """le marcheur tient sa droite : l'axe seul laissait passer un contact de 16 cm"""
        M = trace.marcheurs([(0, 0, .05), (0, 10, .05)])
        milieu = min(M[:len(M) // 2], key=lambda p: abs(p[1] - 5))
        self.assertAlmostEqual(.2, abs(milieu[0]), places=2)
        self.assertGreater(trace.QUAI - .2 - trace.FILET, 1.07)

    def test_carte_et_simulation_lisent_le_meme_plan(self):
        c = jeu("route", modele="etendu/quartiers")
        k = carte.generer(c, essais=60)
        p = assembler(c, k)["parking"]
        self.assertGreater(p["bendRadius"], 0)
        w, e, _ = parkings.Bibliotheque("etendu/quartiers", "moyen", {}).reserve()
        self.assertGreaterEqual(p["bendFrom"], max(abs(w), abs(e)) * .5)
        self.assertEqual([len(n["places"]) for n in p["levels"]], catalogue.capacites("etendu/quartiers", "moyen"))
        self.assertTrue(all(b["south"] <= a["south"] for a, b in zip(p["levels"], p["levels"][1:])))
        self.assertTrue(math.isfinite(p["bendAngle"]))


if __name__ == "__main__":
    unittest.main()
