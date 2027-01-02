"""Planche de comparaison : python assembler.py SORTIE.jpg HAUTEUR image1 image2 ... (« titre=chemin » pour légender)"""
import sys
from PIL import Image, ImageDraw, ImageFont
sortie, haut, *L = sys.argv[1:]
haut = int(haut)
F = ImageFont.truetype("arial.ttf", 22)
ims = []
for a in L:
    titre, _, p = a.rpartition("=")
    i = Image.open(p).convert("RGB")
    ims.append((titre, i.resize((round(i.width * haut / i.height), haut), Image.LANCZOS)))
b = 36 if any(t for t, _ in ims) else 0
o = Image.new("RGB", (sum(i.width for _, i in ims) + 8 * (len(ims) - 1), haut + b), "white")
x = 0
for t, i in ims:
    o.paste(i, (x, b))
    ImageDraw.Draw(o).text((x + 6, 6), t, fill="#20303a", font=F)
    x += i.width + 8
o.save(sortie, quality=88)
