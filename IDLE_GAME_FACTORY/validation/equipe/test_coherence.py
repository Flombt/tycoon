"""Contrôles sur copies temporaires, sans toucher à l’index de travail."""
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import coherence


CONFLIT = "\n".join(("<" * 7 + " HEAD", "gauche", "|" * 7 + " base", "origine",
                      "=" * 7, "droite", ">" * 7 + " ajout"))


class Coherence(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.racine = Path(temp.name) / "Kit à vérifier"
        self.racine.mkdir()

    def source(self, nom, contenu):
        p = self.racine / nom
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(contenu, encoding="utf-8-sig")

    def test_sans_git(self):
        self.source("README.md", "Titre\n=======\n\n```diff\n" + CONFLIT + "\n```")
        self.source("IDLE_GAME_FACTORY/validation/test_exemple.py", f"exemple = {CONFLIT!r}")
        self.source("IDLE_GAME_FACTORY/usine/exemple.py", "# exemple\n" + CONFLIT)
        self.source("MEMOIRE.md", CONFLIT)
        erreurs = coherence.verifier(self.racine)
        self.assertEqual(len(erreurs), 2, erreurs)
        self.assertIn("exemple.py:2", erreurs[0])
        self.assertIn("MEMOIRE.md:1", erreurs[1])

    def test_caches_jeux_et_partiels_ignores(self):
        for nom in ("Futurs_jeux/prive/notes.md", "MOBILE_TYCOON_FRAMEWORK/Library/note.md",
                    "IDLE_GAME_FACTORY/usine/__pycache__/x.py", "Autre/notes.md", ".codex/historique.md"):
            self.source(nom, CONFLIT)
        self.source("CLAUDE.md", "traduction " + CONFLIT)
        self.assertEqual(coherence.verifier(self.racine), [])

    def test_meme_role_dans_les_deux_outils_et_doublons_internes(self):
        claude = "---\nname: 'visiteurs'\ndescription: Flux\n---\n"
        codex = 'name = "visiteurs" # équipe\n'
        self.source(".claude/agents/visiteurs.md", claude)
        self.source(".codex/agents/visiteurs.toml", codex)
        self.assertEqual(coherence.verifier(self.racine), [])
        self.source(".claude/agents/archive/autre.md", claude)
        self.source(".codex/agents/autre.toml", codex)
        erreurs = coherence.verifier(self.racine)
        self.assertEqual(len(erreurs), 2, erreurs)
        self.assertTrue(all("Rôle en double · visiteurs" in e for e in erreurs))

    @unittest.skipUnless(shutil.which("git"), "sans Git")
    def test_index_non_fusionne_et_casse_meme_sur_windows(self):
        # Même lancé par un hook, le test n'utilise que le dépôt jetable.
        # Windows perd certaines valeurs vides si on efface puis rétablit os.environ.
        # Isoler seulement les processus Git, jamais les autres tests du pilote.
        environnement = {k: v for k, v in os.environ.items() if not k.startswith("GIT_")}

        def git(*args, entree=b""):
            return subprocess.run(["git", "-C", str(self.racine), *args], input=entree, env=environnement,
                                  capture_output=True, check=True).stdout.strip()

        git("init", "--quiet")
        objet = git("hash-object", "-w", "--stdin", entree=b"contenu").decode("ascii")
        lignes = [(2, "README.md"), (3, "README.md"), (0, "IDLE_GAME_FACTORY/usine/a.py"),
                  (0, "IDLE_GAME_FACTORY/Usine/b.py"), (0, "Fiche.md"), (0, "fiche.md")]
        git("-c", "core.ignorecase=false", "update-index", "--index-info",
            entree="".join(f"100644 {objet} {stage}\t{nom}\n" for stage, nom in lignes).encode())
        avant = git("ls-files", "--stage")
        lancer = subprocess.run
        with patch.object(coherence.subprocess, "run",
                          side_effect=lambda *a, **k: lancer(*a, **k, env=environnement)):
            erreurs = coherence.verifier(self.racine)
        self.assertEqual(git("ls-files", "--stage"), avant)
        self.assertEqual(sum("Collision de casse" in e for e in erreurs), 2, erreurs)
        self.assertEqual(erreurs.count("Index Git non fusionné · README.md"), 1, erreurs)


if __name__ == "__main__":
    unittest.main()
