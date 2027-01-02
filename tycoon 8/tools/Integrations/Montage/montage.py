"""Assemble des extraits de vidéo suivant un plan JSON éditable."""

import argparse
import json
from contextlib import ExitStack
from pathlib import Path
from tempfile import TemporaryDirectory


def preparer_extrait(plan, dossier, taille, audio, ressources):
    from moviepy import CompositeVideoClip, TextClip, VideoFileClip

    source = (dossier / plan["fichier"]).resolve(strict=True)
    original = ressources.enter_context(VideoFileClip(str(source), audio=audio))
    debut = float(plan.get("debut", 0))
    fin = float(plan.get("fin", original.duration))
    if not 0 <= debut < fin <= original.duration:
        raise ValueError(
            f"{source.name} : coupe {debut:g}–{fin:g} s hors du clip "
            f"({original.duration:g} s)."
        )

    extrait = original.subclipped(debut, fin)
    echelle = min(taille[0] / extrait.w, taille[1] / extrait.h)
    largeur = max(1, round(extrait.w * echelle))
    hauteur = max(1, round(extrait.h * echelle))
    calques = [extrait.resized((largeur, hauteur)).with_position("center")]
    if titre := plan.get("titre"):
        panneau = TextClip(
            text=titre,
            method="caption",
            size=(round(taille[0] * 0.88), None),
            font_size=max(12, round(taille[0] * 0.057)),
            margin=(12, 8),
            color="#FFFFFF",
            bg_color="#15252F",
        ).with_duration(extrait.duration)
        if panneau.w > taille[0] or panneau.h > taille[1] * 0.35:
            raise ValueError(f"Titre trop long pour le format choisi : {titre}")
        position = taille[1] - panneau.h - round(taille[1] * 0.07)
        calques.append(panneau.with_position(("center", position)))

    composition = CompositeVideoClip(calques, size=taille, bg_color=(14, 23, 31))
    return ressources.enter_context(composition)


def exporter(fichier_plan, sortie):
    from moviepy import concatenate_videoclips

    configuration = json.loads(fichier_plan.read_text(encoding="utf-8-sig"))
    plans = configuration["plans"]
    taille = tuple(configuration.get("taille", (486, 864)))
    fps = configuration.get("fps", 30)
    audio = configuration.get("audio", True)
    if not isinstance(plans, list) or not plans:
        raise ValueError("Le plan doit contenir au moins un extrait.")
    if len(taille) != 2 or any(
        type(dimension) is not int or dimension < 2 or dimension % 2 for dimension in taille
    ):
        raise ValueError("Indique deux dimensions entières, positives et paires.")
    if type(fps) is not int or fps < 1:
        raise ValueError("Indique une cadence entière positive.")
    if type(audio) is not bool:
        raise ValueError("Le champ audio doit valoir true ou false.")
    if sortie.suffix.lower() != ".mp4":
        raise ValueError("La sortie doit porter l’extension .mp4.")
    if sortie.exists():
        raise FileExistsError(f"Destination déjà présente : {sortie}")

    sortie.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(prefix="montage-", dir=sortie.parent) as temporaire:
        fichier_temp = Path(temporaire) / "export.mp4"
        with ExitStack() as ressources:
            extraits = [
                preparer_extrait(plan, fichier_plan.parent, taille, audio, ressources)
                for plan in plans
            ]
            montage = ressources.enter_context(concatenate_videoclips(extraits))
            montage.write_videofile(
                str(fichier_temp),
                fps=fps,
                codec="libx264",
                audio=audio,
                audio_codec="aac",
                temp_audiofile_path=temporaire,
                ffmpeg_params=["-movflags", "+faststart"],
                pixel_format="yuv420p",
                logger=None,
            )
        if sortie.exists():
            raise FileExistsError(f"Destination déjà présente : {sortie}")
        fichier_temp.rename(sortie)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plan", type=Path, help="Plan JSON du montage")
    parser.add_argument("sortie", type=Path, help="Chemin du MP4 à créer")
    args = parser.parse_args()
    try:
        exporter(args.plan.resolve(), args.sortie.absolute())
    except ModuleNotFoundError as erreur:
        parser.exit(
            1,
            f"Dépendance manquante ({erreur.name}). "
            "Installe Integrations/Montage/requirements.txt dans l’environnement Python du montage.\n",
        )
    except (KeyError, OSError, TypeError, ValueError) as erreur:
        parser.exit(1, f"Montage impossible : {erreur}\n")
    print(f"MP4 créé : {args.sortie}")


if __name__ == "__main__":
    main()
