import contextlib
from datetime import datetime, timezone
import importlib.util
import io
import json
from pathlib import Path
import unittest
from unittest.mock import call, patch


ROOT = Path(__file__).resolve().parents[3]
SPEC = importlib.util.spec_from_file_location(
    "verifier_android", ROOT / "Integrations/Snowlift/Notifications/verifier_android.py"
)
REJEU = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REJEU)

CARTE = b'<hierarchy><node text="On ouvre la piste noire ?" bounds="[12,40][112,80]"/></hierarchy>'
BADGING = (
    "package: name='fr.snowlift.valley.rappels' versionCode='1'\n"
    "native-code: 'x86_64'\napplication-debuggable\n"
    "launchable-activity: name='com.unity3d.player.UnityPlayerActivity'\n"
)
CRENEAU = datetime(2026, 12, 30, 18, 30, tzinfo=timezone.utc)
ALARME = (
    f"    RTC_WAKEUP #0: Alarm{{1b2c type 0 origWhen {int(CRENEAU.timestamp()) * 1000} whenElapsed 124453 rappel}}\n"
    f"      tag=*walarm*:{REJEU.PACKAGE}/com.flo.tycoon.notifications.ReminderReceiver\n"
)
TRACE_OUVERTURE = "I Unity : SNOWLIFT RAPPEL piste-noire fiche=office-3 niveau=0 solde=3005800 dépensé=0"


class AppareilSimule:
    def __init__(self, *, respawn=False, demarre=True):
        self.etapes = []
        self.pid = "104"
        self.respawn = respawn
        self.demarre = demarre
        self.journal_vide = False
        self.traces = {104: TRACE_OUVERTURE}

    def shell(self, *args, **options):
        self.etapes.append(args)
        if args == ("dumpsys", "alarm"):
            return ALARME
        if args[:2] == ("uiautomator", "dump"):
            return f"UI hierchary dumped to: {args[2]}"
        if args[:2] == ("am", "kill"):
            self.pid = None
        if args[0] == "pidof":
            return self.pid or ""
        if args[:2] == ("input", "tap"):
            assert self.journal_vide and not self.pid, "Le toucher doit partir à froid sans ancienne trace."
            if self.demarre:
                self.pid = "207"
                self.traces[207] = TRACE_OUVERTURE
        return ""

    def lancer(self, *args, **options):
        self.etapes.append(args)
        if args == ("logcat", "-c"):
            self.traces.clear()
            self.journal_vide = True
            return b""
        return CARTE

    def horloge(self, instant):
        self.etapes.append(("horloge", instant.strftime("%H:%M:%S")))

    def capture(self, fichier):
        self.etapes.append(("capture", fichier.name))
        if self.respawn and fichier.name == "notification.png":
            self.pid = "103"

    def journal(self, pid):
        self.etapes.append(("journal", pid))
        return self.traces.get(pid, "")


class ParcoursNotificationTest(unittest.TestCase):
    def arguments(self):
        ancre = datetime(2026, 12, 30, 18, 28, 30, tzinfo=timezone.utc)
        return REJEU.argparse.Namespace(
            sdk=Path("sdk"), avd="AOSP-Test", apk=Path("jeu.apk"), aapt=None, profil=Path("normale.sav"),
            ancre=int(ancre.timestamp()), sortie=Path("preuves"),
        )

    def test_plan_ne_lance_rien(self):
        args = self.arguments()
        flux = io.StringIO()
        with patch.object(REJEU, "executer") as executer, contextlib.redirect_stdout(flux):
            code = REJEU.main([
                "--sdk", str(args.sdk), "--avd", args.avd, "--apk", str(args.apk),
                "--profil", str(args.profil), "--ancre", str(args.ancre), "--sortie", str(args.sortie), "--plan",
            ])
        self.assertEqual(code, 0)
        executer.assert_not_called()
        plan = json.loads(flux.getvalue())
        self.assertEqual(plan["demarrage_utc"], "2026-12-30T18:27:30+00:00")
        self.assertEqual(plan["creneau_utc"], "2026-12-30T18:30:00+00:00")

    def test_identite_de_l_apk_avant_installation(self):
        self.assertEqual(REJEU.verifier_apk(BADGING), f"{REJEU.PACKAGE}/com.unity3d.player.UnityPlayerActivity")
        for mauvais_apk in (
            BADGING.replace(REJEU.PACKAGE, "com.exemple.autre"),
            BADGING.replace("x86_64", "arm64-v8a"),
            BADGING.replace("application-debuggable", ""),
        ):
            with self.subTest(apk=mauvais_apk), self.assertRaises(REJEU.ErreurRejeu):
                REJEU.verifier_apk(mauvais_apk)

    def test_notification_identifiee_par_titre_et_rectangle(self):
        self.assertEqual(REJEU.coordonnees_notification(CARTE), (62, 60))
        self.assertIsNone(REJEU.coordonnees_notification(CARTE.replace(b"[112,80]", b"[12,40]")))
        self.assertIsNone(REJEU.coordonnees_notification(CARTE.replace(b"piste noire", b"piste rouge")))

    def test_alarme_active_correspond_au_receveur_et_au_creneau(self):
        self.assertTrue(REJEU.alarme_programmee(ALARME, CRENEAU))
        self.assertFalse(REJEU.alarme_programmee(ALARME, CRENEAU + REJEU.timedelta(minutes=1)))
        self.assertFalse(REJEU.alarme_programmee(ALARME.splitlines()[1], CRENEAU))
        self.assertFalse(REJEU.alarme_programmee(ALARME.replace("ReminderReceiver", "AutreReceiver"), CRENEAU))

    def test_sdk_enfant_et_avd_du_poste(self):
        with patch.dict(REJEU.os.environ, {"ANDROID_AVD_HOME": "avd-standard"}, clear=True):
            sdk = Path("sdk-fictif")
            with patch.object(Path, "is_file", return_value=True):
                env = REJEU.environnement_emulateur(sdk, "AOSP-Test", 49173)
            self.assertEqual(env["ANDROID_HOME"], str(sdk.resolve()))
            self.assertEqual(env["ANDROID_SDK_ROOT"], str(sdk.resolve()))
            self.assertEqual(env["ANDROID_AVD_HOME"], str((sdk / "avd").resolve()))
            self.assertEqual(env["ANDROID_ADB_SERVER_PORT"], "49173")
            with patch.object(Path, "is_file", return_value=False):
                self.assertEqual(REJEU.environnement_emulateur(sdk, "AOSP-Test", 49173)["ANDROID_AVD_HOME"],
                                 "avd-standard")
            self.assertEqual(REJEU.os.environ["ANDROID_AVD_HOME"], "avd-standard")
            self.assertNotIn("ANDROID_ADB_SERVER_PORT", REJEU.os.environ)

    def test_serveur_adb_prive_meme_si_le_rejeu_echoue(self):
        adb = Path("adb-fictif")
        env_parent = {"ADBHOST": "externe", "ANDROID_ADB_SERVER_ADDRESS": "externe", "ADB_SERVER_SOCKET": "externe"}
        with (patch.dict(REJEU.os.environ, env_parent), patch.object(REJEU.socket, "socket") as ouverture,
              patch.object(REJEU, "commande") as commande):
            reservation = ouverture.return_value.__enter__.return_value
            reservation.getsockname.return_value = ("127.0.0.1", 49173)
            with self.assertRaisesRegex(ValueError, "Panne d’essai"):
                with REJEU.serveur_adb_prive(adb, 5554) as (client, port):
                    self.assertEqual(port, 49173)
                    REJEU.Appareil(client, 5554).lancer("emu", "avd", "name")
                    raise ValueError("Panne d’essai")
        reservation.bind.assert_called_once_with(("127.0.0.1", 0))
        env = commande.call_args_list[0].kwargs["env"]
        self.assertEqual(env["ADB_LOCAL_TRANSPORT_MAX_PORT"], "0")
        self.assertEqual(env["ADB_MDNS_AUTO_CONNECT"], "0")
        self.assertTrue(env_parent.keys().isdisjoint(env))
        client = (adb, "-H", "127.0.0.1", "-P", "49173")
        self.assertEqual(commande.call_args_list, [
            call(adb, "-P", "49173", "start-server", env=env),
            call(*client, "-s", "emulator-5554", "emu", "avd", "name"),
            call(*client, "kill-server", delai=10),
        ])

    def test_identite_de_l_avd_avant_toute_mutation(self):
        class AutreAppareil:
            def shell(self, *args, **options):
                if args == ("getprop", "sys.boot_completed"):
                    return "1"
                raise AssertionError(f"Commande inattendue sur cette instance : {args}")

            def lancer(self, *args):
                if args == ("emu", "avd", "name"):
                    return b"Autre-AVD\nOK\n"
                raise AssertionError(f"Commande inattendue sur cette instance : {args}")

        with self.assertRaisesRegex(REJEU.ErreurRejeu, "AVD d’essai"):
            REJEU.attendre_demarrage(
                AutreAppareil(), REJEU.argparse.Namespace(poll=lambda: None), "AOSP-Test"
            )

    def test_toucher_simule_demarrage_froid_et_absence_de_debit(self):
        appareil = AppareilSimule()
        args = self.arguments()
        plan = REJEU.creer_plan(args)
        with patch.object(REJEU.time, "sleep"):
            resultat = REJEU.rejouer(appareil, args, plan)
        self.assertEqual(resultat, {"pid": 207, "fiche": "office-3", "niveau": 0, "solde_centimes": 3005800,
                                    "depense_centimes": 0})
        etapes = appareil.etapes
        self.assertLess(etapes.index(("horloge", "18:29:55")), etapes.index(("am", "kill", REJEU.PACKAGE)))
        arbre = ("exec-out", "cat", "/data/local/tmp/snowlift-rappel.xml")
        arret = etapes.index(("am", "kill", REJEU.PACKAGE))
        self.assertIn(arbre, etapes[:arret])
        self.assertIn(arbre, etapes[arret:])
        journal_vide = etapes.index(("logcat", "-c"))
        self.assertLess(etapes.index(("capture", "notification.png")), journal_vide)
        self.assertEqual(etapes[journal_vide + 1:], [
            ("pidof", REJEU.PACKAGE), ("input", "tap", "62", "60"), ("pidof", REJEU.PACKAGE),
            ("journal", 207), ("journal", 207), ("capture", "piste-noire.png"),
        ])

    def test_pas_de_toucher_si_le_processus_redemarre_entretemps(self):
        appareil = AppareilSimule(respawn=True)
        args = self.arguments()
        with patch.object(REJEU.time, "sleep"), self.assertRaises(REJEU.ErreurRejeu):
            REJEU.rejouer(appareil, args, REJEU.creer_plan(args))
        self.assertNotIn(("input", "tap", "62", "60"), appareil.etapes)

    def test_trace_ancienne_insuffisante_si_le_toucher_ne_demarre_rien(self):
        appareil = AppareilSimule(demarre=False)
        args = self.arguments()
        heures = iter(range(0, 1000, 30))
        with patch.object(REJEU.time, "sleep"), patch.object(REJEU.time, "monotonic", side_effect=lambda: next(heures)):
            with self.assertRaisesRegex(REJEU.ErreurRejeu, "n’a pas démarré Snowlift"):
                REJEU.rejouer(appareil, args, REJEU.creer_plan(args))
        self.assertEqual(appareil.traces, {})
        self.assertIn(("input", "tap", "62", "60"), appareil.etapes)
        self.assertFalse(any(etape[0] == "journal" for etape in appareil.etapes))

    def test_trace_refuse_un_achat_et_un_solde_insuffisant(self):
        for solde, niveau, cout in ((2999999, 0, 0), (3005800, 1, 0), (3005800, 0, 3000000)):
            trace = f"SNOWLIFT RAPPEL piste-noire fiche=office-3 niveau={niveau} solde={solde} dépensé={cout}"
            with self.subTest(trace=trace), self.assertRaises(REJEU.ErreurRejeu):
                REJEU.fiche_ouverte(trace)

    def test_trace_favorable_refusee_si_le_processus_signale_une_erreur_connue(self):
        for erreur, motif in (
            ("E Unity : Can't add component because class 'MeshCollider' doesn't exist!", "MeshCollider"),
            ("E AndroidRuntime : FATAL EXCEPTION: UnityMain", "exception fatale"),
        ):
            with self.subTest(erreur=erreur), self.assertRaisesRegex(REJEU.ErreurRejeu, motif):
                REJEU.fiche_ouverte(f"{TRACE_OUVERTURE}\n{erreur}")


if __name__ == "__main__":
    unittest.main()
