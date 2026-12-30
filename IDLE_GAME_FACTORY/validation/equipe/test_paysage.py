"""Un jeu neuf reçoit un paysage composé, un jeu réglé garde le sien. Ni Unity ni Blender."""
import json
from pathlib import Path
import sys
import tempfile
import unittest

IDLE = Path(__file__).resolve().parents[3]
sys.path[:0] = [str(IDLE / "IDLE_GAME_FACTORY"), str(IDLE / "KIT_PAYSAGE")]
from atelier.themes import THEMES  # noqa: E402
from installer import cites, depart  # noqa: E402
from usine import unity  # noqa: E402


class Paysage(unittest.TestCase):
    def setUp(self):
        t = tempfile.TemporaryDirectory()
        self.addCleanup(t.cleanup)
        self.jeu = Path(t.name)
        (self.jeu / "ProjectSettings").mkdir()
        (self.jeu / "ProjectSettings/ProjectVersion.txt").write_text("essai", encoding="utf-8")
        self.donnee = self.jeu / "Assets/Jeu/Donnees/Paysage.json"

    def test_chaque_ambiance_a_une_reponse(self):
        connus = {m["id"] for m in json.loads((IDLE / "KIT_PAYSAGE/bibliotheque.json").read_text(encoding="utf-8"))["modeles"]}
        for palette in THEMES:
            conf = depart(palette)
            if palette == "neige":
                self.assertIsNone(conf)
                continue
            self.assertLessEqual(cites(conf), connus, palette)
            self.assertGreaterEqual(len(conf["secteurs"]), 6, palette)
            self.assertFalse(conf["nappes"] or conf["poses"] or conf["vues"], "rien de propre à une autre carte")
        self.assertIsNone(depart("foret", orbital=True))

    def test_pose_une_fois_puis_respecte_le_jeu(self):
        concept = {"ambiance": {"palette": "ferme"}}
        self.assertTrue(unity.paysage(concept, self.jeu))
        self.assertEqual(json.loads(self.donnee.read_text(encoding="utf-8"))["sol"]["prairie"], depart("ferme", sol="79B046")["sol"]["prairie"], "prairies tirées du sol du jeu")
        self.assertTrue(list((self.jeu / "Assets/Jeu/Paysage").glob("*.fbx")))
        self.donnee.write_text('{"nom": "réglé à la main"}', encoding="utf-8")
        self.assertFalse(unity.paysage(concept, self.jeu))
        self.assertIn("réglé à la main", self.donnee.read_text(encoding="utf-8"))

    def test_station_sans_terre(self):
        self.assertFalse(unity.paysage({"ambiance": {"palette": "foret", "monde": {"dalle": True}}}, self.jeu))
        self.assertFalse(self.donnee.exists())


if __name__ == "__main__":
    unittest.main()
