"""Préparer et mesurer des paires d'essais de création sur un seul prompt."""
import argparse
import hashlib
import json
import math
from pathlib import Path
import re
import statistics
import subprocess

from .commun import IDLE, USINE, dire, ecrire, lire


CAS = USINE / "validation/premier-prompt/cas.json"
VERSIONS = ("reference", "candidate")
ETATS = ("reussi", "echec", "non_teste")
LIEN = "https://github.com/Flombt/tycoon"


def texte(x):
    return isinstance(x, str) and bool(x.strip())


def nombre(x):
    try:
        return type(x) in (int, float) and math.isfinite(x) and x >= 0
    except OverflowError:
        return False


def identifiant(x):
    return isinstance(x, str) and re.fullmatch(r"[a-z0-9]+(?:-[a-z0-9]+)*", x)


def sha(x):
    return isinstance(x, str) and re.fullmatch(r"[0-9a-f]{40}|[0-9a-f]{64}", x)


def conditions(modele, reflexion, environnement, budget_minutes):
    if not all(texte(x) for x in (modele, reflexion, environnement)):
        raise ValueError("Renseigner le modèle, la réflexion et l'environnement d'essai.")
    if not nombre(budget_minutes) or budget_minutes < 1:
        raise ValueError("Le budget doit être d'au moins une minute.")
    return dict(modele=modele.strip(), reflexion=reflexion.strip(),
                environnement=environnement.strip(), budget_s=budget_minutes * 60)


def git(*args, depot=IDLE):
    r = subprocess.run(["git", "-C", str(depot), *args],
                       capture_output=True, encoding="utf-8", errors="replace")
    if r.returncode:
        raise ValueError(r.stderr.strip() or f"Git a refusé la commande {args[0]}.")
    return r.stdout.strip()


def revision(ref, depot=IDLE):
    return git("rev-parse", "--verify", "--end-of-options", ref + "^{commit}", depot=depot)


def empreinte(contenu):
    return hashlib.sha256(contenu).hexdigest()


def prompt(cas):
    return (f"{cas['idee'].strip()}\n\n"
            f"Utilise la copie de {LIEN} ouverte dans cette session. "
            "Livre le jeu Windows jouable depuis cette copie.\n")


def valider_plan(plan):
    if not isinstance(plan, dict) or type(plan.get("schema")) is not int or plan["schema"] != 1:
        raise ValueError("Format de plan inconnu.")
    versions = plan.get("versions")
    if not isinstance(versions, dict) or set(versions) != set(VERSIONS) or not all(map(sha, versions.values())):
        raise ValueError("Le plan doit épingler les deux révisions Git.")
    cadre = plan.get("conditions")
    if (not isinstance(cadre, dict)
            or not all(texte(cadre.get(k)) for k in ("modele", "reflexion", "environnement"))
            or not nombre(cadre.get("budget_s")) or cadre["budget_s"] < 60):
        raise ValueError("Conditions de comparaison incomplètes.")
    cas = plan.get("cas")
    if not isinstance(cas, list) or not cas:
        raise ValueError("Le plan doit contenir au moins un thème.")
    vus = set()
    for c in cas:
        if not isinstance(c, dict) or not identifiant(c.get("id")) or c["id"] in vus:
            raise ValueError("Identifiant de thème invalide ou dupliqué.")
        vus.add(c["id"])
        if (not all(texte(c.get(k)) for k in ("titre", "idee", "decision"))
                or c.get("prompt_sha256") != empreinte(prompt(c).encode("utf-8"))):
            raise ValueError(f"{c['id']} · thème, décision ou prompt incomplet.")
        controles = c.get("controles")
        if not isinstance(controles, dict) or len(controles) != 2 or not all(
                identifiant(k) and texte(v) for k, v in controles.items()):
            raise ValueError(f"{c['id']} · exactement deux contrôles identifiés sont attendus.")


def observation():
    return dict(etat="non_teste", preuve="")


def fiche(plan, version, cas):
    return dict(
        commit=plan["versions"][version], conditions=plan["conditions"],
        prompt_sha256=cas["prompt_sha256"], duree_s=None, relances=None,
        journal="", cause_echec="", lancement=observation(),
        decision=dict(observation(), seconde=None, action="", effet=""),
        rendu=dict(observation(), progression="", constat=""),
        controles={ident: observation() for ident in cas["controles"]},
    )


def preparer(sortie, reference, candidate, cadre, choix=(), depot=IDLE):
    versions = dict(reference=revision(reference, depot), candidate=revision(candidate, depot))
    catalogue = lire(CAS)
    inconnus = set(choix) - {c["id"] for c in catalogue}
    if inconnus:
        raise ValueError("Thèmes inconnus · " + ", ".join(sorted(inconnus)))
    cas = [dict(c, prompt_sha256=empreinte(prompt(c).encode("utf-8")))
           for c in catalogue if not choix or c["id"] in choix]
    plan = dict(schema=1, versions=versions, conditions=cadre, cas=cas)
    valider_plan(plan)
    sortie = Path(sortie).resolve()
    sortie.mkdir(parents=True, exist_ok=False)
    for version in VERSIONS:
        for c in cas:
            dossier = sortie / version / c["id"]
            ecrire(dossier / "resultat.json", fiche(plan, version, c))
            (dossier / "prompt.txt").write_bytes(prompt(c).encode("utf-8"))
    ecrire(sortie / "plan.json", plan)
    return plan


def charger(dossier):
    plan = lire(Path(dossier) / "plan.json")
    valider_plan(plan)
    return plan


def copier(dossier, version, cas, depot=IDLE):
    plan = charger(dossier)
    if version not in VERSIONS or cas not in {c["id"] for c in plan["cas"]}:
        raise ValueError("Version ou thème absent du plan.")
    dest = Path(dossier).resolve() / version / cas / "projet"
    if dest.exists():
        raise ValueError(f"Un projet existe déjà dans {dest}.")
    commit = plan["versions"][version]
    revision(commit, depot)
    # Chaque essai dispose de sa propre racine Git et de ses propres objets.
    git("clone", "--no-checkout", "--no-tags", "--no-hardlinks", "--", str(Path(depot).resolve()), str(dest), depot=depot)
    git("checkout", "--detach", commit, depot=dest)
    git("remote", "remove", "origin", depot=dest)
    if revision("HEAD", dest) != commit:
        raise ValueError(f"Révision inattendue dans {dest}.")
    return dest


def preuve(dossier, chemin):
    if not texte(chemin) or "\\" in chemin or ":" in chemin:
        return False
    p = Path(chemin)
    if p.is_absolute() or ".." in p.parts:
        return False
    try:
        cible = (dossier / p).resolve()
        return cible.is_relative_to(dossier.resolve()) and cible.is_file() and cible.stat().st_size > 0
    except (OSError, ValueError):
        return False


def verifier_observation(dossier, nom, resultat):
    if not isinstance(resultat, dict) or resultat.get("etat") not in ETATS:
        return f"{nom} · statut invalide"
    if resultat["etat"] != "non_teste" and not preuve(dossier, resultat.get("preuve")):
        return f"{nom} · preuve locale manquante ou vide"
    return None


def empreinte_vue_portrait(dossier, chemin):
    """Lire les blocs PNG et identifier les données visuelles, indépendamment du nom du fichier."""
    from zlib import crc32

    if not preuve(dossier, chemin):
        return None
    try:
        image = (dossier / chemin).read_bytes()
    except OSError:
        return None
    if image[:16] != b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR":
        return None
    largeur = int.from_bytes(image[16:20], "big")
    hauteur = int.from_bytes(image[20:24], "big")
    if not 0 < largeur < hauteur:
        return None
    position = 8
    donnees = []
    while position + 12 <= len(image):
        longueur = int.from_bytes(image[position:position + 4], "big")
        fin = position + 8 + longueur
        if fin + 4 > len(image):
            return None
        bloc = image[position + 4:fin]
        if crc32(bloc) != int.from_bytes(image[fin:fin + 4], "big"):
            return None
        if bloc[:4] == b"IDAT" and longueur:
            donnees.append(bloc[4:])
        if bloc[:4] == b"IEND":
            if longueur or fin + 4 != len(image) or not donnees:
                return None
            return empreinte(image[16:29] + b"".join(donnees))
        position = fin + 4
    return None


def verdict(etat, motifs=(), duree_s=None):
    return dict(etat=etat, motifs=list(motifs), duree_s=duree_s)


def evaluer(dossier, plan, version, cas):
    try:
        resultat = lire(dossier / "resultat.json")
        contenu = (dossier / "prompt.txt").read_bytes()
    except (OSError, ValueError) as err:
        return verdict("incomplet", [str(err)])
    if not isinstance(resultat, dict):
        return verdict("incomplet", ["Résultat JSON invalide."])
    meta = fiche(plan, version, cas)
    ecarts = [k for k in ("commit", "conditions", "prompt_sha256") if meta[k] != resultat.get(k)]
    if empreinte(contenu) != cas["prompt_sha256"]:
        ecarts.append("contenu du prompt")
    projet = dossier / "projet"
    if projet.exists():
        try:
            racine = Path(git("rev-parse", "--show-toplevel", depot=projet))
            if racine.resolve() != projet.resolve():
                ecarts.append("racine de la copie Git")
            elif revision("HEAD", projet) != meta["commit"]:
                ecarts.append("révision de la copie Git")
        except (OSError, ValueError):
            ecarts.append("copie Git inaccessible")
    if ecarts:
        return verdict("non_comparable", ["Écart aux conditions prévues · " + ", ".join(ecarts)])

    duree, relances = resultat.get("duree_s"), resultat.get("relances")
    erreurs, echecs, attentes = [], [], []
    if not nombre(duree):
        erreurs.append("Durée réelle manquante ou invalide.")
    elif duree > plan["conditions"]["budget_s"]:
        echecs.append("Budget dépassé.")
    if type(relances) is not int or relances < 0:
        erreurs.append("Nombre de messages de correction manquant ou invalide.")
    elif relances:
        echecs.append(f"{relances} message(s) de correction.")
    if not preuve(dossier, resultat.get("journal")):
        erreurs.append("Journal de durée et de relances manquant ou vide.")

    controles = resultat.get("controles")
    if not isinstance(controles, dict) or set(controles) != set(cas["controles"]):
        erreurs.append("Les deux contrôles prévus doivent figurer dans le résultat.")
        controles = {}
    decision = resultat.get("decision")
    lancement = resultat.get("lancement")
    rendu = resultat.get("rendu")
    for nom, element in [("Lancement Windows", lancement), ("Décision thématique", decision),
                         ("Finition visuelle", rendu), *controles.items()]:
        erreur = verifier_observation(dossier, nom, element)
        if erreur:
            erreurs.append(erreur)
        elif element["etat"] == "echec":
            echecs.append(f"{nom} · échec.")
        elif element["etat"] == "non_teste":
            attentes.append(f"{nom} · non testé.")

    if isinstance(decision, dict) and decision.get("etat") == "reussi":
        if not nombre(decision.get("seconde")) or not all(texte(decision.get(k)) for k in ("action", "effet")):
            erreurs.append("Décision · seconde, action et effet observé requis.")
        elif decision["seconde"] > 60:
            echecs.append("Première décision après 60 secondes.")
        if isinstance(lancement, dict) and lancement.get("etat") != "reussi":
            erreurs.append("Le lancement Windows doit être observé pour compter la décision.")
    if isinstance(rendu, dict) and rendu.get("etat") in ("reussi", "echec"):
        accueil = empreinte_vue_portrait(dossier, rendu.get("preuve"))
        if not texte(rendu.get("constat")) or not accueil:
            erreurs.append("Finition visuelle · une capture PNG d’accueil en portrait et un constat sont requis.")
        if rendu["etat"] == "reussi":
            progression = empreinte_vue_portrait(dossier, rendu.get("progression"))
            if not progression or progression == accueil:
                erreurs.append("Finition visuelle · fournir une vue distincte en progression.")
            if not isinstance(lancement, dict) or lancement.get("etat") != "reussi":
                erreurs.append("La finition se juge dans le lecteur Windows livré.")
    if echecs and not texte(resultat.get("cause_echec")):
        erreurs.append("Indiquer la cause de l'échec.")
    if erreurs:
        return verdict("incomplet", erreurs + attentes)
    if echecs:
        return verdict("echec", echecs + [resultat["cause_echec"].strip()], duree)
    if attentes:
        return verdict("incomplet", attentes)
    return verdict("reussi", duree_s=duree)


def comparer(dossier):
    dossier = Path(dossier).resolve()
    plan = charger(dossier)
    lignes = [dict(id=c["id"], **{v: evaluer(dossier / v / c["id"], plan, v, c)
                                 for v in VERSIONS}) for c in plan["cas"]]
    evalues = [l for l in lignes if all(l[v]["etat"] in ("reussi", "echec") for v in VERSIONS)]
    bilan = dict(versions=plan["versions"], conditions=plan["conditions"], paires_evaluees=len(evalues),
                 paires_prevues=len(lignes), cas=lignes, indicateurs=None)
    if len(evalues) == len(lignes):
        mesures = {}
        for v in VERSIONS:
            reussites = sum(l[v]["etat"] == "reussi" for l in lignes)
            mesures[v] = dict(reussites=reussites, taux=reussites / len(lignes),
                              duree_mediane_s=statistics.median(l[v]["duree_s"] for l in lignes))
        ref, cand = (mesures[v] for v in VERSIONS)
        mesures["gain_points"] = 100 * (cand["taux"] - ref["taux"])
        mesures["ratio_taux"] = cand["taux"] / ref["taux"] if ref["taux"] else None
        bilan["indicateurs"] = mesures
    return bilan


def afficher(bilan):
    for ligne in bilan["cas"]:
        for v in VERSIONS:
            r = ligne[v]
            detail = " · ".join(r["motifs"])
            dire(f"{ligne['id']} · {v} · {r['etat']}" + (f" · {detail}" if detail else ""))
    n, total = bilan["paires_evaluees"], bilan["paires_prevues"]
    dire(f"Paires évaluées · {n}/{total}")
    m = bilan["indicateurs"]
    if m is None:
        dire("Les taux seront calculés quand toutes les paires seront évaluables.")
        return
    for v in VERSIONS:
        r = m[v]
        dire(f"{v} · {r['reussites']}/{total} ({r['taux']:.1%}) · durée médiane {r['duree_mediane_s']:.0f} s")
    dire(f"Écart candidat moins référence · {m['gain_points']:+.1f} points")
    if m["ratio_taux"] is not None:
        dire(f"Rapport des taux · ×{m['ratio_taux']:.2f}")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    cmd = parser.add_subparsers(dest="action", required=True)
    p = cmd.add_parser("preparer", help="créer le plan, les prompts et les fiches d'essai")
    for nom in ("reference", "candidate", "modele", "reflexion", "environnement"):
        p.add_argument("--" + nom, required=True)
    p.add_argument("--budget-minutes", required=True, type=int)
    p.add_argument("--sortie", required=True, type=Path)
    p.add_argument("--cas", action="append", default=[], help="limiter le plan aux thèmes indiqués")
    p = cmd.add_parser("copier", help="préparer un clone indépendant pour ouvrir une session")
    p.add_argument("dossier", type=Path)
    p.add_argument("version", choices=VERSIONS)
    p.add_argument("cas")
    p = cmd.add_parser("comparer", help="lire les résultats et calculer les indicateurs")
    p.add_argument("dossier", type=Path)
    p.add_argument("--json", action="store_true")
    args = parser.parse_args(argv)
    try:
        if args.action == "preparer":
            cadre = conditions(args.modele, args.reflexion, args.environnement, args.budget_minutes)
            plan = preparer(args.sortie, args.reference, args.candidate, cadre, args.cas)
            dire(f"{len(plan['cas'])} paires préparées · {args.sortie.resolve() / 'plan.json'}")
        elif args.action == "copier":
            dire(copier(args.dossier, args.version, args.cas))
        else:
            bilan = comparer(args.dossier)
            if args.json:
                dire(json.dumps(bilan, ensure_ascii=False, indent=2))
            else:
                afficher(bilan)
            return 0 if bilan["indicateurs"] is not None else 2
    except (OSError, ValueError) as err:
        dire(f"Comparaison à vérifier · {err}")
        return 2
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
