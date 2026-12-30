#!/usr/bin/env python3
"""Rejoue le toucher du rappel de la Noire depuis un démarrage à froid."""

import argparse
from contextlib import contextmanager
from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import re
import socket
import subprocess
import sys
import time
import xml.etree.ElementTree as ET

PACKAGE = "fr.snowlift.valley.rappels"
TITRE = "On ouvre la piste noire ?"
PRIX_CENTIMES = 3_000_000
TRACE = re.compile(r"SNOWLIFT RAPPEL piste-noire fiche=office-3 niveau=(\d+) solde=(\d+) dépensé=(\d+)")


class ErreurRejeu(RuntimeError):
    pass


class TransportIndisponible(ErreurRejeu):
    pass


def commande(*arguments, delai=25, donnees=None, codes=(0,), env=None):
    try:
        resultat = subprocess.run(arguments, input=donnees, capture_output=True, timeout=delai, check=False, env=env)
    except (OSError, subprocess.TimeoutExpired) as erreur:
        raise ErreurRejeu(f"{Path(arguments[0]).name} indisponible ou délai dépassé") from erreur
    diagnostic = resultat.stderr.decode("utf-8", errors="replace").strip()
    if resultat.returncode and re.fullmatch(
        r"adb(?:\.exe)?: (?:error: failed to get feature set: )?device (?:'[^']+' not found|offline)", diagnostic
    ):
        raise TransportIndisponible(diagnostic)
    if resultat.returncode not in codes:
        detail = (resultat.stderr or resultat.stdout).decode("utf-8", errors="replace").strip()
        raise ErreurRejeu(f"{Path(arguments[0]).name} a échoué. {detail[-500:]}")
    return resultat.stdout


def attendre(controle, delai, message):
    fin = time.monotonic() + delai
    while True:
        resultat = controle()
        if resultat:
            return resultat
        restant = fin - time.monotonic()
        if restant <= 0:
            raise ErreurRejeu(message)
        time.sleep(min(2, restant))


def creer_plan(args):
    ancre = datetime.fromtimestamp(args.ancre, timezone.utc)
    # La carrière peut charger à l'heure de la sauvegarde, sans avancer le gain.
    demarrage = ancre - timedelta(seconds=60)
    creneau = demarrage.replace(hour=18, minute=30, second=0, microsecond=0)
    if creneau <= demarrage:
        creneau += timedelta(days=1)
    if (creneau - ancre).total_seconds() < 25:
        raise ErreurRejeu("Le témoin doit laisser au moins 25 secondes entre son ancre et le prochain créneau UTC.")
    return {
        "avd": args.avd,
        "sdk": str(args.sdk),
        "apk": str(args.apk),
        "aapt": str(args.aapt) if args.aapt else None,
        "profil": str(args.profil),
        "sortie": str(args.sortie),
        "mode": "à froid",
        "demarrage_utc": demarrage.isoformat(),
        "creneau_utc": creneau.isoformat(),
        "autorisation": "préactivée dans la copie d’essai",
    }


def outils(sdk, aapt_explicite):
    extension = ".exe" if sys.platform == "win32" else ""
    adb = sdk / "platform-tools" / ("adb" + extension)
    emulateur = sdk / "emulator" / ("emulator" + extension)
    aapt = ([aapt_explicite] if aapt_explicite else
            sorted((sdk / "build-tools").glob("*/aapt" + extension), reverse=True))
    if not adb.is_file() or not emulateur.is_file():
        raise ErreurRejeu("Le SDK doit contenir Platform-Tools et Android Emulator.")
    if not aapt or not aapt[0].is_file():
        raise ErreurRejeu("Indiquer --aapt si les Build-Tools sont dans un autre SDK.")
    return adb.resolve(), emulateur.resolve(), aapt[0].resolve()


def environnement_emulateur(sdk, avd, port_serveur):
    env = os.environ.copy()
    env["ANDROID_HOME"] = str(sdk.resolve())
    env["ANDROID_SDK_ROOT"] = env["ANDROID_HOME"]
    env["ANDROID_ADB_SERVER_PORT"] = str(port_serveur)
    dossier_avd = sdk / "avd"
    if (dossier_avd / f"{avd}.ini").is_file():
        env["ANDROID_AVD_HOME"] = str(dossier_avd.resolve())
    return env


def verifier_apk(badging):
    paquet = re.search(r"^package: name='([^']+)'", badging, re.MULTILINE)
    abis = re.search(r"^native-code:\s*(.*)$", badging, re.MULTILINE)
    activity = re.search(r"^launchable-activity: name='([^']+)'", badging, re.MULTILINE)
    if (not paquet or paquet[1] != PACKAGE or not abis or "'x86_64'" not in abis[1]
            or not activity or "application-debuggable" not in badging):
        raise ErreurRejeu(f"Choisir l’APK de développement x86_64 {PACKAGE} de la recette Snowlift.")
    return f"{PACKAGE}/{activity[1]}"


def port_libre():
    # -ports accepte des paires en dehors du balayage automatique d’un serveur ADB standard.
    for port in range(6000, 6032, 2):
        with socket.socket() as console, socket.socket() as transport:
            try:
                console.bind(("127.0.0.1", port))
                transport.bind(("127.0.0.1", port + 1))
            except OSError:
                continue
            return port
    raise ErreurRejeu("Aucune paire de ports libre pour une nouvelle instance Android Emulator.")


@contextmanager
def serveur_adb_prive(adb, port_console):
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        port = reservation.getsockname()[1]
    if port in (5037, port_console, port_console + 1):
        raise ErreurRejeu("Aucun port distinct n’a été attribué au serveur ADB d’essai.")
    client = (adb, "-H", "127.0.0.1", "-P", str(port))
    env = os.environ.copy()
    env["ADB_LOCAL_TRANSPORT_MAX_PORT"] = "0"
    env["ADB_MDNS_AUTO_CONNECT"] = "0"
    env.pop("ADBHOST", None)
    env.pop("ANDROID_ADB_SERVER_ADDRESS", None)
    env.pop("ADB_SERVER_SOCKET", None)
    # ADB traite -H comme une adresse distante lors du démarrage, même sur 127.0.0.1.
    commande(adb, "-P", str(port), "start-server", env=env)
    try:
        yield client, port
    finally:
        commande(*client, "kill-server", delai=10)


class Appareil:
    def __init__(self, client_adb, port, processus=None):
        self.client_adb = client_adb
        self.console = f"emulator-{port}"
        self.serie = f"127.0.0.1:{port + 1}"
        self.processus = processus

    def verifier_instance(self):
        if self.processus is not None and self.processus.poll() is not None:
            raise ErreurRejeu("Le processus de l’instance d’essai s’est arrêté. Consulter emulator.log.")

    def lancer(self, *arguments, delai_transport=20, **options):
        cible = self.console if arguments[0] == "emu" else self.serie
        client = (*self.client_adb, "-s", cible)

        def reponse():
            self.verifier_instance()
            try:
                # Une réponse vide peut être valide, par exemple si pidof ne trouve aucun processus.
                return (commande(*client, *arguments, **options),)
            except TransportIndisponible:
                # L’instance d’essai reprend le même port TCP après le redémarrage d’adbd.
                self.verifier_instance()
                commande(*self.client_adb, "connect", self.serie, delai=5, codes=(0, 1))
                return None

        try:
            return attendre(reponse, delai_transport, f"Le transport ADB {cible} n’est pas disponible.")[0]
        except ErreurRejeu as erreur:
            action = " ".join(arguments[:4])
            raise ErreurRejeu(f"Commande Android {action}. {erreur}") from erreur

    def shell(self, *arguments, **options):
        return self.lancer("shell", *arguments, **options).decode("utf-8", errors="replace").strip()

    def capture(self, fichier):
        png = self.lancer("exec-out", "screencap", "-p")
        if not png.startswith(b"\x89PNG\r\n\x1a\n"):
            raise ErreurRejeu("Capture Android illisible.")
        fichier.write_bytes(png)

    def horloge(self, instant):
        self.shell("date", "-u", instant.strftime("%m%d%H%M%Y.%S"))
        lu = self.shell("date", "-u", "+%s")
        decalage = self.shell("date", "+%z")
        if not lu.isdigit() or abs(int(lu) - instant.timestamp()) > 10 or decalage != "+0000":
            raise ErreurRejeu(f"L’heure UTC de l’instance d’essai n’a pas été réglée. Horloge {lu}, décalage {decalage}.")

    def journal(self, pid):
        return self.lancer("logcat", "-d", f"--pid={pid}", "-s", "Unity:I", "AndroidRuntime:E").decode(
            "utf-8", errors="replace"
        )


def attendre_demarrage(appareil, processus, avd):
    def demarre():
        if processus.poll() is not None:
            raise ErreurRejeu("Android Emulator s’est arrêté. Consulter emulator.log.")
        try:
            return appareil.shell("getprop", "sys.boot_completed", codes=(0, 1), delai_transport=2) == "1"
        except ErreurRejeu:
            return False

    attendre(demarre, 180, "Android Emulator n’a pas terminé son démarrage.")
    nom = appareil.lancer("emu", "avd", "name").decode("utf-8", errors="replace").splitlines()
    if not nom or nom[0].strip() != avd or appareil.shell("getprop", "ro.kernel.qemu") != "1":
        raise ErreurRejeu("L’instance Android démarrée ne correspond pas à l’AVD d’essai.")
    if appareil.shell("getprop", "ro.debuggable") != "1":
        raise ErreurRejeu("Choisir un AVD AOSP débogable pour régler son horloge virtuelle.")


def preparer_appareil(appareil, args, activite, plan):
    appareil.lancer("root")
    attendre(lambda: appareil.shell("id", "-u", codes=(0, 1)) == "0",
             30, "Le mode administrateur de l’AVD d’essai est indisponible.")
    appareil.shell("settings", "put", "global", "auto_time", "0")
    appareil.shell("settings", "put", "global", "auto_time_zone", "0")
    appareil.shell("svc", "power", "stayon", "true")
    appareil.shell("input", "keyevent", "KEYCODE_WAKEUP")
    appareil.shell("wm", "dismiss-keyguard")
    appareil.lancer("install", "-r", str(args.apk), delai=180)
    if "Success" not in appareil.shell("pm", "clear", PACKAGE):
        raise ErreurRejeu("Les données du package d’essai n’ont pas été réinitialisées.")

    sauvegardes = f"/sdcard/Android/data/{PACKAGE}/files/Stations-Joyaux"
    appareil.shell("mkdir", "-p", sauvegardes)
    appareil.lancer("push", str(args.profil), f"{sauvegardes}/normale.sav")
    appareil.shell("pm", "grant", PACKAGE, "android.permission.POST_NOTIFICATIONS")
    appareil.shell("run-as", PACKAGE, "mkdir", "-p", "shared_prefs")
    appareil.lancer(
        "shell", "-T", f"run-as {PACKAGE} sh -c 'cat > shared_prefs/tycoon_reminders.xml'",
        donnees=b'<?xml version="1.0" encoding="utf-8"?><map><boolean name="enabled" value="true"/></map>',
    )
    appareil.horloge(datetime.fromisoformat(plan["demarrage_utc"]))
    # Laisse Android appliquer les ressources après l’installation et le changement d’heure.
    # Un changement de configuration pendant le premier lancement peut recréer GameActivity.
    time.sleep(6)
    resultat = appareil.shell(
        "am", "start", "-W", "-a", "android.intent.action.MAIN",
        "-c", "android.intent.category.LAUNCHER", "-n", activite,
        delai=60,
    )
    if "Status: ok" not in resultat:
        raise ErreurRejeu(f"Android n’a pas lancé la carrière. {resultat[-400:]}")

    def jeu_charge():
        pid = appareil.shell("pidof", PACKAGE, codes=(0, 1))
        return pid.isdigit() and "SetGameState: isLoading: false, mode: UNKNOWN, label: 0" in appareil.journal(int(pid))

    attendre(jeu_charge, 65, "Unity n’a pas terminé le chargement de la partie.")


def coordonnees_notification(xml):
    for element in ET.fromstring(xml).iter("node"):
        if TITRE not in (element.get("text"), element.get("content-desc")):
            continue
        bornes = re.fullmatch(r"\[(\d+),(\d+)\]\[(\d+),(\d+)\]", element.get("bounds", ""))
        if bornes:
            x1, y1, x2, y2 = map(int, bornes.groups())
            if x1 < x2 and y1 < y2:
                return (x1 + x2) // 2, (y1 + y2) // 2
    return None


def fiche_ouverte(journal):
    if "Can't add component because class 'MeshCollider' doesn't exist!" in journal:
        raise ErreurRejeu("Snowlift signale un MeshCollider absent après le toucher.")
    if "FATAL EXCEPTION" in journal:
        raise ErreurRejeu("Snowlift a rencontré une exception fatale après le toucher.")
    trace = TRACE.search(journal)
    if not trace:
        return None
    niveau, solde, depense = map(int, trace.groups())
    if niveau != 0 or solde < PRIX_CENTIMES or depense != 0:
        raise ErreurRejeu("La trace de la Noire indique un achat ou un solde inférieur au prix.")
    return {"fiche": "office-3", "niveau": niveau, "solde_centimes": solde, "depense_centimes": depense}


def alarme_programmee(rapport, creneau):
    millisecondes = int(creneau.timestamp()) * 1_000
    tag = f"tag=*walarm*:{PACKAGE}/com.flo.tycoon.notifications.ReminderReceiver"
    lignes = rapport.splitlines()
    for ligne, suivante in zip(lignes, lignes[1:]):
        if (re.match(r"^\s*RTC_WAKEUP #\d+: Alarm\{", ligne)
                and f"origWhen {millisecondes} " in ligne and suivante.strip() == tag):
            return True
    return False


def notification_active(rapport):
    rappel = re.compile(rf"\s*NotificationRecord\([^\n]*?\bpkg={re.escape(PACKAGE)}\s[^\n]*?\bid=1830\b")
    return any(rappel.match(ligne) for ligne in rapport.splitlines())


def rejouer(appareil, args, plan):
    creneau = datetime.fromisoformat(plan["creneau_utc"])
    # Le témoin franchit le seuil après 25 s d’absence. Avancer l’heure avant
    # la mise en arrière-plan laisse Android faire sonner l’alarme normalement.
    appareil.horloge(creneau - timedelta(seconds=45))
    appareil.shell("input", "keyevent", "KEYCODE_HOME")
    attendre(lambda: alarme_programmee(appareil.shell("dumpsys", "alarm"), creneau),
             25, "Le témoin n’a pas produit d’alarme Snowlift au créneau prévu.")
    attendre(lambda: notification_active(appareil.shell("dumpsys", "notification")),
             155, "Android n’a pas publié le rappel Snowlift.")
    appareil.shell("cmd", "statusbar", "expand-notifications")

    def carte_visible():
        arbre = "/data/local/tmp/snowlift-rappel.xml"
        try:
            if arbre not in appareil.shell("uiautomator", "dump", arbre, delai=12):
                return None
            return coordonnees_notification(appareil.lancer("exec-out", "cat", arbre))
        except (ErreurRejeu, ET.ParseError):
            return None

    # Attends la carte Android avant d'arrêter le processus récepteur.
    attendre(carte_visible, 25, "La carte publiée par Android est introuvable dans le volet.")
    affichage = appareil.shell("date", "-u", "+%Y-%m-%dT%H:%M:%SZ")
    appareil.shell("am", "kill", PACKAGE)
    attendre(lambda: not appareil.shell("pidof", PACKAGE, codes=(0, 1)), 15,
             "Snowlift tourne encore avant le toucher à froid.")
    x, y = attendre(carte_visible, 15, "Carte Snowlift absente après l’arrêt du processus.")
    appareil.capture(args.sortie / "notification.png")
    appareil.lancer("logcat", "-c")
    if appareil.shell("pidof", PACKAGE, codes=(0, 1)):
        raise ErreurRejeu("Snowlift s’est relancé avant le toucher de la carte.")
    appareil.shell("input", "tap", str(x), str(y))

    def nouveau_pid():
        valeur = appareil.shell("pidof", PACKAGE, codes=(0, 1))
        return int(valeur) if re.fullmatch(r"[1-9][0-9]*", valeur) else None

    pid = attendre(nouveau_pid, 25, "Le toucher n’a pas démarré Snowlift.")
    attendre(lambda: fiche_ouverte(appareil.journal(pid)), 50, "Le toucher n’a pas ouvert la fiche de la Noire.")
    time.sleep(1)
    resultat = fiche_ouverte(appareil.journal(pid))
    if resultat is None:
        raise ErreurRejeu("La trace de la fiche a disparu avant la capture.")
    appareil.capture(args.sortie / "piste-noire.png")
    return {"pid": pid, "affichage_utc": affichage, **resultat}


def executer(args, plan):
    adb, emulateur, aapt = outils(args.sdk, args.aapt)
    if not args.apk.is_file() or not args.profil.is_file() or args.profil.name != "normale.sav":
        raise ErreurRejeu("Indiquer un APK existant et le fichier normale.sav de la recette.")
    activite = verifier_apk(commande(aapt, "dump", "badging", args.apk).decode("utf-8", errors="replace"))
    port_console = port_libre()
    args.sortie.mkdir(parents=True, exist_ok=False)
    bilan = {**plan, "etat": "échec"}
    identifie = False
    with (args.sortie / "emulator.log").open("wb") as journal, serveur_adb_prive(adb, port_console) as serveur:
        client_adb, port_serveur = serveur
        processus = subprocess.Popen(
            [emulateur, "-avd", args.avd, "-ports", f"{port_console},{port_console + 1}",
             "-read-only", "-no-snapshot", "-no-window", "-no-boot-anim", "-no-audio", "-no-direct-adb",
             "-gpu", "host", "-timezone", "Etc/UTC"],
            stdin=subprocess.DEVNULL, stdout=journal, stderr=subprocess.STDOUT,
            env=environnement_emulateur(args.sdk, args.avd, port_serveur),
        )
        appareil = Appareil(client_adb, port_console, processus)
        try:
            attendre_demarrage(appareil, processus, args.avd)
            identifie = True
            preparer_appareil(appareil, args, activite, plan)
            bilan.update(rejouer(appareil, args, plan), etat="validé")
        except (ErreurRejeu, OSError, ET.ParseError) as erreur:
            bilan["erreur"] = str(erreur)
            bilan["code_emulateur"] = processus.poll()
            if identifie and processus.poll() is None:
                try:
                    traces = appareil.lancer(
                        "logcat", "-d", "-s", "Unity:V", "ActivityTaskManager:I", "ActivityManager:I",
                        "AndroidRuntime:E", "AlarmManager:I", "NotificationService:I", delai=6, delai_transport=0,
                    )
                    (args.sortie / "android.log").write_bytes(traces)
                    for service in ("alarm", "notification"):
                        rapport = appareil.shell("dumpsys", service, delai=6, delai_transport=0)
                        lignes = [ligne for ligne in rapport.splitlines() if PACKAGE in ligne]
                        (args.sortie / f"{service}.log").write_text("\n".join(lignes), encoding="utf-8")
                except ErreurRejeu:
                    pass
            raise
        finally:
            if identifie and processus.poll() is None:
                try:
                    appareil.lancer("emu", "kill", delai=10)
                    processus.wait(timeout=10)
                except (ErreurRejeu, subprocess.TimeoutExpired):
                    pass
            if processus.poll() is None:
                processus.terminate()
                try:
                    processus.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    processus.kill()
                    processus.wait(timeout=10)
            (args.sortie / "bilan.json").write_text(json.dumps(bilan, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return bilan


def main(argv=None):
    analyseur = argparse.ArgumentParser(description=__doc__)
    analyseur.add_argument("--sdk", type=Path, required=True)
    analyseur.add_argument("--aapt", type=Path, help="aapt des Build-Tools si ceux-ci sont installés séparément")
    analyseur.add_argument("--avd", required=True, help="nom d’un AVD AOSP x86_64 dédié aux essais")
    analyseur.add_argument("--apk", type=Path, required=True)
    analyseur.add_argument("--profil", type=Path, required=True, help="fichier normale.sav de la recette")
    analyseur.add_argument("--ancre", type=int, required=True, help="horodatage UTC de la partie, en secondes")
    analyseur.add_argument("--sortie", type=Path, required=True, help="nouveau dossier de preuves")
    analyseur.add_argument("--plan", action="store_true", help="affiche le plan sans lancer de programme")
    args = analyseur.parse_args(argv)
    try:
        plan = creer_plan(args)
        bilan = plan if args.plan else executer(args, plan)
    except (ErreurRejeu, OSError, ValueError, OverflowError, ET.ParseError) as erreur:
        print(f"Rejeu interrompu. {erreur}", file=sys.stderr)
        return 1
    print(json.dumps(bilan, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
