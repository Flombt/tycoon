"""Comparaison de deux versions sur des résultats d'essai synthétiques."""
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

USINE = Path(__file__).resolve().parents[2]
CAPTURES = USINE / ".agents/skills/idle-game-factory/references/captures/espace"
sys.path.insert(0, str(USINE))
from usine import comparaison
from usine.commun import ecrire, lire


class Comparaison(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        base = Path(self.temp.name)
        self.depot = base / "source"
        self.depot.mkdir()
        self.sortie = base / "essais"
        self.git("init", "-q")
        self.git("config", "user.email", "temoin@example.test")
        self.git("config", "user.name", "Comparaison témoin")
        self.git("config", "commit.gpgsign", "false")
        self.git("config", "core.hooksPath", str(base / "hooks-absents"))
        self.ref = self.commit("première version")
        self.cand = self.commit("seconde version")
        self.cadre = comparaison.conditions("Modele-temoin", "elevee", "Poste-temoin", 10)
        self.plan = comparaison.preparer(self.sortie, self.ref, self.cand, self.cadre,
                                          ["marina", "ferroviaire"], self.depot)

    def git(self, *args):
        return subprocess.run(["git", "-C", str(self.depot), *args], check=True,
                              capture_output=True, encoding="utf-8").stdout.strip()

    def commit(self, contenu):
        (self.depot / "version.txt").write_text(contenu, encoding="utf-8")
        self.git("add", "version.txt")
        self.git("commit", "-qm", contenu)
        return self.git("rev-parse", "HEAD")

    def copie(self, v, cas):
        return self.sortie / v / cas

    def resultat(self, v, cas, *, duree=180, secondes=23, relances=0, lancement="reussi"):
        dossier = self.copie(v, cas)
        trace = "trace-temoin.txt"
        (dossier / trace).write_text("Mesures SYNTHÉTIQUES · test de l'outil", encoding="utf-8")
        fichier = dossier / "resultat.json"
        resultat = lire(fichier)
        resultat.update(duree_s=duree, relances=relances, journal=trace)
        resultat["lancement"].update(etat=lancement, preuve=trace)
        if lancement == "reussi":
            resultat["decision"].update(etat="reussi", preuve=trace, seconde=secondes,
                                        action="Acheter le second poste", effet="Deux départs servis")
            (dossier / "accueil.png").write_bytes((CAPTURES / "accueil.png").read_bytes())
            (dossier / "progression.png").write_bytes((CAPTURES / "panorama.png").read_bytes())
            resultat["rendu"].update(etat="reussi", preuve="accueil.png", progression="progression.png",
                                     constat="Vues témoins pour tester les champs de la fiche")
            for controle in resultat["controles"].values():
                controle.update(etat="reussi", preuve=trace)
        elif lancement == "echec":
            resultat["cause_echec"] = "Échec de démarrage dans le témoin"
        ecrire(fichier, resultat)
        return fichier, resultat

    def test_prompts_identiques_et_copies_epinglees(self):
        self.assertEqual((self.copie("reference", "marina") / "prompt.txt").read_bytes(),
                         (self.copie("candidate", "marina") / "prompt.txt").read_bytes())
        projet = comparaison.copier(self.sortie, "reference", "marina", self.depot)
        self.assertEqual(comparaison.revision("HEAD", projet), self.ref)
        self.assertEqual((projet / "version.txt").read_text(encoding="utf-8"), "première version")
        self.assertEqual(comparaison.git("remote", depot=projet), "")
        with self.assertRaises(ValueError):
            comparaison.copier(self.sortie, "reference", "marina", self.depot)
        with self.assertRaises(FileExistsError):
            comparaison.preparer(self.sortie, self.ref, self.cand, self.cadre, (), self.depot)

    def test_comparaison_complete_synthetique(self):
        for v in comparaison.VERSIONS:
            self.resultat(v, "marina", duree=120)
            self.resultat(v, "ferroviaire", duree=180,
                          lancement="echec" if v == "reference" else "reussi")
        bilan = comparaison.comparer(self.sortie)
        self.assertEqual((bilan["paires_evaluees"], bilan["paires_prevues"]), (2, 2))
        m = bilan["indicateurs"]
        self.assertEqual((m["reference"]["reussites"], m["candidate"]["reussites"]), (1, 2))
        self.assertEqual(m["candidate"]["duree_mediane_s"], 150)
        self.assertEqual((m["gain_points"], m["ratio_taux"]), (50, 2))

    def test_retard_relance_et_budget_sont_des_echecs(self):
        cas = self.plan["cas"][0]
        for opts, indice in ((dict(secondes=60.1), "60 secondes"),
                             (dict(relances=1), "correction"), (dict(duree=601), "Budget")):
            with self.subTest(indice=indice):
                fichier, resultat = self.resultat("reference", cas["id"], **opts)
                resultat["cause_echec"] = "Écart du témoin"
                ecrire(fichier, resultat)
                v = comparaison.evaluer(fichier.parent, self.plan, "reference", cas)
                self.assertEqual(v["etat"], "echec")
                self.assertTrue(any(indice in m for m in v["motifs"]))

    def test_preuve_absente_et_version_divergente_ne_font_pas_des_echecs(self):
        cas = self.plan["cas"][0]
        fichier, resultat = self.resultat("candidate", cas["id"])
        resultat["decision"]["preuve"] = "../hors-dossier.txt"
        (fichier.parent.parent / "hors-dossier.txt").write_text("Témoin hors du cas", encoding="utf-8")
        ecrire(fichier, resultat)
        self.assertEqual(comparaison.evaluer(fichier.parent, self.plan, "candidate", cas)["etat"], "incomplet")
        resultat["conditions"]["modele"] = "Autre-modele"
        ecrire(fichier, resultat)
        self.assertEqual(comparaison.evaluer(fichier.parent, self.plan, "candidate", cas)["etat"], "non_comparable")
        (fichier.parent / "prompt.txt").write_text("Autre demande", encoding="utf-8")
        self.assertIn("contenu du prompt", comparaison.evaluer(fichier.parent, self.plan, "candidate", cas)["motifs"][0])
        self.assertIsNone(comparaison.comparer(self.sortie)["indicateurs"])

    def test_le_rendu_demande_deux_vues_et_un_verdict_independant(self):
        cas = self.plan["cas"][0]
        fichier, resultat = self.resultat("candidate", cas["id"])
        dossier = fichier.parent
        accueil = (dossier / "accueil.png").read_bytes()
        (dossier / "progression.png").write_bytes(accueil)
        self.assertEqual(comparaison.evaluer(dossier, self.plan, "candidate", cas)["etat"], "incomplet")
        (dossier / "progression.png").write_bytes(accueil[:24])
        self.assertIsNone(comparaison.empreinte_vue_portrait(dossier, "progression.png"))
        resultat["rendu"].update(etat="echec", constat="Volumes provisoires au premier écran")
        resultat["cause_echec"] = "La finition du jeu livré reste à réaliser"
        ecrire(fichier, resultat)
        verdict = comparaison.evaluer(dossier, self.plan, "candidate", cas)
        self.assertEqual(verdict["etat"], "echec")
        self.assertIn("Finition visuelle · échec.", verdict["motifs"])


if __name__ == "__main__":
    unittest.main()
