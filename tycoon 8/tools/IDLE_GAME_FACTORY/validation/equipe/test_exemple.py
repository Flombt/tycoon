"""Les exemples servent de cas rejouables, sans lecteur ni sauvegarde distribués."""
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from atelier import escales
from usine import audit, chaine, premier_jeu, unity
from usine.commun import Refus, ecrire, lire


class Exemples(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.racine = Path(tmp.name)

    def test_tous_les_exemples_chargeables_et_isoles(self):
        attendus = {"fete-foraine": ["montagnes_russes.py"], "ferme": [], "parc-aquatique": []}
        catalogue = premier_jeu.exemples()
        self.assertLessEqual(attendus.keys(), catalogue.keys())
        for nom, source in catalogue.items():
            with self.subTest(nom=nom):
                d = premier_jeu.instancier(nom, self.racine)
                p = chaine.Production(d)
                self.assertEqual(p.concept, lire(source))
                self.assertEqual(lire(p.f / "audit.json"), audit.base())
                self.assertFalse((p.f / "etat.json").exists())
                self.assertFalse((d / "Assets").exists())
                recette = source.parent / "paysages" / source.name
                paysage = p.f / "Paysage.json"
                if recette.is_file():
                    self.assertEqual(paysage.read_bytes(), recette.read_bytes())
                else:
                    self.assertFalse(paysage.exists())
                modules = sorted((p.f / "modeles").glob("*.py"))
                if nom in attendus:
                    self.assertEqual([x.name for x in modules], attendus[nom])
                for x in modules:
                    self.assertEqual(x.read_bytes(), (source.parent / "modeles" / x.name).read_bytes())
                with self.assertRaises(Refus):
                    premier_jeu.instancier(nom, self.racine)
                self.assertEqual(p.concept, lire(p.f / "concept.json"))

    def test_palette_sans_import_du_modele_d_un_autre_jeu(self):
        c = dict(ambiance=dict(palette="desert"), installations=[])
        source = premier_jeu.exemples()["ferme"].parent
        self.assertEqual(premier_jeu.sources_exemple(c, source), [])
        self.assertEqual(premier_jeu.sources_exemple(c, self.racine), [])

    def test_chemin_et_demande_initiale_proteges(self):
        racine = self.racine
        f = chaine.nouveau("essai", "Une première idée", racine) / "Fabrique"
        avant = (f / "demande.json").read_bytes()
        with self.assertRaises(Refus):
            chaine.nouveau("essai", "Autre idée", racine)
        self.assertEqual(avant, (f / "demande.json").read_bytes())
        with self.assertRaises(Refus):
            premier_jeu.instancier("../ferme", racine)
        with self.assertRaises(Refus):
            premier_jeu.instancier("ferme", racine, "../autre")
        variante = premier_jeu.instancier("ferme", racine, "variante")
        self.assertEqual(chaine.Production(variante).concept["id"], "variante")

    def test_lecture_statique_et_refus_des_collisions(self):
        modeles = self.racine / "modeles"
        modeles.mkdir()
        c = dict(installations=[dict(decor3d="nuage")])
        with self.assertRaisesRegex(Refus, "absent"):
            premier_jeu.sources_exemple(c, self.racine)
        module = modeles / "ballon.py"
        texte = "raise RuntimeError('ne pas importer')\n@gabarit('nuage', 'ciel')\ndef f(n): pass\n"
        module.write_text(texte, encoding="utf-8")
        self.assertEqual(premier_jeu.sources_exemple(c, self.racine), [module])
        (modeles / "autre.py").write_text(texte, encoding="utf-8")
        with self.assertRaisesRegex(Refus, "Deux définitions"):
            premier_jeu.sources_exemple(c, self.racine)

    def test_interruption_avant_copie_ne_laisse_pas_de_faux_projet(self):
        with patch.object(premier_jeu.shutil, "copyfile", side_effect=OSError("interruption")):
            with self.assertRaises(OSError):
                premier_jeu.instancier("fete-foraine", self.racine)
        self.assertEqual(list(self.racine.iterdir()), [])

    def aerodrome(self):
        source = self.racine / "catalogue/aerodrome.json"
        c = lire(premier_jeu.exemples()["ferme"])  # Tous les bâtiments ont un gabarit partagé.
        c.update(id="aerodrome", theme="Aérodrome insulaire", titre="Les Ailes du lagon",
                 evenement=dict(titre="Courrier des îles", modele="avion-postal", icone="flight",
                                raison="Les pilotes louent le hangar pour la tournée du courrier."))
        c["ambiance"]["decor"]["objet"] = ["balise", "tonneau", "balise"]
        ecrire(source, c)
        modules = source.parent / "modeles"
        modules.mkdir(exist_ok=True)
        debut = "import communs\nraise RuntimeError('ne pas importer')\n"
        (modules / "piste.py").write_text(debut + "communs.COMMUNS.update({'balise': lambda: None})\n",
                                          encoding="utf-8")
        (modules / "courrier.py").write_text(debut + "communs.ESCALES['avion-postal'] = lambda: None\n",
                                             encoding="utf-8")
        (modules / "inutile.py").write_text(debut + "communs.ESCALES['balise'] = lambda: None\n",
                                            encoding="utf-8")
        return source

    def test_decor_et_escale_dans_deux_modules_sans_gabarit(self):
        source = self.aerodrome()
        with patch.object(premier_jeu, "exemples", return_value={"aerodrome": source}):
            jeu = premier_jeu.instancier("aerodrome", self.racine / "jeux")
        fab = jeu / "Fabrique"
        modules = sorted((fab / "modeles").glob("*.py"))
        self.assertEqual([p.name for p in modules], ["courrier.py", "piste.py"])
        self.assertEqual(premier_jeu.sources_exemple(lire(fab / "concept.json"), fab), modules)
        for module in modules:
            self.assertEqual(module.read_bytes(), (source.parent / "modeles" / module.name).read_bytes())

    def test_paysage_du_catalogue_isole_meme_avec_un_autre_identifiant(self):
        source = self.aerodrome()
        paysage = source.parent / "paysages/aerodrome.json"
        ecrire(paysage, unity.kit_paysage().depart("lagon"))
        ecrire(paysage.with_name("variante.json"), {"arbres": ["sapin"]})
        original = paysage.read_bytes()
        with patch.object(premier_jeu, "exemples", return_value={"aerodrome": source}):
            for identifiant in (None, "variante"):
                with self.subTest(identifiant=identifiant):
                    jeu = premier_jeu.instancier("aerodrome", self.racine, identifiant)
                    copie = jeu / "Fabrique/Paysage.json"
                    self.assertEqual(copie.read_bytes(), original)
                    ecrire(copie, {"arbres": []})
                    with self.assertRaisesRegex(Refus, "Destination déjà utilisée"):
                        premier_jeu.instancier("aerodrome", self.racine, identifiant)
                    self.assertEqual(lire(copie), {"arbres": []})
                    self.assertEqual(paysage.read_bytes(), original)

    def test_paysage_invalide_refuse_avant_installation(self):
        source = self.aerodrome()
        paysage = source.parent / "paysages/aerodrome.json"
        with patch.object(premier_jeu, "exemples", return_value={"aerodrome": source}):
            for motif in ("Identifiant", "Recettes absentes", "Modèles de paysage absents"):
                conf = unity.kit_paysage().depart("lagon")
                if motif == "Identifiant":
                    conf["secteurs"].append(conf["secteurs"][0])
                elif motif == "Recettes absentes":
                    conf["secteurs"][0]["recettes"].append({"m": "recette-inconnue"})
                else:
                    conf["poses"] = [{"id": "test", "m": "modele-inconnu"}]
                ecrire(paysage, conf)
                with self.subTest(motif=motif), self.assertRaisesRegex(Refus, motif):
                    premier_jeu.instancier("aerodrome", self.racine)
                self.assertFalse((self.racine / "aerodrome").exists())

    def test_imports_freres_transitifs_sans_execution_ni_module_etranger(self):
        source = self.aerodrome()
        modules = source.parent / "modeles"
        with (modules / "piste.py").open("a", encoding="utf-8") as piste:
            piste.write("import math, hangar as H\n")
        (modules / "hangar.py").write_text(
            "raise RuntimeError('ne pas importer')\ndef f():\n    from ailes import avion as A\n", encoding="utf-8")
        (modules / "ailes.py").write_text("import piste\navion = 1\n", encoding="utf-8")
        (modules / "avion.py").write_text("import inutile\n", encoding="utf-8")
        with patch.object(premier_jeu, "exemples", return_value={"aerodrome": source}):
            jeu = premier_jeu.instancier("aerodrome", self.racine)
        copies = sorted((jeu / "Fabrique/modeles").glob("*.py"))
        self.assertEqual([p.name for p in copies], ["ailes.py", "courrier.py", "hangar.py", "piste.py"])
        for copie in copies:
            self.assertEqual(copie.read_bytes(), (modules / copie.name).read_bytes())

    def test_import_relatif_refuse_uniquement_si_le_module_est_requis(self):
        source = self.aerodrome()
        modules = source.parent / "modeles"
        (modules / "hangar.py").write_text("from . import ailes\n", encoding="utf-8")
        c = lire(source)
        self.assertEqual(len(premier_jeu.sources_exemple(c, source.parent)), 2)
        with (modules / "piste.py").open("a", encoding="utf-8") as piste:
            piste.write("from hangar import ailes\n")
        with self.assertRaisesRegex(Refus, "Import relatif") as refus:
            premier_jeu.sources_exemple(c, source.parent)
        self.assertIn("hangar.py · ligne 1", str(refus.exception))

    def test_dependance_absente_refusee_avant_creation_du_jeu(self):
        for fichier, nom in (("courrier.py", "avion-postal"), ("piste.py", "balise")):
            source = self.aerodrome()
            racine = self.racine / nom
            with self.subTest(fichier=fichier), patch.object(premier_jeu, "exemples", return_value={"aerodrome": source}):
                (source.parent / "modeles" / fichier).unlink()
                with self.assertRaisesRegex(Refus, nom):
                    premier_jeu.instancier("aerodrome", racine)
                self.assertFalse(racine.exists())

    def test_escale_et_decor_implicites(self):
        c = lire(premier_jeu.exemples()["ferme"])
        del c["evenement"]
        c["ambiance"] = {"couleurs": {"arbres": ["sorbier"]}}
        with self.assertRaisesRegex(Refus, "sorbier"):
            premier_jeu.sources_exemple(c, self.racine)
        module = self.racine / "modeles/arbre.py"
        module.parent.mkdir()
        module.write_text("from communs import COMMUNS\nCOMMUNS['sorbier'] = lambda: None\n", encoding="utf-8")
        self.assertEqual(premier_jeu.sources_exemple(c, self.racine), [module])
        module.write_text("import communs\ncommuns.ESCALES.update(recolte=lambda: None)\n", encoding="utf-8")
        with self.assertRaisesRegex(Refus, "Deux définitions"):
            premier_jeu.sources_exemple(c, self.racine)

    def test_cle_calculee_jamais_executee(self):
        source = self.aerodrome()
        module = source.parent / "modeles/piste.py"
        module.write_text("import communs as C\nC.COMMUNS[choisir()] = lambda: None\n", encoding="utf-8")
        with self.assertRaisesRegex(Refus, "piste.py.*littérale"):
            premier_jeu.sources_exemple(lire(source), source.parent)

    def test_icone_aerienne_reservee_aux_themes_compatibles(self):
        from usine import controle
        ferme = lire(premier_jeu.exemples()["ferme"])
        del ferme["evenement"]
        ecrire(self.racine / "ferme.json", ferme)
        exemples = [self.racine / "ferme.json", self.aerodrome(), premier_jeu.exemples()["parc-aquatique"]]
        self.assertEqual(controle._evenements(exemples), [])
        defauts = escales.defauts

        def autoriser_vols(c):
            return [] if (escales.choix(c) or {}).get("icone") == "flight" else defauts(c)

        with patch.object(escales, "defauts", side_effect=autoriser_vols):
            erreurs = controle._evenements(exemples)
        self.assertIn("« volcan » passe pour un vol", erreurs)
        self.assertEqual([e.split(" reçoit")[0] for e in erreurs if " reçoit" in e], ["ferme.json", "parc-aquatique.json"])

        def interdire_vols(c):
            return ["Vol interdit"] if (escales.choix(c) or {}).get("icone") == "flight" else defauts(c)

        with patch.object(escales, "defauts", side_effect=interdire_vols):
            self.assertIn("Vol interdit", str(controle._evenements([])))
