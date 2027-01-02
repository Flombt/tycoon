"""Assemble une copie Unity dédiée aux deux rappels de test sur téléphone."""

import argparse
from pathlib import Path
import runpy
import shutil
from tempfile import TemporaryDirectory


HERE = Path(__file__).resolve().parent
PARTIE = "Assets/Snowlift/Persistence"
RAPPELS = "Assets/TycoonNotifications/TycoonReminders.androidlib"


def remplacer(fichier, avant, apres):
    contenu = fichier.read_text(encoding="utf-8-sig")
    if contenu.count(avant) != 1:
        raise ValueError(f"{fichier.name} ne correspond pas à la version Snowlift attendue.")
    fichier.write_text(contenu.replace(avant, apres), encoding="utf-8")


def configurer(projet, profil):
    persistance = projet / PARTIE
    bibliotheque = projet / RAPPELS
    java = bibliotheque / "src/main/java/com/flo/tycoon/notifications"
    shutil.copyfile(HERE / "TelephoneReminder.java", java / "TelephoneReminder.java")
    shutil.copyfile(HERE / "EssaiTelephone.cs", projet / "Assets/Snowlift/Editor/EssaiTelephone.cs")
    for nom in ("SeedTelephoneCareer.cs", "StationReminders.cs"):
        shutil.copyfile(HERE / nom, persistance / nom)

    manifest = bibliotheque / "AndroidManifest.xml"
    remplacer(manifest, "    <application>",
              '    <uses-permission android:name="android.permission.SCHEDULE_EXACT_ALARM" />\n    <application>')
    remplacer(manifest, "    </application>",
              '        <receiver android:name=".TelephoneReminder" android:exported="false" />\n    </application>')

    stockage = persistance / "StationStorage.cs"
    remplacer(stockage, "                if(!StorageDisabled)LoadArchive(location);", """                if(!StorageDisabled)
                {
                    SeedTelephoneCareer(location);
                    LoadArchive(location);
                }""")
    remplacer(stockage, "            EndWrite();\n            var fresh = new StationSimulation(unlimited:simulation.Unlimited);",
              "            ResetTelephoneReminders();\n            EndWrite();\n            var fresh = new StationSimulation(unlimited:simulation.Unlimited);")
    remplacer(stockage, """        internal bool ToggleMaximum()
        {
            if (Suspended) return false;
            CancelAll();""", """        internal bool ToggleMaximum()
        {
            if (Suspended) return false;
            ResetTelephoneReminders();
            CancelAll();""")
    remplacer(stockage, "            if (MaximumMode && (!ToggleMaximum() || !simulation.Unlimited)) return;\n            CancelAll();",
              "            if (MaximumMode && (!ToggleMaximum() || !simulation.Unlimited)) return;\n            ResetTelephoneReminders();\n            CancelAll();")

    reglages = projet / "Assets/Snowlift/UI/ValleyHud.Settings.cs"
    remplacer(reglages, """            if (TycoonNotifications.Supported && !MaximumMode)
                Option(body, "rappels", HudSymbol.Timer, "Rappels à 18 h 30", () => TycoonNotifications.Enabled,
                    () => TycoonNotifications.SetEnabled(!TycoonNotifications.Enabled), updateWhileOpen: true);""",
              "            ShowTelephoneReminderOptions();")

    ressource = projet / "Assets/Snowlift/Resources/SnowliftTelephoneCareer.bytes"
    ressource.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(profil, ressource)


def appliquer(source, destination, profil):
    source, destination, profil = source.resolve(), destination.resolve(), profil.resolve()
    if destination.exists() or destination.is_relative_to(source):
        raise ValueError("Choisir un nouveau dossier en dehors du projet source.")
    if not profil.is_file() or profil.name != "normale.sav":
        raise ValueError("Indiquer le fichier normale.sav de la recette Android.")
    sources = ("EssaiTelephone.cs", "SeedTelephoneCareer.cs", "StationReminders.cs", "TelephoneReminder.java")
    if not all((HERE / nom).is_file() for nom in sources):
        raise FileNotFoundError("Les sources de la recette téléphone sont incomplètes.")

    preparer_rappels = runpy.run_path(str(HERE.parent / "appliquer.py"))["appliquer"]
    destination.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=destination.parent) as temporaire:
        projet = preparer_rappels(source, Path(temporaire) / "Snowlift")
        configurer(projet, profil)
        if destination.exists():
            raise FileExistsError(destination)
        projet.rename(destination)
    return destination


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("source", type=Path)
    cli.add_argument("destination", type=Path)
    cli.add_argument("profil", type=Path)
    args = cli.parse_args()
    print(appliquer(args.source, args.destination, args.profil))
