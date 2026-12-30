"""Vérifie le parcours du premier prompt à la planche, sans éditeur Unity."""
import importlib.util
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from atelier import traces
from usine import carte, conception, maquettes, planche_premiere_partie, premier_jeu
from usine.commun import ecrire, lire


def commande(*args, texte=None):
    return subprocess.run([sys.executable, "-B", "-m", "usine", *map(str, args)], cwd=USINE,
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
                      "comparer <jeu> --jouer"):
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
    def test_maquettes_rgb_avec_et_sans_diese(self):
        concept = lire(USINE / "exemples/fete-foraine.json")
        couleurs = {"sol": "EDB899", "chemin": "EBD3A0", "route": "5C6672", "ciel": "CFE8F2"}
        avec_diese = {cle: "#" + valeur for cle, valeur in couleurs.items()}
        for orbital in (False, True):
            with self.subTest(orbital=orbital):
                concept["ambiance"]["monde"] = {**avec_diese, "dalle": orbital}
                plan = carte.generer(concept, essais=24)
                attendu = maquettes.scene(concept, plan, complet=False).tobytes()
                concept["ambiance"]["monde"] = {**couleurs, "dalle": orbital}
                self.assertEqual(maquettes.scene(concept, plan, complet=False).tobytes(), attendu)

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
