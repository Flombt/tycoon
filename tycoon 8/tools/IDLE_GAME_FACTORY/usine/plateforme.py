"""Ce qui change d'un système à l'autre : noms des lecteurs, outils, verrou d'écran. Windows et macOS partagent tout le reste.

Le dépôt d'origine ne visait que Windows. Aucun autre module ne doit tester le système ni écrire « .exe »."""
import json
import os
import shutil
import stat
import subprocess
import sys
from pathlib import Path

MAC = sys.platform == "darwin"
NOM = "Mac" if MAC else "Windows"
CIBLE = "OSXUniversal" if MAC else "Win64"          # argument -buildTarget d'Unity
SYMBOLE = "UNITY_STANDALONE_OSX" if MAC else "UNITY_STANDALONE_WIN"
JEU = "Tycoon.app" if MAC else "Tycoon.exe"          # lecteur de contrôle, lancé sur ce poste
LIVRE = "Tycoon.exe"                                  # jeu livré : toujours Windows
BANC = "banc.exe" if os.name == "nt" else "banc"
LANCEUR = "Jouer.cmd"
FENETRE = ["-screen-fullscreen", "0", "-screen-width", "486", "-screen-height", "864"]


def sortie(essais=False):
    return Path("Builds") / ("Revue" if essais else "Windows")


def lecteur(essais=False):
    """chemin du jeu compilé, relatif au dossier du jeu"""
    return sortie(essais) / (JEU if essais else LIVRE)


def essayable(jeu, livre):
    """jeu compilé que ce poste sait lancer : sur Mac, la copie Mac livrée à côté de la version Windows"""
    fini = Path(jeu) / ("Builds/Mac/Tycoon.app" if MAC else "Builds/Windows/Tycoon.exe")
    revue = Path(jeu) / lecteur(essais=True)
    return fini if livre and fini.exists() or not revue.exists() else revue


def programme(jeu):
    """fichier à exécuter : sur Mac, celui que contient l'application"""
    jeu = Path(jeu)
    if jeu.suffix != ".app":
        return jeu
    dedans = [p for p in (jeu / "Contents/MacOS").glob("*") if p.is_file() and os.access(p, os.X_OK)]
    return dedans[0] if dedans else jeu / "Contents/MacOS/Tycoon"


def pieces():
    """fichiers sans lesquels la version livrée ne démarre pas"""
    return [str(sortie() / p) for p in ("UnityPlayer.dll", "Tycoon_Data/globalgamemanagers")]


def ecrire_lanceur(dossier):
    """double-clic pour jouer"""
    if MAC:                # la même partie, jouable aussi sur ce Mac
        p = Path(dossier) / "Jouer.command"
        p.write_text('#!/bin/sh\ncd "$(dirname "$0")" || exit 1\nopen "Builds/Mac/Tycoon.app" --args ' + " ".join(FENETRE) + "\n", encoding="utf-8")
        p.chmod(p.stat().st_mode | stat.S_IXUSR | stat.S_IXGRP | stat.S_IXOTH)
    p = Path(dossier) / LANCEUR
    p.write_bytes(('@echo off\r\nstart "" "%~dp0Builds\\Windows\\Tycoon.exe" ' + " ".join(FENETRE) + "\r\n").encode("ascii"))
    return p


def dotnet():
    """le SDK installé dans le dossier personnel compte autant que celui du système"""
    perso = Path(os.environ.get("DOTNET_ROOT") or Path.home() / ".dotnet") / ("dotnet.exe" if os.name == "nt" else "dotnet")
    return shutil.which("dotnet") or (str(perso) if perso.is_file() else None)


def milieu():
    """variables d'environnement pour lancer .NET et les programmes qu'il produit"""
    e = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
    d = dotnet()
    if d and "DOTNET_ROOT" not in e and os.name != "nt":
        e["DOTNET_ROOT"] = str(Path(d).resolve().parent)
    return e


def donnees_locales():
    """dossier de l'utilisateur partagé par toutes les copies de l'usine"""
    return Path(os.environ.get("LOCALAPPDATA") or (Path.home() / "Library/Caches" if MAC else Path.home()))


def discret():
    return getattr(subprocess, "CREATE_NO_WINDOW", 0)


# ---------------------------------------------------------------- Unity
def editeurs(version):
    """emplacements habituels de cette version exacte d'Unity"""
    if MAC:
        lieux = [Path("/Applications/Unity/Hub/Editor"), Path.home() / "Applications/Unity/Hub/Editor", Path.home() / "Unity"]
        reglage = Path.home() / "Library/Application Support/UnityHub/secondaryInstallPath.json"
        fin = "Unity.app/Contents/MacOS/Unity"
    else:
        lieux = [Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor"]
        reglage = Path(os.environ.get("APPDATA", "")) / "UnityHub/secondaryInstallPath.json"
        fin = "Editor/Unity.exe"
    if reglage.is_file():      # dossier choisi dans Unity Hub
        choisi = json.loads(reglage.read_text(encoding="utf-8") or '""')
        lieux += [Path(choisi)] if choisi else []
    if not MAC:
        lieux += [Path(f"{d}:/{l}") for d in "CDEFG" for l in ("Unity/Hub/Editor", "Unity/Editor", "Unity", "Program Files/Unity/Hub/Editor")]
    return [l / version / fin for l in lieux]


def donnees(editeur):
    """dossier des bibliothèques d'Unity (Data sous Windows, Contents sur Mac)"""
    e = Path(editeur).parent
    if not MAC:
        return e / "Data"
    contenu = e.parent
    return contenu / "Resources/Scripting" if (contenu / "Resources/Scripting").is_dir() else contenu


def module_present(editeur):
    """la compilation Windows est-elle installée ?"""
    nom = "WindowsStandaloneSupport" if MAC else "windowsstandalonesupport"
    base = Path(editeur).parent
    lieux = [base.parent / "PlaybackEngines", base.parents[2] / "PlaybackEngines"] if MAC else [base / "Data/PlaybackEngines"]
    return any((l / nom).is_dir() for l in lieux)


def licences():
    if MAC:
        return [Path.home() / "Library/Unity/licenses/UnityEntitlementLicense.xml", Path("/Library/Application Support/Unity/Unity_lic.ulf")]
    return [Path(os.environ.get("LOCALAPPDATA", "")) / "Unity/licenses/UnityEntitlementLicense.xml", Path(os.environ.get("PROGRAMDATA", "")) / "Unity/Unity_lic.ulf"]


# ---------------------------------------------------------------- verrou
def verrouiller(f):
    """réserve le fichier ouvert, ou lève OSError ; le système le rend même si le programme est tué"""
    if os.name == "nt":
        import msvcrt
        f.seek(0)
        msvcrt.locking(f.fileno(), msvcrt.LK_NBLCK, 1)
    else:
        import fcntl
        fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
