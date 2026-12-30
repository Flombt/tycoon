"""Hooks de livraison sur des clones locaux jetables du kit, sans accès réseau."""
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

RACINE = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(RACINE / "IDLE_GAME_FACTORY"))
from usine.references import dossier_inspection, dossiers_kit

GARDE = "IDLE_GAME_FACTORY/usine/garde_git.py"
CONFLIT = b"\n" + b"<" * 7 + b" HEAD\nA\n" + b"=" * 7 + b"\nB\n" + b">" * 7 + b" lot\n"


class CheminsGit(unittest.TestCase):
    def test_dossiers_du_zip_sans_fichiers_voisins(self):
        noms = ["docs", "Travail", "Autre_jeu", "KIT_PAYSAGE", ".git", "IDLE_GAME_FACTORY"]
        self.assertEqual(dossiers_kit(noms), ["docs", "KIT_PAYSAGE", "IDLE_GAME_FACTORY"])

    @unittest.skipUnless(sys.platform == "win32", "Préfixes Windows")
    def test_prefixes_windows(self):
        for saisie, attendu in ((r"C:\Temp", r"\\?\C:\Temp"),
                                (r"\\serveur\partage\Temp", r"\\?\UNC\serveur\partage\Temp"),
                                (r"\\?\C:\Temp", r"\\?\C:\Temp"),
                                (r"\\?\UNC\serveur\partage", r"\\?\UNC\serveur\partage")):
            with self.subTest(saisie=saisie), patch.object(tempfile, "gettempdir", return_value=saisie), \
                    patch.object(tempfile, "TemporaryDirectory") as creation:
                dossier_inspection()
                creation.assert_called_once_with(prefix="tycoon-git-", dir=attendu)


class DepotJetable(unittest.TestCase):
    @classmethod
    def lancer(cls, dossier, *args, succes=True):
        sortie = subprocess.run(args, cwd=dossier, env=cls.env, capture_output=True,
                                encoding="utf-8", errors="replace", timeout=60)
        if succes is not None and (sortie.returncode == 0) != succes:
            raise AssertionError(f"{args} · code {sortie.returncode}\n{sortie.stdout}\n{sortie.stderr}")
        return sortie.stdout.strip()

    @classmethod
    def setUpClass(cls):
        if (RACINE / "IDLE_GAME_FACTORY/depot").is_dir():
            raise unittest.SkipTest("Lancer les tests Git depuis le kit assemblé")
        temporaire = dossier_inspection("kit-git-")
        cls.addClassCleanup(temporaire.cleanup)
        # Python utilise le chemin étendu pour copier et nettoyer. Git gère son propre préfixe.
        cls.base_longue = Path(temporaire.name)
        cls.base = Path(tempfile.gettempdir()) / cls.base_longue.name
        cls.source = cls.base / "source"
        cls.source.mkdir()
        # Ne jamais reprendre le dépôt, l'index, les hooks ou les réécritures d'URL du poste.
        cls.env = {k: v for k, v in os.environ.items() if not k.upper().startswith("GIT_")}
        cls.env.update(GIT_ALLOW_PROTOCOL="file", GIT_CONFIG_GLOBAL=os.devnull, GIT_CONFIG_NOSYSTEM="1",
                       GIT_TERMINAL_PROMPT="0", GIT_OPTIONAL_LOCKS="0", PYTHONDONTWRITEBYTECODE="1",
                       GIT_AUTHOR_NAME="Kit", GIT_COMMITTER_NAME="Kit",
                       GIT_AUTHOR_EMAIL="kit@localhost", GIT_COMMITTER_EMAIL="kit@localhost",
                       USINE_CACHE=str(cls.base / "cache"), HOME=str(cls.base), USERPROFILE=str(cls.base))
        if sys.platform == "win32":
            # Uniquement les processus des clones jetables. Aucun réglage Git du poste.
            cls.env.update(GIT_CONFIG_COUNT="1", GIT_CONFIG_KEY_0="core.longpaths", GIT_CONFIG_VALUE_0="true")
        suivis = None
        if (RACINE / ".git").exists():
            suivis = set(cls.lancer(RACINE, "git", "ls-files", "-z").split("\0"))
        exclus = {".git", "__pycache__", "Library", "Temp", "Logs", "Builds", "bin", "obj",
                  "UserSettings", ".venv", ".pytest_cache", ".cache"}
        for lieu, dossiers, fichiers in os.walk(RACINE):
            ici = Path(lieu)
            dossiers[:] = [n for n in dossiers if n not in exclus]
            if ici == RACINE and suivis is None:
                # Un ZIP extrait à côté d'autres projets ne doit pas les importer.
                dossiers[:] = dossiers_kit(dossiers)
                fichiers = [n for n in fichiers if n in {".gitattributes", ".gitignore", "AGENTS.md", "AIDE.md",
                            "CLAUDE.md", "MEMOIRE.md", "README.md"}]
            if ici == RACINE / "Futurs_jeux":
                dossiers[:] = []
                fichiers = ["README.md"]
            for nom in fichiers:
                origine = ici / nom
                relatif = origine.relative_to(RACINE)
                if (nom == ".git" or origine.is_symlink() or nom.endswith(".pyc")
                        or (suivis is not None and relatif.as_posix() not in suivis)):
                    continue
                cible = cls.base_longue / cls.source.name / relatif
                cible.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(origine, cible)
        cls.lancer(cls.source, "git", "init", "-q", "-b", "main")
        cls.lancer(cls.source, "git", "add", "--all")
        cls.lancer(cls.source, "git", "commit", "-qm", "Base de test")


class InspectionGit(DepotJetable):
    def test_index_temporaire_profond(self):
        # TEMP reste accessible en Win32 classique, mais TEMP/tycoon-git-…/README.md dépasse 260.
        parent = self.base / ("t" * max(1, 237 - len(str(self.base))))
        parent.mkdir()
        arbre = self.lancer(self.source, "git", "write-tree")
        with patch.dict(self.env, TEMP=str(parent), TMP=str(parent), TMPDIR=str(parent)):
            sortie = self.lancer(self.source, sys.executable, "-I", "-S", "-B", GARDE, "commit")
        self.assertIn(arbre[:12], sortie)
        self.assertEqual(self.lancer(self.source, "git", "write-tree"), arbre)
        self.assertEqual(list(parent.iterdir()), [])


class GardeGit(DepotJetable):
    def setUp(self):
        dossier = tempfile.TemporaryDirectory(dir=self.base_longue)
        self.addCleanup(dossier.cleanup)
        racine = self.base / Path(dossier.name).name
        self.origine = racine / "origine.git"
        self.clone = racine / "kit local"
        self.lancer(self.base, "git", "clone", "-q", "--local", "--bare", str(self.source), str(self.origine))
        self.lancer(self.base, "git", "clone", "-q", "--local", str(self.origine), str(self.clone))
        # Une éventuelle protection du serveur masquerait un hook local inopérant.
        for cle, valeur in (("denyDeleteCurrent", "ignore"), ("denyDeletes", "false"),
                           ("denyNonFastForwards", "false")):
            self.lancer(self.origine, "git", "config", "receive." + cle, valeur)
        self.depart = self.distant()
        self.page = self.clone / "README.md"
        self.propre = self.page.read_bytes() + b"\nNote de test.\n"

    def git(self, *args, succes=True):
        return self.lancer(self.clone, "git", *args, succes=succes)

    def distant(self):
        return self.lancer(self.origine, "git", "rev-parse", "refs/heads/main")

    def installer(self):
        self.lancer(self.clone, sys.executable, "-B", GARDE, "installer")

    def indexer(self, contenu):
        self.page.write_bytes(contenu)
        self.git("add", "README.md")

    def test_hook_existant_preserve(self):
        cible = self.clone / ".git/hooks/pre-push"
        contenu = b"#!/bin/sh\nexit 1\n"
        cible.write_bytes(contenu)
        cible.chmod(0o755)
        self.lancer(self.clone, sys.executable, "-B", GARDE, "installer", succes=None)
        self.assertEqual(cible.read_bytes(), contenu)
        actif = self.git("rev-parse", "--git-path", "hooks/pre-push")
        self.assertEqual((self.clone / actif).resolve(), cible.resolve())

    def test_commit_index_sain_et_push_valide(self):
        self.installer()
        self.indexer(self.propre)
        index = self.git("write-tree")
        self.page.write_bytes(self.propre + CONFLIT)
        self.git("commit", "-qm", "Modification saine de l’index")
        self.assertEqual(self.page.read_bytes(), self.propre + CONFLIT)
        self.assertNotEqual(self.git("rev-parse", "HEAD"), self.depart)
        self.assertEqual(self.git("rev-parse", "HEAD^{tree}"), index)
        self.lancer(self.clone, sys.executable, "-B", GARDE, "confirmer", succes=False)
        self.git("push", "origin", "main")
        self.assertEqual(self.distant(), self.git("rev-parse", "HEAD"))
        self.lancer(self.clone, sys.executable, "-B", GARDE, "confirmer")

    def test_conflit_indexe_masque(self):
        self.installer()
        self.indexer(self.propre + CONFLIT)
        self.page.write_bytes(self.propre)
        avant = self.git("write-tree")
        self.git("commit", "-qm", "Conflit indexé", succes=False)
        self.assertEqual(self.git("rev-parse", "HEAD"), self.depart)
        self.assertEqual(self.git("write-tree"), avant)
        self.assertEqual(self.page.read_bytes(), self.propre)

    def test_chemin_personnel_dans_un_modele(self):
        chemin = "C:" + r"\Users\camille\Modeles\kiosque.blend"
        donnees = [b"Kaydara FBX Binary\0" + chemin.encode() + b"\0"]
        try:
            from compression import zstd
            donnees.append(zstd.compress(b"BLENDER\0" + chemin.replace("\\", "/").encode() + b"\0"))
        except ImportError:
            pass
        self.installer()
        modele = self.clone / "KIT_RESTAURATION/FBX/essai.fbx"
        for contenu in donnees:
            modele.write_bytes(contenu)
            self.git("add", "--", modele.relative_to(self.clone).as_posix())
            self.git("commit", "-qm", "Modèle avec un dossier personnel", succes=False)
            self.assertEqual(self.git("rev-parse", "HEAD"), self.depart)
        modele.write_bytes(b"Kaydara FBX Binary\0//kiosque.blend\0")
        self.git("add", "--", modele.relative_to(self.clone).as_posix())
        self.git("commit", "-qm", "Modèle sans dossier personnel")

    def test_historique_avec_conflit_intermediaire(self):
        self.installer()
        self.indexer(self.propre + CONFLIT)
        mauvais = self.git("commit-tree", self.git("write-tree"), "-p", self.depart, "-m", "Conflit")
        self.indexer(self.propre)
        propre = self.git("commit-tree", self.git("write-tree"), "-p", mauvais, "-m", "Résolu")
        self.git("update-ref", "refs/heads/main", propre, self.depart)
        self.git("push", "origin", "main", succes=False)
        self.assertEqual(self.distant(), self.depart)

    def test_reecriture_main(self):
        self.installer()
        nouveau = self.git("commit-tree", "HEAD^{tree}", "-m", "Autre racine")
        self.git("update-ref", "refs/heads/main", nouveau, self.depart)
        self.git("push", "--force", "origin", "main", succes=False)
        self.assertEqual(self.distant(), self.depart)

    def test_suppression_main(self):
        self.installer()
        self.git("push", "origin", ":refs/heads/main", succes=False)
        self.assertEqual(self.distant(), self.depart)


if __name__ == "__main__":
    unittest.main()
