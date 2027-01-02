"""Preuves de publication sur un dépôt temporaire, sans écrire sur GitHub."""
from contextlib import redirect_stdout
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import equipe, garde_git as garde, skills


class Suivi(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.appel("init", "-q", "-b", "main")
        self.appel("remote", "add", "origin", "https://github.com/Flombt/tycoon.git")
        self.fichier("base.md", "déjà présent")
        self.base = self.commit()
        self.fichier("parc.cs", "amélioration")
        self.fiche(["parc.cs"])
        self.lot = self.commit()
        self.distant = self.base
        # Rediriger les commandes vers le dépôt temporaire et simuler le réseau seul.
        run = subprocess.run

        def local(cmd, **kwargs):
            if cmd[:2] == ["git", "ls-remote"]:
                ref = "refs/heads/main"
                sortie = f"{self.distant}\t{ref}\n".encode() if cmd[-1] == ref else b""
                return subprocess.CompletedProcess(cmd, 0, stdout=sortie)
            return run(cmd, **{"cwd": self.root, **kwargs})

        simu = patch.object(garde.subprocess, "run", local)
        simu.start()
        self.addCleanup(simu.stop)

    def appel(self, *args):
        return subprocess.run(["git", "-c", "user.name=Test", "-c", "user.email=test@localhost",
                               "-c", "commit.gpgsign=false", *args], cwd=self.root, check=True,
                              capture_output=True, timeout=15).stdout

    def fichier(self, nom, s):
        p = self.root / nom
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(s, encoding="utf-8")

    def commit(self):
        self.appel("add", "--all")
        self.appel("commit", "-qm", "avancée")
        return self.appel("rev-parse", "HEAD").decode().strip()

    def fiche(self, fichiers, **plus):
        self.fichier(garde.TACHES + "parc.json",
                     json.dumps(dict(titre="Ouverture", controle="Essai", livrables=fichiers, **plus)))

    def test_manquante_local_puis_publication_et_avance(self):
        with self.assertRaisesRegex(ValueError, "absente"):
            garde.fiche("parc", self.base)
        sortie = io.StringIO()
        with redirect_stdout(sortie):
            garde.tache("parc", self.lot)
            with self.assertRaisesRegex(ValueError, "non confirmée"):
                garde.tache("parc", self.lot, True)
            self.assertNotIn("Publication confirmée", sortie.getvalue())
            self.distant = self.lot
            garde.tache("parc", self.lot, True)
            self.fichier("suite.md", "autre opération")
            self.distant = self.commit()
            garde.tache("parc", self.lot, True)
        self.assertEqual(sortie.getvalue().count("Publication confirmée"), 2)
        self.assertIn(self.distant, sortie.getvalue())

    def test_fiche_sans_travail_ou_chemin_faux(self):
        self.fiche(["base.md", "absent.cs"])
        with self.assertRaisesRegex(ValueError, "non réalisés"):
            garde.verifier_fiches(self.commit())
        self.fiche(["parc.cs"], origine=self.lot)
        garde.verifier_fiches(self.commit())
        self.fiche(["parc.cs"], origine="0" * 40)
        with self.assertRaisesRegex(ValueError, "hors historique"):
            garde.verifier_fiches(self.commit())

    def test_mauvais_depot_ou_branche(self):
        self.distant = self.lot
        with redirect_stdout(io.StringIO()):
            with self.assertRaisesRegex(ValueError, "absente"):
                garde.tache("parc", self.lot, True, "autre-branche")
            self.appel("remote", "set-url", "origin", "https://github.com/Autre/tycoon.git")
            with self.assertRaisesRegex(ValueError, "Flombt"):
                garde.tache("parc", self.lot, True)

    def test_fiche_creee_pendant_une_fusion(self):
        self.appel("checkout", "-qb", "ajout")
        self.fichier("deco.cs", "décor")
        self.commit()
        self.appel("checkout", "-q", "main")
        self.appel("merge", "--no-ff", "--no-commit", "ajout")
        self.fiche(["inexistant.cs"])
        with self.assertRaisesRegex(ValueError, "non réalisés"):
            garde.verifier_fiches(self.commit())

    def test_declencheurs(self):
        for mission in ("commit", "push", "publication"):
            noms = [n for _, groupe in equipe.plan(mission, 2) for n in groupe]
            self.assertEqual(noms.count("suivi-publication"), 1)
        self.assertIn("suivi-publication", equipe.LECTEURS)
        self.assertIn("tycoon-publication", skills.trouver())
        for nom in ("AGENTS.md", "CLAUDE.md", "MEMOIRE.md"):
            regles = (equipe.depot() / nom).read_text(encoding="utf-8")
            self.assertIn("tycoon-publication", regles)
            self.assertIn("suivi-publication", regles)


if __name__ == "__main__":
    unittest.main()
