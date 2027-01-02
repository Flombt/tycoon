"""Finition automatique et mesure des trajets, vérifiées dans Blender sur une petite scène fabriquée."""
import json
import shutil
import subprocess
import tempfile
import sys
import unittest
from pathlib import Path

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[1]))
from usine import conception, modeles, unity
from atelier import themes, traces


def recettes_motifs():
    """Un fruit sur le chariot de la ferme et un poisson sur le pavillon du lagon."""
    for exemple, cle, motif in (
        ("ferme", "gouter", dict(fond="pave", face="a", contour=[
            [0, 7], [1, 9], [3, 10], [2, 8], [1, 7], [3, 7.5], [5, 6], [5.5, 4],
            [4, 1], [2, 0], [0, .6], [-2, 0], [-4, 1], [-5.5, 4], [-5, 6], [-3, 7.5]])),
        ("parc-aquatique", "boutique", dict(fond="nuit", face="b", contour=[
            [-5, 3], [-2, 1], [0, 2.5], [1, 4], [2.4, 2.5], [4, 2], [6, 0], [4, -2],
            [1, -2.5], [-2, -1], [-5, -3], [-4, 0]])),
    ):
        concept = json.loads((ICI.parents[1] / "exemples" / f"{exemple}.json").read_bytes())
        lieu = next(i for i in concept["installations"] if i["id"] == cle)
        lieu.pop("totem", None)
        lieu["motif"] = motif
        yield conception.exiger(concept), cle


class Finition(unittest.TestCase):
    def test_retouche_de_motif_isolee(self):
        for concept, cle in recettes_motifs():
            with self.subTest(kiosque=cle), tempfile.TemporaryDirectory() as dossier:
                premier = modeles.attendus(concept, Path(dossier))
                lieu = next(i for i in concept["installations"] if i["id"] == cle)
                lieu["motif"]["contour"][0][0] -= .1
                nouveau = modeles.attendus(conception.exiger(concept), Path(dossier))
                self.assertEqual([n for n in premier if premier[n] != nouveau[n]], [cle])

    def test_motifs_en_relief_sur_cinq_niveaux(self):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")

        def executer(*arguments):
            r = subprocess.run([blender, "-b", "--factory-startup", "--disable-autoexec", "--python-exit-code", "1",
                                *arguments], capture_output=True, encoding="utf-8", errors="replace", timeout=180)
            self.assertEqual(r.returncode, 0, (r.stdout + r.stderr)[-1500:])
            return r.stdout.splitlines()

        lecture = """import bpy, json
from math import sin, cos, radians

def hauteurs(*objets):
    # Coordonnée selon la normale à la façade projetée par atelier/batir.vue.
    # Son terme en x s'annule, y compris pour un niveau rangé loin du centre.
    a, h = radians(46), radians(-11.5)
    for o in objets:
        for v in o.data.vertices:
            p = o.matrix_world @ v.co
            yield sin(a) * p.y + cos(a) * cos(h) * p.z

for col in bpy.data.collections:
    for obj in col.objects:
        if not obj.name.startswith("Motif en relief"):
            continue
        cadre, = [o for o in col.objects if o.name.startswith("Cadre de l’insigne")]
        ecart = None
        if int(col.name.rsplit(" N", 1)[-1]) >= 3:
            plaque, = [o for o in col.objects if o.name.startswith("enseigne")]
            ecart = min(hauteurs(cadre, obj)) - max(hauteurs(plaque))
        print("INSIGNE " + json.dumps(dict(niveau=col.name, sommets=len(obj.data.vertices),
            face=[m.name for m in obj.data.materials], cadre=[m.name for m in cadre.data.materials],
            volume=all(v > 0 for v in obj.dimensions), ecart=ecart)))
"""
        for concept, cle in recettes_motifs():
            with self.subTest(kiosque=cle), tempfile.TemporaryDirectory() as dossier:
                racine = Path(dossier)
                fab = racine / "Fabrique"
                fab.mkdir()
                (fab / "concept.json").write_text(json.dumps(concept), encoding="utf-8")
                lignes = executer("--python", str(ICI.parents[1] / "atelier/batir.py"), "--", dossier, cle)
                bilan, = [json.loads(l[9:]) for l in lignes if l.startswith("RESULTAT ")]
                self.assertEqual(bilan["id"], cle)
                self.assertEqual(bilan["defauts"], [])
                fiche = json.loads((fab / "fiches" / f"{cle}.json").read_bytes())["niveaux"]
                lieu = next(i for i in concept["installations"] if i["id"] == cle)
                largeur, profondeur = lieu["emprise"]
                for n, palier in enumerate(lieu["paliers"], 1):
                    niveau = fiche[str(n)]
                    self.assertTrue((racine / "Assets/Jeu/Modeles" / f"{cle}_{n}.fbx").stat().st_size)
                    self.assertEqual(len(niveau["places"]), palier["places"])
                    self.assertEqual(len(niveau["employes"]), palier["places"])
                    for place in niveau["places"]:
                        self.assertEqual(place["access"][:3], [-largeur / 4, 0, -profondeur / 2 + .15])
                        self.assertEqual(place["leave"][-3:], [largeur / 4, 0, -profondeur / 2 + .15])
                # Ouvrir la source exportée à neuf. Une fiche valide ne prouve pas la présence de l'insigne.
                lignes = executer(str(fab / "Blender" / f"{cle}.blend"), "--python-expr", lecture)
                objets = [json.loads(l[8:]) for l in lignes if l.startswith("INSIGNE ")]
                self.assertCountEqual([o["niveau"] for o in objets], [f"{cle} N{n}" for n in range(1, 6)])
                points, fond, face = traces.insigne(lieu["motif"])
                couleurs = themes.nuancer(themes.couleurs(concept["ambiance"]), themes.teinte(concept, lieu))
                for o in objets:
                    self.assertTrue(o["volume"])
                    self.assertEqual(o["sommets"], 2 * len(points))
                    self.assertEqual(o["face"], ["VF " + couleurs[face]])
                    self.assertIn("VF " + couleurs[fond], o["cadre"])
                    if o["ecart"] is not None:
                        self.assertGreater(o["ecart"], 0, o["niveau"] + " · le médaillon masque le nom")

    def test_produits_sur_kiosque_bas(self):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")

        def lancer(*args):
            r = subprocess.run([blender, "-b", "--factory-startup", "--disable-autoexec", "--python-exit-code", "1",
                                *args], capture_output=True, encoding="utf-8", errors="replace", timeout=180)
            self.assertEqual(r.returncode, 0, (r.stdout + r.stderr)[-1500:])
            return r.stdout.splitlines()

        lecture = """import bpy, bmesh, json
from mathutils.bvhtree import BVHTree

def arbre(obj):
    return BVHTree.FromPolygons([obj.matrix_world @ v.co for v in obj.data.vertices],
                                [p.vertices[:] for p in obj.data.polygons])

for col in bpy.data.collections:
    for obj in col.objects:
        if not obj.name.startswith(("Gaufre en relief", "Jus et paille")):
            continue
        toiture, = [o for o in col.objects if o.name.startswith("Toiture")]
        mesh = bmesh.new()
        mesh.from_mesh(obj.data)
        creux = sum(obj.data.materials[f.material_index].name == "VF sombre" for f in mesh.faces)
        print("PRODUIT " + json.dumps(dict(niveau=col.name, nom=obj.name, creux=creux,
            ferme=all(e.is_manifold and e.is_contiguous for e in mesh.edges),
            surface=min(f.calc_area() for f in mesh.faces),
            pied=min((obj.matrix_world @ v.co).z for v in obj.data.vertices),
            contacts=len(arbre(obj).overlap(arbre(toiture))),
            matieres=[m.name for m in obj.data.materials])))
        mesh.free()
"""
        concept = json.loads((ICI.parents[1] / "exemples/fete-foraine.json").read_bytes())
        produits = {"gaufres": "gaufre", "barbe": "jus"}
        for lieu in concept["installations"]:
            if lieu["id"] in produits:
                lieu.update(totem=produits[lieu["id"]], hauteur=4.15)
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier) / "Fabrique"
            fab.mkdir()
            (fab / "concept.json").write_text(json.dumps(conception.exiger(concept)), encoding="utf-8")
            lignes = lancer("--python", str(ICI.parents[1] / "atelier/batir.py"), "--", dossier, *produits)
            controles = [json.loads(l[9:]) for l in lignes if l.startswith("RESULTAT ")]
            self.assertCountEqual([b["id"] for b in controles], produits)
            for b in controles:
                self.assertEqual(b["defauts"], [])
                cle = b["id"]
                lignes = lancer(str(fab / "Blender" / f"{cle}.blend"), "--python-expr", lecture)
                objets = [json.loads(l[8:]) for l in lignes if l.startswith("PRODUIT ")]
                self.assertCountEqual([o["niveau"] for o in objets], [f"{cle} N{n}" for n in range(1, 6)])
                for o in objets:
                    self.assertTrue(o["ferme"], o)
                    self.assertGreater(o["surface"], 0)
                    self.assertEqual(o["contacts"], 0, o)
                    self.assertGreater(o["pied"], 3.2)
                    if produits[cle] == "gaufre":
                        self.assertEqual(o["creux"], 9)
                    else:
                        self.assertIn("VF framboise", o["matieres"])
                        self.assertIn("VF orange", o["matieres"])

    def lancer(self, script, preuve):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1", "-P", str(ICI / script)],
                           capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=600)      # cinq minutes ne suffisent pas quand un autre jeu se fabrique à côté
        self.assertIn(preuve, r.stdout, (r.stdout + r.stderr)[-1500:])

    def test_scene(self):
        self.lancer("controle_finition.py", "CONTROLE_FINITION_OK")

    def test_pente_immergee_et_bord_sec(self):
        """Une rampe sous l'eau garde sa pente. La rive émergée garde sa marche à la sortie."""
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        usine = ICI.parents[1]
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier) / "Fabrique"
            fab.mkdir()
            shutil.copyfile(usine / "exemples/parc-aquatique.json", fab / "concept.json")
            r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1",
                                "--python", str(usine / "atelier" / "batir.py"), "--", dossier, "vagues", "n=1"],
                               capture_output=True, encoding="utf-8", errors="replace", timeout=180)
            self.assertEqual(r.returncode, 0, (r.stdout + r.stderr)[-1500:])
            niveau = json.loads((fab / "fiches/vagues.json").read_bytes())["niveaux"]["1"]
            self.assertGreater(len(niveau["places"]), 1)
            for place in niveau["places"]:
                for nom in ("access", "leave"):
                    trajet = place[nom]
                    marches = []
                    for i in range(3, len(trajet), 3):
                        x, y, z, a, b, c = trajet[i-3:i+3]
                        if abs(y-b) > .035 and (a-x)**2 + (c-z)**2 < .05**2:
                            marches.append((y, b))
                    self.assertTrue(marches, f"{nom} · la marche du bord sec a disparu")
                    self.assertGreaterEqual(min(min(m) for m in marches), -.06,
                                            f"{nom} · marche ajoutée sous l'eau {marches}")

    def test_vitrages_des_offices_et_masques_dans_les_modules(self):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        atelier = ICI.parents[1] / "atelier"
        script = """import sys
sys.path[:0] = sys.argv[sys.argv.index('--')+1:]
import vf, gabarits as G, themes, communs, offices
from mathutils.bvhtree import BVHTree
from usine.commun import CAMERA
vf.MOD[0] = 1
for forme in sorted(offices.STYLES):
    vf.PILE[-1] = buf = vf.Buf()
    vf.CACHE.clear()
    vf.ANCS[:] = [[]]
    ambiance = {'palette':'ferme', 'office':{'style':forme}}
    G.s.C = dict(themes.couleurs(ambiance), ambiance_=ambiance)
    communs.point_information()
    arbre = BVHTree.FromPolygons(buf.v, buf.f)
    noms = buf.m
    ancres = [r for r in vf.ANCS[0] if r.get('t')=='lecture']
    assert len(ancres)==2, forme
    assert not G.verifier_lecture(arbre, noms, ancres, CAMERA), forme
    # Placer un volet devant les deux points, sans toucher ni le vitrage ni les cibles.
    q = ancres[0]['p']
    vf.box((q.x+.35, q.y-.25, q.z+.27), (1.1, .08, .3), 'volet')
    masque = BVHTree.FromPolygons(buf.v, buf.f)
    erreurs = G.verifier_lecture(masque, buf.m, ancres, CAMERA)
    assert len(erreurs) == 2 and all('volet' in e for e in erreurs), (forme, erreurs)
    perdu = dict(ancres[0], p=(40, 35, 38))
    assert 'surface' in G.verifier_lecture(arbre, noms, [perdu], CAMERA)[0]
    assert G.verifier_lecture(arbre, noms, [dict(t='employe')], CAMERA) == []
for texte, pos in [(' ', (0, 0, 0)), ('centre', (1, 0)), ('vide', (0, 0, float('nan')))]:
    try: G.point_a_lire(texte, pos)
    except ValueError: continue
    raise AssertionError((texte, pos))
print('CARREAUX_OK')
"""
        r = subprocess.run([blender, "-b", "--factory-startup", "--disable-autoexec", "--python-exit-code", "1",
                            "--python-expr", script, "--", str(atelier), str(atelier / "noyau"), str(atelier.parent)],
                           capture_output=True, encoding="utf-8", errors="replace", timeout=120)
        self.assertEqual(r.returncode, 0, (r.stdout + r.stderr)[-1500:])
        self.assertIn("CARREAUX_OK", r.stdout)

    def test_angle_de_vue_invalide_les_projections_des_batiments_et_de_l_office(self):
        from unittest.mock import patch
        from usine import commun
        concept, _ = next(recettes_motifs())
        with tempfile.TemporaryDirectory() as dossier:
            avant = modeles.attendus(concept, Path(dossier))
            with patch.object(commun, "CAMERA", (34, commun.CAMERA[1])):
                apres = modeles.attendus(concept, Path(dossier))
            self.assertEqual({nom for nom in avant if avant[nom] != apres[nom]},
                             {i["id"] for i in concept["installations"]} | {"communs"})

    def test_enseigne_reservee_aux_niveaux_munis_du_panneau(self):
        concept = json.loads((ICI.parents[1] / "exemples/ferme.json").read_bytes())
        entree = next(i for i in concept["installations"] if i["role"] == "entrance")
        concept["installations"] = [entree]
        with tempfile.TemporaryDirectory() as dossier:
            racine = Path(dossier)
            fiches = racine / "Fabrique/fiches"
            fiches.mkdir(parents=True)
            (racine / "Fabrique/Site.json").write_text("{}", encoding="utf-8")
            (fiches / "personnages.json").write_text('{"articulations":[],"poses":[]}', encoding="utf-8")
            volume = dict(volume=[[0, 0, 0], [1, 1, 1]], employes=[], mobiles=[])
            (fiches / "parking.json").write_text(json.dumps({"niveaux": {1: volume}}), encoding="utf-8")
            niveaux = {1: volume, 2: dict(volume, enseigneGuichet=True),
                       3: dict(volume, enseigneGuichet=False), 4: dict(volume, enseigneGuichet="non")}
            (fiches / (entree["id"] + ".json")).write_text(json.dumps({"niveaux": niveaux}), encoding="utf-8")
            unity.vue(concept, {"decor": []}, racine)
            etapes = json.loads((racine / "Assets/Jeu/Donnees/Vue.json").read_bytes())["stages"]
            self.assertEqual([(e["id"], e["level"], e["counterSign"]) for e in etapes if "counterSign" in e],
                             [(entree["id"], 2, True)])

    def test_enseigne_et_montants_hors_des_lignes_de_visee(self):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        atelier = ICI.parents[1] / "atelier"
        script = """import sys, math
from mathutils import Vector, Matrix
sys.path[:0] = sys.argv[sys.argv.index('--')+1:]
import vf, gabarits
from usine.commun import CAMERA
vf.MOD[0] = 1
try: gabarits.enseigne_guichet('PARC', (0, 0, 3), 2.7, 1, 45)
except ValueError: pass
else: raise AssertionError("Une enseigne perdue dans un module a été acceptée")
finally: vf.MOD[0] = 0
coins = [(x, 3, z) for x in (-1, 1) for z in (3.8, 4)]
poste = [dict(mode='guichet', ride=[(0, 0, 0)])]
assert gabarits.cadrans_masquants(coins, poste, (46, -11.5)) == []
assert gabarits.cadrans_masquants(coins, poste, (34, -11.5)) == [1]
for dimensions in [(1, 32, 4.95, 0), (.3, 70, 2, 0), (1, 90, 2, 0)]:
    try: gabarits.montant_enseigne((0, 0, 5), *dimensions)
    except ValueError: pass
    else: raise AssertionError("Un renfort sans place a été accepté")
for n in range(1, 6):
    postes = [dict(mode='guichet', ride=[((j-(n-1)/2)*1.22, -1.302, 0)]) for j in range(n)]
    d, h = 3.06+n*.136, 2.14+n*.264
    pente = math.atan2(min(.91,.24*d)+.01, d*.5-.19)
    bas = (0, .57-d*.5+.55, h+.158+.55*math.tan(pente))
    haut = (0, .57+d*.5-.16, h+min(.91, d*.24)+.275+1.43)
    for angle in (0, 32, 48):
        for cote in (-1, 1):
            x, y, z = cote*((3.82+n*.771)*.5-.71), haut[1], haut[2]
            vf.PILE[-1] = buf = vf.Buf()
            pied = h+.15+.16*math.tan(pente)
            gabarits.montant_enseigne((x, y, z), 1.04+.04*n, angle, pied, -math.degrees(pente))
            assert len(buf.v) == 16
            for j, v in enumerate(buf.v):
                if j in (0, 1, 4, 5):
                    assert abs(v.z - (pied - (v.y-y)*math.tan(pente))) < 1e-5
                elif j in (8, 9, 12, 13):
                    assert abs(v.y - (y-.075)) < 1e-5 and abs(v.x-x) < .08
                    assert pied+.075*math.tan(pente) < v.z < z-.075*math.tan(math.radians(angle))
                else:
                    assert abs(v.z - (z + (v.y-y)*math.tan(math.radians(angle)))) < 1e-5
                    assert math.hypot(v.y-y, v.z-z) < (1.04+.04*n)/2-.025
    for origine, angle, attendus in [(bas, math.degrees(pente), list(range(1, n+1))), (haut, 32, [])]:
        vf.PILE[-1] = buf = vf.Buf()
        gabarits.enseigne_inclinee('MIEL EN VOL', origine, min(4.54+n*.771, 7.88), 1.04+.04*n, angle)
        assert gabarits.cadrans_masquants(buf.v, postes, CAMERA) == attendus
        assert not gabarits.cadrans_masquants(buf.v, [dict(mode='cabine')], CAMERA)
        assert not gabarits.cadrans_masquants(buf.v, [dict(mode='guichet', ride=[(15, -1.302, 0)])], CAMERA)
libre = gabarits.support_degage
for n in range(1, 6):
    visees = [((j+.5-n)*.866+c*.151, .142) for j in range(2*n) for c in (-1, 1)]
    for sens in (-1, 1):
        x = sens * (2.14+.069*n)
        m = libre(x, .116, visees, (x-.52, x+.52))
        assert abs(x-m) < .26
        assert all(abs(m-v)-r-.116 >= .01999 for v, r in visees)
        assert (m == x) == (n < 3)
assert abs(libre(1, .1, [(1, .25), (1.3, .15)], (.5, 2)) - .63) < 1e-5
try: libre(1, .1, [(1, .5)], (.6, 1.4))
except ValueError: pass
else: raise AssertionError("Une ligne de visée obstruée a été admise")
centre = Vector((-1.42, -.52, 4))
for pente, largeur, hauteur, titre in [(0, 3.2, 1, 'ICI'), (29, 5.31, 1.08, 'MIEL EN VOL'),
                                        (57, 7.88, 1.24, 'CAFÉ DES ÎLES'), (90, 2, .5, 'W')]:
    vf.PILE[-1] = buf = vf.Buf()
    gabarits.enseigne_inclinee(titre, centre, largeur, hauteur, pente)
    inverse = Matrix.Rotation(-math.radians(pente), 3, 'X')
    local = [inverse @ (v - centre) for v in buf.v]
    lettres = [v for v in local if abs(v.z - .151) < 1e-5]
    assert len(lettres) > 4
    assert all(-.0001 <= v.z <= .1511 for v in local)
    marges = []
    for axe, plafond in enumerate((largeur - .32, hauteur - .24)):
        a = min(v[axe] for v in lettres)
        b = max(v[axe] for v in lettres)
        assert abs(b + a) < 1e-5 and b > .01 and b-a <= plafond + 1e-5
        marges.append(abs(b-a-plafond))
    assert min(marges) < 1e-5
for dimensions in [(' ', 3, 1, 0), ('ABC', .3, 1, 0), ('D', 1, .2, 0), ('A', 1, 1, 91)]:
    try: gabarits.enseigne_inclinee(dimensions[0], centre, *dimensions[1:])
    except ValueError: continue
    raise AssertionError(dimensions)
print("ENSEIGNES_OK")
"""
        r = subprocess.run([blender, "-b", "--factory-startup", "--disable-autoexec", "--python-exit-code", "1",
                            "--python-expr", script, "--", str(atelier), str(atelier / "noyau"), str(atelier.parent)],
                           capture_output=True, encoding="utf-8", errors="replace", timeout=120)
        self.assertEqual(r.returncode, 0, (r.stdout + r.stderr)[-1500:])
        self.assertIn("ENSEIGNES_OK", r.stdout)

    def test_rideaux_aux_deux_extremites_et_dans_les_ailes(self):
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        usine = ICI.parents[1]
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier) / "Fabrique"
            fab.mkdir()
            shutil.copyfile(usine / "exemples/parc-aquatique.json", fab / "concept.json")
            installations = json.loads((fab / "concept.json").read_bytes())["installations"]
            for cle in ("sanitaires", "vestiaires"):
                i = next(x for x in installations if x["id"] == cle)
                r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1",
                                    "--python", str(usine / "atelier" / "batir.py"), "--", dossier, cle, "n=1,4,5"],
                                   capture_output=True, encoding="utf-8", errors="replace", timeout=240)
                self.assertEqual(r.returncode, 0, (r.stdout + r.stderr)[-1500:])
                resultats = [json.loads(l[9:]) for l in r.stdout.splitlines() if l.startswith("RESULTAT ")]
                self.assertEqual([x["defauts"] for x in resultats], [[]])
                niveaux = json.loads((fab / f"fiches/{cle}.json").read_bytes())["niveaux"]
                self.assertEqual(set(niveaux), {"1", "4", "5"})
                for n, niveau in niveaux.items():
                    self.assertEqual(len(niveau["mobiles"]), i["paliers"][int(n) - 1]["places"])
                    self.assertEqual(unity.verifier_stores(i, n, niveau), [])
                    self.assertTrue(all(niveau["triangles"]["Mobile_" + m["nom"]] > 0 for m in niveau["mobiles"]))

    def test_derniers_paliers_circuits(self):
        """Le contrôle rapide des exemples isolait chaque palier et perdait la comparaison N4 → N5."""
        try:
            blender = modeles.blender()
        except Exception as e:
            self.skipTest(f"Blender absent : {e}")
        usine = ICI.parents[1]
        for exemple, cle in (("ferme", "tracteurs"), ("parc-aquatique", "riviere")):
            with self.subTest(circuit=cle), tempfile.TemporaryDirectory() as dossier:
                fab = Path(dossier) / "Fabrique"
                fab.mkdir()
                shutil.copyfile(usine / "exemples" / f"{exemple}.json", fab / "concept.json")
                r = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "1",
                                    "--python", str(usine / "atelier" / "batir.py"), "--", dossier,
                                    cle, "n=4,5", "sans-export"],
                                   capture_output=True, encoding="utf-8", errors="replace", timeout=180)
                trace = (r.stdout + r.stderr)[-1500:]
                self.assertEqual(r.returncode, 0, trace)
                resultats = [json.loads(l[9:]) for l in r.stdout.splitlines() if l.startswith("RESULTAT ")]
                self.assertEqual([x["id"] for x in resultats], [cle], trace)
                self.assertEqual(resultats[0]["defauts"], [])
                self.assertEqual(set(resultats[0]["triangles"]), {"4", "5"})

    def test_exemples(self):
        """une brique de l'atelier retouchée ne casse aucun modèle d'exemple"""
        self.lancer("controle_exemples.py", "CONTROLE_EXEMPLES_OK")


if __name__ == "__main__":
    unittest.main()
