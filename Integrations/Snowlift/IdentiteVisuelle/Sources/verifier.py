"""Vérifie les fichiers livrables et compose les planches à dimensions réelles."""
import argparse
import json
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

from dessins import BLUE, CREAM, GEM, GLYPHS, GOLD, INK, LAYOUTS, NIGHT, ORANGE, SNOW
from exporter import ROOT, RESAMPLE, SIZES, render

VALID = ROOT / "Validation"
COLORS = ("#E7EFF7", "#101E34")
LABELS = {
    "A-Signal": ("A / Signal", "Vectoriel minimaliste", "Un système de lignes, deux dossiers."),
    "B-Fauteuil": ("B / Fauteuil", "Volume Blender", "Trois places et une laque orange."),
    "C-Crete": ("C / Crête", "Relief vectoriel", "Un fauteuil-signature en aplats inclinés."),
}
FONT_DIR = Path("C:/Windows/Fonts")


def font(size, bold=False):
    return ImageFont.truetype(str(FONT_DIR / ("segoeuib.ttf" if bold else "segoeui.ttf")), size)


def text(draw, x, y, value, size=17, color=INK, bold=False):
    draw.text((x, y), value, fill=color, font=font(size, bold))


def picture(path):
    with Image.open(path) as source:
        return source.convert("RGBA")


def tile(name, size):
    return picture(VALID / "Tailles" / name / f"{size}.png")


def mask(size, kind, radius=0.235):
    scale = size * 4
    alpha = Image.new("L", (scale, scale))
    draw = ImageDraw.Draw(alpha)
    if kind == "circle":
        draw.ellipse((0, 0, scale - 1, scale - 1), fill=255)
    elif kind == "round":
        draw.rounded_rectangle((0, 0, scale - 1, scale - 1), round(scale * radius), fill=255)
    else:
        for y in range(scale):
            ratio = abs((2 * y + 1) / scale - 1)
            half = (1 - ratio ** 4) ** 0.25 * scale / 2
            draw.line((int(scale / 2 - half), y, int(scale / 2 + half - 1), y), fill=255)
    return alpha.resize((size, size), RESAMPLE)


def masked(source, kind):
    result = source.copy()
    result.putalpha(ImageChops.multiply(source.getchannel("A"), mask(source.width, kind)))
    return result


def paste(canvas, source, x, y):
    canvas.paste(source, (x, y), source)


def stage(kicker, title, caption, size):
    canvas = Image.new("RGB", size, SNOW)
    draw = ImageDraw.Draw(canvas)
    draw.rectangle((0, 0, canvas.width, 8), fill=BLUE)
    text(draw, 52, 33, kicker, 15, BLUE, True)
    text(draw, 52, 55, title, 53, INK, True)
    text(draw, 55, 134, caption, 20)
    return canvas, draw


def concepts():
    canvas, draw = stage("SNOW LIFE TYCOON  /  IDENTITÉ VISUELLE", "Trois pistes pour le télésiège",
                         "Même installation, trois expressions de marque.", (1320, 738))
    for index, (name, (title, category, comment)) in enumerate(LABELS.items()):
        x = 54 + index * 416
        draw.rounded_rectangle((x, 194, x + 378, 644), 23, fill="#FFFFFF", outline="#D5E4F0", width=2)
        paste(canvas, masked(tile(name, 512).resize((280, 280), RESAMPLE), "squircle"), x + 49, 219)
        text(draw, x + 24, 518, title, 30, bold=True)
        text(draw, x + 24, 561, category, 17, BLUE, True)
        text(draw, x + 24, 594, comment, 17)
    text(draw, 55, 687, "A — le plus sobre     /     B — le plus proche du jeu 3D     /     C — la piste recommandée", 20, bold=True)
    canvas.save(ROOT / "Propositions.png", optimize=True)


def adaptive(name, kind):
    android = ROOT / "Exports" / name / "Android/res/drawable-xxxhdpi"
    fg = picture(android / "snowlife_foreground.png")
    crop = (72, 72, 360, 360)
    plate = Image.new("RGBA", (288, 288), LAYOUTS[name]["background"])
    plate.alpha_composite(fg.crop(crop))
    return masked(plate.resize((74, 74), RESAMPLE), kind)


def matrix():
    canvas, draw = stage("VALIDATION  /  TAILLES ET MASQUES", "De la grille au téléphone",
                         "Ci-dessous, les icônes de 16 à 128 px sont affichées à leur taille réelle.", (1320, 1216))
    labels = [(285, "16"), (357, "32"), (441, "48"), (548, "64"), (687, "128"),
              (834, "Android • rond"), (962, "Android • carré"), (1106, "Mono")]
    for x, label in labels:
        text(draw, x, 191, label, 15, BLUE, True)
    for row, name in enumerate(LAYOUTS):
        y = 225 + row * 308
        for band, bg in enumerate(COLORS):
            top = y + band * 143
            draw.rounded_rectangle((52, top, 1268, top + 134), 15, fill=bg)
            ink = INK if band == 0 else SNOW
            text(draw, 72, top + 54, LABELS[name][0], 24, ink, True)
            for index, size in enumerate(SIZES[:4]):
                paste(canvas, masked(tile(name, size), "squircle"), labels[index][0], top + (134 - size) // 2)
            for index, kind in enumerate(("circle", "squircle"), 5):
                paste(canvas, adaptive(name, kind), labels[index][0] + 8, top + 30)
            variant = "Mono-clair" if band == 0 else "Mono-sombre"
            sample = picture(VALID / "Variantes" / name / f"{variant}.png").resize((74, 74), RESAMPLE)
            paste(canvas, masked(sample, "round"), 1107, top + 30)
            paste(canvas, masked(tile(name, 128), "round"), 671, top + 3)
    text(draw, 56, 1159, "Les vues natives 512 et 1024 px se trouvent dans Validation/Tailles.", 16)
    canvas.save(VALID / "Tailles-et-masques.png", optimize=True)


def neighbor(canvas, draw, x, y, index):
    colors = ("#E37E65", "#7460B5", "#308A6E", "#D2A442", "#5F80A7", "#B16282")
    draw.rounded_rectangle((x, y, x + 56, y + 56), 14, fill=colors[index % len(colors)])
    if index % 3 == 0:
        draw.ellipse((x + 16, y + 16, x + 40, y + 40), outline="white", width=4)
    elif index % 3 == 1:
        draw.polygon(((x + 28, y + 15), (x + 42, y + 39), (x + 14, y + 39)), fill="white")
    else:
        draw.rounded_rectangle((x + 17, y + 18, x + 39, y + 38), 5, outline="white", width=4)


def screens():
    canvas, draw = stage("VALIDATION  /  ÉCRANS D’ACCUEIL", "Trois icônes dans une grille",
                         "Fonds clair et sombre, grille simulée avec les mêmes applications voisines.", (1320, 730))
    for col, name in enumerate(LAYOUTS):
        x = 55 + col * 416
        text(draw, x, 195, LABELS[name][0], 23, bold=True)
        for band, bg in enumerate(COLORS):
            top = 240 + 219 * band
            draw.rounded_rectangle((x, top, x + 379, top + 184), 24, fill=bg)
            draw.rounded_rectangle((x + 18, top + 18, x + 361, top + 165), 22,
                                   fill=("#CBDDEF" if band == 0 else "#233957"))
            for index in range(8):
                px = x + 45 + (index % 4) * 78
                py = top + 30 + (index // 4) * 76
                if index == 1:
                    sample = tile(name, 64) if band == 0 else picture(ROOT / "Exports" / name / "iOS/Apercu-sombre.png")
                    paste(canvas, masked(sample.resize((56, 56), RESAMPLE), "squircle"), px, py)
                else:
                    neighbor(canvas, draw, px, py, index)
    canvas.save(VALID / "Ecrans-accueil.png", optimize=True)


def pictograms(resvg):
    canvas, draw = stage("SYSTÈME GRAPHIQUE  /  INTERFACE", "La bibliothèque de pictogrammes",
                         "24 signes éditables. Une grille commune et deux devises distinguées par forme et couleur.", (1320, 801))
    for index, name in enumerate(GLYPHS):
        x = 55 + (index % 8) * 154
        y = 214 + (index // 8) * 171
        draw.rounded_rectangle((x, y, x + 140, y + 145), 14, fill="#FFFFFF", outline="#D5E4F0", width=2)
        path = ROOT / "Pictogrammes/couleur" / f"{name}.svg"
        for size, offset in ((48, 16), (24, 76), (16, 110)):
            paste(canvas, render(path, size, resvg), x + offset, y + 36 + (48 - size) // 2)
        text(draw, x + 13, y + 105, name, 16, bold=True)
    text(draw, 56, 746, "Grille 24 × 24  /  Trait 1,8  /  Contrôles de 16, 24 et 48 px", 18)
    canvas.save(VALID / "Pictogrammes.png", optimize=True)


def luminance(rgb):
    levels = (int(rgb[i:i + 2], 16) / 255 for i in (1, 3, 5))
    linear = [n / 12.92 if n <= 0.04045 else ((n + 0.055) / 1.055) ** 2.4 for n in levels]
    return sum(channel * coefficient for channel, coefficient in zip(linear, (0.2126, 0.7152, 0.0722)))


def validate():
    report = []
    for name in LAYOUTS:
        out = ROOT / "Exports" / name
        google = out / "Android/Google-Play-512.png"
        with Image.open(google) as play:
            assert (play.format, play.size, play.mode) == ("PNG", (512, 512), "RGBA")
            assert play.getchannel("A").getextrema() == (255, 255)
            assert play.info["icc_profile"] and google.stat().st_size <= 1024 * 1024
        ios = out / "iOS/Assets.xcassets/AppIcon.appiconset"
        data = json.loads((ios / "Contents.json").read_text())
        for entry in data["images"]:
            with Image.open(ios / entry["filename"]) as image:
                assert image.size == (1024, 1024) and image.info["icc_profile"]
                assert image.mode == ("RGBA" if entry["filename"] == "Dark.png" else "RGB")
        for size in SIZES:
            assert tile(name, size).size == (size, size)
        for layer in ("foreground", "monochrome"):
            adaptive_image = picture(out / f"Android/res/drawable-xxxhdpi/snowlife_{layer}.png")
            alpha = adaptive_image.getchannel("A")
            assert adaptive_image.size == (432, 432) and alpha.getextrema() == (0, 255)
            bounds = alpha.point(lambda value: 255 if value >= 128 else 0).getbbox()
            assert all(84 <= value <= 348 for value in bounds), (name, bounds)
            aperture = (72, 72, 360, 360)
            circle = mask(288, "circle")
            cropped = alpha.crop(aperture)
            overlap = ImageChops.multiply(circle, cropped)
            retained = sum(overlap.tobytes()) / sum(alpha.tobytes())
            assert retained > 0.994, (name, layer, retained)
        report.append(f"{name} · Play RGBA sRGB 512² {google.stat().st_size:,} octets · iOS 1024² · Android masque rond >99,4 % du signal alpha")
    for first, second in ((INK, CREAM), (INK, SNOW), (SNOW, BLUE), (SNOW, NIGHT),
                          (ORANGE, BLUE), (INK, GEM), (INK, GOLD)):
        high, low = sorted((luminance(first), luminance(second)), reverse=True)
        report.append(f"{first} sur {second} · {(high + .05)/(low + .05):.2f}:1")
    (VALID / "Mesures.txt").write_text("\n".join(report) + "\n", encoding="utf-8", newline="\n")
    print("\n".join(report))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resvg", type=Path, required=True)
    args = parser.parse_args()
    validate()
    concepts()
    matrix()
    screens()
    pictograms(args.resvg)


if __name__ == "__main__":
    main()
