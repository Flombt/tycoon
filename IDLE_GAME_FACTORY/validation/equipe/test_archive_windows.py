"""Vérifie la livraison Windows et les erreurs d'inventaire les plus probables."""

from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from zipfile import ZipFile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "unity"))
from verifier_archive_windows import REQUIS, verifier


class ArchiveWindows(unittest.TestCase):
    def setUp(self):
        temporaire = TemporaryDirectory()
        self.addCleanup(temporaire.cleanup)
        racine = Path(temporaire.name)
        self.dossier = racine / "jeu"
        self.archive = racine / "jeu.zip"
        self.fichiers = {nom: nom.encode() for nom in REQUIS}
        self.fichiers["Builds/Windows/Tycoon_Data/Managed/Assembly-CSharp.dll"] = b"reference"
        for nom, contenu in self.fichiers.items():
            path = self.dossier / nom
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(contenu)

    def creer_zip(self, fichiers, prefixe="Port Azur/"):
        with ZipFile(self.archive, "w") as archive:
            for nom, contenu in fichiers.items():
                archive.writestr(prefixe + nom, contenu)
            archive.writestr(prefixe + "Lisez-moi.txt", "Jouer")

    def test_archive_identique_puis_dll_divergente_de_meme_taille(self):
        self.creer_zip(self.fichiers)
        fichiers, digest = verifier(self.dossier, self.archive, "Port Azur")
        self.assertEqual(fichiers, len(self.fichiers) + 1)
        self.assertRegex(digest, r"^[0-9a-f]{64}$")
        nom = "Builds/Windows/Tycoon_Data/Managed/Assembly-CSharp.dll"
        (self.dossier / nom).write_bytes(b"remplacee")
        with self.assertRaisesRegex(ValueError, "Fichier différent.*Assembly-CSharp"):
            verifier(self.dossier, self.archive, "Port Azur")

    def test_archive_sans_enveloppe_et_aucune_partie_dans_le_zip(self):
        self.creer_zip(self.fichiers, prefixe="")
        verifier(self.dossier, self.archive)
        self.creer_zip({**self.fichiers, "Parties/Port/revision.json": b"{}"}, prefixe="")
        with self.assertRaisesRegex(ValueError, "inattendus.*Parties/Port"):
            verifier(self.dossier, self.archive)

    def test_collision_de_casse_et_fichier_manquant(self):
        self.creer_zip({**self.fichiers, "jouer.cmd": b"ancien"})
        with self.assertRaisesRegex(ValueError, "Entrées en double"):
            verifier(self.dossier, self.archive, "Port Azur")
        self.creer_zip({nom: contenu for nom, contenu in self.fichiers.items() if nom != "Jouer.cmd"})
        with self.assertRaisesRegex(ValueError, "absents.*Jouer.cmd"):
            verifier(self.dossier, self.archive, "Port Azur")
