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
if str(KIT) not in sys.path:
    sys.path.insert(0, str(KIT))


def cites(conf):
    noms = set()
    for r in conf.get("recettes", []):
        for liste in ("coeur", "lisiere", "tapis", "roches", "culture"):
            noms |= {p["m"] for p in r.get(liste, [])}
    for s in conf.get("secteurs", []):
        for liste in ("isoles", "raccord", "bois", "oree", "sousBois"):
            noms |= {p["m"] for p in s.get(liste, [])}
    return noms | {p["m"] for p in conf.get("poses", []) if p.get("m")}


def milieux():
    """noms acceptés par ambiance.paysage"""
    import compositions
    return tuple(compositions.MILIEUX)


def verifier_recette(conf, locaux=()):
    """Contrôler une recette avant de lancer Blender, sans charger Unity. locaux : plantes modélisées pour ce jeu."""
    if not isinstance(conf, dict) or conf.get("schema") != 1:
        raise ValueError("Schéma de paysage inconnu")

    def index(champ):
        elements = conf.get(champ)
        if not isinstance(elements, list) or not elements:
            raise ValueError(f"Liste vide ou absente · {champ}")
        noms = set()
        for item in elements:
            nom = item.get("id") if isinstance(item, dict) else None
            if not isinstance(nom, str) or not nom.strip() or nom in noms:
                raise ValueError(f"Identifiant vide ou en double dans {champ} · {nom}")
            noms.add(nom)
        return noms

    recettes = index("recettes")
    index("secteurs")
    references = {r["m"] for s in conf["secteurs"] for r in s.get("recettes", [])}
    references.update(p["recette"] for p in conf.get("poses", []) if p.get("recette"))
    if references - recettes:
        raise ValueError("Recettes absentes · " + ", ".join(sorted(references - recettes)))
    connus = {m["id"] for m in json.loads((KIT / "bibliotheque.json").read_text(encoding="utf-8"))["modeles"]}
    absents = {m for m in cites(conf) - set(locaux) if m not in connus or not (KIT / "Modeles" / f"{m}.fbx").is_file()}
    if absents:
        raise ValueError("Modèles de paysage absents · " + ", ".join(sorted(absents)))
    import compositions
    soucis = compositions.defauts(conf)      # vide, répétition ou tampon : refusé avant Unity
    if soucis:
        raise ValueError("Paysage bâclé · " + " ; ".join(soucis[:6]))


def melanger(a, b, part):
    c = [[int(h.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)] for h in (a, b)]
    return "#" + "".join(f"{round(x + (y - x) * part):02X}" for x, y in zip(*c))


def depart(palette, orbital=False, sol=None, milieu=None):
    """Première composition d'un jeu neuf : forêts, lisières, clairières, cultures et repères de son milieu, sans rien de propre
    à une autre carte. Rien pour un site sans terre. milieu : choix du concept (ambiance.paysage), sinon celui de la palette.
    sol : couleur du sous-bois du jeu, dont les prairies et la lande sont tirées."""
    import compositions
    milieu = milieu or compositions.PALETTES.get(palette)
    if orbital or milieu is None:
        return None
    conf = compositions.composition(milieu)
    conf["nom"] = f"Départ · {conf['nom']}"
    if sol and conf["sol"].get("prairie"):
        conf["sol"].update(prairie=melanger(sol, conf["sol"]["prairie"], .55), lande=melanger(sol, conf["sol"]["lande"], .85))
    return conf


def installer(projet, config=None, remplacer=False, *, completer=False):
    """En reprise, ajouter les fichiers manquants sans supprimer ni actualiser les modèles déjà présents."""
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
    conf = json.loads(donnee.read_text(encoding="utf-8-sig"))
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
        if completer and p.stem in connus:
            garde.add(p.stem)
        elif p.stem in connus and p.stem not in garde:       # un modèle du kit que la configuration ne cite plus
            p.unlink()
            p.with_suffix(".fbx.meta").unlink(missing_ok=True)
    for i in sorted(garde):
        cible = ou / f"{i}.fbx"
        if completer and cible.is_file():
            continue
        temp = cible.with_suffix(".fbx.tmp")
        shutil.copyfile(KIT / "Modeles" / cible.name, temp)
        temp.replace(cible)
    feuille = ou / "bibliotheque.json"
    lignes = [m for m in biblio["modeles"] if m["id"] in garde]
    if completer and feuille.is_file():
        # Les mesures d'une copie existante restent celles de sa version du kit.
        deja = json.loads(feuille.read_text(encoding="utf-8-sig"))["modeles"]
        presents = {m["id"] for m in deja}
        if garde <= presents:
            return garde
        lignes = deja + [m for m in lignes if m["id"] not in presents]
    temp = feuille.with_suffix(".json.tmp")
    temp.write_text(json.dumps(dict(schema=1, modeles=lignes), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    temp.replace(feuille)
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
