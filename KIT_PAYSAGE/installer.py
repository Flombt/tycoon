"""Installe la bibliothèque dans un jeu : seuls les modèles cités par sa configuration sont copiés.

python installer.py PROJET_UNITY --config Configurations/salines-du-phare.json
Sans --config, met à jour les modèles du Paysage.json déjà présent. Les modèles propres au jeu (Assets/Jeu/Paysage/Locaux)
et la configuration du jeu ne sont jamais écrasés, sauf --remplacer pour la configuration."""
import argparse
import json
from pathlib import Path
import shutil
import sys

KIT = Path(__file__).resolve().parent


def cites(conf):
    noms = set()
    for r in conf.get("recettes", []):
        for liste in ("coeur", "lisiere", "tapis", "roches"):
            noms |= {p["m"] for p in r.get(liste, [])}
    for s in conf.get("secteurs", []):
        for liste in ("isoles", "raccord"):
            noms |= {p["m"] for p in s.get(liste, [])}
    return noms | {p["m"] for p in conf.get("poses", []) if p.get("m")}


def melanger(a, b, part):
    c = [[int(h.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)] for h in (a, b)]
    return "#" + "".join(f"{round(x + (y - x) * part):02X}" for x, y in zip(*c))


def depart(palette, orbital=False, sol=None):
    """Première composition d'un jeu neuf : secteurs et silhouettes, sans les eaux, les groupes ni les vues propres à une autre carte.
    Rien pour la neige ni pour un site sans terre : aucun modèle du kit ne leur convient encore.
    sol : couleur du sous-bois du jeu, dont les prairies et la lande sont tirées."""
    nom = {"lagon": "salines-du-phare", "desert": "salines-du-phare", "foret": "massif-calcaire", "ferme": "massif-calcaire", "fete": "massif-calcaire"}.get(palette)
    if orbital or nom is None:
        return None
    conf = json.loads((KIT / "Configurations" / f"{nom}.json").read_text(encoding="utf-8"))
    conf.update(nom=f"Départ · {conf['nom']}", nappes=[], poses=[], retouches=[], vues=[])
    if sol:
        conf["sol"].update(prairie=melanger(sol, "#E8EBAE", .36), lande=melanger(sol, "#E2D392", .78))
    return conf


def installer(projet, config=None, remplacer=False):
    projet = Path(projet).resolve()
    if not (projet / "ProjectSettings/ProjectVersion.txt").is_file():
        raise SystemExit(f"Projet Unity absent · {projet}")
    donnee = projet / "Assets/Jeu/Donnees/Paysage.json"
    if config and remplacer and donnee.exists():
        avant, apres = (json.loads(Path(p).read_text(encoding="utf-8")) for p in (donnee, config))
        perdus = [q["id"] for k in ("poses", "retouches") for q in avant.get(k, []) if q not in apres.get(k, [])]
        if perdus:
            raise SystemExit("Le jeu contient des retouches à la main absentes de cette configuration · " + ", ".join(perdus) + "\nLes reporter dans la configuration avant de remplacer.")
    if config and (remplacer or not donnee.exists()):
        donnee.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(config, donnee)
    elif config and Path(config).read_bytes() != donnee.read_bytes():
        print("Paysage.json du jeu conservé. Ajouter --remplacer pour reprendre la configuration indiquée.")
    if not donnee.is_file():
        raise SystemExit("Aucune configuration : ajouter --config")
    conf = json.loads(donnee.read_text(encoding="utf-8"))
    biblio = json.loads((KIT / "bibliotheque.json").read_text(encoding="utf-8"))
    ou = projet / "Assets/Jeu/Paysage"
    (ou / "Locaux").mkdir(parents=True, exist_ok=True)
    locaux = {p.stem for p in (ou / "Locaux").glob("*.fbx")}
    connus, voulus = {m["id"] for m in biblio["modeles"]}, cites(conf)
    absents = voulus - connus - locaux
    if absents:
        raise SystemExit("Modèles introuvables dans la bibliothèque et dans Locaux · " + ", ".join(sorted(absents)))
    garde = voulus & connus
    for p in ou.glob("*.fbx"):
        if p.stem in connus and p.stem not in garde:       # un modèle du kit que la configuration ne cite plus
            p.unlink()
            p.with_suffix(".fbx.meta").unlink(missing_ok=True)
    for i in sorted(garde):
        shutil.copyfile(KIT / "Modeles" / f"{i}.fbx", ou / f"{i}.fbx")
    (ou / "bibliotheque.json").write_text(json.dumps(dict(schema=1, modeles=[m for m in biblio["modeles"] if m["id"] in garde]), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{conf.get('nom', projet.name)} · {len(garde)} modèles du kit, {len(voulus & locaux)} propres au jeu")
    return garde


if __name__ == "__main__":
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("projet")
    a.add_argument("--config")
    a.add_argument("--remplacer", action="store_true")
    q = a.parse_args()
    if sys.stdout.encoding != "utf-8":
        sys.stdout.reconfigure(encoding="utf-8")
    installer(q.projet, q.config, q.remplacer)
