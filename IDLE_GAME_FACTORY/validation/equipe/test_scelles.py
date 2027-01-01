"""Une date conservée, un nom de fichier ou un seul exécutable ne valent pas une livraison."""
import json
import os
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine, economie, skills, unity
from usine.commun import ecrire, Refus


class Scelles(unittest.TestCase):
    def setUp(self):
        cache = tempfile.TemporaryDirectory()
        self.addCleanup(cache.cleanup)
        self.d = Path(cache.name)
        ecrire(self.d / "Fabrique/concept.json", {"titre": "Démo", "ambiance": {}, "installations": []})
        self.p = chaine.Production(self.d)

    def test_vue_perimee_malgre_la_meme_date(self):
        image = self.d / "Fabrique/revue/a.png"
        image.parent.mkdir()
        for nom in ("revue.json", "1-accueil.png", "premiere-image.html", "premiere-image.json"):
            (image.parent / nom).write_bytes(b"temoin")
        image.write_bytes(b"aaa")
        tampon = image.stat().st_mtime_ns
        self.p.noter("revue", "faite", cle=self.p.cle("revue"), sorties=self.p.sorties("revue"))
        (image.parent / "joueur.log").write_bytes(b"journal")
        self.assertTrue(self.p.faite("revue"))
        image.write_bytes(b"bbb")
        os.utime(image, ns=(tampon, tampon))
        self.assertFalse(self.p.faite("revue"))
        image.unlink()
        self.assertFalse(self.p.faite("revue"))

    def test_releve_et_projection_scelles_ensemble(self):
        sortie = self.d / "Fabrique/revue"
        sortie.mkdir()
        for nom in ("revue.json", "1-accueil.png", "premiere-image.html", "premiere-image.json"):
            (sortie / nom).write_bytes(b"temoin")
        for nom in ("paysage-accueil.csv", "paysage-parc.csv", "projection.json", "maquette-parc.png"):
            with self.subTest(nom=nom):
                fichier = sortie / nom
                fichier.write_bytes(b"premiere version")
                self.p.noter("revue", "faite", cle=self.p.cle("revue"), sorties=self.p.sorties("revue"))
                self.assertTrue(self.p.faite("revue"))
                fichier.write_bytes(b"seconde version")
                self.assertFalse(self.p.faite("revue"))
                fichier.unlink()
                self.assertFalse(self.p.faite("revue"))

    def test_rejeu_refuse_de_melanger_les_preuves(self):
        sortie = self.d / "Fabrique/revue"
        ecrire(sortie / "revue.json", dict(termine=True, defauts=[]))
        with patch.object(unity.shutil, "rmtree"), patch.object(unity.subprocess, "Popen") as ouvrir:
            with self.assertRaisesRegex(Refus, "précédente"):
                unity._jouer("lecteur", sortie, 1)
            ouvrir.assert_not_called()

    def test_dependance_binaire(self):
        base = self.d / "Builds/Revue"
        base.mkdir(parents=True)
        fichier = base / "Tycoon.exe"
        fichier.write_bytes(b"version-1")
        self.p.noter("compilation", "faite", cle=self.p.cle("compilation"), sorties=self.p.sorties("compilation"))
        cle = self.p.cle("revue")
        fichier.write_bytes(b"version-2")
        self.assertFalse(self.p.faite("compilation"))
        self.p.noter("compilation", "faite", cle=self.p.cle("compilation"), sorties=self.p.sorties("compilation"))
        self.assertNotEqual(cle, self.p.cle("revue"))

    def test_moteur_fige_du_banc_a_la_compilation(self):
        local = self.d / unity.PAQUET / "Core"
        local.mkdir(parents=True)
        parc = local / "Session.cs"
        parc.write_bytes(b"v1")
        self.p.etat["paquet_fige"] = True
        ecrire(self.d / "Fabrique/etat.json", self.p.etat)
        etapes = ("economie", "epreuves", "compilation")
        avant = {e: self.p.cle(e) for e in etapes}
        parc.write_bytes(b"v2")
        for e in etapes:
            self.assertNotEqual(avant[e], self.p.cle(e))
        with patch.object(economie, "compiler", return_value="banc") as construire, \
                patch.object(economie.subprocess, "run") as run:
            run.return_value.returncode = 0
            run.return_value.stdout = "[]"
            economie.banc("jouer", self.d / "Fabrique/Site.json")
            construire.assert_called_once_with(local.resolve(), commande="jouer")
        self.p.etat["paquet_fige"] = False
        autre = self.p.cle("epreuves")
        compilation = self.p.cle("compilation")
        parc.write_bytes(b"v3")
        self.assertEqual(autre, self.p.cle("epreuves"))
        self.assertNotEqual(compilation, self.p.cle("compilation"))

    def _copie_figee(self):
        local = self.d / unity.PAQUET / "Core"
        local.mkdir(parents=True)
        (local / "Session.cs").write_bytes(b"modification locale")
        ecrire(self.d / "Fabrique/etat.json", {"paquet_fige": True})
        return local.resolve()

    def _lecteur_panorama(self, moteur):
        """Témoin textuel construit à partir de la seule source commune, jamais compilé."""
        for nom, declaration in (("ParkSpec", "class ParkSpec"), ("ParkSession", "partial class ParkSession")):
            (moteur / (nom + ".cs")).write_text(
                "namespace MobileTycoon.Park { public sealed " + declaration + " {} }", encoding="utf-8")
        parc = moteur.parent / "Park"
        parc.mkdir()
        source = economie._OUVERTURE.read_text(encoding="utf-8-sig")
        source = (source.replace("public sealed partial class ParkSession", "internal sealed class ParkPanorama")
                  .replace("OpenForVisitors(ParkSpec s)", "Open(ParkSpec s)")
                  .replace("int warm = s.warmSeconds;", "int warm=s.warmSeconds;\n"
                           "  if (warm<=0 || warm>180) return new ParkSession(s);")
                  .replace("Math.Abs(", "Mathf.Abs(").replace("Math.Max(", "Mathf.Max(")
                  .replace(".At.x", ".At.V().x").replace("i<Hz", "i<ParkSession.Hz"))
        (parc / "ParkPanorama.cs").write_text(source, encoding="utf-8")
        (parc / "ParkGame.cs").write_text("""
            namespace MobileTycoon.Park {
              public sealed class ParkGame : MonoBehaviour {
                void Start() { Enter(Preferences.trial, true); }
                void Enter(bool trial, bool initial = false) {
                    ParkSession next = null;
                    next = store.Load(text => new ParkSession(spec, JsonUtility.FromJson<ParkState>(text)));
                    Session = next ?? ParkPanorama.Open(spec);
                }
                void Autre() { Session = next ?? ParkPanorama.Open(spec); }
              }
            }""", encoding="utf-8")
        (parc / "ParkCatalog.cs").write_text("""
            namespace MobileTycoon.Park {
              public static class ParkTools {
                public static Vector3 V(this P3 p) => new Vector3(p.x, p.y, p.z);
              }
            }""", encoding="utf-8")
        # Le témoin synthétique est inconnu en production. L'autoriser ici
        # seulement, avant la première mutation et jusqu'à la fin du test.
        self.assertFalse(economie._panorama_equivalent(moteur))
        temoin = economie._empreinte_lecteur(parc / "ParkGame.cs")
        reference = patch.object(economie, "_LECTEUR_PANORAMA", temoin)
        reference.start()
        self.addCleanup(reference.stop)
        return parc

    def test_amorce_du_lecteur_et_dependances(self):
        moteur = self._copie_figee()
        parc = self._lecteur_panorama(moteur)
        self.p.etat["paquet_fige"] = True
        self.assertTrue(economie._panorama_equivalent(moteur))
        etapes = ("economie", "epreuves")
        avant = {e: self.p.cle(e) for e in etapes}
        for fichier, initial, modif in (
                ("ParkPanorama.cs", "warm>180", "warm>181"),
                ("ParkPanorama.cs", "score+=900", "score+=901"),
                ("ParkPanorama.cs", '"activity"', '"activity "'),
                ("ParkPanorama.cs", "Prime(s)", "!Prime(s)"),
                ("ParkGame.cs", "Session = next", "// Session = next\n"),
                ("ParkGame.cs", "Session = next", "if(false) Session = next"),
                ("ParkGame.cs", "next = null", "next = new ParkSession(spec)"),
                ("ParkGame.cs", "Session = next", "spec.warmSeconds = 0; Session = next"),
                ("ParkGame.cs", "(text)));", "(text))) ?? new ParkSession(spec);"),
                ("ParkGame.cs", "Enter(Preferences", "spec.warmSeconds = 0; Enter(Preferences"),
                ("ParkGame.cs", "Session = next", "next = new ParkSession(spec); Session = next"),
                ("ParkGame.cs", "Session = next", "Session = new ParkSession(spec); Session = next"),
                ("ParkGame.cs", "Enter(Preferences.trial, true);", '"Enter(Preferences.trial, true);"'),
                ("ParkGame.cs", "Session = next", "\n#if false\nSession = next"),
                ("ParkCatalog.cs", "p.x, p.y", "p.z, p.y"),
        ):
            with self.subTest(fichier=fichier, initial=initial, modif=modif):
                p = parc / fichier
                original = p.read_bytes()
                tampon = p.stat().st_mtime_ns
                self.assertIn(initial.encode(), original)
                try:
                    p.write_bytes(original.replace(initial.encode(), modif.encode(), 1))
                    os.utime(p, ns=(tampon, tampon))
                    self.assertFalse(economie._panorama_equivalent(moteur))
                    for e in etapes:
                        self.assertNotEqual(avant[e], self.p.cle(e))
                finally:
                    p.write_bytes(original)
                self.assertTrue(economie._panorama_equivalent(moteur))
        jeu = parc / "ParkGame.cs"
        jeu.write_bytes(jeu.read_bytes().replace(b"Session = next", b"// chargement\n Session   =   next"))
        self.assertTrue(economie._panorama_equivalent(moteur))
        commun = self.d / "ParkSession.Opening.cs"
        commun.write_bytes(economie._OUVERTURE.read_bytes())
        with patch.object(economie, "_OUVERTURE", commun):
            self.assertTrue(economie._panorama_equivalent(moteur))
            avant = {e: self.p.cle(e) for e in etapes}
            commun.write_bytes(commun.read_bytes().replace(b"score+=900", b"score+=901"))
            self.assertFalse(economie._panorama_equivalent(moteur))
            for e in etapes:
                self.assertNotEqual(avant[e], self.p.cle(e))
        spec = moteur / "ParkSpec.cs"
        spec.write_bytes(spec.read_bytes().replace(b"ParkSpec {}", b"ParkSpec { public ParkSession OpenForVisitors() {} }"))
        self.assertFalse(economie._panorama_equivalent(moteur))

    def test_banc_fige_economie_seule(self):
        self._banc_fige_economie_seule(False)

    def test_banc_fige_panorama(self):
        self._banc_fige_economie_seule(True)

    def _banc_fige_economie_seule(self, panorama):
        local = self._copie_figee()
        if panorama:
            self._lecteur_panorama(local)
        site = self.d / "Fabrique/Site.json"
        avant = site.with_name("etat.json").read_bytes()
        sources = economie.empreinte(*economie.sources_banc(local))
        diagnostics = ("Epreuves.cs(134,15): error CS1061: 'ParkSession' sans 'ArrivalsClosed'\n"
                       "Epreuves.cs(223,40): error CS1061: 'ParkSession' sans 'ParkingBuildProgress'\n"
                       "Epreuves.cs(522,54): error CS0117: 'ParkSession' sans 'ArrivalsClosed'\n")
        cibles, appels = [], []

        def lancer(args, **options):
            if args[0] != "dotnet":
                appels.append((args[0], args[1]))
                resultat = '[{"profil":"actif"}]' if args[1] == "jouer" else "{}"
                return economie.subprocess.CompletedProcess(args, 0, resultat, "")
            self.assertIn(f"-p:Core={local}{os.sep}", args)
            cible = Path(next(a.split("=", 1)[1] for a in args if a.startswith("-p:Sorties=")))
            cibles.append(cible)
            self.assertIn(f"-p:EconomieSeule={str(len(cibles) == 2).lower()}", args)
            self.assertEqual("-p:OuverturePanorama=true" in args, panorama and "-p:EconomieSeule=true" in args)
            if "-p:EconomieSeule=true" not in args:
                return economie.subprocess.CompletedProcess(args, 1, diagnostics, diagnostics + "    3 Erreur(s)")
            (cible / "bin").mkdir(parents=True)
            (cible / "bin/banc.exe").write_bytes(b"banc limite")
            return economie.subprocess.CompletedProcess(args, 0, "", "")

        with patch.object(economie, "CACHE", self.d / "cache"), patch.object(economie.subprocess, "run", lancer):
            commandes = ["tarifer", "occuper", "jouer", "minute"]
            for commande in commandes:
                resultat = economie.banc(commande, site)
                if commande in ("tarifer", "occuper"):
                    self.assertEqual(resultat, {})
                else:
                    mesure = resultat[0] if commande == "jouer" else resultat
                    self.assertEqual(mesure["mode_banc"], "economie_seule")
                    self.assertIs(mesure["ouverture_approximative"], not panorama)
                    self.assertIs(mesure.get("ouverture_panorama", False), panorama)
                    self.assertIs(mesure["epreuves_disponibles"], False)
            self.assertEqual(len(cibles), 2)
            self.assertNotEqual(cibles[0], cibles[1])
            for controle in ("eprouver", "circuler", "cycle-visiteurs"):
                with self.assertRaisesRegex(Refus, "figé") as erreur:
                    economie.banc(controle, site)
                self.assertIn("copie", str(erreur.exception))
                self.assertIn("paquet_fige", str(erreur.exception))
                for diagnostic in diagnostics.splitlines():
                    self.assertEqual(erreur.exception.defauts.count(diagnostic), 1)
        self.assertEqual(appels, [(str(cibles[1] / "bin/banc.exe"), c) for c in commandes])
        self.assertFalse((cibles[0] / "empreinte.txt").exists())
        self.assertEqual(site.with_name("etat.json").read_bytes(), avant)
        self.assertEqual(economie.empreinte(*economie.sources_banc(local)), sources)
        self.assertEqual((local / "Session.cs").read_bytes(), b"modification locale")

    def _charge(self):
        moteur = self._copie_figee()
        d = self.d / "Fabrique"
        ecrire(d / "Site.json", {"facilities": [{"id": "entree"}]})
        mesures = dict(charge_partielle=True, prechauffage_s=600, duree_s=480, releves=240,
                       visiteurs_pic=45, file_pic=3, reservations_pic=7, services=dict(entree=81),
                       occupation=dict(_file=.05, _marche=.25, entree=.5))
        return d, moteur / "Session.cs", dict(charge_partielle=True, mesures=mesures, defauts=[])

    def test_charge_informative_sur_refus_du_vieux_banc(self):
        d, moteur, rapport = self._charge()
        limite = economie._SondesAbsentes("Sondes absentes", ["ParkingBuildProgress"])
        with patch.object(economie, "banc", side_effect=[limite, rapport]) as lancer:
            with self.assertRaisesRegex(Refus, "charge-archive.json"):
                economie.eprouver(d)
            self.assertEqual([a.args[0] for a in lancer.call_args_list], ["eprouver", "charge"])
        self.assertFalse((d / "epreuves.json").exists())
        self.assertEqual(economie.charge_archive(d, relire=True), rapport["mesures"])
        for fichier in (d / "Site.json", moteur):
            contenu = fichier.read_bytes()
            fichier.write_bytes(contenu + b" ")
            with self.assertRaisesRegex(Refus, "archive"):
                economie.charge_archive(d, relire=True)
            fichier.write_bytes(contenu)
        with patch.object(economie, "banc", side_effect=Refus("autre cause", ["erreur de code"])) as lancer:
            with self.assertRaisesRegex(Refus, "autre cause"):
                economie.eprouver(d)
            self.assertEqual(lancer.call_count, 1)
        with patch.object(economie, "banc", return_value=rapport):
            with self.assertRaisesRegex(Refus, "incomplètes"):
                economie.eprouver(d)
        self.assertFalse((d / "epreuves.json").exists())

    def test_charge_archive_incomplete(self):
        d, _, rapport = self._charge()
        for champ, valeur in (("releves", 239), ("duree_s", 120), ("visiteurs_pic", 0), ("file_pic", 46),
                              ("reservations_pic", False), ("occupation", {}),
                              ("services", {"entree": 0}), ("services", {"autre": 40}),
                              ("occupation", {"_file": .25, "_marche": float("nan"), "entree": .25})):
            essai = rapport | {"mesures": rapport["mesures"] | {champ: valeur}}
            with self.subTest(champ=champ), patch.object(economie, "banc", return_value=essai), self.assertRaises(Refus):
                economie.charge_archive(d)
        with patch.object(economie, "banc", return_value=rapport | {"defauts": ["réservation non libérée"]}):
            with self.assertRaises(Refus):
                economie.charge_archive(d)
        self.assertFalse((d / "charge-archive.json").exists())

    def test_bilan_ouverture_du_banc_fige(self):
        self._copie_figee()
        dossier = self.d / "Fabrique"
        concept = dict(installations=[], zones=["entrée", "suite"])
        profils = [dict(profil=nom, fin=160, premier=10, achats3=12, zones=[0, 9], revenu10=100, revenuFin=350,
                        erreurs=[], secheresse=60, secheresse10=30, gainAbsence=0, usage={}, note=4.5)
                   for nom in economie.CHRONOMETRES + economie.SURETE]
        sorties = dict(occuper={"_marche": .3, "_file": .1}, tarifer={"journal": []}, jouer=profils,
                       minute={"choix": [], "defauts": []})

        def simuler(args, **options):
            return economie.subprocess.CompletedProcess(args, 0, json.dumps(sorties[args[1]]), "")

        for mode in ("economie", "economie-panorama", "complet"):
            reduit, panorama = mode != "complet", mode == "economie-panorama"
            exe = self.d / mode / "bin/banc.exe"
            with patch.object(economie, "compiler", return_value=exe), patch.object(economie, "dire"), \
                    patch.object(economie, "assembler", return_value={}), patch.object(economie.subprocess, "run", simuler):
                economie.equilibrer(concept, {}, dossier)
            bilan = json.loads((dossier / "equilibre.json").read_bytes())
            for mesure in [bilan, bilan["premiere_minute"], *bilan["mesures_par_profil"].values()]:
                if reduit:
                    self.assertEqual(mesure["mode_banc"], "economie_seule")
                    self.assertIs(mesure["ouverture_approximative"], not panorama)
                    self.assertIs(mesure.get("ouverture_panorama", False), panorama)
                    self.assertIs(mesure["epreuves_disponibles"], False)
                else:
                    self.assertFalse({"mode_banc", "ouverture_approximative", "epreuves_disponibles"} & mesure.keys())
            legende = bilan["unites"]["premiere_minute"]
            self.assertEqual("ouverture approximative" in legende, reduit and not panorama)
            self.assertEqual("panorama" in legende, panorama)
            self.assertEqual("même ouverture que le joueur" in legende, not reduit)
            self.assertEqual("approximative" in bilan["calibration"]["explication"], reduit and not panorama)
            self.assertEqual("panorama" in bilan["calibration"]["explication"], panorama)
            self.assertEqual(bilan["calibration"]["effets_choix"], [])

    def _calibrer(self, essais, *, minute=None, installation=None, occupations=None, prix=None, achats=()):
        """Les mesures du banc sont imposées, les décisions de l'usine restent réelles."""
        dossier = self.d / "Fabrique"
        concept = dict(installations=[installation] if installation else [], zones=["entrée", "suite"])
        usage = {installation["id"]: .3} if installation else {}
        passages = iter(occupations or [usage])
        essais = iter(essais)
        achats = iter(achats)

        def simuler(action, site, *args):
            if action == "occuper":
                return dict(_marche=.3, _file=.1, **next(passages))
            if action == "tarifer":
                return {"journal": [], "depart": 50, **json.loads(json.dumps(prix or {}))}
            if action == "achats":
                return next(achats)
            if action == "jouer":
                changements = next(essais)
                return [dict(dict(profil=n, fin=160, premier=10, achats3=12, zones=[0, 9], revenu10=100,
                                  revenuFin=350, erreurs=[], secheresse=60, secheresse10=30, secheresseA=75,
                                  gainAbsence=0, usage=usage, note=4.5), **changements.get(n, {}))
                        for n in economie.CHRONOMETRES + economie.SURETE]
            self.assertEqual(action, "minute")
            ventes = {i["id"]: dict(premiereVente_s=50) for i in concept["installations"]}
            return minute or {"choix": [], "defauts": [], "suite": {"sansAchat": {"installations": ventes}}}

        with patch.object(economie, "banc", simuler), patch.object(economie, "dire"), \
                patch.object(economie, "assembler", return_value={}), patch.object(
                    economie, "duree", side_effect=lambda i, n, facteur, place: facteur):
            erreur = None
            try:
                economie.equilibrer(concept, {}, dossier, tours=3)
            except Refus as exc:
                erreur = exc
        bilan = json.loads((dossier / "equilibre.json").read_bytes())
        self.assertEqual(bilan["defauts"], erreur.defauts if erreur else [])
        self.assertEqual(bool(erreur), bilan["calibration"]["issue"] != "validé")
        return bilan

    def test_amorce_limitee_au_premier_cran_des_services_ouverts(self):
        offre = dict(niveaux=[0, 40, 100], vitesse=[20, 40], tarif=[30, 60])
        concept = dict(installations=[
            dict(id="caisse", role="entrance", zone=0, ouvert=1, prix=6),
            dict(id="roue", role="activity", zone=0, ouvert=1, prix=5),
            dict(id="repos", role="rest", zone=0, ouvert=1, prix=0),
            dict(id="ferme", role="shop", zone=0, ouvert=0, prix=3),
            dict(id="loin", role="shop", zone=1, ouvert=1, prix=3)],
            premier_choix=dict(guichet="vitesse", capacite="roue", billets=1))
        prix = dict(installations={i["id"]: json.loads(json.dumps(offre)) for i in concept["installations"]},
                    parking=[0, 150], zones=[0, 200])
        prix["installations"]["roue"]["tarif"][0] = 12
        # Avec 100 pièces, le plancher du premier choix protège toutes ces petites offres.
        courant = json.loads(json.dumps(prix))
        economie.premier_choix(concept, courant)
        self.assertEqual(courant["depart"], 100)
        self.assertEqual(courant["installations"]["caisse"]["vitesse"][0], 106)
        self.assertEqual(courant["installations"]["roue"]["niveaux"][1], 106)
        self.assertEqual(courant["installations"]["roue"]["vitesse"][0], 112)
        proteges = json.loads(json.dumps(courant))
        self.assertEqual(economie._prix_amorce(concept, courant, .9), {})
        self.assertEqual(courant, proteges)
        # Rejouer aussi le cas historique où les offres concurrentes peuvent baisser.
        concept["capital_initial"] = 0
        economie.premier_choix(concept, prix)
        avant = json.loads(json.dumps(prix))
        self.assertEqual(economie._prix_amorce(concept, prix, 1), {})
        self.assertEqual(prix, avant)
        self.assertEqual(economie._prix_amorce(concept, prix, .9), {
            "caisse.tarif": [30, 27], "roue.vitesse": [20, 18], "repos.vitesse": [20, 18]})
        for nom, axe in (("caisse", "tarif"), ("roue", "vitesse"), ("repos", "vitesse")):
            avant["installations"][nom][axe][0] = prix["installations"][nom][axe][0]
        self.assertEqual(prix, avant)

    def test_huitieme_achat_rejoue_sur_tous_les_profils(self):
        lieu = dict(id="roue", role="activity", mode="groupe", paliers=[1], zone=0, ouvert=1, prix=4)
        tarifs = dict(installations={"roue": dict(vitesse=[30, 50], tarif=[40, 80])})
        lent = {"actif": dict(achats3=7)}
        huit = {"actif": dict(achats3=8)}
        b = self._calibrer([lent, huit], installation=lieu, prix=tarifs, achats=[7, 7, 8])
        a, t = b["tentatives"]
        self.assertEqual(t["changements"], {"amorce": [1, .625]})
        self.assertEqual(t["prix_amorce"], {"roue.vitesse": [30, 19], "roue.tarif": [40, 25]})
        self.assertIn("roue.vitesse de 30 à 19", t["explication"])
        self.assertEqual([x["achats_3min"] for x in b["calibration"]["sondages_achats"]], [7, 7, 8])
        self.assertEqual(a["diagnostics"][0]["suivant"], {"mesure": 8, "conforme": True})
        self.assertEqual(b["defauts"], [])
        self.assertEqual(len(b["mesures_par_profil"]), 7)
        # Le huitième achat ne justifie pas une anomalie sur un autre profil.
        b = self._calibrer([lent, dict(huit, absent=dict(erreurs=["incident"])), lent],
                           installation=lieu, prix=tarifs, achats=[8])
        self.assertTrue(b["defauts"])
        self.assertEqual(b["tour_retenu"], 1)
        self.assertEqual(json.loads((self.d / "Fabrique/prix.json").read_bytes())["installations"],
                         tarifs["installations"])

    def test_prix_amorce_arrondis_et_limite_sans_relance_inutile(self):
        lent = {"actif": dict(achats3=7)}
        lieu = dict(id="roue", role="activity", mode="groupe", paliers=[1], zone=0, ouvert=1, prix=4)
        prix = dict(installations={"roue": dict(vitesse=[1], tarif=[])})
        b = self._calibrer([lent], installation=lieu, prix=prix)
        self.assertEqual(len(b["tentatives"]), 1)
        self.assertEqual(b["tours"], 1)
        self.assertIn("arrondi", b["calibration"]["issue"])
        prix["installations"]["roue"]["vitesse"][0] = 100
        b = self._calibrer([lent], installation=lieu, prix=prix, achats=[7] * 4)
        self.assertEqual(b["tours"], 1)
        self.assertEqual([x["prix_amorce"]["roue.vitesse"] for x in b["calibration"]["sondages_achats"]],
                         [[100, 88], [100, 75], [100, 62], [100, 50]])
        self.assertTrue(b["defauts"])

    def test_premiere_vente_de_chaque_offre_payante_ouverte(self):
        offre = dict(id="boutique", ouvert=1, prix=3)
        concept = dict(installations=[offre, dict(id="toilettes", ouvert=1, prix=0),
                                     dict(id="kiosque", prix=5)])
        vente = dict(premiereVente_s=180)
        minute = dict(suite=dict(sansAchat=dict(installations={"boutique": vente})))
        self.assertFalse(economie._ventes_ouverture(concept, minute))
        for mauvais in (0, -1, 180.01, None, False, "45", float("nan")):
            vente["premiereVente_s"] = mauvais
            erreur, = economie._ventes_ouverture(concept, minute)
            self.assertIn("boutique", erreur)
        self.assertIn("boutique", str(economie._ventes_ouverture(concept, {})))
        self.assertFalse(economie._ventes_ouverture(concept, dict(ouverture_approximative=True)))

    def test_explication_attente_choix_et_essai_accepte(self):
        # Le pire profil change. Un progrès se mesure sur le profil qui avait échoué.
        essais = [{"batisseur": dict(secheresse=213, attenteMax=dict(cible="quai", raison="Travaux en cours"))},
                  {"batisseur": dict(secheresse=134), "obstine": dict(secheresse=151), "actif": dict(fin=154)}]

        def relever(t, solde, file):
            return dict(duree_s=t, sansAchat=dict(solde=100, secondesPersonnesEnFileDepuisChoix=70),
                        choix=[dict(cible="quai", type="Level", debit=12, solde=solde,
                                    secondesPersonnesEnFileDepuisChoix=file)])

        minute = dict(relever(60, 88, 75), suite=relever(180, 140, 50), defauts=[])
        b = self._calibrer(essais, minute=minute)
        t1, t2 = b["tentatives"]
        self.assertEqual((t1["decision"], t2["decision"]), ("écarté", "accepté"))
        d, = t1["diagnostics"]
        self.assertEqual((d["profil"], d["mesure"], d["seuil"], d["ecart"]), ("batisseur", 213, 210, 3))
        self.assertEqual(d["origine"]["cible"], "quai")
        self.assertEqual(d["suivant"], {"mesure": 134, "conforme": True})
        self.assertNotIn("piste", d)
        self.assertIn("210", t1["explication"])
        self.assertEqual(t2["changements"]["courbe"], [1.1, .95])
        self.assertEqual(t2["changements"]["cible_h"], [3, 2.79])
        self.assertEqual(b["calibration"]["ecart_duree_actif_min"], -6)
        effets = b["calibration"]["effets_choix"]
        self.assertEqual([(e["duree_s"], e["ecart_solde"], e["ecart_attente_s"]) for e in effets],
                         [(60, -12, 5), (180, 40, -20)])

    def test_essais_non_convergents_et_reglage_non_rejoue(self):
        # La même anomalie s'aggrave. Retenir le premier ex aequo n'autorise pas la livraison.
        b = self._calibrer([{"obstine": dict(secheresse10=d)} for d in (145, 150, 152)])
        self.assertEqual(b["calibration"]["issue"], "limite d’essais")
        self.assertEqual(b["tour_retenu"], 1)
        a, b, c = b["tentatives"]
        self.assertEqual(a["decision"], "refusé")
        self.assertEqual(a["diagnostics"][0]["seuil"], 144)
        self.assertEqual(a["diagnostics"][0]["suivant"], {"mesure": 150, "conforme": False})
        self.assertIn("solde", a["diagnostics"][0]["piste"])
        self.assertEqual(c["changements"], {"elan": [.9, .8]})
        self.assertNotIn("suivant", c["diagnostics"][0])

    def test_occupation_en_groupe_et_duree_rejouee(self):
        attraction = dict(id="roue", role="activity", mode="groupe", paliers=[1])
        b = self._calibrer([{"actif": dict(usage={"roue": .14})}, {"actif": dict(usage={"roue": .16})}],
                          installation=attraction, occupations=[{"roue": .17}, {"roue": .25}])
        debut, fin = b["calibration"]["occupation"]
        self.assertIn("roue", debut["hors_cible"])
        self.assertFalse(fin["hors_cible"])
        t1, t2 = b["tentatives"]
        d, = t1["diagnostics"]
        self.assertEqual((d["installation"], d["seuil"], d["ecart"]), ("roue", 15.4, -1.4))
        self.assertEqual(d["suivant"]["mesure"], 16)
        self.assertIn("durees.roue", t2["changements"])
        self.assertNotIn("charge", d)  # ancien rapport sans compteurs

    @staticmethod
    def _occupation(usage, places, services, somme):
        ligne = dict(places=places, services=services, somme_actifs=somme)
        sondage = dict(prechauffage_s=600, duree_s=480, releves=240, services=services,
                       somme_actifs=somme, installations={"lieu": ligne})
        return dict(usage={"lieu": usage}, sondageOccupation=sondage, etatFinal=dict(tousAchats=True, ouverts=1))

    def test_charge_rare_arrondie_a_zero_et_services_a_cheval_sur_la_mesure(self):
        lieu = dict(id="lieu", role="rest", mode="poste", paliers=[dict(places=12)])
        essais = [dict(actif=self._occupation(0, 12, services, somme)) for services, somme in ((1, 11), (0, 1), (0, 0))]
        b = self._calibrer(essais, installation=lieu)
        a, t, u = b["tentatives"]
        d, = a["diagnostics"]
        self.assertEqual((d["mesure"], d["seuil"], d["ecart"]), (0, 5, -5))
        self.assertEqual(d["charge"], dict(places=12, services=1, somme_actifs=11, releves=240, duree_s=480,
                                           moyenne=.045833, cible=.6, ecart=-.554167))
        self.assertIn("1 service terminé", a["explication"])
        self.assertIn("arrondie à 0 %", a["explication"])
        self.assertEqual(t["diagnostics"][0]["charge"]["moyenne"], .004167)
        self.assertEqual(u["diagnostics"][0]["charge"]["moyenne"], 0)
        for essai in (t, u):
            self.assertIn("aucun service terminé", essai["explication"])
            self.assertIn("accès", essai["diagnostics"][0]["piste"])
        self.assertEqual(b["tour_retenu"], 1)
        self.assertEqual(b["mesures_par_profil"]["actif"]["sondageOccupation"]["services"], 1)
        self.assertEqual(d["suivant"], {"mesure": 0, "conforme": False})
        self.assertTrue(economie.stagnation(b["tentatives"]))
        self.assertEqual(a["decision"], "refusé")

    def test_comparaison_occupation_du_meme_essai_sans_modifier_les_prix_ni_le_refus(self):
        lieu = dict(id="lieu", role="rest", mode="poste", paliers=[dict(places=12)])
        noms = economie.CHRONOMETRES + economie.SURETE
        rare = {n: self._occupation(.01, 12, 1, 26) for n in noms}
        essais = [dict(rare, actif=self._occupation(0, 12, 0, 1)),
                  dict(rare, actif=self._occupation(.02, 12, 2, 44), maladroit=self._occupation(.05, 12, 5, 131)),
                  {n: self._occupation(0, 12, 0, 0) for n in noms}]
        b = self._calibrer(essais, installation=lieu)
        prix = (self.d / "Fabrique/prix.json").read_bytes()
        avant = self._calibrer([{n: dict(usage=r["usage"]) for n, r in e.items()} for e in essais],
                               installation=lieu)
        self.assertEqual(prix, (self.d / "Fabrique/prix.json").read_bytes())
        for cle in ("tour_retenu", "tours", "defauts", "occupation", "profils"):
            self.assertEqual(b[cle], avant[cle])
        for tour, ref in zip(b["tentatives"], avant["tentatives"], strict=True):
            for cle in ("changements", "decision", "defauts"):
                self.assertEqual(tour[cle], ref[cle])
            self.assertNotIn("comparaison_profils", ref["diagnostics"][0])
        a, t, u = [e["diagnostics"][0] for e in b["tentatives"]]
        for diag, servis, arrondis in ((a, 6, 0), (t, 7, 1), (u, 0, 0)):
            c = diag["comparaison_profils"]
            self.assertEqual((c["profils"], c["avec_service"]), (7, servis))
            self.assertEqual(c["brut"], dict(sous_minimum=7, dans_cible=0, au_dessus=0))
            self.assertEqual(c["arrondi"]["dans_cible"], arrondis)
        self.assertEqual(t["comparaison_profils"]["effets_arrondi"],
                         {"maladroit": dict(brut_pct=4.548611, arrondi_pct=5)})
        self.assertIn("d’autres profils", a["piste"])
        self.assertIn("avant arrondi", t["piste"])
        self.assertIn("Vérifier l’accès", u["piste"])
        self.assertIn("1/7", b["tentatives"][1]["explication"])

    def test_comparaison_ecarte_archives_et_sondages_incomplets_sans_remplacer_actif(self):
        lieu = dict(id="lieu", role="rest", mode="poste", paliers=[dict(places=12)])
        fiable = self._occupation(.05, 12, 5, 144)
        faux = self._occupation(.05, 12, 5, 1)
        faible = self._occupation(0, 12, 0, 1)
        essais = [dict(actif=faible, rentable=fiable, obstine=faux),
                  dict(actif=faible, obstine=faux),
                  dict(actif=dict(faux, usage={"lieu": 0}, etatFinal={}), rentable=fiable, absent=fiable)]
        b = self._calibrer(essais, installation=lieu)
        a, t, u = [e["diagnostics"][0] for e in b["tentatives"]]
        c = a["comparaison_profils"]
        self.assertEqual((c["profils"], c["avec_service"], c["brut"]["dans_cible"]), (2, 1, 1))
        self.assertNotIn("comparaison_profils", t)
        self.assertNotIn("comparaison_profils", u)
        self.assertNotIn("charge", u)

    def test_comparaison_groupe_et_saturation_aux_deux_bornes(self):
        lieu = dict(id="lieu", role="activity", mode="groupe", paliers=[dict(places=10)])
        essai = dict(actif=self._occupation(.97, 10, 4, 2328), rentable=self._occupation(.95, 10, 3, 2284),
                     distrait=self._occupation(.15, 10, 2, 370), obstine=self._occupation(.95, 10, 3, 2280))
        b = self._calibrer([essai, {}], installation=lieu)
        c = b["tentatives"][0]["diagnostics"][0]["comparaison_profils"]
        self.assertEqual(c["brut"], dict(sous_minimum=0, dans_cible=2, au_dessus=2))
        self.assertEqual(c["arrondi"], dict(sous_minimum=1, dans_cible=2, au_dessus=1))
        self.assertEqual(set(c["effets_arrondi"]), {"distrait", "rentable"})
        self.assertEqual(b["defauts"], [])

    def test_charge_groupe_arrondi_decisif_et_saturation(self):
        lieu = dict(id="lieu", role="activity", mode="groupe", paliers=[dict(places=10)])
        essais = [dict(actif=self._occupation(u, 10, 9, s)) for u, s in ((.15, 370), (.97, 2320), (.16, 384))]
        b = self._calibrer(essais, installation=lieu)
        a, t, u = b["tentatives"]
        d, = a["diagnostics"]
        self.assertEqual((d["seuil"], d["charge"]["cible"], d["charge"]["ecart"]), (15.4, 1.54, .001667))
        self.assertIn("refus vient de l’arrondi", a["explication"])
        d, = t["diagnostics"]
        self.assertEqual((d["seuil"], d["charge"]["cible"], d["charge"]["ecart"]), (95, 9.5, .166667))
        self.assertIn("maximum", t["explication"])
        self.assertEqual(u["diagnostics"], [])
        self.assertEqual(u["decision"], "accepté")
        # Le service peut finir avant le premier instant échantillonné.
        essais = [dict(actif=self._occupation(0, 10, 1, 0)), {}]
        b = self._calibrer(essais, installation=dict(lieu, mode="libre"))
        a, _ = b["tentatives"]
        self.assertEqual(a["diagnostics"][0]["charge"]["cible"], 2.2)
        self.assertIn("Aucun relevé", a["explication"])

    def test_sondage_altere_ecarte_sans_changer_le_refus(self):
        lieu = dict(id="lieu", role="rest", mode="poste", paliers=[dict(places=5)])
        concept = dict(installations=[lieu])
        for usage, somme, attendu in ((0, 6, True), (.01, 6, True), (0, 7, False), (.01, 5, False)):
            profil = dict(self._occupation(usage, 5, 1, somme), fin=160)
            self.assertIs(economie._sondage_coherent(concept, profil), attendu)
        for cible, cle, valeur in (
                ("profil", "fin", -1), ("profil", "etatFinal", {}), ("profil", "sondageOccupation", []),
                ("profil", "usage", {"lieu": False}), ("profil", "usage", {"autre": 0}),
                ("sondage", "prechauffage_s", 120), ("sondage", "duree_s", 180), ("sondage", "releves", 239),
                ("sondage", "installations", {}), ("sondage", "services", True), ("sondage", "somme_actifs", 2),
                ("ligne", "places", 6), ("ligne", "services", -1), ("ligne", "services", 2),
                ("ligne", "services", True), ("ligne", "somme_actifs", 1.0), ("ligne", "somme_actifs", -1),
                ("ligne", "somme_actifs", 1201), ("ligne", "somme_actifs", 3)):
            with self.subTest(cible=cible, cle=cle, valeur=valeur):
                profil = dict(self._occupation(0, 5, 1, 1), fin=160)
                sondage = profil["sondageOccupation"]
                objets = dict(profil=profil, sondage=sondage, ligne=sondage["installations"]["lieu"])
                objets[cible][cle] = valeur
                self.assertFalse(economie._sondage_coherent(concept, profil))
        altere = self._occupation(0, 5, 1, 7)
        b = self._calibrer([dict(actif=altere)] * 3, installation=lieu)
        self.assertTrue(b["defauts"])
        self.assertNotIn("sondageOccupation", b["mesures_par_profil"]["actif"])
        self.assertNotIn("charge", b["tentatives"][0]["diagnostics"][0])

    def test_echec_apres_choix_et_impossibilite_de_regler(self):
        b = self._calibrer([{}], minute=dict(choix=[], defauts=["aucune vente"]))
        self.assertEqual(b["calibration"]["issue"], "première minute refusée")
        self.assertEqual(b["tentatives"][0]["decision"], "refusé")
        self.assertIn("aucune vente", b["calibration"]["explication"])
        b = self._calibrer([{"rentable": dict(premier=economie.REGLES["premier_achat_s"] + 1)}])
        self.assertEqual(b["calibration"]["issue"], "réglages inchangés")
        self.assertEqual(b["tentatives"][0]["diagnostics"][0]["ecart"], 1)
        self.assertNotIn("suivant", b["tentatives"][0]["diagnostics"][0])

    def test_banc_refuse_mesure_non_finie_avant_calibration(self):
        site = self.d / "Fabrique/Site.json"
        with patch.object(economie, "compiler", return_value="banc"), patch.object(economie.subprocess, "run") as process:
            process.return_value.returncode = 0
            for invalide in ("NaN", "Infinity", "-Infinity", "1e309", "-9e500"):
                with self.subTest(invalide=invalide), self.assertRaises(Refus):
                    process.return_value.stdout = '[{"note":' + invalide + '}]'
                    economie.banc("jouer", site)
            process.return_value.stdout = '[{"note":3.56,"erreurs":["NaN"]}]'
            self.assertEqual(economie.banc("jouer", site), [dict(note=3.56, erreurs=["NaN"])])

    def test_decision_independante_des_libelles_et_origine_de_l_attente(self):
        # Le moteur peut lui-même signaler un problème avec ces mots.
        b = self._calibrer([{"actif": dict(erreurs=["Vérification des dix premières minutes"])}])
        self.assertEqual(b["calibration"]["issue"], "réglages inchangés")
        self.assertEqual(b["tentatives"][0]["diagnostics"][0]["regle"], "moteur")
        essai = {"actif": dict(secheresse=220, attenteMax=dict(cible="quai", raison="Travaux en cours"))}
        b = self._calibrer([essai] * 3)
        self.assertIn("chantier", b["tentatives"][0]["diagnostics"][0]["piste"])
        self.assertIn("quai", b["tentatives"][0]["explication"])

    def test_conditions_limites_et_profil_inacheve(self):
        mesures = {"actif": dict(fin=90, premier=20, gainAbsence=60, achats3=8, zones=[0, 3], note=3.56,
                                 revenu10=100, revenuFin=4000, secheresse=210, secheresse10=90),
                   "obstine": dict(secheresse10=144), "distrait": dict(premier=40), "absent": dict(premier=40)}
        for n in economie.CHRONOMETRES + economie.SURETE:
            mesures.setdefault(n, {}).setdefault("fin", 135)
        b = self._calibrer([mesures])
        self.assertEqual(b["calibration"]["issue"], "validé")
        b = self._calibrer([{"actif": dict(fin=-1, premier=-1, zones=[0, -1])}, {}])
        d = b["tentatives"][0]["diagnostics"]
        self.assertTrue(all(c["mesure"] is None for c in d))
        self.assertEqual(len(d), 4)
        self.assertIsNone(b["calibration"]["ecart_duree_actif_min"])
        self.assertNotIn("-1 min", b["tentatives"][0]["explication"])

    def test_banc_aucun_repli_sur_erreur_distincte_ou_socle(self):
        local = self._copie_figee()
        connu = "Epreuves.cs(134,15): error CS1061: 'ParkSession' sans 'ArrivalsClosed'"
        autre = "Session.cs(1,1): error CS1002: ; attendu"
        for moteur, diagnostic in ((local, connu.replace("Epreuves.cs", "Session.cs")),
                                   (local, connu.replace("ArrivalsClosed", "Autre")),
                                   (local, (connu + "\n") * 9 + autre), (economie.MOTEUR, connu)):
            with patch.object(economie, "CACHE", self.d / "cache"), patch.object(economie.subprocess, "run") as run:
                run.return_value = economie.subprocess.CompletedProcess([], 1, "", diagnostic)
                with self.assertRaisesRegex(Refus, "Le moteur ne compile pas") as erreur:
                    economie.compiler(moteur, commande="jouer")
                run.assert_called_once()
                self.assertIn(diagnostic.splitlines()[-1], erreur.exception.defauts)

    def test_banc_fige_refuse_aussi_un_repli_en_echec(self):
        local = self._copie_figee()
        connu = "Epreuves.cs(522,54): error CS0117: 'ParkSession' sans 'ArrivalsClosed'"
        autre = "Banc.cs(8,5): error CS1061: 'ParkSession' sans 'Autre'"
        with patch.object(economie, "CACHE", self.d / "cache"), patch.object(economie.subprocess, "run") as run:
            run.side_effect = [economie.subprocess.CompletedProcess([], 1, e, "") for e in (connu, autre)]
            with self.assertRaisesRegex(Refus, "Le moteur ne compile pas") as erreur:
                economie.compiler(local, commande="minute")
            self.assertEqual(erreur.exception.defauts, [autre])
            self.assertIn("-p:EconomieSeule=true", run.call_args.args[0])
        self.assertFalse(list((self.d / "cache").rglob("empreinte.txt")))

    def test_copie_sans_registre_et_travaux_locaux(self):
        self.addCleanup(sys.path.__setitem__, slice(None), sys.path[:])
        (self.d / "Assets").mkdir()
        (self.d / "ProjectSettings").mkdir()
        local = self.d / unity.PAQUET / "Core"
        local.mkdir(parents=True)
        fichier = local / "Session.cs"
        fichier.write_bytes(b"jeu")
        unity.preparer({}, self.d, False)
        self.assertEqual(fichier.read_bytes(), b"jeu")
        with self.assertRaisesRegex(Refus, "Modifications locales"):
            unity.preparer({}, self.d)
        self.assertEqual(fichier.read_bytes(), b"jeu")
        ecrire(self.d / "Fabrique/paquet.json", {"empreinte": "precedente"})
        local.rename(local.with_name("en_attente"))
        with self.assertRaisesRegex(Refus, "figé introuvable"):
            unity.preparer({}, self.d, False)

    def test_ancienne_production_a_verifier(self):
        self.p.noter("concept", "faite", cle=self.p.cle("concept"))
        self.assertFalse(self.p.faite("concept"))

    def test_mauvais_types_avant_parking(self):
        for valeur in (None, 0, "en épi", {"choix": {"modele": {}}}):
            self.p.concept["parking"] = valeur
            with self.assertRaises(Refus):
                self.p.executer("concept")
            self.assertEqual(self.p.etat["etapes"]["concept"]["statut"], "à corriger")

    def test_revue_avec_et_sans_composition_hors_ecran(self):
        source = self.d / unity.PAQUET / "Park/ParkReview.cs"
        source.parent.mkdir(parents=True)
        for valeur, resultat in ((None, ()), ("ancien", ()), ("TycoonCommerce/ReadPanel", ("-batchmode",))):
            if valeur:
                source.write_text(valeur, encoding="utf-8")
            with patch.object(os, "environ", dict(os.environ, USINE_REVUE="auto")):
                self.assertEqual(unity.mode_revue(self.d), resultat)
        with patch.object(os, "environ", dict(os.environ, USINE_REVUE="fenetre")):
            self.assertEqual(unity.mode_revue(self.d), ())
        with patch.object(os, "environ", dict(os.environ, USINE_REVUE="autre")):
            with self.assertRaises(Refus):
                unity.mode_revue(self.d)

    def test_rejeu_garde_la_trace_de_l_echec(self):
        sortie = self.d / "Fabrique/revue"
        ecrire(sortie / "revue.json", dict(termine=True, defauts=["témoin"], masquee=True))
        avant = (sortie / "revue.json").read_bytes()
        with patch.object(unity.subprocess, "Popen"), self.assertRaises(Refus):
            unity._jouer("lecteur", sortie, 1)
        archives = list((sortie.parent / "revues-interrompues/revue").glob("*.json"))
        self.assertEqual([p.read_bytes() for p in archives], [avant])
        self.assertFalse((sortie / "revue.json").exists())

    def test_declaration_du_lecteur_et_code_de_sortie(self):
        ok = dict(termine=True, defauts=[])
        ko = dict(termine=True, defauts=["Défaut mesuré"])
        unity.verifier_sortie(ok, 0)
        unity.verifier_sortie(ko, 3)
        for rapport, code in (({}, 0), (None, 0), (dict(ok, termine=False), 0), (ok, 1), (ko, 0), (ko, 9)):
            with self.assertRaises(Refus):
                unity.verifier_sortie(rapport, code)

    def test_lecture_inconnue_sans_validation_partielle(self):
        local = self.d / "lectures.json"
        ecrire(local, {"deja-lu": {}})
        avant = local.read_bytes()
        with patch.object(skills, "LECTURES", local), patch.object(
                skills, "trouver", return_value={"maison": self.d / "Fabrique/concept.json"}):
            with self.assertRaisesRegex(Refus, "guide principal") as erreur:
                skills.marquer(["maison", "idle-game-factory", "inconnu"])
            self.assertIn("inconnu · skill inconnu", str(erreur.exception))
            self.assertEqual(local.read_bytes(), avant)

    def test_reference_modifiee_sans_changer_le_skill(self):
        skill = self.d / ".claude/skills/tycoon-demo/SKILL.md"
        skill.parent.mkdir(parents=True)
        guide = self.d / "IDLE_GAME_FACTORY/aide aux tests.md"
        guide.parent.mkdir()
        guide.write_text("A", encoding="utf-8")
        voisin = guide.with_name("autre.md")
        voisin.write_text("A", encoding="utf-8")
        skill.write_text("[guide](<../../../IDLE_GAME_FACTORY/aide aux tests.md#cas>) "
                         "[aussi](../../../IDLE_GAME_FACTORY/aide%20aux%20tests.md) "
                         "[ailleurs](https://exemple.invalid/a.md) [hors](../../../../hors.md)",
                         encoding="utf-8")
        with patch.object(skills, "LUS", self.d / "base.json"), patch.object(
                skills, "LECTURES", self.d / "local.json"), patch.object(
                skills, "USINE", guide.parent), patch.object(skills, "trouver", return_value={"demo": skill}):
            skills.marquer(["demo"])
            voisin.write_text("B", encoding="utf-8")
            self.assertEqual(skills.etat(), [])
            date = guide.stat().st_mtime_ns
            guide.write_text("B", encoding="utf-8")
            os.utime(guide, ns=(date, date))
            self.assertEqual(skills.etat(), [("demo", "modifié", skill)])
            self.assertEqual(skills.references(skill), [guide.resolve()])
            self.assertIn("IDLE_GAME_FACTORY/aide aux tests.md", skills.annonce())
            self.assertNotIn("autre.md", skills.annonce())
            skills.marquer(["demo"])
            self.assertEqual(skills.etat(), [])
            guide.unlink()
            self.assertEqual(skills.etat(), [("demo", "modifié", skill)])

    def test_lectures_privees(self):
        base, local, skill = (self.d / nom for nom in ("kit.json", "local.json", "SKILL.md"))
        skill.write_text("test", encoding="utf-8")
        ecrire(base, {"autre": {}})
        avant = base.read_bytes()
        with patch.object(skills, "LUS", base), patch.object(skills, "LECTURES", local), \
                patch.object(skills, "trouver", return_value={"maison": skill}):
            self.assertTrue(skills.etat())
            skills.marquer(["maison"])
            self.assertEqual(skills.etat(), [])
            self.assertEqual(base.read_bytes(), avant)
            skill.write_text("v2", encoding="utf-8")
            self.assertEqual(skills.etat()[0][1], "modifié")


if __name__ == "__main__":
    unittest.main()
