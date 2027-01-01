"""Couverture des ressources partagées, par jeu et avant chaque étape.

Le catalogue vient du dépôt courant, jamais d'une liste modifiable par le jeu.
L'empreinte atteste une version, pas une lecture humaine ni la qualité artistique.
"""
import hashlib
import json
import re
from pathlib import Path

from .commun import IDLE, Refus, ecrire, lire

FICHE = "repository-engine.json"
RAPPORT = "REPOSITORY.md"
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
    "tycoon-interface": ("revue", "obligatoire"),
    "tycoon-capitalisation": ("livraison", "obligatoire"),
    "tycoon-publication": ("livraison", "conditionnel"),
    "tycoon-boutique": ("revue", "herite"),
    "tycoon-retour": ("revue", "herite"),
    "tycoon-publicites": ("revue", "herite"),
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
    "commerce": ("economie", "obligatoire"),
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
    return dict(sorted(resultat.items()))


def _contexte(p):
    fichier = p.f / "concept.json"
    return _sha(fichier) if fichier.is_file() else ""


def contextualiser(p, ressources):
    """Un indice positif rend la ressource obligatoire ; jamais d'exclusion automatique."""
    concept = getattr(p, "concept", {}) or {}
    texte = json.dumps(concept, ensure_ascii=False).casefold()
    installations = concept.get("installations", [])
    roles = {i.get("role") for i in installations if isinstance(i, dict) and isinstance(i.get("role"), str)} if isinstance(installations, list) else set()
    requis = set()
    if roles & {"food", "drink"} or any(m in texte for m in ("restaurant", "buvette", "restauration", "caféteria")):
        requis.add("kit-restauration")
    if any(m in texte for m in ("bateau", "marina", "bassin", "piscine", "aquatique", "portuaire", "navire", "immerg")):
        requis.add("validation-maritime")
    if any(m in texte for m in ("android", "iphone", "ios", "téléphone")):
        requis.update(("guide-telephone", "validation-notifications"))
    return {n: dict(r, mode="obligatoire") if n in requis and r["mode"] == "conditionnel" else r
            for n, r in ressources.items()}


def signature_commerce(racine=IDLE):
    """Les guides hérités font partie de la clé de la revue, pas de la compilation."""
    racine = Path(racine)
    motifs = [f"{base}/{nom}/**/*.md" for base in (RACINE_SKILLS, ".claude/skills")
              for nom in ("tycoon-boutique", "tycoon-retour", "tycoon-publicites")]
    return tuple((f, _sha(racine / f)) for f in _fichiers(racine, motifs))


def _preuve(p, nom):
    if not isinstance(nom, str) or not nom or "\\" in nom or ":" in nom:
        raise ValueError("chemin relatif au jeu attendu")
    relatif = Path(nom)
    if relatif.is_absolute() or ".." in relatif.parts or relatif.name in (FICHE, RAPPORT):
        raise ValueError("preuve extérieure ou autoréférentielle")
    fichier = (p.d / relatif).resolve()
    if not fichier.is_relative_to(p.d.resolve()) or not fichier.is_file() or not fichier.stat().st_size:
        raise ValueError("fichier de preuve réel et non vide attendu")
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
    return nom in {"catalogue-agents", "references-visuelles", "atelier-modeles", "mecaniques",
                   "exemples", "outils-usine", "registre-bugs", "integrations"} or nom.startswith(("kit-", "validation-", "experience-"))


def _selection_valide(r, retenus):
    return (isinstance(retenus, list) and bool(retenus) and all(isinstance(s, str) for s in retenus)
            and len(set(retenus)) == len(retenus) and set(retenus) <= set(r["fichiers"]))


def _etat(p, nom, ressource, choix, heritage):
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
        return "écarté" if choix.get("contexte") == _contexte(p) else "concept modifié"
    if decision != "applique":
        return "décision invalide"
    if choix.get("contexte") != _contexte(p):
        return "concept modifié"
    if _selection(nom) and not _selection_valide(ressource, choix.get("retenus")):
        return "sélection de ressources absente ou invalide"
    try:
        return "appliqué" if _preuve(p, choix.get("preuve")) == choix.get("empreinte") else "preuve modifiée"
    except (ValueError, OSError):
        return "preuve absente"


def _analyse(p, ressources, decisions):
    heritage = {phase: p.faite(phase) for phase in {r["phase"] for r in ressources.values() if r["mode"] == "herite"}}
    etats = {n: _etat(p, n, r, decisions.get(n), heritage) for n, r in ressources.items()}
    notes = {}
    for n, etat in etats.items():
        if etat in ("appliqué", "écarté"):
            note = " ".join(re.findall(r"\w+", decisions[n]["note"].casefold()))
            notes.setdefault(note, []).append(n)
    for ns in notes.values():
        if len(ns) > 1:
            for n in ns:
                etats[n] = "justification recopiée"
    return etats


def preparer(p, ressources=None):
    """Recalculer le catalogue et conserver les décisions, y compris périmées."""
    ressources = contextualiser(p, catalogue() if ressources is None else ressources)
    decisions = _registre(p)
    etats = _analyse(p, ressources, decisions)
    plan = dict(version=1, ressources=ressources, decisions=decisions, etats=etats)
    ecrire(p.f / FICHE, plan)
    lignes = ["# Repository Engine", "", "Les preuves écrites attestent une décision documentée, pas la lecture effective.",
              "Les héritages indiquent une étape existante vérifiée, pas une nouvelle revue de son contenu.", "",
              "| Phase | Ressource | Mode | État |", "| --- | --- | --- | --- |"]
    for phase in PHASES:
        for n, r in ressources.items():
            if r["phase"] == phase:
                lignes.append(f"| {phase} | {n} | {r['mode']} | {etats[n]} |")
    acquis = sum(e in ("appliqué", "écarté", "hérité") for e in etats.values())
    comptes = {e: list(etats.values()).count(e) for e in sorted(set(etats.values()))}
    lignes += ["", f"Ressources traitées : {acquis}/{len(etats)} (sans pondération).",
               " · ".join(f"{e} : {n}" for e, n in comptes.items()),
               "Les exclusions ne sont pas des utilisations. Les détails et fichiers sont dans repository-engine.json."]
    (p.f / RAPPORT).write_text("\n".join(lignes) + "\n", encoding="utf-8")
    return etats


def _choix(p, ressources, identifiant, decision, note, preuve=None, retenus=None):
    r = ressources.get(identifiant)
    if r is None or r["mode"] == "herite":
        raise Refus("Ressource inconnue ou héritée automatiquement", [identifiant])
    if not _note(note):
        raise Refus("Justification précise attendue", ["Au moins huit mots propres au jeu ; citer la décision prise."])
    choix = dict(version=r["version"], decision=decision, note=note, contexte=_contexte(p))
    if decision == "hors-perimetre" and r["mode"] == "conditionnel":
        if preuve is not None:
            raise Refus("Exclusion sans preuve d'application", [identifiant])
        choix["contexte"] = _contexte(p)
    elif decision == "applique":
        if _selection(identifiant) and not _selection_valide(r, retenus):
            raise Refus("Sélection concrète attendue", [identifiant + " · renseigner les chemins retenus du catalogue"])
        try:
            choix.update(preuve=preuve, empreinte=_preuve(p, preuve))
            if retenus:
                choix["retenus"] = retenus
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
        if not isinstance(entree, dict) or set(entree) - {"id", "decision", "note", "preuve", "retenus"}:
            raise Refus("Entrée de lot invalide", ["Champs : id, decision, note, preuve, retenus (catalogues)."])
        n = entree.get("id")
        if not isinstance(n, str) or n in vus:
            raise Refus("Identifiant invalide ou répété dans le lot", [str(n)])
        vus.add(n)
        decisions[n] = _choix(p, ressources, n, entree.get("decision"), entree.get("note"),
                             entree.get("preuve"), entree.get("retenus"))
    ecrire(p.f / FICHE, dict(decisions=decisions))
    return preparer(p, ressources)


def traiter(p, identifiant, decision, note, preuve=None, ressources=None, retenus=None):
    return traiter_lot(p, [dict(id=identifiant, decision=decision, note=note, preuve=preuve, retenus=retenus)], ressources)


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
        raise Refus("Repository Engine : ressources à traiter avant " + phase,
                    erreurs + [f"Consulter Fabrique/{RAPPORT} et utiliser usine ressources <jeu>."])
