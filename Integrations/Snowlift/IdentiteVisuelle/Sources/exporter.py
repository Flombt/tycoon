"""Exporte les pistes, les calques et les pictogrammes. Python + Pillow + Node/resvg."""
import argparse
import json
import math
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageCms, ImageOps

from dessins import CREAM, GLYPHS, INK, LAYOUTS, ORANGE, SNOW


ROOT = Path(__file__).resolve().parents[1]
PROFILE = ImageCms.ImageCmsProfile(ImageCms.createProfile("sRGB")).tobytes()
SIZES = (16, 32, 48, 64, 128, 512, 1024)
RESAMPLE = Image.Resampling.LANCZOS


def write(path, content):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8", newline="\n")


def png(image, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, optimize=True, icc_profile=PROFILE)


def svg(content, grid=256, size=1024):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" '
            f'viewBox="0 0 {grid} {grid}">\n{content}\n</svg>\n')


def foreground(name, style):
    tone = INK if name == "A-Signal" and style == "default" else SNOW
    color = "#C4492E" if name == "A-Signal" and style == "default" else ORANGE
    return (LAYOUTS[name]["foreground"].replace("$mark", tone).replace("$accent", color)
            .replace("$shade", "#BA3E2A"))


def render(path, size, resvg):
    with tempfile.TemporaryDirectory() as work:
        target = Path(work) / "render.png"
        subprocess.run(["node", str(ROOT / "Sources/rendre-svg.cjs"), str(resvg),
                        str(path), str(target), str(size)], check=True)
        with Image.open(target) as source:
            return source.convert("RGBA")


def matte(image, color):
    result = Image.new("RGBA", image.size, color)
    result.alpha_composite(image)
    return result


def monochrome(image, tone):
    result = Image.new("RGBA", image.size, tone)
    result.putalpha(image.getchannel("A"))
    return result


def placed(image, size):
    """Inset within 63.5 dp including antialiasing and the cable tips."""
    box = image.getchannel("A").getbbox()
    cropped = image.crop(box)
    alpha = cropped.getchannel("A").tobytes()
    cx, cy = (cropped.width - 1) / 2, (cropped.height - 1) / 2
    radius = math.sqrt(max(
        (index % cropped.width - cx) ** 2 + (index // cropped.width - cy) ** 2
        for index, value in enumerate(alpha) if value >= 32
    ))
    width = max(1, round(126 * cropped.width / radius))
    height = max(1, round(126 * cropped.height / radius))
    symbol = cropped.resize((width, height), RESAMPLE)
    canvas = Image.new("RGBA", (432, 432))
    canvas.paste(symbol, ((432 - symbol.width) // 2, (432 - symbol.height) // 2))
    return canvas.resize((size, size), RESAMPLE)


def export_android(out, fg, mono, default, bg):
    android = out / "Android"
    png(default.resize((512, 512), RESAMPLE), android / "Google-Play-512.png")
    densities = {"mdpi": 1, "hdpi": 1.5, "xhdpi": 2, "xxhdpi": 3, "xxxhdpi": 4}
    for density, multiplier in densities.items():
        drawable = android / "res" / f"drawable-{density}"
        size = int(multiplier * 108)
        for label, layer in {"foreground": fg, "monochrome": mono}.items():
            png(placed(layer, size), drawable / f"snowlife_{label}.png")
        png(default.resize((int(48 * multiplier),) * 2, RESAMPLE),
            android / "res" / f"mipmap-{density}" / "snowlife_launcher.png")
    write(android / "res/values/snowlife_colors.xml",
          f'<resources><color name="snowlife_background">{bg}</color></resources>\n')
    for api in (26, 33):
        mono_tag = '  <monochrome android:drawable="@drawable/snowlife_monochrome"/>\n' if api == 33 else ""
        write(android / "res" / f"mipmap-anydpi-v{api}" / "snowlife_launcher.xml",
              '<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">\n'
              '  <background android:drawable="@color/snowlife_background"/>\n'
              '  <foreground android:drawable="@drawable/snowlife_foreground"/>\n'
              + mono_tag + '</adaptive-icon>\n')


def export_ios(out, name, default, fg, dark_fg, mono, light, dark):
    ios = out / "iOS"
    catalog = ios / "Assets.xcassets/AppIcon.appiconset"
    png(default.convert("RGB"), catalog / "Default.png")
    png(dark_fg, catalog / "Dark.png")
    tinted = matte(mono, "#252525").convert("L").convert("RGB")
    png(tinted, catalog / "Tinted.png")
    entries = []
    for app, filename in ((None, "Default.png"), ("dark", "Dark.png"), ("tinted", "Tinted.png")):
        row = {"idiom": "universal", "platform": "ios", "size": "1024x1024", "filename": filename}
        if app:
            row["appearances"] = [{"appearance": "luminosity", "value": app}]
        entries.append(row)
    write(catalog / "Contents.json", json.dumps({"images": entries, "info": {"author": "xcode", "version": 1}}, indent=2) + "\n")
    write(catalog.parent / "Contents.json", '{"info":{"author":"xcode","version":1}}\n')
    composer = ios / "Icon-Composer"
    if name == "B-Fauteuil":
        png(fg, composer / "Fauteuil.png")
    else:
        for style in ("default", "dark"):
            write(composer / f"Sujet-{style}.svg", svg(foreground(name, style)))
    png(mono, composer / "Sujet-mono.png")
    write(composer / "fonds.json", json.dumps({"default": light, "dark": dark}, indent=2) + "\n")
    png(matte(dark_fg, dark).convert("RGB"), ios / "Apercu-sombre.png")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resvg", type=Path, required=True, help="dossier du module @resvg/resvg-js")
    parser.add_argument("--fauteuil", type=Path, required=True, help="rendu transparent Blender")
    args = parser.parse_args()
    for name, spec in LAYOUTS.items():
        out = ROOT / "Exports" / name
        art = ROOT / "Sources" / name
        if name == "B-Fauteuil":
            with Image.open(args.fauteuil) as source:
                light = source.convert("RGBA")
            dark = light
            mono = monochrome(light, "#FFFFFF")
            png(light, art / "Fauteuil-transparent.png")
        else:
            write(art / "Maitre.svg", svg(f'<rect id="fond" width="256" height="256" fill="{spec["background"]}"/>\n'
                                         + foreground(name, "default")))
            write(art / "Sujet.svg", svg(foreground(name, "default")))
            write(art / "Sujet-sombre.svg", svg(foreground(name, "dark")))
            write(art / "Silhouette.svg", svg(spec["silhouette"].replace("$mark", "#FFFFFF")))
            light = render(art / "Sujet.svg", 1024, args.resvg)
            dark = render(art / "Sujet-sombre.svg", 1024, args.resvg)
            mono = render(art / "Silhouette.svg", 1024, args.resvg)
        default = matte(light, spec["background"])
        export_android(out, light, mono, default, spec["background"])
        export_ios(out, name, default, light, dark, mono, spec["background"], spec["dark"])
        for size in SIZES:
            png(default.resize((size, size), RESAMPLE).convert("RGB"),
                ROOT / "Validation" / "Tailles" / name / f"{size}.png")
        for tag, sample in {"Mono-clair": matte(monochrome(mono, INK), "#E5E9F5"),
                            "Mono-sombre": matte(mono, "#293650"),
                            "Clair-iOS-simule": matte(monochrome(mono, "#FFFFFF"), "#798AA7")}.items():
            png(sample.resize((256, 256), RESAMPLE), ROOT / "Validation" / "Variantes" / name / f"{tag}.png")
    for name, shape in GLYPHS.items():
        for style, tone in {"couleur": INK, "mono": INK}.items():
            content = shape if style == "couleur" else shape.replace(' fill="#FFBB23"', '').replace(' fill="#32DFDE"', '')
            write(ROOT / "Pictogrammes" / style / f"{name}.svg", svg(
                f'<g fill="none" stroke="{tone}" stroke-width="1.8" stroke-linecap="round" '
                f'stroke-linejoin="round">{content}</g>', 24, 24))


if __name__ == "__main__":
    main()
