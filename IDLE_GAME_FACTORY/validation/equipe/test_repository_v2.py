import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

from usine import chaine, repository as moteur, repository_policy as politique
from usine.commun import Refus, ecrire, lire


NOTE = "Le parc reprend les accès continus et vérifie leur implantation avant la revue."
EXCLUSION = "Cette partie du catalogue concerne un outil absent des installations prévues pour ce parc."


class RepositoryV2(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        d = Path(self.tmp.name).resolve()
        f = d / "Fabrique"
        f.mkdir()
        ecrire(f / "concept.json", {"theme": "ferme", "titre": "Le verger"})
        self.p = SimpleNamespace(d=d, f=f, concept={"theme": "ferme"}, etat={}, faite=lambda _: False)
        self.preuve = "Fabrique/choix.json"
        ecrire(d / self.preuve, {"choix": {"plan": "terrasses"}, "autre": 5})
        self.r = {"outils-usine": dict(mode="obligatoire", phase="concept", version="a",
                                      fichiers=["IDLE_GAME_FACTORY/usine/carte.py", "IDLE_GAME_FACTORY/usine/audio.py"])}
        self.retenus = [self.r["outils-usine"]["fichiers"][0]]
        self.ecartes = [dict(unites=["audio"], raison=EXCLUSION)]

    def valider(self, **kw):
        arguments = dict(p=self.p, identifiant="outils-usine", decision="applique", note=NOTE,
                         preuve=self.preuve, ressources=self.r, retenus=self.retenus,
                         ecartes=self.ecartes, repere="/choix")
        return moteur.traiter(**(arguments | kw))

    def test_partition_exhaustive_et_nouveau_membre(self):
        with self.assertRaisesRegex(Refus, "unités non traitées"):
            self.valider(ecartes=[])
        for ecartes in ([dict(unites=["carte"], raison=EXCLUSION)],
                        [dict(unites=["inconnu"], raison=EXCLUSION)],
                        [dict(unites=["audio", "audio"], raison=EXCLUSION)]):
            with self.assertRaisesRegex(Refus, "unité inconnue"):
                self.valider(ecartes=ecartes)
        self.valider()
        moteur.exiger(self.p, "concept", self.r)
        self.r["outils-usine"]["fichiers"].append("IDLE_GAME_FACTORY/usine/nouveau.py")
        self.r["outils-usine"]["version"] = "b"
        with self.assertRaisesRegex(Refus, "source modifiée"):
            moteur.exiger(self.p, "livraison", self.r)
        with self.assertRaisesRegex(Refus, "nouveau"):
            self.valider()

    def test_chemin_impose_ne_peut_pas_etre_remplace(self):
        r = {"mecaniques": dict(mode="obligatoire", phase="concept", version="b",
                                fichiers=["IDLE_GAME_FACTORY/mecaniques/README.md",
                                          "IDLE_GAME_FACTORY/mecaniques/reperes.json"])}
        with self.assertRaisesRegex(Refus, "chemins requis"):
            moteur.traiter(self.p, "mecaniques", "applique", NOTE, self.preuve, r,
                           ["IDLE_GAME_FACTORY/mecaniques/reperes.json"])

    def test_repere_precis_et_contexte_canonique(self):
        self.valider()
        ecrire(self.p.d / self.preuve, {"autre": 90, "choix": {"plan": "terrasses"}})
        (self.p.f / "concept.json").write_text('{"titre":"Le verger","theme":"ferme"}', encoding="utf-8")
        moteur.exiger(self.p, "concept", self.r)
        ecrire(self.p.d / self.preuve, {"choix": {"plan": "orbital"}, "autre": 90})
        with self.assertRaisesRegex(Refus, "preuve modifiée"):
            moteur.exiger(self.p, "concept", self.r)
        for repere in ("/absent", "/choix/0", "choix"):
            with self.assertRaisesRegex(Refus, "Preuve d'application invalide"):
                self.valider(repere=repere)

    def test_themes_typés_et_demande_explicite(self):
        self.p.concept = {"theme": "parc terrestre", "ambiance": {"monde": {"eau": True}}}
        ecrire(self.p.f / "demande.json", {"demande": "Crée un tycoon mobile, Windows uniquement, pas de montage."})
        self.assertEqual(politique.themes(self.p), {})
        self.p.concept = {"installations": [{"role": "drink", "decor3d": "riviere", "mode": "circuit"}],
                          "titre": "Gare des monts"}
        ecrire(self.p.f / "demande.json", {"demande": "Version Android APK demandée."})
        self.assertEqual(set(politique.themes(self.p)), {"eau", "restauration", "circuit", "reseau", "mobile"})
        self.p.concept = {"theme": "studio de cinéma", "univers": "Un décor spatial"}
        ecrire(self.p.f / "demande.json", {"demande": "Ne publie pas sur GitHub, sans montage."})
        self.assertEqual(politique.themes(self.p), {})

    def test_gabarit_non_validant_et_preserve(self):
        fichier = moteur.gabarit(self.p, "concept", self.r)
        lot = lire(fichier)
        self.assertEqual(lot[0]["id"], "outils-usine")
        self.assertEqual(set(lot[0]["ecartes"][0]["unites"]), {"audio", "carte"})
        with self.assertRaises(Refus):
            moteur.traiter_lot(self.p, lot, self.r)
        with self.assertRaisesRegex(Refus, "Gabarit déjà présent"):
            moteur.gabarit(self.p, "concept", self.r)
        self.assertFalse((self.p.f / moteur.FICHE).exists())

    def test_gabarit_ancien_choix_malforme(self):
        ecrire(self.p.f / moteur.FICHE, {"decisions": {"outils-usine": 42}})
        lot = lire(moteur.gabarit(self.p, "concept", self.r))
        self.assertEqual(lot[0]["retenus"], [])
        self.assertEqual(set(lot[0]["ecartes"][0]["unites"]), {"audio", "carte"})

    def test_selection_refusee_hors_famille(self):
        n = "skill-tycoon-initiative"
        r = {n: dict(mode="obligatoire", phase="concept", version="a", fichiers=["skill.md"])}
        with self.assertRaisesRegex(Refus, "Sélection hors catalogue"):
            moteur.traiter(self.p, n, "applique", NOTE, self.preuve, r, 42)

    def test_import_demarche_et_repere_stable(self):
        n = "skill-tycoon-initiative"
        r = {n: dict(mode="obligatoire", phase="concept", version="a", fichiers=["skill.md"])}
        ecrire(self.p.f / "demarche.json", {"regles": {"tycoon-initiative": NOTE}, "autre": 1})
        self.assertEqual(moteur.importer_demarche(self.p, r)[n], "appliqué")
        ecrire(self.p.f / "demarche.json", {"regles": {"tycoon-initiative": NOTE}, "autre": 2})
        moteur.exiger(self.p, "concept", r)
        with self.assertRaisesRegex(Refus, "Aucun nouveau témoin"):
            moteur.importer_demarche(self.p, r)

    def test_bilan_sans_notes_et_comparaison_stable(self):
        self.valider()
        ancien = self.p.f / "avant.json"
        b = lire(self.p.f / moteur.BILAN)
        ecrire(ancien, b)
        self.assertNotIn("note", str(b))
        f = b["familles"]["outils-usine"]
        self.assertEqual((f["unites"], f["retenues"], f["ecartees"]), (2, 1, 1))
        moteur.preparer(self.p, self.r)
        self.assertIn("Périmètre comparable : 1", moteur.comparer(ancien, self.p.f / moteur.BILAN))
        self.r["outils-usine"]["version"] = "nouvelle"
        moteur.preparer(self.p, self.r)
        texte = moteur.comparer(ancien, self.p.f / moteur.BILAN)
        self.assertIn("Périmètre comparable : 0", texte)
        self.assertIn("Non comparables", texte)

    def test_livraison_directe_bloquee_avant_compilation(self):
        p = chaine.Production(self.p.d)
        with patch.object(moteur, "catalogue", return_value=self.r), \
                patch.object(chaine.economie, "reprise_circulation", return_value=False), \
                patch.object(chaine.demarche, "exiger"), patch.object(chaine.unity, "compiler") as compiler:
            with self.assertRaisesRegex(Refus, "Repository Engine"):
                p._livraison()
            compiler.assert_not_called()
        self.assertFalse((self.p.d / "Jouer.cmd").exists())


if __name__ == "__main__":
    unittest.main()
