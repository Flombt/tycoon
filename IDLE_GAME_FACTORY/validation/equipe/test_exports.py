"""Reprise des exports sur fichiers temporaires. Aucun appel à Blender ni à Unity."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import modeles
from usine.commun import Refus, lire


class Exports(unittest.TestCase):
    def test_nombre_de_processus_blender(self):
        import os
        # Effacer puis restaurer os.environ perd des valeurs vides sous Windows.
        # Tester la lecture sur une copie sans toucher aux processus lancés ensuite.
        with patch.object(os, "environ", dict(os.environ, USINE_BLENDER_PARALLELE="2")):
            self.assertEqual(modeles.paralleles(), 2)
            for valeur in ("-1", "5", "tous"):
                os.environ["USINE_BLENDER_PARALLELE"] = valeur
                with self.assertRaises(Refus):
                    modeles.paralleles()

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.d = Path(temp.name) / "Parc témoin"
        self.c = dict(titre="Jardin", theme="Jardin", ambiance={},
                      installations=[dict(id="roue", paliers=[dict(places=2), dict(places=4)])])
        self.registre = self.d / "Fabrique/modeles.json"
        self.lots = []
        self.manque = ""
        for objet, nom, valeur in ((modeles, "CACHE", self.d / "cache"),
                                   (modeles, "ATELIER", self.d / "atelier"),
                                   (modeles, "blender", lambda: "blender-test"),
                                   (modeles, "EN_PARALLELE", 1),
                                   (subprocess, "run", self.simuler)):
            p = patch.object(objet, nom, valeur)
            p.start()
            self.addCleanup(p.stop)

    def simuler(self, cmd, **kwargs):
        self.assertIn("-b", cmd)
        i = cmd.index("--python-exit-code")
        self.assertLess(i, cmd.index("--python"))
        self.assertGreater(int(cmd[i + 1]), 0)
        self.assertGreater(kwargs["timeout"], 0)
        noms = cmd[cmd.index("--") + 2:]
        self.lots.append(noms)

        def emettre(chemin):
            if chemin == self.manque:
                return
            fichier = self.d / chemin
            fichier.parent.mkdir(parents=True, exist_ok=True)
            if chemin == "Fabrique/fiches/roue.json":
                fichier.write_bytes(json.dumps({"formes": {"1": "forme"}}).encode())
            else:
                fichier.write_bytes(chemin.encode())

        journal = []
        for nom in noms:
            if nom == "palette=1":
                for texture in ("Palette", "Palette_Emission"):
                    emettre(f"Assets/Jeu/Textures/{texture}.png")
                continue
            if "=" in nom or nom == "sans-export":
                continue
            emettre(f"Fabrique/Blender/{nom}.blend")
            if nom != "communs":
                emettre(f"Fabrique/fiches/{nom}.json")
            if nom in ("personnages", "communs"):
                noms_fbx = ["ville-1", "parc-1", "employe"] if nom == "personnages" else ["navette", "escale", "banc"]
                triangles = dict.fromkeys(noms_fbx, 6)
            else:
                triangles = {str(n): {"LOD0": 12} for n in range(1, 11 if nom == "parking" else 3)}
                noms_fbx = [f"{nom}_{n}" for n in triangles]
            for fbx in noms_fbx:
                emettre(f"Assets/Jeu/Modeles/{fbx}.fbx")
            journal.append("RESULTAT " + json.dumps(dict(id=nom, triangles=triangles, defauts=[])))
        return subprocess.CompletedProcess(cmd, 0, "\n".join(journal))

    def fabriquer(self, noms=None, options=()):
        self.lots.clear()
        return modeles.construire(self.c, self.d, noms, options, muet=True)

    def test_only_parking_rebuilt_unless_shared_import(self):
        source = modeles.ATELIER / "grand_parking.py"
        source.parent.mkdir(parents=True)
        source.write_bytes(b"v = 1")
        self.fabriquer()
        source.write_bytes(b"v = 2")
        self.fabriquer()
        self.assertEqual(self.lots, [["parking"]])
        extra = self.d / "Fabrique/modeles/decor.py"
        extra.parent.mkdir(parents=True, exist_ok=True)
        extra.write_bytes(b"import grand_parking")
        self.fabriquer()
        source.write_bytes(b"v = 3")
        self.fabriquer()
        self.assertIn("roue", [i for lot in self.lots for i in lot])

    def test_reprise_par_contenu_de_toutes_les_sorties(self):
        initial = self.fabriquer()
        self.assertEqual(len(self.lots), 2)
        self.assertEqual(len(initial["parking"]["sorties"]), 12)
        self.assertEqual(self.fabriquer(), initial)
        self.assertFalse(self.lots)
        for nom, chemin in (("roue", "Fabrique/fiches/roue.json"), ("roue", "Assets/Jeu/Modeles/roue_2.fbx"),
                            ("communs", "Assets/Jeu/Modeles/banc.fbx"), ("parking", "Fabrique/Blender/parking.blend"),
                            ("personnages", "Assets/Jeu/Modeles/parc-1.fbx"), ("palette", "Assets/Jeu/Textures/Palette.png"),
                            ("palette", "Assets/Jeu/Textures/Palette_Emission.png")):
            fichier = self.d / chemin
            self.assertEqual(initial[nom]["sorties"][chemin], hashlib.sha256(fichier.read_bytes()).hexdigest())
            for suppression in (False, True):
                with self.subTest(chemin=chemin, suppression=suppression):
                    if suppression:
                        fichier.unlink()
                    else:
                        fichier.write_bytes(b"X" * fichier.stat().st_size)
                    self.assertFalse(modeles.a_jour(self.c, self.d))
                    self.assertEqual(self.fabriquer(), initial)
                    self.assertEqual(self.lots, [["palette=1" if nom == "palette" else nom]])
                    self.assertTrue(modeles.a_jour(self.c, self.d))

    def test_formes_reutilisees_seulement_si_sorties_intactes(self):
        self.fabriquer()
        def formes():
            return modeles.formes_valides(self.c, self.d, "roue")
        self.assertEqual(formes(), {"1": "forme"})
        for chemin in ("Assets/Jeu/Modeles/roue_1.fbx", "Fabrique/Blender/roue.blend", "Fabrique/fiches/roue.json"):
            with self.subTest(chemin=chemin):
                fichier = self.d / chemin
                contenu = fichier.read_bytes()
                fichier.write_bytes(b"X" * len(contenu))
                self.assertEqual(formes(), {})
                fichier.unlink()
                self.assertEqual(formes(), {})
                fichier.write_bytes(contenu)
                self.assertEqual(formes(), {"1": "forme"})

    def test_retouches_et_dependances_partagees(self):
        ancien = self.fabriquer()
        self.c["ambiance"]["palette_retouches"] = {"corail": "#0acfe2"}
        nouveau = self.fabriquer()
        self.assertNotEqual(ancien["palette"]["cle"], nouveau["palette"]["cle"])
        self.assertEqual(self.lots[0], ["palette=1"])
        self.c["ambiance"]["palette_retouches"]["corail"] = "0ACFE2"
        self.assertEqual(self.fabriquer()["palette"]["cle"], nouveau["palette"]["cle"])
        propre = self.d / "Fabrique/modeles/partage.py"
        propre.parent.mkdir(parents=True)
        propre.write_text("# deux gabarits", encoding="utf-8")
        self.assertFalse(modeles.a_jour(self.c, self.d))

    def test_gabarit_et_voisin_avec_ou_sans_bom(self):
        dossier = self.d / "Fabrique/modeles"
        dossier.mkdir(parents=True)
        self.c["installations"][0]["decor3d"] = "roue"

        def cles(principal, voisin, rayon=3):
            (dossier / "roue.py").write_text(
                "@gabarit('roue')\ndef roue(n):\n    from outil import rayon as r\n    return r(n)\n",
                encoding=principal)
            (dossier / "outil.py").write_text(f"def rayon(étage): return étage * {rayon}\n", encoding=voisin)
            return modeles.modeles_propres(self.d), modeles.attendus(self.c, self.d)["roue"]

        reference = cles("utf-8", "utf-8")
        self.assertIn("roue", reference[0][0])
        for encodages in (("utf-8-sig", "utf-8"), ("utf-8", "utf-8-sig"), ("utf-8-sig", "utf-8-sig")):
            with self.subTest(encodages=encodages):
                self.assertEqual(cles(*encodages), reference)
        modifie = cles("utf-8-sig", "utf-8-sig", rayon=4)
        self.assertNotEqual(modifie[0][2], reference[0][2])
        self.assertNotEqual(modifie[1], reference[1])

    def test_erreur_de_module_designe_le_fichier(self):
        source = self.d / "Fabrique/modeles/piste.py"
        source.parent.mkdir(parents=True)
        for contenu in (b"\xff", b"def piste(:"):
            with self.subTest(contenu=contenu):
                source.write_bytes(contenu)
                with self.assertRaises(Refus) as refus:
                    modeles.modeles_propres(self.d)
                self.assertIn(source.name, refus.exception.defauts[0])

    def test_controle_et_export_partiel_ne_certifient_pas(self):
        self.fabriquer(["parking"], ["sans-export"])
        self.assertFalse(self.registre.exists())
        self.fabriquer()
        self.fabriquer(["roue"], ["n=1"])
        self.assertNotIn("roue", lire(self.registre))
        self.assertFalse(modeles.a_jour(self.c, self.d))

    def test_blender_en_echec_meme_sans_trace_python(self):
        with patch.object(subprocess, "run", return_value=subprocess.CompletedProcess([], 9, "fin")):
            with self.assertRaisesRegex(Refus, "code 9"):
                self.fabriquer()
        self.assertFalse(self.registre.exists())
        self.fabriquer()
        with patch.object(subprocess, "run", side_effect=subprocess.TimeoutExpired("blender", 900)):
            with self.assertRaisesRegex(Refus, "900 s"):
                self.fabriquer(["roue"])
        self.assertNotIn("roue", lire(self.registre))

    def test_un_fichier_manquant_refuse_son_modele_seul(self):
        self.manque = "Assets/Jeu/Modeles/parking_10.fbx"
        with self.assertRaisesRegex(Refus, "parking_10.fbx"):
            self.fabriquer()
        fait = lire(self.registre)
        self.assertNotIn("parking", fait)
        self.assertIn("roue", fait)

    def test_melange_ou_doublon_dans_un_lot(self):
        self.fabriquer()
        ligne = 'RESULTAT {"id":"roue","triangles":{"1":8},"defauts":[]}\n'
        for journal in ("", ligne, ligne * 2, ligne.replace("roue", "parking"), "RESULTAT {"):
            with self.subTest(journal=journal), patch.object(subprocess, "run", return_value=subprocess.CompletedProcess([], 0, journal)):
                with self.assertRaises(Refus):
                    self.fabriquer(["roue"])
                self.assertNotIn("roue", lire(self.registre))


if __name__ == "__main__":
    unittest.main()
