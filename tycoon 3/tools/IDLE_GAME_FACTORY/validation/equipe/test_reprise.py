"""Reprise après altération ou interruption, sur un parc temporaire sans Unity."""
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine, preuves
from usine import plateforme
from usine.commun import Refus, ecrire, lire
from validation.equipe.test_preuves import DossierFictif


class Equilibre(unittest.TestCase):
    def test_equilibre(self):
        with tempfile.TemporaryDirectory() as d, patch.object(chaine.Production, "_neuf", lambda self: False):
            f = Path(d) / "Fabrique"; (f / "fiches").mkdir(parents=True)
            (f / "concept.json").write_text(json.dumps(dict(installations=[], zones=[])), encoding="utf-8")

            def cle(etage="modele-1", triangles=100, places=2):
                n = dict(triangles=triangles, places=[dict(lane=k, ride=[[k, 0, 0]]) for k in range(places)])
                (f / "fiches/bac.json").write_text(json.dumps(dict(id="bac", niveaux={"1": n})), encoding="utf-8")
                p = chaine.Production.__new__(chaine.Production)
                p.d, p.f, p.concept = Path(d), f, {}
                p.etat = dict(etapes=dict(carte=dict(cle="c"), modeles=dict(cle=etage)))
                return p.cle("economie")
            depart = cle()
            self.assertEqual(cle("modele-2", 250), depart)
            self.assertNotEqual(cle(places=3), depart)
            self.assertNotEqual(cle("?"), depart)


class Reprise(DossierFictif, unittest.TestCase):
    def test_remplacement_de_meme_taille_invalide_chaque_etape(self):
        fichiers = {
            "concept": "Fabrique/concept.json",
            "carte": "Fabrique/carte.json",
            "modeles": "Assets/Jeu/Modeles/roue_1.fbx",
            "sons": "Assets/Jeu/Sons/clic.wav",
            "economie": "Fabrique/Site.json",
            "epreuves": "Fabrique/epreuves.json",
            "compilation": "Builds/Revue/Tycoon_Data/Managed/MobileTycoon.dll",
            "paysage": "Fabrique/paysage/paysage.json",
            "revue": "Fabrique/revue/2-fiche.png",
            "livraison": Path(plateforme.pieces()[-1]).as_posix(),
        }
        self.assertEqual(set(fichiers), set(chaine.ETAPES))
        for nom, chemin in fichiers.items():
            with self.subTest(etape=nom):
                self.assertTrue(self.production.faite(nom))
                cible = self.d / chemin
                contenu = cible.read_bytes()
                if cible.suffix == ".json":
                    self.assertIn(b" ", contenu)
                    cible.write_bytes(contenu.replace(b" ", b"\t", 1))
                else:
                    cible.write_bytes(contenu[:-1] + bytes([contenu[-1] ^ 1]))
                self.assertEqual(cible.stat().st_size, len(contenu))
                self.assertFalse(self.production._present(nom))
                self.assertFalse(self.production.faite(nom))
        with patch("usine.qa3d.dossier.exiger_validation"):
            erreurs = "\n".join(preuves.verifier(self.d))
        for nom in fichiers:
            self.assertIn(nom + " · ", erreurs)

    def test_regeneration_differente_invalide_les_dependants(self):
        p = self.production
        ecrire(p.f / "carte.json", {"terrains": {"roue": {}}})
        self.assertFalse(p.faite("carte"))
        with patch.object(p, "_carte", return_value={"terrains": 1}) as faire, patch.object(chaine, "dire"):
            p.executer("carte")
            p.executer("carte")
            faire.assert_called_once()
        reprise = chaine.Production(self.d)
        self.assertTrue(reprise.faite("carte"))
        self.assertFalse(reprise.faite("economie"))
        self.assertTrue(reprise.faite("sons"))

    def test_echec_conserve_dans_le_journal_apres_reprise(self):
        p = self.production
        fichier = p.f / "epreuves.json"
        fichier.unlink()
        (p.f / "circulation.json").unlink()
        with patch.object(p, "_epreuves", return_value={}):
            with self.assertRaisesRegex(Refus, "sans résultat"):
                p.executer("epreuves")
        self.assertEqual(lire(p.f / "etat.json")["etapes"]["epreuves"]["statut"], "à corriger")
        self.assertFalse(chaine.Production(self.d).faite("epreuves"))
        with patch.object(p, "_epreuves", side_effect=lambda: ecrire(fichier, {"defauts": []})), patch.object(chaine, "dire"):
            p.executer("epreuves")
        self.assertTrue(chaine.Production(self.d).faite("epreuves"))
        lignes = (p.f / "historique.jsonl").read_text(encoding="utf-8").splitlines()
        self.assertEqual([json.loads(l)["statut"] for l in lignes], ["en cours", "à corriger", "en cours", "faite"])

    def test_sortie_ajoutee_ou_ancien_cache_et_journaux_toleres(self):
        p = self.production
        dossier = self.d / plateforme.sortie()
        (dossier / "joueur.log").write_text("journal", encoding="utf-8")
        (dossier / "session.tmp").write_bytes(b"provisoire")
        ecrire(p.f / "revue-premiere-minute/revue.json", {"termine": True})
        self.assertTrue(p.faite("livraison"))
        self.assertTrue(p.faite("revue"))
        (dossier / "inattendu.dll").write_bytes(b"nouveau")
        self.assertFalse(p.faite("livraison"))
        p.etat["etapes"]["revue"].pop("sorties")
        self.assertFalse(p.faite("revue"))


if __name__ == "__main__":
    unittest.main()
