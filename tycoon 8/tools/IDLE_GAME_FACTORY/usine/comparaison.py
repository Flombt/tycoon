"""Préparer et mesurer des paires d'essais de création sur un seul prompt."""
import argparse
import hashlib
import json
import math
from pathlib import Path
import re
import statistics
import struct
import subprocess
import zlib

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


# Captures du lecteur et des comparatifs. La CI doit pouvoir les lire sous Python -I -S.
_LIMITE_PNG = 48 * 1024 * 1024
_VUES = {}  # Empreintes du contenu vers celles des pixels, sans retenir les images en mémoire.
_BLOCS_RENDU = frozenset(b"IHDR PLTE IDAT IEND tRNS sBIT bKGD pHYs oFFs sRGB gAMA cHRM iCCP cICP mDCV cLLI".split())


def _defiltrer(filtre, ligne, dessus, pas):
    """Inverser le prédicteur PNG sur les octets, avant de consulter la palette."""
    if filtre == 0:
        return
    if filtre == 1:  # Sub
        for i in range(pas, len(ligne)):
            ligne[i] = (ligne[i] + ligne[i - pas]) & 255
    elif filtre == 2:  # Up
        for i in range(len(ligne)):
            ligne[i] = (ligne[i] + dessus[i]) & 255
    elif filtre == 3:  # Average
        for i in range(len(ligne)):
            gauche = ligne[i - pas] if i >= pas else 0
            ligne[i] = (ligne[i] + (gauche + dessus[i]) // 2) & 255
    elif filtre == 4:  # Paeth
        for i in range(len(ligne)):
            a = ligne[i - pas] if i >= pas else 0
            b = dessus[i]
            c = dessus[i - pas] if i >= pas else 0
            da, db, dc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
            pred = a if da <= db and da <= dc else b if db <= dc else c
            ligne[i] = (ligne[i] + pred) & 255
    else:
        raise ValueError("Filtre PNG inconnu")


def _donnees_png(image, mode, canaux, bits, attendu, copie=None):
    """Exiger des blocs intacts et borner le flux décompressé au nombre de lignes annoncé."""
    flux = zlib.decompressobj()
    lignes = bytearray()
    palette = alpha = None
    debut = fin = False
    pos = 8
    while pos + 12 <= len(image):
        n = int.from_bytes(image[pos:pos + 4], "big")
        nom = image[pos + 4:pos + 8]
        bout = pos + 8 + n
        if (bout + 4 > len(image) or not nom.isalpha() or not nom[2:3].isupper()
                or zlib.crc32(memoryview(image)[pos + 4:bout]) != int.from_bytes(image[bout:bout + 4], "big")):
            return None
        bloc = memoryview(image)[pos + 8:bout]
        if copie is not None and nom in _BLOCS_RENDU:
            copie.extend(memoryview(image)[pos:bout + 4])
        pos = bout + 4
        if nom == b"IDAT":
            if fin or mode == 3 and palette is None:
                return None
            debut = True
            lignes.extend(flux.decompress(bloc, attendu + 1 - len(lignes)))
            if len(lignes) > attendu or flux.unused_data or flux.unconsumed_tail:
                return None
            continue
        if debut:
            fin = True
        if nom == b"IEND":
            if n or pos != len(image) or not flux.eof or len(lignes) != attendu:
                return None
            return lignes, palette, alpha
        if nom == b"IHDR" and pos == 33:
            continue
        if nom == b"PLTE":
            if (debut or palette is not None or alpha is not None or mode in (0, 4)
                    or not 0 < n <= 768 or n % 3 or mode == 3 and n // 3 > 1 << bits):
                return None
            palette = bytes(bloc)
        elif nom == b"tRNS":
            if (debut or alpha is not None or mode in (4, 6)
                    or mode == 3 and (not palette or not 0 < n <= len(palette) // 3)
                    or mode != 3 and (n != 2 * canaux or any(bloc[::2]) or max(bloc[1::2]) >= 1 << bits)):
                return None
            alpha = bytes(bloc) if mode == 3 else bytes(bloc[1::2])
        elif nom in (b"acTL", b"fcTL", b"fdAT") or nom[:1].isupper():
            return None  # animation, second en-tête ou bloc critique inconnu
    return None


def _pixels_png(image, observer=None, *, portrait=True, copie=None):
    """PNG fixe non entrelacé, huit bits par canal ou gris et indices sur 1, 2 ou 4 bits."""
    if len(image) < 33 or image[:16] != b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR":
        return None
    largeur, hauteur, bits, mode, compression, filtre, entrelace = struct.unpack(">IIBBBBB", image[16:29])
    canaux = {0: 1, 2: 3, 3: 1, 4: 2, 6: 4}.get(mode)
    if (not 0 < largeur <= 8192 or not 0 < hauteur <= 8192 or (portrait and largeur >= hauteur)
            or largeur * hauteur > _LIMITE_PNG // 4
            or not canaux or compression or filtre or entrelace
            or bits != 8 and not (bits in (1, 2, 4) and mode in (0, 3))):
        return None
    taille = (largeur * canaux * bits + 7) // 8
    attendu = hauteur * (taille + 1)
    donnees = _donnees_png(image, mode, canaux, bits, attendu, copie)
    if donnees is None:
        return None
    lignes, palette, alpha = donnees

    # L'identité porte sur la taille et les lignes RGBA, sans métadonnées ni compression.
    if mode == 3:
        opacites = (alpha or b"").ljust(len(palette) // 3, b"\xff")
        table = [palette[3 * i:3 * i + 3] + bytes([a]) for i, a in enumerate(opacites)]
    if mode == 0:
        table = [bytes([i * 255 // ((1 << bits) - 1)]) * 3 + (b"\0" if alpha == bytes([i]) else b"\xff")
                 for i in range(1 << bits)]
    h = hashlib.sha256(image[16:24])
    dessus = bytes(taille)
    for pos in range(0, attendu, taille + 1):
        ligne = lignes[pos + 1:pos + 1 + taille]
        _defiltrer(lignes[pos], ligne, dessus, canaux)
        dessus = ligne
        if mode in (0, 3):
            if bits < 8:
                # Ignorer les bits de bourrage à droite de la dernière colonne.
                ligne = [(ligne[i // 8] >> (8 - bits - i % 8)) & ((1 << bits) - 1)
                         for i in range(0, largeur * bits, bits)]
            if max(ligne) >= len(table):
                return None
            rgba = b"".join(table[i] for i in ligne)
        elif mode == 6:
            rgba = ligne
        else:
            rgba = bytearray(b"\xff") * (largeur * 4)
            if mode == 4:
                rgba[0::4] = rgba[1::4] = rgba[2::4] = ligne[::2]
                rgba[3::4] = ligne[1::2]
            else:
                for canal in range(3):
                    rgba[canal::4] = ligne[canal::3]
                if alpha:
                    for i in range(largeur):
                        if ligne[3 * i:3 * i + 3] == alpha:
                            rgba[4 * i + 3] = 0
        # Conserver même les plus petites différences visibles. Sous un alpha nul,
        # la couleur cachée n'est pas une nouvelle preuve de jeu.
        if (mode in (4, 6) or alpha) and 0 in rgba[3::4]:
            rgba = bytearray(rgba)
            for i in range(3, len(rgba), 4):
                if not rgba[i]:
                    rgba[i - 3:i] = bytes(3)
        h.update(rgba)
        if observer is not None:
            observer(largeur, hauteur, pos // (taille + 1), rgba)
    return h.hexdigest()


def partager_png(source, destination):
    """Copie neuve sans champs descriptifs. Garder les couleurs et les pixels, sans réencodage."""
    if destination.suffix.lower() != ".png":
        raise ValueError("La copie doit porter l’extension .png.")
    if not source.is_file() or source.stat().st_size > _LIMITE_PNG:
        raise ValueError("Un fichier PNG de 48 Mio au plus est attendu.")
    image = source.read_bytes()
    copie = bytearray(image[:8])
    try:
        avant = _pixels_png(image, portrait=False, copie=copie)
        if not avant or avant != _pixels_png(bytes(copie), portrait=False):
            raise ValueError("PNG fixe illisible, non pris en charge ou pixels différents.")
    except zlib.error as err:
        raise ValueError("Flux PNG invalide.") from err
    with destination.open("xb") as fichier:
        fichier.write(copie)
    return avant


def empreinte_vue_portrait(dossier, chemin, *, observer=None):
    """Comparer les pixels décodés des captures PNG portrait, même après réencodage."""
    if not preuve(dossier, chemin):
        return None
    try:
        fichier = dossier / chemin
        if fichier.stat().st_size > _LIMITE_PNG:
            return None
        image = fichier.read_bytes()
        cle = empreinte(image)
        if observer is None and (connue := _VUES.get(cle)) is not None:
            return connue
        resultat = _pixels_png(image, observer)
        if resultat is not None:
            if len(_VUES) >= 128:
                _VUES.clear()
            _VUES[cle] = resultat
        return resultat
    except (OSError, ValueError, zlib.error):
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
    p = cmd.add_parser("partager-png", help="copier une vue sans texte ni EXIF et vérifier les pixels")
    p.add_argument("source", type=Path)
    p.add_argument("destination", type=Path)
    args = parser.parse_args(argv)
    try:
        if args.action == "preparer":
            cadre = conditions(args.modele, args.reflexion, args.environnement, args.budget_minutes)
            plan = preparer(args.sortie, args.reference, args.candidate, cadre, args.cas)
            dire(f"{len(plan['cas'])} paires préparées · {args.sortie.resolve() / 'plan.json'}")
        elif args.action == "copier":
            dire(copier(args.dossier, args.version, args.cas))
        elif args.action == "partager-png":
            identite = partager_png(args.source, args.destination)
            dire(f"Pixels identiques · {identite} · vérifier le contenu visible et le profil couleur avant partage.")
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
