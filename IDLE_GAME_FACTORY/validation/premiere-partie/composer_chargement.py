"""Composer un écran de chargement portrait à partir d'une capture du jeu."""

import argparse
from pathlib import Path

from PIL import Image, ImageColor, ImageDraw, ImageFont, ImageOps

SIZE = (540, 960)
WIDTH, HEIGHT = SIZE


def color(value):
    try:
        return ImageColor.getcolor(value, "RGB")
    except ValueError as exc:
        raise argparse.ArgumentTypeError(f"Couleur invalide · {value}") from exc


def fade(screen, shade, transparent_at, opaque_at):
    """Ajouter un aplat avec un fondu progressif vers une borne verticale."""
    mask = Image.new("L", SIZE)
    draw = ImageDraw.Draw(mask)
    for y in range(HEIGHT):
        phase = min(1.0, max(0.0, (y - transparent_at) / (opaque_at - transparent_at)))
        opacity = round(255 * phase * phase * (3 - 2 * phase))
        draw.line((0, y, WIDTH - 1, y), fill=opacity)
    screen.paste(shade, (0, 0, WIDTH, HEIGHT), mask)


def fit_text(draw, text, font_path, max_size, min_size, width):
    for size in range(max_size, min_size - 1, -1):
        font = ImageFont.truetype(str(font_path), size)
        left, _, right, _ = draw.textbbox((0, 0), text, font=font)
        if right - left <= width:
            return font
    raise ValueError(f"Texte trop long pour la zone sûre · {text}")


def compose(args):
    with Image.open(args.capture) as image:
        source = ImageOps.exif_transpose(image).convert("RGB")
    if args.cadre:
        left, top, right, bottom = args.cadre
        if not (0 <= left < right <= source.width and 0 <= top < bottom <= source.height):
            raise ValueError("Le cadre doit rester à l'intérieur de la capture.")
        source = source.crop(args.cadre)

    # La scène couvre toute la largeur. On recadre pour conserver ses proportions.
    artwork = ImageOps.fit(source, (WIDTH, 750), method=Image.Resampling.LANCZOS)
    screen = Image.new("RGB", SIZE, args.haut)
    screen.paste(artwork, (0, 112))
    fade(screen, args.haut, transparent_at=253, opaque_at=121)
    fade(screen, args.bas, transparent_at=737, opaque_at=862)

    draw = ImageDraw.Draw(screen)
    title = fit_text(draw, args.titre, args.police_titre or args.police, 70, 32, 404)
    draw.text((270, 106), args.titre, font=title, fill=args.encre, anchor="mm")
    draw.rounded_rectangle((238, 156, 302, 161), radius=3, fill=args.accent)
    label = fit_text(draw, args.texte, args.police, 22, 16, 404)
    draw.text((270, 875), args.texte, font=label, fill="#eaf4fb", anchor="mm")
    draw.rounded_rectangle((238, 908, 302, 914), radius=3, fill="#8ddfd9")
    screen.save(args.sortie, format="PNG", optimize=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path, help="PNG issu de la scène du jeu")
    parser.add_argument("sortie", type=Path, help="fichier PNG de destination")
    parser.add_argument("--titre", required=True, help="nom exact du jeu")
    parser.add_argument("--texte", default="Chargement…")
    parser.add_argument("--police", required=True, type=Path, help="fichier TTF ou OTF")
    parser.add_argument("--police-titre", type=Path, help="fichier de la variante d'affichage")
    parser.add_argument("--cadre", nargs=4, type=int, metavar=("X1", "Y1", "X2", "Y2"))
    parser.add_argument("--haut", type=color, default="#eff5fc")
    parser.add_argument("--bas", type=color, default="#16334b")
    parser.add_argument("--encre", type=color, default="#172f49")
    parser.add_argument("--accent", type=color, default="#0b747b")
    args = parser.parse_args()
    if args.capture.resolve() == args.sortie.resolve():
        parser.error("Indiquer un fichier de sortie différent de la capture.")
    try:
        compose(args)
    except (OSError, ValueError) as exc:
        parser.error(str(exc))


if __name__ == "__main__":
    main()
