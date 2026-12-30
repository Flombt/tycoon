"""Dossiers de preuves synthétiques, sans projet Unity et sans exécution du jeu."""
import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine, modeles, parking, preuves


class Preuves(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.d = Path(temp.name) / "Vérification fictive"

        def simuler(nom, valeur=None):
            p = self.d / nom
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_text(json.dumps(valeur) if valeur else "témoin", encoding="utf-8")

        concept = dict(titre="A", theme="A", ambiance={}, installations=[dict(id="roue", paliers=[{}])])
        simuler("Fabrique/concept.json", concept)
        p = chaine.Production(self.d)
        self.etat = p.etat
        etapes = self.etat["etapes"]
        for nom in chaine.ETAPES:
            etapes[nom] = dict(statut="faite", cle=p.cle(nom))
        for nom, champ, valeur in (("economie", "profils", {"actif": 43}),
                                    ("epreuves", "mesures", {"visiteurs": 75}),
                                    ("revue", "verifie", ["Fluidité"])):
            etapes[nom]["mesures"] = valeur if nom == "epreuves" else {champ: valeur}
        simuler("Fabrique/etat.json", self.etat)
        simuler("Fabrique/equilibre.json", dict(defauts=[], profils={"actif": 43}))
        simuler("Fabrique/epreuves.json", dict(defauts=[], mesures={"visiteurs": 75}))
        simuler("Fabrique/revue/revue.json", dict(termine=True, defauts=[], verifie=["Fluidité"],
                                                  mesures=[dict(nom="temps", valeur=1)]))
        for nom in ("Fabrique/Site", "Fabrique/carte", "Fabrique/prix", "Fabrique/fiches/personnages"):
            simuler(nom + ".json", {"présent": True})
        cles = modeles.attendus(p.concept, p.d)
        registre = {nom: dict(cle=cle) for nom, cle in cles.items()}
        registre["personnages"]["triangles"] = {"ville-1": 1584}
        simuler("Fabrique/modeles.json", registre)
        simuler("Assets/Jeu/Modeles/ville-1.fbx")
        simuler("Fabrique/sons.json", {"mesures": {"clic": 0.1}})
        simuler("Assets/Jeu/Donnees/Sons.json", {"sons": [{"cle": "clic"}]})
        simuler("Assets/Jeu/Sons/clic.wav")
        for nom in cles:
            simuler(f"Fabrique/Blender/{nom}.blend")
        for nom in ("navette", "escale"):
            simuler(f"Assets/Jeu/Modeles/{nom}.fbx")
        for nom, taille in (("parking", len(parking.NIVEAUX)), ("roue", 1)):
            niveaux = {str(n): {"volume": 1} for n in range(1, taille + 1)}
            simuler(f"Fabrique/fiches/{nom}.json", dict(niveaux=niveaux))
            for n in niveaux:
                simuler(f"Assets/Jeu/Modeles/{nom}_{n}.fbx")
        for n in range(1, len(parking.NIVEAUX) + 1):
            simuler(f"Fabrique/revue/8-parking-{n:02}.png")
        simuler("Fabrique/revue/premiere-image.html")
        simuler("Fabrique/revue/premiere-image.json", {"jeu": {}, "reference": {}})
        for vue in ("1-accueil", "2-fiche", "4-parc-complet", "7-vedette"):
            simuler(f"Fabrique/revue/{vue}.png")
        for nom in ("Builds/Revue/Tycoon.exe", "Builds/Windows/Tycoon.exe", "Jouer.cmd", "START_HERE.md",
                    "Builds/Windows/UnityPlayer.dll", "Builds/Windows/Tycoon_Data/globalgamemanagers"):
            simuler(nom)
        # l'économie dépend des places des fiches : les empreintes se notent une fois les modèles écrits, comme en production
        for nom in chaine.ETAPES:
            etapes[nom]["cle"] = p.cle(nom)
        simuler("Fabrique/etat.json", self.etat)

    def test_economie_suit_les_places(self):
        f = self.d / "Fabrique/fiches/roue.json"
        f.write_text(json.dumps(dict(niveaux={"1": {"volume": 1, "places": [1]}})), encoding="utf-8")
        self.assertIn("economie · empreinte périmée", preuves.verifier(self.d))

    def test_coherent_sans_modification(self):
        def instantane():
            return {p: p.read_bytes() for p in self.d.rglob("*") if p.is_file()}
        avant = instantane()
        self.assertEqual(preuves.verifier(self.d), [])
        self.assertEqual(instantane(), avant)

    def test_son_et_personnage_perdus(self):
        for chemin in ("Assets/Jeu/Modeles/ville-1.fbx", "Assets/Jeu/Sons/clic.wav"):
            (self.d / chemin).unlink()
        erreurs = str(preuves.verifier(self.d))
        self.assertIn("ville-1.fbx", erreurs)
        self.assertIn("clic.wav", erreurs)

    def test_etat_refuse_un_faux_termine(self):
        (self.d / "Jouer.cmd").unlink()
        with self.assertRaisesRegex(chaine.Refus, "Jouer.cmd"):
            chaine.resume(chaine.Production(self.d))

    def test_exe_isole(self):
        (self.d / "Builds/Windows/UnityPlayer.dll").unlink()
        self.assertIn("UnityPlayer.dll", str(preuves.verifier(self.d)))

    def test_etat_fait_preuves_manquantes(self):
        manquants = ("Fabrique/modeles.json", "Fabrique/fiches/roue.json", "Fabrique/epreuves.json",
                     "Fabrique/revue/7-vedette.png", "Builds/Windows/Tycoon.exe", "Jouer.cmd")
        for nom in manquants:
            (self.d / nom).unlink()
        erreurs = "\n".join(preuves.verifier(self.d)).replace("\\", "/")
        for nom in manquants:
            self.assertIn(nom, erreurs)

    def test_revue_inachevee_et_echec_du_banc(self):
        for nom, changement in (("revue/revue", dict(termine=False)), ("epreuves", dict(defauts=["collision"])),
                                ("equilibre", dict(profils={"actif": 99}))):
            p = self.d / f"Fabrique/{nom}.json"
            p.write_text(json.dumps(json.loads(p.read_text(encoding="utf-8")) | changement), encoding="utf-8")
        erreurs = "\n".join(preuves.verifier(self.d))
        for motif in ("inachevée", "collision", "profils"):
            self.assertIn(motif, erreurs)

    def test_perime_ou_interrompu(self):
        p = self.d / "Fabrique/concept.json"
        p.write_bytes(p.read_bytes() + b"\n")
        self.etat["etapes"]["livraison"]["statut"] = "en cours"
        (self.d / "Fabrique/etat.json").write_text(json.dumps(self.etat), encoding="utf-8")
        erreurs = "\n".join(preuves.verifier(self.d))
        self.assertIn("concept · empreinte périmée", erreurs)
        self.assertIn("livraison · étape", erreurs)

    def test_invalide_ou_inexistant(self):
        (self.d / "Fabrique/etat.json").write_text("{", encoding="utf-8")
        self.assertTrue(preuves.verifier(self.d))
        inconnu = self.d / "inconnu"
        self.assertTrue(preuves.verifier(inconnu))
        self.assertFalse(inconnu.exists())


if __name__ == "__main__":
    unittest.main()
