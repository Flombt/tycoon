"""Contrats des cinq contrôles, exécutés sans Unity ou Blender en intégration continue."""
import importlib.util
import io
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import equipe
from usine.commun import ecrire, Refus
from usine.qa3d.chef import fusionner
from usine.qa3d.dossier import VUES, digest, examiner, exiger_validation
from usine.qa3d.compatibilite import _placements, _rotations


class Qualite3D(unittest.TestCase):
    def commande(self, jeu, action):
        from usine.qa3d import __main__ as outil
        erreurs = io.StringIO()
        with patch.object(sys, "argv", ["qa3d", action, str(jeu), "exemple"]), \
                patch.object(sys, "stderr", erreurs), patch.object(sys, "stdout", io.StringIO()):
            code = outil.main()
        return code, erreurs.getvalue()

    def test_publication_verrou_bref_et_dossier_existant(self):
        from usine.qa3d import __main__ as outil
        refus = PermissionError("indice temporaire")
        refus.winerror = 5
        with tempfile.TemporaryDirectory() as dossier, patch.object(outil.time, "sleep") as pause:
            source, cible = Path(dossier)/"audit", Path(dossier)/"sortie"
            source.mkdir()
            with patch.object(Path, "rename", side_effect=[refus, refus, cible]) as action:
                outil.publier_dossier(source, cible)
                self.assertEqual((action.call_count, pause.call_count), (3, 2))
            with patch.object(Path, "rename", side_effect=refus) as action:
                with self.assertRaises(PermissionError):
                    outil.publier_dossier(source, cible)
                self.assertEqual(action.call_count, 6)
            cible.mkdir()
            with self.assertRaises(FileExistsError):
                outil.publier_dossier(source, cible)
            self.assertTrue(source.is_dir() and cible.is_dir())

    def test_paralleles_qa3d(self):
        from usine.qa3d import __main__ as outil
        with tempfile.TemporaryDirectory() as dossier:
            jeu = Path(dossier)
            # Les actions qui permettent de refaire les déclarations restent accessibles.
            ecrire(jeu/"Fabrique/Parametres3D/exemple.json", {"regles": "anciennes"})
            for action in ("declarer", "mesurer", "analyser"):
                for valeur in ("1", "4", "invalide"):
                    with self.subTest(action=action, valeur=valeur), \
                            patch.object(os, "environ", {**os.environ, "USINE_BLENDER_PARALLELE": valeur}), \
                            patch.object(outil, "ThreadPoolExecutor", autospec=True) as pool:
                        pool.return_value.__enter__.return_value.map.return_value = ()
                        code, message = self.commande(jeu, action)
                        if valeur == "invalide":
                            self.assertEqual(code, 2)
                            self.assertIn("USINE_BLENDER_PARALLELE", message)
                            pool.assert_not_called()
                        else:
                            self.assertEqual((code, message), (0, ""))
                            pool.assert_called_once_with(max_workers=int(valeur))

    def test_avis_intact_mais_declarations_perimees(self):
        from usine.qa3d import __main__ as outil, dossier
        from usine.qa3d.declarer import version
        cfg = {"name": "exemple", "stamp": "v1"}
        bilan = {"verdict": "VALIDÉ"}
        plan = {"installations": [{"id": "exemple"}]}
        with tempfile.TemporaryDirectory() as tmp, \
                patch.object(os, "environ", {**os.environ, "USINE_BLENDER_PARALLELE": "invalide"}), \
                patch.object(dossier, "parametrer", return_value=cfg), patch.object(outil, "parametrer", return_value=cfg), \
                patch.object(dossier, "examiner", return_value=(bilan, {}, "avis")) as admission, \
                patch.object(outil, "examiner", return_value=(bilan, {}, "avis")) as lecture, \
                patch.object(outil, "rapport") as rapport:
            jeu = Path(tmp)
            params = jeu/"Fabrique/Parametres3D/exemple.json"
            ecrire(dossier.chemin(jeu, cfg)/"chef.json", bilan)
            ecrire(params, {"regles": "anciennes"})
            with self.assertRaisesRegex(Refus, "Déclarations 3D"):
                exiger_validation(jeu, plan)
            for action in ("conclure", "verifier"):
                code, message = self.commande(jeu, action)
                self.assertEqual(code, 2)
                self.assertIn("qa3d declarer", message)
            admission.assert_not_called()
            lecture.assert_not_called()
            rapport.assert_not_called()
            ecrire(params, {"regles": version()})
            exiger_validation(jeu, plan)
            for action in ("conclure", "verifier"):
                self.assertEqual(self.commande(jeu, action), (0, ""))
            admission.assert_called_once()
            self.assertEqual(lecture.call_count, 2)
            rapport.assert_called_once()

    @unittest.skipUnless(importlib.util.find_spec("PIL"), "Pillow requis pour les PNG")
    def test_planches_sans_avis_ni_redimensionnement(self):
        from PIL import Image
        from usine.qa3d.__main__ import planches
        with tempfile.TemporaryDirectory() as dossier:
            p = Path(dossier)
            vues = {k: k+".png" for k in VUES}
            ecrire(p/"vues.json", dict(views={"1": vues}, zooms={}))
            for cle, nom in vues.items():
                image = Image.new("RGB", (486, 864) if cle == "echelle" else (720, 456), "white")
                image.putpixel((image.width-1, image.height-1), (255,0,0))
                image.save(p/nom)
            planches(p, p/"planches")
            with Image.open(p/"planches/n1.png") as vue:
                self.assertEqual(vue.getpixel((8+719, 32+455)), (255,0,0))
                self.assertEqual(vue.getpixel((1464+485, 32+863)), (255,0,0))
            self.assertFalse((p/"vision.json").exists())
            self.assertFalse((p/"chef.json").exists())
            Image.new("RGB", (8, 8)).save(p/vues["jeu"])
            with self.assertRaisesRegex(ValueError, "Taille"):
                planches(p, p/"planches")

    def test_mesure_sans_visa(self):
        from usine.qa3d import __main__ as outil
        from types import SimpleNamespace
        with tempfile.TemporaryDirectory() as dossier:
            jeu = Path(dossier)
            source = jeu / "Fabrique/Blender/test.blend"
            source.parent.mkdir(parents=True)
            source.write_bytes(b"fichier de travail")
            cfg = dict(name="test", sha256=digest(source), stamp="a")
            dest = jeu / "Fabrique/Mesures3D/test/a"
            def mesurer(cmd, **kwargs):
                self.assertIn("--disable-autoexec", cmd)
                self.assertIn("--mesures", cmd)
                copie = Path(cmd[cmd.index("--") + 1])
                self.assertNotEqual(copie, source.parent)
                ecrire(copie / "mesures.json", dict(stamp="a", levels={}, issues=[]))
                return SimpleNamespace(returncode=0)
            with patch.object(outil.modeles,"blender",return_value="blender"), \
                    patch.object(outil.subprocess,"run",side_effect=mesurer), \
                    patch.object(outil,"parametrer",return_value=cfg):
                outil.analyser(jeu, cfg, dest, mesures=True)
            self.assertTrue((dest/"mesures.json").is_file())
            self.assertFalse((dest/"chef.json").exists())
            self.assertFalse((dest/"vision.json").exists())
            self.assertFalse((jeu/"Fabrique/Qualite3D").exists())

    def test_equipes(self):
        order=[x for _,g in equipe.plan("qa3d",2) for x in g]
        self.assertEqual(order,["qa-geometrie","qa-collisions","qa-compatibilite","qa-vision","qa-chef"])
        for mission in ("jeu","modele"):
            self.assertTrue(set(order)<={x for _,g in equipe.plan(mission,3) for x in g})

    def test_voisins(self):
        from usine.qa3d.dossier import exiger_voisins
        cfg = dict(name="parc", levels={"1": {}}, neighbours={"a":{"niveaux":[1]}, "b":{"niveaux":[1,2]}})
        p = dict(cases=192, by_neighbour={"a":dict(cases=64), "b":dict(cases=128)})
        exiger_voisins({"levels":{"1":dict(placements=p)}}, cfg)
        p["by_neighbour"]["a"]["cases"] = 128
        p["by_neighbour"]["b"]["cases"] = 64
        with self.assertRaisesRegex(ValueError, "rotations"):
            exiger_voisins({"levels":{"1":dict(placements=p)}}, cfg)

    def test_budget_distances(self):
        from usine.qa3d.__main__ import budgets
        self.assertEqual((7504, 6832, 6736), budgets(dict(LOD0=768, LOD1=96, Mobile_plateau=6736)))
        self.assertEqual((13, 9, 3), budgets(dict(LOD0=10, LOD1=6, Eau=2, Verre=1)))

    def test_rotations(self):
        def formes(debord):
            box=((-2,-1,0),(2+debord,1,1))
            return list(_rotations((4,2),box,box))
        voisin=[("kiosque",1,formes(0))]
        r=_placements(formes(0),voisin,.01)
        self.assertEqual((r["cases"],r["overlaps"]),(64,0))
        self.assertEqual(_placements(formes(.005),voisin,.01)["overlaps"],0)
        self.assertEqual(_placements(formes(.2),voisin,.01)["structural_overlaps"],16)

    def test_reserve_visuelle_sans_coordonnees(self):
        from usine.qa3d.__main__ import rapport
        ref = dict(id="V1", agent="vision", level=1, severity="MINEUR", code="V_LISIBILITE",
                   object="Auvent", measure="Vue du dessus", problem="Caisse masquée", correction="Revoir le store",
                   status="observé", image="images/n1-jeu.png")
        avis = dict(levels={"1": dict(status="vu", note="Plongée relue")}, issues=[ref])
        bilan = fusionner([], avis, [1])
        self.assertEqual(bilan["counts"]["MINEUR"], 1)
        with tempfile.TemporaryDirectory() as tmp:
            p = Path(tmp)
            ecrire(p/"mesures.json", dict(cases=0, overlaps=0, version="test",
                   levels={"1":dict(export={"LOD0":12}, objects=1, pairs_per_frame=0, paths=1, triangles=12)}))
            ecrire(p/"vues.json", dict(views={"1": {k: f"images/n1-{k}.png" for k in VUES}}))
            rapport(p, dict(title="Kiosque", neighbours={}, footprint=[5,4], tolerance=.01, radius=.22,
                            height=1.6, camera=[45,15], sha256="test", stamp="test"), dict(bilan, closed=[]))
            for fichier in ("problemes.csv", "Rapport.html"):
                texte = (p/fichier).read_text(encoding="utf-8-sig")
                self.assertIn("Voir image", texte)
                self.assertIn("Caisse masquée", texte)

    def test_arbitrage(self):
        v=dict(levels={"1":dict(status="vu",note="Vue et échelle relues")},issues=[])
        self.assertEqual(fusionner([],None,[1])["verdict"],"À CORRIGER")
        self.assertEqual(fusionner([],v,[1,2])["missing_levels"],[2])
        self.assertEqual(fusionner([],v,[1])["verdict"],"VALIDÉ")
        m=dict(id="P1",agent="collisions",level=1,severity="BLOQUANT",code="EMPRISE_X",
               object="Toit",position=[1.,0.,0.],measure="12 cm",problem="Débord",correction="Revoir le bord",
               status="mesuré",image="images/n1-zone-01.png")
        v["issues"]=[dict(m,id="V1",agent="vision",related_id="P1",position=None,
                          status="observé",measure="Semble dégagé",severity="MINEUR")]
        r=fusionner([m,dict(m,id="P2",agent="compatibilite"),dict(m,id="P3",position=[2,0,0])],v,[1])
        self.assertEqual((r["verdict"],r["deduplicated"],r["counts"]["BLOQUANT"]),("REJETÉ",2,2))
        self.assertEqual(r["issues"][0]["measure"],"12 cm")
        v["issues"][0]["related_id"]="P0"
        with self.assertRaises(ValueError):
            fusionner([m],v,[1])

    def test_reserve_visuelle_sur_mesure_mineure(self):
        m=dict(id="P1",agent="geometrie",level=1,severity="MINEUR",code="G_OVERLAP",
               object="Toit",position=[1.,0.,0.],measure="12 cm²",problem="Recouvrement",
               correction="Examiner",status="mesuré",image="images/n1-zone-01.png")
        v=dict(levels={"1":dict(status="vu",note="Vues examinées")},issues=[
            dict(m,id="V1",agent="vision",related_id="P1",status="à vérifier",
                 severity="IMPORTANT",measure="Possible scintillement")])
        r=fusionner([m],v,[1])
        self.assertEqual((r["verdict"],r["pending_issues"]),("À CORRIGER",["P1"]))
        self.assertEqual((r["issues"][0]["measure"],r["issues"][0]["severity"]),("12 cm²","MINEUR"))

    def test_preuves_et_reprise(self):
        with tempfile.TemporaryDirectory() as dossier:
            d=Path(dossier)
            (d/"copie.blend").write_bytes(b"fixture")
            cfg=dict(name="exemple",sha256=digest(d/"copie.blend"),stamp="v1",
                     levels={"1":dict(paths={"allee":[]})},neighbours={})
            ecrire(d/"entree.json",cfg)
            ecrire(d/"mesures.json",dict(stamp="v1",levels={"1":{}},issues=[],cases=0))
            ecrire(d/"geometrie-1.json",dict(issues=[],metrics=dict(origins={"cube":{}},evaluated=dict(objects={"cube":{}}))))
            ecrire(d/"collisions-1.json",dict(issues=[],metrics=dict(objects=1,frames=[1],paths=1),frames=[dict(frame=1)]))
            ecrire(d/"compatibilite.json",dict(issues=[],metrics=dict(cases=0,
                       levels={"1":dict(placements=dict(cases=0,by_neighbour={}))})))
            views={k:f"images/n1-{k}.png" for k in VUES}
            ecrire(d/"vues.json",dict(views={"1":views},zooms={}))
            (d/"images").mkdir()
            for f in views.values():
                (d/f).write_bytes(bytes.fromhex("89504e470d0a1a0a")+bytes(70))
            r,_,stamp=examiner(d,cfg)
            self.assertEqual(r["verdict"],"À CORRIGER")
            ecrire(d/"vision.json",dict(stamp=stamp,issues=[],levels={"1":dict(status="vu",note="Contrôlé",vues=sorted(VUES))}))
            r=examiner(d,cfg)[0]
            self.assertEqual(r["verdict"],"VALIDÉ")
            ecrire(d/"chef.json",r)
            with patch("usine.qa3d.dossier.parametrer",return_value=cfg), patch("usine.qa3d.dossier.chemin",return_value=d):
                plan={"installations":[{"id":"exemple"}]}
                exiger_validation(d,plan)
                ecrire(d/"contre-mesures.json",dict(stamp="périmé",points={}))
                with self.assertRaises(Refus):
                    exiger_validation(d,plan)
                (d/"contre-mesures.json").unlink()
                img=d/views["jeu"]
                img.write_bytes(img.read_bytes()+b"nouvelle version")
                with self.assertRaises(Refus):
                    exiger_validation(d,plan)
                img.unlink()
                with self.assertRaises(Refus):
                    exiger_validation(d,plan)


if __name__=="__main__":
    unittest.main()
