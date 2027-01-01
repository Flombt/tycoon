"""Traces simulées du parc à 30 pas/s. Aucun appareil ni exécutable requis."""
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine.commun import Refus
from usine.telephone import analyser


PROJET = dict(empreinte="ab" * 32, application="com.flo.tycoon.jeu", version="0.1.0", sdk_min=23)


def releve(intervalles_ms, *, source="synthetique", api=33, niveau=1, fin="termine"):
    lignes = [f"parc-1;{source};{PROJET['empreinte']};com.flo.tycoon.jeu.diagnostic;0.1.0;486;864;{api}",
              "us;tick;visiteurs;thermique;memoire_mio", f"0;900;36;{niveau};128"]
    ms = 0
    for intervalle in intervalles_ms:
        ms += intervalle
        lignes.append(f"{ms * 1000};{900 + ms * 30 // 1000};36;{niveau};128")
    return "\n".join(lignes) + f"\nfin;{fin}\n"


class Traces(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        # Les dix minutes sont simulées, pour distinguer une dérive de fin
        # de session d'une moyenne calculée sur la fenêtre entière.
        cls.complet = releve([20] * 15_000 + [40] * 7_500)

    def setUp(self):
        dossier = tempfile.TemporaryDirectory()
        self.addCleanup(dossier.cleanup)
        self.trace = Path(dossier.name) / "trace.csv"

    def lire(self, texte):
        self.trace.write_text(texte, encoding="utf-8")
        return analyser(self.trace, PROJET.copy())

    def test_derivation_par_intervalles_et_minutes_ecoulees(self):
        r = self.lire(self.complet)
        self.assertEqual((r["source"], r["fin"]), ("synthetique", "termine"))
        self.assertIs(r["appareil_verifie"], False)
        self.assertEqual((r["duree_s"], r["images"]), (600, 22_500))
        for cle, valeurs in (("rythme", (37.5, 20, 40, 40, 40)),
                             ("premiere_minute", (50, 20, 20, 20, 20)),
                             ("derniere_minute", (25, 40, 40, 40, 40))):
            self.assertEqual(tuple(r[cle][champ] for champ in
                                   ("fps", "p50_ms", "p95_ms", "p99_ms", "max_ms")), valeurs)
        self.assertEqual(r["thermique"]["maximum"], 1)
        self.assertIsInstance(r["alertes"], list)
        self.assertTrue(r["alertes"])

    def test_saccades_et_temperature_inconnue(self):
        # Un en-tête déclarant Android ne certifie pas la provenance.
        r = self.lire(releve(([20] * 44 + [60] * 2) * 600, source="android", api=28, niveau=-1))
        self.assertEqual(r["source"], "android")
        self.assertIs(r["appareil_verifie"], False)
        self.assertIsNone(r["thermique"]["maximum"])
        self.assertEqual((r["rythme"]["p95_ms"], r["rythme"]["p99_ms"]), (20, 60))

    def test_arret_thermique_anticipe(self):
        texte = releve([20] * 300, fin="thermique")
        r = self.lire(texte.replace("6000000;1080;36;1;128", "6000000;1080;36;3;128"))
        self.assertEqual((r["fin"], r["duree_s"], r["thermique"]["maximum"]), ("thermique", 6, 3))
        self.assertTrue(r["alertes"])
        with self.assertRaises(Refus):
            self.lire(texte)

    def test_verifier_projet_capteur_et_invariants(self):
        for ancien, nouveau in ((PROJET["empreinte"], "ba" * 32), ("jeu.diagnostic", "autre.diagnostic"),
                                ("jeu.diagnostic", "jeu"), ("0.1.0", "0.1.1"), ("486;864", "864;486"),
                                ("864;33", "864;28"), ("visiteurs;thermique", "thermique;visiteurs"),
                                ("0;900;", "1;900;"), ("20000;900;", "0;900;"), ("40000;901;", "40000;899;"),
                                (";36;1;", ";-1;1;"), (";36;1;", ";36;7;"), (";36;1;", ";36;-2;"),
                                (";36;1;", ";36;NaN;"), (";128\n", ";-1\n"), ("fin;termine", "fin;interruption")):
            with self.subTest(ancien=ancien, nouveau=nouveau), self.assertRaises(Refus):
                self.lire(self.complet.replace(ancien, nouveau, 1))

    def test_fin_incomplete_ou_parc_arrete(self):
        lignes = self.complet.splitlines()
        for cas, donnees in {
            "sans fin": lignes[:-1],
            "dernière image perdue": lignes[:-2] + lignes[-1:],
            "long trou avant la fin": lignes[:100] + lignes[-2:],
            "après la fin": lignes + lignes[-2:],
            "aucun visiteur": [s.replace(";36;", ";0;") for s in lignes],
            "aucun pas": lignes[:2] + [s.split(";")[0] + ";900;36;1;128" for s in lignes[2:-1]] + lignes[-1:]
        }.items():
            with self.subTest(cas=cas), self.assertRaises(Refus):
                self.lire("\n".join(donnees) + "\n")


    def test_bornes_du_lecteur_et_arret_des_le_depart(self):
        lignes = self.complet.splitlines()
        for name, serie in {
            "un seul saut de 18000 pas": [s.split(";")[0] + ";900;36;1;128" for s in lignes[2:-2]] + lignes[-2:-1],
            "public à la dernière image": [s.replace(";36;", ";0;") for s in lignes[2:-2]] + lignes[-2:-1],
            "au-delà du tampon": [f"{i*600_000_000//72002};{900+i*18000//72002};36;1;128" for i in range(72003)]
        }.items():
            with self.subTest(cas=name), self.assertRaises(Refus):
                self.lire("\n".join(lignes[:2] + serie + ["fin;termine"]))
        resultat = self.lire(releve([], niveau=3, fin="thermique"))
        self.assertIsNone(resultat["rythme"])
        self.assertEqual(resultat["thermique"]["arret_s"], 0)


class Projets(unittest.TestCase):
    def setUp(self):
        from usine import telephone, unity
        from usine.commun import ecrire
        from usine.references import dossier_inspection
        self.module = telephone
        dossier = dossier_inspection("tel-")
        self.addCleanup(dossier.cleanup)
        self.d = d = Path(dossier.name) / "jeu"
        self.cible = d.parent / "diagnostic"
        concept = dict(id="ile-test", titre="Le marché du port")
        ecrire(d / "Fabrique/concept.json", concept)
        # Reprendre la préparation ordinaire. Ne jamais ouvrir l'éditeur.
        unity.preparer(concept, d)
        for chemin in ("Fabrique/Site.json", telephone.SITE):
            ecrire(d / chemin, dict(id=concept["id"], title=concept["titre"]))
        scene = d / "Assets/Jeu/Scene/Parc.unity"
        scene.parent.mkdir()
        scene.write_text("scene")
        self.reglages = d / telephone.PARAMETRES

    def test_illustrations_fournies_et_refus_des_images_privees(self):
        m, d = self.module, self.d
        inventaire = set(m._inventaire(d))
        self.assertEqual(len(m.OFFRES), 2)
        self.assertTrue(m.OFFRES.issubset(inventaire))
        for nom in sorted(m.OFFRES):
            image = d / nom
            contenu = image.read_bytes()
            image.write_bytes(b"remplacement")
            with self.assertRaises(Refus):
                m.examiner(d)
            image.write_bytes(contenu)
        (image.parent / "personnel.png").write_bytes(contenu)
        with self.assertRaises(Refus):
            m.examiner(d)

    def test_isoler_la_copie_et_refuser_decrasement(self):
        m, d = self.module, self.d
        self.assertTrue((d / "Assets/TycoonPlay/PlayCommerce.cs").is_file())
        p = m.examiner(d)
        self.assertTrue(p["copie_possible"], p["blocages"])
        self.assertEqual(p["application"], "com.flo.tycoon.ile_test")
        self.assertFalse(p["distribution_verifiee"] or p["appareil_verifie"] or p["icone_referencee"])
        for dossier in ("Logs", "Builds", "Library", "parties"):
            (d / dossier).mkdir()
            (d / dossier / "prive.txt").write_text("privé", encoding="utf-8")
        with self.assertRaises(Refus):
            m.copier(d, d / "copie", p)
        projet, mesures = m.diagnostiquer(d, copie=self.cible)
        self.assertIsNone(mesures)
        self.assertEqual(projet, p)
        self.assertEqual(m.examiner(d), p)
        self.assertFalse((d / m.MARQUE).exists())
        self.assertEqual((self.cible / m.MARQUE).read_text().strip(), p["empreinte"])
        self.assertEqual((self.cible / "Diagnostic.txt").read_text().strip(), p["application"] + ".diagnostic")
        self.assertTrue((self.cible / m.SITE).is_file())
        self.assertFalse(any((self.cible / x).exists() for x in
                             ["Builds", "Logs", "Library", "Fabrique", "parties", "Assets/TycoonPlay"]))
        with self.assertRaises(Refus):
            m.copier(d, self.cible, p)
        (d / m.PAQUET / "Park/ParkPhoneProbe.cs").write_text("version suivante")
        with self.assertRaises(Refus):
            m.copier(d, d.parent / "ancienne", p)
        self.assertFalse((d.parent / "ancienne").exists())

    def test_copie_alteree_apres_preparation_et_raccordement(self):
        from usine.commun import ecrire
        m, d = self.module, self.d
        p = m.diagnostiquer(d, copie=self.cible)[0]
        for nom in ("Entrees.sha256", "Diagnostic.txt", m.MARQUE, m.SITE, m.PAQUET / "Park/ParkGame.cs"):
            fichier = self.cible / nom
            contenu = fichier.read_bytes()
            fichier.write_bytes(b"remplacement")
            with self.subTest(nom=nom), self.assertRaises(Refus):
                m.verifier_copie(self.cible, p)
            fichier.write_bytes(contenu)
        m.verifier_copie(self.cible, p)
        moteur = d / m.PAQUET / "Park/ParkGame.cs"
        actuel = moteur.read_text("utf-8-sig")
        moteur.write_text(actuel.replace("AddComponent<ParkPhoneProbe>()", "ancienne()"), encoding="utf-8")
        self.assertFalse(m.examiner(d)["copie_possible"])
        moteur.write_text(actuel, encoding="utf-8")
        for nom in (m.SITE, "Fabrique/Site.json"):
            ecrire(d / nom, dict(id="ile-test", title="Ancienne version"))
        self.assertFalse(m.examiner(d)["copie_possible"])

    def test_configuration_et_donnees_privees(self):
        m, d = self.module, self.d
        texte = self.reglages.read_text("utf-8-sig")
        for a, b in (("defaultScreenOrientation: 0", "defaultScreenOrientation: 1"),
                     ("AndroidTargetArchitectures: 2", "AndroidTargetArchitectures: 1"),
                     ("androidUseCustomKeystore: 0", "androidUseCustomKeystore: 1"),
                     ("AndroidKeystoreName:", "AndroidKeystoreName: contenu-confidentiel"),
                     ("AndroidBundleVersionCode: 1", "AndroidBundleVersionCode: 0"),
                     ("scriptingBackend:\n    Android: 1", "scriptingBackend:\n    Android: 0"),
                     ("AndroidTargetSdkVersion: 0", "AndroidTargetSdkVersion: 10")):
            with self.subTest(parametre=a):
                self.assertIn(a, texte)
                self.reglages.write_text(texte.replace(a, b), encoding="utf-8")
                with self.assertRaises(Refus):
                    m.diagnostiquer(d, copie=self.cible)
                preuve = (d / "Fabrique/telephone/preparation.json").read_text("utf-8")
                self.assertNotIn("contenu-confidentiel", preuve)
                self.assertFalse(self.cible.exists())
        self.reglages.write_text(texte + "\n  bundleVersion: 0.1.0\n", encoding="utf-8")
        with self.assertRaises(Refus):
            m.examiner(d)
        self.reglages.write_text(texte, encoding="utf-8")
        (d / "Fabrique/Site.json").write_text("{}")
        self.assertFalse(m.examiner(d)["copie_possible"])
        (d / "Assets/Jeu/donnees.keystore").touch()
        with self.assertRaises(Refus):
            m.examiner(d)

    def test_trace_liee_aux_entrees_et_separee_des_controles(self):
        m, d = self.module, self.d
        projet = m.examiner(d)
        csv = d.parent / "trace.csv"
        essai = releve([20] * 30_000).replace(PROJET["empreinte"], projet["empreinte"])
        csv.write_text(essai.replace(PROJET["application"], projet["application"]), encoding="utf-8")
        resultat = m.diagnostiquer(d, trace=csv)[1]
        preuve = d / ("Fabrique/telephone/mesures-" + resultat["trace"] + ".json")
        avant = preuve.read_bytes()
        m.diagnostiquer(d)
        self.assertEqual(avant, preuve.read_bytes())
        (d / "Assets/Jeu/Scene/Parc.unity").write_text("autre")
        with self.assertRaises(Refus):
            m.diagnostiquer(d, trace=csv)
        self.assertEqual(avant, preuve.read_bytes())


if __name__ == "__main__":
    unittest.main()
