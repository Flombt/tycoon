"""Les preuves que la machine ne peut pas mesurer. Le concepteur les écrit dans Fabrique/demarche.json, la chaîne refuse
d'avancer tant qu'il en manque une. Chaque preuve est demandée juste avant l'étape où elle sert."""
import re
from pathlib import Path

from .commun import IDLE, Refus, ecrire, lire
from .essai import PHOTOS

FICHE = "Fabrique/demarche.json"
CAPTURES = ".agents/skills/idle-game-factory/references/captures/qualite"
NIVEAU = ("paysage", "parking", "office")      # les trois planches du niveau attendu
REGLES = ("tycoon-initiative", "tycoon-premiere-minute", "tycoon-accueil", "tycoon-exploration", "tycoon-cycles")
SUIVI = ("visiteur", "voiture", "navette", "evenement", "attraction")
LIMITES = ("rendu", "son", "telephone", "plaisir")
# preuve : (étape bloquée, ce qu'il faut faire puis écrire)
POINTS = {
    "references": ("concept", "ouvrir les 3 planches de captures/qualite et 2 autres images, écrire ce que ce jeu en reprend"),
    "regles": ("concept", "lire les 5 skills de conception, écrire pour chacun ce que ce jeu en applique"),
    "evenement": ("concept", "comparer au moins 2 idées de visite, dire pourquoi une seule est retenue"),
    "rappel": ("concept", "choisir le jalon qui mérite un rappel et la fiche qu'il ouvre"),
    "parking": ("carte", "lire les plans proposés à l'étape concept, dire pourquoi celui-ci convient au terrain"),
    "batiments": ("modeles", "décrire chaque bâtiment au niveau 1 : silhouette, toit et façade, 3 objets de métier, ce qui bouge"),
    "paysage": ("revue", "regarder Fabrique/paysage au zoom large, écrire ce qui paraissait pauvre puis ce qui a été changé"),
    "suivi": ("livraison", "regarder les planches de « usine essayer <jeu> --suivre » et suivre une visite, une voiture, la navette, l'événement et une attraction, du début à la fin"),
    "limites": ("livraison", "dire ce qui n'est pas vérifié : rendu, son, téléphone, plaisir de jeu"),
}


# écrit en tête de la fiche : le format se lit là où il se remplit
AIDE = {
    "ecriture": "Une phrase propre au jeu par case. Une case vide, trop courte ou recopiée est refusée.",
    "references": "3 planches du niveau attendu et 2 autres images du dépôt. retenu : 6 mots au moins.",
    "regles": "Pour chaque skill lu, ce que ce jeu en applique : 6 mots au moins.",
    "evenement": "2 idées, une seule retenue. L'idée retenue reprend le titre de « evenement » du concept. raison : 6 mots au moins.",
    "rappel": "jalon : une phrase. ouvre : identifiant d'un bâtiment du concept, « parc » ou « parking ».",
    "parking": "8 mots au moins : le terrain, puis pourquoi ce plan. À écrire après « usine parkings choisir <jeu> ».",
    "batiments": "Une entrée par bâtiment, ajoutée dès que le concept est accepté. silhouette et toit_facade : 5 mots. objets : 3 noms différents. mouvement : 3 mots.",
    "paysage": "avant : ce qui paraissait pauvre. change : ce qui a été réglé. 8 mots au moins chacun.",
    "suivi": "du et au : départ et arrivée. images : 2 au moins, « suivi/07 » ou « revue/1-vehicule ». constat : 6 mots au moins.",
    "limites": "Ce qui est vérifié et ce qui ne l'est pas : 4 mots au moins. plaisir : dire si une personne neuve a joué."}


def base(concept=None):
    c = concept if isinstance(concept, dict) else {}
    ids = [i["id"] for i in c.get("installations", []) if isinstance(i, dict) and i.get("id")]
    return dict(
        mode_d_emploi=AIDE,
        references=[dict(image=f"{CAPTURES}/{n}.png", retenu="") for n in NIVEAU] + [dict(image="", retenu="") for _ in range(2)],
        regles={n: "" for n in REGLES},
        evenement=[dict(idee="", raison="", retenue=True), dict(idee="", raison="", retenue=False)],
        rappel=dict(jalon="", ouvre=""), parking="",
        batiments={k: dict(silhouette="", toit_facade="", objets=[], mouvement="") for k in ids},
        paysage=dict(avant="", change=""),
        suivi={n: dict(du="", au="", images=[], constat="") for n in SUIVI},
        limites={n: "" for n in LIMITES})


def completer(fabrique, concept=None):
    """Ajouter les cases manquantes sans jamais toucher à ce qui est écrit."""
    f, vide = Path(fabrique) / "demarche.json", base(concept)
    fiche = lire(f, {})
    if not isinstance(fiche, dict):
        raise Refus("Fiche de preuves illisible", [f"{FICHE} · objet attendu"])
    avant = repr(fiche)
    for k, v in vide.items():
        if k not in fiche:
            fiche[k] = v
        elif k == "batiments" and isinstance(fiche[k], dict):
            for i, q in v.items():
                fiche[k].setdefault(i, q)
    if repr(fiche) != avant:
        ecrire(f, fiche)
    return fiche


def _dit(texte, mots=5):
    """une vraie phrase, pas une case cochée"""
    return isinstance(texte, str) and len(re.findall(r"\w{2,}", texte)) >= mots


def _repete(textes):
    """la même phrase copiée d'une case à l'autre ne prouve rien"""
    nus = [re.sub(r"[\W\d_]+", " ", t.casefold()).strip() for t in textes if isinstance(t, str) and t.strip()]
    return len(nus) != len(set(nus))


def _references(v, c):
    d, vues = [], set()
    for r in v if isinstance(v, list) else []:
        image = r.get("image") if isinstance(r, dict) else None
        if not isinstance(image, str) or not image.strip():
            continue
        # chemin relatif à IDLE_GAME_FACTORY ou à la racine du dépôt
        p = next((q.resolve() for q in (IDLE / "IDLE_GAME_FACTORY" / image, IDLE / image) if q.is_file()), None)
        if p is None or not p.is_relative_to(IDLE.resolve()) or p.suffix.lower() not in (".png", ".jpg"):
            d.append(f"image introuvable dans le dépôt · {image}")
        elif not _dit(r.get("retenu"), 6):
            d.append(f"dire ce qui est repris de {p.name}")
        else:
            vues.add(p)
    manque = [n for n in NIVEAU if not any(p.stem == n and p.parent.name == "qualite" for p in vues)]
    if manque:
        d.append("planches du niveau attendu à ouvrir · " + ", ".join(manque))
    if len(vues) < 5:
        d.append(f"{len(vues)} image(s) commentée(s), 5 attendues")
    return d + (["même commentaire pour deux images"] if _repete([r.get("retenu") for r in v if isinstance(r, dict)] if isinstance(v, list) else []) else [])


def _regles(v, c):
    v = v if isinstance(v, dict) else {}
    d = [f"{n} · écrire ce que ce jeu en applique" for n in REGLES if not _dit(v.get(n), 6)]
    return d + (["même phrase pour deux skills"] if _repete(v.values()) else [])


def _evenement(v, c):
    idees = [q for q in v if isinstance(q, dict) and _dit(q.get("idee"), 1) and _dit(q.get("raison"), 6)] if isinstance(v, list) else []
    if len(idees) < 2 or _repete([q["idee"] for q in idees]) or _repete([q["raison"] for q in idees]):
        return ["deux idées différentes, chacune avec sa raison"]
    if sum(q.get("retenue") is True for q in idees) != 1:
        return ["une seule idée retenue"]
    titre = (c.get("evenement") or {}).get("titre")
    choisie = next(q["idee"] for q in idees if q.get("retenue") is True)
    return [f"l'idée retenue doit être l'événement du concept · {titre}"] if titre and titre.casefold() not in choisie.casefold() else []


def _rappel(v, c):
    v = v if isinstance(v, dict) else {}
    ids = {i["id"] for i in c.get("installations", [])} | {"parc", "parking"}
    d = [] if _dit(v.get("jalon")) else ["jalon à décrire en une phrase"]
    return d + ([] if v.get("ouvre") in ids else ["ouvre · identifiant d'un bâtiment du concept, « parc » ou « parking »"])


def _parking(v, c):
    return [] if _dit(v, 8) else ["dire en une phrase pourquoi ce plan convient au terrain"]


def _batiments(v, c):
    v, d, dits = v if isinstance(v, dict) else {}, [], []
    for i in c.get("installations", []):
        q = v.get(i["id"]) if isinstance(v.get(i["id"]), dict) else {}
        objets = {o.strip().casefold() for o in q.get("objets") or [] if isinstance(o, str) and o.strip()} if isinstance(q.get("objets"), list) else set()
        manque = [n for n, ok in (("silhouette", _dit(q.get("silhouette"))), ("toit_facade", _dit(q.get("toit_facade"))),
                                  ("3 objets de métier", len(objets) >= 3), ("mouvement", _dit(q.get("mouvement"), 3))) if not ok]
        if manque:
            d.append(f"{i['id']} · {', '.join(manque)}")
        dits.append(q.get("silhouette"))
    return d + (["deux bâtiments ont la même silhouette décrite"] if _repete(dits) else [])


def _paysage(v, c):
    v = v if isinstance(v, dict) else {}
    d = [f"{k} · une phrase précise attendue" for k in ("avant", "change") if not _dit(v.get(k), 8)]
    return d + (["avant et change disent la même chose"] if _repete(v.values()) else [])


def _vue(f, nom):
    """« suivi/07 » vient de la partie photographiée, « revue/… » de la revue"""
    ou = {"suivi": "essai/suivi", "revue": "revue"}.get(str(nom).partition("/")[0])
    return bool(ou and re.fullmatch(r"\w+/[\w-]+", str(nom)) and (Path(f) / ou / (str(nom).partition("/")[2] + ".png")).is_file())


def _suivi(v, c, f=None):
    v = v if isinstance(v, dict) else {}
    d = []
    for n in SUIVI:
        q = v.get(n) if isinstance(v.get(n), dict) else {}
        if not (_dit(q.get("du"), 2) and _dit(q.get("au"), 2) and _dit(q.get("constat"), 6)):
            d.append(f"{n} · point de départ, point d'arrivée et constat")
        images = q.get("images") if isinstance(q.get("images"), list) else []
        if f is not None and len({str(i) for i in images if _vue(f, i)}) < 2:
            d.append(f"{n} · deux images regardées, par exemple « suivi/07 » ou « revue/1-vehicule »")
    return d + (["même constat pour deux suivis"] if _repete([q.get("constat") for q in v.values() if isinstance(q, dict)]) else [])


def _limites(v, c):
    v = v if isinstance(v, dict) else {}
    return [f"{n} · dire ce qui est vérifié et ce qui ne l'est pas" for n in LIMITES if not _dit(v.get(n), 4)]


VERIFIER = dict(references=_references, regles=_regles, evenement=_evenement, rappel=_rappel, parking=_parking,
                batiments=_batiments, paysage=_paysage, suivi=_suivi, limites=_limites)


def essaye(production):
    """le lecteur compilé actuel a-t-il été ouvert ?"""
    trace = lire(production.f / "essai/trace.json", {})
    cle = production.etat["etapes"].get("compilation", {}).get("cle")
    return bool(cle) and isinstance(trace, dict) and trace.get("compilation") == cle and trace.get("images", 0) >= PHOTOS


def manques(production, etapes=None):
    """[(étape bloquée, preuve, ce qui manque)], dans l'ordre de la fabrication"""
    if production.etat.get("paquet_fige"):
        return []
    try:
        fiche = lire(production.f / "demarche.json", {})
    except (OSError, ValueError):
        return [("concept", "demarche", [f"{FICHE} illisible"])]
    fiche, r = fiche if isinstance(fiche, dict) else {}, []
    for nom, (etape, quoi) in POINTS.items():
        if etapes is not None and etape not in etapes:
            continue
        d = VERIFIER[nom](fiche.get(nom), production.concept, *([production.f] if nom == "suivi" else []))
        if nom == "suivi" and not essaye(production):
            d.insert(0, f'ouvrir la version actuelle · python -B -m usine essayer "{production.d}" --suivre')
        if d:
            r.append((etape, nom, [quoi] + d))
    return r


def exiger(production, *etapes):
    if production.concept and not production.etat.get("paquet_fige"):
        completer(production.f, production.concept)        # une case par bâtiment dès que le concept existe
    m = manques(production, etapes)
    if m:
        raise Refus(f"Preuves à écrire dans {FICHE} avant l'étape {', '.join(dict.fromkeys(e for e, _, _ in m))}",
                    [f"{nom} · {d[0]}" + "".join(f"\n      {x}" for x in d[1:9]) for _, nom, d in m])
