"""Un jeu neuf reçoit un paysage composé, un jeu réglé garde le sien. Ni Unity ni Blender."""
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

IDLE = Path(__file__).resolve().parents[3]
sys.path[:0] = [str(IDLE / "IDLE_GAME_FACTORY"), str(IDLE / "KIT_PAYSAGE")]
from atelier.themes import THEMES  # noqa: E402
from installer import cites, depart  # noqa: E402
from usine import chaine, unity  # noqa: E402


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

    def test_reprise_par_recette_preserve_les_retouches_et_les_modeles(self):
        concept = {"ambiance": {"palette": "ferme"}}
        recette = self.jeu / "Fabrique/Paysage.json"
        recette.parent.mkdir()
        # Projet déjà préparé, compilation interrompue avant l'installation.
        self.assertFalse(unity.paysage(concept, self.jeu, neuf=False))
        depart_jeu = depart("lagon")
        recette.write_text(json.dumps(depart_jeu), encoding="utf-8")
        self.assertTrue(unity.paysage(concept, self.jeu, neuf=False))
        self.assertEqual(json.loads(self.donnee.read_text(encoding="utf-8")), depart_jeu)
        dossier = self.jeu / "Assets/Jeu/Paysage"
        self.assertEqual({x.stem for x in dossier.glob("*.fbx")}, cites(depart_jeu))
        modifie, perdu, *_ = dossier.glob("*.fbx")
        contenu = perdu.read_bytes()
        modifie.write_bytes(b"version d'origine du projet")
        perdu.unlink()
        (dossier / "bibliotheque.json").unlink()
        propre = dossier / "Locaux" / perdu.name
        propre.write_bytes(b"modele du jeu")
        depart_jeu["retouches"] = [{"id": "M1"}]
        self.donnee.write_text(json.dumps(depart_jeu), encoding="utf-8")
        recette.write_text(json.dumps(depart("ferme")), encoding="utf-8")
        self.assertFalse(unity.paysage(concept, self.jeu, neuf=False))
        self.assertEqual(json.loads(self.donnee.read_text(encoding="utf-8")), depart_jeu)
        self.assertEqual(perdu.read_bytes(), contenu)
        self.assertEqual(modifie.read_bytes(), b"version d'origine du projet")
        self.assertEqual(propre.read_bytes(), b"modele du jeu")
        lignes = json.loads((dossier / "bibliotheque.json").read_text(encoding="utf-8"))
        self.assertEqual({m["id"] for m in lignes["modeles"]}, cites(depart_jeu))

    def test_cache_du_lecteur_suit_la_recette_puis_le_jeu_et_ses_modeles(self):
        def cle():
            return unity.sources_compilation(self.jeu, False)

        origine = self.jeu / "Fabrique/Paysage.json"
        avant = cle()
        origine.parent.mkdir()
        origine.write_text(json.dumps(depart("ferme")), encoding="utf-8")
        self.assertNotEqual(cle(), avant)
        unity.paysage({}, self.jeu, neuf=False)
        installe = cle()
        origine.write_text("{}", encoding="utf-8")
        self.assertEqual(cle(), installe)
        self.donnee.write_text("{}", encoding="utf-8")
        retouche = cle()
        self.assertNotEqual(retouche, installe)
        propre = self.jeu / "Assets/Jeu/Paysage/Locaux/plante.fbx"
        propre.write_bytes(b"v1")
        local = cle()
        propre.write_bytes(b"v2")
        self.assertNotEqual(local, retouche)
        self.assertNotEqual(cle(), local)

    def test_reprise_apres_preparation_du_premier_projet(self):
        neuf = self.jeu / "parc"
        (neuf / "Fabrique").mkdir(parents=True)
        projet = chaine.Production(neuf)
        projet.concept = {"ambiance": {"palette": "ferme"}}

        def coupure(*_):
            (neuf / "ProjectSettings").mkdir()
            (neuf / "ProjectSettings/ProjectVersion.txt").write_text("essai", encoding="utf-8")
            raise OSError("interruption")

        with patch.object(unity, "preparer", side_effect=coupure), self.assertRaises(OSError):
            projet._compilation()
        with patch.object(unity, "preparer"), patch.object(chaine.references, "textes", return_value=["arrêt"]):
            with self.assertRaisesRegex(unity.Refus, "Interface"):
                projet._compilation()
        self.assertTrue((neuf / "Assets/Jeu/Donnees/Paysage.json").is_file())
        self.assertTrue(list((neuf / "Assets/Jeu/Paysage").glob("*.fbx")))

    def test_retrait_du_paysage_identique_a_la_recette_invalide_le_lecteur(self):
        unity.paysage({"ambiance": {"palette": "ferme"}}, self.jeu)
        origine = self.jeu / "Fabrique/Paysage.json"
        origine.parent.mkdir(exist_ok=True)
        origine.write_bytes(self.donnee.read_bytes())
        cle = unity.sources_compilation(self.jeu, False)
        self.donnee.unlink()
        self.assertNotEqual(cle, unity.sources_compilation(self.jeu, False))

    def test_refus_sans_abandonner_la_chaine(self):
        self.donnee.parent.mkdir(parents=True)
        self.donnee.write_text('{"poses":[{"m":"modele-introuvable"}]}', encoding="utf-8")
        with self.assertRaisesRegex(unity.Refus, "modele-introuvable"):
            unity.paysage({}, self.jeu, neuf=False)

    def test_deux_recettes_au_meme_contenu(self):
        import compositions
        conf = compositions.composition("tempere")
        self.assertFalse(compositions.defauts(conf))
        copie = dict(conf["recettes"][0], id="copie")
        conf["recettes"].append(copie)
        self.assertIn("même contenu", str(compositions.defauts(conf)))

    def test_station_sans_terre(self):
        self.assertFalse(unity.paysage({"ambiance": {"palette": "foret", "monde": {"dalle": True}}}, self.jeu))
        self.assertFalse(self.donnee.exists())


if __name__ == "__main__":
    unittest.main()
