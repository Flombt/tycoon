"""Vérifie le parcours du premier prompt à la planche, sans éditeur Unity."""
import importlib.util
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from atelier import traces
from usine import carte, conception, maquettes, planche_premiere_partie, premier_jeu
from usine.commun import Refus, ecrire, lire


def commande(*args, texte=None):
    # Cette commande ne vise que des projets temporaires. Ne pas dépendre
    # des réservations de sources ni modifier les lectures du poste.
    with tempfile.TemporaryDirectory() as cache:
        return subprocess.run([sys.executable, "-B", "-m", "usine", *map(str, args)], cwd=USINE,
                              env={**os.environ, "USINE_CACHE": cache, "PYTHONUTF8": "1"},
                              capture_output=True, input=texte, encoding="utf-8", timeout=60)


class PremierJeu(unittest.TestCase):
    def test_entrees_actives_et_references_du_brief(self):
        racine = USINE.parent if (USINE.parent / "docs/prompt.py").exists() else USINE / "depot"
        for nom in ("AGENTS.md", "CLAUDE.md"):
            self.assertIn("usine demarrer", (racine / nom).read_text(encoding="utf-8"))
        phrase = "Un tycoon de via ferrata avec un funiculaire"
        r = commande("demarrer", "--stdin", texte=phrase)
        self.assertEqual(r.returncode, 0, r.stderr)
        for texte in (phrase, "via-ferrata/depart.jpg", "RESEAUX-DE-TRANSPORT.md", "previsualiser <jeu>",
                      "comparer <jeu> --jouer", "mode Qualité (120 à 150 minutes", "69 à 90 minutes"):
            self.assertIn(texte, r.stdout)
        ski = commande("demarrer", "--reference", "ski", "--", phrase)
        self.assertIn("snowlift-130/accueil.png", ski.stdout)
        self.assertIn("espace/accueil.png", commande("demarrer", "Un tycoon de station orbitale").stdout)
        for _, vues in premier_jeu.MODELES.values():
            for chemin in vues.values():
                self.assertTrue((premier_jeu.CAPTURES / chemin).is_file(), chemin)

    def test_attraction_parametree_et_reprise(self):
        with tempfile.TemporaryDirectory() as lieu:
            jeu = Path(lieu)
            concept = lire(USINE / "exemples/fete-foraine.json")
            fichier = jeu / "Fabrique/concept.json"
            original = next(i for i in concept["installations"] if i["id"] == "grandhuit")
            ecrire(fichier, concept)
            r = commande("attraction", jeu, "grandhuit", "descente")
            self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
            concept = lire(fichier)
            i = next(i for i in concept["installations"] if i["id"] == "grandhuit")
            self.assertEqual(i["paliers"], original["paliers"])
            self.assertEqual(i["monture"], "wagon")
            self.assertFalse(conception.controler(concept))
            niveau1, niveau5 = (traces.points(i, n) for n in (1, 5))
            self.assertEqual((niveau1[0], niveau1[-1]), (niveau5[0], niveau5[-1]))
            self.assertGreater(max(p[2] for p in niveau5), max(p[2] for p in niveau1))
            i["parcours"]["niveaux"][0]["relief"] = .50
            ecrire(fichier, concept)
            avant = fichier.read_bytes()
            self.assertEqual(0, commande("attraction", jeu, "grandhuit", "descente").returncode)
            self.assertEqual(avant, fichier.read_bytes())
            self.assertEqual(2, commande("attraction", jeu, "carrousel", "passerelle").returncode)
            self.assertEqual(avant, fichier.read_bytes())
            i.pop("hauteur")
            ecrire(fichier, concept)
            refus = commande("attraction", jeu, "grandhuit", "descente")
            self.assertEqual(2, refus.returncode)
            self.assertIn("hauteur", refus.stdout)

    def test_les_chemins_de_depart_rejoignent_les_lieux_ouverts(self):
        concept = lire(USINE / "exemples/fete-foraine.json")
        plan = carte.generer(concept, essais=24)
        ouverts = [plan["terrains"][i["id"]] for i in concept["installations"] if i.get("ouvert")]
        visible = maquettes.chemins_visibles(plan, ouverts, False)
        noeuds = {e[k] for e in visible for k in ("a", "b")}
        self.assertTrue(all(t["door"] in noeuds and t["leave"] in noeuds for t in ouverts))
        self.assertTrue(all(e["zone"] == 0 for e in visible))
        self.assertLess(len(visible), len(plan["aretes"]))

    def test_rapport_affiche_le_debit_et_le_niveau_avec_leur_provenance(self):
        self.assertNotIn("Solde après", planche_premiere_partie.bilan({}))
        r = {"achat": {"verifie": True, "lieu": "<Entrée>", "action": "Ouvrir", "prix": 15,
                       "avant": 126, "apres": 111, "apresEffet": 121,
                       "niveauAvant": 1, "niveauApres": 2, "secondes": .8}}
        html = planche_premiere_partie.bilan(r)
        self.assertIn("&lt;Entrée&gt;", html)
        self.assertIn("solde au clic 126 → 111", html)
        self.assertIn("niveau 1 → 2", html)
        self.assertIn("121 pièces", html)

    @unittest.skipUnless(importlib.util.find_spec("PIL"), "Pillow requis pour les PNG")
    def test_maquettes_et_planche_invalides_apres_changement_du_concept(self):
        from PIL import Image

        with tempfile.TemporaryDirectory() as lieu:
            jeu = Path(lieu)
            fab = jeu / "Fabrique"
            fichier = fab / "concept.json"
            concept = lire(USINE / "exemples/fete-foraine.json")
            ecrire(fichier, concept)
            r = commande("previsualiser", jeu)
            self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
            vues = fab / "previsualisation"
            for nom in ("accueil.png", "parc.png"):
                with Image.open(vues / nom) as image:
                    self.assertEqual(maquettes.FORMAT, image.size)
                    self.assertGreater(len(image.getcolors(maxcolors=500000)), 32)
            self.assertEqual((vues / "plan.svg").read_bytes(), (fab / "carte.svg").read_bytes())
            self.assertIn("grandhuit", (vues / "direction.md").read_text(encoding="utf-8"))
            r = commande("previsualiser", jeu, "--illustration-accueil", vues / "accueil.png")
            self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
            illustration = lire(vues / "vues.json")["illustrations"]["accueil"]
            self.assertTrue((vues / illustration).is_file())
            self.assertFalse((jeu / "Builds").exists())

            def planche():
                r = commande("comparer", jeu, "--reference", "via-ferrata")
                self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
                return (fab / "comparaison.html").read_text(encoding="utf-8")

            html = planche()
            self.assertIn("Illustration de direction artistique", html)
            self.assertEqual(4, html.count("Capture Windows à produire"))
            concept["titre"] = "La fête change"
            ecrire(fichier, concept)
            html = planche()
            self.assertIn("Maquette à générer pour ce plan", html)
            self.assertNotIn("Illustration de direction artistique", html)
            r = commande("previsualiser", jeu)
            self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
            self.assertEqual({}, lire(vues / "vues.json")["illustrations"])
            (vues / "plan.svg").unlink()
            self.assertIn("Maquette à générer pour ce plan", planche())


class PreuvePremierAchat(unittest.TestCase):
    """Rejoue le format de ParkReview sans exécuter de lecteur Windows."""

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        jeu = Path(temp.name)
        fab = jeu / "Fabrique"
        self.preuve = fab / "revue-premiere-minute"
        self.marqueur = self.preuve / "lecteur.json"
        self.production = SimpleNamespace(
            d=jeu, f=fab, concept={"titre": "Essai"},
            etat={"etapes": {"compilation": {"cle": "test", "sorties": {"Tycoon.exe": "version 1"}}}},
            faite=lambda etape: etape not in ("revue", "livraison"))
        exe = jeu / "Builds/Revue/Tycoon.exe"
        exe.parent.mkdir(parents=True)
        exe.write_bytes(b"temoin")
        ecrire(fab / "Site.json", dict(
            facilities=[dict(label="Entrée", zone=0, openLevel=1, levels=[{}, {"cost": 70}],
                             speedCosts=[15], fareCosts=[30]),
                        dict(label="Roue", zone=0, openLevel=0, levels=[{"cost": 50}])],
            parking=dict(levels=[{}, {"cost": 85}]), zones=[{}, dict(label="Jetée", cost=100, needOpen=1)]))
        self.achat = dict(verifie=True, lieu="Entrée", action="Personnel", prix=15, secondes=0.8,
                          avant=126, apres=111, apresEffet=121, niveauAvant=1, niveauApres=2)
        self.rapport = dict(termine=True, premiereMinute=True, defauts=[], verifie=["Appui"], achat=self.achat)
        self.fichier = self.preuve / "revue.json"
        ecrire(self.fichier, self.rapport)
        for nom, source in (("1-accueil", "snowlift-130/accueil"), ("2-premier-achat", "snowlift-130/fiche"),
                            ("3-premier-effet", "espace/accueil")):
            (self.preuve / f"{nom}.png").write_bytes((premier_jeu.CAPTURES / f"{source}.png").read_bytes())

    def planche(self, jouer=True):
        with patch.object(planche_premiere_partie.unity, "premiere_minute", return_value=self.rapport) as lecteur:
            page, erreurs = planche_premiere_partie.generer(self.production, "ski", jouer)
            self.assertEqual(lecteur.call_count, int(jouer))
        html = page.read_text(encoding="utf-8")
        self.assertEqual("effet vérifié en jeu" in html, not erreurs)
        return erreurs

    def test_sceau_relie_lecteur_compte_rendu_et_captures(self):
        self.assertFalse(self.planche())
        self.assertTrue(self.marqueur.is_file())
        self.assertFalse(self.planche(False))
        autre = (premier_jeu.CAPTURES / "espace/panorama.png").read_bytes()
        for fichier, changement in ((self.fichier, self.fichier.read_bytes() + b"\n"),
                                     (self.preuve / "1-accueil.png", autre), (self.marqueur, b"{")):
            with self.subTest(fichier=fichier.name):
                contenu = fichier.read_bytes()
                fichier.write_bytes(changement)
                self.assertTrue(self.planche(False))
                fichier.write_bytes(contenu)
        self.production.etat["etapes"]["compilation"]["sorties"]["Tycoon.exe"] = "version 2"
        self.assertTrue(self.planche(False))

    def test_rejeu_inacheve_ou_en_echec_ne_valide_rien(self):
        self.assertFalse(self.planche())
        initial = self.rapport
        for modification in (dict(termine=False), dict(premiereMinute=False), dict(achat={}),
                             dict(verifie=[]), dict(defauts=["Achat inaccessible"])):
            with self.subTest(modification=modification):
                self.rapport = initial | modification
                ecrire(self.fichier, self.rapport)
                self.assertTrue(self.planche())
                self.assertFalse(self.marqueur.exists())

    def test_achat_sans_debit_reel_ou_sans_gain_de_niveau(self):
        for modification in (dict(verifie=False), dict(prix=0, apres=126), dict(prix=14, apres=112),
                             dict(apres=112), dict(avant=14, apres=-1), dict(niveauApres=1),
                             dict(niveauAvant=2, niveauApres=3), dict(niveauAvant=True),
                             dict(lieu="Ailleurs"), dict(action=""), dict(secondes=60.1),
                             dict(secondes=float("nan")), dict(apresEffet=110)):
            with self.subTest(modification=modification):
                self.rapport["achat"] = self.achat | modification
                self.assertTrue(planche_premiere_partie.verifier_achat(self.rapport, self.production.f))

    def test_six_types_de_premiere_offre_jusqua_soixante_secondes(self):
        for lieu, action, niveau, prix in (("Entrée", "Personnel", 1, 15), ("Entrée", "Tarif", 1, 30),
                                         ("Entrée", "Améliorer", 1, 70), ("Roue", "Ouvrir", 0, 50),
                                         ("Parking", "Agrandir le parking", 1, 85),
                                         ("Jetée", "Acheter le terrain", 1, 100)):
            with self.subTest(action=action):
                self.achat.update(lieu=lieu, action=action, prix=prix, niveauAvant=niveau,
                                  niveauApres=niveau + 1, secondes=60, apres=self.achat["avant"] - prix)
                self.assertEqual(planche_premiere_partie.verifier_achat(self.rapport, self.production.f), [])

    def test_capture_absente_tronquee_ou_dupliquee_et_rapport_divergent(self):
        image = self.preuve / "3-premier-effet.png"
        contenu = image.read_bytes()
        image.unlink()
        self.assertTrue(self.planche())
        for invalide in (contenu[:24], (self.preuve / "2-premier-achat.png").read_bytes()):
            image.write_bytes(invalide)
            self.assertTrue(self.planche())
        image.write_bytes(contenu)
        ecrire(self.fichier, self.rapport | dict(termine=False))
        self.assertTrue(self.planche())
        self.assertFalse(self.marqueur.exists())

    def test_pas_de_rejeu_sur_compilation_perimee(self):
        self.production.faite = lambda etape: etape != "compilation"
        with patch.object(planche_premiere_partie.unity, "premiere_minute") as lecteur:
            with self.assertRaisesRegex(Refus, "lecteur actuel"):
                planche_premiere_partie.generer(self.production, "ski", True)
            lecteur.assert_not_called()

    def test_interruption_du_lecteur_retire_aussi_le_succes_du_html(self):
        self.assertFalse(self.planche())
        refus = Refus("Revue interrompue", ["Le lecteur ne répond plus."])
        with patch.object(planche_premiere_partie.unity, "premiere_minute", side_effect=refus):
            page, erreurs = planche_premiere_partie.generer(self.production, "ski", True)
        self.assertIn(refus.titre, erreurs)
        self.assertFalse(self.marqueur.exists())
        self.assertNotIn("effet vérifié en jeu", page.read_text(encoding="utf-8"))

    def test_la_premiere_minute_ne_remplace_pas_la_revue_integrale(self):
        self.production.faite = lambda etape: True
        revue = self.production.f / "revue"
        fichier = revue / "revue.json"
        ecrire(fichier, self.rapport)
        for n, source in (("1-accueil", "accueil"), ("4-parc-complet", "panorama")):
            (revue / f"{n}.png").write_bytes((premier_jeu.CAPTURES / f"espace/{source}.png").read_bytes())
        self.assertIsNone(planche_premiere_partie.revue_integrale(self.production))
        partiel = dict(termine=True, defauts=[], verifie=["Gestes"], mesures=[dict(nom="temps", valeur=1)])
        ecrire(fichier, partiel)
        self.assertIsNone(planche_premiere_partie.revue_integrale(self.production))
        ecrire(fichier, dict(partiel, integrale=True))
        self.assertIsNone(planche_premiere_partie.revue_integrale(self.production))
        charge = {"image moyenne ms · vue proche": 8, "image 95e centile ms · vue proche": 10,
                  "image moyenne ms · vue large": 9, "image 95e centile ms · vue large": 11,
                  "mémoire Mo": 190, "lots de foule": 1, "sons joués": 0}
        ecrire(fichier, dict(partiel, integrale=True, mesures=[dict(nom=k, valeur=v) for k, v in charge.items()]))
        self.assertEqual(planche_premiere_partie.revue_integrale(self.production), revue)
        (revue / "4-parc-complet.png").unlink()
        self.assertIsNone(planche_premiere_partie.revue_integrale(self.production))
