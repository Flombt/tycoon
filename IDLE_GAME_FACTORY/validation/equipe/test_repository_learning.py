import json
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

from usine import audit, chaine, repository, repository_learning as moteur
from usine.commun import Refus, ecrire, lire


NOTE = "Le lecteur indépendant a examiné les constats et confirme cette décision pour la production."
MOTIF = "Le premier essai échoue puis réussit après correction de la cause commune observée."


class RepositoryLearning(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.racine = Path(tmp.name).resolve()
        d = self.racine / "jeu-prive"
        f = d / "Fabrique"
        f.mkdir(parents=True)
        self.p = SimpleNamespace(d=d, f=f, etat={"repository_engine":3}, faite=lambda _: True)
        ecrire(f / "demande.json", dict(repository_engine=3, lot_repository="a"*32,
                                       demande="Projet privé, contact personne@example.com"))
        ecrire(f / "concept.json", {"theme":"verger"})
        ecrire(f / "audit.json", audit.base())
        self.ressources = {"outil-test":dict(version="b"*64, phase="concept", mode="obligatoire", fichiers=["x"])}

    def journal(self, *lignes):
        (self.p.f / "historique.jsonl").write_text("\n".join(json.dumps(q) for q in lignes)+"\n", encoding="utf-8")

    def observation(self):
        o = dict(id="retard", domaine="carte", statut="ouvert", **{k: NOTE for k in audit.RUBRIQUES})
        a = audit.base()
        a["observations"].append(o)
        ecrire(self.p.f / "audit.json", a)
        return a

    def revue(self, decision="jeu-seul", **champs):
        v = moteur.collecter(self.p)
        return dict(schema=3, empreinte=v["empreinte"], profil="qa-capitalisation",
                    independant=True, synthese=NOTE, decisions=[
                        dict(id=n, decision=decision, motif=MOTIF, **champs) for n in v["signaux"]])

    def valider(self, revue=None):
        f = self.p.f / "avis.json"
        ecrire(f, revue if revue is not None else self.revue())
        return moteur.valider(self.p, f, self.racine)

    def test_creation_vide_et_refus_reel(self):
        self.assertEqual(moteur.collecter(self.p)["signaux"], {})
        with self.assertRaises(Refus):
            repository.exiger(self.p, "concept", self.ressources)
        self.assertEqual(len(moteur.collecter(self.p)["signaux"]), 1)
        with self.assertRaises(Refus):
            repository.exiger(self.p, "concept", self.ressources)
        a = moteur.collecter(self.p)
        self.assertEqual(next(iter(a["signaux"].values()))["nombre"], 2)
        self.assertEqual(moteur.collecter(self.p), a)

    def test_journal_repetition_et_audit_mis_a_jour(self):
        a = self.observation()
        q = dict(etape="carte", statut="à corriger", titre="Ajustement", defauts=["Accès fermé"])
        self.journal(q, q, dict(etape="carte", statut="faite"))
        before = moteur.collecter(self.p)
        self.assertEqual(sorted(v["nombre"] for v in before["signaux"].values()), [1,2])
        a["observations"][0]["statut"] = "vérifié"
        ecrire(self.p.f / "audit.json", a)
        after = moteur.collecter(self.p)
        self.assertEqual(set(before["signaux"]), set(after["signaux"]))
        self.assertNotEqual(before["empreinte"], after["empreinte"])

    def test_journal_incomplet_et_auto_refus_ignore(self):
        q = dict(etape="livraison", statut="à corriger", titre="Capitalisation V3 : revue requise")
        self.journal(q)
        self.assertFalse(moteur.collecter(self.p)["signaux"])
        with (self.p.f / "historique.jsonl").open("ab") as flux:
            flux.write(b"{incomplet")
        self.assertEqual(next(iter(moteur.collecter(self.p)["signaux"].values()))["type"], "journal")

    def test_revue_incomplete_et_independance(self):
        self.observation()
        v = self.revue()
        v["independant"] = False
        with self.assertRaisesRegex(Refus, "revue à compléter"):
            self.valider(v)
        v["independant"] = True
        v["decisions"] = []
        with self.assertRaisesRegex(Refus, "chaque signal"):
            self.valider(v)
        self.valider()
        moteur.exiger(self.p, self.racine)
        ecrire(self.p.f / "concept.json", {"theme":"autre"})
        with self.assertRaisesRegex(Refus, "revue requise"):
            moteur.exiger(self.p, self.racine)

    def test_gabarit_ne_valide_pas_et_preserve(self):
        p = moteur.gabarit(self.p)
        with self.assertRaises(Refus):
            moteur.valider(self.p, p, self.racine)
        with self.assertRaisesRegex(Refus, "déjà présente"):
            moteur.gabarit(self.p)
        self.assertFalse((self.p.f / moteur.ATTESTATION).exists())

    def test_amelioration_commune_et_preuves_perimees(self):
        self.observation()
        source = "IDLE_GAME_FACTORY/usine/exemple.py"
        test = "IDLE_GAME_FACTORY/validation/equipe/test_exemple.py"
        for nom, texte in ((source, "def corriger(): return True\n"), (test, "def test_correction(): pass\n")):
            f = self.racine / nom
            f.parent.mkdir(parents=True, exist_ok=True)
            f.write_text(texte, encoding="utf-8")
        ecrire(self.racine / "IDLE_GAME_FACTORY/defauts.json",
               {"defauts":[dict(vu="Cause commune", cause=NOTE, prevention=MOTIF, controle=NOTE, source=source)]})
        for nom, resultat, sha in (("avant.json","echec","0"*64),
                                    ("apres.json","reussite",repository._sha(self.racine/source))):
            ecrire(self.p.f / nom, dict(test=test, repere="test_correction", resultat=resultat,
                                        source_sha256=sha, extrait="Témoin ciblé du défaut"))
        v = self.revue("amelioration-commune", defaut="Cause commune", test=test, test_repere="test_correction",
                       avant="Fabrique/avant.json", apres="Fabrique/apres.json")
        self.valider(v)
        moteur.exiger(self.p, self.racine)
        (self.racine / source).write_text("def corriger(): return False\n", encoding="utf-8")
        with self.assertRaisesRegex(Refus, "source commune actuelle"):
            moteur.exiger(self.p, self.racine)

    def test_retour_public_anonyme_et_integration_idempotente(self):
        moteur.noter_couverture(self.p, "concept", self.ressources, {"outil-test":"à traiter"})
        self.observation()
        self.valider()
        q = moteur.finaliser(self.p, self.racine)
        self.assertNotIn("personne", json.dumps(q))
        self.assertNotIn("retard", json.dumps(q))
        self.assertEqual(q["signaux"]["audit"], 1)
        f = moteur.integrer(self.p, self.racine)
        self.assertEqual(moteur.integrer(self.p, self.racine), f)
        self.assertEqual(len(list(f.parent.glob("retour-*.json"))), 1)
        stats = moteur.priorites(self.p, self.ressources, self.racine)
        self.assertEqual(stats["outil-test"], [{"a"*32},1])
        moteur.enregistrer_retour(dict(q, lot="d"*32), self.racine)
        self.assertEqual(moteur.priorites(self.p, self.ressources, self.racine)["outil-test"], [{"a"*32,"d"*32},2])
        self.ressources["outil-test"]["version"] = "c"*64
        self.assertEqual(moteur.priorites(self.p, self.ressources, self.racine), {})
        q["note"] = "private"
        with self.assertRaises(ValueError):
            moteur.verifier_retour(q)

    def test_fermeture_vide_et_archive(self):
        self.valider()
        self.assertEqual(moteur.finaliser(self.p, self.racine)["signaux"], dict.fromkeys(moteur.TYPES,0))
        self.p.faite = lambda _: False
        with self.assertRaisesRegex(Refus, "livraison non attestée"):
            moteur.integrer(self.p, self.racine)
        self.p.etat["paquet_fige"] = True
        self.assertIsNone(moteur.exiger(self.p, self.racine))

    def test_marqueur_perdu_et_livraison_bloquee(self):
        p = chaine.Production(self.p.d)
        with patch.object(chaine.economie, "reprise_circulation", return_value=False), \
                patch.object(chaine.demarche, "exiger"), patch.object(repository, "exiger"), \
                patch.object(chaine.unity, "compiler") as compiler:
            with self.assertRaisesRegex(Refus, "Capitalisation V3"):
                p._livraison()
            compiler.assert_not_called()
        ecrire(self.p.f / "demande.json", {})
        with self.assertRaisesRegex(Refus, "marqueur de création perdu"):
            moteur.actif(self.p)

    def test_integration_automatique_et_local_persistant(self):
        from contextlib import nullcontext
        from usine import lots
        ecrire(self.p.f / "etat.json", {"etapes": {}, "repository_engine": 3})
        self.valider()
        p = chaine.Production(self.p.d)
        with patch.object(lots, "production", side_effect=lambda _: nullcontext()), \
                patch.object(chaine, "Verrou", side_effect=lambda _: nullcontext()), \
                patch.object(p, "_produire_verrouille"), patch.object(p, "faite", return_value=True), \
                patch.object(moteur, "enregistrer_retour", return_value=Path("retour.json")) as integrer:
            p.produire()
            integrer.assert_called_once()
            integrer.reset_mock()
            p.produire(partager_retour=False)
            p.produire()
            integrer.assert_not_called()
            self.assertFalse(lire(self.p.f / "etat.json")["repository_partage"])

    def test_retour_different_necrase_pas(self):
        self.valider()
        f = moteur.integrer(self.p, self.racine)
        initial = f.read_bytes()
        q = lire(f)
        q["signaux"]["audit"] = 1
        q["decisions"]["jeu-seul"] = 1
        with self.assertRaisesRegex(Refus, "déjà intégré différent"):
            moteur.enregistrer_retour(q, self.racine)
        self.assertEqual(f.read_bytes(), initial)

    def test_deja_couvert_fiche_modifiee(self):
        self.observation()
        chemin = self.racine / "IDLE_GAME_FACTORY/defauts.json"
        q = {"defauts": [dict(vu="Cause commune", prevention=NOTE)]}
        ecrire(chemin, q)
        self.valider(self.revue("deja-couvert", defaut="Cause commune"))
        moteur.exiger(self.p, self.racine)
        q["defauts"][0]["prevention"] = "Précision nouvelle"
        ecrire(chemin, q)
        with self.assertRaisesRegex(Refus, "preuves modifiées"):
            moteur.exiger(self.p, self.racine)

    def test_nouveau_initialise_la_v3_sans_simulation(self):
        d = chaine.nouveau("test-v3", "Un jeu de verger original", self.racine)
        p = chaine.Production(d)
        self.assertTrue(moteur.actif(p))
        self.assertTrue((p.f / moteur.PRIORITES).is_file())
        self.assertEqual(lire(p.f / moteur.FICHE)["signaux"], {})
        self.assertFalse((p.f / "etat.json").exists())
        ecrire(p.f / "demande.json", {})
        with self.assertRaisesRegex(Refus, "marqueur de création perdu"):
            moteur.actif(p)

    def test_retours_existants_valides(self):
        dossier = Path(moteur.IDLE) / moteur.PARTAGES
        for f in dossier.glob("retour-*.json"):
            d = moteur.verifier_retour(lire(f))
            self.assertEqual(f.name, "retour-" + d["lot"] + ".json")


if __name__ == "__main__":
    unittest.main()

