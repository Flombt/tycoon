"""Épreuves de maintenance, hors ligne et sur une copie jetable du kit."""
from pathlib import Path
import shutil
import sys
import tempfile
import unittest
from types import SimpleNamespace
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "usine"))
import references as ref


class References(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.temp = ref.dossier_inspection("tycoon-ref-")
        cls.addClassCleanup(cls.temp.cleanup)
        cls.copie = Path(cls.temp.name) / "kit"
        cls.copie.mkdir()
        ignorer = shutil.ignore_patterns(".git", "__pycache__", "Library", "Temp", "Logs",
                                         "Builds", "bin", "obj", "UserSettings")
        for nom in [".claude", ".codex", "BUGS-ET-CORRECTIONS", "IDLE_GAME_FACTORY", "Integrations",
                    "MOBILE_TYCOON_FRAMEWORK", ".github", "Futurs_jeux", "docs",
                    *(p.name for p in ref.RACINE.glob("KIT_*") if p.is_dir())]:
            source = ref.RACINE / nom
            if nom == "Futurs_jeux":
                (cls.copie / nom).mkdir()
                shutil.copyfile(source / "README.md", cls.copie / nom / "README.md")
            elif source.is_dir():
                shutil.copytree(source, cls.copie / nom, ignore=ignorer)
        for nom in ["README.md", "AGENTS.md", "CLAUDE.md", "MEMOIRE.md", "AIDE.md"]:
            shutil.copyfile(ref.RACINE / nom, cls.copie / nom)
        erreurs, _ = ref.verifier(cls.copie)
        if erreurs:
            raise AssertionError(erreurs)

    def corruption(self, fichier, changer, attendu):
        p = self.copie / fichier
        avant = p.read_bytes()
        try:
            p.write_bytes(changer(avant))
            erreurs, _ = ref.verifier(self.copie)
            self.assertTrue(any(attendu in x for x in erreurs), erreurs)
        finally:
            p.write_bytes(avant)

    def test_description_invalide(self):
        def casser(data):
            lignes = data.decode().splitlines()
            lignes[2] = "description: Parking : dix niveaux"
            return "\n".join(lignes).encode()
        self.corruption(".claude/skills/tycoon-parking/SKILL.md", casser, "entre guillemets")

    def test_capture_remplacee(self):
        self.corruption(ref.GUIDE / "captures/snowlift-130/carte.png",
                        lambda b: b[:60], "Référence absente ou modifiée")

    def test_lien_avec_mauvaise_casse(self):
        self.corruption("AGENTS.md", lambda b: b.replace(b"(MEMOIRE.md)", b"(memoire.md)"), "casse incorrecte")

    def test_bilan_du_projet_et_renvois_vers_les_preuves(self):
        parent = self.copie / "docs/experiences"
        parent.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(dir=parent) as tmp:
            dossier = Path(tmp)
            preuve = dossier / "Vues.md"
            preuve.write_text('<a name="constat-42"></a>\n', encoding="utf-8")
            accueil = self.copie / "README.md"
            avant = accueil.read_bytes()
            self.addCleanup(accueil.write_bytes, avant)
            lien = preuve.relative_to(self.copie).as_posix()
            accueil.write_bytes(avant + f"\n[Bilan]({lien}#constat-42)\n".encode())
            self.assertEqual(ref.verifier(self.copie)[0], [])
            self.corruption("README.md", lambda b: b.replace(lien.encode(), lien.lower().encode()), "casse incorrecte")
            self.corruption(preuve, lambda _: b"[Source](absente.md)", "absente.md")
            self.corruption(preuve, lambda _: b'[Constat](#constat-inconnu)', "constat-inconnu")
            self.corruption(preuve, lambda _: b'<a name="constat-41"></a>', "constat-42")

    def test_fiche_perdue(self):
        p = next((self.copie / "BUGS-ET-CORRECTIONS").glob("01-*/a01-*.md"))
        self.corruption(p, lambda _: b"", "Fiche incomplète")

    def test_texte_sur_une_autre_fiche(self):
        self.corruption(ref.PAQUET / "Park/ParkHud.Pages.cs",
                        lambda b: b + '\nText(body, "90 joyaux disponibles");'.encode(), "texte à retirer")

    def test_passager_compte_deux_fois(self):
        def doubler(data):
            lignes = data.decode().splitlines()
            lignes[-1] = lignes[1]
            return "\n".join(lignes).encode()
        self.corruption(ref.PREUVES / "passagers-130.tsv", doubler, "car de 200")

    def test_libelle_arrete_avant_unity(self):
        # Exercer la vraie étape avec une copie de paquet figée et sans processus Unity.
        sys.path.insert(0, str(self.copie / ref.USINE))
        self.addCleanup(sys.path.pop, 0)
        with patch.dict(sys.modules, {"usine.audio": SimpleNamespace()}):
            from usine import chaine
        with tempfile.TemporaryDirectory() as dossier:
            jeu = Path(dossier)
            parc = jeu / chaine.unity.PAQUET / "Park"
            parc.mkdir(parents=True)
            (jeu / "ProjectSettings").mkdir()  # Un paquet figé appartient à un projet existant.
            etape = SimpleNamespace(d=jeu, f=jeu, etat={"paquet_fige": True}, concept={})
            with patch.object(chaine.unity, "preparer") as preparer, patch.object(chaine.unity, "vue"), \
                    patch.object(chaine.unity, "compiler") as compiler, patch.object(chaine, "lire", return_value={}):
                fiche = parc / "Fiche.cs"
                fiche.write_text('Text(body, "90 joyaux disponibles");', encoding="utf-8")
                with self.assertRaisesRegex(chaine.Refus, "Interface à corriger"):
                    chaine.Production._compilation(etape)
                preparer.assert_called_once_with({}, jeu, False)
                compiler.assert_not_called()
                fiche.write_text('Text(body, "25 joyaux");', encoding="utf-8")
                chaine.Production._compilation(etape)
                compiler.assert_called_once_with(jeu, essais=True)

    def test_libelles(self):
        non = ["Il manque 12", "−123", "≈ 0,49 €", "90 JOYAUX DISPONIBLES", "Déjà versés · maximum 2 h",
               "30\u00a0min de gains", "5 min de jeu par jour", "1 h de gains hors ligne",
               "Valeurs indicatives au tarif du petit lot.", "D’après tes recettes habituelles, hors bonus.",
               "Maintiens +1", "Appeler un bus de 200 visiteurs"]
        oui = ["25 joyaux", "0,49 €", "Vidéo démo", "Passer", "Conserver", "Annuler",
               "Pièces et améliorations perdues. Joyaux conservés."]
        with tempfile.TemporaryDirectory() as ici:
            for texte in non + oui:
                with self.subTest(texte=texte):
                    (Path(ici) / "Fiche.cs").write_text(f'Text(body, "{texte}");', encoding="utf-8")
                    self.assertEqual(bool(ref.textes(Path(ici))), texte in non)


if __name__ == "__main__":
    unittest.main()
