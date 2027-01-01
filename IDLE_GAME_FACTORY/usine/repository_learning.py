"""Boucle V3 : observer, qualifier, vérifier, transmettre sans publier les notes du jeu."""
from collections import Counter
import hashlib
import json
import os
import re
import tempfile
import uuid
from pathlib import Path

from . import audit, repository, repository_policy as politique
from .commun import IDLE, Refus, ecrire, lire

VERSION = "REPOSITORY-version.json"
SIGNALS = "REPOSITORY-signaux.json"
FICHE = "REPOSITORY-apprentissage.json"
RAPPORT = "REPOSITORY-apprentissage.md"
REVUE = "REPOSITORY-revue-capitalisation.json"
ATTESTATION = "REPOSITORY-capitalisation.json"
RETOUR = "REPOSITORY-retour-public.json"
PRIORITES = "REPOSITORY-priorites.md"
PARTAGES = "IDLE_GAME_FACTORY/retours-repository"
TYPES = ("audit", "execution", "couverture", "journal")
DECISIONS = ("jeu-seul", "deja-couvert", "a-verifier", "amelioration-commune")
ETATS = ("à traiter", "source modifiée", "justification insuffisante", "exclusion interdite",
         "concept modifié", "décision invalide", "sélection de ressources absente ou invalide",
         "preuve invalide", "preuve modifiée", "preuve absente", "justification recopiée",
         "héritage à vérifier", "partition à revoir")
ID = re.compile(r"[a-z0-9]+(?:-[a-z0-9]+)*")
SHA = re.compile(r"[0-9a-f]{64}")
LOT = re.compile(r"[0-9a-f]{32}")


def _hash(v):
    return hashlib.sha256(json.dumps(v, ensure_ascii=False, sort_keys=True,
                                     separators=(",", ":"), allow_nan=False).encode()).hexdigest()


def _id(*champs):
    return _hash(champs)[:24]


def _canon(s):
    return " ".join(re.findall(r"\w+", politique._norm(s)))


def actif(p):
    if p.etat.get("paquet_fige"):
        return False
    d = _lire(p, "demande.json", {})
    marqueur = isinstance(d, dict) and d.get("repository_engine") == 3
    version = _lire(p, VERSION, {})
    if (p.f / VERSION).exists():
        if (not _objet(version, ("schema", "lot")) or version["schema"] != 3 or not marqueur
                or not isinstance(version["lot"], str) or not LOT.fullmatch(version["lot"])
                or version["lot"] != d.get("lot_repository")):
            raise Refus("Capitalisation V3 : marqueur de création perdu", ["Restaurer demande.json sans changer le lot anonyme."])
    elif p.etat.get("repository_engine") == 3 and not marqueur:
        raise Refus("Capitalisation V3 : marqueur de création perdu", ["Restaurer demande.json sans changer le lot anonyme."])
    return marqueur


def _lire(p, nom, defaut=None):
    try:
        return lire(p.f / nom, defaut)
    except (OSError, ValueError) as e:
        raise Refus("Capitalisation V3 : fichier local illisible", [nom]) from e


def _objet(o, champs):
    return isinstance(o, dict) and set(o) == set(champs)


def _compte(n):
    return type(n) is int and 0 <= n <= 1000000


def _friction(q):
    return (_objet(q, ("phase", "famille", "version", "etat", "nombre"))
            and q["phase"] in repository.PHASES and isinstance(q["famille"], str)
            and len(q["famille"]) <= 100 and ID.fullmatch(q["famille"])
            and isinstance(q["version"], str) and SHA.fullmatch(q["version"])
            and q["etat"] in ETATS and _compte(q["nombre"]) and q["nombre"] > 0)


def _frictions(p):
    valeurs = _lire(p, SIGNALS, [])
    if not isinstance(valeurs, list) or not all(_friction(q) for q in valeurs):
        raise Refus("Capitalisation V3 : signaux de couverture invalides", [SIGNALS])
    if len({_hash({k:v for k,v in q.items() if k != "nombre"}) for q in valeurs}) != len(valeurs):
        raise Refus("Capitalisation V3 : signaux de couverture répétés", [SIGNALS])
    return valeurs


def noter_couverture(p, phase, ressources, etats):
    """Appelé uniquement lors d'un vrai refus de phase, jamais à la création."""
    if not actif(p):
        return
    valeurs = _frictions(p)
    for n, r in ressources.items():
        if etats[n] in repository.VALIDES or (phase != "livraison" and
                (r["phase"] != phase or r["mode"] == "herite")):
            continue
        etat = etats[n] if etats[n] in ETATS else "partition à revoir"
        q = dict(phase=phase, famille=n, version=r["version"], etat=etat, nombre=1)
        if not _friction(q):
            continue
        ancien = next((v for v in valeurs if all(v[k] == q[k] for k in q if k != "nombre")), None)
        if ancien is None:
            valeurs.append(q)
        else:
            ancien["nombre"] = min(1000000, ancien["nombre"] + 1)
    ecrire(p.f / SIGNALS, valeurs)


def _signaux(p):
    fiche = _lire(p, "audit.json", audit.base())
    audit.verifier(fiche)
    lignes, alertes = audit.tentatives(p.f)
    signaux = {}
    def ajouter(type_, domaine, titre, cle, nombre=1, revision=None):
        n = _id(type_, domaine, cle)
        if n in signaux:
            signaux[n]["nombre"] += nombre
        else:
            signaux[n] = dict(type=type_, domaine=domaine, titre=titre, nombre=nombre, revision=revision)
    for o in fiche["observations"]:
        ajouter("audit", o["domaine"], o["id"] + " · " + o["cause"],
                (o["id"], _canon(o["cause"])), revision=_hash(o))
    for q in lignes:
        if q["statut"] != "à corriger" or q["etape"] not in repository.PHASES:
            continue
        titre = str(q.get("titre", "Refus sans titre"))
        if titre.startswith("Capitalisation V3"):
            continue  # une demande de revue ne crée pas une boucle de nouveaux constats
        details = q.get("defauts", [])
        symptomes = sorted({_canon(d) for d in details if isinstance(d, str)
                            and not d.startswith("MÊME REFUS")}) if isinstance(details, list) else []
        ajouter("execution", q["etape"], titre, (_canon(titre), symptomes))
    for q in _frictions(p):
        ajouter("couverture", q["phase"], q["famille"] + " · " + q["etat"],
                {k:v for k,v in q.items() if k != "nombre"}, q["nombre"])
    if alertes:
        ajouter("journal", "livraison", "Lignes interrompues à examiner", "journal-interrompu", len(alertes))
    return signaux


def collecter(p):
    """Idempotent : relit les événements, ne recopie jamais le rapport comme entrée."""
    signaux = _signaux(p)
    contexte = repository._contexte(p)
    fiche = dict(schema=3, empreinte=_hash([contexte, signaux]), signaux=signaux)
    ecrire(p.f / FICHE, fiche)
    lignes = ["# Repository Engine V3 · apprentissage local", "",
              "Un signal n'est pas une preuve de bug. Les détails et titres restent locaux.",
              "Consulter audit.json, historique.jsonl et les ressources indiquées.", "",
              f"{len(signaux)} signaux · {sum(v['nombre'] for v in signaux.values())} occurrences", ""]
    for n, q in sorted(signaux.items(), key=lambda x: (-x[1]["nombre"], x[0])):
        titre = " ".join(q["titre"].split())[:300]
        lignes.append(f"- {n} · {q['type']} / {q['domaine']} · {q['nombre']} × · {titre}")
    lignes += ["", "Préparer la revue : usine capitaliser <jeu> --gabarit. Ne publier ni ce fichier ni les notes."]
    (p.f / RAPPORT).write_text("\n".join(lignes) + "\n", encoding="utf-8")
    return fiche


def gabarit(p):
    f = collecter(p)
    chemin = p.f / REVUE
    if chemin.exists():
        raise Refus("Capitalisation V3 : revue déjà présente", ["Déplacer la copie précédente avant de préparer la nouvelle."])
    ecrire(chemin, dict(schema=3, empreinte=f["empreinte"], profil="qa-capitalisation",
                       independant=False, synthese="", decisions=[
                           dict(id=n, decision="", motif="") for n in sorted(f["signaux"])]))
    return chemin


def _source(racine, nom):
    if not isinstance(nom, str) or not nom or "\\" in nom or ":" in nom:
        raise ValueError("source relative attendue")
    chemin = Path(nom)
    if chemin.is_absolute() or ".." in chemin.parts or chemin.as_posix() != nom:
        raise ValueError("source non canonique")
    f = (racine / chemin).resolve()
    if not f.is_relative_to(racine.resolve()) or not f.is_file() or f.stat().st_size == 0:
        raise ValueError("source réelle attendue")
    return f


def _preuve(p, nom, repere=None):
    if not isinstance(nom, str) or Path(nom).name.casefold().startswith("repository-") or Path(nom).name == SIGNALS:
        raise ValueError("preuve indépendante du moteur attendue")
    return repository._preuve(p, nom, repere)


def _registre(racine):
    d = lire(racine / "IDLE_GAME_FACTORY/defauts.json")
    return d["defauts"]


def _temoin(p, d, racine):
    """Une amélioration commune pointe vers une prévention réelle, un test et deux preuves."""
    if not isinstance(d.get("defaut"), str):
        raise ValueError("intitulé exact du défaut attendu")
    candidats = [q for q in _registre(racine) if q.get("vu") == d["defaut"]]
    if len(candidats) != 1:
        raise ValueError("défaut commun absent ou ambigu dans defauts.json")
    q = candidats[0]
    if any(not repository._note(q.get(k)) for k in ("cause", "prevention", "controle")):
        raise ValueError("cause, prévention et contrôle documentés attendus")
    source = q.get("source")
    if not isinstance(source, str) or not source.startswith(("IDLE_GAME_FACTORY/", "MOBILE_TYCOON_FRAMEWORK/", "KIT_")):
        raise ValueError("source commune attendue")
    f = _source(racine, source)
    test = d.get("test")
    if not isinstance(test, str) or not test.startswith("IDLE_GAME_FACTORY/validation/equipe/test_") or not test.endswith(".py"):
        raise ValueError("témoin Python du kit attendu")
    t = _source(racine, test)
    repere = d.get("test_repere")
    if not isinstance(repere, str) or not re.fullmatch(r"test_[a-zA-Z0-9_]+", repere) or not re.search(
            r"\bdef\s+" + re.escape(repere) + r"\s*\(", t.read_text(encoding="utf-8-sig")):
        raise ValueError("test ciblé introuvable")
    source_sha = repository._sha(f)
    preuves = {}
    revisions = {}
    for k, resultat in (("avant", "echec"), ("apres", "reussite")):
        nom = d.get(k)
        preuves[k] = _preuve(p, nom)
        trace = lire(p.d / nom)
        if (not _objet(trace, ("test", "repere", "resultat", "source_sha256", "extrait"))
                or trace["test"] != test or trace["repere"] != repere or trace["resultat"] != resultat
                or not isinstance(trace["source_sha256"], str) or not SHA.fullmatch(trace["source_sha256"])
                or not isinstance(trace["extrait"], str) or not trace["extrait"].strip()):
            raise ValueError("preuves JSON du même test avant échec / après réussite attendues")
        revisions[k] = trace["source_sha256"]
    if revisions["avant"] == revisions["apres"] or revisions["apres"] != source_sha:
        raise ValueError("la preuve après doit porter sur la source commune actuelle, différente de celle d'avant")
    return dict(defaut=_hash(q), source=source_sha, test=repository._sha(t), **preuves)


def _verifier(p, f, revue, racine):
    try:
        if not _objet(revue, ("schema", "empreinte", "profil", "independant", "synthese", "decisions")):
            raise ValueError("champs de revue attendus")
        if (revue["schema"] != 3 or revue["empreinte"] != f["empreinte"]
                or revue["profil"] != "qa-capitalisation" or revue["independant"] is not True
                or not repository._note(revue["synthese"]) or not isinstance(revue["decisions"], list)):
            raise ValueError("revue indépendante actuelle et synthèse spécifique attendues")
        vus, preuves = set(), {}
        for d in revue["decisions"]:
            if not isinstance(d, dict):
                raise ValueError("décision invalide")
            n, decision = d.get("id"), d.get("decision")
            champs = {"id", "decision", "motif"}
            if decision == "amelioration-commune":
                champs |= {"defaut", "test", "test_repere", "avant", "apres"}
                if set(d) != champs:
                    raise ValueError("témoin commun incomplet")
            elif decision == "deja-couvert":
                champs.add("defaut")
                correspondances = [q for q in _registre(racine) if q.get("vu") == d.get("defaut")]
                if set(d) != champs or len(correspondances) != 1:
                    raise ValueError("référence au défaut existant attendue")
                preuves[n] = dict(defaut=_hash(correspondances[0]))
            elif set(d) != champs:
                raise ValueError("champs inattendus")
            if (not isinstance(n, str) or n in vus or n not in f["signaux"]
                    or decision not in DECISIONS or not repository._note(d.get("motif"))):
                raise ValueError("signal absent, répété ou décision insuffisante")
            vus.add(n)
            if decision == "amelioration-commune":
                preuves[n] = _temoin(p, d, racine)
        if vus != set(f["signaux"]):
            raise ValueError("chaque signal doit recevoir une décision")
        return dict(schema=3, empreinte=f["empreinte"], revue=revue, preuves=preuves)
    except (OSError, ValueError, KeyError, TypeError) as e:
        raise Refus("Capitalisation V3 : revue à compléter", [str(e)]) from e


def valider(p, chemin, racine=IDLE):
    """Enregistrer une revue attestée ; pas d'exécution ou de publication implicite."""
    f = collecter(p)
    try:
        revue = lire(chemin)
    except (OSError, ValueError) as e:
        raise Refus("Capitalisation V3 : revue illisible", [str(e)]) from e
    attestation = _verifier(p, f, revue, Path(racine))
    ecrire(p.f / ATTESTATION, attestation)
    return attestation


def exiger(p, racine=IDLE):
    if not actif(p):
        return None
    f = collecter(p)
    a = _lire(p, ATTESTATION, {})
    if not isinstance(a, dict) or a.get("empreinte") != f["empreinte"]:
        raise Refus("Capitalisation V3 : revue requise", ["usine capitaliser <jeu> --gabarit puis --valider <revue.json>"])
    attestation = _verifier(p, f, a.get("revue"), Path(racine))
    if a != attestation:
        raise Refus("Capitalisation V3 : preuves modifiées", ["Revoir les modifications et refaire la validation."])
    return attestation


def _retour(p, attestation):
    d = _lire(p, "demande.json", {})
    lot = d.get("lot_repository") if isinstance(d, dict) else None
    if not isinstance(lot, str) or not LOT.fullmatch(lot):
        raise Refus("Capitalisation V3 : identifiant anonyme absent", ["Vérifier le marqueur de création."])
    q = _lire(p, FICHE)
    types = Counter(s["type"] for s in q["signaux"].values())
    decisions = Counter(d["decision"] for d in attestation["revue"]["decisions"])
    return dict(schema=3, lot=lot, signaux={k:types[k] for k in TYPES},
                decisions={k:decisions[k] for k in DECISIONS}, frictions=_frictions(p))


def verifier_retour(q):
    if not _objet(q, ("schema", "lot", "signaux", "decisions", "frictions")):
        raise ValueError("schéma de retour strict attendu")
    if (q["schema"] != 3 or not isinstance(q["lot"], str) or not LOT.fullmatch(q["lot"])
            or not _objet(q["signaux"], TYPES) or not _objet(q["decisions"], DECISIONS)
            or not all(_compte(n) for n in (*q["signaux"].values(), *q["decisions"].values()))
            or sum(q["signaux"].values()) != sum(q["decisions"].values())
            or not isinstance(q["frictions"], list) or not all(_friction(v) for v in q["frictions"])
            or len(q["frictions"]) != q["signaux"]["couverture"]
            or len({_id({k:v for k,v in f.items() if k != "nombre"}) for f in q["frictions"]}) != len(q["frictions"])):
        raise ValueError("retour non conforme")
    return q


def finaliser(p, racine=IDLE):
    """Après livraison réussie, préparer le relevé ne contenant aucun texte du jeu."""
    a = exiger(p, racine)
    if a is None:
        return None
    if not p.faite("livraison"):
        raise Refus("Capitalisation V3 : livraison non attestée", ["Terminer la livraison avant intégration du retour."])
    q = verifier_retour(_retour(p, a))
    ecrire(p.f / RETOUR, q)
    return q


def integrer(p, racine=IDLE):
    q = finaliser(p, racine)
    if q is None:
        raise Refus("Capitalisation V3 : production ancienne", ["Aucun retour V3 à intégrer."])
    return enregistrer_retour(q, racine)


def enregistrer_retour(q, racine=IDLE):
    verifier_retour(q)
    dossier = Path(racine) / PARTAGES
    dossier.mkdir(parents=True, exist_ok=True)
    chemin = dossier / ("retour-" + q["lot"] + ".json")
    # Publier un fichier complet sans écraser un retour concurrent du même lot.
    if not chemin.exists():
        fd, temporaire = tempfile.mkstemp(prefix=".retour-", suffix=".tmp", dir=dossier)
        try:
            with os.fdopen(fd, "w", encoding="utf-8") as flux:
                flux.write(json.dumps(q, ensure_ascii=False, indent=1) + "\n")
                flux.flush()
                os.fsync(flux.fileno())
            try:
                if os.name == 'nt':
                    os.rename(temporaire, chemin)  # Windows refuse le remplacement
                else:
                    os.link(temporaire, chemin)   # POSIX : lien atomique sans écrasement
            except FileExistsError:
                pass
            except OSError as e:
                raise Refus("Capitalisation V3 : intégration atomique indisponible", ["Conserver le retour public local."]) from e
        finally:
            Path(temporaire).unlink(missing_ok=True)
    try:
        identique = lire(chemin) == q
    except (OSError, ValueError):
        identique = False
    if not identique:
        raise Refus("Capitalisation V3 : retour déjà intégré différent", ["Ne pas écraser un retour partagé."])
    return chemin


def priorites(p, ressources=None, racine=IDLE):
    """Les répétitions orientent l'attention, elles ne changent ni règles ni seuils."""
    ressources = repository.catalogue() if ressources is None else ressources
    dossier = Path(racine) / PARTAGES
    lots, compte, erreurs = set(), {}, []
    for fichier in sorted(dossier.glob("retour-*.json")):
        try:
            q = verifier_retour(lire(fichier))
            if fichier.name != "retour-" + q["lot"] + ".json" or q["lot"] in lots:
                raise ValueError("identifiant de lot incohérent")
        except (OSError, ValueError, TypeError):
            erreurs.append(fichier.name)
            continue
        lots.add(q["lot"])
        for f in q["frictions"]:
            n = f["famille"]
            if n not in ressources or ressources[n]["version"] != f["version"]:
                continue
            c = compte.setdefault(n, [set(), 0])
            c[0].add(q["lot"])
            c[1] += f["nombre"]
    lignes = ["# Priorités issues des productions précédentes", "",
              f"{len(lots)} retours anonymes valides · {len(erreurs)} retours illisibles ignorés.", "",
              "Seules les frictions sur une famille de même version sont rapprochées.",
              "Les exclusions légitimes et les contrôles attendus ne sont pas des défauts confirmés.", ""]
    for n, (l, k) in sorted(compte.items(), key=lambda x: (-len(x[1][0]), -x[1][1], x[0])):
        lignes.append(f"- {n} · {len(l)} production(s) · {k} refus de couverture")
    if not compte:
        lignes.append("Aucune friction comparable à ce stade.")
    (p.f / PRIORITES).write_text("\n".join(lignes) + "\n", encoding="utf-8")
    return compte


def initialiser(p):
    collecter(p)
    priorites(p)


def nouvel_identifiant():
    return uuid.uuid4().hex

