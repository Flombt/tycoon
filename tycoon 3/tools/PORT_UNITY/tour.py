"""File d'attente commune aux portages : évite six Unity ouverts à la fois et deux fenêtres qui se volent l'écran.

  python3 tour.py unity <arguments d'Unity...>   lance l'éditeur, deux projets au plus en même temps
  python3 tour.py ecran <programme> [arguments]  lance un jeu compilé, un seul à la fois

Le verrou est rendu par le système dès que la commande se termine, même interrompue. L'attente peut être longue :
lancer en arrière-plan. Le code de sortie est celui de la commande."""
import fcntl, os, subprocess, sys, time
from pathlib import Path

UNITY = Path.home() / "Unity/6000.2.13f1/Unity.app/Contents/MacOS/Unity"
PLACES = {"unity": 2, "ecran": 1}

if len(sys.argv) < 3 or sys.argv[1] not in PLACES:
    sys.exit(__doc__)
quoi, commande = sys.argv[1], sys.argv[2:]
if quoi == "unity":
    commande = [str(UNITY), *commande]
dossier = Path.home() / "Library/Caches/tycoon-port"
dossier.mkdir(parents=True, exist_ok=True)
fichiers = [open(dossier / f"{quoi}-{n}.verrou", "a") for n in range(PLACES[quoi])]
debut = time.time()
billet = dossier / f"{quoi}-{time.time_ns()}-{os.getpid()}.billet"      # premier arrivé, premier servi
billet.touch()


def devant():
    """demandes plus anciennes encore vivantes ; le billet d'une commande interrompue est ignoré et retiré"""
    n = 0
    for b in dossier.glob(f"{quoi}-*-*.billet"):
        _, quand, pid = b.stem.split("-")
        if (int(quand), int(pid)) >= tuple(map(int, billet.stem.split("-")[1:])):
            continue
        try:
            os.kill(int(pid), 0)
            n += 1
        except ProcessLookupError:
            b.unlink(missing_ok=True)
    return n


def prendre():
    for f in fichiers:
        try:
            fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
            return True
        except OSError:
            continue
    return False


try:
    while devant() or not prendre():
        time.sleep(1)
finally:
    billet.unlink(missing_ok=True)
print(f"tour obtenu après {time.time() - debut:.0f} s", flush=True)
sys.exit(subprocess.run(commande).returncode)
