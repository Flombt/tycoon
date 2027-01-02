"""Réservations de lots sur de faux jeux et un cache temporaire, sans Unity."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))
from usine import lots
from usine.commun import Refus

MODELE = "Futurs_jeux/parc/Fabrique/modeles/piste.py"
AUTRE = MODELE.replace("/parc/", "/plage/")
CARTE = "IDLE_GAME_FACTORY/usine/carte.py"


class Lots(unittest.TestCase):
    def setUp(self):
        dossier = tempfile.TemporaryDirectory()
        self.addCleanup(dossier.cleanup)
        base = Path(dossier.name).resolve()
        self.cache, self.racine = base / "cache", base / "kit"
        self.jeu, self.autre = (self.racine / "Futurs_jeux" / n for n in ("parc", "plage"))
        self.modele = self.racine / MODELE
        self.modele.parent.mkdir(parents=True)
        self.modele.write_bytes(b"avant")
        contexte = patch.multiple(lots, IDLE=self.racine, CACHE=self.cache)
        contexte.start()
        self.addCleanup(contexte.stop)

    def test_remise_reservee_et_empreinte(self):
        lots.modifier("ouvrir", "a", "modeleur", [MODELE])
        with self.assertRaises(ValueError):
            lots.modifier("integrer", "a")
        self.modele.write_bytes(b"remis")
        lots.modifier("rendre", "a")
        with self.assertRaisesRegex(ValueError, "réservé"):
            lots.modifier("ouvrir", "b", "modeleur", [MODELE.upper()])
        self.modele.write_bytes(b"autre")
        with self.assertRaisesRegex(ValueError, "modifiée"):
            lots.modifier("integrer", "a")
        self.assertIn("remis", lots.blocages(self.jeu)[0])
        self.assertEqual(lots.blocages(self.autre), [])
        self.modele.write_bytes(b"remis")
        lots.modifier("integrer", "a")
        self.assertEqual(lots.blocages(self.jeu), [])
        self.assertEqual(lots.etat()["a"]["statut"], "intégré")

    def test_conflits_et_attributions_atomiques(self):
        for role, chemins in (("livraison", [MODELE]), ("inconnu", [MODELE]),
                              ("modeleur", [MODELE, CARTE]), ("modeleur", ["../" + MODELE]),
                              ("modeleur", [MODELE, MODELE.upper().replace("/", chr(92))]),
                              ("modeleur", [str(self.modele)])):
            with self.assertRaises(ValueError):
                lots.modifier("ouvrir", "a", role, chemins)
        self.assertEqual(lots.etat(), {})
        lots.modifier("ouvrir", "a", "modeleur", [MODELE])
        with self.assertRaises(ValueError):
            lots.modifier("ouvrir", "A", "modeleur", [AUTRE])
        with self.assertRaises(ValueError):
            lots.modifier("ouvrir", "b", "modeleur", [AUTRE, MODELE])
        self.assertEqual(lots.blocages(self.autre), [])

    def test_fichier_neuf_et_abandon_explicite(self):
        lots.modifier("ouvrir", "a", "modeleur", [AUTRE])
        with self.assertRaisesRegex(ValueError, "absente"):
            lots.modifier("rendre", "a")
        p = self.racine / AUTRE
        p.parent.mkdir(parents=True)
        p.write_bytes(b"travail")
        lots.modifier("rendre", "a")
        lots.modifier("abandonner", "a")
        self.assertEqual(p.read_bytes(), b"travail")
        self.assertEqual(lots.etat()["a"]["statut"], "abandonné")
        lots.modifier("ouvrir", "b", "modeleur", [AUTRE])

    def test_cache_exterieur_et_lecture_seule(self):
        self.assertEqual(lots.etat(), {})
        self.assertEqual(lots.blocages(self.jeu), [])
        self.assertFalse(self.cache.exists())
        with patch.object(lots, "CACHE", self.racine / "cache"):
            with self.assertRaisesRegex(ValueError, "hors du dépôt"):
                lots.modifier("ouvrir", "a", "modeleur", [MODELE])
        self.assertFalse((self.racine / "cache").exists())

    def test_production_et_reservations_dans_les_deux_sens(self):
        lots.modifier("ouvrir", "a", "modeleur", [MODELE])
        with self.assertRaises(Refus), lots.production(self.jeu):
            self.fail("Le jeu a un lot actif")
        with self.assertRaises(InterruptedError), lots.production(self.autre):
            with self.assertRaises(ValueError):
                lots.modifier("ouvrir", "b", "modeleur", [AUTRE])
            with self.assertRaises(ValueError):
                lots.modifier("ouvrir", "c", "terrain-parking", [CARTE])
            raise InterruptedError()
        lots.modifier("ouvrir", "c", "terrain-parking", [CARTE])
        self.assertEqual(len(lots.blocages(self.jeu)), 2)
        with self.assertRaises(Refus), lots.production(self.autre):
            self.fail("Le socle a un lot actif")

    def test_maquette_pendant_les_essais_sans_desserer_la_production(self):
        mesures = "IDLE_GAME_FACTORY/banc/Epreuves.cs"
        lots.modifier("ouvrir", "vol", "qualite-tests", [mesures])
        self.assertTrue(lots.blocages(self.jeu))
        with self.assertRaises(Refus), lots.production(self.jeu):
            self.fail("Le banc est réservé")
        with lots.production(self.jeu, maquette=True):
            with self.assertRaises(ValueError):
                lots.modifier("ouvrir", "plan", "terrain-parking", [CARTE])
        lots.modifier("ouvrir", "plan", "terrain-parking", [CARTE])
        with self.assertRaises(Refus), lots.production(self.jeu, maquette=True):
            self.fail("La carte est réservée")

    def test_maquette_bloquee_si_une_seule_source_est_partagee(self):
        lots.modifier("ouvrir", "outils", "pilote",
                      ["IDLE_GAME_FACTORY/defauts.json", "IDLE_GAME_FACTORY/usine/chaine.py"])
        self.assertTrue(lots.blocages(self.jeu, maquette=True))
        self.assertFalse(lots._hors_maquette("IDLE_GAME_FACTORY/banc/../usine/chaine.py"))

    def test_commandes_interprocessus(self):
        def cli(*args):
            return subprocess.run([sys.executable, "-B", "-S", "-m", "usine.lots", *args],
                                  env={**os.environ, "USINE_CACHE": str(self.cache)},
                                  cwd=USINE, capture_output=True, timeout=10).returncode
        self.assertEqual(cli("etat"), 0)
        self.assertFalse(self.cache.exists())
        with lots.production(self.jeu):
            self.assertEqual(cli("ouvrir", "plan", "terrain-parking", CARTE), 2)
        self.assertEqual(cli("ouvrir", "plan", "terrain-parking", CARTE), 0)
        self.assertEqual(cli("rendre", "plan"), 0)
        self.assertEqual(cli("ouvrir", "bis", "terrain-parking", CARTE), 2)
        self.assertEqual(cli("integrer", "plan"), 0)
        self.assertEqual(cli("ouvrir", "bis", "terrain-parking", CARTE), 0)
        self.assertEqual(cli("abandonner", "bis"), 0)


if __name__ == "__main__":
    unittest.main()
