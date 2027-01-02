"""Chaque preuve exigée bloque vraiment, au bon moment. Ni Unity, ni Blender, ni fabrication de jeu."""
import contextlib
import copy
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine, conception, demarche, economie, essai, lots, paysage, preuves, regard, unity
from usine import plateforme
from usine.commun import Refus, USINE, ecrire, lire
from usine.parkings import selection
from usine.qa3d import dossier as qa3d
from validation.equipe.test_preuves import DossierFictif, aplat, fiche_complete


class Fiche(DossierFictif, unittest.TestCase):
    def fiche(self, **change):
        ecrire(self.d / demarche.FICHE, fiche_complete(self.production.concept) | change)
        return {nom: d for _, nom, d in demarche.manques(self.production)}

    def test_complete_puis_chaque_case_vide_bloque(self):
        self.assertEqual(self.fiche(), {})
        for nom, (etape, _) in demarche.POINTS.items():
            for vide in (None, "", {}, [], "ok", [None], {"roue": None}):
                with self.subTest(preuve=nom, valeur=vide):
                    self.assertEqual(list(self.fiche(**{nom: vide})), [nom])
            with self.assertRaisesRegex(Refus, nom):
                demarche.exiger(self.production, etape)
            with self.assertRaisesRegex(Refus, "avant l'étape"):
                self.production._livraison()

    def test_phrase_recopiee_ou_image_inventee(self):
        f = fiche_complete(self.production.concept)
        for r in f["references"]:
            r["retenu"] = "Reprendre la même densité et les mêmes couleurs partout"
        self.assertIn("même commentaire", str(self.fiche(references=f["references"])))
        f = fiche_complete(self.production.concept)
        f["references"][0]["image"] = "captures/inventee.png"
        self.assertIn("introuvable", str(self.fiche(references=f["references"])))
        f = fiche_complete(self.production.concept)
        f["evenement"][1]["retenue"] = True
        self.assertIn("une seule idée", str(self.fiche(evenement=f["evenement"])))
        self.production.concept["evenement"] = {"titre": "Jour de marché"}
        self.assertIn("Jour de marché", str(self.fiche()))

    def test_version_actuelle_jamais_ouverte(self):
        ecrire(self.d / "Fabrique/essai/trace.json", dict(compilation="ancienne"))
        self.assertIn("usine essayer", str(self.fiche()))
        with patch.object(subprocess, "Popen") as ouvrir, patch.object(Path, "is_file", return_value=True):
            essai.ouvrir(self.d)
        self.assertIn(plateforme.JEU, ouvrir.call_args[0][0][0])
        self.assertIn("--suivre", str(self.fiche()))            # une fenêtre ouverte sans rien regarder ne suffit pas
        trace = self.d / "Fabrique/essai/trace.json"
        ecrire(trace, demarche.lire(trace) | dict(images=demarche.PHOTOS))
        self.assertEqual(self.fiche(), {})
        (self.d / "Fabrique/essai/suivi/02.png").unlink()
        self.assertIn("deux images regardées", str(self.fiche()))

    def test_partie_photographiee(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest("Pillow absent : la planche ne peut pas être composée")
        vues = iter([None] + [Image.new("RGB", (120, 200), (n, 0, 9)) for n in range(12)] + [None] * 20)

        def photo(h):
            im = next(vues)
            if im:
                im.putpixel((3, 3), (255, 255, 255))
            return im
        with patch.object(subprocess, "Popen") as jeu, patch.object(Path, "is_file", return_value=True), patch.object(essai.sys, "platform", "win32"), \
                patch.object(essai, "_fenetre", return_value=1), patch.object(essai, "_photo", photo):
            jeu.return_value.poll.return_value = None
            ou = essai.suivre(self.d, photos=12, pas=0)
            jeu.return_value.kill.assert_called_once()
            self.assertEqual(demarche.lire(ou / "trace.json")["images"], 12)
            self.assertEqual(len(list((ou / "suivi").glob("*.png"))), 12)
            with self.assertRaisesRegex(Refus, "photographié"):          # fenêtre réduite ou fermée
                essai.suivre(self.d, photos=12, pas=0)

    def test_etat_avant_le_concept(self):
        with tempfile.TemporaryDirectory() as t:
            d = chaine.nouveau("essai", "Un parc", t)
            texte = chaine.resume(chaine.Production(d))
            for nom in ("references", "regles", "evenement", "rappel"):
                self.assertIn(f"« {nom} » avant concept", texte)
            self.assertIn("mode_d_emploi", demarche.lire(d / "Fabrique/demarche.json"))

    def test_ordre_et_cases_preparees(self):
        # Le registre de la production active peut contenir des lots ouverts.
        with tempfile.TemporaryDirectory() as t, patch.object(lots, "CACHE", Path(t) / "registre"):
            d = chaine.nouveau("essai", "Un parc", t)
            self.assertEqual(set(lire(d / demarche.FICHE)), set(demarche.POINTS) | {"mode_d_emploi"})
            ecrire(d / "Fabrique/concept.json", dict(titre="A", installations=[dict(id="roue")]))
            with self.assertRaisesRegex(Refus, "references"):      # refusé avant même de lire le concept
                chaine.Production(d).produire("concept")
            f = lire(d / demarche.FICHE)
            self.assertIn("roue", f["batiments"])
            f["parking"] = "Écrit à la main"
            ecrire(d / demarche.FICHE, f)
            demarche.completer(d / "Fabrique", dict(installations=[dict(id="roue"), dict(id="cafe")]))
            self.assertEqual(lire(d / demarche.FICHE)["parking"], "Écrit à la main")
            etat = chaine.resume(chaine.Production(d))
            self.assertLess(etat.index("« references » avant concept"), etat.index("« batiments » avant modeles"))
        self.assertEqual({e for e, _ in demarche.POINTS.values()} - set(chaine.ETAPES), set())

    def test_ancien_jeu_fige_exempte(self):
        (self.d / demarche.FICHE).unlink()
        self.assertTrue(demarche.manques(self.production))
        self.etat["paquet_fige"] = True
        self.assertEqual(demarche.manques(self.production), [])
        self.assertTrue(self.production.faite("paysage"))

    def test_trois_refus_identiques(self):
        def echouer():
            raise Refus("Économie non validée", [f"billetterie occupée à {self.essai} %"])
        with patch.object(self.production, "_economie", echouer), patch.object(self.production, "faite", return_value=False):
            for self.essai in range(1, 4):
                with self.assertRaises(Refus) as pris:
                    self.production.executer("economie")
                self.assertEqual("MÊME REFUS" in str(pris.exception), self.essai == 3)


class Paysage(DossierFictif, unittest.TestCase):
    def setUp(self):
        super().setUp()
        self.production.concept["ambiance"] = {}      # un lieu avec de la terre : la recette est exigée
        ecrire(self.d / "Assets/Jeu/Donnees/Paysage.json", unity.kit_paysage().depart("foret"))
    def defauts(self):
        return str(paysage.verifier(self.d, self.production.concept))

    def test_rapport_absent_en_echec_ou_incomplet(self):
        self.assertEqual(self.defauts(), "[]")
        f = self.d / "Fabrique/paysage/paysage.json"
        sain = lire(f)
        for change, attendu in ((dict(termine=False), "échec"), (dict(defauts=["vide de 20 m"]), "vide de 20 m"), (dict(controles=["départ"]), "1 contrôle")):
            ecrire(f, sain | change)
            self.assertIn(attendu, self.defauts())
        f.unlink()
        self.assertIn("n'a pas été joué", self.defauts())
        ecrire(f, sain)
        (self.d / "Fabrique/paysage/complet-sud-est.png").unlink()
        self.assertIn("complet-sud-est", self.defauts())

    def test_recette_jamais_reglee_ou_bacle(self):
        donnee, a = self.d / "Assets/Jeu/Donnees/Paysage.json", self.production.concept["ambiance"]
        a["palette"] = "foret"
        conf = unity.kit_paysage().depart("foret", False, paysage.couleurs(a)["monde"]["lisiere"])
        ecrire(donnee, conf)
        self.assertIn("jamais réglée", self.defauts())
        conf["secteurs"][0]["couverture"] = .61
        ecrire(donnee, conf)
        self.assertEqual(self.defauts(), "[]")
        # Une plante modélisée pour ce seul jeu est acceptée quand son fichier existe, refusée sinon.
        conf["poses"] = [{"m": "lavande-du-lieu", "x": 0, "z": 0}]
        ecrire(donnee, conf)
        self.assertIn("lavande-du-lieu", self.defauts())
        propre = self.d / "Assets/Jeu/Paysage/Locaux/lavande-du-lieu.fbx"
        propre.parent.mkdir(parents=True)
        propre.write_bytes(b"fbx")
        self.assertEqual(self.defauts(), "[]")
        for r in conf["recettes"]:
            r.pop("reperes", None)
        ecrire(donnee, conf)
        self.assertIn("repère", self.defauts())
        donnee.unlink()
        self.assertIn("Aucun paysage composé", self.defauts())

    def test_scenario_vraiment_joue_a_l_etape(self):
        appels = []

        class Lecteur:
            @staticmethod
            def jouer(jeu, scenario, ou):
                appels.append(json.loads(Path(scenario).read_text(encoding="utf-8"))["etapes"])
                raise FileNotFoundError("paysage.json")
        with patch.object(paysage, "_module", return_value=Lecteur), patch.object(unity, "_tour_de_revue", contextlib.nullcontext), \
                self.assertRaisesRegex(Refus, "interrompu"):
            self.production._paysage()
        self.assertEqual([e["fait"] for e in appels[0]].count("coins"), 2)
        with patch.object(paysage, "SCENARIO", self.d / "absent.json"), self.assertRaisesRegex(Refus, "obligatoires"):
            self.production._paysage()
        self.assertFalse(self.production.faite("paysage"), "les anciennes vues ne restent pas valables")

    def test_site_sans_terre(self):
        self.production.concept["ambiance"] = dict(monde=dict(dalle=True))
        (self.d / "Assets/Jeu/Donnees/Paysage.json").unlink()
        f = self.d / "Fabrique/paysage/paysage.json"
        ecrire(f, dict(termine=False, defauts=["Aucun paysage composé : ce jeu garde l’ancienne forêt."]))
        self.assertEqual(self.defauts(), "[]")
        ecrire(f, dict(termine=False, defauts=["Achat refusé · roue"]))
        self.assertIn("Achat refusé", self.defauts())
        f.unlink()
        self.assertIn("jamais joué", self.defauts())
        self.assertIn("jamais joué", str(preuves.verifier(self.d)))

    def test_changement_du_scenario_perime_l_etape(self):
        self.assertTrue(self.production.faite("paysage"))
        with patch.object(paysage, "sources", return_value="autre"):
            self.assertFalse(self.production.faite("paysage"))
            self.assertIn("paysage · empreinte périmée", preuves.verifier(self.d))


class Vitrines(unittest.TestCase):
    """Les modèles sont fictifs, le choix du dossier et les empreintes des fichiers sont réels."""
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.d = Path(temp.name).resolve()
        self.f = self.d / "Fabrique"
        lieux = [dict(id="galette", zone=1, role="food", batch=False, levels=[{}] * 5),
                 dict(id="sirop", zone=1, role="drink", batch=False, levels=[{}] * 3),
                 dict(id="cadeaux", zone=0, role="shop", batch=False, levels=[{}]),
                 dict(id="banquet", zone=0, role="food", batch=True, levels=[{}])]
        self.site = dict(zones=[{}, {}], facilities=lieux)
        ecrire(self.f / "Site.json", self.site)
        ecrire(self.f / "concept.json", dict(installations=[
            dict(id=l["id"], titre=l["id"], paliers=l["levels"]) for l in lieux]))
        terrains = {}
        for i, lieu in enumerate(lieux):
            nom = lieu["id"]
            terrains[nom] = dict(x=i * 10, z=0, width=6, depth=6, door=0)
            niveaux = {str(n): dict(volume=[[0, 0, 0], [1, 1, 1]], places=[])
                       for n in range(1, len(lieu["levels"]) + 1)}
            ecrire(self.f / "fiches" / f"{nom}.json", dict(id=nom, niveaux=niveaux))
            ecrire(self.f / "Blender" / f"{nom}.blend", {})
            for n in niveaux:
                ecrire(self.d / "Assets/Jeu/Modeles" / f"{nom}_{n}.fbx", {})
        ecrire(self.f / "carte.json", dict(terrains=terrains, aretes=[], noeuds=[dict(x=0, z=0)], parking=dict(x=0, z=0)))
        for v in {v for point in regard.POINTS for v in point[2]}:
            p = regard.image(self.f, v)
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_bytes(b"temoin")
        self.vues = [regard.image(self.f, nom) for nom in ("4-quartier-2", "5-service-galette", "5-service-sirop")]
        for nom, dernier in (("galette", 5), ("sirop", 3)):
            ou = qa3d.chemin(self.d, qa3d.parametrer(self.d, nom))
            self.vues.extend(ou / f"images/n{n}-echelle.png" for n in (1, dernier))
        for i, p in enumerate(self.vues):
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_bytes(aplat(i))

    def juger(self):
        ou = regard.preparer(self.d)
        avis = lire(ou / "a-remplir.json")
        avis["a_construit"] = False
        avis["captures"] = {v: f"Observation propre à {v}." for v in avis["vues"]}
        for point in avis["points"]:
            point.update(verdict="conforme", constat="Vérification fictive.")
        ecrire(ou / "verdict.json", avis)
        self.assertEqual(regard.defauts(self.d), [])
        return ou

    def test_groupes_pleins_du_site_et_observation_des_gestes(self):
        niveau = dict(places=[dict(mode="elevation")])
        self.site["facilities"].append(dict(id="envol", batch=True, role="activity", levels=[niveau] * 4))
        ecrire(self.f / "Site.json", self.site)
        for n in (1, 2, 4):
            regard.image(self.f, f"6-plein-envol-{n}").write_bytes(aplat(n + 50))
        regard.image(self.f, "6-plein-autre-1").write_bytes(aplat(61))
        ou = self.juger()
        consigne = (ou / "consigne.txt").read_text(encoding="utf-8")
        for nom in ("6-plein-envol-1", "6-plein-envol-4", "gestes"):
            self.assertIn(nom, consigne)
        for nom in ("6-plein-envol-2", "6-plein-autre-1"):
            self.assertNotIn(nom, consigne)
        cible = regard.image(self.f, "6-plein-envol-4")
        cible.write_bytes(aplat(62))
        self.assertIn("captures ont changé", str(regard.defauts(self.d)))
        cible.unlink()
        self.assertIn("public · captures absentes", str(regard.defauts(self.d)))
        with self.assertRaises(Refus):
            regard.preparer(self.d)
        ecrire(self.f / "etat.json", dict(paquet_fige=True))
        self.assertNotIn("6-plein-envol-1", regard.captures(self.f)["public"])

    def test_nom_de_l_entree_et_personnel(self):
        self.site["facilities"].append(dict(id="portail", role="entrance", levels=[{}]))
        ecrire(self.f / "Site.json", self.site)
        with self.assertRaisesRegex(Refus, "5-guichet"):
            regard.preparer(self.d)
        vue = regard.image(self.f, "5-guichet")
        vue.write_bytes(aplat(94))
        ou = self.juger()
        consigne = (ou / "consigne.txt").read_text(encoding="utf-8")
        self.assertIn("5-guichet", regard.captures(self.f)["public"])
        for texte in ("Quel nom", "5-guichet", "personnel", "visages", "mains", "cadrans des clients servis"):
            self.assertIn(texte, consigne)
        vue.write_bytes(aplat(95))
        self.assertIn("captures ont changé", str(regard.defauts(self.d)))

    def test_l_intimite_exige_observation_en_service(self):
        niveau = dict(places=[dict(mode="cabine")])
        self.site["facilities"].append(dict(id="bains", role="toilet", levels=[niveau] * 2))
        ecrire(self.f / "Site.json", self.site)
        vues = ("5-service-bains", "6-cabines-bains-1", "6-cabines-bains-2")
        for n, nom in enumerate(vues, 41):
            regard.image(self.f, nom).write_bytes(aplat(n))
        ou = self.juger()
        consigne = (ou / "consigne.txt").read_text(encoding="utf-8")
        for nom in vues:
            self.assertIn(nom, consigne)
        regard.image(self.f, vues[0]).unlink()
        self.assertIn("public · captures absentes", str(regard.defauts(self.d)))

    def test_questions_changees_sur_des_images_identiques(self):
        ou = self.juger()
        fichier = ou / "verdict.json"
        detail = lire(fichier)
        self.assertEqual(detail["serie"], regard._serie(detail["vues"]))
        premiere, *suite = regard.POINTS
        modifiee = (premiere[0], premiere[1] + " Une nouvelle question ?", *premiere[2:])
        for avis in (detail, {k: v for k, v in detail.items() if k != "vues"}):
            ecrire(fichier, avis)
            with patch.object(regard, "POINTS", (modifiee, *suite)):
                self.assertIn("Série", str(regard.defauts(self.d)))
            self.assertEqual(regard.defauts(self.d), [])
            ecrire(fichier, {k: v for k, v in avis.items() if k != "serie"})
            self.assertIn("Série", str(regard.defauts(self.d)))
        ecrire(self.f / "etat.json", dict(paquet_fige=True))
        self.juger()
        ancien = {k: v for k, v in lire(fichier).items() if k != "serie"}
        ecrire(fichier, ancien)
        self.assertIn("Série", str(regard.defauts(self.d)))
        (ou / "a-remplir.json").unlink()
        self.assertIn("Série", str(regard.defauts(self.d)))
        for invalide in ({}, {"vues": ancien["vues"]}, ancien | {"captures": {}}, ancien | {"vues": {}}):
            ecrire(ou / "a-remplir.json", invalide)
            self.assertIn("Série", str(regard.defauts(self.d)))
        ecrire(ou / "a-remplir.json", ancien)
        self.assertEqual(regard.defauts(self.d), [])
        ecrire(fichier, ancien | {"vues": {}})
        self.assertIn("captures ont changé", str(regard.defauts(self.d)))

    def test_juges_references_et_phrases_propres_aux_deux_formats(self):
        ou = self.juger()
        avis = lire(ou / "verdict.json")
        serie = regard._serie(avis["vues"])
        resume = {k: v for k, v in avis.items() if k != "vues"} | dict(serie=serie)
        copie = ou / "attendu-office.png"
        image = copie.read_bytes()
        for verdict in (avis, resume):
            phrases = dict(avis["captures"])
            a, b = list(phrases)[:2]
            phrases[b] = "   " + phrases[a].upper().replace(" ", "   ")
            for invalide, motif in ((dict(juge="auteur"), "lecteur"), (dict(captures=phrases), "même phrase"),
                                    (dict(captures=phrases | dict(autre="Vue étrangère")), "étrangers"),
                                    (dict(points=avis["points"] + [dict(id="faux")]), "étranger")):
                ecrire(ou / "verdict.json", verdict | invalide)
                self.assertIn(motif, str(regard.defauts(self.d)))
            ecrire(ou / "verdict.json", verdict)
            copie.write_bytes(aplat(33))
            self.assertIn("référence", str(regard.defauts(self.d)))
            copie.write_bytes(image)
            self.assertEqual(regard.defauts(self.d), [])

    def test_silhouettes_avant_gros_plans_sans_souffler_le_produit(self):
        with patch.object(qa3d, "parametrer", wraps=qa3d.parametrer) as preparer:
            ou = self.juger()
            self.assertEqual(preparer.call_count, 4)   # 2 modèles, une fois à la préparation et une fois à la relecture
        page = (ou / "regard.html").read_text(encoding="utf-8")
        for nom in ("galette", "sirop", "cadeaux", "banquet"):
            self.assertNotIn(nom, page + (ou / "a-remplir.json").read_text(encoding="utf-8"))
        self.assertNotIn("height:520px", page)
        self.assertLess(page.index("vitrine-2-2-n3"), page.index("<details>"))
        self.assertLess(page.index("<details>"), page.index("4-quartier-2"))
        self.assertLess(page.index("4-quartier-2"), page.index("vitrine-2-1-comptoir"))
        self.assertEqual((ou / "vitrine-2-1-n5.png").read_bytes(), self.vues[4].read_bytes())
        (ou / "vitrine-2-1-n5.png").write_bytes(aplat(8))
        self.assertIn("remise au juge", str(regard.defauts(self.d)))

    def test_lecture_sur_images_seules_et_reference_de_serie(self):
        ou = self.juger()
        consigne = (ou / "consigne.txt").read_text(encoding="utf-8")
        for secret in ("galette", "sirop", "cadeaux", "banquet", "a-remplir.json", str(self.f)):
            self.assertNotIn(secret, consigne)
        self.assertLess(consigne.index("vitrine-2-2-n3"), consigne.index("4-quartier-2"))
        avis = lire(ou / "verdict.json")
        for cle in avis["captures"]:
            self.assertIn(f"{cle} → ", consigne)
        for point in regard.POINTS:
            self.assertIn(point[1], consigne)
        serie = regard._serie(avis.pop("vues"))
        self.assertEqual(serie, avis.pop("serie"))
        self.assertIn(serie, consigne)
        self.assertEqual(serie, regard._serie(regard.vues(self.f)))
        for invalide in ({}, dict(serie=""), dict(serie=True), dict(serie=serie, vues={}),
                         dict(serie=serie, juge="auteur"), dict(serie=serie, a_construit=True)):
            ecrire(ou / "verdict.json", avis | invalide)
            self.assertTrue(regard.defauts(self.d), invalide)
        ecrire(ou / "verdict.json", avis | dict(serie=serie))
        self.assertEqual(regard.defauts(self.d), [])
        ref = ou / "attendu-paysage.png"
        ref.write_bytes(aplat(12))
        self.assertIn("référence", str(regard.defauts(self.d)))
        self.vues[2].write_bytes(aplat(13))
        regard.preparer(self.d)
        self.assertIn("Série", str(regard.defauts(self.d)))

    def test_sept_absences_meme_apres_recalcul_des_empreintes(self):
        ou = self.juger()
        avis = lire(ou / "verdict.json")
        for p in self.vues:
            with self.subTest(vue=p.name):
                contenu = p.read_bytes()
                p.unlink()
                with self.assertRaisesRegex(Refus, "absente"):
                    regard.preparer(self.d)
                ecrire(ou / "verdict.json", avis | dict(vues=regard.vues(self.f)))
                self.assertIn("absente", str(regard.defauts(self.d)))
                p.write_bytes(contenu)

    def test_camera_commune_et_personnalisation_du_modele(self):
        courant = qa3d.parametrer(self.d, "sirop")
        with patch.object(qa3d, "CAMERA", (34, 8)):
            autre = qa3d.parametrer(self.d, "sirop")
            self.assertEqual(autre["camera"], [34, 8])
            self.assertNotEqual(courant["stamp"], autre["stamp"])
            with self.assertRaisesRegex(Refus, "echelle"):
                regard.preparer(self.d)
            ecrire(self.f / "Parametres3D/sirop.json", dict(camera=courant["camera"]))
            retabli = qa3d.parametrer(self.d, "sirop")
            self.assertEqual(retabli["stamp"], courant["stamp"])

    def test_ancienne_version_n_est_pas_un_secours(self):
        self.juger()
        ecrire(self.f / "Blender/sirop.blend", {"revision": 2})
        with self.assertRaisesRegex(Refus, "echelle"):
            regard.preparer(self.d)
        ou = qa3d.chemin(self.d, qa3d.parametrer(self.d, "sirop")) / "images"
        ou.mkdir(parents=True)
        for p in self.vues[-2:]:
            (ou / p.name).write_bytes(p.read_bytes())
        self.assertIn("captures ont changé", str(regard.defauts(self.d)))

    def test_formats_et_substitution_apres_remise(self):
        ou = self.juger()
        self.vues[1].write_bytes(aplat(17))
        avis = lire(ou / "verdict.json")
        ecrire(ou / "verdict.json", avis | dict(vues=regard.vues(self.f)))
        self.assertIn("remise au juge", str(regard.defauts(self.d)))
        self.vues[-1].write_bytes(aplat(18, 243, 432))
        with self.assertRaisesRegex(Refus, "486 × 864"):
            regard.preparer(self.d)

    def test_boutique_seule_puis_deux_ventes_et_un_seul_niveau(self):
        lieux = self.site["facilities"]
        lieux[1]["zone"] = 0
        lieux[1]["batch"] = True
        ecrire(self.f / "Site.json", self.site)
        with patch.object(qa3d, "parametrer", side_effect=AssertionError):
            self.juger()
        lieux[1]["batch"] = False
        ecrire(self.f / "Site.json", self.site)
        photos = regard.captures(self.f)["modeles"]
        self.assertIn("4-quartier-1", photos)
        self.assertNotIn("5-service-galette", photos)
        self.assertIn("5-service-cadeaux", photos)
        self.assertEqual(len([v for v in photos if v.startswith("Qualite3D/cadeaux/")]), 1)

    def test_identifiant_zone_niveaux_et_photo_dupliquee(self):
        lieux = self.site["facilities"]
        for modif in (dict(id="../autre"), dict(id="galette"), dict(zone=True), dict(zone=2),
                      dict(batch="false"), dict(levels=[{}])):
            with self.subTest(modif=modif):
                ecrire(self.f / "Site.json", self.site | dict(facilities=[lieux[0], lieux[1] | modif]))
                with self.assertRaises(Refus):
                    regard.preparer(self.d)
        ecrire(self.f / "Site.json", self.site)
        self.juger()
        self.vues[1].write_bytes(self.vues[2].read_bytes())
        self.assertIn("même image", str(regard.defauts(self.d)))
        ecrire(self.f / "etat.json", dict(paquet_fige=True))
        self.assertEqual(regard.captures(self.f)["modeles"], regard.POINTS[3][2])


class Regles(unittest.TestCase):
    def test_juge_une_phrase_par_capture(self):
        self.assertTrue({f"8-parking-{n:02}" for n in range(1, 11)} <= set(regard.POINTS[2][2]))

    def test_choix_paye_pour_rien(self):
        c = dict(premier_choix=dict(capacite="piste"), installations=[dict(id="caisse", role="entrance", prix=4, ouvert=1), dict(id="piste", role="activity", prix=5)])
        cout, file = economie.cout_choix(c), "secondesPersonnesEnFileDepuisChoix"

        def tour(s, solde, attente):
            i = lambda n: {k: dict(places=n, debitTheoriqueParMin=n) for k in ("caisse", "piste")}
            offre = lambda cible, genre: dict(cible=cible, type=genre, prix=cout, debit=cout, installations=i(2), solde=solde, **{file: attente})
            return dict(duree_s=s, sansAchat=dict(solde=100, installations=i(1), **{file: 50}), choix=[offre("caisse", "Speed"), offre("piste", "Level")])
        for solde, attente, bon in ((100 - cout, 52, False), (100 - cout, 40, True), (100, 52, True)):
            erreurs = economie.verifier_choix(c, tour(60, 0, 99) | dict(suite=tour(180, solde, attente)))
            self.assertEqual(not erreurs, bon, erreurs)

    def test_arbres_du_parking_accordes(self):
        c = lire(USINE / "exemples/ferme.json")
        for ambiance, attendu in ((dict(palette="foret", decor=dict(arbre=["cypres", "olivier"])), {"cypres", "feuillu"}),
                                  (dict(palette="foret", paysage="mediterranee"), {"cypres", "feuillu"}), (dict(palette="desert"), {"palmier", "cactus"})):
            c["ambiance"] = ambiance
            for ref in ("etendu/verger", "terrasses/restanques"):
                self.assertLessEqual(set(selection.style(c, ref)["essence"].split("/")), attendu)

    def test_deux_affluences_annoncees(self):
        c = lire(USINE / "exemples/miel-en-vol.json")
        self.assertEqual(conception.controler(c), [])
        c = copy.deepcopy(c)
        c["ambiance"]["visiteurs"] = 80
        self.assertIn("deux nombres", str(conception.controler(c)))

    def test_relecture_3d_sans_ouvrir_les_vues(self):
        vu = lambda note, vues=qa3d.VUES: dict(status="vu", note=note, vues=sorted(vues))
        qa3d.exiger_lecture("roue", {"1": vu("Toit net"), "2": vu("Toit agrandi")})
        for niveaux in ({"1": dict(status="vu", note="Toit net")}, {"1": vu("Toit net", ["jeu", "avant"])}, {"1": vu("Toit net"), "2": vu("toit net ")}):
            with self.assertRaises(ValueError):
                qa3d.exiger_lecture("roue", niveaux)
        points = {f"P{n}": dict(justification=f"Jeu de {n} mm vérifié sur le gros plan P{n}") for n in range(6)}
        with self.assertRaisesRegex(ValueError, "plus de cinq"):
            qa3d.exiger_justifications("roue", points)
        qa3d.exiger_justifications("roue", dict(list(points.items())[:5]))


if __name__ == "__main__":
    unittest.main()
