"""Ouvrir un jeu fabriqué pour le regarder : son faible, partie à part. `Jouer.cmd` reste la version de la personne, à son volume."""
import subprocess

from .commun import Refus, dire
from .unity import PAQUET

VOLUME = 0.08       # même valeur que ParkLoudness.Test


def ouvrir(jeu, volume=None):
    exe = jeu / "Builds/Windows/Tycoon.exe"
    if not exe.is_file() or not (jeu / PAQUET / "Park/ParkLoudness.cs").is_file():
        raise Refus("Pas de version à essayer", [f"Lancer d'abord : python -m usine produire \"{jeu}\""])
    v = VOLUME if volume is None else min(1, max(0, volume))
    partie = jeu / "Fabrique/essai"
    partie.mkdir(parents=True, exist_ok=True)
    p = subprocess.Popen([str(exe), "-screen-fullscreen", "0", "-screen-width", "486", "-screen-height", "864",
                          "-park-save", str(partie), "-park-volume", f"{v:.2f}", "-logFile", str(partie / "joueur.log")])
    dire(f"Jeu ouvert (processus {p.pid}), son à {v:.0%}. Partie d'essai dans {partie} : celle de la personne n'est pas touchée.")
    return p
