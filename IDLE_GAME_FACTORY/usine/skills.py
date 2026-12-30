"""Repère les skills qui concernent les jeux et signale ceux qui sont nouveaux ou ont changé depuis la dernière lecture."""
import re
from pathlib import Path
from urllib.parse import unquote

from .commun import CACHE, COPIE, USINE, ecrire, empreinte, lire, Refus

LIEUX = [Path.home() / ".codex/skills", Path.home() / ".agents/skills", Path.home() / ".claude/skills",
         *(p / ".agents/skills" for p in USINE.parent.glob("*") if p != USINE),
         USINE.parent / ".claude/skills", USINE / ".agents/skills"]
# Le dernier trouvé l’emporte. Le fichier complet du kit prime sur le raccourci Claude du même nom.
SUJET = re.compile(r"tycoon|\bidle\b|jeux? mobile|jeux? unity", re.I)
D_UN_JEU = re.compile(r"^(snowlift|via-ferrata)-")      # réservés à un jeu qui a ses propres règles : jamais proposés aux autres
LUS = USINE / "skills.json"
LECTURES = CACHE / COPIE / "lectures.json"


def trouver():
    d = {}
    for lieu in LIEUX:
        for f in lieu.glob("*/SKILL.md") if lieu.exists() else ():
            tete = f.read_text(encoding="utf-8", errors="replace")[:1500].split("\n---", 1)[0]
            if f.parent.name != "idle-game-factory" and not D_UN_JEU.match(f.parent.name) and (SUJET.search(tete) or f.parent.name == "intent-engine"):
                d[f.parent.name] = f
    return d


def references(f):
    """Fiches Markdown liées directement. Ne pas suivre les liens externes ou ceux d’un autre dépôt."""
    f = f.resolve()
    depot = USINE.parent.resolve()
    racine = depot if f.is_relative_to(depot) else f.parent
    resultat = set()
    for cible in re.findall(r"\]\(\s*(<[^>]+>|[^)\s]+)", f.read_text(encoding="utf-8-sig", errors="replace")):
        nom = unquote(cible.strip("<>").split("#", 1)[0].split("?", 1)[0])
        if (not nom.lower().endswith(".md") or ":" in nom or nom.startswith(("/", "\\"))
                or "\0" in nom):
            continue
        p = (f.parent / nom).resolve()
        if p != f and p.is_relative_to(racine) and p.is_file():
            resultat.add(p)
    return sorted(resultat)


def signature(f):
    # Rester compatible avec le registre historique pour les guides sans renvoi.
    fiche = dict(empreinte=empreinte(f))
    racine = USINE.parent.resolve()
    if not f.resolve().is_relative_to(racine):
        racine = f.resolve().parent
    liens = {p.relative_to(racine).as_posix(): empreinte(p) for p in references(f)}
    if liens:
        fiche["references"] = liens
    return fiche


def changements():
    lus = {**lire(LUS, {}), **lire(LECTURES, {})}
    for n, f in sorted(trouver().items()):
        apres = signature(f)
        avant = lus.get(n, {})
        anciens = avant.get("references", {})
        actuels = apres.get("references", {})
        modifies = sorted(p for p in anciens.keys() | actuels.keys() if anciens.get(p) != actuels.get(p))
        if modifies or avant.get("empreinte") != apres["empreinte"]:
            yield n, "modifié" if n in lus else "nouveau", f, modifies


def etat():
    """[(nom, 'nouveau' ou 'modifié', chemin)]"""
    return [(n, statut, f) for n, statut, f, _ in changements()]


def marquer(noms):
    # Les consignes lues sur ce poste ne valent pas lecture sur un autre.
    # Le registre fourni par le dépôt reste un point de départ en lecture seule.
    connus, lus = trouver(), lire(LECTURES, {})
    absents = sorted(set(noms or ()) - connus.keys())
    if absents:
        raise Refus("Lecture non enregistrée", [
            f"{n} · le guide principal est lu séparément, sans --lu" if n == "idle-game-factory"
            else f"{n} · skill inconnu, consulter python -m usine skills"
            for n in absents
        ])
    for n in noms or connus:
        lus[n] = signature(connus[n])
    ecrire(LECTURES, {k: v for k, v in sorted(lus.items()) if k in connus})
    return sorted(noms or connus)


def annonce():
    lignes = []
    for nom, statut, f, modifications in changements():
        lignes.append(f"  À lire · skill {statut} : {nom} · {f.as_posix()}")
        lignes.extend(f"    Référence à relire · {p}" for p in modifications)
    return "\n".join(lignes)
