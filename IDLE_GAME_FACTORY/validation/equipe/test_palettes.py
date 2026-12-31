"""Cohérence de la maquette, du décor sélectionné et de l’export, sans Blender."""
import ast
import copy
import importlib.util
from pathlib import Path
import sys
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from atelier import themes
from atelier.noyau import palette
from atelier.noyau.palette import ROLES_NUANCES
from usine import carte, maquettes, previsualisation
from usine.commun import Refus, ecrire, lire


class Ambiances(unittest.TestCase):
    def test_defauts_exportables_et_listes_independantes(self):
        # COMMUNS contient des fonctions de Blender. Lire ses clés sans importer bpy.
        module = ast.parse((USINE / "atelier/communs.py").read_text(encoding="utf-8"))
        cles = next(n.value.keys for n in module.body if isinstance(n, ast.Assign)
                    and getattr(n.targets[0], "id", None) == "COMMUNS")
        exportables = {cle.value for cle in cles}
        for nom in (*themes.THEMES, "inedit"):
            with self.subTest(palette=nom):
                decor = themes.decor({"palette": nom})
                self.assertEqual(set(decor), (set(carte.TAILLES) - {"repere"}) | {"lisiere"})
                for famille in decor.values():
                    self.assertTrue(famille and set(famille) <= exportables, famille)
                self.assertEqual(decor["arbre"], decor["lisiere"])
                decor["arbre"].append("local")
                self.assertNotIn("local", themes.decor({"palette": nom})["arbre"])

    def test_especes_disponibles_dans_les_batiments(self):
        module = ast.parse((USINE / "atelier/gabarits.py").read_text(encoding="utf-8"))
        cles = next(n.value.keywords for n in module.body if isinstance(n, ast.Assign)
                    and getattr(n.targets[0], "id", None) == "VEGETAUX")
        plantes = {c.arg for c in cles}
        for nom in (*themes.THEMES, "inedit"):
            with self.subTest(palette=nom):
                c = themes.couleurs({"palette": nom})
                self.assertLessEqual(set(c["arbres"]) | set(c["arbustes"]), plantes)
        self.assertIn("cactus-simple", themes.decor({"palette": "desert"})["arbre"])
        self.assertEqual(themes.decor({"palette": "desert", "decor": {"arbre": ["cactus"]}})["arbre"], ["cactus"])

    def test_decor_sur_mesure_et_replis(self):
        ambiance = {"palette": "ferme", "decor": {"arbre": ["tilleul", "pin", "pin"],
                                                 "objet": ["tonneau"], "ete": ["barbecue"]}}
        ambiance["decor"]["repere"] = ["signal"]
        original = copy.deepcopy(ambiance)
        decor = themes.decor(ambiance)
        self.assertEqual(decor["lisiere"], ["tilleul", "pin", "pin"])
        self.assertEqual(decor["objet"], ["tonneau"])
        self.assertEqual(decor["ete"], ["barbecue"])
        self.assertEqual(decor["repere"], ["signal"])
        self.assertEqual(decor["lampe"], ["lampadaire"])
        self.assertEqual(ambiance, original)
        ambiance["decor"]["lisiere"] = ["rocher"]
        self.assertEqual(themes.decor(ambiance)["lisiere"], ["rocher"])

    def test_couleurs_et_retouches_independantes(self):
        ambiance = {"palette": "lagon", "monde": {"sol": "#acBdef", "chemin": [1, .5, 0], "brume": .25,
                                                   "ciel": "234567", "dalle": True},
                    "couleurs": {"a": "or_"}, "palette_retouches": {"or_": "#122a37"}}
        original = copy.deepcopy(ambiance)
        monde = themes.couleurs(ambiance)["monde"]
        self.assertEqual((monde["sol"], monde["chemin"], monde["ciel"]), ("ACBDEF", "FF8000", "234567"))
        self.assertEqual(monde["dalle"], monde["bordure"])
        self.assertEqual(monde["brume"], .25)
        retouches = themes.retouches(ambiance)
        self.assertEqual(retouches["or_"], "122A37")
        # Chaque rôle reçoit aussi un ton clair et un ton foncé, tirés de sa couleur du jeu.
        self.assertEqual({k for k in retouches if k != "or_"},
                         {f"{role}_{ton}" for role in ROLES_NUANCES for ton in "cf"})
        self.assertEqual(maquettes.teintes(ambiance)["accent"], "#122A37")
        self.assertEqual(themes.couleurs({"palette": "lagon"})["monde"]["sol"], "EBD09A")
        self.assertEqual(palette.COUL["or_"], "F4B83A")
        self.assertEqual(ambiance, original)

    def test_six_palettes_et_materiaux(self):
        for nom in themes.THEMES:
            with self.subTest(palette=nom):
                ambiance = {"palette": nom}
                couleurs = themes.couleurs(ambiance)
                maquette = maquettes.teintes(ambiance)
                for cle in ("sol", "chemin", "eau", "lisiere", "route", "ciel"):
                    self.assertEqual(maquette[cle], "#" + couleurs["monde"][cle])
                self.assertEqual(maquette["accent"], "#" + palette.COUL[couleurs["a"]])
                self.assertEqual(maquette["secondaire"], "#" + palette.COUL[couleurs["b"]])

    def test_dependances_des_vues(self):
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier)
            cle = previsualisation.cle(fab)
            for source in (themes, palette):
                with patch.object(source, "__file__", str(fab / "temoin.py")):
                    self.assertNotEqual(cle, previsualisation.cle(fab))


class Plans(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.exemples = []
        for nom in ("ferme", "fete-foraine", "parc-aquatique"):
            c = lire(USINE / "exemples" / f"{nom}.json")
            c["ambiance"].pop("decor")
            ouvert = next(i for i in c["installations"] if i.get("ouvert") and i["role"] == "activity")
            ouvert["hauteur"] = 16
            cls.exemples.append((c, carte.generer(c, essais=40), ouvert["id"]))

    def test_semis_complet_sans_decor_explicite(self):
        for c, plan, _ in self.exemples:
            with self.subTest(jeu=c["id"]):
                decor = themes.decor(c["ambiance"])
                autorises = {m for famille in decor.values() for m in famille} | {"point-information"}
                self.assertEqual({o["m"] for o in plan["decor"]} - autorises, set())
                self.assertEqual(carte.verifier_decor(plan), [])

    def test_controle_automatique_du_decor(self):
        c = self.exemples[0][0]
        obstacle = dict(m="banc", x=0, z=carte.ROUTE_Z, rayon=1)
        with patch.object(carte, "semer", return_value=[obstacle]):
            with self.assertRaisesRegex(Refus, "sur la route"):
                carte.generer(c, essais=40)

    def test_essences_et_cle_du_paysage(self):
        c, plan, _ = self.exemples[0]
        conf = dict(recettes=[dict(id="haie", coeur=[dict(m="palmier-a"), dict(m="buisson-b")])],
                    secteurs=[dict(id="verger", x=8, z=2, recettes=[dict(m="haie")])],
                    palette=[dict(role="feuillage", tons=["#308546"])])
        self.assertIn("verger · (8, 2) · haie", previsualisation.direction(c, plan, conf))
        self.assertEqual(maquettes.essences(conf, "#FFFFFF")[0][1:], (["palmier-a"], ["#308546"]))
        with tempfile.TemporaryDirectory() as dossier:
            fab = Path(dossier) / "Fabrique"
            avant = previsualisation.cle(fab)
            ecrire(fab / "Paysage.json", conf)
            cle = previsualisation.cle(fab)
            self.assertNotEqual(cle, avant)
            actif = fab.parent / "Assets/Jeu/Donnees/Paysage.json"
            ecrire(actif, conf, compact=True)
            self.assertEqual(cle, previsualisation.cle(fab))
            ecrire(actif, dict(conf, graine=17))
            self.assertNotEqual(cle, previsualisation.cle(fab))

    def test_composition_de_depart_sans_ecrire_dans_le_projet(self):
        for c, _, _ in self.exemples:
            with self.subTest(jeu=c["id"]), tempfile.TemporaryDirectory() as dossier:
                racine = Path(dossier)
                fab = racine / "Fabrique"
                ecrire(fab / "concept.json", c)
                conf = previsualisation.paysage(fab)
                self.assertTrue(conf["secteurs"])
                self.assertFalse((racine / "Assets").exists())
                self.assertFalse(previsualisation.paysage(fab, avant=False))
                avant = previsualisation.cle(fab)
                (racine / "ProjectSettings").mkdir()
                self.assertFalse(previsualisation.paysage(fab))
                ecrire(racine / "Assets/Jeu/Donnees/Paysage.json", conf)
                self.assertEqual(previsualisation.cle(fab), avant)

    def test_semis_pondere_avec_lisiere_et_modele_local(self):
        conf = dict(locaux=[dict(id="arbre-local", strate="arbre")],
                    recettes=[dict(id="bosquet", coeur=[dict(m="palmier-a"), dict(m="olivier-a", poids=0)],
                                   lisiere=[dict(m="arbre-local", taille=.7)])],
                    secteurs=[dict(couverture=.5, recettes=[dict(m="bosquet")], isole=0,
                                   isoles=[dict(m="feuillu-a")])])
        [(secteur, noms, _)] = maquettes.essences(conf, "#FFFFFF")
        self.assertEqual(noms, ["palmier-a", "arbre-local"])
        self.assertEqual(secteur["semis"][1][2], .7)
        self.assertAlmostEqual(sum(q[1] for q in secteur["semis"]), .5)
        self.assertNotIn("semis", conf["secteurs"][0])

    def test_positions_individuelles_apres_deplacement_et_retrait(self):
        conf = dict(poses=[dict(id="abri", m="olivier-a", x=1, z=2, r=10, s=.9),
                           dict(id="bosquet", recette="pineraie", x=8, z=6),
                           dict(id="efface", m="palmier-a", x=12, z=9)],
                    retouches=[dict(id="abri", dx=.5, r=3), dict(id="abri#0", dz=1, r=15),
                               dict(id="efface#0", retirer=True)])
        catalogue = maquettes.catalogue(conf)
        p, = maquettes.poses_individuelles(conf, catalogue)
        self.assertEqual((p["x"], p["z"], p["angle"], p["s"]), (1.5, 3, 28, .9))
        self.assertEqual(p["rayon"], catalogue["olivier-a"]["rayon"])
        self.assertEqual(p["hauteur"], catalogue["olivier-a"]["hauteur"])

    def test_pavillon_visible_et_alerte_si_coupe(self):
        for c, plan, _ in self.exemples:
            with self.subTest(jeu=c["id"]):
                pavillon, = (o for o in plan["decor"] if o["m"] == "point-information")
                camera = maquettes.Cadrage(c, plan, False, maquettes.FORMAT)
                x, _ = camera(pavillon["x"], pavillon["z"])
                self.assertGreaterEqual(min(x, camera.w - x), pavillon["rayon"] * camera.m)
                self.assertNotIn("réserve du point", previsualisation.direction(c, plan))
                hors_cadre = dict(plan, decor=[dict(pavillon, x=1000)])
                self.assertIn("réserve du point", previsualisation.direction(c, hors_cadre))

    def test_avertissement_sur_les_enveloppes_hautes(self):
        for c, plan, identifiant in self.exemples:
            with self.subTest(jeu=c["id"]):
                self.assertEqual(carte.premier_ecran(c, plan), 0)
                texte = previsualisation.direction(c, plan)
                self.assertNotIn(f"`{identifiant}` dépasse", texte)
                self.assertNotIn(f"`{identifiant}` entre dans la bande", texte)
                excessif = copy.deepcopy(plan)
                excessif["terrains"][identifiant]["height"] = 200
                self.assertIn(f"`{identifiant}` dépasse", previsualisation.direction(c, excessif))

    def test_hauteur_de_vol_et_hauteur_de_la_vue_blender(self):
        from usine.qa3d.dossier import vue_initiale
        c, plan, identifiant = self.exemples[0]
        volume = [[-3, 0, -3], [3, 8, 3]]
        mobile = dict(sorte="elevation", volume=volume, vitesse=24)
        niveaux = {identifiant: dict(volume=volume, mobiles=[mobile])}
        vol = carte.cadrage_depart(c, plan, niveaux=niveaux)[2]
        self.assertAlmostEqual(vol, vue_initiale(plan, c, -11.5, niveaux) * 486 / 864)
        mobile["sorte"] = "rotation"
        repos = carte.cadrage_depart(c, plan, niveaux=niveaux)[2]
        self.assertGreater(vol, repos)

    def vol(self, exemple):
        c, plan, ident = exemple
        c = copy.deepcopy(c)
        next(i for i in c["installations"] if i["id"] == ident)["mouvement"] = "elevation"
        niveaux = {i["id"]: dict(volume=[[-1, 0, -1], [1, 4, 1]], mobiles=[])
                   for i in c["installations"] if i.get("ouvert")}
        # La pièce la plus haute en mètres est devant. L’autre monte plus haut à l’écran.
        niveaux[ident]["mobiles"] = [
            dict(sorte="elevation", volume=[[-1, 2, -2], [1, 4, -1]], vitesse=7),
            dict(sorte="elevation", volume=[[-1, 2, 0], [1, 4, 1]], vitesse=6)]
        return c, plan, ident, niveaux

    def test_projection_de_deux_courses_decalees_sur_trois_portraits(self):
        for exemple in self.exemples:
            c, plan, ident, niveaux = self.vol(exemple)
            t = plan["terrains"][ident]
            vues = list(previsualisation.cadres_depart(c, plan, niveaux))
            self.assertEqual([v["format"] for v in vues], [[486, 864], [390, 844], [360, 640]])
            for vue in vues:
                with self.subTest(jeu=c["id"], format=vue["format"]):
                    cadre = maquettes.Cadrage(c, plan, False, vue["format"], niveaux=niveaux)
                    y = min(cadre(t["x"] + dx, t["z"] + dz, haut)[1]
                            for haut, avant in [(4, -1), (11, -2), (10, 0)]
                            for dx in (-1, 1) for dz in (avant, 1 if haut == 4 else avant + 1))
                    sommet = next(s for s in vue["sommets"] if s["id"] == ident)
                    self.assertAlmostEqual(sommet["sommet_px"], y, delta=.001)
                    self.assertGreater(sommet["gain_vertical_px"], 0)
                    self.assertAlmostEqual(sommet["marge_compteurs_px"], y - .09 * cadre.h, delta=.001)
            niveaux[ident]["mobiles"][0].pop("volume")
            with self.assertRaisesRegex(Refus, "Course verticale"):
                list(previsualisation.sommets(c, plan, cadre, niveaux))
            niveaux[ident]["mobiles"] = []
            with self.assertRaisesRegex(Refus, "Course verticale"):
                list(previsualisation.sommets(c, plan, cadre, niveaux))

    def test_inventaire_du_lecteur_compte_aussi_les_pieds_hors_cadre(self):
        c, plan, _ = self.exemples[0]
        cadre = maquettes.Cadrage(c, plan, False, maquettes.FORMAT, vue=dict(x=0, z=0, largeur=40))
        lignes = ["haie;olivier-a;0;0;22;1;1;0;3;5;arbre",
                  "haie;olivier-a;100;0;0;1;1;0;3;5;arbre",
                  "haie;olivier-a;0;3;0;1;0;0;3;5;arbre"]
        with tempfile.TemporaryDirectory() as dossier:
            csv = Path(dossier) / "paysage-accueil.csv"

            def lire_plan(texte):
                csv.write_text(texte, encoding="utf-8-sig")
                return previsualisation._releve(csv, {"olivier-a": "arbre"}, dict(elements=3, visibles=2), cadre)

            texte = "\n".join(lignes)
            _, visibles, groupes = lire_plan(texte)
            self.assertEqual(len(visibles), 2)
            self.assertEqual(groupes["haie"]["olivier-a"], dict(total=3, visibles=2, pieds_dans_cadre=1))
            for invalide in (texte[:-6], texte.replace("22", "NaN"), texte.replace("olivier-a", "pin"),
                             texte.replace("arbre", "sol"), texte.replace(lignes[1], lignes[0]),
                             texte.replace(";3;5;", ";3;6;", 1),
                             texte.replace(";0;0;3;5;", ";1;0;3;5;"), "\n".join(lignes[:2])):
                with self.subTest(texte=invalide), self.assertRaises(ValueError):
                    lire_plan(invalide)

    def test_densite_sans_double_compte_et_alerte_devant_office(self):
        c, plan, _ = self.exemples[2]
        cadre = maquettes.Cadrage(c, plan, False, maquettes.FORMAT)
        office = next(d for d in plan["decor"] if d["m"] == "point-information")
        # Un palmier reste à distance au sol mais passe devant le pavillon à l’écran.
        p = dict(strate="arbre", x=office["x"], z=office["z"] - 6, altitude=0, s=1, rayon=3, hauteur=5)
        self.assertTrue(maquettes.devant_office(cadre, p, office))
        self.assertFalse(maquettes.devant_office(cadre, dict(p, z=office["z"] + 6), office))
        self.assertFalse(maquettes.devant_office(cadre, dict(p, x=office["x"] + 10), office))
        zones = [dict(x0=0, x1=10, z0=z, z1=z + 10) for z in (0, 10)]
        bilan = list(previsualisation._densite(dict(zones=zones), [dict(p, x=2, z=10)]))
        self.assertEqual([q["arbres_par_100m2"] for q in bilan], [0, 1])

    @unittest.skipUnless(importlib.util.find_spec("PIL"), "Pillow requis pour les PNG")
    def test_maquette_avec_les_seuls_pieds_releves_a_leur_altitude(self):
        from PIL import ImageChops
        c, plan, _ = self.exemples[0]
        vue = dict(x=0, z=0, largeur=40)
        cadre = maquettes.Cadrage(c, plan, False, maquettes.FORMAT, vue=vue)
        conf = lire(USINE / "exemples/paysages/miel-en-vol.json")
        fond = maquettes.scene(c, plan, False, conf, vue=vue, plantes=[])
        for strate in ("arbre", "sol", "rocher", "buisson"):
            with self.subTest(strate=strate):
                p = dict(m="olivier-a", strate=strate, x=-13, z=19, altitude=3, angle=35,
                         s=1, rayon=1, hauteur=2)
                image = maquettes.scene(c, plan, False, conf, vue=vue, plantes=[p])
                x0, y0, x1, y1 = ImageChops.difference(image, fond).getbbox()
                x, y = cadre(-13, 19, 3)
                self.assertTrue(x0 <= x < x1 and y0 < y <= y1)
                self.assertLess(y1, cadre(-13, 19)[1])
                self.assertLess(x1 - x0, 3 * cadre.m)

    @unittest.skipUnless(importlib.util.find_spec("PIL"), "Pillow requis pour les PNG")
    def test_revue_sans_ecraser_la_cible_et_refus_des_releves_contradictoires(self):
        from PIL import Image
        c, plan, ident, niveaux = self.vol(self.exemples[0])
        cadre = maquettes.Cadrage(c, plan, False, maquettes.FORMAT, niveaux=niveaux)
        vue = dict(x=cadre.x0, z=cadre.z0, largeur=cadre.w / cadre.m, elements=1, visibles=1)
        mesures = {f"paysage_{nom}_{cle}": v for nom in ("accueil", "parc") for cle, v in vue.items()}
        mesures["paysage_parc_visibles"] = 0
        with tempfile.TemporaryDirectory() as dossier:
            f = Path(dossier) / "Fabrique"
            production = SimpleNamespace(f=f, concept=c)
            revue = f / "revue"
            revue.mkdir(parents=True)
            for id_, niveau in niveaux.items():
                ecrire(f / "fiches" / (id_ + ".json"), dict(niveaux={"1": niveau}))
                t = plan["terrains"][id_]
                y = cadre(t["x"] - 1, t["z"] + 1, 10 if id_ == ident else 4)[1]
                mesures["haut_" + id_] = 1 - y / cadre.h
            for w, h in previsualisation.PORTRAITS[1:]:
                autre = maquettes.Cadrage(c, plan, False, (w, h), niveaux=niveaux)
                Image.new("RGB", (w, h)).save(revue / f"1-accueil-{w}x{h}.png")
                prefixe = f"portrait_{w}_{h}_"
                mesures.update({prefixe + k: v for k, v in
                                dict(x=autre.x0, z=autre.z0, largeur=autre.w / autre.m).items()})
                for id_ in niveaux:
                    t = plan["terrains"][id_]
                    y = autre(t["x"] - 1, t["z"] + 1, 10 if id_ == ident else 4)[1]
                    mesures[prefixe + "haut_" + id_] = 1 - y / autre.h
            ecrire(f / "carte.json", plan)
            ecrire(f / "Paysage.json", dict(poses=[dict(m="olivier-a")]))
            ecrire(f / "previsualisation/vues.json", dict(cle="avant"))
            for fichier in ("1-accueil.png", "4-panorama.png"):
                Image.new("RGB", maquettes.FORMAT).save(revue / fichier)
            ligne = "jardin;olivier-a;1;0;22;1;1;0;3;5;arbre"
            (revue / "paysage-accueil.csv").write_text(ligne)
            parc = revue / "paysage-parc.csv"
            parc.write_text(ligne.replace(";1;1;", ";1;0;"))

            def verifier(valeurs, fige=False):
                ecrire(revue / "revue.json", dict(mesures=[dict(nom=k, valeur=v) for k, v in valeurs.items()]))
                previsualisation.mesurer(production, fige=fige)

            anciennes = {k: v for k, v in mesures.items() if not k.startswith("portrait_")}
            # Dès le premier paquet publié avec un relevé de paysage, le CSV
            # correspond au panorama, jamais à la vue du parking entièrement ouvert.
            parking = revue / "4-parc-complet.png"
            Image.new("RGB", maquettes.FORMAT, "red").save(parking)
            verifier(anciennes, fige=True)
            ancien = lire(revue / "projection.json")
            self.assertNotIn("portraits_lecteur", ancien)
            self.assertEqual(ancien["vues"]["parc"]["capture"], "4-panorama.png")
            Image.new("RGB", maquettes.FORMAT, "blue").save(parking)
            previsualisation.mesurer(production, fige=True, relecture=True)
            with self.assertRaisesRegex(Refus, "portrait_390_844_x"):
                verifier(anciennes)
            for w, h in previsualisation.PORTRAITS[1:]:
                erreur = mesures.copy()
                erreur[f"portrait_{w}_{h}_haut_" + ident] -= 1 / h
                with self.assertRaisesRegex(Refus, "Projection initiale incohérente"):
                    verifier(erreur, fige=True)
            verifier(mesures)
            rapport = lire(revue / "projection.json")
            self.assertEqual([x["format"] for x in rapport["portraits_lecteur"]], [[390, 844], [360, 640]])
            self.assertTrue(rapport["paysage_compose"])
            self.assertEqual(rapport["vues"]["parc"]["capture"], "4-panorama.png")
            fichiers = [revue / f for f in ("maquette-accueil.png", "maquette-parc.png", "paysage-accueil.csv",
                                             "paysage-parc.csv", "projection.json")]
            avant = {f: f.read_bytes() for f in fichiers}
            previsualisation.mesurer(production, relecture=True)
            for fichier in fichiers:
                with self.subTest(panne=fichier.name):
                    fichier.unlink()
                    with self.assertRaises(Refus):
                        previsualisation.mesurer(production, relecture=True)
                    self.assertFalse(fichier.exists())
                    fichier.write_bytes(avant[fichier])
            ecrire(revue / "projection.json", dict(rapport, vues={}))
            with self.assertRaises(Refus):
                previsualisation.mesurer(production, relecture=True)
            (revue / "projection.json").write_bytes(avant[revue / "projection.json"])
            self.assertEqual({f: f.read_bytes() for f in fichiers}, avant)
            self.assertEqual(rapport["vues"]["parc"]["groupes"]["jardin"]["olivier-a"]["visibles"], 0)
            self.assertEqual(rapport["vues"]["accueil"]["quartiers"][0]["arbres"], 1)
            self.assertEqual(rapport["vues"]["parc"]["quartiers"][0]["arbres"], 0)
            self.assertLess(max(v["ecart_lecteur_px"] for v in rapport["vues"]["accueil"]["sommets"]), .001)
            self.assertEqual(lire(f / "previsualisation/vues.json"), dict(cle="avant"))
            for nom in ("accueil", "parc"):
                with Image.open(revue / f"maquette-{nom}.png") as image:
                    self.assertEqual(image.size, maquettes.FORMAT)
            erreur = mesures.copy()
            erreur["haut_" + ident] -= 1 / cadre.h
            with self.assertRaisesRegex(Refus, "Projection initiale incohérente"):
                verifier(erreur)
            brut = lire(revue / "revue.json")
            brut["mesures"].append(dict(nom="haut_" + ident, valeur=mesures["haut_" + ident]))
            ecrire(revue / "revue.json", brut)
            with self.assertRaisesRegex(Refus, "dupliqué"):
                previsualisation.mesurer(production)
            parc.write_text(parc.read_text().replace(";22;", ";23;"))
            with self.assertRaisesRegex(Refus, "entre les deux vues"):
                verifier(mesures)
            self.assertEqual(lire(revue / "projection.json"), rapport)
            parc.unlink()
            with self.assertRaisesRegex(Refus, "paysage-parc"):
                verifier(mesures, fige=True)
            (revue / "paysage-accueil.csv").unlink()
            verifier({}, fige=True)
            with self.assertRaisesRegex(Refus, "paysage_accueil_x"):
                verifier({})
            (f / "Paysage.json").unlink()
            for cle in mesures:
                if cle.endswith(("_elements", "_visibles")):
                    mesures[cle] = 0
            verifier(mesures)
            simple = lire(revue / "projection.json")
            self.assertFalse(simple["paysage_compose"])
            self.assertEqual(simple["vues"]["accueil"]["elements"], 0)

    @unittest.skipUnless(importlib.util.find_spec("PIL"), "Pillow requis pour les PNG")
    def test_pixels_sol_route_chemin_et_orbite(self):
        for c, plan, _ in self.exemples:
            with self.subTest(jeu=c["id"]):
                from PIL import ImageColor
                image = maquettes.scene(c, plan, False)
                couleurs = {rgb for _, rgb in image.getcolors(500000)}
                for cle in ("sol", "route", "chemin"):
                    teinte = themes.couleurs(c["ambiance"])["monde"][cle]
                    self.assertTrue(ImageColor.getrgb("#" + teinte) in couleurs, f"{cle} #{teinte}")
        c = dict(c, ambiance={"monde": {"sol": "3A4270", "dalle": True, "chemin": [.4, .5, .6]}})
        self.assertEqual(maquettes.scene(c, plan, False).size, maquettes.FORMAT)


if __name__ == "__main__":
    unittest.main()
