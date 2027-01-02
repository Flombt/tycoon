"""Le scénario de paysage commun, joué par la chaîne sur chaque jeu compilé. Le citer dans une consigne ne suffisait pas."""
import importlib.util
from pathlib import Path
import shutil
import subprocess

from atelier.themes import couleurs

from .commun import Refus, dire, empreinte, lire
from .unity import KIT_PAYSAGE

SCENARIO = KIT_PAYSAGE / "Sources/scenarios/commun.json"
JOUEUR = KIT_PAYSAGE / "Sources/essayer.py"
COINS = ("centre", "nord-ouest", "nord-est", "sud-ouest", "sud-est")
VUES = ("depart", *(f"depart-{c}" for c in COINS), "parcelle-avant", "parcelle-apres", *(f"complet-{c}" for c in COINS))
CONTROLES = 3      # au départ, puis avant et après le dernier bâtiment


def sources():
    return empreinte(*(p for p in (SCENARIO, JOUEUR, KIT_PAYSAGE / "compositions.py") if p.is_file()))


def _module(nom, fichier):
    spec = importlib.util.spec_from_file_location(nom, fichier)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def sans_terre(concept):
    """Une dalle dans l'espace n'a ni forêt ni lisière à composer."""
    return bool(couleurs(concept.get("ambiance", {}))["monde"].get("dalle"))


def recette(dossier, concept):
    """Ce qui manque à la recette du jeu, avant même de regarder une image."""
    if sans_terre(concept):
        return []
    donnee = dossier / "Assets/Jeu/Donnees/Paysage.json"
    if not donnee.is_file():
        return ["Aucun paysage composé. Choisir ambiance.paysage parmi les huit milieux de KIT_PAYSAGE, puis recompiler."]
    from .unity import kit_paysage
    conf, kit, a = lire(donnee), kit_paysage(), concept["ambiance"]
    try:
        kit.verifier_recette(conf, {p.stem for p in (dossier / "Assets/Jeu/Paysage/Locaux").glob("*.fbx")})
    except (ValueError, KeyError, TypeError) as exc:
        return [str(exc)]
    if conf == kit.depart(a.get("palette"), False, couleurs(a)["monde"]["lisiere"], a.get("paysage")):
        return ["Recette de départ jamais réglée pour ce jeu. Regarder Fabrique/paysage/complet-*.png, puis changer secteurs, "
                "repères et eaux dans Assets/Jeu/Donnees/Paysage.json et relancer."]
    return []


def rapport(dossier):
    """Relire le résultat sans le rejouer : rapport complet, aucun défaut, toutes les vues."""
    ou = dossier / "Fabrique/paysage"
    try:
        r = lire(ou / "paysage.json")
    except (OSError, ValueError):
        return ["Fabrique/paysage/paysage.json absent ou illisible : le scénario commun.json n'a pas été joué."]
    if not isinstance(r, dict) or r.get("termine") is not True or r.get("defauts") != []:
        return ["Scénario de paysage en échec"] + [str(x) for x in (r.get("defauts") if isinstance(r, dict) else None) or []][:12]
    d = []
    if len(r.get("controles") or []) < CONTROLES:
        d.append(f"Scénario de paysage incomplet : {len(r.get('controles') or [])} contrôle(s) sur {CONTROLES}")
    absentes = [v for v in VUES if not (ou / f"{v}.png").is_file() or not (ou / f"{v}.png").stat().st_size]
    return d + (["Vues de paysage absentes · " + ", ".join(absentes)] if absentes else [])


def verifier(dossier, concept):
    dossier = Path(dossier)
    if not sans_terre(concept):
        return recette(dossier, concept) + rapport(dossier)
    # Le lecteur signale l'absence de forêt sur une dalle : c'est attendu. Tout autre défaut compte.
    ou = dossier / "Fabrique/paysage"
    r = lire(ou / "paysage.json", {})
    d = [x for x in r.get("defauts") or [] if "Aucun paysage composé" not in x] if isinstance(r.get("defauts"), list) else ["Scénario de paysage jamais joué"]
    vues = [v for v in VUES if not (ou / f"{v}.png").is_file()]
    return d + (["Vues de paysage absentes · " + ", ".join(vues)] if vues else [])


def jouer(dossier, concept):
    if not SCENARIO.is_file() or not JOUEUR.is_file():
        raise Refus("Contrôle du paysage impossible", ["Restaurer KIT_PAYSAGE : commun.json et essayer.py sont obligatoires."])
    from .unity import _tour_de_revue
    ou = dossier / "Fabrique/paysage"
    shutil.rmtree(ou, ignore_errors=True)
    ou.mkdir(parents=True)
    with _tour_de_revue():
        try:
            _module("essayer_paysage", JOUEUR).jouer(dossier, SCENARIO, ou)
        except (OSError, ValueError, KeyError, subprocess.SubprocessError) as exc:
            raise Refus("Scénario de paysage interrompu", [f"{type(exc).__name__} · {str(exc)[:300]}", f"Lire {ou / 'joueur.log'}"]) from exc
    dire(f"  vues à regarder · {ou}")
    defauts = verifier(dossier, concept)
    if defauts:
        raise Refus("Paysage à reprendre", defauts)
    return dict(vues=len(VUES), controles=len(lire(ou / "paysage.json").get("controles") or []))
