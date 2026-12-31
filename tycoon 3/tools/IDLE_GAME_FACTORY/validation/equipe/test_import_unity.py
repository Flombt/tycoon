"""Le journal de l'éditeur prime même quand Unity a renvoyé un code de succès."""
import contextlib
import io
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from validation.unity import lancer
from validation.parkings import lancer as parkings
from usine.commun import ecrire, lire


class ImportUnity(unittest.TestCase):
    def test_journal_et_retour_de_l_editeur(self):
        with tempfile.TemporaryDirectory() as temporaire:
            racine = Path(temporaire)
            jeu = racine / "jeu"
            for fichier in lancer.references("entree", [1]):
                p = jeu / fichier
                p.parent.mkdir(parents=True, exist_ok=True)
                p.write_bytes(b"temoin")
            (jeu / lancer.VERSION).write_text("m_EditorVersion: 6000.2\n", encoding="utf-8")
            ecrire(jeu / lancer.SITE, dict(facilities=[dict(id="entree", role="entrance", levels=[{}])]))
            niveau = dict(niveau=1, importValide=True, image="n1-vue.png", passages=[dict(intersections=0)],
                          rejeu=dict(sortiesTerminees=1, visitesAttendues=1))

            def simuler_unity(args, **kwargs):
                journal = Path(args[args.index("-logFile") + 1])
                journal.write_text("Import\n" + "Quaternion To Matrix conversion failed\n" * nb, encoding="utf-8")
                ecrire(journal.parent / "resultat.json", dict(versionUnity="6000.2", graphique="D3D11", niveaux=[niveau]))
                (journal.parent / niveau["image"]).write_bytes(b"\x89PNG\r\n\x1a\n")
                return subprocess.CompletedProcess(args, code)

            for nb, code, attendu in [(0, 0, 0), (1, 0, 1), (10, 0, 1), (0, 1, 1), (1, 2, 2), (0, 9, 2)]:
                sortie = racine / f"sortie-{nb}-{code}"
                with (self.subTest(nb=nb, code=code),
                      patch.object(lancer.unity, "editeur", return_value="simulation"),
                      patch.object(lancer.subprocess, "run", side_effect=simuler_unity),
                      contextlib.redirect_stdout(io.StringIO()), contextlib.redirect_stderr(io.StringIO())):
                    self.assertEqual(lancer.audit(jeu, sortie, "entree", [1], 137), attendu)
                    preuve = lire(sortie / "provenance.json")
                    self.assertEqual(preuve["avertissementsRotation"], nb)
                    self.assertEqual(preuve["codeUnity"], code)


class ImportParking(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.jeu, self.sortie = Path(temp.name) / "jeu", Path(temp.name) / "essai"
        self.site = dict(id="coteau", parking=dict(levels=[dict(places=[{}] * n) for n in range(1, 11)]))
        ecrire(self.jeu / parkings.SITE, self.site)
        self.modele = self.jeu / "Assets/Jeu/Modeles"
        self.modele.mkdir(parents=True)
        for n in range(1, 11):
            (self.modele / f"parking_{n}.fbx").write_bytes(bytes([n]))
        (self.modele / "parking_1.fbx.meta").write_text("import local", encoding="utf-8")
        for fichier in ("package.json", "Core/ParkSession.cs", "Core/ParkSession.Traffic.cs", "Editor/ParkImport.cs"):
            p = self.jeu / parkings.unity.PAQUET / fichier
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_bytes(b"version embarquee")
        ecrire(self.jeu / "Packages/manifest.json", {})
        (self.jeu / "ProjectSettings").mkdir()
        (self.jeu / parkings.VERSION).write_text("m_EditorVersion: 6000.2\n", encoding="utf-8")

    @staticmethod
    def rapport(niveaux):
        temoins = dict(temoinSol=True, temoinMur=True, temoinRoues=True)
        return dict(versionUnity="6000.2", **temoins, paliers=[
            dict(parking="coteau", niveau=n, places=n, voitures=8, triangles=50, posesVoiture=8, appuisVoiture=8,
                 posesMarcheur=12, appuisMarcheur=12, sondesRoues=30, appuisRoues=30, horsRueRoues=2,
                 ecartMinimal=.04, ecartRoueMax=.11, ecartFicheM=-.03, defauts=[], **temoins) for n in niveaux])

    def test_jeu_copie_sans_regeneration_et_sans_modifier_les_sources(self):
        def simuler_unity(args, **kwargs):
            self.assertEqual(args[args.index("-essai-niveaux") + 1], "1,2,3,4,5,6,7,8,9,10")
            copie = Path(args[args.index("-projectPath") + 1])
            self.assertEqual((copie / parkings.unity.PAQUET / "Core/ParkSession.cs").read_bytes(), b"version embarquee")
            self.assertEqual((copie / "Assets/Essai/coteau.json").read_bytes(), (self.jeu / parkings.SITE).read_bytes())
            for f in self.modele.iterdir():
                self.assertEqual((copie / "Assets/Jeu/Modeles/coteau" / f.name).read_bytes(), f.read_bytes())
            ecrire(self.sortie / "resultat.json", self.rapport(range(1, 11)))
            return subprocess.CompletedProcess(args, 0)

        with (patch.object(parkings.unity, "editeur", return_value="simulation"),
              patch.object(parkings.unity, "preparer", side_effect=AssertionError),
              patch.object(parkings, "fabriquer", side_effect=AssertionError),
              patch.object(parkings.subprocess, "run", side_effect=simuler_unity),
              contextlib.redirect_stdout(io.StringIO())):
            self.assertEqual(parkings.essayer(None, None, None, self.sortie, self.jeu), 0)
        preuve = lire(self.sortie / "provenance.json")
        self.assertEqual(preuve["entrees"][parkings.SITE], parkings.digest(self.jeu / parkings.SITE))
        self.assertEqual(preuve["niveaux"], list(range(1, 11)))
        self.assertFalse((self.jeu / "Assets/Editor").exists())

    def test_refus_jeu_incomplet_ou_melange_avec_le_catalogue(self):
        with patch.object(parkings.unity, "editeur", side_effect=AssertionError):
            for refs, taille, niveaux, sortie in ((["vegetalise/verger"], None, None, self.sortie),
                                                  (None, "compact", None, self.sortie),
                                                  (None, None, [1, 1], self.sortie),
                                                  (None, None, [1], self.jeu / "essai")):
                with self.assertRaises(ValueError):
                    parkings.essayer(refs, niveaux, taille, sortie, self.jeu)
            ecrire(self.jeu / "Assets/Jeu/Donnees/Site.json", dict(self.site, id="autre"))
            with self.assertRaisesRegex(ValueError, "site importé"):
                parkings.essayer(None, None, None, self.sortie, self.jeu)
            (self.modele / "parking_8.fbx").unlink()
            with self.assertRaisesRegex(ValueError, "parking_8.fbx"):
                parkings.essayer(None, None, None, self.sortie, self.jeu)
            (self.jeu / parkings.unity.PAQUET / "Core/ParkSession.cs").unlink()
            with self.assertRaisesRegex(ValueError, "ParkSession.cs"):
                parkings.essayer(None, [1], None, self.sortie, self.jeu)

    def test_refus_modele_perime_et_controle_interrompu(self):
        modele = self.modele / "parking_1.fbx"
        ecrire(self.jeu / "Fabrique/modeles.json",
               dict(parking=dict(sorties={modele.relative_to(self.jeu).as_posix(): parkings.digest(modele)})))
        modele.write_bytes(b"modifie")
        with self.assertRaisesRegex(ValueError, "registre"):
            parkings.copier_jeu(self.jeu, [1], self.sortie)
        modele.write_bytes(bytes([1]))

        def simuler_unity(args, **kwargs):
            ecrire(self.sortie / "resultat.json", self.rapport([1]))
            modele.write_bytes(b"apres")
            return subprocess.CompletedProcess(args, 0)

        with (patch.object(parkings.unity, "editeur", return_value="simulation"),
              patch.object(parkings.subprocess, "run", side_effect=simuler_unity),
              self.assertRaisesRegex(ValueError, "modifié pendant")):
            parkings.essayer(None, [1], None, self.sortie, self.jeu)

    def test_temoins_et_quatre_appuis_indispensables_a_chaque_palier(self):
        attendus = {("coteau", 1), ("coteau", 2)}
        with contextlib.redirect_stdout(io.StringIO()):
            for changement in (dict(temoinRoues=False), dict(temoinSol=False), dict(temoinMur=False),
                               dict(appuisRoues=29), dict(horsRueRoues=1), dict(appuisMarcheur=11),
                               dict(ecartRoueMax=.21), dict(ecartRoueMax=float("nan")), dict(ecartMinimal=-.01),
                               dict(ecartFicheM=.01), dict(defauts=["carrosserie"])):
                r = self.rapport([1, 2])
                r["paliers"][1].update(changement)
                with self.subTest(changement=changement):
                    self.assertNotEqual(parkings.verifier(r, attendus, 0), 0)
            self.assertEqual(parkings.verifier(self.rapport([1, 2]), attendus, 1), 1)
            self.assertEqual(parkings.verifier(dict(self.rapport([1, 2]), temoinRoues=False), attendus, 0), 1)
            for niveaux in ([1], [1, 2, 2], [1, 3]):
                with self.assertRaises(ValueError):
                    parkings.verifier(self.rapport(niveaux), attendus, 0)


if __name__ == "__main__":
    unittest.main()
