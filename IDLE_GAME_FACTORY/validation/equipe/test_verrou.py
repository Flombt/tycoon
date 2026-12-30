"""Contrôler les verrous de production et de revue sans exécuter Unity."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))
from usine import lots, unity
from usine.chaine import Production, Refus, Verrou


class Exclusivite(unittest.TestCase):
    def setUp(self):
        dossier = tempfile.TemporaryDirectory()
        self.addCleanup(dossier.cleanup)
        self.f = Path(dossier.name) / "Fabrique"
        self.f.mkdir()
        self.temoin = self.f / "production.verrou"
        # Une production fictive ne doit pas lire les réservations du vrai projet.
        cache = patch.object(lots, "CACHE", self.f.parent / "cache")
        cache.start()
        self.addCleanup(cache.stop)

    def test_registre_de_la_copie(self):
        self.assertIn(self.f.parent.resolve(), lots._registre().parents)
        self.assertEqual(lots.etat(), {})

    def test_arrivee_avant_le_pid(self):
        # Figer exactement la fenêtre critique, sans temporisation aléatoire.
        premier = Verrou(self.f)
        original = premier._marquer

        def pendant_creation():
            self.assertFalse(self.temoin.exists())
            with self.assertRaisesRegex(Refus, "déjà en cours"):
                with Verrou(self.f):
                    self.fail("deux propriétaires du même jeu")
            original()

        with patch.object(premier, "_marquer", pendant_creation):
            with premier:
                self.assertEqual(self.temoin.read_text(), str(os.getpid()))
        self.assertFalse(self.temoin.exists())

    def test_acces_refuse_libere_le_mutex(self):
        with patch.object(Verrou, "_marquer", side_effect=PermissionError()):
            with self.assertRaisesRegex(Refus, "inaccessible"):
                with Verrou(self.f):
                    self.fail("témoin inaccessible ignoré")
        with Verrou(self.f):
            self.assertTrue(self.temoin.exists())

    def test_concurrent_puis_coupure(self):
        # L'enfant demande le verrou à son tour, puis se termine sans __exit__.
        code = """
import os, sys
from usine.chaine import Refus, Verrou
try:
    with Verrou(sys.argv[1]):
        os._exit(0)
except Refus as e:
    if e.titre != "Production déjà en cours":
        raise
    sys.exit(2)
"""
        def enfant():
            return subprocess.run([sys.executable, "-B", "-S", "-c", code, str(self.f)],
                                  cwd=USINE, timeout=10).returncode

        with Verrou(self.f):
            self.assertEqual(enfant(), 2)
            self.assertEqual(self.temoin.read_text(), str(os.getpid()))
            with Verrou(self.f.parent):
                pass  # un autre dossier reste disponible
        self.assertEqual(enfant(), 0)
        self.assertTrue(self.temoin.is_file())
        with Verrou(self.f):
            self.assertEqual(self.temoin.read_text(), str(os.getpid()))
        self.assertFalse(self.temoin.exists())

    def test_ancien_temoin_et_reprise_apres_erreur(self):
        self.temoin.write_text(str(os.getpid()), encoding="ascii")
        with self.assertRaisesRegex(Refus, "déjà en cours"):
            with Verrou(self.f):
                self.fail("ancien propriétaire ignoré")
        self.assertEqual(self.temoin.read_text(), str(os.getpid()))
        self.temoin.write_text("", encoding="ascii")
        with self.assertRaises(InterruptedError):
            with Verrou(self.f):
                raise InterruptedError()
        self.assertFalse(self.temoin.exists())
        with Verrou(self.f):
            self.assertTrue(self.temoin.is_file())

    def test_relecture_apres_un_autre_lot(self):
        production = Production(self.f.parent)
        dernier = {"etapes": {}, "paquet_fige": True}
        (self.f / "etat.json").write_text(json.dumps(dernier), encoding="utf-8")
        (self.f / "concept.json").write_text('{"titre":"Parc"}', encoding="utf-8")
        with patch.object(production, "executer") as executer:
            production.produire("concept")
            executer.assert_called_once_with("concept")
        self.assertEqual(production.etat, dernier)
        self.assertEqual(production.concept, {"titre": "Parc"})


@unittest.skipUnless(os.name == "nt", "La revue du lecteur se lance sous Windows.")
class ExclusiviteRevue(unittest.TestCase):
    def test_deux_caches_partagent_le_verrou_ecran(self):
        code = """
import sys
from unittest.mock import patch
from usine import unity

# Signaler le premier refus de Windows sans attendre dix minutes.
with patch.object(unity.time, "sleep", side_effect=lambda _: sys.exit(2)):
    with unity._tour_de_revue():
        pass
"""
        with tempfile.TemporaryDirectory() as dossier:
            racine = Path(dossier)
            appdata = racine / "LocalAppData"
            premier_cache = racine / "cache-premier"
            second_env = dict(os.environ, LOCALAPPDATA=str(appdata), USINE_CACHE=str(racine / "cache-second"))

            def enfant():
                return subprocess.run([sys.executable, "-B", "-S", "-c", code],
                                      cwd=USINE, env=second_env, timeout=10).returncode

            with patch.dict(os.environ, {"LOCALAPPDATA": str(appdata), "USINE_CACHE": str(premier_cache)}):
                with patch.object(unity, "CACHE", premier_cache):
                    with unity._tour_de_revue():
                        self.assertEqual(enfant(), 2, "Les deux revues ont pu acquérir le verrou.")
                    self.assertEqual(enfant(), 0, "Le verrou n’a pas été rendu en fin de revue.")


if __name__ == "__main__":
    unittest.main()
