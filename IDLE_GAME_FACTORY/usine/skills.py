"""Repère les skills qui concernent les jeux et signale ceux qui sont nouveaux ou ont changé depuis la dernière lecture."""
import re
from pathlib import Path

from .commun import USINE, ecrire, empreinte, lire

LIEUX = [Path.home() / ".codex/skills", Path.home() / ".agents/skills", Path.home() / ".claude/skills", *(p / ".agents/skills" for p in USINE.parent.glob("*")),
         USINE.parent / ".claude/skills"]          # le dernier trouvé l'emporte : ceux livrés avec l'usine
SUJET = re.compile(r"tycoon|\bidle\b|snowlift|jeux? mobile|jeux? unity", re.I)
LUS = USINE / "skills.json"


def trouver():
    d = {}
    for lieu in LIEUX:
        for f in lieu.glob("*/SKILL.md") if lieu.exists() else ():
            tete = f.read_text(encoding="utf-8", errors="replace")[:1500].split("\n---", 1)[0]
            if f.parent.name != "idle-game-factory" and (SUJET.search(tete) or f.parent.name == "intent-engine"):
                d[f.parent.name] = f
    return d


def etat():
    """[(nom, 'nouveau' ou 'modifié', chemin)]"""
    lus = lire(LUS, {})
    return [(n, "modifié" if n in lus else "nouveau", f) for n, f in sorted(trouver().items()) if lus.get(n, {}).get("empreinte") != empreinte(f)]


def marquer(noms):
    connus, lus = trouver(), lire(LUS, {})
    for n in noms or connus:
        if n not in connus:
            raise KeyError(n)
        lus[n] = dict(empreinte=empreinte(connus[n]))
    ecrire(LUS, {k: v for k, v in sorted(lus.items()) if k in connus})
    return sorted(noms or connus)


def annonce():
    return "\n".join(f"  À lire · skill {quoi} : {n} · {str(f).replace(chr(92), '/')}" for n, quoi, f in etat())
