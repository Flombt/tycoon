"""Rejoue le gel du 31 décembre dans le jeu compilé, avec ou sans charge du processeur.

  python3 Tests/gel.py dossier passages coeurs [durée]     coeurs : nombre de coeurs occupés exprès (0 : aucun), 8 au plus
  OPTIONS="-synchro 1" python3 Tests/gel.py …               remet l'ancienne attente de l'écran, pour comparer
  SUITE=retours python3 Tests/gel.py …                       cache et remontre la fenêtre le plus souvent possible
  APP=/chemin/Tycoon.app python3 Tests/gel.py …            essaie un autre exemplaire du jeu

La charge ne tourne que pendant le tour d'écran de l'essai. Elle s'arrête seule, même si ce programme est interrompu."""
import os, subprocess, sys, time
from pathlib import Path

ici = Path(__file__).resolve().parent
TOUR = ici / "../../../tycoon 3/tools/PORT_UNITY/tour.py"
BRULE = "import os,sys,time\nfin=time.time()+float(sys.argv[1]); pere=os.getppid()\nwhile time.time()<fin and os.getppid()==pere:\n    for _ in range(200000): pass"


def un(sortie, coeurs, duree):
    charge = [subprocess.Popen([sys.executable, "-c", BRULE, str(duree + 60)]) for _ in range(coeurs)]
    try:
        return subprocess.run(["sh", str(ici / "scenario.sh"), sortie, "972", "1728", "-suite", os.environ.get("SUITE", "gel"), "-duree", str(duree), *os.environ.get("OPTIONS", "").split()],
                              env={**os.environ, "TOUR": "1"}, stdout=subprocess.DEVNULL).returncode
    finally:
        for c in charge:
            c.kill()
            c.wait()


if sys.argv[1:2] == ["--un"]:
    sys.exit(un(sys.argv[2], int(sys.argv[3]), int(sys.argv[4])))
if len(sys.argv) < 4:
    sys.exit(__doc__)
base, fois, coeurs, duree = Path(sys.argv[1]).resolve(), int(sys.argv[2]), min(8, int(sys.argv[3])), int(sys.argv[4]) if len(sys.argv) > 4 else 85
base.mkdir(parents=True, exist_ok=True)
rates = 0
for i in range(1, fois + 1):
    sortie = base / f"{time.strftime('%H%M%S')}-{coeurs}"        # toujours un dossier neuf : une ancienne partie fausserait l'essai
    code = subprocess.run([sys.executable, str(TOUR), "ecran", sys.executable, str(Path(__file__).resolve()), "--un", str(sortie), str(coeurs), str(duree)],
                          stdout=subprocess.DEVNULL).returncode
    rates += code != 0
    lignes = (sortie / "journal.txt").read_text().splitlines() if (sortie / "journal.txt").exists() else ["pas de journal"]
    print(sortie.name, "bon" if code == 0 else "ÉCHEC", "|", " | ".join(l.strip() for l in lignes if "passages dont" in l or "ÉCHEC" in l or "RÉSULTAT" in l), flush=True)
    if (sortie / "arrets.txt").exists():
        print("   ", (sortie / "arrets.txt").read_text().strip().replace("\n", "\n    "), flush=True)
print(f"{fois} lancements, {rates} échec(s)")
sys.exit(rates > 0)
