"""Contrats des cinq contrôles, exécutés sans Unity ou Blender en intégration continue."""
import importlib.util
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
    def test_equipes(self):
        order=[x for _,g in equipe.plan("qa3d",2) for x in g]
        self.assertEqual(order,["qa-geometrie","qa-collisions","qa-compatibilite","qa-vision","qa-chef"])
        for mission in ("jeu","modele"):
            self.assertTrue(set(order)<={x for _,g in equipe.plan(mission,3) for x in g})

    def test_voisins(self):
        def formes(debord):
            box=((-2,-1,0),(2+debord,1,1))
            return list(_rotations((4,2),box,box))
        voisin=[("kiosque",1,formes(0))]
        r=_placements(formes(0),voisin,.01)
        self.assertEqual((r["cases"],r["overlaps"]),(64,0))
        self.assertEqual(_placements(formes(.005),voisin,.01)["overlaps"],0)
        self.assertEqual(_placements(formes(.2),voisin,.01)["structural_overlaps"],16)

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
            ecrire(d/"geometrie-1.json",dict(issues=[],metrics=dict(evaluated=dict(objects={"cube":{}}))))
            ecrire(d/"collisions-1.json",dict(issues=[],metrics=dict(objects=1,frames=[1],paths=1),frames=[dict(frame=1)]))
            ecrire(d/"compatibilite.json",dict(issues=[],metrics=dict(cases=0)))
            views={k:f"images/n1-{k}.png" for k in VUES}
            ecrire(d/"vues.json",dict(views={"1":views},zooms={}))
            (d/"images").mkdir()
            for f in views.values():
                (d/f).write_bytes(bytes.fromhex("89504e470d0a1a0a")+bytes(70))
            r,_,stamp=examiner(d,cfg)
            self.assertEqual(r["verdict"],"À CORRIGER")
            ecrire(d/"vision.json",dict(stamp=stamp,issues=[],levels={"1":dict(status="vu",note="Contrôlé")}))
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


@unittest.skipUnless(importlib.util.find_spec("bpy"), "Python Blender requis")
class MesuresBlender(unittest.TestCase):
    def test_projection_limitee_au_triangle(self):
        from types import SimpleNamespace
        from mathutils import Vector
        from usine.qa3d.collisions import _foot_depth

        triangle = tuple(map(Vector, ((0, 0, 0), (0.000001, 0, 0), (0, 1, 1))))
        for vertices in (triangle, triangle[::-1]):
            mesh = SimpleNamespace(tri=[vertices])
            for y, expected in ((2, None), (1.000000119, None), (0.5, 0.5), (1, 1), (0, 0)):
                for ends in ((-1, 1), (1, -1)):
                    with self.subTest(y=y, ends=ends, vertices=vertices):
                        result = _foot_depth(mesh, [Vector((x, y, 0)) for x in ends])
                        if expected is None:
                            self.assertIsNone(result)
                        else:
                            self.assertIsNotNone(result)
                            self.assertAlmostEqual(result[0], expected)
                            self.assertLessEqual(result[1].z, 1)

    def test_rgb_lineaire_avec_et_sans_diese(self):
        noyau = Path(__file__).resolve().parents[2] / "atelier" / "noyau"
        with patch.object(sys, "path", [str(noyau), *sys.path]):
            from vf import lin
            attendu = lin("EDB899")
            self.assertEqual(lin("#EDB899"), attendu)
            self.assertEqual(lin("#edb899"), attendu)
            self.assertEqual(lin("EDB899FF"), attendu)
            with self.assertRaises(ValueError):
                lin("#EDB899FF")


if __name__=="__main__":
    unittest.main()
