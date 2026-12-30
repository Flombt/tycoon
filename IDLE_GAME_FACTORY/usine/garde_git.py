"""Contrôles du kit Tycoon sur les objets Git, sans modifier l'index ni le travail local."""
import argparse
import json
from pathlib import Path, PureWindowsPath
import re
import subprocess
import sys
import tempfile

RACINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RACINE / "IDLE_GAME_FACTORY"))
from usine import chaine, coherence, equipe, references

OID = re.compile(r"(?:[a-f0-9]{40}|[a-f0-9]{64})")
# Dossier personnel de Windows : lettre de lecteur, Users, puis un vrai nom de compte.
PERSONNEL = re.compile(rb"[A-Za-z]:(?:\\{1,2}|/)Users(?:\\{1,2}|/)(?!Public\b)[^\\/\0\s<>%$*?\"'`|]+", re.I)
HOOKS = {"pre-commit": "commit", "pre-merge-commit": "commit", "pre-push": "push"}


def git(*args, entree=None):
    """Conserver notamment GIT_INDEX_FILE fourni par Git pour un commit partiel."""
    p = subprocess.run(["git", *args], input=entree, capture_output=True, timeout=60)
    if p.returncode:
        raise ValueError(f"Git {args[0]} a échoué. Vérifier la révision, le dépôt et les droits d’accès.")
    return p.stdout


def revision(nom):
    return git("rev-parse", "--verify", "--end-of-options", nom + "^{commit}").decode().strip()


def contenu(objets):
    """Une seule lecture groupée par révision. Aucun filtre de checkout ni code candidat."""
    if not objets:
        return
    donnees = git("cat-file", "--batch", entree="".join(o + "\n" for o in objets).encode())
    i = 0
    for oid in objets:
        fin = donnees.index(b"\n", i)
        objet, genre, taille = donnees[i:fin].split()
        if objet.decode() != oid or genre != b"blob":
            raise ValueError("Objet Git inattendu")
        i = fin + 1
        yield oid, donnees[i:i + int(taille)]
        i += int(taille) + 1


def sources(arbre):
    noms = {}
    casse = {}
    for ligne in git("ls-tree", "-r", "-z", "-l", arbre).split(b"\0"):
        if not ligne:
            continue
        meta, brut = ligne.split(b"\t", 1)
        mode, genre, oid, taille = meta.split()
        nom = brut.decode("utf-8")
        morceaux = nom.split("/")
        if (mode not in (b"100644", b"100755") or genre != b"blob" or "\\" in nom or ":" in nom
                or PureWindowsPath(nom).anchor or any(x in ("", ".", "..") or x.lower() == ".git"
                or x.endswith((" ", ".")) for x in morceaux)):
            raise ValueError(f"Fichier non portable dans le kit · {nom}")
        for i in range(1, len(morceaux) + 1):
            segment = "/".join(morceaux[:i])
            precedent = casse.setdefault(segment.casefold(), segment)
            if precedent != segment:
                raise ValueError(f"Collision de casse Windows · {precedent} et {segment}")
        if int(taille) > 5_000_000:
            raise ValueError(f"Limite de publication dépassée · {nom}")
        if morceaux[0].lower() == "futurs_jeux" and nom != "Futurs_jeux/README.md":
            raise ValueError(f"Projet personnel hors du kit · {nom}")
        noms[nom] = oid.decode()
    return noms


def dossier_inspection(prefixe="tycoon-git-"):
    """Garder le TEMP du poste, y compris pour le nettoyage au-delà de MAX_PATH."""
    parent = tempfile.gettempdir()
    if sys.platform == "win32" and not parent.startswith(("\\\\?\\", "\\\\.\\")):
        # Le préfixe étendu doit précéder la création pour couvrir aussi rmtree.
        parent = "\\\\?\\UNC\\" + parent[2:] if parent.startswith("\\\\") else "\\\\?\\" + parent
    return tempfile.TemporaryDirectory(prefix=prefixe, dir=parent)


def trace_personnelle(data):
    """Un .blend ou un .fbx garde le dossier d'origine, parfois sous compression."""
    if data[:4] == b"\x28\xb5\x2f\xfd":
        try:
            from compression import zstd
        except ImportError:      # avant Python 3.14 : la garde du poste qui publie s'en charge
            return False
        try:
            data = zstd.decompress(data)
        except zstd.ZstdError as exc:
            raise ValueError("Fichier compressé illisible") from exc
    return bool(PERSONNEL.search(data))


def controle(arbre, vus, complet):
    fichiers = sources(arbre)
    a_lire = {}
    for nom, oid in fichiers.items():
        ext = Path(nom).suffix.lower()
        if complet or (ext in coherence.TEXTES and (oid, ext == ".md") not in vus):
            a_lire.setdefault(oid, []).append(nom)
    with dossier_inspection() as t:
        racine = Path(t)
        for oid, data in contenu(a_lire):
            for nom in a_lire[oid]:
                p = racine / nom
                ext = p.suffix.lower()
                if ext in coherence.TEXTES and (oid, ext == ".md") not in vus:
                    texte = data.decode("utf-8-sig", errors="replace")
                    ligne = next(coherence._conflits(texte, ext == ".md"), None)
                    if ligne:
                        raise ValueError(f"Conflit Git non résolu · {nom} ligne {ligne}")
                    vus.add((oid, ext == ".md"))
                if complet:
                    if trace_personnelle(data):
                        raise ValueError(f"Chemin personnel de Windows dans {nom}. Le retirer, ou fusionner main si le fichier vient d’une autre équipe.")
                    p.parent.mkdir(parents=True, exist_ok=True)
                    p.write_bytes(data)
        if complet:
            erreurs = equipe.verifier(racine, chaine.ETAPES)
            erreurs.extend(references.verifier(racine)[0])
            for nom in equipe.inventaire(racine):
                try:
                    equipe.responsable(nom)
                except ValueError as exc:
                    erreurs.append(str(exc))
            if erreurs:
                raise ValueError("\n".join(erreurs[:12]))
    return len(fichiers)


def commit():
    if git("ls-files", "--unmerged", "-z"):
        raise ValueError("Index non fusionné. Résoudre les conflits avant le commit.")
    arbre = git("write-tree").decode().strip()
    nombre = controle(arbre, set(), True)
    print(f"Index vérifié · arbre {arbre[:12]} · {nombre} fichiers")


def intervalle(avant, apres, ref):
    if not (OID.fullmatch(apres) and OID.fullmatch(avant)):
        raise ValueError("Identifiant Git invalide")
    if not apres.strip("0"):
        if ref == "refs/heads/main":
            raise ValueError("Suppression de main refusée")
        return
    bornes = [apres]
    if avant.strip("0"):
        if ref == "refs/heads/main" and subprocess.run(
                ["git", "merge-base", "--is-ancestor", avant, apres], capture_output=True, timeout=30).returncode:
            raise ValueError("Réécriture de main ou historique absent. Actualiser le dépôt et examiner les écarts.")
        bornes.append("^" + avant)
    # Un commit intermédiaire reste accessible même si le dernier commit le corrige.
    commits = git("rev-list", "--reverse", *bornes).decode().splitlines()
    vus = set()
    for cle in [c for c in commits if c != apres] + [apres]:
        try:
            controle(cle, vus, cle == apres)
            verifier_fiches(cle)
        except ValueError as exc:
            raise ValueError(f"{ref} · {cle[:12]} · {exc}") from exc
    print(f"{ref} · {len(commits)} commits examinés · destination {apres[:12]}")


def push():
    for ligne in sys.stdin:
        if ligne.strip():
            _, local, ref, distant = ligne.split()
            if ref.startswith("refs/heads/"):
                intervalle(distant, local, ref)


def installer():
    """Installer uniquement dans la copie demandée. Respecter les hooks déjà en place."""
    if subprocess.run(["git", "config", "--get", "core.hooksPath"], capture_output=True).returncode != 1:
        raise ValueError("core.hooksPath est configuré. Conserver les hooks existants et chaîner les contrôles manuellement.")
    dossier = Path(git("rev-parse", "--git-path", "hooks").decode().strip()).resolve()
    commun = Path(git("rev-parse", "--git-common-dir").decode().strip()).resolve()
    if dossier != commun / "hooks":
        raise ValueError("Emplacement des hooks personnalisé. Aucun changement.")
    fichiers = {}
    for nom, action in HOOKS.items():
        p = dossier / nom
        contenu = ('#!/bin/sh\n# Tycoon · contrôles du dépôt\n'
                   'if command -v python >/dev/null 2>&1; then py=python; else py=python3; fi\n'
                   f'exec "$py" -I -S -B IDLE_GAME_FACTORY/usine/garde_git.py {action}\n').encode()
        if p.is_symlink() or (p.exists() and p.read_bytes() != contenu):
            raise ValueError(f"Hook existant conservé · {nom}. Aucun remplacement.")
        fichiers[p] = contenu
    dossier.mkdir(exist_ok=True)
    for p, contenu in fichiers.items():
        if not p.exists():
            with p.open("xb") as f:
                f.write(contenu)
        p.chmod(0o755)
    print("Contrôles locaux installés · pre-commit, pre-merge-commit, pre-push")


def destination(distant, branche, *, tycoon=False):
    if distant not in git("remote").decode().splitlines() or distant.startswith("-"):
        raise ValueError("Dépôt distant inconnu")
    lecture = git("remote", "get-url", "--all", distant)
    if git("remote", "get-url", "--push", "--all", distant) != lecture or len(lecture.splitlines()) != 1:
        raise ValueError("Destinations de lecture et d’écriture distinctes. Confirmer chaque destination séparément.")
    if tycoon and not re.fullmatch(
            r"(?:https://github\.com/|git@github\.com:|ssh://git@github\.com/)Flombt/tycoon(?:\.git)?/?",
            lecture.decode().strip(), re.I):
        raise ValueError("La destination attendue est Flombt/tycoon sur GitHub.")
    ref = "refs/heads/" + branche
    git("check-ref-format", ref)
    lignes = git("ls-remote", "--refs", distant, ref).decode().splitlines()
    if len(lignes) != 1 or not lignes[0].endswith("\t" + ref) or not OID.fullmatch(lignes[0].split("\t")[0]):
        raise ValueError(f"Révision distante différente ou absente · {distant}/{branche}")
    return lignes[0].split("\t")[0]


def confirmer(distant, branche, attendu):
    cible = revision(attendu)
    if destination(distant, branche) != cible:
        raise ValueError(f"Révision distante différente ou absente · {distant}/{branche} · attendu {cible}")
    print(f"Révision confirmée · {distant}/{branche} · {cible}")


TACHES = "IDLE_GAME_FACTORY/validation/equipe/taches/"


def ancetre(origine, cible):
    return subprocess.run(["git", "merge-base", "--is-ancestor", origine, cible],
                          capture_output=True, timeout=30).returncode == 0


def fiche(identifiant, commit):
    """Lire les preuves dans Git. Une fiche seule ne prouve aucune réalisation."""
    if not re.fullmatch(r"[a-z0-9]+(?:-[a-z0-9]+)*", identifiant):
        raise ValueError("Identifiant de tâche invalide")
    chemin = TACHES + identifiant + ".json"
    try:
        info = json.loads(git("show", commit + ":" + chemin))
    except ValueError as exc:
        raise ValueError(f"Tâche absente ou illisible · {identifiant}") from exc
    if not isinstance(info, dict) or not all(isinstance(info.get(k), str) and info[k].strip()
                                             for k in ("titre", "controle")):
        raise ValueError(f"Titre et contrôle requis · {identifiant}")
    fichiers = info.get("livrables")
    if (not isinstance(fichiers, list) or not fichiers
            or not all(isinstance(f, str) and f and not f.startswith(TACHES) for f in fichiers)
            or len(set(fichiers)) != len(fichiers)):
        raise ValueError(f"Livrables absents ou répétés · {identifiant}")
    # Une reprise peut documenter un commit antérieur déjà publié.
    origine = info.get("origine", commit)
    if not isinstance(origine, str) or not OID.fullmatch(origine) or not ancetre(origine, commit):
        raise ValueError(f"Origine de tâche hors historique · {identifiant}")
    modifies = git("diff-tree", "--root", "--diff-merges=first-parent", "--no-commit-id",
                   "--name-only", "--no-renames",
                   "--diff-filter=AM", "-r", "-z", origine).decode().split("\0")
    absents = sorted(set(fichiers) - set(modifies))
    if absents:
        raise ValueError(f"Livrables non réalisés dans {origine[:12]} · {', '.join(absents)}")
    return origine, fichiers


def verifier_fiches(commit):
    changements = git("diff-tree", "--root", "--diff-merges=first-parent", "--no-commit-id",
                      "--name-only", "--no-renames",
                      "--diff-filter=AM", "-r", "-z", commit, "--", TACHES).decode().split("\0")
    for nom in changements:
        if nom.endswith(".json"):
            fiche(nom[len(TACHES):-5], commit)


def tache(identifiant, attendu, publiee=False, branche="main"):
    cible = revision(attendu)
    origine, fichiers = fiche(identifiant, cible)
    print(f"Tâche vérifiée · {identifiant} · fiche {cible} · réalisation {origine} · {len(fichiers)} livrables")
    if not publiee:
        print("Contrôle local uniquement · publication non vérifiée")
        return
    sommet = destination("origin", branche, tycoon=True)
    if not ancetre(cible, sommet):
        raise ValueError(f"Tâche non confirmée sur origin/{branche}. Actualiser l’historique et vérifier la branche.")
    print(f"Publication confirmée · Flombt/tycoon · {branche} · {sommet}")
    if sommet != cible:
        print("La branche a avancé depuis la publication.")


def main():
    for s in (sys.stdout, sys.stderr):
        if hasattr(s, "reconfigure"):
            s.reconfigure(encoding="utf-8")
    a = argparse.ArgumentParser(description=__doc__)
    choix = a.add_subparsers(dest="action", required=True)
    for nom in ("installer", "commit", "push"):
        choix.add_parser(nom)
    q = choix.add_parser("revision")
    q.add_argument("cible", nargs="?", default="HEAD")
    q.add_argument("--depuis")
    q = choix.add_parser("confirmer")
    q.add_argument("distant", nargs="?", default="origin")
    q.add_argument("branche", nargs="?", default="main")
    q.add_argument("attendu", nargs="?", default="HEAD")
    q = choix.add_parser("tache", help="Vérifier une fiche et ses livrables à la révision de la fiche")
    q.add_argument("identifiant")
    q.add_argument("--revision", default="HEAD")
    q.add_argument("--publiee", action="store_true")
    q.add_argument("--branche", default="main")
    o = a.parse_args()
    try:
        if Path.cwd().resolve() != RACINE or not (RACINE / ".git").exists():
            raise ValueError("Lancer depuis la racine d’un clone Git du kit.")
        if o.action == "installer":
            installer()
        elif o.action == "commit":
            commit()
        elif o.action == "push":
            push()
        elif o.action == "tache":
            tache(o.identifiant, o.revision, o.publiee, o.branche)
        elif o.action == "confirmer":
            confirmer(o.distant, o.branche, o.attendu)
        else:
            cible = revision(o.cible)
            if o.depuis:
                avant = revision(o.depuis) if o.depuis.strip("0") else "0" * len(cible)
                intervalle(avant, cible, "revue")
            else:
                print(f"{cible} · {controle(cible, set(), True)} fichiers vérifiés")
    except (OSError, ValueError, subprocess.SubprocessError) as e:
        print(f"REFUS · {e}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
