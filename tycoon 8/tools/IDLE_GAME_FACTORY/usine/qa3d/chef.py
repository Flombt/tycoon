"""Chef qualité 3D. Regroupement en mémoire, sans modifier les observations.

Le pilote vérifie la provenance des rapports et des images avant cet appel.
La fusion ne peut pas prouver l'exécution d'un script à partir d'une liste vide.
"""
from copy import deepcopy
from math import isfinite


GRAVITES = ("BLOQUANT", "IMPORTANT", "MINEUR")
SCRIPTS = ("geometrie", "collisions", "compatibilite")
DOUTE = "à vérifier"


def _valider(ligne, niveaux, visuel):
    if not isinstance(ligne, dict) or type(ligne.get("level")) is not int or ligne["level"] not in niveaux:
        raise ValueError("Anomalie sans niveau attendu")
    for cle in ("id", "code", "object", "problem", "measure", "correction"):
        if not isinstance(ligne.get(cle), str) or not ligne[cle].strip():
            raise ValueError(f"Anomalie N{ligne['level']} sans champ {cle}")
    ident = ligne["id"]
    if ligne.get("severity") not in GRAVITES:
        raise ValueError(f"Gravité inconnue · {ident}")
    if ligne.get("agent") not in (("vision",) if visuel else SCRIPTS):
        raise ValueError(f"Origine inconnue · {ident}")
    statuts = ("observé", "vu", "mesuré", DOUTE) if visuel else ("mesuré", DOUTE)
    if ligne.get("status") not in statuts:
        raise ValueError(f"Statut inconnu · {ident}")
    image = ligne.get("image", "")
    if not isinstance(image, str) or (visuel and not image.strip()):
        raise ValueError(f"Image de contrôle manquante · {ident}")
    p = ligne.get("position")
    if visuel and p is None:
        return
    if not isinstance(p, (list, tuple)) or len(p) != 3 or not all(
            type(x) in (int, float) and isfinite(x) for x in p):
        raise ValueError(f"Coordonnées invalides · {ident}")


def _cle(ligne):
    # Ne pas confondre deux angles d'une terrasse ni deux variantes d'un modèle.
    # Sans coordonnées, seul un doublon sur la même image est certain.
    p = ligne.get("position")
    lieu = tuple(round(v, 6) for v in p) if p is not None else (ligne["image"], ligne["problem"])
    return ligne["level"], ligne["code"], ligne["object"].strip(), lieu


def _resumer(groupe):
    # Une opinion sur une mesure reste consultable, sans pouvoir annuler le
    # signal, modifier sa gravité ou remplacer sa localisation.
    scripts = [x for x in groupe if x["agent"] != "vision"]
    autorite = scripts or groupe
    principal = min(autorite, key=lambda x: (GRAVITES.index(x["severity"]), x["status"] == DOUTE, x["id"]))
    resultat = deepcopy(principal)
    # Le doute subsiste même si la position et la gravité sont fixées par le script.
    if any(x["status"] == DOUTE for x in groupe):
        resultat["status"] = DOUTE
    resultat["image"] = principal.get("image") or next((x["image"] for x in groupe if x.get("image")), "")
    resultat["source_ids"] = [x["id"] for x in groupe]
    resultat["preuves"] = [deepcopy(x) for x in groupe if x is not principal]
    return resultat


def fusionner(issues, vision, niveaux):
    """Décider sur les anomalies des trois scripts et la relecture des vues.

    Chaque niveau exige une revue explicite avec note. Une ligne visuelle
    peut référencer la mesure correspondante par related_id du même niveau.
    Une alerte bloquante suffit pour rejeter. Un point important, un doute
    ou une revue incomplète empêche la validation. Un défaut mineur confirmé
    reste dans le rapport même si le modèle est validé.
    """
    attendus = list(niveaux)
    if not attendus or any(type(n) is not int or n < 1 for n in attendus) or len(set(attendus)) != len(attendus):
        raise ValueError("Niveaux attendus absents, invalides ou dupliqués")
    if vision is None:
        vision = {"levels": {}, "issues": []}
    if not isinstance(vision, dict) or not isinstance(vision.get("levels"), dict) or not isinstance(vision.get("issues"), list):
        raise ValueError("Rapport visuel incomplet")
    revues = vision["levels"]
    if set(revues) - {str(n) for n in attendus}:
        raise ValueError("Relecture d'un niveau inattendu")
    manquants = sorted(n for n in attendus if str(n) not in revues)
    reserves = []
    for cle, revue in revues.items():
        if not isinstance(revue, dict) or revue.get("status") not in ("vu", DOUTE):
            raise ValueError(f"Statut de relecture invalide · N{cle}")
        if revue["status"] == DOUTE or not isinstance(revue.get("note"), str) or not revue["note"].strip():
            reserves.append(int(cle))

    groupes, mesures, identifiants = {}, {}, set()
    for visuel, lot in ((False, issues), (True, vision["issues"])):
        for ligne in lot:
            _valider(ligne, attendus, visuel)
            ident = ligne["id"]
            if ident in identifiants:
                raise ValueError(f"Identifiant dupliqué · {ident}")
            identifiants.add(ident)
            cle = _cle(ligne)
            reference = ligne.get("related_id")
            if reference:
                if not visuel or reference not in mesures or mesures[reference][0] != ligne["level"]:
                    raise ValueError(f"Renvoi vers une mesure absente ou d'un autre niveau · {ident}")
                cle = mesures[reference]
            if not visuel:
                mesures[ident] = cle
            groupes.setdefault(cle, []).append(ligne)

    lignes = [_resumer(groupe) for groupe in groupes.values()]
    lignes.sort(key=lambda x: (GRAVITES.index(x["severity"]), x["level"], x["id"]))
    comptes = {g: sum(x["severity"] == g for x in lignes) for g in GRAVITES}
    doutes = [x["id"] for x in lignes if x["status"] == DOUTE]
    if comptes["BLOQUANT"]:
        verdict = "REJETÉ"
    elif comptes["IMPORTANT"] or doutes or manquants or reserves:
        verdict = "À CORRIGER"
    else:
        verdict = "VALIDÉ"
    return dict(verdict=verdict, counts=comptes, issues=lignes, missing_levels=manquants,
                pending_levels=sorted(reserves), pending_issues=doutes,
                deduplicated=len(identifiants) - len(lignes), reviews=deepcopy(revues))
