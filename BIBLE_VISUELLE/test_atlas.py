"""Contrôles du catalogue, sans Unity, Blender ni bibliothèque externe."""
import json
import unittest
import atlas


class Atlas(unittest.TestCase):
    def setUp(self):
        self.data = json.loads((atlas.ICI / "index.json").read_text("utf8"))

    def test_publication(self):
        atlas.verifier(self.data)
        for nom, texte in atlas.documents(self.data):
            self.assertEqual((atlas.ICI / nom).read_text("utf8"), texte, nom)

    def test_usages(self):
        def ids(*args, **kwargs):
            return {f["id"] for f in atlas.selection(self.data, *args, **kwargs)}
        self.assertIn("lacets", ids("parking", "montagne", "implantation"))
        self.assertIn("refuge", ids(categorie="architecture", etape="modélisation"))
        self.assertIn("reglages", ids("reglages"))
        self.assertNotIn("commentaire", ids())
        self.assertIn("commentaire", ids(statut="contre-exemple"))
        self.assertFalse(ids("parking", "montagne", "interface"))
        self.assertFalse(ids() & ids(statut="contre-exemple"))

    def test_metadata(self):
        with self.assertRaisesRegex(ValueError, "Métadonnées"):
            atlas.verifier_png(b"\x89PNG\r\n\x1a\n" + bytes(4) + b"tEXtFile\x00")
        with self.assertRaisesRegex(ValueError, "tronqué"):
            atlas.verifier_png(b"\x89PNG\r\n\x1a\n")

    def test_doublon(self):
        self.data["fiches"].append(dict(self.data["fiches"][0], id="copie"))
        with self.assertRaisesRegex(ValueError, "dupliquée"):
            atlas.verifier(self.data)

    def test_lien_brise(self):
        self.data["comparaisons"]["essai"] = ["refuge", "introuvable"]
        with self.assertRaisesRegex(ValueError, "Comparaison"):
            atlas.verifier(self.data)


if __name__ == "__main__":
    unittest.main()
