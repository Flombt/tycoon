"""Contrôles en lecture seule sur les sources du kit, avec ou sans dépôt Git."""
import os
from pathlib import Path
import re
import shutil
import subprocess

DOSSIERS = {".claude", ".codex", ".github", "bugs-et-corrections", "integrations",
            "idle_game_factory", "mobile_tycoon_framework"}
IGNORER = {".git", "__pycache__", "library", "temp", "logs", "builds", "bin", "obj",
           "usersettings", "depot", ".venv", "venv", ".cache", ".pytest_cache", "node_modules"}
TEXTES = set(".md .cs .py .json .yaml .yml .toml .txt .csproj .asmdef .ps1 .cmd .sh .tsv .patch "
             ".asset .meta .mat .prefab .shader .uss .uxml .tss .unity .xml .ini .csv".split())
MARQUE = re.compile(r"(<{7,}|={7,}|>{7,})(?:[ \t]+(.*))?")


def _conflits(texte, markdown):
    """Exiger un triplet complet de même largeur. Ignorer les exemples Markdown balisés."""
    debut = largeur = 0
    separe = False
    bloc = ""
    for ligne, valeur in enumerate(texte.splitlines(), 1):
        if markdown and not debut:
            if bloc:
                if valeur.strip().startswith(bloc) and not valeur.strip().strip(bloc[0]):
                    bloc = ""
                continue
            balise = re.match(r" {0,3}(`{3,}|~{3,})", valeur)
            if balise:
                bloc = balise[1]
                continue
        marque = MARQUE.fullmatch(valeur)
        if not marque:
            continue
        symboles, titre = marque.groups()
        if symboles[0] == "<":
            debut, largeur, separe = ligne, len(symboles), False
        elif len(symboles) == largeur:
            if symboles[0] == "=" and not titre:
                separe = True
            elif symboles[0] == ">" and separe:
                yield debut
                debut = largeur = 0


def _source(chemin, dossier=False):
    morceaux = chemin.casefold().split("/")
    if morceaux[0] == "futurs_jeux":
        return chemin.casefold() in {"futurs_jeux", "futurs_jeux/readme.md"}
    if len(morceaux) == 1:
        return not dossier or morceaux[0] in DOSSIERS
    if morceaux[0] in {".claude", ".codex"} and morceaux[1] not in {"agents", "skills"}:
        return False
    return morceaux[0] in DOSSIERS and IGNORER.isdisjoint(morceaux)


def _role(chemin, texte):
    # Le format des fiches du kit est contrôlé séparément par usine.equipe.
    if chemin.startswith(".claude/agents/") and chemin.endswith(".md"):
        entete = re.match(r"---[ \t]*\n(.*?)\n---[ \t]*(?:\n|$)", texte, re.S)
        if not entete:
            return
        entete = entete[1]
        sep = ":"
    elif chemin.startswith(".codex/agents/") and chemin.endswith(".toml"):
        entete = texte.split('"""', 1)[0].split("'''", 1)[0]
        sep = "="
    else:
        return
    m = re.search(rf"""^name[ \t]*{sep}[ \t]*['"]?([\w-]+)['"]?[ \t]*(?:#.*)?$""", entete, re.M)
    return m[1].casefold() if m else None


def verifier(racine):
    """Renvoie les conflits locaux. Les jeux et les caches sont exclus du parcours."""
    racine = Path(racine)
    if not racine.is_dir():
        return [f"Racine du kit introuvable · {racine}"]
    erreurs, chemins, roles = set(), {}, {}

    def noter(chemin):
        morceaux = chemin.split("/")
        for i in range(1, len(morceaux) + 1):
            bout = "/".join(morceaux[:i])
            autre = chemins.setdefault(bout.casefold(), bout)
            if autre != bout:
                erreurs.add(f"Collision de casse Windows · {autre} et {bout}")

    if (racine / ".git").exists() and shutil.which("git"):
        try:
            r = subprocess.run(["git", "-C", str(racine), "ls-files", "--stage", "-z"],
                               capture_output=True, timeout=10, check=True)
            for ligne in r.stdout.decode("utf-8", "replace").split("\0"):
                if not ligne:
                    continue
                meta, chemin = ligne.split("\t", 1)
                if meta.split()[-1] != "0":
                    erreurs.add(f"Index Git non fusionné · {chemin}")
                if _source(chemin):
                    noter(chemin)
        except (OSError, ValueError, subprocess.SubprocessError) as exc:
            erreurs.add(f"Index Git non vérifiable · {exc}")

    def permis(p):
        return not p.is_symlink() and not getattr(p, "is_junction", lambda: False)()

    for ici, dossiers, fichiers in os.walk(racine, onerror=lambda e: erreurs.add(str(e))):
        dossier = Path(ici)
        dossiers[:] = [d for d in dossiers if permis(dossier / d)
                       and _source((dossier / d).relative_to(racine).as_posix(), dossier=True)]
        for nom in fichiers:
            p = dossier / nom
            chemin = p.relative_to(racine).as_posix()
            if not _source(chemin) or not permis(p):
                continue
            noter(chemin)
            if p.suffix.lower() not in TEXTES and nom not in {".gitattributes", ".gitignore", "LICENSE"}:
                continue
            try:
                texte = p.read_text(encoding="utf-8-sig", errors="replace")
            except OSError as exc:
                erreurs.add(f"Source illisible · {chemin} · {exc}")
                continue
            for ligne in _conflits(texte, p.suffix.lower() == ".md"):
                erreurs.add(f"Conflit Git non résolu · {chemin}:{ligne}")
            role = _role(chemin.casefold(), texte)
            if role:
                autre = roles.setdefault((chemin.split("/")[0].casefold(), role), chemin)
                if autre != chemin:
                    erreurs.add(f"Rôle en double · {role} · {autre} et {chemin}")
    return sorted(erreurs)
