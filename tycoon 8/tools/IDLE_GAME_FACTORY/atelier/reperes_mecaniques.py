"""Importer les repères utilisés par le témoin Unity dans une nouvelle scène Blender."""
import argparse
import json
from pathlib import Path
import sys

import bpy


def construire(chemin, mecanique):
    source = json.loads(chemin.read_text(encoding="utf-8-sig"))
    plan = next((p for p in source["layouts"] if p["id"] == mecanique), None)
    if plan is None:
        raise ValueError(f"Mécanique inconnue · {mecanique}")
    scene = bpy.data.scenes.new(f"Repères · {mecanique}")
    reperes = bpy.data.collections.new("Points de passage")
    scene.collection.children.link(reperes)
    for ancre in plan["anchors"]:
        objet = bpy.data.objects.new(ancre["id"], None)
        objet.empty_display_type = 'ARROWS'
        objet.empty_display_size = 0.6
        # Unity Y est la hauteur. Blender Z est la hauteur et sa profondeur va en sens inverse.
        objet.location = (ancre["x"], -ancre["z"], ancre["y"])
        objet["ancre_unity"] = ancre["id"]
        reperes.objects.link(objet)
    scene.unit_settings.system = 'METRIC'
    if bpy.context.window:
        bpy.context.window.scene = scene
    return scene


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mecanique")
    parser.add_argument("--reperes", type=Path, default=Path(__file__).resolve().parents[1] / "mecaniques/reperes.json")
    parser.add_argument("--sortie", type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    output = args.sortie.resolve()
    if output.suffix.lower() != ".blend" or output.exists():
        parser.error("Indiquer un nouveau fichier .blend.")
    scene = construire(args.reperes, args.mecanique)
    output.parent.mkdir(parents=True, exist_ok=True)
    bpy.data.libraries.write(str(output), {scene}, fake_user=True)
    print(f"{args.mecanique} · {len(scene.objects)} repères · {output}")


if __name__ == "__main__":
    main()
