import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

from usine import chaine, repository as moteur
from usine.commun import Refus, ecrire, lire


class RepositoryEngine(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        d = Path(self.tmp.name).resolve()
        f = d / "Fabrique"
        f.mkdir()
        ecrire(f / "concept.json", {"titre": "Le parc des étoiles"})
        self.terminees = set()
        self.p = SimpleNamespace(d=d, f=f, concept={}, etat={}, faite=self.terminees.__contains__)
        self.ressources = {
            "guide": dict(phase="concept", mode="obligatoire", version="a", fichiers=["guide.md"]),
            "kit-restauration": dict(phase="modeles", mode="conditionnel", version="b", fichiers=["kit.md"]),
            "framework": dict(phase="compilation", mode="herite", version="c", fichiers=["framework.cs"]),
        }
        self.preuve = "Fabrique/concept.json"
        self.note = "Le concept fixe une entrée visible avec une vedette et deux quartiers."
        self.exclusion = "Ce projet ne propose aucun service de restauration ou comptoir de vente."

    def traiter(self, n="guide", decision="applique", note=None, preuve=None):
        return moteur.traiter(self.p, n, decision, note or self.note,
                             preuve or (self.preuve if decision == "applique" else None), self.ressources)

    def exiger(self, phase):
        moteur.exiger(self.p, phase, self.ressources)

    def test_refus_oubli_et_exclusion_obligatoire(self):
        with self.assertRaisesRegex(Refus, "guide"):
            self.exiger("concept")
        with self.assertRaisesRegex(Refus, "Exclusion interdite"):
            self.traiter(decision="hors-perimetre")
        self.traiter()
        self.exiger("concept")
        with self.assertRaisesRegex(Refus, "kit-restauration"):
            self.exiger("modeles")

    def test_livraison_et_heritage(self):
        self.traiter()
        self.traiter("kit-restauration", "hors-perimetre", self.exclusion)
        with self.assertRaisesRegex(Refus, "framework"):
            self.exiger("livraison")
        self.terminees.add("compilation")
        self.exiger("livraison")
        self.terminees.clear()
        with self.assertRaises(Refus):
            self.exiger("livraison")

    def test_source_et_preuve_perimees(self):
        self.traiter()
        self.ressources["guide"]["version"] = "nouvelle"
        with self.assertRaisesRegex(Refus, "source modifiée"):
            self.exiger("concept")
        self.traiter()
        autre = self.p.f / "preuve.md"
        autre.write_text("Version choisie de la façade.", encoding="utf-8")
        self.traiter(preuve="Fabrique/preuve.md")
        autre.write_text("Version révisée.", encoding="utf-8")
        with self.assertRaisesRegex(Refus, "preuve modifiée"):
            self.exiger("concept")
        autre.unlink()
        with self.assertRaisesRegex(Refus, "preuve absente"):
            self.exiger("concept")

    def test_concept_et_declencheur_positif(self):
        self.traiter()
        self.traiter("kit-restauration", "hors-perimetre", self.exclusion)
        ecrire(self.p.f / "concept.json", {"titre": "Parc de la mer"})
        with self.assertRaisesRegex(Refus, "concept modifié"):
            self.exiger("concept")
        with self.assertRaisesRegex(Refus, "concept modifié"):
            self.exiger("modeles")
        self.p.concept = {"installations": [{"role": "food"}]}
        with self.assertRaisesRegex(Refus, "Exclusion interdite"):
            self.traiter("kit-restauration", "hors-perimetre", self.exclusion)

    def test_lot_atomique_et_notes_recopiees(self):
        lot = [dict(id="guide", decision="applique", note=self.note, preuve=self.preuve),
               dict(id="kit-restauration", decision="applique", note=self.note, preuve=self.preuve, retenus=["kit.md"])]
        invalide = lot + [dict(id="inconnu", decision="applique", note=self.note, preuve=self.preuve)]
        with self.assertRaises(Refus):
            moteur.traiter_lot(self.p, invalide, self.ressources)
        self.assertFalse((self.p.f / moteur.FICHE).exists())
        etats = moteur.traiter_lot(self.p, lot, self.ressources)
        self.assertEqual(etats["guide"], "justification recopiée")
        self.assertEqual(etats["kit-restauration"], "justification recopiée")

    def test_preuve_non_autoreferentielle(self):
        moteur.preparer(self.p, self.ressources)
        for preuve in ("../externe.md", "Fabrique/repository-engine.json",
                       "Fabrique/REPOSITORY.md", "Fabrique/manquante.md"):
            with self.subTest(preuve=preuve), self.assertRaises(Refus):
                self.traiter(preuve=preuve)

    def test_inventaire_recalcule(self):
        self.traiter()
        plan = lire(self.p.f / moteur.FICHE)
        plan["ressources"] = {}
        ecrire(self.p.f / moteur.FICHE, plan)
        self.ressources["nouveau-skill"] = dict(phase="concept", mode="conditionnel",
                                                version="d", fichiers=["nouveau.md"])
        with self.assertRaisesRegex(Refus, "nouveau-skill"):
            self.exiger("concept")
        self.assertIn("nouveau-skill", lire(self.p.f / moteur.FICHE)["ressources"])

    def test_selection_reelle_dans_une_famille(self):
        for chemins in (None, [], ["absent.md"], ["kit.md", "kit.md"]):
            with self.assertRaisesRegex(Refus, "Sélection"):
                moteur.traiter(self.p, "kit-restauration", "applique", self.note, self.preuve,
                               self.ressources, chemins)
        moteur.traiter(self.p, "kit-restauration", "applique", self.note, self.preuve,
                       self.ressources, ["kit.md"])
        self.exiger("modeles")

    def test_archive_figee(self):
        self.p.etat["paquet_fige"] = True
        self.exiger("livraison")
        self.assertFalse((self.p.f / moteur.FICHE).exists())

    def test_chaine_ne_passe_pas_meme_avec_cache(self):
        p = chaine.Production(self.p.d)
        with patch.object(moteur, "catalogue", return_value=self.ressources), patch.object(chaine.demarche, "exiger"), \
                patch.object(p, "faite", return_value=True), patch.object(p, "executer") as executer:
            with self.assertRaisesRegex(Refus, "Repository Engine"):
                p.produire("concept")
            executer.assert_not_called()


class CatalogueReel(unittest.TestCase):
    def test_decouverte_skill_ajoute_et_miroir(self):
        with tempfile.TemporaryDirectory() as t:
            racine = Path(t)
            self.assertEqual(moteur.groupes_skills(racine), {})
            for base in (moteur.RACINE_SKILLS, ".claude/skills"):
                f = racine / base / "nouveau-metier/SKILL.md"
                f.parent.mkdir(parents=True)
                f.write_text("Guide nouveau.", encoding="utf-8")
            groupes = moteur.groupes_skills(racine)
            self.assertEqual(list(groupes), ["nouveau-metier"])
            self.assertEqual(len(groupes["nouveau-metier"]), 2)

    def test_lecture_ciblee_ne_retire_aucun_test_ni_module(self):
        resultat = moteur.catalogue()
        validation = resultat["validation-equipe"]
        tests = {f for f in validation["fichiers"] if Path(f).name.startswith("test_")}
        unites = moteur.politique.unites("validation-equipe", validation["fichiers"])
        self.assertGreater(len(tests), 30)
        self.assertEqual(set(unites["tests-internes-fabrique"]), tests)
        self.assertEqual({f for groupe in unites.values() for f in groupe}, set(validation["fichiers"]))
        self.assertIn("README", unites)
        self.assertIn("controle_exemples", unites)
        self.assertEqual(validation["mode"], "obligatoire")
        outils = resultat["outils-usine"]["fichiers"]
        unites = moteur.politique.unites("outils-usine", outils)
        self.assertEqual({f for groupe in unites.values() for f in groupe}, set(outils))
        self.assertIn("carte", unites)
        self.assertIn("modeles", unites)
        self.assertEqual(len(unites["repository-engine"]), 3)
        nouveau = "IDLE_GAME_FACTORY/usine/nouveau_metier.py"
        self.assertEqual(moteur.politique.unites("outils-usine", [nouveau]), {"nouveau_metier": [nouveau]})

    def test_familles_du_depot_et_alias(self):
        resultat = moteur.catalogue()
        self.assertIn("skill-tycoon-repository-engine", resultat)
        for nom in ("skill-tycoon-accueil", "skill-tycoon-retour", "skill-tycoon-publicites",
                    "skill-tycoon-interface", "skill-tycoon-evenements", "skill-tycoon-boutique", "guide-commerce"):
            self.assertEqual((resultat[nom]["phase"], resultat[nom]["mode"]), ("concept", "obligatoire"), nom)
        self.assertIn("guide-niveau-attendu", resultat)
        self.assertIn("kit-paysage", resultat)
        self.assertIn("catalogue-agents", resultat)
        self.assertIn("registre-bugs", resultat)
        self.assertIn("references-visuelles", resultat)
        self.assertTrue(any("Packages/" in f for f in resultat["framework"]["fichiers"]))
        self.assertEqual(len([n for n in resultat if n == "skill-tycoon-accueil"]), 1)
        self.assertGreaterEqual(len(resultat["skill-tycoon-accueil"]["fichiers"]), 2)


if __name__ == "__main__":
    unittest.main()
