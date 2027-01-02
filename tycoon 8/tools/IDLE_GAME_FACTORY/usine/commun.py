"""Chemins, lecture et écriture partagés par tous les modules de l'usine."""
import hashlib
import json
import os
import sys
import time
from pathlib import Path

USINE = Path(__file__).resolve().parents[1]
IDLE = USINE.parent
SOCLE = IDLE / "MOBILE_TYCOON_FRAMEWORK"
JEUX = Path(os.environ.get("USINE_JEUX") or IDLE / "Futurs_jeux")
CACHE = Path(os.environ.get("USINE_CACHE") or (IDLE.parent / ".cache-usine" if sys.platform == "darwin" else Path(os.environ.get("LOCALAPPDATA", Path.home())) / "IdleGameFactory"))
COPIE = hashlib.sha256(str(USINE).lower().encode()).hexdigest()[:8]      # deux copies de l'usine sur un PC ne partagent pas leur banc
PAS_FILE = 0.72          # distance entre deux personnes dans une file (moteur : ParkSession.Pitch)
CAMERA = (46.0, -11.5)   # inclinaison et rotation validées par la personne


class Refus(Exception):
    """Un contrôle a échoué : la liste dit quoi corriger, dans l'ordre."""

    def __init__(self, titre, defauts):
        self.titre, self.defauts = titre, list(defauts)
        super().__init__(titre + "\n" + "\n".join("  - " + d for d in self.defauts))


def lire(chemin, defaut=None):
    chemin = Path(chemin)
    if not chemin.exists():
        if defaut is not None:
            return defaut
        raise FileNotFoundError(f"Fichier attendu : {chemin}")
    return json.loads(chemin.read_text(encoding="utf-8-sig"))


def ecrire(chemin, valeur, compact=False):
    """Écriture atomique : une coupure laisse toujours l'ancienne version lisible."""
    chemin = Path(chemin)
    chemin.parent.mkdir(parents=True, exist_ok=True)
    texte = json.dumps(valeur, ensure_ascii=False, allow_nan=False,
                       **({"separators": (",", ":")} if compact else {"indent": 1}))
    temp = chemin.with_suffix(chemin.suffix + ".tmp")
    for essai in range(6):               # OneDrive ou l'antivirus peuvent tenir le fichier un instant
        try:
            temp.write_text(texte + "\n", encoding="utf-8")
            temp.replace(chemin)
            return
        except PermissionError:
            if essai == 5:
                raise
            time.sleep(.15 * (essai + 1))


def empreinte(*chemins):
    h = hashlib.sha256()
    for c in chemins:
        c = Path(c)
        fichiers = sorted(p for p in c.rglob("*") if p.is_file() and "__pycache__" not in p.parts) if c.is_dir() else [c]
        for f in fichiers:
            if f.exists():
                h.update(f.name.encode())
                h.update(f.read_bytes())
    return h.hexdigest()[:16]


def dire(*texte):
    print(*texte, flush=True)


if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
