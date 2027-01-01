"""Contrat du parc témoin, avec les mêmes cartes et les mêmes prix que le lecteur."""
import argparse
from contextlib import nullcontext
from copy import deepcopy
import os
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import Mock, patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import carte, premiere_minute as lecteur
from usine.commun import USINE, Refus, ecrire, lire


class Apercu(unittest.TestCase):
    def setUp(self):
        temporaire = tempfile.TemporaryDirectory()
        self.addCleanup(temporaire.cleanup)
        self.jeu = Path(temporaire.name) / "Parc témoin"
        self.f = self.jeu / "Fabrique"
        ecrire(self.f / "demande.json", {"demande": "Une journée en famille."})

    def installer(self, exemple="fete-foraine"):
        concept = lire(USINE / f"exemples/{exemple}.json")
        plan = carte.generer(concept, essais=40)
        ecrire(self.f / "concept.json", concept)
        ecrire(self.f / "carte.json", plan)
        return concept, plan

    def test_trois_parcs_sans_modele_ni_ecriture_dans_le_jeu(self):
        for exemple in ("ferme", "parc-aquatique", "fete-foraine"):
            with self.subTest(exemple=exemple):
                concept, plan = self.installer(exemple)
                ecrire(self.f / "Site.json", {"ancien": True})
                avant = {p.name: p.read_bytes() for p in self.f.iterdir()}
                apercu = lecteur.apercu_parc(self.jeu)
                self.assertEqual(avant, {p.name: p.read_bytes() for p in self.f.iterdir()})
                self.assertEqual(lecteur.depuis_demande(self.jeu), "parc")
                self.assertTrue(apercu["provisional"])
                self.assertEqual(apercu["gateUpgrade"], "vitesse")
                site = apercu["site"]
                self.assertEqual(site["id"], concept["id"])
                self.assertEqual(site["nodes"], plan["noeuds"])
                self.assertEqual(site["edges"], plan["aretes"])
                self.assertEqual(site["startingCoins"], 100)
                self.assertEqual(site["goals"], [])
                entree = next(i for i in site["facilities"] if i["role"] == "entrance")
                activite = next(i for i in site["facilities"] if i["role"] == "activity" and i["openLevel"])
                self.assertEqual(apercu["activity"], activite["id"])
                self.assertEqual(activite["queue"], plan["terrains"][activite["id"]]["queue"])
                self.assertGreater(entree["speedCosts"][0], 0)
                self.assertEqual(entree["speedCosts"][0], activite["levels"][activite["openLevel"]]["cost"])
                self.assertEqual(entree["speedCosts"][0], 100 + 2 * entree["fare"])

    def test_elevation_et_tarif_derives_du_concept(self):
        concept, _ = self.installer()
        avant = lecteur.apercu_parc(self.jeu)
        activite = next(i for i in concept["installations"] if i["id"] == avant["activity"])
        activite["mouvement"] = "elevation"
        entree = next(i for i in concept["installations"] if i["role"] == "entrance")
        entree["prix"] += 1
        ecrire(self.f / "concept.json", concept)
        apres = lecteur.apercu_parc(self.jeu)
        self.assertNotEqual(apres["source"], avant["source"])
        self.assertEqual(apres["movement"], "elevation")
        self.assertNotEqual(avant["movement"], apres["movement"])
        guichet = next(i for i in apres["site"]["facilities"] if i["role"] == "entrance")
        self.assertEqual(guichet["speedCosts"][0], 100 + 2 * entree["prix"])

    def test_plan_absent_ou_perime(self):
        with self.assertRaisesRegex(ValueError, "dossier"):
            lecteur.apercu_parc(None)
        with self.assertRaisesRegex(ValueError, "carte.json"):
            lecteur.apercu_parc(self.jeu)
        _, plan = self.installer()
        plan["terrains"].pop(next(iter(plan["terrains"])))
        ecrire(self.f / "carte.json", plan)
        with self.assertRaisesRegex(ValueError, "correspondent"):
            lecteur.apercu_parc(self.jeu)

    def test_lecteur_independant_des_transports(self):
        parseur = argparse.ArgumentParser()
        lecteur.ajouter_arguments(parseur)
        options = parseur.parse_args(["--mecanique", "parc", str(self.jeu)])
        self.assertEqual(options.mecanique, "parc")
        fichier = self.jeu / "preuve/parc.json"
        with self.assertRaisesRegex(ValueError, "manquant"):
            lecteur.jouer(lecteur.EXE, "parc")
        args = lecteur.jouer(lecteur.EXE, "parc", "-mechanic-proof", self.jeu, parc=fichier)
        self.assertEqual(args[args.index("-park-preview") + 1], str(fichier.resolve()))
        self.assertEqual(tuple(lecteur.ANCRES), ("marina", "ferroviaire", "aeroport"))
        for mode in lecteur.ANCRES:
            self.assertNotIn("-park-preview", lecteur.jouer(lecteur.EXE, mode))

    def test_choix_explicite_d_une_autre_activite_ouverte(self):
        concept, _ = self.installer()
        autre = next(i for i in concept["installations"] if i["id"] == "jeux")
        autre["ouvert"] = 1
        concept["premier_choix"] = {"capacite": autre["id"], "billets": 3}
        ecrire(self.f / "concept.json", concept)
        p = lecteur.apercu_parc(self.jeu)
        self.assertEqual(p["activity"], autre["id"])
        lieux = {i["id"]: i for i in p["site"]["facilities"]}
        prix = 100 + 3 * lieux["accueil"]["fare"]
        self.assertEqual(lieux["accueil"]["speedCosts"][0], prix)
        self.assertEqual(lieux["jeux"]["levels"][1]["cost"], prix)
        self.assertEqual(lieux["carrousel"]["levels"][1]["cost"], 0)

    def test_billetterie_deja_agrandie_et_arrivees_du_concept(self):
        concept, _ = self.installer()
        entree = next(i for i in concept["installations"] if i["role"] == "entrance")
        entree["ouvert"] = 2
        concept["premier_choix"] = {"capacite": "carrousel", "guichet": "places", "billets": 3}
        concept["arrivees"] = {"intervalle": [6, 21]}
        ecrire(self.f / "concept.json", concept)
        p = lecteur.apercu_parc(self.jeu)
        self.assertEqual(p["gateUpgrade"], "places")
        self.assertNotIn("warmSeconds", p["site"])
        self.assertEqual((p["site"]["arrival"]["gapMin"], p["site"]["arrival"]["gapMax"]), (6, 21))
        lieux = {i["id"]: i for i in p["site"]["facilities"]}
        self.assertEqual(lieux["accueil"]["speedCosts"][0], 0)
        self.assertEqual(lieux["accueil"]["levels"][1]["cost"], 0)
        self.assertEqual(lieux["accueil"]["levels"][2]["cost"], 115)
        self.assertEqual(lieux["carrousel"]["levels"][1]["cost"], 115)

    def preuve(self, double=False):
        """Mesures synthétiques pour le contrat de lecture, sans exécuter Unity."""
        concept, _ = self.installer()
        if double:
            concept["premier_choix"] = {"capacite": "carrousel", "guichet": "places"}
            ecrire(self.f / "concept.json", concept)
        p = lecteur.apercu_parc(self.jeu)
        vues = USINE / ".agents/skills/idle-game-factory/references/captures"
        for nom, image in zip(lecteur.CAPTURES, ("espace/accueil.png", "espace/panorama.png", "snowlift-130/accueil.png")):
            (self.jeu / nom).write_bytes((vues / image).read_bytes())
        base = dict(tick=1800, completed=2, waiting=2, firstCompletionTick=820, purchaseTick=0,
                    waitingTicks=2200, coins=126, purchased=False, gross=26, debit=0, firstGainTick=20,
                    cycleStartTick=100, cycleEndTick=820, gateServiceTicks=150, gateSales=4,
                    gateSlots=1, beforePurchase=108, afterPurchase=108, upgradeTick=0, firstUpgradeSaleTick=0,
                    gateRevenue=16, activityRevenue=10, otherRevenue=0,
                    slots=6, peakRiders=2, gateRate=8.5)
        achat = dict(base, purchased=True, purchaseTick=200, debit=108, afterPurchase=0, coins=18)
        r = dict(schema=1, mechanic="parc", source=p["source"], activity=p["activity"], gateUpgrade=p["gateUpgrade"], provisional=True,
                 passed=True, errors=[], captures=list(lecteur.CAPTURES), ticksPerSecond=30,
                 warmTicks=0, decisionTick=200, movementTick=460, baseline=base,
                 checks=[dict(id=k, passed=True, evidence="Essai synthétique") for k in ("cycle-et-vente", "deux-achats")],
                 capacity=dict(achat, slots=8, completed=3, activityRevenue=16, gross=32, coins=24, waitingTicks=1900,
                               upgradeTick=860, firstUpgradeSaleTick=1600),
                 cadence=dict(achat, gateServiceTicks=140, gateRate=9, upgradeTick=200, firstUpgradeSaleTick=390))
        if double:
            r["cadence"] = dict(achat, gateSlots=2, gateSales=5, gateRate=16, gateRevenue=23, gross=33, coins=25,
                                upgradeTick=350, firstUpgradeSaleTick=560)
        return p, r

    def test_nouveau_guichet_debits_et_ventes_apres_travaux(self):
        p, valide = self.preuve(double=True)
        self.assertEqual(lecteur.verifier_rapport("parc", self.jeu, valide, p), valide)
        for branche, modif in (
            ("cadence", dict(gateSlots=1)), ("capacity", dict(gateSlots=2)),
            ("cadence", dict(upgradeTick=334)), ("capacity", dict(firstUpgradeSaleTick=861)),
            ("cadence", dict(firstUpgradeSaleTick=0)), ("cadence", dict(gateServiceTicks=140)),
            ("capacity", dict(beforePurchase=9, afterPurchase=1)), ("cadence", dict(afterPurchase=1)),
            ("cadence", dict(gateRevenue=24)), ("baseline", dict(upgradeTick=230)),
            ("cadence", dict(gateSales=4, completed=3, gateRevenue=18, activityRevenue=15)),
        ):
            with self.subTest(branche=branche, modif=modif), self.assertRaises(Refus):
                rapport = deepcopy(valide)
                rapport[branche].update(modif)
                lecteur.verifier_rapport("parc", self.jeu, rapport, p)
        with self.assertRaisesRegex(Refus, "choix du guichet"):
            lecteur.verifier_rapport("parc", self.jeu, dict(valide, gateUpgrade="vitesse"), p)

    def test_champs_absents_et_contradictions_des_mesures(self):
        p, valide = self.preuve()
        self.assertEqual(lecteur.verifier_rapport("parc", self.jeu, valide, p), valide)
        with self.assertRaisesRegex(Refus, "assemblage"):
            lecteur.verifier_rapport("parc", self.jeu, valide, dict(p, pitch=p["pitch"] + 1))
        for cas, modif in (
            ("source étrangère", {"source": "autre"}), ("captures non déclarées", {"captures": []}),
            ("mesures absentes", {k: {"tick": 1800} for k in lecteur.BRANCHES}),
            ("trois résultats identiques", {k: valide["baseline"] for k in lecteur.BRANCHES}),
            ("identifiants manquants", {"checks": [{"passed": True, "evidence": "test"}] * 2}),
            ("identifiants identiques", {"checks": [valide["checks"][0]] * 2}),
            ("résultats nuls", {"checks": None, "cadence": None}), ("horloge", {"ticksPerSecond": 60}),
            ("simulation sans mouvement", {"movementTick": 0}), ("achat avant gain", {"decisionTick": 1}),
        ):
            with self.subTest(cas=cas), self.assertRaises(Refus):
                lecteur.verifier_rapport("parc", self.jeu, dict(valide, **modif), p)
        for branche, modif in (
            ("baseline", dict(tick=1799)), ("capacity", dict(debit=0, coins=23)),
            ("cadence", dict(coins=11)), ("baseline", dict(coins=0, gross=0)),
            ("baseline", dict(coins=19, gross=19)),
            ("capacity", dict(debit=7, coins=16)), ("cadence", dict(purchaseTick=201)),
            ("baseline", dict(cycleEndTick=-1)), ("capacity", dict(cycleEndTick=100)),
            ("cadence", dict(cycleStartTick=101)), ("baseline", dict(firstGainTick=True)),
            ("capacity", dict(slots=6)), ("baseline", dict(peakRiders=7)),
            ("cadence", dict(gateServiceTicks=150)), ("capacity", dict(gateRate=9)),
        ):
            with self.subTest(branche=branche, modif=modif), self.assertRaises(Refus):
                rapport = deepcopy(valide)
                rapport[branche].update(modif)
                lecteur.verifier_rapport("parc", self.jeu, rapport, p)

    def preuve_transport(self, mode):
        """Mesures synthétiques du lecteur transport, sans les champs propres au parc."""
        vues = USINE / ".agents/skills/idle-game-factory/references/captures"
        captures = ["accueil.png", "office.png", "en-service.png", "cafe.png", "apres-achat.png"]
        images = ("espace/accueil.png", "snowlift-130/fiche.png", "espace/panorama.png",
                  "snowlift-130/billetterie.png", "snowlift-130/confirmation.png")
        for nom, image in zip(captures, images):
            (self.jeu / nom).write_bytes((vues / image).read_bytes())
        base = dict(tick=1800, completed=2, waiting=2, waitingTicks=2200, firstCompletionTick=400,
                    purchaseTick=0, purchased=False, transportRevenue=20, cafeSales=4, cafeRevenue=4, coins=48)
        achat = dict(base, purchased=True, purchaseTick=base["firstCompletionTick"])
        return dict(schema=1, mechanic=mode, passed=True, errors=[], captures=captures, rightPerRise=.283,
                    openingTick=124, openingMoving=1, openingWaiting=2, openingCoins=24, movementTick=0,
                    checks=[dict(id=k, passed=True, evidence="Essai synthétique") for k in lecteur.CONTROLES[mode]],
                    baseline=base, capacity=dict(achat, completed=3, transportRevenue=30, coins=34),
                    cadence=dict(achat, waitingTicks=2100, coins=28), cafe=dict(achat, cafeRevenue=7, coins=39))

    def test_identifiants_des_transports_et_effet_de_chaque_achat(self):
        for mode in lecteur.ANCRES:
            with self.subTest(mode=mode):
                r = self.preuve_transport(mode)
                self.assertEqual(lecteur.verifier_rapport(mode, self.jeu, r), r)
                r["cadence"]["waitingTicks"] = r["baseline"]["waitingTicks"]
                with self.assertRaisesRegex(Refus, "ne change"):
                    lecteur.verifier_rapport(mode, self.jeu, r)

    def test_ouverture_transport_et_cafe_independant(self):
        r = self.preuve_transport("marina")
        for champ, valeur in (
            ("openingTick", 0), ("openingMoving", True), ("openingWaiting", 0), ("openingCoins", 23),
            ("movementTick", -1), ("rightPerRise", "0.283"), ("rightPerRise", -.283),
            ("captures", list(lecteur.CAPTURES)), ("cafe", None), ("baseline", []),
        ):
            with self.subTest(champ=champ, valeur=valeur), self.assertRaises(Refus):
                lecteur.verifier_rapport("marina", self.jeu, {**r, champ: valeur})
        for branche, modif in (
            ("baseline", dict(transportRevenue=0, coins=28)), ("capacity", dict(coins=35)),
            ("cadence", dict(cafeSales=True)), ("cafe", dict(purchaseTick=401)),
            ("cafe", dict(cafeRevenue=4, coins=36)), ("cafe", dict(cafeSales=5)),
            ("cafe", dict(transportRevenue=21, coins=40)), ("cafe", dict(coins=51)),
        ):
            with self.subTest(branche=branche, modif=modif), self.assertRaises(Refus):
                lecteur.verifier_rapport("marina", self.jeu, {**r, branche: dict(r[branche], **modif)})
        (self.jeu / "cafe.png").write_bytes((self.jeu / "office.png").read_bytes())
        with self.assertRaisesRegex(Refus, "Capture portrait"):
            lecteur.verifier_rapport("marina", self.jeu, r)

    def test_captures_dupliquees_ou_tronquees(self):
        p, rapport = self.preuve()
        image = (self.jeu / lecteur.CAPTURES[0]).read_bytes()
        for contenu in (image, image[:24], b"faux PNG" * 50):
            with self.subTest(taille=len(contenu)), self.assertRaisesRegex(Refus, "Capture portrait"):
                (self.jeu / lecteur.CAPTURES[1]).write_bytes(contenu)
                lecteur.verifier_rapport("parc", self.jeu, rapport, p)

    def test_assemblage_modifie_a_entrees_inchangees(self):
        self.installer()
        original = lecteur.apercu_parc(self.jeu)
        with patch.object(lecteur, "CAMERA", (38, -12)):
            nouveau = lecteur.apercu_parc(self.jeu)
        self.assertEqual(original["inputs"], nouveau["inputs"])
        self.assertNotEqual(original["source"], nouveau["source"])
        fichier = self.jeu / "parc.json"
        ecrire(fichier, dict(original, pitch=38))
        with patch.object(lecteur.unity, "_tour_de_revue", return_value=nullcontext()), \
                patch.object(lecteur.subprocess, "run") as joueur:
            with self.assertRaisesRegex(Refus, "assemblage"):
                lecteur.verifier_lecteur(self.jeu / lecteur.EXE, "parc", self.jeu / "rejeu1", fichier)
            joueur.assert_not_called()
            ecrire(fichier, original)
            joueur.side_effect = lambda *a, **k: ecrire(fichier, nouveau) or Mock(returncode=0)
            with self.assertRaisesRegex(Refus, "pendant le rejeu"):
                lecteur.verifier_lecteur(self.jeu / lecteur.EXE, "parc", self.jeu / "rejeu2", fichier)

    @staticmethod
    def simuler_unity(args, **options):
        sortie = Path(args[args.index("-mechanic-output") + 1])
        for nom in (lecteur.EXE, "UnityPlayer.dll", "PremiereMinute_Data/level0",
                    "PremiereMinute_Data/Managed/MobileTycoon.Park.dll"):
            (sortie / nom).parent.mkdir(parents=True, exist_ok=True)
            (sortie / nom).write_bytes(b"version A")
        Path(args[args.index("-logFile") + 1]).write_text("PREMIERE MINUTE PRETE", encoding="utf-8")
        return Mock(returncode=0)

    def test_cache_compilation_reprise_apres_remplacement_a_taille_egale(self):
        with patch.object(lecteur, "CACHE", self.jeu / "cache"), patch.object(lecteur, "dire"), \
                patch.object(lecteur, "empreinte_lecteur", return_value="essai"), \
                patch.object(lecteur.unity, "editeur", return_value="Unity.exe"), \
                patch.object(lecteur.unity, "preparer"), \
                patch.object(lecteur.subprocess, "run", side_effect=self.simuler_unity) as compilation:
            exe, cle = lecteur.compiler(lecteur.REPERES)
            self.assertEqual(lecteur.compiler(lecteur.REPERES), (exe, cle))
            self.assertEqual(compilation.call_count, 1)
            marqueur = exe.parent / "lecteur.json"
            for cible in ("lecteur.json", "UnityPlayer.dll", "PremiereMinute_Data/Managed/MobileTycoon.Park.dll", lecteur.EXE):
                with self.subTest(cible=cible):
                    avant = compilation.call_count
                    if cible == "lecteur.json":
                        ecrire(marqueur, dict(lire(marqueur), empreinte="autre"))
                    else:
                        (exe.parent / cible).write_bytes(b"version B")
                    self.assertFalse(lecteur.cache_valide(exe.parent, cle))
                    self.assertEqual(lecteur.compiler(lecteur.REPERES), (exe, cle))
                    self.assertTrue(lecteur.cache_valide(exe.parent, cle))
                    self.assertEqual(compilation.call_count, avant + 1)

    def installer_paquet_fige(self, ancien=False):
        ecrire(self.f / "etat.json", {"etapes": {}, "paquet_fige": True})
        local = self.jeu / lecteur.unity.PAQUET
        ecrire(local / "package.json", {"name": "com.flo.mobile-tycoon", "version": "0.1.0"})
        for nom in ("Core/ParkSession.cs", "Editor/ParkMechanicsAuthoring.cs", "Park/Mechanics/TransportPreview.cs"):
            (local / nom).parent.mkdir(parents=True, exist_ok=True)
            (local / nom).write_bytes(b"// v1")
        if not ancien:
            (local / "Park/Mechanics/ParkPreview.cs").write_bytes(b"// temoin")
        return local

    def test_cle_du_lecteur_et_instantane_suivent_le_core_fige(self):
        self.installer()
        local = self.installer_paquet_fige()
        cle_socle = lecteur.empreinte_lecteur(lecteur.REPERES)
        cle = lecteur.empreinte_lecteur(lecteur.REPERES, self.jeu)
        original = lecteur.apercu_parc(self.jeu)
        self.assertNotEqual(cle, cle_socle)
        core = local / "Core/ParkSession.cs"
        tampon = core.stat().st_mtime_ns
        core.write_bytes(b"// v2")
        os.utime(core, ns=(tampon, tampon))
        apres = lecteur.apercu_parc(self.jeu)
        self.assertEqual(original["inputs"], apres["inputs"])
        self.assertNotEqual(original["source"], apres["source"])
        self.assertNotEqual(original["core"], apres["core"])
        self.assertNotEqual(cle, lecteur.empreinte_lecteur(lecteur.REPERES, self.jeu))
        ecrire(self.f / "etat.json", {"etapes": {}, "paquet_fige": False})
        self.assertEqual(cle_socle, lecteur.empreinte_lecteur(lecteur.REPERES, self.jeu))

    def test_ancienne_copie_figee_ou_copie_perdue_refusee_avant_compilation(self):
        ecrire(self.f / "etat.json", {"etapes": {}, "paquet_fige": True})
        # Tant qu'aucune première copie n'existe, suivre exactement le choix du banc.
        self.assertEqual(lecteur.paquet_lecteur(self.jeu), lecteur.unity.paquet_jeu(self.jeu, True))
        ecrire(self.f / "paquet.json", {"empreinte": "ancienne"})
        with patch.object(lecteur.unity, "editeur") as editeur:
            with self.assertRaisesRegex(Refus, "Paquet figé"):
                lecteur.compiler(lecteur.REPERES, self.jeu)
            self.installer_paquet_fige(ancien=True)
            with self.assertRaisesRegex(Refus, "Park/Mechanics/ParkPreview.cs"):
                lecteur.compiler(lecteur.REPERES, self.jeu)
            editeur.assert_not_called()

    def test_copie_figee_isolee_reutilisable_sans_modifier_le_jeu_ni_le_projet_standard(self):
        local = self.installer_paquet_fige()
        ecrire(self.jeu / "Assets/Jeu/Donnees/Site.json", {"ne_pas_importer": True})
        cache = self.jeu.parent / "cache"
        standard = cache / lecteur.COPIE / "mecaniques/Projet"
        ecrire(standard / "Fabrique/paquet.json", {"empreinte": "socle"})
        avant = lecteur.empreinte(self.jeu, standard)
        projets = []

        def simuler(args, **options):
            projet = Path(args[args.index("-projectPath") + 1])
            projets.append(projet)
            self.assertNotEqual(projet, standard)
            self.assertFalse((projet / "Assets/Jeu/Donnees/Site.json").exists())
            self.assertEqual(lecteur.empreinte(projet / lecteur.unity.PAQUET), lecteur.empreinte(local))
            return self.simuler_unity(args, **options)

        with patch.object(lecteur, "CACHE", cache), patch.object(lecteur, "dire"), \
                patch.object(lecteur.unity, "editeur", return_value="Unity.exe"), \
                patch.object(lecteur.unity, "preparer", wraps=lecteur.unity.preparer) as preparer, \
                patch.object(lecteur.subprocess, "run", side_effect=simuler):
            premier = lecteur.compiler(lecteur.REPERES, self.jeu)
            self.assertEqual(lecteur.compiler(lecteur.REPERES, self.jeu), premier)
            self.assertEqual(len(projets), 1)
            self.assertEqual(avant, lecteur.empreinte(self.jeu, standard))
            (local / "Core/ParkSession.cs").write_bytes(b"// v2")
            self.assertNotEqual(lecteur.compiler(lecteur.REPERES, self.jeu), premier)
            self.assertEqual(len(set(projets)), 2)
            self.assertTrue(all(not p.exists() for p in projets))
            self.assertTrue(all(appel.kwargs == {"mettre_a_jour": False} for appel in preparer.call_args_list))

    @unittest.skipUnless(os.name == "nt", "commande du lecteur Windows")
    def test_rejeu_et_ouverture_partagent_le_meme_instantane(self):
        self.installer()
        sortie = self.jeu.parent / "Preuves"
        parseur = argparse.ArgumentParser()
        lecteur.ajouter_arguments(parseur)
        options = parseur.parse_args([str(self.jeu), "--sortie", str(sortie), "--ouvrir"])
        exe = self.jeu.parent / lecteur.EXE
        with patch.object(lecteur, "compiler", return_value=(exe, lecteur.empreinte_lecteur(lecteur.REPERES))) as compiler, \
                patch.object(lecteur, "verifier_lecteur", return_value={"checks": []}) as verifier, \
                patch.object(lecteur.subprocess, "Popen") as ouvrir, patch.object(lecteur, "dire"):
            lecteur.commande(options)
        fichier = sortie / "parc.json"
        compiler.assert_called_once_with(lecteur.REPERES.resolve(), self.jeu.resolve())
        verifier.assert_called_once_with(exe, "parc", sortie / "parc", fichier)
        ouvrir.assert_called_once_with(lecteur.jouer(exe, "parc", parc=fichier), cwd=exe.parent)
        mode = lire(sortie / "rejeu.json")["mecaniques"]["parc"]
        self.assertEqual(mode["source"], lire(fichier)["source"])
        self.assertEqual(mode["core"], lire(fichier)["core"])
        self.assertEqual(mode["contenu"], lecteur.scelles.contenu(fichier))

    @unittest.skipUnless(os.name == "nt", "commande du lecteur Windows")
    def test_transports_sur_socle_meme_si_jeu_fige_trop_ancien(self):
        self.installer_paquet_fige(ancien=True)
        parseur = argparse.ArgumentParser()
        lecteur.ajouter_arguments(parseur)
        options = parseur.parse_args([str(self.jeu), "--tout", "--sortie", str(self.jeu.parent / "Preuves")])
        with patch.object(lecteur, "compiler", return_value=(self.jeu.parent / lecteur.EXE, "essai")) as compiler, \
                patch.object(lecteur, "verifier_lecteur") as verifier, patch.object(lecteur, "dire"):
            lecteur.commande(options)
        compiler.assert_called_once_with(lecteur.REPERES.resolve())
        self.assertEqual([appel.args[1] for appel in verifier.call_args_list], list(lecteur.ANCRES))


if __name__ == "__main__":
    unittest.main()
