"""Create an independent Unity project from the local Mobile Tycoon template."""

import argparse
import json
import os
import re
import shutil
import tempfile
import unicodedata
import uuid
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
CONFIG = Path("Assets/Tycoon/Config/Site.json")
CONTENTS = ("Assets", "Packages", "ProjectSettings", "Docs")
ROOT_FILES = (".gitignore", "AGENTS.md", "START_HERE.md", "RETOUR-EXPERIENCE.md")
SHARED_SKILL = Path(".agents/skills/mobile-tycoon")
TOOLS = ("Build-Windows.ps1",)


def identifier(name):
    latin = unicodedata.normalize("NFKD", name).encode("ascii", "ignore").decode()
    return re.sub(r"[^a-z0-9]+", "-", latin.lower()).strip("-")


def project_config(args, slug):
    reference = json.loads((ROOT / CONFIG).read_text(encoding="utf-8-sig"))
    supplied = json.loads(args.config.read_text(encoding="utf-8-sig")) if args.config else {}
    if not isinstance(supplied, dict) or supplied.get("schema", 1) != 1:
        raise ValueError("Le fichier de configuration doit être un objet du schéma 1.")
    result = reference | supplied | {"id": slug, "title": args.name}
    for key in ("theme", "art_direction", "environment"):
        value = getattr(args, key)
        if value is not None:
            result["artDirection" if key == "art_direction" else key] = value
    if args.mechanic:
        result["mechanics"] = args.mechanic
    validate(result)
    return result


def numeric(value, minimum, maximum, integer=True):
    types = (int,) if integer else (int, float)
    return type(value) in types and minimum <= value <= maximum


def caption(value):
    return isinstance(value, str) and 1 <= len(value.strip()) and len(value) <= 80


def validate(config):
    if not caption(config["title"]):
        raise ValueError("Le titre doit contenir entre 1 et 80 caractères.")
    if not numeric(config["startingCents"], 0, 1000000000) or not numeric(config["offlineLimitSeconds"], 0, 86400):
        raise ValueError("Valeur de départ ou plafond d'absence invalide.")
    facilities = config.get("facilities")
    if not isinstance(facilities, list) or not 1 <= len(facilities) <= 12:
        raise ValueError("Il faut entre 1 et 12 bâtiments.")
    fields = {
        "x": (0, -160, 160, False),
        "z": (0, -160, 160, False),
        "initialLevel": (1, 0, 20, True),
        "maxLevel": (4, 1, 20, True),
        "queueSlots": (3, 1, 8, True),
        "unlockAfterServed": (0, 0, 2147483647, True),
        "fareCents": (600, 1, 1000000, True),
        "buildCents": (2400, 0, 100000000, True),
        "upgradeCents": (1200, 1, 100000000, True),
        "arrivalSeconds": (2.8, .3, 600, False),
        "serviceSeconds": (2.2, .3, 600, False),
        "workSeconds": (1.5, .1, 120, False),
    }
    ids = set()
    for f in facilities:
        if not isinstance(f, dict) or not caption(f.get("label")) or not caption(f.get("activity")):
            raise ValueError("Chaque bâtiment doit définir un label et une activité.")
        key = f.get("id")
        if not isinstance(key, str) or not re.fullmatch(r"[a-z][a-z0-9-]{0,47}", key) or key in ids:
            raise ValueError(f"Identifiant de bâtiment invalide ou dupliqué: {key!r}")
        ids.add(key)
        for field, (default, low, high, integer) in fields.items():
            f.setdefault(field, default)
            if not numeric(f[field], low, high, integer):
                raise ValueError(f"Valeur invalide pour {key}.{field}.")
        if f["initialLevel"] > f["maxLevel"]:
            raise ValueError(f"Le niveau initial de {key} dépasse le maximum.")
    if not any(f["initialLevel"] > 0 for f in facilities):
        raise ValueError("Un bâtiment doit être ouvert au départ.")
    milestones = config.get("milestones")
    if not isinstance(milestones, list):
        raise ValueError("milestones doit être une liste.")
    previous = 0
    for goal in milestones:
        if not isinstance(goal, dict) or not caption(goal.get("label")) or not numeric(goal.get("served"), previous + 1, 2147483647):
            raise ValueError("Les objectifs doivent avoir des seuils strictement croissants.")
        previous = goal["served"]


def write_identity(staging, name, slug):
    path = staging / "ProjectSettings/ProjectSettings.asset"
    text = path.read_text(encoding="utf-8-sig")
    application_id = f"com.flo.tycoon.{slug.replace('-', '_')}"
    values = {
        "productName": json.dumps(name, ensure_ascii=False),
        "productGUID": uuid.uuid4().hex,
        "bundleVersion": "0.1.0",
    }
    for key, value in values.items():
        text, changes = re.subn(r"(?m)^  " + key + r": .*?$", lambda _: "  " + key + ": " + value, text)
        if changes != 1:
            raise ValueError(f"Paramètre Unity introuvable ou dupliqué: {key}")
    text, changes = re.subn(
        r"(?m)^    (Standalone|iPhone|Android): com\.[\w.]+$",
        lambda m: f"    {m[1]}: {application_id}", text,
    )
    if changes != 3:
        raise ValueError("Identifiants de plateforme Unity incomplets.")
    path.write_text(text, encoding="utf-8")


def create(destination, config):
    if destination.exists() or destination == ROOT or ROOT in destination.parents:
        raise ValueError("Choisis un nouveau dossier hors du framework.")
    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".creation-tycoon-", dir=destination.parent) as temp:
        staging = Path(temp) / "projet"
        staging.mkdir()
        for folder in CONTENTS:
            shutil.copytree(ROOT / folder, staging / folder)
        for file in ROOT_FILES:
            shutil.copy2(ROOT / file, staging / file)
        shutil.copytree(ROOT / SHARED_SKILL, staging / SHARED_SKILL)
        # Each derived project keeps its own guide and instructions even outside IDLE.
        guide = staging / "START_HERE.md"
        text = guide.read_text(encoding="utf-8")
        text = text.replace("# Mobile Tycoon Framework", "# " + config["title"], 1)
        text = text[:text.index("## Démarrer un autre jeu")] + text[text.index("## Modifier selon la tâche"):]
        guide.write_text(text, encoding="utf-8")
        agent = staging / "AGENTS.md"
        instructions = agent.read_text(encoding="utf-8").replace("lancer le témoin ou créer un projet dérivé", "lancer et reprendre ce jeu")
        agent.write_text(instructions.replace("# Mobile Tycoon Framework", "# " + config["title"], 1), encoding="utf-8")
        theme = staging / "Assets/Tycoon/DemoArt/Theme.asset"
        profile = theme.read_text(encoding="utf-8")
        profile = re.sub(r"(?m)^  yaw: .*?$", "  yaw: -11.5", profile)
        theme.write_text(profile, encoding="utf-8")
        (staging / "Tools").mkdir()
        for tool in TOOLS:
            shutil.copy2(ROOT / "Tools" / tool, staging / "Tools" / tool)
        (staging / CONFIG).write_text(json.dumps(config, indent=2, ensure_ascii=False, allow_nan=False) + "\n", encoding="utf-8")
        write_identity(staging, config["title"], config["id"])
        history = ROOT.parent / "Snow_Life_Tycoon"
        if history.is_dir():
            document = staging / "Docs" / "CAPITALISATION.md"
            try:
                link = Path(os.path.relpath(history, destination / "Docs")).as_posix()
            except ValueError:
                link = history.as_posix()
            text = document.read_text(encoding="utf-8").replace("../../Snow_Life_Tycoon/", link + "/")
            document.write_text(text, encoding="utf-8")
            notes = staging / "RETOUR-EXPERIENCE.md"
            try:
                relative = Path(os.path.relpath(history, destination)).as_posix()
            except ValueError:
                relative = history.as_posix()
            notes.write_text(notes.read_text(encoding="utf-8").replace("../Snow_Life_Tycoon/", relative + "/"), encoding="utf-8")
        if destination.exists():
            raise ValueError(f"Le dossier {destination} existe déjà.")
        staging.rename(destination)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--name", required=True, help="Titre affiché")
    parser.add_argument("--id", help="Identifiant unique, lettres minuscules, chiffres et tirets")
    parser.add_argument("--theme")
    parser.add_argument("--art-direction")
    parser.add_argument("--environment")
    parser.add_argument("--mechanic", action="append", help="Intention pour une mécanique spécifique, répétable")
    parser.add_argument("--config", type=Path, help="JSON de scénario complet ou partiel")
    parser.add_argument("--output", type=Path, help="Nouveau dossier de sortie")
    args = parser.parse_args()
    args.name = args.name.strip()
    slug = args.id if args.id is not None else identifier(args.name)
    if not re.fullmatch(r"[a-z][a-z0-9-]{0,47}", slug):
        parser.error("Indique un --id de 1 à 48 caractères qui commence par une lettre minuscule.")
    if slug == "framework":
        parser.error("L'identifiant framework est réservé au démonstrateur.")
    destination = (args.output or ROOT.parent / "Futurs_jeux" / slug).resolve()
    try:
        config = project_config(args, slug)
        create(destination, config)
    except (OSError, ValueError, UnicodeError) as error:
        parser.exit(1, f"Création impossible. {error}\n")
    print(f"Projet créé dans {destination}")


if __name__ == "__main__":
    main()
