"""Couverture des ressources partagées, par jeu et avant chaque étape.

Le catalogue vient du dépôt courant, jamais d'une liste modifiable par le jeu.
L'empreinte atteste une version, pas une lecture humaine ni la qualité artistique.
"""
import hashlib
import json
import re
from pathlib import Path

from .commun import IDLE, Refus, ecrire, lire
from . import repository_policy as politique

FICHE = "repository-engine.json"
RAPPORT = "REPOSITORY.md"
BILAN = "REPOSITORY-bilan.json"
PHASES = ("concept", "carte", "modeles", "sons", "economie", "epreuves",
          "compilation", "paysage", "revue", "livraison")
SKILLS = {
    "idle-game-factory": ("concept", "obligatoire"),
    "tycoon-repository-engine": ("concept", "obligatoire"),
    "tycoon-initiative": ("concept", "obligatoire"),
    "tycoon-premiere-minute": ("concept", "obligatoire"),
    "tycoon-accueil": ("concept", "obligatoire"),
    "tycoon-exploration": ("concept", "obligatoire"),
    "tycoon-evenements": ("concept", "obligatoire"),
    "tycoon-notifications": ("concept", "obligatoire"),
    "tycoon-parking": ("carte", "obligatoire"),
    "tycoon-terrain": ("carte", "obligatoire"),
    "direction-visuelle": ("modeles", "obligatoire"),
    "tycoon-cycles": ("modeles", "obligatoire"),
    "tycoon-deplacements": ("modeles", "obligatoire"),
    "mobile-tycoon": ("compilation", "obligatoire"),
    "tycoon-bugs": ("concept", "obligatoire"),
    "tycoon-essais": ("epreuves", "obligatoire"),
    "tycoon-interface": ("concept", "obligatoire"),
    "tycoon-capitalisation": ("livraison", "obligatoire"),
    "tycoon-publication": ("livraison", "conditionnel"),
    "tycoon-boutique": ("concept", "obligatoire"),
    "tycoon-retour": ("concept", "obligatoire"),
    "tycoon-publicites": ("concept", "obligatoire"),
    "intent-engine": ("concept", "conditionnel"),
    "tycoon-outils-externes": ("modeles", "conditionnel"),
    "simulation-unity": ("compilation", "conditionnel"),
    "tycoon-montage": ("livraison", "conditionnel"),
}
GUIDES = {
    "concept": ("concept", "obligatoire"),
    "decisions": ("concept", "obligatoire"),
    "premier-jeu": ("concept", "obligatoire"),
    "production-rapide": ("concept", "obligatoire"),
    "niveau-attendu": ("concept", "obligatoire"),
    "lecons": ("concept", "obligatoire"),
    "equipe": ("concept", "obligatoire"),
    "parking": ("carte", "obligatoire"),
    "terrain": ("carte", "obligatoire"),
    "modeles": ("modeles", "obligatoire"),
    "deplacements": ("modeles", "obligatoire"),
    "squelette": ("compilation", "obligatoire"),
    "commerce": ("concept", "obligatoire"),
    "essais": ("epreuves", "obligatoire"),
    "snowlift": ("revue", "obligatoire"),
    "telephone": ("livraison", "conditionnel"),
    "apres-livraison": ("concept", "conditionnel"),
    "idees": ("concept", "conditionnel"),
    "corriger": ("livraison", "conditionnel"),
}
RACINE_SKILLS = "IDLE_GAME_FACTORY/.agents/skills"
REFS = f"{RACINE_SKILLS}/idle-game-factory/references"


def _sha(fichier):
    h = hashlib.sha256()
    with fichier.open("rb") as flux:
        for bloc in iter(lambda: flux.read(262144), b""):
            h.update(bloc)
    return h.hexdigest()


def _fichiers(racine, motifs):
    return sorted({p.relative_to(racine).as_posix() for motif in motifs
                   for p in racine.glob(motif) if p.is_file()
                   and not p.is_symlink() and p.resolve().is_relative_to(racine.resolve())
                   and "__pycache__" not in p.parts})


def groupes_skills(racine):
    """Un nouveau skill est détecté même sans entrée de politique ; les miroirs restent groupés."""
    groupes = {}
    for chemin in _fichiers(racine, [f"{RACINE_SKILLS}/*/SKILL.md",
                                     ".claude/skills/*/SKILL.md",
                                     "MOBILE_TYCOON_FRAMEWORK/.agents/skills/*/SKILL.md"]):
        groupes.setdefault(Path(chemin).parent.name, []).append(chemin)
    return groupes


def catalogue(racine=IDLE):
    racine = Path(racine)
    resultat = {}

    def ajouter(identifiant, phase, mode, motifs):
        chemins = _fichiers(racine, motifs)
        if not chemins:
            raise Refus("Ressource du dépôt absente", [identifiant])
        h = hashlib.sha256()
        for nom in chemins:
            p = racine / nom
            h.update(nom.encode("utf-8") + b"\0" + _sha(p).encode("ascii"))
        resultat[identifiant] = dict(phase=phase, mode=mode, fichiers=chemins,
                                     version=h.hexdigest())

    ajouter("entree-depot", "concept", "obligatoire",
            ["README.md", "MEMOIRE.md", "AGENTS.md", "CLAUDE.md", "AIDE.md"])
    groupes = groupes_skills(racine)
    for nom in sorted(set(groupes) | set(SKILLS)):
        fiches = groupes.get(nom, [])
        if not fiches:
            raise Refus("Skill attendu introuvable", [nom])
        motifs = list(fiches)
        # Le guide principal possède son catalogue de fiches séparé ; les autres
        # skills signent également leurs annexes directes et sous-dossiers.
        if nom != "idle-game-factory":
            motifs += [str(Path(f).parent / "**/*.md").replace("\\", "/") for f in fiches]
        ajouter("skill-" + nom, *SKILLS.get(nom, ("concept", "conditionnel")), motifs)
    for nom in sorted({Path(f).stem for f in _fichiers(racine, [f"{REFS}/*.md"])} | set(GUIDES)):
        ajouter("guide-" + nom, *GUIDES.get(nom, ("concept", "conditionnel")),
                [f"{REFS}/{nom}.md"])
    ajouter("references-visuelles", "concept", "obligatoire", [f"{REFS}/captures/**/*"])
    ajouter("catalogue-agents", "concept", "obligatoire",
            [".claude/agents/*.md", ".codex/agents/*.toml"])
    ajouter("registre-bugs", "concept", "obligatoire",
            ["BUGS-ET-CORRECTIONS/**/*.md", "IDLE_GAME_FACTORY/defauts.json"])
    ajouter("atelier-modeles", "modeles", "obligatoire",
            ["IDLE_GAME_FACTORY/atelier/**/*.py", "IDLE_GAME_FACTORY/atelier/**/*.md"])
    ajouter("mecaniques", "concept", "obligatoire", ["IDLE_GAME_FACTORY/mecaniques/**/*"])
    ajouter("exemples", "concept", "obligatoire",
            ["IDLE_GAME_FACTORY/exemples/**/*.json", "IDLE_GAME_FACTORY/exemples/**/*.py",
             "IDLE_GAME_FACTORY/exemples/**/*.md"])
    ajouter("outils-usine", "concept", "obligatoire", ["IDLE_GAME_FACTORY/usine/**/*.py"])
    ajouter("integrations", "modeles", "conditionnel", ["Integrations/**/*.md", "Integrations/**/*.json"])
    ajouter("framework", "compilation", "herite",
            ["MOBILE_TYCOON_FRAMEWORK/README.md", "MOBILE_TYCOON_FRAMEWORK/RETOUR-EXPERIENCE.md",
             "MOBILE_TYCOON_FRAMEWORK/Assets/Tycoon/**/*.cs",
             "MOBILE_TYCOON_FRAMEWORK/Packages/**/*.cs",
             "MOBILE_TYCOON_FRAMEWORK/Packages/**/*.uxml",
             "MOBILE_TYCOON_FRAMEWORK/Packages/**/*.uss",
             "MOBILE_TYCOON_FRAMEWORK/Packages/**/*.asmdef",
             "MOBILE_TYCOON_FRAMEWORK/Packages/**/*.shader",
             "MOBILE_TYCOON_FRAMEWORK/Packages/**/*.json",
             "MOBILE_TYCOON_FRAMEWORK/.agents/skills/**/*.md"])
    ajouter("banc", "epreuves", "herite", ["IDLE_GAME_FACTORY/banc/**/*.cs", "IDLE_GAME_FACTORY/banc/*.csproj"])
    for dossier in sorted((racine / "docs/experiences").iterdir()) if (racine / "docs/experiences").exists() else []:
        if dossier.is_dir():
            motifs = [f"docs/experiences/{dossier.name}/**/*.md", f"docs/experiences/{dossier.name}/**/*.json"]
            if _fichiers(racine, motifs):
                ajouter("experience-" + dossier.name, "concept", "conditionnel", motifs)
    for nom in sorted(p.name for p in racine.glob("KIT_*") if p.is_dir()):
        ajouter("kit-" + nom[4:].lower().replace("_", "-"),
                "carte" if nom == "KIT_PAYSAGE" else "modeles",
                "obligatoire" if nom in ("KIT_PAYSAGE", "KIT_BILLETTERIE") else "conditionnel",
                [f"{nom}/**/*.md", f"{nom}/**/*.json", f"{nom}/**/*.py",
                 f"{nom}/**/*.fbx", f"{nom}/**/*.blend",
                 f"{nom}/**/*.png", f"{nom}/**/*.jpg"])
    # La liste des domaines de contrôle est découverte, pas codée en dur.
    for dossier in sorted((racine / "IDLE_GAME_FACTORY/validation").iterdir()):
        if not dossier.is_dir():
            continue
        nom = dossier.name
        prefixe = f"IDLE_GAME_FACTORY/validation/{nom}"
        motifs = [f"{prefixe}/**/*.md", f"{prefixe}/**/*.py", f"{prefixe}/**/*.cs"]
        if _fichiers(racine, motifs):
            mode = "obligatoire" if nom in {"qa3d", "premiere-partie", "equipe", "unity", "parkings", "commerce"} else "conditionnel"
            ajouter("validation-" + nom, "modeles" if nom == "qa3d" else "epreuves", mode, motifs)
    politique.verifier_catalogue(resultat)
    return dict(sorted(resultat.items()))


def _contexte(p):
    fichier = p.f / "concept.json"
    if not fichier.is_file():
        return ""
    try:
        contenu = [lire(fichier), lire(p.f / "demande.json", {}).get("demande", "")]
        return hashlib.sha256(json.dumps(contenu, ensure_ascii=False, sort_keys=True,
                                         separators=(",", ":")).encode("utf-8")).hexdigest()
    except (ValueError, AttributeError):
        raise Refus("Contexte Repository Engine illisible", ["Vérifier concept.json et demande.json."])


def contextualiser(p, ressources):
    return politique.contextualiser(p, ressources)


def signature_commerce(racine=IDLE):
    """Les règles de commerce et interface signent aussi la revue, pas la compilation."""
    racine = Path(racine)
    motifs = [f"{base}/{nom}/**/*.md" for base in (RACINE_SKILLS, ".claude/skills")
              for nom in ("tycoon-boutique", "tycoon-retour", "tycoon-publicites", "tycoon-evenements", "tycoon-interface")]
    motifs.append(f"{REFS}/commerce.md")
    return tuple((f, _sha(racine / f)) for f in _fichiers(racine, motifs))


def _preuve(p, nom, repere=None):
    if not isinstance(nom, str) or not nom or "\\" in nom or ":" in nom:
        raise ValueError("chemin relatif au jeu attendu")
    relatif = Path(nom)
    if relatif.is_absolute() or ".." in relatif.parts or relatif.name.casefold() == FICHE.casefold() or relatif.name.casefold().startswith("repository-") or relatif.name.casefold() == RAPPORT.casefold():
        raise ValueError("preuve extérieure ou autoréférentielle")
    fichier = (p.d / relatif).resolve()
    if not fichier.is_relative_to(p.d.resolve()) or not fichier.is_file() or not fichier.stat().st_size:
        raise ValueError("fichier de preuve réel et non vide attendu")
    if repere is None:
        return _sha(fichier)
    if not isinstance(repere, str) or not repere.strip():
        raise ValueError("repère vide")
    if fichier.suffix.lower() == ".json":
        if not repere.startswith("/"):
            raise ValueError("repère JSON Pointer attendu, par exemple /installations/0")
        valeur = lire(fichier)
        try:
            for cle in repere[1:].split("/"):
                cle = cle.replace("~1", "/").replace("~0", "~")
                if isinstance(valeur, list):
                    if not re.fullmatch(r"0|[1-9][0-9]*", cle):
                        raise ValueError("indice JSON invalide")
                    valeur = valeur[int(cle)]
                elif isinstance(valeur, dict):
                    valeur = valeur[cle]
                else:
                    raise ValueError("le repère ne désigne pas un champ")
        except (KeyError, IndexError, TypeError) as exc:
            raise ValueError("repère JSON introuvable") from exc
        if valeur is None or valeur == "" or valeur == [] or valeur == {}:
            raise ValueError("repère JSON vide")
        b = json.dumps(valeur, sort_keys=True, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
        return hashlib.sha256(b).hexdigest()
    if fichier.suffix.lower() not in (".md", ".txt", ".py", ".cs", ".uss", ".uxml"):
        raise ValueError("repère réservé au JSON et aux fichiers texte")
    if len(repere.strip()) < 4 or repere not in fichier.read_text(encoding="utf-8-sig"):
        raise ValueError("citation ou identifiant introuvable dans la preuve")
    return _sha(fichier)


def _registre(p):
    try:
        plan = lire(p.f / FICHE, {})
        decisions = plan.get("decisions", {})
        if not isinstance(decisions, dict):
            raise ValueError("decisions doit être un objet")
        return decisions
    except (ValueError, AttributeError) as exc:
        raise Refus("Plan Repository Engine illisible", [str(exc)]) from exc


def _note(texte):
    return isinstance(texte, str) and len(re.findall(r"\w{2,}", texte)) >= 8


def _selection(nom):
    return politique.est_famille(nom)


def _selection_valide(r, retenus):
    return (isinstance(retenus, list) and bool(retenus) and all(isinstance(s, str) for s in retenus)
            and len(set(retenus)) == len(retenus) and set(retenus) <= set(r["fichiers"]))


def _etat(p, nom, ressource, choix, heritage, contexte, cache):
    if ressource["mode"] == "herite":
        return "hérité" if heritage[ressource["phase"]] else "héritage à vérifier"
    if not isinstance(choix, dict):
        return "à traiter"
    if choix.get("version") != ressource["version"]:
        return "source modifiée"
    if not _note(choix.get("note")):
        return "justification insuffisante"
    decision = choix.get("decision")
    if decision == "hors-perimetre":
        if ressource["mode"] != "conditionnel":
            return "exclusion interdite"
        return "écarté" if choix.get("contexte") == contexte else "concept modifié"
    if decision != "applique":
        return "décision invalide"
    if choix.get("contexte") != contexte:
        return "concept modifié"
    if _selection(nom):
        if not _selection_valide(ressource, choix.get("retenus")):
            return "sélection de ressources absente ou invalide"
        erreur = politique.partition(ressource, choix["retenus"], choix.get("ecartes"), _note)
        if erreur:
            return erreur
    elif choix.get("retenus") not in (None, []) or choix.get("ecartes") not in (None, []):
        return "sélection hors catalogue"
    try:
        cle = (choix.get("preuve"), choix.get("repere"))
        if not all(x is None or isinstance(x, str) for x in cle):
            return "preuve invalide"
        if cle not in cache:
            cache[cle] = _preuve(p, *cle)
        return "appliqué" if cache[cle] == choix.get("empreinte") else "preuve modifiée"
    except (ValueError, OSError, TypeError):
        return "preuve absente"


def _analyse(p, ressources, decisions):
    heritage = {phase: p.faite(phase) for phase in {r["phase"] for r in ressources.values() if r["mode"] == "herite"}}
    contexte, cache = _contexte(p), {}
    etats = {n: _etat(p, n, r, decisions.get(n), heritage, contexte, cache) for n, r in ressources.items()}
    notes = {}
    for n, etat in etats.items():
        if etat in ("appliqué", "écarté"):
            note = " ".join(re.findall(r"\w+", politique._norm(decisions[n]["note"])))
            notes.setdefault(note, []).append(n)
    for ns in notes.values():
        if len(ns) > 1:
            for n in ns:
                etats[n] = "justification recopiée"
    return etats


VALIDES = {"appliqué", "écarté", "hérité"}


def chiffres(ressources, decisions, etats):
    """Relevé comparable sans notes, preuve locale, demande ou nom du jeu."""
    familles = {}
    for n, r in ressources.items():
        etat = etats[n] if etats[n] in VALIDES else "à traiter"
        unites = r.get("unites", {})
        retenus = set(decisions[n].get("retenus") or []) if etat == "appliqué" and unites else set()
        retenues = sum(bool(retenus.intersection(f)) for f in unites.values())
        ecartees = len(unites) - retenues if etat in ("appliqué", "écarté") else 0
        familles[n] = dict(phase=r["phase"], mode=r["mode"], source=r["version"], etat=etat,
                           unites=len(unites), retenues=retenues, ecartees=ecartees)
    return dict(schema=2, familles=familles)


def _comptes(familles):
    valeurs = list(familles.values())
    return dict(total=len(valeurs), traites=sum(v["etat"] in VALIDES for v in valeurs),
                appliques=sum(v["etat"] == "appliqué" for v in valeurs),
                herites=sum(v["etat"] == "hérité" for v in valeurs),
                ecartes=sum(v["etat"] == "écarté" for v in valeurs),
                obligatoires=sum(v["mode"] == "obligatoire" for v in valeurs),
                obligatoires_appliques=sum(v["mode"] == "obligatoire" and v["etat"] == "appliqué" for v in valeurs),
                unites=sum(v["unites"] for v in valeurs), retenues=sum(v["retenues"] for v in valeurs),
                unites_ecartees=sum(v["ecartees"] for v in valeurs))


def _lire_bilan(chemin):
    try:
        b = lire(chemin)
        if not isinstance(b, dict) or b.get("schema") != 2 or not isinstance(b.get("familles"), dict):
            raise ValueError("schéma de bilan V2 attendu")
        for n, r in b["familles"].items():
            if (not isinstance(r, dict) or not re.fullmatch(r"[a-z0-9-]+", n)
                    or r.get("etat") not in VALIDES | {"à traiter"}
                    or r.get("mode") not in ("obligatoire", "conditionnel", "herite")
                    or r.get("phase") not in PHASES or not isinstance(r.get("source"), str)
                    or any(type(r.get(k)) is not int or r[k] < 0 for k in ("unites", "retenues", "ecartees"))
                    or r["retenues"] + r["ecartees"] > r["unites"]):
                raise ValueError("famille ou mesure invalide")
        return b["familles"]
    except (OSError, ValueError, TypeError) as exc:
        raise Refus("Bilan de couverture invalide", [str(exc)]) from exc


def comparer(avant, apres):
    """Comparer uniquement les familles de même version, mode et phase."""
    a, b = _lire_bilan(avant), _lire_bilan(apres)
    commun = a.keys() & b.keys()
    egaux = [n for n in sorted(commun) if all(a[n][k] == b[n][k] for k in ("source", "mode", "phase", "unites"))]
    modifies = sorted(commun - set(egaux))
    ca, cb = _comptes({n: a[n] for n in egaux}), _comptes({n: b[n] for n in egaux})
    lignes = ["# Comparaison de couverture Repository Engine", "",
              "Les états portent sur la documentation des ressources, pas le temps gagné ni la qualité du jeu.",
              f"Périmètre comparable : {len(egaux)} familles de même source et mode.",
              f"Nouvelles : {len(b.keys() - a.keys())} · retirées : {len(a.keys() - b.keys())} · modifiées : {len(modifies)}.",
              "", "| Indicateur comparable | Avant | Après |", "| --- | ---: | ---: |"]
    for k in ("traites", "appliques", "herites", "ecartes", "obligatoires_appliques", "retenues", "unites_ecartees"):
        lignes.append(f"| {k} | {ca[k]} | {cb[k]} |")
    for titre, noms in (("Nouvelles", sorted(b.keys() - a.keys())), ("Retirées", sorted(a.keys() - b.keys())),
                        ("Non comparables", modifies)):
        if noms:
            lignes += ["", f"## {titre}"] + [f"- {n}" for n in noms]
    return "\n".join(lignes) + "\n"


def preparer(p, ressources=None):
    """Recalculer le catalogue et conserver les décisions, y compris périmées."""
    ressources = contextualiser(p, catalogue() if ressources is None else ressources)
    decisions = _registre(p)
    etats = _analyse(p, ressources, decisions)
    plan = dict(version=2, themes=politique.themes(p), ressources=ressources, decisions=decisions, etats=etats)
    ecrire(p.f / FICHE, plan)
    bilan_ = chiffres(ressources, decisions, etats)
    ecrire(p.f / BILAN, bilan_)
    lignes = ["# Repository Engine V3", "", "Lire les points d'entrée et les chemins requis de la phase, puis les détails utiles au jeu.",
              "Les tests internes de la fabrique et les anciens rapports détaillés ne sont à ouvrir que pour un risque ou une modification pertinente ; toutes leurs sources restent accessibles.",
              "Grouper les choix techniques sans relâcher les preuves, les contrôles ni les chemins imposés.", "",
              "Les preuves écrites attestent une décision documentée, pas la lecture effective.",
              "Les héritages indiquent une étape existante vérifiée, pas une nouvelle revue de son contenu.", "",
              "| Phase | Ressource | Mode | Unités à examiner | État |", "| --- | --- | --- | ---: | --- |"]
    for phase in PHASES:
        for n, r in ressources.items():
            if r["phase"] == phase:
                lignes.append(f"| {phase} | {n} | {r['mode']} | {len(r['unites'])} | {etats[n]} |")
    acquis = sum(e in ("appliqué", "écarté", "hérité") for e in etats.values())
    comptes = {e: list(etats.values()).count(e) for e in sorted(set(etats.values()))}
    lignes += ["", f"Ressources traitées : {acquis}/{len(etats)} (sans pondération).",
               " · ".join(f"{e} : {n}" for e, n in comptes.items()),
               "Les exclusions ne sont pas des utilisations. Les détails et fichiers sont dans repository-engine.json."]
    c = _comptes(bilan_["familles"])
    lignes += ["", f"Obligatoires appliquées : {c['obligatoires_appliques']}/{c['obligatoires']}.",
               f"Sujets logiques retenus : {c['retenues']}/{c['unites']} ; écartés avec motif : {c['unites_ecartees']}.",
               f"Bilan chiffré sans notes privées : {BILAN}."]
    (p.f / RAPPORT).write_text("\n".join(lignes) + "\n", encoding="utf-8")
    return etats


def gabarit(p, phase, ressources=None):
    """Un lot à compléter, jamais une preuve ni une validation automatique."""
    ressources = contextualiser(p, catalogue() if ressources is None else ressources)
    decisions = _registre(p)
    etats = _analyse(p, ressources, decisions)
    lot = []
    for n, r in ressources.items():
        if r["phase"] != phase or r["mode"] == "herite" or etats[n] in VALIDES:
            continue
        ancien = decisions.get(n, {})
        ancien = ancien if isinstance(ancien, dict) else {}
        selection = ancien.get("retenus")
        selection = [s for s in selection if isinstance(s, str)] if isinstance(selection, list) else []
        q = dict(id=n, decision="applique", note="", preuve="", repere=None)
        if r["mode"] == "conditionnel" and ancien.get("decision") == "hors-perimetre":
            q.update(decision="hors-perimetre", preuve=None)
        if _selection(n) and q["decision"] == "applique":
            q["retenus"] = sorted(set(r["requis"]) | (set(selection) & set(r["fichiers"])))
            autres = [u for u, f in r["unites"].items() if not set(f).intersection(q["retenus"])]
            q["ecartes"] = [dict(unites=autres, raison="")] if autres else []
        lot.append(q)
    fichier = p.f / f"REPOSITORY-lot-{phase}.json"
    if fichier.exists():
        raise Refus("Gabarit déjà présent", ["Préserver le travail local : déplacer le lot précédent avant d'en créer un autre."])
    ecrire(fichier, lot)
    return fichier


def importer_demarche(p, ressources=None):
    """Réutiliser les cinq attestations ciblées après relecture explicite des skills."""
    from . import demarche
    ressources = contextualiser(p, catalogue() if ressources is None else ressources)
    fiche = lire(p.f / "demarche.json", {})
    regles = fiche.get("regles", {}) if isinstance(fiche, dict) else {}
    if not isinstance(regles, dict):
        raise Refus("Démarche illisible", ["Vérifier le champ regles de demarche.json."])
    decisions = _registre(p)
    lot = [dict(id="skill-" + n, decision="applique", note=regles.get(n),
                preuve="Fabrique/demarche.json", repere="/regles/" + n)
           for n in demarche.REGLES if "skill-" + n in ressources and "skill-" + n not in decisions
           and _note(regles.get(n))]
    if not lot:
        raise Refus("Aucun nouveau témoin de démarche réutilisable", ["Compléter les notes spécifiques, ne pas écraser une décision déjà enregistrée."])
    return traiter_lot(p, lot, ressources)


def _choix(p, ressources, identifiant, decision, note, preuve=None, retenus=None, ecartes=None, repere=None):
    r = ressources.get(identifiant)
    if r is None or r["mode"] == "herite":
        raise Refus("Ressource inconnue ou héritée automatiquement", [identifiant])
    if not _note(note):
        raise Refus("Justification précise attendue", ["Au moins huit mots propres au jeu ; citer la décision prise."])
    choix = dict(version=r["version"], decision=decision, note=note, contexte=_contexte(p))
    if decision == "hors-perimetre" and r["mode"] == "conditionnel":
        if preuve is not None or retenus or ecartes or repere is not None:
            raise Refus("Exclusion sans preuve d'application", [identifiant])
        choix["contexte"] = _contexte(p)
    elif decision == "applique":
        if not _selection(identifiant) and (retenus not in (None, []) or ecartes not in (None, [])):
            raise Refus("Sélection hors catalogue", [identifiant])
        if _selection(identifiant) and not _selection_valide(r, retenus):
            raise Refus("Sélection concrète attendue", [identifiant + " · renseigner les chemins retenus du catalogue"])
        if _selection(identifiant):
            erreur = politique.partition(r, retenus, ecartes, _note)
            if erreur:
                raise Refus("Couverture interne du catalogue incomplète", [identifiant + " · " + erreur])
        try:
            choix.update(preuve=preuve, empreinte=_preuve(p, preuve, repere))
            if retenus:
                choix["retenus"] = retenus
            if ecartes:
                choix["ecartes"] = ecartes
            if repere is not None:
                choix["repere"] = repere
        except (ValueError, OSError) as exc:
            raise Refus("Preuve d'application invalide", [str(exc)]) from exc
    else:
        raise Refus("Exclusion interdite", [identifiant])
    return choix


def traiter_lot(p, lot, ressources=None):
    """Un lot cohérent est enregistré en une fois, sans recalcul par ressource."""
    ressources = contextualiser(p, catalogue() if ressources is None else ressources)
    decisions = _registre(p)
    if not isinstance(lot, list) or not lot:
        raise Refus("Lot invalide", ["Liste non vide de décisions attendue."])
    vus = set()
    for entree in lot:
        if not isinstance(entree, dict) or set(entree) - {"id", "decision", "note", "preuve", "retenus", "ecartes", "repere"}:
            raise Refus("Entrée de lot invalide", ["Champs : id, decision, note, preuve, repere, retenus, ecartes."])
        n = entree.get("id")
        if not isinstance(n, str) or n in vus:
            raise Refus("Identifiant invalide ou répété dans le lot", [str(n)])
        vus.add(n)
        decisions[n] = _choix(p, ressources, n, entree.get("decision"), entree.get("note"),
                             entree.get("preuve"), entree.get("retenus"), entree.get("ecartes"), entree.get("repere"))
    ecrire(p.f / FICHE, dict(decisions=decisions))
    return preparer(p, ressources)


def traiter(p, identifiant, decision, note, preuve=None, ressources=None, retenus=None, ecartes=None, repere=None):
    return traiter_lot(p, [dict(id=identifiant, decision=decision, note=note, preuve=preuve,
                               retenus=retenus, ecartes=ecartes, repere=repere)], ressources)


def bilan(p, ressources=None):
    """Relecture sans écriture (commande etat)."""
    if p.etat.get("paquet_fige"):
        return {}
    ressources = contextualiser(p, catalogue() if ressources is None else ressources)
    return _analyse(p, ressources, _registre(p))


def exiger(p, phase, ressources=None):
    """Les ressources non traitées bloquent leur étape ; la livraison relit tout."""
    if p.etat.get("paquet_fige"):
        return  # archive historique, jamais une nouvelle production
    ressources = contextualiser(p, catalogue() if ressources is None else ressources)
    etats = preparer(p, ressources)
    erreurs = []
    for n, r in ressources.items():
        if r["mode"] == "herite" and phase != "livraison":
            continue
        if phase != "livraison" and r["phase"] != phase:
            continue
        if etats[n] not in ("appliqué", "écarté", "hérité"):
            erreurs.append(f"{n} · {etats[n]} · {r['phase']}")
    if erreurs:
        from . import repository_learning
        try:
            repository_learning.noter_couverture(p, phase, ressources, etats)
        except (Refus, OSError, ValueError):
            erreurs.append("Capitalisation V3 : journal de couverture à vérifier ; le refus initial reste valable.")
        raise Refus("Repository Engine : ressources à traiter avant " + phase,
                    erreurs + [f"Consulter Fabrique/{RAPPORT} et utiliser usine ressources <jeu>."])
